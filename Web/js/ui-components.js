// Balance Studio v1.4 Shared UI Components (style aligned with v1.3: Difficulty, Loot, Idols).
// Classic script, pure DOM API + textContent only, zero raw HTML, zero hex literals, zero raw network calls, zero native dialogs.
const BSUI_I18N = {
  ru: {
    enable: 'Включить',
    presets: 'Пресеты ▾',
    presetsTitle: 'Пресеты раздела',
    applyToDraft: 'Применить к черновику',
    presetDraftHint: 'Заменяет только черновик раздела, не сохраняет и не меняет переключатель.',
    save: 'Сохранить',
    discard: 'Сбросить',
    discardTitle: 'Отменить несохранённые правки черновика',
    unsavedTag: 'Черновик',
    liveSummary: 'Живой итог',
    baseLayerDefault: 'База: стандартная игра (100%)',
    basePrefix: 'База:',
    stateEdited: 'Изменено',
    stateBase: 'База',
    stateNoCap: 'Без потолка',
    resetAria: lbl => `Вернуть базовое значение: ${lbl}`,
    editsOne: '1 правка',
    editsFew: n => `${n} правки`,
    editsMany: n => `${n} правок`,
    previous: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    loading: 'Загрузка…',
    noResults: 'Ничего не найдено',
    unavailable: 'Сервис недоступен',
    empty: 'Нет данных',
    conflict: 'Обнаружен конфликт версии или внешнего слоя.',
    showingRange: (from, to, total) => total === 0
      ? 'Показано 0 из 0'
      : `Показано ${from}–${to} из ${total}`,
    summaryCount: (total, edited) => edited > 0
      ? `${total} парам. · ${edited} изм.`
      : `${total} парам.`,
  },
  en: {
    enable: 'Enable',
    presets: 'Presets ▾',
    presetsTitle: 'Section presets',
    applyToDraft: 'Apply to draft',
    presetDraftHint: 'Updates only the current draft; never saves or toggles the section switch.',
    save: 'Save',
    discard: 'Reset',
    discardTitle: 'Discard unsaved draft edits',
    unsavedTag: 'Draft',
    liveSummary: 'Live preview',
    baseLayerDefault: 'Base: standard game (100%)',
    basePrefix: 'Base:',
    stateEdited: 'Edited',
    stateBase: 'Base',
    stateNoCap: 'No cap',
    resetAria: lbl => `Reset to base value: ${lbl}`,
    editsOne: '1 edit',
    editsFew: n => `${n} edits`,
    editsMany: n => `${n} edits`,
    previous: 'Previous',
    next: 'Next',
    retry: 'Retry',
    loading: 'Loading…',
    noResults: 'No results',
    unavailable: 'Service unavailable',
    empty: 'No data',
    conflict: 'Version or external layer conflict detected.',
    showingRange: (from, to, total) => total === 0
      ? 'Showing 0 of 0'
      : `Showing ${from}–${to} of ${total}`,
    summaryCount: (total, edited) => edited > 0
      ? `${total} params · ${edited} edited`
      : `${total} params`,
  }
};

const BSUI = (() => {
  const openPopovers = new Set();
  let globalListenersWired = false;
  let pendingFocusId = null;

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function dict() {
    return BSUI_I18N[curLang()] || BSUI_I18N.ru;
  }

  function formatEditsCount(n) {
    const t = dict();
    const count = Math.max(0, Math.round(Number(n) || 0));
    if (count === 0) return '';
    if (curLang() === 'en') return count === 1 ? t.editsOne : t.editsMany(count);
    const mod100 = count % 100;
    const mod10 = count % 10;
    if (mod100 >= 11 && mod100 <= 14) return t.editsMany(count);
    if (mod10 === 1) return count === 1 ? t.editsOne : `${count} правка`;
    if (mod10 >= 2 && mod10 <= 4) return t.editsFew(count);
    return t.editsMany(count);
  }

  function el(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined && text !== null) node.textContent = String(text);
    return node;
  }

  function wireGlobalPopoverDismiss() {
    if (globalListenersWired || typeof document === 'undefined' || typeof document.addEventListener !== 'function') return;
    globalListenersWired = true;
    document.addEventListener('click', e => {
      for (const pop of [...openPopovers]) {
        if (!pop.wrap || (typeof pop.wrap.contains === 'function' && pop.wrap.contains(e.target))) continue;
        pop.close();
      }
    });
    document.addEventListener('keydown', e => {
      if (e.key !== 'Escape' || openPopovers.size === 0) return;
      for (const pop of [...openPopovers]) {
        pop.close(true);
      }
    });
  }

  /**
   * Unified editor header (v1.3 Difficulty / Loot style):
   * Left: Title + status badge + optional scope badges + short consequence/scope description.
   * Right (single clean line): Enable toggle, Presets ▾ popover ("Apply to draft"), Save, Reset.
   */
  function createEditorHeader(opts = {}) {
    wireGlobalPopoverDismiss();
    const prefix = opts.prefix || 'bsu';

    const header = el('div', 'bsu-editor-hdr');
    const topRow = el('div', 'bsu-hdr-top');

    const left = el('div', 'bsu-hdr-left');
    const titleRow = el('div', 'bsu-hdr-title-row');

    let titleEl = opts.titleEl || (opts.titleId && typeof document !== 'undefined' ? document.getElementById(opts.titleId) : null);
    if (!titleEl) {
      titleEl = document.createElement('h2');
      if (opts.titleId) titleEl.id = opts.titleId;
      titleEl.setAttribute('tabindex', '-1');
    }
    titleEl.classList.add('bsu-hdr-title');

    const statusBadge = el('span', 'badge bsu-status-badge');
    if (opts.statusId) statusBadge.id = opts.statusId;

    const scopeBadges = [];
    titleRow.append(titleEl, statusBadge);
    if (Array.isArray(opts.badges)) {
      for (const b of opts.badges) {
        const badge = el('span', 'badge ' + (b.className || 'bsu-scope-badge'));
        if (b.id) badge.id = b.id;
        scopeBadges.push(badge);
        titleRow.append(badge);
      }
    }

    const dirtyBadge = el('span', 'badge warn bsu-dirty-badge');
    dirtyBadge.id = prefix + 'DirtyBadge';
    dirtyBadge.hidden = true;
    titleRow.append(dirtyBadge);

    const descEl = el('p', 'bsu-hdr-desc');
    if (opts.descId) descEl.id = opts.descId;

    left.append(titleRow, descEl);

    const actions = el('div', 'bsu-hdr-actions');

    // 1) Enable toggle pill (optional for read-only catalog screens)
    let onInput = null;
    let onLblSpan = null;
    if (opts.showEnable !== false) {
      const onWrap = el('label', 'bsu-toggle-pill');
      onInput = document.createElement('input');
      onInput.type = 'checkbox';
      onInput.className = 'bs-toggle';
      if (opts.onId) onInput.id = opts.onId;
      onLblSpan = el('span', 'bsu-toggle-lbl');
      if (opts.onLabelId) onLblSpan.id = opts.onLabelId;
      onWrap.append(onInput, onLblSpan);
      actions.append(onWrap);
      if (typeof opts.onToggle === 'function') {
        onInput.onchange = () => opts.onToggle(Boolean(onInput.checked));
      }
    }

    // 2) Presets ▾ popover with explicit "Apply to draft" button
    let presetSel = null;
    let presetTrigger = null;
    let presetApplyBtn = null;
    let presetPop = null;
    let presetPopTitle = null;
    let presetHintEl = null;
    let presetCloseFn = () => {};
    const presetOptEls = new Map();

    if (Array.isArray(opts.presets) && opts.presets.length > 0) {
      const popWrap = el('div', 'bsu-preset-wrap');
      presetTrigger = el('button', 'btn bsu-preset-btn');
      presetTrigger.type = 'button';
      presetTrigger.id = opts.presetBtnId || (prefix + 'PresetBtn');
      presetTrigger.setAttribute('aria-haspopup', 'true');
      presetTrigger.setAttribute('aria-expanded', 'false');

      presetPop = el('div', 'bsu-preset-pop');
      presetPop.id = prefix + 'PresetPop';
      presetPop.hidden = true;
      presetPop.setAttribute('role', 'dialog');

      presetPopTitle = el('strong', 'bsu-preset-pop-title');
      presetPopTitle.id = opts.presetLabelId || (prefix + 'PresetLbl');

      presetSel = document.createElement('select');
      presetSel.className = 'bsu-preset-select';
      if (opts.presetId) presetSel.id = opts.presetId;
      for (const p of opts.presets) {
        const opt = document.createElement('option');
        opt.value = p.value;
        if (p.optId) opt.id = p.optId;
        presetOptEls.set(p.value, opt);
        presetSel.append(opt);
      }

      presetHintEl = el('small', 'bsu-preset-hint');

      const popFoot = el('div', 'bsu-preset-foot');
      presetApplyBtn = el('button', 'btn primary bsu-preset-apply');
      presetApplyBtn.type = 'button';
      presetApplyBtn.id = opts.presetApplyId || (prefix + 'PresetApply');
      popFoot.append(presetApplyBtn);

      presetPop.append(presetPopTitle, presetSel, presetHintEl, popFoot);
      popWrap.append(presetTrigger, presetPop);
      actions.append(popWrap);

      const popHandle = {
        wrap: popWrap,
        close(returnFocus = false) {
          if (presetPop.hidden) return;
          presetPop.hidden = true;
          presetTrigger.setAttribute('aria-expanded', 'false');
          openPopovers.delete(popHandle);
          if (returnFocus && typeof presetTrigger.focus === 'function') {
            try { presetTrigger.focus(); } catch {}
          }
        },
        open() {
          for (const other of [...openPopovers]) {
            if (other !== popHandle) other.close();
          }
          presetPop.hidden = false;
          presetTrigger.setAttribute('aria-expanded', 'true');
          openPopovers.add(popHandle);
        },
      };
      presetCloseFn = popHandle.close;

      presetTrigger.onclick = e => {
        if (e && typeof e.stopPropagation === 'function') e.stopPropagation();
        if (presetPop.hidden) popHandle.open();
        else popHandle.close();
      };
      presetApplyBtn.onclick = () => {
        if (typeof opts.onApplyPreset === 'function') {
          opts.onApplyPreset(presetSel.value);
        }
        popHandle.close();
      };
    }

    // 3) Save + Discard buttons (synced with #bsUnsavedBar)
    let saveBtn = null;
    let discardBtn = null;
    if (opts.showSaveActions !== false) {
      saveBtn = el('button', 'btn primary bsu-save-btn');
      saveBtn.type = 'button';
      saveBtn.id = opts.saveBtnId || (prefix + 'SaveBtn');
      saveBtn.disabled = true;
      if (typeof opts.onSave === 'function') saveBtn.onclick = () => opts.onSave();

      discardBtn = el('button', 'btn bsu-discard-btn');
      discardBtn.type = 'button';
      discardBtn.id = opts.discardBtnId || (prefix + 'DiscardBtn');
      discardBtn.disabled = true;
      if (typeof opts.onDiscard === 'function') discardBtn.onclick = () => opts.onDiscard();

      actions.append(saveBtn, discardBtn);
    }

    if (Array.isArray(opts.extraActions)) {
      for (const node of opts.extraActions) {
        if (node) actions.append(node);
      }
    }

    topRow.append(left, actions);
    header.append(topRow);

    function localize(copy = {}) {
      const t = dict();
      if (copy.title !== undefined) titleEl.textContent = copy.title;
      if (copy.desc !== undefined) {
        descEl.textContent = copy.desc;
        descEl.hidden = !copy.desc;
      }
      if (onLblSpan) onLblSpan.textContent = copy.enable || t.enable;
      if (onInput) onInput.setAttribute('aria-label', copy.enable || t.enable);
      if (presetTrigger) presetTrigger.textContent = copy.presets || t.presets;
      if (presetPopTitle) presetPopTitle.textContent = copy.presetsTitle || t.presetsTitle;
      if (presetHintEl) presetHintEl.textContent = copy.presetHint || t.presetDraftHint;
      if (presetApplyBtn) presetApplyBtn.textContent = copy.applyToDraft || t.applyToDraft;
      if (copy.presetLabels && presetSel) {
        for (const [val, label] of Object.entries(copy.presetLabels)) {
          const opt = presetOptEls.get(val);
          if (opt) opt.textContent = label;
        }
      }
      if (saveBtn) saveBtn.textContent = copy.save || t.save;
      if (discardBtn) {
        discardBtn.textContent = copy.discard || t.discard;
        discardBtn.title = copy.discardTitle || t.discardTitle;
        discardBtn.setAttribute('aria-label', discardBtn.textContent + ' · ' + discardBtn.title);
      }
      dirtyBadge.textContent = copy.unsavedTag || t.unsavedTag;
    }

    function setStatus(text, tone = '') {
      statusBadge.textContent = text;
      statusBadge.className = 'badge bsu-status-badge' + (tone ? ' ' + tone : '');
    }

    function setDirtyState({ dirty = false, valid = true, saving = false } = {}) {
      dirtyBadge.hidden = !dirty;
      if (saveBtn) saveBtn.disabled = saving || !dirty || !valid;
      if (discardBtn) discardBtn.disabled = saving || !dirty;
    }

    function setLocked(locked) {
      if (onInput) onInput.disabled = locked;
      if (presetTrigger) presetTrigger.disabled = locked;
      if (presetSel) presetSel.disabled = locked;
      if (presetApplyBtn) presetApplyBtn.disabled = locked;
      if (locked) {
        if (saveBtn) saveBtn.disabled = true;
        if (discardBtn) discardBtn.disabled = true;
      }
    }

    return {
      el: header,
      titleEl,
      statusBadge,
      descEl,
      dirtyBadge,
      onInput,
      presetSel,
      presetTrigger,
      presetApplyBtn,
      presetPop,
      saveBtn,
      discardBtn,
      scopeBadges,
      closePresets: presetCloseFn,
      localize,
      setStatus,
      setDirtyState,
      setLocked,
    };
  }

  /**
   * Compact horizontal LIVE PREVIEW strip (v1.3 Loot / Difficulty style).
   */
  function createLiveSummary(opts = {}) {
    const wrap = el('div', 'bsu-live-summary');
    if (opts.id) wrap.id = opts.id;

    const head = el('div', 'bsu-live-head');
    const headLeft = el('div', 'bsu-live-head-left');
    const titleEl = el('span', 'bsu-live-title');
    if (opts.titleId) titleEl.id = opts.titleId;
    const baseNoteEl = el('span', 'bsu-live-base');
    if (opts.baseId) baseNoteEl.id = opts.baseId;
    headLeft.append(titleEl, baseNoteEl);

    const headRight = el('div', 'bsu-live-controls');
    if (Array.isArray(opts.controls)) {
      for (const c of opts.controls) if (c) headRight.append(c);
    }

    head.append(headLeft, headRight);

    const strip = el('div', 'bsu-live-strip');
    if (opts.cols) strip.dataset.cols = String(opts.cols);

    const colMap = new Map();
    if (Array.isArray(opts.items)) {
      for (const item of opts.items) {
        const col = el('div', 'bsu-live-col' + (item.className ? ' ' + item.className : ''));
        const lbl = el('span', 'bsu-live-lbl');
        if (item.labelId) lbl.id = item.labelId;
        const val = el('div', 'bsu-live-val');
        if (item.valueId) val.id = item.valueId;
        const sub = el('small', 'bsu-live-sub');
        if (item.subId) sub.id = item.subId;
        sub.hidden = true;
        col.append(lbl, val, sub);
        strip.append(col);
        colMap.set(item.key, { col, lbl, val, sub });
      }
    }

    const foot = el('div', 'bsu-live-foot');
    foot.hidden = true;

    wrap.append(head, strip, foot);

    function localize(copy = {}) {
      const t = dict();
      titleEl.textContent = copy.title || t.liveSummary;
      baseNoteEl.textContent = copy.baseNote || t.baseLayerDefault;
      if (copy.labels) {
        for (const [k, txt] of Object.entries(copy.labels)) {
          const c = colMap.get(k);
          if (c) c.lbl.textContent = txt;
        }
      }
    }

    function setMetric(key, valueText, optsMetric = {}) {
      const c = colMap.get(key);
      if (!c) return;
      c.val.textContent = valueText;
      c.val.className = 'bsu-live-val' + (optsMetric.tone ? ' is-' + optsMetric.tone : '');
      if (optsMetric.sub !== undefined) {
        c.sub.textContent = optsMetric.sub;
        c.sub.hidden = !optsMetric.sub;
      }
      if (optsMetric.label !== undefined) c.lbl.textContent = optsMetric.label;
    }

    function setFoot(text, tone = '') {
      foot.textContent = text || '';
      foot.hidden = !text;
      foot.className = 'bsu-live-foot' + (tone ? ' is-' + tone : '');
    }

    return { el: wrap, headRight, strip, cols: colMap, localize, setMetric, setFoot };
  }

  /**
   * 2-column responsive group card grid (>= 480px per group -> 2 cols, below -> 1 col).
   */
  function createGroupGrid(className) {
    return el('div', 'bsu-card-grid' + (className ? ' ' + className : ''));
  }

  /**
   * Independent vertical column stack for .bsu-card-grid.bsu-masonry layouts.
   */
  function createCardColumn(className) {
    return el('div', 'bsu-masonry-col' + (className ? ' ' + className : ''));
  }

  /**
   * Cohesive collapsible summary card header (<summary>) with chevron, title, and live parameter count badge.
   */
  function createSummaryHeader(opts = {}) {
    const sumEl = document.createElement('summary');
    sumEl.className = 'bsu-summary-hdr';
    if (opts.sumId) sumEl.id = opts.sumId;

    const left = el('span', 'bsu-summary-left');
    const chev = el('span', 'bsu-summary-chev');
    chev.setAttribute('aria-hidden', 'true');
    const titleEl = el('span', 'bsu-summary-title');
    if (opts.titleId) titleEl.id = opts.titleId;
    left.append(chev, titleEl);

    const countEl = el('span', 'badge bsu-table-count');
    if (opts.countId) countEl.id = opts.countId;
    countEl.hidden = true;

    sumEl.append(left, countEl);

    let lastTotal = 0;
    let lastEdited = 0;

    function paintCount() {
      countEl.hidden = lastTotal === 0;
      countEl.classList.toggle('has-edits', lastEdited > 0);
      countEl.textContent = lastTotal > 0 ? dict().summaryCount(lastTotal, lastEdited) : '';
    }

    function setTitle(text) {
      titleEl.textContent = text == null ? '' : String(text);
    }

    function setCount(total, edited = 0) {
      lastTotal = Math.max(0, Number(total) || 0);
      lastEdited = Math.max(0, Number(edited) || 0);
      paintCount();
    }

    function localize(title) {
      if (title !== undefined) setTitle(title);
      paintCount();
    }

    return { sumEl, titleEl, countEl, setTitle, setCount, localize };
  }

  function createGroupCard(opts = {}) {
    const card = el('div', 'bsu-group-card' + (opts.fullWidth ? ' bsu-card-full' : '') + (opts.className ? ' ' + opts.className : ''));
    if (opts.id) card.id = opts.id;

    const head = el('div', 'bsu-group-head');
    const titleWrap = el('div', 'bsu-group-title-wrap');
    const titleEl = document.createElement('h3');
    titleEl.className = 'bsu-group-title';
    if (opts.titleId) titleEl.id = opts.titleId;
    titleWrap.append(titleEl);

    let scopeBadge = null;
    if (opts.scopeBadgeId) {
      scopeBadge = el('span', 'badge bsu-scope-badge');
      scopeBadge.id = opts.scopeBadgeId;
      titleWrap.append(scopeBadge);
    }

    const countBadge = el('span', 'badge bsu-group-count');
    if (opts.countId) countBadge.id = opts.countId;
    countBadge.hidden = true;

    head.append(titleWrap, countBadge);

    const descEl = el('p', 'bsu-group-desc');
    if (opts.descId) descEl.id = opts.descId;
    descEl.hidden = true;

    const body = el('div', 'bsu-group-body' + (opts.bodyClass ? ' ' + opts.bodyClass : ''));

    card.append(head, descEl, body);

    function setHeader(title, desc, scopeText) {
      if (title !== undefined) titleEl.textContent = title;
      if (desc !== undefined) {
        descEl.textContent = desc;
        descEl.hidden = !desc;
      }
      if (scopeBadge && scopeText !== undefined) {
        scopeBadge.textContent = scopeText;
        scopeBadge.hidden = !scopeText;
      }
    }

    function setEditCount(n) {
      const count = Math.max(0, Number(n) || 0);
      card.classList.toggle('has-edits', count > 0);
      countBadge.hidden = count === 0;
      countBadge.textContent = count > 0 ? formatEditsCount(count) : '';
    }

    return { el: card, head, titleEl, descEl, countBadge, scopeBadge, body, setHeader, setEditCount };
  }

  /**
   * Parameter row with Name, Unit, visible "Base: ..." badge, two-way synced slider + numeric input
   * (never spoofing actual value via placeholder when a numeric base exists), explicit modified/error state,
   * and >= 32x32 px point reset button ↺.
   */
  function createParamRow(opts = {}) {
    const hasNumericBase = opts.baseValue !== null && opts.baseValue !== undefined;
    const baseStr = hasNumericBase ? String(opts.baseValue) : '';
    const defaultSlider = opts.defaultSlider !== undefined
      ? opts.defaultSlider
      : (hasNumericBase ? Number(opts.baseValue) : Number(opts.min ?? 0));
    const unit = opts.unit ?? '%';
    const step = opts.step ?? '1';
    const useSlider = opts.slider !== false && opts.min !== undefined && opts.max !== undefined;

    const row = el('div', 'bsu-param-row' + (opts.compact ? ' is-compact' : ''));
    if (opts.formulaId) row.setAttribute('data-formula-id', opts.formulaId);
    if (opts.fieldKey) row.setAttribute('data-field-key', opts.fieldKey);

    const top = el('div', 'bsu-param-top');
    const nameGroup = el('div', 'bsu-param-name-group');

    const lbl = document.createElement('label');
    lbl.className = 'bsu-param-lbl';
    if (opts.labelId) lbl.id = opts.labelId;
    if (opts.inputId) lbl.setAttribute('for', opts.inputId);

    const baseBadge = el('span', 'bsu-base-pill');
    if (opts.metaId) baseBadge.id = opts.metaId;

    const statePill = el('span', 'bsu-state-pill');
    statePill.hidden = true;

    let timingPill = null;
    if (opts.timingText !== undefined) {
      timingPill = el('span', 'bsu-timing-tag');
      timingPill.textContent = opts.timingText || '';
      timingPill.hidden = !opts.timingText;
      nameGroup.append(lbl, baseBadge, timingPill, statePill);
    } else {
      nameGroup.append(lbl, baseBadge, statePill);
    }

    const rangeMeta = el('small', 'bsu-param-range');
    if (opts.rangeText) rangeMeta.textContent = opts.rangeText;

    top.append(nameGroup, rangeMeta);

    const ctrlRow = el('div', 'bsu-param-ctrl');

    let rng = null;
    if (useSlider) {
      rng = document.createElement('input');
      rng.type = 'range';
      rng.className = 'bsu-slider';
      if (opts.rangeId) rng.id = opts.rangeId;
      rng.min = String(opts.min);
      rng.max = String(opts.max);
      rng.step = String(step);
      rng.value = String(defaultSlider);
      ctrlRow.append(rng);
    }

    const numWrap = el('div', 'bsu-num-wrap');
    const num = document.createElement('input');
    num.type = 'number';
    num.className = 'bsu-num-input';
    if (opts.inputId) num.id = opts.inputId;
    if (opts.min !== undefined) num.min = String(opts.min);
    if (opts.max !== undefined) num.max = String(opts.max);
    num.step = String(step);
    num.inputMode = String(step).includes('.') ? 'decimal' : 'numeric';
    if (hasNumericBase) {
      num.value = baseStr;
    } else if (opts.emptyPlaceholder) {
      num.placeholder = opts.emptyPlaceholder;
    }
    numWrap.append(num);

    let unitEl = null;
    if (unit) {
      unitEl = el('span', 'bsu-unit', unit);
      numWrap.append(unitEl);
    }
    ctrlRow.append(numWrap);

    const resetBtn = el('button', 'bsu-reset-btn');
    resetBtn.type = 'button';
    if (globalThis.bsSprites) resetBtn.append(bsSprites.glyph('undo', 16));
    else resetBtn.textContent = '↺';
    resetBtn.disabled = true;
    ctrlRow.append(resetBtn);

    const hintEl = el('small', 'bsu-param-hint');
    if (opts.hintId) hintEl.id = opts.hintId;
    hintEl.hidden = true;

    const errEl = el('small', 'bsu-param-err');
    if (opts.errId) errEl.id = opts.errId;
    errEl.setAttribute('role', 'alert');
    errEl.hidden = true;

    row.append(top, ctrlRow, hintEl, errEl);

    function emitChange(raw) {
      if (typeof opts.onChange === 'function') opts.onChange(raw);
    }

    if (rng) {
      rng.oninput = () => {
        const val = String(rng.value);
        num.value = val;
        const isNeutral = hasNumericBase && Number(val) === Number(opts.baseValue);
        emitChange(isNeutral ? '' : val);
      };
    }

    num.oninput = () => {
      const raw = String(num.value ?? '');
      const trimmed = raw.trim();
      const isNeutral = hasNumericBase && trimmed !== '' && Number(trimmed.replace(',', '.')) === Number(opts.baseValue);
      emitChange(trimmed === '' || isNeutral ? '' : raw);
    };

    num.onblur = () => {
      if (hasNumericBase && String(num.value ?? '').trim() === '') {
        num.value = baseStr;
        if (rng) rng.value = String(defaultSlider);
      }
    };

    resetBtn.onclick = () => {
      num.value = hasNumericBase ? baseStr : '';
      if (rng) rng.value = String(defaultSlider);
      emitChange('');
    };

    function sync(draftVal, errText, locked = false) {
      const raw = String(draftVal ?? '');
      const trimmed = raw.trim();
      const modified = trimmed !== '';
      const targetDisplay = modified ? raw : (hasNumericBase ? baseStr : '');

      if (num.value !== targetDisplay) num.value = targetDisplay;
      if (rng) {
        if (!modified) {
          rng.value = String(defaultSlider);
        } else {
          const n = Number(trimmed.replace(',', '.'));
          if (Number.isFinite(n) && n >= Number(rng.min) && n <= Number(rng.max)) {
            rng.value = String(n);
          }
        }
      }

      const hasErr = Boolean(errText);
      row.classList.toggle('is-modified', modified && !hasErr);
      row.classList.toggle('is-error', hasErr);

      const t = dict();
      if (modified) {
        if (!hasNumericBase && opts.zeroStateText && Number(trimmed.replace(',', '.')) === 0) {
          statePill.textContent = opts.zeroStateText;
          statePill.className = 'bsu-state-pill is-warn';
        } else {
          statePill.textContent = t.stateEdited;
          statePill.className = 'bsu-state-pill is-edited';
        }
        statePill.hidden = false;
      } else if (!hasNumericBase) {
        statePill.textContent = opts.emptyStateText || t.stateNoCap;
        statePill.className = 'bsu-state-pill is-neutral';
        statePill.hidden = false;
      } else {
        statePill.textContent = '';
        statePill.hidden = true;
      }

      resetBtn.disabled = locked || !modified;
      resetBtn.classList.toggle('is-active', modified && !locked);
      num.disabled = locked;
      if (rng) rng.disabled = locked;

      errEl.textContent = errText || '';
      errEl.hidden = !hasErr;
      if (hasErr) {
        num.setAttribute('aria-invalid', 'true');
        if (opts.errId) num.setAttribute('aria-describedby', opts.errId);
      } else {
        num.removeAttribute('aria-invalid');
        num.removeAttribute('aria-describedby');
      }
    }

    function localize(copy = {}) {
      const t = dict();
      if (copy.label !== undefined) {
        lbl.textContent = copy.label;
        num.setAttribute('aria-label', copy.label);
        if (rng) rng.setAttribute('aria-label', copy.label);
        resetBtn.setAttribute('aria-label', copy.resetAria || t.resetAria(copy.label));
        resetBtn.title = copy.resetAria || t.resetAria(copy.label);
      }
      const effUnit = copy.unit !== undefined ? copy.unit : unit;
      if (copy.baseText !== undefined) {
        baseBadge.textContent = copy.baseText;
        baseBadge.hidden = !copy.baseText;
      } else if (hasNumericBase) {
        const sep = effUnit && effUnit.length > 1 ? ' ' : '';
        baseBadge.textContent = `${t.basePrefix} ${baseStr}${effUnit ? sep + effUnit : ''}`;
        baseBadge.hidden = false;
      }
      if (copy.rangeText !== undefined) rangeMeta.textContent = copy.rangeText;
      if (copy.unit !== undefined && unitEl) unitEl.textContent = copy.unit;
      if (copy.hint !== undefined) {
        hintEl.textContent = copy.hint;
        hintEl.hidden = !copy.hint;
      }
      if (copy.emptyPlaceholder !== undefined && !hasNumericBase) {
        num.placeholder = copy.emptyPlaceholder;
      }
      if (copy.emptyStateText !== undefined) opts.emptyStateText = copy.emptyStateText;
      if (copy.zeroStateText !== undefined) opts.zeroStateText = copy.zeroStateText;
      if (copy.timingText !== undefined && timingPill) {
        timingPill.textContent = copy.timingText || '';
        timingPill.hidden = !copy.timingText;
      }
    }

    return { el: row, lbl, baseBadge, timingPill, statePill, rangeMeta, rng, num, unitEl, resetBtn, hintEl, errEl, sync, localize };
  }

  /**
   * Notice / Warning / Info callout block.
   */
  function createNotice(opts = {}) {
    const box = el('div', 'bsu-notice' + (opts.tone ? ' is-' + opts.tone : ' is-info'));
    if (opts.id) box.id = opts.id;
    if (opts.role) box.setAttribute('role', opts.role);
    if (opts.hidden) box.hidden = true;
    const textEl = el('span', 'bsu-notice-text');
    if (opts.textId) textEl.id = opts.textId;
    box.append(textEl);
    let actionBtn = null;
    if (opts.retryId) {
      actionBtn = el('button', 'btn-sm bsu-notice-btn');
      actionBtn.type = 'button';
      actionBtn.id = opts.retryId;
      if (typeof opts.onAction === 'function') actionBtn.onclick = opts.onAction;
      box.append(actionBtn);
    }
    return {
      el: box,
      textEl,
      actionBtn,
      set(text, visible, tone) {
        if (text !== undefined) textEl.textContent = text;
        if (visible !== undefined) box.hidden = !visible;
        if (tone) box.className = 'bsu-notice is-' + tone;
      },
    };
  }

  /**
   * Reusable pager that automatically hides itself when totalPages <= 1.
   */
  function createPager(opts = {}) {
    const wrap = el('div', 'bsu-pager');
    if (opts.id) wrap.id = opts.id;
    const prevBtn = el('button', 'btn-sm bsu-pager-btn');
    prevBtn.type = 'button';
    if (opts.prevId) prevBtn.id = opts.prevId;
    prevBtn.disabled = true;

    const infoOut = document.createElement('output');
    infoOut.className = 'bsu-pager-info';
    if (opts.infoId) infoOut.id = opts.infoId;
    infoOut.setAttribute('aria-live', 'polite');
    infoOut.textContent = '1 / 1';

    const nextBtn = el('button', 'btn-sm bsu-pager-btn');
    nextBtn.type = 'button';
    if (opts.nextId) nextBtn.id = opts.nextId;
    nextBtn.disabled = true;

    if (typeof opts.onPrev === 'function') prevBtn.onclick = opts.onPrev;
    if (typeof opts.onNext === 'function') nextBtn.onclick = opts.onNext;

    wrap.append(prevBtn, infoOut, nextBtn);

    function update(page, totalPages, loading = false) {
      const tp = Math.max(1, Number(totalPages) || 1);
      const p = Math.min(Math.max(1, Number(page) || 1), tp);
      infoOut.textContent = `${p} / ${tp}`;
      prevBtn.disabled = loading || p <= 1;
      nextBtn.disabled = loading || p >= tp;
      wrap.hidden = tp <= 1;
    }

    function localize(copy = {}) {
      const t = dict();
      prevBtn.textContent = copy.prev || t.previous;
      nextBtn.textContent = copy.next || t.next;
    }

    return { el: wrap, prevBtn, infoOut, nextBtn, update, localize };
  }

  /**
   * Format honest slice range "Показано 1–12 из N" / "Showing 1–12 of N".
   */
  function formatRange(page, pageSize, shownCount, totalCount) {
    const t = dict();
    const total = Math.max(0, Number(totalCount) || 0);
    const shown = Math.max(0, Number(shownCount) || 0);
    if (total === 0 || shown === 0) return t.showingRange(0, 0, total);
    const from = (Math.max(1, Number(page) || 1) - 1) * Math.max(1, Number(pageSize) || 12) + 1;
    const to = Math.min(total, from + shown - 1);
    return t.showingRange(from, to, total);
  }

  /**
   * Focus and highlight a formula parameter row/input after navigating from the Formulas catalog.
   */
  function focusField(targetIdOrFormulaId, root) {
    if (!targetIdOrFormulaId || typeof document === 'undefined') return false;
    const scope = root || document;
    let target = null;
    if (typeof scope.querySelector === 'function') {
      const safe = typeof CSS !== 'undefined' && typeof CSS.escape === 'function'
        ? CSS.escape(targetIdOrFormulaId)
        : String(targetIdOrFormulaId).replace(/["\\]/g, '');
      target = scope.querySelector(`[data-formula-id="${safe}"]`)
        || document.getElementById(targetIdOrFormulaId);
    } else {
      target = document.getElementById(targetIdOrFormulaId);
    }
    if (!target) return false;

    // Open any ancestor <details> so the target becomes visible.
    let cur = target.parentElement;
    while (cur) {
      if (cur.tagName === 'DETAILS') cur.open = true;
      cur = cur.parentElement;
    }

    const rowEl = (typeof target.closest === 'function' && target.closest('.bsu-param-row')) || target;
    if (typeof rowEl.scrollIntoView === 'function') {
      try { rowEl.scrollIntoView({ behavior: 'smooth', block: 'center' }); } catch {}
    }
    rowEl.classList?.remove('bsu-focus-pulse');
    rowEl.classList?.add('bsu-focus-pulse');
    setTimeout(() => rowEl.classList?.remove('bsu-focus-pulse'), 2200);

    const inputEl = target.tagName === 'INPUT' || target.tagName === 'SELECT'
      ? target
      : (typeof rowEl.querySelector === 'function' ? rowEl.querySelector('input[type="number"], select, input') : null);
    if (inputEl && typeof inputEl.focus === 'function') {
      try { inputEl.focus({ preventScroll: true }); } catch {}
    }
    return true;
  }

  function queueFocusField(targetIdOrFormulaId) {
    pendingFocusId = targetIdOrFormulaId || null;
  }

  function consumeFocusField(root) {
    if (!pendingFocusId) return false;
    const id = pendingFocusId;
    if (focusField(id, root)) {
      pendingFocusId = null;
      return true;
    }
    return false;
  }

  return {
    el,
    dict,
    curLang,
    formatEditsCount,
    formatRange,
    createEditorHeader,
    createLiveSummary,
    createGroupGrid,
    createCardColumn,
    createGroupCard,
    createSummaryHeader,
    createParamRow,
    createNotice,
    createPager,
    focusField,
    queueFocusField,
    consumeFocusField,
  };
})();

if (typeof window !== 'undefined') window.BSUI = BSUI;
