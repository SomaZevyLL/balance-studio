// Balance Studio V14-42 Divination cards (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + apiRequest() exclusively, never resets studioSignal.
const V14_CARDS_I18N = {
  ru: {
    btn: 'Карточки',
    title: 'Карточки гадания',
    desc: 'Каталог всех карточек гадания и до 32 добавочных правил выпадения или обмена (до 100 б.п. = 1%).',
    main: 'Карта',
    second: 'Область',
    more: 'Дополнительный обмен',
    on: 'Включить',
    chance: 'Шанс за убийство',
    bpsUnit: 'б.п.',
    refresh: 'Обновить',
    retry: 'Повторить',
    search: 'Поиск',
    searchPh: 'Поиск карты, награды или области…',
    addRule: 'Добавить правило',
    removeBtn: 'Убрать',
    noResults: 'Ничего не найдено',
    noExchange: 'Без дополнительного обмена',
    pickCard: 'Выберите карту',
    pickArea: 'Выберите область',
    minTierLbl: 'Мин. ступень (1…16)',
    bpsRange: '0…100 б.п. (до 1%)',
    bpsHint: bps => `100 б.п. = 1% · текущее: ${Number(bps || 0)} б.п. (${(Number(bps || 0) / 100).toFixed(2)}% за убийство)`,
    rewardBaseLbl: 'Валюта обмена',
    rewardCountLbl: 'Количество',
    separateRecipeWarn: 'Внимание: это отдельный дополнительный рецепт торговца за полную стопку карт. Родная сдача набора не изменяется.',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правил',
    liveTitle: 'Живой итог черновика',
    liveBase: 'База: 0 б.п. (только родные таблицы карточек)',
    liveMetricRules: 'Правила выпадения',
    liveMetricChance: 'Шанс черновика',
    liveMetricCard: 'Выбранная карточка',
    liveCardNone: 'Выберите карту в каталоге',
    liveCardMeta: (stack, reward, cnt) => `Стопка ×${stack} · ${reward} ×${cnt}`,
    liveRulesOff: 'Раздел выключен',
    liveRulesActive: n => `Активных правил: ${n}`,
    nativeAreasLbl: 'Родные области карты (клик заполняет правило):',
    nativeAreasEmpty: 'У выбранной карты нет привязанных областей Атласа.',
    draftCardTitle: 'Новое правило',
    draftCardDesc: 'Клик по карточке слева заполняет черновик, родные области и минимальную ступень.',
    rulesCardTitle: 'Настроенные правила',
    rulesCardDesc: 'Добавочные шансы суммируются поверх родных таблиц.',
    catalogTitle: 'Каталог карточек гадания',
    catalogDesc: total => `Всего карточек в каталоге: ${total}. Кликните строку, чтобы заполнить черновик.`,
    limitReached: 'Достигнут лимит 32 правил.',
    duplicatePair: 'Для этой пары карты и области уже есть правило.',
    thCard: 'Карта',
    thArea: 'Область',
    thTier: 'Ступень',
    thChance: 'Шанс',
    thExchange: 'Доп. обмен',
    thAction: 'Действие',
    thStack: 'Стопка',
    thReward: 'Родная награда',
    thAreas: 'Области',
    rulesRegion: 'Настроенные правила карточек гадания',
    catalogRegion: 'Каталог карточек и наград',
    previewEmpty: 'Правила пока не добавлены.',
    errChance: 'Введите целое число от 0 до 100 б.п. (шаг 0.01%).',
    errTier: 'Введите целую ступень от 1 до 16.',
    errLoad: 'Не удалось загрузить карточки гадания.',
    errSave: 'Не удалось сохранить карточки гадания.',
    errConflict: 'Конфликт правил, дубль пары, цикл обмена или устаревшая версия.',
    toastSaved: 'Настройки карточек гадания сохранены.',
    resetAria: 'Вернуть 0 б.п.',
    countBadge: (n, max) => `${n} / ${max}`,
  },
  en: {
    btn: 'Cards',
    title: 'Divination cards',
    desc: 'Catalog of all divination cards and up to 32 additive drop or bonus exchange rules (up to 100 bps = 1%).',
    main: 'Card',
    second: 'Area',
    more: 'Bonus exchange',
    on: 'Enable',
    chance: 'Chance per kill',
    bpsUnit: 'bps',
    refresh: 'Refresh',
    retry: 'Retry',
    search: 'Search',
    searchPh: 'Search card, reward or area…',
    addRule: 'Add rule',
    removeBtn: 'Remove',
    noResults: 'No results',
    noExchange: 'No bonus exchange',
    pickCard: 'Select a card',
    pickArea: 'Select an area',
    minTierLbl: 'Min tier (1…16)',
    bpsRange: '0…100 bps (up to 1%)',
    bpsHint: bps => `100 bps = 1% · current: ${Number(bps || 0)} bps (${(Number(bps || 0) / 100).toFixed(2)}% per kill)`,
    rewardBaseLbl: 'Exchange currency',
    rewardCountLbl: 'Count',
    separateRecipeWarn: 'Warning: this adds a separate bonus vendor recipe for a full card stack. Native set turn-in stays unchanged.',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no rules',
    liveTitle: 'Live draft outcome',
    liveBase: 'Base: 0 bps (native card tables only)',
    liveMetricRules: 'Drop rules',
    liveMetricChance: 'Draft chance',
    liveMetricCard: 'Selected card',
    liveCardNone: 'Pick a card from the catalog',
    liveCardMeta: (stack, reward, cnt) => `Stack ×${stack} · ${reward} ×${cnt}`,
    liveRulesOff: 'Section disabled',
    liveRulesActive: n => `Active rules: ${n}`,
    nativeAreasLbl: 'Native card areas (click to fill rule):',
    nativeAreasEmpty: 'The selected card has no native Atlas areas listed.',
    draftCardTitle: 'New rule',
    draftCardDesc: 'Click a card on the left to fill the draft, its native areas, and minimum tier.',
    rulesCardTitle: 'Configured rules',
    rulesCardDesc: 'Additive drop chances apply on top of native card tables.',
    catalogTitle: 'Divination card catalog',
    catalogDesc: total => `Total cards in catalog: ${total}. Click a row to populate the rule draft.`,
    limitReached: 'Maximum of 32 rules reached.',
    duplicatePair: 'A rule for this card and area already exists.',
    thCard: 'Card',
    thArea: 'Area',
    thTier: 'Tier',
    thChance: 'Chance',
    thExchange: 'Bonus exchange',
    thAction: 'Action',
    thStack: 'Stack',
    thReward: 'Native reward',
    thAreas: 'Areas',
    rulesRegion: 'Configured divination card rules',
    catalogRegion: 'Native divination card rewards and areas',
    previewEmpty: 'No rules configured yet.',
    errChance: 'Enter a whole number from 0 to 100 bps (0.01% step).',
    errTier: 'Enter a whole tier from 1 to 16.',
    errLoad: 'Could not load divination cards.',
    errSave: 'Could not save divination cards.',
    errConflict: 'Rule conflict, duplicate pair, exchange cycle, or stale version.',
    toastSaved: 'Divination card settings saved.',
    resetAria: 'Reset to 0 bps',
    countBadge: (n, max) => `${n} / ${max}`,
  }
};

const v14Cards = (() => {
  const VIEW_KEY = 'v1442';
  const SLUG = 'cards';
  const API_URL = '/api/v14/cards';
  const CATALOG_URL = '/api/v14/cards/catalog';
  const MAX_RULES = 32;

  let mounted = false;
  let loaded = false;
  let active = false;
  let viewSignal = undefined;
  let localCtrl = null;
  let catCtrl = null;
  let reqGen = 0;
  let catGen = 0;
  let saving = false;
  let loadFailed = false;
  let detailsOpen = false;
  let navWired = false;
  let version = 0;

  let meta = { cards: 0, areas: 0, chanceUnit: 'bps', maxChanceBps: 100, bases: [] };
  let catalogRows = [];
  let catalogTotal = 0;
  let catalogPage = 1;
  let catalogQuery = '';
  let knownCardNames = new Map();
  let knownCardsById = new Map();
  let last = { enabled: false, rules: [] };
  let draft = { enabled: false, rules: [] };

  let selCardId = '';
  let selAreaId = '';
  let tierRaw = '1';
  let bpsRaw = '0';
  let selRewardBase = '';
  let countRaw = '1';
  const ui = {};

  const curLang = () => (typeof lang !== 'undefined' && lang === 'en' ? 'en' : 'ru');
  const T = () => V14_CARDS_I18N[curLang()];
  const cloneRule = r => ({
    cardId: String(r.cardId || ''),
    areaId: String(r.areaId || ''),
    minTier: Number(r.minTier || 1),
    chanceBps: Number(r.chanceBps || 0),
    rewardBase: r.rewardBase || null,
    count: Number(r.count || 1),
  });
  const cloneCfg = c => ({ enabled: Boolean(c?.enabled), rules: Array.isArray(c?.rules) ? c.rules.map(cloneRule) : [] });
  const isDirty = () => loaded && JSON.stringify(draft) !== JSON.stringify(last);

  function toastMsg(msg, tone) {
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function cancelLocal() {
    reqGen++;
    catGen++;
    if (localCtrl) { try { localCtrl.abort(); } catch {} localCtrl = null; }
    if (catCtrl) { try { catCtrl.abort(); } catch {} catCtrl = null; }
  }

  function notifyChanged() {
    paintHeaderAndLive();
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
    if (typeof studioNav !== 'undefined' && typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
  }

  function discardDraft() {
    draft = cloneCfg(last);
    paint();
    notifyChanged();
  }

  function wireNav() {
    if (navWired || typeof studioNav === 'undefined') return;
    navWired = true;
    studioNav.baseline(VIEW_KEY, () => cloneCfg(draft));
    studioNav.register(VIEW_KEY, {
      save: saveChanges,
      discard: async () => discardDraft(),
    });
  }

  function baseNameOf(id) {
    if (!id) return '';
    const list = Array.isArray(meta?.bases) ? meta.bases : [];
    const hit = list.find(b => b.id === id);
    return hit?.name || 'Currency';
  }

  function cardDisplayName(id) {
    return knownCardNames.get(id) || id.split('/').pop() || 'Card';
  }

  function currentCardRecord() {
    return catalogRows.find(r => r.id === selCardId) || knownCardsById.get(selCardId) || null;
  }

  function selectCardRecord(card) {
    if (!card) return;
    selCardId = card.id;
    const firstArea = Array.isArray(card.areas) && card.areas.length > 0 ? card.areas[0] : null;
    selAreaId = firstArea ? firstArea.id : '';
    tierRaw = String(firstArea?.minTier || 1);
    if (ui.tierIn) ui.tierIn.value = tierRaw;
    paintSelectors();
    paintCatalog();
    paintHeaderAndLive();
  }

  async function loadCatalog(page) {
    catGen++;
    const myGen = catGen;
    if (catCtrl) { try { catCtrl.abort(); } catch {} catCtrl = null; }
    catCtrl = typeof AbortController !== 'undefined' ? new AbortController() : null;

    const params = new URLSearchParams();
    if (catalogQuery.trim()) params.set('q', catalogQuery.trim().slice(0, 80));
    params.set('page', String(Math.max(1, page || 1)));

    let res;
    try {
      res = await apiRequest(`${CATALOG_URL}?${params.toString()}`, { method: 'GET', signal: catCtrl?.signal });
    } catch {
      res = { ok: false, status: 0 };
    }
    if (!active || myGen !== catGen) return;
    if (!res || !res.ok || !res.data || res.data.ok === false) return;

    catalogRows = Array.isArray(res.data.rows) ? res.data.rows : [];
    catalogTotal = Number(res.data.total || 0);
    catalogPage = Number(res.data.page || 1);
    for (const r of catalogRows) {
      if (r.id && r.name) {
        knownCardNames.set(r.id, r.name);
        knownCardsById.set(r.id, r);
      }
    }
    if (!selCardId && catalogRows.length > 0) {
      selCardId = catalogRows[0].id;
      if (catalogRows[0].areas?.length > 0) {
        selAreaId = catalogRows[0].areas[0].id;
        tierRaw = String(catalogRows[0].areas[0].minTier || 1);
      }
    }
    paintCatalog();
    paintSelectors();
    paintHeaderAndLive();
  }

  async function loadData(preserveDraft) {
    cancelLocal();
    const myGen = reqGen;
    localCtrl = typeof AbortController !== 'undefined' ? new AbortController() : null;
    loadFailed = false;
    paint();

    let res;
    try {
      res = await apiRequest(API_URL, { method: 'GET', signal: localCtrl?.signal || viewSignal });
    } catch {
      res = { ok: false, status: 0 };
    }
    if (!active || myGen !== reqGen) return;
    if (!res || !res.ok || !res.data || res.data.ok === false) {
      loadFailed = true;
      paint();
      return;
    }

    version = Number(res.data.version || 0);
    meta = res.data.meta && typeof res.data.meta === 'object' ? res.data.meta : meta;
    last = cloneCfg(res.data.config || { enabled: false, rules: [] });
    if (!preserveDraft) draft = cloneCfg(last);
    loaded = true;
    wireNav();
    if (!preserveDraft && typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline(VIEW_KEY, cloneCfg(last));
    }
    paint();
    notifyChanged();
    loadCatalog(catalogPage);
  }

  async function saveChanges() {
    if (saving || !loaded) return false;
    saving = true;
    paintHeaderAndLive();
    const body = { version, config: cloneCfg(draft) };
    let res;
    try {
      res = await apiRequest(API_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
      });
    } catch {
      res = { ok: false, status: 0 };
    }
    saving = false;

    if (!res || !res.ok || !res.data || res.data.ok === false) {
      if (res?.status === 409) {
        if (typeof res.data?.version === 'number') version = res.data.version;
        toastMsg(T().errConflict, 'err');
      } else {
        toastMsg(res?.data?.error || T().errSave, 'err');
      }
      paint();
      return false;
    }

    version = Number(res.data.version || version);
    const accepted = cloneCfg(res.data.config || body.config);
    last = cloneCfg(accepted);
    draft = cloneCfg(accepted);
    if (res.data.meta) meta = res.data.meta;
    if (typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline(VIEW_KEY, cloneCfg(accepted));
    }
    notifyChanged();
    paint();
    toastMsg(T().toastSaved, 'ok');
    return true;
  }

  function validateBps() {
    const trimmed = String(bpsRaw ?? '').trim();
    if (!/^\d+$/.test(trimmed)) return { ok: false, value: 0 };
    const n = Number(trimmed);
    if (!Number.isInteger(n) || n < 0 || n > 100) return { ok: false, value: 0 };
    return { ok: true, value: n };
  }

  function validateTier() {
    const trimmed = String(tierRaw ?? '').trim();
    if (!/^\d+$/.test(trimmed)) return { ok: false, value: 1 };
    const n = Number(trimmed);
    if (!Number.isInteger(n) || n < 1 || n > 16) return { ok: false, value: 1 };
    return { ok: true, value: n };
  }

  function addRule() {
    const t = T();
    if (draft.rules.length >= MAX_RULES) {
      toastMsg(t.limitReached, 'err');
      return false;
    }
    const tierChk = validateTier();
    const bpsChk = validateBps();
    const cnt = /^\d+$/.test(countRaw.trim()) ? Number(countRaw.trim()) : 1;
    if (!tierChk.ok) {
      toastMsg(t.errTier, 'err');
      return false;
    }
    if (!bpsChk.ok) {
      toastMsg(t.errChance, 'err');
      return false;
    }
    if (!selCardId || !selAreaId.trim()) return false;
    if (draft.rules.some(r => r.cardId === selCardId && r.areaId === selAreaId.trim())) {
      toastMsg(t.duplicatePair, 'err');
      return false;
    }
    draft.rules.push({
      cardId: selCardId,
      areaId: selAreaId.trim(),
      minTier: tierChk.value,
      chanceBps: bpsChk.value,
      rewardBase: selRewardBase || null,
      count: Math.max(1, cnt),
    });
    paint();
    notifyChanged();
    return true;
  }

  function paintNativeAreaChips() {
    if (!ui.nativeAreasWrap) return;
    const t = T();
    const curCard = currentCardRecord();
    const areas = curCard && Array.isArray(curCard.areas) ? curCard.areas : [];
    if (areas.length === 0) {
      const span = document.createElement('span');
      span.className = 'muted';
      span.textContent = t.nativeAreasEmpty;
      ui.nativeAreasWrap.replaceChildren(span);
      return;
    }
    const chips = areas.map(a => {
      const btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'bsu-chip' + (a.id === selAreaId ? ' is-active' : '');
      const lbl = a.name ? `${a.name} (T${a.minTier}+)` : `${a.id} (T${a.minTier}+)`;
      btn.textContent = lbl;
      btn.title = a.id;
      btn.onclick = () => {
        selAreaId = a.id;
        if (a.minTier) {
          tierRaw = String(a.minTier);
          if (ui.tierIn) ui.tierIn.value = tierRaw;
        }
        paintSelectors();
        paintHeaderAndLive();
      };
      return btn;
    });
    ui.nativeAreasWrap.replaceChildren(...chips);
  }

  function paintSelectors() {
    if (!ui.cardSel || !ui.areaSel || !ui.rewardSel) return;
    const t = T();
    ui.cardSel.replaceChildren();
    const pickOpt = document.createElement('option');
    pickOpt.value = '';
    pickOpt.textContent = t.pickCard;
    ui.cardSel.append(pickOpt);

    const listedIds = new Set();
    const selRec = currentCardRecord();
    if (selRec && !catalogRows.some(r => r.id === selRec.id)) {
      const o = document.createElement('option');
      o.value = selRec.id;
      o.textContent = `${selRec.name} (×${selRec.stack})`;
      o.selected = true;
      listedIds.add(selRec.id);
      ui.cardSel.append(o);
    }
    for (const r of catalogRows) {
      if (listedIds.has(r.id)) continue;
      listedIds.add(r.id);
      const o = document.createElement('option');
      o.value = r.id;
      o.textContent = `${r.name} (×${r.stack})`;
      if (r.id === selCardId) o.selected = true;
      ui.cardSel.append(o);
    }

    ui.areaSel.replaceChildren();
    const areas = selRec && Array.isArray(selRec.areas) ? selRec.areas : [];
    const pickArea = document.createElement('option');
    pickArea.value = '';
    pickArea.textContent = t.pickArea;
    ui.areaSel.append(pickArea);
    for (const a of areas) {
      const o = document.createElement('option');
      o.value = a.id;
      o.textContent = a.name ? `${a.name} (T${a.minTier}+)` : `${a.id} (T${a.minTier}+)`;
      if (a.id === selAreaId) o.selected = true;
      ui.areaSel.append(o);
    }

    ui.rewardSel.replaceChildren();
    const noneOpt = document.createElement('option');
    noneOpt.value = '';
    noneOpt.textContent = t.noExchange;
    ui.rewardSel.append(noneOpt);
    for (const b of Array.isArray(meta?.bases) ? meta.bases : []) {
      const o = document.createElement('option');
      o.value = b.id;
      o.textContent = b.name;
      if (b.id === selRewardBase) o.selected = true;
      ui.rewardSel.append(o);
    }

    paintNativeAreaChips();
  }

  function paintRules() {
    if (!ui.rulesBody) return;
    const t = T();
    ui.rulesBody.replaceChildren();
    if (ui.rulesCard) ui.rulesCard.setEditCount(draft.rules.length);
    if (draft.rules.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 6;
      td.className = 'muted';
      td.textContent = t.previewEmpty;
      tr.append(td);
      ui.rulesBody.append(tr);
      return;
    }
    draft.rules.forEach((r, idx) => {
      const tr = document.createElement('tr');
      const bps = Number(r.chanceBps || 0);
      const exText = r.rewardBase ? `${baseNameOf(r.rewardBase)} ×${r.count}` : '—';
      for (const txt of [
        cardDisplayName(r.cardId),
        r.areaId,
        `T${r.minTier}+`,
        `${bps} ${t.bpsUnit} (${(bps / 100).toFixed(2)}%)`,
        exText,
      ]) {
        const td = document.createElement('td');
        td.textContent = txt;
        tr.append(td);
      }
      const actTd = document.createElement('td');
      const del = document.createElement('button');
      del.type = 'button';
      del.className = 'btn-sm danger';
      del.textContent = t.removeBtn;
      del.disabled = saving;
      del.onclick = () => { draft.rules.splice(idx, 1); paint(); notifyChanged(); };
      actTd.append(del);
      tr.append(actTd);
      ui.rulesBody.append(tr);
    });
  }

  function paintCatalog() {
    if (!ui.catBody) return;
    const t = T();
    const totalCards = Number(meta?.cards || catalogTotal || 0);
    if (ui.catCard) ui.catCard.setHeader(t.catalogTitle, t.catalogDesc(totalCards));
    ui.catBody.replaceChildren();
    if (catalogRows.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 4;
      td.className = 'muted';
      td.textContent = t.noResults;
      tr.append(td);
      ui.catBody.append(tr);
    } else {
      for (const r of catalogRows) {
        const tr = document.createElement('tr');
        tr.className = 'is-clickable' + (r.id === selCardId ? ' is-selected' : '');
        tr.setAttribute('tabindex', '0');
        tr.onclick = () => selectCardRecord(r);
        tr.onkeydown = e => {
          if (e.key === 'Enter' || e.key === ' ') {
            e.preventDefault();
            selectCardRecord(r);
          }
        };
        const areasTxt = (r.areas || []).map(a => a.name ? `${a.name} (T${a.minTier})` : `${a.id} (T${a.minTier})`).join(', ') || '—';
        for (const txt of [
          String(r.name || ''),
          String(r.stack || 1),
          `${r.reward || ''} ×${r.count || 1}`,
          areasTxt,
        ]) {
          const td = document.createElement('td');
          td.textContent = txt;
          tr.append(td);
        }
        ui.catBody.append(tr);
      }
    }
    const totalPages = Math.max(1, Math.ceil(catalogTotal / 12));
    if (ui.catPager) ui.catPager.update(catalogPage, totalPages);
  }

  function paintHeaderAndLive() {
    const t = T();
    const bpsChk = validateBps();
    const tierChk = validateTier();

    if (ui.hdr) {
      if (ui.hdr.onInput) {
        ui.hdr.onInput.checked = Boolean(draft.enabled);
        ui.hdr.onInput.disabled = saving;
      }
      if (!draft.enabled) ui.hdr.setStatus(t.statusOff, '');
      else if (draft.rules.length > 0) ui.hdr.setStatus(t.statusOn, 'ok');
      else ui.hdr.setStatus(t.statusIdle, 'warn');
      if (ui.countBadge) ui.countBadge.textContent = t.countBadge(draft.rules.length, MAX_RULES);
      ui.hdr.setDirtyState({ dirty: isDirty(), valid: true, saving });
    }

    if (ui.bpsRow) {
      const syncVal = bpsRaw.trim() === '0' ? '' : bpsRaw;
      ui.bpsRow.sync(syncVal, bpsChk.ok ? '' : t.errChance, saving);
      ui.bpsRow.localize({
        label: t.chance,
        unit: t.bpsUnit,
        rangeText: t.bpsRange,
        hint: t.bpsHint(bpsChk.ok ? bpsChk.value : 0),
        resetAria: t.resetAria,
      });
    }

    if (ui.addBtn) {
      ui.addBtn.disabled = saving || draft.rules.length >= MAX_RULES || !selCardId || !selAreaId || !bpsChk.ok || !tierChk.ok;
    }

    if (ui.live) {
      const curCard = currentCardRecord();
      const bps = bpsChk.ok ? bpsChk.value : 0;
      ui.live.setMetric('rules', `${draft.rules.length} / ${MAX_RULES}`, {
        tone: draft.enabled && draft.rules.length > 0 ? 'ok' : '',
        sub: draft.enabled ? t.liveRulesActive(draft.rules.length) : t.liveRulesOff,
      });
      ui.live.setMetric('chance', `${bps} ${t.bpsUnit} (${(bps / 100).toFixed(2)}%)`, {
        tone: bps > 0 ? 'accent' : '',
        sub: selAreaId ? `${selAreaId} · T${tierChk.ok ? tierChk.value : 1}+` : t.pickArea,
      });
      ui.live.setMetric('card', curCard ? curCard.name : t.liveCardNone, {
        sub: curCard ? t.liveCardMeta(curCard.stack || 1, curCard.reward || '—', curCard.count || 1) : '',
      });
    }
  }

  function paint() {
    if (!mounted) return;
    const t = T();
    const btnEl = document.getElementById('v1442Btn');
    if (btnEl) btnEl.textContent = t.btn;

    if (ui.hdr) ui.hdr.localize({ title: t.title, desc: t.desc, enable: t.on });
    if (ui.refreshBtn) ui.refreshBtn.textContent = t.refresh;
    if (ui.live) {
      ui.live.localize({
        title: t.liveTitle,
        baseNote: t.liveBase,
        labels: {
          rules: t.liveMetricRules,
          chance: t.liveMetricChance,
          card: t.liveMetricCard,
        },
      });
    }

    if (ui.errNotice) {
      ui.errNotice.set(t.errLoad, loadFailed, 'danger');
      if (ui.errNotice.actionBtn) ui.errNotice.actionBtn.textContent = t.retry;
    }

    if (ui.draftCard) ui.draftCard.setHeader(t.draftCardTitle, t.draftCardDesc);
    if (ui.rulesCard) ui.rulesCard.setHeader(t.rulesCardTitle, t.rulesCardDesc);

    ui.mainLbl.textContent = t.main;
    ui.secondLbl.textContent = t.second;
    ui.tierLbl.textContent = t.minTierLbl;
    ui.tierIn.value = tierRaw;
    ui.nativeAreasLbl.textContent = t.nativeAreasLbl;
    ui.addBtn.textContent = t.addRule;

    ui.moreSummary.textContent = t.more;
    ui.rewardBaseLbl.textContent = t.rewardBaseLbl;
    ui.rewardCountLbl.textContent = t.rewardCountLbl;
    ui.countIn.value = countRaw;
    if (ui.warnSeparate) ui.warnSeparate.set(t.separateRecipeWarn, true, 'warn');

    ui.thCard.textContent = t.thCard;
    ui.thArea.textContent = t.thArea;
    ui.thTier.textContent = t.thTier;
    ui.thChance.textContent = t.thChance;
    ui.thExchange.textContent = t.thExchange;
    ui.thAction.textContent = t.thAction;
    ui.rulesRegion.setAttribute('aria-label', t.rulesRegion);

    ui.searchLbl.textContent = t.search;
    ui.searchIn.placeholder = t.searchPh;
    ui.thCatCard.textContent = t.thCard;
    ui.thCatStack.textContent = t.thStack;
    ui.thCatReward.textContent = t.thReward;
    ui.thCatAreas.textContent = t.thAreas;
    ui.catRegion.setAttribute('aria-label', t.catalogRegion);
    if (ui.catPager) ui.catPager.localize();

    paintSelectors();
    paintRules();
    paintCatalog();
    paintHeaderAndLive();
  }

  function mount(root) {
    if (mounted || !root) return;
    mounted = true;

    const titleEl = root.querySelector('#v1442Title');
    root.classList.add('bsu-sheet');

    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.id = 'v1442RefreshBtn';
    refreshBtn.onclick = () => loadData(isDirty());

    const hdr = BSUI.createEditorHeader({
      prefix: 'v1442',
      titleEl,
      titleId: 'v1442Title',
      statusId: 'v1442Status',
      onId: 'v1442On',
      badges: [{ id: 'v1442Count', className: 'bsu-scope-badge' }],
      extraActions: [refreshBtn],
      onToggle: checked => { draft.enabled = checked; notifyChanged(); },
      onSave: () => saveChanges(),
      onDiscard: () => discardDraft(),
    });
    const countBadge = hdr.scopeBadges[0] || null;

    const live = BSUI.createLiveSummary({
      id: 'v1442LiveSummary',
      cols: 3,
      items: [
        { key: 'rules' },
        { key: 'chance' },
        { key: 'card' },
      ],
    });

    const errNotice = BSUI.createNotice({
      id: 'v1442ErrBox',
      tone: 'danger',
      role: 'alert',
      hidden: true,
      retryId: 'v1442RetryBtn',
      onAction: () => loadData(isDirty()),
    });

    // Split workspace: left = 456-card catalog, right = rule draft + up to 32 rules
    const split = document.createElement('div');
    split.className = 'bsu-split-pane';

    // LEFT: Catalog card
    const catCard = BSUI.createGroupCard({ id: 'v1442CatalogCard' });
    const catBar = document.createElement('div');
    catBar.className = 'bsu-inline-bar';
    const searchWrap = document.createElement('label');
    searchWrap.className = 'bsu-inline-group';
    const searchLbl = document.createElement('span');
    const searchIn = document.createElement('input');
    searchIn.type = 'search';
    searchIn.id = 'v1442Search';
    searchIn.maxLength = 80;
    searchIn.oninput = () => { catalogQuery = searchIn.value; loadCatalog(1); };
    searchWrap.append(searchLbl, searchIn);
    catBar.append(searchWrap);

    const catRegion = document.createElement('div');
    catRegion.className = 'bsu-table-card';
    catRegion.setAttribute('role', 'region');
    catRegion.setAttribute('tabindex', '0');
    const catTbl = document.createElement('table');
    catTbl.className = 'bsu-table';
    const cHead = document.createElement('thead');
    const cTr = document.createElement('tr');
    const thCatCard = document.createElement('th'); thCatCard.scope = 'col';
    const thCatStack = document.createElement('th'); thCatStack.scope = 'col';
    const thCatReward = document.createElement('th'); thCatReward.scope = 'col';
    const thCatAreas = document.createElement('th'); thCatAreas.scope = 'col';
    cTr.append(thCatCard, thCatStack, thCatReward, thCatAreas);
    cHead.append(cTr);
    const catBody = document.createElement('tbody');
    catBody.id = 'v1442CatalogRows';
    catTbl.append(cHead, catBody);
    catRegion.append(catTbl);

    const catPager = BSUI.createPager({
      id: 'v1442Pager',
      onPrev: () => { if (catalogPage > 1) loadCatalog(catalogPage - 1); },
      onNext: () => loadCatalog(catalogPage + 1),
    });

    catCard.body.append(catBar, catRegion, catPager.el);

    // RIGHT: Rule draft + Rules table stack
    const rightCol = document.createElement('div');
    rightCol.className = 'bsu-group-body';

    const draftCard = BSUI.createGroupCard({ id: 'v1442DraftCard' });
    const draftForm = document.createElement('div');
    draftForm.className = 'bsu-form-grid cols-3';

    const cardField = document.createElement('div');
    cardField.className = 'bsu-field';
    const mainLbl = document.createElement('label');
    mainLbl.id = 'v1442Main';
    mainLbl.setAttribute('for', 'v1442CardSel');
    const cardSel = document.createElement('select');
    cardSel.id = 'v1442CardSel';
    cardSel.onchange = () => {
      selCardId = cardSel.value;
      const cur = currentCardRecord();
      selAreaId = cur?.areas?.[0]?.id || '';
      if (cur?.areas?.[0]?.minTier) tierRaw = String(cur.areas[0].minTier);
      tierIn.value = tierRaw;
      paintSelectors();
      paintCatalog();
      paintHeaderAndLive();
    };
    cardField.append(mainLbl, cardSel);

    const areaField = document.createElement('div');
    areaField.className = 'bsu-field';
    const secondLbl = document.createElement('label');
    secondLbl.id = 'v1442Second';
    secondLbl.setAttribute('for', 'v1442AreaSel');
    const areaSel = document.createElement('select');
    areaSel.id = 'v1442AreaSel';
    areaSel.onchange = () => {
      selAreaId = areaSel.value;
      const cur = currentCardRecord();
      const hit = cur?.areas?.find(a => a.id === selAreaId);
      if (hit?.minTier) { tierRaw = String(hit.minTier); tierIn.value = tierRaw; }
      paintNativeAreaChips();
      paintHeaderAndLive();
    };
    areaField.append(secondLbl, areaSel);

    const tierField = document.createElement('div');
    tierField.className = 'bsu-field';
    const tierLbl = document.createElement('label');
    tierLbl.setAttribute('for', 'v1442Tier');
    const tierIn = document.createElement('input');
    tierIn.type = 'number';
    tierIn.id = 'v1442Tier';
    tierIn.min = '1';
    tierIn.max = '16';
    tierIn.step = '1';
    tierIn.oninput = () => { tierRaw = String(tierIn.value); paintHeaderAndLive(); };
    tierField.append(tierLbl, tierIn);

    draftForm.append(cardField, areaField, tierField);

    const nativeAreasBlock = document.createElement('div');
    nativeAreasBlock.className = 'bsu-field';
    const nativeAreasLbl = document.createElement('small');
    nativeAreasLbl.className = 'muted';
    const nativeAreasWrap = document.createElement('div');
    nativeAreasWrap.className = 'bsu-chip-list';
    nativeAreasWrap.id = 'v1442NativeAreas';
    nativeAreasBlock.append(nativeAreasLbl, nativeAreasWrap);

    const bpsRow = BSUI.createParamRow({
      labelId: 'v1442Chance',
      inputId: 'v1442BpsVal',
      rangeId: 'v1442BpsRange',
      min: 0,
      max: 100,
      step: 1,
      baseValue: 0,
      defaultSlider: 0,
      unit: T().bpsUnit,
      onChange: raw => {
        bpsRaw = raw === '' ? '0' : String(raw);
        paintHeaderAndLive();
      },
    });

    const moreDet = document.createElement('details');
    moreDet.className = 'bsu-details';
    moreDet.id = 'v1442MoreDet';
    moreDet.open = Boolean(detailsOpen);
    moreDet.ontoggle = () => { detailsOpen = moreDet.open; };
    const moreSummary = document.createElement('summary');
    moreSummary.id = 'v1442More';
    const warnSeparate = BSUI.createNotice({ tone: 'warn', role: 'note' });
    const exRow = document.createElement('div');
    exRow.className = 'bsu-form-grid cols-2';
    const rbWrap = document.createElement('div');
    rbWrap.className = 'bsu-field';
    const rewardBaseLbl = document.createElement('label');
    rewardBaseLbl.setAttribute('for', 'v1442RewardSel');
    const rewardSel = document.createElement('select');
    rewardSel.id = 'v1442RewardSel';
    rewardSel.onchange = () => { selRewardBase = rewardSel.value; };
    rbWrap.append(rewardBaseLbl, rewardSel);
    const cntWrap = document.createElement('div');
    cntWrap.className = 'bsu-field';
    const rewardCountLbl = document.createElement('label');
    rewardCountLbl.setAttribute('for', 'v1442RewardCount');
    const countIn = document.createElement('input');
    countIn.type = 'number';
    countIn.id = 'v1442RewardCount';
    countIn.min = '1';
    countIn.max = '40';
    countIn.step = '1';
    countIn.oninput = () => { countRaw = String(countIn.value); };
    cntWrap.append(rewardCountLbl, countIn);
    exRow.append(rbWrap, cntWrap);
    moreDet.append(moreSummary, warnSeparate.el, exRow);

    const draftActions = document.createElement('div');
    draftActions.className = 'bsu-inline-bar';
    const addBtn = document.createElement('button');
    addBtn.type = 'button';
    addBtn.className = 'btn primary';
    addBtn.id = 'v1442AddRule';
    addBtn.onclick = addRule;
    draftActions.append(addBtn);

    draftCard.body.append(draftForm, nativeAreasBlock, bpsRow.el, moreDet, draftActions);

    const rulesCard = BSUI.createGroupCard({ id: 'v1442RulesCard' });
    const rulesRegion = document.createElement('div');
    rulesRegion.className = 'bsu-table-card';
    rulesRegion.setAttribute('role', 'region');
    rulesRegion.setAttribute('tabindex', '0');
    const rulesTbl = document.createElement('table');
    rulesTbl.className = 'bsu-table';
    const rHead = document.createElement('thead');
    const rTr = document.createElement('tr');
    const thCard = document.createElement('th'); thCard.scope = 'col';
    const thArea = document.createElement('th'); thArea.scope = 'col';
    const thTier = document.createElement('th'); thTier.scope = 'col';
    const thChance = document.createElement('th'); thChance.scope = 'col';
    const thExchange = document.createElement('th'); thExchange.scope = 'col';
    const thAction = document.createElement('th'); thAction.scope = 'col';
    rTr.append(thCard, thArea, thTier, thChance, thExchange, thAction);
    rHead.append(rTr);
    const rulesBody = document.createElement('tbody');
    rulesBody.id = 'v1442Rules';
    rulesTbl.append(rHead, rulesBody);
    rulesRegion.append(rulesTbl);
    rulesCard.body.append(rulesRegion);

    rightCol.append(draftCard.el, rulesCard.el);
    split.append(catCard.el, rightCol);

    root.replaceChildren(hdr.el, live.el, errNotice.el, split);

    Object.assign(ui, {
      hdr, countBadge, refreshBtn, live, errNotice,
      catCard, draftCard, rulesCard,
      mainLbl, cardSel, secondLbl, areaSel, tierLbl, tierIn,
      nativeAreasLbl, nativeAreasWrap, bpsRow, addBtn,
      moreSummary, warnSeparate, rewardBaseLbl, rewardSel, rewardCountLbl, countIn,
      rulesRegion, thCard, thArea, thTier, thChance, thExchange, thAction, rulesBody,
      searchLbl, searchIn, catRegion, thCatCard, thCatStack, thCatReward, thCatAreas, catBody,
      catPager,
    });
    paint();
  }

  function enter(_root, signal) {
    active = true;
    viewSignal = signal;
    loadData(isDirty());
  }

  function localize() {
    if (!mounted) return;
    paint();
  }

  function leave() {
    active = false;
    cancelLocal();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'loot',
      key: SLUG,
      title: { ru: V14_CARDS_I18N.ru.btn, en: V14_CARDS_I18N.en.btn },
      desc: { ru: 'Добавочные правила выпадения и обмена карточек гадания', en: 'Additive divination card drop and bonus exchange rules' },
      mount,
      enter,
      localize,
      leave,
    });
  }

  return {
    getState: () => ({ loaded, active, dirty: isDirty(), draft: cloneCfg(draft), version }),
    isDirty,
    addRuleForTest: r => {
      if (draft.rules.length >= MAX_RULES) return false;
      if (draft.rules.some(x => x.cardId === r.cardId && x.areaId === r.areaId)) return false;
      draft.rules.push(cloneRule(r));
      paint();
      notifyChanged();
      return true;
    },
    discard: discardDraft,
    save: saveChanges,
  };
})();

if (typeof window !== 'undefined') window.v14Cards = v14Cards;
