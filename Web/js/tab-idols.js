// ===== IDOLS TAB =====
const idolModDrafts = new Map();
let idolsLoaded = false;
let idolCatalogData = null;
let idolSideFilter = 'all';
let idolSizeFilter = 'all';

function fmtIdolPct(val, digits = 2) {
  if (!Number.isFinite(val) || val <= 0) return '0%';
  if (val >= 1) return `${val.toFixed(2).replace(/\.?0+$/, '')}×`;
  const pct = val * 100;
  return `${pct.toFixed(digits).replace(/\.?0+$/, '')}%`;
}

function renderIdolFragmentAudit() {
  const block = $('iFragmentAudit');
  if (!block) return;
  const rows = idolCatalogData?.fragmentOverlaps || [];
  block.hidden = !rows.length;
  if (!rows.length) return;
  const ru = lang === 'ru';
  $('iFragmentSummary').textContent = (ru ? 'Общие свойства идолов и фрагментов' : 'Stats shared by idols and fragments') + ' · ' + rows.length;
  $('iFragmentHint').textContent = ru
    ? 'Эти свойства есть и в MapFragmentMods. Для справки указаны семейства Атласа. Бонусы карты не меняются.'
    : 'These stats also appear in MapFragmentMods. Atlas families are shown for reference. Map bonuses stay unchanged.';
  $('iFragmentRows').replaceChildren(...rows.map(row => {
    const li = document.createElement('li');
    li.textContent = [row.id, row.name, (row.families || []).join(', ')].filter(Boolean).join(' · ');
    return li;
  }));
}

function updateIdolSystemHints() {
  const t = T();
  const isRu = lang === 'ru';
  const dropRateRaw = $('iSysDropRate').valueAsNumber;
  const dropRate = Number.isFinite(dropRateRaw) ? Math.max(0, dropRateRaw) : 0;
  const minLvlRaw = $('iSysMinLevel').valueAsNumber;
  const minLvl = Number.isFinite(minLvlRaw) ? Math.min(100, Math.max(1, Math.round(minLvlRaw))) : 68;
  const nightmareOnly = $('iSysNightmareOnly').checked;
  const uniquesOn = $('iSysUniqueIdols').checked;
  const uPctRaw = $('iSysUniqueChancePct').valueAsNumber;
  const uPct = Number.isFinite(uPctRaw) ? Math.max(0, uPctRaw) : 0;

  // Sync preset chips active state
  document.querySelectorAll('[data-iminlvl]').forEach(btn => {
    btn.classList.toggle('active', Number(btn.dataset.iminlvl) === minLvl);
  });

  // Live drop rate odds caption
  if (dropRate <= 0) {
    $('hlpIdolSysDropRate').textContent = isRu
      ? 'Дроп Идолов отключён (множитель ×0).'
      : 'Idol drops are disabled (×0 multiplier).';
  } else {
    const magic = fmtIdolPct(Math.min(5, 0.005 * dropRate), 3);
    const rare = fmtIdolPct(Math.min(5, 0.125 * dropRate), 2);
    const unique = fmtIdolPct(Math.min(5, 1.0 * dropRate), 1);
    const zoneDesc = nightmareOnly
      ? (isRu ? `только на Nightmare-картах (T17, ур. ${minLvl}+)` : `Nightmare maps only (T17, lvl ${minLvl}+)`)
      : minLvl < 68
        ? (isRu ? `в любых локациях ур. ${minLvl}+` : `in any zone lvl ${minLvl}+`)
        : (isRu ? `на картах Атласа ур. ${minLvl}+` : `on Atlas maps lvl ${minLvl}+`);
    $('hlpIdolSysDropRate').textContent = isRu
      ? `При ×${Number(dropRate.toFixed(3))} (${zoneDesc}): обыч. 0%, магич. ${magic}, редк. ${rare}, уник. ${unique}. IIQ не влияет.`
      : `At ×${Number(dropRate.toFixed(3))} (${zoneDesc}): normal 0%, magic ${magic}, rare ${rare}, unique ${unique}. IIQ has no effect.`;
  }

  // Live min area level caption & Nightmare badges
  $('bdgIdolMinLvlNightmare').classList.toggle('hidden', !nightmareOnly);
  $('bdgIdolMinLvlNightmare').textContent = t.iSysNightmareBadge;
  $('idolSysModeBadge').classList.toggle('hidden', !nightmareOnly && uniquesOn);
  if (!uniquesOn && nightmareOnly) {
    $('idolSysModeBadge').textContent = isRu ? 'Nightmare (T17) · Уники выкл.' : 'Nightmare (T17) · Uniques off';
  } else if (nightmareOnly) {
    $('idolSysModeBadge').textContent = isRu ? 'Только Nightmare (T17)' : 'Nightmare maps only (T17)';
  } else if (!uniquesOn) {
    $('idolSysModeBadge').textContent = isRu ? 'Уникальные Идолы выкл.' : 'Unique Idols off';
  }

  const baseLarge = minLvl < 68 ? Math.max(1, 75 + (minLvl - 68)) : Math.max(minLvl, 75);
  const baseVeryLarge = minLvl < 68 ? Math.max(1, 81 + (minLvl - 68)) : Math.max(minLvl, 81);
  if (nightmareOnly) {
    $('hlpIdolSysMinLevel').textContent = isRu
      ? `Включён режим «Только Nightmare»: падают только в T17 (ур. 84) и при уровне локации ≥ ${minLvl} (все 6 баз доступны сразу).`
      : `Nightmare-only is active: drops only on T17 maps (lvl 84) with area level ≥ ${minLvl} (all 6 bases available).`;
  } else if (minLvl < 68) {
    $('hlpIdolSysMinLevel').textContent = isRu
      ? `Ниже 68: дроп в актах, побочных зонах и картах с ур. ≥ ${minLvl}. Пороги баз (Фреция, сдвиг от 68/75/81): 1×1 и 2×1/1×2 с ${minLvl}, 3×1/1×3 с ${baseLarge}, 2×2 с ${baseVeryLarge}.`
      : `Below 68: drops in acts, side areas, and maps at lvl ≥ ${minLvl}. Base thresholds (Phrecia, shifted from 68/75/81): 1×1 & 2×1/1×2 at ${minLvl}, 3×1/1×3 at ${baseLarge}, 2×2 at ${baseVeryLarge}.`;
  } else {
    $('hlpIdolSysMinLevel').textContent = isRu
      ? `68+: только карты Атласа ур. ≥ ${minLvl}. Пороги баз (Фреция 68 / 75 / 81): 1×1 и 2×1/1×2 с ${minLvl}, 3×1/1×3 с ${baseLarge}, 2×2 с ${baseVeryLarge}.`
      : `68+: Atlas maps only at lvl ≥ ${minLvl}. Base thresholds (Phrecia 68 / 75 / 81): 1×1 & 2×1/1×2 at ${minLvl}, 3×1/1×3 at ${baseLarge}, 2×2 at ${baseVeryLarge}.`;
  }

  // Unique Idol chance lock / dimming when EnableUniqueIdols is false
  $('idolCtrlUniqueChance').classList.toggle('is-disabled', !uniquesOn);
  $('iSysUniqueChancePct').disabled = !uniquesOn;
  $('iSysUniqueChanceRange').disabled = !uniquesOn;
  $('bdgIdolUniqueOff').classList.toggle('hidden', uniquesOn);
  $('bdgIdolUniqueOff').textContent = t.iSysDisabledBadge;

  if (!uniquesOn) {
    $('hlpIdolSysUniqueChance').textContent = isRu
      ? 'Отключено: шанс уникального Идола фактически 0% (дроп, Фаустус и эффекты в панели 4×5 выключены).'
      : 'Disabled: effective unique Idol chance is 0% (drops, Faustus, and 4×5 panel effects are off).';
  } else if (uPct <= 0) {
    $('hlpIdolSysUniqueChance').textContent = isRu
      ? 'Шанс 0%: уникальные Идолы не будут выпадать или роллиться у Фаустуса.'
      : '0% chance: unique Idols will not drop or roll at Faustus.';
  } else {
    const oneIn = Math.max(1, Math.round(100 / uPct));
    $('hlpIdolSysUniqueChance').textContent = isRu
      ? `${Number(uPct.toFixed(2))}% (~1 из ${oneIn}) на выпавший идол или покупку идола 1×1 у Фаустуса.`
      : `${Number(uPct.toFixed(2))}% (~1 in ${oneIn}) per dropped idol or 1×1 idol gamble at Faustus.`;
  }

  // Uniques subtab banner
  const banner = $('idolUniquesDisabledBanner');
  if (banner) {
    banner.textContent = t.iSysUniquesOffBanner;
    banner.classList.toggle('hidden', uniquesOn);
  }
}

function applyLangIdols() {
  renderIdolFragmentAudit();
  const t = T();
  $('lblIdolsPageTitle').textContent = t.idolsPageTitle;
  $('lblIdolSysTitle').textContent = t.iSysTitle;
  $('hlpIdolSysPanel').textContent = t.iSysPanelHlp;
  $('lblIdolSysEnabled').textContent = t.iSysEnabled;
  $('lblIdolSysAtlasTree').textContent = t.iSysAtlasTree;
  $('lblIdolSysFaustus').textContent = t.iSysFaustus;
  $('lblIdolSysUniqueIdols').textContent = t.iSysUniqueIdols;
  $('hlpIdolSysUniqueToggle').textContent = t.iSysUniqueToggleHlp;
  $('lblIdolSysNightmareOnly').textContent = t.iSysNightmareOnly;
  $('hlpIdolSysNightmareToggle').textContent = t.iSysNightmareToggleHlp;
  $('lblIdolSysDropRate').textContent = t.iSysDropRate;
  $('lblIdolSysMinLevel').textContent = t.iSysMinLevel;
  $('lblIdolSysUniqueChance').textContent = t.iSysUniqueChance;
  $('bdgIdolDropRate').textContent = t.iSysBaseDrop;
  $('bdgIdolMinLevel').textContent = t.iSysBaseLvl;
  $('bdgIdolUniqueChance').textContent = t.iSysBaseUnique;

  $('iSubScaling').textContent = t.iSubScaling;
  $('iSubMods').textContent = t.iSubMods;
  $('iSubUniques').textContent = t.iSubUniques;
  $('lblIdolMapTitle').textContent = t.iMapTitle;
  $('lblIdolMapEnabled').textContent = t.iMapEnabled;
  $('btnSaveIdolConfig').textContent = t.iSaveConfig;
  $('btnResetAllIdols').textContent = t.iResetAll;
  $('lblIdolMapMode').textContent = t.iMapMode;
  $('bdgIdolMapMode').textContent = t.iScaleBaseMode;
  $('optModeMods').textContent = t.iModeMods;
  $('optModeSize').textContent = t.iModeSize;
  $('optModeCells').textContent = t.iModeCells;
  $('optModeCount').textContent = t.iModeCount;
  $('lblIdolFreeThreshold').textContent = t.iFreeThreshold;
  $('bdgIdolFreeThreshold').textContent = t.iScaleBaseFree;
  $('hlpIdolFreeThreshold').textContent = t.iHlpFree;
  $('lblIdolExponent').textContent = t.iExponent;
  $('bdgIdolExponent').textContent = t.iScaleBaseExp;
  $('hlpIdolExponent').textContent = t.iHlpExp;
  $('lblIdolUniqueModW').textContent = t.iUniqueModW;
  $('bdgIdolUniqueModW').textContent = t.iScaleBaseUniqueW;
  $('hlpIdolUniqueModW').textContent = t.iUniqueModWHlp;
  $('lblIdolUniqueSizeB').textContent = t.iUniqueSizeB;
  $('iSysDropRateRange')?.setAttribute('aria-label', t.iSysDropRate || 'Drop rate');
  $('iSysMinLevelRange')?.setAttribute('aria-label', t.iSysMinLevel || 'Min level');
  $('iSysUniqueChanceRange')?.setAttribute('aria-label', t.iSysUniqueChance || 'Unique chance');

  $('thIMatStat').textContent = t.iMatStat;
  $('thIMatBase').textContent = t.iMatBase;
  $('thIMatPer').textContent = t.iMatPer;
  $('lblIMatLife').textContent = t.iMatLife;
  $('lblIMatDmg').textContent = t.iMatDmg;
  $('lblIMatSpd').textContent = t.iMatSpd;
  $('lblIMatExtra').textContent = t.iMatExtra;
  $('subIMatSpd').textContent = t.iMatSpdNote;
  document.querySelectorAll('[data-imat-reset]').forEach(btn => {
    btn.title = t.iResetRow;
    btn.setAttribute('aria-label', t.iResetRow);
  });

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

  updateIdolSystemHints();
  updateIdolScalingUiState();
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
  renderIdolFragmentAudit();
  $('iSysEnabled').checked = !!cfg.enabled;
  $('iSysAtlasTree').checked = cfg.enableAtlasTree !== false;
  $('iSysFaustus').checked = cfg.faustusGambleEnabled !== false;
  $('iSysUniqueIdols').checked = cfg.enableUniqueIdols !== false;
  $('iSysNightmareOnly').checked = !!cfg.dropOnlyInNightmareMaps;

  const dropRate = typeof cfg.dropRate === 'number' ? cfg.dropRate : 0.2;
  $('iSysDropRate').value = dropRate;
  $('iSysDropRateRange').value = Math.min(5, Math.max(0, dropRate));

  const minLvl = typeof cfg.minDropAreaLevel === 'number' ? cfg.minDropAreaLevel : 68;
  $('iSysMinLevel').value = minLvl;
  $('iSysMinLevelRange').value = Math.min(100, Math.max(1, minLvl));

  const uChance = typeof cfg.uniqueDropChance === 'number' ? cfg.uniqueDropChance : 0.005;
  const uPct = Number((uChance * 100).toFixed(2));
  $('iSysUniqueChancePct').value = uPct;
  $('iSysUniqueChanceRange').value = Math.min(25, Math.max(0, uPct));

  const ms = cfg.mapScaling || {};
  $('iMapEnabled').checked = !!ms.enabled;
  $('iMapMode').value = ms.mode || 'mods';
  const freeThreshold = ms.freeThreshold ?? 0;
  $('iFreeThreshold').value = freeThreshold;
  $('iFreeThresholdRange').value = Math.min(40, Math.max(0, freeThreshold));
  const exponent = ms.exponent ?? 0.7;
  $('iExponent').value = exponent;
  $('iExponentRange').value = Math.min(2.5, Math.max(0.25, exponent));
  const uniqueModWeight = ms.uniqueModWeight ?? 4;
  $('iUniqueModWeight').value = uniqueModWeight;
  $('iUniqueModWeightRange').value = Math.min(12, Math.max(0, uniqueModWeight));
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
  updateIdolSystemHints();
  updateIdolScalingUiState();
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
  const paramsGrid = $('idolScalingParams');
  if (paramsGrid) paramsGrid.classList.toggle('is-three-cols', mode !== 'mods');
}

function updateIdolScalingUiState() {
  const t = T();
  const mode = $('iMapMode').value || 'mods';
  const modeHints = {
    mods: t.iModeHintMods,
    size: t.iModeHintSize,
    cells: t.iModeHintCells,
    count: t.iModeHintCount
  };
  const hlpMode = $('hlpIdolMapMode');
  if (hlpMode) hlpMode.textContent = modeHints[mode] || modeHints.mods;

  const freeVal = $('iFreeThreshold').valueAsNumber;
  const expVal = $('iExponent').valueAsNumber;
  const uniqWVal = $('iUniqueModWeight').valueAsNumber;

  $('idolCtrlMapMode')?.classList.toggle('is-modified', mode !== 'mods');
  $('idolCtrlFreeThreshold')?.classList.toggle('is-modified', Number.isFinite(freeVal) && Math.abs(freeVal) > 1e-6);
  $('idolCtrlExponent')?.classList.toggle('is-modified', Number.isFinite(expVal) && Math.abs(expVal - 0.7) > 1e-6);
  $('idolModeModsWeights')?.classList.toggle('is-modified', Number.isFinite(uniqWVal) && Math.abs(uniqWVal - 4) > 1e-6);

  document.querySelectorAll('[data-exp]').forEach(btn => {
    btn.classList.toggle('active', Number.isFinite(expVal) && Math.abs(Number(btn.dataset.exp) - expVal) < 1e-4);
  });

  const rows = [
    { key: 'life', baseId: 'iBaseLife', perId: 'iPerLife' },
    { key: 'dmg', baseId: 'iBaseDmg', perId: 'iPerDmg' },
    { key: 'spd', baseId: 'iBaseSpd', perId: 'iPerSpd' },
    { key: 'extra', baseId: 'iBaseExtra', perId: 'iPerExtra', selectId: 'iExtraStat' }
  ];
  for (const r of rows) {
    const baseEl = $(r.baseId);
    const perEl = $(r.perId);
    const baseMod = Number.isFinite(baseEl.valueAsNumber) && Math.abs(baseEl.valueAsNumber) > 1e-6;
    const perMod = Number.isFinite(perEl.valueAsNumber) && Math.abs(perEl.valueAsNumber) > 1e-6;
    let extraMod = false;
    if (r.selectId) {
      const sel = $(r.selectId);
      extraMod = sel.value !== 'none';
      sel.classList.toggle('is-modified', extraMod);
    }
    const rowChanged = baseMod || perMod || extraMod;
    baseEl.classList.toggle('is-modified', baseMod);
    perEl.classList.toggle('is-modified', perMod);
    const tr = document.querySelector(`[data-imat-row="${r.key}"]`);
    if (tr) {
      tr.classList.toggle('is-modified', rowChanged);
      const resetBtn = tr.querySelector(`[data-imat-reset="${r.key}"]`);
      if (resetBtn) resetBtn.hidden = !rowChanged;
      if (r.selectId) {
        const dim = !extraMod && !baseMod && !perMod;
        tr.querySelectorAll('.idol-mat-unit').forEach(u => u.classList.toggle('is-dim', dim));
      }
    }
  }
}

function renderIdolPreview() {
  const t = T();
  const ms = collectIdolMapScaling();
  const uniquesOn = $('iSysUniqueIdols').checked;
  const scenarios = [
    { label: t.iScen1, cells: 1, count: 1, rareMods: 4, uniques: 0, s1: 1, s2: 0, s3: 0, s4: 0 },
    { label: t.iScen10, cells: 10, count: 3, rareMods: 12, uniques: 0, s1: 0, s2: 1, s3: 0, s4: 2 },
    { label: t.iScen16, cells: 16, count: 4, rareMods: 16, uniques: 0, s1: 0, s2: 0, s3: 0, s4: 4 },
    { label: t.iScen20, cells: 20, count: 8, rareMods: 24, uniques: uniquesOn ? 2 : 0, s1: uniquesOn ? 4 : 2, s2: 0, s3: 0, s4: 4 }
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

function formatIdolDescClean(desc) {
  return String(desc || '').replace(/\s*\|\s*/g, ' · ').replace(/\+\s*\+/g, '+').trim();
}

function renderIdolModList() {
  if (!idolCatalogData) return;
  const t = T();
  const isRu = lang === 'ru';
  const q = $('idolModSearch').value.trim().toLowerCase();
  const onlyMod = $('idolOnlyModified').checked;
  const all = idolCatalogData.mods || [];

  const filtered = all.filter(m => {
    if (idolSideFilter !== 'all' && m.side !== idolSideFilter) return false;
    if (idolSizeFilter !== 'all' && !(m.sizeTags || []).includes(idolSizeFilter)) return false;
    if (onlyMod && !m.modified && !idolModDrafts.has(m.modId)) return false;
    if (q) {
      const hay = `${m.effectiveDescription} ${m.defaultDescription} ${m.modId} ${m.modName || ''} ${(m.stats || []).map(s => `${s.labelRu || ''} ${s.labelEn || ''}`).join(' ')}`.toLowerCase();
      if (!hay.includes(q)) return false;
    }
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
    const statsHtml = (m.stats || []).map(s => {
      const statLbl = isRu ? (s.labelRu || s.statId) : (s.labelEn || s.statId);
      return `
      <div class="stat-range">
        <span title="${esc(s.statId)}">${esc(statLbl)}${s.isBinary ? ` (${esc(t.iBinaryTag)})` : ''}:</span>
        <input type="number" min="-2147483648" max="2147483647" step="1" data-im-min="${esc(m.modId)}" data-im-stat="${s.statIndex}" value="${s.customMin ?? s.effectiveMin}">
        <span>–</span>
        <input type="number" min="-2147483648" max="2147483647" step="1" data-im-max="${esc(m.modId)}" data-im-stat="${s.statIndex}" value="${s.customMax ?? s.effectiveMax}">
        <span class="idol-stat-def">(${s.defaultMin}–${s.defaultMax})</span>
      </div>`;
    }).join('');

    return `<div class="idol-mod-row ${m.disabled?'disabled':''} ${m.modified?'modified':''}" data-imod="${esc(m.modId)}">
      <div class="mod-top">
        <div class="idol-mod-info">
          <div class="mod-desc">${esc(formatIdolDescClean(m.effectiveDescription))}</div>
          <div class="mod-id"><span title="${esc(m.modId)}">${esc(sideLabel)} · ${esc(t.uModLvl)} ${m.level}</span>${tagsHtml}</div>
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
    for (const input of row.querySelectorAll('[data-im-min],[data-im-max]')) {
      const stat = input.closest('.stat-range')?.querySelector('span')?.textContent || row.dataset.imod;
      input.setAttribute('aria-label', stat + ' ' + (input.hasAttribute('data-im-min') ? t.iStatMin : t.iStatMax));
    }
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
    globalThis.bsAdmin?.trackRow('idols', idolModDrafts, row.dataset.imod, row.dataset.imod,
        fields.map(input => [input.getAttribute('aria-label'), input.defaultValue, input.value]));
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

function getUniqueIdolLines(u) {
  const arr = lang === 'ru' ? u.linesRu : u.linesEn;
  if (Array.isArray(arr) && arr.length > 0) return arr;
  if (u.preview) return String(u.preview).split(/\s*(?:\||·)\s*/).filter(Boolean);
  return u.baseName ? [u.baseName] : [];
}

function renderIdolUniqueGrid() {
  if (!idolCatalogData) return;
  const t = T();
  const q = $('idolUniqueSearch').value.trim().toLowerCase();
  const uniquesOn = $('iSysUniqueIdols').checked;
  const allUniques = idolCatalogData.uniqueIdols || [];
  const list = allUniques.filter(u => {
    if (!q) return true;
    const hay = `${u.name} ${u.preview || ''} ${(u.linesRu || []).join(' ')} ${(u.linesEn || []).join(' ')}`.toLowerCase();
    return hay.includes(q);
  });
  if ($('idolUniqueCountInfo')) $('idolUniqueCountInfo').textContent = t.iUniqueCount(list.length, allUniques.length);
  if (list.length === 0) {
    $('idolUniqueGrid').innerHTML = `<div class="idol-empty-list">${esc(t.iUniqueListEmpty)}</div>`;
    return;
  }
  $('idolUniqueGrid').innerHTML = list.map(u => {
    const lines = getUniqueIdolLines(u);
    const linesHtml = lines.map(line => `<li>${esc(line)}</li>`).join('');
    return `
    <div class="u-idol-card ${u.modified?'modified':''} ${uniquesOn?'':'is-system-off'}" data-uidol-key="${esc(u.key)}" tabindex="0" role="button">
      <div class="u-idol-head">
        <span class="u-name u-idol-title">${bsIco(u.iconArt, 'unique', 'bs-ico-unique')}<span>${esc(u.name)}</span></span>
        ${u.modified ? `<span class="mod-tag">${esc(t.modTag)}</span>` : `<span class="u-idol-edit">${esc(t.iEditUnique)}</span>`}
      </div>
      <ul class="u-idol-lines">${linesHtml}</ul>
    </div>`;
  }).join('');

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
  const minLvl = Math.round($('iSysMinLevel').valueAsNumber);
  return {
    enabled: $('iSysEnabled').checked,
    enableAtlasTree: $('iSysAtlasTree').checked,
    faustusGambleEnabled: $('iSysFaustus').checked,
    enableUniqueIdols: $('iSysUniqueIdols').checked,
    dropOnlyInNightmareMaps: $('iSysNightmareOnly').checked,
    minDropAreaLevel: Number.isFinite(minLvl) ? Math.min(100, Math.max(1, minLvl)) : 68,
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
  renderIdolUniqueGrid();
  toast(T().iToastSaved);
}

async function discardIdols() {
  if (!idolCatalogData) return;
  idolModDrafts.clear();
  fillIdolConfigInputs(idolCatalogData.config || {});
  renderIdolPreview();
  renderIdolModList();
  renderIdolUniqueGrid();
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

function bindIdolSliderPair(rangeId, numId, maxRange, onUpdate = updateIdolSystemHints) {
  const range = $(rangeId);
  const num = $(numId);
  range.addEventListener('input', () => {
    num.value = range.value;
    onUpdate();
    studioNav.refresh('idols');
  });
  num.addEventListener('input', () => {
    const v = num.valueAsNumber;
    if (Number.isFinite(v)) range.value = Math.min(maxRange, Math.max(Number(range.min), v));
    onUpdate();
    studioNav.refresh('idols');
  });
  num.addEventListener('change', () => {
    const v = num.valueAsNumber;
    if (Number.isFinite(v)) range.value = Math.min(maxRange, Math.max(Number(range.min), v));
    onUpdate();
    studioNav.refresh('idols');
  });
}

function wireIdolsEvents() {
  document.querySelectorAll('[data-isub]').forEach(btn => {
    btn.onclick = () => switchIdolSub(btn.dataset.isub);
  });

  const onScalingUpdate = () => {
    updateIdolModeVisibility();
    updateIdolScalingUiState();
    renderIdolPreview();
  };

  bindIdolSliderPair('iSysDropRateRange', 'iSysDropRate', 5);
  bindIdolSliderPair('iSysMinLevelRange', 'iSysMinLevel', 100);
  bindIdolSliderPair('iSysUniqueChanceRange', 'iSysUniqueChancePct', 25);
  bindIdolSliderPair('iFreeThresholdRange', 'iFreeThreshold', 40, onScalingUpdate);
  bindIdolSliderPair('iExponentRange', 'iExponent', 2.5, onScalingUpdate);
  bindIdolSliderPair('iUniqueModWeightRange', 'iUniqueModWeight', 12, onScalingUpdate);

  document.querySelectorAll('[data-iminlvl]').forEach(b => b.onclick = () => {
    const v = Number(b.dataset.iminlvl);
    $('iSysMinLevel').value = v;
    $('iSysMinLevelRange').value = v;
    updateIdolSystemHints();
    studioNav.refresh('idols');
  });

  ['iSysUniqueIdols', 'iSysNightmareOnly', 'iSysAtlasTree', 'iSysFaustus'].forEach(id => {
    $(id).addEventListener('change', () => {
      updateIdolSystemHints();
      renderIdolPreview();
      if (id === 'iSysUniqueIdols') renderIdolUniqueGrid();
      studioNav.refresh('idols');
    });
  });

  ['iSysEnabled','iMapEnabled','iMapMode','iW1x1','iW2Cell','iW3Cell','iW2x2','iUniqueSizeBonus',
   'iBaseLife','iBaseDmg','iBaseSpd','iBaseExtra','iPerLife','iPerDmg','iPerSpd','iPerExtra','iExtraStat','iGlobalScalePct']
    .forEach(id => {
      const el = $(id);
      el.addEventListener('input', () => { onScalingUpdate(); studioNav.refresh('idols'); });
      el.addEventListener('change', () => { onScalingUpdate(); studioNav.refresh('idols'); });
    });

  document.querySelectorAll('[data-exp]').forEach(b => b.onclick = () => {
    $('iExponent').value = b.dataset.exp;
    $('iExponentRange').value = b.dataset.exp;
    onScalingUpdate();
    studioNav.refresh('idols');
  });
  document.querySelectorAll('[data-imat-reset]').forEach(btn => {
    btn.onclick = () => {
      const key = btn.dataset.imatReset;
      if (key === 'life') { $('iBaseLife').value = 0; $('iPerLife').value = 0; }
      else if (key === 'dmg') { $('iBaseDmg').value = 0; $('iPerDmg').value = 0; }
      else if (key === 'spd') { $('iBaseSpd').value = 0; $('iPerSpd').value = 0; }
      else if (key === 'extra') { $('iBaseExtra').value = 0; $('iPerExtra').value = 0; $('iExtraStat').value = 'none'; }
      onScalingUpdate();
      studioNav.refresh('idols');
    };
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
      renderIdolUniqueGrid();
      toast(T().iToastReset);
    }
  };
  $('idolModSearch').oninput = renderIdolModList;
  $('idolOnlyModified').onchange = renderIdolModList;
  $('idolUniqueSearch').oninput = renderIdolUniqueGrid;
}
