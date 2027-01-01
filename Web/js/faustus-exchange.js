// ===== FAUSTUS CURRENCY EXCHANGE (SSF ALLOWLIST, GOLD FEE, SLOTS & LIMITS) =====
const FAUSTUS_I18N = {
  ru: {
    title: 'Биржа Фаустуса (SSF)',
    sub: 'Эта форма меняет только параметры Фаустуса. Таблицы цен публикуются отдельно в разделе «Курсы».',
    save: 'Сохранить биржу',
    reset: 'Сбросить биржу',
    resetConfirm: 'Сбросить настройки Биржи Фаустуса к ванили (выкл.)?',
    savedToast: 'Настройки Биржи Фаустуса сохранены и применены!',
    resetToast: 'Биржа Фаустуса сброшена к ванильному режиму.',
    statusOff: 'Ваниль (выкл.)',
    statusClosed: 'SSF: торговля закрыта (0 поз.)',
    statusStrict: n => `SSF allowlist: ${n} поз.`,
    statusOpen: 'Нет ограничений списка SSF',
    enabled: 'Включить правила Биржи Фаустуса',
    enabledHlp: 'При выключении мод полностью прозрачен: 0 вмешательства в пакеты, комиссии и слоты.',
    strictAllowlist: 'Строгий белый список («ненастроенное нельзя купить»)',
    strictAllowlistHlp: 'Если список пуст и режим включён, торговля полностью закрывается без зависаний окна Фаустуса.',
    notifyChat: 'Писать причину отказа в чат игрока',
    notifyChatHlp: 'Отправлять понятное пояснение в чат в дополнение к нативному окну ошибки Фаустуса.',
    goldFee: 'Множитель комиссии золота (0–10)',
    goldFeeHlp: '1.0 = ваниль, 0 = бесплатно (0 золота), 2.0 = ×2 комиссия.',
    orderSlots: 'Слоты ордеров (0 = ваниль 10, до 20)',
    orderSlotsHlp: 'Максимальное число активных ордеров на аккаунт.',
    spreadScale: 'Множитель спреда (0–5)',
    spreadScaleHlp: '1.0 = ваниль, 0 = минимальный спред.',
    patientRange: 'Доля спреда для ожидающих заявок',
    patientRangeHlp: '0 исключает исполнение с ожиданием. 1 разрешает весь спред.',
    patientSpeed: 'Скорость исполнения',
    patientSpeedHlp: 'Время ожидания делится на это число. При 2 оно сокращается вдвое.',
    catchUpHours: 'Учёт пропущенных часов',
    catchUpHoursHlp: '0 учитывает только текущий час. По умолчанию учитывается неделя.',
    maxRateAgeDays: 'Срок действия курсов, дней',
    maxRateAgeDaysHlp: 'Более старые цены приостанавливают торги. Базовые цены бессрочны.',
    activeMarket: 'Сейчас в ядре',
    volumeShare: 'Множитель объёма рынка (0.1–10)',
    volumeShareHlp: '1.0 = ванильный объём (10% часового оборота).',
    maxQty: 'Макс. количество на 1 ордер (0 = без лимита)',
    maxQtyHlp: 'Потолок Want/Have в одном ордере (до 50 000).',
    maxPerDay: 'Лимит ордеров в сутки на аккаунт (0 = без лимита)',
    maxPerDayHlp: 'Сутки считаются по UTC (до 500). Хранится в памяти без создания ревизий.',
    infoNoteTitle: 'Совместимость и старые ордера:',
    infoNoteText: 'Форма Фаустуса не записывает файл курсов. Для исполнения выставленных ордеров Listed нужна доступная таблица лиги с действующими ценами. При просрочке торги приостанавливаются.',
    allowlistTitle: 'Редактор белого списка (CurrencyExchange.dat)',
    allowlistSub: 'Выберите, какие предметы разрешено покупать и чем можно расплачиваться.',
    modeWant: 'Разрешённые предметы (Want / общий)',
    modePay: 'Валюта оплаты (Have, опционально)',
    payHintEmpty: 'Список оплаты пуст — платить можно любой валютой из основного белого списка.',
    payHintActive: n => `Режим оплаты ограничен: покупать можно из основного списка, а платить — только из ${n} выбранных валют (например, Chaos / Divine).`,
    presetsLabel: 'Быстрые пресеты:',
    btnSelectCat: 'Выбрать категорию',
    btnDeselectCat: 'Снять категорию',
    btnClearList: 'Очистить список',
    clearConfirm: 'Очистить текущий список выбранных позиций?',
    searchPh: 'Поиск по названию или ID...',
    allCategories: 'Все категории',
    onlySelected: 'Только выбранные',
    summary: (shown, total, selWant, selPay) => `Показано: ${shown} из ${total} · Основной список: ${selWant} · Оплата: ${selPay > 0 ? selPay : 'как основной'}`,
    emptyList: 'Ничего не найдено по текущему фильтру.',
    loading: 'Загрузка каталога CurrencyExchange.dat...',
    feePerItem: f => `${f} золота/шт.`,
    feeItemsPerGold: f => `${f} шт./золото`,
    presetApplied: name => `Применён пресет: ${name} (нажмите «Сохранить биржу»)`,
    catSelected: n => `Выбрано позиций категории: ${n}`,
    catDeselected: n => `Снято позиций категории: ${n}`,
  },
  en: {
    title: 'Faustus Currency Exchange (SSF)',
    sub: 'This form changes Faustus settings only. Price tables are published separately under Rates.',
    save: 'Save Exchange',
    reset: 'Reset Exchange',
    resetConfirm: 'Reset Faustus Currency Exchange rules back to stock (off)?',
    savedToast: 'Faustus Currency Exchange settings saved and applied live!',
    resetToast: 'Faustus Currency Exchange reset to stock mode.',
    statusOff: 'Stock (off)',
    statusClosed: 'SSF: trading closed (0 items)',
    statusStrict: n => `SSF allowlist: ${n} items`,
    statusOpen: 'No SSF list restrictions',
    enabled: 'Enable Faustus Exchange rules',
    enabledHlp: 'When disabled, the mod is completely transparent: 0 packet overhead, stock fees and slots.',
    strictAllowlist: 'Strict allowlist ("unconfigured items cannot be bought")',
    strictAllowlistHlp: 'When enabled with an empty list, all trading is cleanly closed without freezing the Faustus UI.',
    notifyChat: 'Explain rejections in player chat',
    notifyChatHlp: 'Send a clear chat message alongside the native Faustus error popup.',
    goldFee: 'Gold fee multiplier (0-10)',
    goldFeeHlp: '1.0 = stock, 0 = free (0 gold), 2.0 = 2x gold fee.',
    orderSlots: 'Order slots (0 = stock 10, up to 20)',
    orderSlotsHlp: 'Maximum active orders per account.',
    spreadScale: 'Spread scale (0-5)',
    spreadScaleHlp: '1.0 = stock, 0 = tightest spread.',
    patientRange: 'Patient order range',
    patientRangeHlp: '0 disables delayed fills. 1 allows the full spread.',
    patientSpeed: 'Patient order speed',
    patientSpeedHlp: 'Waiting time is divided by this value. Set 2 to halve the wait.',
    catchUpHours: 'Catch-up hours',
    catchUpHoursHlp: '0 uses only the current hour. The default covers a week.',
    maxRateAgeDays: 'Maximum rate age in days',
    maxRateAgeDaysHlp: 'Older snapshots suspend trading. Baseline prices never expire.',
    activeMarket: 'Active in the core',
    volumeShare: 'Market volume scale (0.1-10)',
    volumeShareHlp: '1.0 = stock volume (10% of hourly turnover).',
    maxQty: 'Max quantity per order (0 = unlimited)',
    maxQtyHlp: 'Cap on Want/Have count per single order (up to 50,000).',
    maxPerDay: 'Max orders per day per account (0 = unlimited)',
    maxPerDayHlp: 'Counted per UTC day (up to 500). Tracked in memory without creating config revisions.',
    infoNoteTitle: 'Compatibility & existing orders:',
    infoNoteText: 'The Faustus form leaves the rate file unchanged. Listed orders require an available, valid rate table for the league. Expired rates pause trading.',
    allowlistTitle: 'Allowlist Editor (CurrencyExchange.dat)',
    allowlistSub: 'Choose which items may be traded and optionally restrict which currencies may be used as payment.',
    modeWant: 'Allowed items (Want / general)',
    modePay: 'Payment currencies (Have, optional)',
    payHintEmpty: 'Payment list is empty — players can pay with any item from the main allowlist.',
    payHintActive: n => `Restricted payment mode: players can buy items from the main allowlist only by paying with the ${n} selected payment currencies (e.g., Chaos / Divine).`,
    presetsLabel: 'Quick presets:',
    btnSelectCat: 'Select category',
    btnDeselectCat: 'Deselect category',
    btnClearList: 'Clear list',
    clearConfirm: 'Clear all selected items in the current list?',
    searchPh: 'Search by item name or ID...',
    allCategories: 'All categories',
    onlySelected: 'Selected only',
    summary: (shown, total, selWant, selPay) => `Showing ${shown} of ${total} · Main allowlist: ${selWant} · Pay list: ${selPay > 0 ? selPay : 'same as main'}`,
    emptyList: 'No items match the current filter.',
    loading: 'Loading CurrencyExchange.dat catalog...',
    feePerItem: f => `${f} gold/item`,
    feeItemsPerGold: f => `${f} items/gold`,
    presetApplied: name => `Applied preset: ${name} (click "Save Exchange")`,
    catSelected: n => `Selected category items: ${n}`,
    catDeselected: n => `Deselected category items: ${n}`,
  },
};

function FT() {
  return FAUSTUS_I18N[lang] || FAUSTUS_I18N.ru;
}

let faustusLoaded = false;
let faustusLoading = false;
let faustusLoadSignal;
let faustusConfig = null;
let faustusMarket = null;
let fxProcessScope = null;
let faustusPending = false;
let faustusCheck = 0;
let faustusDirty = false;

function warnFaustusExit(event) {
  event.preventDefault();
  event.returnValue = '';
}

function markFaustusDraft(changed) {
  if (changed !== faustusDirty) {
    faustusDirty = changed;
    if (changed) window.addEventListener('beforeunload', warnFaustusExit);
    else window.removeEventListener('beforeunload', warnFaustusExit);
  }
  const hint = $('faustusDraft');
  if (hint) {
    hint.hidden = !changed;
    hint.textContent = lang === 'ru' ? 'Черновик ещё не применён' : 'Draft not yet applied';
  }
}

function restoreFaustusForm() {
  if (!faustusConfig || faustusPending) return;
  fillFaustusForm(faustusConfig);
  renderFaustusItems();
  studioNav.baseline('faustus', collectFaustusForm);
}

async function refreshFaustusMarket() {
  if (!faustusLoaded || faustusPending || faustusLoading) return;
  const serial = ++faustusCheck;
  const res = await apiRequest('/api/faustus/catalog?view=market', { cache: 'no-store', silentError: true });
  if (serial !== faustusCheck) return;
  faustusMarket = res.ok ? res.data.activeMarket : null;
  if (res.ok) fxProcessScope = res.data.processScope;
  renderFaustusMarket();
  updateFaustusStatusBadge();
}

function renderFaustusMarket() {
  $('fxProcessScope').textContent = 'ExchangeOptions · ' + (fxProcessScope?.[lang] ||
    (lang === 'ru' ? 'Все лиги процесса' : 'All leagues in this process'));
  const el = $('faustusActiveMarket');
  if (!el) return;
  const t = FT(), live = faustusMarket;
  el.textContent = live ? [t.activeMarket, t.patientRange + ' ' + live.patientRange,
    t.patientSpeed + ' ×' + live.patientSpeed, t.catchUpHours + ' ' + live.catchUpHours,
    t.maxRateAgeDays + ' ' + live.maxRateAgeDays, t.goldFee + ' ×' + live.goldFee].join(' · ') : '';
  markFaustusDraft(faustusDirty);
  bsMarketStatus.render($('faustusMarketStatus'), live?.market, lang);
}

let faustusItems = [];
let faustusCategories = [];
let faustusPresets = [];
let faustusActiveListMode = 'want'; // 'want' | 'pay'
let faustusWantSet = new Set();
let faustusPaySet = new Set();
const faustusReq = latestRequest();

function faustusCurrentSet() {
  return faustusActiveListMode === 'pay' ? faustusPaySet : faustusWantSet;
}

function applyLangFaustusExchange() {
  const t = FT();
  const setTxt = (id, v) => { const el = $(id); if (el) el.textContent = v; };

  setTxt('lblFaustusTitle', t.title);
  setTxt('lblFaustusSub', t.sub);
  setTxt('btnSaveFaustus', t.save);
  setTxt('btnResetFaustus', t.reset);
  setTxt('lblFaustusEnabled', t.enabled);
  setTxt('hlpFaustusEnabled', t.enabledHlp);
  setTxt('lblFaustusStrict', t.strictAllowlist);
  setTxt('hlpFaustusStrict', t.strictAllowlistHlp);
  setTxt('lblFaustusNotifyChat', t.notifyChat);
  setTxt('hlpFaustusNotifyChat', t.notifyChatHlp);
  setTxt('lblFaustusGoldFee', t.goldFee);
  setTxt('hlpFaustusGoldFee', t.goldFeeHlp);
  setTxt('lblFaustusOrderSlots', t.orderSlots);
  setTxt('hlpFaustusOrderSlots', t.orderSlotsHlp);
  setTxt('lblFaustusSpread', t.spreadScale);
  setTxt('hlpFaustusSpread', t.spreadScaleHlp);
  setTxt('lblFaustusPatientRange', t.patientRange);
  setTxt('hlpFaustusPatientRange', t.patientRangeHlp);
  setTxt('lblFaustusPatientSpeed', t.patientSpeed);
  setTxt('hlpFaustusPatientSpeed', t.patientSpeedHlp);
  setTxt('lblFaustusCatchUpHours', t.catchUpHours);
  setTxt('hlpFaustusCatchUpHours', t.catchUpHoursHlp);
  setTxt('lblFaustusMaxRateAgeDays', t.maxRateAgeDays);
  setTxt('hlpFaustusMaxRateAgeDays', t.maxRateAgeDaysHlp);
  renderFaustusMarket();
  setTxt('lblFaustusVolume', t.volumeShare);
  setTxt('hlpFaustusVolume', t.volumeShareHlp);
  setTxt('lblFaustusMaxQty', t.maxQty);
  setTxt('hlpFaustusMaxQty', t.maxQtyHlp);
  setTxt('lblFaustusMaxPerDay', t.maxPerDay);
  setTxt('hlpFaustusMaxPerDay', t.maxPerDayHlp);
  setTxt('lblFaustusInfoTitle', t.infoNoteTitle);
  setTxt('lblFaustusInfoText', t.infoNoteText);
  setTxt('lblFaustusAllowlistTitle', t.allowlistTitle);
  setTxt('lblFaustusAllowlistSub', t.allowlistSub);
  setTxt('lblFaustusPresets', t.presetsLabel);
  setTxt('btnFaustusSelectCat', t.btnSelectCat);
  setTxt('btnFaustusDeselectCat', t.btnDeselectCat);
  setTxt('btnFaustusClearList', t.btnClearList);
  setTxt('lblFaustusOnlySelected', t.onlySelected);

  const search = $('faustusSearch');
  if (search) search.placeholder = t.searchPh;

  updateFaustusModeLabels();
  renderFaustusCategorySelect();
  renderFaustusPresets();
  updateFaustusStatusBadge();
  renderFaustusItems();
}

function updateFaustusModeLabels() {
  const t = FT();
  const btnWant = $('faustusModeWant');
  const btnPay = $('faustusModePay');
  if (btnWant) {
    btnWant.classList.toggle('active', faustusActiveListMode === 'want');
    btnWant.textContent = `${t.modeWant} (${faustusWantSet.size})`;
  }
  if (btnPay) {
    btnPay.classList.toggle('active', faustusActiveListMode === 'pay');
    btnPay.textContent = `${t.modePay} (${faustusPaySet.size})`;
  }
  const payHint = $('faustusPayHint');
  if (payHint) {
    payHint.textContent = faustusPaySet.size > 0
      ? t.payHintActive(faustusPaySet.size)
      : t.payHintEmpty;
  }
}

function updateFaustusStatusBadge() {
  const badge = $('faustusStatusBadge');
  if (!badge) return;
  const t = FT();
  const enabled = !!$('faustusEnabled')?.checked;
  const strict = !!$('faustusStrictAllowlist')?.checked;
  badge.classList.remove('ok', 'warn', 'muted');
  if (!enabled) {
    badge.classList.add('muted');
    badge.textContent = t.statusOff;
  } else if (strict && faustusWantSet.size === 0) {
    badge.classList.add('warn');
    badge.textContent = t.statusClosed;
  } else if (strict) {
    badge.classList.add('ok');
    badge.textContent = t.statusStrict(faustusWantSet.size);
  } else {
    badge.classList.add('ok');
    badge.textContent = t.statusOpen;
  }
  const market = faustusMarket?.market;
  if (enabled && (!market || market.status === 'unknown' || market.status === 'stale' || market.bindings?.some(b => !b.available))) {
    badge.classList.remove('ok');
    badge.classList.add('warn');
    badge.textContent += market?.status === 'stale'
      ? (lang === 'ru' ? ' · Курсы устарели' : ' · Rates expired')
      : (lang === 'ru' ? ' · Проверьте рынок' : ' · Check availability');
  }
}

function renderFaustusCategorySelect() {
  const sel = $('faustusCategory');
  if (!sel) return;
  const prev = sel.value || '';
  const t = FT();
  sel.setAttribute('aria-label', t.allCategories);
  const opts = [`<option value="">${esc(t.allCategories)} (${faustusItems.length})</option>`];
  for (const cat of faustusCategories) {
    opts.push(`<option value="${esc(cat.id)}">${esc(cat.name)} (${cat.count})</option>`);
  }
  sel.innerHTML = opts.join('');
  if (prev && faustusCategories.some(c => c.id === prev)) sel.value = prev;
}

function renderFaustusPresets() {
  const box = $('faustusPresetBar');
  if (!box) return;
  box.innerHTML = faustusPresets.map(p => {
    const label = lang === 'ru' ? p.nameRu : p.nameEn;
    const desc = lang === 'ru' ? p.descriptionRu : p.descriptionEn;
    return `<button type="button" class="qchip" data-fpreset="${esc(p.id)}" title="${esc(desc)}">${esc(label)} (${(p.itemIds || []).length})</button>`;
  }).join('');
  box.querySelectorAll('[data-fpreset]').forEach(btn => {
    btn.onclick = () => {
      const preset = faustusPresets.find(x => x.id === btn.dataset.fpreset);
      if (!preset) return;
      faustusWantSet = new Set(preset.itemIds || []);
      faustusPaySet = new Set(preset.payItemIds || []);
      faustusActiveListMode = 'want';
      updateFaustusModeLabels();
      updateFaustusStatusBadge();
      renderFaustusItems();
      studioNav.refresh('faustus');
      const label = lang === 'ru' ? preset.nameRu : preset.nameEn;
      toast(FT().presetApplied(label), 'info');
    };
  });
}

function fillFaustusForm(cfg) {
  const c = cfg || {};
  $('faustusEnabled').checked = !!c.enabled;
  $('faustusStrictAllowlist').checked = c.strictAllowlist !== false;
  $('faustusNotifyChat').checked = c.notifyReasonInChat !== false;
  $('faustusGoldFee').value = c.goldFeeMultiplier ?? 1;
  $('faustusOrderSlots').value = c.orderSlots ?? 0;
  $('faustusSpreadScale').value = c.spreadScale ?? 1;
  $('faustusPatientRange').value = c.patientRange ?? 1;
  $('faustusPatientSpeed').value = c.patientSpeed ?? 1;
  $('faustusCatchUpHours').value = c.catchUpHours ?? 168;
  $('faustusMaxRateAgeDays').value = c.maxRateAgeDays ?? 7;
  renderFaustusMarket();
  $('faustusVolumeShare').value = c.volumeShare ?? 1;
  $('faustusMaxQty').value = c.maxQuantityPerOrder ?? 0;
  $('faustusMaxPerDay').value = c.maxOrdersPerDayPerAccount ?? 0;
  faustusWantSet = new Set(Array.isArray(c.allowedItemIds) ? c.allowedItemIds : []);
  faustusPaySet = new Set(Array.isArray(c.allowedPayItemIds) ? c.allowedPayItemIds : []);
  updateFaustusModeLabels();
  updateFaustusStatusBadge();
  syncFaustusDisabledState();
}

function collectFaustusForm() {
  const num = (id, def) => {
    const v = parseFloat($(id).value);
    return Number.isFinite(v) ? v : def;
  };
  const intVal = (id, def) => {
    const v = parseInt($(id).value, 10);
    return Number.isFinite(v) ? v : def;
  };
  return {
    enabled: !!$('faustusEnabled').checked,
    strictAllowlist: !!$('faustusStrictAllowlist').checked,
    notifyReasonInChat: !!$('faustusNotifyChat').checked,
    goldFeeMultiplier: num('faustusGoldFee', 1),
    orderSlots: intVal('faustusOrderSlots', 0),
    spreadScale: num('faustusSpreadScale', 1),
    patientRange: num('faustusPatientRange', 1),
    patientSpeed: num('faustusPatientSpeed', 1),
    catchUpHours: intVal('faustusCatchUpHours', 168),
    maxRateAgeDays: num('faustusMaxRateAgeDays', 7),
    volumeShare: num('faustusVolumeShare', 1),
    maxQuantityPerOrder: intVal('faustusMaxQty', 0),
    maxOrdersPerDayPerAccount: intVal('faustusMaxPerDay', 0),
    allowedItemIds: Array.from(faustusWantSet),
    allowedPayItemIds: Array.from(faustusPaySet),
  };
}

function syncFaustusDisabledState() {
  const enabled = !!$('faustusEnabled')?.checked;
  const strict = !!$('faustusStrictAllowlist')?.checked;
  const body = $('faustusEconomyBody');
  if (body) body.classList.toggle('gamba-is-off', !enabled);
  const allowCard = $('faustusAllowlistCard');
  if (allowCard) allowCard.classList.toggle('gamba-is-off', !enabled || !strict);
  updateFaustusStatusBadge();
}

function faustusFilteredItems() {
  const q = ($('faustusSearch')?.value || '').trim().toLowerCase();
  const cat = $('faustusCategory')?.value || '';
  const onlySel = !!$('faustusOnlySelected')?.checked;
  const activeSet = faustusCurrentSet();

  return faustusItems.filter(item => {
    if (cat && item.categoryId !== cat) return false;
    if (onlySel && !activeSet.has(item.id)) return false;
    if (q && !item.name.toLowerCase().includes(q)
        && !item.id.toLowerCase().includes(q)
        && !item.categoryName.toLowerCase().includes(q)
        && !item.subCategoryName.toLowerCase().includes(q)) {
      return false;
    }
    return true;
  });
}

function renderFaustusItems() {
  const listEl = $('faustusItemsList');
  const sumEl = $('faustusFilterSummary');
  if (!listEl) return;
  const t = FT();

  if (!faustusLoaded) {
    listEl.innerHTML = `<div class="gamba-empty">${esc(t.loading)}</div>`;
    if (sumEl) sumEl.textContent = '';
    return;
  }

  const filtered = faustusFilteredItems();
  const activeSet = faustusCurrentSet();
  const maxRender = 250;
  const visible = filtered.slice(0, maxRender);

  if (sumEl) {
    sumEl.textContent = t.summary(filtered.length, faustusItems.length, faustusWantSet.size, faustusPaySet.size);
  }

  if (visible.length === 0) {
    listEl.innerHTML = `<div class="gamba-empty">${esc(t.emptyList)}</div>`;
    return;
  }

  listEl.innerHTML = visible.map(item => {
    const checked = activeSet.has(item.id);
    const feeTxt = item.itemsPerGold ? t.feeItemsPerGold(item.goldFee) : t.feePerItem(item.goldFee);
    const iconHtml = item.iconArt
      ? `<img class="faustus-item-ico" width="24" height="24" data-kind="currency" loading="lazy" decoding="async" alt="" src="${window.bsSprites.url(item.iconArt)}" onerror="gambaIconFail(this)">`
      : `<span class="faustus-item-ico bs-ico-fallback" aria-hidden="true">${BS_ICO_SVG.currency || BS_ICO_SVG.item}</span>`;
    return `<label class="faustus-item-row${checked ? ' is-selected' : ''}" data-fid="${esc(item.id)}">
      <input type="checkbox" data-fchk="${esc(item.id)}"${checked ? ' checked' : ''}>
      ${iconHtml}
      <span class="faustus-item-info">
        <span class="faustus-item-name">${esc(item.name)}</span>
        <span class="faustus-item-meta">${esc(item.categoryName)} · ${esc(feeTxt)}</span>
      </span>
    </label>`;
  }).join('');

  listEl.querySelectorAll('[data-fchk]').forEach(chk => {
    chk.onchange = () => {
      const id = chk.dataset.fchk;
      const set = faustusCurrentSet();
      if (chk.checked) set.add(id);
      else set.delete(id);
      chk.closest('.faustus-item-row')?.classList.toggle('is-selected', chk.checked);
      updateFaustusModeLabels();
      updateFaustusStatusBadge();
      const filteredNow = faustusFilteredItems();
      if (sumEl) sumEl.textContent = FT().summary(filteredNow.length, faustusItems.length, faustusWantSet.size, faustusPaySet.size);
    };
  });
}

async function loadFaustusExchange() {
  if (faustusPending) return;
  ++faustusCheck;
  const current = faustusReq.begin();
  faustusLoading = true;
  faustusLoadSignal = studioSignal;
  const res = await apiRequest('/api/faustus/catalog', { signal: faustusLoadSignal }, current);
  if (!current()) return;
  faustusLoading = false;
  if (!res.ok) return;
  const data = res.data || {};
  fxProcessScope = data.processScope;
  faustusMarket = data.activeMarket || null;
  faustusConfig = data.config || {};
  faustusItems = Array.isArray(data.items) ? data.items : [];
  faustusCategories = Array.isArray(data.categories) ? data.categories : [];
  faustusPresets = Array.isArray(data.presets) ? data.presets : [];
  faustusLoaded = true;
  renderFaustusCategorySelect();
  renderFaustusPresets();
  restoreFaustusForm();
  if (typeof BSUI !== 'undefined' && typeof BSUI.consumeFocusField === 'function') {
    BSUI.consumeFocusField($('gambaSubFaustus') || document);
  }
}

function ensureFaustusExchangeLoaded() {
  if (!faustusLoaded && (!faustusLoading || faustusLoadSignal?.aborted)) loadFaustusExchange();
  else if (faustusLoaded) refreshFaustusMarket();
}

async function writeFaustus(reset) {
  if (!faustusLoaded || faustusPending) return false;
  faustusPending = true;
  ++faustusCheck;
  const panel = $('gambaSubFaustus');
  const buttons = [$('btnSaveFaustus'), $('btnResetFaustus')];
  try {
    if (reset && !(await bsConfirm(FT().resetConfirm))) return false;
    if (!reset && typeof validNumbers === 'function' && !validNumbers(panel.querySelectorAll('input[type="number"]'))) return false;
    const payload = collectFaustusForm();
    for (const button of buttons) button.disabled = true;
    panel.inert = true;
    const res = await apiRequest('/api/faustus/' + (reset ? 'reset' : 'save'), reset ? { method: 'POST' } : {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(payload),
    });
    if (!res.ok) return false;
    faustusMarket = res.data.activeMarket || null;
    faustusConfig = res.data.config || (reset ? {} : payload);
    fillFaustusForm(faustusConfig);
    renderFaustusItems();
    studioNav.baseline('faustus', collectFaustusForm);
    if (typeof refreshStudioChanges === 'function') refreshStudioChanges();
    toast(reset ? FT().resetToast : FT().savedToast);
    return true;
  } finally {
    faustusPending = false;
    panel.inert = false;
    for (const button of buttons) button.disabled = false;
  }
}

function saveFaustusExchange() { return writeFaustus(false); }
function resetFaustusExchange() { return writeFaustus(true); }
function wireFaustusExchangeEvents() {
  studioNav.register('faustus', { save: saveFaustusExchange, discard: restoreFaustusForm, onDirty: markFaustusDraft });
  window.addEventListener('focus', () => {
    if (studioNav.currentView() === 'faustus') refreshFaustusMarket();
  });
  const bind = (id, ev, fn) => { const el = $(id); if (el) el[ev] = fn; };
  bind('btnSaveFaustus', 'onclick', saveFaustusExchange);
  bind('btnResetFaustus', 'onclick', resetFaustusExchange);
  bind('faustusEnabled', 'onchange', syncFaustusDisabledState);
  bind('faustusStrictAllowlist', 'onchange', syncFaustusDisabledState);
  bind('faustusModeWant', 'onclick', () => {
    faustusActiveListMode = 'want';
    updateFaustusModeLabels();
    renderFaustusItems();
  });
  bind('faustusModePay', 'onclick', () => {
    faustusActiveListMode = 'pay';
    updateFaustusModeLabels();
    renderFaustusItems();
  });
  bind('faustusSearch', 'oninput', renderFaustusItems);
  bind('faustusCategory', 'onchange', renderFaustusItems);
  bind('faustusOnlySelected', 'onchange', renderFaustusItems);

  bind('btnFaustusSelectCat', 'onclick', () => {
    const items = faustusFilteredItems();
    const set = faustusCurrentSet();
    for (const item of items) set.add(item.id);
    updateFaustusModeLabels();
    updateFaustusStatusBadge();
    renderFaustusItems();
    toast(FT().catSelected(items.length), 'info');
  });

  bind('btnFaustusDeselectCat', 'onclick', () => {
    const items = faustusFilteredItems();
    const set = faustusCurrentSet();
    for (const item of items) set.delete(item.id);
    updateFaustusModeLabels();
    updateFaustusStatusBadge();
    renderFaustusItems();
    toast(FT().catDeselected(items.length), 'info');
  });

  bind('btnFaustusClearList', 'onclick', async () => {
    if (faustusCurrentSet().size === 0) return;
    if (!(await bsConfirm(FT().clearConfirm))) return;
    faustusCurrentSet().clear();
    updateFaustusModeLabels();
    updateFaustusStatusBadge();
    renderFaustusItems();
    studioNav.refresh('faustus');
  });
}
