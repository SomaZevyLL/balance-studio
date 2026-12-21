// ===== IDOLS TAB =====
const idolModDrafts = new Map();
let idolsLoaded = false;
let idolCatalogData = null;
let idolSideFilter = 'all';
let idolSizeFilter = 'all';

function applyLangIdols() {
  const t = T();
  $('lblIdolsPageTitle').textContent = t.idolsPageTitle;
  $('lblIdolSysTitle').textContent = t.iSysTitle;
  $('hlpIdolSysPanel').textContent = t.iSysPanelHlp;
  $('lblIdolSysEnabled').textContent = t.iSysEnabled;
  $('lblIdolSysAtlasTree').textContent = t.iSysAtlasTree;
  $('lblIdolSysFaustus').textContent = t.iSysFaustus;
  $('lblIdolSysDropRate').textContent = t.iSysDropRate;
  $('hlpIdolSysDropRate').textContent = t.iSysDropRateHlp;
  $('lblIdolSysUniqueChance').textContent = t.iSysUniqueChance;
  $('hlpIdolSysUniqueChance').textContent = t.iSysUniqueChanceHlp;
  $('iSubScaling').textContent = t.iSubScaling;
  $('iSubMods').textContent = t.iSubMods;
  $('iSubUniques').textContent = t.iSubUniques;
  $('lblIdolMapTitle').textContent = t.iMapTitle;
  $('lblIdolMapEnabled').textContent = t.iMapEnabled;
  $('btnSaveIdolConfig').textContent = t.iSaveConfig;
  $('btnResetAllIdols').textContent = t.iResetAll;
  $('lblIdolMapMode').textContent = t.iMapMode;
  $('optModeMods').textContent = t.iModeMods;
  $('optModeSize').textContent = t.iModeSize;
  $('optModeCells').textContent = t.iModeCells;
  $('optModeCount').textContent = t.iModeCount;
  $('lblIdolFreeThreshold').textContent = t.iFreeThreshold;
  $('hlpIdolFreeThreshold').textContent = t.iHlpFree;
  $('lblIdolExponent').textContent = t.iExponent;
  $('hlpIdolExponent').textContent = t.iHlpExp;
  $('lblIdolUniqueModW').textContent = t.iUniqueModW;
  $('hlpIdolUniqueModW').textContent = t.iUniqueModWHlp;
  $('lblIdolUniqueSizeB').textContent = t.iUniqueSizeB;
  $('lblIBaseLife').textContent = t.iBaseLife;
  $('lblIBaseDmg').textContent = t.iBaseDmg;
  $('lblIBaseSpd').textContent = t.iBaseSpd;
  $('lblIBaseExtra').textContent = t.iBaseExtra;
  $('lblIPerLife').textContent = t.iPerLife;
  $('lblIPerDmg').textContent = t.iPerDmg;
  $('lblIPerSpd').textContent = t.iPerSpd;
  $('lblIPerExtra').textContent = t.iPerExtra;
  $('optExtraNone').textContent = t.iExtraNone;
  $('optExtraPhysDr').textContent = t.iExtraPhysDr;
  $('optExtraEleRes').textContent = t.iExtraEleRes;
  $('optExtraCrit').textContent = t.iExtraCrit;
  $('optExtraLifeEs').textContent = t.iExtraLifeEs;
  $('lblIdolPreviewTitle').textContent = t.iPreviewTitle;
  $('thIScen').textContent = t.thIScen;
  $('thIUnits').textContent = t.thIUnits;
  $('thILife').textContent = t.thILife;
  $('thIDmg').textContent = t.thIDmg;
  $('thISpd').textContent = t.thISpd;
  $('thIExtra').textContent = t.thIExtra;
  $('lblIdolModsTitle').textContent = t.iModsTitle;
  $('hlpIdolCommands').textContent = t.iHlpCmd;
  $('lblIdolGlobalScale').textContent = t.iGlobalScale;
  $('idolModSearch').placeholder = t.iModSearchPh;
  $('lblIdolOnlyModified').textContent = t.onlyMod;
  $('lblIdolSideFilter').textContent = t.iSideLbl;
  $('lblIdolSizeFilter').textContent = t.iSizeLbl;
  $('lblIdolUniquesTitle').textContent = t.iUniquesTitle;
  $('hlpIdolUniques').textContent = t.iHlpUniques;
  $('idolUniqueSearch').placeholder = t.iUniqueSearchPh;
  if (idolCatalogData) {
    renderIdolFilterPills();
    renderIdolPreview();
    renderIdolModList();
    renderIdolUniqueGrid();
  }
}

async function loadIdols() {
  const res = await apiRequest('/api/idols/catalog');
  if (!res.ok) return;
  idolCatalogData = res.data;
  idolsLoaded = true;
  idolModDrafts.clear();
  fillIdolConfigInputs(idolCatalogData.config || {});
  studioNav.baseline('idols');
  renderIdolFilterPills();
  renderIdolPreview();
  renderIdolModList();
  renderIdolUniqueGrid();
}

function fillIdolConfigInputs(cfg) {
  $('iSysEnabled').checked = !!cfg.enabled;
  $('iSysAtlasTree').checked = cfg.enableAtlasTree !== false;
  $('iSysFaustus').checked = cfg.faustusGambleEnabled !== false;
  $('iSysDropRate').value = cfg.dropRate ?? 0.2;
  const uChance = typeof cfg.uniqueDropChance === 'number' ? cfg.uniqueDropChance : 0.005;
  $('iSysUniqueChancePct').value = Number((uChance * 100).toFixed(2));

  const ms = cfg.mapScaling || {};
  $('iMapEnabled').checked = !!ms.enabled;
  $('iMapMode').value = ms.mode || 'mods';
  $('iFreeThreshold').value = ms.freeThreshold ?? 0;
  $('iExponent').value = ms.exponent ?? 0.7;
  $('iUniqueModWeight').value = ms.uniqueModWeight ?? 4;
  $('iW1x1').value = ms.weight1x1 ?? 1;
  $('iW2Cell').value = ms.weight2Cell ?? 1.6;
  $('iW3Cell').value = ms.weight3Cell ?? 2.1;
  $('iW2x2').value = ms.weight2x2 ?? 2.5;
  $('iUniqueSizeBonus').value = ms.uniqueSizeBonus ?? 1.5;
  $('iBaseLife').value = ms.baseLifePct ?? 0;
  $('iBaseDmg').value = ms.baseDamagePct ?? 0;
  $('iBaseSpd').value = ms.baseSpeedPct ?? 0;
  $('iBaseExtra').value = ms.baseExtraValue ?? 0;
  $('iPerLife').value = ms.perUnitLifePct ?? 0;
  $('iPerDmg').value = ms.perUnitDamagePct ?? 0;
  $('iPerSpd').value = ms.perUnitSpeedPct ?? 0;
  $('iPerExtra').value = ms.perUnitExtraValue ?? 0;
  $('iExtraStat').value = ms.extraStat || 'none';
  $('iGlobalScalePct').value = cfg.globalRollScalePct ?? 100;
  updateIdolModeVisibility();
}

function collectIdolMapScaling() {
  return {
    enabled: $('iMapEnabled').checked,
    mode: $('iMapMode').value || 'mods',
    freeThreshold: $('iFreeThreshold').valueAsNumber,
    exponent: $('iExponent').valueAsNumber,
    uniqueModWeight: $('iUniqueModWeight').valueAsNumber,
    weight1x1: $('iW1x1').valueAsNumber,
    weight2Cell: $('iW2Cell').valueAsNumber,
    weight3Cell: $('iW3Cell').valueAsNumber,
    weight2x2: $('iW2x2').valueAsNumber,
    uniqueSizeBonus: $('iUniqueSizeBonus').valueAsNumber,
    baseLifePct: $('iBaseLife').valueAsNumber,
    baseDamagePct: $('iBaseDmg').valueAsNumber,
    baseSpeedPct: $('iBaseSpd').valueAsNumber,
    baseExtraValue: $('iBaseExtra').valueAsNumber,
    perUnitLifePct: $('iPerLife').valueAsNumber,
    perUnitDamagePct: $('iPerDmg').valueAsNumber,
    perUnitSpeedPct: $('iPerSpd').valueAsNumber,
    perUnitExtraValue: $('iPerExtra').valueAsNumber,
    extraStat: $('iExtraStat').value || 'none'
  };
}

function updateIdolModeVisibility() {
  const mode = $('iMapMode').value;
  $('idolModeModsWeights').classList.toggle('hidden', mode !== 'mods');
  $('idolModeSizeWeights').classList.toggle('hidden', mode !== 'size');
}

function renderIdolPreview() {
  const t = T();
  const ms = collectIdolMapScaling();
  const scenarios = [
    { label: t.iScen1, cells: 1, count: 1, rareMods: 4, uniques: 0, s1: 1, s2: 0, s3: 0, s4: 0 },
    { label: t.iScen10, cells: 10, count: 3, rareMods: 12, uniques: 0, s1: 0, s2: 1, s3: 0, s4: 2 },
    { label: t.iScen16, cells: 16, count: 4, rareMods: 16, uniques: 0, s1: 0, s2: 0, s3: 0, s4: 4 },
    { label: t.iScen20, cells: 20, count: 8, rareMods: 24, uniques: 2, s1: 4, s2: 0, s3: 0, s4: 4 }
  ];

  const rows = scenarios.map(sc => {
    let raw = 0;
    if (ms.mode === 'mods') raw = sc.rareMods + sc.uniques * ms.uniqueModWeight;
    else if (ms.mode === 'size') raw = sc.s1 * ms.weight1x1 + sc.s2 * ms.weight2Cell + sc.s3 * ms.weight3Cell + sc.s4 * ms.weight2x2 + sc.uniques * ms.uniqueSizeBonus;
    else if (ms.mode === 'cells') raw = sc.cells;
    else raw = sc.count;

    const eff = Math.max(0, raw - ms.freeThreshold);
    let life = 0, dmg = 0, spd = 0, extra = 0;
    if ($('iSysEnabled').checked && ms.enabled && eff > 0) {
      const f = Math.pow(eff, ms.exponent);
      life = Math.max(0, Math.round(ms.baseLifePct + ms.perUnitLifePct * f));
      dmg = Math.max(0, Math.round(ms.baseDamagePct + ms.perUnitDamagePct * f));
      spd = Math.max(0, Math.round(ms.baseSpeedPct + ms.perUnitSpeedPct * f));
      extra = Math.max(0, Math.round(ms.baseExtraValue + ms.perUnitExtraValue * f));
    }

    let extraTxt = '—';
    if (ms.extraStat !== 'none' && extra > 0) {
      if (ms.extraStat === 'crit') extraTxt = `+${extra}% / +${Math.max(1, Math.round(extra * 0.25))}%`;
      else extraTxt = `+${extra}%`;
    }

    return `<tr>
      <td>${esc(sc.label)}</td>
      <td style="color:var(--muted)">${raw.toFixed(1)} (${eff.toFixed(1)})</td>
      <td class="${life>0?'delta-pos':''}">${life>0?`+${life}%`:'0%'}</td>
      <td class="${dmg>0?'delta-pos':''}">${dmg>0?`+${dmg}%`:'0%'}</td>
      <td class="${spd>0?'delta-pos':''}">${spd>0?`+${spd}%`:'0%'}</td>
      <td class="${extra>0?'delta-pos':''}">${extraTxt}</td>
    </tr>`;
  }).join('');

  $('idolPreviewBody').innerHTML = rows;
}

function renderIdolFilterPills() {
  const t = T();
  const sides = [['all', t.iSideAll], ['prefix', t.iSidePre], ['suffix', t.iSideSuf], ['implicit', t.iSideImp]];
  $('idolSideFilters').innerHTML = sides.map(([v, l]) => `<button class="pill ${idolSideFilter===v?'active':''}" data-iside="${v}">${l}</button>`).join('');
  $('idolSideFilters').querySelectorAll('button').forEach(b => b.onclick = () => { idolSideFilter = b.dataset.iside; renderIdolFilterPills(); renderIdolModList(); });

  const sizes = [['all', t.iSideAll], ['1x1', '1×1'], ['1x2/2x1', '1×2'], ['1x3/3x1', '1×3'], ['2x2', '2×2']];
  $('idolSizeFilters').innerHTML = sizes.map(([v, l]) => `<button class="pill ${idolSizeFilter===v?'active':''}" data-isize="${v}">${l}</button>`).join('');
  $('idolSizeFilters').querySelectorAll('button').forEach(b => b.onclick = () => { idolSizeFilter = b.dataset.isize; renderIdolFilterPills(); renderIdolModList(); });
}

function renderIdolModList() {
  if (!idolCatalogData) return;
  const t = T();
  const q = $('idolModSearch').value.trim().toLowerCase();
  const onlyMod = $('idolOnlyModified').checked;
  const all = idolCatalogData.mods || [];

  const filtered = all.filter(m => {
    if (idolSideFilter !== 'all' && m.side !== idolSideFilter) return false;
    if (idolSizeFilter !== 'all' && !(m.sizeTags || []).includes(idolSizeFilter)) return false;
    if (onlyMod && !m.modified && !idolModDrafts.has(m.modId)) return false;
    if (q && !m.effectiveDescription.toLowerCase().includes(q) && !m.defaultDescription.toLowerCase().includes(q) && !m.modId.toLowerCase().includes(q) && !(m.modName || '').toLowerCase().includes(q)) return false;
    return true;
  });

  const shown = filtered.slice(0, 120);
  $('idolModCountInfo').textContent = t.iModCount(shown.length, filtered.length, all.length);
  if (shown.length === 0) {
    $('idolModList').innerHTML = `<div class="idol-empty-list">${esc(t.iModListEmpty)}</div>`;
    return;
  }
  const sideMap = { prefix: t.iSidePreSing, suffix: t.iSideSufSing, implicit: t.iSideImpSing };
  $('idolModList').innerHTML = shown.map(m => {
    const tagsHtml = (m.sizeTags || []).map(sz => `<span class="cat-tag">${esc(sz)}</span>`).join('');
    const sideLabel = sideMap[m.side] || m.side;
    const statsHtml = (m.stats || []).map(s => `
      <div class="stat-range">
        <span>${esc(s.statId)}${s.isBinary ? ` (${t.iBinaryTag})` : ''}:</span>
        <input type="number" min="-2147483648" max="2147483647" step="1" data-im-min="${esc(m.modId)}" data-im-stat="${s.statIndex}" value="${s.customMin ?? s.effectiveMin}">
        <span>–</span>
        <input type="number" min="-2147483648" max="2147483647" step="1" data-im-max="${esc(m.modId)}" data-im-stat="${s.statIndex}" value="${s.customMax ?? s.effectiveMax}">
        <span style="color:var(--muted)">(${s.defaultMin}–${s.defaultMax})</span>
      </div>`).join('');

    return `<div class="idol-mod-row ${m.disabled?'disabled':''} ${m.modified?'modified':''}" data-imod="${esc(m.modId)}">
      <div class="mod-top">
        <div class="idol-mod-info">
          <div class="mod-desc">${esc(m.effectiveDescription)}</div>
          <div class="mod-id"><span>${esc(m.modId)} · ${esc(sideLabel)} · ${esc(t.uModLvl)} ${m.level}</span>${tagsHtml}</div>
        </div>
        <div class="idol-mod-actions">
          <button type="button" class="btn sm ${m.disabled?'':'danger'}" data-im-toggle="${esc(m.modId)}">${m.disabled ? t.uRestore : t.uDisable}</button>
          <button type="button" class="btn sm primary" data-im-save="${esc(m.modId)}">${t.apply}</button>
          ${m.modified ? `<button type="button" class="btn sm" data-im-reset="${esc(m.modId)}">↺</button>` : ''}
        </div>
      </div>
      <div class="mod-stats">${statsHtml}</div>
    </div>`;
  }).join('');

  const list = $('idolModList');
  for (const row of list.querySelectorAll('[data-imod]')) {
    const values = idolModDrafts.get(row.dataset.imod);
    if (!values) continue;
    row.classList.add('has-draft');
    row.querySelectorAll('input').forEach((input, i) => input.value = values[i] ?? input.defaultValue);
  }
  list.oninput = event => {
    const row = event.target.closest('[data-imod]');
    if (!row) return;
    const fields = [...row.querySelectorAll('input')];
    const changed = fields.some(input => input.value !== input.defaultValue);
    row.classList.toggle('has-draft', changed);
    if (changed) idolModDrafts.set(row.dataset.imod, fields.map(el => el.value));
    else idolModDrafts.delete(row.dataset.imod);
    studioNav.refresh('idols');
  };

  list.querySelectorAll('[data-im-save]').forEach(btn => {
    btn.onclick = () => saveIdolMod(btn.dataset.imSave, null);
  });
  $('idolModList').querySelectorAll('[data-im-toggle]').forEach(btn => {
    btn.onclick = () => {
      const m = (idolCatalogData.mods || []).find(x => x.modId === btn.dataset.imToggle);
      if (m) saveIdolMod(m.modId, !m.disabled);
    };
  });
  $('idolModList').querySelectorAll('[data-im-reset]').forEach(btn => {
    btn.onclick = () => resetIdolMod(btn.dataset.imReset);
  });
}

async function saveIdolMod(modId, forceDisabled) {
  const m = (idolCatalogData?.mods || []).find(x => x.modId === modId);
  if (!m) return;
  const row = $('idolModList').querySelector(`[data-imod="${CSS.escape(modId)}"]`);
  const ranges = [];
  if (row) {
    if (!validNumbers(row.querySelectorAll('input[type="number"]'))) return;
    (m.stats || []).forEach(s => {
      const minIn = row.querySelector(`[data-im-min="${CSS.escape(modId)}"][data-im-stat="${s.statIndex}"]`);
      const maxIn = row.querySelector(`[data-im-max="${CSS.escape(modId)}"][data-im-stat="${s.statIndex}"]`);
      if (!minIn || !maxIn) return;
      const mn = minIn.valueAsNumber;
      const mx = maxIn.valueAsNumber;
      if (mn !== s.effectiveMin || mx !== s.effectiveMax || s.customMin !== null || s.customMax !== null) {
        ranges.push({ stat: s.statIndex, min: Math.min(mn, mx), max: Math.max(mn, mx) });
      }
    });
  }
  const disabled = forceDisabled !== null ? forceDisabled : !!m.disabled;
  $('panelIdols').inert = true;
  const res = await apiRequest('/api/idols/mod/save', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ modId, override: { disabled, ranges } })
  });
  $('panelIdols').inert = false;
  if (res.ok) {
    const data = res.data;
    const idx = idolCatalogData.mods.findIndex(x => x.modId === modId);
    if (idx >= 0 && data.mod) idolCatalogData.mods[idx] = data.mod;
    idolModDrafts.delete(modId);
    renderIdolModList();
    studioNav.refresh('idols');
    toast(T().iToastSaved);
  }
}

async function resetIdolMod(modId) {
  $('panelIdols').inert = true;
  const res = await apiRequest('/api/idols/mod/reset', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ modId })
  });
  $('panelIdols').inert = false;
  if (res.ok) {
    const data = res.data;
    const idx = idolCatalogData.mods.findIndex(x => x.modId === modId);
    if (idx >= 0 && data.mod) idolCatalogData.mods[idx] = data.mod;
    idolModDrafts.delete(modId);
    renderIdolModList();
    studioNav.refresh('idols');
    toast(T().toastSaved);
  }
}

function renderIdolUniqueGrid() {
  if (!idolCatalogData) return;
  const t = T();
  const q = $('idolUniqueSearch').value.trim().toLowerCase();
  const allUniques = idolCatalogData.uniqueIdols || [];
  const list = allUniques.filter(u => !q || u.name.toLowerCase().includes(q) || (u.preview || '').toLowerCase().includes(q));
  if ($('idolUniqueCountInfo')) $('idolUniqueCountInfo').textContent = t.iUniqueCount(list.length, allUniques.length);
  if (list.length === 0) {
    $('idolUniqueGrid').innerHTML = `<div class="idol-empty-list">${esc(t.iUniqueListEmpty)}</div>`;
    return;
  }
  $('idolUniqueGrid').innerHTML = list.map(u => `
    <div class="u-idol-card ${u.modified?'modified':''}" data-uidol-key="${esc(u.key)}" tabindex="0" role="button">
      <div class="u-idol-head">
        <span class="u-name u-idol-title">${bsIco(u.iconArt, 'unique', 'bs-ico-unique')}<span>${esc(u.name)}</span></span>
        ${u.modified ? `<span class="mod-tag">${esc(t.modTag)}</span>` : `<span class="u-idol-edit">${esc(t.iEditUnique)}</span>`}
      </div>
      <div class="u-idol-preview">${esc(u.preview || u.baseName)}</div>
    </div>`).join('');

  $('idolUniqueGrid').querySelectorAll('.u-idol-card').forEach(card => {
    const openUnique = async () => {
      const key = card.dataset.uidolKey;
      switchTab('uniques');
      if (!uniquesLoaded) await loadView('uniques', loadUniques);
      await selectUnique(key);
    };
    card.onclick = openUnique;
    card.onkeydown = e => {
      if (e.key === 'Enter' || e.key === ' ') {
        e.preventDefault();
        openUnique();
      }
    };
  });
}

function collectIdolConfig() {
  const uniquePct = $('iSysUniqueChancePct').valueAsNumber;
  return {
    enabled: $('iSysEnabled').checked,
    enableAtlasTree: $('iSysAtlasTree').checked,
    faustusGambleEnabled: $('iSysFaustus').checked,
    dropRate: $('iSysDropRate').valueAsNumber,
    uniqueDropChance: Number((uniquePct / 100).toFixed(4)),
    globalRollScalePct: $('iGlobalScalePct').valueAsNumber,
    mapScaling: collectIdolMapScaling()
  };
}

async function saveIdolConfig() {
  if (!validNumbers($('panelIdols').querySelectorAll('input[type="number"][id]'))) return;

  const pendingMods = [];
  for (const [modId, values] of idolModDrafts.entries()) {
    const m = (idolCatalogData?.mods || []).find(x => x.modId === modId);
    if (!m) continue;
    const ranges = [];
    const stats = m.stats || [];
    for (let i = 0; i < stats.length; i++) {
      const s = stats[i];
      const mn = Number(String(values[i * 2] ?? '').trim().replace(/,/g, '.'));
      const mx = Number(String(values[i * 2 + 1] ?? '').trim().replace(/,/g, '.'));
      if (!Number.isFinite(mn) || !Number.isFinite(mx)) {
        toast((lang === 'ru' ? 'Проверьте диапазон свойства: ' : 'Check mod range: ') + modId, 'warn');
        return;
      }
      if (mn !== s.effectiveMin || mx !== s.effectiveMax || s.customMin !== null || s.customMax !== null) {
        ranges.push({ stat: s.statIndex, min: Math.min(mn, mx), max: Math.max(mn, mx) });
      }
    }
    pendingMods.push([modId, values, !!m.disabled, ranges]);
  }

  const payload = collectIdolConfig();
  $('panelIdols').inert = true;
  let res;
  try {
    res = await apiRequest('/api/idols/config', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    });
    if (!res.ok) return;
    if (res.data.catalog) idolCatalogData = res.data.catalog;

    for (const [modId, values, disabled, ranges] of pendingMods) {
      const mr = await apiRequest('/api/idols/mod/save', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ modId, override: { disabled, ranges } })
      });
      if (!mr.ok) return;
      const idx = (idolCatalogData?.mods || []).findIndex(x => x.modId === modId);
      if (idx >= 0 && mr.data.mod) idolCatalogData.mods[idx] = mr.data.mod;
      if (idolModDrafts.get(modId) === values) idolModDrafts.delete(modId);
    }
  } finally {
    $('panelIdols').inert = false;
  }
  fillIdolConfigInputs(idolCatalogData.config || {});
  studioNav.baseline('idols');
  renderIdolPreview();
  renderIdolModList();
  toast(T().iToastSaved);
}

async function discardIdols() {
  if (!idolCatalogData) return;
  idolModDrafts.clear();
  fillIdolConfigInputs(idolCatalogData.config || {});
  renderIdolPreview();
  renderIdolModList();
  studioNav.baseline('idols');
}

function switchIdolSub(sub, opts = {}) {
  const valid = document.querySelector(`[data-isub="${CSS.escape(String(sub || ''))}"]`) ? sub : 'scaling';
  if (opts.persist !== false && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', 'idols', valid);
  document.querySelectorAll('[data-isub]').forEach(b => b.classList.toggle('active', b.dataset.isub === valid));
  $('idolSubScaling').classList.toggle('hidden', valid !== 'scaling');
  $('idolSubMods').classList.toggle('hidden', valid !== 'mods');
  $('idolSubUniques').classList.toggle('hidden', valid !== 'uniques');
}

function wireIdolsEvents() {
  document.querySelectorAll('[data-isub]').forEach(btn => {
    btn.onclick = () => switchIdolSub(btn.dataset.isub);
  });

  ['iSysEnabled','iMapEnabled','iMapMode','iFreeThreshold','iExponent','iUniqueModWeight','iW1x1','iW2Cell','iW3Cell','iW2x2','iUniqueSizeBonus',
   'iBaseLife','iBaseDmg','iBaseSpd','iBaseExtra','iPerLife','iPerDmg','iPerSpd','iPerExtra','iExtraStat','iGlobalScalePct']
    .forEach(id => {
      const el = $(id);
      el.addEventListener('input', () => { updateIdolModeVisibility(); renderIdolPreview(); studioNav.refresh('idols'); });
      el.addEventListener('change', () => { updateIdolModeVisibility(); renderIdolPreview(); studioNav.refresh('idols'); });
    });

  document.querySelectorAll('[data-exp]').forEach(b => b.onclick = () => {
    $('iExponent').value = b.dataset.exp;
    renderIdolPreview();
    studioNav.refresh('idols');
  });
  document.querySelectorAll('[data-gscale]').forEach(b => b.onclick = () => {
    $('iGlobalScalePct').value = b.dataset.gscale;
    studioNav.refresh('idols');
  });

  $('btnSaveIdolConfig').onclick = saveIdolConfig;
  studioNav.register('idols', { save: saveIdolConfig, discard: discardIdols });
  $('btnResetAllIdols').onclick = async () => {
    if (!(await bsConfirm(lang === 'ru' ? 'Сбросить все настройки Идолов в оригинал?' : 'Reset all Idol settings to vanilla?'))) return;
    const res = await apiRequest('/api/idols/reset', { method: 'POST' });
    if (res.ok) {
      const data = res.data;
      idolModDrafts.clear();
      if (data.catalog) idolCatalogData = data.catalog;
      fillIdolConfigInputs(idolCatalogData.config || {});
      studioNav.baseline('idols');
      renderIdolPreview();
      renderIdolModList();
      toast(T().iToastReset);
    }
  };
  $('idolModSearch').oninput = renderIdolModList;
  $('idolOnlyModified').onchange = renderIdolModList;
  $('idolUniqueSearch').oninput = renderIdolUniqueGrid;
}
