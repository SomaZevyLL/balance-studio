// ===== GEMS & AWAKENED TABS =====
const gemEdits = studioNav.editor('gems', 'gemEditor');
let allGems = [];
let selectedId = null;
let currentGemDetail = null;
let currentStatOverrides = {};
let filterColour = 'all';
let filterCat = 'all';
const gemRequest = latestRequest();
const gemPreview = latestRequest();
const gemStatAcReq = latestRequest();
let gemStatAcItems = [];
let gemStatAcIdx = -1;

function lockGemEditor(locked) {
  $('gemEditor').inert = locked;
  $('btnApply').disabled = $('btnResetGem').disabled = locked;
}
let awkData = null;

function syncGemsStickyTop() {
  const hdr = document.querySelector('header');
  if (!hdr) return;
  const h = Math.ceil(hdr.getBoundingClientRect().height);
  if (h <= 0) return;
  const subH = Math.ceil(document.querySelector('#groupGems > .view-switch')?.getBoundingClientRect().height || 0);
  const top = h + subH;
  const panel = $('panelGems');
  if (panel) panel.style.setProperty('--gems-hdr-top', `${top}px`);
  const awkPanel = $('panelAwakened');
  if (awkPanel) awkPanel.style.setProperty('--awk-hdr-top', `${top}px`);
}

function applyLangGems() {
  const t = T();
  syncGemsStickyTop();
  $('lblGemsPageTitle').textContent = t.gemsPageTitle;
  $('lblGemsPageSub').textContent = t.gemsPageSub;
  $('lblAwkPageSub').textContent = t.awkPageSub;
  $('gemSearch').placeholder = t.searchPh;
  $('lblOnlyModified').textContent = t.onlyMod;
  renderEditorEmpty($('gemEmpty'), 'gem', t.chooseGem, t.empty);
  $('lblGemCoreSec').textContent = t.gemCoreSec;
  $('lblGemQualitySec').textContent = t.gemQualitySec;
  $('lblGemQualityHint').textContent = t.gemQualityHint;
  $('lblQualEffectPct').textContent = t.gemQualEffectPct;
  $('hlpQualEffectPct').textContent = t.hlpGemQualEffectPct;
  $('lblCostMult').textContent = t.gemCostMult;
  $('hlpCostMult').textContent = t.hlpGemCostMult;
  $('lblManaCostPct').textContent = t.gemManaCostPct;
  $('hlpManaCostPct').textContent = t.hlpGemManaCostPct;
  $('lblCooldown').textContent = t.gemCooldown;
  $('hlpCooldown').textContent = t.hlpGemCooldown;
  $('fCooldownSpeedPct').placeholder = t.gemCooldownSpdPh;
  $('lblCastCrit').textContent = t.gemCastCrit;
  $('hlpCastCrit').textContent = t.hlpGemCastCrit;
  $('fBaseCritPct').placeholder = t.gemCritPh;
  $('lblGemSupportMods').textContent = t.gemSupportModsTitle;
  $('lblDmgPct').textContent = t.dmgPct; $('hlpDmgPct').textContent = t.hlpDmgPct;
  $('lblDmgPerLvl').textContent = t.dmgPerLvl; $('hlpDmgPerLvl').textContent = t.hlpDmgPerLvl;
  $('lblSpeedPct').textContent = t.speedPct; $('hlpSpeedPct').textContent = t.hlpSpeedPct;
  $('lblAoe').textContent = t.aoe; $('hlpAoe').textContent = t.hlpAoe;
  $('lblEffectPct').textContent = t.effectPct; $('hlpEffectPct').textContent = t.hlpEffectPct;
  $('lblBonusLvlQual').textContent = t.bonusLvlQual; $('hlpBonusLvlQual').textContent = t.hlpBonusLvlQual;
  $('fBonusLvl').placeholder = t.bonusLvlPh;
  $('fBonusQual').placeholder = t.bonusQualPh;
  $('btnApply').textContent = t.apply;
  $('btnResetGem').textContent = t.resetGem;
  $('lblPreviewTitle').textContent = t.previewTitle;
  $('lblExactStats').textContent = t.exactStats;
  $('customStatKey').placeholder = t.customStatKeyPh;
  $('btnAddStat').textContent = t.addStat;
  $('thStatKey').textContent = t.thStatKey;
  $('thStatBase').textContent = t.thStatBase;
  $('thStatOverride').textContent = t.thStatOverride;
  $('lblAwkSources').textContent = t.awkSources;
  $('btnSaveAwk').textContent = t.saveAwk;
  $('awkMasterLabel').textContent = t.awkMaster;
  syncAwakenedMaster();
  $('lblAtlas10').textContent = t.atlas10; $('hlpAtlas10').textContent = t.hlpAtlas10;
  $('lblEndgameInv').textContent = t.endgameInv; $('hlpEndgameInv').textContent = t.hlpEndgameInv;
  $('lblNormalMaven').textContent = t.normalMaven; $('hlpNormalMaven').textContent = t.hlpNormalMaven;
  $('lblUberMaven').textContent = t.uberMaven; $('hlpUberMaven').textContent = t.hlpUberMaven;
  $('lblExcBlock').textContent = t.excBlock; $('lblExcAllowNormal').textContent = t.excAllowNormal;
  $('aExcUber').title = t.excUberTitle; $('aExcUber').setAttribute('aria-label', t.excUberTitle);
  $('aExcNormal').title = t.excNormalTitle; $('aExcNormal').setAttribute('aria-label', t.excNormalTitle);
  $('lblRegBoss').textContent = t.regBoss; $('hlpRegBoss').textContent = t.hlpRegBoss;
  $('lblAwkList').textContent = t.awkList;
  $('thAwkOn').textContent = t.thAwkOn; $('thAwkName').textContent = t.thAwkName;
  $('thAwkPool').textContent = t.thAwkPool; $('thAwkWeight').textContent = t.thAwkWeight;
  renderFilterPills();
  renderTagSelect();
  renderGemList();
  if (currentGemDetail) {
    renderGemHeading(currentGemDetail);
    renderGemCoreInfo(currentGemDetail);
    renderGemQuality(currentGemDetail);
    renderSupportQuickMods(currentGemDetail);
    renderExactStats(currentGemDetail.baseStats || {}, currentGemDetail.statItems || []);
    renderPreview(currentGemDetail.preview || []);
  }
  if (awkData) $('awkBody').querySelectorAll('tr').forEach((row, i) => {
    const g = awkData.gems[i];
    row.querySelector('.awk-pool-cell').textContent = g.isExceptional ? t.poolExc : t.poolOrd;
    const hint = row.querySelector('.hint-icon');
    if (hint) {
      hint.title = (lang === 'ru' ? g.hintRu : g.hintEn) || '';
      hint.hidden = !hint.title;
    }
  });
}

function renderFilterPills() {
  const t = T();
  const cols = [['all', t.colAll, ''], ['str', t.colStr, 'c-str'], ['dex', t.colDex, 'c-dex'], ['int', t.colInt, 'c-int'], ['white', t.colWhite, 'c-white']];
  $('colourFilters').innerHTML = cols.map(([v, l, c]) => `<button class="pill ${c} ${filterColour===v?'active':''}" data-col="${v}">${l}</button>`).join('');
  $('colourFilters').querySelectorAll('button').forEach(b => b.onclick = () => { filterColour = b.dataset.col; renderFilterPills(); renderGemList(); });

  const cats = [['all', t.catAll], ['normal', t.catNormal], ['transfigured', t.catTrans], ['support', t.catSupport], ['exceptional', t.catExc], ['awakened', t.catAwk]];
  $('catFilters').innerHTML = cats.map(([v, l]) => `<button class="pill ${filterCat===v?'active':''}" data-cat="${v}">${l}</button>`).join('');
  $('catFilters').querySelectorAll('button').forEach(b => b.onclick = () => { filterCat = b.dataset.cat; renderFilterPills(); renderGemList(); });
}

function gemTagLabel(value) { return T().gemTag[value] || value; }
function hasGemName(gem) { return Boolean(gem.name?.trim() && !/^[.\s…]+$/.test(gem.name)); }
function gemDisplayName(gem) { return hasGemName(gem) ? gem.name : gem.effectId; }

function humanizeGemStatFallback(key) {
  return String(key || '')
    .replace(/_?\+%_final$/, ' (more)')
    .replace(/_?\+%$/, ' (%)')
    .replace(/_?-%$/, ' (reduced %)')
    .replace(/_?%$/, ' (%)')
    .replace(/_/g, ' ')
    .replace(/\s{2,}/g, ' ')
    .trim();
}

function renderTagSelect() {
  const sel = $('tagFilter');
  const prev = sel.value;
  const tags = new Set();
  allGems.forEach(g => (g.tags || []).forEach(x => tags.add(x)));
  sel.innerHTML = `<option value="">${T().allTags}</option>` + [...tags]
    .sort((a, b) => gemTagLabel(a).localeCompare(gemTagLabel(b), lang))
    .map(x => `<option value="${esc(x)}">${esc(gemTagLabel(x))}</option>`).join('');
  sel.value = prev;
}

function renderGemList() {
  const t = T();
  const q = $('gemSearch').value.trim().toLowerCase();
  const tag = $('tagFilter').value;
  const onlyMod = $('onlyModified').checked;
  const nameCounts = {};
  allGems.forEach(x => { nameCounts[x.name] = (nameCounts[x.name] || 0) + 1; });

  const list = allGems.filter(g => {
    if (filterColour !== 'all' && g.colour !== filterColour) return false;
    if (filterCat !== 'all' && g.category !== filterCat) return false;
    if (tag && !(g.tags || []).includes(tag)) return false;
    if (onlyMod && !g.modified && !gemEdits.has(g.effectId, selectedId === g.effectId)) return false;
    if (q && !gemDisplayName(g).toLowerCase().includes(q) && !g.effectId.toLowerCase().includes(q)) return false;
    return true;
  });

  const meta = $('gemListMeta');
  if (meta) {
    meta.textContent = allGems.length > 0 ? t.gemListCount(Math.min(list.length, 250), list.length) : '';
  }

  const el = $('gemList');
  const prevScroll = el.scrollTop;
  if (list.length === 0) {
    el.innerHTML = `<div class="gems-empty-list">${esc(t.gemListEmpty)}</div>`;
    return;
  }

  el.innerHTML = list.slice(0, 250).map(g => {
    const showSubId = hasGemName(g) && g.name !== g.effectId && nameCounts[g.name] > 1;
    const catLabel = (t.gemCatBadge && t.gemCatBadge[g.category]) || g.category;
    return `
    <div class="gem-item ${g.effectId===selectedId?'selected':''} ${gemEdits.has(g.effectId) ? 'has-draft' : ''}" data-id="${esc(g.effectId)}" title="${esc(hasGemName(g) ? g.name + ' (' + g.effectId + ')' : g.effectId)}">
      <div class="gem-name">
        ${bsIco(g.iconArt, 'gem', 'bs-ico-gem sm')}
        <span class="dot ${esc(g.colour)}"></span>
        <span class="gem-name-text">
          <span class="gem-title">${esc(gemDisplayName(g))}</span>
          ${showSubId ? `<span class="gem-subid">${esc(g.effectId)}</span>` : ''}
        </span>
      </div>
      <div class="gem-badges">
        ${g.modified ? `<span class="mod-tag" title="${esc(t.modified)}">${esc(t.modTag)}</span>` : ''}
        <span class="cat-tag">${esc(catLabel)}</span>
      </div>
    </div>`;
  }).join('');
  el.scrollTop = prevScroll;
  el.querySelectorAll('.gem-item').forEach(row => row.onclick = () => selectGem(row.dataset.id));
  studioNav.refresh('gems');
}

async function selectGem(effectId, force = false) {
  if (currentGemDetail && !force) {
    if (selectedId === effectId || $('btnApply').disabled) return;
    gemEdits.park(selectedId, { detail: currentGemDetail, stats: currentStatOverrides });
  }
  closeGemStatSuggest();
  const current = gemRequest.begin();
  gemPreview.cancel();
  selectedId = effectId;
  $('customStatKey').value = '';
  $('customStatVal').value = $('customStatVal').defaultValue;
  currentGemDetail = null;
  lockGemEditor(true);
  $('gemEditor').classList.add('hidden');
  $('gemEmpty').classList.remove('hidden');
  $('gemList').querySelectorAll('.gem-item').forEach(row => {
    row.classList.toggle('selected', row.dataset.id === effectId);
    row.classList.toggle('has-draft', gemEdits.has(row.dataset.id));
  });
  if (!force && gemEdits.take(effectId, data => {
    currentGemDetail = data.detail;
    currentStatOverrides = data.stats;
    renderGemEditor(currentGemDetail);
  })) {
    lockGemEditor(false);
    updateGemFieldHighlights();
    schedulePreview();
    return;
  }
  const res = await apiRequest(`/api/gem?id=${encodeURIComponent(effectId)}`, undefined, current);
  if (!current() || !res.ok || res.data.gem?.effectId !== effectId) return;
  currentGemDetail = res.data;
  currentStatOverrides = { ...(currentGemDetail.override.statOverrides || {}) };
  renderGemEditor(currentGemDetail);
  lockGemEditor(false);
  studioNav.baseline('gems');
}

function updateGemFieldHighlights() {
  const editor = $('gemEditor');
  if (!editor) return;
  editor.querySelectorAll('.grid-2 .field').forEach(field => {
    const hasChange = [...field.querySelectorAll('input[type="number"]')].some(inp => {
      if (inp.id === 'fCostMult' || inp.id === 'fCooldownMs' || inp.id === 'fCastTimeMs')
        return inp.value.trim() !== '';
      return inp.value !== '' && inp.valueAsNumber !== 0;
    });
    field.classList.toggle('is-modified', hasChange);
  });
}

function renderGemHeading(d) {
  const t = T();
  $('gemEmpty').classList.add('hidden');
  $('gemEditor').classList.remove('hidden');
  const iconEl = $('edGemIcon');
  if (iconEl) iconEl.innerHTML = bsIco(d.gem.iconArt, 'gem', 'bs-ico-gem md');
  $('edName').textContent = gemDisplayName(d.gem);
  $('edMeta').textContent = `${d.gem.effectId} · ${t.maxLvl} ${d.gem.maxLevel} · ${(d.gem.tags || []).map(gemTagLabel).join(', ')}`;
  const isMod = allGems.find(x => x.effectId === d.gem.effectId)?.modified;
  $('edStatus').textContent = isMod ? t.modified : t.vanilla;
  $('edStatus').className = 'badge ' + (isMod ? 'ok' : '');
  const insp = $('lblGemInspectBadge');
  if (insp) insp.textContent = t.gemInspectLvl(d.inspectLevel || d.gem.maxLevel || 20);
}

function renderGemCoreInfo(d) {
  const t = T();
  const p = d.parameters || {};
  const isRu = lang === 'ru';

  const notesEl = $('gemCoreNotes');
  const notes = d.notes || [];
  if (notesEl) {
    if (notes.length > 0) {
      notesEl.classList.remove('hidden');
      notesEl.innerHTML = notes.map(n => `<div class="gem-note-item">${esc(isRu ? n.ru : n.en)}</div>`).join('');
    } else {
      notesEl.classList.add('hidden');
      notesEl.innerHTML = '';
    }
  }

  const chips = [];
  if (d.gem.isSupport && p.costMultiplier != null)
    chips.push([t.gemSpecCostMult, `${p.costMultiplier}%`]);
  if (p.manaFlat > 0 || p.manaPercent > 0)
    chips.push([t.gemSpecMana, p.manaPercent > 0 ? `${p.manaPercent}%` : `${p.manaFlat}`]);
  if (p.lifeFlat > 0 || p.lifePercent > 0)
    chips.push([t.gemSpecLife, p.lifePercent > 0 ? `${p.lifePercent}%` : `${p.lifeFlat}`]);
  if (p.esCost > 0) chips.push([t.gemSpecEs, `${p.esCost}`]);
  if (p.rageCost > 0) chips.push([t.gemSpecRage, `${p.rageCost}`]);
  if (p.reservationManaPct > 0 || p.reservationManaFlat > 0)
    chips.push([t.gemSpecReserve, p.reservationManaPct > 0 ? `${p.reservationManaPct}%` : `${p.reservationManaFlat}`]);
  else if (p.reservationLifePct > 0 || p.reservationLifeFlat > 0)
    chips.push([t.gemSpecReserve, p.reservationLifePct > 0 ? `${p.reservationLifePct}% HP` : `${p.reservationLifeFlat} HP`]);
  if (p.cooldownMs > 0)
    chips.push([t.gemSpecCooldown, `${p.cooldownMs} ${isRu ? 'мс' : 'ms'}${p.cooldownUses > 1 ? ` (${p.cooldownUses}×)` : ''}`]);
  if (p.castTimeMs > 0 && !d.gem.isSupport)
    chips.push([t.gemSpecCast, `${(p.castTimeMs / 1000).toFixed(2)} ${isRu ? 'с' : 's'} (${p.castTimeMs} ${isRu ? 'мс' : 'ms'})`]);
  if (p.spellCritPct != null) chips.push([t.gemSpecCrit, `${p.spellCritPct}%`]);
  else if (p.attackCritPct != null) chips.push([t.gemSpecCrit, `${p.attackCritPct}%`]);
  if (p.damageEffectivenessPct != null) chips.push([t.gemSpecDmgEff, `${p.damageEffectivenessPct}%`]);
  if (p.baseMultiplierPct != null) chips.push([t.gemSpecBaseMult, `${p.baseMultiplierPct}%`]);
  if (p.attackSpeedMultiplierPct != null) chips.push([t.gemSpecAtkSpd, `${p.attackSpeedMultiplierPct}%`]);

  const strip = $('gemBaseSpecs');
  if (strip) {
    strip.innerHTML = chips.map(([lbl, val]) =>
      `<div class="gem-spec-chip"><span class="gem-spec-lbl">${esc(lbl)}</span><strong class="gem-spec-val">${esc(val)}</strong></div>`
    ).join('');
    strip.classList.toggle('hidden', chips.length === 0);
  }

  // Contextualize optional numeric inputs
  const costField = $('fldCostMult');
  if (costField) costField.classList.toggle('hidden', !d.gem.isSupport);
  $('fCostMult').placeholder = p.costMultiplier != null ? `${p.costMultiplier}%` : '100%';

  const cdMsInp = $('fCooldownMs');
  const hasNativeCd = (p.cooldownMs || 0) > 0;
  cdMsInp.disabled = !hasNativeCd || p.cooldownHookAvailable === false;
  cdMsInp.placeholder = hasNativeCd ? `${p.cooldownMs} ${isRu ? 'мс' : 'ms'}` : t.gemCooldownMsPh;

  const castInp = $('fCastTimeMs');
  const hasCast = !d.gem.isSupport && (p.castTimeMs || 0) > 0;
  castInp.disabled = !hasCast;
  castInp.placeholder = hasCast ? `${p.castTimeMs} ${isRu ? 'мс' : 'ms'}` : t.gemCastMsPh;
}

function renderGemQuality(d) {
  const t = T();
  const host = $('gemQualityList');
  if (!host) return;
  const qList = d.qualityStats || [];
  if (qList.length === 0) {
    host.innerHTML = `<div class="gem-qual-empty">${esc(t.gemQualityNone)}</div>`;
    return;
  }
  const scalePct = Number($('fQualEffectPct')?.valueAsNumber || 0);
  const factor = Math.max(0, (100 + (Number.isFinite(scalePct) ? scalePct : 0)) / 100);
  const isRu = lang === 'ru';
  host.innerHTML = qList.map(q => {
    const label = isRu ? q.labelRu : q.labelEn;
    const per1 = q.at1 >= 0 ? `+${q.at1}` : String(q.at1);
    const val20 = isRu ? q.value20Ru : q.value20En;
    const scaled20 = Math.trunc((q.permille * 20 * factor) / 1000);
    const showScaled = Math.abs(scalePct) > 1e-6 && scaled20 !== q.at20;
    const scaledTxt = scaled20 >= 0 ? `+${scaled20}` : String(scaled20);
    return `<div class="gem-qual-row" title="${esc(q.key)}">
      <div class="gem-qual-main">
        <span class="gem-qual-lbl">${esc(label)}</span>
        <span class="gem-stat-raw">${esc(q.key)}</span>
      </div>
      <div class="gem-qual-vals">
        <span class="gem-qual-pill">${esc(t.gemQualityPer1)}: <strong>${esc(per1)}</strong></span>
        <span class="gem-qual-pill">${esc(t.gemQualityAt20)}: <strong>${esc(val20)}</strong></span>
        ${showScaled ? `<span class="gem-qual-pill is-scaled">${esc(t.gemQualityScaled)}: <strong>${esc(scaledTxt)}</strong></span>` : ''}
      </div>
    </div>`;
  }).join('');
}

function renderSupportQuickMods(d) {
  const box = $('gemSupportModsBox');
  const host = $('gemSupportModsList');
  if (!box || !host) return;
  const items = (d.statItems || []).filter(x => x.isSupportHighlight);
  if (items.length === 0) {
    box.classList.add('hidden');
    host.innerHTML = '';
    return;
  }
  box.classList.remove('hidden');
  const isRu = lang === 'ru';
  host.innerHTML = items.map(item => {
    const k = item.key;
    const label = isRu ? item.labelRu : item.labelEn;
    const bv = item.baseValue ?? '—';
    const hasOv = k in currentStatOverrides;
    const ovVal = hasOv ? currentStatOverrides[k] : '';
    return `<div class="gem-sup-mod-row ${hasOv ? 'is-modified' : ''}">
      <div class="gem-sup-mod-info">
        <span class="gem-sup-mod-lbl">${esc(label)}</span>
        <span class="gem-stat-raw">${esc(k)}</span>
      </div>
      <div class="gem-sup-mod-ctrl">
        <span class="gem-sup-base">${esc(isRu ? item.baseFormattedRu : item.baseFormattedEn)}</span>
        <input type="number" min="-2147483648" max="2147483647" step="1" class="input-sm" data-quick-stat="${esc(k)}" value="${ovVal}" placeholder="${bv}">
      </div>
    </div>`;
  }).join('');

  host.querySelectorAll('input[data-quick-stat]').forEach(inp => {
    inp.oninput = () => {
      const k = inp.dataset.quickStat;
      if (inp.value === '' && !inp.validity.badInput) {
        delete currentStatOverrides[k];
      } else {
        currentStatOverrides[k] = inp.valueAsNumber;
      }
      inp.closest('.gem-sup-mod-row')?.classList.toggle('is-modified', k in currentStatOverrides);
      renderExactStats(currentGemDetail?.baseStats || {}, currentGemDetail?.statItems || []);
      schedulePreview();
    };
  });
}

function renderGemEditor(d) {
  renderGemHeading(d);
  const ov = d.override || {};
  $('fCostMult').value = ov.costMultiplierPct != null ? ov.costMultiplierPct : '';
  $('fManaCostPct').value = ov.manaCostPct ?? 0;
  $('fCooldownMs').value = ov.cooldownMs != null ? ov.cooldownMs : '';
  $('fCooldownSpeedPct').value = ov.cooldownSpeedPct ?? 0;
  $('fCastTimeMs').value = ov.castTimeMs != null ? ov.castTimeMs : '';
  $('fBaseCritPct').value = ov.baseCritBonusPct ?? 0;
  $('fQualEffectPct').value = ov.qualityEffectPct ?? 0;
  $('fDmgPct').value = ov.damagePct ?? 0;
  $('fDmgPerLvl').value = ov.damagePerLevelPct ?? 0;
  $('fSpeedPct').value = ov.speedPct ?? 0;
  $('fFlatRadius').value = ov.flatRadius ?? 0;
  $('fAoePct').value = ov.aoePct ?? 0;
  $('fEffectPct').value = ov.effectStrengthPct ?? 0;
  $('fBonusLvl').value = ov.bonusLevel ?? 0;
  $('fBonusQual').value = ov.bonusQuality ?? 0;

  renderGemCoreInfo(d);
  renderGemQuality(d);
  renderSupportQuickMods(d);
  updateGemFieldHighlights();
  renderExactStats(d.baseStats || {}, d.statItems || []);
  renderPreview(d.preview || []);
}

function renderExactStats(baseStats, statItems = []) {
  const t = T();
  const isRu = lang === 'ru';
  const metaByKey = new Map((statItems || []).map(x => [x.key, x]));
  const keys = [...new Set([...Object.keys(baseStats), ...Object.keys(currentStatOverrides)])].sort();
  $('exactStatsBody').innerHTML = keys.map(k => {
    const meta = metaByKey.get(k);
    const label = meta ? (isRu ? meta.labelRu : meta.labelEn) : humanizeGemStatFallback(k);
    const bv = k in baseStats ? baseStats[k] : '—';
    const basePretty = meta ? (isRu ? meta.baseFormattedRu : meta.baseFormattedEn) : bv;
    const caveat = meta ? (isRu ? meta.caveatRu : meta.caveatEn) : '';
    const hasOv = k in currentStatOverrides;
    const ovVal = hasOv ? currentStatOverrides[k] : '';
    return `<tr class="${hasOv ? 'gems-stat-mod' : ''}">
      <td>
        <div class="gem-stat-cell">
          <span class="gem-stat-human">${esc(label)}${caveat ? ` <span class="hint-icon" title="${esc(caveat)}">i</span>` : ''}</span>
          <span class="gem-stat-raw">${esc(k)}</span>
        </div>
      </td>
      <td class="gem-stat-base-col" title="${esc(String(bv))}">${esc(String(basePretty))}</td>
      <td><input type="number" min="-2147483648" max="2147483647" step="1" class="input-sm" style="width:104px" data-stat="${esc(k)}" value="${ovVal}" placeholder="${bv}"></td>
      <td class="gems-stat-act">${hasOv ? `<button type="button" class="btn sm danger" data-clr="${esc(k)}" title="${esc(t.clearStatTitle)}">×</button>` : ''}</td>
    </tr>`;
  }).join('');

  const bindClear = (btn) => {
    btn.onclick = () => {
      delete currentStatOverrides[btn.dataset.clr];
      renderExactStats(baseStats, currentGemDetail?.statItems || []);
      renderSupportQuickMods(currentGemDetail || {});
      schedulePreview();
    };
  };

  $('exactStatsBody').querySelectorAll('input[data-stat]').forEach(inp => {
    inp.oninput = () => {
      const k = inp.dataset.stat;
      const tr = inp.closest('tr');
      const actCell = tr ? tr.querySelector('.gems-stat-act') : null;
      if (inp.value === '' && !inp.validity.badInput) {
        delete currentStatOverrides[k];
        if (tr) tr.classList.remove('gems-stat-mod');
        if (actCell) actCell.innerHTML = '';
      } else {
        currentStatOverrides[k] = inp.valueAsNumber;
        if (tr) tr.classList.add('gems-stat-mod');
        if (actCell && !actCell.querySelector('button[data-clr]')) {
          const btn = document.createElement('button');
          btn.type = 'button';
          btn.className = 'btn sm danger';
          btn.dataset.clr = k;
          btn.title = T().clearStatTitle;
          btn.textContent = '×';
          bindClear(btn);
          actCell.appendChild(btn);
        }
      }
      const quickInp = $('gemSupportModsList')?.querySelector(`input[data-quick-stat="${CSS.escape(k)}"]`);
      if (quickInp) {
        quickInp.value = k in currentStatOverrides ? currentStatOverrides[k] : '';
        quickInp.closest('.gem-sup-mod-row')?.classList.toggle('is-modified', k in currentStatOverrides);
      }
      schedulePreview();
    };
  });
  $('exactStatsBody').querySelectorAll('button[data-clr]').forEach(bindClear);
}

function parseOptionalInt(id) {
  const el = $(id);
  if (!el || el.disabled || el.value.trim() === '') return null;
  return Number.isFinite(el.valueAsNumber) ? Math.round(el.valueAsNumber) : null;
}

function collectOverride(report = true) {
  const fields = $('gemEditor').querySelectorAll('input[type="number"]:not(#customStatVal)');
  const optionalIds = new Set(['fCostMult', 'fCooldownMs', 'fCastTimeMs']);
  if (!validNumbers(fields, report, el => el.hasAttribute('data-stat') || el.hasAttribute('data-quick-stat') || optionalIds.has(el.id))) return null;
  return {
    costMultiplierPct: parseOptionalInt('fCostMult'),
    manaCostPct: $('fManaCostPct').valueAsNumber,
    cooldownMs: parseOptionalInt('fCooldownMs'),
    cooldownSpeedPct: $('fCooldownSpeedPct').valueAsNumber,
    castTimeMs: parseOptionalInt('fCastTimeMs'),
    baseCritBonusPct: $('fBaseCritPct').valueAsNumber,
    qualityEffectPct: $('fQualEffectPct').valueAsNumber,
    damagePct: $('fDmgPct').valueAsNumber,
    damagePerLevelPct: $('fDmgPerLvl').valueAsNumber,
    speedPct: $('fSpeedPct').valueAsNumber,
    flatRadius: $('fFlatRadius').valueAsNumber,
    aoePct: $('fAoePct').valueAsNumber,
    effectStrengthPct: $('fEffectPct').valueAsNumber,
    bonusLevel: $('fBonusLvl').valueAsNumber,
    bonusQuality: $('fBonusQual').valueAsNumber,
    statOverrides: { ...currentStatOverrides }
  };
}

function schedulePreview() {
  const effectId = currentGemDetail?.gem.effectId;
  if (!effectId || effectId !== selectedId || $('btnApply').disabled) return;
  gemPreview.schedule(async () => {
    const override = collectOverride(false);
    if (!override) return;
    const current = gemPreview.begin();
    const res = await apiRequest('/api/gem/preview', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ effectId, override })
    }, current);
    if (current() && res.ok && currentGemDetail?.gem.effectId === effectId) {
      currentGemDetail.preview = res.data.preview || [];
      if (Array.isArray(res.data.statItems)) currentGemDetail.statItems = res.data.statItems;
      renderPreview(currentGemDetail.preview);
    }
  }, 150);
}

function renderPreview(preview) {
  const t = T();
  const isRu = lang === 'ru';
  $('previewGrid').innerHTML = preview.map(p => {
    const rows = (p.changed || []).map(c => {
      const label = (isRu ? c.labelRu : c.labelEn) || humanizeGemStatFallback(c.stat);
      const beforeTxt = (isRu ? c.beforeTextRu : c.beforeTextEn) ?? (c.before ?? '—');
      const afterTxt = (isRu ? c.afterTextRu : c.afterTextEn) ?? (c.after ?? '—');
      const toneCls = c.kind === 'buff' ? 'is-buff' : c.kind === 'nerf' ? 'is-nerf' : '';
      return `<div class="gems-preview-row" title="${esc(c.stat)}">
        <span class="gem-prev-lbl">
          <span class="gem-prev-name">${esc(label)}</span>
          <span class="gem-stat-raw">${esc(c.stat)}</span>
        </span>
        <span class="gem-prev-vals ${toneCls}"><span class="delta-before">${esc(String(beforeTxt))}</span> → <span class="delta-after">${esc(String(afterTxt))}</span></span>
      </div>`;
    }).join('');
    return `<div class="preview-box"><h4>${t.lvl} ${p.level}</h4>${rows || `<div class="gem-prev-none">${t.noChanges}</div>`}</div>`;
  }).join('');
}

// ===== Gem Stat Autocomplete =====
function closeGemStatSuggest() {
  const box = $('gemStatSuggest');
  const inp = $('customStatKey');
  if (box) box.classList.add('hidden');
  if (inp) inp.setAttribute('aria-expanded', 'false');
  gemStatAcIdx = -1;
}

function renderGemStatSuggest(items) {
  const box = $('gemStatSuggest');
  const inp = $('customStatKey');
  if (!box || !inp) return;
  gemStatAcItems = items || [];
  gemStatAcIdx = gemStatAcItems.length > 0 ? 0 : -1;
  const t = T();
  const isRu = lang === 'ru';
  if (gemStatAcItems.length === 0) {
    box.innerHTML = `<div class="gem-ac-empty">${esc(t.gemStatAcEmpty)}</div>`;
  } else {
    box.innerHTML = gemStatAcItems.map((item, i) => {
      const label = isRu ? item.labelRu : item.labelEn;
      return `<button type="button" class="gem-ac-item ${i === gemStatAcIdx ? 'is-active' : ''}" role="option" aria-selected="${i === gemStatAcIdx}" data-ac-idx="${i}">
        <span class="gem-ac-top">
          <span class="gem-ac-lbl">${esc(label)}</span>
          <span class="gem-ac-badges">
            ${item.unitHint ? `<span class="gem-ac-unit">${esc(item.unitHint)}</span>` : ''}
            ${item.isGemStat ? `<span class="gem-ac-gem">${esc(t.gemStatAcGemTag)}</span>` : ''}
          </span>
        </span>
        <span class="gem-ac-key">${esc(item.key)}</span>
      </button>`;
    }).join('');
    box.querySelectorAll('.gem-ac-item').forEach(btn => {
      btn.onmousedown = e => {
        e.preventDefault();
        pickGemStatSuggest(Number(btn.dataset.acIdx));
      };
    });
  }
  box.classList.remove('hidden');
  inp.setAttribute('aria-expanded', 'true');
}

function pickGemStatSuggest(index) {
  const item = gemStatAcItems[index];
  if (!item) return;
  $('customStatKey').value = item.key;
  closeGemStatSuggest();
  $('customStatVal').focus();
  $('customStatVal').select();
}

function moveGemStatSuggest(delta) {
  if (!gemStatAcItems.length) return;
  gemStatAcIdx = (gemStatAcIdx + delta + gemStatAcItems.length) % gemStatAcItems.length;
  const box = $('gemStatSuggest');
  if (!box) return;
  box.querySelectorAll('.gem-ac-item').forEach((el, i) => {
    const active = i === gemStatAcIdx;
    el.classList.toggle('is-active', active);
    el.setAttribute('aria-selected', String(active));
    if (active) el.scrollIntoView({ block: 'nearest' });
  });
}

function queryGemStatSuggest(immediate = false) {
  const q = $('customStatKey').value.trim();
  const run = async () => {
    const current = gemStatAcReq.begin();
    const res = await apiRequest(`/api/gems/stats/search?q=${encodeURIComponent(q)}&lang=${encodeURIComponent(lang)}&limit=25`, undefined, current);
    if (!current() || !res.ok) return;
    renderGemStatSuggest(res.data.stats || []);
  };
  if (immediate) run();
  else gemStatAcReq.schedule(run, 100);
}

async function loadGems() {
  const res = await apiRequest('/api/gems');
  if (!res.ok) return;
  const data = res.data;
  allGems = (data.gems || []).sort((a, b) => Number(hasGemName(b)) - Number(hasGemName(a)));
  updateHeader(data.modifiedCount || 0, data.uniqueModifiedCount || 0, data.awakenedDropsEnabled);
  renderTagSelect();
  renderGemList();
}

async function loadAwakened() {
  const res = await apiRequest('/api/awakened');
  if (!res.ok) return;
  awkData = res.data;
  renderAwakened();
}

function syncAwakenedDisabledState() {
  $('aExcNormal').disabled = !$('aExcAllowNormal').checked;
  $('aRegBossChance').disabled = !$('aRegBossOn').checked;
}

function readAwakened() {
  const gemsMap = {};
  (awkData.gems || []).forEach((g, i) => {
    const on = document.querySelector(`[data-awk-on="${i}"]`).checked;
    const weight = document.querySelector('[data-awk-w="' + i + '"]').valueAsNumber;
    gemsMap[g.name] = { enabled: on, weight };
  });
  return {
    dropsEnabled: $('aDropsEnabled').checked,
    atlas10BossChancePct: $('aAtlas10').valueAsNumber,
    endgameInvitationChancePct: $('aEndgameInv').valueAsNumber,
    normalMavenChancePct: $('aNormalMaven').valueAsNumber,
    uberMavenChancePct: $('aUberMaven').valueAsNumber,
    exceptionalUberMavenChancePct: $('aExcUber').valueAsNumber,
    exceptionalAllowNormalMaven: $('aExcAllowNormal').checked,
    exceptionalNormalMavenChancePct: $('aExcNormal').valueAsNumber,
    regularAtlasBossesEnabled: $('aRegBossOn').checked,
    regularAtlasBossChancePct: $('aRegBossChance').valueAsNumber,
    gems: gemsMap
  };
}

function syncAwakenedMaster() {
  const enabled = $('aDropsEnabled').checked;
  const status = $('awkDisabledBanner');
  status.classList.toggle('ok', enabled);
  status.textContent = enabled ? T().awkOn : T().awkOff;
}

function renderAwakened() {
  const t = T();
  const c = awkData.config;
  syncGemsStickyTop();
  $('aDropsEnabled').checked = awkData.awakenedDropsEnabled;
  syncAwakenedMaster();
  $('aAtlas10').value = c.atlas10BossChancePct;
  $('aEndgameInv').value = c.endgameInvitationChancePct;
  $('aNormalMaven').value = c.normalMavenChancePct;
  $('aUberMaven').value = c.uberMavenChancePct;
  $('aExcUber').value = c.exceptionalUberMavenChancePct;
  $('aExcNormal').value = c.exceptionalNormalMavenChancePct;
  $('aExcAllowNormal').checked = !!c.exceptionalAllowNormalMaven;
  $('aRegBossOn').checked = !!c.regularAtlasBossesEnabled;
  $('aRegBossChance').value = c.regularAtlasBossChancePct;
  syncAwakenedDisabledState();

  $('awkBody').innerHTML = (awkData.gems || []).map((g, i) => {
    const hint = lang === 'ru' ? g.hintRu : g.hintEn;
    const hintHtml = hint ? `<span class="hint-icon" title="${esc(hint)}">i</span>` : '';
    const rowCls = g.enabled ? '' : ' class="awk-row-off"';
    return `<tr${rowCls}>
      <td><input type="checkbox" data-awk-on="${i}" ${g.enabled ? 'checked' : ''}></td>
      <td><div class="awk-gem-cell">${bsIco(g.iconArt, 'gem', 'bs-ico-gem sm')}<span class="dot ${g.colour}"></span><strong class="awk-gem-name">${esc(g.name)}</strong>${hintHtml}</div></td>
      <td class="awk-pool-cell">${g.isExceptional ? t.poolExc : t.poolOrd}</td>
      <td><input type="number" step="0.001" min="0" max="100" data-awk-w="${i}" value="${g.weight}" ${g.enabled ? '' : 'disabled'}></td>
    </tr>`;
  }).join('');
  studioNav.baseline('awakened');
}

async function saveGem(reset) {
  const effectId = currentGemDetail?.gem.effectId;
  if (!effectId || effectId !== selectedId || $('btnApply').disabled) return;
  const override = reset ? null : collectOverride();
  if (!reset && !override) return;
  const current = gemRequest.begin();
  gemPreview.cancel();
  lockGemEditor(true);
  try {
    const res = await apiRequest(reset ? '/api/gem/reset' : '/api/gem/save', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(reset ? { effectId } : { effectId, override })
    }, current);
    if (!current() || !res.ok) return;
    const data = res.data;
    const gem = allGems.find(x => x.effectId === effectId);
    if (gem) gem.modified = !reset && data.modified;
    updateHeader(data.modifiedCount, uniqueModifiedCount, awkData?.awakenedDropsEnabled ?? $('hdrAwk').classList.contains('ok'));
    renderGemList();
    if (reset) {
      toast(T().toastReset);
      await selectGem(effectId, true);
      return;
    }
    currentGemDetail.override = data.override;
    currentGemDetail.preview = data.preview || [];
    if (Array.isArray(data.statItems)) currentGemDetail.statItems = data.statItems;
    currentStatOverrides = { ...(data.override.statOverrides || {}) };
    renderGemEditor(currentGemDetail);
    studioNav.baseline('gems');
    toast(T().toastSaved);
  } finally {
    if (current()) lockGemEditor(false);
  }
}

async function saveAllGems() {
  if (gemEdits.count() > 0) {
    for (const [effectId, edit] of gemEdits.entries()) {
      if (!edit?.payload) continue;
      const res = await apiRequest('/api/gem/save', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ effectId, override: edit.payload })
      });
      if (!res.ok) return;
      const gem = allGems.find(x => x.effectId === effectId);
      if (gem) gem.modified = res.data.modified;
      gemEdits.remove(effectId);
      updateHeader(res.data.modifiedCount, uniqueModifiedCount, awkData?.awakenedDropsEnabled ?? $('hdrAwk').classList.contains('ok'));
    }
    renderGemList();
  }
  await saveGem(false);
}

async function saveAwakened() {
  if (!awkData) return;
  if (!validNumbers($('panelAwakened').querySelectorAll('input[type="number"]'))) return;
  const payload = readAwakened();
  const submitted = awkData;
  $('panelAwakened').inert = true;
  let res;
  try {
    res = await apiRequest('/api/awakened/save', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    });
  } finally {
    $('panelAwakened').inert = false;
  }
  if (res.ok && submitted === awkData) {
    awkData.config = res.data.config;
    awkData.awakenedDropsEnabled = awkData.config.dropsEnabled;
    updateHeader(gemModifiedCount, uniqueModifiedCount, awkData.awakenedDropsEnabled);
    for (const g of awkData.gems || []) {
      const entry = awkData.config.gems?.[g.name];
      g.enabled = entry?.enabled ?? true;
      g.weight = entry?.weight ?? 1;
    }
    renderAwakened();
    toast(T().toastAwkSaved);
  }
}

function wireGemsEvents() {
  syncGemsStickyTop();
  const hdr = document.querySelector('header');
  const sw = document.querySelector('#groupGems > .view-switch');
  if (typeof ResizeObserver !== 'undefined' && (hdr || sw)) {
    const ro = new ResizeObserver(syncGemsStickyTop);
    if (hdr) ro.observe(hdr);
    if (sw) ro.observe(sw);
  }
  window.addEventListener('resize', syncGemsStickyTop);

  $('gemSearch').oninput = renderGemList;
  $('tagFilter').onchange = renderGemList;
  $('onlyModified').onchange = renderGemList;

  ['fCostMult','fManaCostPct','fCooldownMs','fCooldownSpeedPct','fCastTimeMs','fBaseCritPct',
   'fQualEffectPct','fDmgPct','fDmgPerLvl','fSpeedPct','fFlatRadius','fAoePct','fEffectPct','fBonusLvl','fBonusQual']
    .forEach(id => $(id).oninput = () => {
      updateGemFieldHighlights();
      if (id === 'fQualEffectPct' && currentGemDetail) renderGemQuality(currentGemDetail);
      schedulePreview();
    });

  const keyInp = $('customStatKey');
  keyInp.onfocus = () => queryGemStatSuggest(true);
  keyInp.oninput = () => queryGemStatSuggest(false);
  keyInp.onkeydown = e => {
    const box = $('gemStatSuggest');
    const isOpen = box && !box.classList.contains('hidden');
    if (e.key === 'ArrowDown') {
      e.preventDefault();
      if (!isOpen) queryGemStatSuggest(true);
      else moveGemStatSuggest(1);
    } else if (e.key === 'ArrowUp' && isOpen) {
      e.preventDefault();
      moveGemStatSuggest(-1);
    } else if (e.key === 'Enter' && isOpen && gemStatAcIdx >= 0 && gemStatAcItems[gemStatAcIdx]) {
      e.preventDefault();
      pickGemStatSuggest(gemStatAcIdx);
    } else if (e.key === 'Escape' && isOpen) {
      e.preventDefault();
      closeGemStatSuggest();
    }
  };
  keyInp.onblur = () => setTimeout(closeGemStatSuggest, 120);

  $('btnAddStat').onclick = () => {
    const k = $('customStatKey').value.trim();
    if (!k || !validNumbers([$('customStatVal')])) return;
    const v = $('customStatVal').valueAsNumber;
    currentStatOverrides[k] = v;
    $('customStatKey').value = '';
    closeGemStatSuggest();
    renderExactStats(currentGemDetail?.baseStats || {}, currentGemDetail?.statItems || []);
    renderSupportQuickMods(currentGemDetail || {});
    schedulePreview();
  };

  $('btnApply').onclick = saveAllGems;
  $('btnResetGem').onclick = () => saveGem(true);

  $('aDropsEnabled').onchange = syncAwakenedMaster;
  $('aExcAllowNormal').onchange = syncAwakenedDisabledState;
  $('aRegBossOn').onchange = syncAwakenedDisabledState;
  $('awkBody').addEventListener('change', e => {
    const chk = e.target.closest('input[data-awk-on]');
    if (!chk) return;
    const row = chk.closest('tr');
    const wInput = document.querySelector(`[data-awk-w="${chk.dataset.awkOn}"]`);
    if (row) row.classList.toggle('awk-row-off', !chk.checked);
    if (wInput) wInput.disabled = !chk.checked;
  });

  $('btnSaveAwk').onclick = saveAwakened;
  studioNav.register('gems', {
    save: saveAllGems,
    discard: async () => { gemEdits.clear(); if (selectedId) await selectGem(selectedId, true); }
  });
  studioNav.register('awakened', {
    save: saveAwakened,
    discard: async () => { if (awkData) renderAwakened(); }
  });
}
