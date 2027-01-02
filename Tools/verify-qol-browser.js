async function main() {
  const fs = require('node:fs');
  const path = require('node:path');
  const assert = require('node:assert/strict');
  const wait = ms => new Promise(r => setTimeout(r, ms));
  const profile = path.resolve('chrome-qol');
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
  const canceled = new Set();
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
    const basePort = Number(process.argv[2]);
    const writes = new Map();
    const lootBossShotsDir = (process.env.BS_LOOT_BOSS_SHOTS_DIR || '').trim();
    if (lootBossShotsDir) fs.mkdirSync(lootBossShotsDir, { recursive: true });
    const saveLootBossShot = async name => {
      if (!lootBossShotsDir) return;
      const shot = await send('Page.captureScreenshot', { format: 'png' });
      fs.writeFileSync(path.join(lootBossShotsDir, name), Buffer.from(shot.data, 'base64'));
    };
    const TRANSPARENT_PNG_B64 = 'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=';
    const gambaMockItems = Array.from({ length: 15 }, (_, i) => ({
      key: `UniqueItem${i + 1}`,
      name: i === 0 ? 'Mageblood' : i === 1 ? 'Headhunter' : `Test Unique ${i + 1}`,
      sub: 'Heavy Belt · Belt (2×1, ilvl 44+)',
      baseWeight: Number((0.001 * (i + 1)).toFixed(4)),
      effectiveWeight: Number((0.001 * (i + 1)).toFixed(4)),
      modified: false,
      factor: 1
    }));
    const gambaMockCards = Array.from({ length: 10 }, (_, i) => ({
      key: `Card${i + 1}`,
      name: i === 0 ? 'The Apothecary' : `Divination Card ${i + 1}`,
      sub: 'ilvl 68+',
      baseWeight: Number((0.002 * (i + 1)).toFixed(4)),
      effectiveWeight: Number((0.002 * (i + 1)).toFixed(4)),
      modified: false,
      factor: 1
    }));
    const gambaMockValdoMods = Array.from({ length: 12 }, (_, i) => ({
      key: `MapSupporterMod${i + 1}`,
      name: `Valdo Map Modifier ${i + 1}`,
      sub: `MapSupporterMod${i + 1}`,
      baseWeight: 100 + i * 25,
      effectiveWeight: 100 + i * 25,
      modified: false,
      factor: 1
    }));
    let mockAllPresets = [];
    let mockPresetSeq = 0;
    let savedPosts = [];
    let failNextLabOrbPool503 = false;
    let failNextPortalSummary503 = false;
    let allowExpected503Url = '';
    let mockLootConfig, mockLootItems, mockLootUniques, mockExcitingConfig, mockGambaConfig;
    let mockAfflictionConfig, mockCadiroConfig, mockFastCampaignConfig, mockCraftingConfig, mockIdolConfig;
    let mockLeaguesConfig, mockDifficultyConfig, mockAwakenedConfig, mockLadderConfig, mockLabOrbConfig;
    function mockItemWrite(body) {
      for (const list of Object.values(mockLootItems)) {
        const it = list.find(x => x.id === body.id);
        if (it) {
          it.factor = Number(body.factor);
          it.modified = Math.abs(it.factor - 1) > 1e-6;
          it.chance.individualMult = it.factor;
          it.chance.effectiveMult = it.factor;
          it.chance.effectiveChancePct = Number((it.chance.baseChancePct * it.factor).toFixed(4));
        }
      }
    }
    function mockUniqueWrite(body) {
      const u = mockLootUniques.find(x => x.key === body.key);
      if (u) {
        const w = body.weights || { globalFactor: null, monsterKillFactor: null, monsterRarity: 'any', strongboxFactor: null, containerFactor: null };
        u.weights = { ...w };
        u.modified = !!(w.globalFactor != null || w.monsterKillFactor != null || w.strongboxFactor != null || w.containerFactor != null);
      }
      return u;
    }
    const resetStatefulMocks = () => {
      savedPosts = [];
      for (const it of [...gambaMockItems, ...gambaMockCards, ...gambaMockValdoMods]) {
        it.factor = 1;
        it.modified = false;
        it.effectiveWeight = it.baseWeight;
      }
      mockLootConfig = {
        global: { quantity: 1, rarity: 1, gold: 1, maps: 1, currencyMore: 1, areaIiqBonusPct: 0, areaIirBonusPct: 0 },
        categories: { currency: 1, gems: 1, flasks: 1, equipment: 1, cards: 1, scarabs: 1, recoveryFlasks: 1, utilityFlasks: 1, tinctures: 1 },
        independentMultipliers: { currency: 1, uniques: 1, gems: 1, flasks: 1, equipment: 1, divinationCards: 1, scarabs: 1 },
        monsterProfiles: {},
        rareAffixScaling: { enabled: false, minAffixes: 0, iiqPerAffix: 0, iirPerAffix: 0, goldPerAffix: 0, cardsPerAffix: 0, scarabsPerAffix: 0, dangerousMods: {} },
        chests: { chestMultiplier: 1, strongboxMultiplier: 1, vaalVesselMultiplier: 1 },
        tierBoosts: {
          rareCurrency: { maxBaseWeight: 5, multiplier: 1 },
          rareCards: { maxBaseWeight: 100, multiplier: 1 },
          rareScarabs: { maxBaseWeight: 100, multiplier: 1 },
          rareUniques: { maxBaseWeight: 0.02, multiplier: 1 }
        }
      };
      mockLootItems = {
        currency: [
          { id: 'Metadata/Items/Currency/CurrencyModValues', name: 'Divine Orb', category: 'currency', baseWeight: 1.5, dropLevel: 35, modified: false, factor: 1, chance: { inPool: true, dropLevel: 35, baseWeight: 1.5, tierMult: 1, individualMult: 1, effectiveMult: 1, baseChancePct: 0.15, effectiveChancePct: 0.15, baseOneInN: 667, effectiveOneInN: 667 } },
          { id: 'Metadata/Items/Currency/CurrencyRerollRare', name: 'Chaos Orb', category: 'currency', baseWeight: 40, dropLevel: 12, modified: false, factor: 1, chance: { inPool: true, dropLevel: 12, baseWeight: 40, tierMult: 1, individualMult: 1, effectiveMult: 1, baseChancePct: 4.0, effectiveChancePct: 4.0, baseOneInN: 25, effectiveOneInN: 25 } }
        ],
        card: [
          { id: 'Metadata/Items/DivinationCards/TheApothecary', name: 'The Apothecary', category: 'card', baseWeight: 0.05, dropLevel: 68, modified: false, factor: 1, chance: { inPool: true, dropLevel: 68, baseWeight: 0.05, tierMult: 1, individualMult: 1, effectiveMult: 1, baseChancePct: 0.05, effectiveChancePct: 0.05, baseOneInN: 2000, effectiveOneInN: 2000 } }
        ],
        scarab: [
          { id: 'Metadata/Items/Scarabs/ScarabAmbushNew1', name: 'Ambush Scarab', category: 'scarab', baseWeight: 80, dropLevel: 68, modified: false, factor: 1, chance: { inPool: true, dropLevel: 68, baseWeight: 80, tierMult: 1, individualMult: 1, effectiveMult: 1, baseChancePct: 8.0, effectiveChancePct: 8.0, baseOneInN: 12.5, effectiveOneInN: 12.5 } }
        ]
      };
      mockLootUniques = [
        {
          key: 'UniqueItem1', name: 'Mageblood', baseName: 'Heavy Belt', baseTypeId: 'Metadata/Items/Belts/Belt3',
          itemClass: 'Belt', baseWeight: 0.001, encounterOnly: false, modified: false,
          weights: { globalFactor: null, monsterKillFactor: null, monsterRarity: 'any', strongboxFactor: null, containerFactor: null },
          chance: { inPool: true, dropLevel: 44, baseWeight: 0.001, tierMult: 1, individualMult: 1, effectiveMult: 1, baseChancePct: 0.0002, effectiveChancePct: 0.0002, baseOneInN: 500000, effectiveOneInN: 500000 }
        },
        {
          key: 'UniqueItem2', name: 'Headhunter', baseName: 'Leather Belt', baseTypeId: 'Metadata/Items/Belts/Belt2',
          itemClass: 'Belt', baseWeight: 0.002, encounterOnly: false, modified: false,
          weights: { globalFactor: null, monsterKillFactor: null, monsterRarity: 'any', strongboxFactor: null, containerFactor: null },
          chance: { inPool: true, dropLevel: 40, baseWeight: 0.002, tierMult: 1, individualMult: 1, effectiveMult: 1, baseChancePct: 0.0004, effectiveChancePct: 0.0004, baseOneInN: 250000, effectiveOneInN: 250000 }
        }
      ];
      mockExcitingConfig = {
        wellRolled: { enabled: false, minItemLevel: 68, applyEquipment: true, applyJewels: true, applyFlasks: false, applyMagic: false, applyRare: true, rerollCount: 1, cutBottomTiersPct: 0 },
        specialMods: {
          fractured: { enabled: false, chanceOneIn: 100, minItemLevel: 68, allowMagic: false, allowRare: true, count: 1 },
          alva: { enabled: false, chanceOneIn: 100, minItemLevel: 68, allowMagic: false, allowRare: true },
          veiled: { enabled: false, chanceOneIn: 100, minItemLevel: 68, allowMagic: false, allowRare: true },
          delve: { enabled: false, chanceOneIn: 100, minItemLevel: 68, allowMagic: false, allowRare: true }
        },
        implicits: { enabled: false, chanceOne: 500, chanceTwo: 25000, chanceThree: 250000, mode: 'thematic', rarityWeights: true, allowMagic: true, allowRare: true, allowUnique: true, blacklist: [] },
        empowered: { enabled: false, chanceOneIn: 300, minPct: 15, maxPct: 75, allowMagic: true, allowRare: true, allowUnique: true },
        extraFractured: { enabled: false, chanceOneIn: 1000, allowMagic: true, allowRare: true, allowUnique: true, influencedMods: true },
        presentation: { markSynthesised: true, announceChat: true },
        scaling: { monsterMultipliers: {}, rareAffixBonusPct: 0, chestMultiplier: 1, strongboxMultiplier: 1.5, leagueDropMultiplier: 1.25, scaleWellRolledWithDifficulty: true }
      };
      mockGambaConfig = {
        chance: { baseUniqueChancePct: 0.4, useLootWeights: false, rareUniques: { maxBaseWeight: 0.02, multiplier: 1 } },
        ancient: { useLootWeights: false, rareUniques: { maxBaseWeight: 0.02, multiplier: 1 } },
        voidborn: { enabled: false, rareUniques: { maxBaseWeight: 0.05, multiplier: 1 } },
        stackedDeck: { enabled: false, useLootWeights: false, rareCards: { maxBaseWeight: 100, multiplier: 1 } },
        valdo: { enabled: false, useLootWeights: false, mapModsMin: 4, mapModsMax: 7, voidMapChancePct: 25, foilOverride: 0, rareRewards: { maxBaseWeight: 0.05, multiplier: 1 } }
      };
      mockAfflictionConfig = {
        enabled: false, enableTWWT: true, twwtDropWeight: 0.0605, twwtDropChance: 0.02, twwtMinAreaLevel: 80,
        enableCharms: true, charmDropRate: 0.001, charmMinAreaLevel: 68, charmTwoModifiers: true, excludeInertModifiers: true,
        huntress: true, wildwoodCommand: false, forestTrials: true, forestOverride: true, forestCampaign: false, forestMinLevel: 68, forestChancePct: 25, globalCharms: true, forestCharmChancePct: 25
      };
      mockCadiroConfig = {
        cadiroEnabled: false, mapSpawnChancePct: 25, offersPerSpawn: 1, spawnGuards: true,
        perandusGoldChestsEnabled: false, goldChestsMin: 1, goldChestsMax: 3, goldChestDropMultiplier: 1,
        priceMultiplier: 1, categoryWeightFated: 35, categoryWeightRegularUnique: 45, categoryWeightCurrency: 20,
        tierWeights: { T0: 1.5, T1: 6, T2: 18, T3: 32, T4: 28, T5: 14.5 },
        tierGoldPrices: { T0: 250000, T1: 85000, T2: 30000, T3: 12000, T4: 5000, T5: 2500 },
        fatedUniquesEnabled: false, fatedItemOverrides: {}
      };
      mockFastCampaignConfig = { enabled: false, experience: 5, speed: 50 };
      mockCraftingConfig = {
        vaal: { enabled: false, applyToCorruptedDrops: false, equipment: { noChange: 25, whiteSockets: 25, implicit: 25, brickRare: 25 }, jewels: { noChange: 25, implicit: 25, brickRare: 25, vaalUnique: 25 }, gems: { noChange: 25, levelChange: 25, qualityChange: 25, vaalGem: 25, levelUpChancePct: 50, qualityUpChancePct: 50 }, doubleCorrupt: { twoImplicits: 25, allWhiteSockets: 25, influencedRare: 25, destroy: 25 }, injectedMods: [], poolOverrides: [] },
        synthesis: { enabled: false, minAreaLevel: 68, allowOnUniques: false, uniqueChancePct: 1, keepRegularAffixes: true, allowSynthRerollCommand: true, rerollCurrencyId: 'Chaos Orb', rerollCurrencyCost: 5, sources: { normalMobPct: 0.05, magicMobPct: 0.15, rareMobPct: 0.6, uniqueMobPct: 2, mapBossPct: 5, synthesisBossPct: 100, chestPct: 0.25, strongboxPct: 1.5 }, weight1Implicit: 70, weight2Implicits: 25, weight3Implicits: 5, injectedMods: [], poolOverrides: [] },
        pools: { enabled: false, influenceWeightMultiplier: 1, delveWeightMultiplier: 1, highTierWeightMultiplier: 1, highTierMinLevel: 72, rules: [] },
        bench: { enabled: false, unlockAllRecipes: false, rollMultiplier: 1, modOverrides: [] }
      };
      mockIdolConfig = {
        enabled: false, enableAtlasTree: true, faustusGambleEnabled: true, enableUniqueIdols: true, dropOnlyInNightmareMaps: false, minDropAreaLevel: 68, dropRate: 0.2, uniqueDropChance: 0.005, globalRollScalePct: 100,
        mapScaling: { enabled: false, mode: 'mods', freeThreshold: 0, exponent: 0.7, uniqueModWeight: 4, w1x1: 1, w2Cell: 1.6, w3Cell: 2.1, w2x2: 2.5, uniqueSizeBonus: 1.5, baseLifePct: 0, baseDamagePct: 0, baseSpeedPct: 0, baseExtraValue: 0, perUnitLifePct: 0, perUnitDamagePct: 0, perUnitSpeedPct: 0, perUnitExtraValue: 0, extraStat: 'none' }
      };
      mockLeaguesConfig = { enabled: false, applyToNonAtlasMaps: false, values: {}, customMapStats: [] };
      mockDifficultyConfig = {
        monsters: { enabled: false, globalHpMultiplier: 1, globalDamageMultiplier: 1, globalSpeedPct: 0, globalCritChancePct: 0, globalCritMultiPct: 0, physAsExtraFirePct: 0, physAsExtraColdPct: 0, physAsExtraLightningPct: 0, physAsExtraChaosPct: 0, mapExtraProjectiles: 0, showInMapOverlay: true, playerPenalties: { allEleResPenaltyPct: 0, chaosResPenaltyPct: 0, damageTakenPlusPct: 0, recoveryRateMinusPct: 0 }, profiles: {}, density: {}, areaLevelRules: [], bossOverrides: {}, leagueMechanics: {} },
        campaign: { actsXpMultiplier: 1, actsLootMultiplier: 1, actsMonsterHpMultiplier: 1, actsDeathPenaltyPct: 0, mapsDeathPenaltyPct: 10, startLevel: 1, startRefundPoints: 0, bonusPassivesPerQuest: 0, flatBonusPassives: 0, flatBonusRefunds: 0, flatBonusAtlas: 0, atlasObjBonusPct: 0 },
        paragon: { enabled: false, maxLevel: 120, baseXp: 1000000, growthFactor: 1.25, passivesPerLevel: 1, flatLifePerLevel: 10, allAttributesPerLevel: 2, iiqPctPerLevel: 1, announceLevelUp: true }
      };
      mockAwakenedConfig = { dropsEnabled: false, atlas10BossChancePct: 12, endgameInvitationChancePct: 25, normalMavenChancePct: 50, uberMavenChancePct: 75, exceptionalUberMavenChancePct: 8, exceptionalNormalMavenChancePct: 2, exceptionalAllowNormalMaven: false, regularAtlasBossesEnabled: false, regularAtlasBossChancePct: 1.5, gems: {} };
      mockLadderConfig = { enabled: true, autoSnapshotsEnabled: false, leagueStartUtc: '', maxManualSnapshots: 20, snapshotMilestonesHours: [], hideAccounts: [] };
      mockLabOrbConfig = { enabled: false, allowHelmet: true, allowGloves: true, allowBoots: true, allowBelt: true, allowCorrupted: false, tierMode: 'eternal', preventRepeatCurrentEnchant: true, equippedSkillBiasMultiplier: 1, dropFromLabBosses: true, labBossDropChancePct: 100, dropFromLabChests: true, labChestDropChancePct: 20, globalDropChancePct: 0, announceRollInChat: true };
    };
    resetStatefulMocks();
    const requestCounts = new Map();
    const treeCalls = [];
    let checkingTrees = true;
    let inNavigationSuite = false;
    const hits = path => requestCounts.get(path) || 0;
    let useRealLootConfig = false;
    let useRealUniquesApi = false;
    let useRealDifficultyApi = false;
    const respondJson = (requestId, payload, status = 200) => send('Fetch.fulfillRequest', {
      requestId,
      responseCode: status,
      body: Buffer.from(JSON.stringify(payload)).toString('base64'),
      responseHeaders: [{ name: 'Content-Type', value: 'application/json; charset=utf-8' }]
    });

    let pageLoaded;
    ws.onmessage = async event => {
      const msg = JSON.parse(event.data);
      const { id, method, params: p, result, error } = msg;
      if (id) {
        pending.get(id)?.(result, error);
        pending.delete(id);
        return;
      }
      if (method === 'Page.loadEventFired') pageLoaded?.();
      if (method === 'Fetch.requestPaused') {
        const url = new URL(p.request.url);
        try {
          if (url.hostname !== 'localhost' || !['7075', '7076'].includes(url.port)) {
            errors.push('Blocked external or unexpected host: ' + p.request.url);
            await send('Fetch.failRequest', { requestId: p.requestId, errorReason: 'Failed' });
            return;
          }
          const guest = url.port === '7076' || p.request.headers.Referer?.startsWith('http://localhost:7076/');
          if (guest && (checkingTrees || url.pathname.startsWith('/api/trees/')) &&
              (p.request.method !== 'GET' || url.pathname === '/api/trees/stats/search'))
            errors.push('Guest mutation or stat search: ' + url);
          const countKey = url.pathname === '/api/portal/patchnotes' && url.searchParams.get('format') === 'version'
            ? url.pathname + '?format=version' : url.pathname;
          requestCounts.set(countKey, hits(countKey) + 1);
          url.hostname = '127.0.0.2';
          url.port = String(basePort + Number(url.port) - 7075);
          // The isolated navigation fixture has no live account database.
          if ((inNavigationSuite || process.env.BS_NAV_BROWSER === '1') && !guest && p.request.method === 'GET' && url.pathname === '/api/access/stash/meta') {
            await respondJson(p.requestId, { ok: true, accounts: [], knownLeagues: [], tabTypes: [], colorPresets: [] });
            return;
          }
          if (!guest && url.pathname === '/api/gamba/price-level') {
            if (p.request.method === 'POST') {
              const body = JSON.parse(p.request.postData || '{}');
              assert.equal(typeof body.priceByCharacterLevel, 'boolean', 'Gamble level switch requires a boolean');
              mockGambaConfig.priceByCharacterLevel = body.priceByCharacterLevel;
              savedPosts.push({ path: url.pathname, body });
            }
            await respondJson(p.requestId, { ok: true, priceByCharacterLevel: !!mockGambaConfig.priceByCharacterLevel });
            return;
          }
          if (url.pathname === '/api/gamba/config') {
            await respondJson(p.requestId, {
              defaultChancePct: 0.4, poolWeightCap: 0.406, ancientMinLevel: 40,
              config: mockGambaConfig
            });
            return;
          }
          if (url.pathname === '/api/gamba/save') {
            mockGambaConfig = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body: mockGambaConfig });
            await respondJson(p.requestId, { ok: true, config: mockGambaConfig });
            return;
          }
          if (url.pathname === '/api/gamba/sim-options') {
            await respondJson(p.requestId, {
              chanceBases: [{ baseTypeId: 'HeavyBelt', baseName: 'Heavy Belt', itemClass: 'Belt', uniqueNames: ['Mageblood'] }],
              ancientGroups: [{ groupKey: 'Belt|2x1', itemClass: 'Belt', width: 2, height: 1, uniqueCount: 15 }],
              ancientNames: ['Mageblood', 'Headhunter'],
              voidbornNames: ['Mageblood'],
              stackedCards: [{ id: 'Card1', name: 'The Apothecary' }],
              valdoNames: ['Mageblood', 'Forbidden Flame']
            });
            return;
          }
          if (url.pathname === '/api/gamba/tier-preview') {
            const empty = { count: 2, samples: ['Mageblood', 'Headhunter'] };
            await respondJson(p.requestId, { chance: empty, ancient: empty, voidborn: empty, stacked: { count: 1, samples: ['The Apothecary'] }, valdo: empty });
            return;
          }
          if (url.pathname === '/api/gamba/catalog') {
            const sub = url.searchParams.get('sub') || 'chance';
            const items = sub === 'stacked' ? gambaMockCards : sub === 'valdo_mod' ? gambaMockValdoMods : gambaMockItems;
            await respondJson(p.requestId, { sub, total: items.length, items });
            return;
          }
          if (url.pathname === '/api/gamba/item/save') {
            const body = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body });
            const arr = body.sub === 'stacked' ? gambaMockCards : body.sub === 'valdo_mod' ? gambaMockValdoMods : gambaMockItems;
            const found = arr.find(x => x.key === body.key);
            if (found) {
              found.factor = Number(body.factor);
              found.modified = Math.abs(found.factor - 1) > 1e-6;
              found.effectiveWeight = Number((found.baseWeight * found.factor).toFixed(4));
            }
            await respondJson(p.requestId, { ok: true });
            return;
          }
          if (!useRealUniquesApi && url.pathname === '/api/uniques') {
            await respondJson(p.requestId, {
              version: 1, modifiedCount: 0, uniqueModifiedCount: 0,
              uniques: gambaMockItems.map(u => ({
                iconArt: 'Art/2DItems/Belts/BeltUnique1',
                key: u.key, name: u.name, baseName: 'Heavy Belt', itemClass: 'Belt', category: 'jewellery', defaultRequiredLevel: 44, modified: false
              }))
            });
            return;
          }
          if ((!useRealUniquesApi || url.searchParams.get('key') === 'UniqueItem1') && url.pathname === '/api/unique') {
            const key = url.searchParams.get('key') || 'UniqueItem1';
            const found = gambaMockItems.find(u => u.key === key) || gambaMockItems[0];
            await respondJson(p.requestId, {
              unique: {
                key: found.key, name: found.name, baseTypeId: 'HeavyBelt', baseName: 'Heavy Belt',
                itemClass: 'Belts', category: 'jewellery', defaultRequiredLevel: 44, modified: false
              },
              requiredLevel: null, implicits: [], explicits: [], addedImplicits: [], addedExplicits: []
            });
            return;
          }
          if (!useRealUniquesApi && url.pathname === '/api/unique/save') {
            const body = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body });
            const key = body.key || 'UniqueItem1';
            const found = gambaMockItems.find(u => u.key === key) || gambaMockItems[0];
            await respondJson(p.requestId, {
              ok: true, modified: true, modifiedCount: 0, uniqueModifiedCount: 1,
              detail: {
                unique: {
                  key: found.key, name: found.name, baseTypeId: 'HeavyBelt', baseName: 'Heavy Belt',
                  itemClass: 'Belts', category: 'jewellery', defaultRequiredLevel: 44, modified: true
                },
                requiredLevel: body.override?.requiredLevel ?? null, implicits: [], explicits: [], addedImplicits: [], addedExplicits: []
              }
            });
            return;
          }
          if (url.pathname === '/api/builder/catalog') {
            await respondJson(p.requestId, {
              catalog: {
                bases: [
                  { id: 'Metadata/Items/Belts/Belt3', name: 'Heavy Belt', class: 'Belts', dropLevel: 8, quality: false, sockets: 0 },
                  { id: 'Metadata/Items/Rings/Ring5', name: 'Amethyst Ring', class: 'Rings', dropLevel: 30, quality: false, sockets: 0 },
                  { id: 'Metadata/Items/Armours/BodyArmours/BodyInt16', name: 'Vaal Regalia', class: 'Body Armour', dropLevel: 68, quality: true, sockets: 6 },
                  { id: 'Metadata/Items/Maps/MapTier11_3', name: 'Academy Map', class: 'Maps', dropLevel: 76, quality: true, sockets: 0 },
                  { id: 'Metadata/Items/Maps/Map2Tier11_3', name: 'Academy Map', class: 'Maps', dropLevel: 78, quality: true, sockets: 0 },
                  { id: 'Metadata/Items/Maps/MapAtlasAcademy', name: 'Academy Map', class: 'Maps', dropLevel: 71, quality: true, sockets: 0 },
                  { id: 'Metadata/Items/Maps/MapWorldsAcademy', name: 'Academy Map', class: 'Maps', dropLevel: 73, quality: true, sockets: 0 },
                  { id:'SingleMap', name:'Low Map', class:'Map', dropLevel:69 },
                  ...Array.from({length: 1800}, (_,i) => ({id:'wand'+i, name:'Test Wand '+i, class:'Wand', dropLevel:1}))
                ],
                uniques: [{ key: 'UniqueItem1', name: 'Mageblood', base: 'Metadata/Items/Belts/Belt3' }],
                library: []
              },
              targets: [{ name: 'SmokeExile', account: 'SmokeHero', online: true }]
            });
            return;
          }
          if (url.pathname === '/api/builder/options') {
            await respondJson(p.requestId, {
              options: [
                { id: 'Life1', name: 'of the Titan', level: 44, kind: 'prefix', family: 'Life', tier: 1, affix: 1, text: '+90 to maximum Life', stats: [{ name: 'base_maximum_life', min: 90, max: 99 }] }
              ],
              initial: []
            });
            return;
          }
          if (url.pathname === '/api/builder/preview') {
            await respondJson(p.requestId, {
              name: 'Goliath Tether',
              lines: [{ section: 'explicit', text: '+95 to maximum Life' }]
            });
            return;
          }
          if (url.pathname === '/api/presets' && url.searchParams.get('scope') === 'all') {
            await respondJson(p.requestId, { scope: 'all', presets: mockAllPresets });
            return;
          }
          if (url.pathname === '/api/presets/save') {
            const body = JSON.parse(p.request.postData || '{}');
            if (body.scope === 'all') {
              const id = `user_all_${++mockPresetSeq}`;
              const created = {
                id, scope: 'all', name: body.name || 'Profile', description: body.description || null,
                builtIn: false, updatedAt: '2026-12-16 18:00'
              };
              mockAllPresets = [created, ...mockAllPresets.filter(x => x.id !== body.overwriteId)];
              await respondJson(p.requestId, { ok: true, preset: created });
              return;
            }
          }
          if (url.pathname === '/api/presets/delete') {
            const body = JSON.parse(p.request.postData || '{}');
            if (mockAllPresets.some(x => x.id === body.id)) {
              mockAllPresets = mockAllPresets.filter(x => x.id !== body.id);
              await respondJson(p.requestId, { ok: true });
              return;
            }
          }
          if (url.pathname === '/api/presets/export') {
            const id = url.searchParams.get('id');
            const found = mockAllPresets.find(x => x.id === id);
            if (found) {
              await respondJson(p.requestId, { ...found, data: { gems: {}, loot: {}, cosmetics: {}, fastCampaign: {} } });
              return;
            }
          }
          if (url.pathname === '/api/affliction/config') {
            await respondJson(p.requestId, { ok: true, originalActive: false, config: mockAfflictionConfig });
            return;
          }
          if (url.pathname === '/api/affliction/save') {
            mockAfflictionConfig = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body: mockAfflictionConfig });
            await respondJson(p.requestId, { ok: true, originalActive: false, config: mockAfflictionConfig });
            return;
          }
          if (url.pathname === '/api/restored/cadiro-fated/config') {
            if (p.request.method === 'POST') {
              const body = JSON.parse(p.request.postData || '{}');
              savedPosts.push({ path: url.pathname, body });
              mockCadiroConfig = { ...mockCadiroConfig, ...body };
            }
            const cfg = mockCadiroConfig;
            await respondJson(p.requestId, {
              ok: true,
              config: cfg,
              categoryChances: { fatedPct: cfg.fatedUniquesEnabled ? 35 : 0, regularUniquePct: 45, currencyPct: 20 },
              tiers: ['T0','T1','T2','T3','T4','T5'].map(t => ({ tier: t, weight: cfg.tierWeights[t], chancePct: 16.6, baseGoldPrice: cfg.tierGoldPrices[t], effectiveGoldPrice: cfg.tierGoldPrices[t], poolCount: 25 })),
              fatedItems: [
                { id: 'asenaths-chant', name: "Asenath's Chant", baseUniqueName: "Asenath's Mark", baseTypeId: 'Metadata/Items/Armours/Helmets/HelmetInt2', baseTypeName: 'Iron Circlet', requiredLevel: 8, defaultWeight: 100, effectiveWeight: 100, effectiveChancePct: 50, defaultGoldPrice: 38000, overrideGoldPrice: null, baseGoldPrice: 38000, effectiveGoldPrice: 38000, enabled: true },
                { id: 'kaoms-way', name: "Kaom's Way", baseUniqueName: "Kaom's Sign", baseTypeId: 'Metadata/Items/Rings/Ring2', baseTypeName: 'Coral Ring', requiredLevel: 1, defaultWeight: 100, effectiveWeight: 100, effectiveChancePct: 50, defaultGoldPrice: 42000, overrideGoldPrice: null, baseGoldPrice: 42000, effectiveGoldPrice: 42000, enabled: true }
              ],
              catalog: { fatedTotalCount: 2, fatedEnabledCount: 2, regularUniqueCount: 150, currencyOfferCount: 17, guardVarietyCount: 6, goldChestTypeCount: 2, cadiroNpcAvailable: true, goldCurrencyAvailable: true }
            });
            return;
          }
          if (url.pathname === '/api/restored/cadiro-fated/reset') {
            mockCadiroConfig = {
              cadiroEnabled: false, mapSpawnChancePct: 25, offersPerSpawn: 1, spawnGuards: true,
              perandusGoldChestsEnabled: false, goldChestsMin: 1, goldChestsMax: 3, goldChestDropMultiplier: 1,
              priceMultiplier: 1, categoryWeightFated: 35, categoryWeightRegularUnique: 45, categoryWeightCurrency: 20,
              tierWeights: { T0: 1.5, T1: 6, T2: 18, T3: 32, T4: 28, T5: 14.5 },
              tierGoldPrices: { T0: 250000, T1: 85000, T2: 30000, T3: 12000, T4: 5000, T5: 2500 },
              fatedUniquesEnabled: false, fatedItemOverrides: {}
            };
            savedPosts.push({ path: url.pathname, body: {} });
            await respondJson(p.requestId, {
              ok: true,
              config: mockCadiroConfig,
              categoryChances: { fatedPct: 0, regularUniquePct: 69.23, currencyPct: 30.77 },
              tiers: ['T0','T1','T2','T3','T4','T5'].map(t => ({ tier: t, weight: 10, chancePct: 16.6, baseGoldPrice: 10000, effectiveGoldPrice: 10000, poolCount: 25 })),
              fatedItems: [],
              catalog: { fatedTotalCount: 0, fatedEnabledCount: 0, regularUniqueCount: 150, currencyOfferCount: 17, guardVarietyCount: 6, goldChestTypeCount: 2, cadiroNpcAvailable: true, goldCurrencyAvailable: true }
            });
            return;
          }
          if (url.pathname === '/api/fastcampaign/config') {
            await respondJson(p.requestId, { ok: true, originalActive: false, config: mockFastCampaignConfig });
            return;
          }
          if (url.pathname === '/api/fastcampaign/save') {
            mockFastCampaignConfig = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body: mockFastCampaignConfig });
            await respondJson(p.requestId, { ok: true, originalActive: false, config: mockFastCampaignConfig });
            return;
          }
          if (!useRealLootConfig && url.pathname === '/api/loot/config') {
            await respondJson(p.requestId, {
              version: 1, lootStamp: 'fixture',
              profileKeys: ['normal', 'magic', 'rare', 'unique', 'map_boss', 'pinnacle_boss', 'uber_boss', 'rogue_exile', 'essence', 'tormented', 'league'],
              counts: { currency: 3, card: 2, scarab: 2, unique: 2 },
              config: mockLootConfig
            });
            return;
          }
          if (url.pathname === '/api/loot/save') {
            const incoming = JSON.parse(p.request.postData || '{}');
            assert.equal(incoming.lootStamp, 'fixture');
            assert(incoming.commitId && Array.isArray(incoming.bosses), 'Loot editor sends one versioned batch');
            incoming.items.forEach(mockItemWrite);
            incoming.uniques.forEach(mockUniqueWrite);
            // Dedicated QoL sections have independent save buttons.
            mockLootConfig = {
              ...incoming.config,
              fullStackDrops: mockLootConfig.fullStackDrops,
              antiClutter: mockLootConfig.antiClutter,
              smartIdentify: mockLootConfig.smartIdentify
            };
            savedPosts.push({ path: url.pathname, body: incoming });
            await respondJson(p.requestId, { ok: true, version: 2, lootStamp: 'fixture', commitId: incoming.commitId, config: mockLootConfig });
            return;
          }
          if (url.pathname === '/api/loot/smartid/save') {
            const body = JSON.parse(p.request.postData || '{}');
            mockLootConfig.smartIdentify = body;
            savedPosts.push({ path: url.pathname, body });
            await respondJson(p.requestId, { ok: true, smartIdentify: body });
            return;
          }
          if (url.pathname === '/api/loot/anticlutter/save') {
            const body = JSON.parse(p.request.postData || '{}');
            mockLootConfig.antiClutter = body;
            savedPosts.push({ path: url.pathname, body });
            await respondJson(p.requestId, { ok: true, antiClutter: body });
            return;
          }
          if (url.pathname === '/api/loot/fullstack/save') {
            const body = JSON.parse(p.request.postData || '{}');
            mockLootConfig.fullStackDrops = body;
            savedPosts.push({ path: url.pathname, body });
            await respondJson(p.requestId, { ok: true, fullStackDrops: body });
            return;
          }
          if (url.pathname === '/api/crafting/lab-orb/config') {
            if (p.request.method === 'POST') {
              const body = JSON.parse(p.request.postData || '{}');
              mockLabOrbConfig = { ...mockLabOrbConfig, ...body };
              savedPosts.push({ path: url.pathname, body: mockLabOrbConfig, skipRevision: p.request.headers['X-BS-Skip-Revision'] || p.request.headers['x-bs-skip-revision'] || '' });
            }
            await respondJson(p.requestId, {
              ok: true,
              config: mockLabOrbConfig,
              catalog: {
                totalEnchants: 3, baseTypeExists: true,
                slots: [{ slot: 'helmet', total: 2, normal: 0, cruel: 0, merciless: 1, eternal: 1 }, { slot: 'boots', total: 1, normal: 0, cruel: 0, merciless: 0, eternal: 1 }]
              }
            });
            return;
          }
          if (url.pathname === '/api/crafting/lab-orb/pool') {
            savedPosts.push({ path: url.pathname, slot: url.searchParams.get('slot') || '', q: url.searchParams.get('q') || '' });
            if (failNextLabOrbPool503) {
              await send('Fetch.fulfillRequest', {
                requestId: p.requestId,
                responseCode: 503,
                body: Buffer.from(JSON.stringify({ ok: false, error: 'Temporary pool outage' })).toString('base64'),
                responseHeaders: [{ name: 'Content-Type', value: 'application/json; charset=utf-8' }]
              });
              return;
            }
            const slot = url.searchParams.get('slot') || 'helmet';
            const q = (url.searchParams.get('q') || '').trim().toLowerCase();
            const allItems = [
              { modId: 'EnchantmentLightningArrow1', description: 'Lightning Arrow fires 2 additional Arrows', skillDisplayName: 'Lightning Arrow', slotKey: 'helmet', tier: 'eternal', level: 75, weight: 100 },
              { modId: 'EnchantmentMovementSpeed2', description: '10% increased Movement Speed if you have not been Hit Recently', skillDisplayName: '', slotKey: 'boots', tier: 'eternal', level: 75, weight: 100 }
            ].filter(it => (slot === 'all' || it.slotKey === slot) && (!q || it.description.toLowerCase().includes(q)));
            await respondJson(p.requestId, { ok: true, total: allItems.length, items: allItems });
            return;
          }
          if (url.pathname === '/api/portal/summary' && failNextPortalSummary503) {
            await send('Fetch.fulfillRequest', {
              requestId: p.requestId,
              responseCode: 503,
              body: Buffer.from(JSON.stringify({ ok: false, error: 'Temporary summary outage' })).toString('base64'),
              responseHeaders: [{ name: 'Content-Type', value: 'application/json; charset=utf-8' }]
            });
            return;
          }
          if (url.pathname === '/api/loot/item/save') {
            const body = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body });
            mockItemWrite(body);
            await respondJson(p.requestId, { ok: true, id: body.id, factor: Number(body.factor), modified: Math.abs(Number(body.factor) - 1) > 1e-6 });
            return;
          }
          if (url.pathname === '/api/loot/unique/save') {
            const body = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body });
            const u = mockUniqueWrite(body);
            await respondJson(p.requestId, { ok: true, key: body.key, modified: u?.modified ?? false, weights: u?.weights });
            return;
          }
          if (url.pathname === '/api/loot/tier-preview') {
            await respondJson(p.requestId, {
              currency: { count: 2, samples: ['Mirror of Kalandra', 'Divine Orb'] },
              card: { count: 1, samples: ['The Apothecary'] },
              scarab: { count: 1, samples: ['Horned Scarab of Awakening'] },
              unique: { count: 2, samples: ['Mageblood', 'Headhunter'] }
            });
            return;
          }
          if (url.pathname === '/api/loot/catalog') {
            const cat = url.searchParams.get('cat') || 'currency';
            const modItems = Object.values(mockLootItems).flat().filter(x => x.modified).length;
            const modUniq = mockLootUniques.filter(x => x.modified).length;
            if (cat === 'unique') {
              await respondJson(p.requestId, {
                category: 'unique', areaLevel: 83, total: mockLootUniques.length, summary: { modifiedItems: modItems, modifiedUniques: modUniq },
                items: mockLootUniques
              });
              return;
            }
            const list = mockLootItems[cat] || mockLootItems.currency;
            await respondJson(p.requestId, { category: cat, areaLevel: 83, total: list.length, items: list, summary: { modifiedItems: modItems, modifiedUniques: modUniq } });
            return;
          }
          if (url.pathname === '/api/exciting/config') {
            await respondJson(p.requestId, { version: 1, config: mockExcitingConfig });
            return;
          }
          if (url.pathname === '/api/exciting/save') {
            mockExcitingConfig = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body: mockExcitingConfig });
            await respondJson(p.requestId, { ok: true, version: 2, config: mockExcitingConfig });
            return;
          }
          if (url.pathname === '/api/crafting/state') {
            await respondJson(p.requestId, { config: mockCraftingConfig, summary: {}, targetCategories: [{ id: 'jewel', labelRu: 'Самоцвет', labelEn: 'Jewel' }] });
            return;
          }
          if (url.pathname === '/api/crafting/save') {
            mockCraftingConfig = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body: mockCraftingConfig, skipRevision: p.request.headers['X-BS-Skip-Revision'] || p.request.headers['x-bs-skip-revision'] || '' });
            await respondJson(p.requestId, { ok: true, config: mockCraftingConfig, summary: {}, targetCategories: [{ id: 'jewel', labelRu: 'Самоцвет', labelEn: 'Jewel' }] });
            return;
          }
          if (!guest && url.pathname === '/api/v14/inspect/targets') {
            await respondJson(p.requestId,{ok:true,rows:[0,1].map(i => ({account:'FixtureOwner'+i, league:'Standard',token:'fixture'+i}))});
            return;
          }
          if (!guest && ['/api/v14/trade','/api/v14/inspect'].includes(url.pathname)) {
            const delayed = url.searchParams.get('token') === 'fixture1';
            if (delayed) await wait(180);
            const name = delayed ? 'Next Orb' : 'Sample Orb';
            await respondJson(p.requestId,{ok:true,page:1,total:1,source:'saved',tab:0,tabs:[{index:0,name:'Personal',type:0}],
              guild:{manage:'unknown'},rows:url.pathname.endsWith('trade')
                ? [{tab:0,base:name,amount:2,priceLabel:'Gold',origin:'item',status:'priced'}]
                : [{x:2,y:3,w:2,h:3,name,stack:2}]});
            return;
          }
          if (guest && url.pathname === '/api/portal/v14/economy') {
            await respondJson(p.requestId,{ok:true,page:1,total:1,rows:[{hour:'2026-01-01T00:00:00Z',label:'Chaos Orb',picked:12}]});
            return;
          }
          if (url.pathname === '/api/v14/recombinator/catalog') {
            const isEn = url.searchParams.get('lang') === 'en';
            await respondJson(p.requestId, {
              ok: true,
              available: true,
              revision: 1,
              bases: [
                { index: 0, name: 'Rusted Sword', className: 'One Hand Sword', classGroup: 'One Hand Sword', maxPrefix: 3, maxSuffix: 3 },
                { index: 1, name: 'Iron Hat', className: 'Helmet', classGroup: 'Helmet', maxPrefix: 3, maxSuffix: 3 },
              ],
              mods: [
                { index: 0, label: isEn ? 'Prefix (1): +10 Life' : 'Префикс (1): +10 к здоровью', genType: 1, level: 1, families: [1], baseIndices: [0, 1] },
                { index: 1, label: isEn ? 'Suffix (1): +10 Strength' : 'Суффикс (1): +10 к силе', genType: 2, level: 1, families: [2], baseIndices: [0, 1] },
              ],
            });
            return;
          }
          if (url.pathname === '/api/v14/recombinator') {
            const aRaw = url.searchParams.get('a') || 'p:';
            const bRaw = url.searchParams.get('b') || 'p:';
            const evalSide = (side, raw) => {
              if (raw.startsWith('u:')) return { side, mode: 'unpredictable', valid: true, gold: 1000, dust: 500, chanceBps: null, reason: null };
              const count = raw.length > 2 ? raw.slice(2).split(',').filter(Boolean).length : 0;
              if (count === 0) return { side, mode: 'predictable', valid: false, gold: 1200, dust: 0, chanceBps: 0, reason: 'Select at least one modifier' };
              return { side, mode: 'predictable', valid: true, gold: 1200, dust: count === 1 ? 300 : 750, chanceBps: count === 1 ? 7200 : 4100, reason: null };
            };
            const rowA = evalSide('A', aRaw);
            const rowB = evalSide('B', bRaw);
            const deltaGold = (rowA.gold != null && rowB.gold != null) ? rowB.gold - rowA.gold : null;
            const deltaDust = (rowA.dust != null && rowB.dust != null) ? rowB.dust - rowA.dust : null;
            const deltaChance = (rowA.valid && rowB.valid && rowA.chanceBps != null && rowB.chanceBps != null) ? rowB.chanceBps - rowA.chanceBps : null;
            await respondJson(p.requestId, {
              ok: true, revision: 1,
              pair: { compatible: true, base0: 'Rusted Sword', base1: 'Rusted Sword', ilvl0: 84, ilvl1: 84 },
              rows: [rowA, rowB],
              delta: { gold: deltaGold, dust: deltaDust, chanceBps: deltaChance },
              total: 2, page: 1,
            });
            return;
          }
          if (url.pathname === '/api/crafting/mods/search') {
            await respondJson(p.requestId, { total: 0, items: [] });
            return;
          }
          if (!useRealDifficultyApi && url.pathname === '/api/difficulty/state') {
            await respondJson(p.requestId, { ok: true, scopedSave: true, config: mockDifficultyConfig, categories: [], areaLevelPresets: [], bossCategories: [], bossCatalogTotal: 0, configuredBossesMeta: {}, leagueMechanicsMeta: [], quickPresets: [] });
            return;
          }
          if (!useRealDifficultyApi && url.pathname === '/api/difficulty/bosses/search') {
            await respondJson(p.requestId, { ok: true, total: 0, bosses: [] });
            return;
          }
          if (!useRealDifficultyApi && url.pathname === '/api/difficulty/save') {
            const scope = url.searchParams.get('scope') || 'all';
            const body = JSON.parse(p.request.postData || '{}');
            if (scope !== 'campaign' && body.monsters) mockDifficultyConfig.monsters = body.monsters;
            if (scope !== 'difficulty' && body.campaign) mockDifficultyConfig.campaign = body.campaign;
            if (scope !== 'difficulty' && body.paragon) mockDifficultyConfig.paragon = body.paragon;
            savedPosts.push({ path: url.pathname + '?scope=' + scope, body });
            await respondJson(p.requestId, { ok: true, state: { ok: true, scopedSave: true, config: mockDifficultyConfig, categories: [], areaLevelPresets: [], bossCategories: [], bossCatalogTotal: 0, configuredBossesMeta: {}, leagueMechanicsMeta: [], quickPresets: [] } });
            return;
          }
          if (url.pathname === '/api/idols/catalog') {
            await respondJson(p.requestId, { config: mockIdolConfig, mods: [], uniqueIdols: [] });
            return;
          }
          if (url.pathname === '/api/idols/config') {
            mockIdolConfig = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body: mockIdolConfig });
            await respondJson(p.requestId, { ok: true, catalog: { config: mockIdolConfig, mods: [], uniqueIdols: [] } });
            return;
          }
          if (url.pathname === '/api/awakened') {
            await respondJson(p.requestId, { awakenedDropsEnabled: mockAwakenedConfig.dropsEnabled, config: mockAwakenedConfig, gems: [] });
            return;
          }
          if (url.pathname === '/api/awakened/save') {
            mockAwakenedConfig = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body: mockAwakenedConfig });
            await respondJson(p.requestId, { ok: true, config: mockAwakenedConfig });
            return;
          }
          if (url.pathname === '/api/ladder/save') {
            mockLadderConfig = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body: mockLadderConfig });
            await respondJson(p.requestId, { ok: true, state: { enabled: mockLadderConfig.enabled, config: mockLadderConfig, accounts: ['SmokeHero'], leagues: ['Standard'], snapshotGroups: [], totalCharacters: 1, onlineCount: 1, topPreview: [] } });
            return;
          }
          if (url.pathname === '/api/leagues/save') {
            mockLeaguesConfig = JSON.parse(p.request.postData || '{}');
            savedPosts.push({ path: url.pathname, body: mockLeaguesConfig, skipRevision: p.request.headers['X-BS-Skip-Revision'] || p.request.headers['x-bs-skip-revision'] || '' });
            await respondJson(p.requestId, { ok: true, state: { config: mockLeaguesConfig, groups: [], params: [] } });
            return;
          }
          if (url.pathname === '/api/console/meta') {
            await respondJson(p.requestId, { selectedPlayer: null, onlinePlayers: [], commands: [] });
            return;
          }
          if (url.pathname === '/api/loot/simulate') {
            await respondJson(p.requestId, {
              ok: true, version: 1, seed: 424242, rolls: 50, source: 'rare',
              afflictionExternal: false, draft: false,
              effective: { quantity: 1, rarity: 1, iir: 0, smart: 1, smartEnabled: false, danger: 1, maps: 1, cards: 1, scarabs: 1, gold: 1, penalty: 1 },
              summary: { stacks: 12, hits: 10, currency: 5, gold: 250, uniques: 1, enhanced: 1, cards: 1, scarabs: 1, maps: 1, gems: 1, rares: 2, idols: 0, charms: 0, twwt: 0 },
              items: [
                { name: 'Mageblood', baseName: 'Heavy Belt', kind: 'unique', rarity: 'Unique', level: 83, effects: '', corrupted: false, count: 1, units: 1 },
                { name: 'Divine Orb', baseName: '', kind: 'currency', rarity: 'Currency', level: 83, effects: '', corrupted: false, count: 1, units: 1 },
                { name: 'Vaal Regalia', baseName: '', kind: 'equipment', rarity: 'Rare', level: 83, effects: 'Well-Rolled', corrupted: false, count: 2, units: 2 }
              ]
            });
            return;
          }
          if (url.pathname.startsWith('/api/v14/') && p.request.method === 'POST') {
            const slug = url.pathname.slice('/api/v14/'.length);
            writes.set(slug, (writes.get(slug) || 0) + 1);
          }
          const hdrs = {};
          if (p.request.headers) {
            for (const [k, v] of Object.entries(p.request.headers)) {
              if (!/^host$/i.test(k)) hdrs[k] = v;
            }
          }
          const res = await fetch(url, {
            method: p.request.method,
            headers: hdrs,
            body: p.request.method === 'GET' || p.request.method === 'HEAD' ? undefined : p.request.postData
          });
          if (url.pathname === '/api/portal/icon' && res.status === 404) {
            await send('Fetch.fulfillRequest', {
              requestId: p.requestId,
              responseCode: 200,
              body: TRANSPARENT_PNG_B64,
              responseHeaders: [{ name: 'Content-Type', value: 'image/png' }]
            });
            return;
          }
          const bytes = Buffer.from(await res.arrayBuffer());
          if (url.pathname.startsWith('/api/trees/')) {
            const data = JSON.parse(bytes);
            if (res.status !== 200 || !data.ok) errors.push('Tree response: ' + res.status + ' ' + url);
            treeCalls.push({ path: url.pathname, config: data.config });
          }
          const body = bytes.toString('base64');
          await send('Fetch.fulfillRequest', {
            requestId: p.requestId,
            responseCode: res.status,
            body,
            responseHeaders: [{ name: 'Content-Type', value: res.headers.get('content-type') || 'text/plain; charset=utf-8' }]
          });
        } catch (e) {
          if (/Invalid InterceptionId/i.test(String(e?.message || e))) return;
          errors.push('Fetch proxy error: ' + url.pathname + ' ' + String(e));
          await send('Fetch.failRequest', { requestId: p.requestId, errorReason: 'Failed' }).catch(() => {});
        }
        return;
      }
      if (method === 'Network.loadingFailed' && p.canceled) canceled.add(p.requestId);
      if (method === 'Network.loadingFailed' && !p.canceled) errors.push('NetworkFailed: ' + p.errorText);
      if (method === 'Runtime.exceptionThrown') errors.push('JSException: ' + (p.exceptionDetails.exception?.description || p.exceptionDetails.text));
      if (method === 'Runtime.consoleAPICalled' && p.type === 'error') errors.push('ConsoleError: ' + (p.args?.[0]?.value || 'error'));
      if (method === 'Network.responseReceived' && p.response.status >= 400 &&
          (!allowExpected503Url || p.response.status !== 503 || !p.response.url.includes(allowExpected503Url))) {
        errors.push('HTTP_' + p.response.status + ' ' + p.response.url);
      }
      if (method === 'Network.requestWillBeSent' && /^https?:/.test(p.request.url) && new URL(p.request.url).hostname !== 'localhost') {
        errors.push('ExternalURL: ' + p.request.url);
      }
    };

    send = (method, params = {}) => new Promise((resolve, reject) => {
      pending.set(++seq, (value, err) => err ? reject(Error(err.message)) : resolve(value));
      ws.send(JSON.stringify({ id: seq, method, params }));
    });

    for (const domain of ['Page', 'Runtime', 'Network']) await send(domain + '.enable');
    await send('Fetch.enable', { patterns: [{ urlPattern: 'http*' }] });

    const js = async expression => {
      const r = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
      if (r.exceptionDetails) throw Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text);
      return r.result.value;
    };
    const until = async (expression, label = expression) => {
      for (let i = 0; i < 100; i++) {
        if (await js(expression)) return;
        await wait(80);
      }
      const snap = await js(`document.body ? document.body.innerText.slice(0, 260) : ''`).catch(() => '');
      const routes = await send('Page.getNavigationHistory').then(({entries, currentIndex}) =>
        entries.slice(Math.max(0, currentIndex - 4), currentIndex + 4).map(e =>
          (e === entries[currentIndex] ? '*' : '') + new URL(e.url).hash)).catch(() => []);
      throw Error('Timeout waiting for: ' + label + ' | routes: ' + routes.join(' ') + ' | errors: ' + JSON.stringify(errors) + ' | body: ' + snap);
    };
    const click = async selector => {
      if (/^\[data-ptab="(core|challenges|cosmetics|filter|labyrinth|trees|deaths)"\]$/.test(selector))
        await guestDirectory();
      await js(`(() => { const n = document.querySelector(${JSON.stringify(selector)}); if (!n) throw Error('Missing: ' + ${JSON.stringify(selector)}); n.click(); })()`);
    };
    async function discardChanges() {
      await click('#btnUnsavedDiscard');
      await until("document.querySelector('#bsConfirmDialog')?.open === true", 'confirm discard');
      await click('#bsConfirmOk');
      await until("!document.querySelector('#bsConfirmDialog')?.open", 'discard confirmed');
    }
    async function guestDirectory() {
      await until("document.readyState === 'complete' && !!document.querySelector('#pTabs [data-ptab=more]')");
      if (!await js("!!document.querySelector('.pl-directory')")) await click('#pTabs [data-ptab=more]');
      await until("document.querySelectorAll('.pl-directory [data-ptab]').length === 9", 'guest 9 sections');
      assert.deepEqual(await js("[...document.querySelectorAll('.pl-directory [data-ptab]')].map(b=>b.dataset.ptab).sort()"),
        ['challenges', 'core', 'cosmetics', 'deaths', 'filter', 'labyrinth', 'mirage', 'trees', 'uniques']);
    }
    const realMouseClick = async (selector) => {
      const box = await js(`(() => {
        const n = document.querySelector(${JSON.stringify(selector)});
        if (!n) throw Error('Missing: ' + ${JSON.stringify(selector)});
        n.scrollIntoView({ block: 'center', behavior: 'instant' });
        const r = n.getBoundingClientRect();
        const x = r.left + r.width / 2;
        const y = r.top + r.height / 2;
        const hit = document.elementFromPoint(x, y);
        const ok = !!hit && (hit === n || n.contains(hit) || (hit.closest && hit.closest('label') === n.closest('label')));
        return { x, y, ok, hitTag: hit?.tagName, hitId: hit?.id, hitCls: hit?.className, w: r.width, h: r.height };
      })()`);
      assert(box.w > 0 && box.h > 0 && box.ok, `Real click blocked on ${selector}: ` + JSON.stringify(box));
      await send('Input.dispatchMouseEvent', { type: 'mousePressed', x: box.x, y: box.y, button: 'left', clickCount: 1 });
      await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: box.x, y: box.y, button: 'left', clickCount: 1 });
      await wait(80);
    };
    const setVal = (selector, value, eventName = 'input') => js(`(() => { const n = document.querySelector(${JSON.stringify(selector)}); if (!n) throw Error('Missing: ' + ${JSON.stringify(selector)}); n.value = ${JSON.stringify(value)}; n.dispatchEvent(new Event(${JSON.stringify(eventName)}, { bubbles: true })); })()`);

    async function reload(ignoreCache = false) {
      // Page.reload acknowledges the command before the new document exists.
      const loaded = new Promise(resolve => { pageLoaded = resolve; });
      let timer;
      try {
        await send('Page.reload', { ignoreCache });
        await Promise.race([loaded, new Promise((_, reject) => {
          timer = setTimeout(() => reject(Error('Missing load event after reload')), 15000);
        })]);
      } finally {
        clearTimeout(timer);
        pageLoaded = null;
      }
    }
    async function mouseClick(selector) {
      const point = await js(`(() => {
        const button = document.querySelector(${JSON.stringify(selector)});
        button.scrollIntoView({block:'nearest',inline:'nearest',behavior:'instant'});
        const r = button.getBoundingClientRect();
        return {x:r.x+r.width/2, y:r.y+r.height/2};
      })()`);
      for (const type of ['mousePressed','mouseReleased'])
        await send('Input.dispatchMouseEvent', { type, ...point, button:'left', clickCount:1 });
    }
    async function rapidClicks(first, second, target, firstActive = first + '.active') {
      await mouseClick(first);
      assert(await js(`!!document.querySelector(${JSON.stringify(firstActive)})`), 'First tab activated immediately');
      await wait(70);
      await mouseClick(second);
      await wait(350);
      const ok = await js(`!!document.querySelector(${JSON.stringify(target)})`);
      assert(ok, 'Second physical click lost: ' + first + ' -> ' + second);
      console.log('[UI-1]', first, second, ok);
    }
    async function runNavigationSuite() {
      inNavigationSuite = true;
      checkingTrees = false;
      try {
      const ready = "typeof adminRouteActivated !== 'undefined' && adminRouteActivated && document.readyState === 'complete'";
      const paths = ["balance","combat","difficulty","loot","crafting","economy","leagues","content","campaign","cosmetics","players","server"];
      for (const width of [1366,1920]) for (const lang of ['ru','en']) {
        const height = width === 1366 ? 768 : 1080;
        await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
        const { identifier } = await send('Page.addScriptToEvaluateOnNewDocument', {
          source: `bsPreload();
            function bsPreload() {
              localStorage.setItem('bs_lang','${lang}');
              localStorage.setItem('bs_admin_tab','gems');
              localStorage.removeItem('bs_admin_subtabs');
              window.gemFlash = false;
              new MutationObserver(() => {
                if (document.documentElement && !document.documentElement.classList.contains('bs-booting') &&
                    document.querySelector('#groupGems')?.offsetWidth) window.gemFlash = true;
              }).observe(document, {subtree:true, childList:true, attributes:true});
            }`
        });
        const url = 'http://localhost:7075/?check=' + lang + width + '#difficulty/guard';
        await send('Page.navigate', { url });
        await wait(180);
        await until(ready + " && location.hash === '#combat/guard' && document.querySelector('#v1406On')?.offsetWidth");
        await send('Page.removeScriptToEvaluateOnNewDocument', {identifier});
        assert.equal(await js('window.gemFlash'),false);
        await until("[...document.querySelectorAll('#studioHeader .tab-ico')].every(i => i.naturalWidth > 0 && i.src.startsWith(location.origin + '/icons/nav/'))");
        const row = await js(`(() => {
          const hdr = document.querySelector('#studioHeader'), wrap = hdr.querySelector('.tabs');
          const buttons = [...wrap.querySelectorAll('[data-tab]')];
          const rects = buttons.map(b => b.getBoundingClientRect());
          const main = document.querySelector('main').getBoundingClientRect();
          const railCenterX = wrap.getBoundingClientRect().left + wrap.clientLeft + wrap.clientWidth / 2;
          const toolbar = hdr.querySelector('#studioToolbar').getBoundingClientRect();
          const contentCenterX = (main.left + main.right) / 2;
          return {lang:document.documentElement.lang, hasDensity:!!document.querySelector('#densitySwitch') || !!document.body.dataset.density,
            keys:buttons.map(b => b.dataset.tab), labels:buttons.map(b => b.querySelector('.tab-label').textContent),
            icons:buttons.filter(b => b.querySelector('img.tab-ico')?.naturalWidth > 0).length, railCenterX, contentCenterX,
            centerDelta:Math.max(Math.abs((toolbar.left + toolbar.right) / 2 - contentCenterX),
              ...rects.map(r => Math.abs((r.left + r.right) / 2 - railCenterX))),
            width:rects.at(-1).right - rects[0].left, available:wrap.clientWidth, height:hdr.offsetHeight,
            wraps:new Set(rects.map(r => r.left)).size - 1, overflow:wrap.scrollWidth - wrap.clientWidth,
            column:wrap.getAttribute('aria-orientation') === 'vertical' && rects.every((r, i) =>
              r.width > 0 && r.height > 0 && (!i || r.top >= rects[i - 1].bottom)),
            clipped:buttons.filter(b => b.scrollWidth > b.clientWidth).length,
            legacy:document.querySelectorAll('[data-v14-bar],[data-v14-menu],[data-v14-back],[data-v14-covered]').length };
        })()`);
        console.log('[Navigation]', width, lang, JSON.stringify(row));
        assert.deepEqual(row.keys, paths);
        assert(row.lang === lang && !row.hasDensity && row.icons === 12 && row.centerDelta <= 1
          && row.labels.every(t => t && (lang === 'ru' || !/[а-яё]/i.test(t))));
        assert(row.column && !row.wraps && !row.overflow && !row.clipped && !row.legacy && row.height <= 102);
        await click('#btnQuickGuide');
        await until("document.querySelector('#guideModal')?.open === true && document.querySelectorAll('#guideModalBody [data-guide-tab]').length >= 12", 'Quick Start guide modal opens');
        const guideMeta = await js(`(() => {
          const dlg = document.querySelector('#guideModal');
          const tabs = [...new Set([...dlg.querySelectorAll('[data-guide-tab]')].map(b => b.dataset.guideTab))];
          return { tabs, cyr: /[А-Яа-яЁё]/.test(dlg.innerText || ''), legacy: /15 вкл|15 tab|Назад к настройкам|Back to settings/i.test(dlg.innerText || '') };
        })()`);
        assert(paths.every(p => guideMeta.tabs.includes(p)) && !guideMeta.legacy && (lang === 'ru' || !guideMeta.cyr),
          'Quick Start guide must list all 12 tabs without legacy copy or EN Cyrillic: ' + JSON.stringify(guideMeta));
        await click('#btnCloseGuideModal');
        await until("!document.querySelector('#guideModal')?.open", 'Quick Start guide modal closes');
        const stress = await js(`(() => {
          const state = studioChangesState;
          try {
            studioChangesState = { totalCount: 600, tabCounts: { gems: 100, uniques: 200, trees: 300 } };
            renderStudioChangeBadges();
            const values = ['Balance','Gems','Uniques','Trees'].map(key => document.querySelector('#tabBtn' + key + ' .tab-mod-badge')?.textContent);
            const row = document.querySelector('#studioHeader .tabs');
            return [values, row.scrollWidth - row.clientWidth];
          } finally {
            studioChangesState = state;
            renderStudioChangeBadges();
          }
        })()`);
        assert.deepEqual(stress, [['600','100','200','300'], 0]);
        await click('#v1409Btn');
        await until("location.hash === '#combat/charges' && document.querySelector('#v1409').offsetWidth");
        await js('history.back()');
        await until("location.hash === '#combat/guard' && document.querySelector('#v1406').offsetWidth");
        await js('history.forward()');
        await until("location.hash === '#combat/charges' && document.querySelector('#v1409').offsetWidth");
        await reload(true);
        await until(ready + " && document.querySelector('#v1409').offsetWidth");
        for (const key of paths) {
          await click('[data-tab="' + key + '"]');
          await until(`document.querySelector('[data-page="${key}"]')?.offsetWidth && document.querySelectorAll('main > section:not(.hidden)').length === 1`, key);
          if (key === 'economy') {
            await until("document.querySelectorAll('#pageEconomy .subtab img.gamba-sub-ico').length === 10 && [...document.querySelectorAll('#pageEconomy .subtab img.gamba-sub-ico')].every(i => i.naturalWidth > 0 && i.src.startsWith(location.origin + '/icons/nav/'))");
          }
          if (key === 'leagues') {
            await js("openLeagueCard('delirium', 'calculations')");
            await until("document.querySelector('#v1418_f_r_delirMon')?.offsetWidth");
            const depth = '#v1418_f_r_delirMon';
            const initial = await js("document.querySelector('#v1418_f_r_delirMon').value");
            assert.equal(initial, '100');
            if (!await js("document.querySelector('#v1418On').checked")) await click('#v1418On');
            for (const target of ['50','100']) {
              const before = writes.get('encounters') || 0;
              await js(`(() => {
                const el = document.querySelector('${depth}');
                el.value = '${target}';
                el.dispatchEvent(new Event('input',{bubbles:true}));
                el.dispatchEvent(new Event('change',{bubbles:true}));
              })()`);
              await until("document.querySelector('#btnUnsavedSave')?.offsetWidth && !document.querySelector('#btnUnsavedSave').disabled");
              await realMouseClick('#btnUnsavedSave');
              await until("document.querySelector('#bsUnsavedBar').classList.contains('hidden')");
              assert.equal(writes.get('encounters'), before + 1, 'One POST per save');
              await reload(true);
              await until(ready + ` && document.querySelector('${depth}')?.value === '${target}'`, 'Delirium depth persisted after reload');
            }
            console.log('[Delirium]', width, lang, '100 -> 50 -> 100, one POST each, reload OK');
          }
        }
      }
      const transitions = [
        ['#tabBtnBalance', 'balance/gems', '#panelGems'],
        ['#tabBtnUniques', 'balance/uniques', '#panelUniques'],
        ['#v1430Btn', 'balance/uniques/variants', '#v1430'],
        ['#tabBtnTrees', 'balance/trees', '#panelTrees'],
        ['#v1431Btn', 'balance/trees/seeds', '#v1431'],
        ['#tabBtnCampaign', 'qol/acts', '#dcPaneCampaignWrap'],
        ['#dcSubBtnSkip', 'qol/skip', '#panelSkipCampaign'],
        ['[data-route="campaign/progression"]', 'qol/progression', '#v1404Card'],
        ['[data-route="campaign/limits"]', 'qol/limits', '#v1421Card'],
        ['[data-route="campaign/deposit"]', 'qol/deposit', '#v1448Card'],
        ['#tabBtnPlayers', 'players', '#chContent'],
        ['#chSubBtnBuilds', 'players/builds', '#v1425Title'],
        ['#tabBtnServer', 'server/access', '#aSubFirewall'],
        ['#routeServer0History', 'server/history', '#aRevisionsCard'],
        ['#routeServer0Stash', 'server/stash', '#aSubStash'],
        ['#v1445Btn', 'server/stash/inspect', '#v1445'],
        ['#routeServer0Backups', 'server/backups', '#v1426'],
        ['#v1427Btn', 'server/backups/schedule', '#v1427'],
        ['#tabBtnCore', 'server/compatibility', '#panelCore'],
        ['#tabBtnConsole', 'server/tools', '#panelConsole'],
        ['#tabBtnCrafting', 'crafting', '#craftSubVaal'],
        ['#routeCrafting0Simulator', 'crafting/simulator', '#craftSubSim'],
        ['#routeCrafting3Recombinator', 'crafting/recombinator', '#v1449Title'],
        ['#tabBtnContent', 'content', '#panelIdols'],
        ['#routeContent0Paragon', 'content/paragon', '#panelParagon'],
        ['#cSubLabOrb', 'content/laborb', '#craftSubLabOrb'],
        ['#tabBtnEconomy', 'economy', '#panelGamba'],
        ['#gSubFaustus', 'economy/faustus', '#panelGamba'],
      ];
      for (const [button,hash,panel] of transitions) {
        await realMouseClick(button);
        await until(`location.hash === '#${hash}' && document.querySelector('${panel}')?.offsetWidth`, hash);
      }
      assert.equal(await js("document.querySelectorAll('#pageEconomy .subtab .gamba-sub-ico').length"), 10);
      for (const [oldPath, canonical] of [
        ['idols', 'content'], ['gems/awakened', 'balance/gems/awakened'],
        ['trees/breach', 'balance/trees/breach'], ['crafting/laborb', 'content/laborb'],
        ['campaign/skipcampaign', 'qol/skip'], ['fastcampaign', 'qol/fastcampaign'],
        ['campaign/paragon', 'content/paragon'], ['qol/paragon', 'content/paragon'],
        ['challenges/builds','players/builds'], ['access/web','server/access/web'],
        ['core/content', 'server/compatibility/content'], ['console/moderation', 'server/tools/moderation'],
        ['leagues/deepwater/dive','leagues/deepwater/dive']
      ]) {
        await js('location.hash = ' + JSON.stringify(oldPath));
        await until(`location.hash === '#${canonical}' && history.state?.bsHash === location.hash`, oldPath);
      }
      const sheets = await js("BS14.list().map(e => [e.tab + '/' + e.key, e.id])");
      assert.deepEqual(sheets.map(([, id]) => id).sort(), [
        '05','06','07','08','09','10','11','20','22','26','27','28',
        '30','31','32','33','35','37','41','42','43','44','45','50'
      ].map(n => 'v14' + n), '24 distinct sheets, including Save States');
      for (const [path,id] of sheets) {
        await js('location.hash = ' + JSON.stringify(path));
        await until(`location.hash === '#' + studioRoutes.canonical('${path}') && document.querySelector('#${id}Btn.active')?.offsetWidth && document.querySelector('#${id}Title')?.offsetWidth`,path);
      }
      await click('#tabBtnCombat');
      await until("document.querySelector('#v1406On')?.disabled === false && !document.querySelector('#v1406LoadErr').offsetWidth");
      const before = await js("document.querySelector('#v1406On').checked");
      await click('#v1406On');
      await until("document.querySelector('#bsUnsavedBar:not(.hidden)') && Number(document.querySelector('#bsUnsavedCount').textContent) > 0");
      await click('#v1411Btn');
      await click('#langBtn');
      await click('#v1406Btn');
      await wait(200);
      assert.equal(await js("document.querySelector('#v1406On').checked"), !before);
      assert(await js("!document.querySelector('#bsUnsavedBar').inert && document.querySelector('#tabBtnCombat').classList.contains('has-draft')"));
      for (const [query,expected] of [['формулы','combat/formulas'],['sockets','crafting/sockets']]) {
        await send('Input.dispatchKeyEvent',{type:'rawKeyDown', key:'k',code:'KeyK',modifiers:2,windowsVirtualKeyCode:75});
        await until("document.querySelector('#studioJump').open");
        await setVal('#jumpQuery',query);
        await send('Input.dispatchKeyEvent',{type:'rawKeyDown', key:'Enter',code:'Enter',windowsVirtualKeyCode:13});
        await until(`location.hash === '#${expected}' && !document.querySelector('#studioJump').open`,query);
      }
      assert.deepEqual(await js("Array.from(document.querySelectorAll('[id]'),n=>n.id).filter((v,i,a)=>a.indexOf(v)!==i)"),[]);
      await click('#tabBtnCombat');
      await discardChanges();
      await until("document.querySelector('#bsUnsavedBar').inert && document.querySelector('#bsUnsavedCount').textContent === '0'");
      // Both sheets are mounted against the same studio version. Each subsequent
      // save must advance only the unchanged sheet and send exactly one POST.
      for (const [id,slug] of [['v1411','skills'],['v1406','guard'],['v1411','skills'],['v1406','guard']]) {
        await click('#' + id + 'Btn');
        await until(`document.querySelector('#${id}On')?.disabled === false && !document.querySelector('#${id}LoadErr').offsetWidth`);
        const prev = await js(`document.querySelector('#${id}On').checked`);
        const count = writes.get(slug) || 0;
        await click('#' + id + 'On');
        await until("document.querySelector('#btnUnsavedSave')?.offsetWidth && !document.querySelector('#btnUnsavedSave').disabled");
        await realMouseClick('#btnUnsavedSave');
        await until("document.querySelector('#bsUnsavedBar').inert");
        assert.equal(writes.get(slug), count + 1, slug + ' single POST');
        const live = await js(`fetch('/api/v14/${slug}',{cache:'no-store'}).then(r=>r.json()).then(j=>j.config.enabled)`);
        assert.equal(live, !prev, slug + ' persisted');
      }
      console.log('[Navigation] guard + skills interleaved saves, single POST each');
      await send('Page.navigate', {url:'http://localhost:7076/'});
      await guestDirectory();
      assert(await js("typeof BS14 === 'undefined' && typeof studioRoutes === 'undefined' && !document.querySelector('[data-route], #bsUnsavedBar')"));
      console.log('[Navigation] 24 sheets, history, F5, drafts, guide, Ctrl+K');
      } finally {
        inNavigationSuite = false;
      }
    }
    if (process.env.BS_NAV_BROWSER === '1' && process.env.BS_TOOLS_BROWSER !== '1') {
      await runNavigationSuite();
      assert.deepEqual(errors, []);
      return;
    }
    if (process.env.BS_LEAGUE_SHOTS) {
      for (const lang of ['ru', 'en']) for (const width of [1366, 1920]) {
        await send('Emulation.setDeviceMetricsOverride', { width, height: width === 1366 ? 768 : 1080, deviceScaleFactor: 1, mobile: false });
        const { identifier } = await send('Page.addScriptToEvaluateOnNewDocument', {
          source: `localStorage.setItem('bs_lang', '${lang}'); localStorage.setItem('bs_admin_tab', 'loot');`
        });
        await send('Page.navigate', { url: `http://localhost:7075/?tab=leagues&check=${lang}-${width}` });
        await wait(250);
        const ready = `window.bsStorage?.getLang() === '${lang}' && document.querySelector('#panelLeagues:not(.hidden) .lg-tile, #panelLeagues:not(.hidden) .lg-card') !== null`;
        await until(ready, 'league direct link');
        await send('Page.reload', { ignoreCache: true });
        await wait(500);
        await until(ready, 'league reload');
        await send('Page.removeScriptToEvaluateOnNewDocument', { identifier });
        if (lang === 'en') assert.doesNotMatch(await js("document.querySelector('#panelLeagues').innerText"), /[А-Яа-яЁё]/);
        const shot = await send('Page.captureScreenshot', { format: 'png' });
        fs.writeFileSync(path.join(process.env.BS_LEAGUE_SHOTS, [lang, width].join('-') + '.png'), Buffer.from(shot.data, 'base64'));
      }
    }
    await require('./verify-trees-browser.js')({ send, js, click, mouseClick, setVal, wait, until, hits, treeCalls, basePort });
    checkingTrees = false;
    requestCounts.clear();
    const pobRes = await (await fetch('http://127.0.0.2:' + (basePort + 1) + '/api/portal/ladder/pob?name=SmokeExile')).json();
    const pobCode = pobRes.code;
    assert(pobCode && pobCode.length > 40, 'Valid test PoB code must be served by fixture');
    const breachGraphData = await (await fetch('http://127.0.0.2:' + basePort + '/api/trees/graph?tree=breach')).json();
    const embedBreachNode = breachGraphData.nodes.find(n => n.vanillaStats.length === 1 && n.vanillaStats[0].value > 1);
    assert(embedBreachNode, 'Must find a single-stat numeric Breach node for embedded graph E2E test');

    // P6.2d moved the twelve tabs to a single column. Check both axes, including
    // every tab's hit box, as well as the single row of controls in the top bar.
    const shellMetrics = `(() => {
      const hdr = document.querySelector('#studioHeader');
      const rail = hdr.querySelector('.tabs');
      const tabs = [...rail.querySelectorAll('.tab')];
      const boxes = tabs.map(el => el.getBoundingClientRect());
      const buttons = [...hdr.querySelectorAll('#studioToolbar button')].filter(el => el.offsetWidth && !el.closest('[role=dialog]'));
      const centers = buttons.map(el => { const r = el.getBoundingClientRect(); return r.top + r.height / 2; });
      const lefts = boxes.map(r => r.left);
      const spread = xs => Math.max(...xs) - Math.min(...xs);
      return {
        hdrH: Math.round(hdr.getBoundingClientRect().height),
        topSpread: spread(centers), leftSpread: spread(lefts),
        fits: buttons.length >= 3 && tabs.length === 12 && boxes.every((r, i) =>
          r.width > 0 && r.height > 0 && (!i || boxes[i - 1].bottom <= r.top) &&
          tabs[i].scrollWidth <= tabs[i].clientWidth + 1) && rail.scrollWidth <= rail.clientWidth + 1,
        docOv: document.documentElement.scrollWidth - document.documentElement.clientWidth
      };
    })()`;
    function checkShell(meta, label) {
      assert(meta.hdrH <= 102 && meta.topSpread <= 2 && meta.leftSpread <= 2 && meta.fits && meta.docOv <= 1,
        label + ': ' + JSON.stringify(meta));
    }
    async function checkThemedNavigation(guest, lang, width) {
      const selector = guest ? '.pl-directory [data-ptab]' : '#studioHeader .tabs [data-tab]';
      const samples = await js(`(async () => {
        const original = bsTheme.getTheme(), samples = [];
        await document.fonts.ready;
        try {
          for (const { id } of bsTheme.list()) {
            bsTheme.setTheme(id, false);
            await new Promise(requestAnimationFrame);
            // On desktop Mirage and Uniques live in the primary navigation.
            // The two duplicate directory buttons are for the mobile layout.
            const tabs = [...document.querySelectorAll(${JSON.stringify(selector)})].map(t =>
              ['mirage', 'uniques'].includes(t.dataset.ptab) && !t.offsetWidth
                ? document.querySelector('#pTabs [data-ptab="' + t.dataset.ptab + '"]') : t);
            const boxes = tabs.map(t => t.getBoundingClientRect());
            samples.push({ theme: document.documentElement.dataset.theme, lang: document.documentElement.lang,
              labels: tabs.map(t => (t.querySelector('.tab-label') || t).textContent.trim()),
              fits: new Set(tabs).size === tabs.length && document.documentElement.scrollWidth <= innerWidth + 1 && boxes.every((b, i) =>
                b.width > 0 && b.height > 0 && b.left >= 0 && b.right <= innerWidth + 1 &&
                tabs[i].scrollWidth <= tabs[i].clientWidth + 1 &&
                boxes.slice(0, i).every(a => a.right <= b.left || b.right <= a.left || a.bottom <= b.top || b.bottom <= a.top)) });
          }
        } finally { bsTheme.setTheme(original, false); }
        return samples;
      })()`);
      assert.equal(new Set(samples.map(s => s.theme)).size, 8);
      for (const s of samples)
        assert(s.lang === lang && s.fits && s.labels.length === (guest ? 9 : 12)
          && s.labels.every(label => label && (lang === 'ru' || !/[\u0400-\u04ff]/.test(label))), JSON.stringify(s));
      console.log('[Chrome navigation]', guest ? '9 guest' : '12 admin', lang, width, '8 themes OK');
    }
    for (const lang of ['ru', 'en']) {
      for (const width of [1366, 1920]) {
        mockAllPresets = [];
        resetStatefulMocks();
        const height = width === 1366 ? 768 : 1080;
        await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });

        // ---- 1. ADMIN PORTAL (7075) ----
        const { identifier } = await send('Page.addScriptToEvaluateOnNewDocument', {
          source: `if (window === top && location.hostname === 'localhost') { localStorage.setItem('bs_lang', '${lang}'); localStorage.removeItem('bs_portal_lang'); localStorage.removeItem('bs_admin_tab'); localStorage.removeItem('bs_admin_subtabs'); localStorage.removeItem('bs_portal_tab'); localStorage.removeItem('bs_portal_subtabs'); }`
        });
        await send('Page.navigate', { url: 'http://localhost:7075/' });
        await until(`document.querySelectorAll('button[data-tab]').length === 12`, 'admin 12 tabs');
        await send('Page.removeScriptToEvaluateOnNewDocument', { identifier });

        assert.equal(await js(`document.querySelectorAll('button[data-tab]').length`), 12);
        assert.equal(await js(`document.querySelectorAll('main > section[data-page]').length`), 12);
        assert.equal(await js(`document.querySelector('#tabBtnPatchnotes')`), null, 'Patchnotes tab must be removed from 7075');

        // 1.0) Single-row #studioHeader & compact Presets popover
        await until("adminRouteActivated && document.readyState === 'complete'", 'admin shell ready');
        checkShell(await js(shellMetrics), 'Single-row header and twelve aligned navigation tabs');
        await checkThemedNavigation(false, lang, width);

        // 1.0b) Stress test: all 12 tabs with 3-digit badges must still fit without overlap
        const badgeStress = await js(`(() => {
          const hdr = document.querySelector('#studioHeader');
          const tabs = [...hdr.querySelectorAll('.tab')];
          const injected = [];
          tabs.forEach((btn, i) => {
            let b = btn.querySelector('.tab-mod-badge');
            if (!b) {
              b = document.createElement('span');
              b.className = 'tab-mod-badge';
              b.setAttribute('aria-hidden', 'true');
              btn.appendChild(b);
              injected.push(b);
            }
            b.textContent = String(100 + i * 17);
          });
          const hdrRect = hdr.getBoundingClientRect();
          const pageHdr = document.querySelector('.bs-page-header').getBoundingClientRect();
          const res = {
            ...${shellMetrics},
            overlap: Math.round(hdrRect.bottom - pageHdr.top)
          };
          injected.forEach(b => b.remove());
          return res;
        })()`);
        checkShell(badgeStress, 'Single-row header and twelve aligned tabs with 3-digit badges');
        assert(badgeStress.overlap <= 1, 'Header with 12 3-digit badges must not overlap .bs-page-header: ' + JSON.stringify(badgeStress));

        await until(`!!document.querySelector('#presetBarGems .preset-trigger') && !!document.querySelector('#presetBarFastCampaign [data-psel="fastcampaign"]')`, 'preset bars rendered');
        const presetStart = await js(`(() => ({
          inActions: !!document.querySelector('#panelGems .bs-page-header-top .bs-page-actions #presetBarGems .preset-trigger'),
          popHidden: document.querySelector('#presetBarGems .preset-popover')?.classList.contains('hidden'),
          fastHidden: document.querySelector('#presetBarFastCampaign')?.offsetParent === null && !!document.querySelector('#presetBarFastCampaign [data-psel="fastcampaign"]')
        }))()`);
        assert(presetStart.inActions && presetStart.popHidden && presetStart.fastHidden, 'Preset trigger must sit in page actions, start closed, and hide on fastcampaign: ' + JSON.stringify(presetStart));
        await click('#presetBarGems [data-preset-toggle]');
        await until(`!document.querySelector('#presetBarGems .preset-popover').classList.contains('hidden') && document.querySelector('#presetBarGems [data-preset-toggle]').getAttribute('aria-expanded') === 'true'`, 'preset popover opens');
        await js(`document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }))`);
        await until(`document.querySelector('#presetBarGems .preset-popover').classList.contains('hidden') && document.querySelector('#presetBarGems [data-preset-toggle]').getAttribute('aria-expanded') === 'false'`, 'Escape closes preset popover');
        await click('#presetBarGems [data-preset-toggle]');
        await until(`!document.querySelector('#presetBarGems .preset-popover').classList.contains('hidden')`, 'preset popover reopens');
        await click('#lblGemsPageTitle');
        await until(`document.querySelector('#presetBarGems .preset-popover').classList.contains('hidden')`, 'outside click closes preset popover');

        // 1a) Single default density (no switcher) + Info banner 0px collapse & header (i) toggle + Floating Unsaved Changes Bar
        assert.equal(await js(`document.querySelector('#densitySwitch')`), null, 'Compact density switcher must be removed');
        assert.equal(await js(`document.body.dataset.density`), undefined, 'body[data-density] must not be set');
        const noticeText = await js(`document.querySelector('#bsClientTooltipNoticeText')?.textContent || ''`);
        assert(noticeText.includes(':7076') && !noticeText.includes('(:7076)'), 'Info banner text must not wrap :7076 in parentheses: ' + noticeText);
        await click('#btnToggleClientTooltipNotice');
        await until(`document.querySelector('#bsClientTooltipNotice').getBoundingClientRect().height === 0 && !document.querySelector('#btnHeaderClientNotice').classList.contains('hidden')`, 'info banner collapses to 0px and reveals header (i) button');
        await click('#btnHeaderClientNotice');
        await until(`document.querySelector('#bsClientTooltipNotice').getBoundingClientRect().height > 0 && document.querySelector('#btnHeaderClientNotice').classList.contains('hidden')`, 'header (i) button restores info banner');

        await click('#tabBtnServer');
        await until(`typeof accessLoaded !== 'undefined' && accessLoaded && document.querySelector('#aRespecAccess') !== null && !document.querySelector('#panelAccess').classList.contains('hidden') && document.querySelectorAll('#aRevisionsBody tr').length >= 1`, 'access panel open');
        const revisionHistoryBefore = await js(`fetch('/api/revisions').then(r => r.json())`);
        const revisionsBefore = revisionHistoryBefore.revisions;
        const preAccessRevision = revisionsBefore[0]?.id || '';
        const revisionCap = revisionHistoryBefore.maxRevisions;
        await setVal('#aRespecAccess', 'all', 'change');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden') && Number(document.querySelector('#bsUnsavedCount').innerText.trim()) >= 1`, 'floating unsaved changes bar appears');
        await discardChanges();
        await until(`document.querySelector('#aRespecAccess').value === 'off' && document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'unsaved bar discard reverts value and hides bar');

        await setVal('#aRespecAccess', 'all', 'change');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'floating unsaved bar reappears');
        await click('#btnUnsavedSave');
        await until(`(() => { const rs = document.querySelectorAll('#aRevisionsBody button[data-rev-restore]');
          return rs.length >= ${Math.min(revisionCap, Math.max(2, revisionsBefore.length + 1))} && rs[0].dataset.revRestore !== ${JSON.stringify(preAccessRevision)}; })()`,
          'revisions created after save via unsaved bar, even at bounded history capacity');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && document.querySelectorAll('#bsToastStack .bs-toast').length >= 1`, 'unsaved bar hides and toast renders');
        await until(`document.querySelector('#tabBtnServer .tab-mod-badge') !== null && Number(document.querySelector('#tabBtnServer .tab-mod-badge').innerText.trim()) >= 1`,
          'access tab badge shows edit count | changesState=' + await js(`JSON.stringify(studioChangesState)`));
        await click('#hdrModified');
        await until(`!document.querySelector('#changeNavPopover').classList.contains('hidden') && document.querySelectorAll('#changeNavPopover .bs-chg-item').length >= 1`, 'change navigator opens with grouped edits');
        const chgIcoSize = await js(`(() => { const r = document.querySelector('#changeNavPopover .bs-chg-ico')?.getBoundingClientRect(); return r ? [Math.round(r.width), Math.round(r.height)] : [0, 0]; })()`);
        assert.deepEqual(chgIcoSize, [20, 20], 'Change Navigator items must render 20x20 icons');
        await click('#changeNavPopover .bs-chg-item');
        await until(`document.querySelector('#changeNavPopover').classList.contains('hidden') && !document.querySelector('#panelAccess').classList.contains('hidden')`, 'clicking navigator item closes popover and navigates');

        // Dark Confirm Modal: Esc cancels, Enter confirms. Restore the revision just before this cell's edit.
        await click('#routeServer0History');
        await until("document.querySelector('#aRevisionsCard').offsetWidth > 0");
        const restoreTarget = preAccessRevision || await js(`document.querySelectorAll('#aRevisionsBody button[data-rev-restore]')[1].dataset.revRestore`);
        const restorePreAccess = () => js(`Array.from(document.querySelectorAll('#aRevisionsBody button[data-rev-restore]')).find(b => b.dataset.revRestore === ${JSON.stringify(restoreTarget)}).click()`);
        await restorePreAccess();
        await until(`document.querySelector('#bsConfirmDialog')?.open === true`, 'dark confirm dialog opens');
        await js(`document.querySelector('#bsConfirmDialog').dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }))`);
        await until(`!document.querySelector('#bsConfirmDialog')?.open && document.querySelector('#aRespecAccess').value === 'all'`, 'Escape cancels dark confirm dialog');
        await restorePreAccess();
        await until(`document.querySelector('#bsConfirmDialog')?.open === true`, 'dark confirm dialog opens again');
        await js(`document.querySelector('#bsConfirmDialog').dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }))`);
        await until(`document.querySelector('#aRespecAccess').value === 'off' && /страховка|safety/i.test(document.querySelector('#aRevisionsBody').innerText)`, 'Enter confirms revision rollback with safety snapshot');
        await until(`document.querySelector('#tabBtnServer .tab-mod-badge') === null`, 'tab edit badge clears after rollback');

        // 1b) MTX Catalog default ordering & 2-col rarity chances grid on 7075
        await click('#tabBtnCosmetics');
        await until(`!document.querySelector('#panelCosmetics').classList.contains('hidden') && document.querySelectorAll('#cChancesBody .cosm-chance-card').length === 8`, 'cosmetics panel and 8 rarity chance cards visible');
        const cosmMeta = await js(`(() => {
          const cards = [...document.querySelectorAll('#cChancesBody .cosm-chance-card')];
          const cols = getComputedStyle(document.querySelector('#cChancesBody')).gridTemplateColumns.split(' ').filter(Boolean).length;
          return { cols, hasUber: !!document.querySelector('#cChancesBody .is-rar-uber'), hasStrongbox: !!document.querySelector('#cChancesBody .is-rar-strongbox'), count: cards.length };
        })()`);
        assert(cosmMeta.cols === 2 && cosmMeta.count === 8 && cosmMeta.hasUber && cosmMeta.hasStrongbox, 'Cosmetics chances must render 2-column rarity-coded cards: ' + JSON.stringify(cosmMeta));
        await click('#cSubBtnPets');
        await until(`!document.querySelector('#cosmSubPets').classList.contains('hidden') && document.querySelectorAll('#cPetTierDist .cosm-tier-chip').length === 7`, 'pets subtab renders 7 pet tier distribution chips (T0..T6)');
        const t0CountBefore = await js(`Number(document.querySelector('#cPetTierDist .cosm-tier-chip.is-t0 strong').innerText.trim())`);
        assert(t0CountBefore > 0, 'Tier 0 pet count must be > 0');
        await setVal('#cTiersBody input[data-pet-min-price="0"]', '450', 'input');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden') && Number(document.querySelector('#cPetTierDist .cosm-tier-chip.is-t0 strong').innerText.trim()) >= ${t0CountBefore}`, 'editing Tier 0 minPrice updates live pet tier distribution and shows unsaved bar');
        await discardChanges();
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && Number(document.querySelector('#cTiersBody input[data-pet-min-price="0"]').value) === 550`, 'unsaved bar discard reverts Tier 0 minPrice');
        await setVal('#cTiersBody input[data-pet-min-price="0"]', '520', 'input');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'unsaved bar appears for cosmetics');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'unsaved bar hides after saving cosmetics via bottom bar');
        await setVal('#cTiersBody input[data-pet-min-price="0"]', '550', 'input');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'cosmetics Tier 0 threshold restored');

        await click('#cSubBtnCollection');
        await until(`document.querySelectorAll('#cColBody tr td:nth-child(2)').length > 5`, 'admin cosmetics collection loaded');
        await setVal('#cColFilter', 'pets', 'change');
        await setVal('#cColPetTier', 'T0', 'change');
        await until(`document.querySelectorAll('#cColBody .cosm-tier-badge.is-t0').length >= 1`, 'admin collection petTier=T0 filter shows colored T0 badges');
        await setVal('#cColPetTier', 'all', 'change');
        await setVal('#cColFilter', 'all', 'change');
        await until(`document.querySelectorAll('#cColBody tr td:nth-child(2)').length > 5`, 'admin cosmetics collection restored to all');
        const adminPage1Bad = await js(`(() => {
          const rows = [...document.querySelectorAll('#cColBody tr')];
          return rows.filter(r => {
            const name = r.querySelector('td:nth-child(1)')?.innerText || '';
            const kind = r.querySelector('td:nth-child(2)')?.innerText || '';
            return /Consumable|Расходник|Upgrade Scroll|Convert.*Scroll/i.test(name + ' ' + kind);
          }).length;
        })()`);
        assert.equal(adminPage1Bad, 0, 'Admin MTX page 1 must not start with Consumables or Upgrade/Convert Scrolls');

        // 1c) Ladder opens FIRST by default on 7075 -> Check Build & Inspect modal + PoB check + pobb.in hint
        await click('#tabBtnPlayers');
        await until(`!document.querySelector('#panelChallenges').classList.contains('hidden') && document.querySelector('#chSubBtnLadder.active') !== null`, 'ladder subtab active first by default on 7075');
        assert(await js(`document.querySelectorAll('#panelChallenges .bs-subtab')[0].id === 'chSubBtnLadder'`), 'Ladder subtab must be first in order on 7075');
        await until(`document.querySelector('[data-ld-admin-inspect="SmokeExile"]') !== null`, 'admin ladder Inspect button');
        await click('#chSubBtnBuilds');
        await until(`document.querySelector('#v1425Card') !== null && document.querySelector('#v1425Title') !== null`, 'V14-25 Build export card renders inside #players/builds');
        const v1425Meta = await js(`(() => ({
          title: document.querySelector('#v1425Title')?.textContent?.trim() || '',
          hasControls: document.querySelector('#v1425CopyBtn') !== null && document.querySelector('#v1425CharSelect') !== null,
          overflow: document.documentElement.scrollWidth > window.innerWidth + 1,
          hasCyr: /[А-Яа-яЁё]/.test(document.querySelector('#v1425Card')?.innerText || '')
        }))()`);
        assert(v1425Meta.title.length > 0 && v1425Meta.hasControls && !v1425Meta.overflow && (lang === 'ru' || !v1425Meta.hasCyr),
          'V14-25 card must render visible PoB export controls, no overflow, 0 Cyrillic in EN: ' + JSON.stringify(v1425Meta));
        await click('#chSubBtnDeathRecap');
        await until(`document.querySelector('#v1424Card') !== null && document.querySelector('#drChatEnabled') !== null`, 'V14-24 private death summary renders inside #players/deaths');
        const v1424Meta = await js(`(() => {
          const clone = document.querySelector('#panelChallenges')?.cloneNode(true);
          clone?.querySelectorAll('[data-v1424-sample-lang="ru"]').forEach(el => el.remove());
          return {
            title: document.querySelector('#v1424Title')?.textContent?.trim() || '',
            previewVisible: document.querySelector('#v1424PreviewBox') !== null,
            mismatchVisible: document.querySelector('#v1424LangMismatch')?.hidden === false,
            chatLang: document.querySelector('#drChatLang')?.value || 'ru',
            chatOn: !!document.querySelector('#drChatEnabled')?.checked,
            overflow: document.documentElement.scrollWidth > window.innerWidth + 1,
            hasCyrChrome: /[А-Яа-яЁё]/.test(clone?.innerText || '')
          };
        })()`);
        assert(v1424Meta.title.length > 0 && v1424Meta.previewVisible && !v1424Meta.chatOn && !v1424Meta.overflow
          && (v1424Meta.chatLang === lang ? !v1424Meta.mismatchVisible : v1424Meta.mismatchVisible)
          && (lang === 'ru' || !v1424Meta.hasCyrChrome),
          'V14-24 block must render side-by-side preview, mismatch badge when chatLanguage != UI lang, no overflow, 0 Cyrillic in EN chrome: ' + JSON.stringify(v1424Meta));
        await click('#chSubBtnLadder');
        await until(`document.querySelector('[data-ld-admin-inspect="SmokeExile"]') !== null`, 'returned to admin ladder subtab');
        await click('[data-ld-admin-inspect="SmokeExile"]');
        await until(`document.querySelector('#adminLdModalHost .ld-modal-tab[data-ld-mtab="build"].active') !== null && document.querySelector('#adminLdModalHost .pd-doll') !== null`, 'admin character modal opens Equipment & Build tab first');
        assert.equal(await js(`document.querySelectorAll('#adminLdModalHost .ld-build-summary').length`), 0, 'Admin modal must not render 4 top KPI boxes');
        assert(await js(`document.querySelector('#adminLdModalHost .modal-hdr .ld-hdr-summary') !== null`), 'Admin modal must show inline summary in header');
        await click('#adminLdModalHost .ld-modal-tab[data-ld-mtab="stats"]');
        await until(`document.querySelectorAll('#adminLdModalHost .cs-kpi').length === 6 && !document.querySelector('#adminLdModalHost .cs-report').innerText.includes('0 × 1')`, 'admin character stats tab shows 6 KPI cards without 0x1');
        await click('#btnAdminLdClose');
        await until(`document.querySelector('#adminLdModalHost .modal-backdrop') === null`, 'admin character modal closed');
        await click('[data-ld-admin-check="SmokeExile"]');
        await until(`!document.querySelector('#panelCore').classList.contains('hidden') && document.querySelectorAll('#panelCore [data-reports] article').length >= 3`, 'admin compatibility cards from Ladder');
        assert(await js(`document.querySelector('#panelCore .core-hero') !== null && !document.querySelector('#panelCore .core-panel').classList.contains('card') && document.querySelectorAll('#panelCore .core-panel .btn.primary').length === 1`), 'Admin compatibility must use compact hero and single primary CTA');
        assert(await js(`document.querySelectorAll('#panelCore .core-bs-badge').length >= 1 && document.querySelectorAll('#panelCore .core-vgroup').length >= 1`), 'Admin compatibility must show Balance Studio overrides badge and verdict groups');

        await setVal('#panelCore [data-pob-input]', pobCode, 'input');
        await click('#panelCore [data-pob-run]');
        await until(`document.querySelector('#panelCore [data-pob-status].ok') !== null && document.querySelector('#panelCore [data-reports]').innerText.includes('The Whispering Ice')`, 'admin PoB check');

        await setVal('#panelCore [data-pob-input]', 'https://pobb.in/OfflineHintTest', 'input');
        await click('#panelCore [data-pob-run]');
        await until(`document.querySelector('#panelCore [data-pob-status].warn')?.innerText.includes('pobb.in')`, 'admin pobb.in offline hint');

        // 1d) Gamba redesign: subtab icons, 2-col top grid, scrollable dense table, 32x32 icons, single primary CTA
        await click('#tabBtnEconomy');
        await until(`!document.querySelector('#panelGamba').classList.contains('hidden') && document.querySelectorAll('#gChanceList .gamba-table tbody tr').length >= 10`, 'gamba table renders');
        const gambaMeta = await js(`(() => {
          const subs = [...document.querySelectorAll('#pageEconomy .subtab .gamba-sub-ico')].map(el => Math.round(el.getBoundingClientRect().width));
          const cards = [...document.querySelectorAll('#gambaSubChance .gamba-top-grid > .card')];
          const c0 = cards[0]?.getBoundingClientRect();
          const c1 = cards[1]?.getBoundingClientRect();
          const wrap = document.querySelector('#gChanceList');
          const th = document.querySelector('#gChanceList .gamba-table thead th');
          const ico = document.querySelector('#gChanceList .gamba-ico-frame')?.getBoundingClientRect();
          const nameEl = document.querySelector('#gChanceList .gamba-row-name');
          const poeUniq = getComputedStyle(document.documentElement).getPropertyValue('--poe-unique').trim();
          return {
            subIconsOk: subs.length === 10 && subs.every(w => w >= 16 && w <= 24),
            twoColTop: c0 && c1 && Math.abs(c0.top - c1.top) <= 2,
            wrapMaxH: parseFloat(getComputedStyle(wrap).maxHeight) || 0,
            stickyTh: th ? getComputedStyle(th).position : '',
            icoSize: ico ? [Math.round(ico.width), Math.round(ico.height)] : [0, 0],
            primaryCount: document.querySelectorAll('#panelGamba .btn.primary:not([data-papply])').length,
            nameHasUniqueCls: !!nameEl?.classList.contains('is-unique'),
            poeUniqSet: !!poeUniq
          };
        })()`);
        assert(gambaMeta.subIconsOk && gambaMeta.twoColTop, 'Gamba must have 6 subtab icons and 2-column top grid: ' + JSON.stringify(gambaMeta));
        assert(gambaMeta.wrapMaxH > 0 && gambaMeta.wrapMaxH <= 560 && gambaMeta.stickyTh === 'sticky', 'Gamba table must be scrollable with sticky header: ' + JSON.stringify(gambaMeta));
        assert.deepEqual(gambaMeta.icoSize, [32, 32], 'Gamba row icon frame must be 32x32');
        assert.equal(gambaMeta.primaryCount, 1, 'Gamba must have only 1 primary save button');
        assert(gambaMeta.nameHasUniqueCls && gambaMeta.poeUniqSet, 'Gamba uniques must use --poe-unique styling');
        await click('#gSubStacked');
        await until(`document.querySelectorAll('#gStackedList .gamba-table tbody tr').length >= 5 && document.querySelector('#gStackedList .gamba-row-name.is-card') !== null`, 'gamba stacked deck table renders');
        await click('#gSubValdo');
        await until(`!document.querySelector('#gambaSubValdo').classList.contains('hidden') && document.querySelectorAll('#gValdoList .gamba-table tbody tr').length >= 10`, 'gamba valdo subtab renders');
        const valdoMeta = await js(`(() => {
          const panel = document.querySelector('#gambaSubValdo');
          const cards = [...panel.querySelectorAll('.gamba-top-grid > .card')];
          const c0 = cards[0]?.getBoundingClientRect();
          const c1 = cards[1]?.getBoundingClientRect();
          return {
            twoColTop: c0 && c1 && Math.abs(c0.top - c1.top) <= 2,
            enabledChecked: document.querySelector('#gValdoEnabled').checked,
            useLootChecked: document.querySelector('#gValdoUseLoot').checked,
            hasCyrillic: /[а-яё]/i.test(panel.innerText || '')
          };
        })()`);
        assert(valdoMeta.twoColTop && !valdoMeta.enabledChecked && !valdoMeta.useLootChecked, 'Valdo subtab layout and default toggles: ' + JSON.stringify(valdoMeta));
        if (lang === 'en') assert(!valdoMeta.hasCyrillic, 'Valdo subtab must have 0 Cyrillic in EN');
        await click('#btnGValdoSimRun');
        await until(`document.querySelectorAll('#gValdoSimOut .gamba-sim-kpis .calc-card').length >= 2 && document.querySelector('#gValdoSimOut .gamba-valdo-foils') !== null`, 'gamba valdo 10k simulator renders');
        await js(`document.querySelector('#gValdoModsDetails').open = true; document.querySelector('#gValdoModsDetails').dispatchEvent(new Event('toggle'));`);
        await until(`document.querySelectorAll('#gValdoModsList .gamba-table tbody tr').length >= 10`, 'gamba valdo map mods table renders');
        await js(`document.querySelector('#gValdoModsDetails').open = false;`);
        await click('#gSubFaustus');
        await until(`!document.querySelector('#gambaSubFaustus').classList.contains('hidden') && document.querySelectorAll('#faustusItemsList .faustus-item-row').length >= 10 && document.querySelectorAll('#faustusPresetBar [data-fpreset]').length >= 3`, 'gamba faustus exchange subtab renders');
        assert(await js(`document.querySelector('#btnSaveFaustus').offsetWidth > 0 &&
          ['btnSaveGamba','btnResetGamba','gPriceByCharacterLevel'].every(id => !document.getElementById(id).offsetWidth)`),
          'Exchange must only show its own actions');
        await click('#gSubChance');

        // 1e) Unified League Hub: 36-tile grid (incl. 6 virtual leagues incl. tempest), clean search bar (no #lgOnlyChanged),
        //     geometry/clipping/overlap & table alignment checks inside focused cards, Curse of the Allflame 4 tabs,
        //     live two-way mirrors (Breach Tree, Wildwood 3-mode + Affliction, Harvest, Synthesis),
        //     multi-domain #bsUnsavedBar save with X-BS-Skip-Revision: 1 batching, and F5 open card persistence
        const assertLeagueCardGeometry = async label => {
          const geo = await js(`(() => {
            const root = document.querySelector('#lgDetailHost');
            if (!root) return { ok: false, reason: 'missing #lgDetailHost' };
            const clipped = [];
            for (const el of root.querySelectorAll('.lg-param, .lg-rule-hint')) {
              if (!el.offsetWidth && !el.offsetHeight) continue;
              if (el.scrollHeight > el.clientHeight + 1) {
                clipped.push({ cls: el.className, sh: el.scrollHeight, ch: el.clientHeight, txt: (el.innerText || '').slice(0, 60) });
              }
            }
            const overlaps = [];
            for (const box of root.querySelectorAll('.lg-detail-body, .lg-detail-body .lg-card')) {
              const kids = [...box.children].filter(el => el.offsetWidth > 0 && el.offsetHeight > 0 && !el.hidden && !el.classList.contains('hidden'));
              for (let i = 1; i < kids.length; i++) {
                const prev = kids[i - 1].getBoundingClientRect();
                const next = kids[i].getBoundingClientRect();
                if (prev.bottom > next.top + 1) {
                  overlaps.push({ box: box.className, prev: kids[i - 1].className, next: kids[i].className, diff: Math.round((prev.bottom - next.top) * 10) / 10 });
                }
              }
            }
            const tblMisaligned = [];
            for (const tbl of root.querySelectorAll('.lg-womb-tbl')) {
              if (!tbl.offsetWidth) continue;
              const thW = tbl.querySelector('thead th.lg-col-weight');
              const inpW = tbl.querySelector('tbody td.lg-col-weight input.lg-womb-num');
              if (thW && inpW) {
                const thR = thW.getBoundingClientRect();
                const inpR = inpW.getBoundingClientRect();
                const padR = parseFloat(getComputedStyle(thW).paddingRight) || 0;
                const deltaR = Math.abs((thR.right - padR) - inpR.right);
                if (deltaR > 2.5 || inpR.left < thR.left - 1.5) {
                  tblMisaligned.push({ deltaR: Math.round(deltaR * 10) / 10, thLeft: Math.round(thR.left), inpLeft: Math.round(inpR.left), thRight: Math.round(thR.right), inpRight: Math.round(inpR.right) });
                }
              }
            }
            return {
              ok: clipped.length === 0 && overlaps.length === 0 && tblMisaligned.length === 0 && document.documentElement.scrollWidth <= window.innerWidth + 1,
              clipped, overlaps, tblMisaligned,
              overflowX: document.documentElement.scrollWidth > window.innerWidth + 1
            };
          })()`);
          assert(geo.ok, `Card geometry failed (${label}, ${lang}, ${width}): ` + JSON.stringify(geo));
          if (lang === 'en') assert.doesNotMatch(await js(`document.querySelector('#lgDetailHost').innerText`), /[А-Яа-яЁё]/, `Card EN Cyrillic leak (${label})`);
        };

        await click('#tabBtnLeagues');
        await until(`!document.querySelector('#panelLeagues').classList.contains('hidden') && document.querySelectorAll('#lgHubGrid .lg-tile').length === 36`, 'unified league hub renders 36 tiles');
        const hubMeta = await js(`(() => {
          const tiles = [...document.querySelectorAll('#lgHubGrid .lg-tile')];
          const icons = [...document.querySelectorAll('#lgHubGrid .lg-group-ico')].map(el => Math.round(el.getBoundingClientRect().width));
          const filterPad = parseFloat(getComputedStyle(document.querySelector('#lgLeagueFilter')).paddingLeft) || 0;
          const vaalTileText = document.querySelector('#lgHubGrid [data-lg-tile="vaal_side"]')?.innerText || '';
          return {
            tileCount: tiles.length,
            iconsOk: icons.length === tiles.length && icons.every(w => w === 28),
            hasAllflame: !!document.querySelector('#lgHubGrid [data-lg-tile="allflame_embers"]'),
            hasDeepwater: !!document.querySelector('#lgHubGrid [data-lg-tile="deepwater"]'),
            hasOrphans: ['synthesis', 'labyrinth', 'cadiro', 'valdo', 'sanctum', 'tempest'].every(id => !!document.querySelector('#lgHubGrid [data-lg-tile="' + id + '"]')),
            noOnlyChangedDup: !document.querySelector('#lgOnlyChanged'),
            noVaalRuthless: !/Ruthless/i.test(vaalTileText),
            statsText: document.querySelector('#lgHubStats')?.textContent?.trim() || '',
            allActive: document.querySelector('#lgSubBtnAll')?.classList.contains('active') || false,
            filterPad,
            hasSearchIco: !!document.querySelector('#lgFilterBar .lg-search-ico'),
            overflowX: document.documentElement.scrollWidth > window.innerWidth + 1
          };
        })()`);
        assert(hubMeta.tileCount === 36 && hubMeta.iconsOk && hubMeta.hasAllflame && hubMeta.hasDeepwater && hubMeta.hasOrphans && hubMeta.noOnlyChangedDup && hubMeta.noVaalRuthless && hubMeta.statsText === '36 / 36' && hubMeta.allActive,
          'League Hub must render 36 tiles (incl. 6 virtual cards), no #lgOnlyChanged, no Vaal Ruthless, 28x28 icons: ' + JSON.stringify(hubMeta));
        assert(hubMeta.filterPad >= 36 && hubMeta.hasSearchIco && !hubMeta.overflowX,
          'League Hub search padding and horizontal fit failed: ' + JSON.stringify(hubMeta));
        if (lang === 'en') assert.doesNotMatch(await js(`document.querySelector('#panelLeagues').innerText`), /[А-Яа-яЁё]/, 'League Hub overview EN must have 0 Cyrillic');

        // Category pills filter
        await click('#lgSubBtnEndgame');
        await until(`document.querySelectorAll('#lgHubGrid .lg-tile').length === 6`, 'Endgame pill filters to 6 endgame leagues');
        await click('#lgSubBtnLeagues');
        await until(`document.querySelectorAll('#lgHubGrid .lg-tile').length === 21`, 'Leagues pill filters to 21 map leagues');
        await click('#lgSubBtnMapsCore');
        await until(`document.querySelectorAll('#lgHubGrid .lg-tile').length === 9`, 'Core pill filters to 9 core groups (incl. tempest)');
        await click('#lgSubBtnAll');
        await until(`document.querySelectorAll('#lgHubGrid .lg-tile').length === 36`, 'All pill restores all 36 tiles');

        // Hidden-param search chips: dw_sulphur_mult and wildwood_force
        await setVal('#lgLeagueFilter', 'dw_sulphur_mult', 'input');
        await until(`document.querySelectorAll('#lgHubGrid .lg-tile').length === 1 && document.querySelector('#lgHubGrid [data-lg-tile="deepwater"] .lg-hit-chip') !== null`, 'Hidden search finds dw_sulphur_mult chip on deepwater tile');
        await setVal('#lgLeagueFilter', 'wildwood_force', 'input');
        await until(`document.querySelectorAll('#lgHubGrid .lg-tile').length === 1 && document.querySelector('#lgHubGrid [data-lg-tile="wildwood"] .lg-hit-chip') !== null`, 'Hidden search finds wildwood_force chip on wildwood tile');
        await setVal('#lgLeagueFilter', '', 'input');
        await until(`document.querySelectorAll('#lgHubGrid .lg-tile').length === 36`, 'Clearing search restores 36 tiles');

        // Curse of the Allflame (3.29) card: all 4 tabs geometry + no duplicate blue banner + 4 veins + Sunken Loot=50 + 14 bottles live %
        await click('#lgHubGrid [data-lg-tile="deepwater"]');
        await until(`!document.querySelector('#lgHubDetail').classList.contains('hidden') && document.querySelectorAll('#lgDetailHost [data-lg-inner]').length === 4`, 'Deepwater card opens with 4 inner tabs');
        await assertLeagueCardGeometry('deepwater/surface');

        await click('#lgDetailHost [data-lg-inner="dive"]');
        await until(`document.querySelector('#lgDetailHost [data-lgkey="dw_sulphur_mult"]') !== null && document.querySelector('#lgDetailHost [data-dw-veins]') !== null && document.querySelector('#lgDetailHost [data-lgkey="dw_final_lantern_adrenaline"]') !== null`, 'Deepwater Dive tab renders sulphur mult, 4 veins, and final lantern');
        const dwDiveMeta = await js(`({
          veinRows: document.querySelectorAll('#lgDetailHost [data-dwvrow]').length,
          avgText: document.querySelector('#lgDetailHost [data-dwv-avg]')?.innerText || '',
          noDupBanner: !document.querySelector('#lgDetailHost .lg-dw-honest-note'),
          overflowX: document.documentElement.scrollWidth > window.innerWidth + 1
        })`);
        assert(dwDiveMeta.veinRows === 4 && dwDiveMeta.avgText.includes('95') && dwDiveMeta.noDupBanner && !dwDiveMeta.overflowX,
          'Deepwater Dive tab metadata failed: ' + JSON.stringify(dwDiveMeta));
        await assertLeagueCardGeometry('deepwater/dive');

        await click('#lgDetailHost [data-lg-inner="seabed"]');
        await until(`document.querySelector('#lgDetailHost [data-dw-anchor="sunken_loot"]') !== null && document.querySelectorAll('#lgDetailHost [data-dwbrow]').length === 14`, 'Deepwater Seabed tab renders Sunken Loot anchor and 14 bottles');
        const dwSeabedMeta = await js(`({
          anchorInputs: document.querySelectorAll('#lgDetailHost [data-dw-anchor="sunken_loot"] input').length,
          anchorText: document.querySelector('#lgDetailHost [data-dw-anchor="sunken_loot"]')?.innerText || '',
          seabedWeightRows: document.querySelectorAll('#lgDetailHost [data-dwsrow]').length,
          bottleRows: document.querySelectorAll('#lgDetailHost [data-dwbrow]').length,
          totalText: document.querySelector('#lgDetailHost [data-dwb-total]')?.innerText || '',
          ringShareBefore: document.querySelector('#lgDetailHost [data-dwbshare="dw_btl_unique_ring"]')?.innerText || ''
        })`);
        assert(dwSeabedMeta.anchorInputs === 0 && dwSeabedMeta.anchorText.includes('50') && dwSeabedMeta.seabedWeightRows === 8 && dwSeabedMeta.bottleRows === 14 && dwSeabedMeta.totalText.includes('9868'),
          'Deepwater Seabed/Bottles contract failed: ' + JSON.stringify(dwSeabedMeta));
        await assertLeagueCardGeometry('deepwater/seabed');
        await setVal('#lgDetailHost [data-dwb-inp="dw_btl_unique_ring"]', '4000', 'input');
        await until(`document.querySelector('#lgDetailHost [data-dwb-total]').innerText.includes('11868') && document.querySelector('#lgDetailHost [data-dwbshare="dw_btl_unique_ring"]').innerText !== ${JSON.stringify(dwSeabedMeta.ringShareBefore)}`, 'Deepwater bottle live % recalculates');
        await click('#lgDetailHost [data-dwb-reset]');
        await until(`document.querySelector('#lgDetailHost [data-dwb-total]').innerText.includes('9868')`, 'Deepwater bottles reset restores 9868');

        await click('#lgDetailHost [data-lg-inner="difficulty"]');
        await until(`document.querySelector('#lgDetailHost .lg-diff-mirror[data-diff-mirror-key="deepwater"]') !== null`, 'Deepwater Difficulty mirror renders');
        await assertLeagueCardGeometry('deepwater/difficulty');

        // F5 persistence of open card + inner tab (#leagues/deepwater/seabed)
        await click('#lgDetailHost [data-lg-inner="seabed"]');
        await until(`window.location.hash === '#leagues/deepwater/seabed'`, 'URL hash must reflect open league card and inner tab');
        await reload(true);
        await until(`!document.querySelector('#panelLeagues').classList.contains('hidden') && !document.querySelector('#lgHubDetail').classList.contains('hidden') && document.querySelector('#lgDetailHost [data-lg-inner="seabed"].active') !== null && document.querySelectorAll('#lgDetailHost [data-dwbrow]').length === 14`, 'F5 restores open Deepwater card and Seabed inner tab');
        await click('#lgDetailHost [data-lg-back]');
        await until(`!document.querySelector('#lgHubOverview').classList.contains('hidden') && document.querySelectorAll('#lgHubGrid .lg-tile').length === 36`, 'Back button returns to 36-tile overview');

        // Live two-way sync 1: Breach -> Wombgifts & Breach Tree mirror <-> Trees -> Breach (.tree-breach keeps 10 inputs)
        await click('#lgHubGrid [data-lg-tile="breach"]');
        await until(`document.querySelector('#lgDetailHost [data-lg-inner="wombgifts"]') !== null`, 'Breach card opens');
        await click('#lgDetailHost [data-lg-inner="wombgifts"]');
        await until(`document.querySelector('#lgDetailHost #lgWombBox') !== null`, 'Breach Wombgifts renders');
        await assertLeagueCardGeometry('breach/wombgifts');
        await click('#lgDetailHost [data-lg-inner="breach_tree"]');
        await until(`document.querySelector('#lgDetailHost .lg-breach-tree-mirror [data-sync-field="cap0"]') !== null && (() => { const c = document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-map canvas'); return !!c && c.width > 0 && c.height > 0; })() && document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-message')?.hidden === true`, 'Breach Tree mirror and live embedded graph render');
        const embedGuard = await js(`({
          hasEmbeddedClass: !!document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-view.is-embedded'),
          noSwitch: !document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-switch'),
          noBreachDetails: !document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-breach'),
          noBuild: !document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-build'),
          hasWheelHint: !!document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-wheel-hint')
        })`);
        assert(embedGuard.hasEmbeddedClass && embedGuard.noSwitch && embedGuard.noBreachDetails && embedGuard.noBuild && embedGuard.hasWheelHint,
          'Embedded Breach graph must use .is-embedded without .tree-switch/.tree-breach/.tree-build: ' + JSON.stringify(embedGuard));
        await assertLeagueCardGeometry('breach/breach_tree');
        await js(`window.__breachEmbedCanvas = document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-map canvas')`);
        await setVal('#lgDetailHost .lg-breach-tree-mirror [data-sync-field="cap0"]', '27', 'input');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'Breach Tree mirror edit triggers #bsUnsavedBar');
        assert.equal(await js(`document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-map canvas') === window.__breachEmbedCanvas`), true,
          'Editing cap0 in Breach Tree mirror must preserve the exact embedded <canvas> DOM instance');
        await click('#tabBtnTrees');
        await until(`!document.querySelector('#panelTrees').classList.contains('hidden') && document.querySelector('#panelTrees [data-tree="breach"]') !== null`, 'Trees tab opens');
        await click('[data-route="trees/breach"]');
        await until(`document.querySelectorAll('.tree-breach input').length === 10 && document.querySelector('.tree-breach [name="cap0"]').value === '27'`, 'Breach Tree mirror synced cap0=27 to native .tree-breach (10 inputs preserved)');
        assert.equal(await js(`document.querySelectorAll('.tree-map canvas').length`), 1,
          'Exactly 1 .tree-map canvas must exist in DOM when Trees tab is open');
        await setVal('.tree-breach [name="cap0"]', '29', 'input');
        assert.equal(await js(`document.querySelectorAll('.tree-map canvas').length`), 1,
          'Editing .tree-breach while Leagues tab is hidden must keep exactly 1 .tree-map canvas in DOM');
        await click('#tabBtnLeagues');
        await until(`document.querySelector('#lgDetailHost .lg-breach-tree-mirror [data-sync-field="cap0"]')?.value === '29' && (() => { const c = document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-map canvas'); return !!c && c.width > 0 && c.height > 0; })() && document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-message')?.hidden === true`, 'Native .tree-breach edit cap0=29 synced back and embedded graph remounted');
        await js(`window.__breachEmbedCanvasDiscard = document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-map canvas')`);
        await discardChanges();
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && document.querySelector('#lgDetailHost .lg-breach-tree-mirror [data-sync-field="cap0"]')?.value === '16'`, 'Composite discard restored Breach Tree cap0 to 16');
        assert.equal(await js(`document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-map canvas') === window.__breachEmbedCanvasDiscard`), true,
          'Composite discard must sync Breach Tree mirror in-place without recreating embedded <canvas>');

        // End-to-end embedded Breach graph node edit -> Trees -> Breach verification -> Reset -> return to League Hub
        const origBreachNodeVal = embedBreachNode.vanillaStats[0].value;
        const editedBreachNodeVal = origBreachNodeVal + 5;
        await setVal('#lgDetailHost .lg-breach-graph-host .tree-find input', String(embedBreachNode.graphId), 'input');
        await click('#lgDetailHost .lg-breach-graph-host .tree-find button:last-child');
        await until(`document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-meta')?.textContent.includes('#${embedBreachNode.graphId}') && document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-stats input[type="number"]') !== null`, 'Embedded Breach graph selects target node');
        await setVal('#lgDetailHost .lg-breach-graph-host .tree-stats input[type="number"]', String(editedBreachNodeVal), 'input');
        const breachNodeSaveStart = treeCalls.length;
        await click('#lgDetailHost .lg-breach-graph-host .tree-actions button.primary');
        await until(`document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-stats input[type="number"]')?.value === ${JSON.stringify(String(editedBreachNodeVal))} && document.querySelector('#lgDetailHost [data-lg-inner="breach_tree"] .lg-inner-cnt')?.textContent === '1'`, 'Embedded Breach node save applied and incremented breach_tree badge');
        assert(treeCalls.slice(breachNodeSaveStart).some(c => c.path === '/api/trees/node/save'), 'Embedded Breach node save must POST /api/trees/node/save');
        await click('#tabBtnTrees');
        await until(`!document.querySelector('#panelTrees').classList.contains('hidden') && document.querySelector('#panelTrees [data-tree="breach"]') !== null`, 'Trees tab opens for node sync check');
        await click('[data-route="trees/breach"]');
        await until(`document.querySelector('#panelTrees [data-tree="breach"].active') !== null && document.querySelector('#panelTrees .tree-message')?.hidden === true`, 'Trees -> Breach loads');
        assert.equal(await js(`document.querySelectorAll('.tree-map canvas').length`), 1,
          'Exactly 1 .tree-map canvas must exist in DOM after switching from embedded Breach graph to Trees');
        await setVal('#panelTrees .tree-find input', String(embedBreachNode.graphId), 'input');
        await click('#panelTrees .tree-find button:last-child');
        await until(`document.querySelector('#panelTrees .tree-meta')?.textContent.includes('#${embedBreachNode.graphId}') && document.querySelector('#panelTrees .tree-stats input[type="number"]')?.value === ${JSON.stringify(String(editedBreachNodeVal))}`, 'Trees -> Breach reflects edited node value from embedded graph');
        const breachNodeResetStart = treeCalls.length;
        await click('#panelTrees .tree-actions button:last-child');
        await until(`document.querySelector('#panelTrees .tree-stats input[type="number"]')?.value === ${JSON.stringify(String(origBreachNodeVal))}`, 'Trees -> Breach reset restored node to vanilla');
        assert(treeCalls.slice(breachNodeResetStart).some(c => c.path === '/api/trees/node/reset'), 'Trees -> Breach node reset must POST /api/trees/node/reset');
        await click('#tabBtnLeagues');
        await until(`(() => { const c = document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-map canvas'); return !!c && c.width > 0 && c.height > 0; })() && document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-message')?.hidden === true && document.querySelector('#lgDetailHost [data-lg-inner="breach_tree"] .lg-inner-cnt') === null`, 'Returning to League Hub remounts embedded Breach graph and clears badge');
        await setVal('#lgDetailHost .lg-breach-graph-host .tree-find input', String(embedBreachNode.graphId), 'input');
        await click('#lgDetailHost .lg-breach-graph-host .tree-find button:last-child');
        await until(`document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-meta')?.textContent.includes('#${embedBreachNode.graphId}') && document.querySelector('#lgDetailHost .lg-breach-graph-host .tree-stats input[type="number"]')?.value === ${JSON.stringify(String(origBreachNodeVal))}`, 'Embedded Breach graph reflects reset vanilla node value');

        // Live two-way sync 2: Wildwood unified 3-mode spawn + Affliction mirror <-> #panelAffliction
        await click('#lgDetailHost [data-lg-back]');
        await click('#lgHubGrid [data-lg-tile="wildwood"]');
        await until(`document.querySelector('#lgDetailHost [data-ww-mode="force"][data-lgkey="wildwood_force"]') !== null`, 'Wildwood unified 3-mode spawn renders');
        await assertLeagueCardGeometry('wildwood/map');
        assert.equal(await js(`document.querySelector('[data-lgkey="wildwood_force"]').getAttribute('aria-label')`),
          lang === 'ru' ? 'Гарантировать вход (Искривлённая нора)' : 'Guarantee Twisted Burrow Entrance', 'Localized Wildwood force control');
        await setVal('#lgDetailHost [data-sync-domain="affliction"][data-sync-field="forestChancePct"]', '64', 'input');
        await until(`document.querySelector('#panelAffliction input[name="forestChancePct"]').value === '64'`, 'Wildwood spawn mirror synced forestChancePct=64 to #panelAffliction');
        await click('#lgDetailHost [data-ww-mode="force"]');
        await until(`document.querySelector('#lgDetailHost .lg-ww-aff-fields.is-overridden') !== null && document.querySelector('#lgDetailHost .lg-ww-override-note') !== null`, 'Wildwood force mode dims Affliction fields and displays priority note');
        await click('#lgDetailHost [data-lg-inner="affliction"]');
        await until(`document.querySelector('#lgDetailHost .lg-aff-mirror [data-sync-field="enableWarden"]') !== null`, 'Wildwood Affliction mirror renders');
        await assertLeagueCardGeometry('wildwood/affliction');
        await click('#lgDetailHost .lg-aff-mirror [data-sync-field="enableWarden"]');
        await until(`document.querySelector('#panelAffliction input[name="enableWarden"]').checked === true`, 'Affliction mirror synced enableWarden to #panelAffliction');

        // Multi-domain #bsUnsavedBar (leagues + affliction simultaneously dirty -> discard rolls back both)
        const multiCount = await js(`Number(document.querySelector('#bsUnsavedCount').textContent)`);
        assert(multiCount >= 3, 'Composite unsaved bar must sum leagues + affliction edits (>= 3), got ' + multiCount);
        await discardChanges();
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && document.querySelector('#panelAffliction input[name="forestChancePct"]').value === '25' && !document.querySelector('#panelAffliction input[name="enableWarden"]').checked`, 'Composite discard rolled back both leagues and affliction cleanly');

        // Live two-way sync 3: Harvest -> Classic Harvest mirror <-> #craftingClassicHarvestCard + multi-domain save (verifying X-BS-Skip-Revision: 1)
        await click('#lgDetailHost [data-lg-back]');
        await click('#lgHubGrid [data-lg-tile="harvest"]');
        await until(`document.querySelector('#lgDetailHost [data-lg-inner="classic_harvest"]') !== null`, 'Harvest card opens');
        await click('#lgDetailHost [data-lg-inner="classic_harvest"]');
        await until(`document.querySelector('#lgDetailHost .lg-harvest-mirror [data-sync-field="classicHarvest.enabled"]') !== null`, 'Classic Harvest mirror renders');
        await click('#lgDetailHost .lg-harvest-mirror [data-sync-field="classicHarvest.enabled"]');
        await setVal('#lgDetailHost .lg-harvest-mirror [data-sync-field="classicHarvest.costMultiplier"]', '2.5', 'input');
        await until(`document.querySelector('#cHarvestEnabled').checked === true && document.querySelector('#cHarvestCostMult').value === '2.5'`, 'Harvest mirror synced enabled & costMultiplier=2.5 to #craftingClassicHarvestCard');
        await click('#lgDetailHost [data-lg-inner="map"]');
        await setVal('#lgDetailHost input[type="number"][data-lgkey="harvest_lifeforce"]', '40', 'input');
        await until(`Number(document.querySelector('#bsUnsavedCount').textContent) >= 3`, 'Composite bar sums Harvest leagues + crafting edits');
        const postsBeforeMulti = savedPosts.length;
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'Multi-domain save (leagues + crafting) cleared unsaved bar');
        const multiEntries = savedPosts.slice(postsBeforeMulti);
        const multiPosts = multiEntries.map(x => x.path);
        assert(multiPosts.includes('/api/leagues/save') && multiPosts.includes('/api/crafting/save')
          && multiEntries.length === 2 && multiEntries[0].skipRevision === '1' && !multiEntries[1].skipRevision,
          'Multi-domain save must POST both /api/leagues/save and /api/crafting/save with X-BS-Skip-Revision: 1 on intermediate POST only: ' + JSON.stringify(multiEntries));
        // Cleanly revert Harvest + Classic Harvest so downstream tests see clean defaults
        await click('#lgDetailHost [data-lg-reset-card]');
        await until(`document.querySelector('#bsConfirmDialog')?.open`, 'Reset league confirm opens');
        await click('#bsConfirmOk');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'Reset league marked draft for save');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && !document.querySelector('#cHarvestEnabled').checked`, 'Reset league saved and restored clean defaults');

        // Live two-way sync 4: Wave 4 orphan cards — Synthesis <-> Crafting -> Synthesis + smoke Labyrinth / Cadiro / Valdo / Sanctum
        await click('#lgDetailHost [data-lg-back]');
        await click('#lgHubGrid [data-lg-tile="synthesis"]');
        await until(`document.querySelector('#lgDetailHost .lg-synth-mirror [data-sync-field="synthesis.enabled"]') !== null`, 'Synthesis orphan card opens with mirror');
        await assertLeagueCardGeometry('synthesis/synthesis');
        await click('#lgDetailHost .lg-synth-mirror [data-sync-field="synthesis.enabled"]');
        await setVal('#lgDetailHost .lg-synth-mirror [data-sync-field="synthesis.minAreaLevel"]', '75', 'input');
        await until(`document.querySelector('#cSynthEnabled').checked === true && document.querySelector('#cSynthMinAreaLvl').value === '75'`, 'Synthesis mirror synced enabled & minAreaLevel=75 to #panelCrafting');
        await click('#tabBtnCrafting');
        await click('#cSubSynth');
        await until(`document.querySelector('#cSynthMinAreaLvl').value === '75'`, 'Crafting -> Synthesis displays synced value 75');
        await setVal('#cSynthMinAreaLvl', '78', 'input');
        await click('#tabBtnLeagues');
        await until(`document.querySelector('#lgDetailHost .lg-synth-mirror [data-sync-field="synthesis.minAreaLevel"]')?.value === '78'`, 'Native Crafting -> Synthesis edit synced back to Synthesis card');
        await discardChanges();
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && !document.querySelector('#cSynthEnabled').checked`, 'Discard restored Synthesis cleanly');

        for (const [orphanId, sel] of [
          ['labyrinth', '.lg-laborb-mirror [data-sync-field="enabled"]'],
          ['cadiro', '.lg-cadiro-mirror [data-sync-field="cadiroEnabled"]'],
          ['valdo', '.lg-valdo-mirror [data-sync-field="enabled"]'],
          ['sanctum', '.lg-diff-mirror[data-diff-mirror-key="sanctum"]']
        ]) {
          await setVal('#lgDetailHost [data-lg-jump-card]', orphanId, 'change');
          await until(`document.querySelector('#lgDetailHost ${sel}') !== null`, `Orphan card ${orphanId} mirror renders`);
          await assertLeagueCardGeometry(orphanId);
        }

        // Iteration 1B League Hub tabs (modules, native, evolution, simulacrum, formulas, calculations, tempest)
        for (const [cardId, innerId, waitSel] of [
          ['global_maps', 'modules', '#v1412Title'],
          ['settlers', 'native', '#v1413Title'],
          ['wildwood', 'native', '#v1413Second'],
          ['shrine', 'evolution', '#v1413Third'],
          ['delirium', 'simulacrum', '#v1415Title'],
          ['sanctum', 'formulas', '#v1417Title'],
          ['heist', 'calculations', '#v1418Title'],
          ['global_maps', 'kirac', '#v1438Title'],
          ['mercenary', 'trarthus', '#v1439Title'],
          ['shrine', 'combinations', '#v1440Title'],
          ['tempest', null, '#v1419Title']
        ]) {
          await setVal('#lgDetailHost [data-lg-jump-card]', cardId, 'change');
          if (innerId) {
            await until(`document.querySelector('#lgDetailHost [data-lg-inner="${innerId}"]') !== null`, `${cardId}/${innerId} inner tab button exists`);
            await click(`#lgDetailHost [data-lg-inner="${innerId}"]`);
          }
          await until(`document.querySelector('#lgDetailHost ${waitSel}') !== null`, `Iteration 1B card ${cardId}${innerId ? '/' + innerId : ''} renders`);
          if (['kirac','trarthus','combinations'].includes(innerId)) {
            await assertLeagueCardGeometry('Wave 3 ' + cardId);
          }
          await assertLeagueCardGeometry(`v14-1b:${cardId}${innerId ? '/' + innerId : ''}`);
        }

        await click('#lgDetailHost [data-lg-back]');
        await until(`!document.querySelector('#lgHubOverview').classList.contains('hidden') && document.querySelector('#tabBtnLeagues .tab-mod-badge') === null`, 'Leagues overview clean and tab badge cleared');

        // 1f) Package 3: Uniques auto-select + 36x36 icon, Builder quickstart + icons + map grouping, League Profiles modal, Affliction & Fast Campaign no false highlights
        await click('#tabBtnUniques');
        await until(`!document.querySelector('#panelUniques').classList.contains('hidden') && !document.querySelector('#uniqueEditor').classList.contains('hidden')`, 'uniques auto-selects first item on open');
        const uniqIconSize = await js(`(() => { const r = document.querySelector('#uEdIcon')?.getBoundingClientRect(); return r ? [Math.round(r.width), Math.round(r.height)] : [0, 0]; })()`);
        assert.deepEqual(uniqIconSize, [36, 36], 'Uniques editor header icon must be 36x36');

        await click('#tabBtnConsole');
        await click('#conSubBtnBuilder');
        await until(`!document.querySelector('#panelBuilder').classList.contains('hidden') && document.querySelectorAll('#panelBuilder .ib-qs-btn').length === 3`, 'builder renders 3 quickstart presets');
        const initialDOM = await js("document.querySelectorAll('#panelBuilder *').length");
        console.log('[UI-1] Builder DOM', initialDOM);
        assert(initialDOM < 1500);
        assert.equal(await js("document.querySelectorAll('.ib-base-btn').length"), 80);
        const catalogHits = hits('/api/builder/catalog');
        const lifetimes = await js(`(async () => {
          const original = window.fetch;
          const calls = [];
          try {
            window.fetch = async (url, options) => {
              if (url !== '/api/builder/preview') return original(url, options);
              calls.push(options?.signal);
              return new Response('{"ok":true}');
            };
            const pending = ['GET','POST','PUT','DELETE'].map(method => apiRequest('/api/builder/preview', {method}));
            document.querySelector('#tabBtnBalance').click();
            const results = await Promise.all(pending);
            return [calls.map(s => !!s?.aborted), results.map(r => r.ok)];
          } finally { window.fetch = original; }
        })()`);
        assert.deepEqual(lifetimes, [[true,false,false,false],[false,true,true,true]], 'Only obsolete reads are cancelled');
        await rapidClicks('#tabBtnServer','#tabBtnBalance','#tabBtnBalance.active');
        await click('#tabBtnConsole');
        await click('#conSubBtnBuilder');
        await click('#conSubBtnBuilder');
        await until("!document.querySelector('#panelBuilder').classList.contains('hidden') && !!document.querySelector('.ib-qs-btn')");
        assert.equal(hits('/api/builder/catalog') - catalogHits, 0, 'Builder reuses catalog');
        const builderMeta = await js(`(() => {
          const baseIco = document.querySelector('#panelBuilder .ib-base-btn .ib-ico-24')?.getBoundingClientRect();
          const academyRows = [...document.querySelectorAll('#panelBuilder .ib-base-btn')].filter(b => b.innerText.includes('Academy Map'));
          const chip = academyRows[0]?.querySelector('.ib-tier-chip')?.innerText || '';
          return {
            baseIco: baseIco ? [Math.round(baseIco.width), Math.round(baseIco.height)] : [0, 0],
            academyCount: academyRows.length,
            chip,
            hasQsImport: !!document.querySelector('#panelBuilder [data-qs-import]')
          };
        })()`);
        assert.deepEqual(builderMeta.baseIco, [24, 24], 'Builder base list icons must be 24x24');
        assert.equal(builderMeta.academyCount, 1, 'Duplicate Academy Map bases must be grouped into 1 row');
        assert(builderMeta.chip.includes('×4') && builderMeta.hasQsImport, 'Grouped map row must show tier/count chip and quickstart import button: ' + JSON.stringify(builderMeta));
        await js("document.querySelector('.ib-bases').scrollTop = 999999");
        await until("document.querySelectorAll('.ib-base-btn').length === 160", 'Second builder batch');
        await setVal('#panelBuilder [data-search]', 'Test Wand 1799');
        await until("document.querySelectorAll('.ib-base-btn').length === 1 && !!document.querySelector('[data-base=wand1799] img[loading=lazy][decoding=async]')", 'Search entire builder catalog');
        await setVal('#panelBuilder [data-search]', 'Mageblood');
        await until("!!document.querySelector('.ib-unique[data-key=UniqueItem1]')", 'Search uniques');
        await setVal('#panelBuilder [data-search]', '');
        await setVal('#panelBuilder [data-class]', 'Map', 'change');
        assert(await js("!!document.querySelector('[data-tier-bar]:not(.hidden)') && !!document.querySelector('[data-base=SingleMap] img')"));
        await click('#panelBuilder [data-tier="11-16"]');
        assert.equal(await js("document.querySelectorAll('.ib-base-btn').length"), 0);
        await setVal('#panelBuilder [data-class]', '', 'change');
        await js("window.firstBase = document.querySelector('.ib-base-btn'); void 0");
        await click('#panelBuilder .ib-qs-btn');
        await until(`document.querySelector('#panelBuilder .ib-tip .ib-ico-48') !== null`, 'clicking quickstart preset renders 48x48 preview icon');
        assert(await js("firstBase.isConnected && firstBase.getAttribute('aria-pressed') === 'true'"), 'Selection keeps original row');
        const tipIcoSize = await js(`(() => { const r = document.querySelector('#panelBuilder .ib-tip .ib-ico-48')?.getBoundingClientRect(); return r ? [Math.round(r.width), Math.round(r.height)] : [0, 0]; })()`);
        assert.deepEqual(tipIcoSize, [48, 48], 'Builder tooltip preview icon must be 48x48');

        await click('#btnLeagueProfiles');
        await until(`!document.querySelector('#presetModal').classList.contains('hidden') && document.querySelector('#presetModal .lp-empty') !== null`, 'league profiles modal opens with empty state');
        await setVal('#lpNewName', 'Season 3.29 QoL', 'input');
        await click('#btnLpCreate');
        await until(`document.querySelectorAll('#presetModal .lp-card').length === 1 && /4/.test(document.querySelector('#presetModal .lp-sec-badge')?.innerText || '')`, 'league profile card created with section count badge');
        await click('#presetModal [data-lp-del]');
        await until(`document.querySelector('#bsConfirmDialog')?.open === true`, 'delete league profile opens bsConfirm');
        await js(`document.querySelector('#bsConfirmDialog').dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }))`);
        await until(`document.querySelector('#presetModal .lp-empty') !== null`, 'deleting league profile restores empty state');
        await click('#btnClosePresetModal');
        await until(`document.querySelector('#presetModal').classList.contains('hidden') && !document.querySelector('#presetModal').open`, 'league profiles modal closes');
        await click('#btnLeagueProfiles');
        await until(`document.querySelector('#presetModal').open && !!document.querySelector('#btnLpJumpHistory')`, 'league profiles modal reopens');
        await click('#btnLpJumpHistory');
        await until(`!document.querySelector('#presetModal').open && location.hash==='#server/history' && document.querySelector('#aRevisionsCard').offsetWidth>0`, 'league profiles link opens the actual history tab');

        await js(`switchTab('idols', 'affliction')`);
        await until(`!document.querySelector('#panelAffliction').classList.contains('hidden') && typeof afflictionState !== 'undefined' && !!afflictionState`, 'affliction panel loaded');
        assert.equal(await js(`document.querySelectorAll('#panelAffliction .is-modified').length`), 0, 'Affliction defaults must have 0 golden is-modified borders');

        assert(await js(`document.querySelector('[data-aff="forest"]').innerText.includes('Twisted Burrow') &&
          document.querySelector('[data-aff="step1"]').innerText.includes('Wildwood Primalist') &&
          document.querySelector('[data-aff="step3"]').innerText.includes('83+') &&
          document.querySelector('[data-aff="mode"]').innerText.includes('/wildwood remove') &&
          document.querySelector('#aff-forestMinLevel').value === '68' &&
          document.querySelector('#panelAffliction input[name="huntress"]').checked &&
          !document.querySelector('#panelAffliction input[name="wildwoodCommand"]').checked`), 'Forest and Primalist instructions are visible');

        await js(`switchTab('campaign', 'fastcampaign')`);
        await until(`!document.querySelector('#panelCampaign').classList.contains('hidden') && !document.querySelector('#dcPaneCampaignWrap').classList.contains('hidden') && !document.querySelector('#panelFastCampaign').classList.contains('hidden') && typeof fastCampaignLoaded !== 'undefined' && fastCampaignLoaded`, 'legacy campaign/fastcampaign opens embedded Fast Campaign');
        assert.equal(await js(`document.querySelectorAll('#panelFastCampaign .is-modified').length`), 0, 'Fast Campaign defaults must have 0 golden is-modified borders');

        // 1g) Loot Tab Complete Redesign (Global Multipliers first, Monsters & Difficulty second, Individual Items & Sources third)
        await click('#tabBtnLoot');
        await until(`!document.querySelector('#panelLoot').classList.contains('hidden') && typeof lootLoaded !== 'undefined' && lootLoaded && document.querySelectorAll('#lootCalcGrid .loot-live-col').length === 4`, 'loot panel loaded with 4-col compact live summary');
        const lootOrderAndHdr = await js(`(() => {
          const subs = [...document.querySelectorAll('#panelLoot .bs-subtabs .subtab')];
          const studioHdr = document.querySelector('#studioHeader').getBoundingClientRect();
          const pageHdr = document.querySelector('#panelLoot > .bs-page-header').getBoundingClientRect();
          return {
            ids: subs.map(s => s.id),
            firstActive: subs[0]?.classList.contains('active'),
            firstText: subs[0]?.innerText.trim(),
            catsVisible: !document.querySelector('#lootSubCategories').classList.contains('hidden'),
            monstersHidden: document.querySelector('#lootSubMonsters').classList.contains('hidden'),
            hdrNotClipped: pageHdr.top >= studioHdr.bottom - 1
          };
        })()`);
        assert.deepEqual(lootOrderAndHdr.ids, ['lSubCategories', 'lSubMonsters', 'lSubBosses', 'lSubItems'], 'Loot subtab order mismatch');
        assert(lootOrderAndHdr.firstActive && lootOrderAndHdr.catsVisible && lootOrderAndHdr.monstersHidden && lootOrderAndHdr.hdrNotClipped, 'Loot Global Multipliers must open first without header clipping: ' + JSON.stringify(lootOrderAndHdr));
        assert.equal(lootOrderAndHdr.firstText, lang === 'ru' ? 'Общие множители' : 'Global Multipliers', 'First Loot subtab label mismatch');

        const lootGlobalMeta = await js(`(() => {
          const calcStrip = document.querySelector('#lootCalcGrid');
          const cols = [...document.querySelectorAll('#lootCalcGrid .loot-live-col')];
          const leftCol = document.querySelector('#lootCatColLeft').getBoundingClientRect();
          const rightCol = document.querySelector('#lootCatColRight').getBoundingClientRect();
          const gRect = document.querySelector('#lootGlobalCard').getBoundingClientRect();
          const iRect = document.querySelector('#lootIndepCard').getBoundingClientRect();
          const kRect = document.querySelector('#lootKindsCard').getBoundingClientRect();
          const fRect = document.querySelector('#lootFlaskSubCard').getBoundingClientRect();
          const sliders = [...document.querySelectorAll('#lootSubCategories .loot-slider')];
          const numInps = [...document.querySelectorAll('#lootSubCategories .loot-mult-inp')];
          const hints = [...document.querySelectorAll('#lootSubCategories .loot-param-info .loot-rule-hint')];
          const tiersIco = document.querySelector('#lootTiersCard .loot-group-ico')?.getBoundingClientRect();
          const tierCells = [...document.querySelectorAll('#lootTiersCard .loot-tier-cell')];
          const tierPresets = [...document.querySelectorAll('#lootTiersCard .loot-tier-presets .qchip')];
          const tierInps = [...document.querySelectorAll('#lootTiersCard .loot-tier-inp')];
          const panelText = document.querySelector('#panelLoot')?.innerText || '';
          return {
            calcVisible: !document.querySelector('#lootLiveSummaryCard').classList.contains('hidden'),
            calcAboveCards: calcStrip.getBoundingClientRect().bottom <= gRect.top + 2,
            calcOneRow: cols.length === 4 && cols.every(c => Math.abs(c.getBoundingClientRect().top - cols[0].getBoundingClientRect().top) <= 2),
            calcH: Math.round(calcStrip.getBoundingClientRect().height),
            twoColTop: Math.abs(gRect.top - iRect.top) <= 2 && Math.abs(leftCol.top - rightCol.top) <= 2,
            leftColH: Math.round(leftCol.height),
            rightColH: Math.round(rightCol.height),
            colDiffH: Math.round(Math.abs(leftCol.height - rightCol.height)),
            bottomDiffH: Math.round(Math.abs(kRect.bottom - fRect.bottom)),
            flaskNoteOk: Boolean(document.querySelector('#hlpLootFlaskSubNote')?.innerText.trim().length > 10),
            cards2x2: kRect.top >= gRect.bottom - 1 && fRect.top >= iRect.bottom - 1 && Math.abs(gRect.left - kRect.left) <= 2 && Math.abs(iRect.left - fRect.left) <= 2,
            microChips: document.querySelectorAll('#lootGlobalGrid .lm-chips, #lootKindsGrid .lm-chips, #lootIndepGrid .lm-chips, #lootGlobalGrid .qchip, #lootKindsGrid .qchip, #lootIndepGrid .qchip').length,
            sliderCount: sliders.length,
            budgetsOk: [['lGRandomLimit', 32, 1024], ['lGGoldLimit', 0, 5000000]].every(([id, min, max]) => {
              const i = document.getElementById(id);
              return i?.type === 'number' && +i.min === min && +i.max === max && +i.step === 1 && i.checkValidity();
            }) && document.getElementById('lGGoldUsesQ')?.type === 'checkbox',
            inpsOk: numInps.length === 22 && numInps.every(i => { const h = Math.round(i.getBoundingClientRect().height); return h >= 30 && h <= 36; }),
            hintsOk: hints.length === 20 && hints.every(h => h.innerText.trim().length > 0),
            catSharesCount: document.querySelectorAll('#lootKindsCard [data-cat-share], #lootFlaskSubCard [data-cat-share]').length,
            indepRows: document.querySelectorAll('#lootIndepGrid .loot-param-row').length,
            globalRows: document.querySelectorAll('#lootGlobalGrid .loot-param-row').length,
            kindsRows: document.querySelectorAll('#lootKindsGrid .loot-param-row').length,
            flaskSubRows: document.querySelectorAll('#lootFlaskSubGrid .loot-param-row').length,
            hasRawCSharpNames: /DropWeights\.|GameHooks\.|ItemDrops\.|TierPicksHook|GroundItemViewCellsHook/.test(panelText),
            tierPicksOk: ['#lTpCurr', '#lTpCard', '#lTpUniq'].every(sel => !!document.querySelector(sel)),
            tiersCardCount: document.querySelectorAll('#lootSubCategories .loot-tiers-card').length,
            tiersIcoSize: tiersIco ? [Math.round(tiersIco.width), Math.round(tiersIco.height)] : [0, 0],
            tierCells: tierCells.length,
            tier2x2: tierCells.length === 4 && Math.abs(tierCells[0].getBoundingClientRect().top - tierCells[1].getBoundingClientRect().top) <= 2 && tierCells[2].getBoundingClientRect().top > tierCells[0].getBoundingClientRect().bottom - 2,
            tierCountBadges: document.querySelectorAll('#lootTiersCard .loot-tier-count').length,
            tierPresetsOk: tierPresets.length === 12 && tierPresets.every(b => Math.round(b.getBoundingClientRect().height) >= 26),
            tierInpsOk: tierInps.length === 8 && tierInps.every(i => { const h = Math.round(i.getBoundingClientRect().height); return h >= 30 && h <= 36; }),
            overflow: document.documentElement.scrollWidth > window.innerWidth + 1
          };
        })()`);
        console.log('[Chrome Loot 2x2]', lang, width + 'x' + height, `leftCol=${lootGlobalMeta.leftColH}px rightCol=${lootGlobalMeta.rightColH}px diff=${lootGlobalMeta.colDiffH}px bottomDiff=${lootGlobalMeta.bottomDiffH}px`);
        assert(lootGlobalMeta.calcVisible && lootGlobalMeta.calcAboveCards && lootGlobalMeta.calcOneRow && lootGlobalMeta.calcH <= 120, 'Loot Global live summary must sit compactly above cards: ' + JSON.stringify(lootGlobalMeta));
        assert(lootGlobalMeta.twoColTop && lootGlobalMeta.cards2x2 && lootGlobalMeta.colDiffH <= 6 && lootGlobalMeta.bottomDiffH <= 6 && lootGlobalMeta.flaskNoteOk && lootGlobalMeta.microChips === 0 && lootGlobalMeta.sliderCount === 20 && lootGlobalMeta.inpsOk && lootGlobalMeta.hintsOk && lootGlobalMeta.catSharesCount === 7 && lootGlobalMeta.globalRows === 9 && lootGlobalMeta.budgetsOk && lootGlobalMeta.kindsRows === 4 && lootGlobalMeta.indepRows === 7 && lootGlobalMeta.flaskSubRows === 3 && !lootGlobalMeta.hasRawCSharpNames && lootGlobalMeta.tierPicksOk, 'Loot Categories must render balanced equal-height 2x2 cards (diff<=6px) with Flask note and 0 raw C# names: ' + JSON.stringify(lootGlobalMeta));
        if (lootBossShotsDir) {
          await js(`document.querySelector('#lootKindsCard')?.scrollIntoView({ block: 'end' })`);
          await wait(120);
          await saveLootBossShot(`loot-global-${lang}-${width}.png`);
          await js(`window.scrollTo(0, 0)`);
          await wait(80);
        }
        assert(lootGlobalMeta.tiersCardCount === 1 && lootGlobalMeta.tierCells === 4 && lootGlobalMeta.tier2x2 && lootGlobalMeta.tierCountBadges === 4 && lootGlobalMeta.tierPresetsOk && lootGlobalMeta.tierInpsOk && !lootGlobalMeta.overflow, 'Loot Tiers must render 1 unified card with 2x2 dense grid: ' + JSON.stringify(lootGlobalMeta));
        assert.deepEqual(lootGlobalMeta.tiersIcoSize, [28, 28], 'Loot Tiers card icon must be 28x28');

        const overHiddenCheck = await js(`(() => {
          const lrowBadges = [...document.querySelectorAll('#lootSubCategories [data-lrow-over]')];
          const tierBadges = [...document.querySelectorAll('#lootSubCategories [data-tier-over]')];
          const bases = [...document.querySelectorAll('#lootSubCategories .loot-param-base')];
          return {
            lrowCount: lrowBadges.length,
            tierCount: tierBadges.length,
            lrowAllZero: lrowBadges.every(b => b.hidden && b.textContent === '' && b.offsetWidth === 0),
            tierAllZero: tierBadges.every(b => b.hidden && b.textContent === '' && b.offsetWidth === 0),
            basesUntruncated: bases.length >= 14 && bases.every(el => el.scrollWidth <= el.clientWidth + 1)
          };
        })()`);
        assert(overHiddenCheck.lrowCount >= 10 && overHiddenCheck.tierCount === 4 && overHiddenCheck.lrowAllZero && overHiddenCheck.tierAllZero && overHiddenCheck.basesUntruncated, 'In-scale [data-lrow-over]/[data-tier-over] must have offsetWidth === 0 and Base 1x must not truncate: ' + JSON.stringify(overHiddenCheck));

        await setVal('#lGQty', '2', 'input');
        await until(`document.querySelector('#lootCalcGrid .loot-live-col.is-normal .val.boosted')?.innerText === '×2.00' && !document.querySelector('#btnResetLootGlobal').disabled`, 'editing global IIQ updates live summary and enables group reset');
        const modRowAlign = await js(`(() => {
          const inp = document.querySelector('#lGQty').getBoundingClientRect();
          const rst = document.querySelector('[data-lrow-reset="lGQty"]').getBoundingClientRect();
          const badge = document.querySelector('[data-lrow-over="lGQty"]');
          return { sameLine: Math.abs((inp.top + inp.bottom) / 2 - (rst.top + rst.bottom) / 2) <= 4, badgeW: badge.offsetWidth, badgeHidden: badge.hidden };
        })()`);
        assert(modRowAlign.sameLine && modRowAlign.badgeW === 0 && modRowAlign.badgeHidden, 'Modified in-scale #lGQty reset button must stay inline with input and keep badge hidden: ' + JSON.stringify(modRowAlign));
        await click('#btnResetLootGlobal');
        await until(`document.querySelector('#lootCalcGrid .loot-live-col.is-normal .val')?.innerText === '×1.00' && document.querySelector('#btnResetLootGlobal').disabled`, 'global group reset restores IIQ to 1.00');

        // Independent multipliers + live pool share % calculation + 0 EN Cyrillic + optional screenshot
        await setVal('#lIndUniq', '3', 'input');
        await setVal('#lIndFlasks', '0.3', 'input');
        await until(`!document.querySelector('#btnResetLootIndep').disabled && document.querySelector('#btnResetLootIndep').innerText.includes('2')`, 'editing independent multipliers enables card reset with edit count 2');
        await setVal('#lKFlasks', '0.3', 'input');
        await setVal('#lKEquip', '0.5', 'input');
        await until(`document.querySelector('[data-cat-share="flasks"]')?.innerText.includes('3.4%') && document.querySelector('[data-cat-share="flasks"]')?.innerText.includes('6.8%')`, 'category share text updates live for Flasks=0.3 & Equipment=0.5');
        if (lang === 'en') {
          const lootSubText = await js(`document.querySelector('#lootSubCategories').innerText`);
          assert.doesNotMatch(lootSubText, /[А-Яа-яЁё]/, 'Loot Categories EN must contain 0 Cyrillic');
        }
        if (process.env.BS_WAVE3_SHOTS) {
          fs.mkdirSync(process.env.BS_WAVE3_SHOTS, { recursive: true });
          await js(`document.querySelector('#lootGlobalCard')?.scrollIntoView({ block: 'start', behavior: 'instant' })`);
          await wait(120);
          const shotLoot = await send('Page.captureScreenshot', { format: 'png' });
          fs.writeFileSync(path.join(process.env.BS_WAVE3_SHOTS, `loot-${lang}-${width}.png`), Buffer.from(shotLoot.data, 'base64'));
        }
        await click('#btnResetLootIndep');
        await until(`document.querySelector('#lIndUniq').value === '1' && document.querySelector('#btnResetLootIndep').disabled`, 'indep group reset restores defaults');
        await click('#btnResetLootKinds');
        await until(`document.querySelector('[data-cat-share="flasks"]')?.innerText.includes('8.0%') && document.querySelector('#btnResetLootKinds').disabled`, 'kinds group reset restores vanilla 8.0% flask share');

        await js(`window.scrollTo(0, 260)`);
        await click('#lSubMonsters');
        await until(`!document.querySelector('#lootSubMonsters').classList.contains('hidden')`, 'loot monsters subtab opens');
        const lootSubMonstersMeta = await js(`(() => {
          const studioHdr = document.querySelector('#studioHeader').getBoundingClientRect();
          const pageHdr = document.querySelector('#panelLoot > .bs-page-header').getBoundingClientRect();
          const cards = [...document.querySelectorAll('#lootSubMonsters .loot-card')];
          const icons = [...document.querySelectorAll('#lootSubMonsters .loot-group-ico')].map(el => [Math.round(el.getBoundingClientRect().width), Math.round(el.getBoundingClientRect().height)]);
          return {
            hdrNotClipped: pageHdr.top >= studioHdr.bottom - 1,
            hasSummaryStrip: !!document.querySelector('#lootSummaryStrip'),
            detailsCount: document.querySelectorAll('#lootSubMonsters details').length,
            lootTabs: document.querySelectorAll('#pageLoot .route-nav [data-route]').length,
            tableCount: document.querySelectorAll('#lootSubMonsters table').length,
            calcVisible: !document.querySelector('#lootLiveSummaryCard').classList.contains('hidden'),
            cardCount: cards.length,
            iconsOk: icons.length === 5 && icons.every(([w, h]) => w === 28 && h === 28),
            cardsColText: document.querySelector('#lootCardGrpBase .loot-prof-hdr')?.innerText || '',
            overflow: document.documentElement.scrollWidth > window.innerWidth + 1
          };
        })()`);
        assert(lootSubMonstersMeta.hdrNotClipped && lootSubMonstersMeta.calcVisible && !lootSubMonstersMeta.hasSummaryStrip && lootSubMonstersMeta.detailsCount === 0 && lootSubMonstersMeta.lootTabs === 6 && lootSubMonstersMeta.tableCount === 0, 'Loot Monsters subtab must keep header unclipped with no summary strip, <details>, or <table>: ' + JSON.stringify(lootSubMonstersMeta));
        assert(lootSubMonstersMeta.cardCount === 5 && lootSubMonstersMeta.iconsOk && !lootSubMonstersMeta.cardsColText.includes('ГАД. К.') && !lootSubMonstersMeta.overflow, 'Loot Monsters subtab must render 5 cards with 28x28 icons and full Cards header without overflow: ' + JSON.stringify(lootSubMonstersMeta));

        await setVal('#lootCardGrpBase input[data-lp="normal"][data-field="quantity"]', '2', 'input');
        await until(`document.querySelector('#lootCalcGrid .loot-live-col.is-normal .val.boosted')?.innerText === '×2.00' && !document.querySelector('[data-lp-group-reset="base"]').disabled`, 'editing normal IIQ updates live summary and enables group reset');
        await click('[data-lp-group-reset="base"]');
        await until(`document.querySelector('#lootCalcGrid .loot-live-col.is-normal .val')?.innerText === '×1.00' && document.querySelector('[data-lp-group-reset="base"]').disabled`, 'group reset restores normal IIQ to 1.00');

        await js(`window.scrollTo(0, 260)`);
        await click('#lSubItems');
        await until(`!document.querySelector('#lootSubItems').classList.contains('hidden') && document.querySelectorAll('#lootItemList .loot-catalog-table tbody tr').length >= 2`, 'loot items catalog table renders');
        const lootSub3Meta = await js(`(() => {
          const studioHdr = document.querySelector('#studioHeader').getBoundingClientRect();
          const pageHdr = document.querySelector('#panelLoot > .bs-page-header').getBoundingClientRect();
          const wrap = document.querySelector('#lootItemList');
          const th = document.querySelector('#lootItemList .loot-catalog-table thead th');
          const ico = document.querySelector('#lootItemList .loot-ico-frame')?.getBoundingClientRect();
          const search = document.querySelector('#lootItemSearch');
          const sort = document.querySelector('#lootItemSort');
          const segBtns = [...document.querySelectorAll('#lootItemCatFilters .loot-seg-btn')];
          const toggles = [...document.querySelectorAll('#lootSubItems .loot-items-subbar input.bs-toggle')];
          const zoneBtns = [...document.querySelectorAll('#lootZoneBtns button')];
          const zoneInp = document.querySelector('#lootZoneInput');
          return {
            hdrNotClipped: pageHdr.top >= studioHdr.bottom - 1,
            liveSummaryHidden: document.querySelector('#lootLiveSummaryCard').classList.contains('hidden'),
            wrapMaxH: parseFloat(getComputedStyle(wrap).maxHeight) || 0,
            stickyTh: th ? getComputedStyle(th).position : '',
            icoSize: ico ? [Math.round(ico.width), Math.round(ico.height)] : [0, 0],
            primaryInTable: document.querySelectorAll('#lootItemList .btn.primary').length,
            hasCurrencyName: !!document.querySelector('#lootItemList .loot-item-name.is-currency'),
            padLeft: parseFloat(getComputedStyle(search).paddingLeft) || 0,
            searchH: Math.round(search.getBoundingClientRect().height),
            sortH: Math.round(sort.getBoundingClientRect().height),
            segOk: segBtns.length === 4 && segBtns.every(b => Math.round(b.getBoundingClientRect().height) >= 32),
            togglesOk: toggles.length === 3,
            zoneOk: zoneBtns.length === 4 && zoneBtns.every(b => Math.round(b.getBoundingClientRect().height) >= 30) && Math.round(zoneInp.getBoundingClientRect().height) >= 30,
            hasSearchIco: !!document.querySelector('#lootSubItems .loot-search-ico'),
            overflow: document.documentElement.scrollWidth > window.innerWidth + 1
          };
        })()`);
        assert(lootSub3Meta.hdrNotClipped && lootSub3Meta.liveSummaryHidden, 'Loot Items subtab must keep header unclipped and hide live summary: ' + JSON.stringify(lootSub3Meta));
        assert(lootSub3Meta.wrapMaxH > 0 && lootSub3Meta.wrapMaxH <= 680 && lootSub3Meta.stickyTh === 'sticky', 'Loot catalog table must scroll with sticky header: ' + JSON.stringify(lootSub3Meta));
        assert.deepEqual(lootSub3Meta.icoSize, [32, 32], 'Loot catalog row icon must be 32x32');
        assert(lootSub3Meta.primaryInTable === 0 && lootSub3Meta.hasCurrencyName && lootSub3Meta.padLeft >= 36 && lootSub3Meta.hasSearchIco, 'Loot catalog must use secondary apply buttons, PoE colors, and >=36px search padding: ' + JSON.stringify(lootSub3Meta));
        assert(lootSub3Meta.searchH >= 32 && lootSub3Meta.sortH >= 32 && lootSub3Meta.segOk && lootSub3Meta.togglesOk && lootSub3Meta.zoneOk && !lootSub3Meta.overflow, 'Loot Items toolbar controls must meet standard >=30-34px sizes without overflow: ' + JSON.stringify(lootSub3Meta));

        await click('#lootItemCatFilters [data-licat="unique"]');
        await until(`document.querySelector('#lootItemList .loot-item-name.is-unique') !== null`, 'loot unique catalog renders');
        await click('#lootItemList [data-lu-toggle="UniqueItem1"]');
        await until(`!document.querySelector('#lootItemList tr[data-lu-src-for="UniqueItem1"]').classList.contains('hidden')`, 'loot unique sources row expands');

        // Mode 2: Exciting & Smart Loot (test scrolled view-btn & subtab switches for zero header clipping + no chip tower)
        await js(`window.scrollTo(0, 300)`);
        await click('#pageLoot .view-btn[data-open="exciting"]');
        await until(`!document.querySelector('#panelExciting').classList.contains('hidden') && typeof excitingLoaded !== 'undefined' && excitingLoaded`, 'exciting panel loaded');
        assert(await js(`window.scrollY === 0 && document.querySelector('#pageLoot .view-switch').getBoundingClientRect().top >= document.querySelector('#studioHeader').getBoundingClientRect().bottom - 1`), 'Switching to Exciting via view-btn must reset scroll and not clip header');
        assert(await js(`document.querySelectorAll('#excSubWellRolled .loot-group-ico').length >= 2 && document.documentElement.scrollWidth <= window.innerWidth + 1`), 'Exciting Sub 1 must render >=2 cards with 28x28 icons and no overflow');
        await js(`window.scrollTo(0, 260)`);
        await click('#eSubScaling');
        await until(`!document.querySelector('#excSubScaling').classList.contains('hidden') && document.querySelectorAll('#excCalcGrid .loot-live-col').length === 4`, 'exciting scaling subtab renders 4-col live preview');
        assert(await js(`window.scrollY === 0 && document.querySelector('#panelExciting > .bs-page-header').getBoundingClientRect().top >= document.querySelector('#studioHeader').getBoundingClientRect().bottom - 1`), 'Switching Exciting subtab after scroll must reset scroll and keep header unclipped');
        assert(await js(`document.querySelectorAll('#excSubScaling table').length === 0 && document.querySelectorAll('#excSubScaling .loot-card').length === 4 && document.querySelectorAll('#excSourceMultGrid .qchip').length === 0 && document.querySelectorAll('#excSourceMultGrid input[type="range"]').length === 3 && document.documentElement.scrollWidth <= window.innerWidth + 1`), 'Exciting Sub 4 must render 4 cards with 3 slider rows (no chip tower) and no overflow');

        // Mode 3: Loot Generator
        await js(`window.scrollTo(0, 260)`);
        await click('#pageLoot .view-btn[data-open="lootgenerator"]');
        await until(`!document.querySelector('#panelLootGenerator').classList.contains('hidden')`, 'loot generator panel opens');
        assert(await js(`window.scrollY === 0 && document.querySelector('#pageLoot .view-switch').getBoundingClientRect().top >= document.querySelector('#studioHeader').getBoundingClientRect().bottom - 1`), 'Switching to Loot Generator via view-btn must reset scroll and keep header unclipped');
        await click('#simRun');
        await until(`!document.querySelector('#simResult').classList.contains('hidden') && document.querySelectorAll('#simRows tr.sim-row').length === 3`, 'loot generator simulation renders 3 rows');
        const simMeta = await js(`(() => {
          const ico = document.querySelector('#simRows .sim-ico-frame')?.getBoundingClientRect();
          return {
            metricsCount: document.querySelectorAll('#simMetrics .sim-metric').length,
            icoSize: ico ? [Math.round(ico.width), Math.round(ico.height)] : [0, 0],
            hasUniqueCls: !!document.querySelector('#simRows .sim-item-name.sim-Unique'),
            hasCurrencyCls: !!document.querySelector('#simRows .sim-item-name.sim-Currency'),
            overflow: document.documentElement.scrollWidth > window.innerWidth + 1
          };
        })()`);
        assert(simMeta.metricsCount === 6 && simMeta.hasUniqueCls && simMeta.hasCurrencyCls && !simMeta.overflow, 'Loot Generator must render 6 metrics and PoE rarity classes without overflow: ' + JSON.stringify(simMeta));
        assert.deepEqual(simMeta.icoSize, [24, 24], 'Loot Generator row icon must be 24x24');

        assert(await js(`document.documentElement.scrollWidth <= window.innerWidth + 1`), 'Admin horizontal overflow check ' + lang + ' ' + width);

        // 1g) E2E Save Verification for Loot Items & Sources + Partial Section Save Isolation + Zero-Shift
        await click('#tabBtnLoot');
        await click('#pageLoot .view-btn[data-open="loot"]');
        await click('#lSubCategories');
        await until(`!document.querySelector('#panelLoot').classList.contains('hidden') && document.querySelector('#bsUnsavedBar').inert === true`, 'loot panel active and hidden unsaved bar inert');
        const lootCleaned = await js(`(() => ({
          hasAnchors: !!document.querySelector('#panelLoot #lootQuickAnchors'),
          hasFs: !!document.querySelector('#panelLoot #lootFullStackCard'),
          hasAc: !!document.querySelector('#panelLoot #lootAntiClutterCard'),
          hasSi: !!document.querySelector('#panelLoot #lootSmartIdCard')
        }))()`);
        assert(!lootCleaned.hasAnchors && !lootCleaned.hasFs && !lootCleaned.hasAc && !lootCleaned.hasSi,
          'QoL cards and quick anchors must be moved out of #panelLoot: ' + JSON.stringify(lootCleaned));
        const qtyTopBefore = await js(`Math.round(document.querySelector('#lGQty').getBoundingClientRect().top)`);
        await setVal('#lGQty', '3', 'input');
        const qtyTopAfter = await js(`Math.round(document.querySelector('#lGQty').getBoundingClientRect().top)`);
        assert(Math.abs(qtyTopAfter - qtyTopBefore) <= 1, `Editing #lGQty must not shift layout vertically (${qtyTopBefore} -> ${qtyTopAfter})`);
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden') && document.querySelector('#bsUnsavedBar').inert === false && document.querySelector('#bsUnsavedCount').textContent === '1'`, 'loot unsaved bar active with count 1');
        await discardChanges();
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && document.querySelector('#bsUnsavedBar').inert === true`, 'loot discard hides and inerts unsaved bar');
        assert.equal(await js(`Number(document.querySelector('#lGQty').value)`), 1, 'loot discard reverts unsaved #lGQty to 1');

        // QoL subtab (#tabBtnCampaign -> qol default): all 4 QoL cards, Full Stack UX, partial save, Ctrl+F5 reload & unified Save
        await click('#tabBtnCampaign');
        await click('#pageCampaign .view-btn[data-open="qol"]');
        await until(`!document.querySelector('#panelQol').classList.contains('hidden') && typeof qolConvenienceLoaded !== 'undefined' && qolConvenienceLoaded && typeof lootLoaded !== 'undefined' && lootLoaded && typeof v14Limits !== 'undefined' && v14Limits.isLoaded() && document.querySelector('#bsUnsavedBar').inert === true`, 'QoL panel active with all 6 cards mounted');
        const qolLayout = await js(`(() => ({
          anchors: document.querySelectorAll('#qolQuickAnchors .bs-anchor-btn').length,
          conv: !!document.querySelector('#panelQol #qolConvenienceCard'),
          fs: !!document.querySelector('#panelQol #lootFullStackCard'),
          ac: !!document.querySelector('#panelQol #lootAntiClutterCard'),
          si: !!document.querySelector('#panelQol #lootSmartIdCard'),
          deposit: !!document.querySelector('#qolQuickAnchors #btnJumpQolDeposit') && !!document.querySelector('#panelQol #v1448Card #v1448Title'),
          limitsBtn: !!document.querySelector('#qolQuickAnchors #btnJumpQolLimits'),
          limitsCard: !!document.querySelector('#panelQol #v1421Card'),
          limitsTitle: document.querySelector('#v1421Title')?.textContent?.trim() || '',
          limitsMoreOpen: !!document.querySelector('#v1421MoreDetails')?.open,
          limitsOn: !!document.querySelector('#v1421On')?.checked,
          petsBtn: !!document.querySelector('#panelQol #btnQolJumpPets'),
          overflow: document.documentElement.scrollWidth > window.innerWidth + 1,
          hasCyr: /[А-Яа-яЁё]/.test(document.querySelector('#v1421Card')?.innerText || '')
        }))()`);
        assert(qolLayout.anchors === 6 && qolLayout.deposit && qolLayout.conv && qolLayout.fs && qolLayout.ac && qolLayout.si && qolLayout.limitsBtn && qolLayout.limitsCard && qolLayout.limitsTitle.length > 0 && !qolLayout.limitsMoreOpen && !qolLayout.limitsOn && qolLayout.petsBtn && !qolLayout.overflow && (lang === 'ru' || !qolLayout.hasCyr),
          'QoL panel must host 6 quick anchors, all 6 QoL cards (incl. V14-21 and V14-48), neutral defaults, and 0 EN Cyrillic: ' + JSON.stringify(qolLayout));
        await click('#btnJumpQolDeposit');
        await until("location.hash === '#qol/deposit' && document.querySelector('#v1448Body input[type=checkbox]')?.disabled", 'V14-48 unbound QoL owner');
        assert(await js("document.documentElement.scrollWidth <= innerWidth+1 && document.querySelector('#v1448Card').offsetWidth > 0"), 'V14-48 layout');
        await click('#pageCampaign [data-open=qol]');
        await click('#btnJumpQolConv');
        const fsNeutral = await js(`(() => {
          const rows = [...document.querySelectorAll('#lootFsGrid [data-fs-row]')].map(r => {
            const k = r.dataset.fsRow;
            const sel = r.querySelector('[data-fs-mode]');
            const ch = r.querySelector('[data-fs-chance]');
            const hint = r.querySelector('[data-fs-chance-hint]');
            return { k, mode: sel?.value, chHidden: ch?.hidden, chW: ch?.offsetWidth || 0, hint: hint?.textContent?.trim() || '' };
          });
          return {
            enabled: document.querySelector('#lFsEnabled').checked,
            help: document.querySelector('#hlpLootFs').textContent,
            rows
          };
        })()`);
        assert.equal(fsNeutral.enabled, false, 'Full Stack master toggle starts off');
        assert(fsNeutral.rows.length === 6 && fsNeutral.rows.every(r => r.mode === 'off' && r.chHidden && r.chW === 0 && !/каждый дроп|every drop/i.test(r.hint)),
          'Inactive Full Stack rows must show Off with hidden chance input and no every-drop hint: ' + JSON.stringify(fsNeutral));
        assert(/увеличенные стопки пропускают Merge|enlarged stacks skip Merge/i.test(fsNeutral.help)
          && /после промаха.+порог|missed roll.+threshold/i.test(fsNeutral.help),
          'Full Stack explains Merge both on an increase and on a missed roll: ' + fsNeutral.help);
        for (const tid of ['#lAcMergeEnabled', '#lAcDeleteEnabled', '#lSiEnabled', '#lFsEnabled']) {
          const before = await js(`document.querySelector(${JSON.stringify(tid)}).checked`);
          await realMouseClick(tid);
          const mid = await js(`document.querySelector(${JSON.stringify(tid)}).checked`);
          await realMouseClick(tid);
          const after = await js(`document.querySelector(${JSON.stringify(tid)}).checked`);
          assert(mid === !before && after === before, `Real mouse click failed to toggle ${tid}: ${before} -> ${mid} -> ${after}`);
        }
        await setVal('#lootFsGrid [data-fs-mode="currency"]', 'full', 'change');
        const fsAuto = await js(`(() => ({
          ch: document.querySelector('#lootFsGrid [data-fs-chance="currency"]').value,
          hint: document.querySelector('#lootFsGrid [data-fs-chance-hint="currency"]').textContent.trim(),
          warnVisible: !document.querySelector('#lootFsMasterWarning').classList.contains('hidden'),
          badge: document.querySelector('#lootFsBadge').textContent.trim()
        }))()`);
        assert(fsAuto.ch === '100' && /каждый дроп|every drop/i.test(fsAuto.hint) && fsAuto.warnVisible,
          'Switching Full Stack row from Off to Full must auto-set 100% and warn while master toggle is off: ' + JSON.stringify(fsAuto));
        await setVal('#lootFsGrid [data-fs-chance="currency"]', '50', 'input');
        assert.match(await js(`document.querySelector('#lootFsGrid [data-fs-chance-hint="currency"]').textContent.trim()`), /50%/, '50% chance hint updates live');
        await realMouseClick('#lFsEnabled');
        await click('#btnSaveFullStack');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'Full Stack save with enabled:true persisted');
        assert(mockLootConfig.fullStackDrops?.enabled === true && mockLootConfig.fullStackDrops?.currency?.chancePct === 50,
          'Full Stack save payload must persist enabled:true and chancePct:50: ' + JSON.stringify(mockLootConfig.fullStackDrops));
        await realMouseClick('#lFsEnabled');
        await click('#btnSaveFullStack');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'Disabling Full Stack keeps saved rule');
        assert(mockLootConfig.fullStackDrops?.enabled === false && mockLootConfig.fullStackDrops?.currency?.chancePct === 50,
          'Disabling Full Stack must keep saved rule: ' + JSON.stringify(mockLootConfig.fullStackDrops));
        assert.match(await js(`document.querySelector('#lootFsBadge').textContent.trim()`), /Выкл\.|Off/, 'Disabled Full Stack with saved rule shows Off · rules badge');
        await click('#lootFsGrid [data-fs-reset="currency"]');
        await click('#btnSaveFullStack');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'Full Stack restored to neutral vanilla');
        assert(mockLootConfig.fullStackDrops?.enabled === false && mockLootConfig.fullStackDrops?.currency?.chancePct === 0,
          'Full Stack reset must restore neutral vanilla: ' + JSON.stringify(mockLootConfig.fullStackDrops));
        await click('#tabBtnContent');
        const affHiddenDisplay = await js(`(() => { const el = document.querySelector('#aff-twwtDropWeight')?.closest('[hidden]'); return el ? getComputedStyle(el).display : 'none'; })()`);
        assert.equal(affHiddenDisplay, 'none', 'Hidden field aff-twwtDropWeight must compute display:none');
        await click('#tabBtnCampaign');
        await click('#pageCampaign .view-btn[data-open="qol"]');
        await until(`!document.querySelector('#panelQol').classList.contains('hidden') && document.querySelector('#bsUnsavedBar').inert === true`, 'QoL panel restored');
        // Partial QoL save preserves unrelated Convenience draft
        const doorsOrig = await js(`document.querySelector('#qolAutoOpenDoors').checked`);
        await realMouseClick('#qolAutoOpenDoors');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden') && document.querySelector('#bsUnsavedCount').textContent === '1'`, 'QoL unsaved bar active with count 1');
        await click('#lSiEnabled');
        await until(`document.querySelector('#bsUnsavedCount').textContent === '2'`, 'QoL unsaved bar count reaches 2 after toggling Smart Identify');
        await click('#btnSaveSmartId');
        await until(`document.querySelector('#bsUnsavedCount').textContent === '1' && !document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'saving Smart Identify keeps #qolAutoOpenDoors draft dirty (count 1)');
        assert.equal(await js(`document.querySelector('#qolAutoOpenDoors').checked`), !doorsOrig, '#qolAutoOpenDoors draft preserved after partial Smart Identify save');
        await click('#btnSaveFullStack');
        await until(`document.querySelector('#bsUnsavedCount').textContent === '1' && !document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'saving unchanged Full Stack Drops keeps #qolAutoOpenDoors draft dirty (count 1)');
        await discardChanges();
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && document.querySelector('#bsUnsavedBar').inert === true`, 'QoL discard hides and inerts unsaved bar');
        assert.equal(await js(`document.querySelector('#qolAutoOpenDoors').checked`), doorsOrig, 'QoL discard reverts unsaved #qolAutoOpenDoors');
        assert.equal(await js(`document.querySelector('#lSiEnabled').checked`), true, 'QoL discard preserves already-saved #lSiEnabled');
        await click('#lSiEnabled');
        await click('#btnSaveSmartId');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && !document.querySelector('#lSiEnabled').checked`, 'Smart Identify restored to off');

        // Regression test: all 4 QoL loot toggles stay ON across pause, dedicated saves, Ctrl+F5 reload, and unified #btnUnsavedSave
        const lootToggleIds = ['#lFsEnabled', '#lAcMergeEnabled', '#lAcDeleteEnabled', '#lSiEnabled'];
        for (const tid of lootToggleIds) {
          await realMouseClick(tid);
        }
        await wait(900);
        const stayedOn = await js(`(${JSON.stringify(lootToggleIds)}).every(sel => document.querySelector(sel)?.checked === true)`);
        assert.equal(stayedOn, true, 'All 4 QoL drop toggles must stay ON after click + pause without bouncing back');
        await click('#btnSaveFullStack');
        const antiRoute = '/api/loot/anticlutter/save';
        const antiBefore = hits(antiRoute);
        await click('#btnSaveAntiClutter');
        await until(`document.querySelector('#bsConfirmDialog')?.open && document.querySelector('#btnSaveAntiClutter').disabled`, 'server-side deletion needs explicit confirmation');
        assert.match(await js("document.querySelector('#bsConfirmDialog').innerText"), lang === 'ru' ? /всех игроков.*S[0-6]/s : /all players.*S[0-6]/s);
        await js(`document.querySelector('#bsConfirmDialog').dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }))`);
        await until(`!document.querySelector('#bsConfirmDialog').open && !document.querySelector('#btnSaveAntiClutter').disabled && document.querySelector('#lAcDeleteEnabled').checked`, 'cancel preserves the draft and restores the button');
        assert.equal(hits(antiRoute), antiBefore, 'cancellation sent no AntiClutter save');
        await click('#btnSaveAntiClutter');
        await until(`document.querySelector('#bsConfirmDialog')?.open`, 'deletion prompt reopens');
        await js(`document.querySelector('#bsConfirmDialog').dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }))`);
        await until(`!document.querySelector('#btnSaveAntiClutter').disabled`, 'confirmed AntiClutter save completed');
        assert.equal(hits(antiRoute), antiBefore + 1, 'confirmed the server filter once');
        await click('#btnSaveSmartId');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'All 4 QoL drop toggles saved via section buttons');
        await reload(true);
        await until(`typeof lootLoaded !== 'undefined' && lootLoaded && typeof qolConvenienceLoaded !== 'undefined' && qolConvenienceLoaded && !document.querySelector('#panelQol').classList.contains('hidden')`, 'QoL panel reloaded after Ctrl+F5');
        const persistedAfterReload = await js(`(${JSON.stringify(lootToggleIds)}).map(sel => [sel, document.querySelector(sel)?.checked])`);
        assert(persistedAfterReload.every(([, v]) => v === true),
          'All 4 QoL drop toggles must remain ON after reload: ' + JSON.stringify(persistedAfterReload));
        // Toggle all 4 back OFF and save via unified #btnUnsavedSave (must not bounce back to ON!)
        for (const tid of lootToggleIds) {
          await realMouseClick(tid);
        }
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'QoL unsaved bar visible for unified save');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'Unified QoL #btnUnsavedSave persists dirty drop toggles');
        const allOffAfterMainSave = await js(`(${JSON.stringify(lootToggleIds)}).every(sel => document.querySelector(sel)?.checked === false)`);
        assert.equal(allOffAfterMainSave, true, 'All 4 QoL drop toggles must persist cleanly via #btnUnsavedSave without snapping back');

        await click('#tabBtnLoot');
        await click('#pageLoot .view-btn[data-open="loot"]');
        await click('#lSubCategories');
        await until(`!document.querySelector('#panelLoot').classList.contains('hidden')`, 'loot panel active for above-scale test');

        await setVal('#lGQty', '20', 'input');
        const lrowOverOn = await js(`(() => {
          const b = document.querySelector('[data-lrow-over="lGQty"]');
          const inp = document.querySelector('#lGQty').getBoundingClientRect();
          const rst = document.querySelector('[data-lrow-reset="lGQty"]').getBoundingClientRect();
          const base = document.querySelector('#fld_lGQty .loot-param-base');
          return { hidden: b.hidden, w: b.offsetWidth, text: b.textContent, sameLine: Math.abs((inp.top + inp.bottom) / 2 - (rst.top + rst.bottom) / 2) <= 4, baseOk: !!base && base.scrollWidth <= base.clientWidth + 1 };
        })()`);
        assert(!lrowOverOn.hidden && lrowOverOn.w > 0 && lrowOverOn.text.includes('20') && lrowOverOn.sameLine && lrowOverOn.baseOk, 'Global multiplier 20 shows above-scale badge without breaking row: ' + JSON.stringify(lrowOverOn));
        await setVal('#lGQty', '1', 'input');
        const lrowOverOff = await js(`(() => { const b = document.querySelector('[data-lrow-over="lGQty"]'); return { hidden: b.hidden, w: b.offsetWidth, text: b.textContent }; })()`);
        assert(lrowOverOff.hidden && lrowOverOff.w === 0 && lrowOverOff.text === '', 'Global multiplier 1 hides above-scale badge with offsetWidth === 0: ' + JSON.stringify(lrowOverOff));

        await setVal('#lTierCurrMult', '20', 'input');
        const tierOverOn = await js(`(() => {
          const b = document.querySelector('[data-tier-over="lTierCurrMult"]');
          const inp = document.querySelector('#lTierCurrMult').getBoundingClientRect();
          const rst = document.querySelector('[data-tier-reset="curr"]').getBoundingClientRect();
          const base = document.querySelector('#tierCardCurr .loot-param-base');
          return { hidden: b.hidden, w: b.offsetWidth, text: b.textContent, sameLine: Math.abs((inp.top + inp.bottom) / 2 - (rst.top + rst.bottom) / 2) <= 4, baseOk: !!base && base.scrollWidth <= base.clientWidth + 1 };
        })()`);
        assert(!tierOverOn.hidden && tierOverOn.w > 0 && tierOverOn.text.includes('20') && tierOverOn.sameLine && tierOverOn.baseOk, 'Tier multiplier 20 shows explicit above-scale badge without breaking row: ' + JSON.stringify(tierOverOn));
        await setVal('#lTierCurrMult', '1', 'input');
        const tierOverOff = await js(`(() => { const b = document.querySelector('[data-tier-over="lTierCurrMult"]'); return { hidden: b.hidden, w: b.offsetWidth, text: b.textContent }; })()`);
        assert(tierOverOff.hidden && tierOverOff.w === 0 && tierOverOff.text === '', 'Tier multiplier 1 hides above-scale badge with offsetWidth === 0: ' + JSON.stringify(tierOverOff));

        await setVal('#lGQty', '1.5', 'input');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'unsaved bar appears on loot multiplier edit');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && Number(document.querySelector('#lGQty').value) === 1.5`, 'unsaved bar saves loot config');

        // Verify #studioFindLabel no-truncation, #presetModal dialog focus return, #uniqueEditorCard no overflow, Harvest 0.05 sync, and Lab Enchant Orb pool + 503 retry
        assert(await js(`(() => { const el = document.querySelector('#studioFindLabel'); return !!el && el.scrollWidth <= el.clientWidth + 1; })()`), '#studioFindLabel must not truncate at ' + width);
        await js(`document.querySelector('#btnLeagueProfiles').focus()`);
        await click('#btnLeagueProfiles');
        await until(`document.querySelector('#presetModal')?.open === true && document.querySelector('#presetModal').contains(document.activeElement)`, '#presetModal opens as top-layer dialog and moves focus inside');
        await js(`document.querySelector('#presetModal').dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }))`);
        await until(`document.querySelector('#presetModal').classList.contains('hidden') && document.activeElement?.id === 'btnLeagueProfiles'`, 'Esc closes #presetModal and restores focus to #btnLeagueProfiles');

        await click('#tabBtnUniques');
        await until(`!document.querySelector('#uniqueEditor').classList.contains('hidden')`, 'unique editor visible');
        assert(await js(`(() => { const c = document.querySelector('#uniqueEditorCard'); const s = document.querySelector('#panelUniques'); return c.scrollWidth <= c.clientWidth + 1 && s.scrollWidth <= s.clientWidth + 1; })()`), 'No uniqueEditorCard overflow');

        await click('#tabBtnCrafting');
        await until(`!document.querySelector('#panelCrafting').classList.contains('hidden') && craftingLoaded`, 'crafting loaded for Harvest & Lab Orb checks');
        await click('#cSubBench');
        await setVal('#cHarvestCostMult', '1.15', 'input');
        assert.equal(await js(`document.querySelector('#cHarvestCostMultRange').value`), '1.15', 'Harvest slider syncs 1.15 with 0.05 step');
        assert.equal(await js(`document.querySelector('#cHarvestCostBadge').textContent`), '×1.15', 'Harvest badge displays ×1.15');
        await setVal('#cHarvestCostMult', '1', 'input');

        await click('#tabBtnContent');
        await click('#pageContent #cSubLabOrb');
        await until(`document.querySelectorAll('#labOrbPoolBody tr .lab-orb-desc').length === 1`, 'Labyrinth Enchant Orb pool loads initial helmet enchantments');
        assert(await js(`location.hash === '#content/laborb' && !!document.querySelector('#pageContent [data-open=laborb].active') &&
          !document.querySelector('#panelCrafting').offsetWidth && document.querySelector('#btnLabOrbReset').offsetWidth > 0`),
          'Orb must be separate from crafting controls');
        failNextLabOrbPool503 = true;
        allowExpected503Url = '/api/crafting/lab-orb/pool';
        await setVal('#labOrbPoolSlot', 'boots', 'change');
        await until(`document.querySelector('#labOrbPoolBody tr[data-lab-orb-state="error"] [data-lab-orb-retry]') !== null`, 'Lab Orb pool 503 renders retry state');
        failNextLabOrbPool503 = false;
        allowExpected503Url = '';
        await click('#labOrbPoolBody [data-lab-orb-retry]');
        await until(`document.querySelector('#labOrbPoolBody .lab-orb-desc')?.textContent.includes('Movement Speed')`, 'Lab Orb pool retry recovers after 503');
        await setVal('#labOrbPoolSlot', 'all', 'change');
        await setVal('#labOrbPoolSearch', 'zzz_no_match', 'input');
        await until(`document.querySelector('#labOrbPoolBody tr[data-lab-orb-state="empty"]') !== null && !document.querySelector('#labOrbPoolBody [data-lab-orb-retry]')`, 'Lab Orb empty search renders distinct empty state without retry');
        await setVal('#labOrbPoolSearch', '', 'input');
        await setVal('#labOrbPoolSlot', 'helmet', 'change');
        await until(`document.querySelectorAll('#labOrbPoolBody tr .lab-orb-desc').length === 1`, 'Lab Orb pool restored to helmet');

        // Admin URL hash sync on navigation + F5 reload
        await send('Page.navigate', { url: 'http://localhost:7075/#loot' });
        await until(`!document.querySelector('#groupLoot').classList.contains('hidden')`, 'admin opened at #loot');
        await click('#tabBtnConsole');
        await click('#conSubBtnConsole');
        await until(`document.querySelector('#panelConsole:not(.hidden) #conSubBtnConsole.active') && location.hash === '#server/tools'`, 'clicking Console updates URL hash to #console');
        await reload();
        await until(`document.querySelector('#panelConsole:not(.hidden) #conSubBtnConsole.active') && location.hash === '#server/tools'`, 'F5 after switching #loot -> Console keeps Console open');
        await click('#tabBtnLoot');
        await click('#pageLoot .view-btn[data-open="loot"]');
        await until(`!document.querySelector('#panelLoot').classList.contains('hidden')`, 'returned to loot for catalog checks');

        await click('#lSubItems');
        await click('#lootItemCatFilters button[data-licat="currency"]');
        await until(`!document.querySelector('#lootSubItems').classList.contains('hidden') && document.querySelectorAll('#lootItemList input[data-li-val]').length >= 2`, 'loot items subtab loaded');

        // Test row check button (✓), 0×, and ↺ on Divine Orb
        await setVal('#lootItemList input[data-li-val="Metadata/Items/Currency/CurrencyModValues"]', '2.5', 'input');
        await click('#lootItemList button[data-li-save="Metadata/Items/Currency/CurrencyModValues"]');
        await until(`document.querySelector('#lootItemList tr[data-li-id="Metadata/Items/Currency/CurrencyModValues"]')?.classList.contains('modified')`, 'row checkmark saves Divine Orb weight');
        await click('#lootItemList button[data-li-zero="Metadata/Items/Currency/CurrencyModValues"]');
        await until(`Number(document.querySelector('#lootItemList input[data-li-val="Metadata/Items/Currency/CurrencyModValues"]').value) === 0`, '0x button sets Divine Orb weight to 0');
        await click('#lootItemList button[data-li-one="Metadata/Items/Currency/CurrencyModValues"]');
        await until(`!document.querySelector('#lootItemList tr[data-li-id="Metadata/Items/Currency/CurrencyModValues"]')?.classList.contains('modified') && Number(document.querySelector('#lootItemList input[data-li-val="Metadata/Items/Currency/CurrencyModValues"]').value) === 1`, 'reset row button restores Divine Orb to 1');

        // Test Chaos Orb edited WITHOUT clicking row checkmark -> saved via bottom #btnUnsavedSave!
        await setVal('#lootItemList input[data-li-val="Metadata/Items/Currency/CurrencyRerollRare"]', '3.25', 'input');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'unsaved bar appears on Chaos Orb inline input without clicking checkmark');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && document.querySelector('#lootItemList tr[data-li-id="Metadata/Items/Currency/CurrencyRerollRare"]')?.classList.contains('modified') && Number(document.querySelector('#lootItemList input[data-li-val="Metadata/Items/Currency/CurrencyRerollRare"]').value) === 3.25`, 'bottom Save button flushes Chaos Orb inline input');
        assert(savedPosts.some(x => x.path === '/api/loot/save' && x.body.items?.some(item =>
          item.id === 'Metadata/Items/Currency/CurrencyRerollRare' && item.factor === 3.25)), 'Batch must persist Chaos Orb');

        // Test Unique + Sources edited WITHOUT clicking row checkmark -> saved via bottom #btnUnsavedSave!
        await click('#lootItemCatFilters button[data-licat="unique"]');
        await until(`document.querySelectorAll('#lootItemList tr[data-lu-key]').length >= 1`, 'loot uniques catalog loaded');
        await js(`(() => { const r = document.querySelector('#lootItemList tr[data-lu-src-for="UniqueItem1"]'); if (r && r.classList.contains('hidden')) document.querySelector('#lootItemList button[data-lu-toggle="UniqueItem1"]')?.click(); })()`);
        await until(`!document.querySelector('#lootItemList tr[data-lu-src-for="UniqueItem1"]').classList.contains('hidden')`, 'Mageblood sources expanded');
        await setVal('#lootItemList tr[data-lu-key="UniqueItem1"] input[data-lu-f="globalFactor"]', '5', 'input');
        await setVal('#lootItemList tr[data-lu-src-for="UniqueItem1"] input[data-lu-f="monsterKillFactor"]', '2.5', 'input');
        await setVal('#lootItemList tr[data-lu-src-for="UniqueItem1"] select[data-lu-f="monsterRarity"]', 'boss', 'change');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'unsaved bar appears on unique source edits');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && document.querySelector('#lootItemList tr[data-lu-key="UniqueItem1"]')?.classList.contains('modified')`, 'bottom Save button flushes Mageblood unique + source weights');
        assert(savedPosts.some(x => x.path === '/api/loot/save' && x.body.uniques?.some(item => item.key === 'UniqueItem1'
          && item.weights?.globalFactor === 5 && item.weights?.monsterKillFactor === 2.5 && item.weights?.monsterRarity === 'boss')),
          'Batch must persist unique global + source weights');

        // Verify #bsUnsavedBar Save & Discard across remaining editable views
        await click('#pageLoot .view-btn[data-open="exciting"]');
        await until(`!document.querySelector('#panelExciting').classList.contains('hidden') && excitingLoaded`, 'exciting loaded');
        await click('#eWrEnabled');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'exciting shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'exciting saved via bottom bar');
        assert(savedPosts.some(x => x.path === '/api/exciting/save'), 'POST /api/exciting/save must be sent');

        await click('#tabBtnCrafting');
        await until(`!document.querySelector('#panelCrafting').classList.contains('hidden') && craftingLoaded`, 'crafting loaded');
        await click('#cVaalEnabled');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'crafting shows unsaved bar (IIFE fix)');
        await discardChanges();
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && !document.querySelector('#cVaalEnabled').checked`, 'crafting discard reverts local change');
        await click('#cVaalEnabled');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'crafting shows unsaved bar again');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden') && document.querySelector('#cVaalEnabled').checked`, 'crafting saved via bottom bar');
        assert(savedPosts.some(x => x.path === '/api/crafting/save' && x.body.vaal?.enabled === true), 'POST /api/crafting/save must be sent');

        await click('#tabBtnEconomy');
        await until(`!document.querySelector('#panelGamba').classList.contains('hidden') && gambaLoaded && !!document.querySelector('#gChanceList tr[data-gkey="UniqueItem1"] [data-ginput]')`, 'gamba loaded');
        await setVal('#gChanceBasePct', '0.8', 'input');
        await setVal('#gChanceList tr[data-gkey="UniqueItem1"] [data-ginput]', '4', 'input');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'gamba shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'gamba saved via bottom bar');
        assert(savedPosts.some(x => x.path === '/api/gamba/save') && savedPosts.some(x => x.path === '/api/gamba/item/save' && x.body.key === 'UniqueItem1' && x.body.factor === 4), 'gamba bottom Save must flush both config and row draft');

        await click('#tabBtnContent');
        await click('#pageContent .view-btn[data-open="idols"]');
        await until(`!document.querySelector('#panelIdols').classList.contains('hidden') && idolsLoaded`, 'idols loaded');
        assert(await js(`!document.querySelector('#iSysEnabled').checked`), 'iSysEnabled starts off');
        await click('#iSysEnabled');
        await setVal('#iSysDropRate', '2', 'input');
        await setVal('#iSysMinLevel', '80', 'input');
        await click('#iSysNightmareOnly');
        await click('#iSysUniqueIdols');
        await until(`document.querySelector('#iSysUniqueChancePct').disabled === true`, 'unique chance disabled when EnableUniqueIdols is off');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'idols shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'idols saved via bottom bar');
        assert(mockIdolConfig.enabled && mockIdolConfig.minDropAreaLevel === 80 && mockIdolConfig.dropOnlyInNightmareMaps === true && mockIdolConfig.enableUniqueIdols === false, 'Idols new settings persisted');

        // Idol map scaling visual contract: 3-col matrix, sliders, preset chips, row reset, no clipped #iExtraStat on 1366x768 & 1920x1080 (RU/EN)
        await click('#iSubScaling');
        await until(`!document.querySelector('#idolSubScaling').classList.contains('hidden')`, 'idol scaling subtab visible');
        assert(await js(`document.querySelectorAll('#idolSubScaling .idol-matrix-table thead th').length === 3 &&
          !document.querySelector('#thIMatType') &&
          [...document.querySelectorAll('#idolSubScaling .idol-matrix-table tbody tr')].every(tr => tr.querySelectorAll('td').length === 3) &&
          Boolean(document.querySelector('#iFreeThresholdRange') && document.querySelector('#iExponentRange') && document.querySelector('#iUniqueModWeightRange'))`),
          'Idol scaling matrix must have strictly 3 columns without empty Type/note column and sliders for scaling params');
        await setVal('#iFreeThresholdRange', '5', 'input');
        await click('#btnExpHard');
        await setVal('#iBaseLife', '25', 'input');
        await setVal('#iExtraStat', 'crit', 'change');
        assert(await js(`document.querySelector('#iFreeThreshold').value === '5' &&
          document.querySelector('#iExponent').value === '1.4' &&
          document.querySelector('#btnExpHard').classList.contains('active') &&
          !document.querySelector('#btnExpSoft').classList.contains('active') &&
          document.querySelector('#idolCtrlFreeThreshold').classList.contains('is-modified') &&
          document.querySelector('#idolCtrlExponent').classList.contains('is-modified') &&
          document.querySelector('[data-imat-row="life"]').classList.contains('is-modified') &&
          !document.querySelector('[data-imat-reset="life"]').hidden &&
          document.querySelector('[data-imat-row="extra"]').classList.contains('is-modified') &&
          !document.querySelector('[data-imat-reset="extra"]').hidden`),
          'Idol scaling sliders, exponent chips, and modified row highlighting must stay synchronized');
        await click('[data-imat-reset="life"]');
        await click('[data-imat-reset="extra"]');
        assert(await js(`document.querySelector('#iBaseLife').value === '0' &&
          document.querySelector('#iExtraStat').value === 'none' &&
          !document.querySelector('[data-imat-row="life"]').classList.contains('is-modified') &&
          document.querySelector('[data-imat-reset="life"]').hidden &&
          !document.querySelector('[data-imat-row="extra"]').classList.contains('is-modified') &&
          document.querySelector('[data-imat-reset="extra"]').hidden`),
          'Idol scaling row reset buttons must clear row values and modified state');
        await setVal('#iFreeThresholdRange', '0', 'input');
        await click('#btnExpSoft');
        const prevLangIdols = await js(`typeof lang === 'string' ? lang : 'ru'`);
        for (const [vw, vh] of [[1366, 768], [1920, 1080]]) {
          await send('Emulation.setDeviceMetricsOverride', { width: vw, height: vh, deviceScaleFactor: 1, mobile: false });
          for (const lc of ['ru', 'en']) {
            await js(`if (lang !== '${lc}') $('langBtn').click(); true;`);
            const metrics = await js(`(() => {
              const sel = document.querySelector('#iExtraStat');
              const cs = getComputedStyle(sel);
              const cv = document.createElement('canvas').getContext('2d');
              cv.font = cs.font || (cs.fontWeight + ' ' + cs.fontSize + ' ' + cs.fontFamily);
              const padX = (parseFloat(cs.paddingLeft) || 0) + (parseFloat(cs.paddingRight) || 0);
              const maxOpt = Math.max(...[...sel.options].map(o => cv.measureText(o.textContent).width));
              const rect = sel.getBoundingClientRect();
              const cardHeights = [...document.querySelectorAll('#idolScalingParams > .idol-ctrl-box:not(.hidden)')].map(c => c.getBoundingClientRect().height);
              const maxH = Math.max(...cardHeights), minH = Math.min(...cardHeights);
              const cyr = /[\\u0400-\\u04FF]/.test(document.querySelector('#idolSubScaling').innerText || '');
              const overflow = document.documentElement.scrollWidth > window.innerWidth + 1;
              return { selW: rect.width, needW: maxOpt + padX + 20, maxH, minH, cyr, overflow };
            })()`);
            assert(metrics.selW >= metrics.needW, `#iExtraStat clipped at ${vw}x${vh} (${lc}): width=${metrics.selW}, need=${metrics.needW.toFixed(1)}`);
            assert(metrics.maxH - metrics.minH <= 2, `Idol scaling top cards height mismatch at ${vw}x${vh} (${lc}): ${metrics.minH}..${metrics.maxH}`);
            assert(!metrics.overflow, `Horizontal overflow in idol scaling at ${vw}x${vh} (${lc})`);
            if (lc === 'en') assert(!metrics.cyr, `Cyrillic leaked in EN #idolSubScaling at ${vw}x${vh}`);
          }
        }
        await js(`if (lang !== '${prevLangIdols}') $('langBtn').click(); true;`);
        await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });

        await click('#pageContent .view-btn[data-open="affliction"]');
        await until(`!document.querySelector('#panelAffliction').classList.contains('hidden') && afflictionState`, 'affliction loaded');
        await click('#panelAffliction input[name="enabled"]');
        await click('#panelAffliction input[name="forestCampaign"]');
        await click('#panelAffliction input[name="forestTrials"]');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'affliction shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'affliction saved via bottom bar');
        assert(mockAfflictionConfig.forestCampaign && !mockAfflictionConfig.forestTrials &&
          mockAfflictionConfig.forestMinLevel === 68 && mockAfflictionConfig.forestChancePct === 25 &&
          mockAfflictionConfig.forestCharmChancePct === 25, 'Forest settings saved in native units');

        await click('#pageContent .view-btn[data-open="cadiro"]');
        await until(`!document.querySelector('#panelCadiro').classList.contains('hidden') && cadiroLoaded`, 'cadiro loaded');
        assert(await js(`[...document.querySelectorAll('#panelCadiro .cf-num-grid')].every(grid =>
          new Set([...grid.querySelectorAll('input')].map(el => el.getBoundingClientRect().top)).size === 1)`),
          'Both Cadiro input rows must be aligned');
        assert(await js(`!document.querySelector('#cfCadiroEnabled').checked && !document.querySelector('#cfFatedEnabled').checked`), 'Cadiro and Fated start disabled');
        await click('#cfFatedEnabled');
        await until(`!document.querySelector('#cfFatedNeedsCadiro').classList.contains('hidden')`, 'Fated-without-Cadiro hint shown');
        await click('#cfCadiroEnabled');
        await until(`document.querySelector('#cfFatedNeedsCadiro').classList.contains('hidden')`, 'Hint hides when Cadiro enabled');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'cadiro shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'cadiro saved via bottom bar');
        assert(savedPosts.some(x => x.path === '/api/restored/cadiro-fated/config' && x.body.cadiroEnabled && x.body.fatedUniquesEnabled), 'Cadiro & Fated saved');

        await click('#tabBtnDifficulty');
        await until(`!document.querySelector('#panelDifficulty').classList.contains('hidden') && difficultyLoaded`, 'difficulty loaded');
        await click('#dcMonstersEnabled');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'difficulty shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'difficulty saved via bottom bar');

        await click('#tabBtnCampaign');
        await click('#pageCampaign .view-btn[data-open="qol"]');
        await until(`!document.querySelector('#panelQol').classList.contains('hidden') && typeof qolConvenienceLoaded !== 'undefined' && qolConvenienceLoaded`, 'QoL view loaded');
        assert.equal(await js(`document.querySelectorAll('.bs-toast[data-tone="err"]').length`), 0, 'QoL & Campaign tab must not emit error toasts');
        // Wave 3: Auto-Level Gems controls (CWDT guard, delay, server default caps) + 0 EN Cyrillic + optional screenshot
        await until(`!!document.querySelector('#qolAutoLevelProtectCwdt') && !!document.querySelector('#qolAutoLevelDelay') && !!document.querySelector('#qolGemCapName') && !!document.querySelector('#btnAddQolGemCap')`, 'Wave 3 Auto-Level Gems controls rendered');
        if (lang === 'en') {
          const qolText = await js(`document.querySelector('#panelQol').innerText`);
          assert.doesNotMatch(qolText, /[А-Яа-яЁё]/, 'QoL panel EN must contain 0 Cyrillic');
        }
        if (process.env.BS_WAVE3_SHOTS) {
          fs.mkdirSync(process.env.BS_WAVE3_SHOTS, { recursive: true });
          await js(`document.querySelector('#qolAutoLevelBox')?.scrollIntoView({ block: 'center', behavior: 'instant' })`);
          await wait(120);
          const shotQol = await send('Page.captureScreenshot', { format: 'png' });
          fs.writeFileSync(path.join(process.env.BS_WAVE3_SHOTS, `qol-${lang}-${width}.png`), Buffer.from(shotQol.data, 'base64'));
        }
        // Verify all 4 grouped tabs keep .view-switch below #studioHeader
        for (const gTab of ['balance', 'content', 'loot', 'campaign']) {
          await js(`document.querySelector('#studioHeader .tab[data-tab="${gTab}"]').click()`);
          await wait(40);
          for (const sy of [0, 180]) {
            await js(`window.scrollTo(0, ${sy})`);
            await wait(20);
            const subCheck = await js(`(() => {
              const hdr = document.querySelector('#studioHeader').getBoundingClientRect();
              const sw = document.querySelector('main > section[data-page="${gTab}"] > .route-nav').getBoundingClientRect();
              return { hdrBottom: Math.round(hdr.bottom * 10) / 10, swTop: Math.round(sw.top * 10) / 10, gap: Math.round((sw.top - hdr.bottom) * 10) / 10 };
            })()`);
            assert(subCheck.gap >= -0.5, `Subbar overlaps header on ${gTab} (scrollY=${sy}): ` + JSON.stringify(subCheck));
          }
        }
        await js(`window.scrollTo(0, 0)`);
        await click('#tabBtnCampaign');
        await click('#pageCampaign .view-btn[data-open="campaign"]');
        await until(`!document.querySelector('#panelCampaign').classList.contains('hidden') && difficultyLoaded && fastCampaignLoaded && skipCampaignLoaded && !loadingViews.has('fastcampaign') && !loadingViews.has('skipcampaign')`, 'unified Campaign view loaded with Acts, Fast Campaign & Skip Campaign');
        if (lang === 'en') {
          const campText = await js(`document.querySelector('#panelCampaign').innerText`);
          assert.doesNotMatch(campText, /[А-Яа-яЁё]/, 'Campaign panel EN must contain 0 Cyrillic');
        }
        await click('#dcSubBtnCampaign');
        assert(await js(`!document.querySelector('#dcCampEnabled').checked && !document.querySelector('#dcCampMasterWarning').classList.contains('hidden')`), 'campaign master warning visible while off');
        assert(await js(`!!document.querySelector('#btnJumpQolDoors') && document.querySelector('#panelFastCampaign')?.offsetParent === null && document.querySelector('#presetBarFastCampaign')?.offsetParent === null`),
          'Acts pane must show door QoL hint while isolating Fast Campaign to its own subtab');
        await realMouseClick('#dcCampEnabled');
        assert(await js(`document.querySelector('#dcCampMasterWarning').classList.contains('hidden')`), 'campaign master warning hides when enabled');
        // Live ActsXp × FastXp combined indicator + stacking warning across isolated Acts & Fast Acts subtabs
        await setVal('#dcActsXp', '2', 'input');
        await click('#dcSubBtnFast');
        await until(`location.hash === '#qol/fastcampaign' && document.querySelector('#panelFastCampaign')?.offsetParent !== null && document.querySelector('#dcPaneCampaign')?.offsetParent === null`, 'Fast Acts subtab isolates #panelFastCampaign without duplicate Acts XP');
        await realMouseClick('#fcEnabled');
        const xpCombo = await js(`(() => ({
          text: document.querySelector('#fcXpComboBanner')?.innerText || '',
          stacked: document.querySelector('#fcXpComboBanner')?.classList.contains('is-stacked')
        }))()`);
        assert(xpCombo.stacked && /×10\b/.test(xpCombo.text),
          'Combined ActsXp (2) × FastXp (5) indicator must show ×10 and stacked warning: ' + JSON.stringify(xpCombo));
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'campaign shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'unified campaign saved both Acts and Fast Campaign via bottom bar');
        assert(mockFastCampaignConfig.enabled, 'Fast Campaign enabled via unified Campaign save');
        assert.match(await js(`document.querySelector('#fcPreview').textContent`), /×\d+.*\+\d+%/, 'fcPreview shows active XP and speed');
        // Restore Fast Campaign off and ActsXp back to 1
        await realMouseClick('#fcEnabled');
        await click('#dcSubBtnCampaign');
        await setVal('#dcActsXp', '1', 'input');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'campaign revert shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'campaign and fastcampaign reverted cleanly');
        assert(!mockFastCampaignConfig.enabled, 'Fast Campaign disabled via unified Campaign save');

        // Paragon moved to Content -> Paragon (#content/paragon) with legacy redirects
        await js(`location.hash = '#campaign/paragon'`);
        await until(`location.hash === '#content/paragon' && !document.querySelector('#panelParagon').classList.contains('hidden') && !document.querySelector('#dcPaneParagon').classList.contains('hidden')`, 'legacy #campaign/paragon redirects to #content/paragon');
        await js(`location.hash = '#qol/paragon'`);
        await until(`location.hash === '#content/paragon' && !document.querySelector('#panelParagon').classList.contains('hidden')`, '#qol/paragon redirects to #content/paragon');
        await click('#tabBtnCampaign');
        await click('#pageCampaign .view-btn[data-open="campaign"]');
        await until(`!document.querySelector('#panelCampaign').classList.contains('hidden') && skipCampaignLoaded`, 'returned to QoL/Acts before Skip Campaign check');

        // Skip Campaign internal subtab inside Campaign
        await click('#dcSubBtnSkip');
        await until(`!document.querySelector('#panelSkipCampaign').classList.contains('hidden') && skipCampaignLoaded`, 'Skip Campaign subtab visible');
        assert(await js(`!document.querySelector('#scEnabled').checked`), 'scEnabled starts off');
        await click('#scEnabled');
        await setVal('#scTargetLevel', '70', 'input');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'skipcampaign shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'skipcampaign saved via bottom bar');
        assert(await js(`skipCampaignCfg.enabled && document.querySelector('#scEnabled').checked`), 'Skip Campaign saved as enabled');
        await click('#scEnabled');
        await setVal('#scTargetLevel', '68', 'input');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden') && !document.querySelector('#btnUnsavedSave').disabled`, 'skipcampaign revert ready');
        await click('#btnUnsavedSave');
        await until(`!skipCampaignCfg.enabled && skipCampaignCfg.targetLevel === 68 && document.querySelector('#bsUnsavedBar').classList.contains('hidden')`,
          'Skip Campaign restored to off and target level 68');

        // Legacy URL hash compatibility (#campaign/skipcampaign & #campaign/fastcampaign)
        await js(`location.hash = '#campaign/skipcampaign'`);
        await until(`!document.querySelector('#panelCampaign').classList.contains('hidden') && document.querySelector('#dcSubBtnSkip').classList.contains('active') && !document.querySelector('#panelSkipCampaign').classList.contains('hidden')`, 'legacy #campaign/skipcampaign opens Skip Campaign subtab');
        await js(`location.hash = '#campaign/fastcampaign'`);
        await until(`!document.querySelector('#panelCampaign').classList.contains('hidden') && document.querySelector('#dcSubBtnFast').classList.contains('active') && !document.querySelector('#dcPaneCampaignWrap').classList.contains('hidden') && !document.querySelector('#panelFastCampaign').classList.contains('hidden')`, 'legacy #campaign/fastcampaign opens Fast Campaign subtab');

        await click('#tabBtnBalance');
        await click('#pageBalance .view-btn[data-open="awakened"]');
        await until(`!document.querySelector('#panelAwakened').classList.contains('hidden') && awkData`, 'awakened loaded');
        assert(await js(`!document.querySelector('#aDropsEnabled').checked`), 'aDropsEnabled starts off');
        await click('#aDropsEnabled');
        await setVal('#aAtlas10', '20', 'input');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'awakened shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'awakened saved via bottom bar');
        assert(mockAwakenedConfig.dropsEnabled, 'Awakened opt-in persisted');

        await click('#tabBtnLeagues');
        await until(`!document.querySelector('#panelLeagues').classList.contains('hidden') && leaguesLoaded`, 'leagues loaded');
        await click('#lgEnabled');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'leagues shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'leagues saved via bottom bar');
        assert(savedPosts.some(x => x.path === '/api/leagues/save'), 'POST /api/leagues/save must be sent');

        await click('#tabBtnPlayers');
        await until(`!document.querySelector('#panelChallenges').classList.contains('hidden') && document.querySelector('#chSubBtnLadder.active') !== null`, 'challenges ladder loaded');
        await until(`document.querySelector('#ldEnabledToggle')?.checked && document.querySelector('#ldAutoSnapToggle')?.checked === false`, 'ladder on, scheduled snapshots off');
        await click('#ldAutoSnapToggle');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'ladder shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'ladder saved via bottom bar');
        assert(savedPosts.some(x => x.path === '/api/ladder/save'), 'POST /api/ladder/save must be sent');
        assert(mockLadderConfig.autoSnapshotsEnabled && mockLadderConfig.enabled, 'Scheduled snapshots opt-in persisted');

        await click('#tabBtnUniques');
        await until(`!document.querySelector('#panelUniques').classList.contains('hidden') && !document.querySelector('#uniqueEditor').classList.contains('hidden')`, 'uniques loaded');
        await setVal('#uReqLvl', '50', 'input');
        await until(`!document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'uniques shows unsaved bar');
        await click('#btnUnsavedSave');
        await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'uniques saved via bottom bar');
        assert(savedPosts.some(x => x.path === '/api/unique/save'), 'POST /api/unique/save must be sent');

        // Unique preset matches #presetBarGems: direct apply into balance-studio-uniques.json, single-stat edit, single reset, and vanilla reset.
        const uniqueBar = '#presetBarUniques';
        const uniqueToggle = uniqueBar + ' [data-preset-toggle="uniques"]';
        const uniqueMenu = uniqueBar + ' [data-preset-menu="uniques"]';
        const uniqueSelect = uniqueBar + ' [data-psel="uniques"]';
        const uniqueApply = uniqueBar + ' [data-papply="uniques"]';
        const weakUniquesId = 'builtin_uniques_weak_buffs';
        const vanillaUniquesId = 'builtin_uniques_vanilla';
        const weakUniquesName = lang === 'ru' ? 'Ребаланс слабых уников (только баффы)' : 'Weak Uniques Rebalance (Buffs Only)';
        const vanillaUniquesName = lang === 'ru' ? 'Базовый (Сброс уников)' : 'Vanilla (Reset Uniques)';
        const q = JSON.stringify;
        await until('!!document.querySelector(' + q(uniqueToggle) + ')', 'Uniques preset bar renders');
        assert(await js('!!document.querySelector(\'#panelUniques .bs-page-header-top .bs-page-actions ' + uniqueBar + '\')'),
          'Uniques preset bar belongs to page actions');
        await click(uniqueToggle);
        await until('!document.querySelector(' + q(uniqueMenu) + ')?.classList.contains("hidden") && ' +
          'document.querySelector(' + q(uniqueToggle) + ')?.getAttribute("aria-expanded") === "true"', 'Uniques preset popover opens');
        await until('[...document.querySelector(' + q(uniqueSelect) + ').options].some(o=>o.value===' + q(weakUniquesId) + ') && ' +
          '[...document.querySelector(' + q(uniqueSelect) + ').options].some(o=>o.value===' + q(vanillaUniquesId) + ')',
          'Both built-in unique presets appear');
        assert.equal(await js('document.querySelectorAll(' + q(uniqueBar + ' [data-unique-preset-summary], ' + uniqueBar + ' [data-unique-preset-preview], ' + uniqueBar + ' [data-unique-preset-clear]') + ').length'), 0,
          'Overlay preview/clear UI must not render in #presetBarUniques');
        await setVal(uniqueSelect, vanillaUniquesId, 'change');
        assert(await js('document.querySelector(' + q(uniqueSelect) + ').selectedOptions[0].textContent.includes(' + q(vanillaUniquesName) + ')'),
          'Vanilla unique preset name localized at ' + lang);
        await setVal(uniqueSelect, weakUniquesId, 'change');
        assert(await js('document.querySelector(' + q(uniqueSelect) + ').selectedOptions[0].textContent.includes(' + q(weakUniquesName) + ')'),
          'Weak unique preset name localized at ' + lang);
        useRealUniquesApi = true;
        await click(uniqueApply);
        await until('document.querySelector("#uniqueList .gem-item .mod-tag:not(.is-preset)") !== null && document.querySelector("#tabBtnUniques .tab-mod-badge")?.innerText.trim() === "234"',
          'Uniques preset applies directly to 234 uniques without overlay');
        assert.equal(await js('document.querySelectorAll("#uniqueList .mod-tag.is-preset, #uniqueEditor .u-preset-line-banner, #uniqueEditor .u-preset-stat-chip, [data-unique-preset-item-hint]").length'), 0,
          'Uniques list and editor must have zero overlay banners or chips');

        // Verify Before -> After preview, modified-card highlighting, inline orig hints, and live updates before saving.
        const ambuKey = await js(`(() => {
          const item = allUniques.find(u => u.modified && u.name === "Ambu's Charge")
            || allUniques.find(u => u.modified);
          return item ? item.key : '';
        })()`);
        assert(ambuKey.length > 0, 'Must find a modified unique for preview check');
        await js('selectUnique(' + q(ambuKey) + ')');
        await until('currentUniqueState?.unique?.key === ' + q(ambuKey) + ' && !document.querySelector("#uPreviewSection")?.classList.contains("hidden")',
          'Modified unique opens with Before -> After preview visible');
        const ambuInit = await js(`(() => {
          const rows = [...document.querySelectorAll('#uExplicitsList .mod-row')];
          const modRows = rows.filter(r => r.classList.contains('is-modified'));
          const unmodRows = rows.filter(r => !r.classList.contains('is-modified') && !r.classList.contains('disabled') && !r.classList.contains('added'));
          const visOrig = [...document.querySelectorAll('#uExplicitsList .u-stat-orig:not(.hidden)')];
          const unmodBadges = unmodRows.flatMap(r => [...r.querySelectorAll('.u-mod-badge:not(.hidden)')]);
          const unmodOrig = unmodRows.flatMap(r => [...r.querySelectorAll('.u-stat-orig:not(.hidden)')]);
          return {
            title: document.querySelector('#lblUPreviewTitle')?.innerText.trim() || '',
            statPrevCount: document.querySelectorAll('#uPreviewBox [data-uprev-kind="stat"]').length,
            buffDeltaCount: document.querySelectorAll('#uPreviewBox .u-diff-delta.is-buff').length,
            modRowCount: modRows.length,
            modBadgeCount: modRows.filter(r => r.querySelector('.u-mod-badge.is-modified:not(.hidden)')).length,
            unmodCount: unmodRows.length,
            unmodBadges: unmodBadges.length,
            unmodOrig: unmodOrig.length,
            visOrigTexts: visOrig.map(el => el.innerText.trim())
          };
        })()`);
        assert.equal(ambuInit.title, lang === 'ru' ? 'Предпросмотр «Было → Стало»' : 'Live Preview (Before → After)', 'Preview title localized at ' + lang);
        assert(ambuInit.statPrevCount >= 1 && ambuInit.buffDeltaCount >= 1, 'Preview shows modified stats with buff delta: ' + JSON.stringify(ambuInit));
        assert(ambuInit.modRowCount >= 1 && ambuInit.modBadgeCount === ambuInit.modRowCount, 'Every modified mod card has .is-modified and badge: ' + JSON.stringify(ambuInit));
        assert(ambuInit.unmodBadges === 0 && ambuInit.unmodOrig === 0, 'Unmodified mod cards must have no badges or orig hints: ' + JSON.stringify(ambuInit));
        const wasPrefix = lang === 'ru' ? 'было:' : 'was:';
        assert(ambuInit.visOrigTexts.length >= 1 && ambuInit.visOrigTexts.every(t => t.startsWith(wasPrefix)), 'Modified stat pairs show inline orig hint: ' + JSON.stringify(ambuInit));

        // Live preview updates BEFORE saving: req level, stat input, disable mod, add mod
        await setVal('#uReqLvl', '30', 'input');
        await until('document.querySelector("#uReqLvlField")?.classList.contains("is-modified") && document.querySelector("#uPreviewBox [data-uprev-kind=\\"req-level\\"]") !== null',
          'Editing Required Level updates field highlight and preview immediately');
        const liveTarget = await js(`(() => {
          const inp = document.querySelector('#uExplicitsList .mod-row.is-modified input[data-nsec="exp"][data-bound="max"]');
          return inp ? { nidx: inp.dataset.nidx, sidx: inp.dataset.sidx, nextVal: Number(inp.value) + 5 } : null;
        })()`);
        assert(liveTarget !== null, 'Must find modified explicit max input');
        await setVal(`#uExplicitsList input[data-nsec="exp"][data-nidx="${liveTarget.nidx}"][data-sidx="${liveTarget.sidx}"][data-bound="max"]`, String(liveTarget.nextVal), 'input');
        await until(`document.querySelector('#uPreviewBox')?.innerText.includes(${JSON.stringify(String(liveTarget.nextVal))})`,
          'Editing stat input updates Before -> After preview live');
        const firstUnmodToggle = await js(`(() => {
          const row = [...document.querySelectorAll('#uExplicitsList .mod-row')].find(r => !r.classList.contains('is-modified') && !r.classList.contains('disabled') && !r.classList.contains('added'));
          const btn = row?.querySelector('button[data-toggle-sec="exp"]');
          return btn ? btn.dataset.toggleIdx : null;
        })()`);
        if (firstUnmodToggle !== null) {
          await click(`#uExplicitsList button[data-toggle-sec="exp"][data-toggle-idx="${firstUnmodToggle}"]`);
          await until(`document.querySelector('#mrow-exp-${firstUnmodToggle}')?.classList.contains('disabled') && document.querySelector('#uPreviewBox [data-uprev-kind="disabled"]') !== null`,
            'Disabling mod updates card and preview live');
        }
        await click('#btnAddExplicit');
        await until('!document.querySelector("#modModal").classList.contains("hidden") && document.querySelectorAll("#modSearchList .mod-pick").length >= 1',
          'Add explicit modal loads mods');
        await click('#modSearchList .mod-pick');
        await until('!document.querySelector("#modModalFooter").classList.contains("hidden")', 'Mod pick footer opens');
        await click('#btnConfirmAddMod');
        await until('document.querySelector("#uExplicitsList .mod-row.added .u-mod-badge.is-added") !== null && document.querySelector("#uPreviewBox [data-uprev-kind=\\"added\\"]") !== null',
          'Adding mod updates card badge and preview live');
        assert(await js('document.documentElement.scrollWidth <= window.innerWidth + 1'), 'Unique live preview has no horizontal overflow at ' + lang + ' ' + width);
        await discardChanges();
        await until('!studioNav.dirty("uniques")', 'Discarded live unique edits cleanly');

        // Select a multi-stat buffed unique, verify inputs show real buffed values, edit 1 stat, and verify other buffs remain.
        const multiUniqueKey = await js(`(() => {
          const item = allUniques.find(u => u.modified && u.name === 'Abberath\\'s Horn');
          return item ? item.key : (allUniques.find(u => u.modified)?.key || '');
        })()`);
        assert(multiUniqueKey.length > 0, 'Must find a preset-buffed unique');
        await js('selectUnique(' + q(multiUniqueKey) + ')');
        await until('currentUniqueState?.unique?.key === ' + q(multiUniqueKey) + ' && document.querySelectorAll("#uExplicitsList input[data-nsec=\\"exp\\"]").length >= 2',
          'Multi-stat buffed unique loaded in editor');
        assert(await js('document.querySelector("#uEdStatus")?.classList.contains("ok") && document.querySelector("#btnResetUnique")?.disabled === false'),
          'Buffed unique shows Modified badge and enabled Reset button');
        const beforeInputs = await js(`(() => {
          const inputs = [...document.querySelectorAll('#uExplicitsList input[data-nsec="exp"]')];
          const firstMax = inputs.find(i => i.dataset.bound === 'max' && currentUniqueState.explicits[Number(i.dataset.nidx)]?.stats[Number(i.dataset.sidx)]?.min !== currentUniqueState.explicits[Number(i.dataset.nidx)]?.stats[Number(i.dataset.sidx)]?.defaultMin);
          const anyChanged = currentUniqueState.explicits.some(l => l.stats.some(s => s.min !== s.defaultMin || s.max !== s.defaultMax));
          return { anyChanged, nidx: firstMax?.dataset.nidx, sidx: firstMax?.dataset.sidx, prevMax: firstMax ? Number(firstMax.value) : null };
        })()`);
        assert(beforeInputs.anyChanged && beforeInputs.prevMax !== null, 'Editor inputs must directly show preset buffed values');
        const targetMaxSel = `#uExplicitsList input[data-nsec="exp"][data-nidx="${beforeInputs.nidx}"][data-sidx="${beforeInputs.sidx}"][data-bound="max"]`;
        await setVal(targetMaxSel, String(beforeInputs.prevMax + 1), 'input');
        await click('#btnApplyUnique');
        await until('!document.querySelector("#btnApplyUnique").disabled && !studioNav.dirty("uniques")', 'Edited unique saved');
        const savedDetail = await js('fetch("/api/unique?key=" + encodeURIComponent(' + q(multiUniqueKey) + ')).then(r => r.json())');
        const changedStatsCount = savedDetail.explicits.flatMap(l => l.stats).filter(s => s.min !== s.defaultMin || s.max !== s.defaultMax).length;
        assert(changedStatsCount >= 2 && savedDetail.explicits[Number(beforeInputs.nidx)].stats[Number(beforeInputs.sidx)].max === beforeInputs.prevMax + 1,
          'Saving 1 edited stat preserves all other preset buffs on that item (changedStats=' + changedStatsCount + ')');

        await click('#btnResetUnique');
        await until('!document.querySelector("#uEdStatus")?.classList.contains("ok") && document.querySelector("#tabBtnUniques .tab-mod-badge")?.innerText.trim() === "233"',
          'Single unique reset returns item to vanilla and decrements badge to 233');
        assert(await js('document.querySelector("#uPreviewSection")?.classList.contains("hidden") === true && document.querySelectorAll("#uExplicitsList .mod-row.is-modified, #uExplicitsList .mod-row.added, #uExplicitsList .mod-row.disabled, #uExplicitsList .u-stat-orig:not(.hidden)").length === 0'),
          'Reset unique hides Before -> After preview and clears all card highlights');
        const stockKey = await js('allUniques.find(u => !u.modified)?.key || ""');
        if (stockKey) {
          await js('selectUnique(' + q(stockKey) + ')');
          await until('currentUniqueState?.unique?.key === ' + q(stockKey), 'Stock unique loaded');
          assert(await js('document.querySelector("#uPreviewSection")?.classList.contains("hidden") === true'),
            'Stock unique must hide Before -> After preview');
        }
        assert(await js('document.documentElement.scrollWidth <= window.innerWidth + 1'), 'Buffed unique editor has no horizontal overflow at ' + lang + ' ' + width);

        const { identifier: presetGuestLang } = await send('Page.addScriptToEvaluateOnNewDocument', {
          source: 'if (window === top && location.hostname === "localhost") { localStorage.removeItem("bs_lang"); localStorage.setItem("bs_portal_lang", ' + q(lang) + '); localStorage.removeItem("bs_portal_tab"); localStorage.removeItem("bs_portal_subtabs"); }'
        });
        await send('Page.navigate', { url: 'http://localhost:7076/#patchnotes' });
        await until('document.querySelectorAll(".pn-entry.pn-rar-unique").length === 50', 'First batch of actual unique changes');
        await js(`(() => {
          for (let i=0; i<20 && document.querySelector('[data-pn-next]'); i++)
            document.querySelector('[data-pn-next]').click();
          document.querySelectorAll('[data-pn-more]').forEach(button => button.click());
        })()`);
        assert(await js("document.querySelectorAll('.pn-change').length === Number(document.querySelector('.pn-summary strong').textContent)"), 'All journal changes accessible');
        await until('document.querySelectorAll(".pn-entry.pn-rar-unique").length >= 200',
          'Real guest patchnotes render localized unique buff entries');
        assert(!await js('/Пресет активен|Active preset/.test(document.querySelector(".pn").innerText)'),
          'Guest patchnotes must not show overlay Active preset banner');
        await send('Page.removeScriptToEvaluateOnNewDocument', { identifier: presetGuestLang });
        assert(await js('document.documentElement.scrollWidth <= window.innerWidth + 1'),
          'Active unique preset patchnotes have no horizontal overflow at ' + lang + ' ' + width);

        await send('Page.navigate', { url: 'http://localhost:7075/' });
        await until('document.readyState === "complete" && !!document.querySelector("#tabBtnUniques")?.innerText.trim()',
          'Admin scripts are initialized after reload for vanilla unique reset');
        await click('#tabBtnUniques');
        await until('!document.querySelector("#panelUniques").classList.contains("hidden") && [...(document.querySelector(' +
          q(uniqueSelect) + ')?.options || [])].some(o=>o.value===' + q(vanillaUniquesId) + ')',
          'Vanilla unique preset appears after reload');
        await click(uniqueToggle);
        await setVal(uniqueSelect, vanillaUniquesId, 'change');
        await click(uniqueApply);
        await until('document.querySelectorAll("#uniqueList .mod-tag").length === 0 && document.querySelector("#tabBtnUniques .tab-mod-badge") === null',
          'Vanilla unique preset clears all unique overrides and tab badge');
        useRealUniquesApi = false;

        // 1y) Difficulty Overhaul (real backend catalog: 4 unified subtabs, Live Summary, Area Levels, Bosses, 26 League Mechanics)
        useRealDifficultyApi = true;
        try {
          const diffShotsDir = (process.env.BS_DIFF_SHOTS || '').trim();
          if (diffShotsDir) fs.mkdirSync(diffShotsDir, { recursive: true });
          const saveDiffShot = async name => {
            if (!diffShotsDir) return;
            await js('window.scrollTo(0, 0)');
            await wait(120);
            const shot = await send('Page.captureScreenshot', { format: 'png' });
            fs.writeFileSync(path.join(diffShotsDir, name), Buffer.from(shot.data, 'base64'));
          };
          const assertDiffClean = async label => {
            const metrics = await js(`(() => {
              const docOv = document.documentElement.scrollWidth - document.documentElement.clientWidth;
              const panel = document.querySelector('#panelDifficulty');
              const txt = panel ? panel.innerText : '';
              const cyr = txt.match(/[\\u0400-\\u04FF]+/g) || [];
              return { docOv, cyrCount: cyr.length, cyrSample: cyr.slice(0, 8) };
            })()`);
            assert(metrics.docOv <= 1, `${label} (${lang} ${width}x${height}) horizontal overflow=${metrics.docOv}`);
            if (lang === 'en') {
              assert.equal(metrics.cyrCount, 0, `${label} EN must have 0 Cyrillic, got: ${metrics.cyrSample.join(', ')}`);
            }
          };

          await click('#tabBtnDifficulty');
          await js(`(async () => { dcBossSearchLoaded = false; dcBossSearchResults = []; await loadDifficulty('difficulty'); })()`);
          await until(`!document.querySelector('#panelDifficulty').classList.contains('hidden') && (difficultyState?.leagueMechanicsMeta?.length === 26) && (difficultyState?.bossCatalogTotal >= 100)`, 'real difficulty catalog loaded');
          const subKeys = await js(`[...document.querySelectorAll('#panelDifficulty .bs-subtab')].map(b => b.dataset.sub)`);
          assert.deepEqual(subKeys, ['base', 'levels', 'bosses', 'leagues'], 'Difficulty must have exactly 4 unified subtabs');

          // Subtab 1: Base & Penalties + preset + Live Summary + balanced 2-col layout
          await click('#dcSubBtnBase');
          await click('[data-dc-preset="hardcore15"]');
          await wait(100);
          const baseCheck = await js(`(() => {
            const cols = [...document.querySelectorAll('#dcPaneBase .dc-grid-2 > .dc-col')];
            const leftH = cols[0] ? Math.round(cols[0].getBoundingClientRect().height) : 0;
            const rightH = cols[1] ? Math.round(cols[1].getBoundingClientRect().height) : 0;
            const hDiff = cols.length === 2 ? Math.abs(leftH - rightH) : -1;
            const liveCols = document.querySelectorAll('#dcLiveStrip .dc-live-col').length;
            const liveTxt = document.querySelector('#dcLiveStrip')?.innerText || '';
            const catRows = document.querySelectorAll('#dcCatTableBody tr').length;
            return { leftH, rightH, hDiff, liveCols, hasMult: liveTxt.includes('×1.5'), catRows };
          })()`);
          console.log(`[Chrome Diff 2-col] ${lang} ${width}x${height} left=${baseCheck.leftH}px right=${baseCheck.rightH}px diff=${baseCheck.hDiff}px`);
          assert(baseCheck.liveCols === 4 && baseCheck.hasMult && baseCheck.catRows === 7, 'Base Live Summary & 7 category rows: ' + JSON.stringify(baseCheck));
          assert(baseCheck.hDiff >= 0 && baseCheck.hDiff <= 24, `Base 2-col layout must be balanced (hDiff=${baseCheck.hDiff}px at ${width}x${height})`);
          await assertDiffClean('difficulty-base');
          await saveDiffShot(`diff-base-${lang}-${width}.png`);

          // Subtab 2: Area Level Rules (preset tiers + custom overlap)
          await click('#dcSubBtnLevels');
          await wait(80);
          await click('[data-dc-lvl-preset="acts_1_5"]');
          await click('[data-dc-lvl-preset="red_maps"]');
          await click('[data-dc-lvl-preset="endgame_t17"]');
          await click('#btnDcAddCustomLvl');
          await js(`(() => {
            const rows = document.querySelectorAll('#dcLvlTableBody tr');
            const setInp = (row, sel, val) => { const el = row?.querySelector(sel); if (el) { el.value = String(val); el.dispatchEvent(new Event('input', { bubbles: true })); } };
            setInp(rows[0], '.dc-lvl-hp', 85);
            setInp(rows[1], '.dc-lvl-hp', 140);
            setInp(rows[1], '.dc-lvl-dmg', 120);
            setInp(rows[2], '.dc-lvl-hp', 180);
            setInp(rows[2], '.dc-lvl-spd', 15);
            setInp(rows[3], '.dc-lvl-min', 80);
            setInp(rows[3], '.dc-lvl-max', 100);
            setInp(rows[3], '.dc-lvl-hp', 210);
          })()`);
          await wait(80);
          const lvlCheck = await js(`({
            rows: document.querySelectorAll('#dcLvlTableBody tr').length,
            segs: document.querySelectorAll('#dcPaneLevels .dc-lvl-seg').length,
            overlaps: document.querySelectorAll('#dcPaneLevels .badge.warn').length,
          })`);
          assert(lvlCheck.rows === 4 && lvlCheck.segs === 4 && lvlCheck.overlaps >= 2, 'Area level rows, coverage track, and overlap badges: ' + JSON.stringify(lvlCheck));
          await assertDiffClean('difficulty-levels');
          await saveDiffShot(`diff-levels-${lang}-${width}.png`);

          // Subtab 3: Specific Bosses (live search + add multi-phase bosses + mode toggle)
          await click('#dcSubBtnBosses');
          await until(`document.querySelectorAll('#dcBossSearchList .dc-boss-pick-row').length >= 10`, 'boss catalog search populated');
          await js(`(() => {
            const inp = document.getElementById('dcBossSearchInput');
            inp.value = 'Sirus';
            inp.dispatchEvent(new Event('input', { bubbles: true }));
          })()`);
          await until(`document.querySelector('[data-dc-boss-add="pinnacle:sirus"]') !== null`, 'Sirus search hit');
          await click('[data-dc-boss-add="pinnacle:sirus"]');
          await js(`(() => {
            const inp = document.getElementById('dcBossSearchInput');
            inp.value = 'Maven';
            inp.dispatchEvent(new Event('input', { bubbles: true }));
          })()`);
          await until(`document.querySelector('[data-dc-boss-add="pinnacle:maven"]') !== null`, 'Maven search hit');
          await click('[data-dc-boss-add="pinnacle:maven"]');
          await js(`(() => {
            const sirusCard = document.querySelector('.dc-boss-card[data-dc-boss-key="pinnacle:sirus"]');
            const sel = sirusCard?.querySelector('.dc-boss-mode');
            if (sel) { sel.value = 'replace_category'; sel.dispatchEvent(new Event('change', { bubbles: true })); }
            const sHp = sirusCard?.querySelector('.dc-b-hp');
            if (sHp) { sHp.value = '220'; sHp.dispatchEvent(new Event('input', { bubbles: true })); }
            const mavenCard = document.querySelector('.dc-boss-card[data-dc-boss-key="pinnacle:maven"]');
            const mHp = mavenCard?.querySelector('.dc-b-hp');
            if (mHp) { mHp.value = '175'; mHp.dispatchEvent(new Event('input', { bubbles: true })); }
            const inp = document.getElementById('dcBossSearchInput');
            inp.value = '';
            inp.dispatchEvent(new Event('input', { bubbles: true }));
          })()`);
          await until(`document.querySelectorAll('#dcBossSearchList .dc-boss-pick-row').length >= 10`, 'boss catalog reset');
          const bossCardsCount = await js(`document.querySelectorAll('#dcBossConfiguredList .dc-boss-card').length`);
          assert.equal(bossCardsCount, 2, 'Two configured boss cards rendered');
          await assertDiffClean('difficulty-bosses');
          await saveDiffShot(`diff-bosses-${lang}-${width}.png`);

          // Subtab 4: League Mechanics (26 confirmed mechanics, zero unconfirmed, edit & badge)
          await click('#dcSubBtnLeagues');
          await wait(80);
          await js(`(() => {
            const setLg = (key, hp, spd) => {
              const card = document.querySelector('.dc-lg-card[data-dc-lg-key="' + key + '"]');
              const iHp = card?.querySelector('.dc-l-hp');
              const iSp = card?.querySelector('.dc-l-spd');
              if (iHp) { iHp.value = String(hp); iHp.dispatchEvent(new Event('input', { bubbles: true })); }
              if (iSp) { iSp.value = String(spd); iSp.dispatchEvent(new Event('input', { bubbles: true })); }
            };
            setLg('breach', 140, 10);
            setLg('delirium', 160, 15);
          })()`);
          await wait(80);
          const lgCheck = await js(`({
            total: document.querySelectorAll('#dcLeagueCardsGrid .dc-lg-card').length,
            modCards: document.querySelectorAll('#dcLeagueCardsGrid .dc-lg-card.is-modified').length,
            hasRitual: !!document.querySelector('.dc-lg-card[data-dc-lg-key="ritual"]'),
            hasShrine: !!document.querySelector('.dc-lg-card[data-dc-lg-key="shrine"]'),
          })`);
          assert(lgCheck.total === 26 && lgCheck.modCards === 2 && !lgCheck.hasRitual && !lgCheck.hasShrine,
            'League mechanics grid must show exactly 26 confirmed mechanics and 2 modified: ' + JSON.stringify(lgCheck));
          await assertDiffClean('difficulty-leagues');
          await saveDiffShot(`diff-leagues-${lang}-${width}.png`);

          // Cleanly discard test draft so unsaved bar hides before V14-05 check
          await click('#dcSubBtnBase');
          await js(`loadDifficulty('difficulty')`);
          await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'difficulty test draft discarded cleanly');

          // 1y-v1405) Formula Catalog (#combat/formulas): default Editable + combat domain chip (136 total editable),
          //           Calculators (33) with #88 calculator, Diagnostics (418), honest range counter, allowed sheet jump (#gamba/faustus), RU/EN clean.
          await click('#tabBtnCombat');
          await click('#v1405Btn');
          await until(`!document.querySelector('#v1405').hidden && Number(document.querySelector('#v1405CntEditable')?.textContent || '0') > 0 && document.querySelectorAll('#v1405Rows tr').length > 0`, 'V14-05 formula catalog loaded on default Editable + Combat tab');
          const fMetaCombat = await js(`(() => ({
            hash: location.hash,
            combatActive: document.querySelector('#v1405DomainChips [data-group="combat"]')?.classList.contains('active') === true,
            firstIndex: document.querySelector('#v1405Rows tr td')?.textContent?.trim() || '',
            cntEdit: document.querySelector('#v1405CntEditable')?.textContent || '',
            cntCalc: document.querySelector('#v1405CntCalc')?.textContent || '',
            cntDiag: document.querySelector('#v1405CntDiag')?.textContent || '',
            roBadge: document.querySelector('#v1405ReadOnly') !== null,
            rows: document.querySelectorAll('#v1405Rows tr').length,
            textareas: document.querySelectorAll('#v1405 textarea').length,
            textInputs: document.querySelectorAll('#v1405 input[type="text"]').length,
            docOv: document.documentElement.scrollWidth - document.documentElement.clientWidth,
            cyr: (document.querySelector('#v1405')?.innerText.match(/[\\u0400-\\u04FF]+/g) || []).length,
          }))()`);
          assert(fMetaCombat.hash === '#combat/formulas' && fMetaCombat.combatActive && fMetaCombat.firstIndex !== '1'
            && Number(fMetaCombat.cntEdit) > 0 && Number(fMetaCombat.cntEdit) < 137
            && fMetaCombat.roBadge === false && fMetaCombat.rows > 0
            && fMetaCombat.textareas === 0 && fMetaCombat.textInputs === 0 && fMetaCombat.docOv <= 1
            && (lang !== 'en' || fMetaCombat.cyr === 0),
            'V14-05 default Combat Editable checks failed: ' + JSON.stringify(fMetaCombat));

          await click('#v1405DomainChips [data-group="all"]');
          await until(`document.querySelector('#v1405PageInfo')?.textContent === '1 / 12' && document.querySelectorAll('#v1405Rows tr').length === 12`, 'V14-05 All domain chip shows 12 editable pages');
          const fMetaAll = await js(`({
            cntEdit: document.querySelector('#v1405CntEditable')?.textContent || '',
            cntCalc: document.querySelector('#v1405CntCalc')?.textContent || '',
            cntDiag: document.querySelector('#v1405CntDiag')?.textContent || '',
          })`);
          assert(fMetaAll.cntEdit === '137' && fMetaAll.cntCalc === '33' && fMetaAll.cntDiag === '417',
            'V14-05 global role counts on All domain chip failed: ' + JSON.stringify(fMetaAll));
          await click('#v1405DomainChips [data-group="combat"]');
          await until(`document.querySelector('#v1405DomainChips [data-group="combat"]')?.classList.contains('active')`, 'V14-05 restored combat domain chip');

          // Calculators tab -> #88 Chill & Shock calculator (1000/10000 -> 19%)
          await click('#v1405TabCalc');
          await until(`!document.querySelector('#v1405Calc88Card').hidden && (document.querySelector('#v1405Calc88Out')?.textContent || '').includes('19%')`, 'V14-05 #88 calculator renders 19%');

          // Diagnostics tab -> search last record (#587) & expand detail expression
          await click('#v1405TabDiag');
          await until(`!document.querySelector('#v1405DiagNotice').hidden`, 'V14-05 diagnostics notice visible');
          await click('#v1405TabEditable');
          await setVal('#v1405Query', 'withered_stack_chaos_taken_pct');
          await js(`document.querySelector('#v1405Query').dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }))`);
          await until(`document.querySelectorAll('#v1405Rows tr').length === 1 && document.querySelector('#v1405Rows tr td')?.textContent === '587'`, 'V14-05 last record search');

          // Empty search result & auto-hidden single-page pager
          await setVal('#v1405Query', 'no_such_formula_xyz_999');
          await js(`document.querySelector('#v1405Query').dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }))`);
          await until(`document.querySelector('#v1405Rows')?.innerText.includes(${JSON.stringify(lang === 'ru' ? 'Ничего не найдено' : 'No results')}) && document.querySelector('#v1405Pager')?.hidden === true`, 'V14-05 empty search state hides pager');

          // Clear search & verify All chip shows 12 editable pages + API page 49 has exact 11 rows ending at 587
          await setVal('#v1405Query', '');
          await js(`document.querySelector('#v1405Query').dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }))`);
          await click('#v1405DomainChips [data-group="all"]');
          await until(`document.querySelector('#v1405PageInfo')?.textContent === '1 / 12'`, 'V14-05 reset search to 12 editable pages');
          await js(`delete window.__v1405p49; (async () => {
            const r = await BS14.getSection('formulas', { query: { page: '49', group: 'all', editable: '0', lang } });
            window.__v1405p49 = r?.data ? { page: r.data.page, count: r.data.rows.length, last: r.data.rows[r.data.rows.length - 1]?.index, ver: r.data.version } : null;
          })()`);
          await until(`window.__v1405p49 !== undefined`, 'V14-05 page 49 fetch');
          const p49 = await js(`window.__v1405p49`);
          assert(p49 && p49.page === 49 && p49.count === 11 && p49.last === 587 && Number.isInteger(p49.ver), 'V14-05 page 49 must have 11 rows ending at 587: ' + JSON.stringify(p49));

          // Check layout on #combat/formulas (1-row header <= 102px, 0 overflow, 0 Cyrillic in EN)
          const fDens = await js(`(() => {
            return {
              ...${shellMetrics},
              cyr: (document.querySelector('#v1405')?.innerText.match(/[\\u0400-\\u04FF]+/g) || []).length,
            };
          })()`);
          checkShell(fDens, 'V14-05 header and rail');
          assert(lang !== 'en' || fDens.cyr === 0,
            `V14-05 layout (${lang} ${width}x${height}): ` + JSON.stringify(fDens));

          // Navigate directly to allowed sheet (#economy/faustus) from Editable tab
          await setVal('#v1405Query', 'faustus');
          await js(`document.querySelector('#v1405Query').dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }))`);
          await until(`document.querySelector('#v1405Rows [data-v1405-sheet="gamba/faustus"]') !== null`, 'V14-05 editable Faustus row');
          await click('#v1405Rows [data-v1405-sheet="gamba/faustus"]');
          await until(`document.querySelector('#tabBtnEconomy.active') && document.querySelector('#gSubFaustus.active')`, 'V14-05 navigation to allowed sheet #gamba/faustus');
          await click('#gSubChance');

          // 1y-1c) Iteration 1C Chrome smoke checks: V14-06..11, V14-20, V14-22 (both RU/EN, 1366/1920, normal/compact)
          for (const [tabId, tabKey, btnId, cardId, titleId, hashExp] of [
            ['#tabBtnCombat', 'combat', '#v1406Btn', '#v1406', '#v1406Title', '#combat/guard'],
            ['#tabBtnCombat', 'combat', '#v1407Btn', '#v1407', '#v1407Title', '#combat/ailments'],
            ['#tabBtnCombat', 'combat', '#v1408Btn', '#v1408', '#v1408Title', '#combat/recovery'],
            ['#tabBtnCombat', 'combat', '#v1409Btn', '#v1409', '#v1409Title', '#combat/charges'],
            ['#tabBtnCombat', 'combat', '#v1410Btn', '#v1410', '#v1410Title', '#combat/flasks'],
            ['#tabBtnCombat', 'combat', '#v1422Btn', '#v1422', '#v1422Title', '#combat/party'],
            ['#tabBtnCombat', 'combat', '#v1411Btn', '#v1411', '#v1411Title', '#combat/skills'],
            ['#tabBtnCrafting', 'crafting', '#v1420Btn', '#v1420', '#v1420Title', '#crafting/sockets'],
          ]) {
            await click(tabId);
            await until(`document.querySelector('${tabId}.active') !== null`, `1C tab ${tabKey} active`);
            assert(await js(`document.querySelector('${btnId}').offsetWidth > 0`), 'Visible native tab ' + btnId);
            await click(btnId);
            await until(`!document.querySelector('${cardId}').hidden && (document.querySelector('${titleId}')?.textContent || '').trim().length > 0`, `1C panel ${cardId} visible`);
            const c1Meta = await js(`(() => {
              const card = document.querySelector('${cardId}');
              return {
                hash: location.hash,
                title: (document.querySelector('${titleId}')?.textContent || '').trim(),
                ...${shellMetrics},
                cyr: (card?.innerText.match(/[\\u0400-\\u04FF]+/g) || []).length,
              };
            })()`);
            checkShell(c1Meta, cardId + ' header and rail');
            assert(c1Meta.hash === hashExp && c1Meta.title.length > 0
              && (lang !== 'en' || c1Meta.cyr === 0),
              `1C panel ${cardId} check failed (${lang} ${width}x${height}): ` + JSON.stringify(c1Meta));

            if (cardId === '#v1422') {
              // V14-22 Chrome check: wait for initial GET, apply Duo preset via popover, toggle party size 1 vs 2 and verify bonus delta
              await until(`window.v14Party?.getState?.().loaded === true`, 'V14-22 initial GET loaded');
              await click('#v1422PresetBtn');
              await setVal('#v1422Preset', 'duo', 'change');
              await click('#v1422PresetApply');
              await click('#v1422SizeBtn1');
              const p1 = await js(`({ life: document.querySelector('#v1422PrevLife')?.textContent || '', qty: document.querySelector('#v1422PrevQty')?.textContent || '' })`);
              await click('#v1422SizeBtn2');
              const p2 = await js(`({ life: document.querySelector('#v1422PrevLife')?.textContent || '', qty: document.querySelector('#v1422PrevQty')?.textContent || '' })`);
              assert(p1.life.includes('+0%') && p1.qty.includes('×1.00') && p2.life.includes('+45%') && p2.life !== p1.life,
                'V14-22 live preview solo (1) vs duo (2) delta failed: ' + JSON.stringify({ p1, p2 }));
              await js(`window.v14Party?.discard?.()`);
              await until(`document.querySelector('#bsUnsavedBar').classList.contains('hidden')`, 'V14-22 draft discarded cleanly');
            }

            if (cardId === '#v1420') {
              // V14-20 Chrome check: wait for initial GET, filter swords (3) & armour (5), belt info hint, equal input widths, live preview
              await until(`window.v14Sockets?.getState?.().loaded === true`, 'V14-20 initial GET loaded');
              await setVal('#v1420ClassSearch', lang === 'ru' ? 'Пояс' : 'Belt', 'input');
              await until(`document.querySelector('#v1420BeltHint')?.hidden === false`, 'V14-20 belt search reveals info hint');
              await setVal('#v1420ClassSearch', '', 'input');
              await click('#v1420AllSummary');
              await until(`document.querySelector('#v1420AllDet')?.open === true`, 'V14-20 all values details open');
              await setVal('#v1420Query', lang === 'ru' ? 'меч' : 'sword', 'input');
              await until(`document.querySelectorAll('#v1420Rows tr').length === 3`, 'V14-20 sword filter returns 3 rows');
              await setVal('#v1420Query', '', 'input');
              await setVal('#v1420CatSel', 'armour', 'change');
              await until(`document.querySelectorAll('#v1420Rows tr').length === 5`, 'V14-20 armour category filter returns 5 rows');
              await setVal('#v1420CatSel', 'all', 'change');
              await click('#v1420AllSummary');
              const wCheck = await js(`(() => {
                const inputs = [...document.querySelectorAll('#v1420 #v1420CardAffix input[type="number"]')].filter(el => el.offsetWidth > 0).slice(0, 3);
                const ws = inputs.map(el => Math.round(el.getBoundingClientRect().width));
                return { count: ws.length, min: Math.min(...ws), max: Math.max(...ws), ws };
              })()`);
              assert(wCheck.count === 3 && (wCheck.max - wCheck.min) <= 2,
                `V14-20 affix input widths must match in ${lang}: ` + JSON.stringify(wCheck));
              await until(`!document.querySelector('#v1420PreviewBox').hidden && (document.querySelector('#v1420PrevColor')?.textContent || '').includes('%')`, 'V14-20 always-visible coloured socket preview renders');
            }

            await click('#tabBtnDifficulty');
            await until(`document.querySelector('${cardId}').hidden`, `1C panel ${cardId} closed via direct navigation`);
          }

          // 1y-w2) Wave 2 Chrome smoke checks: V14-28, V14-30, V14-31, V14-32, V14-33, V14-35, V14-49
          for (const [tabId, tabKey, btnId, cardId, titleId, hashExp] of [
            ['#tabBtnUniques', 'uniques', '#v1430Btn', '#v1430', '#v1430Title', '#balance/uniques/variants'],
            ['#tabBtnContent', 'idols', '#v1428Btn', '#v1428', '#v1428Title', '#content/tattoos'],
            ['#tabBtnTrees', 'trees', '#v1431Btn', '#v1431', '#v1431Title', '#balance/trees/seeds'],
            ['#tabBtnCrafting', 'crafting', '#v1432Btn', '#v1432', '#v1432Title', '#crafting/currency'],
            ['#tabBtnCrafting', 'crafting', '#v1433Btn', '#v1433', '#v1433Title', '#crafting/maporbs'],
            ['#tabBtnEconomy', 'gamba', '#v1435Btn', '#v1435', '#v1435Title', '#economy/recipes'],
          ]) {
            await click(tabId);
            await until(`document.querySelector('${tabId}.active') !== null`, `W2 tab ${tabKey} active`);
            assert(await js(`document.querySelector('${btnId}').offsetWidth > 0`), 'Visible native tab ' + btnId);
            await click(btnId);
            await until(`!document.querySelector('${cardId}').hidden && (document.querySelector('${titleId}')?.textContent || '').trim().length > 0`, `W2 panel ${cardId} visible`);
            const w2Meta = await js(`(() => {
              const card = document.querySelector('${cardId}');
              return {
                hash: location.hash,
                title: (document.querySelector('${titleId}')?.textContent || '').trim(),
                ...${shellMetrics},
                cyr: (card?.innerText.match(/[\\u0400-\\u04FF]+/g) || []).length,
              };
            })()`);
            checkShell(w2Meta, cardId + ' header and rail');
            assert(w2Meta.hash === hashExp && w2Meta.title.length > 0
              && (lang !== 'en' || w2Meta.cyr === 0),
              `W2 panel ${cardId} check failed (${lang} ${width}x${height}): ` + JSON.stringify(w2Meta));

            if (cardId === '#v1432') {
              await until(`window.v14Currency?.getState?.().loaded === true`, 'V14-32 loaded');
              assert(await js(`document.querySelectorAll('#v1432 [data-v1432-group]').length === 9 || document.querySelector('#v1432MoreDet')?.open === false`), 'V14-32 groups and closed details');
              assert(await js(`document.querySelector('#v1432ImprintRow')?.hidden === true`), 'V14-32 Eternal Orb hidden by default');
              await setVal('#v1432Search', lang === 'ru' ? 'слепок' : 'imprint', 'input');
              const impText = await js(`document.querySelector('#v1432ImprintRow')?.hidden === false ? (document.querySelector('#v1432Imprint')?.textContent?.trim() || '') : ''`);
              assert(impText === (lang === 'ru' ? 'Слепок недоступен' : 'Imprint unavailable'), 'V14-32 imprint label on search: ' + impText);
              await setVal('#v1432Search', '', 'input');
            }
            if (cardId === '#v1433') {
              await until(`window.v14MapOrbs?.getState?.().loaded === true`, 'V14-33 loaded');
              assert(await js(`!document.querySelector('#v1433MoreDet')?.open && document.querySelectorAll('#v1433Rows tr').length === 16`), 'V14-33 16 tiers in closed details');
            }
            if (cardId === '#v1435') {
              await until(`window.v14Recipes?.getState?.().loaded === true`, 'V14-35 loaded');
              assert(await js(`document.querySelectorAll('#v1435PreviewBox .bsu-recipe-stage').length === 3`), 'V14-35 built-in 3-column preview rendered');
            }

            await click('#tabBtnDifficulty');
            await until(`document.querySelector('${cardId}').hidden`, `W2 panel ${cardId} closed via direct navigation`);
          }


          for (const [tab,key,id,ready] of [
            ['loot','favoured','v1437','window.v14Favoured?.getState().loaded'],
            ['loot','cards','v1442','window.v14Cards?.getState().loaded'],
            ['gamba','flows','v1441','window.v14Flows?.getState().loaded'],
            ['gamba','trade','v1443',"document.querySelector('#v1443 select')?.options.length === 3"],
            ['gamba','rates','v1444',"document.querySelector('#v1444Main')"],
            ['access','inspect','v1445',"document.querySelector('#v1445 select')?.options.length === 3"]
          ]) {
            await js(`switchTab('${tab}',undefined,{v14:'${key}',force:true})`);
            await until(`location.hash === '#' + studioRoutes.canonical('${tab}/${key}') && document.querySelector('#${id}Title')?.offsetWidth > 0 && !!(${ready})`, 'Wave 3 '+key);
            if (key === 'trade' || key === 'inspect') {
              await setVal('#'+id+' select','0','change');
              await until(`document.querySelector('#${id}').textContent.includes('Sample Orb')`, 'private saved rows '+key);
              assert(await js(`!location.hash.includes('Owner') && !location.hash.includes('fixture') && !document.querySelector('#${id}').textContent.includes('~price')`),'no private URL or note');
              if (key === 'trade') assert(await js("!document.querySelector('#v1443').textContent.includes('FixtureOwner')"),'V14-43 account hidden');
              else {
                await setVal('#v1445 select','1','change');
                assert(await js("!document.querySelector('#v1445').textContent.includes('Sample Orb')"),'V14-45 stale rows cleared');
                await until("document.querySelector('#v1445').textContent.includes('Next Orb')",'V14-45 delayed GET');
              }
            }
            const meta = await js(`(() => {
              const el=document.querySelector('#${id}');
              return {...${shellMetrics}, cyr:/[А-Яа-яЁё]/.test(el.innerText)};
            })()`);
            checkShell(meta, key + ' header and rail');
            assert(lang==='ru'||!meta.cyr,
              'Wave 3 '+key+' '+JSON.stringify(meta));
            await click('#tabBtnDifficulty');
          }
          // V14-49 Recombinator A/B inside #craftSubSim
          await click('#tabBtnCrafting');
          await until(`!document.querySelector('#panelCrafting').classList.contains('hidden')`, 'Crafting active for V14-49');
          await click('#cSubSim');
          await until(`!document.querySelector('#craftSubSim').classList.contains('hidden')`, '#craftSubSim visible');
          await click('[data-route="crafting/recombinator"]');
          await until(`!document.querySelector('#v1449Details')?.classList.contains('hidden') && document.querySelector('#cSimStdPane')?.classList.contains('hidden') && document.querySelector('#v1449Base0') !== null`, 'V14-49 Recombinator mode active and catalog loaded');
          await click('#v1449Compare');
          await until(`(document.querySelector('#v1449ChanceDelta')?.textContent || '').includes('-')`, 'V14-49 B-A chance delta computed');
          await click('#v1449Swap');
          await until(`(document.querySelector('#v1449ChanceDelta')?.textContent || '').includes('+')`, 'V14-49 Swap A/B reverses B-A sign');
          await setVal('#v1449AMode', 'unpredictable', 'change');
          await click('#v1449Compare');
          await until(`document.querySelector('#v1449ChanceA')?.textContent?.trim() === '—'`, 'V14-49 unpredictable mode shows em-dash');
          const rcMeta = await js(`({
            unsavedHidden: document.querySelector('#bsUnsavedBar').classList.contains('hidden'),
            cyr: (document.querySelector('#v1449Details')?.innerText.match(/[\\u0400-\\u04FF]+/g) || []).length,
            docOv: document.documentElement.scrollWidth - document.documentElement.clientWidth
          })`);
          assert(rcMeta.unsavedHidden && rcMeta.docOv <= 1 && (lang !== 'en' || rcMeta.cyr === 0),
            `V14-49 check failed (${lang} ${width}x${height}): ` + JSON.stringify(rcMeta));
          await click('#cSubSim');

          // Return cleanly to Difficulty
          await click('#tabBtnDifficulty');
          await until(`!document.querySelector('#panelDifficulty').classList.contains('hidden')`, 'returned cleanly to Difficulty');
        } finally {
          useRealDifficultyApi = false;
        }

        // 1z) F5 zero-flash check on 7075 (saved campaign/fastcampaign must never flash Gems)
        const { identifier: aFlashId } = await send('Page.addScriptToEvaluateOnNewDocument', {
          source: `if (window === top && location.hostname === 'localhost') {
            localStorage.setItem('bs_admin_tab', 'campaign');
            localStorage.setItem('bs_admin_subtabs', JSON.stringify({ 'view:campaign': 'fastcampaign' }));
            window.__bsAdminFlash = { gemsTabActive: false, gemsVisible: false, obsRuns: 0 };
            new MutationObserver(() => {
              window.__bsAdminFlash.obsRuns++;
              if (document.documentElement && !document.documentElement.classList.contains('bs-booting')) {
                if (document.querySelector('#tabBtnBalance.active')) window.__bsAdminFlash.gemsTabActive = true;
                const g = document.querySelector('#groupGems');
                if (g && !g.classList.contains('hidden')) window.__bsAdminFlash.gemsVisible = true;
              }
            }).observe(document, { subtree: true, childList: true, attributes: true, attributeFilter: ['class'] });
          }`
        });
        await send('Page.navigate', { url: 'http://localhost:7075/' });
        await until(`document.querySelector('#panelCampaign') && !document.querySelector('#panelCampaign').classList.contains('hidden') && !document.querySelector('#dcPaneCampaignWrap').classList.contains('hidden') && !document.querySelector('#panelFastCampaign').classList.contains('hidden') && !document.documentElement.classList.contains('bs-booting')`, 'admin F5 restores legacy campaign/fastcampaign');
        await send('Page.removeScriptToEvaluateOnNewDocument', { identifier: aFlashId });
        const aFlash = await js(`window.__bsAdminFlash`);
        assert(aFlash.obsRuns > 0 && !aFlash.gemsTabActive && !aFlash.gemsVisible, 'Admin F5 flashed Gems: ' + JSON.stringify(aFlash));
        await js(`localStorage.removeItem('bs_admin_tab'); localStorage.removeItem('bs_admin_subtabs');`);

        // ---- 2. GUEST PORTAL (7076) ----
        const { identifier: gId } = await send('Page.addScriptToEvaluateOnNewDocument', {
          source: `if (window === top && location.hostname === 'localhost') { localStorage.removeItem('bs_lang'); localStorage.setItem('bs_portal_lang', '${lang}'); localStorage.removeItem('bs_portal_tab'); localStorage.removeItem('bs_portal_subtabs'); }`
        });
        await send('Page.navigate', { url: 'http://localhost:7076/' });
        await guestDirectory();
        await send('Page.removeScriptToEvaluateOnNewDocument', { identifier: gId });

        assert.equal(await js(`document.querySelectorAll('.pl-directory [data-ptab]').length`), 9);
        await checkThemedNavigation(true, lang, width);
        await click('[data-ptab="patchnotes"]');
        const guestV1405 = await js(`(async () => {
          const rulesRes = await fetch('/api/portal/v14/rules?lang=' + encodeURIComponent(bsStorage.getLang()));
          const rulesTxt = await rulesRes.text();
          return {
            hasBs14: typeof BS14 !== 'undefined',
            hasFormulas: typeof v14Formulas !== 'undefined',
            hasNode: document.querySelector('#v1405') !== null,
            rulesOk: rulesRes.status === 200,
            leaksFormula: /fx_quantities|clamp\\(|armour_damage_reduction|base_fee/i.test(rulesTxt),
          };
        })()`);
        assert(!guestV1405.hasBs14 && !guestV1405.hasFormulas && !guestV1405.hasNode && guestV1405.rulesOk && !guestV1405.leaksFormula,
          'Guest portal 7076 must not expose BS14, V14-05 formula library, or formula expressions: ' + JSON.stringify(guestV1405));

        // 2a-pn) Guest Patch Notes journal redesign (compact hero + summary line, sticky filter bar, 2-col feed + TOC, no KPIs/duplicate badges/accordions)
        await until(`document.querySelector('.pn-journal') !== null && document.querySelectorAll('.pn-entry').length === 2`, 'guest patchnotes journal layout');
        assert(!await js('[...document.querySelectorAll(".pn-entry")].some(e=>e.innerText.includes(' + q(weakUniquesName) + '))'),
          'Cleared unique preset no longer renders on guest patchnotes');
        assert.equal(await js(`document.querySelectorAll('.pn-kpi').length`), 0, 'KPI boxes must be removed from patchnotes');
        assert(!await js(`/Модифицированный баланс|Custom Balance/i.test(document.querySelector('.pn-hero').innerText)`), 'Filler chips must be removed');
        assert(!await js(`document.querySelector('.pn').innerText.includes('99 999 900%')`), 'Patchnotes must not show noisy +99 999 900% multiplier');
        const pnMeta = await js(`(() => ({
          summary: [...document.querySelectorAll('.pn-summary .pn-sum-item')].map(e => e.innerText.trim()),
          tocCount: document.querySelectorAll('.pn-toc-link').length,
          tocDisclosures: document.querySelectorAll('.pn .pn-toc details.pn-sections[open]').length,
          detailsCount: document.querySelectorAll('.pn details:not(.pn-toc > .pn-sections)').length,
          searchWidth: document.querySelector('[data-pn-search]')?.getBoundingClientRect().width || 0,
          searchPaddingLeft: parseFloat(getComputedStyle(document.querySelector('[data-pn-search]')).paddingLeft) || 0,
          scrollbarGutter: getComputedStyle(document.documentElement).scrollbarGutter || '',
          heroRightGap: (() => {
            const h = document.querySelector('.pn-hero')?.getBoundingClientRect();
            const a = document.querySelector('.pn-hero-actions')?.getBoundingClientRect();
            return h && a ? Math.round(h.right - a.right) : 999;
          })(),
          tocFeedGap: (() => {
            const f = document.querySelector('.pn-feed')?.getBoundingClientRect();
            const t = document.querySelector('.pn-toc')?.getBoundingClientRect();
            return f && t ? Math.round(t.left - f.right) : 999;
          })(),
          secHeadBg: getComputedStyle(document.querySelector('.pn-sec-head')).backgroundColor,
          dotCount: document.querySelectorAll('.pn-change-dot').length,
          diffLeftGap: (() => {
            const lbl = document.querySelector('.pn-change .pn-row-lbl')?.getBoundingClientRect();
            const d = document.querySelector('.pn-change .pn-diff')?.getBoundingClientRect();
            return lbl && d ? Math.round(d.left - lbl.right) : 999;
          })(),
          diffNotRightSquished: (() => {
            const r = document.querySelector('.pn-change')?.getBoundingClientRect();
            const lbl = document.querySelector('.pn-change .pn-row-lbl')?.getBoundingClientRect();
            return r && lbl ? Math.round(lbl.left - r.left) : 999;
          })(),
          segLeftBefore: document.querySelector('.pn-kind-seg')?.getBoundingClientRect().left || 0,
          hasGemRar: !!document.querySelector('.pn-entry.pn-rar-gem'),
          hasMechRar: !!document.querySelector('.pn-entry.pn-rar-mechanic'),
          iconSize: (() => { const r = document.querySelector('.pn-icon')?.getBoundingClientRect(); return r ? [Math.round(r.width), Math.round(r.height)] : [0, 0]; })(),
          dupBadges: [...document.querySelectorAll('.pn-entry')].filter(el => (el.innerText.match(/\\b(Бафф|Buff)\\b/g) || []).length > 1).length
        }))()`);
        assert.equal(pnMeta.tocCount, 2, 'TOC must list 2 sections');
        assert.equal(pnMeta.tocDisclosures, 1, 'Desktop journal has one expanded contents menu');
        assert.equal(pnMeta.detailsCount, 0, 'Short entries (1-5 rows) must not render <details> accordions');
        assert(pnMeta.searchWidth >= 220, 'Search input must be wide enough for placeholder: ' + pnMeta.searchWidth);
        assert(pnMeta.searchPaddingLeft >= 36, 'Search input must have >= 36px left padding for icon: ' + pnMeta.searchPaddingLeft);
        assert(pnMeta.scrollbarGutter.includes('stable'), 'html must have scrollbar-gutter: stable: ' + pnMeta.scrollbarGutter);
        assert(pnMeta.heroRightGap <= 24, 'Hero actions must be flush right: ' + pnMeta.heroRightGap);
        assert(pnMeta.tocFeedGap <= 44, 'TOC must sit tightly next to feed without 250px gap: ' + pnMeta.tocFeedGap);
        assert.equal(pnMeta.secHeadBg, 'rgba(0, 0, 0, 0)', 'Section header must not have a heavy dark box background');
        assert.equal(pnMeta.dotCount, 0, 'Change rows must not render duplicate colored dots');
        assert(pnMeta.diffNotRightSquished <= 24 && pnMeta.diffLeftGap >= 0 && pnMeta.diffLeftGap <= 40,
          'Diff block must be left-aligned right beside its stat label (lblOffset=' + pnMeta.diffNotRightSquished + ', gap=' + pnMeta.diffLeftGap + ')');
        assert(pnMeta.hasGemRar && pnMeta.hasMechRar, 'PoE rarity classes must be applied');
        assert.deepEqual(pnMeta.iconSize, [36, 36], 'Patchnotes icon must reserve 36x36');
        assert.equal(pnMeta.dupBadges, 0, 'Entries must not duplicate Buff/Бафф badge');
        assert.deepEqual(pnMeta.summary, lang === 'ru'
          ? ['2 правки', '2 усиления', '0 ослаблений', '0 новинок', '2 раздела']
          : ['2 changes', '2 buffs', '0 nerfs', '0 new', '2 sections'], 'All five localized journal counts');

        await click('[data-export-toggle]');
        await until(`document.querySelector('.pn-export-menu:not(.hidden)') !== null && document.querySelectorAll('.pn-export-menu .pn-exp-item').length === 4`, 'export dropdown opens with 4 export actions');
        await click('.pn-export-menu [data-copy="markdown"]');
        await until(`document.querySelectorAll('#bsToastStack .bs-toast').length >= 1`, 'export copy triggers bsToast');

        await click('[data-kind-pick="nerf"]');
        await until(`document.querySelector('.pn-empty-box [data-pn-empty-reset]') !== null`, 'empty state shows reset button');
        await click('[data-pn-empty-reset]');
        await until(`document.querySelectorAll('.pn-entry').length === 2`, 'empty state reset restores entries');

        await setVal('[data-pn-search]', 'Quantity', 'input');
        await until(`document.querySelectorAll('.pn-entry').length === 1 && !document.querySelector('[data-pn-status]').classList.contains('hidden')`, 'patchnotes search filters entries live and shows match count');
        const segLeftAfter = await js(`document.querySelector('.pn-kind-seg')?.getBoundingClientRect().left || 0`);
        assert(Math.abs(pnMeta.segLeftBefore - segLeftAfter) <= 1, `Filter segment buttons must not shift horizontally (${pnMeta.segLeftBefore} -> ${segLeftAfter})`);
        await click('[data-pn-clear]');
        await until(`document.querySelectorAll('.pn-entry').length === 2 && document.querySelector('[data-pn-status]').classList.contains('hidden')`, 'clear button restores entries');
        await wait(80);

        await click('[data-pn-toc="loot"]');
        await until(`document.querySelector('[data-pn-toc="loot"]').classList.contains('is-active')`, 'clicking TOC link activates section');

        await js(`(async () => {
          const entries = Array.from({length: 206}, (_,i) => ({
            entity:'Card '+Math.max(0,i-6), label:'Rule '+i, before:'0', after:'1', kind:'buff'
          }));
          await patchNotes.mount(document.querySelector('#pContent'), document.documentElement.lang, true, null, null, {
            sections:['gems','loot'].map((id,i)=>({ id, title:id, symbol:'◆', entries:i?entries.slice(156):entries.slice(0,156) }))
          });
        })()`);
        const journal = await js("[document.querySelectorAll('.pn *').length,document.querySelectorAll('.pn-entry').length,document.querySelectorAll('.pn-change').length]");
        console.log('[UI-1] Notes', journal);
        assert.deepEqual(journal.slice(1), [50,54], 'First 50 cards and only five rows for long card');
        await click('[data-pn-more]');
        assert.equal(await js("document.querySelectorAll('.pn-change-extra').length"), 2);
        await click('[data-pn-next]');
        assert.equal(await js("document.querySelectorAll('.pn-entry').length"), 100);
        await click('[data-pn-toc="loot"]');
        assert.equal(await js("document.querySelectorAll('#pn-loot .pn-entry').length"), 50);
        const overview = hits('/api/core-status/overview');
        const summaries = hits('/api/portal/summary');
        await js("window.moreButton = document.querySelector('#pTabs [data-ptab=more]'); void 0");
        await click('[data-ptab="core"]');
        await until("!!document.querySelector('[data-core=check].active')");
        const core = await js("[document.querySelectorAll('.core-panel *').length,document.querySelectorAll('.core-reg-row').length,document.querySelectorAll('.core-quote-row').length]");
        console.log('[UI-1] Core', core);
        assert.deepEqual(core.slice(1), [0,0]);
        const notesHits = hits('/api/portal/patchnotes');
        const versionKey = '/api/portal/patchnotes?format=version';
        const notesProbes = hits(versionKey);
        await click('[data-ptab="patchnotes"]');
        await until("document.querySelectorAll('.pn-entry').length === 2");
        assert.equal(hits('/api/core-status/overview'), overview);
        assert.equal(hits('/api/portal/summary'), summaries);
        assert.equal(hits(versionKey), notesProbes + 1, 'returning to PatchNotes probes the active snapshot once');
        assert.equal(hits('/api/portal/patchnotes'), notesHits, 'an unchanged revision keeps the cached body');
        assert(await js('moreButton.isConnected && moreButton === document.querySelector("#pTabs [data-ptab=more]")'), 'Portal keeps tab buttons');
        await click('.pn [data-refresh]');
        await until("document.querySelectorAll('.pn-entry').length === 2");
        assert.equal(hits('/api/portal/patchnotes'), notesHits+1);
        await guestDirectory();
        await rapidClicks('[data-ptab="core"]','[data-ptab="ladder"]','[data-player-view="ladder"].active',
          '#pTabs[data-active=core] [data-ptab=more].active');
        // 2a) F5 zero-flash check on 7076 (saved filter tab must never flash patchnotes)
        const { identifier: pFlashId } = await send('Page.addScriptToEvaluateOnNewDocument', {
          source: `if (window === top && location.hostname === 'localhost') {
            localStorage.setItem('bs_portal_tab', 'filter');
            window.__bsFlash = { patchActive: false, pnSeen: false, obsRuns: 0 };
            new MutationObserver(() => {
              window.__bsFlash.obsRuns++;
              if (document.documentElement && !document.documentElement.classList.contains('bs-booting')) {
                if (document.querySelector('[data-ptab="patchnotes"].active')) window.__bsFlash.patchActive = true;
                if (document.querySelector('.pn')) window.__bsFlash.pnSeen = true;
              }
            }).observe(document, { subtree: true, childList: true, attributes: true, attributeFilter: ['class'] });
          }`
        });
        await send('Page.navigate', { url: 'http://localhost:7076/' });
        await until(`document.querySelector('#pTabs[data-active=filter] [data-ptab=more].active') !== null`, 'guest F5 restores filter tab');
        await send('Page.removeScriptToEvaluateOnNewDocument', { identifier: pFlashId });
        const pFlash = await js(`window.__bsFlash`);
        assert(pFlash.obsRuns > 0 && !pFlash.patchActive && !pFlash.pnSeen, 'Guest F5 flashed patchnotes: ' + JSON.stringify(pFlash));
        await js(`localStorage.removeItem('bs_portal_tab')`);
        await click('[data-ptab="patchnotes"]');
        await until(`document.querySelector('.pn-journal') !== null`, 'returned to patchnotes');
        // 2a) Guest MTX hero + sticky toolbar + responsive card grid + default ordering + search
        await click('[data-ptab="cosmetics"]');
        await until(`document.querySelectorAll('.portal-mtx .mtx-card').length >= 20`, 'guest MTX page 1 cards');
        const mtxMeta = await js(`(() => {
          const grid = document.querySelector('.portal-mtx .mtx-grid');
          const search = document.querySelector('.portal-mtx .mtx-search');
          const seg = document.querySelector('.portal-mtx .mtx-seg');
          const cards = [...document.querySelectorAll('.portal-mtx .mtx-card')];
          const cols = grid ? getComputedStyle(grid).gridTemplateColumns.split(' ').filter(Boolean).length : 0;
          return {
            kpiBoxes: document.querySelectorAll('.portal-mtx .grid-4 .card').length,
            hasHero: !!document.querySelector('.portal-mtx .mtx-hero') && !!document.querySelector('.portal-mtx .mtx-summary'),
            segCount: document.querySelectorAll('.portal-mtx .mtx-seg-btn').length,
            segLeftBefore: seg?.getBoundingClientRect().left || 0,
            searchPadLeft: search ? parseFloat(getComputedStyle(search).paddingLeft) : 0,
            cols,
            badScrolls: cards.filter(r => /Consumable|Расходник|Upgrade Scroll|Convert.*Scroll/i.test(r.innerText)).length,
            spamAvail: cards.filter(r => /Доступно \(дроп выкл\.\)|Available \(drops off\)/i.test(r.innerText)).length,
          };
        })()`);
        assert.equal(mtxMeta.kpiBoxes, 0, 'MTX must not render 4 bulky KPI progress boxes');
        assert(mtxMeta.hasHero && mtxMeta.segCount === 5, 'MTX must render compact hero and 5 category segments (all/cosmetics/hideouts/pets/boxes)');
        assert(mtxMeta.searchPadLeft >= 36, 'MTX search must have >= 36px left padding for icon: ' + mtxMeta.searchPadLeft);
        assert.equal(mtxMeta.cols, width === 1920 ? 3 : 2, 'MTX grid column count mismatch at ' + width);
        assert.equal(mtxMeta.badScrolls, 0, 'Guest MTX page 1 must not start with Consumables or Upgrade/Convert Scrolls');
        assert.equal(mtxMeta.spamAvail, 0, 'MTX cards must not spam Available (drops off) when drops are disabled');

        await click('.portal-mtx [data-mtx-cat="pets"]');
        const segLeftAfterMtx = await js(`document.querySelector('.portal-mtx .mtx-seg')?.getBoundingClientRect().left || 0`);
        assert(Math.abs(mtxMeta.segLeftBefore - segLeftAfterMtx) <= 1, 'MTX category segments must not shift horizontally');
        await until(`!document.querySelector('.portal-mtx .mtx-tier-bar').classList.contains('hidden') && !document.querySelector('.portal-mtx .mtx-pet-legend').classList.contains('hidden') && document.querySelectorAll('.portal-mtx .mtx-pet-legend-item').length >= 8 && document.querySelectorAll('.portal-mtx .mtx-card .cosm-tier-badge').length >= 1`, 'guest MTX Pets tab shows tier filter bar, 7-tier+NoPet legend, and pet tier badges');
        await click('.portal-mtx [data-mtx-tier="T0"]');
        await until(`document.querySelectorAll('.portal-mtx .mtx-card').length >= 1 && [...document.querySelectorAll('.portal-mtx .mtx-card .cosm-tier-badge')].every(el => el.classList.contains('is-t0'))`, 'guest MTX T0 filter shows only T0 pets');
        await click('.portal-mtx [data-mtx-tier="all"]');
        await click('.portal-mtx [data-mtx-cat="all"]');

        await setVal('.portal-mtx input[type="search"]', 'Upgrade Scroll', 'input');
        await until(`document.querySelectorAll('.portal-mtx .mtx-card').length >= 1 && /Upgrade Scroll/i.test(document.querySelector('.portal-mtx .mtx-grid').innerText)`, 'guest MTX search still finds utility scrolls');

        const trackerHits = hits('/api/portal/cosmetics/tracker');
        await click('[data-ptab="core"]');
        await click('[data-ptab="cosmetics"]');
        await until("document.querySelectorAll('.portal-mtx .mtx-card').length >= 20");
        assert.equal(hits('/api/portal/cosmetics/tracker'), trackerHits, 'MTX data reused');
        // 2b) Guest Ladder opens FIRST -> 2-tab Character Modal -> Check Build + PoB + pobb.in
        await click('[data-ptab="challenges"]');
        await until(`document.querySelector('[data-player-view="challenges"].active') && location.hash === '#challenges'`, 'guest directory opens challenges');
        await click('[data-ptab="ladder"]');
        await until(`document.querySelector('[data-player-view="ladder"].active') !== null`, 'guest ladder subtab opens first by default');
        assert(await js(`document.querySelectorAll('[data-player-view]')[0].dataset.playerView === 'ladder'`), 'Guest ladder subtab must be first in order');
        await until(`document.querySelector('[data-ld-inspect="SmokeExile"]') !== null && document.querySelector('[data-ld-pob="SmokeExile"]') !== null`, 'guest ladder action buttons');
        const guestPobNote = await js(`(() => ({
          text: document.querySelector('#pLdPobExportNote')?.textContent?.trim() || '',
          hasCyr: /[А-Яа-яЁё]/.test(document.querySelector('#pLdPobExportNote')?.textContent || '')
        }))()`);
        assert(guestPobNote.text.length > 0 && (lang === 'ru' || !guestPobNote.hasCyr),
          'Guest ladder must display localized V14-25 PoB export note with 0 Cyrillic in EN: ' + JSON.stringify(guestPobNote));
        const ladderLayout = await js(`(() => {
          const wrap = document.querySelector('.ld-table-wrap');
          // The podium has a separate inspect action above the table.
          const row = wrap.querySelector('.ld-row[data-ld-open="SmokeExile"] .ld-actions');
          const inspect = row.querySelector('[data-ld-inspect="SmokeExile"]');
          const checkBtn = row.querySelector('[data-ld-check="SmokeExile"]');
          const pob = row.querySelector('[data-ld-pob="SmokeExile"]');
          const wr = wrap.getBoundingClientRect();
          const ir = inspect.getBoundingClientRect();
          const cr = checkBtn.getBoundingClientRect();
          const pr = pob.getBoundingClientRect();
          const result = {
            scrollWidth: wrap.scrollWidth,
            clientWidth: wrap.clientWidth,
            buttonTops: [ir.top, cr.top, pr.top],
            buttonWidths: [ir.width, cr.width, pr.width],
            sameRow: Math.abs(ir.top - pr.top) <= 2 && Math.abs(cr.top - pr.top) <= 2,
            pobWidth: pr.width,
            pobRight: pr.right,
            wrapRight: wr.right,
            pobLeft: pr.left,
            wrapLeft: wr.left,
            innerWidth: window.innerWidth
          };
          if (wrap.scrollWidth > wrap.clientWidth + 1) {
            wrap.scrollLeft = wrap.scrollWidth;
            const prScrolled = pob.getBoundingClientRect();
            const wrScrolled = wrap.getBoundingClientRect();
            result.scrolledPobRight = prScrolled.right;
            result.scrolledWrapRight = wrScrolled.right;
            wrap.scrollLeft = 0;
          }
          return result;
        })()`);
        assert(ladderLayout.sameRow && ladderLayout.pobWidth >= 30 && ladderLayout.buttonWidths.every(w => w > 0),
          'Ladder action buttons must sit on a single row without wrapping: ' + JSON.stringify(ladderLayout));
        if (width === 1920) {
          assert(ladderLayout.scrollWidth <= ladderLayout.clientWidth + 1
            && ladderLayout.pobLeft >= ladderLayout.wrapLeft
            && ladderLayout.pobRight <= ladderLayout.wrapRight + 0.5
            && ladderLayout.pobRight <= ladderLayout.innerWidth,
            'PoB button must fit 100% inside visible ladder table at 1920x1080 without clipping: ' + JSON.stringify(ladderLayout));
        } else {
          const okScrolled = ladderLayout.scrolledPobRight !== undefined
            ? ladderLayout.scrolledPobRight <= ladderLayout.scrolledWrapRight + 0.5
            : ladderLayout.pobRight <= ladderLayout.wrapRight + 0.5;
          assert(okScrolled, 'PoB button must not be clipped after table scroll at 1366x768: ' + JSON.stringify(ladderLayout));
        }
        await click('[data-ld-inspect="SmokeExile"]');
        await until(`document.querySelector('#pLdModalBackdrop .ld-modal-tab[data-ld-mtab="build"].active') !== null && document.querySelector('#pLdModalBackdrop .pd-doll') !== null`, 'guest character modal opens Equipment & Build first');
        const modalMeta = await js(`(() => {
          const body = document.querySelector('#pLdModalBackdrop .ld-char-modal-body');
          const doll = document.querySelector('#pLdModalBackdrop .pd-doll');
          const flasks = document.querySelector('#pLdModalBackdrop .pd-flasks');
          const br = body.getBoundingClientRect();
          const dr = doll.getBoundingClientRect();
          const fr = flasks ? flasks.getBoundingClientRect() : null;
          return {
            kpiCount: document.querySelectorAll('#pLdModalBackdrop .ld-build-summary').length,
            hasHdrSum: !!document.querySelector('#pLdModalBackdrop .modal-hdr .ld-hdr-summary'),
            minH: parseFloat(getComputedStyle(body).minHeight) || 0,
            fits: br.height >= 450 && br.top >= 0 && br.bottom <= innerHeight + 1,
            dollFits: dr.bottom <= br.bottom + 2 && (!fr || fr.bottom <= br.bottom + 2),
          };
        })()`);
        assert.equal(modalMeta.kpiCount, 0, 'Guest modal must not render 4 top KPI boxes');
        assert(modalMeta.hasHdrSum && modalMeta.minH >= 450 && modalMeta.fits, 'Guest modal must have header summary and stable min-height: ' + JSON.stringify(modalMeta));
        if (width === 1366) {
          assert(modalMeta.dollFits, 'Paper doll + flasks must fit inside 1366x768 modal body without scrolling: ' + JSON.stringify(modalMeta));
        }
        await click('#pLdModalBackdrop .ld-modal-tab[data-ld-mtab="stats"]');
        await until(`document.querySelectorAll('#pLdModalBackdrop .cs-kpi').length === 6 && document.querySelectorAll('#pLdModalBackdrop .cs-curr-card').length >= 1 && document.querySelector('#pLdModalBackdrop .cs-kill-bar') !== null && document.querySelector('#pLdModalBackdrop .cs-rarest-card') !== null`, 'guest character stats tab renders KPIs, currencies, kill bar, rarest card');
        assert(!await js(`document.querySelector('#pLdModalBackdrop .cs-report').innerText.includes('0 × 1')`), 'Guest stats must never display raw 0 x 1');
        assert(await js(`document.querySelector('#pLdModalBackdrop .cs-report').innerText.includes('Mirror of Kalandra') || document.querySelector('#pLdModalBackdrop .cs-report').innerText.includes('Зеркало Каландры')`), 'Mirror of Kalandra must be visible in currency stats');
        await click('#pLdModalBackdrop [data-cs-zeros]');
        await until(`document.querySelectorAll('#pLdModalBackdrop .cs-curr-card.cs-curr-zero').length === 0`, 'Hide zeros button hides zero currencies');
        await click('#btnPLdClose');
        await until(`document.querySelector('#pLdModalBackdrop') === null`, 'guest character modal closed');
        await until(`document.querySelector('[data-ld-check="SmokeExile"]') !== null`, 'guest ladder Check Build button');
        await click('[data-ld-check="SmokeExile"]');
        await until(`document.querySelector('#pTabs[data-active=core] [data-ptab=more].active') !== null && document.querySelectorAll('.core-panel [data-reports] article').length >= 3`, 'guest switched to core with compatibility cards');
        const coreBuildMeta = await js(`(() => {
          const ico = document.querySelector('.core-panel .core-icon')?.getBoundingClientRect();
          const txt = document.querySelector('.core-panel')?.innerText || '';
          return {
            hasHero: !!document.querySelector('.core-panel .core-hero'),
            isCard: document.querySelector('.core-panel')?.classList.contains('card'),
            primaryBtns: document.querySelectorAll('.core-panel .btn.primary').length,
            bsBadges: document.querySelectorAll('.core-panel .core-bs-badge').length,
            hasSummary: !!document.querySelector('.core-summary'),
            vgroups: document.querySelectorAll('.core-panel .core-vgroup').length,
            icoSize: ico ? [Math.round(ico.width), Math.round(ico.height)] : [0, 0],
            hasMojibake: txt.includes('Â§'),
            hasRawMdPath: /(?:status|roadmap|docs\\/game)\\/[^\\s]+\\.md#/i.test(txt),
          };
        })()`);
        assert(coreBuildMeta.hasHero && !coreBuildMeta.isCard && coreBuildMeta.primaryBtns === 1, 'Guest compatibility must use compact hero and 1 primary CTA: ' + JSON.stringify(coreBuildMeta));
        assert(coreBuildMeta.bsBadges >= 1 && coreBuildMeta.hasSummary && coreBuildMeta.vgroups >= 1, 'Guest compatibility must show summary, overrides and verdict groups');
        assert.deepEqual(coreBuildMeta.icoSize, [32, 32], 'Compatibility icon must be 32x32');
        assert(!coreBuildMeta.hasMojibake && !coreBuildMeta.hasRawMdPath, 'Compatibility must not render Â§ or raw .md# paths');

        await setVal('.core-panel [data-pob-input]', pobCode, 'input');
        await click('.core-panel [data-pob-run]');
        await until(`document.querySelector('.core-panel [data-pob-status].ok') !== null && document.querySelector('.core-panel [data-reports]').innerText.includes('Vaal Cleave')`, 'guest PoB check');

        await setVal('.core-panel [data-pob-input]', 'https://pobb.in/GuestOfflineHint', 'input');
        await click('.core-panel [data-pob-run]');
        await until(`document.querySelector('.core-panel [data-pob-status].warn')?.innerText.includes('pobb.in')`, 'guest pobb.in offline hint');

        await click('.core-panel [data-core="content"]');
        await until(`document.querySelectorAll('.core-panel .core-reg-row').length >= 1`, 'guest content readiness registry renders');
        assert.equal(await js("document.querySelectorAll('.core-reg-details .core-quote-row').length"), 0);
        await click('.core-reg-details summary');
        await until("!!document.querySelector('.core-reg-details .core-quote-row')", 'Registry excerpts mount on first toggle');
        const registryHits = hits('/api/core-status/overview');
        await click('[data-ptab="cosmetics"]');
        await click('[data-ptab="core"]');
        await until("!!document.querySelector('.core-reg-row')");
        assert.equal(hits('/api/core-status/overview'), registryHits, 'Registry data reused');
        const contentMeta = await js(`(() => {
          const selects = [...document.querySelectorAll('.core-panel [data-ready] select')];
          const txt = document.querySelector('.core-panel [data-ready]')?.innerText || '';
          const selectChecks = selects.map(s => {
            const r = s.getBoundingClientRect();
            const cs = getComputedStyle(s);
            const padV = (parseFloat(cs.paddingTop) || 0) + (parseFloat(cs.paddingBottom) || 0);
            const fs = parseFloat(cs.fontSize) || 13;
            return { h: Math.round(r.height), ch: s.clientHeight, padV, fs, ok: r.height >= 34 && padV <= 10 && s.clientHeight >= fs + 12 };
          });
          return {
            selectCount: selects.length,
            allSelectsOk: selectChecks.every(x => x.ok),
            selectChecks,
            hasMojibake: txt.includes('Â§'),
            hasRawMdPath: /(?:status|roadmap|docs\\/game)\\/[^\\s]+\\.md#/i.test(txt),
          };
        })()`);
        assert(contentMeta.selectCount === 2 && contentMeta.allSelectsOk, 'Content readiness <select> elements must not be vertically clipped: ' + JSON.stringify(contentMeta));
        assert(!contentMeta.hasMojibake && !contentMeta.hasRawMdPath, 'Content readiness must not contain Â§ or raw .md# paths');

        // 2c) Wave 2 / UI-3B guest portal screens (#core/variants & #trees/seeds)
        await click('[data-portal-v14-subtabs="core"] [data-portal-v14-sub="variants"]');
        await until(`document.querySelector('#v1430Title') !== null && (document.querySelector('#v1430PortalCount')?.textContent || '').trim().length > 0`, 'guest #core/variants loaded');
        const gVarMeta = await js(`({
          hash: location.hash,
          title: document.querySelector('#v1430Title')?.textContent?.trim() || '',
          count: document.querySelector('#v1430PortalCount')?.textContent?.trim() || '',
          hasFoulbornCounter: document.querySelector('#v1430PortalCountFoulborn') !== null,
          hasVestigialCounter: document.querySelector('#v1430PortalCountVestigial') !== null,
          cyr: (document.querySelector('#v1430')?.innerText.match(/[\\u0400-\\u04FF]+/g) || []).length
        })`);
        assert(gVarMeta.hash === '#core/variants' && gVarMeta.title.length > 0 && gVarMeta.count.includes('248')
          && gVarMeta.hasFoulbornCounter && gVarMeta.hasVestigialCounter && (lang !== 'en' || gVarMeta.cyr === 0),
          'Guest #core/variants check failed: ' + JSON.stringify(gVarMeta));

        await click('[data-ptab="trees"]');
        await until(`document.querySelector('[data-portal-v14-subtabs="trees"] [data-portal-v14-sub="seeds"]') !== null`, 'guest Trees sub-bar with Abyss Jewels rendered');
        await click('[data-portal-v14-subtabs="trees"] [data-portal-v14-sub="seeds"]');
        await until(`document.querySelector('#v1431Title') !== null && (document.querySelector('#v1431PortalNotice')?.textContent || '').trim().length > 0`, 'guest #trees/seeds loaded');
        const gSeedMeta = await js(`({
          hash: location.hash,
          hasPicker: document.querySelector('#v1431PortalNodeSearch') !== null,
          notice: document.querySelector('#v1431PortalNotice')?.textContent?.trim() || '',
          cyr: (document.querySelector('#v1431')?.innerText.match(/[\\u0400-\\u04FF]+/g) || []).length
        })`);
        assert(gSeedMeta.hash === '#trees/seeds' && gSeedMeta.hasPicker
          && gSeedMeta.notice.includes(lang === 'ru' ? 'Если узел затронут' : 'If affected')
          && (lang !== 'en' || gSeedMeta.cyr === 0),
          'Guest #trees/seeds check failed: ' + JSON.stringify(gSeedMeta));

        // 2g) Guest 8th tab (Drop Feed) mounts cleanly with 0 errors and no horizontal overflow
        await click('[data-ptab="dropfeed"]');
        await until(`document.querySelector('.portal-dropfeed .df-portal-card') !== null && document.querySelector('.portal-dropfeed .df-portal-card .df-empty, .portal-dropfeed .df-portal-card .df-list') !== null`, 'guest dropfeed tab renders');
        assert(await js(`document.documentElement.scrollWidth <= window.innerWidth + 1`), 'Guest dropfeed horizontal overflow check ' + lang + ' ' + width);

        await click('[data-portal-v14-subtabs="dropfeed"] [data-portal-v14-sub="economy"]');
        await until("location.hash === '#dropfeed/economy' && document.querySelector('#v1441Portal')?.textContent.includes('Chaos Orb')", 'Guest published economy');
        assert(await js("document.documentElement.scrollWidth <= innerWidth+1 && !document.querySelector('#v1443,#v1444,#v1445,#v1448Card') && typeof v14Private === 'undefined'"), 'Guest private panel isolation');
        if (lang === 'en') assert.doesNotMatch(await js("document.querySelector('#v1441Portal').innerText"), /[А-Яа-яЁё]/);
        await click('[data-portal-v14-subtabs="dropfeed"] [data-portal-v14-sub=""]');
        // 2h) Guest 9th tab (Death Recap) mounts cleanly with 0 errors and no horizontal overflow
        await click('[data-ptab="deaths"]');
        await until(`document.querySelector('.portal-deathrecap .dr-portal-card') !== null && document.querySelector('[data-drp-body] .dr-empty, [data-drp-body] .dr-list') !== null`, 'guest deaths tab renders');
        assert(await js(`document.querySelector('#v1424Card') === null && document.querySelector('#drChatEnabled') === null`), 'Guest death recap must never render admin V14-24 chat toggle');
        assert(await js(`document.documentElement.scrollWidth <= window.innerWidth + 1`), 'Guest deaths horizontal overflow check ' + lang + ' ' + width);
        await click('[data-ptab="patchnotes"]');
        await until(`document.querySelector('.pn-journal') !== null`, 'guest returned to patchnotes after deaths');

        // 2i) Guest URL hash sync (#trees/breach -> Deaths -> F5 -> Back), split Ctrl+K achievements vs ladder, and 503 -> 200 recovery without F5
        await send('Page.navigate', { url: 'http://localhost:7076/#trees/breach' });
        await until(`location.hash === '#trees/breach' && document.querySelector('[data-tree="breach"].active') !== null && document.querySelector('.tree-message')?.hidden === true`, 'guest direct #trees/breach opens Breach tree');
        // The directory has its own history entry. Check that path as well as
        // the direct jump, where a single Back must restore the Breach canvas.
        await realMouseClick('#pTabs [data-ptab=more]');
        await until("location.hash === '#more' && !!document.querySelector('.pl-directory [data-ptab=deaths]')", 'guest opens the directory from Breach');
        await realMouseClick('.pl-directory [data-ptab=deaths]');
        await until(`document.querySelector('.portal-deathrecap') !== null && location.hash === '#deaths' && document.querySelector('[data-drp-body] .dr-empty, [data-drp-body] .dr-list') !== null`, 'guest clicking Deaths updates URL hash to #deaths');
        await js('history.back()');
        await until("location.hash === '#more' && !!document.querySelector('.pl-directory [data-ptab=deaths]')", 'guest Back restores the directory');
        await js('history.back()');
        await until("location.hash === '#trees/breach' && !!document.querySelector('[data-tree=breach].active') && document.querySelector('.tree-message')?.hidden === true", 'guest Back through directory restores Breach');
        await click('#pFind');
        await until("document.querySelector('#studioJump')?.open === true", 'guest direct jump dialog opens');
        await setVal('#jumpQuery', lang === 'ru' ? 'разбор смертей' : 'death recap', 'input');
        await until("document.querySelectorAll('#jumpList button').length === 1", 'guest jump matches only Deaths');
        await click('#jumpList button');
        await until("location.hash === '#deaths' && !!document.querySelector('[data-drp-body] .dr-empty, [data-drp-body] .dr-list')", 'guest direct jump to Deaths');
        await reload();
        await until(`document.querySelector('.portal-deathrecap') !== null && location.hash === '#deaths' && document.querySelector('[data-drp-body] .dr-empty, [data-drp-body] .dr-list') !== null`, 'guest F5 after #trees/breach -> Deaths stays on Deaths');
        await js(`history.back()`);
        await until(`document.querySelector('[data-tree="breach"].active') !== null && location.hash === '#trees/breach' && document.querySelector('.tree-message')?.hidden === true`, 'guest Back returns to #trees/breach');

        await click('#pFind');
        await until(`document.querySelector('#studioJump')?.open === true`, 'guest Ctrl+K dialog opens');
        await setVal('#jumpQuery', lang === 'ru' ? 'достижения' : 'achievements', 'input');
        await until(`document.querySelector('#jumpList button') !== null`, 'guest search matches achievements');
        await click('#jumpList button');
        await until(`document.querySelector('[data-player-view="challenges"].active') !== null && location.hash === '#challenges' &&
          document.querySelector('#pChAccSelect')?.value === 'SmokeHero' && !document.querySelector('#pLdSearchInput') &&
          document.querySelector('#pContent .portal-empty')?.textContent.trim()`, 'guest Ctrl+K achievements opens challenges view instead of ladder');

        failNextPortalSummary503 = true;
        allowExpected503Url = '/api/portal/summary';
        const pre503Hits = hits('/api/portal/summary');
        await send('Page.navigate', { url: 'http://localhost:7076/?offline=1#patchnotes' });
        await until(`document.querySelector('#btnPortalRetry') !== null`, 'guest 503 summary renders #btnPortalRetry');
        for (let i = 0; i < 40 && hits('/api/portal/summary') <= pre503Hits; i++) await wait(50);
        const mid503Hits = hits('/api/portal/summary');
        assert(mid503Hits > pre503Hits, 'guest offline load called /api/portal/summary');
        await click('[data-ptab="filter"]');
        await until(`location.hash === '#filter' && document.querySelector('#pTabs[data-active=filter] [data-ptab=more].active') !== null && document.querySelector('#btnPortalRetry') !== null`, 'guest selects Filter tab while offline and keeps retry button');
        for (let i = 0; i < 40 && hits('/api/portal/summary') <= mid503Hits; i++) await wait(50);
        await until(`document.querySelector('#btnPortalRetry') !== null`, 'guest retry button remains visible after offline tab click');
        failNextPortalSummary503 = false;
        allowExpected503Url = '';
        await click('#btnPortalRetry');
        await until(`document.querySelector('.lf-entry') !== null && location.hash === '#filter'`, 'guest recovers from 503 -> 200 into selected Filter tab without F5');
        await js(`history.replaceState(null, '', '/#filter')`);
        await click('[data-ptab="patchnotes"]');
        await until(`document.querySelector('.pn-journal') !== null`, 'guest returned to patchnotes after 503 recovery');

        assert(await js(`document.documentElement.scrollWidth <= window.innerWidth + 1`), 'Guest horizontal overflow check ' + lang + ' ' + width);
        // Real boss API, independent of the ordinary loot catalog fixtures.
        const bossUrl = 'http://localhost:7075/?tab=loot&view=loot&sub=bosses';
        const bossReady = "document.querySelector('#bossEditor [data-target] option[value=\"Dying Sun\"]') && document.querySelector('#lSubBosses.active')";
        const { identifier: bossPreload } = await send('Page.addScriptToEvaluateOnNewDocument', {
          source: `if (window === top && location.port === '7075') {
            window.bossFlash = false;
            const observeBoss = () => {
              if (document.documentElement && !document.documentElement.classList.contains('bs-booting') &&
                  document.querySelector('#groupGems')?.getClientRects().length) window.bossFlash = true;
            };
            new MutationObserver(observeBoss).observe(document, { subtree: true, childList: true, attributes: true });
            requestAnimationFrame(function frame() { observeBoss(); requestAnimationFrame(frame); });
          }`
        });
        useRealLootConfig = true; // Read the actual server version for boss writes.
        await send('Page.navigate', { url: bossUrl });
        await until(bossReady, 'direct boss route');
        await until("lootLoaded && /^[0-9a-f]{64}$/i.test(lootStamp)", 'boss editor loaded the server stamp');
        const bossStamp = await js('lootStamp');
        // Verify Bosses UI redesign: category/quick filter chips, grouped list, zero raw tech IDs in visible subtitles, segmented Normal|Uber, expressive pool headers
        const bossUiMeta = await js(`(() => {
          const listEl = document.querySelector('#bossList');
          const listText = listEl?.innerText || '';
          const catChips = [...document.querySelectorAll('#bossCatChips .boss-chip')];
          const quickChips = [...document.querySelectorAll('#bossQuickChips .boss-chip')];
          const groupHeads = [...document.querySelectorAll('#bossList .boss-group-head')];
          const rows = [...document.querySelectorAll('#bossList button.boss-row')];
          const trialmasters = rows.filter(r => r.querySelector('.boss-row-name')?.textContent.trim() === 'The Trialmaster')
            .map(r => r.querySelector('.boss-row-sub')?.textContent.trim() || '');
          const poolHeads = [...document.querySelectorAll('#bossEditor tr.boss-pool-head')];
          const poolSummaries = [...document.querySelectorAll('#bossEditor .boss-pool-summary')].map(e => e.textContent.trim());
          const poolTypes = [...document.querySelectorAll('#bossEditor .boss-pool-type')].map(e => e.textContent.trim());
          const segBtns = [...document.querySelectorAll('#bossEditor .boss-mode-seg .boss-mode-btn')];
          const rawLeak = /ElderGuardian\\d|DoomBoss_|VoodooKingBoss|FragmentOfIgnorance__|TrialMasterBossStandalone|SynthesisSoulstealerGuardian|AtlasExile\\d/.test(listText);
          const allHaveTitle = rows.length > 50 && rows.every(r => (r.getAttribute('title') || '').includes('/'));
          return {
            catCount: catChips.length,
            quickCount: quickChips.length,
            groupCount: groupHeads.length,
            rowCount: rows.length,
            rawLeak,
            allHaveTitle,
            trialmastersDistinct: trialmasters.length === 2 && trialmasters[0] !== trialmasters[1] && trialmasters.every(Boolean),
            segCount: segBtns.length,
            normalActive: Boolean(document.querySelector('#bossEditor .boss-mode-btn[data-mode="0"].is-active')),
            poolHeadCount: poolHeads.length,
            poolSummariesOk: poolSummaries.length === poolHeads.length && poolSummaries.every(Boolean),
            poolTypesOk: poolTypes.length === poolHeads.length && poolTypes.every(Boolean)
          };
        })()`);
        assert(bossUiMeta.catCount >= 4 && bossUiMeta.quickCount === 2 && bossUiMeta.groupCount >= 3 && !bossUiMeta.rawLeak && bossUiMeta.allHaveTitle && bossUiMeta.trialmastersDistinct && bossUiMeta.segCount === 2 && bossUiMeta.normalActive && bossUiMeta.poolHeadCount >= 2 && bossUiMeta.poolSummariesOk && bossUiMeta.poolTypesOk,
          'Bosses UI must show category/quick filters, grouped rows, zero raw tech IDs, distinct Trialmaster labels, Normal|Uber seg, and pool headers: ' + JSON.stringify(bossUiMeta));
        if (lootBossShotsDir) {
          await js(`window.scrollTo(0, 0)`);
          await wait(120);
          await saveLootBossShot(`loot-bosses-shaper-normal-${lang}-${width}.png`);
        }
        // Test category filter chips & Has Uber quick filter
        await click('#bossCatChips [data-boss-cat="pinnacle"]');
        const pinnacleCount = await js(`document.querySelectorAll('#bossList button.boss-row').length`);
        assert(pinnacleCount > 0 && pinnacleCount < bossUiMeta.rowCount, 'Pinnacle category filter must narrow list: ' + pinnacleCount);
        await click('#bossQuickChips [data-boss-quick="uber"]');
        const pinnacleUberCount = await js(`document.querySelectorAll('#bossList button.boss-row').length`);
        assert(pinnacleUberCount > 0 && pinnacleUberCount <= pinnacleCount, 'Has Uber filter must narrow Pinnacle list: ' + pinnacleUberCount);
        await click('#bossQuickChips [data-boss-quick="uber"]');
        await click('#bossCatChips [data-boss-cat="all"]');
        await until(`document.querySelectorAll('#bossList button.boss-row').length === ${bossUiMeta.rowCount}`, 'boss list restored after filter chips');

        await setVal('#bossSearch', 'TheShaperBoss');
        await until("document.querySelector('#bossList button')?.innerText.includes('The Shaper')");
        await click('#bossList button');
        await setVal('#bossSearch', '');
        await until(`document.querySelectorAll('#bossList .boss-group-head').length >= 3`, 'boss groups visible after clearing search');
        await click('#bossEditor [data-mode="1"]');
        await until("document.querySelector('#bossEditor [data-target] option[value=\"Starforge\"]') && document.querySelector('#bossEditor.is-uber-mode') && document.querySelector('#bossEditor .boss-mode-btn[data-mode=\"1\"].is-active')");
        if (lootBossShotsDir) {
          await wait(120);
          await saveLootBossShot(`loot-bosses-shaper-uber-${lang}-${width}.png`);
        }
        await click('#bossEditor [data-mode="0"]');
        await until(bossReady);
        assert(await js("document.documentElement.scrollWidth <= innerWidth + 1 && document.querySelector('#bossEditor').clientHeight > 150"), 'Boss layout');
        await js("document.querySelector('#bossEditor .boss-body').scrollTop = 100");
        await click('#bossEditor [data-zero]');
        assert.equal(await js("document.querySelector('#bossEditor [data-after]').textContent"), '0%');
        await click('#bossEditor [data-stock]');
        if (lang === 'en') assert(!await js("/[а-яё]/i.test(document.querySelector('#lootSubBosses').innerText)"), 'Boss localization');
        await click('#langBtn');
        await click('#langBtn');
        await click('#bossEditor summary');
        await until("document.querySelector('#bossEditor [data-counter]')", 'private counters');
        await click('#bossEditor [data-enable]');
        await setVal('#bossEditor [data-target]', 'Dying Sun');
        await setVal('#bossEditor [data-limit]', '17');
        await click('#bossEditor [data-save]');
        await until("document.querySelector('#bossList [aria-pressed=true] .mod-tag')", 'saved boss');
        assert.notEqual(await js('lootStamp'), bossStamp, 'boss save refreshed the shared loot stamp');
        await js('window.bossFlash = true');
        await reload();
        await until(bossReady + " && !window.bossFlash && document.querySelector('#bossEditor [data-limit]').value === '17'", 'boss reload without flash');
        await send('Page.removeScriptToEvaluateOnNewDocument', { identifier: bossPreload });
        await send('Page.navigate', { url: 'http://localhost:7076/?tab=patchnotes' });
        await until("document.querySelector('.pn')?.innerText.includes('Dying Sun')", 'guest boss notes');
        assert(await js("document.documentElement.scrollWidth <= innerWidth + 1 && !document.querySelector('[data-counter]')"), 'Guest notes');
        await send('Page.navigate', { url: bossUrl });
        await until(bossReady, 'admin boss reset');
        await click('#bossEditor [data-reset]');
        await until("document.querySelector('#bsConfirmDialog')?.open");
        await js("document.querySelector('#bsConfirmDialog').dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }))");
        await until("!document.querySelector('#bossEditor [data-enable]').checked && !document.querySelector('#bossList [aria-pressed=true] .mod-tag')", 'reset boss');
        await until("lootLoaded && lootStamp===" + JSON.stringify(bossStamp), 'reset restored the initial stamp');
        useRealLootConfig = false;
        await click('#lSubCategories');
        await until("document.querySelector('#lootSubBosses.hidden')");
        // Run after the editing scenarios so navigation cannot alter their saved defaults.
        const openJump = async () => {
          await send('Input.dispatchKeyEvent', { type: 'rawKeyDown', code: 'KeyK', key: 'k', modifiers: 2 });
          await send('Input.dispatchKeyEvent', { type: 'keyUp', code: 'KeyK', key: 'k' });
          await until("document.querySelector('#studioJump[open] #jumpList [role=option]')", 'Ctrl+K results');
          assert(await js("document.querySelector('#jumpList').innerText.includes(" +
            JSON.stringify(lang === 'ru' ? 'Популярные функции' : 'Popular Features') + ")"), 'Popular features');
        };
        const enterJump = async (query, expected) => {
          await setVal('#jumpQuery', query);
          await send('Input.dispatchKeyEvent', { type: 'rawKeyDown', code: 'Enter', key: 'Enter', windowsVirtualKeyCode: 13 });
          await send('Input.dispatchKeyEvent', { type: 'keyUp', code: 'Enter', key: 'Enter', windowsVirtualKeyCode: 13 });
          await until("!document.querySelector('#studioJump').open && " + expected, 'Jump to ' + query);
        };
        await click('#tabBtnBalance');
        await openJump();
        const coverage = await js(`(() => {
          const items = quickSearch.build();
          const invalid = quickSearch.catalog.filter(([route,selector]) => {
            const [tab,view,sub] = route.split('/');
            const target = document.querySelector(selector);
            if (tab === '!') return !target || typeof target.click !== 'function';
            const key = studioRoutes.page(document.getElementById(sub)?.dataset.route || tab);
            const page = document.querySelector('[data-page="' + key + '"]');
            if (!page || (sub && !page.contains(document.getElementById(sub)))) return true;
            const scope = view ? page.querySelector('[data-view="' + view + '"]') : page;
            // Lazy selectors are checked against their renderers in verify-web.
            return !scope || (target && !scope.contains(target));
          });
          return { invalid, catalog: quickSearch.catalog.length, dom: items.filter(i => i.kind === 'dom').length,
            sections: items.filter(i => i.kind === 'tab').length };
        })()`);
        assert.deepEqual(coverage.invalid, []);
        assert.equal(coverage.sections, 12);
        assert(coverage.dom > 0);
        console.log('[Chrome Search]', lang, width, JSON.stringify(coverage));
        for (const [query,pattern] of [['автокамни',/Автоповышение|Auto-Level/], ['pity',/Pity/],
            ['gbnb',/Pity/], ['xfn',/Игровой чат|Game chat/], ['жатва',/Классический крафт|Classic Harvest/]]) {
          await setVal('#jumpQuery', query);
          assert.match(await js("document.querySelector('#jumpList [aria-selected=true]').innerText"), pattern, query);
          if (lang === 'en') assert(!await js("/[а-яё]/i.test(document.querySelector('#jumpList').innerText)"), query);
        }
        await enterJump('gbnb', "document.querySelector('#tabBtnLoot.active') && document.querySelector('#lSubBosses.active') && document.querySelector('#bossEditor.bs-search-highlight')?.offsetWidth > 0");
        await openJump();
        await enterJump('xfn', "document.querySelector('#tabBtnServer.active') && document.querySelector('#aSubBtnFirewall.active') && document.querySelector('#chatHubCard.bs-search-highlight')?.offsetWidth > 0");
        await openJump();
        await enterJump('автокамни', "document.querySelector('#tabBtnCampaign.active') && !document.querySelector('#panelQol').classList.contains('hidden') && document.querySelector('#qolAutoLevelGems.bs-search-highlight')?.offsetWidth > 0");
        await openJump();
        await enterJump('wombgifts', "document.querySelector('#tabBtnLeagues.active') && document.querySelector('#lgWombBox.bs-search-highlight')?.offsetWidth > 0");
        await openJump();
        await enterJump('deepwater', "document.querySelector('#tabBtnLeagues.active') && document.querySelector('#lgDetailHost [data-lg-group=\"deepwater\"]') !== null");
        await click('#lgDetailHost [data-lg-back]');
        await openJump();
        await enterJump('формулы', "document.querySelector('#tabBtnCombat.active') && !document.querySelector('#v1405').hidden && document.querySelector('#v1405Title.bs-search-highlight') !== null");
        await click('#tabBtnDifficulty');
        await until(`document.querySelector('#v1405').hidden && document.querySelector('#panelDifficulty').offsetWidth`, 'V14-05 Direct navigation restores Difficulty panel');
        await openJump();
        await enterJump('сокеты', "document.querySelector('#tabBtnCrafting.active') && !document.querySelector('#v1420').hidden && document.querySelector('#v1420Title.bs-search-highlight') !== null");
        await click('#cSubVaal');
        await until(`document.querySelector('#v1420').hidden`, 'V14-20 Direct navigation restores Crafting panel');
        await openJump();
        await enterJump('кооп', "document.querySelector('#tabBtnCombat.active') && !document.querySelector('#v1422').hidden && document.querySelector('#v1422Title.bs-search-highlight') !== null");
        await click('#tabBtnDifficulty');
        await until(`document.querySelector('#v1422').hidden`, 'V14-22 Direct navigation restores Difficulty panel');
        await click('#tabBtnBalance');
        await openJump();
        await click('#jumpList .jump-group button');
        assert.equal(await js("window.bsStorage.get('bs_admin_search_recent')"), null);
        await click('#jumpClose');
        console.log('[Chrome BossLoot]', lang, width + 'x' + height, 'OK');
        console.log('[Chrome QoL]', lang, width + 'x' + height, 'OK');
      }
    }

    await runNavigationSuite();
    assert.equal(errors.length, 0, 'Unexpected Chrome errors: ' + errors.join('; '));
    console.log('[Chrome QoL] ALL PASSED: 0 console errors, 0 HTTP errors, 0 external requests');
  } finally {
    if (send) await Promise.race([send('Browser.close').catch(() => {}), wait(1500)]);
    if (chrome.exitCode === null) {
      await Promise.race([
        new Promise(resolve => chrome.once('exit', resolve)),
        wait(2000),
      ]);
    }
    if (chrome.exitCode === null) {
      try {
        require('node:child_process').execFileSync('taskkill', ['/F', '/T', '/PID', String(chrome.pid)], { stdio: 'ignore' });
      } catch {
        try { chrome.kill(); } catch {}
      }
    }
    await wait(300);
  }
}

// A closed DevTools socket can leave an unresolved command with no active handles.
process.exitCode = 1;
main().then(() => process.exit(0), e => { console.error(e); process.exit(1); });
