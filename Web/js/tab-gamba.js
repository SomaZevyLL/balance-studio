// ===== GAMBA TAB (ORB OF CHANCE / ANCIENT ORB / VOIDBORN RELIQUARY / STACKED DECK + 10K SIMULATOR) =====
let gambaLoaded = false;
let gambaConfig = null;
let gambaValdoLoaded = false;
let gambaValdoSaved = null;
let gambaValdoDraft = null;
let gambaSubTab = 'chance';
let gambaSimOptions = null;
const GAMBA_VALDO_DEFAULTS = {
  enabled: false,
  useLootWeights: false,
  mapModsMin: 4,
  mapModsMax: 7,
  voidMapChancePct: 25,
  foilOverride: 0,
  rareRewards: { maxBaseWeight: 0.05, multiplier: 1 }
};

function normalizeGambaValdo(vd) {
  const v = vd || {};
  return {
    enabled: !!v.enabled,
    useLootWeights: !!v.useLootWeights,
    mapModsMin: Number.isFinite(Number(v.mapModsMin)) ? Math.round(Number(v.mapModsMin)) : 4,
    mapModsMax: Number.isFinite(Number(v.mapModsMax)) ? Math.round(Number(v.mapModsMax)) : 7,
    voidMapChancePct: Number.isFinite(Number(v.voidMapChancePct)) ? Number(v.voidMapChancePct) : 25,
    foilOverride: Number.isFinite(Number(v.foilOverride)) ? Math.round(Number(v.foilOverride)) : 0,
    rareRewards: {
      maxBaseWeight: Number.isFinite(Number(v.rareRewards?.maxBaseWeight)) ? Number(v.rareRewards.maxBaseWeight) : 0.05,
      multiplier: Number.isFinite(Number(v.rareRewards?.multiplier)) ? Number(v.rareRewards.multiplier) : 1
    }
  };
}

function gambaValdoDirtyCount() {
  if (!gambaValdoLoaded || !gambaValdoSaved || !gambaValdoDraft) return 0;
  return typeof bsSync !== 'undefined'
    ? bsSync.countDiffs(gambaValdoSaved, gambaValdoDraft)
    : (JSON.stringify(gambaValdoSaved) === JSON.stringify(gambaValdoDraft) ? 0 : 1);
}

function countGambaValdoActive() {
  const v = gambaValdoDraft;
  if (!v || !v.enabled) return 0;
  let n = 1;
  if (v.useLootWeights) n++;
  if ((v.mapModsMin ?? 4) !== 4) n++;
  if ((v.mapModsMax ?? 7) !== 7) n++;
  if (Math.abs((v.voidMapChancePct ?? 25) - 25) > 1e-6) n++;
  if ((v.foilOverride ?? 0) !== 0) n++;
  if (Math.abs((v.rareRewards?.multiplier ?? 1) - 1) > 1e-6) n++;
  return n;
}

function applyGambaValdoDraftToDom() {
  const vd = gambaValdoDraft;
  if (!vd || !$('gValdoEnabled')) return;
  $('gValdoEnabled').checked = !!vd.enabled;
  if ($('gValdoUseLoot')) $('gValdoUseLoot').checked = !!vd.useLootWeights;
  if ($('gValdoTierThresh')) $('gValdoTierThresh').value = vd.rareRewards?.maxBaseWeight ?? 0.05;
  if ($('gValdoTierMult')) $('gValdoTierMult').value = vd.rareRewards?.multiplier ?? 1;
  if ($('gValdoModsMin')) $('gValdoModsMin').value = vd.mapModsMin ?? 4;
  if ($('gValdoModsMax')) $('gValdoModsMax').value = vd.mapModsMax ?? 7;
  if ($('gValdoVoidPct')) $('gValdoVoidPct').value = vd.voidMapChancePct ?? 25;
  if ($('gValdoFoil')) $('gValdoFoil').value = String(vd.foilOverride ?? 0);
  syncGambaDisabledStates();
}

function syncGambaValdoDraftFromDom() {
  if (!$('gValdoEnabled')) return;
  const num = (id, def) => {
    const v = parseFloat($(id)?.value);
    return Number.isFinite(v) ? v : def;
  };
  const intVal = (id, def) => {
    const v = parseInt($(id)?.value, 10);
    return Number.isFinite(v) ? v : def;
  };
  gambaValdoDraft = normalizeGambaValdo({
    enabled: !!$('gValdoEnabled').checked,
    useLootWeights: !!$('gValdoUseLoot')?.checked,
    mapModsMin: intVal('gValdoModsMin', 4),
    mapModsMax: intVal('gValdoModsMax', 7),
    voidMapChancePct: num('gValdoVoidPct', 25),
    foilOverride: intVal('gValdoFoil', 0),
    rareRewards: {
      maxBaseWeight: num('gValdoTierThresh', 0.05),
      multiplier: num('gValdoTierMult', 1)
    }
  });
}

async function ensureGambaValdoLoaded() {
  if (gambaValdoLoaded && gambaValdoDraft) return true;
  const cfgRes = await apiRequest('/api/gamba/config', { cache: 'no-store' });
  if (!cfgRes.ok) return false;
  const data = cfgRes.data;
  gambaRules = { base: data.defaultChancePct ?? 0.4, cap: data.poolWeightCap ?? 0.406, min: data.ancientMinLevel ?? 40 };
  gambaConfig = data.config || {};
  const norm = normalizeGambaValdo(gambaConfig.valdo);
  const wasDirty = gambaValdoDirtyCount() > 0;
  gambaValdoSaved = structuredClone(norm);
  if (!gambaValdoDraft || !wasDirty) gambaValdoDraft = structuredClone(norm);
  gambaValdoLoaded = true;
  if ($('gPriceByCharacterLevel')) {
    fillGambaForm({ ...gambaConfig, valdo: gambaValdoDraft });
    if (!wasDirty && typeof studioNav !== 'undefined') studioNav.baseline('gamba', collectGambaForm);
  }
  if (typeof bsSync !== 'undefined') bsSync.notify('gamba.valdo', 'loaded', 'gamba.valdo');
  return true;
}
const gambaTierRequests = latestRequest();
const gambaSearches = {};
const gambaCatalogLang = {};
const gambaRowDrafts = { chance: new Map(), ancient: new Map(), voidborn: new Map(), stacked: new Map(), valdo: new Map(), valdo_mod: new Map() };
let gambaRules = { base: 0.4, cap: 0.406, min: 40 };
function describeGambaRules() {
  const t = T();
  $('hlpGChanceBasePct').textContent = t.gChanceBasePctHlp(gambaRules.base, gambaRules.cap);
  $('lblGAncientSimIlvl').textContent = t.gSimIlvl + (lang === 'ru' ? ' · минимум ' : ' · min ') + gambaRules.min;
  $('lblGAncientSimSource').textContent = t.gSimSource;
  $('gAncientSimSource').placeholder = t.gSimTargetAny;
}

function clearGambaDrafts() {
  Object.values(gambaRowDrafts).forEach(rows => rows.clear());
  for (const [mode, id] of Object.entries(GAMBA_SIM_OUT_IDS)) {
    gambaLastSim[mode] = null;
    $(id).replaceChildren();
  }
}

function gambaSearch(sub) {
  return gambaSearches[sub] ??= latestRequest();
}
const gambaLastSim = { chance: null, ancient: null, voidborn: null, stacked: null, valdo: null };
const GAMBA_SIM_OUT_IDS = {
  chance: 'gChanceSimOut',
  ancient: 'gAncientSimOut',
  voidborn: 'gVoidbornSimOut',
  stacked: 'gStackedSimOut',
  valdo: 'gValdoSimOut'
};

const GAMBA_SUB_META = {
  chance: { id: 'gSubChance', kind: 'currency' },
  ancient: { id: 'gSubAncient', kind: 'currency' },
  voidborn: { id: 'gSubVoidborn', kind: 'key' },
  stacked: { id: 'gSubStacked', kind: 'cards' },
  valdo: { id: 'gSubValdo', kind: 'key' },
  faustus: { id: 'gSubFaustus', kind: 'currency' }
};

let gambaUniqueArtMap = null;
let gambaUniqueArtPromise = null;

function gambaIconFail(img) {
  const span = document.createElement('span');
  span.className = img.className + ' bs-ico-fallback';
  span.setAttribute('aria-hidden', 'true');
  span.innerHTML = BS_ICO_SVG[img.dataset.kind] || BS_ICO_SVG.item;
  img.replaceWith(span);
}

function renderGambaSubTabLabel(sub, text) {
  const meta = GAMBA_SUB_META[sub];
  const el = meta ? $(meta.id) : null;
  if (!el) return;
  el.innerHTML = `<img class="gamba-sub-ico" width="20" height="20" data-kind="${esc(meta.kind)}" decoding="async" alt="" src="/icons/nav/${sub}.png" onerror="gambaIconFail(this)"><span class="gamba-sub-lbl">${esc(text)}</span>`;
}

function ensureGambaUniqueArtMap() {
  if (gambaUniqueArtMap) return Promise.resolve(gambaUniqueArtMap);
  if (typeof allUniques !== 'undefined' && Array.isArray(allUniques) && allUniques.length) {
    gambaUniqueArtMap = new Map();
    for (const u of allUniques) {
      if (u?.name && u?.iconArt) gambaUniqueArtMap.set(u.name.toLowerCase(), u.iconArt);
    }
    return Promise.resolve(gambaUniqueArtMap);
  }
  if (!gambaUniqueArtPromise) {
    gambaUniqueArtPromise = apiRequest('/api/uniques').then(res => {
      gambaUniqueArtMap = new Map();
      if (res.ok && Array.isArray(res.data?.uniques)) {
        for (const u of res.data.uniques) {
          if (u?.name && u?.iconArt) gambaUniqueArtMap.set(u.name.toLowerCase(), u.iconArt);
        }
        if (gambaLoaded && gambaSubTab !== 'stacked' && gambaSubTab !== 'faustus') loadGambaCatalog(gambaSubTab);
      }
      return gambaUniqueArtMap;
    }).finally(() => {
      gambaUniqueArtPromise = null;
    });
  }
  return gambaUniqueArtPromise;
}

function gambaRowIconHtml(sub, item) {
  if (sub === 'valdo_mod') {
    return `<span class="gamba-ico-frame is-mod" aria-hidden="true"><span class="gamba-ico-img bs-ico-fallback">${BS_ICO_SVG.item}</span></span>`;
  }
  const isCard = sub === 'stacked';
  const kind = isCard ? 'cards' : 'unique';
  const frameCls = isCard ? 'is-card' : 'is-unique';
  const rawName = (item.name || '').toLowerCase();
  const baseLookup = rawName.includes(' (') && rawName.endsWith(')') ? rawName.slice(0, rawName.lastIndexOf(' (')) : rawName;
  const art = isCard
    ? 'Art/2DItems/Divination/InventoryIcon'
    : (gambaUniqueArtMap?.get(rawName) || gambaUniqueArtMap?.get(baseLookup) || '');
  if (!art) {
    return `<span class="gamba-ico-frame ${frameCls}" aria-hidden="true"><span class="gamba-ico-img bs-ico-fallback">${BS_ICO_SVG[kind] || BS_ICO_SVG.item}</span></span>`;
  }
  return `<span class="gamba-ico-frame ${frameCls}"><img class="gamba-ico-img" width="32" height="32" data-kind="${kind}" loading="lazy" decoding="async" alt="" src="${window.bsSprites.url(art)}" onerror="gambaIconFail(this)"></span>`;
}

function applyLangGamba() {
  const t = T();
  $('lblGambaPageTitle').textContent = t.tabGamba;
  $('lblGambaPageSub').textContent = t.gPageSub;
  $('btnSaveGamba').textContent = t.gSave;
  $('btnResetGamba').textContent = t.gReset;
  $('lblGPriceByCharLevelTitle').textContent = t.gPriceByCharLevelTitle;
  $('lblGPriceByCharLevel').textContent = t.gPriceByCharLevel;
  $('hlpGPriceByCharLevel').textContent = t.gPriceByCharLevelHlp;
  renderGambaSubTabLabel('chance', t.gSubChance);
  renderGambaSubTabLabel('ancient', t.gSubAncient);
  renderGambaSubTabLabel('voidborn', t.gSubVoidborn);
  renderGambaSubTabLabel('stacked', t.gSubStacked);
  renderGambaSubTabLabel('valdo', t.gSubValdo);
  renderGambaSubTabLabel('faustus', t.gSubFaustus);
  if (typeof applyLangFaustusExchange === 'function') applyLangFaustusExchange();

  // Chance
  $('lblGChanceTitle').textContent = t.gChanceTitle;
  $('hlpGChanceDesc').textContent = t.gChanceDesc;
  $('btnGChanceCopyLoot').textContent = t.gCopyLootUniques;
  $('lblGChanceBasePct').textContent = t.gChanceBasePct;
  describeGambaRules();
  $('lblGChanceWeightMode').textContent = t.gWeightMode;
  $('lblGChanceUseLoot').textContent = t.gUseLootUniques;
  $('hlpGChanceUseLoot').textContent = t.gUseLootUniquesHlp;
  $('lblGChanceTier').textContent = t.gChanceTier;
  $('lblGChanceSimTitle').textContent = t.gSimTitle;
  $('btnGChanceSimRun').textContent = t.gSimRun;
  $('lblGChanceSimBaseFilter').textContent = t.gSimBaseFilter;
  $('gChanceSimBaseSearch').placeholder = t.gSimBaseFilterPh;
  $('lblGChanceSimBase').textContent = t.gSimBase;
  $('lblGChanceSimTarget').textContent = t.gSimTarget;
  $('lblGChanceListTitle').textContent = t.gChanceListTitle;
  $('hlpGChanceList').textContent = t.gChanceListHlp;
  $('gChanceSearch').placeholder = t.gSearchPh;

  // Ancient
  $('lblGAncientTitle').textContent = t.gAncientTitle;
  $('hlpGAncientDesc').textContent = t.gAncientDesc;
  $('btnGAncientCopyLoot').textContent = t.gCopyLootUniques;
  $('lblGAncientWeightMode').textContent = t.gWeightMode;
  $('lblGAncientUseLoot').textContent = t.gUseLootUniques;
  $('hlpGAncientUseLoot').textContent = t.gUseLootUniquesHlp;
  $('lblGAncientTier').textContent = t.gAncientTier;
  $('lblGAncientSimTitle').textContent = t.gSimTitle;
  $('btnGAncientSimRun').textContent = t.gSimRun;
  $('lblGAncientSimGroup').textContent = t.gSimGroup;
  $('lblGAncientSimTarget').textContent = t.gSimTarget;
  $('gAncientSimTarget').placeholder = t.gSimTargetUniquePh;
  $('lblGAncientListTitle').textContent = t.gAncientListTitle;
  $('hlpGAncientList').textContent = t.gAncientListHlp;
  $('gAncientSearch').placeholder = t.gSearchPh;

  // Voidborn
  $('lblGVoidbornTitle').textContent = t.gVoidbornTitle;
  $('hlpGVoidbornDesc').textContent = t.gVoidbornDesc;
  $('btnGVoidbornCopyLoot').textContent = t.gVoidbornCopyLoot;
  $('lblGVoidbornEnabled').textContent = t.gVoidbornEnabled;
  $('lblGVoidbornTier').textContent = t.gVoidbornTier;
  $('lblGVoidbornSimTitle').textContent = t.gSimTitle;
  $('btnGVoidbornSimRun').textContent = t.gSimRun;
  $('lblGVoidbornSimTarget').textContent = t.gSimTarget;
  $('gVoidbornSimTarget').placeholder = t.gSimTargetUniquePh;
  $('lblGVoidbornListTitle').textContent = t.gVoidbornListTitle;
  $('hlpGVoidbornList').textContent = t.gVoidbornListHlp;
  $('gVoidbornSearch').placeholder = t.gSearchPh;

  // Stacked Deck
  $('lblGStackedTitle').textContent = t.gStackedTitle;
  $('hlpGStackedDesc').textContent = t.gStackedDesc;
  $('btnGStackedCopyLoot').textContent = t.gStackedCopyLoot;
  $('lblGStackedEnabled').textContent = t.gStackedEnabled;
  $('lblGStackedWeightMode').textContent = t.gWeightMode;
  $('lblGStackedUseLoot').textContent = t.gStackedUseLoot;
  $('hlpGStackedUseLoot').textContent = t.gStackedUseLootHlp;
  $('lblGStackedTier').textContent = t.gStackedTier;
  $('lblGStackedSimTitle').textContent = t.gSimTitle;
  $('btnGStackedSimRun').textContent = t.gSimRun;
  $('lblGStackedSimTarget').textContent = t.gSimTarget;
  $('gStackedSimTarget').placeholder = t.gSimTargetCardPh;
  $('lblGStackedListTitle').textContent = t.gStackedListTitle;
  $('hlpGStackedList').textContent = t.gStackedListHlp;
  $('gStackedSearch').placeholder = t.gSearchPh;

  // Valdo's Puzzle Box
  $('lblGValdoTitle').textContent = t.gValdoTitle;
  $('hlpGValdoDesc').textContent = t.gValdoDesc;
  $('btnGValdoCopyLoot').textContent = t.gValdoCopyLoot;
  $('lblGValdoEnabled').textContent = t.gValdoEnabled;
  $('lblGValdoWeightMode').textContent = t.gWeightMode;
  $('lblGValdoUseLoot').textContent = t.gValdoUseLoot;
  $('hlpGValdoUseLoot').textContent = t.gValdoUseLootHlp;
  $('lblGValdoTier').textContent = t.gValdoTier;
  $('lblGValdoMapRules').textContent = t.gValdoMapRules;
  $('lblGValdoModsMin').textContent = t.gValdoModsMin;
  $('lblGValdoModsMax').textContent = t.gValdoModsMax;
  $('lblGValdoVoidPct').textContent = t.gValdoVoidPct;
  $('lblGValdoFoil').textContent = t.gValdoFoil;
  $('optGValdoFoil0').textContent = t.gValdoFoilOpt0;
  $('optGValdoFoil7').textContent = t.gValdoFoilOpt7;
  $('optGValdoFoil8').textContent = t.gValdoFoilOpt8;
  $('optGValdoFoil9').textContent = t.gValdoFoilOpt9;
  $('optGValdoFoil10').textContent = t.gValdoFoilOpt10;
  $('optGValdoFoil11').textContent = t.gValdoFoilOpt11;
  $('optGValdoFoil12').textContent = t.gValdoFoilOpt12;
  $('lblGValdoSimTitle').textContent = t.gSimTitle;
  $('btnGValdoSimRun').textContent = t.gSimRun;
  $('lblGValdoSimTarget').textContent = t.gSimTarget;
  $('gValdoSimTarget').placeholder = t.gSimTargetUniquePh;
  $('lblGValdoModsTitle').textContent = t.gValdoModsTitle;
  $('hlpGValdoMods').textContent = t.gValdoModsHlp;
  $('gValdoModsSearch').placeholder = t.gValdoModsSearchPh;
  $('lblGValdoListTitle').textContent = t.gValdoListTitle;
  $('hlpGValdoList').textContent = t.gValdoListHlp;
  $('gValdoSearch').placeholder = t.gSearchPh;

  ['gChanceTierThresh', 'gAncientTierThresh', 'gVoidbornTierThresh', 'gStackedTierThresh', 'gValdoTierThresh']
    .forEach(id => { $(id).title = t.lTierThreshTip; });
  ['gChanceTierMult', 'gAncientTierMult', 'gVoidbornTierMult', 'gStackedTierMult', 'gValdoTierMult']
    .forEach(id => { $(id).title = t.lTierMultTip; });

  document.querySelectorAll('#panelGamba .g-opt-rare').forEach(el => el.textContent = t.lSortRare);
  document.querySelectorAll('#panelGamba .g-opt-common').forEach(el => el.textContent = t.lSortCommon);
  document.querySelectorAll('#panelGamba .g-opt-alpha').forEach(el => el.textContent = t.lSortAlpha);
  document.querySelectorAll('#panelGamba .g-opt-mod').forEach(el => el.textContent = t.lSortMod);
  document.querySelectorAll('#panelGamba .g-lbl-onlymod').forEach(el => el.textContent = t.onlyMod);

  renderGambaTierChips();
  if (gambaSimOptions) updateChanceTargetSelect();
  if (gambaLoaded) {
    refreshGambaTierPreviews();
    for (const s of ['chance', 'ancient', 'voidborn', 'stacked', 'valdo']) {
      if (s === gambaSubTab || gambaCatalogLang[s] && gambaCatalogLang[s] !== lang) {
        loadGambaCatalog(s);
      }
    }
    if (gambaSubTab === 'valdo' && $('gValdoModsDetails')?.open) loadGambaCatalog('valdo_mod');
    syncGambaDisabledStates();
    Object.keys(GAMBA_SIM_OUT_IDS).forEach(m => {
      if (gambaLastSim[m]) renderGambaSimResult(GAMBA_SIM_OUT_IDS[m], gambaLastSim[m], m);
    });
  }
}

function renderGambaTierChips() {
  const t = T();
  const make = (containerId, inputId, presets) => {
    const el = $(containerId);
    if (!el) return;
    el.innerHTML = presets.map(p => {
      const txt = p.label ? `${p.label} (≤${p.val})` : `≤${p.val}`;
      return `<button type="button" class="qchip" data-gt="${inputId}" data-gv="${p.val}">${esc(txt)}</button>`;
    }).join('');
    el.querySelectorAll('.qchip').forEach(b => {
      b.onclick = () => {
        if (b.disabled) return;
        $(b.dataset.gt).value = b.dataset.gv;
        scheduleGambaTierPreview();
      };
    });
  };
  make('gChanceTierChips', 'gChanceTierThresh', [
    { label: t.lTpT0, val: 0.005 }, { label: t.lTpT01, val: 0.02 }, { label: t.lTpRare, val: 0.05 }
  ]);
  make('gAncientTierChips', 'gAncientTierThresh', [
    { label: t.lTpT0, val: 0.005 }, { label: t.lTpT01, val: 0.02 }, { label: t.lTpRare, val: 0.05 }
  ]);
  make('gVoidbornTierChips', 'gVoidbornTierThresh', [
    { label: t.lTpVeryRare, val: 0.02 }, { label: t.lTpRare, val: 0.05 }, { label: t.gTpBroad, val: 0.2 }
  ]);
  make('gStackedTierChips', 'gStackedTierThresh', [
    { label: t.lTpT0, val: 0.00005 }, { label: t.lTpVeryRare, val: 0.0005 }, { label: t.lTpRare, val: 0.003 }
  ]);
  make('gValdoTierChips', 'gValdoTierThresh', [
    { label: t.lTpT0, val: 0.01 }, { label: t.lTpT01, val: 0.05 }, { label: t.gTpBroad, val: 0.25 }
  ]);
  syncGambaDisabledStates();
}

function setGambaSectionEnabled(enabled, copyBtnId, bodyId, listId) {
  const copyBtn = $(copyBtnId);
  if (copyBtn) copyBtn.disabled = !enabled;
  const body = $(bodyId);
  if (body) {
    body.classList.toggle('gamba-is-off', !enabled);
    body.querySelectorAll('input, select, button').forEach(ctrl => {
      ctrl.disabled = !enabled;
    });
  }
  const list = $(listId);
  if (list) {
    list.classList.toggle('gamba-is-off', !enabled);
    list.querySelectorAll('[data-gf], [data-ginput], [data-gsave]').forEach(ctrl => {
      ctrl.disabled = !enabled;
    });
  }
}

function syncGambaDisabledStates() {
  setGambaSectionEnabled(!!$('gVoidbornEnabled')?.checked, 'btnGVoidbornCopyLoot', 'gVoidbornCtrlBody', 'gVoidbornList');
  setGambaSectionEnabled(!!$('gStackedEnabled')?.checked, 'btnGStackedCopyLoot', 'gStackedCtrlBody', 'gStackedList');
  const valdoOn = !!$('gValdoEnabled')?.checked;
  setGambaSectionEnabled(valdoOn, 'btnGValdoCopyLoot', 'gValdoCtrlBody', 'gValdoList');
  setGambaSectionEnabled(valdoOn, null, null, 'gValdoModsList');
}

function switchGambaSubTab(sub, opts = {}) {
  const valid = document.querySelector(`[data-gsub="${CSS.escape(String(sub || ''))}"]`) ? sub : 'chance';
  gambaSubTab = valid;
  $('panelGamba')?.classList.toggle('is-faustus', valid === 'faustus');
  $('btnSaveGamba').closest('.bs-page-actions').classList.toggle('hidden', valid === 'faustus');
  $('gPriceByCharacterLevel').closest('.gamba-vendor-card').classList.toggle('hidden', valid === 'faustus');
  $('lblGambaPageSub').classList.toggle('hidden', valid === 'faustus');
  if (opts.persist !== false && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', 'gamba', valid);
  const v14Active = typeof BS14 !== 'undefined' && typeof BS14.currentEntry === 'function' && BS14.currentEntry()?.tab === 'gamba';
  if (!v14Active) {
    document.querySelectorAll('#pageEconomy .route-nav .view-btn').forEach(b => b.classList.toggle('active', b.dataset.gsub === valid));
  }
  $('gambaSubChance').classList.toggle('hidden', valid !== 'chance');
  $('gambaSubAncient').classList.toggle('hidden', valid !== 'ancient');
  $('gambaSubVoidborn').classList.toggle('hidden', valid !== 'voidborn');
  $('gambaSubStacked').classList.toggle('hidden', valid !== 'stacked');
  $('gambaSubValdo').classList.toggle('hidden', valid !== 'valdo');
  $('gambaSubFaustus').classList.toggle('hidden', valid !== 'faustus');
  studioNav.syncUnsavedBar();
  if (valid === 'faustus') {
    if (!opts.skipLoad && typeof ensureFaustusExchangeLoaded === 'function') ensureFaustusExchangeLoaded();
  } else if (gambaLoaded && (!opts.skipLoad || gambaCatalogLang[valid] !== lang)) {
    loadGambaCatalog(valid);
    if (valid === 'valdo' && $('gValdoModsDetails')?.open) loadGambaCatalog('valdo_mod');
  }
}

async function loadGamba(forceDiscard = false) {
  const [cfgRes, simRes] = await Promise.all([
    apiRequest('/api/gamba/config', { cache: 'no-store' }),
    gambaSimOptions ? Promise.resolve(null) : apiRequest('/api/gamba/sim-options')
  ]);
  if (!cfgRes.ok) return;
  const data = cfgRes.data;
  const hadValdoDraft = !forceDiscard && gambaValdoDirtyCount() > 0 ? structuredClone(gambaValdoDraft) : null;
  clearGambaDrafts();
  gambaRules = { base: data.defaultChancePct ?? 0.4, cap: data.poolWeightCap ?? 0.406, min: data.ancientMinLevel ?? 40 };
  describeGambaRules();
  gambaConfig = data.config || {};
  const valdoNorm = normalizeGambaValdo(gambaConfig.valdo);
  gambaValdoSaved = structuredClone(valdoNorm);
  gambaValdoDraft = hadValdoDraft || structuredClone(valdoNorm);
  gambaValdoLoaded = true;
  if (simRes && simRes.ok) {
    gambaSimOptions = simRes.data;
    populateGambaSimOptions();
  }
  gambaLoaded = true;
  fillGambaForm(gambaConfig);
  studioNav.baseline('gamba', collectGambaForm);
  if (hadValdoDraft) {
    applyGambaValdoDraftToDom();
    studioNav.refresh('gamba');
  }
  renderGambaTierChips();
  refreshGambaTierPreviews();
  ensureGambaUniqueArtMap();
  if (typeof bsSync !== 'undefined') bsSync.notify('gamba.valdo', 'loaded', 'gamba.valdo');
  if (gambaSubTab === 'faustus') {
    if (typeof ensureFaustusExchangeLoaded === 'function') ensureFaustusExchangeLoaded();
  } else {
    loadGambaCatalog(gambaSubTab);
  }
}

function syncGambaPrice(enabled) {
  if (!gambaConfig) return;
  gambaConfig.priceByCharacterLevel = enabled;
  $('gPriceByCharacterLevel').checked = enabled;
  studioNav.patchBaseline('gamba', { priceByCharacterLevel: enabled });
}

function fillGambaForm(cfg) {
  $('gPriceByCharacterLevel').checked = !!cfg.priceByCharacterLevel;

  const ch = cfg.chance || {};
  $('gChanceBasePct').value = ch.baseUniqueChancePct ?? gambaRules.base;
  $('gChanceUseLoot').checked = !!ch.useLootWeights;
  $('gChanceTierThresh').value = ch.rareUniques?.maxBaseWeight ?? 0.02;
  $('gChanceTierMult').value = ch.rareUniques?.multiplier ?? 1;

  const anc = cfg.ancient || {};
  $('gAncientUseLoot').checked = !!anc.useLootWeights;
  $('gAncientTierThresh').value = anc.rareUniques?.maxBaseWeight ?? 0.02;
  $('gAncientTierMult').value = anc.rareUniques?.multiplier ?? 1;

  const vb = cfg.voidborn || {};
  $('gVoidbornEnabled').checked = !!vb.enabled;
  $('gVoidbornTierThresh').value = vb.rareUniques?.maxBaseWeight ?? 0.05;
  $('gVoidbornTierMult').value = vb.rareUniques?.multiplier ?? 1;

  const sd = cfg.stackedDeck || {};
  $('gStackedEnabled').checked = !!sd.enabled;
  $('gStackedUseLoot').checked = !!sd.useLootWeights;
  $('gStackedTierThresh').value = sd.rareCards?.maxBaseWeight ?? 100;
  $('gStackedTierMult').value = sd.rareCards?.multiplier ?? 1;

  const vd = cfg.valdo || {};
  $('gValdoEnabled').checked = !!vd.enabled;
  $('gValdoUseLoot').checked = !!vd.useLootWeights;
  $('gValdoTierThresh').value = vd.rareRewards?.maxBaseWeight ?? 0.05;
  $('gValdoTierMult').value = vd.rareRewards?.multiplier ?? 1;
  $('gValdoModsMin').value = vd.mapModsMin ?? 4;
  $('gValdoModsMax').value = vd.mapModsMax ?? 7;
  $('gValdoVoidPct').value = vd.voidMapChancePct ?? 25;
  $('gValdoFoil').value = String(vd.foilOverride ?? 0);
  syncGambaDisabledStates();
}

function collectGambaForm() {
  const num = (id, def) => {
    const v = parseFloat($(id).value);
    return Number.isFinite(v) ? v : def;
  };
  const intVal = (id, def) => {
    const v = parseInt($(id).value, 10);
    return Number.isFinite(v) ? v : def;
  };
  return {
    priceByCharacterLevel: $('gPriceByCharacterLevel').checked,
    chance: {
      baseUniqueChancePct: num('gChanceBasePct', gambaRules.base),
      useLootWeights: $('gChanceUseLoot').checked,
      rareUniques: { maxBaseWeight: num('gChanceTierThresh', 0.02), multiplier: num('gChanceTierMult', 1) }
    },
    ancient: {
      useLootWeights: $('gAncientUseLoot').checked,
      rareUniques: { maxBaseWeight: num('gAncientTierThresh', 0.02), multiplier: num('gAncientTierMult', 1) }
    },
    voidborn: {
      enabled: $('gVoidbornEnabled').checked,
      rareUniques: { maxBaseWeight: num('gVoidbornTierThresh', 0.05), multiplier: num('gVoidbornTierMult', 1) }
    },
    stackedDeck: {
      enabled: $('gStackedEnabled').checked,
      useLootWeights: $('gStackedUseLoot').checked,
      rareCards: { maxBaseWeight: num('gStackedTierThresh', 100), multiplier: num('gStackedTierMult', 1) }
    },
    valdo: {
      enabled: $('gValdoEnabled').checked,
      useLootWeights: $('gValdoUseLoot').checked,
      mapModsMin: intVal('gValdoModsMin', 4),
      mapModsMax: intVal('gValdoModsMax', 7),
      voidMapChancePct: num('gValdoVoidPct', 25),
      foilOverride: intVal('gValdoFoil', 0),
      rareRewards: { maxBaseWeight: num('gValdoTierThresh', 0.05), multiplier: num('gValdoTierMult', 1) }
    }
  };
}

async function saveGamba(opts = null) {
  const panel = $('panelGamba');
  if (panel && !opts?.fromBatch) {
    const fields = panel.querySelectorAll('#gChanceBasePct, #gValdoModsMin, #gValdoModsMax, #gValdoVoidPct, input[id$="TierThresh"], input[id$="TierMult"]');
    if (typeof validNumbers === 'function' && !validNumbers(fields)) return false;
  }

  const pendingRows = [];
  for (const [sub, rows] of Object.entries(gambaRowDrafts)) {
    for (const [key, raw] of rows.entries()) {
      const factor = Number(String(raw ?? '').trim().replace(/,/g, '.'));
      if (!Number.isFinite(factor) || factor < 0 || factor > 1000000) {
        if (!opts?.silentToast && typeof toast === 'function') toast((lang === 'ru' ? 'Проверьте вес предмета: ' : 'Check item weight: ') + key, 'warn');
        return false;
      }
      pendingRows.push([sub, key, raw, factor]);
    }
  }

  const payload = (panel && $('gPriceByCharacterLevel'))
    ? collectGambaForm()
    : { ...(gambaConfig || {}), valdo: normalizeGambaValdo(gambaValdoDraft || gambaConfig?.valdo) };
  if (opts?.fromBatch && gambaValdoDraft) payload.valdo = normalizeGambaValdo(gambaValdoDraft);

  if (panel) panel.inert = true;
  let res;
  try {
    const saveHeaders = { 'Content-Type': 'application/json' };
    if (opts?.skipRevision || pendingRows.length > 0) saveHeaders['X-BS-Skip-Revision'] = '1';
    res = await apiRequest('/api/gamba/save', {
      method: 'POST', headers: saveHeaders,
      body: JSON.stringify(payload)
    });
    if (!res.ok) return false;
    for (let idx = 0; idx < pendingRows.length; idx++) {
      const [sub, key, raw, factor] = pendingRows[idx];
      const rowHeaders = { 'Content-Type': 'application/json' };
      if (opts?.skipRevision || idx < pendingRows.length - 1) rowHeaders['X-BS-Skip-Revision'] = '1';
      const rr = await apiRequest('/api/gamba/item/save', {
        method: 'POST', headers: rowHeaders,
        body: JSON.stringify({ sub, key, factor })
      });
      if (!rr.ok) return false;
      if (gambaRowDrafts[sub]?.get(key) === raw) gambaRowDrafts[sub].delete(key);
    }
  } finally {
    if (panel) panel.inert = false;
  }
  const data = res.data;
  gambaConfig = data.config || payload;
  const valdoNorm = normalizeGambaValdo(gambaConfig.valdo);
  gambaValdoSaved = structuredClone(valdoNorm);
  gambaValdoDraft = structuredClone(valdoNorm);
  gambaValdoLoaded = true;
  if ($('gPriceByCharacterLevel')) {
    fillGambaForm(gambaConfig);
    if (typeof studioNav !== 'undefined') studioNav.baseline('gamba', collectGambaForm);
  }
  if (gambaLoaded && gambaSubTab !== 'faustus') loadGambaCatalog(gambaSubTab);
  if (typeof bsSync !== 'undefined') bsSync.notify('gamba.valdo', 'saved', 'gamba.valdo');
  if (!opts?.silentToast && typeof toast === 'function') toast(T().gToastSaved);
  return true;
}

async function discardGamba() {
  if (!gambaConfig) return;
  clearGambaDrafts();
  const valdoNorm = normalizeGambaValdo(gambaConfig.valdo);
  gambaValdoSaved = structuredClone(valdoNorm);
  gambaValdoDraft = structuredClone(valdoNorm);
  fillGambaForm(gambaConfig);
  studioNav.baseline('gamba', collectGambaForm);
  if (typeof bsSync !== 'undefined') bsSync.notify('gamba.valdo', 'discarded', 'gamba.valdo');
  if (gambaSubTab !== 'faustus') loadGambaCatalog(gambaSubTab);
}

async function discardGambaValdo() {
  if (!gambaValdoSaved) return ensureGambaValdoLoaded();
  gambaValdoDraft = structuredClone(gambaValdoSaved);
  applyGambaValdoDraftToDom();
  if (typeof bsSync !== 'undefined') bsSync.notify('gamba.valdo', 'discarded', 'gamba.valdo');
  return true;
}

async function resetGamba() {
  if (!(await bsConfirm(T().gReset + '?'))) return;
  const res = await apiRequest('/api/gamba/reset', { method: 'POST' });
  if (!res.ok) return;
  const data = res.data;
  clearGambaDrafts();
  gambaConfig = data.config || {};
  const valdoNorm = normalizeGambaValdo(gambaConfig.valdo);
  gambaValdoSaved = structuredClone(valdoNorm);
  gambaValdoDraft = structuredClone(valdoNorm);
  gambaValdoLoaded = true;
  fillGambaForm(gambaConfig);
  studioNav.baseline('gamba', collectGambaForm);
  refreshGambaTierPreviews();
  if (typeof bsSync !== 'undefined') bsSync.notify('gamba.valdo', 'saved', 'gamba.valdo');
  if (gambaSubTab !== 'faustus') loadGambaCatalog(gambaSubTab);
  toast(T().gToastReset);
}

async function copyGambaFromLoot(sub) {
  if (!(await bsConfirm(lang === 'ru' ? 'Заменить веса этого раздела сохранёнными весами из «Лута»?'
    : 'Replace this section’s weights with the saved weights from Loot?'))) return;
  const res = await apiRequest('/api/gamba/copy-from-loot', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ sub })
  });
  if (!res.ok) return;
  const data = res.data;
  gambaConfig = data.config || {};
  gambaRowDrafts[sub].clear();
  studioNav.refresh('gamba');
  loadGambaCatalog(sub);
  toast(T().gToastCopied(data.copied || 0));
}

function scheduleGambaTierPreview() {
  gambaTierRequests.schedule(refreshGambaTierPreviews, 160);
}

async function refreshGambaTierPreviews() {
  const ch = $('gChanceTierThresh').value || 0.02;
  const anc = $('gAncientTierThresh').value || 0.02;
  const vb = $('gVoidbornTierThresh').value || 0.05;
  const sd = $('gStackedTierThresh').value || 100;
  const vd = $('gValdoTierThresh').value || 0.05;
  const current = gambaTierRequests.begin();
  const res = await apiRequest(`/api/gamba/tier-preview?chance=${encodeURIComponent(ch)}&ancient=${encodeURIComponent(anc)}&voidborn=${encodeURIComponent(vb)}&stacked=${encodeURIComponent(sd)}&valdo=${encodeURIComponent(vd)}`, undefined, current);
  if (!current() || !res.ok) return;
  const d = res.data;
  const t = T();
  $('gChanceTierPreview').textContent = t.lTierMatch(d.chance.count, d.chance.samples || []);
  $('gAncientTierPreview').textContent = t.lTierMatch(d.ancient.count, d.ancient.samples || []);
  $('gVoidbornTierPreview').textContent = t.lTierMatch(d.voidborn.count, d.voidborn.samples || []);
  $('gStackedTierPreview').textContent = t.lTierMatch(d.stacked.count, d.stacked.samples || []);
  if (d.valdo) $('gValdoTierPreview').textContent = t.lTierMatch(d.valdo.count, d.valdo.samples || []);
}

function gambaSubDom(sub) {
  switch (sub) {
    case 'chance': return { search: 'gChanceSearch', sort: 'gChanceSort', onlyMod: 'gChanceOnlyMod', list: 'gChanceList', count: 'gChanceCountInfo' };
    case 'ancient': return { search: 'gAncientSearch', sort: 'gAncientSort', onlyMod: 'gAncientOnlyMod', list: 'gAncientList', count: 'gAncientCountInfo' };
    case 'voidborn': return { search: 'gVoidbornSearch', sort: 'gVoidbornSort', onlyMod: 'gVoidbornOnlyMod', list: 'gVoidbornList', count: 'gVoidbornCountInfo' };
    case 'valdo': return { search: 'gValdoSearch', sort: 'gValdoSort', onlyMod: 'gValdoOnlyMod', list: 'gValdoList', count: 'gValdoCountInfo' };
    case 'valdo_mod': return { search: 'gValdoModsSearch', sort: 'gValdoModsSort', onlyMod: 'gValdoModsOnlyMod', list: 'gValdoModsList', count: 'gValdoModsCountInfo' };
    default: return { search: 'gStackedSearch', sort: 'gStackedSort', onlyMod: 'gStackedOnlyMod', list: 'gStackedList', count: 'gStackedCountInfo' };
  }
}

async function loadGambaCatalog(sub) {
  if (!['chance', 'ancient', 'voidborn', 'stacked', 'valdo', 'valdo_mod'].includes(sub)) return;
  const dom = gambaSubDom(sub);
  const q = $(dom.search).value.trim();
  const sort = $(dom.sort).value || 'rare';
  const onlyMod = $(dom.onlyMod).checked ? '1' : '0';
  const current = gambaSearch(sub).begin();
  const res = await apiRequest(`/api/gamba/catalog?sub=${encodeURIComponent(sub)}&q=${encodeURIComponent(q)}&sort=${encodeURIComponent(sort)}&onlyMod=${onlyMod}&limit=120`, undefined, current);
  if (!current() || !res.ok) return;
  const data = res.data;
  const items = data.items || [];
  $(dom.count).textContent = T().uCount(items.length, data.total || 0);
  renderGambaCatalogRows(sub, dom.list, items);
}

function renderGambaCatalogRows(sub, containerId, items) {
  gambaCatalogLang[sub] = lang;
  const t = T();
  const box = $(containerId);
  if (!items.length) {
    box.innerHTML = `<div class="gamba-empty">${esc(t.gListEmpty)}</div>`;
    syncGambaDisabledStates();
    return;
  }
  const chips = sub === 'valdo' ? [0, 0.2, 0.5, 1, 2, 5, 10]
    : sub === 'valdo_mod' ? [0, 0.5, 1, 2, 5]
    : [0, 0.5, 1, 2, 5, 10, 50];
  const nameCls = sub === 'stacked' ? 'is-card' : sub === 'valdo_mod' ? 'is-mod' : 'is-unique';
  const fmtSub = raw => {
    if (!raw) return '';
    if (sub === 'voidborn') return raw.replace(/^Foil variants:/i, t.gFoilVariants);
    if (sub === 'valdo') return raw.replace(/^Maps:/i, t.gValdoMapsPrefix);
    return raw;
  };
  box.innerHTML = `
    <table class="gamba-table">
      <thead>
        <tr>
          <th>${esc(t.gThItem)}</th>
          <th class="gamba-th-num">${esc(t.gThBase)}</th>
          <th class="gamba-th-num">${esc(t.gThEff)}</th>
          <th>${esc(t.gThPresets)}</th>
          <th class="gamba-th-input">${esc(t.gThWeight)}</th>
        </tr>
      </thead>
      <tbody>
        ${items.map(it => {
          const fVal = Number(it.factor);
          return `
            <tr class="gamba-row${it.modified ? ' modified' : ''}" data-gkey="${esc(it.key)}">
              <td>
                <div class="gamba-cell-item">
                  ${gambaRowIconHtml(sub, it)}
                  <div class="gamba-row-info">
                    <div class="gamba-row-name ${nameCls}">${esc(it.name)}</div>
                    <div class="gamba-row-meta">${esc(fmtSub(it.sub))}${sub === 'stacked' && it.dropScope && it.dropScope !== 'global' ? ' ' + buildCardScopeBadgeHtml(it.dropScope, it.dropSourceSummary) : ''}</div>
                  </div>
                </div>
              </td>
              <td class="gamba-col-num" title="${esc(it.baseWeight)}">${esc(fmtWeightVal(it.baseWeight))}</td>
              <td class="gamba-col-num gamba-col-eff${it.modified ? ' is-mod' : ''}" title="${esc(it.effectiveWeight)}">${esc(fmtWeightVal(it.effectiveWeight))}</td>
              <td class="gamba-col-presets">
                <div class="gamba-presets-row">
                  ${chips.map(c => `<button type="button" class="qchip${it.modified && Math.abs(fVal - c) < 1e-6 ? ' active' : ''}" data-gf="${c}">${c === 0 ? '0' : '×' + c}</button>`).join('')}
                </div>
              </td>
              <td class="gamba-col-input">
                <div class="gamba-input-row">
                  <input type="number" step="0.0001" min="0" max="1000000" class="input-sm" data-ginput aria-label="${esc(t.gThWeight)} · ${esc(it.name)}" value="${it.factor}">
                  <button type="button" class="btn sm gamba-apply-btn" data-gsave title="${esc(t.apply)}" aria-label="${esc(t.apply)}">✓</button>
                </div>
              </td>
            </tr>
          `;
        }).join('')}
      </tbody>
    </table>
  `;

  box.querySelectorAll('tr.gamba-row').forEach(row => {
    const key = row.dataset.gkey;
    const inp = row.querySelector('[data-ginput]');
    const saveBtn = row.querySelector('[data-gsave]');
    if (globalThis.bsSprites) saveBtn.replaceChildren(bsSprites.glyph('check', 17));
    const drafts = gambaRowDrafts[sub];
    const track = () => {
      if (!inp.validity.valid || !inp.value || Number(inp.value) !== Number(inp.defaultValue)) drafts.set(key, inp.value);
      else drafts.delete(key);
      globalThis.bsAdmin?.trackRow('gamba', drafts, key, row.querySelector('.gamba-row-name')?.textContent || key,
          [['weight', inp.defaultValue, inp.value]]);
      row.classList.toggle('has-draft', drafts.has(key));
      studioNav.refresh('gamba');
    };
    if (drafts.has(key)) { inp.value = drafts.get(key); row.classList.add('has-draft'); }
    inp.oninput = track;
    row.querySelectorAll('[data-gf]').forEach(btn => {
      btn.onclick = () => {
        if (btn.disabled) return;
        inp.value = btn.dataset.gf;
        track();
        saveGambaItemWeight(sub, key, parseFloat(btn.dataset.gf));
      };
    });
    saveBtn.onclick = () => {
      if (saveBtn.disabled) return;
      if (validNumbers([inp])) saveGambaItemWeight(sub, key, inp.valueAsNumber);
    };
    inp.onkeydown = e => {
      if (e.key === 'Enter' && !inp.disabled) saveBtn.click();
    };
  });
  syncGambaDisabledStates();
}

async function saveGambaItemWeight(sub, key, factor) {
  const rows = gambaRowDrafts[sub];
  const sent = rows.get(key);
  const row = $(gambaSubDom(sub).list).querySelector(`[data-gkey="${CSS.escape(key)}"]`);
  if (row) row.inert = true;
  const res = await apiRequest('/api/gamba/item/save', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ sub, key, factor })
  });
  if (row) row.inert = false;
  if (!res.ok) return;
  if (rows.get(key) === sent) rows.delete(key);
  studioNav.refresh('gamba');
  loadGambaCatalog(sub);
  toast(T().toastSaved);
}

// ---- Simulators ----

function populateGambaSimOptions() {
  if (!gambaSimOptions) return;

  // Chance bases
  renderChanceBaseSelect('');

  // Ancient groups
  const ancSel = $('gAncientSimGroup');
  const groups = gambaSimOptions.ancientGroups || [];
  ancSel.innerHTML = groups.map(g =>
    `<option value="${esc(g.groupKey)}">${esc(g.itemClass)} (${g.width}×${g.height}) — ${g.uniqueCount}</option>`
  ).join('');
  const beltOpt = groups.find(g => g.groupKey === 'Belt|2x1');
  if (beltOpt) ancSel.value = beltOpt.groupKey;

  const ancList = $('gAncientTargetDatalist');
  ancList.innerHTML = (gambaSimOptions.ancientNames || []).map(n => `<option value="${esc(n)}"></option>`).join('');

  // Voidborn datalist
  const vbList = $('gVoidbornTargetDatalist');
  vbList.innerHTML = (gambaSimOptions.voidbornNames || []).map(n => `<option value="${esc(n)}"></option>`).join('');

  // Stacked Deck datalist
  const sdList = $('gStackedTargetDatalist');
  sdList.innerHTML = (gambaSimOptions.stackedCards || []).map(c => `<option value="${esc(c.name)}"></option>`).join('');

  // Valdo's Puzzle Box datalist
  const vdList = $('gValdoTargetDatalist');
  vdList.innerHTML = (gambaSimOptions.valdoNames || []).map(n => `<option value="${esc(n)}"></option>`).join('');
}

function renderChanceBaseSelect(filterText) {
  if (!gambaSimOptions) return;
  const bases = gambaSimOptions.chanceBases || [];
  const q = (filterText || '').trim().toLowerCase();
  const filtered = q
    ? bases.filter(b => b.baseName.toLowerCase().includes(q)
        || b.itemClass.toLowerCase().includes(q)
        || (b.uniqueNames || []).some(u => u.toLowerCase().includes(q)))
    : bases;

  const sel = $('gChanceSimBase');
  const prev = sel.value;
  sel.innerHTML = filtered.map(b =>
    `<option value="${esc(b.baseTypeId)}">${esc(b.baseName)} (${b.uniqueNames.length}: ${esc(b.uniqueNames.slice(0, 3).join(', '))}${b.uniqueNames.length > 3 ? '…' : ''})</option>`
  ).join('');

  if (prev && filtered.some(b => b.baseTypeId === prev)) {
    sel.value = prev;
  } else {
    const def = filtered.find(b => b.baseName === 'Heavy Belt') || filtered.find(b => b.baseName === 'Leather Belt') || filtered[0];
    if (def) sel.value = def.baseTypeId;
  }
  updateChanceTargetSelect();
}

function updateChanceTargetSelect() {
  if (!gambaSimOptions) return;
  const baseId = $('gChanceSimBase').value;
  const base = (gambaSimOptions.chanceBases || []).find(b => b.baseTypeId === baseId);
  const sel = $('gChanceSimTarget');
  const prev = sel.value;
  const names = base ? (base.uniqueNames || []) : [];
  sel.innerHTML = `<option value="">${esc(T().gSimTargetAny)}</option>`
    + names.map(n => `<option value="${esc(n)}">${esc(n)}</option>`).join('');
  if (prev && names.includes(prev)) {
    sel.value = prev;
  } else if (names.length === 1) {
    sel.value = names[0];
  }
}

async function runGambaSimulation(mode) {
  const btnId = { chance: 'btnGChanceSimRun', ancient: 'btnGAncientSimRun', voidborn: 'btnGVoidbornSimRun', stacked: 'btnGStackedSimRun', valdo: 'btnGValdoSimRun' }[mode];
  const outId = { chance: 'gChanceSimOut', ancient: 'gAncientSimOut', voidborn: 'gVoidbornSimOut', stacked: 'gStackedSimOut', valdo: 'gValdoSimOut' }[mode];
  const btn = $(btnId);
  if (!validNumbers(document.querySelectorAll('#gChanceBasePct, #gValdoModsMin, #gValdoModsMax, #gValdoVoidPct, #panelGamba input[id$="TierThresh"], #panelGamba input[id$="TierMult"]'))) return;
  if (mode === 'ancient' && !validNumbers([$('gAncientSimIlvl')])) return;
  if (mode === 'chance' && !$('gChanceSimBase').value) return toast(lang === 'ru' ? 'Выберите базовый предмет.' : 'Select a base item.');
  const weights = {};
  for (const [key, raw] of gambaRowDrafts[mode]) {
    const n = Number(raw);
    if (!raw || !Number.isFinite(n) || n < 0 || n > 1000000 || Math.abs(n * 10000 - Math.round(n * 10000)) > 0.00001)
      return toast(lang === 'ru' ? 'Проверьте изменённые веса.' : 'Check the edited weights.');
    weights[key] = n;
  }
  btn.disabled = true;
  btn.textContent = T().gSimRunning;

  try {
    const body = { mode, rolls: 10000, config: collectGambaForm() };
    if (mode === 'stacked') body.config.stackedDeck.cardWeights = weights;
    else if (mode === 'valdo') body.config.valdo.rewardWeights = weights;
    else body.config[mode].uniqueWeights = weights;
    if (mode === 'chance') {
      body.baseTypeId = $('gChanceSimBase').value;
      body.targetName = $('gChanceSimTarget').value || null;
    } else if (mode === 'ancient') {
      const gk = $('gAncientSimGroup').value || 'Belt|2x1';
      const [cls, dim] = gk.split('|');
      const [w, h] = (dim || '2x1').split('x').map(n => parseInt(n, 10) || 1);
      body.itemClass = cls;
      body.width = w;
      body.height = h;
      body.ilvl = $('gAncientSimIlvl').valueAsNumber;
      body.sourceName = $('gAncientSimSource').value.trim() || null;
      body.targetName = $('gAncientSimTarget').value.trim() || null;
    } else if (mode === 'voidborn') {
      body.targetName = $('gVoidbornSimTarget').value.trim() || null;
    } else if (mode === 'stacked') {
      body.targetName = $('gStackedSimTarget').value.trim() || null;
    } else if (mode === 'valdo') {
      body.targetName = $('gValdoSimTarget').value.trim() || null;
    }

    const res = await apiRequest('/api/gamba/simulate', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    });
    if (!res.ok) return;
    const sim = res.data;
    renderGambaSimResult(outId, sim, mode);
  } finally {
    btn.disabled = false;
    btn.textContent = T().gSimRun;
  }
}

function renderGambaSimResult(outId, sim, mode) {
  const t = T();
  const out = $(outId);
  const simMode = sim.mode || mode;
  if (simMode) gambaLastSim[simMode] = sim;
  if (sim.note) {
    const msg = lang === 'ru' ? ({
      chance: 'Для этой базы нет подходящих уникальных предметов с положительным весом.',
      ancient: 'Нет подходящих предметов для выбранного класса, размера, уровня и весов.',
      voidborn: 'В реликварии нет доступных наград с положительным весом.',
      stacked: 'Нет доступных карт гадания с положительным весом.',
      valdo: 'В пуле Valdo\'s Puzzle Box нет наград с положительным весом.'
    })[mode] : sim.note;
    out.innerHTML = `<div class="gamba-empty">${esc(msg)}</div>`;
    return;
  }

  const kpis = [];
  if (sim.mode === 'chance') {
    kpis.push({ lbl: t.gSimKpiTotal, val: `${sim.totalHits} (${sim.totalHitPct}%)` });
    kpis.push({ lbl: t.gSimKpiEff, val: `${sim.effectiveUniqueChancePct}%` });
  }
  kpis.push({ lbl: t.gSimKpiPool, val: `${sim.poolSize}` });
  if (sim.mode === 'valdo' && sim.voidMapPct != null) {
    kpis.push({ lbl: t.gSimKpiVoid, val: `${sim.voidMapPct}%` });
  }
  if (sim.targetName) {
    kpis.push({ lbl: `${t.gSimKpiTarget}: ${sim.targetName}`, val: `${sim.targetHits} (${sim.targetHitPct}%)` });
    kpis.push({ lbl: t.gSimKpiAvg, val: sim.targetHits > 0 ? `~${sim.targetAvgRolls}` : '—' });
  }

  let foilsHtml = '';
  if (sim.mode === 'valdo' && sim.foilCounts && Object.keys(sim.foilCounts).length > 0) {
    const entries = Object.entries(sim.foilCounts).sort((a, b) => Number(a[0]) - Number(b[0]));
    foilsHtml = `<div class="gamba-valdo-foils"><span class="gamba-valdo-foils-lbl">${esc(t.gSimFoilsTitle)}:</span> ${entries.map(([f, cnt]) => {
      const pct = sim.rolls > 0 ? ((cnt * 100) / sim.rolls).toFixed(1) : '0.0';
      const lbl = t['gValdoFoilOpt' + f] || ('#' + f);
      return `<span class="gamba-foil-chip">${esc(lbl)} <b>${pct}%</b></span>`;
    }).join('')}</div>`;
  }

  const renderTable = (title, rows) => {
    if (!rows || !rows.length) return '';
    return `
      <div class="gamba-sim-table-wrap">
        <div class="gamba-sim-table-title">${esc(title)}</div>
        <table class="loot-table">
          <thead>
            <tr>
              <th>${esc(t.gSimThItem)}</th>
              <th>${esc(t.gSimThHits)}</th>
              <th>${esc(t.gSimThPct)}</th>
              <th>${esc(t.gSimThAvg)}</th>
              <th>${esc(t.gSimThWeight)}</th>
            </tr>
          </thead>
          <tbody>
            ${rows.map(r => `
              <tr>
                <td><b>${esc(r.name)}</b></td>
                <td>${r.hits}</td>
                <td>${r.hitPct}%</td>
                <td>${r.avgPerHit > 0 ? '~' + r.avgPerHit : '—'}</td>
                <td class="gamba-sim-weight" title="${esc(r.baseWeight)} → ${esc(r.effectiveWeight)}">${esc(fmtWeightVal(r.baseWeight))} → ${esc(fmtWeightVal(r.effectiveWeight))}</td>
              </tr>`).join('')}
          </tbody>
        </table>
      </div>`;
  };

  let tablesHtml = '';
  if (!sim.topDrops || sim.topDrops.length === 0) {
    tablesHtml = `<div class="gamba-sim-empty">${esc(t.gSimNoHits)}</div>`;
  } else if (sim.mode === 'chance') {
    tablesHtml = `<div class="gamba-sim-tables is-single">${renderTable(t.gSimDistTitle, sim.topDrops)}</div>`;
  } else {
    tablesHtml = `<div class="gamba-sim-tables">
      ${renderTable(t.gSimTopTitle, sim.topDrops)}
      ${renderTable(t.gSimRareTitle, sim.rareDrops)}
    </div>`;
  }

  out.innerHTML = `
    <div class="calc-grid gamba-sim-kpis">
      ${kpis.map(k => `<div class="calc-card"><div class="calc-lbl">${esc(k.lbl)}</div><div class="calc-val">${esc(k.val)}</div></div>`).join('')}
    </div>
    ${foilsHtml}
    ${tablesHtml}
  `;
}

function wireGambaEvents() {
  document.querySelectorAll('[data-gsub]').forEach(btn => {
    btn.onclick = () => switchGambaSubTab(btn.dataset.gsub);
  });

  $('btnSaveGamba').onclick = () => saveGamba();
  studioNav.register('gamba', { save: () => saveGamba(), discard: discardGamba });
  $('btnResetGamba').onclick = resetGamba;

  $('btnGChanceCopyLoot').onclick = () => copyGambaFromLoot('chance');
  $('btnGAncientCopyLoot').onclick = () => copyGambaFromLoot('ancient');
  $('btnGVoidbornCopyLoot').onclick = () => copyGambaFromLoot('voidborn');
  $('btnGStackedCopyLoot').onclick = () => copyGambaFromLoot('stacked');
  $('btnGValdoCopyLoot').onclick = () => copyGambaFromLoot('valdo');

  const onValdoDomChange = () => {
    syncGambaDisabledStates();
    syncGambaValdoDraftFromDom();
    if (typeof bsSync !== 'undefined') bsSync.notify('gamba.valdo', 'draft', 'gamba.valdo');
  };
  $('gVoidbornEnabled').onchange = syncGambaDisabledStates;
  $('gStackedEnabled').onchange = syncGambaDisabledStates;
  $('gValdoEnabled').onchange = onValdoDomChange;
  ['gValdoUseLoot', 'gValdoModsMin', 'gValdoModsMax', 'gValdoVoidPct', 'gValdoFoil', 'gValdoTierThresh', 'gValdoTierMult'].forEach(id => {
    const el = $(id);
    if (!el) return;
    el.addEventListener('input', onValdoDomChange);
    el.addEventListener('change', onValdoDomChange);
  });

  ['gChanceTierThresh', 'gAncientTierThresh', 'gVoidbornTierThresh', 'gStackedTierThresh', 'gValdoTierThresh'].forEach(id => {
    $(id).oninput = scheduleGambaTierPreview;
  });

  ['chance', 'ancient', 'voidborn', 'stacked', 'valdo', 'valdo_mod'].forEach(sub => {
    const dom = gambaSubDom(sub);
    $(dom.search).oninput = () => {
      gambaSearch(sub).schedule(() => loadGambaCatalog(sub), 180);
    };
    $(dom.sort).onchange = () => loadGambaCatalog(sub);
    $(dom.onlyMod).onchange = () => loadGambaCatalog(sub);
  });

  $('gValdoModsDetails').ontoggle = () => {
    if ($('gValdoModsDetails').open && gambaLoaded) loadGambaCatalog('valdo_mod');
  };

  $('gChanceSimBaseSearch').oninput = e => renderChanceBaseSelect(e.target.value);
  $('gChanceSimBase').onchange = updateChanceTargetSelect;

  $('btnGChanceSimRun').onclick = () => runGambaSimulation('chance');
  $('btnGAncientSimRun').onclick = () => runGambaSimulation('ancient');
  $('btnGVoidbornSimRun').onclick = () => runGambaSimulation('voidborn');
  $('btnGStackedSimRun').onclick = () => runGambaSimulation('stacked');
  $('btnGValdoSimRun').onclick = () => runGambaSimulation('valdo');
}

async function resetGambaValdoCache(reload = false) {
  gambaValdoLoaded = false;
  gambaValdoSaved = null;
  gambaValdoDraft = null;
  if (reload) {
    await ensureGambaValdoLoaded();
    if ($('gValdoEnabled')) applyGambaValdoDraftToDom();
  } else if (typeof bsSync !== 'undefined') {
    bsSync.notify('gamba.valdo', 'loaded', 'gamba.valdo');
  }
}

if (typeof bsSync !== 'undefined') {
  bsSync.register('gamba.valdo', {
    view: 'gamba',
    baseline: false,
    ensureLoaded: ensureGambaValdoLoaded,
    isLoaded: () => !!gambaValdoLoaded && !!gambaValdoDraft,
    getDraft: () => gambaValdoDraft,
    getSaved: () => gambaValdoSaved,
    applyExternal: () => {
      applyGambaValdoDraftToDom();
      if ($('gChanceTierThresh')) scheduleGambaTierPreview();
    },
    save: opts => saveGamba(opts),
    discard: opts => discardGambaValdo(opts),
    dirtyCount: () => gambaValdoDirtyCount(),
    isDirty: () => gambaValdoDirtyCount() > 0,
    countActive: () => countGambaValdoActive()
  });
}
