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
check(!/\p{Script=Cyrillic}/u.test(overview), 'README.md must be in English (no Cyrillic)');
check(!/\p{Script=Cyrillic}/u.test(JSON.stringify(manifest)), 'mod.json must be in English (no Cyrillic)');
exact(Object.keys(settings), ['webEditorEnabled','port'], 'Waypoint');
check(manifest.compatibleClientVersions.includes('0.10.0-beta') && settings.webEditorEnabled.description.includes('portal'), 'Waypoint metadata');
check(manifest.author === 'SomaZevyLL' && settings.webEditorEnabled.default === true && settings.port.default === 7075, 'Release author and local editor defaults');
for (const control of ['btnAStashOrganise', 'btnAStashUndo', 'aStashActionStatus', 'thAStashManage', 'hlpAStashOrganise'])
  check(ids.has(control), 'P6.2b stash control ' + control);
for (const control of ['lSiUnique', 'lSiScore', 'lSiClass', 'lSiBaseline', 'btnSimSmartId', 'lootSiResult'])
  check(ids.has(control), 'P6.2b identification control ' + control);
for (const control of ['cPickupDelay', 'cNoPetInstant', 'cPetRules', 'cAddPetRule', 'lblCPetRules', 'hlpCPickupDelay'])
  check(ids.has(control), 'P6.2b pet control ' + control);
for (const control of ['qolRing3', 'qolRescueRing3', 'qolCounter', 'qolCounterCommand', 'qolCounterLarge',
  'v1421Backpack', 'cModelEnabled', 'cModelDefault', 'cModelCommand', 'cModelReload']) {
  check(ids.has(control), 'P6.2a admin control ' + control);
}
for (const [script, fields] of [
  ['tab-access', ['stashWillMove', 'stashWillUndo', 'stashWillRemove', 'dryRun: true', 'confirm: true', 'btnAStashOrganise']],
  ['tab-loot', ['identifyUnique', 'enableScoreCommand', '/bs_score', '/api/loot/smartid/simulate', 'top5Cutoff']],
  ['qol-convenience', ['unlockThirdRingSlot', 'autoRescueRing3OnDisable', 'universalMapKillCounter', 'allowKillCounterCommand']],
  ['tab-difficulty', ['questGemsAllClasses', 'questGemsStatus']],
  ['tab-cosmetics', ['pickupDelaySeconds', 'itemRules', 'noPetAura', 'validPetRules', '/pet nearby', 'characterModel', 'allowPlayerCommand', 'instantReloadInHub', 'defaultModel']],
  ['v14-limits', ['backpack', 'v1421Backpack']],
  ['v14-mercenaries', ['removeNobleBloodPenalty', 'v1439Noble']],
]) {
  const code = read('js/' + script + '.js');
  for (const field of fields) check(code.includes(field), 'P6.2a ' + script + ' ' + field);
}
for (const id of ['aDropsEnabled', 'iSysEnabled', 'scEnabled', 'scRequireLeagueCompletion', 'cfCadiroEnabled', 'cfFatedEnabled', 'mirageEnabled', 'gValdoEnabled', 'gValdoUseLoot', 'v1404On', 'v1421On']) {
  const input = html.match(new RegExp('<input[^>]*id="' + id + '"[^>]*>'))?.[0];
  check(input && !/\bchecked\b/i.test(input), id + ' must start unchecked');
}
for (const term of ['SomaZevyLL', 'https://github.com/SomaZevyLL/balance-studio', '2026_11_18_192952_idol_uniques.sql', '## ', '7075', '7076', '38', 'Ctrl+K', '/bs_stats', '/wildwood', '/bs_fast', '/bs_affliction', '/synth_reroll', '/pet', 'world.db', 'Discord'])
  check(overview.includes(term), 'Overview missing ' + term);
check(ids.has('aDropsEnabled') && read('js/tab-gems.js').includes("dropsEnabled: $('aDropsEnabled').checked"), 'Awakened switch');
check(ids.has('scCompletionMinLevel') && read('js/tab-skipcampaign.js').includes("requireLeagueCompletion: $('scRequireLeagueCompletion').checked")
  && read('js/tab-skipcampaign.js').includes('completionMinLevel ?? 65'), 'P6.1 skip campaign league eligibility');
for (const name of ['PatientRange', 'PatientSpeed', 'CatchUpHours', 'MaxRateAgeDays']) {
  check(ids.has('faustus' + name) && read('js/faustus-exchange.js').includes("('faustus" + name + "', "),
    'P6.1 Faustus settings round-trip ' + name);
}
check(read('js/v14-rates.js').includes('preview.stale') && read('js/v14-rates.js').includes('data.ageSeconds'), 'P6.1 stale rates warning');
check(read('js/v14-flasks.js').includes("id: 'flask_kill_charges'") && read('js/v14-flasks.js').includes('v.flask_kill_charges ?? 100'),
  'P6.1 flask kill charge row and preview');
check(ids.has('iFragmentRows') && read('js/tab-idols.js').includes('fragmentOverlaps'), 'P6.1 idol diagnostics');
check(ids.has('aBugAccess') && ids.has('aBugStatus') && read('js/tab-access.js').includes("accessDraft.bugCommandAccess = $('aBugAccess').value"),
  'P6.1 explicit bug access policy and effective status');
const pages = ["balance","combat","difficulty","loot","crafting","economy","leagues","content","campaign","cosmetics","players","server"];
const views = { idols: ['idols','affliction','cadiro','mirage','laborb','paragon'], gems: ['gems','awakened'], loot: ['loot','exciting','lootgenerator'], campaign: ['qol','campaign'] };
views.loot.push('filter');
exact(values(html, /data-consub="([^"]+)"/g), ['console','moderation','builder'], 'Admin sub-tabs');
check(html.includes('id="craftSubLabOrb" data-view="laborb"') && !html.includes('data-csub="laborb"'), 'Restored orb');
exact(values(html, /<button\b[^>]*\bdata-tab="([^"]+)"/g), pages, 'header');
exact(values(html, /<section\b[^>]*\bdata-page="([^"]+)"/g), pages, 'pages');
const jsFiles = fs.readdirSync(path.join(web, 'js')).filter(name => name.endsWith('.js') && !['portal.js','portal-views.js','portal-shell.js','labyrinth.js','drop-feed-portal.js','death-recap-portal.js'].includes(name));
exact(files, jsFiles.map(name => 'js/' + name), 'script imports');
const scripts = new Map(files.map(file => [file, read(file)]));
const source = [...scripts.values()].join('\n');
new vm.Script(source, { filename: 'balance-studio.classic.js' }); // Detect duplicate top-level declarations across tabs.
const inspectorIds = Object.fromEntries([...scripts.get('js/tab-challenges.js')
  .matchAll(/\b(backdropId|closeBtnId|checkBtnId|pobBtnId):\s*['"]([\w-]+)['"]/g)].map(([, key, value]) => [key, value]));
exact(Object.values(inspectorIds), ['adminLdModalBackdrop', 'btnAdminLdClose', 'btnAdminLdCheckBuild', 'btnAdminLdCopyPob'], 'Player inspector bindings');
const dynamic = new Set([
  ...Object.values(inspectorIds),
  ...values(source, /(?:\bid=|\.id\s*=\s*)['"]([\w-]+)['"]/g),
  ...values(source, /\b(?:id|titleId|statusId|onId|onLabelId|inputId|rangeId|labelId|metaId|errId|hintId|textId|retryId|prevId|infoId|nextId|scopeBadgeId|countId|descId|presetId|presetBtnId|presetLabelId|presetApplyId|saveBtnId|discardBtnId|valueId):\s*['"]([\w-]+)['"]/g),
]);
const refs = new Set(values(source, /(?:\$\(|getElementById\()['"]([\w-]+)['"]\)/g));
for (const id of refs) check(ids.has(id) || dynamic.has(id), 'Missing JS target #' + id);
for (const id of values(html, /\b(?:for|aria-controls|aria-labelledby|aria-describedby|form)="([^"]+)"/g)) {
  for (const ref of id.split(/\s+/)) check(ids.has(ref) || dynamic.has(ref), 'Missing HTML target #' + ref);
}
const dictionaries = {};
let translations = 0;
const routes = vm.runInNewContext(read('js/routes.js') + '\nstudioRoutes');
const pageHtml = key => html.split('data-page="' + key + '"')[1]?.split('</section>')[0] || '';
const sheetPaths = {
  '06':'difficulty/guard', '07':'difficulty/ailments', '08':'difficulty/recovery',
  '09':'difficulty/charges', '10':'difficulty/flasks', '11':'gems/skills',
  '22':'difficulty/party', '05':'difficulty/formulas', '30':'uniques/variants',
  '31':'idols/seeds', '28':'idols/tattoos', '26':'access/backups', '27':'access/schedule',
  '50':'access/save-states',
  '45':'access/inspect', '20':'crafting/sockets', '32':'crafting/currency', '33':'crafting/maporbs',
  '35':'gamba/recipes', '41':'gamba/flows', '43':'gamba/trade', '44':'gamba/rates',
  '37':'loot/favoured', '42':'loot/cards'
};
check(Object.keys(routes.titles).join() === pages.join(), '12 ordered routes');
check(values(html, /data-tab="([^"]+)"/g).join() === pages.join(), 'Header order');
for (const [id, path] of Object.entries(sheetPaths)) {
  const section = pageHtml(routes.page(path));
  const btn = section.match(new RegExp('<button [^>]*id="v14' + id + 'Btn"[^>]*>'))?.[0] || '';
  check(btn.includes('data-route="' + path + '"') && btn.includes('aria-controls="v14' + id + '"')
    && section.includes('id="v14' + id + '"') && section.includes('id="v14' + id + 'Title"'), 'Reachable BS14 ' + path);
}
exact(values(html, /id="(v14\d\d)Btn"/g).filter(id => !['v1404','v1448'].includes(id)), Object.keys(sheetPaths).map(id => 'v14'+id), '24 sheet tabs');
for (const [path, pair] of Object.entries({ ...routes.titles, ...routes.labels })) {
  compareTranslations(path, ...pair);
  const key = path.split('#')[0];
  if (routes.labels[path]) {
    check(pageHtml(routes.page(key)).includes('data-route="' + key + '"'), 'Missing route ' + path);
    check(routes.internal(routes.canonical(key)) === key, 'Round trip ' + key);
  }
}
for (const [alias, target] of Object.entries({
  'difficulty/guard':'combat/guard', 'gems/skills':'combat/skills', 'difficulty/formulas':'combat/formulas',
  'difficulty/party':'combat/party', 'idols/seeds':'balance/trees/seeds', 'uniques/variants':'balance/uniques/variants',
  'idols/tattoos':'content/tattoos', 'idols/mirage':'content/mirage', idols:'content', 'access/backups':'server/backups',
  'access/save-states':'server/backups/save-states',
  'gamba/faustus':'economy/faustus', 'challenges/stats':'players/stats', 'console/builder':'server/tools/builder',
  'idols/paragon':'content/paragon', 'campaign/campaign':'qol/acts', 'campaign/campaign/skip':'qol/skip'
})) check(routes.canonical(alias) === target && routes.internal(target) === alias, 'Alias ' + alias);
for (const oldParagon of ['campaign/paragon', 'qol/paragon', 'campaign/campaign/paragon', 'content/paragon']) {
  check(routes.canonical(oldParagon) === 'content/paragon' && routes.internal(oldParagon) === 'idols/paragon'
    && routes.page(oldParagon) === 'content', 'Paragon redirect ' + oldParagon);
}
check(routes.titles.campaign[0] === 'QoL' && routes.titles.campaign[1] === 'QoL', 'Tab #9 renamed to QoL');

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
  ...dictionaries, studioRoutes: routes, leaguesData: null, lang: 'ru', $: () => null,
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
const hubMirrorsSource = scripts.get('js/leagues-hub-mirrors.js') || '';
const seenTargets = new Set();
for (const [route,selector,ru,en,dr,de] of jump.catalog) {
  compareTranslations('Search ' + selector, [ru,dr], [en,de]);
  check(!seenTargets.has(selector), 'Duplicate destination ' + selector);
  seenTargets.add(selector);
  const [tab,view,sub,tree] = route.split('/');
  const page = route === '!' ? html.split('<main')[0] : pageHtml(routes.page(sheetPaths[sub?.match(/^v14(\d\d)Btn$/)?.[1]] || tab));
  check(page && (!view || page.includes('data-view="' + view + '"')) &&
    (!sub || page.includes('id="' + sub + '"')) && (!tree || source.includes('data-tree="' + tree + '"')), 'Search route ' + route);
  const group = selector.match(/^\[data-lg-group=(\w+)\]$/);
  if (group) {
    const category = {lgSubBtnMapsCore:'maps_core', lgSubBtnLeagues:'leagues', lgSubBtnEndgame:'endgame'}[sub];
    const inCatalog = groupSource.includes('new("' + group[1] + '", "' + category + '"');
    const inVirtual = new RegExp('\\b' + group[1] + ':\\s*\\{[\\s\\S]{0,220}virtual:\\s*true[\\s\\S]{0,120}subtab:\\s*\'' + category + '\'').test(hubMirrorsSource);
    check((inCatalog || inVirtual) &&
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
  check(items.filter(x => x.kind === 'tab').length === 12, 'Search tab count');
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
                    'SKIP_CAMPAIGN_I18N','fastCampaignLabels','AFF_I18N','CADIRO_I18N','MIRAGE_I18N','DROP_FEED_I18N','DF_VIEW_I18N','DEATH_RECAP_I18N','V14_I18N','V14_PROG_I18N','V14_FORMULAS_I18N','V14_GUARD_I18N','V14_AILMENTS_I18N','V14_RECOVERY_I18N','V14_MODULES_I18N','V14_SETTLERS_I18N','V14_WAVES_I18N','V14_SANCTUM_I18N','V14_ENCOUNTERS_I18N','V14_TEMPEST_I18N','V14_KIRAC_I18N','V14_SHRINES_I18N','V14_FAVOURED_I18N','V14_LIMITS_I18N','V14_BACKUPS_I18N','V14_SCHEDULE_I18N','labels','sources','bosses'])
  check(Boolean(dictionaries[name]), 'Missing locale dictionary ' + name);
for (const key of values(html, /data-sim-text="([^"]+)"/g))
  check(Boolean(dictionaries.labels?.[key]), 'Missing simulation label ' + key);
check(Object.keys(dictionaries.sources || {}).length === 15, 'Missing loot simulation source');
for (const [group, names] of Object.entries(views)) {
  const section = pageHtml(routes.page(group));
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
for (const key of values(html, /data-mr-i18n="([^"]+)"/g)) check(dictionaries.MIRAGE_I18N.ru[key], 'Missing Mirage label ' + key);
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
const guestShell = read('js/portal-shell.js');
const guestViews = read('js/portal-views.js');
for (const name of ['portal-shell','portal-views']) {
  check(guestHtml.includes('src="/js/' + name + '.js"'), 'Guest import ' + name);
  const code = read('js/' + name + '.js');
  check(!/\b(?:innerHTML|outerHTML|insertAdjacentHTML|POST|PUT|PATCH|DELETE)\b|\/api\/(?!portal\/)/.test(code),
    name + ' uses read-only public DTOs and DOM nodes');
}
check(guestHtml.includes('data-layout="eclipse"') && guestHtml.includes('href="/portal.css"')
  && guestShell.includes("'bs_portal_layout'") && guestShell.includes('bsStorage.set(key, picker.value)')
  && guestViews.includes('bs_portal_unique_favourites'), 'Independent guest preferences');
for (const [file, code, name] of [['shell', guestShell, 'labels'], ['views', guestViews, 'words']]) {
  const literals = code.match(new RegExp('const ' + name + ' = (\\{[\\s\\S]*?^  \\});', 'm'));
  const localized = vm.runInNewContext('(' + literals[1] + ')');
  compareTranslations('portal.' + file, localized.ru, localized.en);
  check(!/[а-яё]/i.test(JSON.stringify(localized.en)), 'Guest English strings in ' + file);
}
for (const name of ['pTabs','pSections','pLayout','pLayoutIcon','pOnline','pContent','pBrand']) {
  check(guestIds.includes(name) && (portal + guestShell).includes("$('" + name + "')"), 'Guest shell target ' + name);
}
for (const ref of values(guestHtml, /(?:href="|url\()#([\w-]+)/g)) {
  if (ref !== 'home') check(guestIds.includes(ref), 'Unresolved SVG reference ' + ref);
}
const guestModules = ['studio-dom', 'studio-ui', 'studio-sprites', 'portal-shell', 'portal-views'];
function loadGuestModules(context) {
  context.document.documentElement.dataset = { layout: 'eclipse', surface: 'portal' };
  context.document.createElementNS = (_, tag) => context.document.createElement(tag);
  context.setInterval = () => 1;
  context.clearInterval = () => {};
  for (const name of guestModules)
    vm.runInContext(read('js/' + name + '.js'), context, { filename: name + '.js' });
}


for (const id of ['pFind','jumpQuery','jumpTitle','jumpClose','studioJump','jumpList'])
  check(guestIds.includes(id) && portal.includes("$('" + id + "')"), 'Portal navigation ' + id);
check(portal.includes("event.code !== 'KeyK'") && portal.includes('portalTabs(lang') && portal.includes('/bs_stats'), 'Guest shortcut');
const core = scripts.get('js/tab-core.js');
check(guestHtml.includes('/js/tab-core.js') && guestHtml.includes('/js/cosmetics-ru.js'), 'Shared portal scripts');
check(portal.includes("['core', d.tabCore") && portal.includes('corePanel(') && scripts.get('js/app.js').includes("corePanel($('panelCore')"), 'Both compatibility mounts');
for (const route of ['overview', 'check-build']) check(core.includes('/api/core-status/' + route), 'Missing ' + route);
for (const verdict of ['works', 'partial', 'missing', 'broken', 'unknown', 'unverified_unique'])
  check(dictionaries.CORE_I18N.ru[verdict], 'Missing verdict ' + verdict);
check(portal.includes('data-player-view') && portal.includes("let activeTab = 'home'") &&
  !guestIds.includes('pBtnCopyPatch'), 'Guest default and player views');
const pt = vm.runInNewContext('(' + portal.match(/const PT = (\{[\s\S]*?^  \});/m)[1] + ')');
const tracker = portal.slice(portal.indexOf('function collectionProgress'), portal.indexOf('function fetchPortalChallenges'));
check(tracker.includes("get('accounts')") && tracker.includes("get('tracker?view=collection") &&
  tracker.includes("request('/api/portal/cosmetics/'") && tracker.includes('slice((page - 1) * size, page * size)') &&
  !/\b(?:POST|PUT|PATCH|DELETE)\b|\/api\/cosmetics|account\/action|grant|revoke|reset|unlockAll|<form|checkbox/i.test(tracker),
  'Read-only paged MTX tracker');
check(tracker.includes("dataset: { refresh: '' }") && tracker.includes("dataset: { prev: '' }") && tracker.includes("dataset: { next: '' }"), 'Guest MTX controls');
check(!/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(tracker), 'P3.1 pure DOM in guest portal MTX tracker');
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
    read('js/tab-challenges.js').includes("let chSubTab = 'ladder'"), 'Ladder first and 12 admin tabs ' + language);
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
const dfView = scripts.get('js/drop-feed-view.js');
const dfAdmin = scripts.get('js/drop-feed.js');
const webServerCs = read('../Server/WebEditorServer.cs');
check(dfView && read('portal.html').includes('/js/drop-feed-view.js') && html.includes('/js/drop-feed-view.js'),
  'P2B shared drop-feed-view.js imported on both admin and portal');
check(webServerCs.includes('"/js/drop-feed-view.js"'),
  'P2B WebEditorServer.cs whitelists /js/drop-feed-view.js for guest portal 7076');
check(!/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test([dfView, dfAdmin, dfpBody].join('\n')),
  'P2B pure DOM on admin, portal, and shared drop feed view');
for (const tone of ['mirror','t0','t1','unique','uber','boss','foil','card','sixlink','gem','idol','reliquary','foulborn','fractured','synth','corrupt','league','scarab','currency','rare','mtx']) {
  check(read('styles.css').includes('.df-entry.df-tone-' + tone), 'P2B missing CSS tone .df-tone-' + tone);
}
{
  const dfv = vm.runInNewContext(dfView + '\ndropFeedView');
  check(dfv.resolveVisualTone({ category: 'currency', itemName: 'Mirror of Kalandra' }) === 'mirror'
    && dfv.resolveVisualTone({ category: 'currency', itemName: 'Divine Orb' }) === 'currency'
    && dfv.resolveVisualTone({ category: 'unique', itemName: 'Mageblood', tier: 'T0' }) === 't0'
    && dfv.resolveVisualTone({ category: 'boss_unique', itemName: "Watcher's Eye" }) === 'boss'
    && dfv.resolveVisualTone({ category: 'uber_unique', itemName: 'Nimis' }) === 'uber'
    && dfv.resolveVisualTone({ category: 'awakened_foil', itemName: 'Mageblood', foil: true }) === 'foil'
    && dfv.resolveVisualTone({ category: 'six_link', itemName: 'Vaal Regalia', links: 6 }) === 'sixlink'
    && dfv.resolveVisualTone({ category: 'card', itemName: 'The Doctor' }) === 'card'
    && dfv.resolveVisualTone({ category: 'card', itemName: 'The Apothecary' }) === 'mirror'
    && dfv.resolveVisualTone({ category: 'idol', itemName: 'Conqueror Idol' }) === 'idol'
    && dfv.resolveVisualTone({ category: 'mtx', itemName: 'Celestial Cat Pet' }) === 'mtx',
    'P2B resolveVisualTone distinguishes Mirror/Jackpot vs Divine, T0, Boss, Uber, Foil, 6L, Card, Idol, MTX');
}
const dfpMatch = dfpBody.match(/const DFP_I18N = (\{[\s\S]*?^  \});/m);
check(Boolean(dfpMatch), 'drop-feed-portal.js missing DFP_I18N');
if (dfpMatch) {
  const dfpDict = vm.runInNewContext('(' + dfpMatch[1] + ')');
  compareTranslations('dropFeedPortal', dfpDict.ru, dfpDict.en);
}
const drpBody = read('js/death-recap-portal.js');
const drView = scripts.get('js/death-recap-view.js');
const drAdmin = scripts.get('js/death-recap.js');
check(drView && read('portal.html').includes('/js/death-recap-view.js'), 'Shared death recap renderer on both ports');
check(!/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test([drView, drAdmin, drpBody].join('\n')),
  'P2A pure DOM on admin, portal and shared death cards');
check(!/#[0-9a-f]{3,8}\b/i.test(read('styles.css').replace(/:root\s*\{[^}]*\}/g, '')), 'No hex outside :root');
const drLabels = dictionaries.DR_VIEW_I18N;
exact(Object.keys(drLabels.en.groups), ['debuff','curse','flask','defence','aura','charge','golem','other'], 'P2A groups');
exact(Object.keys(dictionaries.DEATH_RECAP_I18N.en.levels), ['summary','combat','full'], 'P2A portal levels');
for (const key of Object.keys(drLabels.en.groups)) check(read('styles.css').includes('.dr-group-' + key + ' '), 'P2A color ' + key);
for (const field of ['incoming', 'taken', 'damage', 'preTick', 'overcap', 'skillNameRu', 'armourPdrEstimate', 'spellSuppressionEffect'])
  check(drView.includes('.' + field), 'P2A missing ' + field);
for (const key of ['earlier', 'collapse', 'fatal', 'stone', 'total', 'seconds', 'missing', 'mixed', 'untracked', 'estimateTag', 'absent', 'caps', 'maxMod', 'fold', 'expand', 'last', 'reflectBadge', 'mechanic'])
  check(key in drLabels.en && !/[а-яё]/i.test(String(drLabels.en[key])), 'P2A.1 timeline translation ' + key);
check(drView.includes("attackStyle === 'Reflect'") && drView.includes('d.reflectBadge'), 'Core sync DeathRecap Reflect badge wiring');
check(drView.includes("attackStyle === 'Mechanic'") && drView.includes('d.mechanic')
  && drView.includes("Reflected Ignite (") && drView.includes("Reflected Bleed (") && drView.includes("Reflected Poison ("),
  'Core sync v0.11.0 DeathRecap Mechanic badge and reflected DoT labels');
check(dictionaries.FAUSTUS_I18N.en.goldFeeHlp.includes('0 = free') && dictionaries.FAUSTUS_I18N.ru.goldFeeHlp.includes('0 = бесплатно'),
  'Core sync Faustus free gold fee (0) help text in RU/EN');
check(drView.includes('dr-dot-amount') && drView.includes('dr-fatal') && drView.includes('dr-earlier')
  && drView.includes('seconds.toFixed(2)') && drView.includes('num(b.total)'), 'P2A.1 timeline and breakdown');
check(drView.includes('dotRunLength') && drView.includes('dr-run-toggle') && !drView.includes('colSpan: 3')
  && drView.includes('dr-estimate-note') && drView.includes('dr-map'), 'P2A.2 DoT series, stages, estimate and map');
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
  check(ids.has('chSubBtnSpectres') && html.includes('data-sub="spectres"') &&
    scripts.get('js/spectres.js')?.includes('X-BS-Spectres') && !read('portal.html').includes('/js/spectres.js'),
    'P6.10a admin-only spectre library');
  const inspector = vm.runInNewContext(scripts.get('js/studio-dom.js') + '\n' + scripts.get('js/character-stats.js') +
    '\nopts => String(renderPlayerInspector(opts, bsDom.html))');
  for (const language of ['ru', 'en']) {
    const show = (snapId, requestedSnapshot) => inspector({
      language, charName: 'Hero', snapId,
      inspectData: { requestedSnapshot, build: { name: 'Hero', level: 80 },
        spectres: [{ name: '<Sentinel>', hp: 99, es: 0, resistances: { chaos: -15 }, dps: null,
          estimated: true, variety: 'PRIVATE', modifiers: ['PRIVATE'], abilities: [{ name: 'PRIVATE' }] }] }
    });
    const live = show('live', 'live');
    check(live.includes('&lt;Sentinel&gt;') && live.includes('-15%') && live.includes('<dd>0</dd>') &&
      live.includes(language === 'ru' ? 'Расчётный DPS · Неизвестно' : 'Estimated DPS · Unknown') &&
      !live.includes('PRIVATE') && !live.includes('<Sentinel>') && (language !== 'en' || !/[а-яё]/i.test(live)),
      'P6.10a public spectres use the allowlist, escaped names, estimates and explicit unknowns ' + language);
    check(!show('day1', 'live').includes('Sentinel') && !show('live', 'day1').includes('Sentinel'),
      'P6.10a no live spectres in historical snapshots ' + language);
  }
  check(read('portal.html').includes('/js/character-stats.js') &&
    read('js/portal.js').includes('renderPlayerInspector({') && read('js/character-stats.js').includes('characterStatsView(inspectData.stats'), 'Guest statistics');
  const render = vm.runInNewContext(scripts.get('js/studio-dom.js') + '\n' + scripts.get('js/character-stats.js') + '\ncharacterStatsHtml');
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
  const patch = vm.runInNewContext(scripts.get('js/studio-dom.js') + '\n' + body + '\npatchNotes');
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
const stripThemeTokenBlocks = css => css.replace(/(?::root|html\[data-theme="[^"]+"\])\s*\{([^}]*)\}/g, (block, body) => {
  const nonVarLines = body.split(/\r?\n/).filter(line => !/^\s*--[a-z0-9_-]+\s*:/i.test(line) && !/^\s*(?:\/\*|\*|$)/.test(line));
  return nonVarLines.join('\n');
});
for (const name of fs.readdirSync(web).filter(f => f.endsWith('.css'))) {
  const rules = stripThemeTokenBlocks(read(name));
  check(!/#[0-9a-f]{3,8}\b/i.test(rules), 'Color outside :root or html[data-theme] tokens in ' + name);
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
check(builderJs.includes('ib-quickstart') && builderJs.includes('data-quick-base') && builderJs.includes('ib-tier-chip') && builderJs.includes('data-base-variant') && builderJs.includes('window.bsSprites.frame(art,') && scripts.get('js/studio-sprites.js').includes('/api/portal/icon?art='), 'tab-builder.js must render quickstart, icons, and grouped map tiers');
const itemRulesJs = scripts.get('js/item-rules.js');
check(!/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(builderJs + itemRulesJs) &&
  !/#[0-9a-fA-F]{3,8}\b/.test(read('item-rules.css')) && itemRulesJs.includes('window.bsSprites.frame') &&
  builderJs.includes('previewId') && itemRulesJs.includes('#server/tools/builder') &&
  !portal.includes('/api/admin/item-rules') && !read('portal.html').includes('item-rules.js'),
  'P6.5a pure DOM, tokens, private Builder and settings');
const harvestEditor = scripts.get('js/tab-crafting.js').split('const bsHarvestRecipes =')[1]?.split('function syncCraftingDraftFromDom')[0];
const skillCoinEditor = scripts.get('js/v14-currency.js');
check(harvestEditor && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(harvestEditor + skillCoinEditor)
  && harvestEditor.includes('window.bsSprites.frame') && skillCoinEditor.includes('window.bsSprites.frame')
  && harvestEditor.includes('literalElemental') && harvestEditor.includes('meta.defaultPrices')
  && skillCoinEditor.includes('enableSkillCoinReroll') && html.includes('id="cHarvestRecipes"')
  && !read('portal.html').includes('id="cHarvestRecipes"'), 'P6.5b pure DOM, coin and Lifeforce sprites, existing admin sheets');
const uniquesJs = scripts.get('js/tab-uniques.js');
check(uniquesJs.includes("$('uEdIcon').replaceChildren(window.bsSprites.frame(art, { kind: 'unique', size: 36 }))")
  && scripts.get('js/studio-sprites.js').includes('img.width = img.height = size;') && uniquesJs.includes('selectUnique(first.key)'), 'tab-uniques.js must auto-select first unique and render 36x36 icon');
const cosmJs = scripts.get('js/tab-cosmetics.js');
check(cosmJs.includes('cosm-chance-card') && cosmJs.includes('is-rar-'), 'tab-cosmetics.js must render rarity-colored chances cards');
check(appJs.includes('lp-modal') && appJs.includes('lp-card') && appJs.includes('lp-empty') && appJs.includes('lpNewName') && appJs.includes('bs-chg-ico'), 'app.js must render League Profiles cards and 20x20 Change Navigator icons');
// Package 4 regression guards (Loot tab complete redesign: compact live summary, 2-col cards, 28x28 icons, 32x32 catalog table, Exciting & Generator polish)
const lootSection = pageHtml('loot');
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
const targeted = scripts.get('js/targeted-drops.js');
check(targeted && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML|fetch)\b|#[a-f0-9]{3,8}\b/i.test(targeted)
  && targeted.includes('bsSprites.frame(') && targeted.includes('X-BS-Targeted-Drops')
  && !read('portal.html').includes('targeted-drops.js') && !portal.includes('/api/admin/targeted-drops'),
  'P6.6b targeted rewards are private and use shared art, DOM and HTTP helpers');
for (const id of ['bsDropBosses', 'bsDropBlight', 'bsDropShipping'])
  check((ids.has(id) || dynamic.has(id)) && !read('portal.html').includes(id), 'P6.6b admin-only editor ' + id);
const excDrops = scripts.get('js/exciting-drops.js');
check(excDrops && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML|fetch)\b|#[a-f0-9]{3,8}\b/i.test(excDrops)
  && excDrops.includes('bsSprites.frame(') && excJs.includes('...excDropRules.collect()') && excJs.includes('excDropRules.fill(cfg)')
  && !read('portal.html').includes('exciting-drops.js'), 'P6.6a private Exciting rules use shared DOM, art and draft');
for (const group of ['AscendantJewels', 'EmpoweredGems', 'Jackpot', 'Symbiotic'])
  check(ids.has('exc' + group) && excDrops.includes("group: '" + group + "'"), 'P6.6a rule card ' + group);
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
  check(rawAdminHtml.includes('<div id="groupGems" data-domain="gems" class="bs-page hidden">') && rawAdminHtml.includes('<button class="tab" data-tab="balance" id="tabBtnBalance"'), '#groupGems must start hidden and #tabBtnGems without initial active');
  check(stylesCss.includes('html.bs-booting body') && stylesCss.includes('main > section[data-page] > .route-nav') && stylesCss.includes('--bs-hdr-h'), 'styles.css must define boot guard and sticky view-switch using --bs-hdr-h');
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

  // 1) Partial QoL section save/reset preserves unrelated drafts (and Loot excludes QoL drop sections)
  const qolJs = scripts.get('js/qol-convenience.js');
  check(navJs.includes('function patchBaseline') && navJs.includes('patchBaseline,'), 'navigation.js must expose studioNav.patchBaseline');
  check(lootJs.includes("studioNav.patchBaseline('qol'") && lootJs.includes('commitLootSectionBaseline') && !lootJs.includes('fullStackDrops: collectFullStackConfig()'),
    'tab-loot.js must delegate QoL drop sections to qol baseline and exclude them from collectLootConfig');
  check(qolJs.includes("studioNav.register('qol'") && qolJs.includes('X-BS-Skip-Revision'),
    'qol-convenience.js must register unified qol studioNav handler with X-BS-Skip-Revision');
  {
    let mockQolState = { convenience: { autoLevelGems: false }, smartIdentify: { enabled: false }, fullStackDrops: { chance: 0 }, antiClutter: { merge: false } };
    const navCtx = vm.createContext({
      lang: 'ru',
      lootItemDrafts: new Map(), lootUniqueDrafts: new Map(), bossEditor: { dirty: 0 },
      gambaRowDrafts: {}, idolModDrafts: new Map(),
      collectQolConfig: () => mockQolState,
      document: { querySelectorAll: () => [], querySelector: () => ({ dataset: { tab: 'campaign', open: 'qol' } }) },
      $: id => id === 'bsUnsavedBar' ? { classList: { toggle() {} }, setAttribute() {}, removeAttribute() {}, contains: () => false } : { textContent: '', classList: { toggle() {}, contains: () => false }, setAttribute() {} },
      window: { scrollTo() {} },
      requestAnimationFrame: () => 0, cancelAnimationFrame() {},
      performance: {}
    });
    vm.runInContext(scripts.get('js/routes.js') + '\n' + navJs, navCtx);
    vm.runInContext("studioNav.baseline('qol')", navCtx);
    mockQolState = { convenience: { autoLevelGems: true }, smartIdentify: { enabled: true }, fullStackDrops: { chance: 0 }, antiClutter: { merge: false } };
    check(vm.runInContext("studioNav.dirtyCount('qol')", navCtx) === 2, 'Two edited QoL sections must produce dirtyCount 2');
    vm.runInContext("studioNav.patchBaseline('qol', { smartIdentify: { enabled: true } })", navCtx);
    check(vm.runInContext("studioNav.dirtyCount('qol')", navCtx) === 1, 'Saving Smart Identify must preserve remaining Convenience draft count = 1');
    vm.runInContext("studioNav.patchBaseline('qol', { fullStackDrops: { chance: 0 } })", navCtx);
    check(vm.runInContext("studioNav.dirtyCount('qol')", navCtx) === 1, 'Saving unchanged Full Stack Drops must not reset Convenience draft count');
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
  check(portal.includes("retry.id = 'btnPortalRetry'") && portal.includes("retry.dataset.portalRetry = '1'") &&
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
  check(ids.has('qolQuickAnchors') && !ids.has('lootQuickAnchors') && !ids.has('accessQuickAnchors') && appJs.includes('btnLpJumpHistory'),
    'Quick anchor navigation for QoL cards must exist; redundant Loot and Access quick-jump strips removed');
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

  // Hotfix regression guards: granular Chest IIQ subcategories + Quick Start guide modal
  check(lootJs.includes('lSmugglersCacheQty') && lootJs.includes('lHeistChestQty') && lootJs.includes('lLeagueChestQty')
    && lootJs.includes('smugglersCacheMultiplier') && lootJs.includes('heistChestMultiplier') && lootJs.includes('leagueChestMultiplier'),
    'tab-loot.js must expose Smuggler\'s Cache, Heist, and League chest IIQ controls');
  const guideJs = scripts.get('js/guide.js');
  check(Boolean(guideJs) && Boolean(dictionaries.GUIDE_I18N)
    && ids.has('btnQuickGuide') && ids.has('guideModal') && ids.has('bsFirstVisitBanner')
    && guideJs.includes("GUIDE_SEEN_KEY = 'bs_guide_seen'") && guideJs.includes('bsStorage.get(GUIDE_SEEN_KEY)')
    && guideJs.includes('openGuideModal') && guideJs.includes('closeGuideModal'),
    'Quick Start guide modal must be wired with GUIDE_I18N, bsStorage persistence, and header/banner controls');
  for (const key of pages) {
    check(guideJs.includes(`tab: '${key}'`), 'guide.js Quick Start map must link to top-level tab ' + key);
  }
  check(!/15 вкл|15 tab|Назад к настройкам|Back to settings|кнопк[уаи]\s+«?Ещё/i.test(guideJs + '\n' + overview),
    'guide.js and README.md must not mention legacy 15-tab menu or More/Back to settings');
  for (const [, englishTitle] of Object.values(routes.titles)) {
    check(overview.includes(`**${englishTitle}**`), 'README.md must document top-level section ' + englishTitle);
  }
  check(overview.includes('#combat/guard') && overview.includes('#balance/trees/seeds') && overview.includes('#server/backups'),
    'README.md must document canonical v1.4 routes and legacy alias transitions');
  check(!/body\.bs-compact|data-density="compact"|\.bs-density-/i.test(stylesCss + '\n' + read('trees.css')),
    'Compact density mode must be completely removed from styles.css and trees.css');
  {
    const flCs = read('../Server/FormulaLabEngine.cs');
    const anchorBlock = flCs.slice(flCs.indexOf('EditableFieldAnchors'), flCs.indexOf('sealed record CatalogMetaCache'));
    const anchors = [...anchorBlock.matchAll(/\["([^"]+)"\]\s*=\s*"([^"]+)"/g)].map(m => [m[1], m[2]]);
    const knownDomIds = new Set(ids);
    for (const [fname, prefix] of [
      ['js/v14-guard.js', 'v1406'], ['js/v14-ailments.js', 'v1407'], ['js/v14-recovery.js', 'v1408'],
      ['js/v14-charges.js', 'v1409'], ['js/v14-flasks.js', 'v1410'], ['js/v14-skills.js', 'v1411'],
      ['js/v14-party.js', 'v1422'], ['js/v14-sockets.js', 'v1420'], ['js/v14-sanctum.js', 'v1417'],
      ['js/v14-encounters.js', 'v1418'], ['js/v14-mercenaries.js', 'v1439'],
    ]) {
      const txt = scripts.get(fname) || '';
      for (const m of txt.matchAll(/i18n:\s*'([^']+)'/g)) {
        knownDomIds.add(prefix + '_f_' + m[1]);
        knownDomIds.add(prefix + '_' + m[1] + '_shift');
        knownDomIds.add(prefix + '_' + m[1] + '_cap');
      }
      for (const m of txt.matchAll(/\b(?:id|inputId):\s*'([^']+)'/g)) knownDomIds.add(m[1]);
      for (const m of txt.matchAll(/\.id\s*=\s*'([^']+)'/g)) knownDomIds.add(m[1]);
    }
    const brokenAnchors = anchors.filter(([, domId]) => !knownDomIds.has(domId));
    check(anchors.length === 137 && brokenAnchors.length === 0,
      'All 137 FormulaLabEngine EditableFieldAnchors must resolve to live Web DOM IDs (missing: ' + brokenAnchors.map(x => x.join('->')).join(', ') + ')');
  }

  // Wave 2: bsSync bridge load order, guest portal isolation, and classic-script cleanliness
  const syncIdx = files.indexOf('js/sync-bridge.js');
  const navIdx = files.indexOf('js/navigation.js');
  const treesIdx = files.indexOf('js/tab-trees.js');
  const hubMirrorsIdx = files.indexOf('js/leagues-hub-mirrors.js');
  const leaguesIdx = files.indexOf('js/tab-leagues.js');
  check(syncIdx >= 0 && navIdx > syncIdx && treesIdx > syncIdx, 'index.html must load js/sync-bridge.js strictly before js/tab-trees.js and js/navigation.js');
  check(!rawGuestHtml.includes('sync-bridge.js'), 'portal.html (7076) must NOT load sync-bridge.js');
  check(!scripts.get('js/sync-bridge.js').includes('fetch('), 'sync-bridge.js must never call fetch() directly');

  // Wave 3: Unified League Hub & live two-way mirrors static guards
  check(hubMirrorsIdx >= 0 && leaguesIdx > hubMirrorsIdx, 'index.html must load js/leagues-hub-mirrors.js strictly before js/tab-leagues.js');
  check(!rawGuestHtml.includes('leagues-hub-mirrors.js'), 'portal.html (7076) must NOT load leagues-hub-mirrors.js');
  const mirrorsJs = scripts.get('js/leagues-hub-mirrors.js');
  check(Boolean(dictionaries.LEAGUES_HUB_I18N), 'Missing LEAGUES_HUB_I18N dictionary');
  check(mirrorsJs.includes('data-sync-domain') && mirrorsJs.includes('data-sync-field')
    && mirrorsJs.includes('lg-breach-tree-mirror') && !mirrorsJs.includes('tree-breach')
    && !/\bid=["'](?:aff-|cHarvest|cSynth|labOrb|cf[A-Z]|gValdo|dc[A-Z])/.test(mirrorsJs),
    'leagues-hub-mirrors.js must use data-sync-domain/field and never duplicate native panel IDs or .tree-breach');
  const treesCanvasJs = scripts.get('js/trees-canvas.js');
  const tabTreesJs = scripts.get('js/tab-trees.js');
  const tabLeaguesJs = scripts.get('js/tab-leagues.js');
  check(treesCanvasJs.includes('embedded = false') && treesCanvasJs.includes('is-embedded') && treesCanvasJs.includes('tree-wheel-hint'),
    'trees-canvas.js must support embedded mode with .is-embedded and scroll-wheel guard');
  check(tabTreesJs.includes('window.mountEmbeddedBreachTree') && tabTreesJs.includes("'nodes-saved'"),
    'tab-trees.js must export mountEmbeddedBreachTree and notify bsSync with nodes-saved');
  check(mirrorsJs.includes('lg-breach-graph-host') && mirrorsJs.includes('unmountEmbeddedBreachTree')
    && mirrorsJs.includes('syncBreachTreeMirrorInPlace')
    && tabLeaguesJs.includes('unmountEmbeddedBreachTree') && tabLeaguesJs.includes('syncBreachTreeMirrorInPlace')
    && appJs.includes('unmountEmbeddedBreachTree'),
    'Leagues Hub and app.js must wire embedded Breach graph mount, in-place sync, and 4-point unmount');
  const lgSection = html.split('id="panelLeagues"')[1]?.split('</section>')[0] || '';
  check(!/<section\b/i.test(lgSection) && ids.has('lgSubBtnAll') && ids.has('lgSubBtnChanged')
    && !ids.has('lgOnlyChanged') && !ids.has('lblLgOnlyChanged')
    && ids.has('lgHubOverview') && ids.has('lgHubGrid') && ids.has('lgHubDetail') && ids.has('lgDetailHost'),
    '#panelLeagues must host unified hub containers without duplicate #lgOnlyChanged or nested <section> tags');
  const vaalGroupIdx = groupSource.indexOf('new("vaal_side"');
  const vaalGroupEnd = groupSource.indexOf('new("allflame_embers"', vaalGroupIdx);
  const vaalParamsIdx = groupSource.indexOf('// ==================== VAAL SIDE AREAS ====================');
  const vaalParamsEnd = groupSource.indexOf('// ==================== ALLFLAME EMBERS ====================', vaalParamsIdx);
  check(vaalGroupIdx > 0 && !/Ruthless/i.test(groupSource.slice(vaalGroupIdx, vaalGroupEnd))
    && vaalParamsIdx > 0 && !/Ruthless/i.test(groupSource.slice(vaalParamsIdx, vaalParamsEnd)),
    'Vaal Side Areas description and hints must not mention Ruthless');
  const hubCssIdx = stylesCss.indexOf('/* === UNIFIED LEAGUE HUB & LIVE MIRRORS (TOKEN-ONLY, SCOPED TO #panelLeagues) === */');
  check(hubCssIdx > 0 && !/#[0-9a-fA-F]{3,8}\b/.test(stylesCss.slice(hubCssIdx)), 'Unified League Hub CSS must use only :root tokens');

  // V14-01 Panel Framework static guards: load order, CSS [hidden] & exact 3 classes, guest isolation, zero default fixtures
  const v14Idx = files.indexOf('js/v14.js');
  const gemsIdx = files.indexOf('js/tab-gems.js');
  check(v14Idx > navIdx && v14Idx < gemsIdx, 'index.html must load js/v14.js after js/navigation.js and before tab scripts/initApp');
  check(!rawGuestHtml.includes('v14.js') && !portal.includes('v14.js') && !portal.includes('sync-bridge.js'),
    'portal.html and portal.js (7076) must NOT import v14.js or sync-bridge.js');
  const v14Js = scripts.get('js/v14.js') || '';
  check(Boolean(v14Js) && !v14Js.includes('fetch(') && v14Js.includes('const BS14 =') && v14Js.includes('const V14_I18N ='),
    'js/v14.js must define BS14 and V14_I18N without direct fetch() calls');
  for (const key of ['close', 'enable', 'search', 'preset', 'preview', 'allValues', 'previous', 'next', 'save', 'discard', 'noResults', 'retry']) {
    check(Boolean(dictionaries.V14_I18N?.ru?.[key]) && Boolean(dictionaries.V14_I18N?.en?.[key]), 'V14_I18N missing common term ' + key);
  }
  check(stylesCss.includes('[hidden] {\n  display: none !important;') || /\[hidden\]\s*\{\s*display:\s*none\s*!important;/m.test(stylesCss),
    'styles.css must enforce global [hidden] { display: none !important; }');
  check(!stylesCss.includes('.lg-rule-number button[hidden]') && stylesCss.includes('.lg-rule-number > span:has(button)'),
    'styles.css must remove .lg-rule-number button[hidden] exception and reserve button space via wrapper');
  check(!/ensureBar|data-v14-(bar|menu|back|covered)|backToSettings|Назад к настройкам/.test(html + source + stylesCss),
    'No legacy menu, overlay or return button');
  const v14Classes = [...new Set([...stylesCss.matchAll(/\.v14-[a-z0-9_-]+/gi)].map(m => m[0]))].sort();
  exact(v14Classes, ['.v14-card', '.v14-row', '.v14-tools'], 'styles.css v14 classes');
  const v14CssIdx = stylesCss.indexOf('/* === V14 PANEL FRAMEWORK');
  check(v14CssIdx > 0 && !/#[0-9a-fA-F]{3,8}\b/.test(stylesCss.slice(v14CssIdx)), 'V14 Panel Framework CSS must use only :root tokens');
  check(!ids.has('v1401') && !ids.has('v1401Btn') && !ids.has('v1401Title') && !html.includes('data-v14-bar'),
    'index.html must not contain V14-01 fixture panel DOM or extra default menu buttons');
  check(appJs.includes("bsStorage.getSubtab(ADMIN_SUBTABS_KEY, 'v14:' + tab)") && appJs.includes("bsStorage.setSubtab(ADMIN_SUBTABS_KEY, 'v14:' + tab")
    && appJs.includes('BS14.localize()') && appJs.includes("name.includes(':')"),
    'app.js must wire BS14 route resolution, v14:<tab> persistence, localize(), and history guard');
  check(navJs.includes('BS14.current()') && navJs.includes('studioRoutes.page'),
    'navigation.js must check BS14.current() first and aggregate dirty v14 children on parent tab');
  check(scripts.get('js/quick-search.js').includes('BS14.byButtonId') && scripts.get('js/quick-search.js').includes('v14: v14Entry.key')
    && scripts.get('js/quick-search.js').includes('h2[tabindex]'),
    'quick-search.js must route v14NNBtn via opts.v14 and focus h2[tabindex]');
  check(portal.includes('const portalSubViews = new Map()') && portal.includes('registerPortalSubView')
    && portal.includes("'v14:' + target") && portal.includes('bsView(viewKey, renew)'),
    'portal.js must implement static local subview navigation with bs_portal_subtabs and viewKey abort signal');
}

async function runBsSyncVmTests() {
  const syncJs = scripts.get('js/sync-bridge.js');
  const navJs = scripts.get('js/navigation.js');
  const hubMirrorsJs = scripts.get('js/leagues-hub-mirrors.js');
  const leaguesJs = scripts.get('js/tab-leagues.js');
  const affJs = scripts.get('js/tab-affliction.js');
  const treesJs = scripts.get('js/tab-trees.js');
  const craftJs = scripts.get('js/tab-crafting.js');
  const diffJs = scripts.get('js/tab-difficulty.js');
  const labOrbJs = scripts.get('js/lab-enchant-orb.js');
  const cadiroJs = scripts.get('js/tab-cadiro.js');
  const mirageJs = scripts.get('js/tab-mirage.js');
  const gambaJs = scripts.get('js/tab-gamba.js');

  const makeEl = (tag = 'div', extra = {}) => {
    const classes = new Set();
    const attrs = new Map();
    const listeners = new Map();
    const el = {
      tagName: tag.toUpperCase(),
      value: '',
      valueAsNumber: NaN,
      checked: false,
      disabled: false,
      inert: false,
      hidden: false,
      textContent: '',
      innerHTML: '',
      dataset: {},
      elements: {},
      isConnected: true,
      children: [],
      classList: {
        toggle(c, on) { if (on === undefined) { if (classes.has(c)) classes.delete(c); else classes.add(c); } else if (on) classes.add(c); else classes.delete(c); },
        add(c) { classes.add(c); },
        remove(c) { classes.delete(c); },
        contains(c) { return classes.has(c); }
      },
      setAttribute(k, v) { attrs.set(k, String(v)); },
      getAttribute(k) { return attrs.get(k) ?? null; },
      removeAttribute(k) { attrs.delete(k); },
      addEventListener(ev, fn) { if (!listeners.has(ev)) listeners.set(ev, []); listeners.get(ev).push(fn); },
      dispatch(ev, target) { for (const fn of listeners.get(ev) || []) fn({ type: ev, target: target || el, preventDefault() {} }); },
      querySelector: () => null,
      querySelectorAll: () => [],
      closest: () => null,
      contains: () => false,
      append(...nodes) { el.children.push(...nodes); },
      ...extra
    };
    return el;
  };

  // Build mock DOM elements for all 5 domains + unsaved bar
  const domById = new Map();
  const getOrMake = (id, tag = 'div', extra = {}) => {
    if (!domById.has(id)) domById.set(id, makeEl(tag, { id, ...extra }));
    return domById.get(id);
  };
  const unsavedBar = getOrMake('bsUnsavedBar');
  const unsavedCount = getOrMake('bsUnsavedCount');
  getOrMake('btnUnsavedSave', 'button');
  getOrMake('btnUnsavedDiscard', 'button');
  getOrMake('lgEnabled', 'input', { type: 'checkbox' });
  getOrMake('lgNonAtlas', 'input', { type: 'checkbox' });
  getOrMake('lgActiveBadge', 'span');
  getOrMake('lgMasterHint', 'span');
  getOrMake('panelLeagues', 'section', { querySelectorAll: () => [] });

  // 27 Affliction inputs matching index.html
  const affInputs = [...html.split('id="panelAffliction"')[1].split('</section>')[0].matchAll(/<input[^>]*name="(\w+)"/g)]
    .map(([, name]) => {
      const isNum = /Rate|Chance|Level|Weight/.test(name);
      const inp = makeEl('input', { name, type: isNum ? 'number' : 'checkbox', checked: false, value: '0', valueAsNumber: 0 });
      domById.set('aff-' + name, inp);
      return inp;
    });
  getOrMake('affStatus', 'span');
  getOrMake('affConflict', 'div');
  getOrMake('affRoomShares', 'span');
  getOrMake('affSave', 'button');
  getOrMake('affReset', 'button');
  getOrMake('affRefresh', 'button');
  const panelAff = getOrMake('panelAffliction', 'section', {
    querySelectorAll: sel => sel.includes('input') ? affInputs : []
  });

  // Crafting inputs matching fillCraftingFormFromDraft() / readCraftingFormIntoDraft()
  const craftChkIds = ['cVaalEnabled','cVaalDrops','cVGmGuarLvl','cVGmGuarQual','cVGmGuarVaal','cSynthEnabled','cSynthAllowUniques','cSynthKeepAffixes','cSynthAllowReroll','cPoolsEnabled','cBenchEnabled','cBenchUnlockAll','cHarvestEnabled','cHarvestAugment','cHarvestRemove','cHarvestRemoveAdd','cHarvestKeepPreSuf','cHarvestAllowInfluenced','cHarvestRespectMetamods'];
  const craftNumIds = ['cVEqNone','cVEqWhite','cVEqImp','cVEqBrick','cVJwNone','cVJwImp','cVJwBrick','cVJwUniq','cVGmNone','cVGmLvl','cVGmQual','cVGmVaal','cVGmLvlUp','cVGmQualUp','cVDcTwo','cVDcWhite','cVDcRare','cVDcDestroy','cSynthMinAreaLvl','cSynthUniqueChancePct','cSynthRerollCost','cSSrcNormal','cSSrcMagic','cSSrcRare','cSSrcUnique','cSSrcMapBoss','cSSrcSynthBoss','cSSrcChest','cSSrcStrongbox','cSCnt1','cSCnt2','cSCnt3','cPoolsInfMult','cPoolsDelveMult','cPoolsHighMult','cPoolsHighLvl','cBenchRollMult','cHarvestCostMult','cHarvestCostMultRange'];
  for (const id of craftChkIds) getOrMake(id, 'input', { type: 'checkbox' });
  const craftNumEls = craftNumIds.map(id => {
    const inp = getOrMake(id, 'input', { type: 'number', value: '0', valueAsNumber: 0 });
    Object.defineProperty(inp, 'value', {
      get() { return this._val; },
      set(v) { this._val = String(v); this.valueAsNumber = Number(v); }
    });
    inp._val = '0';
    return inp;
  });
  getOrMake('cSynthRerollCur', 'select', { value: 'Metadata/Items/Currency/CurrencyRerollRare' });
  getOrMake('cHarvestCostBadge', 'span');
  const panelCrafting = getOrMake('panelCrafting', 'section', {
    querySelectorAll: sel => sel.includes('input[type="number"]') ? craftNumEls : []
  });
  for (const id of ['btnSaveCraft','btnResetCraft','btnVaalOpenInjector','btnVaalOpenNative','btnVaalQuickCharms','btnSynthOpenInjector','btnPoolsOpenEditor','btnPoolsPresetInf2','btnPoolsPresetT12','cPoolsSearchInput','cPoolsTagFilter','cPoolsPrevPage','cPoolsNextPage','cBenchSearchInput','cBenchPrevPage','cBenchNextPage','cSimMode','cSynthSearchInput','cSynthTagFilter','cSynthPrevPage','cSynthNextPage','btnRunCraftSim','btnCloseCraftModModal','craftModModal','cModSearchInput','cModTagFilter','cModPrevPage','cModNextPage','btnCraftModConfirm'])
    getOrMake(id, 'button');

  // Difficulty mock elements
  getOrMake('panelDifficulty', 'section', { querySelectorAll: () => [] });
  getOrMake('panelCampaign', 'section', { querySelectorAll: () => [] });
  for (const id of ['btnSaveDifficulty','btnResetDifficulty','btnSaveCampaign','btnResetCampaign','dcPaneBase','dcPaneLevels','dcPaneBosses','dcPaneLeagues','dcPaneCampaignWrap','dcPaneCampaign','dcPaneParagon','panelFastCampaign','panelSkipCampaign','dcActiveBadge','campaignActiveBadge','dcMonstersEnabled','dcShowOverlay','dcLeagueCardsGrid'])
    getOrMake(id, 'div');

  // Lab Orb, Cadiro, and Gamba Valdo mock elements
  for (const id of ['labOrbEnabled','labOrbAllowHelmet','labOrbAllowGloves','labOrbAllowBoots','labOrbAllowBelt','labOrbAllowCorrupted','labOrbPreventRepeat','labOrbDropBosses','labOrbDropChests','labOrbAnnounceChat'])
    getOrMake(id, 'input', { type: 'checkbox' });
  for (const id of ['labOrbSkillBias','labOrbBossChancePct','labOrbChestChancePct','labOrbGlobalChancePct'])
    getOrMake(id, 'input', { type: 'number', value: '0', valueAsNumber: 0 });
  getOrMake('labOrbTierMode', 'select', { value: 'eternal' });
  getOrMake('labOrbSettingsBody', 'div');
  for (const id of ['cfCadiroEnabled','cfSpawnGuards','cfGoldChestsEnabled','cfFatedEnabled'])
    getOrMake(id, 'input', { type: 'checkbox' });
  for (const id of ['cfMapSpawnChancePct','cfOffersPerSpawn','cfGoldChestsMin','cfGoldChestsMax','cfGoldChestDropMultiplier','cfPriceMultiplier','cfWeightFated','cfWeightRegular','cfWeightCurrency'])
    getOrMake(id, 'input', { type: 'number', value: '0', valueAsNumber: 0 });
  getOrMake('panelCadiro', 'section', { querySelectorAll: () => [] });
  for (const id of ['cfPreviewError','cfKpiFatedTotal','cfKpiFatedEnabled','cfKpiRegularTotal','cfKpiCurrencyTotal',
    'cfPctFated','cfPctRegular','cfPctCurrency','cfCatBarFated','cfCatBarRegular','cfCatBarCurrency','cfCurrencyPrices','cfFatedBody'])
    getOrMake(id, 'span', { style: {}, replaceChildren() {} });
  for (const id of ['mirageEnabled','mirageGuaranteeOnMaps','mirageEnableFaridunDaemon','mirageApplyLeagueVariants','mirageEnableWishCoins','mirageEnableExtendedWishes','mirageEnableSpecialEncounters'])
    getOrMake(id, 'input', { type: 'checkbox' });
  for (const id of ['mirageBaseChancePct','mirageMinAreaLevel','mirageWishChoicesCount','mirageAstralChainCount','mirageRewardMultiplier','mirageBlackBaryaChance','mirageWishCoinsMult','mirageDjinnVaalMult','mirageHarvestSeedMult','mirageAstrolabeMult','mirageMinGemLevel','mirageZarokhAnomaliesCount','mirageZarokhCacheChancePct','mirageAfarudUniqueMult','mirageSigilWeightBonusPct','mirageRidanBossChancePct'])
    getOrMake(id, 'input', { type: 'number', value: '0', valueAsNumber: 0 });
  getOrMake('panelMirage', 'div', { querySelectorAll: () => [] });
  for (const id of ['gValdoEnabled','gValdoUseLoot'])
    getOrMake(id, 'input', { type: 'checkbox' });
  for (const id of ['gValdoModsMin','gValdoModsMax','gValdoVoidPct','gValdoTierThresh','gValdoTierMult'])
    getOrMake(id, 'input', { type: 'number', value: '0', valueAsNumber: 0 });
  getOrMake('gValdoFoil', 'select', { value: '0' });

  // Server mock state + call logs
  let activeView = 'leagues';
  let badgeRefreshes = 0;
  const toasts = [];
  const postLog = [];
  const postEntries = [];
  let failAfflictionSave = false;
  let serverLeagues = { enabled: false, applyToNonAtlasMaps: false, values: {}, customMapStats: [], wombgifts: { ignoreDropLevel: false, types: {} } };
  let serverAff = { enabled: false, enableTWWT: true, twwtDropWeight: 0.0605, twwtDropChance: 0.02, twwtMinAreaLevel: 80, enableCharms: true, charmDropRate: 0.001, charmMinAreaLevel: 68, charmTwoModifiers: true, excludeInertModifiers: true, huntress: true, wildwoodCommand: false, forestTrials: true, forestOverride: true, forestCampaign: false, forestMinLevel: 68, forestChancePct: 25, globalCharms: true, forestCharmChancePct: 25, enablePrimalist: true, enableWarden: false, enableWarlock: false, allowFreeClassSwitch: true, fixOathOfTheMajiBootsSpeed: true, roomWeightPrimalist: 100, roomWeightWarden: 100, roomWeightWarlock: 100 };
  let serverBreach = { branchPointCaps: {}, globalNodePowerMultiplier: 1, rewardTuning: { enabled: false, rareMinAffixes: 0, rareMaxAffixTier: 0, extraDivineRerolls: 0, rareToUniqueUpgradeChancePct: 0, foulbornChanceOverridePct: -1 } };
  const serverBranches = [0, 1, 2, 3].map(index => ({ index, vanillaCap: 16, nodeCount: 39 }));
  let serverCrafting = {
    vaal: { enabled: false, applyToCorruptedDrops: false, equipment: { noChange: 25, whiteSockets: 25, implicit: 25, brickRare: 25 }, jewels: { noChange: 25, implicit: 25, brickRare: 25, vaalUnique: 25 }, gems: { noChange: 25, levelChange: 25, qualityChange: 25, vaalGem: 25, levelUpChancePct: 50, qualityUpChancePct: 50, guaranteeLevelPlusOne: false, guaranteeQuality23: false, guaranteeVaalGem: false }, doubleCorrupt: { twoImplicits: 25, allWhiteSockets: 25, influencedRare: 25, destroy: 25 }, injectedMods: [], poolOverrides: [] },
    synthesis: { enabled: false, minAreaLevel: 68, allowOnUniques: false, uniqueChancePct: 1, keepRegularAffixes: true, allowSynthRerollCommand: true, rerollCurrencyId: 'Metadata/Items/Currency/CurrencyRerollRare', rerollCurrencyCost: 5, sources: { normalMobPct: 0.05, magicMobPct: 0.15, rareMobPct: 0.6, uniqueMobPct: 2, mapBossPct: 5, synthesisBossPct: 100, chestPct: 0.25, strongboxPct: 1.5 }, weight1Implicit: 70, weight2Implicits: 25, weight3Implicits: 5, injectedMods: [], poolOverrides: [] },
    pools: { enabled: false, influenceWeightMultiplier: 1, delveWeightMultiplier: 1, highTierWeightMultiplier: 1, highTierMinLevel: 72, rules: [] },
    bench: { enabled: false, unlockAllRecipes: false, rollMultiplier: 1, modOverrides: [] },
    classicHarvest: { enabled: false, enableAugment: true, enableRemove: true, enableRemoveAdd: true, enableKeepPrefixesSuffixes: true, allowInfluencedItems: false, costMultiplier: 1, respectMetamods: true }
  };
  let serverDifficulty = {
    monsters: { enabled: false, globalHpMultiplier: 1, globalDamageMultiplier: 1, globalSpeedPct: 0, globalCritChancePct: 0, globalCritMultiPct: 0, physAsExtraFirePct: 0, physAsExtraColdPct: 0, physAsExtraLightningPct: 0, physAsExtraChaosPct: 0, mapExtraProjectiles: 0, showInMapOverlay: true, playerPenalties: { allEleResPenaltyPct: 0, chaosResPenaltyPct: 0, damageTakenPlusPct: 0, recoveryRateMinusPct: 0 }, profiles: {}, density: { mapMagicExtraMods: 0, mapRareExtraMods: 0, mapPackSizePlusPct: 0, mapExtraNormalPacks: 0, mapExtraMagicPacks: 0, mapExtraRarePacks: 0, packDensityMultiplier: 1, packSizeMultiplier: 1, campaignMagicPackChancePct: null, campaignRarePackChancePct: null, mapMagicPackChancePct: null, mapRarePackChancePct: null }, areaLevelRules: [], bossOverrides: {}, leagueMechanics: {} },
    campaign: {}, paragon: {}
  };
  let serverLabOrb = { enabled: false, allowHelmet: true, allowGloves: true, allowBoots: true, allowBelt: true, allowCorrupted: false, tierMode: 'eternal', preventRepeatCurrentEnchant: true, equippedSkillBiasMultiplier: 1, dropFromLabBosses: true, labBossDropChancePct: 100, dropFromLabChests: true, labChestDropChancePct: 20, globalDropChancePct: 0, announceRollInChat: true };
  let serverCadiro = { cadiroEnabled: false, mapSpawnChancePct: 25, offersPerSpawn: 1, spawnGuards: true, perandusGoldChestsEnabled: false, goldChestsMin: 1, goldChestsMax: 3, goldChestDropMultiplier: 1, priceMultiplier: 1, categoryWeightFated: 35, categoryWeightRegularUnique: 45, categoryWeightCurrency: 20, tierWeights: { T0: 1.5, T1: 6, T2: 18, T3: 32, T4: 28, T5: 14.5 }, tierGoldPrices: { T0: 250000, T1: 85000, T2: 30000, T3: 12000, T4: 5000, T5: 2500 }, fatedUniquesEnabled: false, fatedItemOverrides: {} };
  let serverMirage = { enabled: false, baseChancePct: 12, minAreaLevel: 68, guaranteeOnMaps: false, wishChoicesCount: 3, enableFaridunDaemon: true, astralChainCount: 2, rewardMultiplier: 1, applyFaridunLeagueVariants: true, blackBaryaDropChancePct: 15, wishCoinsDropMultiplier: 1, djinnVaalOrbDropMultiplier: 1, harvestSeedDropMultiplier: 1, astrolabeDropMultiplier: 1, enableWishCoins: true, minGemLevelForWishCoin: 1, zarokhAnomaliesCount: 8, zarokhCacheChancePct: 50, afarudUniqueDropMultiplier: 1, enableExtendedWishes: true, sigilWeightBonusPct: 50, enableSpecialEncounters: true, ridanBossChancePct: 100 };
  let serverGamba = { priceByCharacterLevel: false, chance: { baseUniqueChancePct: 0.4, useLootWeights: false, rareUniques: { maxBaseWeight: 0.02, multiplier: 1 } }, ancient: { useLootWeights: false, rareUniques: { maxBaseWeight: 0.02, multiplier: 1 } }, voidborn: { enabled: false, rareUniques: { maxBaseWeight: 0.05, multiplier: 1 } }, stackedDeck: { enabled: false, useLootWeights: false, rareCards: { maxBaseWeight: 100, multiplier: 1 } }, valdo: { enabled: false, useLootWeights: false, mapModsMin: 4, mapModsMax: 7, voidMapChancePct: 25, foilOverride: 0, rareRewards: { maxBaseWeight: 0.05, multiplier: 1 } } };

  let createdBreachForm = null;
  const ctx = vm.createContext({
    lang: 'ru',
    craftingActiveSub: 'vaal',
    ADMIN_SUBTABS_KEY: 'bs_admin_subtabs',
    studioSignal: { addEventListener() {} },
    TREE_I18N: {
      ru: { points: 'Очки', branchNames: ['B0','B1','B2','B3'], nodeCount: 'узл.', power: 'Сила', rewards: 'Награды', rewardFields: ['R0','R1','R2','R3','R4'], off: 'Выкл', rewardNote: 'Note' },
      en: { points: 'Points', branchNames: ['B0','B1','B2','B3'], nodeCount: 'nodes', power: 'Power', rewards: 'Rewards', rewardFields: ['R0','R1','R2','R3','R4'], off: 'Off', rewardNote: 'Note' }
    },
    lootItemDrafts: new Map(), lootUniqueDrafts: new Map(), bossEditor: { dirty: 0 },
    gambaRowDrafts: {}, idolModDrafts: new Map(), gambaSubTab: '', chSubTab: '',
    CSS: { escape: s => String(s) },
    esc: s => String(s ?? ''),
    validNumbers: () => true,
    latestRequest: () => ({ begin: () => () => true, schedule(fn) { fn(); } }),
    bsToast: (msg, tone) => toasts.push({ msg, tone }),
    toast: (msg, tone) => toasts.push({ msg, tone }),
    bsConfirm: async () => true,
    renderStudioChangeBadges: () => { badgeRefreshes++; },
    $: id => domById.get(id) || null,
    scrollTo() {},
    addEventListener() {},
    document: {
      querySelectorAll: () => [],
      querySelector: sel => sel.includes('.tab.active') ? { dataset: { tab: activeView } } : null,
      createElement: tag => {
        const el = makeEl(tag);
        if (tag === 'form') {
          const fieldset = makeEl('fieldset');
          const btn = makeEl('button', { textContent: 'Save' });
          const controls = {
            cap0: makeEl('input', { name: 'cap0', type: 'number', value: '16', valueAsNumber: 16 }),
            cap1: makeEl('input', { name: 'cap1', type: 'number', value: '16', valueAsNumber: 16 }),
            cap2: makeEl('input', { name: 'cap2', type: 'number', value: '16', valueAsNumber: 16 }),
            cap3: makeEl('input', { name: 'cap3', type: 'number', value: '16', valueAsNumber: 16 }),
            power: makeEl('input', { name: 'power', type: 'number', value: '1', valueAsNumber: 1 }),
            enabled: makeEl('input', { name: 'enabled', type: 'checkbox', checked: false }),
            rareMinAffixes: makeEl('select', { name: 'rareMinAffixes', value: '0' }),
            rareMaxAffixTier: makeEl('input', { name: 'rareMaxAffixTier', type: 'number', value: '0', valueAsNumber: 0 }),
            extraDivineRerolls: makeEl('input', { name: 'extraDivineRerolls', type: 'number', value: '0', valueAsNumber: 0 }),
            rareToUniqueUpgradeChancePct: makeEl('input', { name: 'rareToUniqueUpgradeChancePct', type: 'number', value: '0', valueAsNumber: 0 }),
            foulbornChanceOverridePct: makeEl('input', { name: 'foulbornChanceOverridePct', type: 'number', value: '-1', valueAsNumber: -1 })
          };
          el.elements = controls;
          el.querySelector = s => s === 'fieldset' ? fieldset : s === 'button' ? btn : null;
          createdBreachForm = el;
        }
        return el;
      }
    },
    mountTrees: (_host, opts) => {
      // Mount Breach settings form directly to verify 10 inputs + two-way sync
      if (opts.admin?.settings) {
        const host = makeEl('div');
        opts.admin.settings(host, serverBreach, serverBranches,
          ['rareMinAffixes', 'rareMaxAffixTier', 'extraDivineRerolls', 'rareToUniqueUpgradeChancePct', 'foulbornChanceOverridePct'],
          async () => {});
      }
      if (opts.onConfig) opts.onConfig({ breach: JSON.parse(JSON.stringify(serverBreach)) }, { breachBranches: serverBranches });
      return opts;
    },
    apiRequest: async (url, opts) => {
      const method = (opts?.method || 'GET').toUpperCase();
      if (method === 'POST') {
        postLog.push(url);
        postEntries.push({ url, headers: { ...(opts?.headers || {}) } });
      }
      if (url === '/api/leagues/state') {
        return { ok: true, data: { config: JSON.parse(JSON.stringify(serverLeagues)), groups: [{ id: 'breach', subtab: 'leagues', nameRu: 'Breach', nameEn: 'Breach', descRu: '', descEn: '' }], params: [{ key: 'breach_hiveblood', groupId: 'breach', defaultValue: 0, min: 0, max: 500, step: 5, controlType: 'number', nameRu: 'Кровь', nameEn: 'Blood', hintRu: '', hintEn: '' }] } };
      }
      if (url === '/api/leagues/save') {
        serverLeagues = JSON.parse(opts.body);
        return { ok: true, data: { ok: true, state: { config: JSON.parse(JSON.stringify(serverLeagues)), groups: [{ id: 'breach', subtab: 'leagues', nameRu: 'Breach', nameEn: 'Breach', descRu: '', descEn: '' }], params: [{ key: 'breach_hiveblood', groupId: 'breach', defaultValue: 0, min: 0, max: 500, step: 5, controlType: 'number', nameRu: 'Кровь', nameEn: 'Blood', hintRu: '', hintEn: '' }] } } };
      }
      if (url === '/api/affliction/config') return { ok: true, data: { ok: true, originalActive: false, config: { ...serverAff } } };
      if (url === '/api/affliction/save') {
        if (failAfflictionSave) return { ok: false, status: 500, message: 'fail' };
        serverAff = JSON.parse(opts.body);
        return { ok: true, data: { ok: true, originalActive: false, config: { ...serverAff } } };
      }
      if (url === '/api/trees/config') return { ok: true, data: { ok: true, config: { breach: JSON.parse(JSON.stringify(serverBreach)) }, breach: { breachBranches: serverBranches } } };
      if (url.startsWith('/api/trees/breach/save')) {
        serverBreach = JSON.parse(opts.body);
        return { ok: true, data: { ok: true, config: { breach: JSON.parse(JSON.stringify(serverBreach)) } } };
      }
      if (url === '/api/crafting/state') return { ok: true, data: { ok: true, config: JSON.parse(JSON.stringify(serverCrafting)), targetCategories: [] } };
      if (url === '/api/crafting/save') {
        serverCrafting = JSON.parse(opts.body);
        return { ok: true, data: { ok: true, config: JSON.parse(JSON.stringify(serverCrafting)), targetCategories: [] } };
      }
      if (url === '/api/difficulty/state') return { ok: true, data: { ok: true, scopedSave: true, config: JSON.parse(JSON.stringify(serverDifficulty)), leagueMechanicsMeta: [{ key: 'breach', group: 'map', nameRu: 'Breach', nameEn: 'Breach', descRu: '', descEn: '' }] } };
      if (url.startsWith('/api/difficulty/save')) {
        const body = JSON.parse(opts.body);
        if (body.monsters) serverDifficulty.monsters = body.monsters;
        return { ok: true, data: { ok: true, state: { ok: true, scopedSave: true, config: JSON.parse(JSON.stringify(serverDifficulty)), leagueMechanicsMeta: [{ key: 'breach', group: 'map', nameRu: 'Breach', nameEn: 'Breach', descRu: '', descEn: '' }] } } };
      }
      if (url === '/api/crafting/lab-orb/config') {
        if (method === 'POST') serverLabOrb = JSON.parse(opts.body);
        return { ok: true, data: { ok: true, config: { ...serverLabOrb }, catalog: { totalEnchants: 3, baseTypeExists: true, slots: [] } } };
      }
      if (url === '/api/restored/cadiro-fated/preview')
        return { ok: true, data: { ok: true, config: JSON.parse(opts.body), categoryChances: {}, tiers: [], fatedItems: [] } };
      if (url === '/api/restored/cadiro-fated/config') {
        if (method === 'POST') serverCadiro = JSON.parse(opts.body);
        return { ok: true, data: { ok: true, config: JSON.parse(JSON.stringify(serverCadiro)), tiers: [], fatedItems: [], catalog: { regularUniqueCount: 100, currencyOfferCount: 10 } } };
      }
      if (url === '/api/restored/mirage/config') {
        if (method === 'POST') serverMirage = JSON.parse(opts.body);
        return { ok: true, data: { ok: true, config: JSON.parse(JSON.stringify(serverMirage)), wishes: [], conversionPairs: [], catalog: { wishPoolCount: 15, conversionPairCount: 5, astrolabeCount: 11, blackBaryaAvailable: true } } };
      }
      if (url === '/api/gamba/config') {
        return { ok: true, data: { defaultChancePct: 0.4, poolWeightCap: 0.406, ancientMinLevel: 40, config: JSON.parse(JSON.stringify(serverGamba)) } };
      }
      if (url === '/api/gamba/save') {
        serverGamba = JSON.parse(opts.body);
        return { ok: true, data: { ok: true, config: JSON.parse(JSON.stringify(serverGamba)) } };
      }
      return { ok: false, status: 404 };
    },
    requestAnimationFrame: () => 0,
    cancelAnimationFrame() {},
    performance: {},
    structuredClone,
    setTimeout,
    clearTimeout,
    Intl
  });
  ctx.window = ctx;
  const saveHelpers = appJs.slice(appJs.indexOf('const studioSaves ='), appJs.indexOf('async function apiRequest('));
  vm.runInContext(saveHelpers, ctx, { filename: 'app.js#studioSaves' });
  vm.runInContext(syncJs, ctx, { filename: 'sync-bridge.js' });
  vm.runInContext(scripts.get('js/routes.js') + '\n' + navJs, ctx, { filename: 'navigation.js' });
  vm.runInContext(hubMirrorsJs, ctx, { filename: 'leagues-hub-mirrors.js' });
  vm.runInContext(leaguesJs, ctx, { filename: 'tab-leagues.js' });
  vm.runInContext(affJs, ctx, { filename: 'tab-affliction.js' });
  vm.runInContext(treesJs, ctx, { filename: 'tab-trees.js' });
  vm.runInContext(craftJs, ctx, { filename: 'tab-crafting.js' });
  vm.runInContext(diffJs, ctx, { filename: 'tab-difficulty.js' });
  vm.runInContext(labOrbJs, ctx, { filename: 'lab-enchant-orb.js' });
  vm.runInContext(cadiroJs, ctx, { filename: 'tab-cadiro.js' });
  vm.runInContext(mirageJs, ctx, { filename: 'tab-mirage.js' });
  vm.runInContext(gambaJs, ctx, { filename: 'tab-gamba.js' });
  vm.runInContext('wireLeaguesEvents(); wireAfflictionEvents(); wireCraftingEvents(); wireDifficultyEvents(); wireLabEnchantOrbEvents(); wireCadiroEvents(); wireMirageEvents();', ctx);

  const sync = vm.runInContext('bsSync', ctx);
  const nav = vm.runInContext('studioNav', ctx);

  // 1) All 9 domains registered
  for (const d of ['leagues', 'affliction', 'trees.breach', 'crafting', 'difficulty', 'lab_orb', 'cadiro', 'mirage', 'gamba.valdo']) {
    check(sync.has(d) && sync.get(d) != null, 'bsSync missing registered domain ' + d);
  }

  // 2) ensureLoaded deduplicates concurrent calls & never overwrites dirty drafts
  let demoLoads = 0;
  let demoLoaded = false;
  let demoSaved = { x: 1 };
  let demoDraft = { x: 1 };
  let demoApplyCalls = 0;
  sync.register('demo', {
    view: null,
    isLoaded: () => demoLoaded,
    ensureLoaded: () => new Promise(resolve => {
      demoLoads++;
      setTimeout(() => { demoLoaded = true; resolve(true); }, 10);
    }),
    getDraft: () => demoDraft,
    getSaved: () => demoSaved,
    applyExternal: () => { demoApplyCalls++; },
    save: async () => { demoSaved = { ...demoDraft }; return true; },
    discard: async () => { demoDraft = { ...demoSaved }; return true; },
    dirtyCount: () => sync.countDiffs(demoSaved, demoDraft),
    isDirty: () => sync.countDiffs(demoSaved, demoDraft) > 0
  });
  const [l1, l2] = await Promise.all([sync.ensureLoaded('demo'), sync.ensureLoaded('demo')]);
  check(l1 && l2 && demoLoads === 1, 'bsSync.ensureLoaded must deduplicate concurrent calls');

  // 3) update() suppresses self originTag subscriber, notifies other subscribers, calls applyExternal
  const selfEvents = [];
  const peerEvents = [];
  const unsubSelf = sync.subscribe('demo', p => selfEvents.push(p), 'hub-demo');
  const unsubPeer = sync.subscribe('demo', p => peerEvents.push(p), 'other-view');
  sync.update('demo', d => { d.x = 42; }, 'hub-demo');
  check(selfEvents.length === 0, 'bsSync.update must not notify subscriber matching originTag');
  check(peerEvents.length === 1 && peerEvents[0].origin === 'hub-demo' && peerEvents[0].draft.x === 42 && demoApplyCalls === 1,
    'bsSync.update must notify other subscribers and call applyExternal');
  await sync.ensureLoaded('demo');
  check(demoDraft.x === 42 && demoLoads === 1, 'bsSync.ensureLoaded must never overwrite dirty draft');
  unsubSelf();
  unsubPeer();

  // 4) Load all 5 real domains & verify zero dirty on fresh load
  await Promise.all(['leagues', 'affliction', 'trees.breach', 'crafting', 'difficulty'].map(d => sync.ensureLoaded(d)));
  check(sync.dirtyCount(['leagues', 'affliction', 'trees.breach', 'crafting', 'difficulty']) === 0,
    'Freshly loaded 5 domains must have dirtyCount 0');
  check(Object.keys(ctx.readAffliction()).length === 27, 'Affliction must keep all 27 fields in readAffliction()');

  // 5) Bidirectional sync: Affliction (external -> DOM & native DOM -> bsSync)
  const affMirrorEvents = [];
  const unsubAffMirror = sync.subscribe('affliction', p => affMirrorEvents.push(p), 'hub-wildwood');
  sync.update('affliction', d => { d.forestChancePct = 77; d.charmDropRate = 0.005; }, 'hub-wildwood');
  const affForm = ctx.readAffliction();
  check(affForm.forestChancePct === 77 && Math.abs(affForm.charmDropRate - 0.005) < 1e-9 && sync.dirtyCount('affliction') === 2,
    'bsSync.update(affliction) must update DOM inputs and dirtyCount');
  check(affMirrorEvents.length === 0, 'Affliction update from hub-wildwood must not echo back to hub-wildwood');
  // Simulate native DOM edit inside #panelAffliction
  affInputs.find(x => x.name === 'enabled').checked = true;
  panelAff.dispatch('change');
  check(sync.get('affliction').getDraft().enabled === true && affMirrorEvents.length === 1 && affMirrorEvents[0].origin === 'affliction',
    'Native #panelAffliction input must sync to afflictionDraft and notify external subscribers');
  unsubAffMirror();

  // 6) Bidirectional sync: Trees Breach (exact 10 inputs + external <-> form)
  vm.runInContext("mountAdminTrees('breach')", ctx);
  check(createdBreachForm && (createdBreachForm.innerHTML.match(/<input\b/g) || []).length === 10,
    'Breach settings form inside .tree-breach must keep exact 10 <input> elements');
  const breachEvents = [];
  const unsubBreach = sync.subscribe('trees.breach', p => breachEvents.push(p), 'hub-breach');
  sync.update('trees.breach', d => { d.branchPointCaps[0] = 28; d.globalNodePowerMultiplier = 2.5; }, 'hub-breach');
  check(createdBreachForm.elements.cap0.value === '28' && createdBreachForm.elements.power.value === '2.5' && sync.dirtyCount('trees.breach') === 2,
    'bsSync.update(trees.breach) must update .tree-breach form controls');
  check(breachEvents.length === 0, 'trees.breach update from hub-breach must not echo to hub-breach');
  createdBreachForm.elements.cap1.value = '22';
  createdBreachForm.elements.cap1.valueAsNumber = 22;
  createdBreachForm.oninput();
  check(sync.get('trees.breach').getDraft().branchPointCaps[1] === 22 && breachEvents.length === 1 && breachEvents[0].origin === 'trees.breach',
    'Native .tree-breach edit must sync to breachSettingsDraft and notify subscribers');
  const activeBeforeNeutralRew = sync.countActive('trees.breach');
  sync.update('trees.breach', d => { d.rewardTuning.enabled = true; }, 'hub-breach');
  check(sync.countActive('trees.breach') === activeBeforeNeutralRew,
    'Neutral rewardTuning with enabled=true must add 0 to countBreachSettingsActive');
  sync.update('trees.breach', d => { d.rewardTuning.enabled = false; }, 'hub-breach');
  // Embedded Breach mount omits settings form, passes embedded:true, and reflects nodeOverrides in countActive without double-counting
  const embedHost = makeEl('div');
  const embedOpts = ctx.mountEmbeddedBreachTree(embedHost, { addEventListener() {} });
  check(embedOpts && embedOpts.tree === 'breach' && embedOpts.embedded === true && !embedOpts.admin.settings,
    'mountEmbeddedBreachTree must mount Breach in embedded mode without .tree-breach settings form');
  const activeBeforeNodeEdit = sync.countActive('trees.breach');
  embedOpts.onConfig({ breach: { ...serverBreach, nodeOverrides: { 42: { stats: [{ statId: 's', value: 10 }] } } } }, { breachBranches: serverBranches });
  check(sync.countActive('trees.breach') === activeBeforeNodeEdit + 1,
    'countBreachSettingsActive must include Breach graph nodeOverrides without double-counting');
  const nodeEvents = [];
  const unsubNode = sync.subscribe('trees.breach', p => nodeEvents.push(p), 'hub-embed-test');
  sync.notify('trees.breach', 'nodes-saved', 'trees.breach');
  check(nodeEvents.length === 1 && nodeEvents[0].kind === 'nodes-saved',
    'bsSync must deliver nodes-saved notification for trees.breach');
  unsubNode();
  embedOpts.onConfig({ breach: { ...serverBreach, nodeOverrides: {} } }, { breachBranches: serverBranches });
  unsubBreach();

  // 7) Bidirectional sync: Crafting & Difficulty & Leagues
  const craftEvents = [];
  const unsubCraft = sync.subscribe('crafting', p => craftEvents.push(p), 'hub-harvest');
  sync.update('crafting', d => { d.classicHarvest.enabled = true; d.classicHarvest.costMultiplier = 2.5; }, 'hub-harvest');
  check(domById.get('cHarvestEnabled').checked === true && domById.get('cHarvestCostMult').value === '2.5'
    && domById.get('cHarvestCostBadge').textContent === '×2.5' && sync.dirtyCount('crafting') === 2 && sync.countActive('crafting', 'harvest') === 2,
    'bsSync.update(crafting) must sync #cHarvestEnabled/#cHarvestCostMult DOM and active counts');
  domById.get('cHarvestCostMult').value = '3';
  panelCrafting.dispatch('input', domById.get('cHarvestCostMult'));
  check(sync.get('crafting').getDraft().classicHarvest.costMultiplier === 3 && craftEvents.length === 1,
    'Native #panelCrafting edit must sync to craftingDraft and notify subscribers');
  unsubCraft();

  sync.update('difficulty', d => {
    d.enabled = true;
    d.leagueMechanics.breach = { hpPct: 150, damagePct: 120, speedPct: 0, allEleResPct: 0, chaosResPct: 0, critChancePct: 0, critMultiPct: 0 };
  }, 'hub-breach');
  check(sync.dirtyCount('difficulty') > 0 && sync.countActive('difficulty', 'breach') === 2,
    'bsSync.update(difficulty) must track leagueMechanics edits and active counts');

  sync.update('leagues', d => { d.enabled = true; d.values.breach_hiveblood = 60; }, 'hub-breach');
  check(domById.get('lgEnabled').checked === true && sync.dirtyCount('leagues') === 2 && sync.countActive('leagues', 'breach') === 1,
    'bsSync.update(leagues) must sync DOM and countActive');

  // 8) Composite studioNav: sums dirtyCount without double-counting, saves ONLY dirty domains, handles partial failure & discardMany
  // Reset crafting & difficulty cleanly first so only leagues(2) + affliction(3) + trees.breach(3) are dirty
  await sync.discardMany(['crafting', 'difficulty']);
  const expectedTotal = sync.dirtyCount(['leagues', 'affliction', 'trees.breach']);
  check(expectedTotal === 8, 'Expected combined dirtyCount 8 (2+3+3), got ' + expectedTotal);
  nav.refresh('leagues');
  check(nav.dirty('leagues') === true && nav.dirtyCount('leagues') === 8,
    'Composite studioNav.dirtyCount(leagues) must equal exact sum across base + linked domains without double counting, got ' + nav.dirtyCount('leagues'));
  check(!unsavedBar.classList.contains('hidden') && unsavedCount.textContent === '8',
    '#bsUnsavedBar must display composite dirty count 8');

  // Partial failure: leagues & trees.breach succeed, affliction fails; clean domains crafting & difficulty must NOT be posted
  postLog.length = 0;
  toasts.length = 0;
  badgeRefreshes = 0;
  failAfflictionSave = true;
  await nav.save('leagues');
  check(postLog.includes('/api/leagues/save') && postLog.includes('/api/affliction/save') && postLog.some(u => u.startsWith('/api/trees/breach/save')),
    'Composite save must POST all dirty domains');
  check(!postLog.some(u => u.includes('/crafting/') || u.includes('/difficulty/')),
    'Composite save must NOT POST clean domains');
  check(sync.dirtyCount('leagues') === 0 && sync.dirtyCount('trees.breach') === 0,
    'Successfully saved domains in partial failure must be baselined and clean');
  check(sync.dirtyCount('affliction') === 3 && nav.dirty('leagues') === true && nav.dirtyCount('leagues') === 3,
    'Failed domain in partial failure must remain dirty with exact count');
  check(!unsavedBar.classList.contains('hidden') && unsavedCount.textContent === '3',
    '#bsUnsavedBar must stay visible with remaining failed domain count 3');
  check(toasts.some(t => t.tone === 'err'), 'Partial save failure must emit error toast via bsToast');
  check(badgeRefreshes === 1, 'saveMany must refresh renderStudioChangeBadges() exactly once, got ' + badgeRefreshes);

  // discardMany rolls back remaining dirty domains (affliction + newly edited crafting) to saved snapshots
  sync.update('crafting', d => { d.classicHarvest.enabled = true; }, 'hub-harvest');
  check(nav.dirtyCount('leagues') === 4, 'Composite dirtyCount must update to 4 after editing crafting');
  badgeRefreshes = 0;
  await nav.discard('leagues');
  check(sync.dirtyCount(['leagues', 'affliction', 'trees.breach', 'crafting', 'difficulty']) === 0,
    'Composite discardMany must roll back all dirty domains to saved');
  check(ctx.readAffliction().forestChancePct === 25 && domById.get('cHarvestEnabled').checked === false,
    'discardMany must restore DOM values for affliction and crafting');
  check(nav.dirty('leagues') === false && unsavedBar.classList.contains('hidden') && unsavedCount.textContent === '0',
    '#bsUnsavedBar must hide after composite discard');
  check(badgeRefreshes === 1, 'discardMany must refresh renderStudioChangeBadges() exactly once, got ' + badgeRefreshes);

  // 9) Tab switching between linked views preserves unsaved drafts and keeps #bsUnsavedBar synchronized
  activeView = 'affliction';
  nav.activate('affliction', 'leagues');
  sync.update('affliction', d => { d.forestChancePct = 66; }, 'hub-switch-test');
  check(!unsavedBar.classList.contains('hidden') && unsavedCount.textContent === '1',
    '#bsUnsavedBar must show count 1 on affliction tab');
  activeView = 'leagues';
  nav.activate('leagues', 'affliction');
  check(!unsavedBar.classList.contains('hidden') && unsavedCount.textContent === '1',
    '#bsUnsavedBar must keep count 1 when switching from affliction to linked leagues tab');
  activeView = 'affliction';
  nav.activate('affliction', 'leagues');
  await vm.runInContext("loadAffliction(false, 'config')", ctx);
  check(ctx.readAffliction().forestChancePct === 66 && sync.dirtyCount('affliction') === 1 && !unsavedBar.classList.contains('hidden'),
    'Switching back to affliction and triggering loadAffliction(false) must preserve unsaved draft');
  await nav.discard('leagues');
  check(sync.dirtyCount('affliction') === 0 && unsavedBar.classList.contains('hidden'),
    'Cleanup discard after tab-switch test must clear affliction draft');

  // 10) Wave 3+4 League Hub routing, 5 orphan cards, 3 new bsSync domains & X-BS-Skip-Revision batching in VM
  const dwTab = vm.runInContext("getLeagueParamInnerTab({ groupId: 'deepwater', key: 'dw_sulphur_mult', subgroup: 'dw_dive' })", ctx);
  const dwChartTab = vm.runInContext("getLeagueParamInnerTab({ groupId: 'deepwater', key: 'dw_chart_unidentified', subgroup: 'dw_surface' })", ctx);
  const dwBtlTab = vm.runInContext("getLeagueParamInnerTab({ groupId: 'deepwater', key: 'dw_btl_divine_orb', subgroup: 'dw_bottles' })", ctx);
  const brWombTab = vm.runInContext("getLeagueParamInnerTab({ groupId: 'breach', key: 'breach_wombgift' })", ctx);
  check(dwTab === 'dive' && dwChartTab === 'dive' && dwBtlTab === 'seabed' && brWombTab === 'wombgifts',
    'getLeagueParamInnerTab must map deepwater & breach parameters to exact inner tabs');
  const vGroups = vm.runInContext('leaguesHubMirrors.getVirtualGroups()', ctx);
  check(Array.isArray(vGroups) && vGroups.length === 6 && ['synthesis', 'labyrinth', 'cadiro', 'valdo', 'sanctum', 'tempest'].every(id => vGroups.some(g => g.id === id)),
    'LEAGUE_HUB_REGISTRY must expose all 6 virtual league cards (incl. tempest)');
  vm.runInContext("openLeagueCard('synthesis', 'synthesis', '', { persist: false })", ctx);
  const openCard = vm.runInContext('getOpenLeagueCard()', ctx);
  check(openCard && openCard.cardId === 'synthesis' && openCard.innerTab === 'synthesis',
    'openLeagueCard/getOpenLeagueCard must track virtual card and inner tab');
  vm.runInContext('closeLeagueCard({ persist: false })', ctx);
  check(vm.runInContext('getOpenLeagueCard()', ctx) === null, 'closeLeagueCard must return to overview mode');

  // Verify lab_orb, cadiro, mirage, gamba.valdo two-way sync + X-BS-Skip-Revision: 1 header batching
  await Promise.all(['lab_orb', 'cadiro', 'mirage', 'gamba.valdo'].map(d => sync.ensureLoaded(d)));
  check(sync.dirtyCount(['lab_orb', 'cadiro', 'mirage', 'gamba.valdo']) === 0, 'Fresh lab_orb/cadiro/mirage/gamba.valdo domains must have dirtyCount 0');
  sync.update('lab_orb', d => { d.enabled = true; d.labBossDropChancePct = 50; }, 'leagues-hub');
  sync.update('cadiro', d => { d.cadiroEnabled = true; d.mapSpawnChancePct = 40; }, 'leagues-hub');
  sync.update('mirage', d => { d.enabled = true; d.guaranteeOnMaps = true; }, 'leagues-hub');
  sync.update('gamba.valdo', d => { d.enabled = true; d.voidMapChancePct = 10; }, 'leagues-hub');
  check(domById.get('labOrbEnabled').checked === true && sync.countActive('lab_orb') === 2, 'lab_orb sync updates DOM and active count');
  check(domById.get('cfCadiroEnabled').checked === true && sync.countActive('cadiro') === 2, 'cadiro sync updates DOM and active count');
  check(domById.get('mirageEnabled').checked === true && sync.countActive('mirage') === 3, 'mirage sync updates DOM and active count');
  sync.update('mirage', d => { d.zarokhAnomaliesCount = 12; d.zarokhCacheChancePct = 75; d.afarudUniqueDropMultiplier = 2.5; }, 'leagues-hub');
  check(domById.get('mirageZarokhAnomaliesCount').value === '12'
    && domById.get('mirageZarokhCacheChancePct').value === '75'
    && domById.get('mirageAfarudUniqueMult').value === '2.5'
    && sync.countActive('mirage') === 6,
    'P5.5 mirage sync updates Zarokh anomalies, cache chance, Afarud unique mult DOM and active count');
  sync.update('mirage', d => { d.enableExtendedWishes = false; d.sigilWeightBonusPct = 125; d.enableSpecialEncounters = false; d.ridanBossChancePct = 50; }, 'leagues-hub');
  check(domById.get('mirageEnableExtendedWishes').checked === false
    && domById.get('mirageSigilWeightBonusPct').value === '125'
    && domById.get('mirageEnableSpecialEncounters').checked === false
    && domById.get('mirageRidanBossChancePct').value === '50'
    && sync.countActive('mirage') === 10,
    'P5.6 mirage sync updates extended wishes, sigil bonus, special encounters, Ridan chance DOM and active count');
  check(domById.get('gValdoEnabled').checked === true && sync.countActive('gamba.valdo') === 2, 'gamba.valdo sync updates DOM and active count');

  postEntries.length = 0;
  await nav.save('leagues');
  check(postEntries.length === 4, 'Saving 4 dirty linked domains must send exactly 4 POSTs, got ' + postEntries.length);
  check(postEntries[0].headers['X-BS-Skip-Revision'] === '1' && postEntries[1].headers['X-BS-Skip-Revision'] === '1' && postEntries[2].headers['X-BS-Skip-Revision'] === '1' && !postEntries[3].headers['X-BS-Skip-Revision'],
    'saveMany must send X-BS-Skip-Revision: 1 on intermediate POSTs and omit it on final POST: ' + JSON.stringify(postEntries));
  check(sync.dirtyCount(['lab_orb', 'cadiro', 'mirage', 'gamba.valdo']) === 0, 'All 4 linked domains clean after batch save');
}

async function runV14FrameworkVmTests() {
  const polishJs = scripts.get('js/ui-polish.js');
  const v14Js = scripts.get('js/v14.js');
  const uiCompJs = scripts.get('js/ui-components.js');
  const navJs = scripts.get('js/navigation.js');
  const qsJs = scripts.get('js/quick-search.js');

  function createMiniDom() {
    const byId = new Map();
    const docListeners = new Map();
    function makeNode(tag, attrsInit = {}) {
      const attrs = new Map();
      const classes = new Set();
      const children = [];
      const listeners = new Map();
      const node = {
        tagName: String(tag || 'div').toUpperCase(),
        _id: '',
        get id() { return this._id; },
        set id(v) {
          if (this._id && byId.get(this._id) === this) byId.delete(this._id);
          this._id = String(v || '');
          if (this._id) byId.set(this._id, this);
        },
        _className: '',
        get className() { return [...classes].join(' '); },
        set className(v) {
          classes.clear();
          for (const c of String(v || '').split(/\s+/).filter(Boolean)) classes.add(c);
        },
        type: '',
        value: '',
        checked: false,
        disabled: false,
        inert: false,
        hidden: false,
        open: false,
        textContent: '',
        title: '',
        style: {},
        parentElement: null,
        isConnected: true,
        focused: false,
        dataset: new Proxy({}, {
          set(target, prop, val) {
            const s = String(val);
            target[prop] = s;
            attrs.set('data-' + String(prop).replace(/[A-Z]/g, m => '-' + m.toLowerCase()), s);
            return true;
          },
          deleteProperty(target, prop) {
            delete target[prop];
            attrs.delete('data-' + String(prop).replace(/[A-Z]/g, m => '-' + m.toLowerCase()));
            return true;
          }
        }),
        children,
        get childNodes() { return children; },
        classList: {
          add(...cs) { for (const c of cs) classes.add(c); },
          remove(...cs) { for (const c of cs) classes.delete(c); },
          toggle(c, on) { if (on === undefined) { if (classes.has(c)) classes.delete(c); else classes.add(c); } else if (on) classes.add(c); else classes.delete(c); },
          contains(c) { return classes.has(c); }
        },
        setAttribute(k, v) {
          const val = String(v);
          attrs.set(k, val);
          if (k === 'id') node.id = val;
          if (k.startsWith('data-')) {
            const dk = k.slice(5).replace(/-([a-z])/g, (_, ch) => ch.toUpperCase());
            node.dataset[dk] = val;
          }
        },
        getAttribute(k) { return attrs.has(k) ? attrs.get(k) : null; },
        hasAttribute(k) { return attrs.has(k); },
        removeAttribute(k) {
          attrs.delete(k);
          if (k.startsWith('data-')) {
            const dk = k.slice(5).replace(/-([a-z])/g, (_, ch) => ch.toUpperCase());
            delete node.dataset[dk];
          }
        },
        append(...nodes) {
          for (const n of nodes) {
            if (!n || typeof n !== 'object') continue;
            if (n.parentElement && n.parentElement !== node) {
              const i = n.parentElement.children.indexOf(n);
              if (i >= 0) n.parentElement.children.splice(i, 1);
            }
            n.parentElement = node;
            if (!children.includes(n)) children.push(n);
          }
        },
        prepend(...nodes) {
          for (const n of [...nodes].reverse()) {
            if (!n || typeof n !== 'object') continue;
            if (n.parentElement && n.parentElement !== node) {
              const i = n.parentElement.children.indexOf(n);
              if (i >= 0) n.parentElement.children.splice(i, 1);
            }
            n.parentElement = node;
            const idx = children.indexOf(n);
            if (idx >= 0) children.splice(idx, 1);
            children.unshift(n);
          }
        },
        replaceChildren(...nodes) {
          for (const c of children) c.parentElement = null;
          children.length = 0;
          node.append(...nodes);
        },
        addEventListener(ev, fn) { if (!listeners.has(ev)) listeners.set(ev, []); listeners.get(ev).push(fn); },
        contains(target) {
          for (let cur = target; cur; cur = cur.parentElement) if (cur === node) return true;
          return false;
        },
        focus() { node.focused = true; document.activeElement = node; },
        blur() { node.focused = false; if (document.activeElement === node) document.activeElement = null; },
        scrollIntoView() {},
        getClientRects() { return node.hidden || node.hasAttribute('data-v14-covered') || node.classList.contains('hidden') ? [] : [{ width: 100, height: 24 }]; },
        click() { if (typeof node.onclick === 'function') node.onclick({ target: node, preventDefault() {} }); },
        matches(sel) {
          return sel.split(',').map(s => s.trim()).some(part => {
            if (part === 'details') return node.tagName === 'DETAILS';
            if (part === 'h2[tabindex]') return node.tagName === 'H2' && node.hasAttribute('tabindex');
            if (/^(input|select|button|textarea|h2|div|section|summary|th|fieldset)$/i.test(part)) return node.tagName === part.toUpperCase();
            if (part.startsWith('#')) return node.id === part.slice(1);
            if (part.startsWith('.')) return node.classList.contains(part.slice(1));
            const am = part.match(/^\[([a-z0-9_-]+)(?:="([^"]*)")?\]$/i);
            if (am) return am[2] !== undefined ? node.getAttribute(am[1]) === am[2] : node.hasAttribute(am[1]);
            return false;
          });
        },
        closest(sel) {
          for (let cur = node; cur; cur = cur.parentElement) {
            if (cur.matches(sel)) return cur;
          }
          return null;
        },
        querySelectorAll(sel) {
          const out = [];
          const visit = n => {
            for (const c of n.children) {
              if (matchSelector(c, sel)) out.push(c);
              visit(c);
            }
          };
          visit(node);
          return out;
        },
        querySelector(sel) { return node.querySelectorAll(sel)[0] || null; }
      };
      for (const [k, v] of Object.entries(attrsInit)) {
        if (k === 'id') node.id = v;
        else if (k === 'className') node.className = v;
        else if (k === 'textContent') node.textContent = v;
        else node.setAttribute(k, v);
      }
      return node;
    }

    function matchSelector(n, sel) {
      const trimmed = sel.trim();
      if (trimmed === '#studioHeader .tab') return n.classList.contains('tab') && !!n.closest('#studioHeader');
      if (trimmed === '#studioHeader .tab.active') return n.classList.contains('tab') && n.classList.contains('active') && !!n.closest('#studioHeader');
      if (trimmed === '[data-domain]') return n.hasAttribute('data-domain');
      const domain = trimmed.match(/^\[data-domain="(\w+)"\]$/);
      if (domain) return n.dataset.domain === domain[1];
      if (trimmed === 'main > section[data-page]') return n.tagName === 'SECTION' && n.hasAttribute('data-page') && n.parentElement === main;
      if (trimmed === 'main > section:not(.hidden) .view-btn.active') return n.classList.contains('view-btn') && n.classList.contains('active') && !n.closest('section')?.classList.contains('hidden');
      if (trimmed === '.view-btn') return n.classList.contains('view-btn');
      if (trimmed === '.view-btn.active') return n.classList.contains('view-btn') && n.classList.contains('active');
      if (trimmed === '[data-view]') return n.hasAttribute('data-view');
      const dp = trimmed.match(/^(?:main\s*>\s*)?section\[data-page="([^"]+)"\]$/);
      if (dp) return n.tagName === 'SECTION' && n.getAttribute('data-page') === dp[1];
      const dv = trimmed.match(/^\[data-view="([^"]+)"\]$/);
      if (dv) return n.getAttribute('data-view') === dv[1];
      const dt = trimmed.match(/^\[data-tab=([a-z0-9_-]+)\]\.active$/i);
      if (dt) return n.getAttribute('data-tab') === dt[1] && n.classList.contains('active');
      const dpe = trimmed.match(/^\[data-page=([a-z0-9_-]+)\]$/i);
      if (dpe) return n.getAttribute('data-page') === dpe[1];
      const dvb = trimmed.match(/^\[data-v14-(bar|menu|list|back|panel|btn)(?:="([^"]+)")?\]$/);
      if (dvb) return dvb[2] !== undefined ? n.getAttribute('data-v14-' + dvb[1]) === dvb[2] : n.hasAttribute('data-v14-' + dvb[1]);
      if (trimmed === 'summary') return n.tagName === 'SUMMARY';
      if (trimmed === 'main') return n === main;
      if (trimmed.startsWith('#')) return n.id === trimmed.slice(1);
      return n.matches(trimmed);
    }

    const rootDoc = makeNode('body');
    const header = makeNode('header', { id: 'studioHeader' });
    const main = makeNode('main');
    rootDoc.append(header, main);

    const tabsSpec = ['gems', 'uniques', 'idols', 'loot', 'gamba', 'cosmetics', 'trees', 'crafting', 'leagues', 'difficulty', 'campaign', 'challenges', 'access', 'core', 'console'];
    const sectionByTab = new Map();
    for (const tab of tabsSpec) {
      const cap = tab[0].toUpperCase() + tab.slice(1);
      const btn = makeNode('button', { id: 'tabBtn' + cap, className: 'tab', 'data-tab': tab, textContent: tab });
      if (pages.includes(tab)) header.append(btn);
      const sec = makeNode('section', { id: 'sec_' + tab, 'data-page': tab, className: 'bs-page hidden' });
      if (tab === 'difficulty') {
        sec.id = 'panelDifficulty';
        sec.append(
          makeNode('div', { className: 'bs-page-header' }),
          makeNode('div', { id: 'dcPaneBase', className: 'bs-page' }),
          makeNode('div', { id: 'dcPaneLevels', className: 'bs-page hidden' })
        );
        sec.querySelector('#dcPaneBase').append(makeNode('input', { id: 'dcGlobalHp' }));
      } else if (tab === 'leagues') {
        sec.id = 'panelLeagues';
        sec.append(makeNode('div', { className: 'bs-page-header' }));
      } else if (tab === 'campaign') {
        sec.id = 'groupCampaign';
        const nav = makeNode('nav', { className: 'view-switch' });
        nav.append(
          makeNode('button', { className: 'view-btn active', 'data-open': 'qol', 'data-label': 'tabQol' }),
          makeNode('button', { className: 'view-btn', 'data-open': 'campaign', 'data-label': 'campaignTab' })
        );
        const panelCampaign = makeNode('div', { id: 'panelCampaign', 'data-view': 'campaign', className: 'hidden' });
        const v1404Btn = makeNode('button', { id: 'v1404Btn', type: 'button', textContent: 'Синхронизация прогрессии' });
        const v1404Card = makeNode('div', { id: 'v1404Card', className: 'v14-card' });
        v1404Card.append(makeNode('h2', { id: 'v1404Title', tabindex: '-1', textContent: 'Синхронизация прогрессии' }));
        panelCampaign.append(v1404Btn, v1404Card);
        sec.append(nav, makeNode('div', { id: 'panelQol', 'data-view': 'qol' }), panelCampaign);
      } else if (tab === 'gems') {
        sec.id = 'groupGems';
        const nav = makeNode('nav', { className: 'view-switch' });
        nav.append(makeNode('button', { className: 'view-btn active', 'data-open': 'gems', 'data-label': 'gemEditorTab' }));
        sec.append(nav, makeNode('div', { id: 'panelGems', 'data-view': 'gems' }));
      } else if (tab === 'idols') {
        sec.id = 'groupRestored';
        sec.append(makeNode('div', { id: 'panelIdols', 'data-view': 'idols' }), makeNode('div', { id: 'craftSubLabOrb', 'data-view': 'laborb', className: 'hidden' }));
      } else if (tab === 'access') {
        sec.id = 'panelAccess';
        const hdr = makeNode('div', { className: 'bs-page-header' });
        hdr.append(
          makeNode('button', { id: 'aSubBtnFirewall', className: 'subtab active', 'data-asub': 'firewall' }),
          makeNode('button', { id: 'aSubBtnWeb', className: 'subtab', 'data-asub': 'web' })
        );
        const subFw = makeNode('div', { id: 'aSubFirewall', className: 'bs-page' });
        const v1403Card = makeNode('div', { id: 'v1403Card', className: 'v14-card' });
        v1403Card.append(makeNode('h2', { id: 'v1403Title', tabindex: '-1', textContent: 'Защита команд' }));
        subFw.append(v1403Card);
        sec.append(hdr, subFw, makeNode('div', { id: 'aSubWeb', className: 'bs-page hidden' }));
      }
      sec.setAttribute('data-domain', tab);
      main.append(sec);
      sectionByTab.set(tab, sec);
    }

    for (const key of pages.filter(p => !tabsSpec.includes(p))) {
      const cap = key[0].toUpperCase()+key.slice(1);
      header.append(makeNode('button', { id: 'tabBtn'+cap, className: 'tab', 'data-tab':key, textContent:key }));
      main.append(makeNode('section', { id:'page'+cap, 'data-page':key, className:'bs-page hidden' }));
    }
    for (const [id,key] of [['v1401','formulas'],['v1402','guard']]) {
      const panel = makeNode('div', {id, hidden:true});
      panel.append(makeNode('h2', {id:id+'Title', tabindex:'-1'}));
      main.append(makeNode('button', {id:id+'Btn',className:'view-btn','data-route':'difficulty/'+key}),panel);
    }
    const unsavedBar = makeNode('div', { id: 'bsUnsavedBar', className: 'bs-unsaved-bar hidden' });
    const unsavedCount = makeNode('span', { id: 'bsUnsavedCount', textContent: '0' });
    unsavedBar.append(unsavedCount);
    rootDoc.append(unsavedBar, makeNode('button', { id: 'btnUnsavedSave' }), makeNode('button', { id: 'btnUnsavedDiscard' }));
    const jumpDialog = makeNode('dialog', { id: 'studioJump' });
    jumpDialog.showModal = () => { jumpDialog.open = true; };
    jumpDialog.close = () => { jumpDialog.open = false; if (typeof jumpDialog.onclose === 'function') jumpDialog.onclose(); };
    const jumpQuery = makeNode('input', { id: 'jumpQuery' });
    const jumpList = makeNode('div', { id: 'jumpList' });
    jumpDialog.append(jumpQuery, jumpList);
    rootDoc.append(jumpDialog);

    const document = {
      documentElement: { lang: 'ru', classList: { add() {}, remove() {} }, style: { setProperty() {} } },
      body: rootDoc,
      readyState: 'complete',
      activeElement: null,
      createElement: tag => makeNode(tag),
      createTextNode: txt => makeNode('#text', { textContent: String(txt ?? '') }),
      getElementById: id => byId.get(id) || null,
      querySelector: sel => sel === 'main' ? main : rootDoc.querySelector(sel),
      querySelectorAll: sel => rootDoc.querySelectorAll(sel),
      addEventListener(ev, fn) { if (!docListeners.has(ev)) docListeners.set(ev, []); docListeners.get(ev).push(fn); },
      removeEventListener(ev, fn) { docListeners.set(ev, (docListeners.get(ev) || []).filter(listener => listener !== fn)); },
      dispatch(ev, payload) { for (const fn of docListeners.get(ev) || []) fn(payload); }
    };
    return { document, byId, sectionByTab, header, main, unsavedBar, unsavedCount, jumpDialog, jumpQuery, jumpList };
  }

  // P6.13b. Each card owns its own draft, even when several use the same view and endpoint.
  {
    const { document } = createMiniDom();
    const node = (tag, cls, ...children) => {
      const el = document.createElement(tag);
      el.className = cls || '';
      el.append(...children.map(c => typeof c === 'string' ? document.createTextNode(c) : c));
      if (tag === 'input') Object.defineProperty(el, 'valueAsNumber', {get: () => Number(el.value)});
      return el;
    };
    const cards = [
      ['loot', 'bsRarity', 'rarityEnabled currencyEffect divinationCardsEffect uniquesEffect'],
      ['exciting', 'bsRollBias', 'uniqueModifierBiasPct baseDefenceBiasPct'],
      ['leagues', 'bsShipping', 'shippingEnabled shippingCurrency shippingTattoos shippingEquipment shippingUniques'],
      ['uniques', 'bsVoices', 'voices1 voices3 voices5 voices7'],
      ['cosmetics', 'bsOrbEffects', 'unlockCurrencyOrbEffects'],
      ['v1411', 'bsCooldowns', 'cooldownsEnabled castOnCriticalStrike castOnMeleeKill castWhenDamageTaken castWhenStunned castOnWardBreak spellslinger markOnHit manaforgedArrows intuitiveLink autoexertion snipe itemTriggers cwcMultiplier retaliationMultiplier'],
      ['v1411', 'bsCombatSandbox', 'chainIgnites chainElementalAilments shotgunning fireballReturnExplosion'],
      ['v1411', 'bsRestored', 'sentinelOfRadiance golemBuffEffect trickster doubleFoulbornBereksRespite']
    ];
    const posts = [], config = {}, context = {
      document, lang: 'ru', studioSignal: {aborted: false}, studioNav: {refresh() {}},
      bsSprites: {frame: () => node('span'), leagueArt: s => s, classArt: () => ''},
      bsUI: {node, button: (label, cls, onclick) => Object.assign(node('button', cls, label), {onclick})},
      validNumbers: () => true, bsToast() {},
      apiRequest: async (url, opts) => {
        check(url === '/api/polish', 'P6.13b private endpoint');
        if (opts.method === 'POST') {
          const partial = JSON.parse(opts.body);
          posts.push(partial);
          Object.assign(config, partial);
        } else check(opts.cache === 'no-store' && opts.signal, 'P6.13b uncached read with view signal');
        return {ok: true, data: {ok: true, version: posts.length, config: {...config}}};
      }
    };
    context.window = context;
    vm.createContext(context);
    for (const name of ['admin-options', 'admin-polish']) {
      const js = scripts.get('js/' + name + '.js');
      check(!/\b(innerHTML|outerHTML|insertAdjacentHTML)\b/.test(js), name + ' pure DOM');
      vm.runInContext(js, context, {filename: name + '.js'});
    }
    const editor = context.bsPolish;
    for (const [, id] of cards) {
      check((ids.has(id) || dynamic.has(id)) && !guestHtml.includes(id), 'P6.13b private card ' + id);
      const el = node('div');
      el.id = id;
      el.dataset.polish = '';
      document.body.append(el);
    }
    editor.mount();
    for (const view of new Set(cards.map(c => c[0]))) await editor.activate(view);
    const byId = id => document.getElementById(id);
    for (const [view, id, fields] of cards) {
      const host = byId(id);
      check(host.querySelectorAll('input').length === fields.split(' ').length, 'P6.13b field count ' + id);
      const input = host.querySelector('input');
      if (input.type === 'checkbox') input.checked = true;
      else input.value = '42';
      host.oninput({stopPropagation() {}});
      check(editor.drafts(view).length > 0, 'P6.13b tracked draft ' + id);
    }
    context.lang = 'en';
    editor.mount();
    for (const [view, id, fields] of cards) {
      const host = byId(id);
      check(!host.querySelectorAll('input').some(i => /[а-яё]/i.test(i.dataset.stat || '')), 'P6.13b EN ' + id);
      await host.querySelector('[data-polish-save]').onclick();
      exact(Object.keys(posts.at(-1)), fields.split(' '), 'P6.13b isolated save ' + id);
      check(Object.values(posts.at(-1))[0] === (host.querySelector('input').type === 'checkbox' ? true : 42),
        'P6.13b language switch preserves draft ' + id);
    }
    check(posts.length === cards.length && cards.every(([view]) => !editor.drafts(view).length), 'P6.13b clean baselines');
  }

  const dom = createMiniDom();
  const store = new Map();
  let throwStorage = false;
  const historyPushes = [];
  const historyReplaces = [];
  const loc = { pathname: '/', search: '', hash: '' };
  const storageImpl = {
    getItem(k) { if (throwStorage) throw new Error('SecurityError'); return store.has(k) ? store.get(k) : null; },
    setItem(k, v) { if (throwStorage) throw new Error('QuotaExceededError'); store.set(k, String(v)); },
    removeItem(k) { if (throwStorage) throw new Error('SecurityError'); store.delete(k); }
  };

  let difficultyLoadCalls = 0;
  const ctx = vm.createContext({
    ...dictionaries,
    lang: 'ru',
    leaguesData: null,
    lootItemDrafts: new Map(),
    lootUniqueDrafts: new Map(),
    bossEditor: { dirty: 0 },
    gambaRowDrafts: {},
    idolModDrafts: new Map(),
    gambaSubTab: '',
    chSubTab: '',
    qolConvenienceLoaded: true,
    lootLoaded: true,
    difficultyLoaded: false,
    CSS: { escape: s => String(s) },
    URLSearchParams,
    AbortController,
    HTMLInputElement: function HTMLInputElement() {},
    HTMLElement: function HTMLElement() {},
    Event: function Event() {},
    MutationObserver: class { observe() {} takeRecords() { return []; } },
    performance: { now: () => 0, getEntriesByType: () => [] },
    requestAnimationFrame: fn => { fn(); return 1; },
    cancelAnimationFrame() {},
    structuredClone,
    setTimeout,
    clearTimeout,
    document: dom.document,
    $: id => dom.document.getElementById(id),
    loadView: (_v, fn) => fn(),
    loadDifficulty: () => { difficultyLoadCalls++; },
    loadFastCampaign: () => {},
    skipCampaignLoaded: true,
    loadSkipCampaign: () => {},
    loadPresetsForScope: () => {},
    presetsByScope: { difficulty: [], campaign: [], fastcampaign: [], skipcampaign: [] },
    closeAllPresetPopovers: () => {},
    syncClientTooltipNotice: () => {},
    bsToast: () => {},
    bsConfirm: async () => true,
    scrollTo() {},
    location: loc,
    localStorage: storageImpl,
    matchMedia: () => ({ matches: false }),
    history: {
      pushState(_st, _t, url) { historyPushes.push(url); loc.hash = (url.split('#')[1] ? '#' + url.split('#')[1] : ''); },
      replaceState(_st, _t, url) { historyReplaces.push(url); loc.hash = (url.split('#')[1] ? '#' + url.split('#')[1] : ''); }
    },
    addEventListener() {}
  });
  ctx.window = ctx;
  vm.runInContext(polishJs, ctx, { filename: 'ui-polish.js' });
  vm.runInContext(scripts.get('js/routes.js') + '\n' + navJs, ctx, { filename: 'navigation.js' });
  vm.runInContext(v14Js, ctx, { filename: 'v14.js' });
  vm.runInContext(qsJs, ctx, { filename: 'quick-search.js' });

  // Extract routing functions from app.js to test real resolveAdminRoute / restoreAdminSubtabs / computeAdminCanonicalHash / switchTab
  const routeSlice = appJs.slice(appJs.indexOf('const ADMIN_TAB_KEY'), appJs.indexOf('function validNumbers('));
  vm.runInContext('const loadingViews = new Map(); let studioSignal = null;\n' + routeSlice + '\nadminRouteActivated = true;', ctx, { filename: 'app-routing.js' });

  const bs14 = vm.runInContext('BS14', ctx);
  const nav = vm.runInContext('studioNav', ctx);
  const qs = vm.runInContext('quickSearch', ctx);

  // 1) Empty registry by default & zero extra buttons
  check(bs14.list().length === 0 && bs14.current() === null, 'BS14 starts empty with current() === null');
  check(bs14.select('difficulty', 'formulas', { history: true }) === false, 'BS14.select returns false for unknown pair');
  check(!dom.document.querySelector('[data-v14-bar]'), 'Empty BS14 registry adds zero menu bars or buttons');

  // 2) Boundary guards: reject leagues, invalid nn/id, reserved campaign QoL keys
  check(bs14.register({ id: 'v1412', tab: 'leagues', key: 'modules', title: { ru: 'Модули', en: 'Modules' } }) === false,
    'BS14 must reject tab=leagues (leagues belong to LEAGUE_HUB_REGISTRY)');
  check(!dom.sectionByTab.get('leagues').querySelector('[data-v14-bar]'), '#panelLeagues must never get a BS14 menu bar');
  check(bs14.register({ nn: '1', tab: 'difficulty', key: 'bad', title: { ru: 'А', en: 'A' } }) === false, 'BS14 must reject 1-digit nn');
  check(bs14.register({ id: 'v1499', nn: '98', tab: 'difficulty', key: 'bad', title: { ru: 'А', en: 'A' } }) === false, 'BS14 must reject mismatched id/nn');
  check(bs14.register({ id: 'v1421', tab: 'campaign', key: 'qol', title: { ru: 'Лимиты', en: 'Limits' } }) === false
    && bs14.register({ id: 'v1421', tab: 'campaign', key: 'limits', title: { ru: 'Лимиты', en: 'Limits' } }) === false
    && bs14.register({ id: 'v1448', tab: 'campaign', key: 'deposit', title: { ru: 'Тайник', en: 'Deposit' } }) === false,
    'BS14 must reject reserved QoL campaign keys (qol/limits/deposit belong to #panelQol)');

  // 3) Register two fixture sheets (both Contract style and Ticket style) & reject duplicates
  let mount1 = 0, enter1 = 0, leave1 = 0, lastSignal1 = null;
  let draft1 = { a: 100, b: 100 }, saved1 = { a: 100, b: 100 };
  let draft2 = { x: 100 }, saved2 = { x: 100 };
  let saveCalls1 = 0, saveCalls2 = 0;
  let input1 = null, details1 = null;

  check(bs14.register({
    id: 'v1401',
    tab: 'difficulty',
    key: 'formulas',
    title: { ru: 'Каркас панелей', en: 'Panel framework' },
    aliases: 'меню поиск разделы more search panels',
    mount(root) {
      mount1++;
      details1 = dom.document.createElement('details');
      input1 = dom.document.createElement('input');
      input1.id = 'v1401Input';
      input1.value = '100';
      details1.append(input1);
      root.append(details1);
    },
    enter(_root, signal) { enter1++; lastSignal1 = signal; },
    localize(root, curLang) {
      root.setAttribute('data-test-lang', curLang);
    },
    leave() { leave1++; }
  }) === true, 'Register fixture sheet 1 (v1401)');

  check(bs14.register({
    tab: 'difficulty',
    key: 'guard',
    nn: '02',
    readOnly: false,
    labels: { ru: 'Защита', en: 'Defences' },
    load() {},
    paint() {}
  }) === true, 'Register fixture sheet 2 (v1402 via nn/labels)');

  check(bs14.register({ id: 'v1401', tab: 'difficulty', key: 'other', title: { ru: 'Дубль', en: 'Dup' } }) === false,
    'BS14 must reject duplicate id');
  check(bs14.register({ id: 'v1409', tab: 'difficulty', key: 'formulas', title: { ru: 'Дубль', en: 'Dup' } }) === false,
    'BS14 must reject duplicate tab/key');
  check(bs14.list().length === 2, 'Registry keeps exactly 2 fixture entries');

  const diffSec = dom.sectionByTab.get('difficulty');
  const oldHeader = diffSec.children.find(c => c.classList.contains('bs-page-header'));
  const oldPaneBase = dom.document.getElementById('dcPaneBase');
  const oldPaneLevels = dom.document.getElementById('dcPaneLevels');
  check(!diffSec.querySelector('details'), 'No generated sheet menu');

  // 4) Select sheet 1, verify DOM cover without mutating hidden/active, mount once, enter, leave, draft preservation
  difficultyLoadCalls = 0;
  historyPushes.length = 0;
  ctx.switchTab('difficulty', undefined, { v14: 'formulas', force: true });
  check(bs14.current() === 'v1401' && nav.currentView() === 'v1401', 'Active BS14 sheet is v1401 in BS14 and studioNav');
  check(difficultyLoadCalls === 0, 'Opening BS14 sheet skips parent tab loadDifficulty');
  check(diffSec.classList.contains('hidden') && !oldPaneBase.hidden && oldPaneLevels.classList.contains('hidden'),
    'Parent domain is inactive without changing its inner pane state');
  check(!dom.document.getElementById('v1401').hidden && dom.document.getElementById('v1402').hidden,
    'Only selected BS14 panel #v1401 is visible');
  check(mount1 === 1 && enter1 === 1 && lastSignal1 && lastSignal1.aborted === false,
    'mount called once and enter called with active AbortSignal');
  check(ctx.computeAdminCanonicalHash() === 'combat/formulas' && historyPushes.length === 1 && historyPushes[0] === '/#combat/formulas',
    'Canonical hash is difficulty/formulas and pushed once');

  // Edit input in sheet 1, switch to sheet 2, switch back to sheet 1 -> draft and mount count preserved
  input1.value = '145';
  ctx.switchTab('difficulty', undefined, { v14: 'guard', force: true });
  check(leave1 === 1 && lastSignal1.aborted === true && bs14.current() === 'v1402',
    'Switching to v1402 calls v1401.leave and aborts previous AbortSignal');
  ctx.switchTab('difficulty', undefined, { v14: 'formulas', force: true });
  check(mount1 === 1 && enter1 === 2 && input1.value === '145',
    'Re-entering v1401 does not re-mount and preserves input value');

  // 5) Localization RU -> EN -> RU without losing input
  check(dom.document.getElementById('v1401Title').textContent === 'Каркас панелей'
    && dom.document.getElementById('v1402Btn').textContent === 'Защита и криты',
    'RU labels match V14-01 contract');
  ctx.lang = 'en';
  bs14.localize();
  check(dom.document.getElementById('v1401Title').textContent === 'Panel framework'
    && dom.document.getElementById('v1402Btn').textContent === 'Defences and crits'
    && !/[а-яё]/i.test(dom.document.getElementById('v1401Title').textContent + dom.document.getElementById('v1402Btn').textContent)
    && input1.value === '145',
    'EN labels have 0 Cyrillic and localize preserves unsaved input');
  ctx.lang = 'ru';
  bs14.localize();

  // 6) studioNav two-sheet patchBaseline isolation, parent dirty badge aggregation, active-only save
  nav.baseline('v1401', () => draft1);
  nav.baseline('v1402', () => draft2);
  nav.register('v1401', { async save() { saveCalls1++; saved1 = { ...draft1 }; nav.patchBaseline('v1401', saved1); }, async discard() { draft1 = { ...saved1 }; nav.refresh('v1401'); } });
  nav.register('v1402', { async save() { saveCalls2++; saved2 = { ...draft2 }; nav.patchBaseline('v1402', saved2); }, async discard() { draft2 = { ...saved2 }; nav.refresh('v1402'); } });
  draft1.a = 120;
  draft1.b = 110;
  draft2.x = 130;
  nav.refresh('v1401');
  nav.refresh('v1402');
  const diffTabBtn = dom.document.getElementById('tabBtnCombat');
  check(nav.dirtyCount('v1401') === 2 && nav.dirtyCount('v1402') === 1 && diffTabBtn.classList.contains('has-draft')
    && !dom.unsavedBar.classList.contains('hidden') && dom.unsavedCount.textContent === '2',
    'Both sheets track independent dirtyCounts and aggregate has-draft onto parent tab');
  nav.patchBaseline('v1401', { a: 120 });
  check(nav.dirtyCount('v1401') === 1 && nav.dirtyCount('v1402') === 1,
    'patchBaseline on v1401 preserves remaining v1401 field and never clears v1402');
  nav.patchBaseline('v1401', { b: 110 });
  check(nav.dirtyCount('v1401') === 0 && nav.dirtyCount('v1402') === 1 && diffTabBtn.classList.contains('has-draft')
    && !dom.document.getElementById('v1401Btn').classList.contains('has-draft')
    && dom.document.getElementById('v1402Btn').classList.contains('has-draft'),
    'Clearing v1401 keeps parent tab has-draft while sibling v1402 remains dirty');

  // Switch to normal difficulty while v1402 is dirty: parent keeps has-draft, unsaved bar hides (active view is clean)
  ctx.switchTab('difficulty', undefined, { force: true });
  check(difficultyLoadCalls === 1, 'Returning to normal parent panel triggers deferred parent loadDifficulty once');
  check(bs14.current() === null && nav.currentView() === 'difficulty'
    && !oldHeader.hasAttribute('data-v14-covered') && !oldPaneBase.hasAttribute('data-v14-covered')
    && diffTabBtn.classList.contains('has-draft') && dom.unsavedBar.classList.contains('hidden'),
    'Leaving BS14 uncovers parent children, keeps parent has-draft badge, and hides unsaved bar for clean parent');
  check(!ctx.bsStorage.getSubtab('bs_admin_subtabs', 'v14:difficulty'),
    'Exiting to normal parent panel clears v14:<tab> subtab key');

  // Activate v1402 and save: only v1402 save handler runs
  ctx.switchTab('difficulty', undefined, { v14: 'guard', force: true });
  await nav.save();
  check(saveCalls2 === 1 && saveCalls1 === 0 && nav.dirtyCount('v1402') === 0 && !diffTabBtn.classList.contains('has-draft'),
    'studioNav.save() saves only active v1402 and clears parent has-draft once all children are clean');

  // 7) Route resolution priority, invalid fallback, preserved legacy/hub routes, blocked storage
  ctx.bsStorage.set('bs_admin_tab', 'difficulty');
  ctx.bsStorage.setSubtab('bs_admin_subtabs', 'v14:difficulty', 'formulas');
  const rSaved = ctx.resolveAdminRoute('');
  check(rSaved.tab === 'difficulty' && rSaved.v14 === 'formulas' && !rSaved.fromUrl, 'Empty URL restores saved v14:difficulty');
  const rExplicit = ctx.resolveAdminRoute('#difficulty/guard');
  check(rExplicit.tab === 'difficulty' && rExplicit.v14 === 'guard' && rExplicit.fromUrl, 'Explicit URL overrides saved v14');
  const rInvalid = ctx.resolveAdminRoute('#difficulty/nonexistent');
  check(rInvalid.tab === 'difficulty' && rInvalid.v14 === '' && rInvalid.fromUrl, 'Invalid explicit URL falls back to normal view without reading saved v14');
  const rLeague = ctx.resolveAdminRoute('#leagues/deepwater/dive');
  check(rLeague.tab === 'leagues' && rLeague.sub === 'deepwater' && rLeague.hashRest[1] === 'dive' && !rLeague.v14,
    'Existing League Hub #leagues/<card>/<inner> route stays intact');
  const rQol = ctx.resolveAdminRoute('#campaign/qol');
  const rFast = ctx.resolveAdminRoute('#campaign/fastcampaign');
  const rSkip = ctx.resolveAdminRoute('#campaign/skipcampaign');
  check(rQol.tab === 'campaign' && rQol.view === 'qol' && !rQol.v14
    && rFast.tab === 'campaign' && rFast.legacyFocus === '#panelFastCampaign' && !rFast.v14
    && rSkip.tab === 'campaign' && rSkip.sub === 'skip' && !rSkip.v14,
    'Existing #campaign/qol and legacy #campaign/fastcampaign/#campaign/skipcampaign routes stay intact');

  throwStorage = true;
  let threwOnBlocked = false;
  try {
    check(bs14.select('difficulty', 'formulas', { history: false }) === true, 'BS14.select works with blocked storage');
    check(ctx.resolveAdminRoute('#difficulty/guard').v14 === 'guard', 'resolveAdminRoute works with blocked storage');
    check(bs14.leave({ history: false }) === true, 'BS14.leave works with blocked storage');
  } catch { threwOnBlocked = true; }
  throwStorage = false;
  check(!threwOnBlocked, 'Blocked localStorage never throws in BS14 or routing');

  // 8) Quick-search VM fixture: RU/EN search, opts.v14 open + focus h2, old result exits BS14
  for (const [localeCode, query] of [['ru', 'меню поиск'], ['ru', 'Каркас панелей'], ['en', 'Panel framework'], ['en', 'panels']]) {
    ctx.lang = localeCode;
    const built = qs.build();
    const top = qs.results(built, query)[0]?.item;
    check(top && top.selector === '#v1401Title' && top.sub === 'v1401Btn' && top.tab === 'difficulty',
      `Quick-search (${localeCode}) "${query}" resolves #v1401Title via v1401Btn`);
  }
  ctx.lang = 'ru';
  qs.open();
  dom.jumpQuery.value = 'Каркас панелей';
  dom.jumpQuery.oninput();
  dom.jumpList.children[0].click();
  check(bs14.current() === 'v1401' && dom.document.getElementById('v1401Title').focused === true,
    'Ctrl+K choose opens v1401 via opts.v14 and focuses #v1401Title');
  // Choosing an old result exits BS14
  qs.open();
  dom.jumpQuery.value = 'Здоровье монстров';
  dom.jumpQuery.oninput();
  dom.jumpList.children[0].click();
  check(bs14.current() === null && !oldPaneBase.hasAttribute('data-v14-covered'),
    'Ctrl+K jump to legacy result exits BS14 and restores parent panel');

  // Back/Forward (fromHistory:true) never pushes duplicate history; parent click on same tab does not duplicate history
  historyPushes.length = 0;
  loc.hash = '#difficulty/formulas';
  ctx.switchTab('difficulty', undefined, { v14: 'formulas', fromHistory: true, force: true });
  check(bs14.current() === 'v1401' && historyPushes.length === 0, 'History restoration (fromHistory:true) writes 0 history entries');
  ctx.switchTab('difficulty');
  check(bs14.current() === null && historyPushes.length === 1 && historyPushes[0] === '/#difficulty',
    'Parent tab click exits BS14 and pushes /#difficulty once');
  ctx.switchTab('difficulty');
  check(historyPushes.length === 1, 'Repeated parent tab click on same tab does not duplicate history');

  // Ctrl+K target inside a closed <details> within a BS14 panel opens that <details>
  details1.open = false;
  qs.catalog.push(['difficulty//v1401Btn', '#v1401Input', 'Поле фикстуры', 'Fixture input', 'Тест details', 'Details test', 'fixturedetailstest']);
  ctx.lang = 'en';
  qs.open();
  dom.jumpQuery.value = 'fixturedetailstest';
  dom.jumpQuery.oninput();
  dom.jumpList.children[0].click();
  check(bs14.current() === 'v1401' && details1.open === true && input1.focused === true,
    'Ctrl+K target inside BS14 opens ancestor <details> and focuses control');
  qs.catalog.pop();
  ctx.lang = 'ru';

  // The hub and standalone sheets share the transport, including revisions changed by another sheet.
  {
    const app = scripts.get('js/app.js');
    let version = 5, config = { enabled: false }, posts = 0, errors = 0;
    const transport = vm.createContext({
      studioSignal: null, studioChangesState: null, scheduleChangesRefresh() {}, apiErrorMessage: () => 'conflict',
      toast() { errors++; },
      window: { async fetch(url, opts = {}) {
        if (opts.method === 'POST') {
          posts++;
          const body = JSON.parse(opts.body);
          check(!opts.signal && body.version === version, 'V14 save uses current unchanged section version');
          if (posts === 2) return { ok: false, status: 409, json: async () => ({ code: 'conflict' }) };
          config = body.config;
          version++;
        }
        return { ok: true, status: 200, json: async () => ({ ok: true, version, config }) };
      } }
    });
    vm.runInContext(app.slice(app.indexOf('const v14Baselines ='), app.indexOf('// Invalidate immediately on input')), transport);
    const url = '/api/v14/encounters';
    const write = version => transport.apiRequest(url, { method:'POST', body:JSON.stringify({ version, config:{ enabled:true } }) });
    await transport.apiRequest(url + '?player=test');
    version++;
    check((await write(5)).ok && posts === 1 && version === 7, 'Unrelated edit allows one rebased POST');
    check((await write(7)).status === 409 && posts === 2 && errors === 0, 'No retry or extra transport toast after activation conflict');
    config = { enabled:false };
    version++;
    check((await write(7)).status === 409 && posts === 2 && errors === 0, 'Concurrent section edit blocks stale overwrite');
  }

  // 9) V14-02 Admin API client helpers (getSection, saveSection, version tracking, X-BS-Skip-Revision: 1, 409 conflict, slug guard)
  {
    const apiLog = [];
    let mockServerVer = 5;
    let mockConflictNext = false;
    ctx.apiRequest = async (url, opts) => {
      const method = (opts?.method || 'GET').toUpperCase();
      apiLog.push({ url, method, headers: { ...(opts?.headers || {}) }, hasSignal: !!opts?.signal, body: opts?.body || null });
      if (method === 'GET' && url === '/api/v14/demo_sheet') {
        return { ok: true, status: 200, data: { ok: true, version: mockServerVer, config: { enabled: false, percent: 100 }, meta: { rows: [] } } };
      }
      if (method === 'POST' && url === '/api/v14/demo_sheet') {
        if (mockConflictNext) {
          mockConflictNext = false;
          return { ok: false, status: 409, code: 'conflict', message: 'conflict' };
        }
        const parsed = JSON.parse(opts.body);
        if (parsed.version !== mockServerVer) return { ok: false, status: 409, code: 'conflict', message: 'stale' };
        mockServerVer++;
        return { ok: true, status: 200, data: { ok: true, version: mockServerVer, config: parsed.config, meta: null } };
      }
      return { ok: false, status: 404, code: 'missing' };
    };

    const badSlug = await bs14.getSection('../secret');
    check(!badSlug.ok && badSlug.status === 400 && apiLog.length === 0, 'BS14.getSection rejects invalid slug before calling apiRequest');

    const ac = new AbortController();
    const got = await bs14.getSection('demo_sheet', { signal: ac.signal });
    check(got.ok && bs14.versionOf('demo_sheet') === 5 && apiLog[0].hasSignal === true,
      'BS14.getSection fetches via apiRequest with AbortSignal and records version');

    const savedBatch = await bs14.saveSection('demo_sheet', { enabled: true, percent: 120 }, { skipRevision: true });
    check(savedBatch.ok && bs14.versionOf('demo_sheet') === 6
      && apiLog[1].method === 'POST'
      && apiLog[1].headers['X-BS-Skip-Revision'] === '1'
      && apiLog[1].hasSignal === false
      && JSON.parse(apiLog[1].body).version === 5,
      'BS14.saveSection sends X-BS-Skip-Revision: 1 without view AbortSignal and advances tracked version');

    mockConflictNext = true;
    const conflictRes = await bs14.saveSection('demo_sheet', { enabled: true, percent: 130 });
    check(!conflictRes.ok && conflictRes.status === 409 && conflictRes.code === 'conflict' && conflictRes.conflict === true,
      'BS14.saveSection surfaces 409 conflict cleanly');
    bs14.clearVersion();
    check(bs14.versionOf('demo_sheet') === null, 'BS14.clearVersion resets tracked versions');
  }

  // 10) V14-02 static guards (portal isolation, single fetch in studio, no innerHTML in renderPortalV14Rules, RU/EN labels)
  {
    const guestHtmlV14 = read('portal.html');
    check(!guestHtmlV14.includes('v14.js') && !guestHtmlV14.includes('sync-bridge.js'),
      'portal.html must never include admin scripts v14.js or sync-bridge.js');
    check(!/\bfetch\s*\(/.test(v14Js), 'v14.js must never call fetch() directly (must use apiRequest)');
    const rulesSlice = portal.slice(portal.indexOf('function renderPortalV14Rules'), portal.indexOf("registerPortalSubView({\n    tab: 'patchnotes'"));
    check(rulesSlice.includes('/api/portal/v14/rules') && !rulesSlice.includes('innerHTML'),
      'renderPortalV14Rules must fetch /api/portal/v14/rules and build DOM without innerHTML');
    check(portal.includes("!url.startsWith('/api/portal/v14/')"),
      'portal.js viewRequest must not stale-cache /api/portal/v14/* reads');
  }

  // 11) Guest portal.js V14-02 #patchnotes/rules & static local navigation VM test (no v14.js or sync-bridge.js)
  {
    const pStore = new Map();
    const pLoc = { pathname: '/', search: '', hash: '#patchnotes/rules' };
    const pPushes = [];
    const pReplaces = [];
    const pDom = createMiniDom();
    const pTabsEl = pDom.document.createElement('div'); pTabsEl.id = 'pTabs';
    const pContentEl = pDom.document.createElement('div'); pContentEl.id = 'pContent';
    const pFindEl = pDom.document.createElement('button'); pFindEl.id = 'pFind';
    const pLangEl = pDom.document.createElement('button'); pLangEl.id = 'pLangBtn';
    const pTitleEl = pDom.document.createElement('h1'); pTitleEl.id = 'pTitle';
    const pBadgeEl = pDom.document.createElement('span'); pBadgeEl.id = 'pReadOnlyBadge';
    const pWelcomeEl = pDom.document.createElement('div'); pWelcomeEl.id = 'pWelcome';
    const pJumpTitle = pDom.document.createElement('strong'); pJumpTitle.id = 'jumpTitle';
    const pJumpClose = pDom.document.createElement('button'); pJumpClose.id = 'jumpClose';
    pDom.document.body.append(pTabsEl, pContentEl, pFindEl, pLangEl, pTitleEl, pBadgeEl, pWelcomeEl, pJumpTitle, pJumpClose);
    const portalCode = portal.replace(/  loadPortal\(\);\r?\n\}\)\(\);/,
      '  window.__portalTest = { registerPortalSubView, resolvePortalRoute, selectPortalTab, computePortalCanonicalHash, filterTabs, getActive: () => ({ tab: activeTab, sub: activePortalSub }), setData: d => { data = d; }, setLang: l => { lang = l; } };\n})();');
    let lastPortalSubSignal = null;
    const fetchedUrls = [];
    let rulesMode = 'empty'; // 'empty' | 'rows' | 'error'
    const pCtx = vm.createContext({
      document: pDom.document,
      URLSearchParams,
      AbortController,
      HTMLInputElement: function HTMLInputElement() {},
      HTMLElement: function HTMLElement() {},
      Event: function Event() {},
      setTimeout, clearTimeout, queueMicrotask,
      scrollTo() {},
      addEventListener() {},
      matchMedia: () => ({ matches: false }),
      location: pLoc,
      localStorage: {
        getItem: k => pStore.has(k) ? pStore.get(k) : null,
        setItem: (k, v) => pStore.set(k, String(v)),
        removeItem: k => pStore.delete(k)
      },
      history: {
        pushState(_s, _t, u) { pPushes.push(u); pLoc.hash = u.split('#')[1] ? '#' + u.split('#')[1] : ''; },
        replaceState(_s, _t, u) { pReplaces.push(u); pLoc.hash = u.split('#')[1] ? '#' + u.split('#')[1] : ''; }
      },
      patchI18N: dictionaries.patchI18N,
      TREE_I18N: dictionaries.TREE_I18N,
      CORE_I18N: dictionaries.CORE_I18N,
      patchNotes: { mount: () => {} },
      corePanel: Object.assign(() => {}, { setView: () => {} }),
      labyrinthMap: () => {},
      filterStudio: () => {},
      mountTrees: () => {},
      mountDropFeedPortal: () => {},
      mountDeathRecapPortal: () => {},
      fetch: async (url, opts) => {
        fetchedUrls.push({ url, signal: opts?.signal || null });
        if (String(url).startsWith('/api/portal/v14/rules')) {
          if (rulesMode === 'error') return { ok: false, status: 503, json: async () => ({ ok: false, code: 'unavailable' }) };
          if (rulesMode === 'rows') {
            const isEn = String(url).includes('lang=en');
            return {
              ok: true,
              status: 200,
              json: async () => ({
                ok: true,
                page: 1,
                total: 1,
                rows: [{ slug: 'guard', title: isEn ? 'Defences <safe>' : 'Защита <safe>', value: isEn ? 'Armour 120%' : 'Броня 120%' }]
              })
            };
          }
          return { ok: true, status: 200, json: async () => ({ ok: true, page: 1, total: 0, rows: [] }) };
        }
        return { ok: true, status: 200, json: async () => ({ portal: { title: 'Test' }, counts: { ladderEnabled: true } }) };
      }
    });
    pCtx.window = pCtx;
    vm.runInContext(polishJs, pCtx, { filename: 'ui-polish.js' });
    loadGuestModules(pCtx);
    vm.runInContext(portalCode, pCtx, { filename: 'portal.js' });
    const ptApi = pCtx.window.__portalTest;
    ptApi.setData({ portal: { title: 'Test' }, counts: { ladderEnabled: true } });

    // The primary navigation plus More cover all nine existing data routes.
    const guestRoutes = 'home,dropfeed,ladder,patchnotes,mirage,uniques,more';
    check(Array.from(pTabsEl.children, el => el.dataset.ptab).join() === guestRoutes, 'Primary guest tabs and order');
    const directory = pDom.document.createElement('div');
    pCtx.bsPortalShell.directory(directory, 'ru', () => {});
    check(Array.from(directory.children[1].children, el => el.dataset.ptab).join() ===
      'mirage,uniques,challenges,core,cosmetics,filter,labyrinth,trees,deaths', 'Complete guest directory and mobile routes');
    check(ptApi.getActive().tab === 'patchnotes' && ptApi.getActive().sub === 'rules'
      && ptApi.computePortalCanonicalHash() === 'patchnotes/rules',
      'F5 boot at #patchnotes/rules resolves built-in rules subview immediately');
    check(ptApi.registerPortalSubView({ tab: 'patchnotes', key: 'rules', title: { ru: 'Дубль', en: 'Dup' }, render() {} }) === false,
      'Portal rejects duplicate registration of built-in patchnotes/rules');

    // Render empty RU rules -> exact V14-02 DOM IDs and labels
    rulesMode = 'empty';
    ptApi.selectPortalTab('patchnotes', { subView: 'rules', force: true, renew: true });
    await new Promise(r => setTimeout(r, 0));
    check(pDom.document.getElementById('v1402Title')?.textContent === 'Баланс лиги'
      && pDom.document.getElementById('v1402Main')?.textContent === 'Настройки сервера'
      && pDom.document.getElementById('v1402Second')?.textContent === 'Действующие изменения'
      && pDom.document.getElementById('v1402More')?.textContent === 'Действуют стандартные правила'
      && !pDom.document.getElementById('v1402State')?.querySelector('details')
      && Array.from(pTabsEl.children, el => el.dataset.ptab).join() === guestRoutes
      && pContentEl.querySelector('[data-portal-v14-subtabs="patchnotes"]') !== null,
      'Guest #patchnotes/rules empty RU view matches V14-02 labels and renders inside #pContent');

    // Render active EN rows -> 0 Cyrillic in EN, safe textContent
    rulesMode = 'rows';
    ptApi.setLang('en');
    ptApi.selectPortalTab('patchnotes', { subView: 'rules', force: true, renew: true });
    await new Promise(r => setTimeout(r, 0));
    const enTitle = pDom.document.getElementById('v1402Title')?.textContent || '';
    const enMain = pDom.document.getElementById('v1402Main')?.textContent || '';
    const enSecond = pDom.document.getElementById('v1402Second')?.textContent || '';
    const rowsTbody = pDom.document.getElementById('v1402Rows');
    check(enTitle === 'League balance' && enMain === 'Server settings' && enSecond === 'Active changes'
      && !/[а-яё]/i.test(enTitle + enMain + enSecond + (pDom.document.getElementById('v1402Count')?.textContent || ''))
      && rowsTbody && rowsTbody.children.length === 1 && rowsTbody.children[0].children[0].textContent === 'Defences <safe>',
      'Guest #patchnotes/rules EN view has 0 Cyrillic and renders rows via safe textContent');

    // GET error -> renders EXACTLY ONE retry button and retrying succeeds
    rulesMode = 'error';
    ptApi.selectPortalTab('patchnotes', { subView: 'rules', force: true, renew: true });
    await new Promise(r => setTimeout(r, 0));
    const stateNode = pDom.document.getElementById('v1402State');
    const retryBtns = stateNode ? stateNode.querySelectorAll('button') : [];
    check(retryBtns.length === 1 && retryBtns[0].id === 'v1402Retry' && retryBtns[0].textContent === 'Retry',
      'Guest #patchnotes/rules GET error renders exactly one Retry button');
    rulesMode = 'empty';
    retryBtns[0].click();
    await new Promise(r => setTimeout(r, 0));
    check(pDom.document.getElementById('v1402More')?.textContent === 'Default server rules apply'
      && !pDom.document.getElementById('v1402State')?.querySelector('details'),
      'Clicking single Retry button reloads #patchnotes/rules cleanly in EN with clean default text (no details wrapper)');

    // Guest Ctrl+K finds patchnotes/rules in both RU and EN
    ptApi.setLang('ru');
    pDom.jumpQuery.value = 'правила';
    ptApi.filterTabs();
    check(pDom.jumpList.children.some(btn => btn.textContent.includes('Правила')),
      'Guest Ctrl+K palette finds #patchnotes/rules in RU');
    ptApi.setLang('en');
    pDom.jumpQuery.value = 'rules';
    ptApi.filterTabs();
    check(pDom.jumpList.children.some(btn => btn.textContent.includes('Rules')),
      'Guest Ctrl+K palette finds #patchnotes/rules in EN');
    ptApi.setLang('ru');

    // Generic subview registration, abort signal on tab switch, unknown fallback, and storage restore
    check(ptApi.registerPortalSubView({ tab: 'core', key: 'variants', title: { ru: 'Дубль', en: 'Dup' }, render() {} }) === false,
      'Portal rejects duplicate built-in core/variants subview key');
    check(ptApi.registerPortalSubView({ tab: 'trees', key: 'seeds', title: { ru: 'Дубль', en: 'Dup' }, render() {} }) === false,
      'Portal rejects duplicate built-in trees/seeds subview key');
    check(ptApi.resolvePortalRoute('patchnotes', '#core/seeds') === 'trees' && ptApi.getActive().sub === 'seeds',
      'Portal keeps legacy #core/seeds hash redirecting cleanly to #trees/seeds');
    check(ptApi.registerPortalSubView({ tab: 'core', key: 'demo_sub', title: { ru: 'Демо', en: 'Demo' }, render(_host, c) { lastPortalSubSignal = c.signal; } }) === true,
      'Portal registers additional static read-only subview');
    check(ptApi.registerPortalSubView({ tab: 'core', key: 'demo_sub', title: { ru: 'Дубль', en: 'Dup' }, render() {} }) === false,
      'Portal rejects duplicate custom subview key');
    ptApi.selectPortalTab('core', { subView: 'demo_sub', force: true, renew: true });
    check(lastPortalSubSignal && lastPortalSubSignal.aborted === false, 'Custom subview receives active AbortSignal');
    ptApi.selectPortalTab('patchnotes', { subView: 'rules', force: true, renew: true });
    check(lastPortalSubSignal.aborted === true, 'Switching guest tab cancels previous subview read signal');
    ptApi.selectPortalTab('core');
    check(ptApi.getActive().tab === 'core' && ptApi.getActive().sub === '', 'Switching away clears activePortalSub');
    check(ptApi.resolvePortalRoute('home', '#rules') === 'patchnotes' && ptApi.getActive().sub === 'rules',
      'Guest league rules deep link must open the Rules subview');
    check(ptApi.resolvePortalRoute('patchnotes', '#patchnotes/unknown') === 'patchnotes' && ptApi.getActive().sub === '',
      'Unknown guest subview URL falls back cleanly without using saved v14 subview');
    check(ptApi.resolvePortalRoute('patchnotes', '') === 'core', 'Empty URL restores saved guest tab');
    pCtx.bsStorage.set('bs_portal_tab', 'patchnotes');
    check(ptApi.resolvePortalRoute('patchnotes', '') === 'patchnotes' && ptApi.getActive().sub === 'rules',
      'Empty URL restores saved guest v14:patchnotes subview from bs_portal_subtabs');
    ptApi.selectPortalTab('patchnotes');
    check(!pCtx.bsStorage.getSubtab('bs_portal_subtabs', 'v14:patchnotes'),
      'Returning to parent guest tab clears saved v14:<tab> key');
  }

  // 12) V14-03 Command Protection checks: DOM contract, RU/EN pairs, #access/firewall route, Ctrl+K 'атлас' -> #v1403Title,
  //     single Save/Discard action pair, legacy /petloot draft removal preserving sibling unsaved draft, and 0 guest portal exposure.
  {
    const accessSection = pageHtml('server');
    const fwEnPos = accessSection.indexOf('id="aFirewallEnabled"');
    const fwModePos = accessSection.indexOf('id="aFirewallMode"');
    const v03Pos = accessSection.indexOf('id="v1403Card"');
    check(fwEnPos > 0 && fwModePos > fwEnPos && v03Pos > fwEnPos && v03Pos < fwModePos
      && accessSection.includes('<h2 id="v1403Title" tabindex="-1"')
      && accessSection.includes('id="v1403Main"')
      && accessSection.includes('id="v1403Second"')
      && accessSection.includes('id="v1403More"')
      && accessSection.includes('id="v1403Rows"')
      && accessSection.includes('id="v1403LegacyBox"'),
      'V14-03 inline command protection block sits beside #aFirewallEnabled (before #aFirewallMode) with required v1403 IDs');
    check((html.match(/id="bsUnsavedBar"/g) || []).length === 1,
      'V14-03 keeps strictly one global #bsUnsavedBar');
    const v1403Slice = accessSection.slice(v03Pos, accessSection.indexOf('id="aRespecAccess"'));
    check(!/btnSave|btnReset|bsUnsaved/i.test(v1403Slice),
      'V14-03 card does not duplicate Save/Reset or unsaved bar actions');
    check(!read('portal.html').includes('v1403') && !portal.includes('v1403') && !portal.includes('/api/access/'),
      'V14-03 adds zero guest portal routes or ACL data');

    const accRu = dictionaries.ACCESS_I18N.ru;
    const accEn = dictionaries.ACCESS_I18N.en;
    check(accRu.v1403Title === 'Защита команд' && accEn.v1403Title === 'Command protection'
      && accRu.v1403Main === 'Защищённые команды' && accEn.v1403Main === 'Protected commands'
      && accRu.v1403Second === 'Удалить старое правило' && accEn.v1403Second === 'Remove old rule'
      && accRu.v1403More === 'Только администраторы' && accEn.v1403More === 'Administrators only',
      'V14-03 ACCESS_I18N RU/EN pairs match exact ticket contract');

    const accConfigCs = read('../Server/AccessConfig.cs');
    const defWlBlock = accConfigCs.slice(accConfigCs.indexOf('DefaultWhitelist'), accConfigCs.indexOf('DefaultBlacklist'));
    check(!defWlBlock.includes('"petloot"'), 'V14-03 Server/AccessConfig.cs DefaultWhitelist omits petloot');

    const accessJs = scripts.get('js/tab-access.js');
    const renderV03Slice = accessJs.slice(accessJs.indexOf('function renderV1403CommandProtection'), accessJs.indexOf('function renderCommandChips'));
    check(!renderV03Slice.includes('innerHTML'), 'V14-03 renderV1403CommandProtection builds DOM without innerHTML');

    // Route #access/firewall resolves cleanly
    const rAccessFw = ctx.resolveAdminRoute('#access/firewall');
    check(rAccessFw.tab === 'access' && rAccessFw.sub === 'firewall' && !rAccessFw.v14 && rAccessFw.fromUrl,
      'V14-03 #access/firewall resolves to access tab and firewall subtab');

    // Ctrl+K search: 'атлас' matches #v1403Title at top rank; 'защита команд', 'command protection', 'атлас шахта', 'sulphite' return #v1403Title first
    for (const localeCode of ['ru', 'en']) {
      ctx.lang = localeCode;
      const items = qs.build();
      const atlasRes = qs.results(items, 'атлас');
      const atlasHit = atlasRes.find(r => r.item.selector === '#v1403Title');
      check(atlasHit && atlasHit.rank === atlasRes[0].rank && atlasHit.item.tab === 'access' && atlasHit.item.sub === 'aSubBtnFirewall',
        `V14-03 Ctrl+K (${localeCode}) "атлас" finds #v1403Title at top rank in access/firewall`);
      for (const q of ['защита команд', 'command protection', 'атлас шахта', 'sulphite']) {
        const first = qs.results(items, q)[0]?.item;
        check(first && first.selector === '#v1403Title' && first.tab === 'access' && first.sub === 'aSubBtnFirewall',
          `V14-03 Ctrl+K (${localeCode}) "${q}" resolves first to #v1403Title`);
      }
    }
    // Choosing #v1403Title via Ctrl+K activates access panel and focuses #v1403Title
    ctx.lang = 'ru';
    qs.open();
    dom.jumpQuery.value = 'защита команд';
    dom.jumpQuery.oninput();
    dom.jumpList.children[0].click();
    check(dom.document.getElementById('tabBtnServer').classList.contains('active')
      && dom.document.getElementById('v1403Title').focused === true,
      'V14-03 Ctrl+K choose opens access/firewall and focuses #v1403Title');

    // Interactive VM check of tab-access.js V14-03 rendering, legacy petloot removal, and sibling draft preservation
    const aDom = createMiniDom();
    const mk = (tag, id, extra = {}) => {
      const el = aDom.document.createElement(tag);
      el.id = id;
      for (const [k, v] of Object.entries(extra)) el[k] = v;
      aDom.document.body.append(el);
      return el;
    };
    const v1403Title = mk('h2', 'v1403Title');
    const v1403Status = mk('span', 'v1403Status');
    const v1403Main = mk('strong', 'v1403Main');
    const v1403Count = mk('span', 'v1403Count');
    const v1403Note = mk('div', 'v1403Note');
    const v1403LegacyBox = mk('div', 'v1403LegacyBox', { hidden: true });
    const v1403LegacyText = mk('div', 'v1403LegacyText');
    const v1403Second = mk('button', 'v1403Second');
    const v1403More = mk('summary', 'v1403More');
    const v1403ThCmd = mk('th', 'v1403ThCmd');
    const v1403ThArea = mk('th', 'v1403ThArea');
    const v1403ThPolicy = mk('th', 'v1403ThPolicy');
    const v1403Rows = mk('tbody', 'v1403Rows');
    const aCmdChips = mk('div', 'aCmdChips');
    const aBugStatus = mk('strong', 'aBugStatus');
    const aPortalPort = mk('input', 'aPortalPort', { value: '7076' });
    let navRefreshes = 0;
    const toasts = [];
    const accVm = vm.createContext({
      document: aDom.document,
      $: id => aDom.document.getElementById(id),
      lang: 'ru',
      esc: s => String(s),
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      toast: msg => toasts.push(msg),
      studioNav: {
        baseline() {},
        refresh(tab) { if (tab === 'access') navRefreshes++; },
        register() {}
      },
      CSS: { escape: s => String(s) },
      URLSearchParams
    });
    vm.runInContext(accessJs, accVm, { filename: 'tab-access.js' });

    // Check 7 protected commands, firewall OFF neutrality, firewall ON policy, legacy petloot warning + manual removal preserving sibling draft
    vm.runInContext(`
      accessDraft.commandFirewallEnabled = false;
      accessDraft.firewallMode = 'whitelist';
      accessDraft.whitelistCommands = ['played', 'pet', 'petloot'];
      accessDraft.adminAccounts = ['Boss'];
      accessDraft.portalTitle = 'Sibling Draft Title';
      renderV1403CommandProtection();
    `, accVm);
    const cmdsRendered = v1403Rows.children.map(tr => tr.children[0].children[0].textContent);
    const expected7 = ['/atlas_unlock', '/atlas_complete', '/atlas_reset', '/atlas_scry', '/delve_crawler', '/sulphite', '/delve_chart'];
    check(cmdsRendered.join(',') === expected7.join(',')
      && v1403Title.textContent === 'Защита команд'
      && v1403Main.textContent === 'Защищённые команды'
      && v1403Second.textContent === 'Удалить старое правило'
      && v1403More.textContent === 'Только администраторы'
      && v1403Count.textContent === '7'
      && v1403Status.textContent === 'Защита выключена · 7 команд'
      && v1403LegacyBox.hidden === false,
      'V14-03 VM renders 7 protected commands, RU labels, firewall-off neutrality, and shows legacy /petloot banner');

    // Switch to EN + firewall ON -> 0 Cyrillic, active status, sibling draft preserved
    vm.runInContext(`
      lang = 'en';
      accessDraft.commandFirewallEnabled = true;
      renderV1403CommandProtection();
    `, accVm);
    const enJoined = [v1403Title.textContent, v1403Main.textContent, v1403Second.textContent, v1403More.textContent,
      v1403Status.textContent, v1403Note.textContent, v1403LegacyText.textContent, v1403ThCmd.textContent, v1403ThArea.textContent, v1403ThPolicy.textContent].join(' ');
    check(v1403Title.textContent === 'Command protection'
      && v1403Status.textContent === 'Protection on · 7 commands'
      && !/[а-яё]/i.test(enJoined)
      && v1403Rows.children.every(tr => tr.children[2].children[0].textContent === 'Administrators only'),
      'V14-03 VM renders EN labels with 0 Cyrillic and active protection status');

    // Click removeLegacyPetlootRule -> removes ONLY petloot, hides banner, notifies studioNav, preserves sibling draft fields
    vm.runInContext('removeLegacyPetlootRule();', accVm);
    const afterDraft = vm.runInContext('({ wl: [...accessDraft.whitelistCommands], admins: [...accessDraft.adminAccounts], title: accessDraft.portalTitle, fw: accessDraft.commandFirewallEnabled })', accVm);
    check(v1403LegacyBox.hidden === true
      && !afterDraft.wl.includes('petloot')
      && afterDraft.wl.includes('played') && afterDraft.wl.includes('pet')
      && afterDraft.admins.includes('Boss')
      && afterDraft.title === 'Sibling Draft Title'
      && afterDraft.fw === true
      && navRefreshes === 1 && toasts.length === 1,
      'V14-03 removing legacy /petloot updates draft, hides warning, refreshes studioNav, and preserves sibling draft');
    check(aBugStatus.textContent.includes('cannot use /bug'), 'Inherited whitelist shows player /bug denial');
    vm.runInContext("accessDraft.bugCommandAccess = 'all'; renderBugPolicy();", accVm);
    check(aBugStatus.textContent === 'Players can use /bug.', 'Explicit /bug policy takes precedence');
    void aCmdChips; void aPortalPort;
  }

  {
    const treeUi = scripts.get('js/tree-multipliers.js');
    check(treeUi && html.includes('id="treePointsLink" href="#qol/progression"') && ids.has('treePointsPanel')
      && scripts.get('js/tab-difficulty.js').includes('run: bsTreePoints.save')
      && treeUi.includes('X-BS-Tree') && !treeUi.includes('innerHTML')
      && !read('portal.html').includes('tree-multipliers.js') && !portal.includes('/api/tree-multipliers'),
      'P6.10b tree multipliers, campaign save and preflight are admin only');
    for (const language of ['ru', 'en']) {
      const treeVm = { lang: language, window: {}, bsDom: { el: () => {} } };
      const reasons = vm.runInNewContext(treeUi.replace('return { read, load, dirty, validate,', 'return { reason, fields, read, load, dirty, validate,')
        + '\nwindow.bsTreePoints', treeVm);
      check(reasons.fields.map(f => f[0] + ':' + f[3] + '-' + f[4]).join() ===
        'level:1-100,books:0-10000,ascendancy:0-1,wildwood:0-1,atlas:0-10000',
        'P6.10b independent multiplier inputs and safe limits');
      const codes = ['lockout', 'external', 'level_conflict', 'atlas_unavailable', 'unsafeAscendancy',
        'unsafeWildwood', 'incomplete', 'passives', 'ascendancy', 'wildwood', 'atlas'];
      check(codes.every(code => reasons.reason(code) && /[а-яё]/i.test(reasons.reason(code)) === (language === 'ru'))
        && reasons.reason('unsafeWildwood').includes(language === 'ru' ? 'вход' : 'login'),
        'P6.10b lockout diagnostics ' + language);
    }
  }
  // 13) V14-04 Progression Synchronization checks: static DOM in #panelCampaign next to #panelFastCampaign,
  //     untouched #panelQol/#panelFastCampaign/#presetBarFastCampaign/#panelSkipCampaign, RU/EN contract pairs,
  //     route #campaign/progression, Ctrl+K 'опыт' -> #v1404Title, no second save bar, no innerHTML/fetch,
  //     0 guest portal exposure, and full interactive VM check (diagnostics, mismatch, server-wide, drop curve, league rules).
  {
    const campGroupSection = html.split('id="groupCampaign"')[1]?.split('</section>')[0] || '';
    const qolEndIdx = campGroupSection.indexOf('id="panelCampaign"');
    const qolSlice = campGroupSection.slice(0, qolEndIdx);
    const campSlice = campGroupSection.slice(qolEndIdx);
    const fastIdx = campSlice.indexOf('id="panelFastCampaign"');
    const skipIdx = campSlice.indexOf('id="panelSkipCampaign"');
    const v04Idx = campSlice.indexOf('id="v1404Card"');
    check(!qolSlice.includes('v1404'), 'V14-04 must never be placed inside #panelQol');
    check(fastIdx > 0 && skipIdx > fastIdx && v04Idx > fastIdx && v04Idx < skipIdx
      && campSlice.includes('id="presetBarFastCampaign"')
      && campSlice.includes('id="v1404Btn"')
      && campSlice.includes('<h2 id="v1404Title" tabindex="-1"')
      && campSlice.includes('id="v1404Main"')
      && campSlice.includes('id="v1404Second"')
      && campSlice.includes('id="v1404More"')
      && campSlice.includes('id="v1404Refund"')
      && campSlice.includes('id="v1404Drop"')
      && campSlice.includes('id="v1404League"')
      && campSlice.includes('id="v1404On"'),
      'V14-04 card lives inside #panelCampaign right after #panelFastCampaign with all required DOM IDs');

    const v04CardSlice = campSlice.slice(v04Idx, skipIdx);
    check(!/btnSave|btnReset|bsUnsaved/i.test(v04CardSlice) && (html.match(/id="bsUnsavedBar"/g) || []).length === 1,
      'V14-04 has no second save/unsaved bar');
    const diagTableSlice = v04CardSlice.slice(v04CardSlice.indexOf('id="v1404DiagRows"'), v04CardSlice.indexOf('id="v1404LeagueRow"'));
    check(!/<input\b|<select\b|<textarea\b/i.test(diagTableSlice),
      'V14-04 diagnostics table is strictly read-only (0 input controls)');

    const progJs = scripts.get('js/v14-progression.js') || '';
    check(Boolean(progJs)
      && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(progJs)
      && !/\bfetch\s*\(/.test(progJs)
      && !read('portal.html').includes('v14-progression.js')
      && !read('portal.html').includes('v1404')
      && !portal.includes('v1404')
      && !portal.includes('/api/v14/progression'),
      'V14-04 JS uses pure DOM + apiRequest via BS14 and has 0 guest portal exposure');

    const prRu = dictionaries.V14_PROG_I18N.ru;
    const prEn = dictionaries.V14_PROG_I18N.en;
    check(prRu.btn === 'Синхронизация прогрессии' && prEn.btn === 'Progression sync'
      && prRu.title === 'Синхронизация прогрессии' && prEn.title === 'Progression sync'
      && prRu.main === 'Опыт' && prEn.main === 'Experience'
      && prRu.second === 'Предел уровня' && prEn.second === 'Level cap'
      && prRu.more === 'Очки за уровень' && prEn.more === 'Points per level'
      && prRu.refund === 'Вернуть потерю XP · весь сервер' && prEn.refund === 'Recover lost XP · server-wide'
      && prRu.drop === 'Сдвиг · потеря за уровень · предел' && prEn.drop === 'Offset · loss per level · cap'
      && prRu.league === 'Правила лиги · опыт камней' && prEn.league === 'League rules · gem XP'
      && prRu.on === 'Включить' && prEn.on === 'Enable',
      'V14-04 V14_PROG_I18N matches exact RU/EN contract labels');

    const allProgText = Object.values(prRu).concat(Object.values(prEn)).filter(v => typeof v === 'string').join(' ');
    check(!/\b(?:client\.db|zero-alloc|fx_quantities|permyriad|experience_multiplier|drop_penalty_level_offset|LevelDifferencePenaltyHook)\b/i.test(allProgText),
      'V14-04 user-facing RU/EN copy excludes internal DB/table/raw ID jargon');

    // Route resolution: #campaign/progression resolves cleanly while preserving legacy #campaign/fastcampaign & #campaign/skipcampaign
    const rProg = ctx.resolveAdminRoute('#campaign/progression');
    check(rProg.tab === 'campaign' && rProg.view === 'campaign' && rProg.sub === 'campaign'
      && rProg.progressionRoute === true && rProg.legacyFocus === '#v1404Title' && rProg.fromUrl === true && !rProg.v14,
      'V14-04 #campaign/progression resolves to campaign/campaign with progression focus');

    // Ctrl+K search: 'опыт' and progression queries resolve to #v1404Title via campaign/campaign/v1404Btn
    for (const localeCode of ['ru', 'en']) {
      ctx.lang = localeCode;
      const items = qs.build();
      for (const q of ['опыт', 'синхронизация прогрессии', 'progression sync', 'опыт камней', 'penalty drop']) {
        const top = qs.results(items, q)[0]?.item;
        check(top && top.selector === '#v1404Title' && top.tab === 'campaign' && top.view === 'campaign' && top.sub === 'v1404Btn',
          `V14-04 Ctrl+K (${localeCode}) "${q}" resolves first to #v1404Title in campaign/campaign`);
      }
    }
    ctx.lang = 'ru';
    qs.open();
    dom.jumpQuery.value = 'опыт';
    dom.jumpQuery.oninput();
    dom.jumpList.children[0].click();
    check(dom.document.getElementById('tabBtnCampaign').classList.contains('active')
      && dom.document.getElementById('v1404Title').focused === true,
      'V14-04 Ctrl+K "опыт" activates campaign tab and focuses #v1404Title');

    // Interactive VM test of v14-progression.js
    const pDom = createMiniDom();
    const mk = (tag, id, extra = {}) => {
      const el = pDom.document.createElement(tag);
      el.id = id;
      for (const [k, v] of Object.entries(extra)) el[k] = v;
      pDom.document.body.append(el);
      return el;
    };
    const els = {
      btn: mk('button', 'v1404Btn'),
      card: mk('div', 'v1404Card'),
      title: mk('h2', 'v1404Title', { tabindex: '-1' }),
      status: mk('span', 'v1404Status'),
      globalBadge: mk('span', 'v1404GlobalBadge'),
      on: mk('input', 'v1404On', { type: 'checkbox', checked: false }),
      onLbl: mk('span', 'v1404OnLabel'),
      refresh: mk('button', 'v1404Refresh'),
      loadErr: mk('div', 'v1404LoadErr', { hidden: true }),
      loadErrText: mk('span', 'v1404LoadErrText'),
      retry: mk('button', 'v1404Retry'),
      hookBanner: mk('div', 'v1404HookBanner', { hidden: true }),
      refundLbl: mk('label', 'v1404Refund'),
      refundRange: mk('input', 'v1404RefundRange', { type: 'range', value: '0' }),
      refundVal: mk('input', 'v1404RefundVal', { type: 'number', value: '0' }),
      refundReset: mk('button', 'v1404RefundReset', { hidden: true }),
      refundErr: mk('div', 'v1404RefundErr', { hidden: true }),
      refundPreview: mk('div', 'v1404RefundPreview'),
      dropLbl: mk('strong', 'v1404Drop'),
      dropSupBadge: mk('span', 'v1404DropSuppressed', { hidden: true }),
      dropHint: mk('div', 'v1404DropHint'),
      dropSupBanner: mk('div', 'v1404DropSuppressedBanner', { hidden: true }),
      dropOffLbl: mk('span', 'v1404DropOffsetLbl'),
      dropOff: mk('input', 'v1404DropOffset', { type: 'number', value: '' }),
      dropPerLbl: mk('span', 'v1404DropPerLvlLbl'),
      dropPer: mk('input', 'v1404DropPerLvl', { type: 'number', value: '' }),
      dropCapLbl: mk('span', 'v1404DropCapLbl'),
      dropCap: mk('input', 'v1404DropCap', { type: 'number', value: '' }),
      dropErr: mk('div', 'v1404DropErr', { hidden: true }),
      dropExample: mk('div', 'v1404DropExample'),
      diagSummaryText: mk('span', 'v1404DiagSummaryText'),
      mismatchBadge: mk('span', 'v1404MismatchBadge', { hidden: true }),
      thMetric: mk('th', 'v1404ThMetric'),
      thBase: mk('th', 'v1404ThBase'),
      thActual: mk('th', 'v1404ThActual'),
      thState: mk('th', 'v1404ThState'),
      main: mk('th', 'v1404Main'),
      mainBase: mk('td', 'v1404MainBase'),
      mainActual: mk('td', 'v1404MainActual'),
      mainState: mk('td', 'v1404MainState'),
      second: mk('th', 'v1404Second'),
      secondBase: mk('td', 'v1404SecondBase'),
      secondActual: mk('td', 'v1404SecondActual'),
      secondState: mk('td', 'v1404SecondState'),
      more: mk('th', 'v1404More'),
      moreBase: mk('td', 'v1404MoreBase'),
      moreActual: mk('td', 'v1404MoreActual'),
      moreState: mk('td', 'v1404MoreState'),
      league: mk('strong', 'v1404League'),
      playerSelect: mk('select', 'v1404PlayerSelect', { hidden: true }),
      leagueVal: mk('span', 'v1404LeagueVal'),
      dcCampEnabled: mk('input', 'dcCampEnabled', { type: 'checkbox', checked: false }),
      dcNoDropPen: mk('input', 'dcNoDropPen', { type: 'checkbox', checked: false }),
    };

    let mockMode = 'mismatch';
    let lastSaveCall = null;
    let baselinePatches = 0;
    let navRefreshes = 0;
    const progToasts = [];
    const progVm = vm.createContext({
      document: pDom.document,
      $: id => pDom.document.getElementById(id),
      lang: 'ru',
      structuredClone,
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      bsView: () => new AbortController().signal,
      toast: (msg, kind) => progToasts.push({ msg, kind }),
      studioNav: {
        patchBaseline(tab) { if (tab === 'campaign') baselinePatches++; },
        refresh(tab) { if (tab === 'campaign') navRefreshes++; },
        syncUnsavedBar() {},
      },
      BS14: {
        async getSection(slug) {
          if (slug !== 'progression') return { ok: false, status: 404 };
          if (mockMode === 'error') return { ok: false, status: 503 };
          if (mockMode === 'unavailable') {
            return {
              ok: true, status: 200,
              data: {
                ok: true, version: 3,
                config: { enabled: false, xpRefundPct: 0, drop: {} },
                meta: {
                  rows: [
                    { key: 'experience_multiplier', base: 1, actual: 1, owned: false, mismatch: false, conflict: false },
                    { key: 'max_level', base: 100, actual: 100, owned: false, mismatch: false, conflict: false },
                    { key: 'passive_points_per_level', base: 1, actual: 1, owned: false, mismatch: false, conflict: false },
                  ],
                  hook: 'free',
                  leagueRules: { available: false },
                  gemXp: null,
                  global: true,
                  dropCurve: { enabled: true, suppressedByCampaign: false, baseOffset: 2, basePerLevelPct: 2.5, baseCap: 68, effectiveOffset: 2, effectivePerLevelPct: 2.5, effectiveCap: 68, exampleMultiplierPct: 85, formulaOverrideActive: false },
                  onlinePlayers: [],
                  selectedPlayer: null,
                }
              }
            };
          }
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: 4,
              config: { enabled: false, xpRefundPct: 0, drop: {} },
              meta: {
                rows: [
                  { key: 'experience_multiplier', base: 3, actual: 7, owned: false, mismatch: true, conflict: false },
                  { key: 'max_level', base: 100, actual: 80, owned: true, mismatch: false, conflict: false },
                  { key: 'passive_points_per_level', base: 1, actual: 3, owned: false, mismatch: true, conflict: true },
                ],
                hook: 'foreign',
                leagueRules: { available: true, league: 'Ruthless', hardMode: true, gemXpMultiplier: 0.3, craftingBench: false, itemDropMultiplier: 1, goldMultiplier: 1, equipmentRarityMultiplier: 1 },
                gemXp: 0.3,
                global: true,
                dropCurve: { enabled: false, suppressedByCampaign: true, baseOffset: 2, basePerLevelPct: 2.5, baseCap: 68, effectiveOffset: 2, effectivePerLevelPct: 2.5, effectiveCap: 68, exampleMultiplierPct: 100, formulaOverrideActive: false },
                onlinePlayers: [{ id: 'p1', name: 'ExileOne', league: 'Ruthless' }],
                selectedPlayer: 'ExileOne',
              }
            }
          };
        },
        async saveSection(slug, config, opts) {
          lastSaveCall = { slug, config, opts };
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: 5,
              config,
              meta: {
                rows: [
                  { key: 'experience_multiplier', base: 1, actual: 1, owned: false, mismatch: false, conflict: false },
                  { key: 'max_level', base: 100, actual: 100, owned: false, mismatch: false, conflict: false },
                  { key: 'passive_points_per_level', base: 1, actual: 1, owned: false, mismatch: false, conflict: false },
                ],
                hook: config.enabled && config.xpRefundPct > 0 ? 'ours' : 'free',
                leagueRules: { available: false },
                gemXp: null,
                global: true,
                dropCurve: { enabled: true, suppressedByCampaign: false, baseOffset: 2, basePerLevelPct: 2.5, baseCap: 68, effectiveOffset: config.drop.drop_penalty_level_offset ?? 2, effectivePerLevelPct: config.drop.drop_penalty_per_level_pct ?? 2.5, effectiveCap: config.drop.drop_penalty_character_level_cap ?? 68, exampleMultiplierPct: 85, formulaOverrideActive: false },
                onlinePlayers: [],
                selectedPlayer: null,
              }
            }
          };
        }
      }
    });
    vm.runInContext(progJs, progVm, { filename: 'v14-progression.js' });
    vm.runInContext('wireV14ProgressionEvents();', progVm);

    // 1) GET error shows single Retry button; retrying succeeds
    mockMode = 'error';
    await progVm.loadV14Progression();
    check(els.loadErr.hidden === false && els.retry.textContent === 'Повторить',
      'V14-04 VM shows load error banner with Retry button on GET failure');

    // 2) Mismatch, foreign hook, suppressed drop curve, and Ruthless league rules render cleanly in RU
    mockMode = 'mismatch';
    await progVm.loadV14Progression();
    check(els.loadErr.hidden === true
      && els.globalBadge.textContent === 'Весь сервер'
      && els.mismatchBadge.textContent === 'Есть расхождение'
      && els.mainBase.textContent === '×3' && els.mainActual.textContent === '×7' && els.mainState.textContent.includes('Расхождение')
      && els.secondState.textContent.includes('Слой активен')
      && els.moreState.textContent.includes('Конфликт')
      && els.hookBanner.hidden === false && els.hookBanner.textContent.includes('другим модом')
      && els.dropSupBadge.hidden === false
      && els.leagueVal.textContent.includes('Ruthless') && els.leagueVal.textContent.includes('×0.3'),
      'V14-04 VM renders RU diagnostics, mismatch owner text, foreign hook warning, suppressed curve badge, and Ruthless gem XP');

    // 3) Edit draft -> switch RU->EN -> 0 Cyrillic in EN and unsaved draft preserved!
    els.on.checked = true;
    els.on.onchange();
    els.refundRange.value = '50';
    els.refundRange.oninput();
    els.dropOff.value = '4';
    els.dropOff.oninput();
    check(progVm.isV14ProgressionDirty() === true && els.refundVal.value === '50' && els.refundReset.hidden === false && els.dropPer.value === '',
      'V14-04 VM links range/number, marks dirty, shows reset button, and keeps blank drop fields empty (not 0)');

    progVm.lang = 'en';
    progVm.applyLangV14Progression();
    const enTexts = [
      els.btn.textContent, els.title.textContent, els.main.textContent, els.second.textContent, els.more.textContent,
      els.refundLbl.textContent, els.dropLbl.textContent, els.league.textContent, els.onLbl.textContent,
      els.globalBadge.textContent, els.mismatchBadge.textContent, els.mainState.textContent, els.moreState.textContent,
      els.hookBanner.textContent, els.dropSupBadge.textContent, els.dropExample.textContent, els.leagueVal.textContent
    ].join(' ');
    check(!/[а-яё]/i.test(enTexts) && els.refundVal.value === '50' && els.dropOff.value === '4' && els.on.checked === true,
      'V14-04 VM EN localization has 0 Cyrillic and preserves unsaved draft');

    // 4) Reset button clears ONLY refund without losing dropOffset; invalid step rejects save; valid save sends skipRevision and patches baseline
    els.refundReset.click();
    check(els.refundVal.value === '0' && els.dropOff.value === '4',
      'V14-04 reset button resets only XP refund field without clearing sibling drop field');

    els.refundVal.value = '50';
    els.refundVal.oninput();
    els.dropPer.value = '2.25';
    els.dropPer.oninput();
    const badSave = await progVm.saveV14Progression();
    check(badSave === false && lastSaveCall === null && els.dropPer.getAttribute('aria-invalid') === 'true' && els.dropErr.hidden === false,
      'V14-04 validation blocks invalid 0.1-step drop value with aria-invalid and error alert');

    els.dropPer.value = '1.5';
    els.dropPer.oninput();
    const okSave = await progVm.saveV14Progression({ skipRevision: true });
    check(okSave === true
      && lastSaveCall?.slug === 'progression'
      && lastSaveCall?.opts?.skipRevision === true
      && lastSaveCall?.config?.enabled === true
      && lastSaveCall?.config?.xpRefundPct === 50
      && lastSaveCall?.config?.drop?.drop_penalty_level_offset === 4
      && lastSaveCall?.config?.drop?.drop_penalty_per_level_pct === 1.5
      && !('drop_penalty_character_level_cap' in lastSaveCall.config.drop)
      && progVm.isV14ProgressionDirty() === false
      && els.mainActual.textContent === '×1'
      && els.leagueVal.textContent === 'Unavailable'
      && baselinePatches >= 2 && navRefreshes >= 1,
      'V14-04 valid save posts normalized config with X-BS-Skip-Revision, omits blank drop fields, patches baseline, and updates actual diagnostics');
    void progToasts;
  }

  // 14) V14-05 Formula Library checks: static DOM in #panelDifficulty, exact RU/EN labels, no second save bar,
  //     pure DOM without innerHTML/fetch, 0 guest portal exposure, #difficulty/formulas route, Ctrl+K 'формулы' -> #v1405Title,
  //     and interactive VM test (587 rows, page 49 = 11 rows, empty result, retry, allowed sheet navigation, RU/EN switch).
  {
    const diffSection = pageHtml('combat');
    check(diffSection.includes('id="v1405Btn"')
      && diffSection.includes('id="v1405"')
      && diffSection.includes('<h2 id="v1405Title" tabindex="-1"'),
      'V14-05 static #v1405Btn and #v1405/#v1405Title live inside #panelDifficulty');
    check((html.match(/id="bsUnsavedBar"/g) || []).length === 1, 'V14-05 keeps strictly one global #bsUnsavedBar');

    const formJs = scripts.get('js/v14-formulas.js') || '';
    const sUiComp = html.indexOf('/js/ui-components.js');
    const sV14Core = html.indexOf('/js/v14.js');
    const sFormulas = html.indexOf('/js/v14-formulas.js');
    check(Boolean(uiCompJs) && sUiComp > sV14Core && sFormulas > sUiComp
      && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(uiCompJs)
      && !/\bfetch\s*\(/.test(uiCompJs)
      && !/\b(?:window\.)?(?:alert|confirm)\s*\(/.test(uiCompJs)
      && !/#[0-9a-f]{3,8}\b/i.test(uiCompJs)
      && !read('portal.html').includes('ui-components.js'),
      'UI-2 ui-components.js loads after v14.js and before v14-formulas.js, uses pure DOM without #hex/fetch/dialogs, and has 0 portal exposure');
    check(Boolean(formJs)
      && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(formJs)
      && !/\bfetch\s*\(/.test(formJs)
      && !/\b(?:window\.)?(?:alert|confirm)\s*\(/.test(formJs)
      && !read('portal.html').includes('v14-formulas.js')
      && !read('portal.html').includes('v1405')
      && !portal.includes('v1405')
      && !portal.includes('/api/v14/formulas'),
      'V14-05 JS uses pure DOM + BS14.getSection (apiRequest) and has 0 guest portal exposure');

    const fRu = dictionaries.V14_FORMULAS_I18N.ru;
    const fEn = dictionaries.V14_FORMULAS_I18N.en;
    check(fRu.btn === 'Каталог формул' && fEn.btn === 'Formula catalog'
      && fRu.title === 'Каталог формул' && fEn.title === 'Formula catalog'
      && fRu.tabEditable === 'Настраиваемые' && fEn.tabEditable === 'Editable'
      && fRu.tabCalc === 'Калькуляторы и расчёты' && fEn.tabCalc === 'Calculators & formulas'
      && fRu.tabDiagnostic === 'Диагностика ядра' && fEn.tabDiagnostic === 'Core diagnostics'
      && fRu.main === 'Категория' && fEn.main === 'Category',
      'V14-05 V14_FORMULAS_I18N matches UI-2 RU/EN contract labels');

    const allFormText = Object.values(fRu).concat(Object.values(fEn)).filter(v => typeof v === 'string').join(' ');
    check(!/\b(?:client\.db|zero-alloc|fx_quantities|permyriad|armour_damage_reduction|withered_stack_chaos_taken_pct)\b/i.test(allFormText),
      'V14-05 user-facing copy excludes internal DB/table/raw ID jargon');

    // Ctrl+K search: 'формулы' and 'formula library' resolve first to #v1405Title via difficulty//v1405Btn
    for (const localeCode of ['ru', 'en']) {
      ctx.lang = localeCode;
      const items = qs.build();
      for (const q of ['формулы', 'каталог и движок формул', 'formula library', 'песочница']) {
        const top = qs.results(items, q)[0]?.item;
        check(top && top.selector === '#v1405Title' && top.tab === 'difficulty' && top.sub === 'v1405Btn',
          `V14-05 Ctrl+K (${localeCode}) "${q}" resolves first to #v1405Title in difficulty`);
      }
    }

    // Interactive VM check with real v14.js + ui-components.js + v14-formulas.js
    const fDom = createMiniDom();
    const diffSec = fDom.document.createElement('section');
    diffSec.id = 'panelDifficulty';
    diffSec.setAttribute('data-page', 'difficulty');
    const oldHdr = fDom.document.createElement('div');
    oldHdr.className = 'bs-page-header';
    const staticBtn = fDom.document.createElement('button');
    staticBtn.id = 'v1405Btn';
    staticBtn.hidden = true;
    const staticCard = fDom.document.createElement('div');
    staticCard.id = 'v1405';
    staticCard.className = 'v14-card';
    staticCard.hidden = true;
    const staticTitle = fDom.document.createElement('h2');
    staticTitle.id = 'v1405Title';
    staticTitle.setAttribute('tabindex', '-1');
    staticCard.append(staticTitle);
    diffSec.append(oldHdr, staticBtn, staticCard);
    fDom.document.body.append(diffSec);

    let mockFormulaMode = 'normal';
    let lastReqQuery = null;
    let navTarget = null;
    const fCtx = vm.createContext({
      document: fDom.document,
      $: id => fDom.document.getElementById(id),
      lang: 'ru',
      CSS: { escape: s => String(s) },
      URLSearchParams,
      AbortController,
      setTimeout: fn => { fn(); return 1; },
      clearTimeout() {},
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      bsView: () => new AbortController().signal,
      switchTab: (tab, _view, opts) => { navTarget = { tab, opts }; },
      switchGambaSubTab: sub => { if (navTarget) navTarget.gambaSub = sub; },
      apiRequest: async (url) => {
        const u = new URL('http://localhost' + url);
        lastReqQuery = Object.fromEntries(u.searchParams.entries());
        if (mockFormulaMode === 'error') return { ok: false, status: 503 };
        if (mockFormulaMode === 'empty') {
          return {
            ok: true, status: 200,
            data: { ok: true, page: 1, total: 0, totalCatalog: 587, version: 3, counts: { all: 0, editable: 0, calc: 0, diagnostic: 0 }, rows: [] },
          };
        }
        const reqLang = lastReqQuery.lang === 'en' ? 'en' : 'ru';
        const role = lastReqQuery.role || 'all';
        const counts = { all: 587, editable: 136, calc: 33, diagnostic: 418 };
        if (role === 'calc') {
          return {
            ok: true, status: 200,
            data: {
              ok: true, page: 1, total: 33, totalCatalog: 587, version: 4, counts,
              rows: [
                {
                  index: 88, id: 'chill_shock_effect', role: 'calc', tier: 'calc', group: 'combat',
                  domain: reqLang === 'en' ? 'Ailments' : 'Состояния',
                  label: reqLang === 'en' ? 'Chill and shock effect on monster hit' : 'Охлаждение и шок от удара по монстру',
                  editable: false, source: 'code', active: false, text: '', version: 4, conflict: false,
                  sheetRoute: null, sheetLabel: null,
                  expression: '50 * pow(damage / threshold, 0.4)', takes: 'code; damage, threshold', unit: '%',
                  origin: 'MonsterElementalAilments.cs', note: 'Monster chill and shock magnitude from hit damage.',
                },
              ],
            },
          };
        }
        if (role === 'diagnostic' || mockFormulaMode === 'page49') {
          const rowsDiag = Array.from({ length: 11 }, (_, i) => ({
            index: 577 + i, id: `diag_formula_${577 + i}`, role: 'diagnostic', tier: i === 0 ? 'pilot' : 'hidden', group: 'combat',
            domain: reqLang === 'en' ? 'Debuffs & effects' : 'Ослабления и эффекты',
            label: reqLang === 'en' ? `Calculation #${577 + i} · Debuffs & effects` : `Расчёт №${577 + i} · Ослабления и эффекты`,
            editable: false, source: 'code', active: false, text: '', version: 4, conflict: false,
            sheetRoute: null, sheetLabel: null,
            expression: 'code * 1', takes: 'code', unit: '%', origin: 'Combat.cs', note: 'Internal engine step.',
          }));
          return { ok: true, status: 200, data: { ok: true, page: 35, total: 418, totalCatalog: 587, version: 4, counts, rows: rowsDiag } };
        }
        return {
          ok: true, status: 200,
          data: {
            ok: true, page: 1, total: 136, totalCatalog: 587, version: 4, counts,
            rows: [
              {
                index: 12, id: 'armour_damage_reduction', role: 'editable', tier: 'editable', group: 'combat',
                domain: reqLang === 'en' ? 'Armour' : 'Броня',
                label: reqLang === 'en' ? 'Armour' : 'Броня',
                editable: true, source: 'code', active: false, text: '', version: 4, conflict: false,
                sheetRoute: 'difficulty/guard', canonicalRoute: '#combat/guard', fieldAnchor: 'v1406_f_r_armour',
                sheetLabel: reqLang === 'en' ? 'Defences and critical strikes' : 'Защита и криты',
              },
              {
                index: 106, id: 'currency_exchange_gold_fee', role: 'editable', tier: 'editable', group: 'other',
                domain: reqLang === 'en' ? 'Economy & exchange' : 'Экономика и биржа',
                label: reqLang === 'en' ? 'Faustus Exchange · gold fee' : 'Биржа Фаустуса · комиссия в золоте',
                editable: true, source: 'studio', active: true, text: 'max(1, round(base_fee * 2))', version: 4, conflict: false,
                sheetRoute: 'gamba/faustus', canonicalRoute: '#economy/faustus', fieldAnchor: 'faustusGoldFee',
                sheetLabel: reqLang === 'en' ? 'Faustus Exchange' : 'Биржа Фаустуса',
              },
            ],
          },
        };
      },
    });
    fCtx.window = fCtx;
    vm.runInContext(v14Js, fCtx, { filename: 'v14.js' });
    vm.runInContext(uiCompJs, fCtx, { filename: 'ui-components.js' });
    vm.runInContext(formJs, fCtx, { filename: 'v14-formulas.js' });

    const fBs14 = fCtx.BS14;
    check(fBs14.has('difficulty', 'formulas') && fBs14.byId('v1405')?.readOnly === true,
      'V14-05 registers #difficulty/formulas as read-only BS14 panel');
    fBs14.select('difficulty', 'formulas', { history: false, persist: false });
    await new Promise(r => setTimeout(r, 0));

    const fRows = fDom.document.getElementById('v1405Rows');
    const row0Status = fRows.children[0].children[4].children.map(n => n.textContent).join('');
    check(fDom.document.getElementById('v1405Title')?.textContent === 'Каталог формул'
      && fDom.document.getElementById('v1405ReadOnly') === null
      && lastReqQuery.role === 'editable'
      && lastReqQuery.group === 'combat'
      && fDom.document.getElementById('v1405DomainChips')?.children.length === 4
      && fDom.document.getElementById('v1405CntEditable')?.textContent === '136'
      && fDom.document.getElementById('v1405CntCalc')?.textContent === '33'
      && fDom.document.getElementById('v1405CntDiag')?.textContent === '418'
      && fDom.document.getElementById('v1405Summary')?.textContent === 'Показано 1–2 из 136'
      && fDom.document.getElementById('v1405PageInfo')?.textContent === '1 / 12'
      && fDom.document.getElementById('v1405').querySelectorAll('textarea').length === 0
      && fRows.children.length === 2
      && row0Status === 'Исходное'
      && fRows.children[1].children[4].children[1].textContent === 'max(1, round(base_fee * 2))',
      'V14-05 VM defaults to Editable + combat domain chips (136), removes Read-only header badge, shows honest range 1–2 of 136, eliminates ИсходноеИсходноеv1 duplicate, and renders safe textContent');

    // Searching in Editable auto-expands domain from combat -> all across all 136 editable formulas
    const fQueryInp = fDom.document.getElementById('v1405Query');
    fQueryInp.value = 'faustus';
    fQueryInp.onkeydown({ key: 'Enter', preventDefault() {} });
    await new Promise(r => setTimeout(r, 0));
    check(lastReqQuery.group === 'all' && lastReqQuery.q === 'faustus',
      'V14-05 search query auto-switches domain from combat to all');
    fQueryInp.value = '';
    fQueryInp.onkeydown({ key: 'Enter', preventDefault() {} });
    await new Promise(r => setTimeout(r, 0));
    check(lastReqQuery.group === 'combat' && !lastReqQuery.q,
      'V14-05 clearing search restores combat domain default');

    // Allowed sheet button opens #gamba/faustus & queues field focus
    const openBtn = fRows.children[1].children[5].children[0];
    openBtn.click();
    check(navTarget?.tab === 'gamba' && navTarget?.gambaSub === 'faustus' && fBs14.current() === null,
      'V14-05 allowed sheet button leaves BS14 and opens #gamba/faustus');

    // Re-enter -> preserves role, test Calculators tab (#88 Chill & Shock calculator: 1000/10000 -> 19%, 10/10000 -> cutoff)
    fBs14.select('difficulty', 'formulas', { history: false, persist: false });
    await new Promise(r => setTimeout(r, 0));
    fDom.document.getElementById('v1405TabCalc').click();
    await new Promise(r => setTimeout(r, 0));
    const c88Card = fDom.document.getElementById('v1405Calc88Card');
    const c88OutDefault = fDom.document.getElementById('v1405Calc88Out')?.textContent || '';
    const c88Dmg = fDom.document.getElementById('v1405Calc88Dmg');
    c88Dmg.value = '10'; c88Dmg.oninput();
    const c88OutLow = fDom.document.getElementById('v1405Calc88Out')?.textContent || '';
    c88Dmg.value = '1000'; c88Dmg.oninput();
    check(lastReqQuery.role === 'calc'
      && c88Card.hidden === false
      && c88OutDefault.includes('19%')
      && c88OutLow.includes('5%'),
      'V14-05 Calculators tab shows #88 Chill & Shock calculator (1000/10000 -> 19%, 10/10000 -> below 5% cutoff)');

    // Diagnostics tab shows technical ID and expandable DB expression on row click
    fDom.document.getElementById('v1405TabDiag').click();
    await new Promise(r => setTimeout(r, 0));
    const diagRowsBefore = fRows.children.length;
    fRows.children[0].click();
    const diagDetail = fRows.children[1];
    check(lastReqQuery.role === 'diagnostic'
      && fDom.document.getElementById('v1405DiagNotice')?.hidden === false
      && diagRowsBefore === 11
      && fRows.children.length === 12
      && diagDetail?.className.includes('bsu-formula-detail-tr'),
      'V14-05 Diagnostics tab shows admin notice, technical IDs, and expands DB expression details on row click');

    // Switch to EN -> 0 Cyrillic & remembers diagnostic role across leave/enter
    fCtx.lang = 'en';
    fBs14.localize();
    await new Promise(r => setTimeout(r, 0));
    const enJoin = [
      fDom.document.getElementById('v1405Title')?.textContent,
      fDom.document.getElementById('v1405TabEditableLbl')?.textContent,
      fDom.document.getElementById('v1405TabCalcLbl')?.textContent,
      fDom.document.getElementById('v1405TabDiagLbl')?.textContent,
      fDom.document.getElementById('v1405Summary')?.textContent,
      fDom.document.getElementById('v1405DiagNotice')?.textContent,
      fRows.children[0].children[1].children[0].textContent,
    ].join(' ');
    check(!/[а-яё]/i.test(enJoin) && lastReqQuery.lang === 'en', 'V14-05 VM EN localization has 0 Cyrillic and fetches lang=en');

    // Error state -> single retry button; empty state -> No results & pager hidden when 1 page
    mockFormulaMode = 'error';
    await vm.runInContext('v14Formulas.refresh()', fCtx);
    check(fDom.document.getElementById('v1405LoadErr').hidden === false
      && fDom.document.getElementById('v1405Retry').textContent === 'Retry',
      'V14-05 VM shows error alert with Retry button on GET failure');
    mockFormulaMode = 'empty';
    fDom.document.getElementById('v1405Retry').click();
    await new Promise(r => setTimeout(r, 0));
    check(fDom.document.getElementById('v1405LoadErr').hidden === true
      && fDom.document.getElementById('v1405Pager').hidden === true
      && fRows.children.length === 1 && fRows.children[0].children[0].textContent === 'No results',
      'V14-05 VM retry clears error, hides single-page pager, and renders No results on empty query');
  }

  // 15) V14-12 + V14-13 Module Overrides & Settlers/Wildwood/Shrines (unified v14.modules in League Hub):
  //     pure DOM, 0 fetch/alert/confirm/bsView(..., true), 0 guest portal exposure, exact RU/EN labels,
  //     LEAGUE_HUB_REGISTRY inner tabs, deep routes, Ctrl+K, and interactive VM tests.
  {
    const modJs = scripts.get('js/v14-modules.js') || '';
    const setJs = scripts.get('js/v14-settlers.js') || '';
    const portalHtml = read('portal.html');
    const combinedModJs = modJs + '\n' + setJs;
    check(Boolean(modJs) && Boolean(setJs)
      && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(combinedModJs)
      && !/\bfetch\s*\(/.test(combinedModJs)
      && !/\b(?:window\.)?(?:alert|confirm)\s*\(/.test(combinedModJs)
      && !/\bbsView\s*\([^)]*,\s*true\s*\)/.test(combinedModJs)
      && !portalHtml.includes('v14-modules.js')
      && !portalHtml.includes('v14-settlers.js')
      && !portalHtml.includes('v1412')
      && !portalHtml.includes('v1413')
      && !portal.includes('v1412')
      && !portal.includes('v1413')
      && !portal.includes('/api/v14/modules'),
      'V14-12/13 JS uses pure DOM + apiRequest, never resets studioSignal via bsView(..., true), and has 0 guest portal exposure');

    check((html.match(/id="bsUnsavedBar"/g) || []).length === 1,
      'V14-12/13 keeps strictly one global #bsUnsavedBar');

    const mRu = dictionaries.V14_MODULES_I18N.ru;
    const mEn = dictionaries.V14_MODULES_I18N.en;
    const sRu = dictionaries.V14_SETTLERS_I18N.ru;
    const sEn = dictionaries.V14_SETTLERS_I18N.en;

    check(mRu.title === 'Переопределения модулей' && mEn.title === 'Module overrides'
      && mRu.main === 'Модуль' && mEn.main === 'Module'
      && mRu.second === 'Изменения' && mEn.second === 'Changes'
      && mRu.more === 'Ожидается загрузка' && mEn.more === 'Reload pending'
      && mRu.ai === 'ИИ · обычный / с бюджетом' && mEn.ai === 'AI · base / budgeted',
      'V14-12 V14_MODULES_I18N matches exact RU/EN contract labels');

    check(sRu.title === 'Кингсмарш, Дикий лес и эволюция' && sEn.title === 'Kingsmarch, Wildwood and evolution'
      && sRu.main === 'Город' && sEn.main === 'Town'
      && sRu.second === 'Дикий лес' && sEn.second === 'Wildwood'
      && sRu.third === 'Эволюция святилища' && sEn.third === 'Shrine evolution'
      && sRu.more === 'Карты и отдых' && sEn.more === 'Maps and downtime',
      'V14-13 V14_SETTLERS_I18N matches exact RU/EN contract labels');

    const allModCopy = [
      ...Object.values(mRu), ...Object.values(mEn),
      ...Object.values(sRu), ...Object.values(sEn),
    ].filter(v => typeof v === 'string').join(' ');
    check(!/\b(?:client\.db|zero-alloc|fx_quantities|permyriad|aiTimingMode|legacySourceCharacter|evolutionDeclinePerSuccessPermyriad|goldBurnRateMultiplier|offlineCatchupEnabled)\b/i.test(allModCopy),
      'V14-12/13 user-facing copy excludes banned jargon and raw setting IDs');

    const allModEnCopy = [...Object.values(mEn), ...Object.values(sEn)]
      .filter(v => typeof v === 'string').join(' ');
    check(!/[а-яё]/i.test(allModEnCopy), 'V14-12/13 EN dictionaries have 0 Cyrillic');

    // LEAGUE_HUB_REGISTRY inner tabs & no extra virtual cards
    const hubCtx = vm.createContext({ lang: 'ru', bsSync: undefined });
    hubCtx.window = hubCtx;
    vm.runInContext(scripts.get('js/leagues-hub-mirrors.js'), hubCtx, { filename: 'leagues-hub-mirrors.js' });
    const reg = vm.runInContext('LEAGUE_HUB_REGISTRY', hubCtx);
    const gmTab = reg.global_maps?.innerTabs?.find(x => x.id === 'modules');
    const stTab = reg.settlers?.innerTabs?.find(x => x.id === 'native');
    const wwTab = reg.wildwood?.innerTabs?.find(x => x.id === 'native');
    const shTab = reg.shrine?.innerTabs?.find(x => x.id === 'evolution');
    check(gmTab?.kind === 'v14_modules' && gmTab?.domain === 'v14.modules'
      && stTab?.kind === 'v14_settlers_native' && stTab?.domain === 'v14.modules'
      && wwTab?.kind === 'v14_wildwood_native' && wwTab?.domain === 'v14.modules'
      && shTab?.kind === 'v14_shrine_evolution' && shTab?.domain === 'v14.modules'
      && vm.runInContext('leaguesHubMirrors', hubCtx).getVirtualGroups().length === 6,
      'LEAGUE_HUB_REGISTRY registers all 4 V14-12/13 inner tabs under existing cards and preserves 6 virtual cards');

    // Deep routes resolve to exact League Hub cards + inner tabs
    for (const [hash, card, inner] of [
      ['#leagues/global_maps/modules', 'global_maps', 'modules'],
      ['#leagues/settlers/native', 'settlers', 'native'],
      ['#leagues/wildwood/native', 'wildwood', 'native'],
      ['#leagues/shrine/evolution', 'shrine', 'evolution'],
    ]) {
      const r = ctx.resolveAdminRoute(hash);
      check(r.tab === 'leagues' && r.sub === card && r.hashRest[1] === inner && !r.v14,
        `resolveAdminRoute(${hash}) resolves to leagues/${card}/${inner}`);
    }

    // Ctrl+K search for both RU and EN (V14-12 & V14-13 spec queries)
    for (const localeCode of ['ru', 'en']) {
      ctx.lang = localeCode;
      const items = qs.build();
      const topQueries = localeCode === 'ru'
        ? [
            ['модуль', '#v1412Title'],
            ['перезагрузка', '#v1412Title'],
            ['кингсмарш', '#v1413Title'],
            ['поселение', '#v1413Title'],
            ['дикий лес нативный', '#v1413Second'],
            ['эволюция', '#v1413Third'],
          ]
        : [
            ['module overrides', '#v1412Title'],
            ['reload', '#v1412Title'],
            ['kingsmarch', '#v1413Title'],
            ['wildwood native', '#v1413Second'],
            ['evolution', '#v1413Third'],
          ];
      for (const [q, expectedSel] of topQueries) {
        const top = qs.results(items, q)[0]?.item;
        check(top && top.selector === expectedSel && top.tab === 'leagues',
          `V14-12/13 Ctrl+K (${localeCode}) "${q}" -> ${expectedSel}, got ${top?.selector}`);
      }
      for (const [q, expectedSel] of [['руда', '#v1413Title'], ['огоньки', '#v1413Second'], ['wildwood', '#v1413Second']]) {
        const hits = qs.results(items, q).map(r => r.item.selector);
        check(hits.includes(expectedSel),
          `V14-12/13 Ctrl+K (${localeCode}) "${q}" includes ${expectedSel}, got ${JSON.stringify(hits.slice(0, 5))}`);
      }
    }

    // Interactive VM test: sync-bridge + v14 + v14-modules + v14-settlers
    const mDom = createMiniDom();
    const hostGlobal = mDom.document.createElement('div');
    const hostSettlers = mDom.document.createElement('div');
    const hostWildwood = mDom.document.createElement('div');
    const hostShrine = mDom.document.createElement('div');
    mDom.document.body.append(hostGlobal, hostSettlers, hostWildwood, hostShrine);

    const serverModules = {
      Game: {
        id: 'Game', stamp: 'absent', status: 'ready', external: false, writable: true, applies: 'nextArea',
        base: { aiTimingMode: 'base' }, values: { aiTimingMode: null }, previousValues: null, audit: [],
      },
      Settlers: {
        id: 'Settlers', stamp: 'absent', status: 'ready', external: false, writable: true, applies: 'reload',
        base: {
          goldBurnRateMultiplier: 1, wageMultiplier: 1, miningSpeedMultiplier: 1,
          smeltingSpeedMultiplier: 1, farmingSpeedMultiplier: 1, cropYieldMultiplier: 1,
          disenchantingSpeedMultiplier: 1, dustYieldMultiplier: 1, shippingSpeedMultiplier: 1,
          shippingRiskMultiplier: 1, shippingRewardMultiplier: 1, mappingSpeedMultiplier: 1,
          mappingDeathChanceMultiplier: 1, oreFoundMultiplier: 1, bossAmbushChanceMultiplier: 1, offlineCatchupEnabled: true,
        },
        values: {
          goldBurnRateMultiplier: null, wageMultiplier: null, miningSpeedMultiplier: null,
          smeltingSpeedMultiplier: null, farmingSpeedMultiplier: null, cropYieldMultiplier: null,
          disenchantingSpeedMultiplier: null, dustYieldMultiplier: null, shippingSpeedMultiplier: null,
          shippingRiskMultiplier: null, shippingRewardMultiplier: null, mappingSpeedMultiplier: null,
          mappingDeathChanceMultiplier: null, oreFoundMultiplier: null, bossAmbushChanceMultiplier: null, offlineCatchupEnabled: null,
        },
        previousValues: null, audit: [],
      },
      Wildwood: {
        id: 'Wildwood', stamp: 'absent', status: 'ready', external: false, writable: true, applies: 'nextArea',
        base: { spawnChancePct: 8, minAreaLevel: 83, wispYieldMultiplier: 1, fuelMultiplier: 1 },
        values: { spawnChancePct: null, minAreaLevel: null, wispYieldMultiplier: null, fuelMultiplier: null },
        previousValues: null, audit: [],
      },
      Shrines: {
        id: 'Shrines', stamp: 'absent', status: 'ready', external: false, writable: true, applies: 'restart',
        base: { evolutionDeclinePerSuccessPermyriad: 100 },
        values: { evolutionDeclinePerSuccessPermyriad: null },
        previousValues: null, audit: [],
      },
    };

    let openCardState = { cardId: 'global_maps', innerTab: 'modules' };
    let wildwoodConflict = false;
    let confirmCalls = [];
    let applyCalls = [];
    let bsViewResetCalls = 0;
    const sharedSignal = new AbortController().signal;

    const mCtx = vm.createContext({
      document: mDom.document,
      $: id => mDom.document.getElementById(id),
      lang: 'ru',
      studioSignal: sharedSignal,
      bsView: (_name, reset) => { if (reset) bsViewResetCalls++; return sharedSignal; },
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      getOpenLeagueCard: () => openCardState,
      openLeagueCard: (c, i) => { openCardState = { cardId: c, innerTab: i }; },
      refreshLeagueHubBadges: () => {},
      toast: () => {},
      bsConfirm: async (body, opts) => { confirmCalls.push({ body, opts }); return true; },
      apiRequest: async (url, opts = {}) => {
        if (url === '/api/v14/modules') {
          return {
            ok: true, status: 200,
            data: {
              ok: true,
              modules: Object.values(serverModules).map(m => ({
                id: m.id, stamp: m.stamp, status: m.status, external: m.external, writable: m.writable,
                applies: m.applies, overridesCount: Object.values(m.values).filter(v => v !== null).length,
              })),
            },
          };
        }
        if (url.startsWith('/api/v14/modules?id=')) {
          const id = decodeURIComponent(url.split('=')[1]);
          const m = serverModules[id];
          return { ok: true, status: 200, data: { ok: true, ...m, base: { ...m.base }, values: { ...m.values }, schema: [], audit: [...m.audit] } };
        }
        if (url === '/api/v14/modules/preview') {
          const body = JSON.parse(opts.body);
          const m = serverModules[body.id];
          if (body.id === 'Wildwood' && wildwoodConflict) {
            return { ok: false, status: 409, data: { ok: false, code: 'conflict', stamp: 'ext-stamp-99', external: true } };
          }
          const diff = Object.entries(body.changes || {}).map(([k, after]) => ({ key: k, before: m.values[k] ?? null, after }));
          return {
            ok: true, status: 200,
            data: { ok: true, id: body.id, stamp: m.stamp, external: false, writable: m.writable, diff, token: 'tok-' + body.id, flatJson: JSON.stringify(body.changes || {}) },
          };
        }
        if (url === '/api/v14/modules/apply') {
          const body = JSON.parse(opts.body);
          applyCalls.push(body);
          const m = serverModules[body.id];
          m.stamp = 'applied-' + body.id + '-1';
          m.status = 'pending';
          return { ok: true, status: 202, data: { ok: true, id: body.id, status: 'pending', stamp: m.stamp } };
        }
        return { ok: false, status: 404 };
      },
    });
    mCtx.window = mCtx;
    vm.runInContext(scripts.get('js/sync-bridge.js'), mCtx, { filename: 'sync-bridge.js' });
    vm.runInContext(v14Js, mCtx, { filename: 'v14.js' });
    vm.runInContext(scripts.get('js/ui-components.js'), mCtx, { filename: 'ui-components.js' });
    vm.runInContext(modJs, mCtx, { filename: 'v14-modules.js' });
    vm.runInContext(setJs, mCtx, { filename: 'v14-settlers.js' });

    const mSync = mCtx.bsSync;
    const mApi = mCtx.v14Modules;
    const sApi = mCtx.v14Settlers;

    check(mSync.has('v14.modules') && mSync.domains().includes('v14.modules'), 'V14-12/13 registers unified v14.modules domain in window.bsSync');

    // Render all 4 tabs and verify structure
    mApi.renderGlobalModulesTab(hostGlobal, () => true);
    sApi.renderSettlersTab(hostSettlers, () => true);
    sApi.renderWildwoodTab(hostWildwood, () => true);
    sApi.renderShrineEvolutionTab(hostShrine, () => true);
    await new Promise(r => setTimeout(r, 0));

    check(mDom.document.getElementById('v1412Title')?.textContent === 'Переопределения модулей'
      && mDom.document.getElementById('v1412Main')?.textContent === 'Модуль'
      && mDom.document.getElementById('v1412Second')?.textContent === 'Изменения'
      && mDom.document.getElementById('v1412Ai')?.textContent === 'ИИ · обычный / с бюджетом'
      && mDom.document.getElementById('v1412AiSelect')?.tagName === 'SELECT'
      && mDom.document.getElementById('v1412More')?.parentElement?.open === false
      && mDom.document.getElementById('v1412StatusRows')?.children.length === 4,
      'V14-12 VM renders Game AI selector, 4-module summary table, and closed reload/audit details');

    const townInputs = mDom.document.getElementById('v1413TownCard')?.querySelectorAll('input') || [];
    check(mDom.document.getElementById('v1413Title')?.textContent === 'Кингсмарш, Дикий лес и эволюция'
      && mDom.document.getElementById('v1413Main')?.textContent === 'Город'
      && townInputs.length === 6
      && hostSettlers.querySelectorAll('input').length === 16,
      'V14-13 Settlers VM renders 6 Town fields and 16 total BSUI fields across Settlers cards');

    check(mDom.document.getElementById('v1413Second')?.textContent === 'Дикий лес'
      && hostWildwood.querySelectorAll('input').length === 4
      && mDom.document.getElementById('v1413Third')?.textContent === 'Эволюция святилища'
      && hostShrine.querySelectorAll('input').length === 1
      && (mDom.document.getElementById('v1413ShrineExample')?.textContent || '').includes('9.9%'),
      'V14-13 Wildwood (4 fields) and Shrine Evolution (1 field + live 10% -> 9.9% example) render properly');

    // Edit 3 modules at once -> confirm ONLY currently open module (Shrines) -> Settlers & Wildwood drafts remain!
    mApi.setDraftField('Settlers', 'wageMultiplier', '0');
    mApi.setDraftField('Settlers', 'offlineCatchupEnabled', false);
    mApi.setDraftField('Wildwood', 'spawnChancePct', '12');
    mApi.setDraftField('Shrines', 'evolutionDeclinePerSuccessPermyriad', '250');
    check(mSync.dirtyCount(['v14.modules']) === 4, 'Editing Settlers (2) + Wildwood (1) + Shrines (1) yields dirtyCount === 4');

    openCardState = { cardId: 'shrine', innerTab: 'evolution' };
    const saveRes = await mSync.saveMany(['v14.modules'], { silentToast: true });
    check(saveRes.ok === true
      && applyCalls.length === 1 && applyCalls[0].id === 'Shrines'
      && confirmCalls.length === 1 && confirmCalls[0].body.includes('Святилища')
      && mApi.getModuleState('Shrines').status === 'pending'
      && mApi.countModuleDirty('Shrines') === 0
      && mApi.countModuleDirty('Settlers') === 2
      && mApi.countModuleDirty('Wildwood') === 1
      && mSync.dirtyCount(['v14.modules']) === 3,
      'Saving while viewing shrine/evolution confirms & applies ONLY Shrines (202 pending) and preserves Settlers + Wildwood drafts');

    // F5 reload simulation keeps Shrines in pending state (no false ready)
    await mApi.loadModule('Shrines', { keepDraft: false });
    check(mApi.getModuleState('Shrines').status === 'pending',
      'Reloading Shrines after apply preserves pending status without fake ready badge');

    // 409 conflict on Wildwood marks external without losing draft
    wildwoodConflict = true;
    const pr409 = await mApi.requestPreview('Wildwood');
    check(pr409.ok === false && pr409.status === 409
      && mApi.getModuleState('Wildwood').external === true
      && mApi.getModuleState('Wildwood').status === 'external'
      && mApi.countModuleDirty('Wildwood') === 1,
      '409 conflict marks Wildwood external and keeps unsaved draft intact');

    // RU -> EN language switch preserves drafts and emits 0 Cyrillic
    mCtx.lang = 'en';
    sApi.renderSettlersTab(hostSettlers, () => true);
    sApi.renderShrineEvolutionTab(hostShrine, () => true);
    const collectText = n => (n.textContent || '') + ' ' + (n.children || []).map(collectText).join(' ');
    const enDomText = collectText(hostSettlers) + ' ' + collectText(hostShrine);
    check(!/[а-яё]/i.test(enDomText)
      && mApi.getModuleState('Settlers').draft.wageMultiplier === '0'
      && mApi.getModuleState('Settlers').draft.offlineCatchupEnabled === false
      && bsViewResetCalls === 0,
      'V14-12/13 RU->EN switch preserves drafts, produces 0 Cyrillic in DOM, and never calls bsView(..., true)');
  }

  // P6.11 private offline save states. Exercise the full UI with verify-savestates-browser.js.
  {
    const states = scripts.get('js/v14-save-states.js') || '';
    check(states.includes("'X-BS-SaveStates': '1'") && states.includes("cache: 'no-store'")
      && states.includes('await bsConfirm(') && states.includes('apiRequest(')
      && !/innerHTML|\bfetch\(|\blocalStorage|\bsessionStorage/.test(states),
      'Save states use private guarded requests and memory-only confirmations');
    check(!/v1450|save-states|saveStates|X-BS-SaveStates/i.test(read('portal.html') + portal + read('js/tab-core.js')),
      'Save states must remain absent from guest navigation and scripts');
    check(routes.branch('access/save-states') === 'access/backups', 'Save states L3 belongs to backups');
    const words = vm.runInNewContext(states.slice(states.indexOf('  const labels ='), states.indexOf('  const tr ='))
      + '\n({ ...labels, ...errors })');
    for (const [key, pair] of Object.entries(words)) {
      check(pair.length === 2 && pair.every(Boolean), 'Missing save state translation ' + key);
      compareTranslations('saveStates.' + key, ...pair);
    }
    for (const code of ['anti_dupe_character', 'anti_dupe_stash', 'anti_dupe_external', 'anti_dupe_unverified',
      'hc_resurrection_blocked', 'auth_index_blocked', 'online_blocked', 'stale_version', 'invalid_token', 'autobackup_failed'])
      check(Object.hasOwn(words, code), 'Missing save state risk ' + code);
  }

  // 16) V14-26 Database Backup & V14-27 Backup Schedule checks:
  //     static DOM inside #panelAccess, exact RU/EN contract labels, menu positions 0 and 1,
  //     pure DOM without innerHTML/fetch/alert/confirm/bsView(..., true), 0 guest exposure,
  //     #access/backups & #access/schedule routes, Ctrl+K 'база'/'таймер', and interactive VM suite.
  {
    const accessSection = pageHtml('server');
    check(accessSection.includes('id="v1426Btn"')
      && accessSection.includes('id="v1427Btn"')
      && accessSection.includes('id="v1426"')
      && accessSection.includes('<h2 id="v1426Title" tabindex="-1"')
      && accessSection.includes('id="v1427"')
      && accessSection.includes('<h2 id="v1427Title" tabindex="-1"'),
      'V14-26/27 static #v1426Btn/#v1427Btn and #v1426/#v1427 panels live inside #panelAccess');
    check((html.match(/id="bsUnsavedBar"/g) || []).length === 1, 'V14-26/27 keep strictly one global #bsUnsavedBar');

    const bkpJs = scripts.get('js/v14-backups.js') || '';
    const schJs = scripts.get('js/v14-schedule.js') || '';
    const bkpIdx = files.indexOf('js/v14-backups.js');
    const schIdx = files.indexOf('js/v14-schedule.js');
    const accIdx = files.indexOf('js/tab-access.js');
    check(bkpIdx > accIdx && schIdx === bkpIdx + 1, 'index.html loads v14-backups.js before v14-schedule.js so menu positions are 0 and 1');

    const portalHtmlRaw = read('portal.html');
    for (const [label, code] of [['v14-backups.js', bkpJs], ['v14-schedule.js', schJs]]) {
      check(Boolean(code)
        && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(code)
        && !/\bfetch\s*\(/.test(code)
        && !/\b(?:window\.)?(?:alert|confirm)\s*\(/.test(code)
        && !/\bbsView\s*\([^)]*,\s*true\s*\)/.test(code)
        && !portalHtmlRaw.includes(label)
        && !portal.includes(label),
        `V14-26/27 ${label} uses pure DOM + apiRequest, never calls bsView(..., true), and is absent from guest portal 7076`);
    }
    check(!portalHtmlRaw.includes('v1426') && !portalHtmlRaw.includes('v1427')
      && !portal.includes('/api/v14/backups') && !portal.includes('/api/v14/schedule'),
      'V14-26/27 have 0 guest portal exposure');

    const bRu = dictionaries.V14_BACKUPS_I18N.ru;
    const bEn = dictionaries.V14_BACKUPS_I18N.en;
    check(bRu.btn === 'Резервная копия' && bEn.btn === 'Database backup'
      && bRu.title === 'Резервная копия' && bEn.title === 'Database backup'
      && bRu.main === 'Состояние' && bEn.main === 'Status'
      && bRu.second === 'Последняя копия' && bEn.second === 'Last backup'
      && bRu.more === 'Создать копию' && bEn.more === 'Back up now',
      'V14-26 V14_BACKUPS_I18N matches exact RU/EN contract labels');

    const sRu = dictionaries.V14_SCHEDULE_I18N.ru;
    const sEn = dictionaries.V14_SCHEDULE_I18N.en;
    check(sRu.btn === 'Расписание копий' && sEn.btn === 'Backup schedule'
      && sRu.title === 'Расписание копий' && sEn.title === 'Backup schedule'
      && sRu.main === 'Интервал в часах' && sEn.main === 'Interval in hours'
      && sRu.second === 'Предел копий' && sEn.second === 'Backup limit'
      && sRu.more === 'Следующий запуск' && sEn.more === 'Next run'
      && sRu.statePausedLimit === 'Пауза по лимиту' && sEn.statePausedLimit === 'Paused at limit',
      'V14-27 V14_SCHEDULE_I18N matches exact RU/EN contract labels');

    const allBackupSchedCopy = Object.values(bRu).concat(Object.values(bEn), Object.values(sRu), Object.values(sEn))
      .filter(v => typeof v === 'string').join(' ');
    check(!/\b(?:client\.db|zero-alloc|fx_quantities|permyriad)\b/i.test(allBackupSchedCopy),
      'V14-26/27 user-facing copy excludes forbidden internal jargon');

    // Ctrl+K search (RU & EN): 'база' -> #v1426Title, 'таймер' -> #v1427Title
    for (const localeCode of ['ru', 'en']) {
      ctx.lang = localeCode;
      const items = qs.build();
      for (const [q, expectedSel, expectedSub] of [
        ['база', '#v1426Title', 'v1426Btn'],
        ['резервная копия', '#v1426Title', 'v1426Btn'],
        ['database backup', '#v1426Title', 'v1426Btn'],
        ['таймер', '#v1427Title', 'v1427Btn'],
        ['расписание копий', '#v1427Title', 'v1427Btn'],
        ['backup schedule', '#v1427Title', 'v1427Btn'],
      ]) {
        const top = qs.results(items, q)[0]?.item;
        check(top && top.selector === expectedSel && top.tab === 'access' && top.sub === expectedSub,
          `V14-26/27 Ctrl+K (${localeCode}) "${q}" -> ${expectedSel} (${expectedSub}), got ${top?.selector}`);
      }
    }

    // Interactive VM test: real v14.js + navigation-like studioNav + v14-backups.js + v14-schedule.js
    const bsDom = createMiniDom();
    const accSec = bsDom.sectionByTab.get('access');
    const b26Btn = bsDom.document.createElement('button'); b26Btn.id = 'v1426Btn'; b26Btn.hidden = true;
    const b27Btn = bsDom.document.createElement('button'); b27Btn.id = 'v1427Btn'; b27Btn.hidden = true;
    const p26 = bsDom.document.createElement('div'); p26.id = 'v1426'; p26.className = 'v14-card'; p26.hidden = true;
    const h26 = bsDom.document.createElement('h2'); h26.id = 'v1426Title'; h26.setAttribute('tabindex', '-1'); p26.append(h26);
    const p27 = bsDom.document.createElement('div'); p27.id = 'v1427'; p27.className = 'v14-card'; p27.hidden = true;
    const h27 = bsDom.document.createElement('h2'); h27.id = 'v1427Title'; h27.setAttribute('tabindex', '-1'); p27.append(h27);
    accSec.append(b26Btn, b27Btn, p26, p27);

    let bsViewResetCount = 0;
    let confirmCalls = 0;
    let backupMode = 'partial';
    let backupBusy = false;
    let runPayloads = [];
    let schedVersion = 0;
    let schedServer = {
      config: { enabled: false, intervalHours: 24, maxSets: 14 },
      nextUtc: null,
      state: 'off',
      version: 0,
      setsCount: 2,
    };
    const navBaselines = new Map();
    const navReaders = new Map();
    const navHandlers = new Map();
    const sharedSig = new AbortController().signal;
    // Simulate sibling 'access' unsaved draft to verify saving v1427 preserves it.
    navBaselines.set('access', JSON.stringify({ firewall: false }));
    navReaders.set('access', () => ({ firewall: true }));

    const bsCtx = vm.createContext({
      document: bsDom.document,
      $: id => bsDom.document.getElementById(id),
      lang: 'ru',
      CSS: { escape: s => String(s) },
      AbortController,
      Date,
      structuredClone,
      setTimeout: fn => { return { fn }; },
      clearTimeout() {},
      studioSignal: sharedSig,
      bsView: (_key, reset) => { if (reset) bsViewResetCount++; return sharedSig; },
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      toast: () => {},
      bsConfirm: async () => { confirmCalls++; return true; },
      studioNav: {
        baseline(key, reader) { navReaders.set(key, reader); navBaselines.set(key, JSON.stringify(reader())); },
        patchBaseline(key, patch) {
          const base = JSON.parse(navBaselines.get(key) || '{}');
          Object.assign(base, JSON.parse(JSON.stringify(patch)));
          navBaselines.set(key, JSON.stringify(base));
        },
        register(key, h) { navHandlers.set(key, h); },
        refresh() {},
        syncUnsavedBar() {},
        isDirty: key => navBaselines.has(key) && navReaders.has(key) && navBaselines.get(key) !== JSON.stringify(navReaders.get(key)()),
      },
      apiRequest: async (url, opts = {}) => {
        if (url === '/api/v14/backups') {
          if (backupMode === '503') return { ok: false, status: 503, data: { ok: false, code: 'unavailable' } };
          if (backupMode === 'empty') return { ok: true, status: 200, data: { ok: true, ready: true, busy: false, last: null } };
          const last = backupMode === 'partial'
            ? {
                id: '20261228T060000Z-0123456789abcdef0123456789abcdef',
                state: 'partial',
                utc: '2026-12-28T06:00:05Z',
                bytes: 20480,
                files: [
                  { kind: 'characters', state: 'ok', utc: '2026-12-28T06:00:02Z', bytes: 20480 },
                  { kind: 'auth', state: 'failed', utc: '2026-12-28T06:00:05Z', bytes: 0 },
                ],
              }
            : {
                id: '20261228T061000Z-abcdef0123456789abcdef0123456789',
                state: 'complete',
                utc: '2026-12-28T06:10:04Z',
                bytes: 32768,
                files: [
                  { kind: 'characters', state: 'ok', utc: '2026-12-28T06:10:02Z', bytes: 24576 },
                  { kind: 'auth', state: 'ok', utc: '2026-12-28T06:10:04Z', bytes: 8192 },
                ],
              };
          return { ok: true, status: 200, data: { ok: true, ready: true, busy: backupBusy, last } };
        }
        if (url === '/api/v14/backups/run' && opts.method === 'POST') {
          runPayloads.push(JSON.parse(opts.body));
          backupBusy = true;
          return { ok: true, status: 202, data: { ok: true, id: '20261228T061000Z-abcdef0123456789abcdef0123456789' } };
        }
        if (url === '/api/v14/schedule' && (!opts.method || opts.method === 'GET')) {
          if (backupMode === '503') return { ok: false, status: 503, data: { ok: false, code: 'unavailable' } };
          return { ok: true, status: 200, data: { ok: true, ...schedServer } };
        }
        if (url === '/api/v14/schedule' && opts.method === 'POST') {
          const body = JSON.parse(opts.body);
          if (body.version !== schedVersion) return { ok: false, status: 409, data: { ok: false, code: 'conflict', version: schedVersion } };
          schedVersion++;
          schedServer = {
            config: body.config,
            version: schedVersion,
            setsCount: schedServer.setsCount,
            state: !body.config.enabled ? 'off' : (schedServer.setsCount >= body.config.maxSets ? 'paused_limit' : 'scheduled'),
            nextUtc: (!body.config.enabled || schedServer.setsCount >= body.config.maxSets) ? null : '2026-12-29T06:30:00Z',
          };
          return { ok: true, status: 200, data: { ok: true, ...schedServer } };
        }
        return { ok: false, status: 404 };
      },
    });
    bsCtx.window = bsCtx;
    vm.runInContext(v14Js, bsCtx, { filename: 'v14.js' });
    vm.runInContext(bkpJs, bsCtx, { filename: 'v14-backups.js' });
    vm.runInContext(schJs, bsCtx, { filename: 'v14-schedule.js' });

    const accessEntries = bsCtx.BS14.forTab('access');
    check(accessEntries.length === 2 && accessEntries[0].id === 'v1426' && accessEntries[0].key === 'backups'
      && accessEntries[1].id === 'v1427' && accessEntries[1].key === 'schedule',
      'V14-26/27 register in BS14 under access at exact menu positions 0 (backups) and 1 (schedule)');

    // Route resolution check: #access/backups and #access/schedule resolve directly via BS14
    {
      const prevBkp = ctx.BS14.has('access', 'backups');
      const prevSch = ctx.BS14.has('access', 'schedule');
      if (!prevBkp) ctx.BS14.register({ id: 'v1426', tab: 'access', key: 'backups', readOnly: true, title: { ru: 'Резервная копия', en: 'Database backup' } });
      if (!prevSch) ctx.BS14.register({ id: 'v1427', tab: 'access', key: 'schedule', readOnly: false, title: { ru: 'Расписание копий', en: 'Backup schedule' } });
      const rBkp = ctx.resolveAdminRoute('#access/backups');
      const rSch = ctx.resolveAdminRoute('#access/schedule');
      check(rBkp.tab === 'access' && rBkp.v14 === 'backups' && rSch.tab === 'access' && rSch.v14 === 'schedule',
        'resolveAdminRoute resolves #access/backups and #access/schedule directly to BS14 panels');
    }

    // Select & enter V14-26 -> verify partial failure banner & 2 separate DB rows
    bsCtx.BS14.select('access', 'backups', { history: false, signal: sharedSig });
    await new Promise(r => setTimeout(r, 0));
    const filesBody = bsDom.document.getElementById('v1426FilesBody');
    const warn26 = bsDom.document.getElementById('v1426WarnBanner');
    check(bsDom.document.getElementById('v1426Title')?.textContent === 'Резервная копия'
      && bsDom.document.getElementById('v1426Main')?.textContent === 'Состояние'
      && bsDom.document.getElementById('v1426Second')?.textContent === 'Последняя копия'
      && bsDom.document.getElementById('v1426More')?.textContent === 'Создать копию'
      && bsDom.document.getElementById('v1426Details')?.open === false
      && warn26?.hidden === false
      && filesBody?.children.length === 2,
      'V14-26 VM shows partial failure alert and renders both DB verification rows separately');

    // Trigger confirmed run -> calls bsConfirm + POST { confirm: true }
    const ranOk = await bsCtx.v14Backups.runNow();
    check(ranOk === true && confirmCalls === 1 && runPayloads.length === 1 && runPayloads[0].confirm === true,
      'V14-26 runNow requires bsConfirm and posts strictly { confirm: true }');
    backupBusy = false;
    backupMode = 'complete';
    await bsCtx.v14Backups.refresh();
    check(warn26?.hidden === true && bsViewResetCount === 0,
      'V14-26 refresh clears partial alert upon complete backup without calling bsView(..., true)');

    // Select & enter V14-27 -> verify off hides countdown/next-run, validation, save preserves sibling access draft, paused_limit & EN 0 Cyrillic
    bsCtx.BS14.select('access', 'schedule', { history: false, signal: sharedSig });
    await new Promise(r => setTimeout(r, 0));
    check(bsDom.document.getElementById('v1427Title')?.textContent === 'Расписание копий'
      && bsDom.document.getElementById('v1427Main')?.textContent === 'Интервал в часах'
      && bsDom.document.getElementById('v1427Second')?.textContent === 'Предел копий'
      && bsDom.document.getElementById('v1427More')?.textContent === 'Следующий запуск'
      && bsDom.document.getElementById('v1427Details')?.open === false
      && bsDom.document.getElementById('v1427NextWrap')?.hidden === true
      && bsDom.document.getElementById('v1427LimitBanner')?.hidden === true,
      'V14-27 VM renders exact RU labels, closed details, and hides countdown when OFF');

    // Blank/out-of-range input rejected without coercing blank to 0
    const intInput = bsDom.document.getElementById('v1427Interval');
    const maxInput = bsDom.document.getElementById('v1427MaxSets');
    const onInput = bsDom.document.getElementById('v1427On');
    intInput.value = ''; intInput.oninput();
    const badSave = await navHandlers.get('v1427').save();
    check(badSave === false && intInput.getAttribute('aria-invalid') === 'true' && schedVersion === 0,
      'V14-27 rejects empty intervalHours without coercing to 0 and sets aria-invalid');

    // Valid save -> scheduled with both UTC and local time; sibling 'access' draft stays dirty!
    onInput.checked = true; onInput.onchange();
    intInput.value = '12'; intInput.oninput();
    maxInput.value = '10'; maxInput.oninput();
    const okSave = await navHandlers.get('v1427').save();
    check(okSave === true && schedVersion === 1
      && bsCtx.studioNav.isDirty('v1427') === false
      && bsCtx.studioNav.isDirty('access') === true
      && bsDom.document.getElementById('v1427NextWrap')?.hidden === false
      && (bsDom.document.getElementById('v1427NextUtcVal')?.textContent || '').includes('UTC')
      && (bsDom.document.getElementById('v1427NextLocalVal')?.textContent || '').length > 0,
      'V14-27 save displays UTC & local times, clears v1427 dirty flag, and preserves sibling access draft');

    // Limit pause: set maxSets = 2 (matches setsCount = 2) -> paused_limit banner visible, countdown hidden!
    maxInput.value = '2'; maxInput.oninput();
    const limSave = await navHandlers.get('v1427').save();
    check(limSave === true
      && bsDom.document.getElementById('v1427LimitBanner')?.hidden === false
      && (bsDom.document.getElementById('v1427StateBadge')?.textContent || '') === 'Пауза по лимиту'
      && bsDom.document.getElementById('v1427NextWrap')?.hidden === true,
      'V14-27 displays Paused at limit banner and hides next-run countdown at maxSets');

    // Edit draft + switch RU -> EN -> preserves unsaved draft, emits 0 Cyrillic across both panels, 0 bsView(..., true)!
    intInput.value = '6'; intInput.oninput();
    bsCtx.lang = 'en';
    bsCtx.BS14.localize();
    const collectText2 = n => (n.textContent || '') + ' ' + (n.children || []).map(collectText2).join(' ');
    const en2627 = collectText2(p26) + ' ' + collectText2(p27);
    check(!/[а-яё]/i.test(en2627)
      && bsDom.document.getElementById('v1427Interval')?.value === '6'
      && bsDom.document.getElementById('v1427StateBadge')?.textContent === 'Paused at limit'
      && bsViewResetCount === 0,
      'V14-26/27 RU->EN switch preserves draft, emits 0 Cyrillic, and never calls bsView(..., true)');

    // Audit regression check: 503 on V14-26 & V14-27 strictly hides ready/empty copy and shows Retry panel
    backupMode = '503';
    bsCtx.lang = 'ru';
    bsCtx.BS14.localize();
    await bsCtx.v14Backups.refresh();
    await bsCtx.v14Schedule.load();
    check(bsDom.document.getElementById('v1426ReadyWrap')?.hidden === true
      && bsDom.document.getElementById('v1426LoadErr')?.hidden === false
      && bsDom.document.getElementById('v1426Retry')?.hidden === false
      && bsDom.document.getElementById('v1426FilesBody')?.children.length === 0
      && bsDom.document.getElementById('v1427ReadyWrap')?.hidden === true
      && bsDom.document.getElementById('v1427LoadErr')?.hidden === false
      && bsDom.document.getElementById('v1427Retry')?.hidden === false,
      'V14-26/27 503 unavailable strictly hides ready/empty blocks and displays Retry state panels');
    backupMode = 'empty';
    await bsCtx.v14Backups.refresh();
    check(bsDom.document.getElementById('v1426ReadyWrap')?.hidden === false
      && bsDom.document.getElementById('v1426EmptyBox')?.hidden === false
      && bsDom.document.getElementById('v1426FilesRegion')?.hidden === true,
      'V14-26 200 OK empty state shows empty box and hides empty verification table');
  }

  // 17) V14-15 (Simulacrum Waves) + V14-17 (Sanctum) + V14-19 (Tempests) in League Hub:
  //     pure DOM, 0 fetch/alert/confirm/bsView(..., true), 0 guest portal exposure, exact RU/EN labels,
  //     LEAGUE_HUB_REGISTRY (36 cards / 6 virtual incl. tempest), domains v14.waves / v14.sanctum / v14.tempest in bsSync,
  //     deep routes (#leagues/delirium/simulacrum, #leagues/sanctum/formulas, #leagues/tempest), Ctrl+K, and interactive VM tests.
  {
    const wavesJs = scripts.get('js/v14-waves.js') || '';
    const sanctumJs = scripts.get('js/v14-sanctum.js') || '';
    const tempestJs = scripts.get('js/v14-tempest.js') || '';
    const portalHtml = read('portal.html');
    const combined3 = wavesJs + '\n' + sanctumJs + '\n' + tempestJs;

    check(Boolean(wavesJs) && Boolean(sanctumJs) && Boolean(tempestJs)
      && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(combined3)
      && !/\bfetch\s*\(/.test(combined3)
      && !/\b(?:window\.)?(?:alert|confirm)\s*\(/.test(combined3)
      && !/\bbsView\s*\([^)]*,\s*true\s*\)/.test(combined3)
      && !portalHtml.includes('v14-waves.js')
      && !portalHtml.includes('v14-sanctum.js')
      && !portalHtml.includes('v14-tempest.js')
      && !portal.includes('v1415') && !portal.includes('v1417') && !portal.includes('v1419'),
      'V14-15/17/19 JS uses pure DOM + apiRequest, never resets studioSignal via bsView(..., true), and has 0 guest portal exposure');

    const wRu = dictionaries.V14_WAVES_I18N.ru, wEn = dictionaries.V14_WAVES_I18N.en;
    const sRu = dictionaries.V14_SANCTUM_I18N.ru, sEn = dictionaries.V14_SANCTUM_I18N.en;
    const tRu = dictionaries.V14_TEMPEST_I18N.ru, tEn = dictionaries.V14_TEMPEST_I18N.en;

    check(wRu.title === 'Симулякр (волны)' && wEn.title === 'Simulacrum waves'
      && wRu.main === 'Волна' && wEn.main === 'Wave'
      && wRu.second === 'Прогресс' && wEn.second === 'Progress'
      && wRu.more === 'Дополнительно' && wEn.more === 'More'
      && wRu.bonus === 'Бонус с волны · одна стопка' && wEn.bonus === 'Wave bonus · one stack',
      'V14-15 V14_WAVES_I18N matches exact RU/EN contract labels');

    check(sRu.title === 'Святилище' && sEn.title === 'Sanctum'
      && sRu.main === 'Решимость' && sEn.main === 'Resolve'
      && sRu.second === 'Поглощение' && sEn.second === 'Absorption'
      && sRu.more === 'Торговец' && sEn.more === 'Merchant'
      && sRu.presetGentleTraps === 'Мягкие ловушки' && sEn.presetGentleTraps === 'Gentle traps',
      'V14-17 V14_SANCTUM_I18N matches exact RU/EN contract labels');

    check(tRu.title === 'Бури' && tEn.title === 'Tempests'
      && tRu.main === 'Сияющая буря' && tEn.main === 'Radiant storm'
      && tRu.second === 'Храмовые бури' && tEn.second === 'Temple storms'
      && tRu.more === 'Относительный вес' && tEn.more === 'Relative weight',
      'V14-19 V14_TEMPEST_I18N matches exact RU/EN contract labels');

    const all3Copy = [
      ...Object.values(wRu), ...Object.values(wEn),
      ...Object.values(sRu), ...Object.values(sEn),
      ...Object.values(tRu), ...Object.values(tEn),
    ].filter(v => typeof v === 'string').join(' ');
    check(!/\b(?:client\.db|zero-alloc|fx_quantities|permyriad|simulacrum_|wave18_|wave16_|MapTempest)\b/i.test(all3Copy),
      'V14-15/17/19 user-facing copy excludes banned jargon and raw IDs');

    const all3EnCopy = [
      ...Object.values(wEn), ...Object.values(sEn), ...Object.values(tEn),
    ].filter(v => typeof v === 'string').join(' ');
    check(!/[а-яё]/i.test(all3EnCopy), 'V14-15/17/19 EN dictionaries have 0 Cyrillic');

    // LEAGUE_HUB_REGISTRY checks (delirium/simulacrum, sanctum/formulas, virtual card tempest in maps_core -> 36 cards total!)
    const hubCtx3 = vm.createContext({ lang: 'ru', bsSync: undefined });
    hubCtx3.window = hubCtx3;
    vm.runInContext(scripts.get('js/leagues-hub-mirrors.js'), hubCtx3, { filename: 'leagues-hub-mirrors.js' });
    const reg3 = vm.runInContext('LEAGUE_HUB_REGISTRY', hubCtx3);
    const delSim = reg3.delirium?.innerTabs?.find(x => x.id === 'simulacrum');
    const sanFrm = reg3.sanctum?.innerTabs?.find(x => x.id === 'formulas');
    const tmpCard = reg3.tempest;
    check(Object.keys(reg3).length === 36
      && delSim?.kind === 'v14_waves' && delSim?.domain === 'v14.waves'
      && sanFrm?.kind === 'v14_sanctum' && sanFrm?.domain === 'v14.sanctum'
      && tmpCard?.virtual === true && tmpCard?.subtab === 'maps_core'
      && tmpCard?.innerTabs?.[0]?.kind === 'v14_tempest' && tmpCard?.innerTabs?.[0]?.domain === 'v14.tempest',
      'LEAGUE_HUB_REGISTRY exposes 36 cards including delirium/simulacrum, sanctum/formulas, and virtual tempest in maps_core');

    // Deep routes resolve to exact League Hub cards/tabs
    for (const [hash, card, inner] of [
      ['#leagues/delirium/simulacrum', 'delirium', 'simulacrum'],
      ['#leagues/sanctum/formulas', 'sanctum', 'formulas'],
      ['#leagues/tempest', 'tempest', undefined],
    ]) {
      const r = ctx.resolveAdminRoute(hash);
      check(r.tab === 'leagues' && r.sub === card && r.hashRest[1] === inner && !r.v14,
        `resolveAdminRoute(${hash}) resolves to leagues/${card}${inner ? '/' + inner : ''}`);
    }

    // Ctrl+K search in both RU and EN
    for (const localeCode of ['ru', 'en']) {
      ctx.lang = localeCode;
      const items = qs.build();
      const queries = localeCode === 'ru'
        ? [['симулякр', '#v1415Title'], ['решимость', '#v1417Title'], ['бури', '#v1419Title']]
        : [['simulacrum', '#v1415Title'], ['sanctum', '#v1417Title'], ['tempests', '#v1419Title']];
      for (const [q, expectedSel] of queries) {
        const top = qs.results(items, q)[0]?.item;
        check(top && top.selector === expectedSel && top.tab === 'leagues',
          `V14-15/17/19 Ctrl+K (${localeCode}) "${q}" -> ${expectedSel}, got ${top?.selector}`);
      }
    }

    // Interactive VM test: v14.waves, v14.sanctum, v14.tempest in bsSync + X-BS-Skip-Revision batching + RU->EN 0 Cyrillic + 0 bsView(...,true)
    const dom3 = createMiniDom();
    const hW = dom3.document.createElement('div');
    const hS = dom3.document.createElement('div');
    const hT = dom3.document.createElement('div');
    dom3.document.body.append(hW, hS, hT);

    let wVer = 1, sVer = 1, tVer = 1;
    let wSrv = { enabled: false, values: {}, bonus: { enabled: false, fromWave: 1, itemKey: null, count: 1 } };
    let sSrv = { enabled: false, values: {} };
    let tSrv = { enabled: false, radiant: false, weights: {} };
    const posts3 = [];
    let viewReset3 = 0;
    let jumpedTo = null;
    const sig3 = new AbortController().signal;

    const ctx3 = vm.createContext({
      document: dom3.document,
      $: id => dom3.document.getElementById(id),
      lang: 'ru',
      studioSignal: sig3,
      bsView: (_n, reset) => { if (reset) viewReset3++; return sig3; },
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      openLeagueCard: c => { jumpedTo = 'card:' + c; },
      switchTab: t => { jumpedTo = 'tab:' + t; },
      switchGambaSubTab: () => {},
      refreshLeagueHubBadges: () => {},
      toast: () => {},
      bsToast: () => {},
      apiRequest: async (url, opts = {}) => {
        const m = (opts.method || 'GET').toUpperCase();
        if (url === '/api/v14/waves' && m === 'GET') {
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: wVer, config: wSrv,
              meta: {
                global: true, maxWave: 15, rows: [],
                bonusItems: [{ itemKey: 'Metadata/Items/Currency/CurrencyRerollRare', name: 'Chaos Orb', nameRu: 'Сфера хаоса', nameEn: 'Chaos Orb', maxStack: 20 }],
                maxStack: { 'Metadata/Items/Currency/CurrencyRerollRare': 20 },
              },
            },
          };
        }
        if (url === '/api/v14/sanctum' && m === 'GET') {
          return { ok: true, status: 200, data: { ok: true, version: sVer, config: sSrv, meta: { rows: [], presets: [] } } };
        }
        if (url === '/api/v14/tempest' && m === 'GET') {
          return { ok: true, status: 200, data: { ok: true, version: tVer, config: tSrv, meta: { rows: [], precedence: 'radiant', applyToNonAtlasMaps: false } } };
        }
        if (m === 'POST') {
          const body = JSON.parse(opts.body);
          posts3.push({ url, headers: opts.headers || {}, body });
          if (url === '/api/v14/waves') { wVer++; wSrv = body.config; return { ok: true, status: 200, data: { ok: true, version: wVer, config: wSrv } }; }
          if (url === '/api/v14/sanctum') { sVer++; sSrv = body.config; return { ok: true, status: 200, data: { ok: true, version: sVer, config: sSrv } }; }
          if (url === '/api/v14/tempest') { tVer++; tSrv = body.config; return { ok: true, status: 200, data: { ok: true, version: tVer, config: tSrv } }; }
        }
        return { ok: false, status: 404 };
      },
    });
    ctx3.window = ctx3;
    vm.runInContext(scripts.get('js/sync-bridge.js'), ctx3, { filename: 'sync-bridge.js' });
    vm.runInContext(scripts.get('js/ui-components.js'), ctx3, { filename: 'ui-components.js' });
    vm.runInContext(wavesJs, ctx3, { filename: 'v14-waves.js' });
    vm.runInContext(sanctumJs, ctx3, { filename: 'v14-sanctum.js' });
    vm.runInContext(tempestJs, ctx3, { filename: 'v14-tempest.js' });

    const sync3 = ctx3.bsSync;
    check(sync3.has('v14.waves') && sync3.has('v14.sanctum') && sync3.has('v14.tempest'),
      'V14-15/17/19 register domains v14.waves, v14.sanctum, and v14.tempest in window.bsSync');

    ctx3.v14Waves.renderTab(hW, () => true);
    ctx3.v14Sanctum.renderTab(hS, () => true);
    ctx3.v14Tempest.renderTab(hT, () => true);
    await new Promise(r => setTimeout(r, 0));

    // Verify rendered headings, closed secondary tables, Valdo cross-link, and 0 unused Simulacrum rows
    const roSpans = hW.querySelectorAll('[data-v1415-readonly]');
    check(dom3.document.getElementById('v1415Title')?.textContent === 'Симулякр (волны)'
      && dom3.document.getElementById('v1417Title')?.textContent === 'Святилище'
      && dom3.document.getElementById('v1419Title')?.textContent === 'Бури'
      && dom3.document.getElementById('v1417AllDetails')?.open === false
      && dom3.document.getElementById('v1419MoreDetails')?.open === false
      && roSpans.length === 0
      && !wavesJs.includes('simulacrum_monsters_per_wave')
      && !wavesJs.includes('simulacrum_wave_monsters'),
      'V14-15/17/19 render exact RU titles, closed tables, and omit unused Simulacrum rows');

    dom3.document.getElementById('v1415JumpValdo')?.onclick?.();
    check(jumpedTo === 'card:valdo', 'V14-15 Valdo cross-link jumps to openLeagueCard("valdo")');

    // Preset "gentle_traps" updates ONLY wave18_sanctum_trap_loss=80 without enabling sanctum!
    ctx3.v14Sanctum.applyPreset('gentle_traps');
    const sanAfterPreset = ctx3.v14Sanctum.getState().draft;
    check(sanAfterPreset.enabled === false && sanAfterPreset.values.wave18_sanctum_trap_loss === 80
      && Object.keys(sanAfterPreset.values).length === 1,
      'V14-17 Gentle traps preset sets only trap loss = 80 and does not auto-enable');

    // Radiant locks temple weights and clears them
    const radChk = dom3.document.getElementById('v1419Radiant');
    radChk.checked = true; radChk.onchange();
    check(dom3.document.getElementById('v1419_w_s_massive')?.disabled === true,
      'V14-19 enabling Radiant storm locks temple weight inputs');

    // Batch save across all 3 domains via bsSync.saveMany -> X-BS-Skip-Revision: 1 on first 2 POSTs, omitted on final!
    ctx3.v14Waves.setEnabled(true);
    ctx3.v14Waves.setDraftValue('simulacrum_pack_interval_ms', '350');
    ctx3.v14Sanctum.setEnabled(true);
    ctx3.v14Tempest.setEnabled(true);
    const batchRes = await sync3.saveMany(['v14.waves', 'v14.sanctum', 'v14.tempest'], { silentToast: true });
    check(batchRes.ok === true && posts3.length === 3
      && posts3[0].headers['X-BS-Skip-Revision'] === '1'
      && posts3[1].headers['X-BS-Skip-Revision'] === '1'
      && !posts3[2].headers['X-BS-Skip-Revision']
      && sync3.dirtyCount(['v14.waves', 'v14.sanctum', 'v14.tempest']) === 0,
      'V14-15/17/19 bsSync.saveMany batches with X-BS-Skip-Revision: 1 on intermediate POSTs and clears dirty counts');

    // Switch RU -> EN while editing -> preserves unsaved draft, 0 Cyrillic in EN, 0 bsView(..., true)
    ctx3.v14Waves.setDraftValue('simulacrum_pack_interval_ms', '450');
    ctx3.lang = 'en';
    ctx3.v14Waves.renderTab(hW, () => true);
    ctx3.v14Sanctum.renderTab(hS, () => true);
    ctx3.v14Tempest.renderTab(hT, () => true);
    const walkText = n => (n.textContent || '') + ' ' + (n.children || []).map(walkText).join(' ');
    const enAll3 = walkText(hW) + ' ' + walkText(hS) + ' ' + walkText(hT);
    check(!/[а-яё]/i.test(enAll3)
      && ctx3.v14Waves.getState().draft.values.simulacrum_pack_interval_ms === 450
      && viewReset3 === 0,
      'V14-15/17/19 RU->EN switch preserves unsaved drafts, emits 0 Cyrillic, and never calls bsView(..., true)');
  }

  // 18) V14-18 (League Calculations & Rewards): 45 rows across 15 League Hub cards, unified bsSync domain v14.encounters,
  //     pure DOM, 0 fetch/alert/confirm/bsView(..., true)/#hex/innerHTML, 0 guest portal exposure, Ctrl+K,
  //     deep routes #leagues/<card>/calculations for all 15 cards, multi-card shared draft & RU/EN persistence.
  {
    const encJs = scripts.get('js/v14-encounters.js') || '';
    const mirrorsJs = scripts.get('js/leagues-hub-mirrors.js') || '';
    const tabLgJs = scripts.get('js/tab-leagues.js') || '';
    const qsJs = scripts.get('js/quick-search.js') || '';
    const portalHtml = read('portal.html');
    const portalJs = read('js/portal.js');
    const encLeagues = [
      'heist', 'ritual', 'expedition', 'blight', 'harvest',
      'delve', 'abyss', 'delirium', 'ultimatum', 'betrayal',
      'beyond', 'torment', 'incursion', 'legion', 'settlers'
    ];

    check(encJs.length > 0 && !encJs.includes('innerHTML')
      && !/\bfetch\s*\(/.test(encJs)
      && !/\b(?:alert|confirm)\s*\(/.test(encJs)
      && !/bsView\s*\([^)]*,\s*true\s*\)/.test(encJs)
      && !/#[0-9a-fA-F]{3,8}\b/.test(encJs)
      && !/client\.db|zero-alloc|fx_quantities|permyriad/i.test(encJs),
      'V14-18 JS enforces pure DOM, 0 fetch/alert/confirm/bsView(..., true)/#hex/forbidden terms');
    check(!portalHtml.includes('v14-encounters.js') && !portalJs.includes('v14-encounters'),
      'V14-18 admin script is never referenced in guest portal.html or portal.js');
    check(tabLgJs.includes("'v14.encounters'") && tabLgJs.includes("activeTab.kind === 'v14_encounters'"),
      'V14-18 integrates unified domain v14.encounters into tab-leagues.js');
    check(encJs.includes("id: 'wave18_ultimatum_conquer_radius', league: 'ultimatum', i18n: 'r_ultRadius', mode: 'C60', min: 50, max: 150, base: 100, sample: 21")
      && encJs.includes("case 'C60':"),
      'Core sync V14-18 wave18_ultimatum_conquer_radius uses C60 (base 21, cap 60)');

    // Verify all 15 cards declare calculations innerTab while keeping 36 total cards (6 virtual) and all prior V14 tabs intact
    const hubCtx18 = vm.createContext({ lang: 'ru', bsSync: { has: () => false, countActive: () => 0, isDirty: () => false, get: () => null }, leaguesData: null, window: {} });
    vm.runInContext(mirrorsJs, hubCtx18, { filename: 'leagues-hub-mirrors.js' });
    const reg18 = vm.runInContext('LEAGUE_HUB_REGISTRY', hubCtx18);
    const mir18 = vm.runInContext('leaguesHubMirrors', hubCtx18);
    const all15HaveCalc = encLeagues.every(id => {
      const spec = mir18.getCardSpec(id);
      const calcTab = spec.innerTabs.find(t => t.id === 'calculations');
      return calcTab && calcTab.kind === 'v14_encounters' && calcTab.domain === 'v14.encounters' && calcTab.encounterLeague === id;
    });
    const priorTabsOk = mir18.getCardSpec('global_maps').innerTabs.some(t => t.id === 'modules')
      && mir18.getCardSpec('settlers').innerTabs.some(t => t.id === 'native')
      && mir18.getCardSpec('wildwood').innerTabs.some(t => t.id === 'native')
      && mir18.getCardSpec('shrine').innerTabs.some(t => t.id === 'evolution')
      && mir18.getCardSpec('delirium').innerTabs.some(t => t.id === 'simulacrum')
      && mir18.getCardSpec('sanctum').innerTabs.some(t => t.id === 'formulas')
      && mir18.getCardSpec('tempest').innerTabs.some(t => t.id === 'tempest')
      && mir18.getCardSpec('breach').innerTabs.some(t => t.id === 'breach_tree');
    check(Object.keys(reg18).length === 36 && mir18.getVirtualGroups().length === 6 && all15HaveCalc && priorTabsOk,
      'LEAGUE_HUB_REGISTRY preserves 36 cards (6 virtual), adds calculations to all 15 cards, and keeps all prior V14/Breach tabs');

    // Verify all 15 deep routes #leagues/<card>/calculations resolve cleanly
    for (const lgId of encLeagues) {
      const parsed = vm.runInContext(`(() => {
        const spec = leaguesHubMirrors.getCardSpec('${lgId}');
        return spec.innerTabs.some(t => t.id === 'calculations');
      })()`, hubCtx18);
      check(parsed === true, 'Route #leagues/' + lgId + '/calculations maps to valid innerTab');
    }

    // Verify Ctrl+K finds #v1418Title via RU/EN synonyms
    for (const q of ['кража', 'квота', 'витрина', 'расчёты лиг', 'league calculations']) {
      searchContext.lang = /[а-яё]/i.test(q) ? 'ru' : 'en';
      const hits = jump.results(jump.build(), q);
      check(hits.some(h => h.item.selector === '#v1418Title'), 'Ctrl+K search "' + q + '" reaches #v1418Title');
    }
    check(qsJs.includes("item.selector === '#v1418Title'") && qsJs.includes("openLeagueCard(lgMatch ? lgMatch[0] : 'heist', 'calculations', '#v1418Title')"),
      'quick-search.js routes #v1418Title directly to openLeagueCard(<card>, "calculations", "#v1418Title")');

    // Interactive VM test for V14-18 shared domain v14.encounters across multiple cards, preset, batch save, RU->EN
    const dom18 = createMiniDom();
    const host18 = dom18.document.createElement('div');
    host18.id = 'hostV1418';
    dom18.document.body.append(host18);
    let viewReset18 = 0;
    const posts18 = [];
    let encVer = 30;
    let encSrv = {
      enabled: false,
      values: {},
      quota: { enabled: false, port: null, itemKey: null, count: 1 },
      curio: { enabled: false, mode: 'minimum', itemKey: null, count: 1 },
    };
    const mockBonusItems = [
      { itemKey: 'Metadata/Items/Currency/CurrencyRerollRare', name: 'Chaos Orb', nameRu: 'Сфера хаоса', nameEn: 'Chaos Orb', maxStack: 20 },
      { itemKey: 'Metadata/Items/Currency/CurrencyModValues', name: 'Divine Orb', nameRu: 'Божественная сфера', nameEn: 'Divine Orb', maxStack: 10 },
    ];
    let jumpedCard = '';
    const ctx18 = vm.createContext({
      console, setTimeout, clearTimeout, structuredClone,
      document: dom18.document,
      lang: 'ru',
      studioSignal: { aborted: false },
      bsView: (_k, r) => { if (r) viewReset18++; return { aborted: false }; },
      bsToast: () => {},
      toast: () => {},
      refreshLeagueHubBadges: () => {},
      openLeagueCard: (c, t) => { jumpedCard = c + '/' + t; },
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      apiRequest: async (url, opts) => {
        const m = (opts?.method || 'GET').toUpperCase();
        if (url === '/api/v14/encounters' && m === 'GET') {
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: encVer, config: encSrv,
              meta: {
                rows: [], presets: [],
                ports: [{ id: 'RibenFell', nameRu: 'Рибен-Фелл', nameEn: 'Riben Fell', isKarui: false }],
                bonusItems: mockBonusItems,
                maxStack: { 'Metadata/Items/Currency/CurrencyRerollRare': 20, 'Metadata/Items/Currency/CurrencyModValues': 10 },
                maxAllowedStack: 20,
              }
            }
          };
        }
        if (url === '/api/v14/sanctum' && m === 'GET') {
          return { ok: true, status: 200, data: { ok: true, version: 1, config: { enabled: false, values: {} }, meta: { rows: [], presets: [] } } };
        }
        if (m === 'POST') {
          const body = JSON.parse(opts.body);
          posts18.push({ url, headers: opts.headers || {}, body });
          if (url === '/api/v14/encounters') { encVer++; encSrv = body.config; return { ok: true, status: 200, data: { ok: true, version: encVer, config: encSrv } }; }
          if (url === '/api/v14/sanctum') { return { ok: true, status: 200, data: { ok: true, version: 2, config: body.config } }; }
        }
        return { ok: false, status: 404 };
      },
    });
    ctx18.window = ctx18;
    vm.runInContext(scripts.get('js/sync-bridge.js'), ctx18, { filename: 'sync-bridge.js' });
    vm.runInContext(scripts.get('js/ui-components.js'), ctx18, { filename: 'ui-components.js' });
    vm.runInContext(scripts.get('js/v14-sanctum.js'), ctx18, { filename: 'v14-sanctum.js' });
    vm.runInContext(encJs, ctx18, { filename: 'v14-encounters.js' });

    const sync18 = ctx18.bsSync;
    check(sync18.has('v14.encounters') && ctx18.v14Encounters.ROWS.length === 45 && ctx18.v14Encounters.LEAGUES.length === 15,
      'V14-18 registers unified domain v14.encounters in bsSync with 45 rows across 15 leagues');

    // Render Heist card -> check exact RU labels, closed details, 0 duplicate IDs
    ctx18.v14Encounters.renderTab(host18, 'heist', () => true);
    await new Promise(r => setTimeout(r, 0));
    check(dom18.document.getElementById('v1418Title')?.textContent === 'Расчёты лиг'
      && (dom18.document.getElementById('v1418Main')?.textContent || '').includes('Кража')
      && !dom18.document.getElementById('v1418LeagueSelect')
      && dom18.document.getElementById('v1418CatFilter') !== null
      && dom18.document.getElementById('v1418Quota')?.textContent === 'Бонус за квоту порта'
      && dom18.document.getElementById('v1418Curio')?.textContent === 'Витрина · минимум / замена'
      && dom18.document.getElementById('v1418CurioDetails')?.open === false
      && dom18.document.getElementById('v1418QuotaDetails')?.open === false
      && dom18.document.getElementById('v1418MoreDetails')?.open === false
      && dom18.document.getElementById('v1418AllDetails')?.open === false,
      'V14-18 renders active league badge without duplicate select, All-leagues filter, and closed secondary details');

    // Preset "lower_costs" sets ONLY Blight tower cost = 90 & Ritual reroll cost = 90 without auto-enabling
    ctx18.v14Encounters.applyPreset('lower_costs');
    const afterLow = ctx18.v14Encounters.getState().draft;
    check(afterLow.enabled === false
      && afterLow.values.wave18_blight_tower_cost_live === 90
      && afterLow.values.wave18_ritual_reroll_cost_live === 90
      && Object.keys(afterLow.values).length === 2,
      'V14-18 Lower costs preset sets blight tower & ritual reroll to 90 without enabling');

    // Simultaneous edits across multiple cards (heist + delve + settlers) survive card switching, and per-card reset only resets that card!
    ctx18.v14Encounters.setEnabled(true);
    ctx18.v14Encounters.setDraftValue('wave18_heist_alert_clamp_live', '75');
    ctx18.v14Encounters.renderTab(host18, 'delve', () => true);
    ctx18.v14Encounters.setDraftValue('delve_reward_depth_quantity_pct', { start: 250, scale: 120 });
    const roDelve = host18.querySelectorAll('[data-v1418-readonly]');
    ctx18.v14Encounters.renderTab(host18, 'settlers', () => true);
    ctx18.v14Encounters.setQuotaDraft({ enabled: true, port: 'RibenFell', itemKey: 'Metadata/Items/Currency/CurrencyRerollRare', count: 3 });
    ctx18.v14Encounters.renderTab(host18, 'betrayal', () => true);
    const roBetr = host18.querySelectorAll('[data-v1418-readonly]');

    const stMulti = ctx18.v14Encounters.getState().draft;
    check(roDelve.length === 1 && roBetr.length === 1
      && stMulti.values.wave18_heist_alert_clamp_live === 75
      && stMulti.values.delve_reward_depth_quantity_pct?.start === 250
      && stMulti.values.delve_reward_depth_quantity_pct?.scale === 120
      && stMulti.quota.enabled === true && stMulti.quota.port === 'RibenFell'
      && ctx18.v14Encounters.isLeagueDirty('heist')
      && ctx18.v14Encounters.isLeagueDirty('delve')
      && ctx18.v14Encounters.isLeagueDirty('settlers'),
      'V14-18 preserves simultaneous multi-card drafts across card switches and renders read-only R rows without inputs');

    // Resetting only heist preserves delve & settlers drafts
    ctx18.v14Encounters.resetLeagueDraftToDefault('heist');
    const stAfterResetHeist = ctx18.v14Encounters.getState().draft;
    check(stAfterResetHeist.values.wave18_heist_alert_clamp_live === undefined
      && stAfterResetHeist.values.delve_reward_depth_quantity_pct?.scale === 120
      && stAfterResetHeist.quota.enabled === true,
      'V14-18 per-card reset clears only that league without losing sibling card drafts');

    // Batch save via bsSync.saveMany sends X-BS-Skip-Revision: 1 on intermediate POST and clears dirty count
    await ctx18.v14Sanctum.ensureLoaded(true);
    ctx18.v14Sanctum.setEnabled(true);
    ctx18.v14Sanctum.setDraftValue('wave18_sanctum_trap_loss', '85');
    const batch18 = await sync18.saveMany(['v14.encounters', 'v14.sanctum'], { silentToast: true });
    check(batch18.ok === true && posts18.length === 2
      && posts18[0].headers['X-BS-Skip-Revision'] === '1'
      && !posts18[1].headers['X-BS-Skip-Revision']
      && sync18.dirtyCount(['v14.encounters', 'v14.sanctum']) === 0,
      'V14-18 bsSync.saveMany batches with X-BS-Skip-Revision: 1 and clears dirty counts');

    // Switch RU -> EN while editing -> preserves unsaved draft, 0 Cyrillic in EN, 0 bsView(..., true)
    ctx18.v14Encounters.setDraftValue('wave18_heist_alert_clamp_live', '85');
    ctx18.lang = 'en';
    const walkText18 = n => (n.textContent || '') + ' ' + (n.children || []).map(walkText18).join(' ');
    let enTextAll = '';
    for (const lgCheck of ['heist', 'delve', 'settlers', 'betrayal', 'ritual']) {
      ctx18.v14Encounters.renderTab(host18, lgCheck, () => true);
      enTextAll += ' ' + walkText18(host18);
    }
    check(!/[а-яё]/i.test(enTextAll)
      && ctx18.v14Encounters.getState().draft.values.wave18_heist_alert_clamp_live === 85
      && dom18.document.getElementById('v1418Title')?.textContent === 'League calculations'
      && viewReset18 === 0,
      'V14-18 RU->EN switch preserves unsaved drafts, emits 0 Cyrillic across cards, and never calls bsView(..., true)');
  }

  // 19) V14-21 (Character limits & gold in #panelQol), V14-24 (Private death summary in #challenges/deathrecap),
  //     and V14-25 (Bandit + Paragon in PoB export on 7075 #challenges/ladder & 7076 #ladder).
  {
    const campGroupHtml = html.split('id="groupCampaign"')[1]?.split('</section>')[0] || '';
    const qolEnd21 = campGroupHtml.indexOf('id="panelCampaign"');
    const qolHtml21 = campGroupHtml.slice(0, qolEnd21);
    const campHtml21 = campGroupHtml.slice(qolEnd21);
    const limJs = scripts.get('js/v14-limits.js') || '';
    const qolJs = scripts.get('js/qol-convenience.js') || '';
    const drJs = scripts.get('js/death-recap.js') || '';
    const chJs = scripts.get('js/tab-challenges.js') || '';
    const csJs = scripts.get('js/character-stats.js') || '';
    const portalHtmlRaw = read('portal.html');

    // V14-21 static DOM & contract checks
    check(!campHtml21.includes('v1421')
      && qolHtml21.includes('id="qolQuickAnchors"')
      && qolHtml21.includes('id="btnJumpQolLimits"')
      && qolHtml21.includes('id="v1421Card"')
      && qolHtml21.includes('<h2 id="v1421Title" tabindex="-1"')
      && qolHtml21.includes('id="v1421Main"')
      && qolHtml21.includes('id="v1421Second"')
      && qolHtml21.includes('id="v1421More"')
      && qolHtml21.includes('id="v1421On"')
      && qolHtml21.includes('id="v1421Try"')
      && qolHtml21.includes('id="lootFullStackCard"')
      && qolHtml21.includes('id="lootAntiClutterCard"')
      && qolHtml21.includes('id="lootSmartIdCard"')
      && /<details\s+id="v1421MoreDetails"(?![^>]*\bopen\b)/.test(qolHtml21),
      'V14-21 card #v1421Card & anchor #btnJumpQolLimits live strictly inside #panelQol with closed Jewels details and intact QoL cards');

    const v21CardSlice = qolHtml21.slice(qolHtml21.indexOf('id="v1421Card"'), qolHtml21.indexOf('id="qolRelatedBar"'));
    check(!/btnSave|btnReset|bsUnsaved/i.test(v21CardSlice) && (html.match(/id="bsUnsavedBar"/g) || []).length === 1,
      'V14-21 has no second save or unsaved bar');

    check(limJs.length > 0
      && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(limJs)
      && !/\bfetch\s*\(/.test(limJs)
      && !/\b(?:alert|confirm)\s*\(/.test(limJs)
      && !/bsView\s*\([^)]*,\s*true\s*\)/.test(limJs)
      && !/#[0-9a-f]{3,8}\b/i.test(limJs)
      && !portalHtmlRaw.includes('v14-limits.js')
      && !portalHtmlRaw.includes('v1421')
      && !portal.includes('v1421')
      && !portal.includes('/api/v14/limits'),
      'V14-21 JS enforces pure DOM, 0 fetch/alert/confirm/bsView(..., true)/#hex, and 0 guest portal exposure');

    const limRu = dictionaries.V14_LIMITS_I18N.ru;
    const limEn = dictionaries.V14_LIMITS_I18N.en;
    check(limRu.btn === 'Лимиты персонажа и золото' && limEn.btn === 'Character limits and gold'
      && limRu.title === 'Лимиты персонажа и золото' && limEn.title === 'Character limits and gold'
      && limRu.main === 'Рюкзак и подбор золота' && limEn.main === 'Backpack and gold pickup'
      && limRu.backpack === 'Рюкзак на 20 ячеек' && limEn.backpack === '20-slot backpack'
      && limRu.second === 'Татуировки' && limEn.second === 'Tattoos'
      && limRu.more === 'Самоцветы' && limEn.more === 'Jewels'
      && limRu.on === 'Включить' && limEn.on === 'Enable'
      && limRu.tryBtn === 'Предпросмотр' && limEn.tryBtn === 'Preview'
      && limRu.individualNote === 'Может действовать отдельный предел' && limEn.individualNote === 'Individual limit may apply',
      'V14-21 V14_LIMITS_I18N matches exact RU/EN contract labels');

    const allLimCopy = Object.values(limRu).concat(Object.values(limEn)).filter(v => typeof v === 'string').join(' ');
    check(!/\b(?:client\.db|zero-alloc|fx_quantities|permyriad|limit_overrides|gold_auto_loot_radius|tattoo_total_limit)\b/i.test(allLimCopy),
      'V14-21 user-facing copy excludes forbidden internal jargon and raw IDs');

    // Route #campaign/limits -> #panelQol without breaking #campaign/fastcampaign or #campaign/skipcampaign
    const rLim = ctx.resolveAdminRoute('#campaign/limits');
    const rFast = ctx.resolveAdminRoute('#campaign/fastcampaign');
    const rSkip = ctx.resolveAdminRoute('#campaign/skipcampaign');
    check(rLim.tab === 'campaign' && rLim.view === 'qol' && rLim.limitsRoute === true && rLim.legacyFocus === '#v1421Title'
      && rFast.tab === 'campaign' && rFast.view === 'campaign' && rFast.legacyFocus === '#panelFastCampaign'
      && rSkip.tab === 'campaign' && rSkip.view === 'campaign' && rSkip.sub === 'skip',
      'V14-21 route #campaign/limits resolves cleanly to #panelQol while preserving legacy campaign hashes');

    // Ctrl+K search checks for V14-21, V14-24, V14-25
    for (const [q, expectedSel] of [
      ['золото', '#v1421Title'],
      ['gold', '#v1421Title'],
      ['смерть', '#v1424Title'],
      ['private death summary', '#v1424Title'],
      ['разбойник', '#v1425Title'],
      ['bandit', '#v1425Title'],
    ]) {
      searchContext.lang = /[а-яё]/i.test(q) ? 'ru' : 'en';
      const hits = jump.results(jump.build(), q);
      check(hits.some(h => h.item.selector === expectedSel),
        'Ctrl+K search "' + q + '" reaches ' + expectedSel);
    }

    // V14-21 interactive VM test: load, edit gold=0, lower tattoo limit triggers bsConfirm, batch X-BS-Skip-Revision: 1, RU->EN preserves draft
    const dom21 = createMiniDom();
    const host21 = dom21.document.createElement('div');
    host21.id = 'v1421VmHost';
    dom21.document.body.append(host21);
    const mk21 = (tag, id, extra = {}) => {
      const n = dom21.document.createElement(tag);
      if (id) n.id = id;
      Object.assign(n, extra);
      host21.append(n);
      return n;
    };
    const els21 = {
      jumpBtn: mk21('button', 'btnJumpQolLimits'),
      card: mk21('div', 'v1421Card'),
      title: mk21('h2', 'v1421Title', { tabIndex: -1 }),
      status: mk21('span', 'v1421Status'),
      globalBadge: mk21('span', 'v1421GlobalBadge'),
      on: mk21('input', 'v1421On', { type: 'checkbox', checked: false }),
      onLbl: mk21('span', 'v1421OnLabel'),
      tryBtn: mk21('button', 'v1421Try'),
      refBtn: mk21('button', 'v1421Refresh'),
      intro: mk21('div', 'v1421IntroHint'),
      loadErr: mk21('div', 'v1421LoadErr', { hidden: true }),
      loadErrTxt: mk21('span', 'v1421LoadErrText'),
      retryBtn: mk21('button', 'v1421Retry'),
      main: mk21('strong', 'v1421Main'),
      backpack: mk21('input', 'v1421Backpack', { type: 'checkbox', checked: false }),
      backpackLabel: mk21('span', 'v1421BackpackLabel'),
      backpackHint: mk21('div', 'v1421BackpackHint'),
      goldHint: mk21('div', 'v1421GoldHint'),
      goldLbl: mk21('label', 'v1421GoldLbl'),
      goldRange: mk21('input', 'v1421GoldRange', { type: 'range', value: '20' }),
      goldVal: mk21('input', 'v1421GoldVal', { type: 'number', value: '' }),
      goldReset: mk21('button', 'v1421GoldReset', { hidden: true }),
      goldNote: mk21('div', 'v1421GoldNote'),
      goldErr: mk21('div', 'v1421GoldErr', { hidden: true }),
      second: mk21('strong', 'v1421Second'),
      tTotLbl: mk21('span', 'v1421TattooTotalLbl'),
      tTot: mk21('input', 'v1421TattooTotal', { type: 'number', value: '' }),
      tTotReset: mk21('button', 'v1421TattooTotalReset', { hidden: true }),
      tTotNote: mk21('span', 'v1421TattooTotalNote'),
      tGrpLbl: mk21('span', 'v1421TattooGroupLbl'),
      tGrp: mk21('input', 'v1421TattooGroup', { type: 'number', value: '' }),
      tGrpReset: mk21('button', 'v1421TattooGroupReset', { hidden: true }),
      tGrpNote: mk21('span', 'v1421TattooGroupNote'),
      tErr: mk21('div', 'v1421TattooErr', { hidden: true }),
      moreDet: mk21('details', 'v1421MoreDetails', { open: false }),
      more: mk21('summary', 'v1421More'),
      tlLbl: mk21('span', 'v1421TimelessLbl'),
      tl: mk21('input', 'v1421Timeless', { type: 'number', value: '' }),
      tlReset: mk21('button', 'v1421TimelessReset', { hidden: true }),
      tlNote: mk21('span', 'v1421TimelessNote'),
      ieLbl: mk21('span', 'v1421ImpossibleLbl'),
      ie: mk21('input', 'v1421Impossible', { type: 'number', value: '' }),
      ieReset: mk21('button', 'v1421ImpossibleReset', { hidden: true }),
      ieNote: mk21('span', 'v1421ImpossibleNote'),
      rjLbl: mk21('span', 'v1421RadiusJewelLbl'),
      rj: mk21('input', 'v1421RadiusJewel', { type: 'number', value: '' }),
      rjReset: mk21('button', 'v1421RadiusJewelReset', { hidden: true }),
      rjNote: mk21('span', 'v1421RadiusJewelNote'),
      jErr: mk21('div', 'v1421JewelErr', { hidden: true }),
      prevBox: mk21('div', 'v1421PreviewBox', { hidden: true }),
      prevTitle: mk21('strong', 'v1421PreviewTitle'),
      prevList: mk21('div', 'v1421PreviewList'),
      compatWarn: mk21('div', 'v1421CompatWarn', { hidden: true }),
    };

    let limVer21 = 10;
    let limSrv21 = { enabled: false, values: {} };
    const posts21 = [];
    let confirmCalls21 = 0;
    let confirmAllow21 = true;
    let viewReset21 = 0;
    const patchedBaselines21 = [];
    const ctx21 = vm.createContext({
      console, setTimeout, clearTimeout, structuredClone,
      document: dom21.document,
      $: id => dom21.document.getElementById(id),
      lang: 'ru',
      studioSignal: { aborted: false },
      bsView: (_k, r) => { if (r) viewReset21++; return { aborted: false }; },
      bsConfirm: async () => { confirmCalls21++; return confirmAllow21; },
      toast: () => {},
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      studioNav: {
        patchBaseline: (k, p) => patchedBaselines21.push({ k, p }),
        refresh: () => {},
        syncUnsavedBar: () => {},
      },
      BS14: {
        getSection: async () => ({
          ok: true, status: 200,
          data: {
            ok: true, version: limVer21, config: limSrv21,
            meta: {
              global: true, limitOverridesCount: 0,
              rows: [
                { key: 'gold_auto_loot_radius', base: 20, effective: 20, min: 0, max: 100, writable: true, individualLimitMayApply: false },
                { key: 'tattoo_total_limit', base: 50, effective: 50, min: 0, max: 1000, writable: true, individualLimitMayApply: false },
                { key: 'tattoo_group_limit', base: 1, effective: 1, min: 0, max: 1000, writable: true, individualLimitMayApply: true },
                { key: 'timeless_jewel_limit', base: 1, effective: 1, min: 0, max: 1000, writable: true, individualLimitMayApply: false },
                { key: 'impossible_escape_limit', base: 1, effective: 1, min: 0, max: 1000, writable: true, individualLimitMayApply: false },
                { key: 'radius_jewel_default_limit', base: 0, effective: 0, min: 0, max: 1000, writable: true, individualLimitMayApply: true },
              ],
            },
          },
        }),
        saveSection: async (slug, cfg, opts) => {
          posts21.push({ slug, cfg, skipRevision: !!opts?.skipRevision });
          limVer21++;
          limSrv21 = cfg;
          return { ok: true, status: 200, data: { ok: true, version: limVer21, config: limSrv21 } };
        },
      },
    });
    ctx21.window = ctx21;
    vm.runInContext(limJs, ctx21, { filename: 'v14-limits.js' });
    ctx21.wireV14LimitsEvents();
    await ctx21.loadV14Limits();

    check(els21.title.textContent === 'Лимиты персонажа и золото'
      && els21.main.textContent === 'Рюкзак и подбор золота'
      && !els21.backpack.checked && els21.backpackLabel.textContent === 'Рюкзак на 20 ячеек'
      && els21.second.textContent === 'Татуировки'
      && els21.more.textContent === 'Самоцветы'
      && els21.tGrpNote.textContent.includes('Может действовать отдельный предел')
      && els21.rjNote.textContent.includes('Может действовать отдельный предел')
      && patchedBaselines21.some(x => x.k === 'qol' && x.p && 'limits' in x.p),
      'V14-21 renders exact RU labels, individual-limit notices, and patches qol baseline without overwriting siblings');

    els21.backpack.checked = true; els21.backpack.onchange();
    check(ctx21.isV14LimitsDirty() && ctx21.readV14LimitsDraft().backpack, 'V14-21 records a backpack-only draft');
    // Edit gold=0 & tattooTotal=0 with enabled=true -> zero text displayed, warning visible, bsConfirm required on save
    els21.on.checked = true; els21.on.onchange();
    els21.goldVal.value = '0'; els21.goldVal.oninput();
    els21.tTot.value = '0'; els21.tTot.oninput();
    check(ctx21.isV14LimitsDirty()
      && els21.goldNote.textContent.includes('автоподбор выключен')
      && els21.tTotNote.textContent.includes('эта проверка отключена')
      && els21.compatWarn.hidden === false,
      'V14-21 explains zero values in prose and shows compatibility warning when disabling/lowering limits');

    confirmAllow21 = false;
    const cancelled21 = await ctx21.saveV14Limits({ skipRevision: true });
    confirmAllow21 = true;
    const saved21 = await ctx21.saveV14Limits({ skipRevision: true });
    check(cancelled21 === false && saved21 === true && confirmCalls21 === 2
      && posts21.length === 1 && posts21[0].skipRevision === true
      && posts21[0].cfg.values.gold_auto_loot_radius === 0
      && posts21[0].cfg.backpack === true
      && posts21[0].cfg.values.tattoo_total_limit === 0,
      'V14-21 confirms lowered/disabled limits via bsConfirm and forwards skipRevision on batch save');

    // Switch RU -> EN while editing -> preserves unsaved draft, 0 Cyrillic in EN, 0 bsView(..., true)
    els21.goldVal.value = '45'; els21.goldVal.oninput();
    ctx21.lang = 'en';
    ctx21.applyLangV14Limits();
    const walkTxt21 = n => (n.textContent || '') + ' ' + (n.children || []).map(walkTxt21).join(' ');
    const enTxt21 = walkTxt21(host21);
    check(!/[а-яё]/i.test(enTxt21)
      && ctx21.readV14LimitsDraft().goldRadius === '45'
      && els21.title.textContent === 'Character limits and gold'
      && els21.backpackLabel.textContent === '20-slot backpack' && els21.backpack.checked
      && els21.tGrpNote.textContent.includes('Individual limit may apply')
      && viewReset21 === 0,
      'V14-21 RU->EN preserves unsaved draft, emits 0 Cyrillic, and never calls bsView(..., true)');

    // Check qol-convenience.js wires limits into unified QoL save/discard
    check(qolJs.includes('readV14LimitsDraft') && qolJs.includes('isV14LimitsDirty')
      && qolJs.includes('saveV14Limits') && qolJs.includes('discardV14Limits'),
      'qol-convenience.js integrates V14-21 into unified QoL batch save and discard');

    // V14-24 static & VM checks
    const v24FnSlice = drJs.slice(drJs.indexOf('function mountV1424ChatSummaryBlock'), drJs.indexOf('function readDeathRecapFormConfig'));
    check(v24FnSlice.length > 0 && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(v24FnSlice)
      && !drJs.includes('clearDirty(')
      && !read('js/death-recap-portal.js').includes('drChatEnabled')
      && !read('js/death-recap-portal.js').includes('v1424')
      && dictionaries.DEATH_RECAP_I18N.ru.v1424Title === 'Личный разбор смерти'
      && dictionaries.DEATH_RECAP_I18N.en.v1424Title === 'Private death summary'
      && dictionaries.DEATH_RECAP_I18N.ru.v1424Main === 'Сообщить в чат'
      && dictionaries.DEATH_RECAP_I18N.en.v1424Main === 'Send to chat'
      && dictionaries.DEATH_RECAP_I18N.ru.v1424Second === 'Язык сообщения'
      && dictionaries.DEATH_RECAP_I18N.en.v1424Second === 'Message language'
      && dictionaries.DEATH_RECAP_I18N.ru.v1424More === 'Пример'
      && dictionaries.DEATH_RECAP_I18N.en.v1424More === 'Example',
      'V14-24 pure-DOM chat summary block matches RU/EN contract and never leaks onto guest portal 7076');

    const dom24 = createMiniDom();
    const host24 = dom24.document.createElement('div');
    host24.id = 'v1424Host';
    dom24.document.body.append(host24);
    const ctx24 = vm.createContext({
      console, setTimeout, clearTimeout,
      document: dom24.document,
      $: id => dom24.document.getElementById(id),
      lang: 'ru',
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      esc: s => String(s ?? ''),
    });
    vm.runInContext(drJs, ctx24, { filename: 'death-recap.js' });
    ctx24.mountV1424ChatSummaryBlock(host24, { chatEnabled: true, chatLanguage: 'ru' }, dictionaries.DEATH_RECAP_I18N.ru);
    const prevRu24 = dom24.document.getElementById('v1424Preview')?.textContent || '';
    const ruMismatchHidden = dom24.document.getElementById('v1424LangMismatch')?.hidden === true;
    ctx24.lang = 'en';
    ctx24.mountV1424ChatSummaryBlock(host24, { chatEnabled: true, chatLanguage: 'ru' }, dictionaries.DEATH_RECAP_I18N.en);
    const enRuMismatchShown = dom24.document.getElementById('v1424LangMismatch')?.hidden === false
      && (dom24.document.getElementById('v1424LangMismatch')?.textContent || '').includes('differs from UI language')
    && dom24.document.getElementById('v1424Preview')?.textContent.includes('Last hit')
    && !/[а-яё]/i.test(dom24.document.getElementById('v1424Preview')?.textContent || '');
    ctx24.mountV1424ChatSummaryBlock(host24, { chatEnabled: true, chatLanguage: 'en' }, dictionaries.DEATH_RECAP_I18N.en);
    const enTxt24 = (function walk(n) { return (n.textContent || '') + ' ' + (n.children || []).map(walk).join(' '); })(host24);
    check(prevRu24.includes('Последний удар — ') && ruMismatchHidden && enRuMismatchShown
      && dom24.document.getElementById('v1424LangMismatch')?.hidden === true
      && dom24.document.getElementById('v1424Title')?.textContent === 'Private death summary'
      && dom24.document.getElementById('v1424Preview')?.textContent.includes('Last hit — ')
      && !/[а-яё]/i.test(enTxt24),
      'V14-24 VM renders side-by-side preview, explicit language mismatch badge, RU/EN private chat preview, and 0 Cyrillic in EN');

    // V14-25 static & VM checks
    const v25FnSlice = chJs.slice(chJs.indexOf('function mountV1425BuildExportCard'), chJs.indexOf('function bindLadderSubtabEvents'));
    check(v25FnSlice.length > 0 && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(v25FnSlice)
      && dictionaries.CH_T.ru.v1425Title === 'Экспорт сборки'
      && dictionaries.CH_T.en.v1425Title === 'Build export'
      && dictionaries.CH_T.ru.v1425Main === 'Выбор разбойника'
      && dictionaries.CH_T.en.v1425Main === 'Bandit choice'
      && dictionaries.CH_T.ru.v1425Second === 'Дополнительные уровни'
      && dictionaries.CH_T.en.v1425Second === 'Paragon levels'
      && dictionaries.CH_T.ru.v1425More === 'Копировать код'
      && dictionaries.CH_T.en.v1425More === 'Copy code'
      && portal.includes('/api/portal/ladder/pob')
      && portal.includes('ldPobExportNote'),
      'V14-25 pure-DOM build export card and guest portal 7076 notes match RU/EN contract');

    const dom25 = createMiniDom();
    const host25 = dom25.document.createElement('div');
    host25.id = 'v1425Host';
    dom25.document.body.append(host25);
    const ctx25 = vm.createContext({
      console, setTimeout, clearTimeout,
      document: dom25.document,
      $: id => dom25.document.getElementById(id),
      lang: 'ru',
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      esc: s => String(s ?? ''),
    });
    vm.runInContext(chJs, ctx25, { filename: 'tab-challenges.js' });
    const mockLd25 = { topPreview: [{ name: 'Hero', className: 'Witch', ascendancyName: 'Elementalist', level: 100, paragonLevel: 3 }], snapshotGroups: [] };
    ctx25.mountV1425BuildExportCard(host25, mockLd25, dictionaries.CH_T.ru);
    const ruTitle25 = dom25.document.getElementById('v1425Title')?.textContent;
    const hasVisibleControls25 = Boolean(dom25.document.getElementById('v1425CharSelect')
      && dom25.document.getElementById('v1425SnapSelect')
      && dom25.document.getElementById('v1425CopyBtn')
      && !dom25.document.getElementById('v1425MoreDetails'));
    const ruParagon25 = dom25.document.getElementById('v1425ParagonVal')?.textContent || '';
    ctx25.lang = 'en';
    ctx25.mountV1425BuildExportCard(host25, mockLd25, dictionaries.CH_T.en);
    const enTxt25 = (function walk(n) { return (n.textContent || '') + ' ' + (n.children || []).map(walk).join(' '); })(host25);
    check(ruTitle25 === 'Экспорт сборки' && hasVisibleControls25
      && ruParagon25.includes('100') && ruParagon25.includes('+3')
      && dom25.document.getElementById('v1425Title')?.textContent === 'Build export'
      && !/[а-яё]/i.test(enTxt25),
      'V14-25 VM renders immediately visible character/snapshot PoB export controls, Bandit/Paragon preview, and 0 Cyrillic in EN');

    // Verify bsCharacterModalHtml handles both bandit-present and legacy null-bandit snapshots in RU & EN
    const csCtx = vm.createContext({ console });
    vm.runInContext(scripts.get('js/studio-dom.js') + '\n' + csJs, csCtx, { filename: 'character-stats.js' });
    const mkModalBuild = bandit => ({
      build: {
        name: 'SmokeExile', account: 'Acc', league: 'Standard', className: 'Marauder', ascendancyName: 'Juggernaut',
        level: 100, paragonLevel: 3, isOnline: false, mainSkill: 'Spark', telemetry: {}, equipment: [], skillGroups: [],
        passives: { allocatedCount: 10, atlasPoints: 100, atlasAllocatedCount: 50, pantheonMajor: 'Brine King', pantheonMinor: 'Shakari' },
        bandit,
      },
      availableSnapshots: [],
    });
    const modalAliraEn = csCtx.bsCharacterModalHtml({
      charName: 'SmokeExile', loading: false, inspectData: mkModalBuild('Alira'), snapId: 'live',
      language: 'en', escape: s => String(s ?? ''), icoFn: () => '', icoKindFn: () => 'item', statsHtml: '', labels: {},
    });
    const modalAdmin = csCtx.bsCharacterModalHtml({
      ...inspectorIds, charName: 'SmokeExile', inspectData: mkModalBuild('Alira'), snapId: 'live', language: 'en',
    });
    check(Object.values(inspectorIds).every(id => modalAdmin.split('id="' + id + '"').length === 2)
      && scripts.get('js/tab-challenges.js').includes('return renderPlayerInspector({')
      && scripts.get('js/tab-challenges.js').includes('dialog.showModal()'),
      'Player inspector renders each admin control exactly once and uses the native dialog');
    const modalOldRu = csCtx.bsCharacterModalHtml({
      charName: 'SmokeExile', loading: false, inspectData: mkModalBuild(null), snapId: 'live',
      language: 'ru', escape: s => String(s ?? ''), icoFn: () => '', icoKindFn: () => 'item', statsHtml: '', labels: {},
    });
    check(modalAliraEn.includes('Alira') && modalAliraEn.includes('+3') && !/[а-яё]/i.test(modalAliraEn)
      && modalOldRu.includes('Нет данных в снимке') && modalOldRu.includes('+3'),
      'V14-25 bsCharacterModalHtml renders Bandit choice, Paragon +N note, and legacy null-bandit snapshots cleanly (0 Cyrillic in EN)');
  }

  // 20) V14-06 (Defences & crits), V14-07 (Nine ailments & curses), V14-08 (Recovery):
  //     static DOM in #panelDifficulty, exact RU/EN contract labels, pure DOM without innerHTML/fetch/bsView(..., true),
  //     0 guest portal exposure, Ctrl+K routes, and interactive VM tests (presets, preview, partial save, RU->EN draft preservation).
  {
    const diffSection = pageHtml('combat');
    const portalHtmlRaw = read('portal.html');
    const guardJs = scripts.get('js/v14-guard.js') || '';
    const ailJs = scripts.get('js/v14-ailments.js') || '';
    const recJs = scripts.get('js/v14-recovery.js') || '';

    // Static DOM anchors & script load order inside #panelDifficulty
    const idx05 = diffSection.indexOf('id="v1405"');
    const idx06 = diffSection.indexOf('id="v1406"');
    const idx07 = diffSection.indexOf('id="v1407"');
    const idx08 = diffSection.indexOf('id="v1408"');
    check(idx06 > 0 && idx05 > idx08 && idx07 > idx06 && idx08 > idx07
      && diffSection.includes('id="v1406Btn"') && diffSection.includes('<h2 id="v1406Title" tabindex="-1"')
      && diffSection.includes('id="v1407Btn"') && diffSection.includes('<h2 id="v1407Title" tabindex="-1"')
      && diffSection.includes('id="v1408Btn"') && diffSection.includes('<h2 id="v1408Title" tabindex="-1"')
      && (html.match(/id="bsUnsavedBar"/g) || []).length === 1,
      'V14-06/07/08 static anchors live in order (before formulas) inside #pageCombat with strictly one #bsUnsavedBar');

    const s05 = html.indexOf('/js/v14-formulas.js');
    const s06 = html.indexOf('/js/v14-guard.js');
    const s07 = html.indexOf('/js/v14-ailments.js');
    const s08 = html.indexOf('/js/v14-recovery.js');
    check(s05 > 0 && s06 > s05 && s07 > s06 && s08 > s07,
      'V14-06/07/08 scripts load in exact order after v14-formulas.js in index.html');

    for (const [tag, src, file, slug] of [
      ['V14-06', guardJs, 'v14-guard.js', 'guard'],
      ['V14-07', ailJs, 'v14-ailments.js', 'ailments'],
      ['V14-08', recJs, 'v14-recovery.js', 'recovery'],
    ]) {
      check(src.length > 0
        && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(src)
        && !/\bfetch\s*\(/.test(src)
        && !/\b(?:window\.)?(?:alert|confirm)\s*\(/.test(src)
        && !/bsView\s*\([^)]*,\s*true\s*\)/.test(src)
        && !/#[0-9a-f]{3,8}\b/i.test(src)
        && !portalHtmlRaw.includes(file)
        && !portal.includes('/api/v14/' + slug),
        `${tag} JS enforces pure DOM, 0 fetch/alert/confirm/bsView(..., true)/#hex, and 0 guest portal exposure`);
    }

    // Exact RU/EN dictionary labels & banned jargon exclusion
    const gRu = dictionaries.V14_GUARD_I18N.ru, gEn = dictionaries.V14_GUARD_I18N.en;
    const aRu = dictionaries.V14_AILMENTS_I18N.ru, aEn = dictionaries.V14_AILMENTS_I18N.en;
    const rRu = dictionaries.V14_RECOVERY_I18N.ru, rEn = dictionaries.V14_RECOVERY_I18N.en;
    check(gRu.btn === 'Защита и криты' && gEn.btn === 'Defences and critical strikes'
      && gRu.title === 'Защита и криты' && gEn.title === 'Defences and critical strikes'
      && gRu.main === 'Броня' && gEn.main === 'Armour'
      && gRu.second === 'Сопротивления' && gEn.second === 'Resistances'
      && gRu.more === 'Критические удары' && gEn.more === 'Critical strikes'
      && gRu.on === 'Включить' && gEn.on === 'Enable'
      && aRu.btn === 'Девять состояний и проклятия' && aEn.btn === 'Nine ailments and curses'
      && aRu.title === 'Девять состояний и проклятия' && aEn.title === 'Nine ailments and curses'
      && aRu.main === 'Урон со временем' && aEn.main === 'Damage over time'
      && aRu.second === 'Стихии' && aEn.second === 'Elements'
      && aRu.more === 'Альтернативные состояния' && aEn.more === 'Alternate ailments'
      && aRu.on === 'Включить' && aEn.on === 'Enable'
      && rRu.btn === 'Восстановление' && rEn.btn === 'Recovery'
      && rRu.title === 'Восстановление' && rEn.title === 'Recovery'
      && rRu.main === 'Оберег' && rEn.main === 'Ward'
      && rRu.second === 'Энергетический щит' && rEn.second === 'Energy shield'
      && rRu.more === 'Похищение и возврат' && rEn.more === 'Leech and recoup'
      && rRu.on === 'Включить' && rEn.on === 'Enable',
      'V14-06/07/08 I18N dictionaries match exact RU/EN contract tables');

    const allCombatCopy = [gRu, gEn, aRu, aEn, rRu, rEn]
      .flatMap(d => Object.values(d))
      .filter(v => typeof v === 'string')
      .join(' ');
    check(!/\b(?:client\.db|zero-alloc|fx_quantities|permyriad|armour_damage_reduction|ignite_base_duration_seconds|ward_restoration_delay_seconds|impale_remaining_hits)\b/i.test(allCombatCopy),
      'V14-06/07/08 user-facing copy excludes internal jargon and raw formula IDs');

    // Ctrl+K search checks in RU & EN
    for (const [q, expectedSel, expectedSub] of [
      ['уклонение', '#v1406Title', 'v1406Btn'],
      ['defences and critical strikes', '#v1406Title', 'v1406Btn'],
      ['поджог', '#v1407Title', 'v1407Btn'],
      ['nine ailments', '#v1407Title', 'v1407Btn'],
      ['лич', '#v1408Title', 'v1408Btn'],
      ['recovery', '#v1408Title', 'v1408Btn'],
    ]) {
      searchContext.lang = /[а-яё]/i.test(q) ? 'ru' : 'en';
      const hits = jump.results(jump.build(), q);
      check(hits.some(h => h.item.selector === expectedSel && h.item.tab === 'difficulty' && h.item.sub === expectedSub),
        `V14-06/07/08 Ctrl+K "${q}" reaches ${expectedSel} via difficulty//${expectedSub}`);
    }

    // Shared VM harness with real v14.js + v14-guard.js + v14-ailments.js + v14-recovery.js
    const cDom = createMiniDom();
    const diffSecC = cDom.sectionByTab.get('difficulty');
    for (const n of ['v1406', 'v1407', 'v1408']) {
      const b = cDom.document.createElement('button');
      b.id = n + 'Btn';
      b.hidden = true;
      const card = cDom.document.createElement('div');
      card.id = n;
      card.className = 'v14-card';
      card.hidden = true;
      const h2 = cDom.document.createElement('h2');
      h2.id = n + 'Title';
      h2.setAttribute('tabindex', '-1');
      card.append(h2);
      diffSecC.append(b, card);
    }

    let cViewResets = 0;
    const cSaves = [];
    const cBaselines = new Map();
    const cStore = {
      guard: { enabled: false, values: {}, system: {} },
      ailments: { enabled: false, values: {}, system: {} },
      recovery: { enabled: false, values: {} },
    };
    let cVer = 1;
    const cCtx = vm.createContext({
      console, setTimeout, clearTimeout, structuredClone, URLSearchParams, AbortController,
      document: cDom.document,
      $: id => cDom.document.getElementById(id),
      lang: 'ru',
      CSS: { escape: s => String(s) },
      studioSignal: { aborted: false },
      bsView: (_k, r) => { if (r) cViewResets++; return new AbortController().signal; },
      bsToast: () => {},
      toast: () => {},
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      studioNav: {
        register: () => {},
        baseline: (k, readFn) => { cBaselines.set(k, readFn()); },
        patchBaseline: (k, patch) => { cBaselines.set(k, { ...(cBaselines.get(k) || {}), ...patch }); },
        refresh: () => {},
        syncUnsavedBar: () => {},
      },
      BS14: {
        _sheets: new Map(),
        register(spec) { this._sheets.set(spec.id, spec); },
        getSection: async (slug) => ({
          ok: true, status: 200,
          data: { ok: true, version: cVer, config: structuredClone(cStore[slug] || { enabled: false, values: {} }), meta: {} },
        }),
        saveSection: async (slug, cfg, opts) => {
          cVer++;
          cSaves.push({ slug, cfg: structuredClone(cfg), skipRevision: !!opts?.skipRevision });
          cStore[slug] = structuredClone(cfg);
          return { ok: true, status: 200, data: { ok: true, version: cVer, config: structuredClone(cfg), meta: {} } };
        },
      },
    });
    cCtx.window = cCtx;
    vm.runInContext(uiCompJs, cCtx, { filename: 'ui-components.js' });
    vm.runInContext(guardJs, cCtx, { filename: 'v14-guard.js' });
    vm.runInContext(ailJs, cCtx, { filename: 'v14-ailments.js' });
    vm.runInContext(recJs, cCtx, { filename: 'v14-recovery.js' });

    const walkDom = n => (n.textContent || '') + ' ' + (n.children || []).map(walkDom).join(' ');

    // --- V14-06 VM checks ---
    const root06 = cDom.document.getElementById('v1406');
    cCtx.v14Guard.enter(root06);
    await new Promise(r => setTimeout(r, 0));
    check(cDom.document.getElementById('v1406Title')?.textContent === 'Защита и криты'
      && cDom.document.getElementById('v1406Main')?.textContent === 'Броня'
      && cDom.document.getElementById('v1406Second')?.textContent === 'Сопротивления'
      && cDom.document.getElementById('v1406More')?.textContent === 'Критические удары'
      && cDom.document.getElementById('v1406On') !== null
      && cDom.document.getElementById('v1406EvasionInspector') !== null
      && cDom.document.getElementById('v1406_f_r_evasion') === null
      && cDom.document.getElementById('v1406_f_r_armour')?.value === '100',
      'V14-06 VM mounts UI-2 RU cards, shows base 100 explicitly, replaces empty Evasion row with Hit Chance inspector');

    // Preset popover Apply to draft
    cDom.document.getElementById('v1406PresetBtn').click();
    cDom.document.getElementById('v1406Preset').value = 'gentle';
    cDom.document.getElementById('v1406PresetApply').click();
    const stG = cCtx.v14Guard.getState().draft;
    const prevArmRu = cDom.document.getElementById('v1406PrevArmour')?.textContent || '';
    check(stG.enabled === false
      && stG['v:armour_damage_reduction'] === '110'
      && stG['v:critical_damage'] === ''
      && stG['v:crit_damage_factor'] === ''
      && cDom.document.getElementById('v1406PreviewBox')?.hidden === false
      && prevArmRu.includes('→'),
      'V14-06 Presets popover Apply to draft sets armour=110 without enabling/stacking crits, and live summary strip updates immediately');

    // Fortification 150% -> 0.7, Tick 125% -> 0.066, crit chain warning when both crit fields edited, RU->EN preserves draft & 0 Cyrillic
    const fortIn = cDom.document.getElementById('v1406_f_r_fortHit');
    fortIn.value = '150'; fortIn.oninput();
    const stunIn = cDom.document.getElementById('v1406_f_r_stunDur');
    stunIn.value = '125'; stunIn.oninput();
    const cdIn = cDom.document.getElementById('v1406_f_r_critDmg');
    const cfIn = cDom.document.getElementById('v1406_f_r_critFactor');
    cdIn.value = '110'; cdIn.oninput();
    cfIn.value = '115'; cfIn.oninput();
    check(cDom.document.getElementById('v1406PrevFort')?.textContent.includes('0.8 → 0.7')
      && cDom.document.getElementById('v1406PrevTick')?.textContent.includes('0.033 с → 0.066 с')
      && cDom.document.getElementById('v1406CritChainWarn')?.hidden === false,
      'V14-06 VM live preview computes Fort 0.8->0.7, Tick 0.033->0.066, and shows crit chain warning when both multipliers edited');

    cCtx.lang = 'en';
    cCtx.v14Guard.localize(root06, 'en');
    const en06 = walkDom(root06);
    check(!/[а-яё]/i.test(en06)
      && cCtx.v14Guard.getState().draft['v:armour_damage_reduction'] === '110'
      && cDom.document.getElementById('v1406Title')?.textContent === 'Defences and critical strikes'
      && cViewResets === 0,
      'V14-06 RU->EN preserves unsaved draft, emits 0 Cyrillic, and never calls bsView(..., true)');

    // --- V14-07 VM checks ---
    cCtx.lang = 'ru';
    const root07 = cDom.document.getElementById('v1407');
    cCtx.v14Ailments.enter(root07);
    await new Promise(r => setTimeout(r, 0));
    const ru07 = walkDom(root07);
    const nineRu = ['Поджог', 'Кровотечение', 'Отравление', 'Охлаждение', 'Заморозка', 'Шок', 'Опаление', 'Хрупкость', 'Ошеломление'];
    check(cDom.document.getElementById('v1407Title')?.textContent === 'Девять состояний и проклятия'
      && cDom.document.getElementById('v1407Main')?.textContent === 'Урон со временем'
      && cDom.document.getElementById('v1407Second')?.textContent === 'Стихии'
      && cDom.document.getElementById('v1407More')?.textContent === 'Альтернативные состояния'
      && nineRu.every(name => ru07.includes(name))
      && cDom.document.getElementById('v1407_f_impale_remaining_hits') === null
      && !('v:impale_remaining_hits' in cCtx.v14Ailments.getState().draft),
      'V14-07 VM renders exact RU labels, all 9 ailment names, single shared alternate pair, and omits impale_remaining_hits');

    cCtx.v14Ailments.applyPreset('short_ailments');
    const stA = cCtx.v14Ailments.getState().draft;
    check(stA.enabled === false
      && stA['v:ignite_base_duration_seconds'] === '90'
      && stA['v:bleed_base_duration_seconds'] === '90'
      && stA['v:poison_base_seconds'] === '90'
      && stA['v:chill_duration_seconds'] === '',
      'V14-07 Short ailments preset sets strictly the 3 DoT durations to 90 without enabling');

    cCtx.lang = 'en';
    cCtx.v14Ailments.localize(root07, 'en');
    const en07 = walkDom(root07);
    const nineEn = ['Ignite', 'Bleeding', 'Poison', 'Chill', 'Freeze', 'Shock', 'Scorch', 'Brittle', 'Sap'];
    check(!/[а-яё]/i.test(en07)
      && nineEn.every(name => en07.includes(name))
      && cCtx.v14Ailments.getState().draft['v:ignite_base_duration_seconds'] === '90'
      && cViewResets === 0,
      'V14-07 RU->EN shows all 9 EN ailment names with 0 Cyrillic, preserves unsaved draft, and never calls bsView(..., true)');

    // --- V14-08 VM checks ---
    cCtx.lang = 'ru';
    const root08 = cDom.document.getElementById('v1408');
    cCtx.v14Recovery.enter(root08);
    await new Promise(r => setTimeout(r, 0));
    check(cDom.document.getElementById('v1408Title')?.textContent === 'Восстановление'
      && cDom.document.getElementById('v1408Main')?.textContent === 'Оберег'
      && cDom.document.getElementById('v1408Second')?.textContent === 'Энергетический щит'
      && cDom.document.getElementById('v1408More')?.textContent === 'Похищение и возврат'
      && cDom.document.getElementById('v1408On') !== null,
      'V14-08 VM renders exact RU DOM labels');

    cCtx.v14Recovery.applyPreset('quick_start');
    const stR = cCtx.v14Recovery.getState().draft;
    check(stR.enabled === false
      && stR['v:ward_restoration_delay_seconds'] === '90'
      && stR['v:energy_shield_recharge_delay_seconds'] === '90'
      && cDom.document.getElementById('v1408PrevWard')?.textContent.includes('2 с → 1.8 с')
      && cDom.document.getElementById('v1408PrevEsRech')?.textContent.includes('ед./мин'),
      'V14-08 Quick start preset sets ward & shield delays to 90 without enabling, and always-visible live summary keeps s and /min units');

    // Partial save (V14-08 acceptance): edit main group + closed leech group, save only main -> leech group stays dirty!
    const lSecIn = cDom.document.getElementById('v1408_f_r_leechSec');
    lSecIn.value = '120'; lSecIn.oninput();
    const partOk = await cCtx.v14Recovery.savePart(['v:ward_restoration_delay_seconds', 'v:energy_shield_recharge_delay_seconds']);
    const afterPart = cCtx.v14Recovery.getState();
    check(partOk === true
      && afterPart.saved['v:ward_restoration_delay_seconds'] === '90'
      && afterPart.saved['v:leech_max_per_second'] === ''
      && afterPart.draft['v:leech_max_per_second'] === '120'
      && cCtx.v14Recovery.isDirty() === true,
      'V14-08 partial save confirms edited primary group while keeping edited closed-group field dirty');

    cCtx.lang = 'en';
    cCtx.v14Recovery.localize(root08, 'en');
    const en08 = walkDom(root08);
    check(!/[а-яё]/i.test(en08)
      && cDom.document.getElementById('v1408Title')?.textContent === 'Recovery'
      && cDom.document.getElementById('v1408PrevEsRech')?.textContent.includes('/min')
      && cCtx.v14Recovery.getState().draft['v:leech_max_per_second'] === '120'
      && cViewResets === 0,
      'V14-08 RU->EN preserves dirty sibling draft, emits 0 Cyrillic, keeps /min units, and never calls bsView(..., true)');

    // Cross-sheet sibling draft preservation & real v14.js BS14 route/order check (#difficulty/guard, #difficulty/ailments, #difficulty/recovery)
    check(cCtx.v14Guard.isDirty() === true && cCtx.v14Guard.getState().draft['v:armour_damage_reduction'] === '110'
      && cCtx.v14Ailments.isDirty() === true && cCtx.v14Ailments.getState().draft['v:ignite_base_duration_seconds'] === '90'
      && cCtx.v14Recovery.isDirty() === true && cCtx.v14Recovery.getState().draft['v:leech_max_per_second'] === '120',
      'V14-06/07/08 preserve all sibling unsaved drafts simultaneously without clearing neighbors');

    const rDom = createMiniDom();
    const rDiffSec = rDom.sectionByTab.get('difficulty');
    for (const n of ['v1405', 'v1406', 'v1407', 'v1408']) {
      const b = rDom.document.createElement('button');
      b.id = n + 'Btn';
      b.hidden = true;
      const card = rDom.document.createElement('div');
      card.id = n;
      card.className = 'v14-card';
      card.hidden = true;
      const h2 = rDom.document.createElement('h2');
      h2.id = n + 'Title';
      h2.setAttribute('tabindex', '-1');
      card.append(h2);
      rDiffSec.append(b, card);
    }
    const rCtx = vm.createContext({
      console, setTimeout, clearTimeout, structuredClone, URLSearchParams, AbortController,
      document: rDom.document,
      $: id => rDom.document.getElementById(id),
      lang: 'ru',
      CSS: { escape: s => String(s) },
      bsView: () => new AbortController().signal,
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      apiRequest: async () => ({ ok: true, status: 200, data: { ok: true, version: 1, config: { enabled: false, values: {}, system: {} }, meta: {}, rows: [], total: 0, totalCatalog: 587, page: 1 } }),
    });
    rCtx.window = rCtx;
    vm.runInContext(v14Js, rCtx, { filename: 'v14.js' });
    vm.runInContext(uiCompJs, rCtx, { filename: 'ui-components.js' });
    vm.runInContext(scripts.get('js/v14-formulas.js'), rCtx, { filename: 'v14-formulas.js' });
    vm.runInContext(guardJs, rCtx, { filename: 'v14-guard.js' });
    vm.runInContext(ailJs, rCtx, { filename: 'v14-ailments.js' });
    vm.runInContext(recJs, rCtx, { filename: 'v14-recovery.js' });
    const diffKeys = rCtx.BS14.list('difficulty').map(s => s.key);
    check(rCtx.BS14.has('difficulty', 'guard')
      && rCtx.BS14.has('difficulty', 'ailments')
      && rCtx.BS14.has('difficulty', 'recovery')
      && diffKeys.indexOf('formulas') === 0
      && diffKeys.indexOf('guard') === 1
      && diffKeys.indexOf('ailments') === 2
      && diffKeys.indexOf('recovery') === 3,
      'V14-06/07/08 register on real BS14 difficulty routes (#difficulty/guard, #difficulty/ailments, #difficulty/recovery) at exact Combat tab positions 1, 2, 3');
  }

  // 21) V14-09 (Charges), V14-10 (Flasks & tinctures), V14-11 (Skills & summons):
  //     static DOM anchors in #pageCombat, exact RU/EN contract labels, pure DOM without
  //     innerHTML/fetch/bsView(..., true)/#hex, 0 guest portal exposure, Ctrl+K routes, and interactive VM tests
  //     (presets, previews, pair validation, tincture search auto-open + sync reset, Vaal sequential + mana warning,
  //     category switch without value loss, RU->EN draft preservation, real BS14 route registration & Combat tab positions).
  {
    const diffSection = pageHtml('combat');
    const gemsSection = pageHtml('combat');
    const portalHtmlRaw = read('portal.html');
    const chargesJs = scripts.get('js/v14-charges.js') || '';
    const flasksJs = scripts.get('js/v14-flasks.js') || '';
    const skillsJs = scripts.get('js/v14-skills.js') || '';

    // Static DOM anchors & script load order
    const idx08 = diffSection.indexOf('id="v1408"');
    const idx09 = diffSection.indexOf('id="v1409"');
    const idx10 = diffSection.indexOf('id="v1410"');
    check(idx08 > 0 && idx09 > idx08 && idx10 > idx09
      && diffSection.includes('id="v1409Btn"') && diffSection.includes('<h2 id="v1409Title" tabindex="-1"')
      && diffSection.includes('id="v1410Btn"') && diffSection.includes('<h2 id="v1410Title" tabindex="-1"')
      && gemsSection.includes('id="v1411Btn"') && gemsSection.includes('id="v1411"')
      && gemsSection.includes('<h2 id="v1411Title" tabindex="-1"')
      && (html.match(/id="bsUnsavedBar"/g) || []).length === 1,
      'V14-09/10/11 static anchors live in #panelDifficulty (after v1408) and #groupGems with strictly one #bsUnsavedBar');

    const s08 = html.indexOf('/js/v14-recovery.js');
    const s09 = html.indexOf('/js/v14-charges.js');
    const s10 = html.indexOf('/js/v14-flasks.js');
    const s11 = html.indexOf('/js/v14-skills.js');
    check(s08 > 0 && s09 > s08 && s10 > s09 && s11 > s10,
      'V14-09/10/11 scripts load in exact order after v14-recovery.js in index.html');

    for (const [tag, src, file, slug] of [
      ['V14-09', chargesJs, 'v14-charges.js', 'charges'],
      ['V14-10', flasksJs, 'v14-flasks.js', 'flasks'],
      ['V14-11', skillsJs, 'v14-skills.js', 'skills'],
    ]) {
      check(src.length > 0
        && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(src)
        && !/\bfetch\s*\(/.test(src)
        && !/\b(?:window\.)?(?:alert|confirm)\s*\(/.test(src)
        && !/bsView\s*\([^)]*,\s*true\s*\)/.test(src)
        && !/#[0-9a-f]{3,8}\b/i.test(src)
        && !portalHtmlRaw.includes(file)
        && !portal.includes('/api/v14/' + slug),
        `${tag} JS enforces pure DOM, 0 fetch/alert/confirm/bsView(..., true)/#hex, and 0 guest portal exposure`);
    }

    // Exact RU/EN dictionary labels, no English parenthetical duplicate in RU, no banned jargon/raw IDs
    const chRu = dictionaries.V14_CHARGES_I18N.ru, chEn = dictionaries.V14_CHARGES_I18N.en;
    const flRu = dictionaries.V14_FLASKS_I18N.ru, flEn = dictionaries.V14_FLASKS_I18N.en;
    const skRu = dictionaries.V14_SKILLS_I18N.ru, skEn = dictionaries.V14_SKILLS_I18N.en;
    check(chRu.btn === 'Заряды' && chEn.btn === 'Charges'
      && chRu.title === 'Заряды' && chEn.title === 'Charges'
      && chRu.main === 'Длительность' && chEn.main === 'Duration'
      && chRu.second === 'Выносливость' && chEn.second === 'Endurance'
      && chRu.more === 'Ярость и энергия' && chEn.more === 'Frenzy and power'
      && chRu.on === 'Включить' && chEn.on === 'Enable'
      && chRu.presetLonger.includes('Дольше') && chEn.presetLonger.includes('Longer')
      && !chRu.rageGroupTitle.includes('(Rage)')
      && flRu.btn === 'Флаконы и настойки' && flEn.btn === 'Flasks and tinctures'
      && flRu.title === 'Флаконы и настойки' && flEn.title === 'Flasks and tinctures'
      && flRu.main.includes('Расход') && flEn.main.includes('Cost')
      && flRu.second.includes('Восстановление') && flEn.second.includes('Recovery')
      && flRu.more === 'Настойки' && flEn.more === 'Tinctures'
      && flRu.on === 'Включить' && flEn.on === 'Enable'
      && flRu.presetReserve.includes('Запас') && flEn.presetReserve.includes('Reserve')
      && skRu.btn === 'Навыки и призыв' && skEn.btn === 'Skills and summons'
      && skRu.title === 'Навыки и призыв' && skEn.title === 'Skills and summons'
      && skRu.main === 'Души Ваал' && skEn.main === 'Vaal souls'
      && skRu.second.includes('Резервирование') && skEn.second.includes('reservation')
      && skRu.more.includes('Пределы призыва') && skEn.more.includes('Summon limits')
      && skRu.on === 'Включить' && skEn.on === 'Enable'
      && skRu.presetSavings.includes('Экономия') && skEn.presetSavings.includes('Savings')
      && skRu.perEnemyBadge === 'На одном враге' && skEn.perEnemyBadge === 'Per enemy'
      && skRu.atMost === 'Не больше' && skEn.atMost === 'At most',
      'V14-09/10/11 I18N dictionaries match UI-2 RU/EN contract tables');

    const allBatch2Copy = [chRu, chEn, flRu, flEn, skRu, skEn]
      .flatMap(d => Object.values(d))
      .filter(v => typeof v === 'string')
      .join(' ');
    check(!/\b(?:client\.db|zero-alloc|fx_quantities|fx_modifiers|permyriad|charge_duration_ms|flask_max_charges|vaal_soul_cost_required|BaseTotalNumberOfSigilsAllowed)\b/i.test(allBatch2Copy),
      'V14-09/10/11 user-facing copy excludes internal jargon and raw formula/stat IDs');

    // Ctrl+K search checks in RU & EN
    for (const [q, expectedTab, expectedSel, expectedSub] of [
      ['заряды', 'difficulty', '#v1409Title', 'v1409Btn'],
      ['charges', 'difficulty', '#v1409Title', 'v1409Btn'],
      ['фласки', 'difficulty', '#v1410Title', 'v1410Btn'],
      ['flasks and tinctures', 'difficulty', '#v1410Title', 'v1410Btn'],
      ['ваал', 'gems', '#v1411Title', 'v1411Btn'],
      ['skills and summons', 'gems', '#v1411Title', 'v1411Btn'],
    ]) {
      searchContext.lang = /[а-яё]/i.test(q) ? 'ru' : 'en';
      const hits = jump.results(jump.build(), q);
      check(hits.some(h => h.item.selector === expectedSel && h.item.tab === expectedTab && h.item.sub === expectedSub),
        `V14-09/10/11 Ctrl+K "${q}" reaches ${expectedSel} via ${expectedTab}//${expectedSub}`);
    }

    // Shared VM harness for V14-09, V14-10, V14-11
    const c2Dom = createMiniDom();
    const diffSec2 = c2Dom.sectionByTab.get('difficulty');
    const gemsSec2 = c2Dom.sectionByTab.get('gems');
    for (const [sec, id] of [[diffSec2, 'v1409'], [diffSec2, 'v1410'], [gemsSec2, 'v1411']]) {
      const b = c2Dom.document.createElement('button');
      b.id = id + 'Btn';
      b.hidden = true;
      const card = c2Dom.document.createElement('div');
      card.id = id;
      card.className = 'v14-card';
      card.hidden = true;
      const h2 = c2Dom.document.createElement('h2');
      h2.id = id + 'Title';
      h2.setAttribute('tabindex', '-1');
      card.append(h2);
      sec.append(b, card);
    }

    let c2ViewResets = 0;
    const c2Saves = [];
    const c2Baselines = new Map();
    const c2Store = {
      charges: { enabled: false, values: {}, scales: {} },
      flasks: { enabled: false, values: {} },
      skills: { enabled: false, values: {}, bonus: {} },
    };
    const c2Meta = {
      charges: { conflictHalted: false },
      flasks: { supportedPairs: [{ cost: 60, max: 80 }, { cost: 15, max: 45 }, { cost: 10, max: 30 }], coverageComplete: true },
      skills: {},
    };
    let c2Ver = 1;
    const c2Ctx = vm.createContext({
      console, setTimeout, clearTimeout, structuredClone, URLSearchParams, AbortController,
      document: c2Dom.document,
      $: id => c2Dom.document.getElementById(id),
      lang: 'ru',
      CSS: { escape: s => String(s) },
      studioSignal: { aborted: false },
      bsView: (_k, r) => { if (r) c2ViewResets++; return new AbortController().signal; },
      bsToast: () => {},
      toast: () => {},
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      studioNav: {
        register: () => {},
        baseline: (k, readFn) => { c2Baselines.set(k, readFn()); },
        patchBaseline: (k, patch) => { c2Baselines.set(k, { ...(c2Baselines.get(k) || {}), ...patch }); },
        refresh: () => {},
        syncUnsavedBar: () => {},
      },
      BS14: {
        _sheets: new Map(),
        register(spec) { this._sheets.set(spec.id, spec); },
        getSection: async (slug) => ({
          ok: true, status: 200,
          data: { ok: true, version: c2Ver, config: structuredClone(c2Store[slug] || { enabled: false, values: {} }), meta: structuredClone(c2Meta[slug] || {}) },
        }),
        saveSection: async (slug, cfg, opts) => {
          c2Ver++;
          c2Saves.push({ slug, cfg: structuredClone(cfg), skipRevision: !!opts?.skipRevision });
          c2Store[slug] = structuredClone(cfg);
          return { ok: true, status: 200, data: { ok: true, version: c2Ver, config: structuredClone(cfg), meta: structuredClone(c2Meta[slug] || {}) } };
        },
      },
    });
    c2Ctx.window = c2Ctx;
    vm.runInContext(uiCompJs, c2Ctx, { filename: 'ui-components.js' });
    vm.runInContext(chargesJs, c2Ctx, { filename: 'v14-charges.js' });
    vm.runInContext(flasksJs, c2Ctx, { filename: 'v14-flasks.js' });
    vm.runInContext(skillsJs, c2Ctx, { filename: 'v14-skills.js' });

    const walkDom2 = n => (n.textContent || '') + ' ' + (n.children || []).map(walkDom2).join(' ');

    // --- V14-09 Charges VM checks ---
    const root09 = c2Dom.document.getElementById('v1409');
    c2Ctx.v14Charges.enter(root09);
    await new Promise(r => setTimeout(r, 0));
    check(c2Dom.document.getElementById('v1409Title')?.textContent === 'Заряды'
      && c2Dom.document.getElementById('v1409Main')?.textContent === 'Длительность'
      && c2Dom.document.getElementById('v1409Second')?.textContent === 'Выносливость'
      && c2Dom.document.getElementById('v1409More')?.textContent === 'Ярость и энергия'
      && c2Dom.document.getElementById('v1409On') !== null
      && c2Dom.document.getElementById('v1409StdCapTitle') !== null
      && c2Dom.document.getElementById('v1409CardRage') !== null
      && c2Dom.document.getElementById('v1409CardScales') !== null,
      'V14-09 VM mounts UI-2 RU cards with visible Standard Cap, Rage, and 8-group per-charge cards');

    c2Ctx.v14Charges.applyPreset('longer');
    const extraIn = c2Dom.document.getElementById('v1409_pl_extra');
    const limIn = c2Dom.document.getElementById('v1409_pl_limit');
    const pdrIn = c2Dom.document.getElementById('v1409_f_r_physRed');
    extraIn.value = '3'; extraIn.oninput();
    limIn.value = '5'; limIn.oninput();
    pdrIn.value = '150'; pdrIn.oninput();
    const st09 = c2Ctx.v14Charges.getState().draft;
    check(st09.enabled === false
      && st09['v:charge_duration_ms'] === '110'
      && c2Dom.document.getElementById('v1409PrevDur')?.textContent.includes('11 000 мс')
      && c2Dom.document.getElementById('v1409PrevCap')?.textContent.includes('0 → 0 · 3 → 5')
      && c2Dom.document.getElementById('v1409PrevRed')?.textContent.includes('−20% → −30%'),
      'V14-09 Longer preset sets charge_duration_ms=110 without enabling; live preview renders 11000 ms, PlusL 0->0/3->5, and C90 -20%->-30%');

    c2Ctx.lang = 'en';
    c2Ctx.v14Charges.localize(root09, 'en');
    const en09 = walkDom2(root09);
    check(!/[а-яё]/i.test(en09)
      && c2Ctx.v14Charges.getState().draft['v:charge_duration_ms'] === '110'
      && c2Dom.document.getElementById('v1409Title')?.textContent === 'Charges'
      && c2ViewResets === 0,
      'V14-09 RU->EN preserves unsaved draft, emits 0 Cyrillic, and never calls bsView(..., true)');

    // --- V14-10 Flasks & tinctures VM checks ---
    c2Ctx.lang = 'ru';
    const root10 = c2Dom.document.getElementById('v1410');
    c2Ctx.v14Flasks.enter(root10);
    await new Promise(r => setTimeout(r, 0));
    check(c2Dom.document.getElementById('v1410Title')?.textContent === 'Флаконы и настойки'
      && c2Dom.document.getElementById('v1410Main')?.textContent === 'Расход и заряды'
      && c2Dom.document.getElementById('v1410Second')?.textContent === 'Восстановление и длительность'
      && c2Dom.document.getElementById('v1410More')?.textContent === 'Настойки'
      && c2Dom.document.getElementById('v1410On') !== null
      && c2Dom.document.getElementById('v1410CardTinc') !== null,
      'V14-10 VM mounts UI-2 RU cards with separate Cost, Recovery, and Tinctures cards');

    // Invalid pair (charges_per_use=140 on 60/80 -> 84 > 80) shows #v1410PairWarn and blocks save
    const costIn = c2Dom.document.getElementById('v1410_f_r_chargesPerUse');
    const costRng = c2Dom.document.getElementById('v1410_f_r_chargesPerUse_rng');
    costIn.value = '140'; costIn.oninput();
    const blockedSave10 = await c2Ctx.v14Flasks.save({ silentToast: true });
    check(blockedSave10 === false
      && c2Dom.document.getElementById('v1410PairWarn')?.hidden === false
      && c2Saves.length === 0,
      'V14-10 pair overflow (60*140%=84 > 80) displays pair warning and blocks save');

    // Reset button ↺ returns number (explicit base 100) AND range slider synchronously
    const costRow = costIn.closest('.bsu-param-row');
    const costResetBtn = costRow.querySelectorAll('button')[0];
    costResetBtn.click();
    check(costIn.value === '100' && costRng.value === '100'
      && c2Ctx.v14Flasks.getState().draft['v:flask_charges_per_use'] === ''
      && c2Dom.document.getElementById('v1410PairWarn')?.hidden === true,
      'V14-10 reset button ↺ resets both number input (to explicit base 100) and range slider synchronously and clears pair warning');

    // Preset Reserve sets ONLY flask_max_charges=110 without enabling
    c2Ctx.v14Flasks.applyPreset('reserve');
    const st10 = c2Ctx.v14Flasks.getState().draft;
    check(st10.enabled === false
      && st10['v:flask_max_charges'] === '110'
      && st10['v:flask_charges_per_use'] === ''
      && c2Dom.document.getElementById('v1410PrevPair')?.textContent.includes('60/88')
      && c2Dom.document.getElementById('v1410PrevSmall')?.textContent.includes('0 → 0, 1 → 1'),
      'V14-10 Reserve preset sets flask_max_charges=110 without enabling and live preview shows uses/remainder for 60/88 and 0->0, 1->1');

    c2Ctx.lang = 'en';
    c2Ctx.v14Flasks.localize(root10, 'en');
    const en10 = walkDom2(root10);
    check(!/[а-яё]/i.test(en10)
      && c2Ctx.v14Flasks.getState().draft['v:flask_max_charges'] === '110'
      && c2Dom.document.getElementById('v1410Title')?.textContent === 'Flasks and tinctures'
      && c2ViewResets === 0,
      'V14-10 RU->EN preserves unsaved draft, emits 0 Cyrillic, and never calls bsView(..., true)');

    // --- V14-11 Skills & summons VM checks ---
    c2Ctx.lang = 'ru';
    const root11 = c2Dom.document.getElementById('v1411');
    c2Ctx.v14Skills.enter(root11);
    await new Promise(r => setTimeout(r, 0));
    const ru11 = walkDom2(root11);
    check(c2Dom.document.getElementById('v1411Title')?.textContent === 'Навыки и призыв'
      && c2Dom.document.getElementById('v1411Main')?.textContent === 'Души Ваал'
      && c2Dom.document.getElementById('v1411Second')?.textContent === 'Резервирование и стоимость'
      && c2Dom.document.getElementById('v1411More')?.textContent === 'Пределы призыва и прибавки'
      && c2Dom.document.getElementById('v1411On') !== null
      && c2Dom.document.getElementById('v1411_b_brands_meta')?.textContent.includes('На одном враге')
      && ru11.includes('Не больше')
      && ru11.includes('только исходящий урон'),
      'V14-11 VM renders UI-2 RU cards, "На одном враге" on brands, "Не больше" on L ceilings, and outgoing-only aura notes');

    // Preset Savings sets ONLY mana_cost_final_multiplied=90 without enabling
    c2Ctx.v14Skills.applyPreset('savings');
    const st11Pre = c2Ctx.v14Skills.getState().draft;
    check(st11Pre.enabled === false
      && st11Pre['v:mana_cost_final_multiplied'] === '90'
      && st11Pre['v:vaal_soul_cost_required'] === '',
      'V14-11 Savings preset sets strictly mana_cost_final_multiplied=90 without enabling');

    // Sequential Vaal preview (50% cost + 50% capacity -> 10/20 then 10/10) + mana shortage warning + category switch preserves draft
    const vcIn = c2Dom.document.getElementById('v1411_f_r_vaalCost');
    const vcapIn = c2Dom.document.getElementById('v1411_f_r_vaalCap');
    const mcIn = c2Dom.document.getElementById('v1411_f_r_manaCost');
    const resvIn = c2Dom.document.getElementById('v1411_f_r_reserved');
    vcIn.value = '50'; vcIn.oninput();
    vcapIn.value = '50'; vcapIn.oninput();
    mcIn.value = '200'; mcIn.oninput();
    resvIn.value = '150'; resvIn.oninput();
    const catSel11 = c2Dom.document.getElementById('v1411CatSel');
    catSel11.value = 'auras'; catSel11.onchange();
    check(c2Dom.document.getElementById('v1411PrevVaal')?.textContent.includes('10/20')
      && c2Dom.document.getElementById('v1411PrevVaal')?.textContent.includes('10/10')
      && c2Dom.document.getElementById('v1411PrevMana')?.textContent.includes('Нехватка')
      && c2Ctx.v14Skills.getState().draft['v:vaal_soul_cost_required'] === '50'
      && c2Ctx.v14Skills.getState().draft['v:mana_cost_final_multiplied'] === '200',
      'V14-11 live preview shows sequential Vaal 10/20 -> 10/10, mana shortage warning, and category switch keeps draft numbers intact');

    c2Ctx.lang = 'en';
    c2Ctx.v14Skills.localize(root11, 'en');
    const en11 = walkDom2(root11);
    check(!/[а-яё]/i.test(en11)
      && c2Dom.document.getElementById('v1411Title')?.textContent === 'Skills and summons'
      && c2Dom.document.getElementById('v1411_b_brands_meta')?.textContent.includes('Per enemy')
      && en11.includes('At most')
      && c2Ctx.v14Skills.getState().draft['v:vaal_soul_cost_required'] === '50'
      && c2ViewResets === 0,
      'V14-11 RU->EN preserves unsaved draft, renders Per enemy / At most with 0 Cyrillic, and never calls bsView(..., true)');

    // Cross-sheet sibling draft preservation
    check(c2Ctx.v14Charges.isDirty() === true && c2Ctx.v14Charges.getState().draft['v:charge_duration_ms'] === '110'
      && c2Ctx.v14Flasks.isDirty() === true && c2Ctx.v14Flasks.getState().draft['v:flask_max_charges'] === '110'
      && c2Ctx.v14Skills.isDirty() === true && c2Ctx.v14Skills.getState().draft['v:vaal_soul_cost_required'] === '50',
      'V14-09/10/11 preserve all sibling unsaved drafts simultaneously without clearing neighbors');

    // Real BS14 registration order & routes (#difficulty/charges pos 4, #difficulty/flasks pos 5, #gems/skills pos 0)
    const r2Dom = createMiniDom();
    const r2DiffSec = r2Dom.sectionByTab.get('difficulty');
    const r2GemsSec = r2Dom.sectionByTab.get('gems');
    for (const [sec, n] of [
      [r2DiffSec, 'v1405'], [r2DiffSec, 'v1406'], [r2DiffSec, 'v1407'], [r2DiffSec, 'v1408'],
      [r2DiffSec, 'v1409'], [r2DiffSec, 'v1410'], [r2GemsSec, 'v1411'],
    ]) {
      const b = r2Dom.document.createElement('button');
      b.id = n + 'Btn';
      b.hidden = true;
      const card = r2Dom.document.createElement('div');
      card.id = n;
      card.className = 'v14-card';
      card.hidden = true;
      const h2 = r2Dom.document.createElement('h2');
      h2.id = n + 'Title';
      h2.setAttribute('tabindex', '-1');
      card.append(h2);
      sec.append(b, card);
    }
    const r2Ctx = vm.createContext({
      console, setTimeout, clearTimeout, structuredClone, URLSearchParams, AbortController,
      document: r2Dom.document,
      $: id => r2Dom.document.getElementById(id),
      lang: 'ru',
      CSS: { escape: s => String(s) },
      bsView: () => new AbortController().signal,
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      apiRequest: async () => ({ ok: true, status: 200, data: { ok: true, version: 1, config: { enabled: false, values: {}, scales: {}, bonus: {} }, meta: {}, rows: [], total: 0, totalCatalog: 587, page: 1 } }),
    });
    r2Ctx.window = r2Ctx;
    vm.runInContext(v14Js, r2Ctx, { filename: 'v14.js' });
    vm.runInContext(uiCompJs, r2Ctx, { filename: 'ui-components.js' });
    vm.runInContext(scripts.get('js/v14-formulas.js'), r2Ctx, { filename: 'v14-formulas.js' });
    vm.runInContext(scripts.get('js/v14-guard.js'), r2Ctx, { filename: 'v14-guard.js' });
    vm.runInContext(scripts.get('js/v14-ailments.js'), r2Ctx, { filename: 'v14-ailments.js' });
    vm.runInContext(scripts.get('js/v14-recovery.js'), r2Ctx, { filename: 'v14-recovery.js' });
    vm.runInContext(chargesJs, r2Ctx, { filename: 'v14-charges.js' });
    vm.runInContext(flasksJs, r2Ctx, { filename: 'v14-flasks.js' });
    vm.runInContext(skillsJs, r2Ctx, { filename: 'v14-skills.js' });
    const diffKeys2 = r2Ctx.BS14.forTab('difficulty').map(s => s.key);
    const gemsKeys2 = r2Ctx.BS14.forTab('gems').map(s => s.key);
    check(r2Ctx.BS14.has('difficulty', 'charges')
      && r2Ctx.BS14.has('difficulty', 'flasks')
      && r2Ctx.BS14.has('gems', 'skills')
      && diffKeys2.indexOf('charges') === 4
      && diffKeys2.indexOf('flasks') === 5
      && gemsKeys2.indexOf('skills') === 0,
      'V14-09/10/11 register on real BS14 routes (#difficulty/charges pos 4, #difficulty/flasks pos 5, #gems/skills pos 0)');
  }

  // V14-20 (Sockets & affixes) + V14-22 (Party play): Wave 1 final batch 1C-3 static, Ctrl+K & VM suite
  {
    const socketsJs = scripts.get('js/v14-sockets.js') || '';
    const partyJs = scripts.get('js/v14-party.js') || '';
    const craftSection = html.split('data-page="crafting"')[1]?.split('</section>')[0] || '';
    const diffSection3 = pageHtml('combat');
    const portalHtml3 = read('portal.html');

    check(socketsJs.length > 0 && partyJs.length > 0
      && craftSection.includes('id="v1420Btn"') && craftSection.includes('id="v1420"')
      && craftSection.includes('<h2 id="v1420Title" tabindex="-1"')
      && diffSection3.includes('id="v1422Btn"') && diffSection3.includes('id="v1422"')
      && diffSection3.includes('<h2 id="v1422Title" tabindex="-1"')
      && !portalHtml3.includes('v14-sockets.js') && !portalHtml3.includes('v14-party.js'),
      'V14-20/22 static hosts live in #panelCrafting and #panelDifficulty and scripts are excluded from portal.html');

    for (const [name, src] of [['v14-sockets.js', socketsJs], ['v14-party.js', partyJs]]) {
      check(!src.includes('innerHTML') && !src.includes('insertAdjacentHTML')
        && !/#[0-9a-fA-F]{3,8}\b/.test(src)
        && !/\bfetch\s*\(/.test(src)
        && !/\bbsView\s*\([^)]*,\s*true\s*\)/.test(src),
        `${name} uses pure DOM without innerHTML, hex colors, raw fetch(), or bsView(..., true)`);
    }

    // Ctrl+K search destinations
    for (const [q, expectedTab, expectedSel, expectedSub] of [
      ['сокеты', 'crafting', '#v1420Title', 'v1420Btn'],
      ['sockets and affixes', 'crafting', '#v1420Title', 'v1420Btn'],
      ['кооп', 'difficulty', '#v1422Title', 'v1422Btn'],
      ['party play', 'difficulty', '#v1422Title', 'v1422Btn'],
    ]) {
      searchContext.lang = /[а-яё]/i.test(q) ? 'ru' : 'en';
      const hits = jump.results(jump.build(), q);
      check(hits.some(h => h.item.selector === expectedSel && h.item.tab === expectedTab && h.item.sub === expectedSub),
        `V14-20/22 Ctrl+K "${q}" reaches ${expectedSel} via ${expectedTab}//${expectedSub}`);
    }

    // Shared VM harness for V14-20 and V14-22
    const c3Dom = createMiniDom();
    const craftSec3 = c3Dom.sectionByTab.get('crafting');
    const diffSec3 = c3Dom.sectionByTab.get('difficulty');
    for (const [sec, id] of [[craftSec3, 'v1420'], [diffSec3, 'v1422']]) {
      const b = c3Dom.document.createElement('button');
      b.id = id + 'Btn';
      b.hidden = true;
      const card = c3Dom.document.createElement('div');
      card.id = id;
      card.className = 'v14-card';
      card.hidden = true;
      const h2 = c3Dom.document.createElement('h2');
      h2.id = id + 'Title';
      h2.setAttribute('tabindex', '-1');
      card.append(h2);
      sec.append(b, card);
    }

    let c3ViewResets = 0;
    const c3Saves = [];
    const c3Baselines = new Map();
    const c3Store = {
      sockets: { enabled: false, values: {}, colorPercent: 100 },
      party: { enabled: false, values: {} },
    };
    const c3Meta = {
      sockets: {
        global: true,
        colorPercent: 100,
        rows: [
          { key: 'rare_max_prefixes', base: 3, effective: 3, min: 0, max: 6, writable: true },
          { key: 'socket_max_belt', base: 0, effective: 0, min: 0, max: 0, writable: false },
        ],
      },
      party: {
        partyConstants: { normalLife: 50, magicLife: 60, rareLife: 80, uniqueLife: 100, qtyNormalPct: 23, qtyHardModePct: 53 },
      },
    };
    let c3Ver = 1;
    const c3Ctx = vm.createContext({
      console, setTimeout, clearTimeout, structuredClone, URLSearchParams, AbortController,
      document: c3Dom.document,
      $: id => c3Dom.document.getElementById(id),
      lang: 'ru',
      CSS: { escape: s => String(s) },
      studioSignal: { aborted: false },
      bsView: (_k, r) => { if (r) c3ViewResets++; return new AbortController().signal; },
      bsToast: () => {},
      toast: () => {},
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      studioNav: {
        register: () => {},
        baseline: (k, readFn) => { c3Baselines.set(k, readFn()); },
        patchBaseline: (k, patch) => { c3Baselines.set(k, { ...(c3Baselines.get(k) || {}), ...patch }); },
        refresh: () => {},
        syncUnsavedBar: () => {},
      },
      BS14: {
        _sheets: new Map(),
        register(spec) { this._sheets.set(spec.id, spec); },
        getSection: async (slug) => ({
          ok: true, status: 200,
          data: { ok: true, version: c3Ver, config: structuredClone(c3Store[slug] || { enabled: false, values: {} }), meta: structuredClone(c3Meta[slug] || {}) },
        }),
        saveSection: async (slug, cfg, opts) => {
          c3Ver++;
          c3Saves.push({ slug, cfg: structuredClone(cfg), skipRevision: !!opts?.skipRevision });
          c3Store[slug] = structuredClone(cfg);
          return { ok: true, status: 200, data: { ok: true, version: c3Ver, config: structuredClone(cfg), meta: structuredClone(c3Meta[slug] || {}) } };
        },
      },
    });
    c3Ctx.window = c3Ctx;
    vm.runInContext(uiCompJs, c3Ctx, { filename: 'ui-components.js' });
    vm.runInContext(socketsJs, c3Ctx, { filename: 'v14-sockets.js' });
    vm.runInContext(partyJs, c3Ctx, { filename: 'v14-party.js' });

    const walkDom3 = n => (n.textContent || '') + ' ' + (n.children || []).map(walkDom3).join(' ');

    // --- V14-20 Sockets & affixes VM checks ---
    const root20 = c3Dom.document.getElementById('v1420');
    c3Ctx.v14Sockets.enter(root20);
    await new Promise(r => setTimeout(r, 0));
    check(c3Dom.document.getElementById('v1420Title')?.textContent === 'Гнёзда и свойства'
      && c3Dom.document.getElementById('v1420Main')?.textContent === 'Цветные гнёзда'
      && c3Dom.document.getElementById('v1420Second')?.textContent === 'Префиксы'
      && c3Dom.document.getElementById('v1420More')?.textContent === 'Суффиксы'
      && c3Dom.document.getElementById('v1420On') !== null
      && c3Dom.document.getElementById('v1420_f_r_belt') === null
      && c3Dom.document.getElementById('v1420BeltHint')?.hidden === true
      && c3Dom.document.getElementById('v1420CardClasses') !== null,
      'V14-20 VM mounts UI-2 RU cards, omits socket_max_belt from editable list, and keeps Belt hint hidden until searched');

    // Searching "Пояс" reveals #v1420BeltHint info notice
    const clsQ20 = c3Dom.document.getElementById('v1420ClassSearch');
    clsQ20.value = 'Пояс'; clsQ20.oninput();
    check(c3Dom.document.getElementById('v1420BeltHint')?.hidden === false,
      'V14-20 searching "Пояс" shows belt fixed-at-0 info notice');
    clsQ20.value = ''; clsQ20.oninput();

    // Search by "меч" -> 3 sword rows; category filter "armour" -> 5 armour rows
    const q20 = c3Dom.document.getElementById('v1420Query');
    q20.value = 'меч'; q20.oninput();
    const swordRowCount = c3Dom.document.getElementById('v1420Rows').children.length;
    q20.value = ''; q20.oninput();
    const cat20 = c3Dom.document.getElementById('v1420CatSel');
    cat20.value = 'armour'; cat20.onchange();
    const armourRowCount = c3Dom.document.getElementById('v1420Rows').children.length;
    cat20.value = 'all'; cat20.onchange();
    check(swordRowCount === 3 && armourRowCount === 5,
      `V14-20 filters swords (3 rows, got ${swordRowCount}) and armour (5 rows, got ${armourRowCount})`);

    // Live preview coloured socket chance without dirtying draft, then edit colorPercent & rare_max_prefixes
    const ilvl20 = c3Dom.document.getElementById('v1420PrevIlvl');
    ilvl20.value = '100'; ilvl20.oninput();
    check(c3Ctx.v14Sockets.isDirty() === false
      && c3Dom.document.getElementById('v1420PrevColor')?.textContent.includes('35% → 35%'),
      'V14-20 always-visible live preview updates coloured socket chance by item level without dirtying draft');

    const colIn = c3Dom.document.getElementById('v1420_color');
    const preIn = c3Dom.document.getElementById('v1420_f_r_rareMaxPre');
    colIn.value = '120'; colIn.oninput();
    preIn.value = '4'; preIn.oninput();
    check(c3Ctx.v14Sockets.isDirty() === true
      && c3Dom.document.getElementById('v1420PrevColor')?.textContent.includes('35% → 42%'),
      'V14-20 draft edits update preview (35% -> 42%) and mark view dirty');

    c3Ctx.lang = 'en';
    c3Ctx.v14Sockets.localize(root20, 'en');
    const en20 = walkDom3(root20);
    check(!/[а-яё]/i.test(en20)
      && c3Dom.document.getElementById('v1420Title')?.textContent === 'Sockets and affixes'
      && c3Dom.document.getElementById('v1420Main')?.textContent === 'Coloured sockets'
      && c3Dom.document.getElementById('v1420Second')?.textContent === 'Prefixes'
      && c3Dom.document.getElementById('v1420More')?.textContent === 'Suffixes'
      && c3Ctx.v14Sockets.getState().draft.colorPercent === '120'
      && c3Ctx.v14Sockets.getState().draft['v:rare_max_prefixes'] === '4'
      && c3ViewResets === 0,
      'V14-20 RU->EN preserves unsaved draft, emits 0 Cyrillic, and never calls bsView(..., true)');

    // --- V14-22 Party play VM checks ---
    c3Ctx.lang = 'ru';
    const root22 = c3Dom.document.getElementById('v1422');
    c3Ctx.v14Party.enter(root22);
    await new Promise(r => setTimeout(r, 0));
    const ru22Text = walkDom3(root22);
    check(c3Dom.document.getElementById('v1422Title')?.textContent === 'Групповая игра'
      && c3Dom.document.getElementById('v1422Main')?.textContent === 'Здоровье врагов'
      && c3Dom.document.getElementById('v1422Second')?.textContent === 'Количество добычи'
      && c3Dom.document.getElementById('v1422More')?.textContent === 'Доля опыта в группе'
      && c3Dom.document.getElementById('v1422On') !== null
      && c3Dom.document.getElementById('v1422_f_r_xpShare') === null
      && c3Dom.document.getElementById('v1422CardXp') !== null
      && !ru22Text.includes('Только чтение'),
      'V14-22 VM mounts UI-2 RU cards with visible inline XP share calculator and zero "Только чтение" repetition');

    // Preset Duo sets party_monster_life_+% = 90 without enabling; toggle segmented party size 1 vs 2
    c3Ctx.v14Party.applyPreset('duo');
    const qtyIn22 = c3Dom.document.getElementById('v1422_f_r_itemQty');
    qtyIn22.value = '120'; qtyIn22.oninput();
    c3Dom.document.getElementById('v1422SizeBtn1').click();
    const soloLifeTxt = c3Dom.document.getElementById('v1422PrevLife')?.textContent || '';
    const soloQtyTxt = c3Dom.document.getElementById('v1422PrevQty')?.textContent || '';
    c3Dom.document.getElementById('v1422SizeBtn2').click();
    const duoLifeTxt = c3Dom.document.getElementById('v1422PrevLife')?.textContent || '';
    const duoQtyTxt = c3Dom.document.getElementById('v1422PrevQty')?.textContent || '';
    const refQtyTxt = c3Dom.document.getElementById('v1422PrevRef')?.textContent || '';
    check(c3Ctx.v14Party.getState().draft.enabled === false
      && c3Ctx.v14Party.getState().draft['v:party_monster_life_+%'] === '90'
      && soloLifeTxt.includes('+0%') && soloQtyTxt.includes('×1.00')
      && duoLifeTxt.includes('+45%') && duoQtyTxt.includes('×1.28')
      && refQtyTxt.includes('×1.60'),
      'V14-22 Duo preset sets life=90 without enabling; segmented party size switcher toggles solo (+0%/×1.00) vs 2 players (+45%/×1.28) and shows 1.50->1.60 reference');

    c3Ctx.lang = 'en';
    c3Ctx.v14Party.localize(root22, 'en');
    const en22 = walkDom3(root22);
    check(!/[а-яё]/i.test(en22)
      && c3Dom.document.getElementById('v1422Title')?.textContent === 'Party play'
      && c3Dom.document.getElementById('v1422Main')?.textContent === 'Monster life'
      && c3Dom.document.getElementById('v1422Second')?.textContent === 'Item quantity'
      && c3Dom.document.getElementById('v1422More')?.textContent === 'Party experience share'
      && c3Ctx.v14Party.getState().draft['v:party_monster_life_+%'] === '90'
      && c3ViewResets === 0,
      'V14-22 RU->EN preserves unsaved draft, emits 0 Cyrillic, and never calls bsView(..., true)');

    // Cross-sheet sibling draft preservation (V14-20 and V14-22 simultaneously dirty)
    check(c3Ctx.v14Sockets.isDirty() === true && c3Ctx.v14Sockets.getState().draft.colorPercent === '120'
      && c3Ctx.v14Party.isDirty() === true && c3Ctx.v14Party.getState().draft['v:party_monster_life_+%'] === '90',
      'V14-20 and V14-22 preserve sibling unsaved drafts simultaneously without clearing neighbors');

    const dr20 = id => c3Dom.document.getElementById('v1420Drop' + id);
    check(dr20('Title').textContent === 'Sockets and links on drop' && !dr20('Enabled').checked,
      'Drop sockets are opt-in and localized');
    dr20('Enabled').checked = true; dr20('Enabled').onchange();
    dr20('Mode').value = 'cap'; dr20('Mode').onchange();
    dr20('MaxSockets').value = '2'; dr20('MaxSockets').oninput();
    dr20('MaxLinks').value = '2'; dr20('MaxLinks').oninput();
    check(dr20('Error').hidden && dr20('MinSockets').disabled && dr20('MinLinks').disabled
      && dr20('MinSockets').value === '2' && dr20('MinLinks').value === '2',
      'Low caps stay valid without editing disabled minimum fields');
    dr20('Mode').value = 'replace'; dr20('Mode').onchange();
    dr20('MinSockets').value = '6'; dr20('MinSockets').oninput();
    dr20('MaxSockets').value = '5'; dr20('MaxSockets').oninput();
    check(!await c3Ctx.v14Sockets.save() && !dr20('Error').hidden && !/[а-яё]/i.test(dr20('Error').textContent),
      'Invalid drop range blocks saving and reports an English error');
    dr20('MaxSockets').value = '6'; dr20('MaxSockets').oninput();
    dr20('LinkMode').value = 'full'; dr20('LinkMode').onchange();
    check(await c3Ctx.v14Sockets.save() && c3Store.sockets.dropSockets.enabled
      && c3Store.sockets.dropSockets.mode === 'replace' && c3Store.sockets.dropSockets.minSockets === 6
      && c3Store.sockets.dropSockets.linkMode === 'full' && c3Store.sockets.colorPercent === 120,
      'Drop sockets round-trip independently of existing colour and affix settings');

    // Real BS14 registration order & exact menu positions (#crafting/sockets pos 0, #difficulty/party pos 6)
    const r3Dom = createMiniDom();
    const r3DiffSec = r3Dom.sectionByTab.get('difficulty');
    const r3CraftSec = r3Dom.sectionByTab.get('crafting');
    for (const [sec, n] of [
      [r3DiffSec, 'v1405'], [r3DiffSec, 'v1406'], [r3DiffSec, 'v1407'], [r3DiffSec, 'v1408'],
      [r3DiffSec, 'v1409'], [r3DiffSec, 'v1410'], [r3DiffSec, 'v1422'], [r3CraftSec, 'v1420'],
    ]) {
      const b = r3Dom.document.createElement('button');
      b.id = n + 'Btn';
      b.hidden = true;
      const card = r3Dom.document.createElement('div');
      card.id = n;
      card.className = 'v14-card';
      card.hidden = true;
      const h2 = r3Dom.document.createElement('h2');
      h2.id = n + 'Title';
      h2.setAttribute('tabindex', '-1');
      card.append(h2);
      sec.append(b, card);
    }
    const r3Ctx = vm.createContext({
      console, setTimeout, clearTimeout, structuredClone, URLSearchParams, AbortController,
      document: r3Dom.document,
      $: id => r3Dom.document.getElementById(id),
      lang: 'ru',
      CSS: { escape: s => String(s) },
      bsView: () => new AbortController().signal,
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      apiRequest: async () => ({ ok: true, status: 200, data: { ok: true, version: 1, config: { enabled: false, values: {}, colorPercent: 100 }, meta: {}, rows: [], total: 0, totalCatalog: 587, page: 1 } }),
    });
    r3Ctx.window = r3Ctx;
    vm.runInContext(v14Js, r3Ctx, { filename: 'v14.js' });
    vm.runInContext(uiCompJs, r3Ctx, { filename: 'ui-components.js' });
    vm.runInContext(scripts.get('js/v14-formulas.js'), r3Ctx, { filename: 'v14-formulas.js' });
    vm.runInContext(scripts.get('js/v14-guard.js'), r3Ctx, { filename: 'v14-guard.js' });
    vm.runInContext(scripts.get('js/v14-ailments.js'), r3Ctx, { filename: 'v14-ailments.js' });
    vm.runInContext(scripts.get('js/v14-recovery.js'), r3Ctx, { filename: 'v14-recovery.js' });
    vm.runInContext(scripts.get('js/v14-charges.js'), r3Ctx, { filename: 'v14-charges.js' });
    vm.runInContext(scripts.get('js/v14-flasks.js'), r3Ctx, { filename: 'v14-flasks.js' });
    vm.runInContext(partyJs, r3Ctx, { filename: 'v14-party.js' });
    vm.runInContext(socketsJs, r3Ctx, { filename: 'v14-sockets.js' });
    const diffKeys3 = r3Ctx.BS14.forTab('difficulty').map(s => s.key);
    const craftKeys3 = r3Ctx.BS14.forTab('crafting').map(s => s.key);
    check(r3Ctx.BS14.has('crafting', 'sockets')
      && r3Ctx.BS14.has('difficulty', 'party')
      && craftKeys3.indexOf('sockets') === 0
      && diffKeys3.indexOf('party') === 6,
      'V14-20/22 register on real BS14 routes (#crafting/sockets pos 0, #difficulty/party pos 6)');
  }

  // Wave 2 Batch 2-1: V14-28 (Restored tattoos) + V14-30 (Unique variants) + V14-31 (Abyss jewels)
  {
    const tattoosJs = scripts.get('js/v14-tattoos.js') || '';
    const variantsJs = scripts.get('js/v14-variants.js') || '';
    const seedsJs = scripts.get('js/v14-seeds.js') || '';
    const portalJsSrc = read('js/portal.js');
    const portalHtmlW2 = read('portal.html');
    const idolsSectionW2 = pageHtml('content');
    const uniquesSectionW2 = pageHtml('balance');

    check(tattoosJs.length > 0 && variantsJs.length > 0 && seedsJs.length > 0
      && idolsSectionW2.includes('id="v1428Btn"') && idolsSectionW2.includes('id="v1428"')
      && idolsSectionW2.includes('<h2 id="v1428Title" tabindex="-1"')
      && uniquesSectionW2.includes('id="v1431Btn"') && uniquesSectionW2.includes('id="v1431"')
      && uniquesSectionW2.includes('<h2 id="v1431Title" tabindex="-1"')
      && uniquesSectionW2.includes('id="v1430Btn"') && uniquesSectionW2.includes('id="v1430"')
      && uniquesSectionW2.includes('<h2 id="v1430Title" tabindex="-1"')
      && html.indexOf('/js/v14-tattoos.js') < html.indexOf('/js/v14-seeds.js')
      && !portalHtmlW2.includes('v14-tattoos.js')
      && !portalHtmlW2.includes('v14-variants.js')
      && !portalHtmlW2.includes('v14-seeds.js')
      && (html.match(/id="bsUnsavedBar"/g) || []).length === 1,
      'V14-28/30/31 static hosts live in #groupRestored/#panelUniques, tattoos precedes seeds, admin scripts excluded from portal.html, single #bsUnsavedBar');

    for (const [name, src] of [['v14-tattoos.js', tattoosJs], ['v14-variants.js', variantsJs], ['v14-seeds.js', seedsJs]]) {
      check(!src.includes('innerHTML') && !src.includes('insertAdjacentHTML')
        && !/#[0-9a-fA-F]{3,8}\b/.test(src)
        && !/\bfetch\s*\(/.test(src)
        && !/\bbsView\s*\([^)]*,\s*true\s*\)/.test(src),
        `${name} uses pure DOM without innerHTML, hex colors, raw fetch(), or bsView(..., true)`);
    }
    check(!variantsJs.includes('studioNav.register') && !seedsJs.includes('studioNav.register')
      && !seedsJs.includes('0x40336050') && !portalJsSrc.includes('0x40336050'),
      'V14-30/31 R-sections have no save bar registration and never port TinyMt32 into JS');

    // Ctrl+K search destinations (RU & EN)
    for (const [q, expectedTab, expectedSel, expectedSub] of [
      ['татуировки', 'idols', '#v1428Title', 'v1428Btn'],
      ['restored tattoos', 'idols', '#v1428Title', 'v1428Btn'],
      ['маканга', 'idols', '#v1428Title', 'v1428Btn'],
      ['уники', 'uniques', '#v1430Title', 'v1430Btn'],
      ['unique variants', 'uniques', '#v1430Title', 'v1430Btn'],
      ['foulborn', 'uniques', '#v1430Title', 'v1430Btn'],
      ['исторический', 'idols', '#v1431Title', 'v1431Btn'],
      ['abyss jewels', 'idols', '#v1431Title', 'v1431Btn'],
      ['festering vengeance', 'idols', '#v1431Title', 'v1431Btn'],
    ]) {
      searchContext.lang = /[а-яё]/i.test(q) ? 'ru' : 'en';
      const hits = jump.results(jump.build(), q);
      check(hits.some(h => h.item.selector === expectedSel && h.item.tab === expectedTab && h.item.sub === expectedSub),
        `V14-28/30/31 Ctrl+K "${q}" reaches ${expectedSel} via ${expectedTab}//${expectedSub}`);
    }

    // Shared VM harness for V14-28, V14-30, V14-31
    const w2Dom = createMiniDom();
    const idolsSecW2 = w2Dom.sectionByTab.get('idols');
    const uniquesSecW2 = w2Dom.sectionByTab.get('uniques');
    for (const [sec, id] of [[idolsSecW2, 'v1428'], [uniquesSecW2, 'v1430'], [idolsSecW2, 'v1431']]) {
      const b = w2Dom.document.createElement('button');
      b.id = id + 'Btn';
      b.hidden = true;
      const card = w2Dom.document.createElement('div');
      card.id = id;
      card.className = 'v14-card';
      card.hidden = true;
      const h2 = w2Dom.document.createElement('h2');
      h2.id = id + 'Title';
      h2.setAttribute('tabindex', '-1');
      card.append(h2);
      sec.append(b, card);
    }

    const sampleForbiddenClasses = [
      ['Ranger', 'Охотница'], ['Duelist', 'Дуэлянт'], ['Marauder', 'Дикарь'],
      ['Templar', 'Жрец'], ['Witch', 'Ведьма'], ['Shadow', 'Бандит'], ['Scion', 'Дворянка'],
    ];
    const sampleTattooRows = [
      { id: 'Metadata/Items/Currency/TattooHonouredSample', name: 'Honoured Tattoo of the Hatungo', kind: 'disabled', available: true, weight: 0 },
      ...sampleForbiddenClasses.map(([enCls, ruCls]) => ({
        id: 'Metadata/Items/Currency/AncestralTattooSpecialUnique7' + enCls,
        name: 'Forbidden Tattoo of the ' + enCls,
        kind: 'forbidden',
        available: true,
        weight: 0,
        classRu: ruCls,
        classEn: enCls,
      })),
    ];

    let w2ViewResets = 0;
    let w2Ver = 1;
    let w2TattooCfg = { enabled: false, leagues: [], areaIds: [], minLevel: 68, weights: {} };
    const w2Saves = [];
    const w2VariantCalls = [];
    const w2SeedSignals = [];
    let w2SeedDefer = null;
    const w2Baselines = new Map();

    const w2Ctx = vm.createContext({
      console, setTimeout, clearTimeout, structuredClone, URLSearchParams, AbortController,
      document: w2Dom.document,
      $: id => w2Dom.document.getElementById(id),
      lang: 'ru',
      CSS: { escape: s => String(s) },
      studioSignal: { aborted: false },
      bsView: (_k, r) => { if (r) w2ViewResets++; return new AbortController().signal; },
      bsToast: () => {},
      toast: () => {},
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      studioNav: {
        register: () => {},
        baseline: (k, readFn) => { w2Baselines.set(k, readFn()); },
        patchBaseline: (k, patch) => { w2Baselines.set(k, { ...(w2Baselines.get(k) || {}), ...patch }); },
        refresh: () => {},
        syncUnsavedBar: () => {},
      },
      BS14: {
        _sheets: new Map(),
        register(spec) { this._sheets.set(spec.id, spec); },
        getSection: async (slug, opts) => {
          if (slug === 'tattoos') {
            return {
              ok: true, status: 200,
              data: {
                ok: true, version: w2Ver,
                config: structuredClone(w2TattooCfg),
                meta: {
                  rows: structuredClone(sampleTattooRows),
                  leagues: ['Standard'],
                  areas: [{ id: 'MapWorldsBeach', name: 'Beach' }, { id: 'MapWorldsDunes', name: 'Dunes' }],
                  canEnable: true,
                },
              },
            };
          }
          if (slug === 'variants') {
            const q = opts?.query || {};
            w2VariantCalls.push({ kind: q.kind, page: q.page, q: q.q, lang: q.lang });
            const isVest = q.kind === 'vestigial';
            return {
              ok: true, status: 200,
              data: {
                ok: true,
                kind: isVest ? 'vestigial' : 'foulborn',
                total: isVest ? 426 : 248,
                totalRows: isVest ? 476 : 363,
                page: Number(q.page) || 1,
                rows: isVest
                  ? [{ name: 'Alpha', changes: [{ from: null, to: '+10 to Strength' }] }, { name: 'Beta', changes: [{ from: null, to: '+10 to Dexterity' }] }]
                  : [{ name: 'Alpha', changes: [{ from: '+5 to Strength', to: '+20 to Strength' }, { from: '+5% Speed', to: '+15% Speed' }] }, { name: 'Beta', changes: [{ from: '+10 Life', to: '+40 Life' }] }],
              },
            };
          }
          if (slug === 'seeds') {
            if (opts?.signal) w2SeedSignals.push(opts.signal);
            if (w2SeedDefer) {
              const p = w2SeedDefer;
              w2SeedDefer = null;
              return p;
            }
            const q = opts?.query || {};
            return {
              ok: true, status: 200,
              data: {
                ok: true,
                version: Number(q.v) || 7,
                jewelName: q.lang === 'en' ? 'Festering Vengeance' : 'Самоцвет Бездны №' + (q.v || '7'),
                seed: Number(q.seed) || 100,
                node: Number(q.node) || 26725,
                nodeName: 'Beef',
                pathDependent: String(q.v) === '11',
                conditional: true,
                note: String(q.v) === '11' ? (q.lang === 'en' ? 'Path dependent' : 'Зависит от пути') : null,
                rows: [{ name: 'Abyssal Might', node: Number(q.node) || 26725, replaces: true, stats: [{ label: '+20 to Strength', value: 20 }], conditional: true }],
                total: 1,
                page: 1,
              },
            };
          }
          return { ok: false, status: 404 };
        },
        saveSection: async (slug, cfg, opts) => {
          w2Ver++;
          w2Saves.push({ slug, cfg: structuredClone(cfg), skipRevision: !!opts?.skipRevision });
          w2TattooCfg = structuredClone(cfg);
          return { ok: true, status: 200, data: { ok: true, version: w2Ver, config: structuredClone(cfg), meta: {} } };
        },
      },
    });
    w2Ctx.window = w2Ctx;
    vm.runInContext(scripts.get('js/ui-components.js'), w2Ctx, { filename: 'ui-components.js' });
    vm.runInContext(tattoosJs, w2Ctx, { filename: 'v14-tattoos.js' });
    vm.runInContext(variantsJs, w2Ctx, { filename: 'v14-variants.js' });
    vm.runInContext(seedsJs, w2Ctx, { filename: 'v14-seeds.js' });

    const walkDomW2 = n => (n.textContent || '') + ' ' + (n.children || []).map(walkDomW2).join(' ');

    // --- V14-28 Tattoos VM checks ---
    const root28 = w2Dom.document.getElementById('v1428');
    w2Ctx.v14Tattoos.enter(root28);
    await new Promise(r => setTimeout(r, 0));
    check(w2Dom.document.getElementById('v1428Title')?.textContent === 'Возвращённые татуировки'
      && w2Dom.document.getElementById('v1428Main')?.textContent === 'Лиги'
      && w2Dom.document.getElementById('v1428Second')?.textContent === 'Отключённые татуировки'
      && w2Dom.document.getElementById('v1428More')?.textContent === 'Запретные татуировки'
      && w2Dom.document.getElementById('v1428On')?.checked === false
      && w2Dom.document.getElementById('v1428MoreDet')?.open === false,
      'V14-28 VM mounts exact RU DOM labels, starts unchecked, and keeps Forbidden details closed');

    const kindSel28 = w2Dom.document.getElementById('v1428KindSel');
    kindSel28.value = 'forbidden'; kindSel28.onchange();
    check(w2Dom.document.getElementById('v1428Rows').children.length === 7,
      'V14-28 forbidden filter shows all 7 Forbidden tattoos');
    kindSel28.value = 'all'; kindSel28.onchange();

    // Live summary renders cleanly without dirtying draft; invalid weight > 1 rejected; valid edit preserves across RU->EN
    check(w2Dom.document.getElementById('v1428PreviewBox') !== null
      && w2Dom.document.getElementById('v1428PrereqRefresh') !== null
      && w2Ctx.v14Tattoos.isDirty() === false, 'V14-28 live summary & prereq checklist mount without dirtying draft');
    const firstWInput = w2Dom.document.getElementById('v1428w_Metadata_Items_Currency_TattooHonouredSample');
    firstWInput.value = '1.05'; firstWInput.oninput();
    check(await w2Ctx.v14Tattoos.save({ silentToast: true }) === false && w2Saves.length === 0,
      'V14-28 rejects weight out of 0..1 bounds before saving');
    firstWInput.value = '0.25'; firstWInput.oninput();
    w2Dom.document.getElementById('v1428SelectAllAreas').click();
    const lgCb = w2Dom.document.getElementById('v1428LeaguesList').querySelectorAll('input')[0];
    lgCb.checked = true; lgCb.onchange();
    w2Ctx.lang = 'en';
    w2Ctx.v14Tattoos.localize(root28, 'en');
    const en28 = walkDomW2(root28);
    check(!/[а-яё]/i.test(en28)
      && w2Dom.document.getElementById('v1428Title')?.textContent === 'Restored tattoos'
      && w2Dom.document.getElementById('v1428Main')?.textContent === 'Leagues'
      && w2Dom.document.getElementById('v1428Second')?.textContent === 'Disabled tattoos'
      && w2Dom.document.getElementById('v1428More')?.textContent === 'Forbidden tattoos'
      && w2Ctx.v14Tattoos.isDirty() === true
      && w2Ctx.v14Tattoos.getState().draft['w:Metadata/Items/Currency/TattooHonouredSample'] === '0.25'
      && w2ViewResets === 0,
      'V14-28 RU->EN preserves unsaved draft, emits 0 Cyrillic, and never calls bsView(..., true)');

    // --- V14-30 Variants VM checks ---
    w2Ctx.lang = 'ru';
    const root30 = w2Dom.document.getElementById('v1430');
    w2Ctx.v14Variants.enter(root30);
    await new Promise(r => setTimeout(r, 5));
    check(w2Dom.document.getElementById('v1430Title')?.textContent === 'Варианты уникальных предметов'
      && walkDomW2(w2Dom.document.getElementById('v1430Main')).includes('Foulborn')
      && walkDomW2(w2Dom.document.getElementById('v1430Second')).includes('Vestigial')
      && w2Dom.document.getElementById('v1430More')?.textContent === 'Исходное свойство'
      && w2Dom.document.getElementById('v1430CountFoulborn')?.textContent.includes('248')
      && w2Dom.document.getElementById('v1430CountFoulborn')?.textContent.includes('363')
      && w2Dom.document.getElementById('v1430CountVestigial')?.textContent.includes('426')
      && w2Dom.document.getElementById('v1430CountVestigial')?.textContent.includes('476'),
      'V14-30 VM mounts RU comparison UI and renders two separate counters (248/363 and 426/476) without summing');

    // Side-by-side comparison cards & kind switch resets page to 1
    const cards30 = w2Dom.document.getElementById('v1430Rows').children;
    check(cards30.length > 0 && cards30[0].classList.contains('bsu-diff-card'),
      'V14-30 renders side-by-side comparison cards');
    w2Dom.document.getElementById('v1430Next').click();
    await new Promise(r => setTimeout(r, 5));
    w2Dom.document.getElementById('v1430Second').click();
    await new Promise(r => setTimeout(r, 5));
    const lastVarCall = w2VariantCalls[w2VariantCalls.length - 1];
    check(lastVarCall && lastVarCall.kind === 'vestigial' && lastVarCall.page === '1'
      && w2Dom.document.getElementById('v1430Count')?.textContent.includes('426')
      && w2Dom.document.getElementById('v1430Count')?.textContent.includes('476'),
      'V14-30 switching foulborn -> vestigial resets page to 1 and renders 426 / 476');

    w2Ctx.lang = 'en';
    w2Ctx.v14Variants.localize(root30, 'en');
    await new Promise(r => setTimeout(r, 5));
    const en30 = walkDomW2(root30);
    check(!/[а-яё]/i.test(en30)
      && w2Dom.document.getElementById('v1430Title')?.textContent === 'Unique variants'
      && walkDomW2(w2Dom.document.getElementById('v1430Main')).includes('Changed')
      && walkDomW2(w2Dom.document.getElementById('v1430Second')).includes('Legacy')
      && w2Dom.document.getElementById('v1430More')?.textContent === 'Original modifier'
      && w2ViewResets === 0,
      'V14-30 RU->EN emits 0 Cyrillic and never calls bsView(..., true)');

    // --- V14-31 Seeds VM checks ---
    w2Ctx.lang = 'ru';
    const root31 = w2Dom.document.getElementById('v1431');
    w2Ctx.v14Seeds.enter(root31);
    check(w2Dom.document.getElementById('v1431Title')?.textContent === 'Вневременные самоцветы'
      && w2Dom.document.getElementById('v1431Main')?.textContent === 'Версия'
      && w2Dom.document.getElementById('v1431Second')?.textContent === 'Номер самоцвета'
      && w2Dom.document.getElementById('v1431More')?.textContent === 'Узел дерева'
      && w2Dom.document.getElementById('v1431Notice')?.textContent.includes('Если узел затронут')
      && w2Dom.document.getElementById('v1431PathNote')?.hidden === true,
      'V14-31 VM mounts exact RU DOM labels and shows "Если узел затронут" notice BEFORE calculation');

    // Selecting v11 reveals path note; changing seed cancels in-flight request without bsView(..., true)
    const ver31 = w2Dom.document.getElementById('v1431Version');
    const seed31 = w2Dom.document.getElementById('v1431Seed');
    const node31 = w2Dom.document.getElementById('v1431Node');
    ver31.value = '11'; ver31.onchange();
    check(w2Dom.document.getElementById('v1431PathNote')?.hidden === false,
      'V14-31 selecting version 11 shows path dependency note');
    node31.value = '26725'; node31.oninput();
    let resolveDeferred;
    w2SeedDefer = new Promise(r => { resolveDeferred = r; });
    const pendingCalc = w2Ctx.v14Seeds.calculate();
    seed31.value = '555'; seed31.oninput();
    check(w2SeedSignals.length === 1 && w2SeedSignals[0].aborted === true && w2ViewResets === 0,
      'V14-31 changing seed immediately aborts previous request without calling bsView(..., true)');
    resolveDeferred({ ok: false, status: 0 });
    await pendingCalc;

    await w2Ctx.v14Seeds.calculate();
    w2Ctx.lang = 'en';
    w2Ctx.v14Seeds.localize(root31, 'en');
    await new Promise(r => setTimeout(r, 0));
    const en31 = walkDomW2(root31);
    check(!/[а-яё]/i.test(en31)
      && w2Dom.document.getElementById('v1431Title')?.textContent === 'Timeless jewels'
      && w2Dom.document.getElementById('v1431Main')?.textContent === 'Version'
      && w2Dom.document.getElementById('v1431Second')?.textContent === 'Jewel seed'
      && w2Dom.document.getElementById('v1431More')?.textContent === 'Tree node'
      && w2Dom.document.getElementById('v1431Notice')?.textContent.includes('If affected')
      && w2ViewResets === 0,
      'V14-31 RU->EN renders "If affected", emits 0 Cyrillic, and never calls bsView(..., true)');

    // Sibling draft in V14-28 remained intact while visiting V14-30 and V14-31
    check(w2Ctx.v14Tattoos.isDirty() === true
      && w2Ctx.v14Tattoos.getState().draft['w:Metadata/Items/Currency/TattooHonouredSample'] === '0.25',
      'V14-28 unsaved draft stays intact after using V14-30 and V14-31');

    // Real BS14 registration order & routes (#uniques/variants pos 0, #idols/tattoos pos 0, #idols/seeds pos 1)
    const rW2Dom = createMiniDom();
    const rW2Uniq = rW2Dom.sectionByTab.get('uniques');
    const rW2Idols = rW2Dom.sectionByTab.get('idols');
    for (const [sec, n] of [[rW2Uniq, 'v1430'], [rW2Idols, 'v1428'], [rW2Idols, 'v1431']]) {
      const b = rW2Dom.document.createElement('button');
      b.id = n + 'Btn';
      b.hidden = true;
      const card = rW2Dom.document.createElement('div');
      card.id = n;
      card.className = 'v14-card';
      card.hidden = true;
      const h2 = rW2Dom.document.createElement('h2');
      h2.id = n + 'Title';
      h2.setAttribute('tabindex', '-1');
      card.append(h2);
      sec.append(b, card);
    }
    const rW2Ctx = vm.createContext({
      console, setTimeout, clearTimeout, structuredClone, URLSearchParams, AbortController,
      document: rW2Dom.document,
      $: id => rW2Dom.document.getElementById(id),
      lang: 'ru',
      CSS: { escape: s => String(s) },
      bsView: () => new AbortController().signal,
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      apiRequest: async () => ({ ok: true, status: 200, data: { ok: true, version: 1, config: { enabled: false, leagues: [], areaIds: [], minLevel: 68, weights: {} }, meta: { rows: [], leagues: [], areas: [] }, rows: [], total: 0, page: 1 } }),
    });
    rW2Ctx.window = rW2Ctx;
    vm.runInContext(v14Js, rW2Ctx, { filename: 'v14.js' });
    vm.runInContext(scripts.get('js/ui-components.js'), rW2Ctx, { filename: 'ui-components.js' });
    vm.runInContext(variantsJs, rW2Ctx, { filename: 'v14-variants.js' });
    vm.runInContext(tattoosJs, rW2Ctx, { filename: 'v14-tattoos.js' });
    vm.runInContext(seedsJs, rW2Ctx, { filename: 'v14-seeds.js' });
    const uniqKeysW2 = rW2Ctx.BS14.forTab('uniques').map(s => s.key);
    const idolsKeysW2 = rW2Ctx.BS14.forTab('idols').map(s => s.key);
    check(rW2Ctx.BS14.has('uniques', 'variants')
      && rW2Ctx.BS14.has('idols', 'tattoos')
      && rW2Ctx.BS14.has('idols', 'seeds')
      && uniqKeysW2.indexOf('variants') === 0
      && idolsKeysW2.indexOf('tattoos') === 0
      && idolsKeysW2.indexOf('seeds') === 1,
      'V14-28/30/31 register on real BS14 routes (#uniques/variants pos 0, #idols/tattoos pos 0, #idols/seeds pos 1)');

    // Guest portal (:7076) VM check for #core/variants & #core/seeds
    const gpDom = createMiniDom();
    const pContent = gpDom.document.createElement('div'); pContent.id = 'pContent';
    const pTabs = gpDom.document.createElement('div'); pTabs.id = 'pTabs';
    const pTitle = gpDom.document.createElement('h1'); pTitle.id = 'pTitle';
    const pWelcome = gpDom.document.createElement('div'); pWelcome.id = 'pWelcome';
    const pRo = gpDom.document.createElement('span'); pRo.id = 'pReadOnlyBadge';
    const pFind = gpDom.document.createElement('button'); pFind.id = 'pFind';
    const pLangBtn = gpDom.document.createElement('button'); pLangBtn.id = 'pLangBtn';
    const jumpTitle = gpDom.document.createElement('strong'); jumpTitle.id = 'jumpTitle';
    const jumpClose = gpDom.document.createElement('button'); jumpClose.id = 'jumpClose';
    gpDom.document.body.append(pTitle, pWelcome, pRo, pFind, pLangBtn, pTabs, pContent, jumpTitle, jumpClose);
    const gpFetches = [];
    const gpStore = new Map();
    const gpCtx = vm.createContext({
      console, setTimeout, clearTimeout, URLSearchParams, AbortController, AbortSignal,
      document: gpDom.document,
      window: null,
      location: { pathname: '/portal', search: '', hash: '' },
      localStorage: {
        getItem: k => gpStore.has(k) ? gpStore.get(k) : null,
        setItem: (k, v) => gpStore.set(k, String(v)),
        removeItem: k => gpStore.delete(k),
      },
      history: { pushState() {}, replaceState() {} },
      addEventListener() {},
      scrollTo() {},
      matchMedia: () => ({ matches: false }),
      HTMLElement: function HTMLElement() {},
      patchI18N: { ru: { title: 'Патчноут' }, en: { title: 'Patch Notes' } },
      TREE_I18N: { ru: { character: 'Персонаж', atlas: 'Атлас', breach: 'Разлом' }, en: { character: 'Character', atlas: 'Atlas', breach: 'Breach' } },
      CORE_I18N: { ru: { check: 'Проверка', content: 'Контент', mods: 'Моды' }, en: { check: 'Check', content: 'Content', mods: 'Mods' } },
      patchNotes: { mount: () => {} },
      corePanel: Object.assign(() => {}, { setView: () => {} }),
      filterStudio: () => {},
      labyrinthMap: () => {},
      mountTrees: () => {},
      fetch: async (url, opts) => {
        gpFetches.push({ url, signal: opts?.signal });
        if (url.startsWith('/api/portal/summary')) {
          return { ok: true, status: 200, json: async () => ({ ok: true, portal: { title: 'LocalExile', welcome: '' }, counts: { ladderEnabled: false, dropFeedEnabled: false, economyFlowsEnabled: true } }) };
        }
        if (url.startsWith('/api/portal/v14/variants')) {
          const isVest = url.includes('kind=vestigial');
          return {
            ok: true, status: 200,
            json: async () => isVest
              ? { ok: true, kind: 'vestigial', total: 426, totalRows: 476, page: 1, rows: [{ name: 'Kaom', changes: [{ to: '+1000 to maximum Life' }] }] }
              : { ok: true, kind: 'foulborn', total: 248, totalRows: 363, page: 1, rows: [{ name: 'Headhunter', changes: [{ from: '+40 to Strength', to: '+80 to Strength' }] }] },
          };
        }
        if (url.startsWith('/api/trees/graph')) {
          return {
            ok: true, status: 200,
            json: async () => ({ ok: true, nodes: [{ graphId: 26725, name: 'Beef', isNotable: true }] }),
          };
        }
        if (url.startsWith('/api/portal/v14/seeds')) {
          return {
            ok: true, status: 200,
            json: async () => ({
              ok: true, version: 7, jewelName: 'Festering Vengeance', seed: 100, node: 26725, nodeName: 'Beef',
              pathDependent: false, conditional: true, note: null,
              rows: [{ name: 'Abyssal Might', node: 26725, replaces: true, stats: [{ label: '+20 to Strength', value: 20 }], conditional: true }],
              total: 1, page: 1,
            }),
          };
        }
        if (url.startsWith('/api/portal/v14/economy')) {
          return { ok: false, status: 503, json: async () => ({ ok: false }) };
        }
        return { ok: true, status: 200, json: async () => ({ ok: true, rows: [], total: 0, page: 1 }) };
      },
    });
    gpCtx.window = gpCtx;
    vm.runInContext(polishJs, gpCtx, { filename: 'ui-polish.js' });
    const portalExported = portalJsSrc.replace(
      /  loadPortal\(\);\r?\n\}\)\(\);/,
      '  window.__portalW2 = { selectPortalTab, resolvePortalRoute, setLang: l => { lang = l; applyStaticLabels(); renderTabs(); renderContent(true); }, filterTabs };\n  loadPortal();\n})();'
    );
    loadGuestModules(gpCtx);
    vm.runInContext(portalExported, gpCtx, { filename: 'portal.js' });
    await new Promise(r => setTimeout(r, 0));

    check(gpCtx.__portalW2.resolvePortalRoute('home', '#rules') === 'patchnotes',
      'Rules alias resolves to the same changes pane');
    for (const key of ['home', 'mirage', 'uniques', 'more', 'dropfeed', 'deaths', 'patchnotes', 'core', 'challenges', 'cosmetics', 'filter', 'trees', 'labyrinth'])
      check(gpCtx.__portalW2.resolvePortalRoute('home', '#' + key) === key, 'Guest deep link ' + key);

    // Check #core/variants on portal (dual separate counters + side-by-side comparison)
    gpCtx.__portalW2.selectPortalTab('core', { subView: 'variants', force: true, renew: true });
    await new Promise(r => setTimeout(r, 5));
    check(gpFetches.some(f => f.url.startsWith('/api/portal/v14/variants'))
      && gpDom.document.getElementById('v1430Title')?.textContent === 'Варианты уникальных предметов'
      && gpDom.document.getElementById('v1430PortalCount')?.textContent.includes('248')
      && (gpDom.document.getElementById('v1430PortalCountFoulborn')?.textContent || '').includes('248')
      && (gpDom.document.getElementById('v1430PortalCountVestigial')?.textContent || '').includes('426'),
      'Portal #core/variants fetches /api/portal/v14/variants and shows dual non-summed counters (248/363 and 426/476)');

    // Check #trees/seeds on portal (searchable node picker + notice visible BEFORE calculation, RU & EN 0 Cyrillic)
    gpCtx.__portalW2.selectPortalTab('trees', { subView: 'seeds', force: true, renew: true });
    await new Promise(r => setTimeout(r, 5));
    check(gpDom.document.getElementById('v1431Title')?.textContent === 'Вневременные самоцветы'
      && gpDom.document.getElementById('v1431PortalNodeSearch') !== null
      && gpDom.document.getElementById('v1431PortalNotice')?.textContent.includes('Если узел затронут'),
      'Portal #trees/seeds shows passive node picker and "Если узел затронут" notice BEFORE calculation');

    gpCtx.__portalW2.setLang('en');
    await new Promise(r => setTimeout(r, 5));
    const gpEnSeeds = walkDomW2(gpDom.document.getElementById('v1431'));
    check(!/[а-яё]/i.test(gpEnSeeds)
      && gpDom.document.getElementById('v1431Title')?.textContent === 'Timeless jewels'
      && gpDom.document.getElementById('v1431PortalNotice')?.textContent.includes('If affected'),
      'Portal #trees/seeds EN shows "If affected" with 0 Cyrillic');

    // Check #dropfeed/economy on portal error (503) strictly hides table & 1/1 pager and shows Retry button
    gpCtx.__portalW2.selectPortalTab('dropfeed', { subView: 'economy', force: true, renew: true });
    await new Promise(r => setTimeout(r, 5));
    check(gpDom.document.getElementById('v1441PortalRegion')?.hidden === true
      && gpDom.document.getElementById('v1441PortalPager')?.hidden === true
      && gpDom.document.getElementById('v1441PortalRetry') !== null,
      'Portal #dropfeed/economy hides table header & 1/1 pager on unavailable/error and shows Retry');

    // Portal Ctrl+K finds both Variants & Jewels without jumping to admin
    gpDom.jumpQuery.value = 'jewels';
    gpCtx.__portalW2.filterTabs();
    check(gpDom.jumpList.children.some(b => b.textContent.toLowerCase().includes('jewels')),
      'Portal Ctrl+K finds #trees/seeds in EN');
    gpDom.jumpQuery.value = 'variants';
    gpCtx.__portalW2.filterTabs();
    check(gpDom.jumpList.children.some(b => b.textContent.toLowerCase().includes('variants')),
      'Portal Ctrl+K finds #core/variants in EN');
  }

  // Wave 2 Batch 2-2: V14-32 (Currency permissions) + V14-33 (Map orbs) + V14-35 (Vendor recipes) + V14-49 (Recombinator A/B)
  {
    const currencyJs = scripts.get('js/v14-currency.js') || '';
    const mapOrbsJs = scripts.get('js/v14-maporbs.js') || '';
    const recipesJs = scripts.get('js/v14-recipes.js') || '';
    const craftJs = scripts.get('js/tab-crafting.js') || '';
    const portalHtmlB2 = read('portal.html');
    const craftingSecB2 = html.split('data-page="crafting"')[1]?.split('</section>')[0] || '';
    const gambaSecB2 = pageHtml('economy');
    const craftSimBlock = craftingSecB2.split('id="craftSubSim"')[1]?.split('id="v1420Btn"')[0] || '';
    const rcSlice = craftJs.slice(craftJs.indexOf('V14-49: RECOMBINATOR'));

    check(currencyJs.length > 0 && mapOrbsJs.length > 0 && recipesJs.length > 0
      && craftingSecB2.includes('id="v1432Btn"') && craftingSecB2.includes('id="v1432"')
      && craftingSecB2.includes('id="v1433Btn"') && craftingSecB2.includes('id="v1433"')
      && gambaSecB2.includes('id="v1435Btn"') && gambaSecB2.includes('id="v1435"')
      && craftSimBlock.includes('id="v1449Details"') && craftSimBlock.includes('id="v1449Title"')
      && !craftingSecB2.includes('id="v1449Btn"')
      && html.indexOf('/js/v14-sockets.js') < html.indexOf('/js/v14-currency.js')
      && html.indexOf('/js/v14-currency.js') < html.indexOf('/js/v14-maporbs.js')
      && !portalHtmlB2.includes('v14-currency.js')
      && !portalHtmlB2.includes('v14-maporbs.js')
      && !portalHtmlB2.includes('v14-recipes.js')
      && (html.match(/id="bsUnsavedBar"/g) || []).length === 1,
      'V14-32/33/35/49 static hosts live in #panelCrafting/#craftSubSim/#panelGamba, no v1449Btn, excluded from portal.html, single #bsUnsavedBar');

    for (const [name, src] of [
      ['v14-currency.js', currencyJs],
      ['v14-maporbs.js', mapOrbsJs],
      ['v14-recipes.js', recipesJs],
      ['tab-crafting.js#v1449', rcSlice],
    ]) {
      check(!src.includes('innerHTML') && !src.includes('insertAdjacentHTML')
        && !/#[0-9a-fA-F]{3,8}\b/.test(src)
        && !/\bfetch\s*\(/.test(src)
        && !/\bbsView\s*\([^)]*,\s*true\s*\)/.test(src),
        `${name} uses pure DOM without innerHTML, hex colors, raw fetch(), or bsView(..., true)`);
    }
    check(!rcSlice.includes('studioNav.register') && !rcSlice.includes('BS14.register'),
      'V14-49 has no BS14 button and no save bar registration');
    check(craftSimBlock.includes('id="cSimModeStdBtn"') && craftSimBlock.includes('id="cSimModeRecombBtn"')
      && craftSimBlock.includes('id="cSimStdPane"') && craftSimBlock.includes('id="v1449Body"')
      && !craftSimBlock.includes('<details id="v1449Details"')
      && rcSlice.includes('if (bodyEl) bodyEl.hidden = rcUnavailable'),
      'V14-49 renders visible two-mode simulator switcher and cleanly hides comparison body on 503');
    check(craftJs.includes('#v1449Details') && craftJs.includes('data-v14-panel'),
      'tab-crafting.js ignores bubbling events from #v1432/#v1433/#v1449 so craftingDraft never dirties');

    // Ctrl+K search destinations (RU & EN)
    for (const [q, expectedTab, expectedSel, expectedSub] of [
      ['конфликт', 'crafting', '#v1432Title', 'v1432Btn'],
      ['eternal', 'crafting', '#v1432Title', 'v1432Btn'],
      ['слепок', 'crafting', '#v1432Title', 'v1432Btn'],
      ['горизонты', 'crafting', '#v1433Title', 'v1433Btn'],
      ['harbinger', 'crafting', '#v1433Title', 'v1433Btn'],
      ['соло', 'gamba', '#v1435Title', 'v1435Btn'],
      ['vendor recipe', 'gamba', '#v1435Title', 'v1435Btn'],
      ['рекомбинатор', 'crafting', '#v1449Title', 'routeCrafting3Recombinator'],
      ['recombinator', 'crafting', '#v1449Title', 'routeCrafting3Recombinator'],
    ]) {
      searchContext.lang = /[а-яё]/i.test(q) ? 'ru' : 'en';
      const hits = jump.results(jump.build(), q);
      check(hits.some(h => h.item.selector === expectedSel && h.item.tab === expectedTab && h.item.sub === expectedSub),
        `V14-32/33/35/49 Ctrl+K "${q}" reaches ${expectedSel} via ${expectedTab}//${expectedSub}`);
    }

    // Shared VM harness for V14-32, V14-33, V14-35 + real BS14 order check
    const b2Dom = createMiniDom();
    const b2Craft = b2Dom.sectionByTab.get('crafting');
    const b2Gamba = b2Dom.sectionByTab.get('gamba');
    for (const [sec, id] of [[b2Craft, 'v1420'], [b2Craft, 'v1432'], [b2Craft, 'v1433'], [b2Gamba, 'v1435']]) {
      const b = b2Dom.document.createElement('button');
      b.id = id + 'Btn';
      b.hidden = true;
      const card = b2Dom.document.createElement('div');
      card.id = id;
      card.className = 'v14-card';
      card.hidden = true;
      const h2 = b2Dom.document.createElement('h2');
      h2.id = id + 'Title';
      h2.setAttribute('tabindex', '-1');
      card.append(h2);
      sec.append(b, card);
    }

    const walkB2 = node => {
      if (!node) return '';
      let out = node.textContent || '';
      if (node.children) for (const c of node.children) out += ' ' + walkB2(c);
      return out;
    };

    const socketsJs = scripts.get('js/v14-sockets.js') || '';
    const v14JsSrc = scripts.get('js/v14.js') || '';
    let b2ViewResets = 0;
    const b2NavBaselines = new Map();
    const b2NavHandlers = new Map();
    const b2Ctx = vm.createContext({
      console, setTimeout, clearTimeout, structuredClone, URLSearchParams, AbortController,
      document: b2Dom.document,
      $: id => b2Dom.document.getElementById(id),
      lang: 'ru',
      CSS: { escape: s => String(s) },
      bsView: (_k, reset) => { if (reset) b2ViewResets++; return new AbortController().signal; },
      bsToast: () => {},
      bsConfirm: async () => true,
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      studioNav: {
        baseline: (k, fn) => b2NavBaselines.set(k, fn()),
        patchBaseline: (k, patch) => b2NavBaselines.set(k, Object.assign({}, b2NavBaselines.get(k) || {}, patch)),
        register: (k, h) => b2NavHandlers.set(k, h),
        refresh: () => {},
        syncUnsavedBar: () => {},
      },
      apiRequest: async (url, opts) => {
        if (url.startsWith('/api/v14/currency')) {
          const en = url.includes('lang=en');
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: 1,
              config: { enabled: false, deny: [], protectSixLink: false },
              meta: {
                rows: ['eldritch','conflict','dominance','fracture','mist','tainted','volatile','vaalFlask','vaalMap'].map(g => ({
                  group: g,
                  category: g === 'tainted' ? 'second' : ['volatile','vaalFlask','vaalMap'].includes(g) ? 'more' : 'main',
                  label: en ? g.toUpperCase() : 'Группа ' + g,
                  description: '',
                  available: true,
                  blocked: false,
                  itemCount: 1,
                  availableCount: 1,
                  members: [{ name: 'Test Orb', available: true }],
                })),
                sixLinkSupported: true,
                imprintAvailable: false,
              }
            }
          };
        }
        if (url.startsWith('/api/v14/maporbs')) {
          const en = url.includes('lang=en');
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: 1,
              config: { enabled: false, upgrade: false, horizonLegacy: false, maxTier: 16 },
              meta: {
                available: true, upgradeOrbAvailable: true, horizonOrbAvailable: true,
                note: en ? 'Horizon on generic keys is blocked.' : 'Смена на общих ключах отключена.',
                tiers: Array.from({ length: 16 }, (_, i) => ({ tier: i + 1, generic: 1, legacy: i === 0 ? 1 : 2, horizonAlternatives: i === 0 ? 0 : 1 })),
              }
            }
          };
        }
        if (url === '/api/v14/recipes/preview' && opts?.method === 'POST') {
          return {
            ok: true, status: 200,
            data: {
              ok: true,
              used: [{ base: 'Metadata/Items/Currency/CurrencyIdentification', name: 'Scroll of Wisdom', count: 5 }],
              rewards: [{ id: 'r1', base: 'Metadata/Items/Currency/CurrencyUpgradeToMagic', name: 'Orb of Transmutation', count: 1 }],
              left: [{ base: 'Metadata/Items/Currency/CurrencyIdentification', name: 'Scroll of Wisdom', count: 1 }],
            }
          };
        }
        if (url.startsWith('/api/v14/recipes')) {
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: 1,
              config: { enabled: false, leagues: [], rules: [] },
              meta: {
                bases: [
                  { id: 'Metadata/Items/Currency/CurrencyIdentification', name: 'Scroll of Wisdom', maxStack: 40 },
                  { id: 'Metadata/Items/Currency/CurrencyUpgradeToMagic', name: 'Orb of Transmutation', maxStack: 40 },
                ],
                leagues: ['Standard'],
                maxRules: 32, maxInputs: 4, maxInputCount: 100,
              }
            }
          };
        }
        return { ok: true, status: 200, data: { ok: true, version: 1, config: {}, meta: {} } };
      },
    });
    b2Ctx.window = b2Ctx;
    vm.runInContext(v14JsSrc, b2Ctx, { filename: 'v14.js' });
    vm.runInContext(scripts.get('js/ui-components.js'), b2Ctx, { filename: 'ui-components.js' });
    vm.runInContext(socketsJs, b2Ctx, { filename: 'v14-sockets.js' });
    vm.runInContext(currencyJs, b2Ctx, { filename: 'v14-currency.js' });
    vm.runInContext(mapOrbsJs, b2Ctx, { filename: 'v14-maporbs.js' });
    vm.runInContext(recipesJs, b2Ctx, { filename: 'v14-recipes.js' });

    const craftOrder = b2Ctx.BS14.forTab('crafting').map(s => s.key);
    const gambaOrder = b2Ctx.BS14.forTab('gamba').map(s => s.key);
    check(craftOrder.indexOf('sockets') === 0
      && craftOrder.indexOf('currency') === 1
      && craftOrder.indexOf('maporbs') === 2
      && gambaOrder.indexOf('recipes') === 0,
      `V14-32/33/35 BS14 menu positions match spec (#crafting: sockets=0, currency=1, maporbs=2; #gamba: recipes=0)`);

    // Enter V14-32, verify 9 groups, Eternal Orb hidden by default & revealed on search, closed Corruption details, draft survives EN switch
    b2Ctx.BS14.select('crafting', 'currency', { history: false });
    await new Promise(r => setTimeout(r, 10));
    const sixCb = b2Dom.document.getElementById('v1432Six');
    sixCb.checked = true;
    sixCb.onchange();
    const imprintHiddenByDefault = b2Dom.document.getElementById('v1432ImprintRow')?.hidden === true;
    const search32 = b2Dom.document.getElementById('v1432Search');
    search32.value = 'слепок';
    search32.oninput();
    const imprintShownOnSearch = b2Dom.document.getElementById('v1432ImprintRow')?.hidden === false
      && b2Dom.document.getElementById('v1432Imprint')?.textContent === 'Слепок недоступен';
    search32.value = '';
    search32.oninput();
    check(b2Dom.document.getElementById('v1432Title')?.textContent === 'Правила применения валют'
      && imprintHiddenByDefault
      && imprintShownOnSearch
      && b2Dom.document.getElementById('v1432ImprintRow')?.hidden === true
      && !b2Dom.document.getElementById('v1432MoreDet')?.open
      && b2Dom.document.getElementById('v1432').querySelectorAll?.('[data-v1432-group]')?.length !== 0
      && b2Ctx.v14Currency.isDirty() === true,
      'V14-32 VM mounts RU labels, hides Eternal Orb until searched, keeps Corruption closed, and dirties draft');

    // Enter V14-33, check unified availability summary, single 0-alternatives note, and draft
    b2Ctx.BS14.select('crafting', 'maporbs', { history: false });
    await new Promise(r => setTimeout(r, 10));
    const mtIn = b2Dom.document.getElementById('v1433MaxTier');
    mtIn.value = '12';
    mtIn.oninput();
    check(b2Dom.document.getElementById('v1433Title')?.textContent === 'Сферы карт'
      && walkB2(b2Dom.document.getElementById('v1433ZeroNote')).includes('0')
      && b2Dom.document.getElementById('v1433SampleTier') !== null
      && b2Ctx.v14MapOrbs.isDirty() === true
      && b2Ctx.v14Currency.isDirty() === true,
      'V14-33 VM mounts RU labels, explains 0 alternatives once, and preserves sibling V14-32 draft');

    // Enter V14-35, add a rule, run built-in non-saving preview in 3-column flow
    b2Ctx.BS14.select('gamba', 'recipes', { history: false });
    await new Promise(r => setTimeout(r, 10));
    const b2ResetsBeforeLocal = b2ViewResets;
    b2Dom.document.getElementById('v1435AddRuleBtn').onclick();
    b2Dom.document.getElementById('v1435ApplyRuleBtn').onclick();
    await b2Dom.document.getElementById('v1435RunPreviewBtn').onclick();
    await new Promise(r => setTimeout(r, 10));
    check(b2Dom.document.getElementById('v1435Title')?.textContent === 'Рецепты торговцев'
      && b2Ctx.v14Recipes.isDirty() === true
      && walkB2(b2Dom.document.getElementById('v1435PreviewOut')).includes('Scroll of Wisdom')
      && b2Dom.document.getElementById('v1435More')?.textContent.includes('Остаток'),
      'V14-35 VM mounts RU labels, adds rule, and runs built-in 3-column non-saving preview');

    // Switch RU -> EN across all 3 panels: 0 Cyrillic, drafts intact, 0 bsView(..., true) resets
    b2Ctx.lang = 'en';
    b2Ctx.BS14.localize();
    await new Promise(r => setTimeout(r, 10));
    const en32 = walkB2(b2Dom.document.getElementById('v1432'));
    const en33 = walkB2(b2Dom.document.getElementById('v1433'));
    const en35 = walkB2(b2Dom.document.getElementById('v1435'));
    check(!/[а-яё]/i.test(en32) && !/[а-яё]/i.test(en33) && !/[а-яё]/i.test(en35)
      && b2Dom.document.getElementById('v1432Imprint')?.textContent === 'Imprint unavailable'
      && b2Ctx.v14Currency.isDirty() === true
      && b2Ctx.v14MapOrbs.isDirty() === true
      && b2Ctx.v14Recipes.isDirty() === true
      && b2ViewResets === b2ResetsBeforeLocal,
      'V14-32/33/35 RU->EN emits 0 Cyrillic, preserves all 3 unsaved drafts, and never calls bsView(..., true)');
  }

  // Wave 3 Batch 3-1: V14-37 (Favoured areas), V14-38 (Map device rules), V14-40 (Shrine combinations)
  {
    const favJs = scripts.get('js/v14-favoured.js') || '';
    const kirJs = scripts.get('js/v14-kirac.js') || '';
    const shrJs = scripts.get('js/v14-shrines.js') || '';
    const guestHtmlSrc = read('portal.html');

    for (const [label, src, file] of [['V14-37', favJs, 'v14-favoured.js'], ['V14-38', kirJs, 'v14-kirac.js'], ['V14-40', shrJs, 'v14-shrines.js']]) {
      check(Boolean(src)
        && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(src)
        && !/\bfetch\s*\(/.test(src)
        && !guestHtmlSrc.includes(file)
        && !portal.includes(file.replace('.js', '')),
        `${label} uses pure DOM + apiRequest and has 0 guest portal exposure`);
      check(!/#[0-9a-fA-F]{3,8}\b/.test(src), `${label} JS contains 0 hardcoded #hex colors`);
    }

    // Static HTML & League Hub Registry verification
    const lootSection = pageHtml('loot');
    check(lootSection.includes('id="v1437Btn"') && lootSection.includes('id="v1437"') && lootSection.includes('id="v1437Title"'),
      'V14-37 static anchor exists inside #groupLoot');

    const regCtx = vm.createContext({ window: {}, console, lang: 'ru', bsSync: { has: () => false, countActive: () => 0, isDirty: () => false, get: () => null }, leaguesData: null });
    vm.runInContext(scripts.get('js/leagues-hub-mirrors.js'), regCtx, { filename: 'leagues-hub-mirrors.js' });
    const regObj = vm.runInContext('LEAGUE_HUB_REGISTRY', regCtx);
    const gmTabs = regObj.global_maps?.innerTabs || [];
    const shTabs = regObj.shrine?.innerTabs || [];
    check(gmTabs.some(t => t.id === 'kirac' && t.kind === 'v14_kirac' && t.domain === 'v14.kirac'),
      'V14-38 registers kirac innerTab in LEAGUE_HUB_REGISTRY.global_maps with domain v14.kirac');
    check(shTabs.some(t => t.id === 'evolution' && t.kind === 'v14_shrine_evolution')
      && shTabs.some(t => t.id === 'combinations' && t.kind === 'v14_shrines' && t.domain === 'v14.shrines'),
      'V14-40 registers combinations innerTab in LEAGUE_HUB_REGISTRY.shrine alongside evolution (V14-13)');
    const vCount = Object.keys(regObj).length;
    check(vCount === 36, `LEAGUE_HUB_REGISTRY preserves exactly 36 cards (got ${vCount})`);

    // Ctrl+K search checks
    for (const localeCode of ['ru', 'en']) {
      ctx.lang = localeCode;
      const items = qs.build();
      const pairs = localeCode === 'ru'
        ? [['избранные', '#v1437Title'], ['кирак', '#v1438Title'], ['святилище', '#v1440Title']]
        : [['favoured', '#v1437Title'], ['kirac', '#v1438Title'], ['shrine combinations', '#v1440Title']];
      for (const [q, expectedSel] of pairs) {
        const top = qs.results(items, q)[0]?.item;
        check(top && top.selector === expectedSel,
          `Wave 3-1 Ctrl+K (${localeCode}) "${q}" resolves to ${expectedSel} (got ${top?.selector})`);
      }
    }
    ctx.lang = 'ru';

    // VM test for V14-37 (BS14 #loot/favoured, pos 0, 12-area limit, RU->EN 0 Cyrillic)
    const w3Dom = createMiniDom();
    const mkW3 = (tag, id) => {
      const el = w3Dom.document.createElement(tag);
      el.id = id;
      w3Dom.document.body.append(el);
      return el;
    };
    const lootSec = mkW3('section', 'groupLoot');
    lootSec.setAttribute('data-page', 'loot');
    const favBtn = mkW3('button', 'v1437Btn');
    const favPanel = mkW3('div', 'v1437');
    const favTitle = mkW3('h2', 'v1437Title');
    favPanel.append(favTitle);
    lootSec.append(favBtn, favPanel);
    const origQs = w3Dom.document.querySelector;
    w3Dom.document.querySelector = sel => sel.includes('data-page="loot"') ? lootSec : origQs(sel);

    let w3Resets = 0;
    const w3Ctx = vm.createContext({
      document: w3Dom.document,
      $: id => w3Dom.document.getElementById(id),
      lang: 'ru',
      AbortController,
      URLSearchParams,
      structuredClone,
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      bsView: (_k, reset) => { if (reset) w3Resets++; return new AbortController().signal; },
      bsToast: () => {},
      toast: () => {},
      studioNav: {
        register() {}, baseline() {}, patchBaseline() {}, refresh() {}, syncUnsavedBar() {},
      },
      apiRequest: async url => {
        if (url.startsWith('/api/v14/favoured')) {
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: 1,
              config: { enabled: false, areas: [] },
              meta: {
                mode: 'source',
                areas: Array.from({ length: 14 }, (_, i) => ({ id: `MapWorldsA${i + 1}`, name: `Area ${i + 1}` })),
              }
            }
          };
        }
        if (url.startsWith('/api/v14/kirac')) {
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: 1,
              config: { enabled: false, effect: 'none', amount: 0, minTier: 1, maxTier: 16, blockNoRegen: false, blockNoEsRecharge: false, onslaughtPct: 20 },
              meta: {
                effects: [{ id: 'shrines', unit: 'count', max: 3 }, { id: 'boxes', unit: 'count', max: 3 }, { id: 'pack', unit: 'pct', max: 20 }],
                free: true, guardAvailable: true, onslaughtBase: 20, onslaughtAvailable: true,
                leaguesExtras: { active: false, shrines: 0, boxes: 0, pack: 0 }
              }
            }
          };
        }
        if (url.startsWith('/api/v14/shrines')) {
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: 1,
              config: { enabled: false, pairs: [] },
              meta: {
                available: true, conflictV13: false,
                effects: [
                  { id: 'Acceleration', title: 'Acceleration', seconds: 30 },
                  { id: 'Lightning', title: 'Lightning', seconds: 25 },
                  { id: 'Cold', title: 'Freezing', seconds: 20 },
                ]
              }
            }
          };
        }
        return { ok: true, status: 200, data: { ok: true, version: 1, config: {}, meta: {} } };
      }
    });
    w3Ctx.window = w3Ctx;
    vm.runInContext(scripts.get('js/sync-bridge.js'), w3Ctx, { filename: 'sync-bridge.js' });
    vm.runInContext(scripts.get('js/v14.js'), w3Ctx, { filename: 'v14.js' });
    vm.runInContext(scripts.get('js/ui-components.js'), w3Ctx, { filename: 'ui-components.js' });
    vm.runInContext(favJs, w3Ctx, { filename: 'v14-favoured.js' });
    vm.runInContext(kirJs, w3Ctx, { filename: 'v14-kirac.js' });
    vm.runInContext(shrJs, w3Ctx, { filename: 'v14-shrines.js' });

    const lootOrder = w3Ctx.BS14.forTab('loot').map(s => s.key);
    check(lootOrder[0] === 'favoured', `V14-37 BS14 menu position is 0 in #loot (got ${JSON.stringify(lootOrder)})`);
    check(w3Ctx.bsSync.has('v14.kirac') && w3Ctx.bsSync.has('v14.shrines'),
      'V14-38 and V14-40 register v14.kirac and v14.shrines in window.bsSync');

    w3Ctx.BS14.select('loot', 'favoured', { history: false });
    await new Promise(r => setTimeout(r, 15));
    for (let i = 1; i <= 12; i++) check(w3Ctx.v14Favoured.addAreaForTest(`MapWorldsA${i}`, 120), `V14-37 adds area ${i}`);
    check(w3Ctx.v14Favoured.addAreaForTest('MapWorldsA13', 120) === false, 'V14-37 blocks 13th area');

    const kirHost = w3Dom.document.createElement('div');
    const shrHost = w3Dom.document.createElement('div');
    w3Dom.document.body.append(kirHost, shrHost);
    w3Ctx.v14Kirac.renderTab(kirHost, () => true);
    w3Ctx.v14Shrines.renderTab(shrHost, () => true);
    await new Promise(r => setTimeout(r, 15));
    w3Ctx.v14Kirac.setEnabled(true);
    w3Ctx.v14Kirac.setEffect('boxes', 2);
    w3Ctx.v14Shrines.setEnabled(true);
    w3Ctx.v14Shrines.addPair('Acceleration', 'Lightning', 20);
    check(w3Ctx.v14Shrines.addPair('Acceleration', 'Cold', 10) === false, 'V14-40 blocks duplicate main effect');

    const walkW3 = n => {
      if (!n) return '';
      let s = String(n.textContent || '');
      for (const ch of n.children || []) s += ' ' + walkW3(ch);
      return s;
    };
    const resetsBeforeLang = w3Resets;
    w3Ctx.lang = 'en';
    w3Ctx.BS14.localize();
    w3Ctx.v14Kirac.renderTab(kirHost, () => true);
    w3Ctx.v14Shrines.renderTab(shrHost, () => true);
    await new Promise(r => setTimeout(r, 20));
    const en37 = walkW3(w3Dom.document.getElementById('v1437'));
    const en38 = walkW3(kirHost);
    const en40 = walkW3(shrHost);
    const shrPairsAfterLang = w3Ctx.v14Shrines.getState().draft.pairs;
    check(!/[а-яё]/i.test(en37) && !/[а-яё]/i.test(en38) && !/[а-яё]/i.test(en40)
      && shrPairsAfterLang.length === 1 && shrPairsAfterLang[0].source === 'Acceleration'
      && w3Ctx.v14Favoured.isDirty() === true
      && w3Ctx.bsSync.isDirty('v14.kirac') === true
      && w3Ctx.bsSync.isDirty('v14.shrines') === true
      && w3Resets === resetsBeforeLang,
      'V14-37/38/40 RU->EN emits 0 Cyrillic (incl. shrine selects), preserves all 3 unsaved drafts, and never calls bsView(..., true)');

    // X-BS-Skip-Revision batching via bsSync.saveMany on v14.kirac + v14.shrines
    const w3Posts = [];
    w3Ctx.apiRequest = async (url, opts) => {
      if (opts?.method === 'POST') w3Posts.push({ url, headers: opts.headers || {} });
      return { ok: true, status: 200, data: { ok: true, version: 2, config: JSON.parse(opts.body).config } };
    };
    const bRes = await w3Ctx.bsSync.saveMany(['v14.kirac', 'v14.shrines'], { silentToast: true });
    check(bRes.ok && w3Posts.length === 2
      && w3Posts[0].headers['X-BS-Skip-Revision'] === '1'
      && !w3Posts[1].headers['X-BS-Skip-Revision'],
      'V14-38/40 bsSync.saveMany sends X-BS-Skip-Revision: 1 on intermediate POST and commits on final POST');
  }

  // Wave 3 Batch 3-2: V14-39 (Mercenaries of Trarthus), V14-41 (Economy flows), V14-42 (Divination cards)
  {
    const mercJs = scripts.get('js/v14-mercenaries.js') || '';
    const flowJs = scripts.get('js/v14-flows.js') || '';
    const cardJs = scripts.get('js/v14-cards.js') || '';
    const guestHtmlSrc = read('portal.html');

    for (const [label, src, file] of [['V14-39', mercJs, 'v14-mercenaries.js'], ['V14-41', flowJs, 'v14-flows.js'], ['V14-42', cardJs, 'v14-cards.js']]) {
      check(Boolean(src)
        && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(src)
        && !/\bfetch\s*\(/.test(src)
        && !guestHtmlSrc.includes(file)
        && !portal.includes(file.replace('.js', '')),
        `${label} uses pure DOM + apiRequest and has 0 guest portal exposure`);
      check(!/#[0-9a-fA-F]{3,8}\b/.test(src), `${label} JS contains 0 hardcoded #hex colors`);
    }

    // Static HTML anchors and menu placement checks
    const gambaSection = pageHtml('economy');
    const lootSection = pageHtml('loot');
    check(gambaSection.includes('id="v1441Btn"') && gambaSection.includes('id="v1441"') && gambaSection.includes('id="v1441Title"'),
      'V14-41 static anchor exists inside #panelGamba');
    check(lootSection.includes('id="v1442Btn"') && lootSection.includes('id="v1442"') && lootSection.includes('id="v1442Title"'),
      'V14-42 static anchor exists inside #groupLoot');
    check(portal.includes("key: 'economy'") && portal.includes("economyFlowsEnabled"),
      'V14-41 portal #dropfeed/economy subview is gated by economyFlowsEnabled');

    // League Hub Registry verification for V14-39
    const regCtx2 = vm.createContext({ window: {}, console, lang: 'ru', bsSync: { has: () => false, countActive: () => 0, isDirty: () => false, get: () => null }, leaguesData: null });
    vm.runInContext(scripts.get('js/leagues-hub-mirrors.js'), regCtx2, { filename: 'leagues-hub-mirrors.js' });
    const regObj2 = vm.runInContext('LEAGUE_HUB_REGISTRY', regCtx2);
    const mercTabs = regObj2.mercenary?.innerTabs || [];
    check(mercTabs.some(t => t.id === 'trarthus' && t.kind === 'v14_mercenaries' && t.domain === 'v14.mercenaries'),
      'V14-39 registers trarthus innerTab in LEAGUE_HUB_REGISTRY.mercenary with domain v14.mercenaries');

    // Ctrl+K search checks (RU/EN)
    for (const localeCode of ['ru', 'en']) {
      ctx.lang = localeCode;
      const items = qs.build();
      const pairs = localeCode === 'ru'
        ? [['наёмник', '#v1439Title'], ['экономика', '#v1441Title'], ['гадание', '#v1442Title']]
        : [['mercenaries of trarthus', '#v1439Title'], ['economy flows', '#v1441Title'], ['divination cards', '#v1442Title']];
      for (const [q, expectedSel] of pairs) {
        const top = qs.results(items, q)[0]?.item;
        check(top && top.selector === expectedSel,
          `Wave 3-2 Ctrl+K (${localeCode}) "${q}" resolves to ${expectedSel} (got ${top?.selector})`);
      }
    }
    ctx.lang = 'ru';

    // VM tests for V14-39 (bsSync), V14-41 (BS14 #gamba/flows pos 1), V14-42 (BS14 #loot/cards pos 1)
    const b2Dom = createMiniDom();
    const mkB2 = (tag, id) => {
      const el = b2Dom.document.createElement(tag);
      el.id = id;
      b2Dom.document.body.append(el);
      return el;
    };
    const gambaSec = mkB2('section', 'panelGamba');
    gambaSec.setAttribute('data-page', 'gamba');
    const recBtn = mkB2('button', 'v1435Btn');
    const recPanel = mkB2('div', 'v1435');
    recPanel.append(mkB2('h2', 'v1435Title'));
    const flowBtn = mkB2('button', 'v1441Btn');
    const flowPanel = mkB2('div', 'v1441');
    flowPanel.append(mkB2('h2', 'v1441Title'));
    gambaSec.append(recBtn, recPanel, flowBtn, flowPanel);

    const lootSec2 = mkB2('section', 'groupLoot');
    lootSec2.setAttribute('data-page', 'loot');
    const favBtn2 = mkB2('button', 'v1437Btn');
    const favPanel2 = mkB2('div', 'v1437');
    favPanel2.append(mkB2('h2', 'v1437Title'));
    const cardBtn = mkB2('button', 'v1442Btn');
    const cardPanel = mkB2('div', 'v1442');
    cardPanel.append(mkB2('h2', 'v1442Title'));
    lootSec2.append(favBtn2, favPanel2, cardBtn, cardPanel);

    const origQs2 = b2Dom.document.querySelector;
    b2Dom.document.querySelector = sel => {
      if (sel.includes('data-page="gamba"')) return gambaSec;
      if (sel.includes('data-page="loot"')) return lootSec2;
      return origQs2(sel);
    };

    let b2w3Resets = 0;
    const b2w3Ctx = vm.createContext({
      document: b2Dom.document,
      $: id => b2Dom.document.getElementById(id),
      lang: 'ru',
      AbortController,
      URLSearchParams,
      structuredClone,
      latestRequest: () => ({ begin: () => () => true, cancel() {} }),
      bsView: (_k, reset) => { if (reset) b2w3Resets++; return new AbortController().signal; },
      bsToast: () => {},
      toast: () => {},
      studioNav: {
        register() {}, baseline() {}, patchBaseline() {}, refresh() {}, syncUnsavedBar() {},
      },
      apiRequest: async url => {
        if (url.startsWith('/api/v14/mercenaries')) {
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: 1,
              config: { enabled: false, chance: null, permanent: false, uniqueRows: [], values: {} },
              meta: { slots: [{ row: 10, label: 'Belt' }], encounters: 2, wins: 1, losses: 1, companionScope: 'global' }
            }
          };
        }
        if (url.startsWith('/api/v14/flows')) {
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: 1,
              config: { enabled: false, publish: false, hours: 24 },
              meta: {
                fromUtc: '2026-12-27T19:00:00Z', toUtc: '2026-12-28T19:00:00Z',
                coverage: { groundPicked: false, vendorSale: false, currencyCrafted: false, goldSample: false, goldIntervalSeconds: 60 },
                hasGoldGaps: false, rows: []
              }
            }
          };
        }
        if (url.startsWith('/api/v14/cards/catalog')) {
          return {
            ok: true, status: 200,
            data: {
              ok: true, page: 1, total: 1,
              rows: [{ id: 'Metadata/Items/DivinationCards/DivinationCardTheScholar', name: 'The Scholar', stack: 3, kind: 'currency', reward: 'Scroll of Wisdom', count: 40, areas: [{ id: 'MapWorldsBeach', minTier: 1 }] }]
            }
          };
        }
        if (url.startsWith('/api/v14/cards')) {
          return {
            ok: true, status: 200,
            data: {
              ok: true, version: 1,
              config: { enabled: false, rules: [] },
              meta: { cards: 456, areas: 100, chanceUnit: 'bps', maxChanceBps: 100, bases: [{ id: 'Metadata/Items/Currency/CurrencyIdentification', name: 'Scroll of Wisdom', maxStack: 40 }] }
            }
          };
        }
        return { ok: true, status: 200, data: { ok: true, version: 1, config: {}, meta: {} } };
      }
    });
    b2w3Ctx.window = b2w3Ctx;
    vm.runInContext(scripts.get('js/sync-bridge.js'), b2w3Ctx, { filename: 'sync-bridge.js' });
    vm.runInContext(scripts.get('js/v14.js'), b2w3Ctx, { filename: 'v14.js' });
    vm.runInContext(scripts.get('js/ui-components.js'), b2w3Ctx, { filename: 'ui-components.js' });
    vm.runInContext(scripts.get('js/v14-recipes.js'), b2w3Ctx, { filename: 'v14-recipes.js' });
    vm.runInContext(flowJs, b2w3Ctx, { filename: 'v14-flows.js' });
    vm.runInContext(scripts.get('js/v14-favoured.js'), b2w3Ctx, { filename: 'v14-favoured.js' });
    vm.runInContext(cardJs, b2w3Ctx, { filename: 'v14-cards.js' });
    vm.runInContext(mercJs, b2w3Ctx, { filename: 'v14-mercenaries.js' });

    const gambaOrder = b2w3Ctx.BS14.forTab('gamba').map(s => s.key);
    const lootOrder2 = b2w3Ctx.BS14.forTab('loot').map(s => s.key);
    check(gambaOrder[1] === 'flows', `V14-41 BS14 menu position is 1 in #gamba (got ${JSON.stringify(gambaOrder)})`);
    check(lootOrder2[1] === 'cards', `V14-42 BS14 menu position is 1 in #loot (got ${JSON.stringify(lootOrder2)})`);
    check(b2w3Ctx.bsSync.has('v14.mercenaries'), 'V14-39 registers v14.mercenaries in window.bsSync');

    const mercHost = b2Dom.document.createElement('div');
    b2Dom.document.body.append(mercHost);
    b2w3Ctx.v14Mercenaries.renderTab(mercHost, () => true);
    b2w3Ctx.BS14.select('gamba', 'flows', { history: false });
    b2w3Ctx.BS14.select('loot', 'cards', { history: false });
    await new Promise(r => setTimeout(r, 20));

    b2w3Ctx.v14Mercenaries.setEnabledForTest(true);
    b2w3Ctx.v14Mercenaries.setChanceForTest(0);
    b2w3Ctx.v14Flows.setHoursForTest(48);
    b2w3Ctx.v14Cards.addRuleForTest({ cardId: 'Metadata/Items/DivinationCards/DivinationCardTheScholar', areaId: 'MapWorldsBeach', minTier: 1, chanceBps: 50, rewardBase: null, count: 1 });
    check(b2w3Ctx.v14Cards.addRuleForTest({ cardId: 'Metadata/Items/DivinationCards/DivinationCardTheScholar', areaId: 'MapWorldsBeach', minTier: 2, chanceBps: 10, rewardBase: null, count: 1 }) === false,
      'V14-42 blocks duplicate (cardId, areaId) rule pair');
    check(b2w3Ctx.v14Mercenaries.getState().draft.chance === 0, 'V14-39 preserves explicit 0 distinctly from null');

    const walkB2 = n => {
      if (!n) return '';
      let s = String(n.textContent || '');
      for (const ch of n.children || []) s += ' ' + walkB2(ch);
      return s;
    };
    const resetsBeforeB2Lang = b2w3Resets;
    b2w3Ctx.lang = 'en';
    b2w3Ctx.BS14.localize();
    b2w3Ctx.v14Mercenaries.renderTab(mercHost, () => true);
    await new Promise(r => setTimeout(r, 10));
    const en39 = walkB2(mercHost);
    const en41 = walkB2(b2Dom.document.getElementById('v1441'));
    const en42 = walkB2(b2Dom.document.getElementById('v1442'));
    check(!/[а-яё]/i.test(en39) && !/[а-яё]/i.test(en41) && !/[а-яё]/i.test(en42)
      && b2w3Ctx.bsSync.isDirty('v14.mercenaries') === true
      && b2w3Ctx.v14Flows.isDirty() === true
      && b2w3Ctx.v14Cards.isDirty() === true
      && b2w3Resets === resetsBeforeB2Lang,
      'V14-39/41/42 RU->EN emits 0 Cyrillic, preserves all 3 unsaved drafts, and never calls bsView(..., true)');

    // Wave 3-3: separate private reads/operations. No balance drafts or guest imports.
    const privateFiles = ['inspect','trade','rates','stash-affinities','stash-commands','deposit'];
    for (const slug of privateFiles) {
      const file = 'v14-' + slug + '.js', src = scripts.get('js/' + file);
      check(src && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML|localStorage|sessionStorage|bsView|fetch)\b/.test(src)
        && !guestHtmlSrc.includes(file) && !portal.includes('/api/v14/' + slug), 'Private DOM and transport ' + slug);
    }
    const qol = html.split('id="panelQol"')[1].split('id="panelCampaign"')[0];
    const stashPrivate = scripts.get('js/v14-stash-affinities.js');
    const commandPrivate = scripts.get('js/v14-stash-commands.js');
    check(commandPrivate.includes('/api/v14/deposit/commands') && commandPrivate.includes('window.bsSprites.frame')
      && !/#[0-9a-f]{3,8}\b/i.test(commandPrivate)
      && ['enabled','enableDeposit','enableSort','enableIdentify','enableMapUpgrade','enablePortal','enableShiftCurrencyTab',
        'includeBackpackRow84','freeIdentify','freePortal'].every(key => commandPrivate.includes("'" + key + "'"))
      && !portal.includes('deposit/commands'), 'P6.8b ten private server switches and local scroll sprites');
    check(!/#[0-9a-f]{3,8}\b/i.test(stashPrivate + read('styles.css').split('/* Private stash rules')[1].split('/* V14-41')[0])
      && stashPrivate.includes('window.bsSprites.frame') && stashPrivate.includes("request('explain'")
      && !guestHtmlSrc.includes('stash-affinities'), 'P6.8 private routing, local sprites and theme tokens');
    check(qol.includes('id="v1448Card"') && qol.includes('id="v1448Title"') &&
      qol.split('id="qolQuickAnchors"')[1].split('</div>')[0].includes('id="btnJumpQolDeposit"') &&
      scripts.get('js/app.js').includes("return 'campaign/deposit'") && (html.match(/id="bsUnsavedBar"/g)||[]).length === 1,
      'V14-48 in QoL only, with canonical hash, anchor and a single shared bar');
    for (const [n,ru,en] of [[43,'асинхронный','asynchronous trade'],[44,'курсы','publish rates'],
      [45,'тайник','stash inspector'],[48,'приоритет вкладок','ctrl+click tab priority'],
      [48,'команды инвентаря','inventory commands'],[48,'проверка маршрута','route inspector'],
      ...['/bs_deposit','/bs_sort','/bs_id','/bs_maps_upgrade','/bs_portal'].map(q => [48,q,q])]) {
      for (const locale of ['ru','en']) {
        ctx.lang = locale;
        const top = qs.results(qs.build(),locale === 'ru' ? ru : en)[0]?.item;
        check(top?.selector === '#v14'+n+'Title','V14-'+n+' search '+locale+' -> '+top?.selector);
      }
    }
    ctx.lang = 'ru';
    for (const id of ['v1448Title','v1448Body','v1448Btn','btnJumpQolDeposit']) mkB2('div',id);
    for (const id of ['v1443','v1444','v1445']) {
      const root = b2Dom.document.createElement('div');
      root.id = id;
      const title = b2Dom.document.createElement('h2');
      title.id = id + 'Title';
      root.append(title);
      b2Dom.document.body.append(root);
    }
    for (const slug of privateFiles)
      vm.runInContext(scripts.get('js/v14-'+slug+'.js'),b2w3Ctx,{filename:'v14-'+slug+'.js'});
    check(b2w3Ctx.BS14.forTab('gamba').map(x=>x.key).join(',') === 'recipes,flows,trade,rates' &&
      b2w3Ctx.BS14.get('access','inspect')?.id === 'v1445','V14-43/44/45 canonical BS14 routes');
    const view48 = vm.runInContext('v14Deposit',b2w3Ctx);
    const doc3 = b2Dom.document, tick = () => new Promise(r => setTimeout(r,2));
    let pendingRead, confirmations=0, publishes=0;
    const tradeQueries = new Map();
    b2w3Ctx.bsStorage = {
      get: k => tradeQueries.get(k) ?? null,
      set: (k,v) => { tradeQueries.set(k,v); return true; }
    };
    let tradeVersion = 'first', notices = 0;
    b2w3Ctx.bsToast = (_, tone) => { if (tone === 'info') notices++; };
    b2w3Ctx.bsConfirm = async () => { confirmations++; return true; };
    b2w3Ctx.apiRequest = async url => {
      if (url.endsWith('rates/preview')) return {ok:true,data:{token:'proof',diff:[{league:'Standard',name:'Divine',before:1,after:2,oldVolume:4,volume:4}]}};
      if (url.endsWith('rates/publish')) { publishes++; return {ok:false,status:409}; }
      if (url.endsWith('/deposit')) return {ok:true,data:{enabled:true,version:'owner',eligible:[{name:'Alpha',id:'a',affinities:[3]},
        {name:'Beta',id:'b',affinities:[3]}],priorities:[{affinity:3,tabs:['a','b']}]}};
      if (url.includes('inspect/targets')) return {ok:true,data:{rows:[{account:'SecretOwner',league:'Standard',token:'privateA'},
        {account:'Another',league:'Standard',token:'privateB'}]}};
      if (url.includes('rates')) return {ok:true,data:{league:'Standard',leagues:['Standard'],sourceHour:0,exists:false,
        restoreIds:[],rows:[{baseId:'div',name:'Divine',chaos:1,volume:4}],page:1,total:1}};
      if (url.includes('privateB')) return new Promise(resolve => { pendingRead = resolve; });
      if (url.includes('/v14/trade?')) return {ok:true,data:{page:1,total:1,version:tradeVersion,
        market:{table:'Standard',sourceHour:1800000000,status:'fresh'},
        batch:{quantity:3,valued:3,sum:123,skipped:0,invalid:0,missing:0},
        rows:[{base:'Example',origin:'item',status:'priced',amount:1,priceLabel:'Gold',quantity:3,unit:41,stack:123,confidence:'traded'}]}};
      return {ok:true,data:{page:1,total:1,guild:{manage:'unknown'},tab:0,tabs:[{index:0,name:'PreviousTab'}],
        rows:[{name:'Example',base:'Example',origin:'item',status:'priced',amount:1,priceLabel:'Gold',x:0,y:0,w:2,h:3}]}};
    };
    for (const locale of ['ru','en']) {
      b2w3Ctx.lang = locale;
      view48.localize();
      for (const [tab,key,n] of [['gamba','trade',43],['gamba','rates',44],['access','inspect',45]]) {
        b2w3Ctx.BS14.select(tab,key,{history:false});
        await tick();
        const card = doc3.getElementById('v14'+n);
        const title = doc3.getElementById('v14'+n+'Title')?.textContent;
        check(title && /[а-яё]/i.test(title) === (locale === 'ru') && (locale !== 'en' || !/[а-яё]/i.test(walkB2(card))),
          'V14-'+n+' localized '+locale);
        if (n===43) check(!walkB2(card).includes('SecretOwner') && !walkB2(card).includes('privateA')
          && !doc3.getElementById('v1443More'),'V14-43 private storefront hides owner and omits Skipped block when 0');
        if (n===43) {
          const select = card.querySelector('select');
          select.value = '0'; select.onchange(); await tick();
          const find = title => card.querySelectorAll('button').find(b => b.textContent === title);
          check(walkB2(card).includes('123') && (locale !== 'en' || !/[а-яё]/i.test(walkB2(card))),
            'P6.3-31 localized trade valuation ' + locale);
          if (locale === 'ru') {
            card.querySelector('input').value = 'Orb';
            find('Сохранить поиск').click(); await tick();
            check(tradeQueries.get('bs_trade_queries') === '["Orb"]', 'P6.3-31 only explicit criteria stored');
            const before = notices;
            for (tradeVersion of ['first','second','second','third']) {
              const picker = card.querySelectorAll('select')[1];
              picker.value = 'Orb';
              find('Проверить').click(); await tick();
            }
            check(notices === before + 1, 'P6.3-31 duplicate versions and frequent alerts suppressed');
            let poll;
            b2w3Ctx.setTimeout = fn => (poll = fn);
            b2w3Ctx.clearTimeout = () => { poll = null; };
            b2w3Ctx.Date = class extends Date { static now() { return Date.now() + 61000; } };
            const watch = card.querySelectorAll('input').find(n => n.type === 'checkbox');
            watch.checked = true; doc3.activeElement = watch; watch.onchange();
            const invoke = async () => {
              const form = card.querySelector('input').parentElement.parentElement;
              form.isConnected = true; form.getClientRects = () => [1]; poll(); await tick();
            };
            await invoke();
            check(notices === before + 2, 'P6.3-31 delayed notice requires a fresh read');
            const authorized = b2w3Ctx.apiRequest;
            b2w3Ctx.apiRequest = async () => ({ok:false,status:404});
            await invoke();
            check(poll === null && !walkB2(card).includes('Example') && notices === before + 2,
              'P6.3-31 expired session clears rows and stops watching');
            b2w3Ctx.apiRequest = authorized;
            delete b2w3Ctx.Date;
            delete b2w3Ctx.setTimeout;
            delete b2w3Ctx.clearTimeout;
          }
        }
        if (n===44) {
          const before = b2w3Resets;
          const accept = card.querySelectorAll('input').find(e=>e.type==='checkbox');
          accept.checked=true; accept.onchange();
          const price = card.querySelectorAll('input').find(e=>e.type==='number');
          price.value='2'; price.validity={valid:true}; price.oninput();
          card.querySelectorAll('button').find(b=>b.textContent===(locale==='ru'?'Сравнить':'Compare')).click();
          await tick();
          const publish = doc3.getElementById('v1444Diff').querySelector('button');
          publish.click(); publish.click(); await tick();
          check(publishes===confirmations && publishes===(locale==='ru'?1:2) &&
            card.querySelectorAll('input').find(e=>e.type==='number').value==='2' && before===b2w3Resets,
            'V14-44 one confirmation, conflict keeps draft, no view reset');
        }
        if (n===45) {
          const reset = b2w3Resets;
          let select = card.querySelector('select');
          select.value = '0'; select.onchange(); await tick();
          check(walkB2(card).includes('PreviousTab')
            && doc3.getElementById('v1445More') !== null
            && doc3.getElementById('v1445Grid') !== null
            && doc3.getElementById('v1445GuildState') !== null,
            'V14-45 opens saved items list by default beside interactive grid with guild status');
          select = card.querySelector('select'); select.value = '1'; select.onchange();
          check(!walkB2(card).includes('PreviousTab') && b2w3Resets===reset,'V14-45 immediate clearing, local cancellation');
          b2w3Ctx.BS14.leave();
          pendingRead({ok:true,data:{}}); await tick();
        }
      }
      check(/[а-яё]/i.test(doc3.getElementById('v1448Title').textContent) === (locale==='ru') &&
        doc3.getElementById('v1448Body').querySelector('input').disabled,'V14-48 unbound disabled '+locale);
    }
    const depRoot = doc3.getElementById('v1448Body');
    const depResets = b2w3Resets;
    depRoot.querySelectorAll('button').find(b=>b.textContent==='Load settings').click();
    await tick();
    doc3.getElementById('v1448Move3x1x-1').click();
    const order48 = walkB2(depRoot);
    check(order48.includes('Beta') && order48.indexOf('Beta') < order48.indexOf('Alpha') &&
      b2Dom.document.activeElement?.id==='v1448Move3x0x1' && b2w3Resets===depResets,
      'V14-48 keyboard reorder retains focus and shared view');
    view48.resetOnLogout();
    check(!walkB2(depRoot).includes('Alpha') && depRoot.querySelector('input').disabled,
      'V14-48 resetOnLogout clears local binding and disables order controls');
    view48.leave();
    check(!walkB2(depRoot).includes('Alpha'),'V14-48 leaving removes private rows');
    check(b2w3Ctx.v14Flows.isDirty() && b2w3Ctx.v14Cards.isDirty(),'Private navigation preserves adjacent balance drafts');
  }
}

function runP1ContractChecks() {
  const chJs = read('js/tab-challenges.js');
  const pJs = read('js/portal.js');
  const aJs = read('js/app.js');
  check(dictionaries.I18N.ru.tabCampaign === 'QoL' && dictionaries.I18N.en.tabCampaign === 'QoL', 'I18N tabCampaign must be QoL in RU and EN');
  const contentSec = pageHtml('content');
  const campSec = pageHtml('campaign');
  check(contentSec.includes('id="routeContent0Paragon"') && contentSec.includes('id="panelParagon"') && contentSec.includes('id="dcPaneParagon"')
    && contentSec.includes('id="presetBarParagon"') && contentSec.includes('id="paragonActiveBadge"')
    && !campSec.includes('id="dcPaneParagon"') && !campSec.includes('id="dcSubBtnParagon"'),
    'Paragon panel must live under Content (#content/paragon), removed from QoL/Campaign');
  check(aJs.includes('function isParagonChangeItem') && aJs.includes("idols/paragon") && aJs.includes('dockLevel3Bar'),
    'app.js must route Paragon edit badges to Content and dock Level-3 bars');
  for (const pageKey of ['balance', 'crafting', 'server']) {
    const sec = pageHtml(pageKey);
    check(sec.includes('data-level="2"') && sec.includes('class="bs-subtabs bs-l3-bar"') && sec.includes('data-level="3"'),
      pageKey + ' must separate Level-2 nav from Level-3 .bs-l3-bar pills');
  }
  // Ladder league persistence (admin bs_ladder_league & portal bs_portal_ladder_league, "" explicit, stale fallback, blocked storage)
  check(chJs.includes("ADMIN_LADDER_LEAGUE_KEY = 'bs_ladder_league'") && chJs.includes('bsStorage.set(ADMIN_LADDER_LEAGUE_KEY, ladderForm.league)'),
    'tab-challenges.js must persist bs_ladder_league directly via bsStorage.set (including empty string)');
  check(pJs.includes("PORTAL_LADDER_LEAGUE_KEY = 'bs_portal_ladder_league'") && pJs.includes('bsStorage.set(PORTAL_LADDER_LEAGUE_KEY, ladderLeague)'),
    'portal.js must persist bs_portal_ladder_league directly via bsStorage.set (including empty string)');
  const store = new Map();
  let blockStore = false;
  const fakeBsStorage = {
    get: k => { if (blockStore) return null; return store.has(k) ? store.get(k) : null; },
    set: (k, v) => { if (blockStore) return false; store.set(k, String(v)); return true; }
  };
  const chSnippet = chJs.match(/const ADMIN_LADDER_LEAGUE_KEY[\s\S]*?const ladderForm = \{[^}]+\};/)?.[0];
  check(Boolean(chSnippet), 'Admin ladder persistence helper snippet found');
  if (chSnippet) {
    store.set('bs_ladder_league', 'Hardcore');
    const c1 = vm.runInNewContext(chSnippet + '\n({ cur: ladderForm.league, ok: resolveAdminLadderLeague(["Standard","Hardcore"]), stale: resolveAdminLadderLeague(["Standard"]) });', { bsStorage: fakeBsStorage });
    check(c1.cur === 'Hardcore' && c1.ok === 'Hardcore' && c1.stale === '', 'Admin ladder restores saved league and falls back on stale league');
    store.set('bs_ladder_league', '');
    const c2 = vm.runInNewContext(chSnippet + '\n({ cur: ladderForm.league, ok: resolveAdminLadderLeague(["Standard","Hardcore"]) });', { bsStorage: fakeBsStorage });
    check(c2.cur === '' && c2.ok === '', 'Admin ladder preserves explicit empty string (All Leagues)');
    blockStore = true;
    const c3 = vm.runInNewContext(chSnippet + '\n({ cur: ladderForm.league, ok: resolveAdminLadderLeague(["Standard"]) });', { bsStorage: fakeBsStorage });
    blockStore = false;
    check(c3.cur === '' && c3.ok === '', 'Admin ladder handles blocked storage cleanly');
  }
  const pSnippet = pJs.match(/const PORTAL_LADDER_LEAGUE_KEY[\s\S]*?\};/)?.[0];
  check(Boolean(pSnippet), 'Portal ladder persistence helper snippet found');
  if (pSnippet) {
    store.set('bs_portal_ladder_league', 'Solo');
    check(vm.runInNewContext(pSnippet + '\nreadSavedPortalLadderLeague();', { bsStorage: fakeBsStorage }) === 'Solo', 'Portal ladder restores saved league');
    store.set('bs_portal_ladder_league', '');
    check(vm.runInNewContext(pSnippet + '\nreadSavedPortalLadderLeague();', { bsStorage: fakeBsStorage }) === '', 'Portal ladder preserves explicit empty string (All Leagues)');
    blockStore = true;
    check(vm.runInNewContext(pSnippet + '\nreadSavedPortalLadderLeague();', { bsStorage: fakeBsStorage }) === '', 'Portal ladder handles blocked storage cleanly');
    blockStore = false;
  }
}

function runP15ContractChecks() {
  const polishJs = read('js/ui-polish.js');
  const treesCss = read('trees.css');
  const aJs = read('js/app.js');
  const gJs = read('js/guide.js');
  const pJs = read('js/portal.js');
  const diffJs = read('js/tab-difficulty.js');
  const treesJs = read('js/trees-canvas.js');
  const flasksJs = read('js/v14-flasks.js');
  const skillsJs = read('js/v14-skills.js');
  const chargesJs = read('js/v14-charges.js');
  const partyJs = read('js/v14-party.js');
  const formulasJs = read('js/v14-formulas.js');
  const ratesJs = read('js/v14-rates.js');
  const flowsJs = read('js/v14-flows.js');
  const seedsJs = read('js/v14-seeds.js');

  // 1) Compact density mode completely removed
  check(!ids.has('densitySwitch') && !ids.has('btnDensityNormal') && !ids.has('btnDensityCompact')
    && !/bs_density|applyDensity|dataset\.density|densityCompact/i.test(polishJs),
    'P1.5-1: compact density mode removed from HTML, CSS, and ui-polish.js');

  // 2) Info banner :7076 without parentheses, 0px collapse, (i) toggle in header
  check(!dictionaries.I18N.ru.clientTooltipNotice.includes('(:7076)')
    && !dictionaries.I18N.en.clientTooltipNotice.includes('(:7076)')
    && dictionaries.I18N.ru.clientTooltipNotice.includes(':7076')
    && dictionaries.I18N.en.clientTooltipNotice.includes(':7076')
    && !gJs.includes('(:7076)')
    && ids.has('btnHeaderClientNotice')
    && /#bsClientTooltipNotice\.is-collapsed\s*\{[^}]*display:\s*none/i.test(stylesCss),
    'P1.5-2: info banner drops (:7076) parentheses, collapses to display:none, and exposes header (i) button');

  // 3) One vertical tablist. Preserve page order, labels, contracts and local art.
  const adminCss = read('admin.css'), shellJs = read('js/admin-shell.js');
  const navSource = read('index.html').split('<div class="tabs"')[1]?.split('<div class="ad-rail-foot"')[0] || '';
  const groups = [...navSource.matchAll(/class="ad-group-label" id="adGroup-([a-z]+)"[^>]*><\/div>([\s\S]+?)<\/div>/g)];
  const railTabs = groups.flatMap(([, group, content]) => {
    const entries = [...content.matchAll(/data-tab="(\w+)" id="(\w+)"[^>]+role="tab" aria-describedby="adGroup-([^"]+)" aria-controls="([^"]+)"/g)];
    check(entries.every(([, key, btn, description, page]) => description === group &&
      read('index.html').includes('<section id="' + page + '" data-page="' + key + '"') &&
      pageHtml(key).includes('aria-labelledby="' + btn + '"')), 'Admin rail and panel relationship ' + group);
    return entries.map(match => match[1]);
  });
  check(/role="tablist" aria-orientation="vertical"/.test(navSource)
    && groups.map(g => g[1]).join() === 'balance,world,manage'
    && groups.map(g => (g[2].match(/data-tab="/g) || []).length).join() === '5,4,3'
    && railTabs.length === 12 && railTabs.join() === pages.join()
    && /#studioHeader\s+\.tabs\s*\{[^}]*flex-flow:\s*column nowrap/i.test(adminCss)
    && aJs.includes('NAV_SVG_SHAPES') && aJs.includes('createNavSvgElement') && aJs.includes('createElementNS')
    && pages.every(k => aJs.includes(`${k}: '${k}'`)) && aJs.includes('/icons/nav/')
    && aJs.includes('bsSprites.image(') && read('js/studio-sprites.js').includes('/icons/nav/'),
    'P6.2d-3: 12 keyboard-accessible tabs in three ordered groups with local item art');
  for (const src of ['admin.css', 'js/admin-shell.js']) {
    check(read('index.html').split('"/' + src + '"').length === 2 && !read('portal.html').includes('/' + src),
      'Admin assets belong only to the editor ' + src);
  }
  check(dictionaries.BS_ADMIN_I18N && !/data-density|bs_density|bs-compact|#[0-9a-f]{3,8}\b|https?:/i.test(adminCss + shellJs)
    && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(shellJs + polishJs + read('js/tab-mirage.js') + ratesJs),
    'P6.2d-3: localized DOM-only editor, theme tokens, no density switch');
  check(['studioFooter','adClean','bsUnsavedBar','btnUnsavedCompare','btnUnsavedDiscard','btnUnsavedSave','adCompare',
    'adNavToggle','studioFind','adCrumb','adConnection','mrEditor','mrWishesBody','mrPortal'].every(id => ids.has(id))
    && ['all','spawn','wishGroup','rewards'].every(group => html.includes('data-mr-filter="' + group + '"'))
    && read('js/navigation.js').includes('snapshots') && adminCss.includes('var(--bs-subnav-h'),
    'P6.2d-3: permanent action row, comparison dialog, sticky headers, draft editor and filters');
  // 4) Balance -> Trees: no width jump, Balance L2 icons, RU Разлом & Вневременные самоцветы
  check(!treesCss.includes('main:has(#panelTrees:not(.hidden))')
    && ['balance:gems', 'balance:uniques', 'balance:trees'].every(k => aJs.includes(`'${k}'`))
    && routes.labels['trees/breach'][0] === 'Разлом' && routes.labels['trees/breach'][1] === 'Breach'
    && routes.labels['idols/seeds'][0] === 'Вневременные самоцветы' && routes.labels['idols/seeds'][1] === 'Timeless jewels'
    && treesJs.includes("breach: 'Разлом'")
    && seedsJs.includes("title: 'Вневременные самоцветы'") && seedsJs.includes("title: 'Timeless jewels'")
    && pJs.includes("v14SeedsTab: 'Вневременные самоцветы'") && pJs.includes("v14SeedsTab: 'Timeless jewels'"),
    'P1.5-4: Trees width jump removed, Balance L2 icons wired, RU Разлом & Вневременные самоцветы applied');

  // 5) Combat 2-column balance
  check(flasksJs.includes("'bsu-masonry'") && flasksJs.includes("'bsu-inner-grid-2'")
    && skillsJs.includes("'bsu-masonry'")
    && chargesJs.includes("'bsu-stretch'") && chargesJs.includes("'bsu-inner-grid-3'")
    && partyJs.includes("'bsu-stretch'"),
    'P1.5-5: Combat subtabs use balanced masonry/stretch grids');

  // 6) Difficulty -> League Mechanics color tokens + RU localization
  check(diffJs.includes('DC_LEAGUE_UI') && diffJs.includes('dc-lg-ico') && diffJs.includes('data-dc-lg-key')
    && stylesCss.includes('--dc-lg-breach:') && stylesCss.includes('[data-dc-lg-key="breach"]'),
    'P1.5-6: Difficulty League Mechanics have :root color tokens, icons, and RU localization');

  // 7) Combat -> Formulas combat default + quick domain chips
  check(formulasJs.includes("group: 'combat'") && formulasJs.includes('v1405DomainChips')
    && formulasJs.includes('bsu-domain-chips'),
    'P1.5-7: Formulas defaults to combat domain with quick domain filter chips');

  // 8) Economy Valdo RU, 10 icons, clean switch, 0 false Rates toast
  const econSec = pageHtml('economy');
  const econSubCount = (econSec.match(/class="view-btn subtab"/g) || []).length;
  check(routes.labels['gamba/valdo'][0] === 'Вальдо' && routes.labels['gamba/valdo'][1] === 'Valdo'
    && dictionaries.I18N.ru.gValdoTitle === 'Шкатулка Вальдо'
    && pJs.includes("gambaValdo: 'Шкатулка Вальдо'")
    && econSubCount === 10
    && ['econ:gamba/recipes', 'econ:gamba/flows', 'econ:gamba/trade', 'econ:gamba/rates'].every(k => aJs.includes(`'${k}'`))
    && flowsJs.includes('.gamba-sub-lbl')
    && ratesJs.includes('silentError: true'),
    'P1.5-8: Economy translates Valdo, renders 10 unified subtab icons, preserves labels, and silences false Rates load toasts');

  // 9) QoL clean Progression & isolated Fast Acts subtab
  const campSec = pageHtml('campaign');
  check(campSec.includes('id="dcSubBtnFast"') && campSec.includes('data-route="campaign/fastcampaign"')
    && campSec.includes('id="fcXpComboBanner"')
    && routes.labels['campaign/fastcampaign'][0] === 'Ускорение' && routes.labels['campaign/fastcampaign'][1] === 'Fast Acts'
    && stylesCss.includes('#pageCampaign[data-route-path="campaign/progression"]')
    && stylesCss.includes('#pageCampaign[data-route-path="campaign/fastcampaign"]')
    && stylesCss.includes('#pageCampaign[data-route-path="campaign/campaign"]'),
    'P1.5-9: QoL isolates Progression and Fast Acts subtabs and separates duplicate Acts XP controls');

  // P3.1 + P3.2 Unified T0-T6 tiers, independent pet thresholds, no collection bonus, per-tier auto-deposit, pure DOM
  check(!/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(cosmJs),
    'P3.1/P3.2 tab-cosmetics.js must use 100% pure DOM (0 innerHTML/outerHTML/insertAdjacentHTML)');
  check(!dictionaries.COSM_I18N.ru.priceStrengthHlp.includes('0 = равные шансы')
    && !dictionaries.COSM_I18N.en.priceStrengthHlp.includes('0 = equal odds'),
    'P3.1 tab-cosmetics.js must replace misleading 0=equal odds tooltip with honest description');
  check(ids.has('cRollMode') && ids.has('cTierSystemCard') && ids.has('cPricelessCard')
    && ids.has('cMysteryBoxCard') && ids.has('cTierBrowserCard') && ids.has('cNoPetCard')
    && ids.has('cAllowBoxes') && ids.has('cAutoDepositCard') && ids.has('cAutoDepEnabled')
    && ids.has('cAutoDepAllowSsf') && ids.has('cAutoDepRequireOptIn') && ids.has('cAutoDepFallback')
    && ids.has('cAutoDepNormalTab') && ids.has('cAutoDepTelemetry') && ids.has('thCAutoDep')
    && ids.has('hlpCNoPetAutoDep'),
    'P3.1/P3.2 index.html must expose RollMode, TierSystem, Priceless, MysteryBoxes, Catalog Browser, NoPet, and Auto-Deposit controls');
  check(!ids.has('cCollectionBonusOn') && !ids.has('thCMinPets') && !ids.has('hlpCOwnVsCollection')
    && !html.includes('(P3.2)') && !cosmJs.includes('(P3.2)')
    && !tracker.includes('cPetLegendOwned') && !tracker.includes('minOwnedPets'),
    'P3.2 must remove collection bonus toggle/column and internal (P3.2) notes from Admin and Portal UI');
  for (let i = 0; i <= 6; i++) {
    check(stylesCss.includes(`--cosm-t${i}:`) && stylesCss.includes(`.cosm-tier-badge.is-t${i}`),
      `P3.1 styles.css must define :root token --cosm-t${i} and .cosm-tier-badge.is-t${i}`);
    check(cosmJs.includes(`'T${i}'`) && tracker.includes(`'T${i}'`),
      `P3.1 tab-cosmetics.js and portal.js tracker must include unified tier T${i}`);
  }
  check(cosmJs.includes('schemaVersion: 2') && cosmJs.includes('recalcLiveTiers') && cosmJs.includes('/api/cosmetics/catalog')
    && cosmJs.includes('petMinPrice') && cosmJs.includes('autoDepositEnabled')
    && cosmJs.includes('noPet') && tracker.includes("activeTier === 'all'") && tracker.includes("activeCat === 'all'")
    && tracker.includes('mtx-ad-banner') && tracker.includes('cAdBannerCmd') && pJs.includes('/pet deposit')
    && !tracker.includes('activePetTier = 0'),
    'P3.1/P3.2 tab-cosmetics.js and portal.js must use schemaVersion 2, editable pet min prices, per-tier auto-deposit, and explicit all/none states');

  // 10) Portal PatchNotes <-> Rules cached DOM switch
  check(pJs.includes('changesCache') && pJs.includes('mountCachedChangesView') && pJs.includes('invalidateChangesCache'),
    'P1.5-10: Portal caches PatchNotes DOM and toggles Rules via visibility without rebuild/refetch');

  // P4 Live UI Audit regression contracts (BUG-01 .. BUG-26 + Forbidden Tome removal)
  const qsJs = scripts.get('js/quick-search.js');
  const varJs = scripts.get('js/v14-variants.js');
  const cardsJs = scripts.get('js/v14-cards.js');
  const dfJs4 = scripts.get('js/drop-feed.js');
  const dfViewJs = scripts.get('js/drop-feed-view.js');
  const drJs4 = scripts.get('js/death-recap.js');
  const drViewJs = scripts.get('js/death-recap-view.js');
  const gambaJs4 = scripts.get('js/tab-gamba.js');
  const navJs4 = scripts.get('js/navigation.js');
  const depJs4 = scripts.get('js/v14-deposit.js');

  // 1) Pure DOM (0 innerHTML/outerHTML/insertAdjacentHTML) in P4-edited pure-DOM modules
  for (const [fname, src] of [
    ['js/v14-variants.js', varJs],
    ['js/v14-cards.js', cardsJs],
    ['js/v14-rates.js', ratesJs],
    ['js/v14-deposit.js', depJs4],
    ['js/drop-feed-view.js', dfViewJs],
    ['js/death-recap-view.js', drViewJs],
    ['js/tab-mirage.js', scripts.get('js/tab-mirage.js')],
  ]) {
    check(!/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(src),
      `P4 ${fname} must remain 100% pure DOM (0 innerHTML/outerHTML/insertAdjacentHTML)`);
  }
  const mirMirrorSlice = hubMirrorsSource.slice(
    hubMirrorsSource.indexOf('function renderMirageStatusBanner'),
    hubMirrorsSource.indexOf('// ---- 10. Valdo'));
  check(mirMirrorSlice.length > 0 && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(mirMirrorSlice),
    'P4.6 renderMirageStatusBanner & renderMirageMirror must be 100% pure DOM (0 innerHTML)');
  check(scripts.get('js/tab-leagues.js').includes("tab.kind === 'faridun_map'"),
    'P4.6 getParamsForDetailTab must include faridun_map so all 20 Faridun stats render');
  const mirCssIdx = stylesCss.indexOf('/* P4.6 Restored Mirage (Faridun) */');
  check(mirCssIdx > 0 && !/#[0-9a-fA-F]{3,8}\b/.test(stylesCss.slice(mirCssIdx)),
    'P4.6 Mirage CSS must use only :root tokens (0 hardcoded #hex)');

  // 2) 0 hardcoded #hex outside :root in P4 CSS additions
  const p4CssIdx = stylesCss.indexOf('/* ===== P4 LIVE QA LAYOUT & POLISH FIXES ===== */');
  check(p4CssIdx > 0 && !/#[0-9a-fA-F]{3,8}\b/.test(stylesCss.slice(p4CssIdx)),
    'P4 styles.css additions must use only :root CSS tokens (0 hardcoded #hex)');

  // 3) 0 technical strings (#bsUnsavedBar) in user-facing dictionaries & Forbidden Tome removed from DropFeed UI
  const varCopy = Object.values(dictionaries.V14_VARIANTS_I18N.ru).concat(Object.values(dictionaries.V14_VARIANTS_I18N.en)).filter(v => typeof v === 'string').join(' ');
  check(!varCopy.includes('#bsUnsavedBar') && !pJs.includes('#bsUnsavedBar'),
    'P4 BUG-11: #bsUnsavedBar must never leak into user-facing UI text');
  check(!/Forbidden\s+Tome/i.test(dfJs4) && !/Запретный\s+том/i.test(dfJs4),
    'P4 DropFeed UI labels must not mention Forbidden Tome');

  // 4) BUG-01 Ctrl+K empty item.sub guard & "Состояния" keyword
  check(qsJs.includes('item.sub ? $(item.sub) : null') && qsJs.includes('button?.dataset?.route')
    && qsJs.includes('состояния'),
    'P4 BUG-01: quick-search.js guards empty item.sub and indexes "Состояния"');
  {
    const qsCtx = vm.createContext({
      lang: 'ru',
      $: () => null,
      studioRoutes: { canonical: p => p, labels: {} },
      document: { querySelectorAll: () => [], querySelector: () => null },
      window: {},
    });
    vm.runInContext(qsJs + '\n;globalThis.__qsApi = quickSearch;', qsCtx);
    const hasAilments = qsCtx.__qsApi.catalog.some(e => e[0] === 'difficulty//v1407Btn' && /состояни/i.test(e.join(' ')));
    check(hasAilments, 'P4 BUG-01 VM: Ctrl+K catalog includes "Состояния" for v1407Btn');
  }

  // 5) BUG-03 1366x768 compact header + BUG-04 Death Recap grids + BUG-05 no abort false toast + BUG-13 route fix
  check(stylesCss.includes('@media (max-width: 1440px)') && stylesCss.includes('#deathRecapPanel .df-toggles-grid')
    && stylesCss.includes('#deathRecapPanel .df-params-row'),
    'P4 BUG-03/04: styles.css defines 1366px compact header and Death Recap toggle/param grids');
  check(drJs4.includes('deathRecapLoadingAdmin') && drJs4.includes('r.status !== 0'),
    'P4 BUG-05: death-recap.js guards re-entrant loads and suppresses false abort/status-0 error toasts');
  check(aJs.includes("location.hash || history.state?.bsHash || 'balance'"),
    'P4 BUG-13: app.js prefers location.hash over stale history.state.bsHash on hashchange');

  // 6) BUG-12 DropFeed dedup + RU MTX labels + BUG-14 Economy Chance EN reload + BUG-17 Cards clean draft + BUG-26
  check(dfViewJs.includes('rarestByName') && dfViewJs.includes('df-hi-cnt') && dfViewJs.includes('localizeSourceDetail')
    && dfViewJs.includes('mtxTypes'),
    'P4 BUG-12: drop-feed-view.js deduplicates rarest finds, translates MTX types/sources in RU, and uses thematic icons');
  check(gambaJs4.includes('gambaCatalogLang') && gambaJs4.includes('gambaCatalogLang[valid] !== lang'),
    'P4 BUG-14: tab-gamba.js tracks per-subtab catalog language and re-renders on RU<->EN switch');
  check(cardsJs.includes("let bpsRaw = '0';") && cardsJs.includes('unit: T().bpsUnit') && !cardsJs.includes("btn: 'Карточки гадания'"),
    'P4 BUG-17: v14-cards.js starts clean at 0 bps, uses localized unit, and preserves short subtab label');
  check(navJs4.includes('output.hidden = failed === 0') && !depJs4.includes('Контролы порядка'),
    'P4 BUG-26: navigation.js hides zero-error #jumpHealth and v14-deposit.js replaces "Контролы"');
  check(scripts.get('js/character-stats.js').includes("tr('Проверить билд', 'Check Build')")
    && !scripts.get('js/character-stats.js').includes('Проверить сборку'),
    'P4 BUG-26: character-stats.js unifies "Проверить билд" wording');

  // 7) 0 Cyrillic in all EN dictionaries (including Economy/Chance, P4, and P5 Theme additions)
  for (const [dictName, dictObj] of Object.entries(dictionaries)) {
    const enObj = dictObj?.en;
    if (!enObj || typeof enObj !== 'object') continue;
    for (const [k, v] of Object.entries(enObj)) {
      if (typeof v === 'string' && /[А-Яа-яЁё]/.test(v)) {
        check(false, `P4 EN Cyrillic leak in ${dictName}.en.${k}: ${v}`);
      }
    }
  }

  // P5: Balance L2 PoE icons + Theme Engine + Base Theme FX + New Year 2027 Theme
  // P6.2d. Both shells must load exactly the same local design primitives.
  const studioThemes = ['default', 'newyear-2027', 'obsidian', 'atlas', 'faridun', 'vaal', 'slate', 'parchment'];
  const studioSheet = read('design.css');
  const sharedSprites = read('js/studio-sprites.js');
  const themeSource = read('js/theme-manager.js');
  const surfaceFiles = ['design.css', 'js/studio-dom.js', 'js/studio-ui.js', 'js/studio-sprites.js'];
  const serverSource = fs.readFileSync(path.join(web, '..', 'Server', 'WebEditorServer.cs'), 'utf8');
  for (const file of surfaceFiles) {
    check(['index.html','portal.html'].every(page => read(page).includes('"/' + file + '"'))
      && serverSource.includes('"/' + file + '"'), 'P6.2d local asset shared by both listeners ' + file);
    check(!/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b|https?:/i.test(read(file).replaceAll('http://www.w3.org/2000/svg', '')),
      'P6.2d offline DOM-only asset ' + file);
  }
  for (const name of studioThemes) {
    check(themeSource.includes("id: '" + name + "'") && (name === 'default' || studioSheet.includes('html[data-theme="' + name + '"]'))
      && ['index.html', 'portal.html'].every(page => read(page).includes("'" + name + "'")), 'P6.2d shared theme ' + name);
  }
  check((themeSource.match(/\bid: '[\w-]+', nameKey:|\bid: '[\w-]+',\s*\n\s*nameKey:/g) || []).length === 8,
    'P6.2d exactly eight theme definitions');
  check(!/data-density|bs_density|bs-compact/.test(studioSheet + read('js/studio-ui.js')) &&
    sharedSprites.includes("img.loading = 'lazy'") && sharedSprites.includes("addEventListener('error'") && studioSheet.includes('object-fit: contain'),
    'P6.2d fixed sizing, lazy art and local fallback');
  for (const [name, source] of scripts) {
    check(!/https?:\/\/(?!www\.w3\.org\/|localhost(?:[:/]|\b)|127\.0\.0\.1(?:[:/]|\b))[a-z0-9.-]+\.[a-z]{2,}/i.test(source),
      'P6.2d no remote hosts in runtime scripts ' + name);
  }
  const iconServer = fs.readFileSync(path.join(web,'..','Server','IconCatalog.cs'),'utf8');
  check(!/HttpClient|https?:\/\/|WriteAllBytes|File\.Move/.test(iconServer) && serverSource.includes('_sprites.ReadAsync(art)'),
    'P6.2d local-only read-only game artwork');
  for (const file of ['js/labyrinth.js', 'js/guide.js', 'js/patchnotes.js', 'js/drop-feed-view.js', 'js/filter.js',
  'js/portal.js', 'js/portal-shell.js', 'js/portal-views.js', 'js/studio-dom.js', 'js/character-stats.js']) {
    check(!/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(read(file)), 'P6.2d DOM-only renderer ' + file);
  }
  const themesCss = read('themes.css');
  const themeJs = scripts.get('js/theme-manager.js') || '';
  const rawAdminHtml5 = read('index.html');
  const rawGuestHtml5 = read('portal.html');
  const webServerCs5 = read('../Server/WebEditorServer.cs');

  // 1) Local PoE icons for Balance L2 subtabs (gems, uniques, trees)
  for (const iconName of ['gems', 'uniques', 'trees']) {
    const iconPath = path.join(web, 'icons', 'nav', iconName + '.png');
    check(fs.existsSync(iconPath), 'P5 missing local PoE icon icons/nav/' + iconName + '.png');
    if (fs.existsSync(iconPath)) {
      const buf = fs.readFileSync(iconPath);
      const validPng = buf.length > 24 && buf[0] === 0x89 && buf[1] === 0x50 && buf[2] === 0x4E && buf[3] === 0x47
        && buf.readUInt32BE(16) > 0 && buf.readUInt32BE(20) > 0;
      check(validPng, 'P5 invalid PNG header/dimensions for icons/nav/' + iconName + '.png');
    }
    check(aJs.includes(`'balance:${iconName}': '${iconName}'`), `P5 app.js NAV_ITEM_ART missing balance:${iconName}`);
  }
  check(aJs.includes("artMap = { gem: 'gems', unique: 'uniques', tree: 'trees' }") && aJs.includes('studio-empty-art'),
    'P5 renderEditorEmpty uses local PoE art for Gems and Uniques empty states');

  // 2) Theme CSS & JS wired on both :7075 and :7076, whitelisted in WebEditorServer.cs
  check(rawAdminHtml5.includes('href="/themes.css"') && rawAdminHtml5.includes('src="/js/theme-manager.js"'),
    'P5 index.html must include /themes.css and /js/theme-manager.js');
  check(rawGuestHtml5.includes('href="/themes.css"') && rawGuestHtml5.includes('src="/js/theme-manager.js"'),
    'P5 portal.html must include /themes.css and /js/theme-manager.js');
  check(webServerCs5.includes('"/themes.css"') && webServerCs5.includes('"/js/theme-manager.js"'),
    'P5 WebEditorServer.cs must whitelist /themes.css and /js/theme-manager.js for guest portal :7076');
  check(rawAdminHtml5.includes('d.dataset.theme=') && rawAdminHtml5.includes('d.dataset.fx=')
    && rawGuestHtml5.includes('d.dataset.theme=') && rawGuestHtml5.includes('d.dataset.fx='),
    'P5 both index.html and portal.html head scripts must restore theme and fx before first paint');
  check(ids.has('bsThemeWrap') && ids.has('bsThemeBtn') && ids.has('bsThemePopover')
    && guestIds.includes('bsThemeWrap') && guestIds.includes('bsThemeBtn') && guestIds.includes('bsThemePopover'),
    'P5 header theme button and popover mounted on both :7075 and :7076');
  const tabsRowHtml = rawAdminHtml5.split('<div class="tabs"')[1]?.split('<div class="ad-rail-foot"')[0] || '';
  check(!tabsRowHtml.includes('bsTheme'), 'P5 theme button must stay out of the 12-tab sidebar');

  // 3) Pure DOM, zero external URLs, zero raw hex in JS, RU/EN THEME_I18N
  check(themeJs.length > 0 && !/\b(?:innerHTML|outerHTML|insertAdjacentHTML)\b/.test(themeJs),
    'P5 theme-manager.js must use 100% pure DOM (0 innerHTML/outerHTML/insertAdjacentHTML)');
  check(!/https?:/i.test(themeJs.replace(/http:\/\/www\.w3\.org\/2000\/svg/g, '')) && !/https?:/i.test(themesCss),
    'P5 themes.css and theme-manager.js must have 0 external URLs');
  check(!/#[0-9a-f]{3,8}\b/i.test(themeJs),
    'P5 theme-manager.js must not contain hardcoded hex colors');
  check(Boolean(dictionaries.THEME_I18N), 'P5 THEME_I18N dictionary missing');
  check(themeJs.includes("'bs_theme'") && themeJs.includes("'bs_theme_fx'")
    && themeJs.includes("'newyear-2027'") && themeJs.includes("addEventListener('storage'")
    && themeJs.includes('prefers-reduced-motion') && themeJs.includes('visibilitychange'),
    'P5 theme-manager.js must persist bs_theme/bs_theme_fx, sync via storage, and respect reduced-motion/visibility');

  // 4) themes.css contracts: New Year 2027 palette, Base FX, and pointer-events: none on decorative layers
  check(themesCss.includes('html[data-theme="newyear-2027"]')
    && themesCss.includes('--bs-mx') && themesCss.includes('--bs-my')
    && themesCss.includes('.df-entry.df-tone-mirror') && themesCss.includes('.cosm-tier-badge.is-t0')
    && themesCss.includes('#panelLeagues .lg-tile[data-lg-group="faridun"]')
    && themesCss.includes('#bsUnsavedBar:not(.hidden) #btnUnsavedSave')
    && /\.bs-ny-garland\s*\{[^}]*pointer-events:\s*none/i.test(themesCss)
    && /\.bs-ny-badge\s*\{[^}]*pointer-events:\s*none/i.test(themesCss)
    && /\.bs-snow-canvas\s*\{[^}]*pointer-events:\s*none/i.test(themesCss),
    'P5 themes.css must define New Year 2027 palette, Base FX polish, and pointer-events:none on festive overlays');
}

function runQaAuditRegressionChecks() {
  const mirageJs = scripts.get('js/tab-mirage.js') || '';
  check(!mirageJs.includes('(!dirty && !mirageBusy)'),
    'QA: tab-mirage.js must not invert busy guard on #mirageSave');
  check(mirageJs.includes("$('mirageSave').disabled = !mirageLoaded || !dirty || mirageBusy")
    && mirageJs.includes("$('mirageReset').disabled = !mirageLoaded || !nonDefault || mirageBusy"),
    'QA: tab-mirage.js must disable both #mirageSave and #mirageReset while mirageBusy is true');
  check(mirageJs.includes("if ($('mrKpiWishes') && mirageData)"),
    'QA: tab-mirage.js must refresh #mrKpiWishes live when extended wishes toggle changes');
}

runP1ContractChecks();
runP15ContractChecks();
runQaAuditRegressionChecks();
Promise.all([runBsSyncVmTests(), runV14FrameworkVmTests()]).then(() => {
  if (failures.length) {
    failures.forEach(msg => console.log('[FAIL] ' + msg));
    process.exitCode = 1;
  } else {
    console.log('[OK] 12 admin tabs, 9 guest tabs, ' + Object.values(views).flat().length + ' grouped views, ' + refs.size + ' direct JS targets, ' +
      translations + ' RU/EN keys (' + Object.keys(dictionaries).length + ' dictionaries), classic-script scope, HTTP helper, Ctrl+K, bsSync 16-domain VM suite, V14 Wave 1 + Wave 2 (V14-28/30/31/32/33/35/49) + Wave 3 (V14-37/38/39/40/41/42/43/44/45/48) VM suite.');
  }
}, err => {
  console.log('[FAIL] VM suite threw: ' + (err?.stack || err));
  process.exitCode = 1;
});
