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
    requireLeague: 'Требовать прогресс в лиге',
    requireHelp: 'Подходит любой живой герой этой лиги, включая текущего. Достаточно уровня, Karui Shores как текущей области или последнего города либо нахождения на карте MapWorlds. Уже начатая выдача продолжается.',
    scope: 'Лимит золота и наград', account: 'Один раз на аккаунт и лигу', character: 'На каждого персонажа',
    scopeHelp: 'Лимит касается только золота и предметов. Пропуск кампании доступен и другим героям. Начатая выдача сохраняет выбранный режим.',
    invalidReward: 'Проверьте точное имя или ID и тип. Для уников и нестакаемых максимум 20, для стакаемых 100 000. До 100 строк.',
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
    rewardsHlp: 'Main → доступный рюкзак → обычные приватные вкладки без цены → очередь /skipcampaign. До 100 строк. Общий предел на ID — 20 уников или нестакаемых предметов, 100 000 стакаемых.',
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
    requireLeague: 'Require league progress',
    requireHelp: 'Any living hero in this league counts, including the current one. Meet the level requirement, have Karui Shores as the current area or last town, or be on a MapWorlds map. Started payouts continue.',
    scope: 'Gold and item limit', account: 'Once per account and league', character: 'Per character',
    scopeHelp: 'Only gold and extra items are limited. Other heroes can still skip the campaign. Existing payouts retain their policy.',
    invalidReward: 'Check exact name or ID and type. Limit 20 for unique and non-stackable items, 100,000 for stackables. Up to 100 rows.',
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
    rewardsHlp: 'Main → available backpack → private unpriced grid tabs → /skipcampaign queue. Up to 100 rows. Per ID, up to 20 unique or non-stackable items and 100,000 stackable items.',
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
  set('lblScScope', t.scope);
  set('hlpScScope', t.scopeHelp);
  $('scRewardScope').options[0].textContent = t.account;
  $('scRewardScope').options[1].textContent = t.character;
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
    const acceptLoad = studioSaves.read('btnScSave');
    const res = await apiRequest('/api/skipcampaign/config');
    if (!acceptLoad()) return false;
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
    scRecordLimits(data);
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
  $('scRewardScope').value = skipCampaignCfg.perCharacterRewards ? 'character' : 'account';
  $('scRequireLeagueCompletion').checked = !!skipCampaignCfg.requireLeagueCompletion;
  $('scCompletionMinLevel').value = skipCampaignCfg.completionMinLevel ?? 65;
  $('scTargetLevel').value = skipCampaignCfg.targetLevel ?? 68;
  $('scStartingGold').value = skipCampaignCfg.startingGold ?? 1000000;
  $('scRefundPoints').value = skipCampaignCfg.refundPoints ?? 20;
  $('scAscendancyPoints').value = String(skipCampaignCfg.ascendancyPoints ?? 6);
  $('scDefaultBandit').value = skipCampaignCfg.defaultBandit || 'eramir';
}

const skipAmounts = new Map();
const skipRewardKey = (target, kind) => [kind || 'auto', target.toLowerCase()].join('|');
function scRecordLimits(data) {
  (data.config?.extraRewards || []).forEach((r, i) => {
    skipAmounts.set(skipRewardKey(r.target, r.kind), data.limits?.[i] ?? (r.kind === 'unique' ? 20 : 100000));
  });
}
function scLimit(r) {
  return skipAmounts.get(skipRewardKey(r.target, r.kind)) ?? (r.kind === 'unique' ? 20 : 100000);
}
function scNode(tag, text, className) {
  const el = document.createElement(tag);
  if (text != null) el.textContent = text;
  if (className) el.className = className;
  return el;
}
function renderSkipCampaignMeta() {
  const box = $('scMetaBadges'), t = scT(), m = skipCampaignMeta;
  box.replaceChildren();
  if (m) box.append(scNode('span', t.metaFlags(m.baseQuestFlagsCount ?? 0, m.banditQuestFlagsCount ?? 0), 'badge ok'),
    scNode('span', t.metaWps(m.waypointsCount ?? 0, m.pinnedAreasCount ?? 0), 'badge ok'), scNode('span', t.metaVendors, 'badge'));
}

function renderSkipCampaignQuickButtons() {
  const bar = $('scQuickAddBar');
  bar.replaceChildren(...SKIP_CAMPAIGN_QUICK_PRESETS.map((p, i) => {
    const btn = scNode('button', (lang === 'ru' ? p.ru : p.target) + ' ×' + p.amount, 'btn-sm');
    btn.type = 'button';
    btn.title = p.target;
    btn.dataset.scQuick = i;
    btn.onclick = () => addSkipCampaignReward(p.target, p.amount, p.kind);
    return btn;
  }));
}

function addSkipCampaignReward(target, amount, kind = 'auto') {
  if (!skipCampaignCfg) return false;
  const t = scT(), clean = target.trim(), entries = skipCampaignCfg.extraRewards;
  if (!clean) { toast(t.toastNeedTarget); return false; }
  const key = skipRewardKey(clean, kind);
  const existing = entries.find(r => skipRewardKey(r.target, r.kind) === key);
  const total = Number(amount) + (existing?.amount || 0);
  if (!Number.isInteger(total) || total < 1 || total > scLimit({target: clean, kind}) || (!existing && entries.length >= 100)) {
    toast(t.invalidReward, 'err');
    return false;
  }
  if (existing) existing.amount = total;
  else entries.push({ target: clean, amount: total, kind });
  renderSkipCampaignRewards();
  return true;
}

async function resolveSkipReward(target, kind) {
  const params = new URLSearchParams({target, kind});
  const res = await apiRequest('/api/skipcampaign/reward?' + params, {cache:'no-store'});
  if (!res.ok) return null;
  const max = res.data?.maximum || 0;
  skipAmounts.set(skipRewardKey(target, kind), max);
  return max;
}

function renderSkipCampaignRewards() {
  const tbody = $('scRewardsTbody'), t = scT(), list = skipCampaignCfg?.extraRewards || [];
  tbody.replaceChildren();
  if (!list.length) {
    const td = tbody.insertRow().insertCell();
    td.colSpan = 5;
    td.textContent = t.emptyRewards;
    return;
  }
  list.forEach((r, idx) => {
    const tr = tbody.insertRow();
    tr.insertCell().textContent = String(idx + 1);
    tr.insertCell().append(scNode('strong', r.target));
    const sel = scNode('select');
    sel.dataset.scKind = idx;
    for (const [value, label] of [['auto',t.kindAuto],['currency',t.kindCurrency],['unique',t.kindUnique],['item',t.kindItem]])
      sel.add(new Option(label, value));
    sel.value = r.kind || 'auto';
    tr.insertCell().append(sel);
    const inp = scNode('input');
    inp.dataset.scAmt = idx;
    Object.assign(inp, {type:'number', required:true, min:'1', step:'1', value:String(r.amount)});
    const limit = max => {
      inp.max = String(max || 1);
      inp.setCustomValidity(max ? '' : t.invalidReward);
      inp.title = max ? '1–' + max : t.invalidReward;
    };
    limit(scLimit(r));
    tr.insertCell().append(inp);
    const del = scNode('button', t.btnRemove, 'btn-sm danger');
    del.type = 'button';
    del.dataset.scDel = idx;
    tr.insertCell().append(del);
    del.onclick = () => { list.splice(idx, 1); renderSkipCampaignRewards(); };
    sel.onchange = async () => {
      const kind = r.kind = sel.value;
      limit(kind === 'unique' ? 20 : 100000);
      const max = await resolveSkipReward(r.target, kind);
      if (max != null && r.kind === kind && inp.isConnected) {
        limit(max);
        if (!inp.validity.valid) inp.reportValidity();
      }
    };
    inp.oninput = () => { if (inp.validity.valid) r.amount = inp.valueAsNumber; };
    inp.onchange = () => { if (validNumbers([inp])) r.amount = inp.valueAsNumber; };
  });
}

async function searchSkipCampaignItems(query) {
  const box = $('scRewardSuggest'), q = query.trim();
  if (q.length < 2) { box.classList.add('hidden'); box.replaceChildren(); return; }
  const res = await apiRequest('/api/skipcampaign/search-items?' + new URLSearchParams({q,lang}));
  if ($('scRewardTarget').value.trim() !== q) return;
  const items = res.ok ? res.data?.items || [] : [];
  box.classList.toggle('hidden', !items.length);
  box.replaceChildren(...items.map((it, i) => {
    const row = scNode('button', null, 'sc-suggest-item');
    row.type = 'button';
    row.dataset.scSug = i;
    row.append(scNode('strong', it.label || it.target), scNode('span', it.sub || it.kind));
    row.onclick = () => {
      $('scRewardTarget').value = it.target;
      $('scRewardKind').value = it.kind;
      $('scRewardAmount').max = it.maxStack > 1 ? '100000' : '20';
      box.classList.add('hidden');
    };
    return row;
  }));
}

function readSkipCampaignPayload() {
  return {
    enabled: $('scEnabled').checked,
    perCharacterRewards: $('scRewardScope').value === 'character',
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

function saveSkipCampaignConfig(opts = null) {
  return studioSaves.run('btnScSave', 'panelSkipCampaign', () => submitSkipCampaignConfig(opts));
}

async function submitSkipCampaignConfig(opts) {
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
    scRecordLimits(data);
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
    scRecordLimits(data);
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

  const btnAdd = $('btnScAddReward'), amount = $('scRewardAmount'), kind = $('scRewardKind');
  const resetMax = () => { amount.max = kind.value === 'unique' ? '20' : '100000'; };
  kind.onchange = resetMax;
  btnAdd.onclick = async () => {
    const q = $('scRewardTarget').value.trim(), k = kind.value;
    if (!q) { toast(scT().toastNeedTarget); return; }
    if (btnAdd.disabled || !validNumbers([amount])) return;
    btnAdd.disabled = true;
    try {
      const max = await resolveSkipReward(q, k);
      if (max == null || q !== $('scRewardTarget').value.trim() || k !== kind.value) return;
      if (!max) { toast(scT().invalidReward, 'err'); return; }
      amount.max = String(max);
      if (!amount.reportValidity() || !addSkipCampaignReward(q, amount.value, k)) return;
      $('scRewardTarget').value = '';
      amount.value = '1';
      resetMax();
      $('scRewardSuggest').classList.add('hidden');
    } finally { btnAdd.disabled = false; }
  };
  const targetInp = $('scRewardTarget');
  if (targetInp) {
    targetInp.oninput = () => {
      resetMax();
      clearTimeout(skipCampaignSearchTimer);
      skipCampaignSearchTimer = setTimeout(() => searchSkipCampaignItems(targetInp.value), 180);
    };
    targetInp.onkeydown = e => {
      if (e.key === 'Enter') {
        e.preventDefault();
        btnAdd.click();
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
