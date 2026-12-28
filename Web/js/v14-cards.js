// Balance Studio V14-42 Divination cards (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14 / apiRequest() exclusively, never resets studioSignal.
const V14_CARDS_I18N = {
  ru: {
    btn: 'Карточки гадания',
    title: 'Карточки гадания',
    main: 'Награда',
    second: 'Области',
    more: 'Дополнительный обмен',
    on: 'Включить',
    chance: 'Шанс за убийство',
    preview: 'Примерить',
    refresh: 'Обновить',
    retry: 'Повторить',
    search: 'Поиск',
    searchPh: 'Поиск карты или области…',
    addRule: 'Добавить правило',
    removeBtn: 'Убрать',
    previous: 'Назад',
    next: 'Далее',
    noResults: 'Ничего не найдено',
    noExchange: 'Без дополнительного обмена',
    pickCard: 'Выберите карту',
    pickArea: 'Выберите область',
    minTierLbl: 'Мин. ступень',
    bpsHint: bps => `100 ед. = 1% · текущее: ${(Number(bps || 0) / 100).toFixed(2)}% за убийство`,
    rewardBaseLbl: 'Валюта обмена',
    rewardCountLbl: 'Количество',
    separateRecipeWarn: 'Внимание: это отдельный дополнительный рецепт торговца за полную стопку карт. Родная сдача набора не изменяется.',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правил',
    limitReached: 'Достигнут лимит 32 правил.',
    duplicatePair: 'Для этой пары карты и области уже есть правило.',
    thCard: 'Карта',
    thArea: 'Область',
    thTier: 'Ступень',
    thChance: 'Шанс, %',
    thExchange: 'Доп. обмен',
    thAction: 'Действие',
    thStack: 'Стопка',
    thReward: 'Родная награда',
    thAreas: 'Области',
    catalogTitle: 'Каталог карточек гадания',
    rulesRegion: 'Настроенные правила карточек гадания',
    catalogRegion: 'Каталог карточек и наград',
    previewTitle: 'Предпросмотр правил',
    previewOff: 'Раздел выключен: действуют только стандартные таблицы карточек.',
    previewEmpty: 'Правила пока не добавлены.',
    errChance: 'Введите целое число от 0 до 100 (шаг 0.01%).',
    errTier: 'Введите целую ступень от 1 до 16.',
    errLoad: 'Не удалось загрузить карточки гадания.',
    errSave: 'Не удалось сохранить карточки гадания.',
    errConflict: 'Конфликт правил, дубль пары, цикл обмена или устаревшая версия.',
    toastSaved: 'Настройки карточек гадания сохранены.',
    resetAria: 'Вернуть 0',
    countBadge: (n, max) => `${n} / ${max}`,
  },
  en: {
    btn: 'Divination cards',
    title: 'Divination cards',
    main: 'Reward',
    second: 'Areas',
    more: 'Bonus exchange',
    on: 'Enable',
    chance: 'Chance per kill',
    preview: 'Preview',
    refresh: 'Refresh',
    retry: 'Retry',
    search: 'Search',
    searchPh: 'Search card or area…',
    addRule: 'Add rule',
    removeBtn: 'Remove',
    previous: 'Previous',
    next: 'Next',
    noResults: 'No results',
    noExchange: 'No bonus exchange',
    pickCard: 'Select a card',
    pickArea: 'Select an area',
    minTierLbl: 'Min tier',
    bpsHint: bps => `100 units = 1% · current: ${(Number(bps || 0) / 100).toFixed(2)}% per kill`,
    rewardBaseLbl: 'Exchange currency',
    rewardCountLbl: 'Count',
    separateRecipeWarn: 'Warning: this adds a separate bonus vendor recipe for a full card stack. Native set turn-in stays unchanged.',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no rules',
    limitReached: 'Maximum of 32 rules reached.',
    duplicatePair: 'A rule for this card and area already exists.',
    thCard: 'Card',
    thArea: 'Area',
    thTier: 'Tier',
    thChance: 'Chance, %',
    thExchange: 'Bonus exchange',
    thAction: 'Action',
    thStack: 'Stack',
    thReward: 'Native reward',
    thAreas: 'Areas',
    catalogTitle: 'Divination card catalog',
    rulesRegion: 'Configured divination card rules',
    catalogRegion: 'Native divination card rewards and areas',
    previewTitle: 'Rules preview',
    previewOff: 'Section disabled: only native card tables apply.',
    previewEmpty: 'No rules configured yet.',
    errChance: 'Enter a whole number from 0 to 100 (0.01% step).',
    errTier: 'Enter a whole tier from 1 to 16.',
    errLoad: 'Could not load divination cards.',
    errSave: 'Could not save divination cards.',
    errConflict: 'Rule conflict, duplicate pair, exchange cycle, or stale version.',
    toastSaved: 'Divination card settings saved.',
    resetAria: 'Reset to 0',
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
  let previewOpen = false;
  let detailsOpen = false;
  let navWired = false;
  let version = 0;

  let meta = { cards: 0, areas: 0, chanceUnit: 'bps', maxChanceBps: 100, bases: [] };
  let catalogRows = [];
  let catalogTotal = 0;
  let catalogPage = 1;
  let catalogQuery = '';
  let knownCardNames = new Map();
  let last = { enabled: false, rules: [] };
  let draft = { enabled: false, rules: [] };

  let selCardId = '';
  let selAreaId = '';
  let tierRaw = '1';
  let bpsRaw = '10';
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
  const isDirty = () => JSON.stringify(draft) !== JSON.stringify(last);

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
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
    if (typeof studioNav !== 'undefined' && typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
  }

  function wireNav() {
    if (navWired || typeof studioNav === 'undefined') return;
    navWired = true;
    studioNav.baseline(VIEW_KEY, () => cloneCfg(draft));
    studioNav.register(VIEW_KEY, {
      save: saveChanges,
      discard: async () => {
        draft = cloneCfg(last);
        paint();
        notifyChanged();
      },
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
      if (r.id && r.name) knownCardNames.set(r.id, r.name);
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
    if (saving) return false;
    saving = true;
    paint();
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

  function addRule() {
    const t = T();
    if (draft.rules.length >= MAX_RULES) {
      toastMsg(t.limitReached, 'err');
      return false;
    }
    const tier = /^\d+$/.test(tierRaw.trim()) ? Number(tierRaw.trim()) : NaN;
    const bps = /^\d+$/.test(bpsRaw.trim()) ? Number(bpsRaw.trim()) : NaN;
    const cnt = /^\d+$/.test(countRaw.trim()) ? Number(countRaw.trim()) : 1;
    if (!Number.isInteger(tier) || tier < 1 || tier > 16) {
      toastMsg(t.errTier, 'err');
      return false;
    }
    if (!Number.isInteger(bps) || bps < 0 || bps > 100) {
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
      minTier: tier,
      chanceBps: bps,
      rewardBase: selRewardBase || null,
      count: Math.max(1, cnt),
    });
    paint();
    notifyChanged();
    return true;
  }

  function paintSelectors() {
    if (!ui.cardSel || !ui.areaSel || !ui.rewardSel) return;
    const t = T();
    ui.cardSel.replaceChildren();
    const pickOpt = document.createElement('option');
    pickOpt.value = '';
    pickOpt.textContent = t.pickCard;
    ui.cardSel.append(pickOpt);
    for (const r of catalogRows) {
      const o = document.createElement('option');
      o.value = r.id;
      o.textContent = `${r.name} (×${r.stack})`;
      if (r.id === selCardId) o.selected = true;
      ui.cardSel.append(o);
    }

    ui.areaSel.replaceChildren();
    const curCard = catalogRows.find(r => r.id === selCardId);
    const areas = curCard && Array.isArray(curCard.areas) ? curCard.areas : [];
    const pickArea = document.createElement('option');
    pickArea.value = '';
    pickArea.textContent = t.pickArea;
    ui.areaSel.append(pickArea);
    for (const a of areas) {
      const o = document.createElement('option');
      o.value = a.id;
      o.textContent = `${a.id} (T${a.minTier}+)`;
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
  }

  function paintRules() {
    if (!ui.rulesBody) return;
    const t = T();
    ui.rulesBody.replaceChildren();
    if (draft.rules.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 6;
      td.textContent = t.previewEmpty;
      tr.append(td);
      ui.rulesBody.append(tr);
      return;
    }
    draft.rules.forEach((r, idx) => {
      const tr = document.createElement('tr');
      const exText = r.rewardBase ? `${baseNameOf(r.rewardBase)} ×${r.count}` : '—';
      for (const txt of [
        cardDisplayName(r.cardId),
        r.areaId,
        `T${r.minTier}+`,
        `${(Number(r.chanceBps || 0) / 100).toFixed(2)}%`,
        exText,
      ]) {
        const td = document.createElement('td');
        td.textContent = txt;
        tr.append(td);
      }
      const actTd = document.createElement('td');
      const del = document.createElement('button');
      del.type = 'button';
      del.className = 'btn-sm';
      del.textContent = t.removeBtn;
      del.onclick = () => { draft.rules.splice(idx, 1); paint(); notifyChanged(); };
      actTd.append(del);
      tr.append(actTd);
      ui.rulesBody.append(tr);
    });
  }

  function paintCatalog() {
    if (!ui.catBody) return;
    const t = T();
    ui.catBody.replaceChildren();
    if (catalogRows.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 4;
      td.textContent = t.noResults;
      tr.append(td);
      ui.catBody.append(tr);
    } else {
      for (const r of catalogRows) {
        const tr = document.createElement('tr');
        const areasTxt = (r.areas || []).map(a => `${a.id} (T${a.minTier})`).join(', ') || '—';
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
    ui.pageOut.textContent = `${catalogPage} / ${totalPages}`;
    ui.prevBtn.disabled = catalogPage <= 1;
    ui.nextBtn.disabled = catalogPage >= totalPages;
  }

  function paint() {
    if (!mounted) return;
    const t = T();
    const titleEl = document.getElementById('v1442Title');
    if (titleEl) titleEl.textContent = t.title;
    const btnEl = document.getElementById('v1442Btn');
    if (btnEl) btnEl.textContent = t.btn;

    ui.onLbl.textContent = t.on;
    ui.onCb.checked = Boolean(draft.enabled);
    ui.onCb.disabled = saving;
    ui.statusBadge.textContent = !draft.enabled ? t.statusOff : (draft.rules.length > 0 ? t.statusOn : t.statusIdle);
    ui.countBadge.textContent = t.countBadge(draft.rules.length, MAX_RULES);
    ui.tryBtn.textContent = t.preview;
    ui.refreshBtn.textContent = t.refresh;

    ui.mainLbl.textContent = t.main;
    ui.secondLbl.textContent = t.second;
    ui.tierLbl.textContent = t.minTierLbl;
    ui.tierIn.value = tierRaw;
    ui.chanceLbl.textContent = t.chance;
    ui.bpsIn.value = bpsRaw;
    ui.bpsRange.value = String(Math.min(100, Math.max(0, Number(bpsRaw) || 0)));
    ui.bpsReset.hidden = bpsRaw.trim() === '0';
    ui.bpsReset.setAttribute('aria-label', t.resetAria);
    ui.bpsHint.textContent = t.bpsHint(bpsRaw);

    ui.moreSummary.textContent = t.more;
    ui.rewardBaseLbl.textContent = t.rewardBaseLbl;
    ui.rewardCountLbl.textContent = t.rewardCountLbl;
    ui.countIn.value = countRaw;
    ui.warnSeparate.textContent = t.separateRecipeWarn;
    ui.addBtn.textContent = t.addRule;
    ui.addBtn.disabled = saving || draft.rules.length >= MAX_RULES;

    ui.errBox.hidden = !loadFailed;
    ui.errBox.replaceChildren();
    if (loadFailed) {
      const p = document.createElement('span'); p.textContent = t.errLoad + ' ';
      const r = document.createElement('button'); r.type = 'button'; r.className = 'btn-sm'; r.textContent = t.retry;
      r.onclick = () => loadData(isDirty());
      ui.errBox.append(p, r);
    }

    ui.previewBox.hidden = !previewOpen;
    ui.previewTitle.textContent = t.previewTitle;
    ui.previewBody.textContent = !draft.enabled ? t.previewOff : (draft.rules.length ? `${draft.rules.length} / ${MAX_RULES}` : t.previewEmpty);

    ui.thCard.textContent = t.thCard;
    ui.thArea.textContent = t.thArea;
    ui.thTier.textContent = t.thTier;
    ui.thChance.textContent = t.thChance;
    ui.thExchange.textContent = t.thExchange;
    ui.thAction.textContent = t.thAction;
    ui.rulesRegion.setAttribute('aria-label', t.rulesRegion);

    ui.catTitle.textContent = t.catalogTitle;
    ui.searchLbl.textContent = t.search;
    ui.searchIn.placeholder = t.searchPh;
    ui.thCatCard.textContent = t.thCard;
    ui.thCatStack.textContent = t.thStack;
    ui.thCatReward.textContent = t.thReward;
    ui.thCatAreas.textContent = t.thAreas;
    ui.catRegion.setAttribute('aria-label', t.catalogRegion);
    ui.prevBtn.textContent = t.previous;
    ui.nextBtn.textContent = t.next;

    paintSelectors();
    paintRules();
    paintCatalog();
  }

  function mount(root) {
    if (mounted || !root) return;
    mounted = true;

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    const onWrap = document.createElement('label');
    const onCb = document.createElement('input');
    onCb.type = 'checkbox'; onCb.id = 'v1442On';
    onCb.onchange = () => { draft.enabled = onCb.checked; paint(); notifyChanged(); };
    const onLbl = document.createElement('span');
    onWrap.append(onCb, onLbl);
    const statusBadge = document.createElement('span'); statusBadge.className = 'badge';
    const countBadge = document.createElement('span'); countBadge.className = 'badge';
    const tryBtn = document.createElement('button'); tryBtn.type = 'button'; tryBtn.className = 'btn-sm';
    tryBtn.onclick = () => { previewOpen = !previewOpen; paint(); };
    const refreshBtn = document.createElement('button'); refreshBtn.type = 'button'; refreshBtn.className = 'btn-sm';
    refreshBtn.onclick = () => loadData(isDirty());
    topTools.append(onWrap, statusBadge, countBadge, tryBtn, refreshBtn);

    const errBox = document.createElement('div');
    errBox.className = 'v14-tools'; errBox.setAttribute('role', 'alert'); errBox.hidden = true;

    const row = document.createElement('div');
    row.className = 'v14-row';
    const cardWrap = document.createElement('label');
    const mainLbl = document.createElement('span'); mainLbl.id = 'v1442Main';
    const cardSel = document.createElement('select'); cardSel.id = 'v1442CardSel';
    cardSel.onchange = () => {
      selCardId = cardSel.value;
      const cur = catalogRows.find(r => r.id === selCardId);
      selAreaId = cur?.areas?.[0]?.id || '';
      if (cur?.areas?.[0]?.minTier) tierRaw = String(cur.areas[0].minTier);
      paintSelectors();
      ui.tierIn.value = tierRaw;
    };
    cardWrap.append(mainLbl, cardSel);

    const areaWrap = document.createElement('label');
    const secondLbl = document.createElement('span'); secondLbl.id = 'v1442Second';
    const areaSel = document.createElement('select'); areaSel.id = 'v1442AreaSel';
    areaSel.onchange = () => {
      selAreaId = areaSel.value;
      const cur = catalogRows.find(r => r.id === selCardId);
      const hit = cur?.areas?.find(a => a.id === selAreaId);
      if (hit?.minTier) { tierRaw = String(hit.minTier); ui.tierIn.value = tierRaw; }
    };
    areaWrap.append(secondLbl, areaSel);

    const tierWrap = document.createElement('label');
    const tierLbl = document.createElement('span');
    const tierIn = document.createElement('input');
    tierIn.type = 'number'; tierIn.id = 'v1442Tier'; tierIn.min = '1'; tierIn.max = '16'; tierIn.step = '1';
    tierIn.oninput = () => { tierRaw = String(tierIn.value); };
    tierWrap.append(tierLbl, tierIn);
    row.append(cardWrap, areaWrap, tierWrap);

    const chanceTools = document.createElement('div');
    chanceTools.className = 'v14-tools';
    const chanceLbl = document.createElement('label');
    chanceLbl.id = 'v1442Chance';
    chanceLbl.setAttribute('for', 'v1442BpsVal');
    const bpsRange = document.createElement('input');
    bpsRange.type = 'range'; bpsRange.id = 'v1442BpsRange'; bpsRange.min = '0'; bpsRange.max = '100'; bpsRange.step = '1';
    const bpsIn = document.createElement('input');
    bpsIn.type = 'number'; bpsIn.id = 'v1442BpsVal'; bpsIn.min = '0'; bpsIn.max = '100'; bpsIn.step = '1';
    const rstSpan = document.createElement('span');
    const bpsReset = document.createElement('button');
    bpsReset.type = 'button'; bpsReset.className = 'btn-sm'; bpsReset.textContent = '↺';
    bpsReset.onclick = () => { bpsRaw = '0'; paint(); };
    rstSpan.append(bpsReset);
    bpsRange.oninput = () => { bpsRaw = String(bpsRange.value); bpsIn.value = bpsRaw; bpsReset.hidden = bpsRaw === '0'; ui.bpsHint.textContent = T().bpsHint(bpsRaw); };
    bpsIn.oninput = () => { bpsRaw = String(bpsIn.value); bpsRange.value = String(Math.min(100, Math.max(0, Number(bpsRaw) || 0))); bpsReset.hidden = bpsRaw.trim() === '0'; ui.bpsHint.textContent = T().bpsHint(bpsRaw); };
    const addBtn = document.createElement('button');
    addBtn.type = 'button'; addBtn.className = 'btn-sm'; addBtn.id = 'v1442AddRule';
    addBtn.onclick = addRule;
    chanceTools.append(chanceLbl, bpsRange, bpsIn, rstSpan, addBtn);
    const bpsHint = document.createElement('p'); bpsHint.className = 'muted';

    const previewBox = document.createElement('div');
    previewBox.className = 'v14-card'; previewBox.hidden = true;
    const previewTitle = document.createElement('strong');
    const previewBody = document.createElement('p');
    previewBox.append(previewTitle, previewBody);

    const moreDet = document.createElement('details');
    moreDet.id = 'v1442MoreDet';
    moreDet.open = Boolean(detailsOpen);
    moreDet.ontoggle = () => { detailsOpen = moreDet.open; };
    const moreSummary = document.createElement('summary');
    moreSummary.id = 'v1442More';
    const warnSeparate = document.createElement('p');
    warnSeparate.setAttribute('role', 'note');
    const exRow = document.createElement('div'); exRow.className = 'v14-row';
    const rbWrap = document.createElement('label');
    const rewardBaseLbl = document.createElement('span');
    const rewardSel = document.createElement('select'); rewardSel.id = 'v1442RewardSel';
    rewardSel.onchange = () => { selRewardBase = rewardSel.value; };
    rbWrap.append(rewardBaseLbl, rewardSel);
    const cntWrap = document.createElement('label');
    const rewardCountLbl = document.createElement('span');
    const countIn = document.createElement('input');
    countIn.type = 'number'; countIn.id = 'v1442RewardCount'; countIn.min = '1'; countIn.max = '40'; countIn.step = '1';
    countIn.oninput = () => { countRaw = String(countIn.value); };
    cntWrap.append(rewardCountLbl, countIn);
    exRow.append(rbWrap, cntWrap);
    moreDet.append(moreSummary, warnSeparate, exRow);

    const rulesRegion = document.createElement('div');
    rulesRegion.setAttribute('role', 'region'); rulesRegion.setAttribute('tabindex', '0');
    const rulesTbl = document.createElement('table');
    const rHead = document.createElement('thead'); const rTr = document.createElement('tr');
    const thCard = document.createElement('th'); thCard.scope = 'col';
    const thArea = document.createElement('th'); thArea.scope = 'col';
    const thTier = document.createElement('th'); thTier.scope = 'col';
    const thChance = document.createElement('th'); thChance.scope = 'col';
    const thExchange = document.createElement('th'); thExchange.scope = 'col';
    const thAction = document.createElement('th'); thAction.scope = 'col';
    rTr.append(thCard, thArea, thTier, thChance, thExchange, thAction); rHead.append(rTr);
    const rulesBody = document.createElement('tbody'); rulesBody.id = 'v1442Rules';
    rulesTbl.append(rHead, rulesBody); rulesRegion.append(rulesTbl);

    const catTitle = document.createElement('strong');
    const catTools = document.createElement('div'); catTools.className = 'v14-tools';
    const searchWrap = document.createElement('label');
    const searchLbl = document.createElement('span');
    const searchIn = document.createElement('input'); searchIn.type = 'search'; searchIn.id = 'v1442Search'; searchIn.maxLength = 80;
    searchIn.oninput = () => { catalogQuery = searchIn.value; loadCatalog(1); };
    searchWrap.append(searchLbl, searchIn);
    catTools.append(searchWrap);

    const catRegion = document.createElement('div');
    catRegion.setAttribute('role', 'region'); catRegion.setAttribute('tabindex', '0');
    const catTbl = document.createElement('table');
    const cHead = document.createElement('thead'); const cTr = document.createElement('tr');
    const thCatCard = document.createElement('th'); thCatCard.scope = 'col';
    const thCatStack = document.createElement('th'); thCatStack.scope = 'col';
    const thCatReward = document.createElement('th'); thCatReward.scope = 'col';
    const thCatAreas = document.createElement('th'); thCatAreas.scope = 'col';
    cTr.append(thCatCard, thCatStack, thCatReward, thCatAreas); cHead.append(cTr);
    const catBody = document.createElement('tbody'); catBody.id = 'v1442CatalogRows';
    catTbl.append(cHead, catBody); catRegion.append(catTbl);

    const pager = document.createElement('div'); pager.className = 'v14-tools';
    const prevBtn = document.createElement('button'); prevBtn.type = 'button'; prevBtn.className = 'btn-sm';
    prevBtn.onclick = () => { if (catalogPage > 1) loadCatalog(catalogPage - 1); };
    const pageOut = document.createElement('output'); pageOut.setAttribute('aria-live', 'polite');
    const nextBtn = document.createElement('button'); nextBtn.type = 'button'; nextBtn.className = 'btn-sm';
    nextBtn.onclick = () => loadCatalog(catalogPage + 1);
    pager.append(prevBtn, pageOut, nextBtn);

    root.append(topTools, errBox, row, chanceTools, bpsHint, previewBox, moreDet, rulesRegion, catTitle, catTools, catRegion, pager);

    Object.assign(ui, {
      onCb, onLbl, statusBadge, countBadge, tryBtn, refreshBtn, errBox,
      mainLbl, cardSel, secondLbl, areaSel, tierLbl, tierIn,
      chanceLbl, bpsRange, bpsIn, bpsReset, bpsHint, addBtn,
      previewBox, previewTitle, previewBody,
      moreSummary, warnSeparate, rewardBaseLbl, rewardSel, rewardCountLbl, countIn,
      rulesRegion, thCard, thArea, thTier, thChance, thExchange, thAction, rulesBody,
      catTitle, searchLbl, searchIn, catRegion, thCatCard, thCatStack, thCatReward, thCatAreas, catBody,
      prevBtn, pageOut, nextBtn,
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
    discard: () => { draft = cloneCfg(last); paint(); notifyChanged(); },
    save: saveChanges,
  };
})();

if (typeof window !== 'undefined') window.v14Cards = v14Cards;
