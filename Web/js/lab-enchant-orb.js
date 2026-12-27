// ===== LABYRINTH ENCHANT ORB (POOL EXPLORER) =====
const LAB_ORB_I18N = {
  ru: {
    title: 'Сфера зачарования Лабиринта',
    desc: 'Применение сферы (ПКМ → ЛКМ) по шлему, перчаткам, ботинкам или поясу, а также настройка выпадения с Изаро, сундуков Лабиринта и боссов карт. По умолчанию выключено.',
    enabled: 'Включить Сферу энчанта Лабиринта',
    save: 'Сохранить сферу',
    reset: 'Сбросить сферу',
    resetConfirm: 'Сбросить настройки Сферы энчанта Лабиринта к ванили (выкл.)?',
    savedToast: 'Настройки Сферы энчанта Лабиринта сохранены и применены!',
    resetToast: 'Сфера энчанта Лабиринта сброшена к ванильному режиму.',
    statusOff: 'Выкл. (ваниль)',
    statusOn: 'Активна',
    slotsTitle: 'Разрешённые слоты экипировки',
    allowHelmet: 'Шлем',
    allowGloves: 'Перчатки',
    allowBoots: 'Ботинки',
    allowBelt: 'Пояс',
    rulesTitle: 'Правила ролла и применения',
    tierMode: 'Тир пула Лабиринта',
    tierEternal: 'Вечный Лабиринт (максимальный тир)',
    tierMerciless: 'Безжалостный Лабиринт',
    tierCruel: 'Жестокий Лабиринт',
    tierNormal: 'Обычный Лабиринт',
    tierAll: 'Все тиры вместе',
    allowCorrupted: 'Разрешить осквернённые предметы',
    allowCorruptedHlp: 'Отражённые предметы всегда запрещены.',
    preventRepeat: 'Не повторять текущий энчант',
    preventRepeatHlp: 'Исключает ровно тот же мод, который уже стоит на предмете (если в пуле > 1 варианта).',
    announceChat: 'Писать выпавший энчант в чат игроку',
    skillBias: 'Приоритет вставленных активных камней (шлем, ×)',
    skillBiasHlp: '1.0 = честный ванильный вес. До 100× повышает вес шлемовых энчантов для активных умений в экипировке игрока.',
    dropsTitle: 'Источники выпадения сферы',
    dropBosses: 'Выпадение с финального Изаро',
    bossChance: 'Шанс с Изаро (%)',
    dropChests: 'Выпадение из сундуков сокровищницы Лабиринта',
    chestChance: 'Шанс из сундуков (%)',
    globalChance: 'Глобальный шанс с боссов карт / эндгейма (%)',
    globalChanceHlp: '0% = только Лабиринт. Значение > 0 добавляет шанс выпадения с уникальных боссов 68+.',
    honestNote: 'Применяйте сферу ПКМ → ЛКМ по предмету в инвентаре или тайнике (надетые вещи необходимо предварительно снять; отражённые предметы всегда отклоняются). Существующее зачарование Лабиринта заменяется без изменения собственных и добавленных свойств, гнёзд и качества. Команда для проверки: /bs_lab_orb [1–9].',
    poolTitle: 'Зачарования Лабиринта',
    poolSearchPh: 'Поиск по описанию, ID мода или имени умения...',
    slotAll: 'Все слоты',
    slotHelmet: 'Шлем',
    slotGloves: 'Перчатки',
    slotBoots: 'Ботинки',
    slotBelt: 'Пояс',
    tierFilterAll: 'Все тиры',
    tierShortNormal: 'Обычный',
    tierShortCruel: 'Жестокий',
    tierShortMerciless: 'Безжалостный',
    tierShortEternal: 'Вечный',
    thDesc: 'Описание зачарования / ID',
    thSlot: 'Слот',
    thTier: 'Тир',
    thLevel: 'Ур.',
    thWeight: 'Вес',
    kpiTotal: 'Всего зачарований',
    kpiBase: 'База валюты',
    kpiBaseOk: 'Найдена',
    kpiBaseMissing: 'Не найдена',
    countFound: n => `Найдено: ${n}`,
    pageInfo: (p, total) => `Стр. ${p} / ${total}`,
    emptyPool: 'Зачарования по текущему фильтру не найдены.',
    loading: 'Загружаем список…',
    errorPool: 'Не удалось загрузить список зачарований.',
    retry: 'Повторить',
  },
  en: {
    title: 'Labyrinth Enchant Orb',
    desc: 'Apply the orb (right-click -> left-click) to a helmet, gloves, boots, or belt, with configurable drops from Izaro, Labyrinth treasure chests, and map bosses. Off by default.',
    enabled: 'Enable Labyrinth Enchant Orb',
    save: 'Save Orb',
    reset: 'Reset Orb',
    resetConfirm: 'Reset Labyrinth Enchant Orb settings back to stock (off)?',
    savedToast: 'Labyrinth Enchant Orb settings saved and applied live!',
    resetToast: 'Labyrinth Enchant Orb reset to stock mode.',
    statusOff: 'Off (stock)',
    statusOn: 'Active',
    slotsTitle: 'Allowed Equipment Slots',
    allowHelmet: 'Helmet',
    allowGloves: 'Gloves',
    allowBoots: 'Boots',
    allowBelt: 'Belt',
    rulesTitle: 'Rolling & Application Rules',
    tierMode: 'Labyrinth Pool Tier',
    tierEternal: 'Eternal / Uber Lab (highest tier)',
    tierMerciless: 'Merciless Lab',
    tierCruel: 'Cruel Lab',
    tierNormal: 'Normal Lab',
    tierAll: 'All tiers combined',
    allowCorrupted: 'Allow Corrupted items',
    allowCorruptedHlp: 'Mirrored items are always refused.',
    preventRepeat: 'Prevent repeating current enchant',
    preventRepeatHlp: 'Excludes the exact enchant mod already on the item (when pool has > 1 option).',
    announceChat: 'Announce rolled enchant in player chat',
    skillBias: 'Equipped active skill bias (helmet, x)',
    skillBiasHlp: '1.0 = fair vanilla weights. Up to 100x boosts helmet enchants matching active gems socketed in equipped gear.',
    dropsTitle: 'Orb Drop Sources',
    dropBosses: 'Drop from final Izaro',
    bossChance: 'Izaro drop chance (%)',
    dropChests: 'Drop from Labyrinth treasure chests',
    chestChance: 'Lab chest drop chance (%)',
    globalChance: 'Global map / endgame boss drop chance (%)',
    globalChanceHlp: '0% = Labyrinth only. Values > 0 add a drop chance on level 68+ unique bosses.',
    honestNote: 'Apply the orb via right-click -> left-click on an item in inventory or stash (unequip worn gear first; mirrored items are always refused). Replaces only the existing Labyrinth enchantment without touching implicits, explicits, sockets, or quality. Admin test command: /bs_lab_orb [1-9].',
    poolTitle: 'Labyrinth enchantments',
    poolSearchPh: 'Search by description, mod ID, or skill name...',
    slotAll: 'All slots',
    slotHelmet: 'Helmet',
    slotGloves: 'Gloves',
    slotBoots: 'Boots',
    slotBelt: 'Belt',
    tierFilterAll: 'All tiers',
    tierShortNormal: 'Normal',
    tierShortCruel: 'Cruel',
    tierShortMerciless: 'Merciless',
    tierShortEternal: 'Eternal',
    thDesc: 'Enchantment Description / ID',
    thSlot: 'Slot',
    thTier: 'Tier',
    thLevel: 'Lvl',
    thWeight: 'Weight',
    kpiTotal: 'Total Enchantments',
    kpiBase: 'Currency Base',
    kpiBaseOk: 'Ready',
    kpiBaseMissing: 'Missing',
    countFound: n => `Found: ${n}`,
    pageInfo: (p, total) => `Page ${p} / ${total}`,
    emptyPool: 'No enchantments match the current filter.',
    loading: 'Loading enchantments…',
    errorPool: 'Failed to load the enchantments list.',
    retry: 'Retry',
  },
};

var labOrbLoaded = false;
(() => {
  const LAB_ORB_DEFAULTS = {
    enabled: false,
    allowHelmet: true,
    allowGloves: true,
    allowBoots: true,
    allowBelt: true,
    allowCorrupted: false,
    tierMode: 'eternal',
    preventRepeatCurrentEnchant: true,
    equippedSkillBiasMultiplier: 1,
    dropFromLabBosses: true,
    labBossDropChancePct: 100,
    dropFromLabChests: true,
    labChestDropChancePct: 20,
    globalDropChancePct: 0,
    announceRollInChat: true,
  };

  let labOrbLoading = null;
  let labOrbConfig = null;
  let labOrbSaved = null;
  let labOrbDraft = null;
  let labOrbCatalog = null;
  let labOrbPoolPage = 1;
  let labOrbPoolTotal = 0;
  const labOrbPoolPageSize = 40;
  const labOrbPoolRequests = latestRequest();
  let labOrbPoolAbort = null;
  let labOrbPoolFailed = false;

  function normalizeLabOrbConfig(cfg) {
    const c = cfg || {};
    return {
      enabled: !!c.enabled,
      allowHelmet: c.allowHelmet !== false,
      allowGloves: c.allowGloves !== false,
      allowBoots: c.allowBoots !== false,
      allowBelt: c.allowBelt !== false,
      allowCorrupted: !!c.allowCorrupted,
      tierMode: c.tierMode || 'eternal',
      preventRepeatCurrentEnchant: c.preventRepeatCurrentEnchant !== false,
      equippedSkillBiasMultiplier: Number.isFinite(Number(c.equippedSkillBiasMultiplier)) ? Number(c.equippedSkillBiasMultiplier) : 1,
      dropFromLabBosses: c.dropFromLabBosses !== false,
      labBossDropChancePct: Number.isFinite(Number(c.labBossDropChancePct)) ? Number(c.labBossDropChancePct) : 100,
      dropFromLabChests: c.dropFromLabChests !== false,
      labChestDropChancePct: Number.isFinite(Number(c.labChestDropChancePct)) ? Number(c.labChestDropChancePct) : 20,
      globalDropChancePct: Number.isFinite(Number(c.globalDropChancePct)) ? Number(c.globalDropChancePct) : 0,
      announceRollInChat: c.announceRollInChat !== false,
    };
  }

  function labOrbDirtyCount() {
    if (!labOrbLoaded || !labOrbSaved || !labOrbDraft) return 0;
    return typeof bsSync !== 'undefined'
      ? bsSync.countDiffs(labOrbSaved, labOrbDraft)
      : (JSON.stringify(labOrbSaved) === JSON.stringify(labOrbDraft) ? 0 : 1);
  }

  function countLabOrbActive() {
    if (!labOrbDraft || !labOrbDraft.enabled) return 0;
    let n = 1;
    for (const [k, defVal] of Object.entries(LAB_ORB_DEFAULTS)) {
      if (k === 'enabled') continue;
      const v = labOrbDraft[k];
      if (typeof defVal === 'boolean') { if (Boolean(v) !== defVal) n++; }
      else if (typeof defVal === 'string') { if (String(v) !== defVal) n++; }
      else if (Math.abs(Number(v ?? defVal) - defVal) > 1e-6) n++;
    }
    return n;
  }

  function syncLabOrbDraftFromDom() {
    if (!$('labOrbEnabled')) return;
    labOrbDraft = normalizeLabOrbConfig(readLabOrbForm());
  }

  function LOT() {
    return LAB_ORB_I18N[lang] || LAB_ORB_I18N.ru;
  }

  function numVal(id, fallback) {
    const el = $(id);
    if (!el) return fallback;
    const v = Number(el.value);
    return Number.isFinite(v) ? v : fallback;
  }

  function updateLabOrbStatusBadge() {
    const badge = $('labOrbStatusBadge');
    if (!badge) return;
    const t = LOT();
    const enabled = !!$('labOrbEnabled')?.checked;
    badge.textContent = enabled ? t.statusOn : t.statusOff;
    badge.className = enabled ? 'badge ok' : 'badge';
  }

  function syncLabOrbDisabledState() {
    updateLabOrbStatusBadge();
    const enabled = !!$('labOrbEnabled')?.checked;
    const body = $('labOrbSettingsBody');
    if (body) body.classList.toggle('is-muted', !enabled);
    const bossPct = $('labOrbBossChancePct');
    if (bossPct) bossPct.disabled = !($('labOrbDropBosses')?.checked);
    const chestPct = $('labOrbChestChancePct');
    if (chestPct) chestPct.disabled = !($('labOrbDropChests')?.checked);
  }

  function fillLabOrbForm(cfg) {
    if (!cfg) return;
    const setChk = (id, v) => { const el = $(id); if (el) el.checked = !!v; };
    const setVal = (id, v) => { const el = $(id); if (el) el.value = String(v); };
    setChk('labOrbEnabled', cfg.enabled);
    setChk('labOrbAllowHelmet', cfg.allowHelmet !== false);
    setChk('labOrbAllowGloves', cfg.allowGloves !== false);
    setChk('labOrbAllowBoots', cfg.allowBoots !== false);
    setChk('labOrbAllowBelt', cfg.allowBelt !== false);
    setChk('labOrbAllowCorrupted', cfg.allowCorrupted);
    setVal('labOrbTierMode', cfg.tierMode || 'eternal');
    setChk('labOrbPreventRepeat', cfg.preventRepeatCurrentEnchant !== false);
    setVal('labOrbSkillBias', cfg.equippedSkillBiasMultiplier ?? 1);
    setChk('labOrbDropBosses', cfg.dropFromLabBosses !== false);
    setVal('labOrbBossChancePct', cfg.labBossDropChancePct ?? 100);
    setChk('labOrbDropChests', cfg.dropFromLabChests !== false);
    setVal('labOrbChestChancePct', cfg.labChestDropChancePct ?? 20);
    setVal('labOrbGlobalChancePct', cfg.globalDropChancePct ?? 0);
    setChk('labOrbAnnounceChat', cfg.announceRollInChat !== false);
    syncLabOrbDisabledState();
  }

  function readLabOrbForm() {
    return {
      enabled: !!$('labOrbEnabled')?.checked,
      allowHelmet: !!$('labOrbAllowHelmet')?.checked,
      allowGloves: !!$('labOrbAllowGloves')?.checked,
      allowBoots: !!$('labOrbAllowBoots')?.checked,
      allowBelt: !!$('labOrbAllowBelt')?.checked,
      allowCorrupted: !!$('labOrbAllowCorrupted')?.checked,
      tierMode: $('labOrbTierMode')?.value || 'eternal',
      preventRepeatCurrentEnchant: !!$('labOrbPreventRepeat')?.checked,
      equippedSkillBiasMultiplier: numVal('labOrbSkillBias', 1),
      dropFromLabBosses: !!$('labOrbDropBosses')?.checked,
      labBossDropChancePct: numVal('labOrbBossChancePct', 100),
      dropFromLabChests: !!$('labOrbDropChests')?.checked,
      labChestDropChancePct: numVal('labOrbChestChancePct', 20),
      globalDropChancePct: numVal('labOrbGlobalChancePct', 0),
      announceRollInChat: !!$('labOrbAnnounceChat')?.checked,
    };
  }

  function slotLabel(slotKey) {
    const t = LOT();
    if (slotKey === 'helmet') return t.slotHelmet;
    if (slotKey === 'gloves') return t.slotGloves;
    if (slotKey === 'boots') return t.slotBoots;
    if (slotKey === 'belt') return t.slotBelt;
    return slotKey;
  }

  function tierLabel(tier) {
    const t = LOT();
    if (tier === 'normal') return t.tierShortNormal;
    if (tier === 'cruel') return t.tierShortCruel;
    if (tier === 'merciless') return t.tierShortMerciless;
    if (tier === 'eternal') return t.tierShortEternal;
    return tier;
  }

  function renderLabOrbCatalogKpis() {
    const host = $('labOrbCatalogKpis');
    if (!host) return;
    const t = LOT();
    if (!labOrbCatalog) {
      host.innerHTML = '';
      return;
    }
    const slots = labOrbCatalog.slots || [];
    const tiles = slots.map(s => `
      <div class="kpi-tile">
        <div class="kpi-label">${esc(slotLabel(s.slot))}</div>
        <div class="kpi-val">${s.total}</div>
        <div class="kpi-sub">N:${s.normal} · C:${s.cruel} · M:${s.merciless} · E:${s.eternal}</div>
      </div>`).join('');
    const baseState = labOrbCatalog.baseTypeExists ? t.kpiBaseOk : t.kpiBaseMissing;
    host.innerHTML = tiles + `
      <div class="kpi-tile">
        <div class="kpi-label">${esc(t.kpiTotal)}</div>
        <div class="kpi-val">${labOrbCatalog.totalEnchants || 0}</div>
        <div class="kpi-sub">${esc(t.kpiBase)}: ${esc(baseState)}</div>
      </div>`;
  }

  function renderLabOrbPoolError(detail) {
    const tbody = $('labOrbPoolBody');
    if (!tbody) return;
    const t = LOT();
    labOrbPoolFailed = true;
    const msg = detail ? `${t.errorPool} (${detail})` : t.errorPool;
    tbody.innerHTML = `<tr data-lab-orb-state="error"><td colspan="5" class="lab-orb-empty"><div>${esc(msg)}</div><div class="u-mt-8"><button type="button" class="btn sm" data-lab-orb-retry="1">${esc(t.retry)}</button></div></td></tr>`;
    const retryBtn = tbody.querySelector('[data-lab-orb-retry]');
    if (retryBtn) {
      retryBtn.onclick = () => {
        if (!labOrbLoaded) loadLabEnchantOrb();
        else loadLabOrbPool(false);
      };
    }
  }

  function nextLabOrbPoolSignal() {
    if (labOrbPoolAbort) labOrbPoolAbort.abort();
    const ctrl = new AbortController();
    labOrbPoolAbort = ctrl;
    const viewSig = typeof bsView === 'function' ? bsView('laborb') : null;
    if (viewSig) {
      if (viewSig.aborted) ctrl.abort();
      else viewSig.addEventListener('abort', () => ctrl.abort(), { once: true });
    }
    return ctrl.signal;
  }

  async function loadLabOrbPool(resetPage = false) {
    if (studioNav.currentView() !== 'laborb') return;
    if (resetPage) labOrbPoolPage = 1;
    const tbody = $('labOrbPoolBody');
    const t = LOT();
    if (tbody && (!labOrbPoolTotal || labOrbPoolFailed)) {
      tbody.innerHTML = `<tr data-lab-orb-state="loading"><td colspan="5" class="lab-orb-empty">${esc(t.loading)}</td></tr>`;
    }
    const slot = $('labOrbPoolSlot')?.value || 'helmet';
    const tier = $('labOrbPoolTier')?.value || 'eternal';
    const q = $('labOrbPoolSearch')?.value || '';
    const url = `/api/crafting/lab-orb/pool?slot=${encodeURIComponent(slot)}&tier=${encodeURIComponent(tier)}&q=${encodeURIComponent(q)}&page=${labOrbPoolPage}&pageSize=${labOrbPoolPageSize}`;
    const isCurrent = labOrbPoolRequests.begin();
    const signal = nextLabOrbPoolSignal();
    const res = await apiRequest(url, { signal });
    if (!isCurrent() || signal.aborted) return;
    if (!res || !res.ok) {
      renderLabOrbPoolError(res?.message || (res?.status ? `HTTP ${res.status}` : ''));
      return;
    }
    labOrbPoolFailed = false;
    const data = res.data || {};
    labOrbPoolTotal = data.total || 0;
    const items = data.items || [];
    const totalPages = Math.max(1, Math.ceil(labOrbPoolTotal / labOrbPoolPageSize));
    if ($('labOrbPoolCount')) $('labOrbPoolCount').textContent = t.countFound(labOrbPoolTotal);
    if ($('labOrbPoolPageInfo')) $('labOrbPoolPageInfo').textContent = t.pageInfo(labOrbPoolPage, totalPages);
    if ($('labOrbPoolPrev')) $('labOrbPoolPrev').disabled = labOrbPoolPage <= 1;
    if ($('labOrbPoolNext')) $('labOrbPoolNext').disabled = labOrbPoolPage >= totalPages;

    if (!tbody) return;
    if (items.length === 0) {
      tbody.innerHTML = `<tr data-lab-orb-state="empty"><td colspan="5" class="lab-orb-empty">${esc(t.emptyPool)}</td></tr>`;
      return;
    }
    tbody.innerHTML = items.map(item => `
      <tr>
        <td>
          <div class="lab-orb-desc">${esc(item.description || item.name || item.modId)}</div>
          <div class="lab-orb-meta">
            <span>${esc(item.modId)}</span>
            ${item.skillDisplayName ? `<span class="badge">${esc(item.skillDisplayName)}</span>` : ''}
          </div>
        </td>
        <td>${esc(slotLabel(item.slotKey))}</td>
        <td><span class="badge">${esc(tierLabel(item.tier))}</span></td>
        <td class="lab-orb-num">${item.level}</td>
        <td class="lab-orb-num">${item.weight}</td>
      </tr>`).join('');
  }

  async function ensureLabOrbConfigLoaded() {
    if (labOrbLoaded && labOrbDraft) return true;
    const res = await apiRequest('/api/crafting/lab-orb/config', { cache: 'no-store' });
    if (!res || !res.ok) return false;
    const norm = normalizeLabOrbConfig(res.data?.config || {});
    labOrbConfig = norm;
    labOrbCatalog = res.data?.catalog || labOrbCatalog;
    const wasDirty = labOrbDirtyCount() > 0;
    labOrbSaved = { ...norm };
    if (!labOrbDraft || !wasDirty) labOrbDraft = { ...norm };
    labOrbLoaded = true;
    fillLabOrbForm(labOrbDraft);
    renderLabOrbCatalogKpis();
    if (typeof bsSync !== 'undefined') bsSync.notify('lab_orb', 'loaded', 'lab_orb');
    return true;
  }

  async function loadLabEnchantOrb(forceDiscard = false) {
    const viewSig = bsView('laborb');
    if (!forceDiscard && labOrbLoading === viewSig) return;
    labOrbLoading = viewSig;
    const tbody = $('labOrbPoolBody');
    if (tbody && (!labOrbLoaded || labOrbPoolFailed)) {
      tbody.innerHTML = `<tr data-lab-orb-state="loading"><td colspan="5" class="lab-orb-empty">${esc(LOT().loading)}</td></tr>`;
    }
    try {
      const res = await apiRequest('/api/crafting/lab-orb/config', { signal: viewSig, cache: 'no-store' });
      if (viewSig?.aborted) return;
      if (!res || !res.ok) {
        renderLabOrbPoolError(res?.message || (res?.status ? `HTTP ${res.status}` : ''));
        return;
      }
      const wasDirty = !forceDiscard && labOrbDirtyCount() > 0;
      const norm = normalizeLabOrbConfig(res.data?.config || {});
      labOrbConfig = norm;
      labOrbCatalog = res.data?.catalog || null;
      labOrbSaved = { ...norm };
      if (forceDiscard || !labOrbDraft || !wasDirty) labOrbDraft = { ...norm };
      labOrbLoaded = true;
      fillLabOrbForm(labOrbDraft);
      renderLabOrbCatalogKpis();
      if (typeof bsSync !== 'undefined') bsSync.notify('lab_orb', 'loaded', 'lab_orb');
      await loadLabOrbPool(false);
    } finally {
      if (labOrbLoading === viewSig) labOrbLoading = null;
    }
  }

  async function resetLabOrbCache(reload = false) {
    labOrbLoaded = false;
    labOrbLoading = null;
    labOrbConfig = null;
    labOrbSaved = null;
    labOrbDraft = null;
    if (reload) {
      if (typeof studioNav !== 'undefined' && studioNav.currentView() === 'laborb') {
        await loadLabEnchantOrb(true);
      } else {
        await ensureLabOrbConfigLoaded();
      }
    } else if (typeof bsSync !== 'undefined') {
      bsSync.notify('lab_orb', 'loaded', 'lab_orb');
    }
  }

  async function saveLabEnchantOrb(opts = null) {
    const btn = $('btnLabOrbSave');
    const payload = $('labOrbEnabled') && !opts?.fromBatch ? normalizeLabOrbConfig(readLabOrbForm()) : normalizeLabOrbConfig(labOrbDraft || labOrbConfig || LAB_ORB_DEFAULTS);
    if (btn) btn.disabled = true;
    let res;
    try {
      const headers = { 'Content-Type': 'application/json' };
      if (opts?.skipRevision) headers['X-BS-Skip-Revision'] = '1';
      res = await apiRequest('/api/crafting/lab-orb/config', {
        method: 'POST',
        headers,
        body: JSON.stringify(payload),
      });
    } finally {
      if (btn) btn.disabled = false;
    }
    if (!res.ok) return false;
    const norm = normalizeLabOrbConfig(res.data?.config || payload);
    labOrbConfig = norm;
    labOrbSaved = { ...norm };
    labOrbDraft = { ...norm };
    labOrbCatalog = res.data?.catalog || labOrbCatalog;
    labOrbLoaded = true;
    fillLabOrbForm(labOrbDraft);
    renderLabOrbCatalogKpis();
    if (!opts?.skipBadgeRefresh && typeof refreshStudioChanges === 'function') refreshStudioChanges();
    if (typeof bsSync !== 'undefined') bsSync.notify('lab_orb', 'saved', 'lab_orb');
    if (!opts?.silentToast && typeof toast === 'function') toast(LOT().savedToast);
    return true;
  }

  async function discardLabEnchantOrb() {
    if (!labOrbSaved) return ensureLabOrbConfigLoaded();
    labOrbDraft = { ...labOrbSaved };
    fillLabOrbForm(labOrbDraft);
    if (typeof bsSync !== 'undefined') bsSync.notify('lab_orb', 'discarded', 'lab_orb');
    return true;
  }

  async function resetLabEnchantOrb() {
    if (!(await bsConfirm(LOT().resetConfirm))) return;
    const res = await apiRequest('/api/crafting/lab-orb/reset', { method: 'POST' });
    if (!res.ok) return;
    const norm = normalizeLabOrbConfig(res.data?.config || {});
    labOrbConfig = norm;
    labOrbSaved = { ...norm };
    labOrbDraft = { ...norm };
    labOrbCatalog = res.data?.catalog || labOrbCatalog;
    fillLabOrbForm(labOrbDraft);
    renderLabOrbCatalogKpis();
    if (typeof refreshStudioChanges === 'function') refreshStudioChanges();
    if (typeof bsSync !== 'undefined') bsSync.notify('lab_orb', 'saved', 'lab_orb');
    toast(LOT().resetToast);
  }

  function applyLangLabEnchantOrb() {
    const t = LOT();
    const set = (id, v) => { const el = $(id); if (el) el.textContent = v; };
    set('lblLabOrbTitle', t.title);
    set('hlpLabOrbDesc', t.desc);
    set('lblLabOrbEnabled', t.enabled);
    set('btnLabOrbSave', t.save);
    set('btnLabOrbReset', t.reset);
    set('lblLabOrbSlotsTitle', t.slotsTitle);
    set('lblLabOrbAllowHelmet', t.allowHelmet);
    set('lblLabOrbAllowGloves', t.allowGloves);
    set('lblLabOrbAllowBoots', t.allowBoots);
    set('lblLabOrbAllowBelt', t.allowBelt);
    set('lblLabOrbRulesTitle', t.rulesTitle);
    set('lblLabOrbTierMode', t.tierMode);
    set('optLabOrbTierEternal', t.tierEternal);
    set('optLabOrbTierMerciless', t.tierMerciless);
    set('optLabOrbTierCruel', t.tierCruel);
    set('optLabOrbTierNormal', t.tierNormal);
    set('optLabOrbTierAll', t.tierAll);
    set('lblLabOrbAllowCorrupted', t.allowCorrupted);
    set('hlpLabOrbAllowCorrupted', t.allowCorruptedHlp);
    set('lblLabOrbPreventRepeat', t.preventRepeat);
    set('hlpLabOrbPreventRepeat', t.preventRepeatHlp);
    set('lblLabOrbAnnounceChat', t.announceChat);
    set('lblLabOrbSkillBias', t.skillBias);
    set('hlpLabOrbSkillBias', t.skillBiasHlp);
    set('lblLabOrbDropsTitle', t.dropsTitle);
    set('lblLabOrbDropBosses', t.dropBosses);
    set('lblLabOrbBossChancePct', t.bossChance);
    set('lblLabOrbDropChests', t.dropChests);
    set('lblLabOrbChestChancePct', t.chestChance);
    set('lblLabOrbGlobalChancePct', t.globalChance);
    set('hlpLabOrbGlobalChancePct', t.globalChanceHlp);
    set('labOrbHonestNote', t.honestNote);
    set('lblLabOrbPoolTitle', t.poolTitle);
    if ($('labOrbPoolSearch')) $('labOrbPoolSearch').placeholder = t.poolSearchPh;
    set('optLabOrbPoolSlotAll', t.slotAll);
    set('optLabOrbPoolSlotHelmet', t.slotHelmet);
    set('optLabOrbPoolSlotGloves', t.slotGloves);
    set('optLabOrbPoolSlotBoots', t.slotBoots);
    set('optLabOrbPoolSlotBelt', t.slotBelt);
    set('optLabOrbPoolTierAll', t.tierFilterAll);
    set('optLabOrbPoolTierEternal', t.tierShortEternal);
    set('optLabOrbPoolTierMerciless', t.tierShortMerciless);
    set('optLabOrbPoolTierCruel', t.tierShortCruel);
    set('optLabOrbPoolTierNormal', t.tierShortNormal);
    set('thLabOrbDesc', t.thDesc);
    set('thLabOrbSlot', t.thSlot);
    set('thLabOrbTier', t.thTier);
    set('thLabOrbLevel', t.thLevel);
    set('thLabOrbWeight', t.thWeight);
    updateLabOrbStatusBadge();
    renderLabOrbCatalogKpis();
    if (labOrbLoaded && studioNav.currentView() === 'laborb') {
      loadLabOrbPool(false);
    } else if (labOrbPoolFailed && studioNav.currentView() === 'laborb') {
      renderLabOrbPoolError('');
    }
  }

  function wireLabEnchantOrbEvents() {
    const bind = (id, ev, fn) => { const el = $(id); if (el) el[ev] = fn; };
    bind('btnLabOrbSave', 'onclick', () => saveLabEnchantOrb());
    bind('btnLabOrbReset', 'onclick', resetLabEnchantOrb);
    const onFormEdit = () => {
      syncLabOrbDisabledState();
      syncLabOrbDraftFromDom();
      if (typeof bsSync !== 'undefined') bsSync.notify('lab_orb', 'draft', 'lab_orb');
    };
    bind('labOrbEnabled', 'onchange', onFormEdit);
    bind('labOrbDropBosses', 'onchange', onFormEdit);
    bind('labOrbDropChests', 'onchange', onFormEdit);
    const settingsBody = $('labOrbSettingsBody');
    if (settingsBody) {
      settingsBody.addEventListener('input', onFormEdit);
      settingsBody.addEventListener('change', onFormEdit);
    }
    bind('labOrbPoolSlot', 'onchange', () => loadLabOrbPool(true));
    bind('labOrbPoolTier', 'onchange', () => loadLabOrbPool(true));
    bind('labOrbPoolSearch', 'oninput', () => {
      if (labOrbPoolAbort) labOrbPoolAbort.abort();
      labOrbPoolRequests.schedule(() => loadLabOrbPool(true), 180);
    });
    bind('labOrbPoolPrev', 'onclick', () => {
      if (labOrbPoolPage > 1) {
        labOrbPoolPage--;
        loadLabOrbPool(false);
      }
    });
    bind('labOrbPoolNext', 'onclick', () => {
      const totalPages = Math.max(1, Math.ceil(labOrbPoolTotal / labOrbPoolPageSize));
      if (labOrbPoolPage < totalPages) {
        labOrbPoolPage++;
        loadLabOrbPool(false);
      }
    });
  }

  window.LAB_ORB_I18N = LAB_ORB_I18N;
  window.LAB_ORB_DEFAULTS = LAB_ORB_DEFAULTS;
  window.loadLabEnchantOrb = loadLabEnchantOrb;
  window.resetLabOrbCache = resetLabOrbCache;
  window.applyLangLabEnchantOrb = applyLangLabEnchantOrb;
  window.wireLabEnchantOrbEvents = wireLabEnchantOrbEvents;

  if (typeof bsSync !== 'undefined') {
    bsSync.register('lab_orb', {
      view: 'laborb',
      baseline: false,
      ensureLoaded: ensureLabOrbConfigLoaded,
      isLoaded: () => !!labOrbLoaded && !!labOrbDraft,
      getDraft: () => labOrbDraft,
      getSaved: () => labOrbSaved,
      applyExternal: () => { if (labOrbDraft) fillLabOrbForm(labOrbDraft); },
      save: opts => saveLabEnchantOrb(opts),
      discard: opts => discardLabEnchantOrb(opts),
      dirtyCount: () => labOrbDirtyCount(),
      isDirty: () => labOrbDirtyCount() > 0,
      countActive: () => countLabOrbActive()
    });
  }
})();
