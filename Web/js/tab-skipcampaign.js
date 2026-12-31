// ===== SKIP CAMPAIGN TAB =====
let skipCampaignLoaded = false;
let skipCampaignCfg = null;
let skipCampaignSaved = null;
let skipCampaignMeta = null;
let skipCampaignSearchTimer = null;

const SKIP_CAMPAIGN_I18N = {
  ru: {
    pageTitle: 'Пропуск кампании (/skipcampaign)',
    pageSub: 'Настройка команды /skipcampaign на лету без перезапуска сервера: уровень, золото, очки сброса, Восхождение, бандиты и конструктор дополнительных наград.',
    btnSave: 'Сохранить настройки',
    btnReset: 'Сбросить по умолчанию',
    secGeneral: 'Основные параметры',
    lblEnabled: 'Включить команду /skipcampaign',
    hlpEnabled: 'При выключении игроки получат сообщение, что пропуск кампании отключён.',
    requireLeague: 'Требовать прохождение в этой лиге',
    requireHelp: 'На аккаунте нужен живой герой этой лиги, достигший указанного уровня, Karui Shores или карт.',
    completionMin: 'Минимальный уровень героя в лиге',
    lblLevel: 'Целевой уровень',
    hlpLevel: 'По умолчанию 68. Если персонаж уже выше (например, импорт с poe.ninja), уровень не понижается.',
    lblGold: 'Стартовое золото',
    hlpGold: 'По умолчанию 1 000 000. Можно указать 0, чтобы не начислять золото.',
    lblRefund: 'Очки сброса пассивок',
    hlpRefund: 'По умолчанию 20. Если у персонажа уже больше очков сброса — они сохраняются.',
    lblAscPts: 'Очки Восхождения (Лабиринт)',
    hlpAscPts: 'Выдаются тиры Лабиринта (2 / 4 / 6 / 8 очков). По умолчанию 6 (обычный, жестокий и безжалостный).',
    lblBandit: 'Выбор бандитов по умолчанию (2 акт)',
    hlpBandit: 'Применяется, если квест «Разбойничьи дрязги» ещё не закрыт. Для персонажей с poe.ninja лишние очки пассивок автоматически обрезаются до законного максимума.',
    banditEramir: 'Убить всех — Эрамир (+1 очко пассивок)',
    banditAlira: 'Помочь Алире (+15% ко всем стихийным резистам)',
    banditKraityn: 'Помочь Крайтину (+8% скорости передвижения)',
    banditOak: 'Помочь Дубу (+40 к максимуму здоровья)',
    banditNone: 'Оставить квест открытым',
    asc0: '0 очков (без Лабиринта)',
    asc2: '2 очка (обычный)',
    asc4: '4 очка (обычный и жестокий)',
    asc6: '6 очков (обычный, жестокий и безжалостный)',
    asc8: '8 очков (все четыре лабиринта)',
    secRewards: 'Конструктор дополнительных наград (валюта и уники)',
    rewardsHlp: 'Выдаются один раз при /skipcampaign: сначала в инвентарь, при нехватке места — автоматически в свободные вкладки стеша. Поддерживаются названия и Metadata ID.',
    quickAddLbl: 'Быстро добавить:',
    phTarget: 'Название или ID предмета / валюты / уника (например: Chaos Orb, Divine Orb, Tabula Rasa)...',
    kindAuto: 'Авто',
    kindCurrency: 'Валюта',
    kindUnique: 'Уник',
    kindItem: 'Предмет',
    btnAddReward: '+ Добавить',
    thIdx: '#',
    thTarget: 'Предмет / Валюта / Уник',
    thKind: 'Тип',
    thAmount: 'Кол-во',
    thAction: '',
    emptyRewards: 'Список дополнительных наград пуст. Добавьте валюту или уники выше — они будут выданы игроку при /skipcampaign.',
    btnRemove: 'Удалить',
    metaFlags: (b, ba) => `Квестовые флаги: ${b} + ${ba} (бандиты)`,
    metaWps: (w, p) => `Путевые точки · ${w} (отметок на карте · ${p})`,
    metaVendors: 'Торговцы камнями · Несса, Йена, Кларисса, Сиоса, Петарус и Ваня, Лилли Рот',
    toastSaved: 'Настройки пропуска кампании сохранены и применены на лету!',
    toastReset: 'Настройки пропуска кампании сброшены по умолчанию.',
    toastNeedTarget: 'Укажите название или ID предмета / валюты / уника.',
    toastErr: 'Ошибка сохранения настроек пропуска кампании.',
  },
  en: {
    pageTitle: 'Skip Campaign (/skipcampaign)',
    pageSub: 'Live configuration for /skipcampaign without server restart: target level, gold, refund points, Ascendancy points, Bandits, and extra item/currency rewards.',
    btnSave: 'Save Settings',
    btnReset: 'Reset to Defaults',
    secGeneral: 'General Settings',
    lblEnabled: 'Enable /skipcampaign command',
    hlpEnabled: 'When disabled, players receive a notice that campaign skipping is turned off.',
    requireLeague: 'Require completion in this league',
    requireHelp: 'The account needs a living hero in this league who has reached the specified level, Karui Shores or maps.',
    completionMin: 'Minimum hero level in this league',
    lblLevel: 'Target Level',
    hlpLevel: 'Default 68. Higher-level characters (e.g. poe.ninja imports) keep their current level.',
    lblGold: 'Starting Gold',
    hlpGold: 'Default 1,000,000. Set to 0 to disable gold grant.',
    lblRefund: 'Passive Refund Points',
    hlpRefund: 'Default 20. Existing higher refund points on a character are preserved.',
    lblAscPts: 'Ascendancy Points (Labyrinth)',
    hlpAscPts: 'Grants Labyrinth tiers (2 / 4 / 6 / 8 points). Default 6 (Normal + Cruel + Merciless).',
    lblBandit: 'Default Bandit Choice (Act 2)',
    hlpBandit: 'Applied if Deal with the Bandits is not yet completed. For poe.ninja imports, excess passive points are automatically trimmed to the legal cap.',
    banditEramir: 'Kill All — Eramir (+1 Passive Skill Point)',
    banditAlira: 'Help Alira (+15% to all Elemental Resistances)',
    banditKraityn: 'Help Kraityn (+8% Movement Speed)',
    banditOak: 'Help Oak (+40 to Maximum Life)',
    banditNone: 'Leave Open',
    asc0: '0 points (None)',
    asc2: '2 points (Normal)',
    asc4: '4 points (Normal + Cruel)',
    asc6: '6 points (Normal + Cruel + Merciless)',
    asc8: '8 points (All 4 Labyrinths incl. Uber)',
    secRewards: 'Extra Rewards Builder (Currency & Uniques)',
    rewardsHlp: 'Granted once on /skipcampaign: placed in Main Inventory first, overflowing into Personal Stash tabs if full. Supports display names and Metadata IDs.',
    quickAddLbl: 'Quick add:',
    phTarget: 'Item / Currency / Unique name or ID (e.g. Chaos Orb, Divine Orb, Tabula Rasa)...',
    kindAuto: 'Auto',
    kindCurrency: 'Currency',
    kindUnique: 'Unique',
    kindItem: 'Item',
    btnAddReward: '+ Add',
    thIdx: '#',
    thTarget: 'Item / Currency / Unique',
    thKind: 'Kind',
    thAmount: 'Amount',
    thAction: '',
    emptyRewards: 'No extra rewards configured. Add currency or uniques above to grant them on /skipcampaign.',
    btnRemove: 'Remove',
    metaFlags: (b, ba) => `Quest flags: ${b} + ${ba} (bandits)`,
    metaWps: (w, p) => `Waypoints: ${w} (map pins: ${p})`,
    metaVendors: 'Gem vendors: Nessa, Yeena, Clarissa, Siosa, Petarus & Vanja, Lilly Roth',
    toastSaved: 'Skip Campaign settings saved and applied live!',
    toastReset: 'Skip Campaign settings reset to defaults.',
    toastNeedTarget: 'Enter an item, currency, or unique name / ID.',
    toastErr: 'Failed to save Skip Campaign settings.',
  }
};

const SKIP_CAMPAIGN_QUICK_PRESETS = [
  { target: 'Chaos Orb', ru: 'Сфера хаоса', amount: 20, kind: 'currency' },
  { target: 'Divine Orb', ru: 'Божественная сфера', amount: 1, kind: 'currency' },
  { target: 'Orb of Alchemy', ru: 'Сфера алхимии', amount: 20, kind: 'currency' },
  { target: 'Orb of Scouring', ru: 'Сфера очищения', amount: 20, kind: 'currency' },
  { target: 'Portal Scroll', ru: 'Свиток портала', amount: 40, kind: 'currency' },
  { target: 'Scroll of Wisdom', ru: 'Свиток мудрости', amount: 40, kind: 'currency' },
  { target: 'Tabula Rasa', ru: 'Табула раса', amount: 1, kind: 'unique' },
  { target: 'Goldrim', ru: 'Золотой колпак', amount: 1, kind: 'unique' },
  { target: 'Wanderlust', ru: 'Странники', amount: 1, kind: 'unique' },
];

function scT() {
  return SKIP_CAMPAIGN_I18N[lang] || SKIP_CAMPAIGN_I18N.ru;
}

function applyLangSkipCampaign() {
  const t = scT();
  const set = (id, txt) => { const el = $(id); if (el) el.textContent = txt; };
  set('lblScPageTitle', t.pageTitle);
  set('lblScPageSub', t.pageSub);
  set('btnScSave', t.btnSave);
  set('btnScReset', t.btnReset);
  set('lblScSecGeneral', t.secGeneral);
  set('lblScEnabled', t.lblEnabled);
  set('hlpScEnabled', t.hlpEnabled);
  set('lblScRequireLeagueCompletion', t.requireLeague);
  set('hlpScRequireLeagueCompletion', t.requireHelp);
  set('lblScCompletionMinLevel', t.completionMin);
  set('lblScLevel', t.lblLevel);
  set('hlpScLevel', t.hlpLevel);
  set('lblScGold', t.lblGold);
  set('hlpScGold', t.hlpGold);
  set('lblScRefund', t.lblRefund);
  set('hlpScRefund', t.hlpRefund);
  set('lblScAscPts', t.lblAscPts);
  set('hlpScAscPts', t.hlpAscPts);
  set('lblScBandit', t.lblBandit);
  set('hlpScBandit', t.hlpBandit);
  set('lblScSecRewards', t.secRewards);
  set('hlpScRewards', t.rewardsHlp);
  set('lblScQuickAdd', t.quickAddLbl);
  renderSkipCampaignQuickButtons();
  set('btnScAddReward', t.btnAddReward);
  set('thScIdx', t.thIdx);
  set('thScTarget', t.thTarget);
  set('thScKind', t.thKind);
  set('thScAmount', t.thAmount);

  const inp = $('scRewardTarget');
  if (inp) inp.placeholder = t.phTarget;

  const ascSel = $('scAscendancyPoints');
  if (ascSel && ascSel.options.length >= 5) {
    ascSel.options[0].textContent = t.asc0;
    ascSel.options[1].textContent = t.asc2;
    ascSel.options[2].textContent = t.asc4;
    ascSel.options[3].textContent = t.asc6;
    ascSel.options[4].textContent = t.asc8;
  }

  const banditSel = $('scDefaultBandit');
  if (banditSel && banditSel.options.length >= 5) {
    banditSel.options[0].textContent = t.banditEramir;
    banditSel.options[1].textContent = t.banditAlira;
    banditSel.options[2].textContent = t.banditKraityn;
    banditSel.options[3].textContent = t.banditOak;
    banditSel.options[4].textContent = t.banditNone;
  }

  const kindSel = $('scRewardKind');
  if (kindSel && kindSel.options.length >= 4) {
    kindSel.options[0].textContent = t.kindAuto;
    kindSel.options[1].textContent = t.kindCurrency;
    kindSel.options[2].textContent = t.kindUnique;
    kindSel.options[3].textContent = t.kindItem;
  }

  renderSkipCampaignMeta();
  renderSkipCampaignRewards();
}

async function loadSkipCampaign() {
  try {
    const res = await apiRequest('/api/skipcampaign/config');
    if (!res.ok) return;
    const data = res.data;
    skipCampaignCfg = data.config || {
      enabled: false,
      requireLeagueCompletion: false,
      completionMinLevel: 65,
      targetLevel: 68,
      startingGold: 1000000,
      refundPoints: 20,
      ascendancyPoints: 6,
      defaultBandit: 'eramir',
      extraRewards: []
    };
    if (!Array.isArray(skipCampaignCfg.extraRewards)) skipCampaignCfg.extraRewards = [];
    skipCampaignMeta = data.meta || null;
    skipCampaignLoaded = true;
    renderSkipCampaignForm();
    renderSkipCampaignMeta();
    renderSkipCampaignRewards();
    skipCampaignSaved = structuredClone(readSkipCampaignPayload());
    if (typeof studioNav?.patchBaseline === 'function') {
      studioNav.patchBaseline('campaign', { skipCampaign: skipCampaignSaved });
    }
  } catch (e) {
    console.error('loadSkipCampaign failed:', e);
  }
}

function renderSkipCampaignForm() {
  if (!skipCampaignCfg) return;
  $('scEnabled').checked = !!skipCampaignCfg.enabled;
  $('scRequireLeagueCompletion').checked = !!skipCampaignCfg.requireLeagueCompletion;
  $('scCompletionMinLevel').value = skipCampaignCfg.completionMinLevel ?? 65;
  $('scTargetLevel').value = skipCampaignCfg.targetLevel ?? 68;
  $('scStartingGold').value = skipCampaignCfg.startingGold ?? 1000000;
  $('scRefundPoints').value = skipCampaignCfg.refundPoints ?? 20;
  $('scAscendancyPoints').value = String(skipCampaignCfg.ascendancyPoints ?? 6);
  $('scDefaultBandit').value = skipCampaignCfg.defaultBandit || 'eramir';
}

function renderSkipCampaignMeta() {
  const box = $('scMetaBadges');
  if (!box) return;
  const t = scT();
  if (!skipCampaignMeta) {
    box.innerHTML = '';
    return;
  }
  box.innerHTML = `
    <span class="badge ok">${esc(t.metaFlags(skipCampaignMeta.baseQuestFlagsCount ?? 0, skipCampaignMeta.banditQuestFlagsCount ?? 0))}</span>
    <span class="badge ok">${esc(t.metaWps(skipCampaignMeta.waypointsCount ?? 0, skipCampaignMeta.pinnedAreasCount ?? 0))}</span>
    <span class="badge">${esc(t.metaVendors)}</span>
  `;
}

function renderSkipCampaignQuickButtons() {
  const bar = $('scQuickAddBar');
  if (!bar) return;
  bar.innerHTML = SKIP_CAMPAIGN_QUICK_PRESETS.map((p, i) =>
    `<button type="button" class="btn-sm" data-sc-quick="${i}" title="${esc(p.target)}">${esc(lang === 'ru' ? p.ru : p.target)} ×${p.amount}</button>`
  ).join('');
  bar.querySelectorAll('[data-sc-quick]').forEach(btn => {
    btn.onclick = () => {
      const preset = SKIP_CAMPAIGN_QUICK_PRESETS[Number(btn.dataset.scQuick)];
      if (!preset) return;
      addSkipCampaignReward(preset.target, preset.amount, preset.kind);
    };
  });
}

function addSkipCampaignReward(target, amount, kind) {
  if (!skipCampaignCfg) return;
  const cleanTarget = (target || '').trim();
  if (!cleanTarget) {
    toast(scT().toastNeedTarget);
    return;
  }
  const cleanAmt = Math.max(1, Math.min(100000, parseInt(amount, 10) || 1));
  const cleanKind = kind || 'auto';
  const existing = skipCampaignCfg.extraRewards.find(
    r => r.target.toLowerCase() === cleanTarget.toLowerCase() && (r.kind || 'auto') === cleanKind
  );
  if (existing) {
    existing.amount = Math.min(100000, (parseInt(existing.amount, 10) || 0) + cleanAmt);
  } else {
    skipCampaignCfg.extraRewards.push({ target: cleanTarget, amount: cleanAmt, kind: cleanKind });
  }
  renderSkipCampaignRewards();
}

function renderSkipCampaignRewards() {
  const tbody = $('scRewardsTbody');
  if (!tbody) return;
  const t = scT();
  const list = (skipCampaignCfg && Array.isArray(skipCampaignCfg.extraRewards)) ? skipCampaignCfg.extraRewards : [];
  if (list.length === 0) {
    tbody.innerHTML = `<tr><td colspan="5" style="color:var(--muted);text-align:center;padding:16px">${esc(t.emptyRewards)}</td></tr>`;
    return;
  }
  const kindLabel = k => {
    if (k === 'currency') return t.kindCurrency;
    if (k === 'unique') return t.kindUnique;
    if (k === 'item') return t.kindItem;
    return t.kindAuto;
  };
  tbody.innerHTML = list.map((r, idx) => `
    <tr>
      <td style="color:var(--muted);width:36px">${idx + 1}</td>
      <td><strong>${esc(r.target)}</strong></td>
      <td style="width:120px">
        <select data-sc-kind="${idx}" style="width:100%">
          <option value="auto" ${(!r.kind || r.kind === 'auto') ? 'selected' : ''}>${esc(t.kindAuto)}</option>
          <option value="currency" ${r.kind === 'currency' ? 'selected' : ''}>${esc(t.kindCurrency)}</option>
          <option value="unique" ${r.kind === 'unique' ? 'selected' : ''}>${esc(t.kindUnique)}</option>
          <option value="item" ${r.kind === 'item' ? 'selected' : ''}>${esc(t.kindItem)}</option>
        </select>
      </td>
      <td style="width:110px">
        <input type="number" min="1" max="100000" step="1" data-sc-amt="${idx}" value="${esc(String(r.amount || 1))}" style="width:100%">
      </td>
      <td style="width:90px;text-align:right">
        <button type="button" class="btn-sm danger" data-sc-del="${idx}">${esc(t.btnRemove)}</button>
      </td>
    </tr>
  `).join('');

  tbody.querySelectorAll('[data-sc-kind]').forEach(sel => {
    sel.onchange = () => {
      const i = Number(sel.dataset.scKind);
      if (skipCampaignCfg.extraRewards[i]) skipCampaignCfg.extraRewards[i].kind = sel.value;
    };
  });
  tbody.querySelectorAll('[data-sc-amt]').forEach(inp => {
    inp.onchange = () => {
      const i = Number(inp.dataset.scAmt);
      if (skipCampaignCfg.extraRewards[i]) {
        if (!validNumbers([inp])) return;
        const v = inp.valueAsNumber;
        skipCampaignCfg.extraRewards[i].amount = v;
        inp.value = String(v);
      }
    };
  });
  tbody.querySelectorAll('[data-sc-del]').forEach(btn => {
    btn.onclick = () => {
      const i = Number(btn.dataset.scDel);
      skipCampaignCfg.extraRewards.splice(i, 1);
      renderSkipCampaignRewards();
    };
  });
}

async function searchSkipCampaignItems(query) {
  const box = $('scRewardSuggest');
  if (!box) return;
  const q = (query || '').trim();
  if (q.length < 2) {
    box.classList.add('hidden');
    box.innerHTML = '';
    return;
  }
  try {
    const res = await apiRequest(`/api/skipcampaign/search-items?q=${encodeURIComponent(q)}`);
    if (!res.ok) return;
    const data = res.data;
    const items = data.items || [];
    if (items.length === 0) {
      box.classList.add('hidden');
      box.innerHTML = '';
      return;
    }
    box.innerHTML = items.map((it, idx) => `
      <div class="sc-suggest-item" data-sc-sug="${idx}" style="padding:6px 10px;cursor:pointer;display:flex;justify-content:space-between;gap:8px;border-bottom:1px solid var(--border)">
        <span><strong>${esc(it.label || it.target)}</strong></span>
        <span style="color:var(--muted);font-size:12px">${esc(it.sub || it.kind)}</span>
      </div>
    `).join('');
    box.classList.remove('hidden');
    box.querySelectorAll('[data-sc-sug]').forEach(row => {
      row.onclick = () => {
        const it = items[Number(row.dataset.scSug)];
        if (!it) return;
        $('scRewardTarget').value = it.target;
        if (it.kind && $('scRewardKind')) $('scRewardKind').value = it.kind;
        box.classList.add('hidden');
      };
    });
  } catch (e) {
    console.error('searchSkipCampaignItems failed:', e);
  }
}

function readSkipCampaignPayload() {
  return {
    enabled: $('scEnabled').checked,
    requireLeagueCompletion: $('scRequireLeagueCompletion').checked,
    completionMinLevel: Math.max(1, Math.min(100, Math.trunc($('scCompletionMinLevel').valueAsNumber || 65))),
    targetLevel: $('scTargetLevel').valueAsNumber,
    startingGold: $('scStartingGold').valueAsNumber,
    refundPoints: $('scRefundPoints').valueAsNumber,
    ascendancyPoints: Number($('scAscendancyPoints').value),
    defaultBandit: $('scDefaultBandit').value || 'eramir',
    extraRewards: (skipCampaignCfg && Array.isArray(skipCampaignCfg.extraRewards))
      ? skipCampaignCfg.extraRewards.map(r => ({
          target: (r.target || '').trim(),
          amount: Math.max(1, Math.min(100000, parseInt(r.amount, 10) || 1)),
          kind: r.kind || 'auto'
        })).filter(r => r.target.length > 0)
      : []
  };
}

function isSkipCampaignDirty() {
  return skipCampaignLoaded && skipCampaignSaved
    && JSON.stringify(readSkipCampaignPayload()) !== JSON.stringify(skipCampaignSaved);
}

function discardSkipCampaign() {
  if (!skipCampaignSaved) return;
  skipCampaignCfg = structuredClone(skipCampaignSaved);
  renderSkipCampaignForm();
  renderSkipCampaignRewards();
  if (typeof studioNav?.patchBaseline === 'function') {
    studioNav.patchBaseline('campaign', { skipCampaign: skipCampaignSaved });
  }
}

async function saveSkipCampaignConfig(opts = null) {
  if (!validNumbers($('panelSkipCampaign').querySelectorAll('input[type="number"]:not(#scRewardAmount)'))) return false;
  const payload = readSkipCampaignPayload();
  try {
    const headers = { 'Content-Type': 'application/json' };
    if (opts?.skipRevision) headers['X-BS-Skip-Revision'] = '1';
    const res = await apiRequest('/api/skipcampaign/save', {
      method: 'POST',
      headers,
      body: JSON.stringify(payload)
    });
    if (!res.ok) return false;
    const data = res.data;
    skipCampaignCfg = data.config || payload;
    if (!Array.isArray(skipCampaignCfg.extraRewards)) skipCampaignCfg.extraRewards = [];
    skipCampaignMeta = data.meta || skipCampaignMeta;
    renderSkipCampaignForm();
    renderSkipCampaignMeta();
    renderSkipCampaignRewards();
    skipCampaignSaved = structuredClone(readSkipCampaignPayload());
    if (typeof studioNav?.patchBaseline === 'function') {
      studioNav.patchBaseline('campaign', { skipCampaign: skipCampaignSaved });
    }
    if (!opts?.silentToast) toast(scT().toastSaved);
    return true;
  } catch (e) {
    toast(scT().toastErr);
    return false;
  }
}

async function resetSkipCampaignConfig() {
  if (!(await bsConfirm(lang === 'ru' ? 'Вернуть стандартные настройки пропуска кампании?' : 'Restore Skip Campaign defaults?'))) return;
  try {
    const res = await apiRequest('/api/skipcampaign/reset', { method: 'POST' });
    if (!res.ok) return;
    const data = res.data;
    skipCampaignCfg = data.config;
    if (!Array.isArray(skipCampaignCfg.extraRewards)) skipCampaignCfg.extraRewards = [];
    skipCampaignMeta = data.meta || skipCampaignMeta;
    renderSkipCampaignForm();
    renderSkipCampaignMeta();
    renderSkipCampaignRewards();
    skipCampaignSaved = structuredClone(readSkipCampaignPayload());
    if (typeof studioNav?.patchBaseline === 'function') {
      studioNav.patchBaseline('campaign', { skipCampaign: skipCampaignSaved });
    }
    toast(scT().toastReset);
  } catch (e) {
    toast(scT().toastErr);
  }
}

function wireSkipCampaignEvents() {
  const btnSave = $('btnScSave');
  if (btnSave) btnSave.onclick = () => saveSkipCampaignConfig();

  const btnReset = $('btnScReset');
  if (btnReset) btnReset.onclick = resetSkipCampaignConfig;

  const btnAdd = $('btnScAddReward');
  if (btnAdd) {
    btnAdd.onclick = () => {
      if (!validNumbers([$('scRewardAmount')])) return;
      addSkipCampaignReward($('scRewardTarget').value, $('scRewardAmount').value, $('scRewardKind').value);
      $('scRewardTarget').value = '';
      $('scRewardAmount').value = '1';
      $('scRewardSuggest').classList.add('hidden');
    };
  }

  const targetInp = $('scRewardTarget');
  if (targetInp) {
    targetInp.oninput = () => {
      clearTimeout(skipCampaignSearchTimer);
      skipCampaignSearchTimer = setTimeout(() => searchSkipCampaignItems(targetInp.value), 180);
    };
    targetInp.onkeydown = e => {
      if (e.key === 'Enter') {
        e.preventDefault();
        if (!validNumbers([$('scRewardAmount')])) return;
        addSkipCampaignReward($('scRewardTarget').value, $('scRewardAmount').value, $('scRewardKind').value);
        $('scRewardTarget').value = '';
        $('scRewardAmount').value = '1';
        $('scRewardSuggest').classList.add('hidden');
      } else if (e.key === 'Escape') {
        $('scRewardSuggest').classList.add('hidden');
      }
    };
  }

  document.addEventListener('click', e => {
    const box = $('scRewardSuggest');
    const inp = $('scRewardTarget');
    if (box && inp && !box.contains(e.target) && e.target !== inp) {
      box.classList.add('hidden');
    }
  });
}
