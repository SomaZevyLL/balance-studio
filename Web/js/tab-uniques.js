// ===== UNIQUES TAB & ADD MOD MODAL =====
const uniqueEdits = studioNav.editor('uniques', 'uniqueEditor');
let allUniques = [];
let uniquesLoaded = false;
let selectedUniqueKey = null;
let currentUniqueState = null;
let uniqueFilterCat = 'all';
let modModalTarget = 'explicit';
let modSearchCat = 'all';
const uniqueRequest = latestRequest();
const modSearch = latestRequest();
const modPickFormat = latestRequest();
const lineFormats = new WeakMap();

function lockUniqueEditor(locked) {
  $('uniqueEditor').inert = locked;
  $('btnApplyUnique').disabled = $('btnResetUnique').disabled = locked;
}

let modSearchResults = [];
let selectedSearchMod = null;
let selectedSearchRanges = [];

function syncUniquesStickyTop() {
  const hdr = document.querySelector('header');
  if (!hdr) return;
  const h = Math.ceil(hdr.getBoundingClientRect().height);
  if (h <= 0) return;
  const routeNav = document.querySelector('#pageBalance > .route-nav');
  const subH = routeNav ? Math.ceil(routeNav.getBoundingClientRect().height) : 0;
  const panel = $('panelUniques');
  if (panel) panel.style.setProperty('--uniques-hdr-top', `${h + subH}px`);
}

function uCatLabel(t, cat) {
  return (t.uCatBadge && t.uCatBadge[cat]) || cat;
}

function uModCatLabel(t, cat) {
  return (t.uModCatBadge && t.uModCatBadge[cat]) || cat || t.uModCatFallback;
}

function uOrigReqLvl(d) {
  return d?.origRequiredLevel ?? d?.unique?.origRequiredLevel ?? d?.unique?.defaultRequiredLevel ?? 1;
}

function uStatOrigBounds(st) {
  return [st.origMin ?? st.defaultMin, st.origMax ?? st.defaultMax];
}

function uNormalizeRange(a, b) {
  return a <= b ? [a, b] : [b, a];
}

function uFormatRange(min, max) {
  const [lo, hi] = uNormalizeRange(Number(min), Number(max));
  if (lo === hi) return String(lo);
  return hi < 0 ? `${lo}..${hi}` : `${lo}–${hi}`;
}

function uFormatDelta(oMin, oMax, cMin, cMax) {
  const [oLo, oHi] = uNormalizeRange(Number(oMin), Number(oMax));
  const [cLo, cHi] = uNormalizeRange(Number(cMin), Number(cMax));
  const dMin = cLo - oLo;
  const dMax = cHi - oHi;
  const signed = n => (n > 0 ? '+' : '') + String(n);
  return dMin === dMax ? signed(dMin) : `${signed(dMin)}..${signed(dMax)}`;
}

function uStatDirection(oMin, oMax, cMin, cMax, lowerIsBetter) {
  const [oLo, oHi] = uNormalizeRange(Number(oMin), Number(oMax));
  const [cLo, cHi] = uNormalizeRange(Number(cMin), Number(cMax));
  if (cLo === oLo && cHi === oHi) return 'unchanged';
  const onlyUp = cLo >= oLo && cHi >= oHi;
  const onlyDown = cLo <= oLo && cHi <= oHi;
  if (!onlyUp && !onlyDown) return 'neutral';
  return lowerIsBetter ? (onlyDown ? 'buff' : 'nerf') : (onlyUp ? 'buff' : 'nerf');
}

function uStatChanged(st) {
  const [oLo, oHi] = uNormalizeRange(...uStatOrigBounds(st));
  const [cLo, cHi] = uNormalizeRange(Number(st.min), Number(st.max));
  return cLo !== oLo || cHi !== oHi;
}

function uLineHasStatChanges(line) {
  return !line.disabled && (line.stats || []).some(uStatChanged);
}

function uStatDisplayLabel(line, st) {
  if (lang === 'ru' && st.labelRu) return st.labelRu;
  if (lang !== 'ru' && st.labelEn) return st.labelEn;
  if ((line.stats || []).length === 1) {
    return line.origDescription || line.defaultDescription || st.statId;
  }
  return st.statId;
}

function uFormatModStatsSummary(stats) {
  return (stats || []).map(st => uFormatRange(st.min, st.max)).join(', ');
}

function uGrantedSkillWarningText(line, t) {
  const w = line?.grantedSkillWarning;
  if (!w) return '';
  return (lang === 'ru' ? w.warningRu : w.warningEn) || t.uGrantedSkillWarnFallback;
}

function uStatOrigInlineHtml(st, t) {
  const [oMin, oMax] = uStatOrigBounds(st);
  const dir = uStatDirection(oMin, oMax, st.min, st.max, !!st.lowerIsBetter);
  const origRange = uFormatRange(oMin, oMax);
  const delta = uFormatDelta(oMin, oMax, st.min, st.max);
  return `${esc(t.uStatWas(origRange))} <span class="u-stat-delta is-${dir}">(${esc(delta)})</span>`;
}

function updateUniqueReqLvlHighlight() {
  const inp = $('uReqLvl');
  const field = $('uReqLvlField') || inp?.closest('.field');
  if (!inp || !currentUniqueState || !field) return;
  const t = T();
  const raw = inp.value.trim();
  const parsed = parseInt(raw, 10);
  const orig = uOrigReqLvl(currentUniqueState);
  const isMod = raw !== '' && !isNaN(parsed) && parsed !== orig;
  field.classList.toggle('is-modified', isMod);
  const badge = $('uReqLvlBadge');
  if (badge) {
    badge.textContent = t.uBadgeModified;
    badge.classList.toggle('hidden', !isMod);
  }
  const deltaEl = $('uReqLvlDelta');
  if (deltaEl) {
    if (isMod) {
      const diff = parsed - orig;
      const signed = (diff > 0 ? '+' : '') + String(diff);
      const dir = parsed < orig ? 'buff' : 'nerf';
      deltaEl.innerHTML = `${esc(t.uStatWas(String(orig)))} <span class="u-stat-delta is-${dir}">(${esc(signed)})</span>`;
      deltaEl.classList.remove('hidden');
    } else {
      deltaEl.innerHTML = '';
      deltaEl.classList.add('hidden');
    }
  }
}

function renderUniquePreview() {
  const sec = $('uPreviewSection');
  const box = $('uPreviewBox');
  const countEl = $('uPreviewCount');
  const titleEl = $('lblUPreviewTitle');
  if (!sec || !box || !currentUniqueState) return;
  const t = T();
  if (titleEl) titleEl.textContent = t.previewTitle;

  const d = currentUniqueState;
  const statRows = [];
  const addedRows = [];
  const disabledRows = [];

  const reqInp = $('uReqLvl');
  const reqRaw = reqInp ? reqInp.value.trim() : (d.requiredLevel != null ? String(d.requiredLevel) : '');
  const reqParsed = parseInt(reqRaw, 10);
  const origReq = uOrigReqLvl(d);
  let reqLvlRow = '';
  let reqLvlCount = 0;
  if (reqRaw !== '' && !isNaN(reqParsed) && reqParsed !== origReq) {
    reqLvlCount = 1;
    const diff = reqParsed - origReq;
    const signed = (diff > 0 ? '+' : '') + String(diff);
    const dir = reqParsed < origReq ? 'buff' : 'nerf';
    reqLvlRow = `
      <div class="u-prev-row" data-uprev-kind="req-level">
        <span class="u-prev-left">
          <span class="u-prev-name">${esc(t.uReqLvl)}</span>
        </span>
        <span class="u-prev-vals">
          <span class="delta-before">${esc(String(origReq))}</span> →
          <span class="u-diff-after is-${dir}">${esc(String(reqParsed))}</span>
          <span class="u-diff-delta is-${dir}">(${esc(signed)})</span>
        </span>
      </div>`;
  }

  const collectNative = (lines, isImplicit) => {
    const scopeHtml = isImplicit ? `<span class="u-prev-scope">${esc(t.uTagImplicit)}</span>` : '';
    (lines || []).forEach(line => {
      if (line.disabled) {
        const origText = line.origDescription || line.defaultDescription || line.description || line.modId;
        disabledRows.push(`
          <div class="u-prev-row is-disabled" data-uprev-kind="disabled">
            <span class="u-prev-left">
              <span class="u-mod-badge is-disabled">${esc(t.uBadgeDisabledShort)}</span>
              ${scopeHtml}
              <span class="u-prev-name" title="${esc(line.modId)}">${esc(origText)}</span>
            </span>
          </div>`);
        return;
      }
      (line.stats || []).forEach(st => {
        if (!uStatChanged(st)) return;
        const [oMin, oMax] = uStatOrigBounds(st);
        const dir = uStatDirection(oMin, oMax, st.min, st.max, !!st.lowerIsBetter);
        const origRange = uFormatRange(oMin, oMax);
        const curRange = uFormatRange(st.min, st.max);
        const delta = uFormatDelta(oMin, oMax, st.min, st.max);
        const label = uStatDisplayLabel(line, st);
        statRows.push(`
          <div class="u-prev-row" data-uprev-kind="stat">
            <span class="u-prev-left">
              ${scopeHtml}
              <span class="u-prev-name" title="${esc(st.statId)}">${esc(label)}</span>
            </span>
            <span class="u-prev-vals">
              <span class="delta-before">${esc(origRange)}</span> →
              <span class="u-diff-after is-${dir}">${esc(curRange)}</span>
              <span class="u-diff-delta is-${dir}">(${esc(delta)})</span>
            </span>
          </div>`);
      });
    });
  };

  const collectAdded = (lines, isImplicit) => {
    const scopeHtml = isImplicit ? `<span class="u-prev-scope">${esc(t.uTagImplicit)}</span>` : '';
    (lines || []).forEach(line => {
      const summary = uFormatModStatsSummary(line.stats);
      const descText = line.description || line.modId;
      addedRows.push(`
        <div class="u-prev-row" data-uprev-kind="added">
          <span class="u-prev-left">
            <span class="u-mod-badge is-added">${esc(t.uBadgeAddedShort)}</span>
            ${scopeHtml}
            <span class="u-prev-name" title="${esc(line.modId)}">${esc(descText)}</span>
          </span>
          ${summary ? `<span class="u-prev-vals"><span class="u-diff-after is-buff">${esc(summary)}</span></span>` : ''}
        </div>`);
    });
  };

  collectNative(d.implicits, true);
  collectNative(d.explicits, false);
  collectAdded(d.addedImplicits, true);
  collectAdded(d.addedExplicits, false);

  const total = reqLvlCount + statRows.length + addedRows.length + disabledRows.length;
  if (total === 0) {
    sec.classList.add('hidden');
    box.innerHTML = '';
    if (countEl) countEl.textContent = '';
    return;
  }

  sec.classList.remove('hidden');
  if (countEl) countEl.textContent = t.uPreviewChanges(total);

  const groups = [];
  if (reqLvlRow || statRows.length > 0) {
    groups.push(`
      <div class="u-prev-group">
        <div class="u-prev-group-lbl">${esc(t.uPrevSecStats)}</div>
        ${reqLvlRow}${statRows.join('')}
      </div>`);
  }
  if (addedRows.length > 0) {
    groups.push(`
      <div class="u-prev-group">
        <div class="u-prev-group-lbl">${esc(t.uPrevSecAdded)}</div>
        ${addedRows.join('')}
      </div>`);
  }
  if (disabledRows.length > 0) {
    groups.push(`
      <div class="u-prev-group">
        <div class="u-prev-group-lbl">${esc(t.uPrevSecDisabled)}</div>
        ${disabledRows.join('')}
      </div>`);
  }
  box.innerHTML = groups.join('');
}

function applyLangUniques() {
  const t = T();
  syncUniquesStickyTop();
  $('lblUniquesPageTitle').textContent = t.uniquesPageTitle;
  $('lblUniquesPageSub').textContent = t.uniquesPageSub;
  $('uniqueSearch').placeholder = t.uSearchPh;
  $('lblUniqueOnlyModified').textContent = t.onlyMod;
  renderEditorEmpty($('uniqueEmpty'), 'unique', t.chooseUnique, t.uEmpty);
  $('lblUReqLvl').textContent = t.uReqLvl;
  $('lblUImplicits').textContent = t.uImplicits;
  $('lblUExplicits').textContent = t.uExplicits;
  $('btnAddImplicit').textContent = t.uAddMod;
  $('btnAddExplicit').textContent = t.uAddMod;
  $('btnApplyUnique').textContent = t.uApply;
  $('btnResetUnique').textContent = t.uReset;
  $('lblUPreviewTitle').textContent = t.previewTitle;
  $('modSearchInput').placeholder = t.uModSearchPh;
  $('btnConfirmAddMod').textContent = t.uConfirmAdd;
  $('btnCloseModModal').title = t.uCloseModal;
  $('btnCloseModModal').setAttribute('aria-label', t.uCloseModal);
  renderUniqueFilterPills();
  renderUniqueList();
  renderModCatPills();
  if (currentUniqueState) renderUniqueEditor();
  if (!$('modModal').classList.contains('hidden')) {
    $('modModalTitle').textContent = modModalTarget === 'implicit' ? t.uModalTitleImp : t.uModalTitleExp;
    renderModSearchResults();
    renderModPickFooter();
  }
}

function renderUniqueFilterPills() {
  const t = T();
  const cats = [
    ['all', t.uCatAll], ['weapon', t.uCatWeapon], ['armour', t.uCatArmour],
    ['jewellery', t.uCatJewellery], ['flask', t.uCatFlask], ['jewel', t.uCatJewel],
    ['map', t.uCatMap], ['other', t.uCatOther]
  ];
  $('uniqueCatFilters').innerHTML = cats.map(([v, l]) =>
    `<button class="pill ${uniqueFilterCat===v?'active':''}" data-ucat="${v}">${l}</button>`).join('');
  $('uniqueCatFilters').querySelectorAll('button').forEach(b => b.onclick = () => {
    uniqueFilterCat = b.dataset.ucat;
    renderUniqueFilterPills();
    renderUniqueList();
  });
}

async function loadUniques() {
  syncUniquesStickyTop();
  const res = await apiRequest('/api/uniques');
  if (!res.ok) return false;
  const data = res.data;
  allUniques = data.uniques || [];
  uniquesLoaded = true;
  updateHeader(data.modifiedCount || 0, data.uniqueModifiedCount || 0, $('hdrAwk').classList.contains('ok'));
  renderUniqueFilterPills();
  renderUniqueList();
  if (!selectedUniqueKey && allUniques.length > 0) {
    const first = allUniques.find(u => u.modified) || allUniques[0];
    if (first) await selectUnique(first.key);
  }
  return true;
}

function renderUniqueList() {
  const t = T();
  const q = $('uniqueSearch').value.trim().toLowerCase();
  const onlyMod = $('uniqueOnlyModified').checked;
  const list = allUniques.filter(u => {
    if (uniqueFilterCat !== 'all' && u.category !== uniqueFilterCat) return false;
    if (onlyMod && !u.modified && !uniqueEdits.has(u.key, selectedUniqueKey === u.key)) return false;
    if (q && !u.name.toLowerCase().includes(q) && !u.baseName.toLowerCase().includes(q)) return false;
    return true;
  });
  $('uniqueCountInfo').textContent = t.uCount(Math.min(list.length, 250), list.length);
  const el = $('uniqueList');
  const prevScroll = el.scrollTop;
  const { button, node } = window.bsUI;
  const rows = list.slice(0, 250).map(u => {
    const row = button('', 'gem-item', () => selectUnique(u.key));
    row.dataset.ukey = u.key;
    row.title = u.name + ' — ' + u.baseName;
    row.classList.toggle('selected', u.key === selectedUniqueKey);
    row.classList.toggle('has-draft', uniqueEdits.has(u.key));
    row.setAttribute('aria-pressed', String(u.key === selectedUniqueKey));
    const changed = node('span', 'mod-tag', t.modTag);
    changed.title = t.modified;
    row.append(node('span', 'u-item-main',
      window.bsSprites.frame(u.iconArt, { kind: 'unique', size: 36, tier: u.tier }),
      node('span', 'u-item-text', node('span', 'u-name', u.name),
        node('span', 'u-base', u.baseName, bossEditor.badgeNode(u.bossSources)))),
      node('span', 'u-item-badges', u.modified && changed,
        node('span', 'cat-tag', uCatLabel(t, u.category))));
    return row;
  });
  el.replaceChildren(...(rows.length ? rows : [node('div', 'uniques-empty-list', t.uListEmpty)]));
  el.scrollTop = prevScroll;
  studioNav.refresh('uniques');
}

async function selectUnique(key, force = false) {
  if (currentUniqueState && !force) {
    if (selectedUniqueKey === key || $('btnApplyUnique').disabled) return;
    uniqueEdits.park(selectedUniqueKey, currentUniqueState);
  }
  const current = uniqueRequest.begin();
  selectedUniqueKey = key;
  window.bsItemRules?.select(key);
  $('uDropSync').checked = false;
  closeModModal();
  $('uniqueList').querySelectorAll('.gem-item').forEach(row => {
    row.classList.toggle('selected', row.dataset.ukey === key);
    row.setAttribute('aria-pressed', String(row.dataset.ukey === key));
    row.classList.toggle('has-draft', uniqueEdits.has(row.dataset.ukey));
  });
  if (!force && uniqueEdits.take(key, data => {
    currentUniqueState = data;
    renderUniqueEditor();
  })) {
    lockUniqueEditor(false);
    updateUniqueReqLvlHighlight();
    renderUniquePreview();
    $('uDropSync').checked = false;
    refreshUniqueDrop();
    return;
  }
  currentUniqueState = null;
  lockUniqueEditor(true);
  $('uniqueEditor').classList.add('hidden');
  $('uniqueEmpty').classList.remove('hidden');
  const res = await apiRequest(`/api/unique?key=${encodeURIComponent(key)}`, undefined, current);
  if (!current() || !res.ok || res.data.unique?.key !== key) return;
  currentUniqueState = res.data;
  renderUniqueEditor();
  lockUniqueEditor(false);
  studioNav.baseline('uniques');
}

const uniqueDropRequest = latestRequest();

// Refresh the weight independently of the unsaved stat editor, including parked drafts.
async function refreshUniqueDrop() {
  const data = currentUniqueState;
  if (!data || $('btnApplyUnique').disabled) return;
  const current = uniqueDropRequest.begin();
  const res = await apiRequest('/api/unique?key=' + encodeURIComponent(data.unique.key), undefined, current);
  if (!current() || !res.ok || currentUniqueState !== data) return;
  data.drop = res.data.drop;
  renderUniqueDrop(data.drop);
}

function renderUniqueDrop(drop) {
  $('uDrop').classList.toggle('hidden', !drop);
  if (!drop) return;
  const t = T();
  const off = drop.globalFactor === 0 || drop.tierMult === 0;
  const active = off ? 'off' : drop.globalFactor === 1 ? 'orig' : drop.tier;
  const fmt = n => Number(n.toPrecision(6)).toLocaleString(lang, {maximumSignificantDigits: 6});
  $('uDropTitle').textContent = t.uDropTitle;
  const sourceBadge = bossEditor.badgeNode(currentUniqueState?.unique?.bossSources);
  if (sourceBadge) $('uDropTitle').append(' ', sourceBadge);
  $('uDropSummary').textContent = (drop.baseTier || '—') + ' (' + fmt(drop.baseWeight) + ') → '
    + (off ? t.uDropRare : (drop.tier || '—') + ' (' + fmt(drop.effectiveWeight) + ')')
    + (drop.tierMult !== 1 ? ' · ' + t.lTierShortUniq + ' ×' + fmt(drop.tierMult) : '');
  const row = $('uDropButtons');
  row.replaceChildren();
  for (const { id, weight } of [{ id: 'orig' }, ...drop.tiers, { id: 'off' }]) {
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'btn-sm' + (id === active ? ' primary' : id === 'off' ? ' danger' : '');
    button.setAttribute('aria-pressed', String(id === active));
    button.textContent = id === 'orig' ? t.uDropOrig : id === 'off' ? t.uDropOff : id;
    button.disabled = weight != null && drop.baseWeight <= 0;
    button.title = id === 'off' ? t.uDropRare : id === 'orig' ? '×1' : id + ' · ' + fmt(weight);
    button.onclick = () => saveUniqueDrop(id);
    row.append(button);
  }
  const notice = document.createElement('small');
  notice.className = 'u-drop-notice';
  notice.textContent = lang === 'ru' ? 'Меняет дроп сразу' : 'Applies immediately';
  row.append(notice);
  $('uDropHint').textContent = (drop.baseWeight > 0 ? '' : t.uDropNoBase + ' ') + t.uDropHint;
  $('uDropSyncRow').classList.toggle('hidden', !drop.cards.length);
  $('uDropSync').disabled = !drop.cards.length;
  $('uDropSyncLabel').textContent = t.uDropSync;
  $('uDropCards').textContent = drop.cards.map(c => c.name).join(' · ') || t.uDropNoCards;
}

async function saveUniqueDrop(tier) {
  const data = currentUniqueState;
  if (!data?.drop || $('btnApplyUnique').disabled) return;
  const key = data.unique.key;
  const syncCards = !$('uDropSync').disabled && $('uDropSync').checked;
  if (lootUniqueDrafts.has(key) || (syncCards && data.drop.cards.some(c => lootItemDrafts.has(c.id)))) {
    toast(T().uDropDraft, 'warn');
    return;
  }
  uniqueDropRequest.cancel();
  lockUniqueEditor(true);
  try {
    const res = await postLootPart('/api/loot/unique/apply-global', { key, tier, syncCards });
    if (!res.ok) return;
    data.drop = res.data.drop;
    if (currentUniqueState === data) renderUniqueDrop(data.drop);
    if (lootLoaded) await fetchLootCatalog();
    toast(T().lToastSaved);
  } finally {
    if (currentUniqueState === data) lockUniqueEditor(false);
  }
}

function renderUniqueEditor() {
  const d = currentUniqueState;
  if (!d) return;
  const t = T();
  $('uniqueEmpty').classList.add('hidden');
  $('uniqueEditor').classList.remove('hidden');
  const art = d.unique.iconArt || allUniques.find(u => u.key === d.unique.key)?.iconArt || '';
  $('uEdIcon').replaceChildren(window.bsSprites.frame(art, { kind: 'unique', size: 36 }));
  $('uEdName').textContent = d.unique.name;
  renderUniqueDrop(d.drop);
  $('uEdMeta').textContent = `${d.unique.baseName} · ${d.unique.itemClass} · ${d.unique.baseTypeId}`;
  const status = $('uEdStatus');
  status.textContent = d.unique.modified ? t.modified : t.vanilla;
  status.className = 'badge' + (d.unique.modified ? ' ok' : '');

  $('uReqLvl').value = d.requiredLevel != null ? d.requiredLevel : '';
  $('uReqLvl').placeholder = String(uOrigReqLvl(d));
  $('uReqLvlDef').textContent = t.uReqDef(uOrigReqLvl(d));
  updateUniqueReqLvlHighlight();
  renderUniquePreview();

  renderModSection('uImplicitsList', d.implicits || [], d.addedImplicits || [], true);
  renderModSection('uExplicitsList', d.explicits || [], d.addedExplicits || [], false);
}

function syncNativeModRowVisuals(sec, idx) {
  if (!currentUniqueState) return;
  const t = T();
  const arr = sec === 'imp' ? currentUniqueState.implicits : currentUniqueState.explicits;
  const line = arr?.[idx];
  const row = $(`mrow-${sec}-${idx}`);
  if (!line || !row) return;
  const isDis = !!line.disabled;
  const isMod = uLineHasStatChanges(line);
  row.classList.toggle('disabled', isDis);
  row.classList.toggle('is-modified', !isDis && isMod);
  const badge = row.querySelector('[data-mod-badge]');
  if (badge) {
    badge.className = 'u-mod-badge';
    if (isDis) {
      badge.classList.add('is-disabled');
      badge.textContent = t.uBadgeDisabled;
    } else if (isMod) {
      badge.classList.add('is-modified');
      badge.textContent = t.uBadgeModified;
    } else {
      badge.classList.add('hidden');
      badge.textContent = '';
    }
  }
  (line.stats || []).forEach((st, si) => {
    const pair = row.querySelector(`[data-stat-pair="${si}"]`);
    if (!pair) return;
    const changed = !isDis && uStatChanged(st);
    pair.classList.toggle('is-modified', changed);
    const origEl = pair.querySelector('[data-stat-orig]');
    if (origEl) {
      if (changed) {
        origEl.innerHTML = uStatOrigInlineHtml(st, t);
        origEl.classList.remove('hidden');
      } else {
        origEl.innerHTML = '';
        origEl.classList.add('hidden');
      }
    }
  });
}

function renderModSection(containerId, nativeLines, addedLines, isImplicit) {
  const t = T();
  const el = $(containerId);
  if (nativeLines.length === 0 && addedLines.length === 0) {
    el.innerHTML = `<div style="font-size:12px;color:var(--muted);padding:6px 2px">${t.uNoMods}</div>`;
    return;
  }

  let html = '';
  nativeLines.forEach((line, idx) => {
    const isDis = !!line.disabled;
    const isMod = uLineHasStatChanges(line);
    const badgeCls = isDis ? 'is-disabled' : (isMod ? 'is-modified' : 'hidden');
    const badgeText = isDis ? t.uBadgeDisabled : (isMod ? t.uBadgeModified : '');
    const grantedWarn = uGrantedSkillWarningText(line, t);
    const statsHtml = (line.stats || []).map((st, si) => {
      const [oMin, oMax] = uStatOrigBounds(st);
      const changed = !isDis && uStatChanged(st);
      return `
      <div class="stat-pair ${changed ? 'is-modified' : ''}" data-stat-pair="${si}" title="${esc(st.statId)} (${esc(t.uStatDefault(oMin, oMax))})">
        <span class="st-lbl">${esc(st.statId)}</span>
        <input type="number" min="-2147483648" max="2147483647" step="1" data-nsec="${isImplicit?'imp':'exp'}" data-nidx="${idx}" data-sidx="${si}" data-bound="min" aria-label="${esc(st.statId)} · ${lang === 'ru' ? 'Минимум' : 'Minimum'}" value="${st.min}">
        <span>–</span>
        <input type="number" min="-2147483648" max="2147483647" step="1" data-nsec="${isImplicit?'imp':'exp'}" data-nidx="${idx}" data-sidx="${si}" data-bound="max" aria-label="${esc(st.statId)} · ${lang === 'ru' ? 'Максимум' : 'Maximum'}" value="${st.max}">
        <span class="u-stat-orig ${changed ? '' : 'hidden'}" data-stat-orig>${changed ? uStatOrigInlineHtml(st, t) : ''}</span>
      </div>`;
    }).join('');
    html += `
      <div class="mod-row ${isDis ? 'disabled' : (isMod ? 'is-modified' : '')}" id="mrow-${isImplicit?'imp':'exp'}-${idx}">
        <div class="mod-top">
          <div style="min-width:0">
            <div class="u-mod-head-row">
              <div class="mod-desc" id="mdesc-${isImplicit?'imp':'exp'}-${idx}">${esc(line.description)}</div>
              <span class="u-mod-badge ${badgeCls}" data-mod-badge>${esc(badgeText)}</span>
              ${grantedWarn ? `<span class="u-mod-badge is-warn" data-granted-warn-badge title="${esc(grantedWarn)}">${esc(t.uBadgeGrantedSkill)}</span>` : ''}
            </div>
            <div class="mod-id">${esc(line.modId)}</div>
          </div>
          <button class="btn sm ${isDis?'':'danger'}" data-toggle-sec="${isImplicit?'imp':'exp'}" data-toggle-idx="${idx}">
            ${isDis ? t.uRestore : t.uDisable}
          </button>
        </div>
        ${grantedWarn ? `<div class="u-mod-warn-note">${esc(grantedWarn)}</div>` : ''}
        ${statsHtml ? `<div class="mod-stats">${statsHtml}</div>` : ''}
      </div>`;
  });

  addedLines.forEach((line, idx) => {
    const grantedWarn = uGrantedSkillWarningText(line, t);
    const statsHtml = (line.stats || []).map((st, si) => `
      <div class="stat-pair" title="${esc(st.statId)} (${esc(t.uStatDefault(st.defaultMin, st.defaultMax))})">
        <span class="st-lbl">${esc(st.statId)}</span>
        <input type="number" min="-2147483648" max="2147483647" step="1" data-asec="${isImplicit?'imp':'exp'}" data-aidx="${idx}" data-sidx="${si}" data-bound="min" aria-label="${esc(st.statId)} · ${lang === 'ru' ? 'Минимум' : 'Minimum'}" value="${st.min}">
        <span>–</span>
        <input type="number" min="-2147483648" max="2147483647" step="1" data-asec="${isImplicit?'imp':'exp'}" data-aidx="${idx}" data-sidx="${si}" data-bound="max" aria-label="${esc(st.statId)} · ${lang === 'ru' ? 'Максимум' : 'Maximum'}" value="${st.max}">
      </div>`).join('');
    html += `
      <div class="mod-row added">
        <div class="mod-top">
          <div style="min-width:0">
            <div class="u-mod-head-row">
              <div class="mod-desc" id="adesc-${isImplicit?'imp':'exp'}-${idx}">${esc(line.description)}</div>
              <span class="u-mod-badge is-added" data-mod-badge>${esc(t.uBadgeAdded)}</span>
              ${grantedWarn ? `<span class="u-mod-badge is-warn" data-granted-warn-badge title="${esc(grantedWarn)}">${esc(t.uBadgeGrantedSkill)}</span>` : ''}
            </div>
            <div class="mod-id">+ ${esc(line.modId)} (${esc(uModCatLabel(t, line.category))})</div>
          </div>
          <button class="btn sm danger" data-del-sec="${isImplicit?'imp':'exp'}" data-del-idx="${idx}">${t.uRemove}</button>
        </div>
        ${grantedWarn ? `<div class="u-mod-warn-note">${esc(grantedWarn)}</div>` : ''}
        ${statsHtml ? `<div class="mod-stats">${statsHtml}</div>` : ''}
      </div>`;
  });

  el.innerHTML = html;

  el.querySelectorAll('button[data-toggle-sec]').forEach(btn => {
    btn.onclick = () => {
      const arr = btn.dataset.toggleSec === 'imp' ? currentUniqueState.implicits : currentUniqueState.explicits;
      const line = arr[parseInt(btn.dataset.toggleIdx, 10)];
      line.disabled = !line.disabled;
      renderUniqueEditor();
      studioNav.refresh('uniques');
    };
  });

  el.querySelectorAll('button[data-del-sec]').forEach(btn => {
    btn.onclick = () => {
      const arr = btn.dataset.delSec === 'imp' ? currentUniqueState.addedImplicits : currentUniqueState.addedExplicits;
      arr.splice(parseInt(btn.dataset.delIdx, 10), 1);
      renderUniqueEditor();
      studioNav.refresh('uniques');
    };
  });

  el.querySelectorAll('input[data-nsec]').forEach(inp => {
    inp.oninput = () => {
      const sec = inp.dataset.nsec;
      const idx = parseInt(inp.dataset.nidx, 10);
      const si = parseInt(inp.dataset.sidx, 10);
      if (!validNumbers([inp], false)) return;
      const val = inp.valueAsNumber;
      const arr = sec === 'imp' ? currentUniqueState.implicits : currentUniqueState.explicits;
      const line = arr[idx];
      line.stats[si][inp.dataset.bound] = val;
      syncNativeModRowVisuals(sec, idx);
      renderUniquePreview();
      studioNav.refresh('uniques');
      refreshFormattedDesc(line, `mdesc-${sec}-${idx}`);
    };
  });

  el.querySelectorAll('input[data-asec]').forEach(inp => {
    inp.oninput = () => {
      const sec = inp.dataset.asec;
      const idx = parseInt(inp.dataset.aidx, 10);
      const si = parseInt(inp.dataset.sidx, 10);
      if (!validNumbers([inp], false)) return;
      const val = inp.valueAsNumber;
      const arr = sec === 'imp' ? currentUniqueState.addedImplicits : currentUniqueState.addedExplicits;
      const line = arr[idx];
      line.stats[si][inp.dataset.bound] = val;
      renderUniquePreview();
      studioNav.refresh('uniques');
      refreshFormattedDesc(line, `adesc-${sec}-${idx}`);
    };
  });
}

async function refreshFormattedDesc(line, domId) {
  const node = $(domId);
  const state = currentUniqueState;
  const token = {};
  lineFormats.set(line, token);
  const current = () => lineFormats.get(line) === token && state === currentUniqueState && node === $(domId);
  const ranges = (line.stats || []).map(s => ({ stat: s.statIndex, min: s.min, max: s.max }));
  const res = await apiRequest('/api/mod/format', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ modId: line.modId, ranges })
  }, current);
  if (current() && res.ok) {
    const data = res.data;
    line.description = data.description;
    if (node) node.textContent = data.description;
    renderUniquePreview();
  }
}

function collectUniqueOverride() {
  const d = currentUniqueState;
  const reqRaw = $('uReqLvl').value.trim();
  let reqLvl = null;
  if (reqRaw !== '') {
    const parsed = $('uReqLvl').valueAsNumber;
    if (!isNaN(parsed) && parsed !== d.unique.defaultRequiredLevel) reqLvl = parsed;
  }

  const disabledImplicits = [];
  const implicitRanges = [];
  (d.implicits || []).forEach(line => {
    if (line.disabled) disabledImplicits.push(line.index);
    (line.stats || []).forEach(st => {
      if (st.min !== st.defaultMin || st.max !== st.defaultMax)
        implicitRanges.push({ modIndex: line.index, stat: st.statIndex, min: st.min, max: st.max });
    });
  });

  const disabledExplicits = [];
  const explicitRanges = [];
  (d.explicits || []).forEach(line => {
    if (line.disabled) disabledExplicits.push(line.index);
    (line.stats || []).forEach(st => {
      if (st.min !== st.defaultMin || st.max !== st.defaultMax)
        explicitRanges.push({ modIndex: line.index, stat: st.statIndex, min: st.min, max: st.max });
    });
  });

  const mapAdded = arr => (arr || []).map(a => ({
    modId: a.modId,
    ranges: (a.stats || []).map(st => ({ stat: st.statIndex, min: st.min, max: st.max }))
  }));

  return {
    requiredLevel: reqLvl,
    disabledImplicits,
    disabledExplicits,
    implicitRanges,
    explicitRanges,
    addedImplicits: mapAdded(d.addedImplicits),
    addedExplicits: mapAdded(d.addedExplicits)
  };
}

function renderModCatPills() {
  const t = T();
  const cats = [
    ['all', t.uModCatAll], ['unique', t.uModCatUnique], ['normal', t.uModCatNormal],
    ['influence', t.uModCatInfluence], ['synthesis', t.uModCatSynthesis],
    ['implicit', t.uModCatImplicit], ['flask', t.uModCatFlask], ['jewel', t.uModCatJewel]
  ];
  $('modCatFilters').innerHTML = cats.map(([v, l]) =>
    `<button class="pill ${modSearchCat===v?'active':''}" data-mcat="${v}">${l}</button>`).join('');
  $('modCatFilters').querySelectorAll('button').forEach(b => b.onclick = () => {
    modSearchCat = b.dataset.mcat;
    renderModCatPills();
    runModSearch();
  });
}

function openModModal(target) {
  modModalTarget = target;
  selectedSearchMod = null;
  selectedSearchRanges = [];
  $('modModalTitle').textContent = target === 'implicit' ? T().uModalTitleImp : T().uModalTitleExp;
  $('modModalFooter').classList.add('hidden');
  $('modModal').classList.remove('hidden');
  renderModCatPills();
  $('modSearchInput').focus();
  runModSearch();
}

function closeModModal() {
  modSearch.cancel();
  modPickFormat.cancel();
  selectedSearchMod = null;
  $('modModal').classList.add('hidden');
}

function clearModSearchResults() {
  modPickFormat.cancel();
  selectedSearchMod = null;
  modSearchResults = [];
  $('modModalFooter').classList.add('hidden');
  $('modSearchList').innerHTML = '';
}

function scheduleModSearch() {
  clearModSearchResults();
  modSearch.schedule(runModSearch, 140);
}

async function runModSearch() {
  const current = modSearch.begin();
  clearModSearchResults();
  const q = $('modSearchInput').value.trim();
  const res = await apiRequest(`/api/mods/search?q=${encodeURIComponent(q)}&cat=${encodeURIComponent(modSearchCat)}&limit=60`, undefined, current);
  if (!current() || !res.ok) return;
  const data = res.data;
  modSearchResults = data.mods || [];
  renderModSearchResults();
}

function renderModSearchResults() {
  const t = T();
  const el = $('modSearchList');
  if (modSearchResults.length === 0) {
    el.innerHTML = `<div class="uniques-empty-list">${esc(t.uModSearchEmpty)}</div>`;
    return;
  }
  el.innerHTML = modSearchResults.map((m, i) => {
    const grantedWarn = uGrantedSkillWarningText(m, t);
    return `
    <div class="mod-pick ${selectedSearchMod && selectedSearchMod.modId===m.modId ? 'selected' : ''}" data-midx="${i}">
      <div style="min-width:0">
        <div class="u-mod-head-row">
          <div class="mod-desc">${esc(m.description)}</div>
          ${grantedWarn ? `<span class="u-mod-badge is-warn" title="${esc(grantedWarn)}">${esc(t.uBadgeGrantedSkill)}</span>` : ''}
        </div>
        <div class="mod-id">${esc(m.modId)} · ${esc(t.uModLvl)} ${m.level} · [${esc(m.rangeText)}]</div>
      </div>
      <span class="mod-tag" style="flex-shrink:0">${esc(uModCatLabel(t, m.category))}</span>
    </div>`;
  }).join('');
  el.querySelectorAll('.mod-pick').forEach(row => row.onclick = () => {
    modPickFormat.cancel();
    selectedSearchMod = modSearchResults[parseInt(row.dataset.midx, 10)];
    selectedSearchRanges = (selectedSearchMod.stats || []).map(s => ({
      statIndex: s.statIndex, statId: s.statId,
      defaultMin: s.defaultMin, defaultMax: s.defaultMax,
      min: s.defaultMin, max: s.defaultMax
    }));
    renderModSearchResults();
    renderModPickFooter();
  });
}

function renderModPickFooter() {
  if (!selectedSearchMod) { $('modModalFooter').classList.add('hidden'); return; }
  const t = T();
  $('modModalFooter').classList.remove('hidden');
  $('modPickDesc').textContent = selectedSearchMod.description;
  $('modPickMeta').textContent = `${selectedSearchMod.modId} · ${uModCatLabel(t, selectedSearchMod.category)} · ${t.uModLvl} ${selectedSearchMod.level}`;
  let warnEl = $('modPickWarn');
  if (!warnEl && $('modPickMeta')) {
    warnEl = document.createElement('div');
    warnEl.id = 'modPickWarn';
    warnEl.className = 'u-mod-warn-note hidden';
    $('modPickMeta').insertAdjacentElement('afterend', warnEl);
  }
  const grantedWarn = uGrantedSkillWarningText(selectedSearchMod, t);
  if (warnEl) {
    warnEl.textContent = grantedWarn;
    warnEl.classList.toggle('hidden', !grantedWarn);
  }
  $('modPickStats').innerHTML = selectedSearchRanges.map((st, si) => `
    <div class="stat-pair" title="${esc(st.statId)} (${esc(t.uStatDefault(st.defaultMin, st.defaultMax))})">
      <span class="st-lbl">${esc(st.statId)}</span>
      <input type="number" min="-2147483648" max="2147483647" step="1" data-pidx="${si}" data-pbound="min" value="${st.min}">
      <span>–</span>
      <input type="number" min="-2147483648" max="2147483647" step="1" data-pidx="${si}" data-pbound="max" value="${st.max}">
    </div>`).join('');
  $('modPickStats').querySelectorAll('input[data-pidx]').forEach(inp => {
    inp.oninput = async () => {
      const si = parseInt(inp.dataset.pidx, 10);
      if (!validNumbers([inp], false)) return;
      const v = inp.valueAsNumber;
      selectedSearchRanges[si][inp.dataset.pbound] = v;
      const current = modPickFormat.begin();
      const res = await apiRequest('/api/mod/format', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          modId: selectedSearchMod.modId,
          ranges: selectedSearchRanges.map(r => ({ stat: r.statIndex, min: r.min, max: r.max }))
        })
      }, current);
      if (current() && res.ok) $('modPickDesc').textContent = res.data.description;
    };
  });
}

function wireUniquesEvents() {
  syncUniquesStickyTop();
  const hdr = document.querySelector('header');
  const routeNav = document.querySelector('#pageBalance > .route-nav');
  if (typeof ResizeObserver !== 'undefined' && (hdr || routeNav)) {
    const ro = new ResizeObserver(syncUniquesStickyTop);
    if (hdr) ro.observe(hdr);
    if (routeNav) ro.observe(routeNav);
  }
  window.addEventListener('resize', syncUniquesStickyTop);
  document.addEventListener('keydown', e => {
    if (e.key === 'Escape' && !$('modModal').classList.contains('hidden')) closeModModal();
  });

  $('uniqueSearch').oninput = renderUniqueList;
  $('uniqueOnlyModified').onchange = renderUniqueList;
  $('uReqLvl').oninput = () => {
    if (currentUniqueState) currentUniqueState.requiredLevel = $('uReqLvl').value;
    updateUniqueReqLvlHighlight();
    renderUniquePreview();
  };
  $('btnAddImplicit').onclick = () => openModModal('implicit');
  $('btnAddExplicit').onclick = () => openModModal('explicit');
  $('btnCloseModModal').onclick = closeModModal;
  $('modModal').onclick = e => { if (e.target === $('modModal')) closeModModal(); };
  $('modSearchInput').oninput = scheduleModSearch;

  $('btnConfirmAddMod').onclick = () => {
    if (!selectedSearchMod || !currentUniqueState) return;
    if (!validNumbers($('modPickStats').querySelectorAll('input[data-pidx]'))) return;
    const entry = {
      modId: selectedSearchMod.modId,
      modName: selectedSearchMod.modName,
      category: selectedSearchMod.category,
      description: $('modPickDesc').textContent || selectedSearchMod.description,
      stats: selectedSearchRanges.map(s => ({ ...s, origMin: s.defaultMin, origMax: s.defaultMax })),
      grantedSkillWarning: selectedSearchMod.grantedSkillWarning || null
    };
    if (modModalTarget === 'implicit') {
      currentUniqueState.addedImplicits = currentUniqueState.addedImplicits || [];
      currentUniqueState.addedImplicits.push(entry);
    } else {
      currentUniqueState.addedExplicits = currentUniqueState.addedExplicits || [];
      currentUniqueState.addedExplicits.push(entry);
    }
    closeModModal();
    renderUniqueEditor();
    studioNav.refresh('uniques');
  };

  $('btnApplyUnique').onclick = saveAllUniques;
  $('btnResetUnique').onclick = () => saveUnique(true);
  studioNav.register('uniques', {
    save: saveAllUniques,
    discard: async () => { uniqueEdits.clear(); if (selectedUniqueKey) await selectUnique(selectedUniqueKey, true); }
  });
}

async function saveAllUniques() {
  if (uniqueEdits.count() > 0) {
    for (const [key, edit] of uniqueEdits.entries()) {
      if (!edit?.payload) continue;
      const res = await apiRequest('/api/unique/save', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ key, override: edit.payload })
      });
      if (!res.ok) return;
      const item = allUniques.find(u => u.key === key);
      if (item) item.modified = !!res.data.modified;
      const idol = idolCatalogData?.uniqueIdols?.find(u => u.key === key);
      if (idol) { idol.modified = res.data.modified; renderIdolUniqueGrid(); }
      uniqueEdits.remove(key);
      updateHeader(res.data.modifiedCount || 0, res.data.uniqueModifiedCount || 0, $('hdrAwk').classList.contains('ok'));
    }
    renderUniqueList();
  }
  await saveUnique(false);
}

async function saveUnique(reset) {
  const key = currentUniqueState?.unique.key;
  if (!key || key !== selectedUniqueKey || $('btnApplyUnique').disabled) return;
  if (!reset && !validNumbers($('uniqueEditor').querySelectorAll('input[type="number"]'), true, el => el.id === 'uReqLvl')) return;
  const current = uniqueRequest.begin();
  lockUniqueEditor(true);
  try {
    const res = await apiRequest(reset ? '/api/unique/reset' : '/api/unique/save', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(reset ? { key } : { key, override: collectUniqueOverride() })
    }, current);
    if (!current() || !res.ok || res.data.detail?.unique?.key !== key) return;
    const data = res.data;
    currentUniqueState = data.detail;
    const item = allUniques.find(u => u.key === key);
    if (item) item.modified = !!data.modified;
    updateHeader(data.modifiedCount || 0, data.uniqueModifiedCount || 0, $('hdrAwk').classList.contains('ok'));
    renderUniqueList();
    renderUniqueEditor();
    studioNav.baseline('uniques');
    const idol = idolCatalogData?.uniqueIdols?.find(u => u.key === key);
    if (idol) { idol.modified = !!data.modified; renderIdolUniqueGrid(); }
    toast(reset ? T().uToastReset : T().toastSaved);
  } finally {
    if (current()) lockUniqueEditor(false);
  }
}
