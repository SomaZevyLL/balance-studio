const MIRAGE_I18N = {
  ru: {
    title: 'Восстановленный Мираж (Faridun)',
    sub: 'Полный цикл энкаунтера Миража на картах Атласа: Варашта и желания, воссозданная копия карты (CopyOf), Астральные цепи, тайники, ключ The Black Barya (Saresh) и 5 монет CurrencyWish*. Команды: /saresh (/barya) — порталы к Saresh, /bs_mirage.',
    refresh: 'Обновить',
    reset: 'Сбросить',
    save: 'Сохранить',
    on: 'Включено',
    off: 'Выключено',
    onGuaranteed: 'Включено (100% на картах)',
    saved: 'Настройки Миража сохранены!',
    resetOk: 'Настройки Миража сброшены в нейтральный старт.',
    confirmReset: 'Сбросить все настройки «Восстановленный Мираж (Faridun)» в значения по умолчанию и выключить модуль?',
    spawnCardTitle: 'Спавн на картах и Вход в Мираж',
    enabled: 'Восстановить энкаунтер Миража на картах',
    enabledHint: 'Нейтральный старт: при выключенном модуле хуки выходят мгновенно (O(1)), не влияя на карты. Внутри уже воссозданного Миража рекурсивный спавн всегда запрещён.',
    baseChancePct: 'Шанс появления на картах Атласа, %',
    minAreaLevel: 'Мин. уровень карты (1–100)',
    guaranteeOnMaps: '100% гарантия появления на обычных картах (для быстрого теста/фарма)',
    wishChoicesCount: 'Количество желаний в пуле (в нативном окне всегда 3 карточки)',
    astralChainCount: 'Астральных цепей внутри Миража (1–3)',
    zarokhAnomaliesCount: 'Аномалий Зароха в Мираже (0–30)',
    zarokhCacheChancePct: 'Шанс тайника Джинна с аномалии Зароха, %',
    enableFaridunDaemon: 'Усиливать босса Миража Астральным демоном (MapEnableFaridunDaemon)',
    applyFaridunLeagueVariants: 'Применять PR #2440 вариации лиг Фаридун внутри копии Миража',
    rewardsCardTitle: 'Награды, The Black Barya (Saresh) и Монеты желаний',
    rewardsCardHint: 'Настройки дропа внутри Миража (цепи, тайники, боссы, 10 уников Afarud/Maraketh) и обработчик 5 монет CurrencyWish*.',
    blackBaryaChance: 'Шанс дропа The Black Barya (ключ Saresh), %',
    rewardMultiplier: 'Общий множитель наград и тайников Миража (×)',
    wishCoinsMult: 'Множитель дропа 5 монет CurrencyWish* (×)',
    djinnVaalMult: 'Множитель дропа Djinn-Touched Vaal Orb (×)',
    harvestSeedMult: 'Множитель дропа Crystallised Rancour (×)',
    astrolabeMult: 'Множитель дропа Астролябий (11 шт., ×)',
    afarudUniqueMult: 'Множитель дропа 10 уников Afarud / Maraketh (×)',
    enableWishCoins: 'Включить обработчик 5 монет CurrencyWish* (ПКМ → ЛКМ)',
    minGemLevelForWishCoin: 'Мин. уровень активного камня для монет поддержки (1–20)',
    kpiWishes: 'Желаний в пуле',
    kpiPairs: 'Пар Afarud ↔ Maraketh',
    kpiAstrolabes: 'Астролябий',
    kpiBarya: 'Ключ Saresh',
    availYes: 'Готов',
    availNo: 'Нет в каталоге',
    infoTitle: 'Как работает восстановленный энкаунтер (честная заметка)',
    infoLine1: 'Освобождение и желания: убейте стражей Rotheld Warden вокруг «Free the Djinn» — при 0 стражах Джинн автоматически освобождается (с безопасным клик-фолбэком), появляется Варашта с нативными анимациями/озвучкой и 3-карточным окном FaridunChoicesWindow (0x02c9 + OpenUi 102). Сопартийцы синхронно попадают в один инстанс Миража.',
    infoLine2: 'Внутри Миража: нативное окружение FaridunLeagueMirage (1382), входной shockwave, Астральные цепи с 3 якорями, 3 лучами ServerBeamEffect, физическим сдвигом цепи (PullChain) и финалом MIRAGE COMPLETE (op 2); аномалии Зароха пробуждаются автоматически при приближении (~25 кл.), спавнят паки FaridunWishZarokhMonsters* и с настраиваемым шансом оставляют MinorCache*.',
    infoLine3: 'Навигация и выход: внутри Миража выдаётся нативный скилл Return to Mirage Portal (MiragePortalReturn, 36692) с 0.5-секундным кастом к выходному MultiplexPortal (0x008f, variation 256, защита истёкшей карты и блокировка городских порталов). Ключ The Black Barya открывает бой с Saresh командой /saresh (/barya) у Машины картоходца; /bs_mirage остаётся тихим аварийным/отладочным инструментом.',
    infoLine4: 'Замкнутый лут-цикл: в Мираже открыта миникарта, отключены глубины Бездны, активен прок Essence of Desolation (MapEssencePctChanceToHaveAdditionalFaridunEssence), а с монстров Afarud, Астральных стражей, Ridan и финальных тайников падают все 5 Afarud и 5 Restored Maraketh уников (конвертируемых монетами Coin of Restoration / Desecration).',
    wishesTitle: 'Курированный пул желаний Варашты (реальные статы и тайники)',
    thWishName: 'Желание',
    thWishFamily: 'Семейство',
    thWishEffect: 'Игровой эффект в Мираже',
    pairsTitle: 'Пары конвертации монет Coin of Restoration / Coin of Desecration',
    thAfarud: 'Афаруд-уник (Coin of Restoration →)',
    thMaraketh: 'Маракет-уник (Coin of Desecration →)',
    thBaseType: 'Базовый тип',
    openLeaguesHub: 'Открыть карточку в Хабе лиг ↗',
  },
  en: {
    title: 'Restored Mirage (Faridun)',
    sub: 'Full Mirage map encounter loop: Varashta & Wishes, recreated map copy (CopyOf), Astral Chains, reward caches, The Black Barya (Saresh boss key), and 5 CurrencyWish* coins. Commands: /saresh (/barya) for Saresh portals, /bs_mirage.',
    refresh: 'Refresh',
    reset: 'Reset',
    save: 'Save',
    on: 'Enabled',
    off: 'Disabled',
    onGuaranteed: 'Enabled (100% on maps)',
    saved: 'Restored Mirage settings saved!',
    resetOk: 'Restored Mirage settings reset to neutral defaults.',
    confirmReset: 'Reset all Restored Mirage (Faridun) settings to defaults and disable the module?',
    spawnCardTitle: 'Map Spawn & Mirage Entry',
    enabled: 'Restore Mirage encounter in Atlas maps',
    enabledHint: 'Neutral default: when disabled, hooks exit immediately in O(1) with zero map impact. Recursive spawn inside an already-recreated Mirage is always blocked.',
    baseChancePct: 'Atlas map spawn chance, %',
    minAreaLevel: 'Min map area level (1-100)',
    guaranteeOnMaps: '100% guarantee on regular Atlas maps (fast testing / farming)',
    wishChoicesCount: 'Wish pool roll count (native UI always shows 3 cards)',
    astralChainCount: 'Astral Chains inside Mirage (1-3)',
    zarokhAnomaliesCount: 'Zarokh Anomalies in Mirage (0-30)',
    zarokhCacheChancePct: 'Zarokh Anomaly Djinn Cache chance, %',
    enableFaridunDaemon: 'Empower Mirage map boss with Astral Daemon (MapEnableFaridunDaemon)',
    applyFaridunLeagueVariants: 'Apply PR #2440 Faridun league variants inside recreated Mirage',
    rewardsCardTitle: 'Rewards, The Black Barya (Saresh) & Wish Coins',
    rewardsCardHint: 'Drop tuning inside Mirage (chains, caches, bosses, 10 Afarud/Maraketh uniques) and CurrencyUse handler for the 5 CurrencyWish* coins.',
    blackBaryaChance: 'The Black Barya (Saresh key) drop chance, %',
    rewardMultiplier: 'Mirage caches & reward multiplier (x)',
    wishCoinsMult: '5 CurrencyWish* coins drop multiplier (x)',
    djinnVaalMult: 'Djinn-Touched Vaal Orb drop multiplier (x)',
    harvestSeedMult: 'Crystallised Rancour drop multiplier (x)',
    astrolabeMult: 'Astrolabes drop multiplier (11 types, x)',
    afarudUniqueMult: '10 Afarud / Maraketh uniques drop multiplier (x)',
    enableWishCoins: 'Enable 5 CurrencyWish* coin handler (right-click -> left-click)',
    minGemLevelForWishCoin: 'Min active Skill Gem level for Support Wish Coins (1-20)',
    kpiWishes: 'Curated Wishes',
    kpiPairs: 'Afarud <-> Maraketh Pairs',
    kpiAstrolabes: 'Astrolabes',
    kpiBarya: 'Saresh Key',
    availYes: 'Ready',
    availNo: 'Missing',
    infoTitle: 'How the restored encounter works (honest notes)',
    infoLine1: 'Release & Wishes: slay the Rotheld Wardens around Free the Djinn to automatically free the Djinn (safe click fallback included), summoning Varashta with native animations/voice and the 3-card FaridunChoicesWindow (0x02c9 + OpenUi 102). Co-op party members synchronize into the same recreated Mirage instance.',
    infoLine2: 'Inside Mirage: native FaridunLeagueMirage environment (1382), entrance shockwave, Astral Chains with 3 anchors, 3 ServerBeamEffect beams, physical PullChain shift, and MIRAGE COMPLETE (op 2); Zarokh anomalies wake automatically by proximity (~25 cells), spawning FaridunWishZarokhMonsters* packs and rolling validated MinorCache* chests.',
    infoLine3: 'Return & Exit: Mirage grants the native Return to Mirage Portal skill (MiragePortalReturn, 36692) with a 0.5s cast back to the MultiplexPortal exit (0x008f, variation 256, expired-map fallback, town portals blocked). Open Saresh (The Black Barya) via /saresh (/barya) at the Map Device; /bs_mirage remains quietly available for debug/emergency exit.',
    infoLine4: 'Closed Loot Loop: Mirage reveals the minimap, disables Abyss Depths, enables Essence of Desolation procs (MapEssencePctChanceToHaveAdditionalFaridunEssence), and drops all 5 Afarud & 5 Restored Maraketh uniques from Afarud packs, Astral Wardens, Ridan, and final caches (convertible with Coin of Restoration / Desecration).',
    wishesTitle: 'Curated Varashta Wish Pool (Real Core Stats & Caches)',
    thWishName: 'Wish',
    thWishFamily: 'Family',
    thWishEffect: 'Actual Mirage Effect',
    pairsTitle: 'Coin of Restoration / Coin of Desecration Unique Pairs',
    thAfarud: 'Afarud Unique (Coin of Restoration ->)',
    thMaraketh: 'Maraketh Unique (Coin of Desecration ->)',
    thBaseType: 'Base Type',
    openLeaguesHub: 'Open card in Leagues Hub ↗',
  },
};
window.MIRAGE_I18N = MIRAGE_I18N;

const MIRAGE_DEFAULTS = {
  enabled: false,
  baseChancePct: 12,
  minAreaLevel: 68,
  guaranteeOnMaps: false,
  wishChoicesCount: 3,
  enableFaridunDaemon: true,
  astralChainCount: 2,
  rewardMultiplier: 1,
  applyFaridunLeagueVariants: true,
  blackBaryaDropChancePct: 15,
  wishCoinsDropMultiplier: 1,
  djinnVaalOrbDropMultiplier: 1,
  harvestSeedDropMultiplier: 1,
  astrolabeDropMultiplier: 1,
  enableWishCoins: true,
  minGemLevelForWishCoin: 1,
  zarokhAnomaliesCount: 8,
  zarokhCacheChancePct: 50,
  afarudUniqueDropMultiplier: 1,
};

let mirageData = null;
let mirageLoaded = false;
let mirageSaved = null;
let mirageDraft = null;
let mirageBusy = false;
let mirageWired = false;

function mrT() {
  return MIRAGE_I18N[lang] || MIRAGE_I18N.ru;
}

function mrClamp(raw, fallback, min, max) {
  const n = Number(raw);
  return Number.isFinite(n) ? Math.max(min, Math.min(max, n)) : fallback;
}

function normalizeMirageConfig(raw) {
  const src = raw || {};
  return {
    enabled: !!src.enabled,
    baseChancePct: mrClamp(src.baseChancePct, MIRAGE_DEFAULTS.baseChancePct, 0, 100),
    minAreaLevel: Math.round(mrClamp(src.minAreaLevel, MIRAGE_DEFAULTS.minAreaLevel, 1, 100)),
    guaranteeOnMaps: !!src.guaranteeOnMaps,
    wishChoicesCount: Math.round(mrClamp(src.wishChoicesCount, MIRAGE_DEFAULTS.wishChoicesCount, 1, 5)),
    enableFaridunDaemon: src.enableFaridunDaemon !== undefined ? !!src.enableFaridunDaemon : MIRAGE_DEFAULTS.enableFaridunDaemon,
    astralChainCount: Math.round(mrClamp(src.astralChainCount, MIRAGE_DEFAULTS.astralChainCount, 1, 3)),
    rewardMultiplier: mrClamp(src.rewardMultiplier, MIRAGE_DEFAULTS.rewardMultiplier, 0.1, 10),
    applyFaridunLeagueVariants: src.applyFaridunLeagueVariants !== undefined ? !!src.applyFaridunLeagueVariants : MIRAGE_DEFAULTS.applyFaridunLeagueVariants,
    blackBaryaDropChancePct: mrClamp(src.blackBaryaDropChancePct, MIRAGE_DEFAULTS.blackBaryaDropChancePct, 0, 100),
    wishCoinsDropMultiplier: mrClamp(src.wishCoinsDropMultiplier, MIRAGE_DEFAULTS.wishCoinsDropMultiplier, 0, 10),
    djinnVaalOrbDropMultiplier: mrClamp(src.djinnVaalOrbDropMultiplier, MIRAGE_DEFAULTS.djinnVaalOrbDropMultiplier, 0, 10),
    harvestSeedDropMultiplier: mrClamp(src.harvestSeedDropMultiplier, MIRAGE_DEFAULTS.harvestSeedDropMultiplier, 0, 10),
    astrolabeDropMultiplier: mrClamp(src.astrolabeDropMultiplier, MIRAGE_DEFAULTS.astrolabeDropMultiplier, 0, 10),
    enableWishCoins: src.enableWishCoins !== undefined ? !!src.enableWishCoins : MIRAGE_DEFAULTS.enableWishCoins,
    minGemLevelForWishCoin: Math.round(mrClamp(src.minGemLevelForWishCoin, MIRAGE_DEFAULTS.minGemLevelForWishCoin, 1, 20)),
    zarokhAnomaliesCount: Math.round(mrClamp(src.zarokhAnomaliesCount, MIRAGE_DEFAULTS.zarokhAnomaliesCount, 0, 30)),
    zarokhCacheChancePct: mrClamp(src.zarokhCacheChancePct, MIRAGE_DEFAULTS.zarokhCacheChancePct, 0, 100),
    afarudUniqueDropMultiplier: mrClamp(src.afarudUniqueDropMultiplier, MIRAGE_DEFAULTS.afarudUniqueDropMultiplier, 0, 10),
  };
}

function readMirageConfig() {
  const root = $('panelMirage');
  if (!root) return structuredClone(mirageDraft || MIRAGE_DEFAULTS);
  return normalizeMirageConfig({
    enabled: !!$('mirageEnabled')?.checked,
    baseChancePct: $('mirageBaseChancePct')?.value,
    minAreaLevel: $('mirageMinAreaLevel')?.value,
    guaranteeOnMaps: !!$('mirageGuaranteeOnMaps')?.checked,
    wishChoicesCount: $('mirageWishChoicesCount')?.value,
    enableFaridunDaemon: !!$('mirageEnableFaridunDaemon')?.checked,
    astralChainCount: $('mirageAstralChainCount')?.value,
    rewardMultiplier: $('mirageRewardMultiplier')?.value,
    applyFaridunLeagueVariants: !!$('mirageApplyLeagueVariants')?.checked,
    blackBaryaDropChancePct: $('mirageBlackBaryaChance')?.value,
    wishCoinsDropMultiplier: $('mirageWishCoinsMult')?.value,
    djinnVaalOrbDropMultiplier: $('mirageDjinnVaalMult')?.value,
    harvestSeedDropMultiplier: $('mirageHarvestSeedMult')?.value,
    astrolabeDropMultiplier: $('mirageAstrolabeMult')?.value,
    enableWishCoins: !!$('mirageEnableWishCoins')?.checked,
    minGemLevelForWishCoin: $('mirageMinGemLevel')?.value,
    zarokhAnomaliesCount: $('mirageZarokhAnomaliesCount')?.value,
    zarokhCacheChancePct: $('mirageZarokhCacheChancePct')?.value,
    afarudUniqueDropMultiplier: $('mirageAfarudUniqueMult')?.value,
  });
}

function syncMirageDraftFromDom() {
  mirageDraft = readMirageConfig();
  updateMirageStatusBadge();
  return mirageDraft;
}

function mirageDirtyCount() {
  if (!mirageLoaded || !mirageSaved || !mirageDraft) return 0;
  return typeof bsSync !== 'undefined'
    ? bsSync.countDiffs(mirageSaved, mirageDraft)
    : (JSON.stringify(mirageSaved) === JSON.stringify(mirageDraft) ? 0 : 1);
}

function countMirageActive() {
  const d = mirageDraft || mirageSaved;
  if (!d || !d.enabled) return 0;
  let n = 1;
  if (d.guaranteeOnMaps) n++;
  if (d.enableWishCoins) n++;
  if (Number(d.zarokhAnomaliesCount) !== MIRAGE_DEFAULTS.zarokhAnomaliesCount) n++;
  if (Math.abs(Number(d.zarokhCacheChancePct) - MIRAGE_DEFAULTS.zarokhCacheChancePct) > 1e-6) n++;
  if (Math.abs(Number(d.afarudUniqueDropMultiplier) - MIRAGE_DEFAULTS.afarudUniqueDropMultiplier) > 1e-6) n++;
  return n;
}

function updateMirageStatusBadge() {
  const st = $('mirageStatus');
  const d = mirageDraft || MIRAGE_DEFAULTS;
  const t = mrT();
  if (st) {
    st.textContent = d.enabled ? (d.guaranteeOnMaps ? t.onGuaranteed : t.on) : t.off;
    st.className = 'mr-status' + (d.enabled ? ' is-on' : ' is-off');
  }
  const dirty = mirageDirtyCount() > 0;
  const nonDefault = JSON.stringify(d) !== JSON.stringify(MIRAGE_DEFAULTS);
  if ($('mirageSave')) $('mirageSave').disabled = !mirageLoaded || (!dirty && !mirageBusy);
  if ($('mirageReset')) $('mirageReset').disabled = !mirageLoaded || !nonDefault;

  const chanceInput = $('mirageBaseChancePct');
  if (chanceInput) chanceInput.disabled = !!d.guaranteeOnMaps;
  const minGemInput = $('mirageMinGemLevel');
  if (minGemInput) minGemInput.disabled = !d.enableWishCoins;
}

function fillMirageForm(payload) {
  const cfg = normalizeMirageConfig(payload?.config || mirageDraft || MIRAGE_DEFAULTS);
  if ($('mirageEnabled')) $('mirageEnabled').checked = cfg.enabled;
  if ($('mirageBaseChancePct')) $('mirageBaseChancePct').value = String(cfg.baseChancePct);
  if ($('mirageMinAreaLevel')) $('mirageMinAreaLevel').value = String(cfg.minAreaLevel);
  if ($('mirageGuaranteeOnMaps')) $('mirageGuaranteeOnMaps').checked = cfg.guaranteeOnMaps;
  if ($('mirageWishChoicesCount')) $('mirageWishChoicesCount').value = String(cfg.wishChoicesCount);
  if ($('mirageEnableFaridunDaemon')) $('mirageEnableFaridunDaemon').checked = cfg.enableFaridunDaemon;
  if ($('mirageAstralChainCount')) $('mirageAstralChainCount').value = String(cfg.astralChainCount);
  if ($('mirageRewardMultiplier')) $('mirageRewardMultiplier').value = String(cfg.rewardMultiplier);
  if ($('mirageApplyLeagueVariants')) $('mirageApplyLeagueVariants').checked = cfg.applyFaridunLeagueVariants;
  if ($('mirageBlackBaryaChance')) $('mirageBlackBaryaChance').value = String(cfg.blackBaryaDropChancePct);
  if ($('mirageWishCoinsMult')) $('mirageWishCoinsMult').value = String(cfg.wishCoinsDropMultiplier);
  if ($('mirageDjinnVaalMult')) $('mirageDjinnVaalMult').value = String(cfg.djinnVaalOrbDropMultiplier);
  if ($('mirageHarvestSeedMult')) $('mirageHarvestSeedMult').value = String(cfg.harvestSeedDropMultiplier);
  if ($('mirageAstrolabeMult')) $('mirageAstrolabeMult').value = String(cfg.astrolabeDropMultiplier);
  if ($('mirageEnableWishCoins')) $('mirageEnableWishCoins').checked = cfg.enableWishCoins;
  if ($('mirageMinGemLevel')) $('mirageMinGemLevel').value = String(cfg.minGemLevelForWishCoin);
  if ($('mirageZarokhAnomaliesCount')) $('mirageZarokhAnomaliesCount').value = String(cfg.zarokhAnomaliesCount);
  if ($('mirageZarokhCacheChancePct')) $('mirageZarokhCacheChancePct').value = String(cfg.zarokhCacheChancePct);
  if ($('mirageAfarudUniqueMult')) $('mirageAfarudUniqueMult').value = String(cfg.afarudUniqueDropMultiplier);

  renderMirageCatalogTables(payload || mirageData);
  updateMirageStatusBadge();
}

function renderMirageCatalogTables(payload) {
  const t = mrT();
  const cat = payload?.catalog || {};
  if ($('mrKpiWishes')) $('mrKpiWishes').textContent = String(cat.wishPoolCount ?? payload?.wishes?.length ?? 0);
  if ($('mrKpiPairs')) $('mrKpiPairs').textContent = String(cat.conversionPairCount ?? payload?.conversionPairs?.length ?? 0);
  if ($('mrKpiAstrolabes')) $('mrKpiAstrolabes').textContent = String(cat.astrolabeCount ?? 11);
  if ($('mrKpiBarya')) $('mrKpiBarya').textContent = cat.blackBaryaAvailable ? t.availYes : t.availNo;

  const wishBody = $('mrWishesBody');
  if (wishBody && Array.isArray(payload?.wishes)) {
    wishBody.replaceChildren();
    for (const w of payload.wishes) {
      const tr = document.createElement('tr');
      const tdName = document.createElement('td');
      tdName.textContent = lang === 'ru' ? (w.nameRu || w.nameEn) : (w.nameEn || w.nameRu);
      const tdFam = document.createElement('td');
      tdFam.textContent = w.family || '';
      const tdEff = document.createElement('td');
      tdEff.textContent = lang === 'ru' ? (w.effectRu || w.effectEn) : (w.effectEn || w.effectRu);
      tr.append(tdName, tdFam, tdEff);
      wishBody.appendChild(tr);
    }
  }

  const pairsBody = $('mrPairsBody');
  if (pairsBody && Array.isArray(payload?.conversionPairs)) {
    pairsBody.replaceChildren();
    for (const p of payload.conversionPairs) {
      const tr = document.createElement('tr');
      const tdA = document.createElement('td');
      tdA.textContent = p.afarudName || '';
      const tdM = document.createElement('td');
      tdM.textContent = p.marakethName || '';
      const tdB = document.createElement('td');
      tdB.textContent = String(p.baseTypeId || '').split('/').pop() || '';
      tr.append(tdA, tdM, tdB);
      pairsBody.appendChild(tr);
    }
  }
}

function applyLangMirage() {
  const root = $('panelMirage');
  if (!root) return;
  const t = mrT();
  root.querySelectorAll('[data-mr-i18n]').forEach(el => {
    const key = el.dataset.mrI18n;
    if (key && typeof t[key] === 'string') el.textContent = t[key];
  });
  if (mirageData) renderMirageCatalogTables(mirageData);
  updateMirageStatusBadge();
}

async function loadMirageRestored(force = false) {
  if (mirageBusy && !force) return false;
  const signal = typeof bsView === 'function' ? bsView('mirage') : null;
  const res = await apiRequest('/api/restored/mirage/config', { signal });
  if (!res.ok || !res.data?.ok) return false;
  mirageData = res.data;
  mirageLoaded = true;
  const norm = normalizeMirageConfig(mirageData.config);
  mirageSaved = structuredClone(norm);
  mirageDraft = structuredClone(norm);
  fillMirageForm(mirageData);
  applyLangMirage();
  if (typeof studioNav !== 'undefined') studioNav.baseline('mirage', readMirageConfig);
  if (typeof loadPresetsForScope === 'function') loadPresetsForScope('mirage');
  if (typeof bsSync !== 'undefined') bsSync.notify('mirage', 'loaded', 'mirage');
  return true;
}

async function saveMirageRestored(opts = {}) {
  if (mirageBusy) return { ok: false, error: 'busy' };
  const root = $('panelMirage');
  mirageBusy = true;
  if (root) root.inert = true;
  try {
    const payload = normalizeMirageConfig(opts.fromBatch && mirageDraft ? mirageDraft : readMirageConfig());
    const headers = { 'Content-Type': 'application/json' };
    if (opts.skipRevision) headers['X-BS-Skip-Revision'] = '1';
    const res = await apiRequest('/api/restored/mirage/config', {
      method: 'POST',
      headers,
      body: JSON.stringify(payload),
    });
    if (!res.ok || !res.data?.ok) {
      if (!opts.silentToast) toast(res.data?.error || 'Save failed', 'err');
      return { ok: false, error: res.data?.error || 'save_failed' };
    }
    mirageData = res.data;
    mirageLoaded = true;
    const norm = normalizeMirageConfig(mirageData.config);
    mirageSaved = structuredClone(norm);
    mirageDraft = structuredClone(norm);
    fillMirageForm(mirageData);
    if (typeof studioNav !== 'undefined') studioNav.baseline('mirage', readMirageConfig);
    if (!opts.skipBadgeRefresh && typeof refreshStudioChanges === 'function') refreshStudioChanges();
    if (typeof bsSync !== 'undefined') bsSync.notify('mirage', 'saved', 'mirage');
    if (!opts.silentToast) toast(mrT().saved, 'ok');
    return { ok: true };
  } finally {
    mirageBusy = false;
    if (root) root.inert = false;
    updateMirageStatusBadge();
  }
}

async function discardMirageRestored() {
  if (!mirageSaved) return;
  mirageDraft = structuredClone(mirageSaved);
  fillMirageForm({ ...(mirageData || {}), config: mirageDraft });
  if (typeof studioNav !== 'undefined') studioNav.baseline('mirage', readMirageConfig);
  if (typeof bsSync !== 'undefined') bsSync.notify('mirage', 'discarded', 'mirage');
}

async function resetMirageRestored() {
  if (mirageBusy) return;
  if (!(await bsConfirm(mrT().confirmReset))) return;
  const root = $('panelMirage');
  mirageBusy = true;
  if (root) root.inert = true;
  try {
    const res = await apiRequest('/api/restored/mirage/reset', { method: 'POST' });
    if (!res.ok || !res.data?.ok) {
      toast(res.data?.error || 'Reset failed', 'err');
      return;
    }
    mirageData = res.data;
    mirageLoaded = true;
    const norm = normalizeMirageConfig(mirageData.config);
    mirageSaved = structuredClone(norm);
    mirageDraft = structuredClone(norm);
    fillMirageForm(mirageData);
    if (typeof studioNav !== 'undefined') studioNav.baseline('mirage', readMirageConfig);
    if (typeof refreshStudioChanges === 'function') refreshStudioChanges();
    if (typeof bsSync !== 'undefined') bsSync.notify('mirage', 'saved', 'mirage');
    toast(mrT().resetOk, 'ok');
  } finally {
    mirageBusy = false;
    if (root) root.inert = false;
    updateMirageStatusBadge();
  }
}

function wireMirageEvents() {
  if (mirageWired) return;
  const root = $('panelMirage');
  if (!root) return;
  mirageWired = true;

  if (typeof studioNav !== 'undefined') {
    studioNav.register('mirage', {
      save: () => saveMirageRestored(),
      discard: discardMirageRestored,
    });
  }

  $('mirageSave')?.addEventListener('click', () => saveMirageRestored());
  $('mirageReset')?.addEventListener('click', () => resetMirageRestored());
  $('mirageRefresh')?.addEventListener('click', () => loadMirageRestored(true));
  $('mirageOpenLeaguesHub')?.addEventListener('click', () => {
    if (typeof switchTab === 'function') switchTab('leagues');
    if (typeof openLeagueCard === 'function') openLeagueCard('faridun');
  });

  const onFieldMutated = () => {
    syncMirageDraftFromDom();
    if (typeof studioNav !== 'undefined') studioNav.refresh('mirage');
    if (typeof bsSync !== 'undefined') bsSync.notify('mirage', 'draft', 'mirage');
  };
  root.addEventListener('input', onFieldMutated);
  root.addEventListener('change', onFieldMutated);
}

if (typeof bsSync !== 'undefined') {
  bsSync.register('mirage', {
    view: 'mirage',
    ensureLoaded: () => (mirageLoaded && mirageDraft) ? Promise.resolve(true) : loadMirageRestored(false),
    isLoaded: () => !!mirageLoaded && !!mirageDraft,
    getDraft: () => mirageDraft,
    getSaved: () => mirageSaved,
    applyExternal: () => {
      if ($('panelMirage') && mirageDraft) fillMirageForm({ ...(mirageData || {}), config: mirageDraft });
    },
    save: opts => saveMirageRestored(opts),
    discard: () => discardMirageRestored(),
    dirtyCount: () => mirageDirtyCount(),
    isDirty: () => mirageDirtyCount() > 0,
    countActive: () => countMirageActive(),
  });
}
