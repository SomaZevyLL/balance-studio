// ===== EXCITING ITEMS & WELL-ROLLED TAB =====
let excitingLoaded = false;
let excitingConfig = null;
let excitingBlacklist = [];

const FILTER_RULE_TEXT = `Show
    SynthesisedItem True
    SetFontSize 45
    SetTextColor 255 255 255 255
    SetBorderColor 255 215 0 255
    SetBackgroundColor 110 0 150 255
    PlayAlertSound 6 300
    PlayEffect Yellow
    MinimapIcon 0 Yellow Star`;

function syncExcitingFilterRule() {
  const enabled = $('eMarkSynth').checked;
  $('eFilterRuleBox').value = enabled ? FILTER_RULE_TEXT : '';
  $('btnCopyFilterRule').disabled = !enabled;
}

const EXC_UI_I18N = {
  ru: {
    wrScopeTitle: 'Область действия',
    wrScopeDesc: 'На какие типы и редкости применяется умный подбор свойств.',
    wrScopeNoteTitle: 'Условие 3+3 и совместимость',
    wrScopeNoteBody: 'Умный лут работает в рамках стандартных 3 префиксов + 3 суффиксов при выпадении предметов указанных типов и редкостей. В игре: /bs_exciting.',
    baseLbl: 'База',
    resetParam: 'Сбросить',
    baseBtn: 'Базовые',
    editsN: n => `Правок: ${n}`,
    unitRolls: '×',
    prTitle: 'Лучшие значения свойств', prEnabled: 'Включить улучшение',
    prDesc: 'Выбирает лучший край диапазона внутри тира. Для затрат и получаемого урона это может быть минимум.',
    prCurrency: 'Валюта', prBench: 'Верстак', prCategories: 'Что улучшать',
    prExplicit: 'Явные свойства', prImplicit: 'Собственные свойства', prUnique: 'Уникальные предметы',
    prDefence: 'Максимальная базовая защита',
    prNote: 'Для уников используются их собственные диапазоны. Верстак меняет только новое явное свойство. Базовая защита применяется при выпадении, покупке наугад и использовании Sacred Orb. Усиленные значения за пределами тира сохраняются.',
    twTitle: 'Окно тиров аффиксов',
    twDesc: 'Ограничивает ролл явных аффиксов заданным окном тиров (T1 = лучший доступный на предмете).',
    twEnabled: 'Включить окно тиров',
    twMinIlvl: 'Мин. уровень предмета',
    twMinIlvlHlp: 'Применяется только к предметам с ilvl не ниже указанного.',
    twTierRange: 'Диапазон тиров (Min–Max)',
    twTierRangeHlp: 'От T1 до T15 с автоограничением Min ≤ Max.',
    twSources: 'Источники предметов',
    twDrops: 'Дроп и награды',
    twCrafting: 'Крафт (валюта)',
    twGamble: 'Гамба (Фауст и вендоры)',
    twNoteTitle: 'Безопасность и ограничения',
    twNoteBody: 'Сохраняет стороны префиксов/суффиксов и семейства модов. Пропускает уники, флаконы, квестовые, осквернённые, зеркальные, расколотые и станочные (Domain 9) моды. Окно тиров не меняет свойства с верстака; крафт покрывает валюту (включая Hinekora\'s Lock).'
  },
  en: {
    wrScopeTitle: 'Target Scope',
    wrScopeDesc: 'Item types and rarities affected by smart rolling.',
    wrScopeNoteTitle: '3+3 Limit & Compatibility',
    wrScopeNoteBody: 'Smart loot respects the vanilla 3-prefix + 3-suffix limit for dropped items matching the selected types and rarities. In-game: /bs_exciting.',
    baseLbl: 'Base',
    resetParam: 'Reset',
    baseBtn: 'Default',
    editsN: n => `Edits: ${n}`,
    unitRolls: '×',
    prTitle: 'Perfect numeric rolls', prEnabled: 'Enable perfect rolls',
    prDesc: 'Picks the best value within a tier. For costs and damage taken, the lowest value can be best.',
    prCurrency: 'Currency', prBench: 'Crafting bench', prCategories: 'What to improve',
    prExplicit: 'Explicit modifiers', prImplicit: 'Implicit modifiers', prUnique: 'Unique items',
    prDefence: 'Maximum base defence',
    prNote: 'Unique items use their own ranges. The bench affects only the new explicit modifier. Base defence applies to drops, gambles and Sacred Orbs. Empowered values outside the tier range are preserved.',
    twTitle: 'Affix Tier Window',
    twDesc: 'Constrains explicit affix rolls to the chosen tier window (T1 = best eligible tier for the item).',
    twEnabled: 'Enable tier window',
    twMinIlvl: 'Minimum item level',
    twMinIlvlHlp: 'Applies only to items at or above this item level.',
    twTierRange: 'Tier range (Min–Max)',
    twTierRangeHlp: 'From T1 to T15 with automatic Min ≤ Max clamping.',
    twSources: 'Item sources',
    twDrops: 'Drops & rewards',
    twCrafting: 'Crafting (currency)',
    twGamble: 'Gamble (Faustus & vendors)',
    twNoteTitle: 'Safety & scope',
    twNoteBody: 'Preserves prefix/suffix sides and modifier families. Skips uniques, flasks, quest, corrupted, mirrored, fractured, and bench-crafted (Domain 9) mods. The tier window skips bench crafts; currency crafting (including Hinekora\'s Lock previews) is covered.'
  }
};

function EXCT() { return EXC_UI_I18N[lang] || EXC_UI_I18N.ru; }

const excSvg = body => `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${body}</svg>`;
const EXC_SVG = {
  wellrolled: excSvg('<path d="M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z"/>'),
  tierwindow: excSvg('<rect x="3" y="4" width="18" height="16" rx="2"/><path d="M3 10h18M8 15h8"/>'),
  scope: excSvg('<circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="3"/><path d="M12 2v3M12 19v3M2 12h3M19 12h3"/>'),
  fractured: excSvg('<polygon points="12 2 19 8 15 21 9 21 5 8"/><path d="M12 2l-2 8 4 3-2 8"/>'),
  alva: excSvg('<polygon points="12 3 20 19 4 19"/><polygon points="12 9 16 17 8 17"/>'),
  veiled: excSvg('<path d="M4 12c2.5-4 5.5-6 8-6s5.5 2 8 6c-2.5 4-5.5 6-8 6s-5.5-2-8-6z"/><circle cx="12" cy="12" r="2.5"/>'),
  delve: excSvg('<path d="M4 19l4-10 4 5 4-8 4 13z"/><circle cx="12" cy="6" r="1.5"/>'),
  implicits: excSvg('<path d="M12 3l2.6 5.6 6.1.7-4.5 4.2 1.2 6L12 16.5 6.6 19.5l1.2-6L3.3 9.3l6.1-.7z"/>'),
  empowered: excSvg('<path d="M13 2L4 14h7l-1 8 9-12h-7l1-8z"/>'),
  experimental: excSvg('<path d="M10.3 3.9L2.6 17a2 2 0 0 0 1.7 3h15.4a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0z"/><path d="M12 9v4M12 17h.01"/>'),
  presentation: excSvg('<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M7 10h10M7 14h6"/>'),
  base: excSvg('<circle cx="12" cy="12" r="8"/><path d="M9 12h6M12 9v6"/>'),
  bosses: excSvg('<path d="M12 3l3 5 5 1-3.5 4 .5 5-5-2.5L7 18l.5-5L4 9l5-1z"/>'),
  special: excSvg('<path d="M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z"/>'),
  sources: excSvg('<rect x="3" y="8" width="18" height="12" rx="2"/><path d="M3 12h18M7 8V6a2 2 0 0 1 2-2h6a2 2 0 0 1 2 2v2"/>')
};

const EXC_STATIC_DEFAULTS = {
  eWrRerolls: { def: 1, unit: '' },
  eWrCutPct: { def: 0, unit: '%' },
  eWrMinIlvl: { def: 68, unit: '' },
  eTwMinIlvl: { def: 80, unit: '' },
  ePrMinIlvl: { def: 1, unit: '' },
  eImpC1: { def: 500, unit: '' },
  eImpC2: { def: 25000, unit: '' },
  eImpC3: { def: 250000, unit: '' },
  eEmpChance: { def: 300, unit: '' },
  eExpChance: { def: 1000, unit: '' },
  eScAffixPct: { def: 0, unit: '%' }
};

function injectExcStaticIcons() {
  document.querySelectorAll('#panelExciting [data-exc-ico]').forEach(el => {
    const key = el.dataset.excIco;
    el.innerHTML = EXC_SVG[key] || EXC_SVG.wellrolled;
  });
}

function syncExcStaticRowStates() {
  const et = EXCT();
  Object.entries(EXC_STATIC_DEFAULTS).forEach(([id, meta]) => {
    const inp = $(id);
    if (!inp) return;
    const v = Number(inp.value);
    const changed = !isNaN(v) && Math.abs(v - meta.def) > 1e-6;
    const row = document.querySelector(`[data-exc-row="${id}"]`);
    if (row) row.classList.toggle('is-changed', changed);
    const rng = document.querySelector(`[data-erange="${id}"]`);
    if (rng && !isNaN(v)) rng.value = inp.value;
    const baseEl = document.querySelector(`[data-ebase="${id}"]`);
    if (baseEl) baseEl.textContent = `${et.baseLbl} ${meta.def}${meta.unit}`;
    const rst = document.querySelector(`[data-ereset="${id}"]`);
    if (rst) {
      rst.hidden = !changed;
      rst.title = et.resetParam;
      rst.setAttribute('aria-label', et.resetParam);
    }
  });

  // Empowered range row (eEmpMin - eEmpMax)
  const minV = Number($('eEmpMin')?.value ?? 15);
  const maxV = Number($('eEmpMax')?.value ?? 75);
  const rangeChanged = Math.abs(minV - 15) > 1e-6 || Math.abs(maxV - 75) > 1e-6;
  const rangeRow = document.querySelector('[data-exc-row="eEmpRange"]');
  if (rangeRow) rangeRow.classList.toggle('is-changed', rangeChanged);
  const rangeBase = document.querySelector('[data-ebase="eEmpRange"]');
  if (rangeBase) rangeBase.textContent = `${et.baseLbl} 15–75%`;
  const rangeRst = document.querySelector('[data-ereset="eEmpRange"]');
  if (rangeRst) {
    rangeRst.hidden = !rangeChanged;
    rangeRst.title = et.resetParam;
    rangeRst.setAttribute('aria-label', et.resetParam);
  }

  // Affix tier window range row (eTwMinTier - eTwMaxTier)
  const twMinRaw = parseInt($('eTwMinTier')?.value ?? '1', 10);
  const twMaxRaw = parseInt($('eTwMaxTier')?.value ?? '3', 10);
  const twMin = Number.isFinite(twMinRaw) ? Math.min(15, Math.max(1, twMinRaw)) : 1;
  const twMax = Number.isFinite(twMaxRaw) ? Math.min(15, Math.max(twMin, twMaxRaw)) : Math.max(twMin, 3);
  const twChanged = twMin !== 1 || twMax !== 3;
  const twRow = document.querySelector('[data-exc-row="eTwTierRange"]');
  if (twRow) twRow.classList.toggle('is-changed', twChanged);
  const twBase = document.querySelector('[data-ebase="eTwTierRange"]');
  if (twBase) twBase.textContent = `${et.baseLbl} T1–T3`;
  const twRst = document.querySelector('[data-ereset="eTwTierRange"]');
  if (twRst) {
    twRst.hidden = !twChanged;
    twRst.title = et.resetParam;
    twRst.setAttribute('aria-label', et.resetParam);
  }
  const twBadge = $('eTwBadge');
  if (twBadge) twBadge.textContent = `T${twMin}–T${twMax}`;
}

function applyLangExciting() {
  const t = T();
  const et = EXCT();
  injectExcStaticIcons();
  excDropRules.translate();

  $('lblExcPageTitle').textContent = t.ePageTitle;
  $('lblExcPageSub').textContent = t.ePageSub;
  $('btnSaveExc').textContent = t.eSave;
  $('btnResetExc').textContent = t.eReset;
  $('eSubWellRolled').textContent = t.eSubWellRolled;
  $('eSubSpecial').textContent = t.eSubSpecial;
  $('eSubExciting').textContent = t.eSubExciting;
  $('eSubScaling').textContent = t.eSubScaling;

  // Sub 1: Well-Rolled
  $('lblWrTitle').textContent = t.eWrTitle;
  $('hlpWrDesc').textContent = t.eWrDesc;
  $('lblWrEnabled').textContent = t.eWrEnabled;
  $('lblWrRerolls').textContent = t.eWrRerolls;
  $('hlpWrRerolls').textContent = t.eWrRerollsHlp;
  $('lblWrCutPct').textContent = t.eWrCutPct;
  $('hlpWrCutPct').textContent = t.eWrCutPctHlp;
  $('lblWrMinIlvl').textContent = t.eWrMinIlvl;
  $('hlpWrMinIlvl').textContent = t.eWrMinIlvlHlp;
  $('lblWrScopeTitle').textContent = et.wrScopeTitle;
  $('hlpWrScopeDesc').textContent = et.wrScopeDesc;
  $('lblExcWrScopeNoteTitle').textContent = et.wrScopeNoteTitle;
  $('hlpExcWrScopeNote').textContent = et.wrScopeNoteBody;
  $('lblWrTargets').textContent = t.eWrTargets;
  $('lblWrEquip').textContent = t.eWrEquip;
  $('lblWrJewels').textContent = t.eWrJewels;
  $('lblWrFlasks').textContent = t.eWrFlasks;
  $('lblWrRarities').textContent = t.eWrRarities;
  $('lblWrMagic').textContent = t.eMagic;
  $('lblWrRare').textContent = t.eRare;

  const perfectLabels = {
    lblPrTitle: et.prTitle, hlpPrDesc: et.prDesc, lblPrEnabled: et.prEnabled, lblPrMinIlvl: et.twMinIlvl,
    lblPrSources: et.twSources, lblPrCurrency: et.prCurrency, lblPrDrops: et.twDrops, lblPrBench: et.prBench,
    lblPrGamble: et.twGamble, lblPrCategories: et.prCategories, lblPrExplicit: et.prExplicit,
    lblPrImplicit: et.prImplicit, lblPrUnique: et.prUnique, lblPrDefence: et.prDefence, hlpPrNote: et.prNote,
  };
  for (const [id, value] of Object.entries(perfectLabels)) $(id).textContent = value;

  // Sub 1: Affix Tier Window
  $('lblTwTitle').textContent = et.twTitle;
  $('hlpTwDesc').textContent = et.twDesc;
  $('lblTwEnabled').textContent = et.twEnabled;
  $('lblTwMinIlvl').textContent = et.twMinIlvl;
  $('hlpTwMinIlvl').textContent = et.twMinIlvlHlp;
  $('lblTwTierRange').textContent = et.twTierRange;
  $('hlpTwTierRange').textContent = et.twTierRangeHlp;
  $('lblTwSources').textContent = et.twSources;
  $('lblTwDrops').textContent = et.twDrops;
  $('lblTwCrafting').textContent = et.twCrafting;
  $('lblTwGamble').textContent = et.twGamble;
  $('lblTwNoteTitle').textContent = et.twNoteTitle;
  $('hlpTwNoteBody').textContent = et.twNoteBody;

  // Sub 3: Exciting Items
  $('lblEImpTitle').textContent = t.eImpTitle;
  $('hlpEImpDesc').textContent = t.eImpDesc;
  $('lblEImpEnabled').textContent = t.eImpEnabled;
  $('lblEImpC1').textContent = t.eImpC1;
  $('lblEImpC2').textContent = t.eImpC2;
  $('lblEImpC3').textContent = t.eImpC3;
  $('lblEImpMode').textContent = t.eImpMode;
  $('optImpThematic').textContent = t.eImpThematic;
  $('optImpSanity').textContent = t.eImpSanity;
  $('optImpWild').textContent = t.eImpWild;
  $('lblEImpRarities').textContent = t.eWrRarities;
  $('lblEImpMag').textContent = t.eMagic;
  $('lblEImpRar').textContent = t.eRare;
  $('lblEImpUniq').textContent = t.eUnique;
  $('lblEImpWeights').textContent = t.eImpWeights;
  $('hlpEImpWeights').textContent = t.eImpWeightsHlp;
  $('lblEBlacklist').textContent = t.eBlacklist;
  $('btnAddBlacklist').textContent = t.eAddBl;

  $('lblEEmpTitle').textContent = t.eEmpTitle;
  $('hlpEEmpDesc').textContent = t.eEmpDesc;
  $('lblEEmpEnabled').textContent = t.eEmpEnabled;
  $('lblEEmpChance').textContent = t.eEmpChance;
  $('lblEEmpRange').textContent = t.eEmpRange;
  $('lblEEmpRarities').textContent = t.eWrRarities;
  $('lblEEmpMag').textContent = t.eMagic;
  $('lblEEmpRar').textContent = t.eRare;
  $('lblEEmpUniq').textContent = t.eUnique;

  $('lblEExpTitle').textContent = t.eExpTitle;
  $('hlpEExpDesc').textContent = t.eExpDesc;
  $('lblEExpEnabled').textContent = t.eExpEnabled;
  $('lblEExpChance').textContent = t.eEmpChance;
  $('lblEExpRarities').textContent = t.eWrRarities;
  $('lblEExpMag').textContent = t.eMagic;
  $('lblEExpRar').textContent = t.eRare;
  $('lblEExpUniq').textContent = t.eUnique;
  $('lblEExpInf').textContent = t.eExpInf;
  $('hlpEExpInf').textContent = t.eExpInfHlp;

  $('lblEPresTitle').textContent = t.ePresTitle;
  $('lblEMarkSynth').textContent = t.eMarkSynth;
  $('hlpEMarkSynth').textContent = t.eMarkSynthHlp;
  $('lblEAnnounce').textContent = t.eAnnounce;
  $('hlpEAnnounce').textContent = t.eAnnounceHlp;
  $('lblEFilterTitle').textContent = t.eFilterTitle;
  $('btnCopyFilterRule').textContent = t.eCopyFilter;
  syncExcitingFilterRule();

  // Sub 4: Scaling
  $('lblEScCalcTitle').textContent = t.eScCalcTitle;
  $('lblEScMonTitle').textContent = t.eScMonTitle;
  $('hlpEScMon').textContent = t.eScMonHlp;
  $('lblEScSrcTitle').textContent = t.eScSrcTitle;
  $('lblEScAffixPct').textContent = t.eScAffixPct;
  $('hlpEScAffixPct').textContent = t.eScAffixHlp;
  $('lblEScWrScale').textContent = t.eScWrScale;
  $('hlpEScWrScale').textContent = t.eScWrScaleHlp;

  syncExcStaticRowStates();

  if (excitingLoaded) {
    renderExcSpecialGrid();
    renderExcBlacklist();
    renderExcScalingTable();
    renderExcSourceMults();
    renderExcCalculator();
    syncExcitingDisabledStates();
  }
}

function setExcCardEnabled(cardEl, toggleEl) {
  if (!cardEl || !toggleEl) return;
  const enabled = !!toggleEl.checked;
  cardEl.classList.toggle('exc-is-off', !enabled);
  cardEl.querySelectorAll('input, select, button').forEach(ctrl => {
    if (ctrl !== toggleEl) ctrl.disabled = !enabled;
  });
}

function syncExcitingDisabledStates() {
  excDropRules.sync();
  const wrToggle = $('eWrEnabled');
  setExcCardEnabled($('excCardWr'), wrToggle);
  setExcCardEnabled($('excCardWrScope'), wrToggle);
  setExcCardEnabled($('excCardTierWindow'), $('eTwEnabled'));
  setExcCardEnabled($('excCardPerfect'), $('ePrEnabled'));
  setExcCardEnabled($('excCardImp'), $('eImpEnabled'));
  setExcCardEnabled($('excCardEmp'), $('eEmpEnabled'));
  setExcCardEnabled($('excCardExp'), $('eExpEnabled'));
  const grid = $('excSpecialGrid');
  if (grid) {
    grid.querySelectorAll('[data-spec-card]').forEach(card => {
      setExcCardEnabled(card, card.querySelector('[data-sf="enabled"]'));
    });
  }
}

async function loadExciting() {
  const acceptLoad = studioSaves.read('btnSaveExc');
  const res = await apiRequest('/api/exciting/config');
  if (!acceptLoad()) return false;
  if (!res.ok) return;
  const data = res.data;
  excDropRules.conflict(data.external);
  excitingConfig = data.config || {};
  excitingLoaded = true;
  fillExcitingInputs(excitingConfig);
  studioNav.baseline('exciting');
}

function fillExcitingInputs(cfg) {
  excDropRules.fill(cfg);
  const wr = cfg.wellRolled || {};
  $('eWrEnabled').checked = !!wr.enabled;
  $('eWrRerolls').value = wr.rerollCount ?? 1;
  $('eWrCutPct').value = wr.cutBottomTiersPct ?? 0;
  $('eWrMinIlvl').value = wr.minItemLevel ?? 68;
  $('eWrEquip').checked = wr.applyEquipment !== false;
  $('eWrJewels').checked = wr.applyJewels !== false;
  $('eWrFlasks').checked = !!wr.applyFlasks;
  $('eWrMagic').checked = !!wr.applyMagic;
  $('eWrRare').checked = wr.applyRare !== false;

  const tw = cfg.affixTierWindow || {};
  $('eTwEnabled').checked = !!tw.enabled;
  $('eTwMinIlvl').value = tw.minItemLevel ?? 80;
  $('eTwMinTier').value = tw.minTier ?? 1;
  $('eTwMaxTier').value = tw.maxTier ?? 3;
  $('eTwDrops').checked = tw.applyToDrops !== false;
  $('eTwCrafting').checked = tw.applyToCrafting !== false;
  $('eTwGamble').checked = tw.applyToGamble !== false;
  const pr = cfg.perfectRolls || {};
  $('ePrEnabled').checked = !!pr.enabled;
  $('ePrMinIlvl').value = pr.minItemLevel ?? 1;
  $('ePrCurrency').checked = pr.applyToCurrencyCrafting !== false;
  $('ePrDrops').checked = pr.applyToGroundDrops !== false;
  $('ePrBench').checked = pr.applyToCraftingBench !== false;
  $('ePrGamble').checked = pr.applyToGamble !== false;
  $('ePrExplicit').checked = pr.perfectExplicitMods !== false;
  $('ePrImplicit').checked = pr.perfectImplicitMods !== false;
  $('ePrUnique').checked = !!pr.perfectUniqueRolls;
  $('ePrDefence').checked = !!pr.maxBaseDefencePercentile;

  const imp = cfg.implicits || {};
  $('eImpEnabled').checked = !!imp.enabled;
  $('eImpC1').value = imp.chanceOne ?? 500;
  $('eImpC2').value = imp.chanceTwo ?? 25000;
  $('eImpC3').value = imp.chanceThree ?? 250000;
  $('eImpMode').value = imp.mode || 'thematic';
  $('eImpRarWeights').checked = imp.rarityWeights !== false;
  $('eImpMagic').checked = imp.allowMagic !== false;
  $('eImpRare').checked = imp.allowRare !== false;
  $('eImpUnique').checked = imp.allowUnique !== false;
  excitingBlacklist = [...(imp.blacklist || [])];

  const emp = cfg.empowered || {};
  $('eEmpEnabled').checked = !!emp.enabled;
  $('eEmpChance').value = emp.chanceOneIn ?? 300;
  $('eEmpMin').value = emp.minPct ?? 15;
  $('eEmpMax').value = emp.maxPct ?? 75;
  $('eEmpMagic').checked = emp.allowMagic !== false;
  $('eEmpRare').checked = emp.allowRare !== false;
  $('eEmpUnique').checked = emp.allowUnique !== false;

  const ext = cfg.extraFractured || {};
  $('eExpEnabled').checked = !!ext.enabled;
  $('eExpChance').value = ext.chanceOneIn ?? 1000;
  $('eExpMagic').checked = ext.allowMagic !== false;
  $('eExpRare').checked = ext.allowRare !== false;
  $('eExpUnique').checked = ext.allowUnique !== false;
  $('eExpInfluenced').checked = ext.influencedMods !== false;

  const pres = cfg.presentation || {};
  $('eMarkSynth').checked = pres.markSynthesised !== false;
  syncExcitingFilterRule();
  $('eAnnounceChat').checked = pres.announceChat !== false;

  const sc = cfg.scaling || {};
  $('eScAffixPct').value = sc.rareAffixBonusPct ?? 0;
  $('eScWrScale').checked = sc.scaleWellRolledWithDifficulty !== false;

  syncExcStaticRowStates();
  renderExcSpecialGrid();
  renderExcBlacklist();
  renderExcScalingTable();
  renderExcSourceMults();
  renderExcCalculator();
  syncExcitingDisabledStates();
}

function renderExcSpecialGrid() {
  const t = T();
  const et = EXCT();
  const sm = (excitingConfig && excitingConfig.specialMods) || {};
  const specs = [
    { key: 'fractured', title: t.eSpecFrac, help: t.eSpecFracHlp, data: sm.fractured || {}, hasCount: true },
    { key: 'alva', title: t.eSpecAlva, help: t.eSpecAlvaHlp, data: sm.alva || {}, hasCount: false },
    { key: 'veiled', title: t.eSpecVeiled, help: t.eSpecVeiledHlp, data: sm.veiled || {}, hasCount: false },
    { key: 'delve', title: t.eSpecDelve, help: t.eSpecDelveHlp, data: sm.delve || {}, hasCount: false }
  ];

  const el = $('excSpecialGrid');
  el.innerHTML = specs.map(s => {
    const d = s.data;
    const idPfx = `eSpec_${s.key}`;
    const chVal = d.chanceOneIn ?? 100;
    const ilvlVal = d.minItemLevel ?? 68;
    const cntVal = d.count ?? 1;
    const chChanged = Math.abs(chVal - 100) > 1e-6;
    const ilvlChanged = Math.abs(ilvlVal - 68) > 1e-6;
    const cntChanged = Math.abs(cntVal - 1) > 1e-6;
    return `<div class="card loot-card exc-spec-card" data-spec-card="${s.key}">
      <div class="loot-card-heading">
        <div class="loot-card-head-main">
          <span class="loot-group-ico" aria-hidden="true">${EXC_SVG[s.key] || EXC_SVG.fractured}</span>
          <div>
            <h3>${esc(s.title)}</h3>
            <div class="loot-rule-hint" title="${esc(s.help)}">${esc(s.help)}</div>
          </div>
        </div>
        <label class="chk-label loot-hdr-toggle">
          <input type="checkbox" class="bs-toggle" id="${idPfx}_enabled" data-sp="${s.key}" data-sf="enabled" ${d.enabled ? 'checked' : ''}>
          <span>${esc(t.eSpecOn)}</span>
        </label>
      </div>
      <div class="loot-param-list exc-spec-body">
        <div class="exc-param-row ${chChanged ? 'is-changed' : ''}" data-spec-row="chance">
          <div class="loot-param-info"><label for="${idPfx}_chance" class="loot-param-lbl">${esc(t.eSpecChance)}</label></div>
          <div class="exc-param-ctrl exc-ctrl-noslider">
            <input type="number" class="input-sm exc-num-wide" min="1" max="1000000" id="${idPfx}_chance" data-sp="${s.key}" data-sf="chanceOneIn" data-def="100" value="${chVal}">
            <span class="loot-param-unit">1/N</span>
            <span class="loot-param-base">${esc(et.baseLbl)} 100</span>
            <button type="button" class="btn sm loot-row-reset" data-spec-reset="${idPfx}_chance" title="${esc(et.resetParam)}" ${chChanged ? '' : 'hidden'}>↺</button>
          </div>
        </div>
        <div class="exc-param-row ${ilvlChanged ? 'is-changed' : ''}" data-spec-row="ilvl">
          <div class="loot-param-info"><label for="${idPfx}_ilvl" class="loot-param-lbl">${esc(t.eSpecIlvl)}</label></div>
          <div class="exc-param-ctrl">
            <input type="range" class="lg-slider" min="1" max="100" step="1" data-spec-range="${idPfx}_ilvl" value="${ilvlVal}">
            <input type="number" class="input-sm exc-num" min="1" max="100" id="${idPfx}_ilvl" data-sp="${s.key}" data-sf="minItemLevel" data-def="68" value="${ilvlVal}">
            <span class="loot-param-unit">ilvl</span>
            <span class="loot-param-base">${esc(et.baseLbl)} 68</span>
            <button type="button" class="btn sm loot-row-reset" data-spec-reset="${idPfx}_ilvl" title="${esc(et.resetParam)}" ${ilvlChanged ? '' : 'hidden'}>↺</button>
          </div>
        </div>
        ${s.hasCount ? `<div class="exc-param-row ${cntChanged ? 'is-changed' : ''}" data-spec-row="count">
          <div class="loot-param-info"><label for="${idPfx}_count" class="loot-param-lbl">${esc(t.eSpecCount)}</label></div>
          <div class="exc-param-ctrl exc-ctrl-noslider">
            <input type="number" class="input-sm exc-num" min="1" max="2" id="${idPfx}_count" data-sp="${s.key}" data-sf="count" data-def="1" value="${cntVal}">
            <span class="loot-param-unit">×</span>
            <span class="loot-param-base">${esc(et.baseLbl)} 1</span>
            <button type="button" class="btn sm loot-row-reset" data-spec-reset="${idPfx}_count" title="${esc(et.resetParam)}" ${cntChanged ? '' : 'hidden'}>↺</button>
          </div>
        </div>` : ''}
        <div class="exc-param-row exc-param-checks">
          <div class="loot-param-info"><span class="loot-param-lbl">${esc(t.eWrRarities)}</span></div>
          <div class="exc-chk-group">
            <label class="chk-label"><input type="checkbox" id="${idPfx}_magic" data-sp="${s.key}" data-sf="allowMagic" ${d.allowMagic ? 'checked' : ''}><span>${esc(t.eMagic)}</span></label>
            <label class="chk-label"><input type="checkbox" id="${idPfx}_rare" data-sp="${s.key}" data-sf="allowRare" ${d.allowRare !== false ? 'checked' : ''}><span>${esc(t.eRare)}</span></label>
          </div>
        </div>
      </div>
    </div>`;
  }).join('');

  el.querySelectorAll('input[type="number"]').forEach(inp => {
    const syncRow = () => {
      const def = Number(inp.dataset.def);
      const changed = !isNaN(inp.valueAsNumber) && Math.abs(inp.valueAsNumber - def) > 1e-6;
      inp.closest('.exc-param-row')?.classList.toggle('is-changed', changed);
      const rst = el.querySelector(`[data-spec-reset="${CSS.escape(inp.id)}"]`);
      if (rst) rst.hidden = !changed;
      const rng = el.querySelector(`[data-spec-range="${CSS.escape(inp.id)}"]`);
      if (rng && !isNaN(inp.valueAsNumber)) rng.value = inp.value;
    };
    inp.addEventListener('input', () => { syncRow(); renderExcCalculator(); });
    inp.addEventListener('change', () => { syncRow(); renderExcCalculator(); });
  });

  el.querySelectorAll('[data-spec-range]').forEach(rng => {
    rng.addEventListener('input', () => {
      const inp = $(rng.dataset.specRange);
      if (!inp) return;
      inp.value = rng.value;
      inp.dispatchEvent(new Event('input'));
    });
  });

  el.querySelectorAll('[data-spec-reset]').forEach(btn => {
    btn.onclick = () => {
      const inp = $(btn.dataset.specReset);
      if (!inp) return;
      inp.value = inp.dataset.def;
      inp.dispatchEvent(new Event('input'));
    };
  });

  el.querySelectorAll('input[data-sf="enabled"], input[type="checkbox"]').forEach(chk => {
    chk.addEventListener('change', () => {
      if (chk.dataset.sf === 'enabled') syncExcitingDisabledStates();
      renderExcCalculator();
    });
  });
  syncExcitingDisabledStates();
}

function renderExcBlacklist() {
  const el = $('eBlacklistChips');
  if (excitingBlacklist.length === 0) {
    el.innerHTML = `<span class="loot-danger-empty">—</span>`;
    return;
  }
  el.innerHTML = excitingBlacklist.map((item, i) => `
    <span class="danger-chip">
      <span>${esc(item)}</span>
      <button type="button" data-del-bl="${i}">×</button>
    </span>`).join('');
  el.querySelectorAll('[data-del-bl]').forEach(btn => {
    btn.onclick = () => {
      excitingBlacklist.splice(parseInt(btn.dataset.delBl, 10), 1);
      renderExcBlacklist();
    };
  });
  syncExcitingDisabledStates();
}

function updateExcScalingGroupHeader(grpId) {
  const card = document.querySelector(`[data-exc-grp-card="${grpId}"]`);
  if (!card) return;
  const et = EXCT();
  const modRows = card.querySelectorAll('.exc-param-row.is-changed').length;
  card.classList.toggle('is-changed', modRows > 0);
  const btn = card.querySelector(`[data-exc-grp-reset="${grpId}"]`);
  if (btn) {
    btn.disabled = modRows === 0;
    btn.textContent = modRows > 0 ? `${et.editsN(modRows)} · ${et.baseBtn}` : et.baseBtn;
  }
}

function renderExcScalingTable() {
  const t = T();
  const et = EXCT();
  const map = (excitingConfig && excitingConfig.scaling && excitingConfig.scaling.monsterMultipliers) || {};
  const body = $('excScalingBody');
  const left = $('excScalingLeft');
  const bossSlot = $('excScalingBossSlot');

  const renderGroup = grp => {
    const rowsHtml = grp.keys.map(key => {
      const val = map[key] ?? 1.0;
      const isMod = Math.abs(val - 1.0) > 1e-6;
      const label = t[PROFILE_LABEL_MAP[key]] || key;
      return `<div class="exc-param-row ${isMod ? 'is-changed' : ''}" data-esc-row="${esc(key)}">
        <div class="loot-param-info">
          <label for="eScM_${esc(key)}" class="loot-param-lbl">${esc(label)}</label>
        </div>
        <div class="exc-param-ctrl">
          <input type="range" class="lg-slider" min="0" max="10" step="0.1" data-esc-range="${esc(key)}" value="${Math.min(10, val)}" aria-label="${esc(label)}">
          <input type="number" class="input-sm exc-num" step="0.001" min="0" max="100" id="eScM_${esc(key)}" data-esc-m="${esc(key)}" value="${val}">
          <span class="loot-param-unit">×</span>
          <span class="loot-param-base">${esc(et.baseLbl)} 1</span>
          <button type="button" class="btn sm loot-row-reset" data-esc-reset="${esc(key)}" title="${esc(et.resetParam)}" aria-label="${esc(et.resetParam + ' · ' + label)}" ${isMod ? '' : 'hidden'}>↺</button>
        </div>
      </div>`;
    }).join('');

    return `<div class="card loot-card" data-exc-grp-card="${grp.id}">
      <div class="loot-card-heading">
        <div class="loot-card-head-main">
          <span class="loot-group-ico" aria-hidden="true">${EXC_SVG[grp.icon] || EXC_SVG.base}</span>
          <h3>${esc(t[grp.titleKey])}</h3>
        </div>
        <button type="button" class="btn sm loot-card-base-btn" data-exc-grp-reset="${grp.id}" disabled>${esc(et.baseBtn)}</button>
      </div>
      <div class="loot-param-list">${rowsHtml}</div>
    </div>`;
  };

  left.innerHTML = PROFILE_GROUPS.filter(g => g.id !== 'bosses').map(renderGroup).join('');
  bossSlot.innerHTML = PROFILE_GROUPS.filter(g => g.id === 'bosses').map(renderGroup).join('');

  PROFILE_GROUPS.forEach(grp => updateExcScalingGroupHeader(grp.id));

  body.querySelectorAll('input[data-esc-m]').forEach(inp => {
    inp.oninput = () => {
      const key = inp.dataset.escM;
      const isMod = !isNaN(inp.valueAsNumber) && Math.abs(inp.valueAsNumber - 1) > 1e-6;
      const row = body.querySelector(`[data-esc-row="${CSS.escape(key)}"]`);
      if (row) row.classList.toggle('is-changed', isMod);
      const resetBtn = body.querySelector(`[data-esc-reset="${CSS.escape(key)}"]`);
      if (resetBtn) resetBtn.hidden = !isMod;
      const rng = body.querySelector(`[data-esc-range="${CSS.escape(key)}"]`);
      if (rng && !isNaN(inp.valueAsNumber)) rng.value = Math.min(10, Math.max(0, inp.valueAsNumber));
      const grp = PROFILE_GROUPS.find(g => g.keys.includes(key));
      if (grp) updateExcScalingGroupHeader(grp.id);
      renderExcCalculator();
    };
  });

  body.querySelectorAll('[data-esc-range]').forEach(rng => {
    rng.oninput = () => {
      const key = rng.dataset.escRange;
      const inp = body.querySelector(`input[data-esc-m="${CSS.escape(key)}"]`);
      if (inp) { inp.value = rng.value; inp.dispatchEvent(new Event('input')); }
    };
  });

  body.querySelectorAll('[data-esc-reset]').forEach(btn => {
    btn.onclick = () => {
      const key = btn.dataset.escReset;
      const inp = body.querySelector(`input[data-esc-m="${CSS.escape(key)}"]`);
      if (inp) { inp.value = '1'; inp.dispatchEvent(new Event('input')); }
    };
  });

  body.querySelectorAll('[data-exc-grp-reset]').forEach(btn => {
    btn.onclick = () => {
      const grp = PROFILE_GROUPS.find(g => g.id === btn.dataset.excGrpReset);
      if (!grp) return;
      grp.keys.forEach(k => {
        const inp = body.querySelector(`input[data-esc-m="${CSS.escape(k)}"]`);
        if (inp) { inp.value = '1'; inp.dispatchEvent(new Event('input')); }
      });
    };
  });
}

function buildExcSourceRowHtml(id, label, val, defVal) {
  const et = EXCT();
  const isMod = Math.abs(val - defVal) > 1e-6;
  const clamped = Math.max(0, Math.min(5, Number.isFinite(Number(val)) ? Number(val) : defVal));
  return `<div class="exc-param-row ${isMod ? 'is-changed' : ''}" id="fld_${id}">
    <div class="loot-param-info">
      <label for="${id}" class="loot-param-lbl">${esc(label)}</label>
    </div>
    <div class="exc-param-ctrl">
      <input type="range" class="lg-slider" data-esrc-range="${id}" min="0" max="5" step="0.1" value="${clamped}" aria-label="${esc(label)}">
      <input type="number" step="0.001" min="0" max="100" id="${id}" data-def="${defVal}" value="${val}" class="input-sm exc-num">
      <span class="loot-param-unit">×</span>
      <span class="loot-param-base">${esc(et.baseLbl)} ${defVal}×</span>
      <button type="button" class="btn sm loot-row-reset" data-erow-reset="${id}" title="${esc(et.resetParam)}" ${isMod ? '' : 'hidden'}>↺</button>
    </div>
  </div>`;
}

function renderExcSourceMults() {
  const t = T();
  const sc = (excitingConfig && excitingConfig.scaling) || {};
  const el = $('excSourceMultGrid');
  el.innerHTML = [
    buildExcSourceRowHtml('eScChest', t.eScChest, sc.chestMultiplier ?? 1, 1),
    buildExcSourceRowHtml('eScStrongbox', t.eScStrongbox, sc.strongboxMultiplier ?? 1.5, 1.5),
    buildExcSourceRowHtml('eScLeague', t.eScLeague, sc.leagueDropMultiplier ?? 1.25, 1.25)
  ].join('');

  el.querySelectorAll('input[type="number"]').forEach(inp => {
    const sync = () => {
      const v = Number(inp.value);
      const def = Number(inp.dataset.def ?? 1);
      const isMod = !isNaN(v) && Math.abs(v - def) > 1e-6;
      const fld = $('fld_' + inp.id);
      if (fld) fld.classList.toggle('is-changed', isMod);
      const rst = el.querySelector(`[data-erow-reset="${CSS.escape(inp.id)}"]`);
      if (rst) rst.hidden = !isMod;
      const rng = el.querySelector(`[data-esrc-range="${CSS.escape(inp.id)}"]`);
      if (rng && !isNaN(v)) rng.value = String(Math.max(0, Math.min(5, v)));
      renderExcCalculator();
    };
    inp.addEventListener('input', sync);
  });
  el.querySelectorAll('[data-esrc-range]').forEach(rng => {
    rng.oninput = () => {
      const inp = $(rng.dataset.esrcRange);
      if (!inp) return;
      inp.value = rng.value;
      inp.dispatchEvent(new Event('input'));
    };
  });
  el.querySelectorAll('[data-erow-reset]').forEach(btn => {
    btn.onclick = () => {
      const inp = $(btn.dataset.erowReset);
      if (!inp) return;
      inp.value = inp.dataset.def ?? '1';
      inp.dispatchEvent(new Event('input'));
    };
  });
}

function renderExcCalculator() {
  if (!excitingLoaded) return;
  const t = T();
  const cfg = collectExcitingConfig();
  const map = cfg.scaling.monsterMultipliers || {};
  const mVal = k => map[k] ?? 1.0;
  const affPct = cfg.scaling.rareAffixBonusPct || 0;

  const multNormal = mVal('normal');
  const multRare4 = mVal('rare') * (1 + 4 * (affPct / 100));
  const multMapBoss = mVal('unique') * mVal('map_boss');
  const multUber = mVal('unique') * mVal('uber_boss');

  const fmtChance = (oneInN, mult) => {
    if (!oneInN || mult <= 0) return '—';
    const eff = Math.max(1, Math.round(oneInN / mult));
    const pct = Math.min(100, (mult / oneInN) * 100);
    return `1/${eff} (${pct >= 1 ? pct.toFixed(1) : pct.toFixed(2)}%)`;
  };

  const scenarios = [
    { title: t.lCalcNormal, tone: 'is-normal', mult: multNormal },
    { title: t.lCalcRare4, tone: 'is-rare', mult: multRare4 },
    { title: t.lCalcMapBoss, tone: 'is-boss', mult: multMapBoss },
    { title: t.lCalcUber, tone: 'is-uber', mult: multUber }
  ];

  $('excCalcGrid').innerHTML = scenarios.map(s => {
    const cls = s.mult > 1.001 ? 'boosted' : (s.mult < 0.999 ? 'nerfed' : '');
    const fracOn = cfg.specialMods.fractured.enabled;
    const impOn = cfg.implicits.enabled;
    const empOn = cfg.empowered.enabled;
    const fracTxt = fracOn ? fmtChance(cfg.specialMods.fractured.chanceOneIn, s.mult) : t.eOff;
    const impTxt = impOn ? fmtChance(cfg.implicits.chanceOne, s.mult) : t.eOff;
    const empTxt = empOn ? fmtChance(cfg.empowered.chanceOneIn, s.mult) : t.eOff;
    return `<div class="loot-live-col ${s.tone}">
      <div class="loot-live-col-hdr">
        <span class="loot-live-dot" aria-hidden="true"></span>
        <h4>${esc(s.title)}</h4>
        <strong class="val ${cls}">×${s.mult.toFixed(2)}</strong>
      </div>
      <div class="exc-calc-lines">
        <div class="exc-calc-line"><span>${esc(t.eCalcFrac)}</span><strong class="exc-calc-val ${fracOn ? '' : 'is-off'}">${esc(fracTxt)}</strong></div>
        <div class="exc-calc-line"><span>${esc(t.eCalcImp)}</span><strong class="exc-calc-val ${impOn ? '' : 'is-off'}">${esc(impTxt)}</strong></div>
        <div class="exc-calc-line"><span>${esc(t.eCalcEmp)}</span><strong class="exc-calc-val ${empOn ? '' : 'is-off'}">${esc(empTxt)}</strong></div>
      </div>
    </div>`;
  }).join('');
}

function collectExcitingConfig() {
  const numOr = (id, def) => { const v = Number($(id)?.value); return isNaN(v) ? def : v; };
  const intOr = (id, def) => { const v = parseInt($(id)?.value, 10); return isNaN(v) ? def : v; };

  const readSpec = key => {
    const q = f => $('excSpecialGrid').querySelector(`[data-sp="${key}"][data-sf="${f}"]`);
    return {
      enabled: !!q('enabled')?.checked,
      chanceOneIn: parseInt(q('chanceOneIn')?.value, 10) || 100,
      minItemLevel: parseInt(q('minItemLevel')?.value, 10) || 68,
      allowMagic: !!q('allowMagic')?.checked,
      allowRare: !!q('allowRare')?.checked,
      count: parseInt(q('count')?.value, 10) || 1
    };
  };

  const monsterMultipliers = {};
  $('excScalingBody').querySelectorAll('input[data-esc-m]').forEach(inp => {
    const v = Number(inp.value);
    if (!isNaN(v)) monsterMultipliers[inp.dataset.escM] = v;
  });

  return {
    ...excDropRules.collect(),
    wellRolled: {
      enabled: $('eWrEnabled').checked,
      minItemLevel: intOr('eWrMinIlvl', 68),
      applyEquipment: $('eWrEquip').checked,
      applyJewels: $('eWrJewels').checked,
      applyFlasks: $('eWrFlasks').checked,
      applyMagic: $('eWrMagic').checked,
      applyRare: $('eWrRare').checked,
      rerollCount: intOr('eWrRerolls', 1),
      cutBottomTiersPct: intOr('eWrCutPct', 0)
    },
    perfectRolls: {
      enabled: $('ePrEnabled').checked,
      minItemLevel: Math.min(100, Math.max(1, intOr('ePrMinIlvl', 1))),
      applyToCurrencyCrafting: $('ePrCurrency').checked,
      applyToGroundDrops: $('ePrDrops').checked,
      applyToCraftingBench: $('ePrBench').checked,
      applyToGamble: $('ePrGamble').checked,
      perfectExplicitMods: $('ePrExplicit').checked,
      perfectImplicitMods: $('ePrImplicit').checked,
      perfectUniqueRolls: $('ePrUnique').checked,
      maxBaseDefencePercentile: $('ePrDefence').checked,
    },
    affixTierWindow: (() => {
      const minTier = Math.min(15, Math.max(1, intOr('eTwMinTier', 1)));
      const maxTier = Math.min(15, Math.max(minTier, intOr('eTwMaxTier', 3)));
      return {
        enabled: $('eTwEnabled').checked,
        minItemLevel: Math.min(100, Math.max(1, intOr('eTwMinIlvl', 80))),
        minTier,
        maxTier,
        applyToDrops: $('eTwDrops').checked,
        applyToCrafting: $('eTwCrafting').checked,
        applyToGamble: $('eTwGamble').checked
      };
    })(),
    specialMods: {
      fractured: readSpec('fractured'),
      alva: readSpec('alva'),
      veiled: readSpec('veiled'),
      delve: readSpec('delve')
    },
    implicits: {
      enabled: $('eImpEnabled').checked,
      chanceOne: intOr('eImpC1', 500),
      chanceTwo: intOr('eImpC2', 25000),
      chanceThree: intOr('eImpC3', 250000),
      mode: $('eImpMode').value || 'thematic',
      rarityWeights: $('eImpRarWeights').checked,
      allowMagic: $('eImpMagic').checked,
      allowRare: $('eImpRare').checked,
      allowUnique: $('eImpUnique').checked,
      blacklist: [...excitingBlacklist]
    },
    empowered: {
      enabled: $('eEmpEnabled').checked,
      chanceOneIn: intOr('eEmpChance', 300),
      minPct: intOr('eEmpMin', 15),
      maxPct: intOr('eEmpMax', 75),
      allowMagic: $('eEmpMagic').checked,
      allowRare: $('eEmpRare').checked,
      allowUnique: $('eEmpUnique').checked
    },
    extraFractured: {
      enabled: $('eExpEnabled').checked,
      chanceOneIn: intOr('eExpChance', 1000),
      allowMagic: $('eExpMagic').checked,
      allowRare: $('eExpRare').checked,
      allowUnique: $('eExpUnique').checked,
      influencedMods: $('eExpInfluenced').checked
    },
    presentation: {
      markSynthesised: $('eMarkSynth').checked,
      announceChat: $('eAnnounceChat').checked
    },
    scaling: {
      monsterMultipliers,
      rareAffixBonusPct: numOr('eScAffixPct', 0),
      chestMultiplier: numOr('eScChest', 1),
      strongboxMultiplier: numOr('eScStrongbox', 1.5),
      leagueDropMultiplier: numOr('eScLeague', 1.25),
      scaleWellRolledWithDifficulty: $('eScWrScale').checked
    }
  };
}

function focusExcitingChange(target) {
  const [group, key, field] = String(target || '').split('.');
  if (excDropRules.focus(group, key)) return;
  const suffix = {
    RerollCount: 'Rerolls', CutBottomTiersPct: 'CutPct', MinItemLevel: 'MinIlvl',
    ApplyEquipment: 'Equip', ApplyJewels: 'Jewels', ApplyFlasks: 'Flasks', ApplyMagic: 'Magic', ApplyRare: 'Rare',
    ApplyToDrops: 'Drops', ApplyToCrafting: 'Crafting', ApplyToGamble: 'Gamble', ApplyToGroundDrops: 'Drops',
    ApplyToCurrencyCrafting: 'Currency', ApplyToCraftingBench: 'Bench', PerfectExplicitMods: 'Explicit',
    PerfectImplicitMods: 'Implicit', PerfectUniqueRolls: 'Unique', MaxBaseDefencePercentile: 'Defence',
    ChanceOne: 'C1', ChanceTwo: 'C2', ChanceThree: 'C3', RarityWeights: 'RarWeights',
    ChanceOneIn: 'Chance', AllowMagic: 'Magic', AllowRare: 'Rare', AllowUnique: 'Unique', InfluencedMods: 'Influenced',
    MinPct: 'Min', MaxPct: 'Max', MarkSynthesised: 'MarkSynth', AnnounceChat: 'AnnounceChat',
    RareAffixBonusPct: 'AffixPct', ScaleWellRolledWithDifficulty: 'WrScale', ChestMultiplier: 'Chest',
    StrongboxMultiplier: 'Strongbox', LeagueDropMultiplier: 'League',
  };
  const [cardId, prefix] = ({
    WellRolled: ['excCardWr', 'eWr'], AffixTierWindow: ['excCardTierWindow', 'eTw'],
    PerfectRolls: ['excCardPerfect', 'ePr'], Implicits: ['excCardImp', 'eImp'],
    Empowered: ['excCardEmp', 'eEmp'], ExtraFractured: ['excCardExp', 'eExp'],
    Presentation: ['excCardPres', 'e'], Scaling: ['excSubScaling', 'eSc'],
    SpecialMods: ['excSpecialGrid', 'eSpec_']
  })[group] || ['excCardWr', 'eWr'];
  let card = $(cardId);
  let control = key ? $(prefix + (suffix[key] || key)) : null;
  if (group === 'SpecialMods' && key) {
    card = card?.querySelector('[data-spec-card="' + CSS.escape(key.toLowerCase()) + '"]') || card;
    control = [...(card?.querySelectorAll('[data-sf]') || [])].find(e => e.dataset.sf.toLowerCase() === field?.toLowerCase());
  }
  if (group === 'Scaling' && key === 'MonsterMultipliers') control = $('eScM_' + field);
  if (control?.getClientRects().length) {
    control.focus({ preventScroll: true });
    card = control.closest('.card') || control;
  }
  highlightTargetElement(card);
}

function switchExcSub(sub, resetScroll = false, opts = {}) {
  const valid = document.querySelector(`[data-esub="${CSS.escape(String(sub || ''))}"]`) ? sub : 'wellrolled';
  if (opts.persist !== false && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', 'exciting', valid);
  document.querySelectorAll('[data-esub]').forEach(b => b.classList.toggle('active', b.dataset.esub === valid));
  $('excSubWellRolled').classList.toggle('hidden', valid !== 'wellrolled');
  $('excSubSpecial').classList.toggle('hidden', valid !== 'special');
  $('excSubExciting').classList.toggle('hidden', valid !== 'exciting');
  $('excSubScaling').classList.toggle('hidden', valid !== 'scaling');
  if (!opts.skipLoad && studioNav.currentView() === 'exciting') window.bsPolish?.activate('exciting');
  if (resetScroll) {
    studioNav.positions.set('exciting', 0);
    (window.bsViewport || window).scrollTo({ top: 0, behavior: 'auto' });
  }
}

function wireExcitingEvents() {
  excDropRules.mount();
  injectExcStaticIcons();
  document.querySelectorAll('[data-esub]').forEach(btn => {
    btn.onclick = () => switchExcSub(btn.dataset.esub, true);
  });

  ['eWrEnabled', 'eTwEnabled', 'ePrEnabled', 'eImpEnabled', 'eEmpEnabled', 'eExpEnabled'].forEach(id => {
    $(id).addEventListener('change', syncExcitingDisabledStates);
  });

  Object.keys(EXC_STATIC_DEFAULTS).forEach(id => {
    const inp = $(id);
    if (!inp) return;
    inp.addEventListener('input', syncExcStaticRowStates);
    inp.addEventListener('change', syncExcStaticRowStates);
  });

  ['eEmpMin', 'eEmpMax'].forEach(id => {
    const inp = $(id);
    if (!inp) return;
    inp.addEventListener('input', syncExcStaticRowStates);
    inp.addEventListener('change', syncExcStaticRowStates);
  });

  ['eTwMinTier', 'eTwMaxTier'].forEach(id => {
    const inp = $(id);
    if (!inp) return;
    inp.addEventListener('input', syncExcStaticRowStates);
    inp.addEventListener('change', () => {
      const minT = Math.min(15, Math.max(1, parseInt($('eTwMinTier').value, 10) || 1));
      const maxT = Math.min(15, Math.max(minT, parseInt($('eTwMaxTier').value, 10) || minT));
      $('eTwMinTier').value = String(minT);
      $('eTwMaxTier').value = String(maxT);
      syncExcStaticRowStates();
    });
  });

  document.querySelectorAll('#panelExciting [data-erange]').forEach(rng => {
    rng.addEventListener('input', () => {
      const inp = $(rng.dataset.erange);
      if (!inp) return;
      inp.value = rng.value;
      inp.dispatchEvent(new Event('input'));
    });
  });

  document.querySelectorAll('#panelExciting [data-ereset]').forEach(btn => {
    btn.onclick = () => {
      const key = btn.dataset.ereset;
      if (key === 'eEmpRange') {
        $('eEmpMin').value = '15';
        $('eEmpMax').value = '75';
        syncExcStaticRowStates();
        return;
      }
      if (key === 'eTwTierRange') {
        $('eTwMinTier').value = '1';
        $('eTwMaxTier').value = '3';
        syncExcStaticRowStates();
        return;
      }
      const meta = EXC_STATIC_DEFAULTS[key];
      const inp = $(key);
      if (!meta || !inp) return;
      inp.value = String(meta.def);
      inp.dispatchEvent(new Event('input'));
    };
  });

  ['eImpEnabled', 'eImpC1', 'eEmpEnabled', 'eEmpChance', 'eScAffixPct'].forEach(id => {
    $(id).addEventListener('input', renderExcCalculator);
    $(id).addEventListener('change', renderExcCalculator);
  });

  $('eBlacklistInput').addEventListener('keydown', e => {
    if (e.key === 'Enter') {
      e.preventDefault();
      if (!$('btnAddBlacklist').disabled) $('btnAddBlacklist').click();
    }
  });

  $('btnAddBlacklist').onclick = () => {
    const val = $('eBlacklistInput').value.trim();
    if (!val) return;
    if (!excitingBlacklist.includes(val)) excitingBlacklist.push(val);
    $('eBlacklistInput').value = '';
    renderExcBlacklist();
  };

  $('eMarkSynth').addEventListener('change', syncExcitingFilterRule);
  $('btnCopyFilterRule').onclick = async () => {
    const box = $('eFilterRuleBox');
    if (!box.value) return;
    try {
      await navigator.clipboard.writeText(box.value);
      toast(T().eToastFilterCopied);
    } catch {
      box.select();
      toast(lang === 'ru' ? 'Скопируйте выделенное правило вручную.' : 'Copy the selected rule manually.');
    }
  };

  $('btnSaveExc').onclick = saveExciting;

  $('btnResetExc').onclick = async () => {
    if (!(await bsConfirm(lang === 'ru' ? 'Сбросить настройки «Необычных и Умного лута» в ваниль?' : 'Reset Exciting & Smart Loot settings to vanilla?'))) return;
    const res = await apiRequest('/api/exciting/reset', { method: 'POST' });
    if (res.ok) {
      const data = res.data;
      excDropRules.conflict(data.external);
      excitingConfig = data.config || {};
      fillExcitingInputs(excitingConfig);
      studioNav.baseline('exciting');
      toast(T().eToastReset);
    }
  };

  studioNav.register('exciting', {
    save: saveExciting,
    discard: async () => {
      if (!excitingConfig) return;
      fillExcitingInputs(excitingConfig);
      studioNav.baseline('exciting');
    }
  });
}

function saveExciting() {
  return studioSaves.run('btnSaveExc', 'panelExciting', () => submitExciting());
}

async function submitExciting() {
  if ($('excDropRules').querySelector('input:invalid')) switchExcSub('exciting');
  if (!validNumbers($('panelExciting').querySelectorAll('input[type="number"]:not([data-polish] input)'))) return;
  const payload = collectExcitingConfig();
  const res = await apiRequest('/api/exciting/save', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload)
  });
  if (res.ok) {
    const data = res.data;
    excDropRules.conflict(data.external);
    excitingConfig = data.config || payload;
    fillExcitingInputs(excitingConfig);
    studioNav.baseline('exciting');
    toast(T().eToastSaved);
  }
}
