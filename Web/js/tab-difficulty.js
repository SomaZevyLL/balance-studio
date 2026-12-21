// ===== TAB 12: DIFFICULTY & CAMPAIGN =====
let difficultyLoaded = false;
let difficultyState = null; // { config, activeCount, categories, passiveQuests, quickPresets }
const difficultyRequest = latestRequest();

const DC_I18N = {
  ru: {
    pageTitle: 'Сложность монстров и боссов',
    pageSub: 'Здоровье, урон и плотность групп монстров. Правила приватной лиги дополняют основные множители.',
    save: 'Сохранить и применить',
    reset: 'Сбросить настройки',
    subMonsters: 'Монстры и боссы',
    subPrivate: 'Приватная лига',
    subCampaign: 'Акты и очки умений',
    subParagon: 'Парагон (101–120)',
    mMasterTitle: 'Параметры монстров',
    mMasterOn: 'Включить настройку сложности монстров',
    mMasterHint: 'Действует в актах, на картах, в Спуске и на аренах боссов. По умолчанию выключено.',
    mQuickPresets: 'Шаблоны для черновика',
    mGlobalTitle: 'Общие множители для всех категорий',
    mGlobalHp: 'Глобальный множитель ХП (×)',
    mGlobalDmg: 'Глобальный множитель урона (×)',
    mGlobalSpd: 'Глобальная скорость (+%)',
    mCatTitle: 'Профили монстров и боссов',
    mCatHint: 'Базовые здоровье и урон равны 100 %. Для скорости, сопротивлений и критических ударов исходная надбавка равна 0 %.',
    thCat: 'Категория', thHp: 'ХП %', thDmg: 'Урон %', thAtkSpd: 'Ск. ат/к %', thMs: 'Бег %', thEleRes: 'Стих. рез %', thChaosRes: 'Хаос рез %', thCritC: 'Крит шанс %', thCritM: 'Крит множ %',
    mDensTitle: 'Свойства монстров и плотность групп',
    mDensMapsSub: 'Только карты',
    mDensGlobalSub: 'Все зоны и акты · сочетается с настройками лиг',
    mMapMagicMods: 'Доп. модов на Магических (+0..3)',
    mMapRareMods: 'Доп. модов на Редких (+0..4)',
    mMapPackSize: 'Размер групп на картах (+%)',
    mMapExtraNorm: 'Доп. обычных групп на карте',
    mMapExtraMag: 'Доп. магических групп на карте',
    mMapExtraRare: 'Доп. редких групп на карте',
    mPackDensMult: 'Множитель плотности групп (×)',
    mPackSizeMult: 'Множитель размера групп (×)',
    mCampMagPct: 'Шанс магической группы в актах, % (пусто=12)',
    mCampRarePct: 'Шанс редкой группы в актах, % (пусто=6)',
    mMapMagPct: 'Шанс магической группы на картах, % (пусто=20)',
    mMapRarePct: 'Шанс редкой группы на картах, % (пусто=30)',
    plTitle: 'Конструктор Приватной лиги / Gauntlet',
    plOn: 'Включить модификаторы Приватной лиги',
    plHint: 'Временные бонусы действуют в зонах с включёнными настройками сложности. Повторный вход не удваивает бонусы.',
    plWarnMaster: 'Включите настройку сложности в разделе «Монстры и боссы», чтобы применить правила приватной лиги.',
    plMonTitle: 'Усиления монстров (все зоны)',
    plMonHp: '+% ХП монстров',
    plMonDmg: '+% урона монстров',
    plMonSpd: '+% скорости атаки / каста / бега',
    plFire: '+% физ. урона как Огонь',
    plCold: '+% физ. урона как Холод',
    plLight: '+% физ. урона как Молния',
    plChaos: '+% физ. урона как Хаос',
    plCritC: '+% шанса крита монстров',
    plCritM: '+% множителя крита монстров',
    plProj: 'Доп. снаряды монстров (+0..4)',
    plMapsOnly: 'Только на картах',
    plPlayerTitle: 'Усложнения для игроков (отображаются в окне персонажа C)',
    plElePen: '-% ко всем стихийным резистам',
    plChaosPen: '-% к сопротивлению хаосу',
    plDmgTaken: '+% получаемого игроком урона',
    plRecMinus: '-% скорости восстановления здоровья',
    plOverlayOn: 'Показывать активные модификаторы Приватной лиги в Tab-оверлее карты',
    cMasterTitle: 'Прогрессия актов 1–10',
    cMasterOn: 'Включить настройки кампании и бонусных очков',
    cWarnMaster: 'Настройки ниже не действуют, пока выключен главный переключатель кампании выше.',
    cEnableNow: 'Включить сейчас',
    cRatesTitle: 'Опыт, добыча, штраф Китавы и штраф при смерти',
    cActsXp: 'Множитель опыта в актах (×)',
    cActsIiq: 'Множитель количества лута в актах (IIQ ×)',
    cActsIir: 'Множитель редкости лута в актах (IIR ×)',
    cKitavaMode: 'Штраф резистов Китавы (Акты 5 и 10)',
    cKitVanilla: 'Базовое значение (-30% / -60%)',
    cKitHalf: 'Половинный (-15% / -30%)',
    cKitNone: 'Без штрафа (0%)',
    cKitCustom: 'Ручная компенсация (+%)',
    cKitCustomVal: 'Ручная компенсация резистов (+%)',
    cDeathActs: 'Штраф XP при смерти в актах, % (пусто — по умолчанию, 0 — без штрафа)',
    cDeathMaps: 'Штраф XP при смерти на картах, % (пусто — по умолчанию, 0 — без штрафа)',
    cComfortTitle: 'Комфорт кампании и новые персонажи',
    cChestDens: 'Плотность сундуков в актах (×) — новая зона',
    cCardPct: 'Шанс гадальных карт в актах % (пусто=0.5)',
    cMapMult: 'Множитель дропа карт в актах (×)',
    cNoDoors: 'Отключить двери в актах (нужна новая зона)',
    cNoDropPen: 'Отключить штраф дропа за высокий уровень в актах',
    cAutoWp: 'Открывать путевые точки актов и Площади претендентов при входе (нужна смена зоны / перезаход)',
    cStartLvl: 'Стартовый уровень новых персонажей (1–100, только новые)',
    cStartRefund: 'Очки сброса для новых персонажей (только новые)',
    cPointsTitle: 'Дополнительные очки пассивных умений и Атласа',
    cQuestBonus: 'Доп. очки за задания с наградой в виде пассивных умений (0–3)',
    cQuestCount: n => `В базе найдено сюжетных квестов с наградой пассивками: ${n}`,
    cFlatPassives: 'Доп. очки пассивных умений для всех персонажей (0–30)',
    cFlatRefund: 'Доп. очки сброса (0–200)',
    cFlatAtlas: 'Доп. очки Атласа (0–40)',
    cAtlasObjPct: 'Бонус очков Атласа за закрытые цели (+0..100%)',
    pgMasterTitle: 'Уровни Парагона (101–120)',
    pgMasterOn: 'Включить Парагон',
    pgNote: 'Клиент показывает максимум 100-й уровень. Дальнейший опыт учитывает сервер. Очки можно тратить на дереве пассивных умений, бонусы видны в окне персонажа (C). Для проверки прогресса введите /paragon.',
    pgMaxLvl: 'Потолок сверх-уровня (100–120)',
    pgBaseXp: 'Опыт для 101-го уровня',
    pgGrowth: 'Множитель опыта за каждый следующий уровень',
    pgPtsPerLvl: 'Очков пассивного дерева за сверх-уровень',
    pgLifePerLvl: '+Макс. здоровья за сверх-уровень',
    pgAttrPerLvl: '+Ко всем атрибутам за сверх-уровень',
    pgIiqPerLvl: '+% IIQ за сверх-уровень',
    pgAnnounce: 'Объявлять в чат при получении нового сверх-уровня',
    pgPreviewTitle: 'Предпросмотр кривой опыта (101–120)',
    thPgLvl: 'Уровень', thPgReq: 'XP до уровня', thPgCum: 'Суммарный XP', thPgPts: 'Всего доп. пассивок',
    toastSaved: 'Настройки раздела применены.',
    toastReset: 'Возвращены стандартные настройки раздела.',
    toastPresetLoaded: name => `Пресет «${name}» загружен в форму. Нажмите «Сохранить и применить».`,
    confirmReset: 'Вернуть стандартные настройки монстров и приватной лиги?',
  },
  en: {
    pageTitle: 'Monster & Boss Difficulty',
    pageSub: 'Adjust life, damage and pack density. Private league modifiers stack with the base multipliers.',
    save: 'Save & Apply',
    reset: 'Reset to Vanilla',
    subMonsters: 'Monsters & Bosses',
    subPrivate: 'Private League',
    subCampaign: 'Campaign & Skill Points',
    subParagon: 'Paragon (101–120)',
    mMasterTitle: 'Monster & Boss Difficulty and Density',
    mMasterOn: 'Enable monster difficulty & density rules',
    mMasterHint: 'Disabled by default (100% vanilla). Applies across all areas: acts, maps, Delve, and boss arenas.',
    mQuickPresets: 'Draft templates',
    mGlobalTitle: 'Global Difficulty (multiplies with category profiles)',
    mGlobalHp: 'Global HP Multiplier (×)',
    mGlobalDmg: 'Global Damage Multiplier (×)',
    mGlobalSpd: 'Global Speed (+%)',
    mCatTitle: '7 Monster & Boss Category Profiles',
    mCatHint: 'Base life and damage are 100%. Speed, resistances and critical bonuses start at 0%.',
    thCat: 'Category', thHp: 'HP %', thDmg: 'Dmg %', thAtkSpd: 'Atk/Cast %', thMs: 'Move %', thEleRes: 'Ele Res %', thChaosRes: 'Chaos Res %', thCritC: 'Crit %', thCritM: 'Crit Multi %',
    mDensTitle: 'Extra Monster Modifiers & Pack Density',
    mDensMapsSub: 'Maps only',
    mDensGlobalSub: 'All areas and acts · stacks with League Mechanics',
    mMapMagicMods: 'Extra mods on Magic monsters (+0..3)',
    mMapRareMods: 'Extra mods on Rare monsters (+0..4)',
    mMapPackSize: 'Map Pack Size (+%)',
    mMapExtraNorm: 'Extra Normal packs in maps',
    mMapExtraMag: 'Extra Magic packs in maps',
    mMapExtraRare: 'Extra Rare packs in maps',
    mPackDensMult: 'Pack Density Multiplier (×)',
    mPackSizeMult: 'Pack Size Multiplier (×)',
    mCampMagPct: 'Acts Magic pack chance % (blank=12)',
    mCampRarePct: 'Acts Rare pack chance % (blank=6)',
    mMapMagPct: 'Maps Magic pack chance % (blank=20)',
    mMapRarePct: 'Maps Rare pack chance % (blank=30)',
    plTitle: 'Private League / Gauntlet Builder',
    plOn: 'Enable Private League modifiers',
    plHint: 'Applies across all zones (Acts & Maps) via monster temporary stats without double-counting. Requires monster difficulty to be enabled.',
    plWarnMaster: 'Enable difficulty in Monsters & Bosses to apply these private league rules.',
    plMonTitle: 'Monster Buffs (all zones)',
    plMonHp: '+% Monster HP',
    plMonDmg: '+% Monster Damage',
    plMonSpd: '+% Attack / Cast / Move Speed',
    plFire: '+% Phys as Extra Fire',
    plCold: '+% Phys as Extra Cold',
    plLight: '+% Phys as Extra Lightning',
    plChaos: '+% Phys as Extra Chaos',
    plCritC: '+% Monster Crit Chance',
    plCritM: '+% Monster Crit Multiplier',
    plProj: 'Additional Monster Projectiles (+0..4)',
    plMapsOnly: 'Maps only',
    plPlayerTitle: 'Player Penalties (synced to C character sheet)',
    plElePen: '-% All Elemental Resistances',
    plChaosPen: '-% Chaos Resistance',
    plDmgTaken: '+% Player Damage Taken',
    plRecMinus: '-% Life Recovery Rate',
    plOverlayOn: 'Show active Private League modifiers in Tab map overlay',
    cMasterTitle: 'Campaign (Acts 1–10) & Bonus Skill Points',
    cMasterOn: 'Enable campaign & bonus skill points rules',
    cWarnMaster: 'Settings below have no effect until the campaign master toggle above is enabled.',
    cEnableNow: 'Enable now',
    cRatesTitle: 'Experience, Loot, Kitava Penalty & Death Penalty',
    cActsXp: 'Acts XP Multiplier (×)',
    cActsIiq: 'Acts Loot Quantity Multiplier (IIQ ×)',
    cActsIir: 'Acts Loot Rarity Multiplier (IIR ×)',
    cKitavaMode: 'Kitava Resistance Penalty (Acts 5 & 10)',
    cKitVanilla: 'Vanilla (-30% / -60%)',
    cKitHalf: 'Half (-15% / -30%)',
    cKitNone: 'No Penalty (0%)',
    cKitCustom: 'Custom Compensation (+%)',
    cKitCustomVal: 'Custom Resistance Compensation (+%)',
    cDeathActs: 'Death XP Penalty in Acts % (blank=vanilla, 0=none)',
    cDeathMaps: 'Death XP Penalty in Maps % (blank=vanilla, 0=none)',
    cComfortTitle: 'Campaign Comfort & New Characters',
    cChestDens: 'Acts Chest Density Multiplier (×) — new zone',
    cCardPct: 'Acts Divination Card Chance % (blank=0.5)',
    cMapMult: 'Acts Map Drop Multiplier (×)',
    cNoDoors: 'Disable campaign doors (requires new zone)',
    cNoDropPen: 'Disable high-level drop penalty in Acts',
    cAutoWp: 'Auto-unlock all campaign waypoints on login (requires zone change / relog)',
    cStartLvl: 'New Character Starting Level (1–100, new chars only)',
    cStartRefund: 'New Character Bonus Refund Points (new chars only)',
    cPointsTitle: 'Bonus Character Passive Points & Atlas Points',
    cQuestBonus: 'Extra passives per campaign passive-point quest (+0..3)',
    cQuestCount: n => `Campaign passive-reward quests detected: ${n}`,
    cFlatPassives: 'Flat bonus passive points for all characters (+0..30)',
    cFlatRefund: 'Flat bonus refund (respec) points (+0..200)',
    cFlatAtlas: 'Flat bonus Atlas passive points (+0..40)',
    cAtlasObjPct: 'Bonus Atlas points from completed objectives (+0..100%)',
    pgMasterTitle: 'Paragon Super-Levels (101–120)',
    pgMasterOn: 'Enable Paragon super-levels',
    pgNote: 'The client displays up to level 100. The server tracks Paragon XP beyond that point. Spend points in the passive tree and view bonus stats on the character panel (C). Use /paragon to see progress.',
    pgMaxLvl: 'Max Paragon Level (100–120)',
    pgBaseXp: 'Base XP for Level 101',
    pgGrowth: 'XP Growth Factor per Level',
    pgPtsPerLvl: 'Passive Skill Points per Super-Level',
    pgLifePerLvl: '+Max Life per Super-Level',
    pgAttrPerLvl: '+All Attributes per Super-Level',
    pgIiqPerLvl: '+% IIQ per Super-Level',
    pgAnnounce: 'Announce Paragon level-ups in chat',
    pgPreviewTitle: 'XP Curve Preview (101–120)',
    thPgLvl: 'Level', thPgReq: 'XP Needed', thPgCum: 'Cumulative XP', thPgPts: 'Total Bonus Passives',
    toastSaved: 'Section settings applied.',
    toastReset: 'Section defaults restored.',
    toastPresetLoaded: name => `Preset "${name}" loaded into form. Click "Save & Apply" to activate.`,
    confirmReset: 'Restore monster and private league defaults?',
  },
};

function dcT() { return DC_I18N[lang] || DC_I18N.ru; }

function dcFormatXp(n) {
  return new Intl.NumberFormat(lang === 'ru' ? 'ru-RU' : 'en-US', {
    notation: n >= 1000 ? 'compact' : 'standard', maximumFractionDigits: 2
  }).format(n);
}

async function loadDifficulty(scope = 'all') {
  const current = difficultyRequest.begin();
  const r = await apiRequest('/api/difficulty/state', { cache: 'no-store' }, current);
  if (!current() || !r.ok) return;
  acceptDifficulty(r.data, difficultyLoaded ? scope : 'all');
}

function acceptDifficulty(data, scope) {
  difficultyState = data;
  difficultyLoaded = true;
  renderDifficultyAll(scope);
  if (scope !== 'campaign') studioNav.baseline('difficulty');
  if (scope !== 'difficulty') studioNav.baseline('campaign');
}

function switchDifficultySubtab(sub, persist = true) {
  const valid = ['monsters', 'private_league', 'campaign', 'paragon'].includes(sub) ? sub : 'monsters';
  const campaign = valid === 'campaign' || valid === 'paragon';
  if (persist && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', campaign ? 'campaign' : 'difficulty', valid);
  const root = $(campaign ? 'panelCampaign' : 'panelDifficulty');
  root.querySelectorAll('.bs-subtab').forEach(button => {
    const selected = button.dataset.sub === valid;
    button.classList.toggle('active', selected);
    button.setAttribute('aria-pressed', selected);
    $(button.getAttribute('aria-controls')).classList.toggle('hidden', !selected);
  });
  if (campaign && typeof setQolConvenienceVisible === 'function')
    setQolConvenienceVisible(valid === 'campaign');
}

function applyLangDifficulty() {
  const t = dcT();
  const setTxt = (id, v) => { const el = $(id); if (el) el.textContent = v; };
  setTxt('lblCampaignTitle', lang === 'ru' ? 'Прогрессия кампании' : 'Campaign Progression');
  setTxt('lblCampaignSub', lang === 'ru'
    ? 'Опыт и добыча в актах, штрафы, очки персонажа и Атласа, уровни после 100-го.'
    : 'Act XP and loot, penalties, character and Atlas points, and levels beyond 100.');
  setTxt('btnSaveCampaign', t.save);
  setTxt('btnResetCampaign', t.reset);
  setTxt('lblDcPageTitle', t.pageTitle);
  setTxt('lblDcPageSub', t.pageSub);
  setTxt('btnSaveDifficulty', t.save);
  setTxt('btnResetDifficulty', t.reset);
  setTxt('dcSubBtnMonsters', t.subMonsters);
  setTxt('dcSubBtnPrivate', t.subPrivate);
  setTxt('dcSubBtnCampaign', t.subCampaign);
  setTxt('dcSubBtnParagon', t.subParagon);
  if (difficultyLoaded) renderDifficultyAll();
}

function renderDifficultyAll(scope = 'all') {
  if (!difficultyState) return;
  const cfg = difficultyState.config || {};
  const m = cfg.monsters || {};
  const d = m.density || {};
  const pl = m.privateLeague || {};
  const c = cfg.campaign || {};
  const pg = cfg.paragon || {};
  const t = dcT();

  for (const [id, cnt] of [['dcActiveBadge', difficultyState.monsterCount], ['campaignActiveBadge', difficultyState.campaignCount]]) {
    const badge = $(id);
    badge.textContent = (lang === 'en' ? 'Active rules · ' : 'Активных правил · ') + (cnt ?? '—');
    badge.className = 'badge' + (cnt > 0 ? ' ok' : '');
  }

  // ---- Subtab 1: Monsters & Bosses ----
  const presetsHtml = (difficultyState.quickPresets || []).map(p => `
    <button type="button" class="btn-sm" data-dc-preset="${esc(p.id)}" title="${esc(lang === 'en' ? p.descEn : p.descRu)}">
      ${esc(lang === 'en' ? p.nameEn : p.nameRu)}
    </button>`).join('');

  const catRows = (difficultyState.categories || []).map(cat => {
    const prof = (m.profiles && m.profiles[cat.key]) || {};
    const hp = prof.hpPct ?? 100;
    const dmg = prof.damagePct ?? 100;
    const atkSpd = prof.attackCastSpeedPct ?? 0;
    const ms = prof.moveSpeedPct ?? 0;
    const eleRes = prof.allEleResPct ?? 0;
    const chaosRes = prof.chaosResPct ?? 0;
    const critC = prof.critChancePct ?? 0;
    const critM = prof.critMultiPct ?? 0;
    const isCatMod = hp !== 100 || dmg !== 100 || atkSpd !== 0 || ms !== 0 || eleRes !== 0 || chaosRes !== 0 || critC !== 0 || critM !== 0;
    return `
      <tr class="${isCatMod ? 'modified-row' : ''}" data-dc-cat="${esc(cat.key)}">
        <td>
          <strong>${esc(lang === 'en' ? cat.nameEn : cat.nameRu)}</strong>${isCatMod ? ` <span class="mod-tag">${lang === 'en' ? 'MOD' : 'ИЗМ'}</span>` : ''}
          <div class="dc-description">${esc(lang === 'en' ? cat.descEn : cat.descRu)}</div>
        </td>
        <td><input type="number" step="0.01" min="10" max="2000" class="dc-cat-hp" value="${hp}" style="width:74px"></td>
        <td><input type="number" step="0.01" min="10" max="1000" class="dc-cat-dmg" value="${dmg}" style="width:74px"></td>
        <td><input type="number" step="1" min="-60" max="150" class="dc-cat-atkspd" value="${atkSpd}" style="width:68px"></td>
        <td><input type="number" step="1" min="-60" max="150" class="dc-cat-ms" value="${ms}" style="width:68px"></td>
        <td><input type="number" step="1" min="-100" max="75" class="dc-cat-eleres" value="${eleRes}" style="width:68px"></td>
        <td><input type="number" step="1" min="-100" max="75" class="dc-cat-chaosres" value="${chaosRes}" style="width:68px"></td>
        <td><input type="number" step="1" min="0" max="500" class="dc-cat-critc" value="${critC}" style="width:68px"></td>
        <td><input type="number" step="1" min="0" max="300" class="dc-cat-critm" value="${critM}" style="width:68px"></td>
      </tr>`;
  }).join('');

  const basePrefix = lang === 'en' ? 'Vanilla' : 'База';
  const dcSliderField = (id, labelHtml, val, baseVal, min, max, step, unit = '%') => {
    const v = val ?? baseVal;
    const isBase = Math.abs(Number(v) - Number(baseVal)) < 1e-6;
    const baseTxt = `${basePrefix}: ${baseVal}${unit}`;
    return `<div class="field ${isBase ? '' : 'is-modified'}">
      <div class="dc-slider-label">
        <label for="${id}">${labelHtml}${isBase ? '' : ` <span class="mod-tag">${lang === 'en' ? 'MOD' : 'ИЗМ'}</span>`}</label>
        <button type="button" class="bs-base-hint ${isBase ? 'is-base' : ''}" data-dc-reset="${id}" data-dc-base="${baseVal}" title="${esc(baseTxt)}">${esc(baseTxt)}</button>
      </div>
      <div style="display:flex;align-items:center;gap:8px">
        <input type="range" style="flex:1;min-width:80px" data-dc-range="${id}" min="${min}" max="${max}" step="${step}" value="${v}">
        <input type="number" step="${step}" min="${min}" max="${max}" id="${id}" value="${v}" style="width:76px;text-align:right">
      </div>
    </div>`;
  };

  if (scope !== 'campaign') $('dcPaneMonsters').innerHTML = `
    <div class="card">
      <div style="display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap">
        <div>
          <h3 style="margin:0 0 4px;font-size:15px">${esc(t.mMasterTitle)}</h3>
          <div style="font-size:12px;color:var(--muted)">${esc(t.mMasterHint)}</div>
        </div>
        <label class="chk-label" style="font-weight:600">
          <input type="checkbox" class="bs-toggle" id="dcMonstersEnabled" ${m.enabled ? 'checked' : ''}>
          <span>${esc(t.mMasterOn)}</span>
        </label>
      </div>
      <div style="margin-top:12px;display:flex;align-items:center;gap:8px;flex-wrap:wrap">
        <span style="font-size:12px;color:var(--muted)">${esc(t.mQuickPresets)}</span>
        ${presetsHtml}
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.mGlobalTitle)}</h3>
      <div class="grid-3">
        ${dcSliderField('dcGlobalHp', esc(t.mGlobalHp), m.globalHpMultiplier, 1, 0.2, 20, 0.01, '×')}
        ${dcSliderField('dcGlobalDmg', esc(t.mGlobalDmg), m.globalDamageMultiplier, 1, 0.2, 10, 0.01, '×')}
        ${dcSliderField('dcGlobalSpd', esc(t.mGlobalSpd), m.globalSpeedPct, 0, -50, 100, 1, '%')}
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 4px;font-size:14.5px;color:var(--accent)">${esc(t.mCatTitle)}</h3>
      <div style="font-size:12px;color:var(--muted);margin-bottom:10px">${esc(t.mCatHint)}</div>
      <div style="overflow-x:auto">
        <table class="dc-profiles">
          <thead>
            <tr>
              <th>${esc(t.thCat)}</th>
              <th>${esc(t.thHp)}</th>
              <th>${esc(t.thDmg)}</th>
              <th>${esc(t.thAtkSpd)}</th>
              <th>${esc(t.thMs)}</th>
              <th>${esc(t.thEleRes)}</th>
              <th>${esc(t.thChaosRes)}</th>
              <th>${esc(t.thCritC)}</th>
              <th>${esc(t.thCritM)}</th>
            </tr>
          </thead>
          <tbody id="dcCatTableBody">${catRows}</tbody>
        </table>
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.mDensTitle)}</h3>
      <div style="font-size:12px;color:var(--accent2);font-weight:600;margin-bottom:8px">${esc(t.mDensMapsSub)}</div>
      <div class="grid-3" style="margin-bottom:14px">
        <div class="field"><label>${esc(t.mMapMagicMods)}</label><input type="number" step="1" min="0" max="3" id="dcMapMagicMods" value="${d.mapMagicExtraMods ?? 0}"></div>
        <div class="field"><label>${esc(t.mMapRareMods)}</label><input type="number" step="1" min="0" max="4" id="dcMapRareMods" value="${d.mapRareExtraMods ?? 0}"></div>
        <div class="field"><label>${esc(t.mMapPackSize)}</label><input type="number" step="1" min="-50" max="200" id="dcMapPackSize" value="${d.mapPackSizePlusPct ?? 0}"></div>
        <div class="field"><label>${esc(t.mMapExtraNorm)}</label><input type="number" step="1" min="0" max="30" id="dcMapExtraNorm" value="${d.mapExtraNormalPacks ?? 0}"></div>
        <div class="field"><label>${esc(t.mMapExtraMag)}</label><input type="number" step="1" min="0" max="30" id="dcMapExtraMag" value="${d.mapExtraMagicPacks ?? 0}"></div>
        <div class="field"><label>${esc(t.mMapExtraRare)}</label><input type="number" step="1" min="0" max="30" id="dcMapExtraRare" value="${d.mapExtraRarePacks ?? 0}"></div>
      </div>
      <div style="font-size:12px;color:var(--accent2);font-weight:600;margin-bottom:8px">${esc(t.mDensGlobalSub)}</div>
      <div class="grid-3">
        <div class="field"><label>${esc(t.mPackDensMult)}</label><input type="number" step="0.01" min="0.2" max="5" id="dcPackDensMult" value="${d.packDensityMultiplier ?? 1}"></div>
        <div class="field"><label>${esc(t.mPackSizeMult)}</label><input type="number" step="0.01" min="0.2" max="5" id="dcPackSizeMult" value="${d.packSizeMultiplier ?? 1}"></div>
        <div class="field"><label>${esc(t.mCampMagPct)}</label><input type="number" step="0.01" min="0" max="100" id="dcCampMagPct" value="${d.campaignMagicPackChancePct ?? ''}" placeholder="12"></div>
        <div class="field"><label>${esc(t.mCampRarePct)}</label><input type="number" step="0.01" min="0" max="100" id="dcCampRarePct" value="${d.campaignRarePackChancePct ?? ''}" placeholder="6"></div>
        <div class="field"><label>${esc(t.mMapMagPct)}</label><input type="number" step="0.01" min="0" max="100" id="dcMapMagPct" value="${d.mapMagicPackChancePct ?? ''}" placeholder="20"></div>
        <div class="field"><label>${esc(t.mMapRarePct)}</label><input type="number" step="0.01" min="0" max="100" id="dcMapRarePct" value="${d.mapRarePackChancePct ?? ''}" placeholder="30"></div>
      </div>
    </div>
  `;

  // ---- Subtab 2: Private League ----
  if (scope !== 'campaign') $('dcPanePrivate').innerHTML = `
    <div class="card">
      <div style="display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap">
        <div>
          <h3 style="margin:0 0 4px;font-size:15px">${esc(t.plTitle)}</h3>
          <div style="font-size:12px;color:var(--muted)">${esc(t.plHint)}</div>
        </div>
        <label class="chk-label" style="font-weight:600">
          <input type="checkbox" class="bs-toggle" id="dcPlEnabled" ${pl.enabled ? 'checked' : ''}>
          <span>${esc(t.plOn)}</span>
        </label>
      </div>
      <div id="dcMasterWarning" class="studio-notice warning">${esc(t.plWarnMaster)}
        <button class="btn-sm" type="button" id="dcEnableMaster">${lang === 'ru' ? 'Перейти и включить' : 'Go and enable'}</button>
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.plMonTitle)}</h3>
      <div class="grid-3">
        ${dcSliderField('dcPlHp', esc(t.plMonHp), pl.monsterHpPlusPct, 0, 0, 300, 1, '%')}
        ${dcSliderField('dcPlDmg', esc(t.plMonDmg), pl.monsterDamagePlusPct, 0, 0, 200, 1, '%')}
        ${dcSliderField('dcPlSpd', esc(t.plMonSpd), pl.monsterSpeedPlusPct, 0, 0, 100, 1, '%')}
        ${dcSliderField('dcPlFire', esc(t.plFire), pl.physAsExtraFirePct, 0, 0, 150, 1, '%')}
        ${dcSliderField('dcPlCold', esc(t.plCold), pl.physAsExtraColdPct, 0, 0, 150, 1, '%')}
        ${dcSliderField('dcPlLight', esc(t.plLight), pl.physAsExtraLightningPct, 0, 0, 150, 1, '%')}
        ${dcSliderField('dcPlChaos', esc(t.plChaos), pl.physAsExtraChaosPct, 0, 0, 100, 1, '%')}
        ${dcSliderField('dcPlCritC', esc(t.plCritC), pl.monsterCritChancePct, 0, 0, 400, 1, '%')}
        ${dcSliderField('dcPlCritM', esc(t.plCritM), pl.monsterCritMultiPct, 0, 0, 150, 1, '%')}
        ${dcSliderField('dcPlProj', `${esc(t.plProj)} <span class="badge" style="margin-left:4px">${esc(t.plMapsOnly)}</span>`, pl.mapExtraProjectiles, 0, 0, 4, 1, '')}
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.plPlayerTitle)}</h3>
      <div class="grid-3">
        ${dcSliderField('dcPlElePen', esc(t.plElePen), pl.playerAllEleResPenaltyPct, 0, 0, 60, 1, '%')}
        ${dcSliderField('dcPlChaosPen', esc(t.plChaosPen), pl.playerChaosResPenaltyPct, 0, 0, 60, 1, '%')}
        ${dcSliderField('dcPlDmgTaken', esc(t.plDmgTaken), pl.playerDamageTakenPlusPct, 0, 0, 100, 1, '%')}
        ${dcSliderField('dcPlRecMinus', esc(t.plRecMinus), pl.playerRecoveryRateMinusPct, 0, 0, 80, 1, '%')}
      </div>
      <div style="margin-top:12px">
        <label class="chk-label">
          <input type="checkbox" class="bs-toggle" id="dcPlShowOverlay" ${pl.showInMapOverlay !== false ? 'checked' : ''}>
          <span>${esc(t.plOverlayOn)}</span>
        </label>
      </div>
    </div>
  `;

  // ---- Subtab 3: Campaign & Skill Points ----
  const questCount = (difficultyState.passiveQuests || []).length;
  const kitMode = (c.kitavaPenaltyMode || 'vanilla').toLowerCase();
  if (scope !== 'difficulty') $('dcPaneCampaign').innerHTML = `
    <div class="card">
      <div style="display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap">
        <h3 style="margin:0;font-size:15px">${esc(t.cMasterTitle)}</h3>
        <label class="chk-label" style="font-weight:600">
          <input type="checkbox" class="bs-toggle" id="dcCampEnabled" ${c.enabled ? 'checked' : ''}>
          <span>${esc(t.cMasterOn)}</span>
        </label>
      </div>
      <div id="dcCampMasterWarning" class="studio-notice warning" style="margin-top:10px">${esc(t.cWarnMaster)}
        <button class="btn-sm" type="button" id="dcEnableCampMaster">${esc(t.cEnableNow)}</button>
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.cRatesTitle)}</h3>
      <div class="grid-3">
        <div class="field"><label>${esc(t.cActsXp)}</label><input type="number" step="0.01" min="0.1" max="20" id="dcActsXp" value="${c.actsXpMultiplier ?? 1}"></div>
        <div class="field"><label>${esc(t.cActsIiq)}</label><input type="number" step="0.01" min="0.1" max="10" id="dcActsIiq" value="${c.actsLootQuantityMultiplier ?? 1}"></div>
        <div class="field"><label>${esc(t.cActsIir)}</label><input type="number" step="0.01" min="0.1" max="10" id="dcActsIir" value="${c.actsLootRarityMultiplier ?? 1}"></div>
      </div>
      <div class="grid-2 dc-penalties">
        <div class="field">
          <label for="dcKitavaMode">${esc(t.cKitavaMode)}</label>
          <select id="dcKitavaMode">
            <option value="vanilla" ${kitMode === 'vanilla' ? 'selected' : ''}>${esc(t.cKitVanilla)}</option>
            <option value="half" ${kitMode === 'half' ? 'selected' : ''}>${esc(t.cKitHalf)}</option>
            <option value="none" ${kitMode === 'none' ? 'selected' : ''}>${esc(t.cKitNone)}</option>
            <option value="custom" ${kitMode === 'custom' ? 'selected' : ''}>${esc(t.cKitCustom)}</option>
          </select>
        </div>
        <div class="field"><label for="dcKitavaCustom">${esc(t.cKitCustomVal)}</label><input type="number" step="1" min="0" max="60" id="dcKitavaCustom" value="${c.kitavaCustomCompensationPct ?? 0}"></div>
        <div class="field"><label>${esc(t.cDeathActs)}</label><input type="number" step="0.01" min="0" max="20" id="dcDeathActs" value="${c.deathPenaltyActsPct ?? ''}" placeholder="0 / 5 / 10"></div>
        <div class="field"><label>${esc(t.cDeathMaps)}</label><input type="number" step="0.01" min="0" max="20" id="dcDeathMaps" value="${c.deathPenaltyMapsPct ?? ''}" placeholder="10"></div>
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.cComfortTitle)}</h3>
      <div class="grid-3" style="margin-bottom:10px">
        <div class="field"><label>${esc(t.cChestDens)}</label><input type="number" step="0.01" min="0.2" max="10" id="dcChestDens" value="${c.campaignChestDensityMultiplier ?? 1}"></div>
        <div class="field"><label>${esc(t.cCardPct)}</label><input type="number" step="0.01" min="0" max="100" id="dcCampCardPct" value="${c.campaignCardChancePct ?? ''}" placeholder="0.5"></div>
        <div class="field"><label>${esc(t.cMapMult)}</label><input type="number" step="0.01" min="0.1" max="20" id="dcCampMapMult" value="${c.campaignMapDropMultiplier ?? 1}"></div>
        <div class="field"><label>${esc(t.cStartLvl)}</label><input type="number" step="1" min="1" max="100" id="dcStartLvl" value="${c.newCharacterStartingLevel ?? 1}"></div>
        <div class="field"><label>${esc(t.cStartRefund)}</label><input type="number" step="1" min="0" max="200" id="dcStartRefund" value="${c.newCharacterBonusRefundPoints ?? 0}"></div>
      </div>
      <div style="display:flex;flex-direction:column;gap:8px">
        <label class="chk-label"><input type="checkbox" class="bs-toggle" id="dcNoDoors" ${c.disableCampaignDoors ? 'checked' : ''}><span>${esc(t.cNoDoors)}</span></label>
        <label class="chk-label"><input type="checkbox" class="bs-toggle" id="dcNoDropPen" ${c.disableDropLevelPenalty ? 'checked' : ''}><span>${esc(t.cNoDropPen)}</span></label>
        <label class="chk-label"><input type="checkbox" class="bs-toggle" id="dcAutoWp" ${c.autoUnlockCampaignWaypoints ? 'checked' : ''}><span>${esc(t.cAutoWp)}</span></label>
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.cPointsTitle)}</h3>
      <div class="grid-3">
        <div class="field">
          <label>${esc(t.cQuestBonus)}</label>
          <input type="number" step="1" min="0" max="3" id="dcBonusPerQuest" value="${c.bonusPassivesPerQuest ?? 0}">
          <small>${esc(t.cQuestCount(questCount))}</small>
        </div>
        <div class="field"><label>${esc(t.cFlatPassives)}</label><input type="number" step="1" min="0" max="30" id="dcFlatPassives" value="${c.flatBonusPassives ?? 0}"></div>
        <div class="field"><label>${esc(t.cFlatRefund)}</label><input type="number" step="1" min="0" max="200" id="dcFlatRefund" value="${c.flatBonusRefundPoints ?? 0}"></div>
        <div class="field"><label>${esc(t.cFlatAtlas)}</label><input type="number" step="1" min="0" max="40" id="dcFlatAtlas" value="${c.flatBonusAtlasPoints ?? 0}"></div>
        <div class="field"><label>${esc(t.cAtlasObjPct)}</label><input type="number" step="1" min="0" max="100" id="dcAtlasObjPct" value="${c.atlasObjectiveBonusPct ?? 0}"></div>
      </div>
    </div>
  `;

  // ---- Subtab 4: Paragon 101-120 ----
  if (scope !== 'difficulty') $('dcPaneParagon').innerHTML = `
    <div class="card">
      <div style="display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap">
        <h3 style="margin:0;font-size:15px">${esc(t.pgMasterTitle)}</h3>
        <label class="chk-label" style="font-weight:600">
          <input type="checkbox" class="bs-toggle" id="dcPgEnabled" ${pg.enabled ? 'checked' : ''}>
          <span>${esc(t.pgMasterOn)}</span>
        </label>
      </div>
      <div style="margin-top:10px;padding:10px 12px;border:1px solid var(--border);border-radius:8px;background:var(--bg);font-size:12px;color:var(--muted);line-height:1.45">
        ${esc(t.pgNote)}
      </div>
    </div>

    <div class="card">
      <div class="grid-3">
        <div class="field"><label>${esc(t.pgMaxLvl)}</label><input type="number" step="1" min="100" max="120" id="dcPgMaxLvl" value="${pg.maxLevel ?? 120}"></div>
        <div class="field"><label>${esc(t.pgBaseXp)}</label><input type="number" step="1" min="1000000" max="2000000000" id="dcPgBaseXp" value="${pg.baseXpFor101 ?? 50000000}"></div>
        <div class="field"><label>${esc(t.pgGrowth)}</label><input type="number" step="0.001" min="1" max="3" id="dcPgGrowth" value="${pg.xpGrowthFactor ?? 1.25}"></div>
        <div class="field"><label>${esc(t.pgPtsPerLvl)}</label><input type="number" step="1" min="0" max="5" id="dcPgPtsPerLvl" value="${pg.passivePointsPerLevel ?? 1}"></div>
        <div class="field"><label>${esc(t.pgLifePerLvl)}</label><input type="number" step="1" min="0" max="100" id="dcPgLifePerLvl" value="${pg.flatLifePerLevel ?? 0}"></div>
        <div class="field"><label>${esc(t.pgAttrPerLvl)}</label><input type="number" step="1" min="0" max="20" id="dcPgAttrPerLvl" value="${pg.allAttributesPerLevel ?? 0}"></div>
        <div class="field"><label>${esc(t.pgIiqPerLvl)}</label><input type="number" step="1" min="0" max="10" id="dcPgIiqPerLvl" value="${pg.iiqPctPerLevel ?? 0}"></div>
      </div>
      <div style="margin-top:10px">
        <label class="chk-label"><input type="checkbox" class="bs-toggle" id="dcPgAnnounce" ${pg.announceLevelUp !== false ? 'checked' : ''}><span>${esc(t.pgAnnounce)}</span></label>
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 8px;font-size:14.5px;color:var(--accent)">${esc(t.pgPreviewTitle)}</h3>
      <div style="overflow-x:auto">
        <table>
          <thead>
            <tr>
              <th>${esc(t.thPgLvl)}</th>
              <th>${esc(t.thPgReq)}</th>
              <th>${esc(t.thPgCum)}</th>
              <th>${esc(t.thPgPts)}</th>
            </tr>
          </thead>
          <tbody id="dcPgPreviewBody"></tbody>
        </table>
      </div>
    </div>
  `;

  // Wire dynamic quick preset buttons & Paragon live curve preview
  document.querySelectorAll('#dcPaneMonsters [data-dc-preset]').forEach(btn => {
    btn.onclick = () => {
      const pid = btn.dataset.dcPreset;
      const preset = (difficultyState.quickPresets || []).find(p => p.id === pid);
      if (!preset) return;
      difficultyState.config.monsters = structuredClone(preset.config.monsters);
      renderDifficultyAll('difficulty');
      studioNav.refresh('difficulty');
      toast(dcT().toastPresetLoaded(lang === 'en' ? preset.nameEn : preset.nameRu));
    };
  });

  ['dcPgMaxLvl', 'dcPgBaseXp', 'dcPgGrowth', 'dcPgPtsPerLvl'].forEach(id => {
    const el = $(id);
    if (el) el.oninput = renderParagonPreview;
  });
  document.querySelectorAll('[data-dc-range]').forEach(rng => {
    const id = rng.dataset.dcRange;
    const inp = $(id);
    const chip = document.querySelector(`[data-dc-reset="${id}"]`);
    const baseVal = Number(chip?.dataset.dcBase ?? 0);
    const syncChip = v => { if (chip) chip.classList.toggle('is-base', Math.abs(Number(v) - baseVal) < 1e-6); };
    rng.oninput = () => { if (inp) inp.value = rng.value; syncChip(rng.value); };
    if (inp) inp.oninput = () => { rng.value = inp.value; syncChip(inp.value); };
    if (chip) chip.onclick = () => {
      if (inp) inp.value = baseVal;
      rng.value = baseVal;
      syncChip(baseVal);
    };
  });
  for (const row of $('dcCatTableBody').rows) {
    const name = row.cells[0].querySelector('strong')?.textContent || row.cells[0].innerText.split('\n')[0];
    const headers = row.closest('table').tHead.rows[0].cells;
    row.querySelectorAll('input').forEach((input, index) =>
      input.setAttribute('aria-label', name + ' · ' + headers[index + 1].textContent));
  }
  for (const field of document.querySelectorAll('#panelDifficulty .field, #panelCampaign .field')) {
    const label = field.querySelector(':scope > label:not(.chk-label)');
    const control = field.querySelector('input[type=number], select');
    if (!label || !control?.id) continue;
    label.htmlFor = control.id;
  }
  $('dcKitavaMode').onchange = syncDifficultyHints;
  $('dcMonstersEnabled').onchange = syncDifficultyHints;
  $('dcCampEnabled').onchange = syncDifficultyHints;
  $('dcEnableMaster').onclick = () => {
    switchDifficultySubtab('monsters');
    const master = $('dcMonstersEnabled');
    if (!master.checked) master.click();
    master.focus({ preventScroll: true });
    master.scrollIntoView({ block: 'center' });
  };
  $('dcEnableCampMaster').onclick = () => {
    const master = $('dcCampEnabled');
    if (!master.checked) master.click();
    master.focus({ preventScroll: true });
  };
  syncDifficultyHints();
  renderParagonPreview();
}

function syncDifficultyHints() {
  if (!difficultyLoaded) return;
  $('dcMasterWarning').classList.toggle('hidden', $('dcMonstersEnabled').checked);
  const campWarn = $('dcCampMasterWarning');
  if (campWarn && $('dcCampEnabled')) campWarn.classList.toggle('hidden', $('dcCampEnabled').checked);
  const custom = $('dcKitavaCustom');
  custom.disabled = $('dcKitavaMode').value !== 'custom';
  if (custom.disabled && !validNumbers([custom], false)) custom.value = difficultyState.config.campaign.kitavaCustomCompensationPct ?? 0;
  document.querySelectorAll('[data-dc-range]').forEach(range => {
    const input = $(range.dataset.dcRange);
    const chip = document.querySelector(`[data-dc-reset="${input.id}"]`);
    if (chip) chip.classList.toggle('is-base', input.valueAsNumber === Number(chip.dataset.dcBase));
    range.setAttribute('aria-label', input.closest('.field').querySelector('label').textContent);
  });
}

function renderParagonPreview() {
  const tbody = $('dcPgPreviewBody');
  if (!tbody) return;
  const fields = ['dcPgMaxLvl', 'dcPgBaseXp', 'dcPgGrowth', 'dcPgPtsPerLvl'].map(id => $(id));
  if (!validNumbers(fields, false)) return;
  const [maxLvl, baseXp, growth, ptsPer] = fields.map(el => el.valueAsNumber);

  let cum = 0;
  let rows = '';
  for (let lvl = 101; lvl <= maxLvl; lvl++) {
    const idx = lvl - 101;
    const raw = baseXp * Math.pow(growth, idx);
    const req = raw % 1 === .5 ? Math.round(raw / 2) * 2 : Math.round(raw);
    cum += req;
    const totalPts = (lvl - 100) * ptsPer;
    rows += `<tr>
      <td><strong>100 (+${lvl - 100}) = ${lvl}</strong></td>
      <td>${esc(dcFormatXp(req))}</td>
      <td style="color:var(--muted)">${esc(dcFormatXp(cum))}</td>
      <td style="color:var(--ok)">+${totalPts}</td>
    </tr>`;
  }
  tbody.innerHTML = rows || `<tr><td colspan="4" style="color:var(--muted);text-align:center">—</td></tr>`;
}

function collectDifficultyForm() {
  const num = id => $(id).valueAsNumber;
  const optNum = id => $(id).value === '' ? null : num(id);

  const profiles = {};
  document.querySelectorAll('#dcCatTableBody tr[data-dc-cat]').forEach(tr => {
    const key = tr.dataset.dcCat;
    profiles[key] = {
      hpPct: tr.querySelector('.dc-cat-hp').valueAsNumber,
      damagePct: tr.querySelector('.dc-cat-dmg').valueAsNumber,
      attackCastSpeedPct: tr.querySelector('.dc-cat-atkspd').valueAsNumber,
      moveSpeedPct: tr.querySelector('.dc-cat-ms').valueAsNumber,
      allEleResPct: tr.querySelector('.dc-cat-eleres').valueAsNumber,
      chaosResPct: tr.querySelector('.dc-cat-chaosres').valueAsNumber,
      critChancePct: tr.querySelector('.dc-cat-critc').valueAsNumber,
      critMultiPct: tr.querySelector('.dc-cat-critm').valueAsNumber,
    };
  });

  return {
    monsters: {
      enabled: !!$('dcMonstersEnabled')?.checked,
      globalHpMultiplier: num('dcGlobalHp'),
      globalDamageMultiplier: num('dcGlobalDmg'),
      globalSpeedPct: num('dcGlobalSpd'),
      profiles,
      density: {
        mapMagicExtraMods: num('dcMapMagicMods'),
        mapRareExtraMods: num('dcMapRareMods'),
        mapPackSizePlusPct: num('dcMapPackSize'),
        mapExtraNormalPacks: num('dcMapExtraNorm'),
        mapExtraMagicPacks: num('dcMapExtraMag'),
        mapExtraRarePacks: num('dcMapExtraRare'),
        packDensityMultiplier: num('dcPackDensMult'),
        packSizeMultiplier: num('dcPackSizeMult'),
        campaignMagicPackChancePct: optNum('dcCampMagPct'),
        campaignRarePackChancePct: optNum('dcCampRarePct'),
        mapMagicPackChancePct: optNum('dcMapMagPct'),
        mapRarePackChancePct: optNum('dcMapRarePct'),
      },
      privateLeague: {
        enabled: !!$('dcPlEnabled')?.checked,
        monsterHpPlusPct: num('dcPlHp'),
        monsterDamagePlusPct: num('dcPlDmg'),
        monsterSpeedPlusPct: num('dcPlSpd'),
        physAsExtraFirePct: num('dcPlFire'),
        physAsExtraColdPct: num('dcPlCold'),
        physAsExtraLightningPct: num('dcPlLight'),
        physAsExtraChaosPct: num('dcPlChaos'),
        monsterCritChancePct: num('dcPlCritC'),
        monsterCritMultiPct: num('dcPlCritM'),
        mapExtraProjectiles: num('dcPlProj'),
        playerAllEleResPenaltyPct: num('dcPlElePen'),
        playerChaosResPenaltyPct: num('dcPlChaosPen'),
        playerDamageTakenPlusPct: num('dcPlDmgTaken'),
        playerRecoveryRateMinusPct: num('dcPlRecMinus'),
        showInMapOverlay: !!$('dcPlShowOverlay')?.checked,
      },
    },
    campaign: {
      enabled: !!$('dcCampEnabled')?.checked,
      actsXpMultiplier: num('dcActsXp'),
      actsLootQuantityMultiplier: num('dcActsIiq'),
      actsLootRarityMultiplier: num('dcActsIir'),
      kitavaPenaltyMode: $('dcKitavaMode')?.value || 'vanilla',
      kitavaCustomCompensationPct: num('dcKitavaCustom'),
      deathPenaltyActsPct: optNum('dcDeathActs'),
      deathPenaltyMapsPct: optNum('dcDeathMaps'),
      campaignChestDensityMultiplier: num('dcChestDens'),
      disableCampaignDoors: !!$('dcNoDoors')?.checked,
      disableDropLevelPenalty: !!$('dcNoDropPen')?.checked,
      campaignCardChancePct: optNum('dcCampCardPct'),
      campaignMapDropMultiplier: num('dcCampMapMult'),
      autoUnlockCampaignWaypoints: !!$('dcAutoWp')?.checked,
      newCharacterStartingLevel: num('dcStartLvl'),
      newCharacterBonusRefundPoints: num('dcStartRefund'),
      bonusPassivesPerQuest: num('dcBonusPerQuest'),
      flatBonusPassives: num('dcFlatPassives'),
      flatBonusRefundPoints: num('dcFlatRefund'),
      flatBonusAtlasPoints: num('dcFlatAtlas'),
      atlasObjectiveBonusPct: num('dcAtlasObjPct'),
    },
    paragon: {
      enabled: !!$('dcPgEnabled')?.checked,
      maxLevel: num('dcPgMaxLvl'),
      baseXpFor101: num('dcPgBaseXp'),
      xpGrowthFactor: num('dcPgGrowth'),
      passivePointsPerLevel: num('dcPgPtsPerLvl'),
      flatLifePerLevel: num('dcPgLifePerLvl'),
      allAttributesPerLevel: num('dcPgAttrPerLvl'),
      iiqPctPerLevel: num('dcPgIiqPerLvl'),
      announceLevelUp: !!$('dcPgAnnounce')?.checked,
    },
  };
}

function difficultyPayload(scope) {
  const { monsters, campaign, paragon } = collectDifficultyForm();
  return scope === 'difficulty' ? { monsters } : { campaign, paragon };
}

async function saveDifficulty(scope, reset = false) {
  if (!difficultyLoaded || !difficultyState.scopedSave) {
    toast(lang === 'ru' ? 'Для раздельного сохранения обновите сервер.' : 'Reload the server to save sections separately.');
    return;
  }
  const campaign = scope === 'campaign';
  const root = $(campaign ? 'panelCampaign' : 'panelDifficulty');
  if (root.inert) return;
  const optional = new Set(['dcCampMagPct', 'dcCampRarePct', 'dcMapMagPct', 'dcMapRarePct', 'dcDeathActs', 'dcDeathMaps', 'dcCampCardPct']);
  if (reset) {
    if (!(await bsConfirm(campaign ? (lang === 'ru' ? 'Вернуть стандартные настройки прогрессии и сверх-уровней?' : 'Restore campaign and Paragon defaults?') : dcT().confirmReset))) return;
  } else if (!validNumbers(root.querySelectorAll('input[type="number"]'), true, el => optional.has(el.id))) return;
  root.inert = true;
  try {
    const path = '/api/difficulty/' + (reset ? 'reset' : 'save') + '?scope=' + scope;
    const r = await apiRequest(path, {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: reset ? undefined : JSON.stringify(difficultyPayload(scope))
    });
    if (!r.ok) return;
    acceptDifficulty(r.data.state, scope);
    toast(reset ? dcT().toastReset : dcT().toastSaved);
  } finally {
    root.inert = false;
  }
}

function wireDifficultyEvents() {
  const panes = { monsters: 'dcPaneMonsters', private_league: 'dcPanePrivate', campaign: 'dcPaneCampaign', paragon: 'dcPaneParagon' };
  document.querySelectorAll('#panelDifficulty .bs-subtab, #panelCampaign .bs-subtab').forEach(btn => {
    btn.setAttribute('aria-controls', panes[btn.dataset.sub]);
    btn.onclick = () => switchDifficultySubtab(btn.dataset.sub);
  });
  switchDifficultySubtab('monsters', false);
  switchDifficultySubtab('campaign', false);
  for (const suffix of ['Difficulty', 'Campaign']) {
    const scope = suffix.toLowerCase();
    $('btnSave' + suffix).onclick = () => saveDifficulty(scope);
    $('btnReset' + suffix).onclick = () => saveDifficulty(scope, true);
    studioNav.register(scope, {
      save: () => saveDifficulty(scope),
      discard: () => loadDifficulty(scope)
    });
  }
}
