let qolConvenienceLoaded = false;
let qolConvenienceState = null;
let qolConvenienceSaved = null;
let qolGemCapsDraft = {};
let qolLootSaved = { fullStackDrops: null, antiClutter: null, smartIdentify: null };

const QOL_GEM_CAP_PRESETS = [
  { name: 'Cast when Damage Taken Support', cap: 1 },
  { name: 'Cast when Damage Taken Support', cap: 5 },
  { name: 'Precision', cap: 1 },
  { name: 'Clarity', cap: 1 },
  { name: 'Vitality', cap: 1 },
  { name: 'Arcane Surge Support', cap: 1 },
];

const QOL_CONV_I18N = {
  ru: {
    ring3: 'Третий слот кольца для всех персонажей',
    rescue: 'Вернуть кольцо при отключении слота',
    ringHint: 'Порядок возврата — инвентарь, открытый рюкзак, личный тайник. Если места нет, освободите его и введите /bs_unequip_ring3.',
    counter: 'Счётчик убийств на картах',
    large: 'Большая панель счётчика',
    allowCounter: 'Разрешить /killcounter on|off',
    counterHint: "Панель личная. Команда меняет её для персонажа на картах и в их копиях Миража. Вид устройства в убежище сохраняется.",
    pageTitle: 'Качество жизни (QoL)',
    pageSub: 'Удобство игры, автофункции, полные стаки при дропе, очистка лута и умное опознавание.',
    quickJumpLbl: 'Быстрый переход:',
    jumpConv: 'Удобство и автофункции',
    jumpStacks: 'Полные стаки',
    jumpMerge: 'Очистка и слияние',
    jumpIdentify: 'Умное опознавание',
    jumpLimits: 'Лимиты персонажа и золото',
    relatedLbl: 'Связанные настройки:',
    jumpPets: 'Питомцы и автосбор ↗',
    title: 'Удобство и команды качества жизни',
    badgeOn: n => `${n} актив.`,
    badgeOff: 'Ванильно',
    save: 'Сохранить',
    reset: 'Сбросить',
    sub: 'Независимые постоянные переключатели (по умолчанию выключены) и быстрая справка по чат-командам.',
    swUnavailable: 'Фильтр работает, но сброс таймера Shroud Walker недоступен.',
    adSmashables: 'Доступны только ломаемые преграды.',
    algLabel: 'Автоповышение готовых камней',
    algHint: 'Автоматически повышает уровень сокетированных камней, когда хватает опыта, уровня и характеристик. Личные лимиты в игре (без прав GM): /bs_gemcap cwdt 5, /bs_gemcap <имя|#> stop|off, /bs_gemcap pause|resume. Уважает ПКМ-блок и автозащиту связок CWDT.',
    algCwdtLabel: 'Не повышать камни выше лимита связанного CWDT',
    algCwdtHint: 'Если активный камень слинкован с Cast when Damage Taken Support, автоповышение остановит его до превышения максимального требуемого уровня этого CWDT.',
    algDelayLabel: 'Задержка перед автоповышением (сек, 0–30)',
    algDelayHint: '0 — сразу. Задайте 3–10 сек, если хотите успевать нажать ПКМ по «+» вручную.',
    algCapsTitle: 'Серверные лимиты уровней по умолчанию (Гем → макс. уровень)',
    algCapsHint: 'Применяются заранее ко всем персонажам. Личный /bs_gemcap игрока всегда имеет приоритет.',
    algCapsNamePh: 'Имя камня (напр. Cast when Damage Taken Support)',
    algCapsLvlPh: 'Ур.',
    algCapsAdd: 'Добавить',
    algCapsEmpty: 'Серверных лимитов нет — все камни качаются до максимума (если нет /bs_gemcap или связки CWDT).',
    algCapsBadInput: 'Укажите название камня и максимальный уровень от 1 до 30.',
    a4Title: 'Исправления софтлоков кампании (Акт 4)',
    a4Hint: 'Отключаемые серверные фиксы для двух проблемных переходов 4-го акта (по умолчанию выключены). Не требуют прав GM и не ломают квестовые флаги.',
    a4GrandArenaLabel: 'The Grand Arena → Daresso (1_4_5_2)',
    a4GrandArenaHint: 'Убирает лишний квестовый гейт с дверей арен и входа к Daresso (AreaTransitionToggleableReverse), делая их сразу кликабельными.',
    a4AscentLabel: 'The Ascent → Oriath Portal (Акт 5, 1_4_7)',
    a4AscentHint: 'После активации рычага Resonator сразу переспавнивает кликабельный Oriath Portal в The Slave Pens (1_5_1) без перезахода в локацию.',
    mapTierLabel: 'Восстановить базовый дроп карт тиром выше (+1 / +2 без нодов Атласа)',
    mapTierHint: 'Фикс ядра LocalExile (e7fd7541c): при 0 нодов Атласа на тир и 0 Voidstones базовый дроп карт никогда не роллит выше текущего тира. Включение возвращает натуральный прогресс PoE на T1–T15: обыч. +0, магич./редк. 25% на +1, уник./босс 35% на +1 и 15% на +2 (не выше T16, без дублирования бонусов Voidstones).',
    cmdsTitle: 'Чат-команды',
    cmdGemCap: '/bs_gemcap [list|<гем|#> <макс|stop|off>|pause|resume] — лимиты уровня камней для каждого игрока (алиас /bs_gemlock, /bs_autolevel)',
    cmdRecipes: '/recipes_unlock [all] — рецепты верстака кампании (44) или все (130), на аккаунт + лигу',
    cmdShroud: '/shroud_walker [on|off] — переключить подавление украденного Shroud Walker',
    cmdDoors: '/auto_doors [on|off] — переключить автооткрытие обычных дверей кампании',
    cmdWpReset: '/waypoints_reset <1-10> — откатить вейпоинты и посещения до указанного акта',
    cmdQReset: '/quests_reset <0-10> — откатить квесты кампании после акта (0 = все; смените зону)',
    toastSaved: 'Настройки удобства сохранены.',
    toastAllSaved: 'Изменения QoL сохранены.',
    toastReset: 'Настройки удобства сброшены (ванильно).',
    toastErr: 'Не удалось сохранить настройки удобства.',
    confirmReset: 'Сбросить переключатели удобства к ванильным значениям (все ВЫКЛ)?',
  },
  en: {
    ring3: 'Third ring slot for every character',
    rescue: 'Return the ring when the slot is disabled',
    ringHint: 'Tries inventory, unlocked backpack, then personal stash. If full, make room and use /bs_unequip_ring3.',
    counter: 'Kill counter on maps',
    large: 'Large counter panel',
    allowCounter: 'Allow /killcounter on|off',
    counterHint: "The panel is per character. This command applies on maps and their Mirage copies. Your hideout device keeps its appearance.",
    pageTitle: 'Quality of Life (QoL)',
    pageSub: 'Gameplay convenience, automation, full stack drops, loot cleanup, and smart identification.',
    quickJumpLbl: 'Jump to:',
    jumpConv: 'Convenience & Auto',
    jumpStacks: 'Full Stacks',
    jumpMerge: 'Cleanup & Merging',
    jumpIdentify: 'Smart Identify',
    jumpLimits: 'Character limits and gold',
    relatedLbl: 'Related settings:',
    jumpPets: 'Pets & Auto-Pickup ↗',
    title: 'Convenience & QoL Commands',
    badgeOn: n => `${n} active`,
    badgeOff: 'Vanilla',
    save: 'Save',
    reset: 'Reset',
    sub: 'Independent persistent toggles (off by default) and quick reference for chat commands.',
    swUnavailable: 'Filtering is available, but the Shroud Walker timer cannot be reset.',
    adSmashables: 'Only breakable barriers are available.',
    algLabel: 'Auto-Level Ready Gems',
    algHint: 'Automatically levels up socketed gems once experience, character level, and attribute requirements are met. Personal in-game caps (no GM needed): /bs_gemcap cwdt 5, /bs_gemcap <name|#> stop|off, /bs_gemcap pause|resume. Respects right-click locks and CWDT link protection.',
    algCwdtLabel: 'Protect gems linked to CWDT from over-leveling',
    algCwdtHint: 'When an active gem is linked with Cast when Damage Taken Support, auto-leveling stops before its next level exceeds that CWDT requirement cap.',
    algDelayLabel: 'Delay before auto-leveling (sec, 0–30)',
    algDelayHint: '0 = instant. Set 3–10 sec if you want time to right-click "+" manually.',
    algCapsTitle: 'Default server gem level caps (Gem → max level)',
    algCapsHint: 'Applied proactively to all characters. A player’s personal /bs_gemcap always takes priority.',
    algCapsNamePh: 'Gem name (e.g. Cast when Damage Taken Support)',
    algCapsLvlPh: 'Lv.',
    algCapsAdd: 'Add',
    algCapsEmpty: 'No server default caps — gems level to max unless capped by /bs_gemcap or a linked CWDT.',
    algCapsBadInput: 'Enter a gem name and a max level between 1 and 30.',
    a4Title: 'Campaign softlock fixes (Act 4)',
    a4Hint: 'Optional server-side fixes for two Act 4 campaign transition softlocks (off by default). Requires no GM privileges and keeps quest flags intact.',
    a4GrandArenaLabel: 'The Grand Arena → Daresso (1_4_5_2)',
    a4GrandArenaHint: 'Removes the extra quest gate on AreaTransitionToggleableReverse doors so arena doors and the entrance to Daresso are clickable.',
    a4AscentLabel: 'The Ascent → Oriath Portal (Act 5, 1_4_7)',
    a4AscentHint: 'Live-respawns the clickable Oriath Portal to The Slave Pens (1_5_1) immediately after pulling the Resonator lever without re-entering the area.',
    mapTierLabel: 'Restore natural higher-tier map drops (+1 / +2 without Atlas nodes)',
    mapTierHint: 'Core LocalExile (e7fd7541c) fix: with 0 Atlas tier-upgrade nodes and 0 Voidstones, base map drops never roll above the current map tier. Enabling restores natural PoE progression on T1–T15: Normal +0, Magic/Rare 25% +1, Unique/Boss 35% +1 and 15% +2 (capped at T16, never double-upgrading Voidstones).',
    cmdsTitle: 'Chat Commands',
    cmdGemCap: '/bs_gemcap [list|<gem|#> <max|stop|off>|pause|resume] — per-character gem level caps for any player (aliases: /bs_gemlock, /bs_autolevel)',
    cmdRecipes: '/recipes_unlock [all] — unlock campaign bench recipes (44) or all (130), per account + league',
    cmdShroud: '/shroud_walker [on|off] — toggle stolen Shroud Walker suppression',
    cmdDoors: '/auto_doors [on|off] — toggle auto-opening ordinary campaign doors',
    cmdWpReset: '/waypoints_reset <1-10> — rollback campaign waypoints and visited areas through act',
    cmdQReset: '/quests_reset <0-10> — rollback campaign quests after act (0 = all; change zone)',
    toastSaved: 'Convenience settings saved.',
    toastAllSaved: 'QoL changes saved.',
    toastReset: 'Convenience settings reset to vanilla.',
    toastErr: 'Failed to save convenience settings.',
    confirmReset: 'Reset convenience toggles back to vanilla defaults (all OFF)?',
  },
};

function qolT() { return QOL_CONV_I18N[lang] || QOL_CONV_I18N.ru; }

const QOL_OPTIONS = [
  {
    title: ['Headhunter · фильтр свойств', 'Headhunter · modifier filter'],
    art: 'Art/2DItems/Belts/Headhunter',
    hint: [
      'Отмеченные свойства снимаются после убийства редкого монстра. Работает и с Inspired Learning. Команда в игре — /bs_hhfilter.',
      'Checked modifiers are removed after killing a rare monster. Also applies to Inspired Learning. In-game command — /bs_hhfilter.'
    ],
    fields: [
      { key: 'suppressShroudWalker', id: 'qolSuppressShroudWalker', label: ['Странник в тумане (Shroud Walker)', 'Shroud Walker'] },
      { key: 'suppressIcePrison', id: 'qolSuppressIcePrison', label: ['Ледяная тюрьма', 'Ice Prison'] },
      { key: 'suppressTemporalBubble', id: 'qolSuppressTemporalBubble', label: ['Пузырь времени', 'Temporal Bubble'] },
      { key: 'suppressEchoist', id: 'qolSuppressEchoist', label: ['Эхо', 'Echoist'] },
      { key: 'suppressManaSiphoner', id: 'qolSuppressManaSiphoner', label: ['Похититель маны', 'Mana Siphoner'] },
      { key: 'suppressMagmaBarrier', id: 'qolSuppressMagmaBarrier', label: ['Магмовый барьер', 'Magma Barrier'] },
      { key: 'suppressTrickster', id: 'qolSuppressTrickster', label: ['Плут', 'Trickster'] }
    ]
  }, {
    title: ['Внешний размер персонажа', 'Character size'],
    art: window.bsSprites.classArt({ className: 'Marauder' }),
    hint: [
      'При фиксированном размере персонаж всегда отображается в масштабе 100%. Иначе действует указанный предел. Радиусы умений и аур сохраняются.',
      'Fixed size always shows your character at 100%. Otherwise the cap applies. Skill and aura radii stay unchanged.'
    ],
    fields: [
      { key: 'characterSizeEnabled', id: 'qolCharacterSizeEnabled', label: ['Включить ограничение', 'Limit character size'] },
      { key: 'fixedVisualScale', id: 'qolFixedVisualScale', label: ['Фиксировать на 100%', 'Fixed at 100%'] },
      { key: 'maxVisualScalePct', id: 'qolMaxVisualScalePct', label: ['Предел, %', 'Size cap, %'], min: 100, max: 150, base: 100 }
    ]
  }, {
    title: ['Мини-карта и радар', 'Minimap and radar'],
    art: window.bsSprites.leagueArt('global_maps'),
    hint: [
      'Карта раскрывается при создании области вне городов и убежищ. Метки появляются у новых монстров и видны сквозь стены в пределах загрузки (около 240 клеток, 2–3 экрана). Особые значки сохраняются. Радиус видимости предметов не влияет на подбор.',
      'Reveals newly created areas outside towns and hideouts. New monsters appear through walls within streaming range (about 240 cells, 2–3 screens). Existing icons are preserved. Item visibility does not change pickup range.'
    ],
    fields: [
      { key: 'fullMapReveal', id: 'qolFullMapReveal', label: ['Раскрывать всю карту', 'Reveal full map'] },
      { key: 'groundItemViewMultiplier', id: 'qolGroundItemViewMultiplier', label: ['Видимость добычи, ×', 'Ground item view, ×'], min: 1, max: 4, step: 'any', base: 1 },
      { key: 'rareMonsterRadar', id: 'qolRareMonsterRadar', label: ['Редкие монстры', 'Rare monsters'] },
      { key: 'uniqueMonsterRadar', id: 'qolUniqueMonsterRadar', label: ['Уникальные и боссы', 'Uniques and bosses'] }
    ]
  }, {
    title: ['Автооткрытие и золото', 'Auto-open and gold'],
    art: window.bsSprites.leagueArt('strongbox'),
    hint: [
      'Вне городов и убежищ. На картах двери доступны только в Подземелье (Dungeon). Исключены квестовые сундуки, ларцы, сущности, взрывоопасные бочки, запертые и квестовые двери, арены боссов, Лабиринт, испытания, Кража и Вмешательство. Предел подбора золота — 1000 клеток.',
      'Outside towns and hideouts. Map doors are supported only in Dungeon. Skips quest chests, strongboxes, essences, explosive barrels, locked and quest doors, boss arenas, the Labyrinth, Trials, Heist and Incursion. Gold pickup is capped at 1,000 cells.'
    ],
    fields: [
      { key: 'autoOpenCampaignDoors', id: 'qolAutoOpenDoors', label: ['Двери в актах', 'Campaign doors'] },
      { key: 'autoOpenMapDoors', id: 'qolAutoOpenMapDoors', label: ['Двери на картах', 'Map doors'] },
      { key: 'autoOpenChests', id: 'qolAutoOpenChests', label: ['Обычные сундуки в актах', 'Regular campaign chests'] },
      { key: 'autoOpenBreakables', id: 'qolAutoOpenBreakables', label: ['Разбивать бочки', 'Break barrels'] },
      { key: 'autoOpenRadius', id: 'qolAutoOpenRadius', label: ['Автооткрытие, клеток', 'Auto-open, cells'], min: 10, max: 80, base: 30 },
      { key: 'goldPickupMultiplier', id: 'qolGoldPickupMultiplier', label: ['Подбор золота, ×', 'Gold pickup, ×'], min: 1, max: 10, step: 'any', base: 1 }
    ]
  }
];

function validQolConvenience() {
  const fields = document.querySelectorAll('#qolOptions input[type="number"], #qolAutoLevelDelay');
  return validNumbers(fields);
}

window.bsFeatures.register('namesmith', {
  view: 'qol', art: 'QuestItems/SkillBook', donor: 'namesmith',
  title: ['Namesmith · имена предметов и монстров', 'Namesmith · item and monster names'],
  help: [
    '/rename <имя> | random | clear работает с обычным редким предметом на курсоре. До 40 символов. Генераторы работают независимо. Шанс 0% отключает выдачу имён.',
    '/rename <name> | random | clear works on a regular rare item on the cursor. Up to 40 characters. The two generators work independently. A 0% chance disables generation.'
  ],
  fields: [
    ['allowItemRename', 'Разрешить /rename', 'Allow /rename'],
    ['nameRareItems', 'Имена редких предметов', 'Name rare items'],
    ['itemChancePct', 'Шанс для предмета, %', 'Item chance, %', 0, 100],
    ['nameRareMonsters', 'Имена редких монстров', 'Name rare monsters'],
    ['monsterChancePct', 'Шанс для монстра, %', 'Monster chance, %', 0, 100]
  ]
});

function collectQolConveniencePayload() {
  if (!$('qolSuppressShroudWalker')) {
    if (qolConvenienceSaved) return JSON.parse(JSON.stringify(qolConvenienceSaved));
    return {
      ...adminOptions.read(QOL_OPTIONS),
      unlockThirdRingSlot: false, autoRescueRing3OnDisable: true,
      universalMapKillCounter: false, largeMapKillCounter: false, allowKillCounterCommand: true,
      autoLevelGems: false,
      autoLevelProtectCwdtLinks: true,
      autoLevelDelaySeconds: 0,
      autoLevelDefaultCaps: {},
      fixAct4GrandArena: false,
      fixAct4AscentPortal: false,
      fixNaturalMapTierDrops: false,
    };
  }
  const delayRaw = $('qolAutoLevelDelay')?.valueAsNumber;
  const delaySec = Number.isFinite(delayRaw) ? Math.max(0, Math.min(30, Math.round(delayRaw))) : 0;
  return {
    ...adminOptions.read(QOL_OPTIONS),
    unlockThirdRingSlot: !!$('qolRing3')?.checked,
    autoRescueRing3OnDisable: $('qolRescueRing3')?.checked !== false,
    universalMapKillCounter: !!$('qolCounter')?.checked,
    largeMapKillCounter: !!$('qolCounterLarge')?.checked,
    allowKillCounterCommand: $('qolCounterCommand')?.checked !== false,
    autoLevelGems: !!($('qolAutoLevelGems')?.checked),
    autoLevelProtectCwdtLinks: $('qolAutoLevelProtectCwdt')?.checked !== false,
    autoLevelDelaySeconds: delaySec,
    autoLevelDefaultCaps: { ...qolGemCapsDraft },
    fixAct4GrandArena: !!($('qolFixAct4GrandArena')?.checked),
    fixAct4AscentPortal: !!($('qolFixAct4AscentPortal')?.checked),
    fixNaturalMapTierDrops: !!($('qolFixNaturalMapTierDrops')?.checked),
  };
}

function collectQolConfig() {
  return {
    convenience: collectQolConveniencePayload(),
    fullStackDrops: typeof collectFullStackConfig === 'function' ? collectFullStackConfig() : null,
    antiClutter: typeof collectAntiClutterConfig === 'function' ? collectAntiClutterConfig() : null,
    smartIdentify: typeof collectSmartIdentifyConfig === 'function' ? collectSmartIdentifyConfig() : null,
    limits: typeof readV14LimitsDraft === 'function' ? readV14LimitsDraft() : null,
  };
}

function qolSyncLootSaved(sectionKey, val) {
  if (!sectionKey) return;
  qolLootSaved[sectionKey] = val ? JSON.parse(JSON.stringify(val)) : null;
}

function qolSyncLootSectionsBaseline() {
  const fs = typeof collectFullStackConfig === 'function' ? collectFullStackConfig() : null;
  const ac = typeof collectAntiClutterConfig === 'function' ? collectAntiClutterConfig() : null;
  const si = typeof collectSmartIdentifyConfig === 'function' ? collectSmartIdentifyConfig() : null;
  qolLootSaved = {
    fullStackDrops: fs ? JSON.parse(JSON.stringify(fs)) : null,
    antiClutter: ac ? JSON.parse(JSON.stringify(ac)) : null,
    smartIdentify: si ? JSON.parse(JSON.stringify(si)) : null,
  };
  if (typeof studioNav?.patchBaseline === 'function') {
    studioNav.patchBaseline('qol', {
      fullStackDrops: qolLootSaved.fullStackDrops,
      antiClutter: qolLootSaved.antiClutter,
      smartIdentify: qolLootSaved.smartIdentify,
    });
  }
}

async function loadQolConvenience() {
  const acceptLoad = studioSaves.read('btnSaveQolConv');
  const r = await apiRequest('/api/qol/config', { cache: 'no-store' });
  if (!acceptLoad()) return false;
  if (!r || !r.ok) return;
  qolConvenienceState = r.data;
  qolGemCapsDraft = { ...((r.data && r.data.config && r.data.config.autoLevelDefaultCaps) || {}) };
  qolConvenienceLoaded = true;
  renderQolConvenience();
  qolConvenienceSaved = collectQolConveniencePayload();
  if (typeof studioNav?.patchBaseline === 'function') {
    studioNav.patchBaseline('qol', { convenience: qolConvenienceSaved });
  }
}

function renderQolGemCapsList() {
  const host = $('qolGemCapsList');
  if (!host) return;
  const t = qolT();
  const keys = Object.keys(qolGemCapsDraft);
  if (keys.length === 0) {
    host.innerHTML = `<span class="loot-danger-empty">${esc(t.algCapsEmpty)}</span>`;
    return;
  }
  host.innerHTML = keys.map(name => `
    <span class="danger-chip">
      <span>${esc(name)}</span>
      <strong class="loot-danger-val">≤ ${esc(qolGemCapsDraft[name])}</strong>
      <button type="button" data-del-gemcap="${esc(name)}" aria-label="Remove">×</button>
    </span>`).join('');
  host.querySelectorAll('[data-del-gemcap]').forEach(btn => {
    btn.onclick = () => {
      delete qolGemCapsDraft[btn.dataset.delGemcap];
      renderQolGemCapsList();
      renderQolGemCapPresets();
      if (typeof studioNav !== 'undefined') studioNav.refresh('qol');
    };
  });
}

function renderQolGemCapPresets() {
  const host = $('qolGemCapPresets');
  if (!host) return;
  host.innerHTML = QOL_GEM_CAP_PRESETS.map(p => {
    const active = Number(qolGemCapsDraft[p.name]) === p.cap;
    const shortName = p.name.replace(' Support', '');
    return `<button type="button" class="qchip ${active ? 'active' : ''}" data-preset-gem="${esc(p.name)}" data-preset-cap="${p.cap}">+ ${esc(shortName)} ≤ ${p.cap}</button>`;
  }).join('');
  host.querySelectorAll('[data-preset-gem]').forEach(btn => {
    btn.onclick = () => {
      const name = btn.dataset.presetGem;
      const cap = Number(btn.dataset.presetCap);
      if (Number(qolGemCapsDraft[name]) === cap) delete qolGemCapsDraft[name];
      else qolGemCapsDraft[name] = cap;
      renderQolGemCapsList();
      renderQolGemCapPresets();
      if (typeof studioNav !== 'undefined') studioNav.refresh('qol');
    };
  });
}

function renderQolConvenience() {
  const card = $('qolConvenienceCard');
  if (!card) return;
  const t = qolT();
  const cfg = (qolConvenienceState && qolConvenienceState.config) || {
    suppressShroudWalker: false,
    autoOpenCampaignDoors: false,
    unlockThirdRingSlot: false, autoRescueRing3OnDisable: true,
    universalMapKillCounter: false, largeMapKillCounter: false, allowKillCounterCommand: true,
    autoLevelGems: false,
    autoLevelProtectCwdtLinks: true,
    autoLevelDelaySeconds: 0,
    autoLevelDefaultCaps: {},
    fixAct4GrandArena: false,
    fixAct4AscentPortal: false,
    fixNaturalMapTierDrops: false,
  };
  const meta = (qolConvenienceState && qolConvenienceState.meta) || {};
  const activeCount = QOL_OPTIONS.flatMap(g => g.fields).filter(({ key, min }) =>
    min == null && key !== 'fixedVisualScale' && cfg[key]).length
    + Number(cfg.groundItemViewMultiplier > 1) + Number(cfg.goldPickupMultiplier > 1)
    + (cfg.unlockThirdRingSlot ? 1 : 0)
    + (cfg.universalMapKillCounter ? 1 : 0)
    + (cfg.autoLevelGems ? 1 : 0)
    + (cfg.fixAct4GrandArena ? 1 : 0)
    + (cfg.fixAct4AscentPortal ? 1 : 0)
    + (cfg.fixNaturalMapTierDrops ? 1 : 0);
  for (const [id, value, label] of [
    ['qolRing3', !!cfg.unlockThirdRingSlot, t.ring3],
    ['qolRescueRing3', cfg.autoRescueRing3OnDisable !== false, t.rescue],
    ['qolCounter', !!cfg.universalMapKillCounter, t.counter],
    ['qolCounterLarge', !!cfg.largeMapKillCounter, t.large],
    ['qolCounterCommand', cfg.allowKillCounterCommand !== false, t.allowCounter],
  ]) {
    const input = $(id), text = $(id + 'Label');
    if (input) input.checked = value;
    if (text) text.textContent = label;
  }
  if ($('qolRing3Hint')) $('qolRing3Hint').textContent = t.ringHint;
  if ($('qolCounterHint')) $('qolCounterHint').textContent = t.counterHint;
  const act4Any = !!(cfg.fixAct4GrandArena || cfg.fixAct4AscentPortal);
  const act4Both = !!(cfg.fixAct4GrandArena && cfg.fixAct4AscentPortal);
  const protectCwdt = cfg.autoLevelProtectCwdtLinks !== false;
  const delaySec = Number.isFinite(Number(cfg.autoLevelDelaySeconds))
    ? Math.max(0, Math.min(30, Math.round(Number(cfg.autoLevelDelaySeconds))))
    : 0;

  const badge = $('qolConvBadge');
  if (badge) {
    badge.textContent = activeCount > 0 ? t.badgeOn(activeCount) : t.badgeOff;
    badge.classList.toggle('is-modified', activeCount > 0);
  }
  const title = $('qolConvTitle');
  if (title) title.textContent = t.title;
  const sub = $('qolConvSub');
  if (sub) sub.textContent = t.sub;
  const btnSave = $('btnSaveQolConv');
  if (btnSave) btnSave.textContent = t.save;
  const btnReset = $('btnResetQolConv');
  if (btnReset) btnReset.textContent = t.reset;

  const body = $('qolConvBody');
  if (!body) return;

  adminOptions.draw($('qolOptions'), QOL_OPTIONS, cfg);
  if (meta.shroudWalkerAdapterAvailable === false)
    $('qolSuppressShroudWalker').closest('fieldset').append(bsUI.node('div', 'badge warn', t.swUnavailable));
  if (meta.autoDoorsMode === 'smashables_only')
    $('qolAutoOpenDoors').closest('fieldset').append(bsUI.node('div', 'badge warn', t.adSmashables));

  card.classList.toggle('is-modified', activeCount > 0);
  body.innerHTML = `
    <div style="display:flex;flex-direction:column;gap:10px;margin-bottom:12px">
      <div class="${cfg.autoLevelGems ? 'is-modified' : ''}" id="qolAutoLevelBox" style="padding:10px 12px;border:1px solid ${cfg.autoLevelGems ? 'var(--accent-border)' : 'var(--border)'};border-radius:var(--radius-sm, 6px);background:${cfg.autoLevelGems ? 'var(--accent-soft)' : 'var(--surface-0)'}">
        <label class="chk-label" style="margin:0;font-weight:600">
          <input type="checkbox" class="bs-toggle" id="qolAutoLevelGems" ${cfg.autoLevelGems ? 'checked' : ''}>
          <span>${esc(t.algLabel)}</span>
        </label>
        <div style="font-size:12px;color:var(--muted);margin:4px 0 8px 44px">${esc(t.algHint)}</div>
        <div id="qolAutoLevelSub" style="display:flex;flex-direction:column;gap:8px;margin-left:18px;padding-left:12px;border-left:2px solid var(--border-hi);opacity:${cfg.autoLevelGems ? '1' : '0.72'}">
          <div>
            <label class="chk-label" style="margin:0">
              <input type="checkbox" class="bs-toggle" id="qolAutoLevelProtectCwdt" ${protectCwdt ? 'checked' : ''}>
              <span>${esc(t.algCwdtLabel)}</span>
            </label>
            <div style="font-size:12px;color:var(--muted);margin:3px 0 0 44px">${esc(t.algCwdtHint)}</div>
          </div>
          <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap">
            <label for="qolAutoLevelDelay" style="font-size:12.5px;color:var(--text);margin:0">${esc(t.algDelayLabel)}</label>
            <input type="number" class="input-sm" id="qolAutoLevelDelay" min="0" max="30" step="1" value="${delaySec}" style="width:72px;text-align:center">
            <span style="font-size:11.5px;color:var(--muted)">${esc(t.algDelayHint)}</span>
          </div>
          <div style="display:flex;flex-direction:column;gap:6px;padding-top:4px;border-top:1px dashed var(--border)">
            <div style="font-size:12px;font-weight:600;color:var(--accent)">${esc(t.algCapsTitle)}</div>
            <div style="font-size:11.5px;color:var(--muted)">${esc(t.algCapsHint)}</div>
            <div id="qolGemCapPresets" class="chip-row" style="margin-top:0"></div>
            <div style="display:flex;gap:6px;flex-wrap:wrap;align-items:center">
              <input type="text" class="input-sm" id="qolGemCapName" placeholder="${esc(t.algCapsNamePh)}" style="flex:1 1 220px;min-width:160px">
              <input type="number" class="input-sm" id="qolGemCapMax" min="1" max="30" step="1" value="5" placeholder="${esc(t.algCapsLvlPh)}" style="width:68px;text-align:center" aria-label="${esc(t.algCapsLvlPh)}">
              <button type="button" class="btn sm" id="btnAddQolGemCap">${esc(t.algCapsAdd)}</button>
            </div>
            <div id="qolGemCapsList" class="danger-mod-list"></div>
          </div>
        </div>
      </div>
      <div class="${act4Any ? 'is-modified' : ''}" id="qolAct4SoftlockBox" style="padding:10px 12px;border:1px solid ${act4Any ? 'var(--accent-border)' : 'var(--border)'};border-radius:var(--radius-sm, 6px);background:${act4Any ? 'var(--accent-soft)' : 'var(--surface-0)'}">
        <label class="chk-label" style="margin:0;font-weight:600">
          <input type="checkbox" class="bs-toggle" id="qolFixAct4Softlocks" ${act4Any ? 'checked' : ''}>
          <span>${esc(t.a4Title)}</span>
        </label>
        <div style="font-size:12px;color:var(--muted);margin:4px 0 8px 44px">${esc(t.a4Hint)}</div>
        <div style="display:flex;flex-direction:column;gap:8px;margin-left:18px;padding-left:12px;border-left:2px solid var(--border-hi)">
          <div>
            <label class="chk-label" style="margin:0">
              <input type="checkbox" class="bs-toggle" id="qolFixAct4GrandArena" ${cfg.fixAct4GrandArena ? 'checked' : ''}>
              <span>${esc(t.a4GrandArenaLabel)}</span>
            </label>
            <div style="font-size:12px;color:var(--muted);margin:3px 0 0 44px">${esc(t.a4GrandArenaHint)}</div>
          </div>
          <div>
            <label class="chk-label" style="margin:0">
              <input type="checkbox" class="bs-toggle" id="qolFixAct4AscentPortal" ${cfg.fixAct4AscentPortal ? 'checked' : ''}>
              <span>${esc(t.a4AscentLabel)}</span>
            </label>
            <div style="font-size:12px;color:var(--muted);margin:3px 0 0 44px">${esc(t.a4AscentHint)}</div>
          </div>
        </div>
      </div>
      <div class="${cfg.fixNaturalMapTierDrops ? 'is-modified' : ''}" style="padding:8px 10px;border:1px solid ${cfg.fixNaturalMapTierDrops ? 'var(--accent-border)' : 'var(--border)'};border-radius:var(--radius-sm, 6px);background:${cfg.fixNaturalMapTierDrops ? 'var(--accent-soft)' : 'var(--surface-0)'}">
        <label class="chk-label" style="margin:0">
          <input type="checkbox" class="bs-toggle" id="qolFixNaturalMapTierDrops" ${cfg.fixNaturalMapTierDrops ? 'checked' : ''}>
          <span>${esc(t.mapTierLabel)}</span>
        </label>
        <div style="font-size:12px;color:var(--muted);margin:4px 0 0 28px">${esc(t.mapTierHint)}</div>
      </div>
    </div>
    <div style="font-size:12px;color:var(--muted);border-top:1px solid var(--border);padding-top:8px">
      <div style="font-weight:600;color:var(--text);margin-bottom:4px">${esc(t.cmdsTitle)}</div>
      <div style="display:flex;flex-direction:column;gap:3px;font-family:var(--mono, monospace)">
        <div>${esc(t.cmdGemCap)}</div>
        <div>${esc(t.cmdRecipes)}</div>
        <div>${esc(t.cmdShroud)}</div>
        <div>${esc(t.cmdDoors)}</div>
        <div>${esc(t.cmdWpReset)}</div>
        <div>${esc(t.cmdQReset)}</div>
      </div>
    </div>
  `;

  renderQolGemCapPresets();
  renderQolGemCapsList();

  const algToggle = $('qolAutoLevelGems');
  const algSub = $('qolAutoLevelSub');
  if (algToggle && algSub) {
    algToggle.onchange = () => {
      algSub.style.opacity = algToggle.checked ? '1' : '0.72';
    };
  }
  const addCap = () => {
    const name = String($('qolGemCapName')?.value || '').trim();
    const maxLvl = $('qolGemCapMax')?.valueAsNumber;
    if (!name || !Number.isInteger(maxLvl) || maxLvl < 1 || maxLvl > 30) {
      toast(qolT().algCapsBadInput, 'warn');
      return;
    }
    qolGemCapsDraft[name] = maxLvl;
    if ($('qolGemCapName')) $('qolGemCapName').value = '';
    renderQolGemCapsList();
    renderQolGemCapPresets();
    if (typeof studioNav !== 'undefined') studioNav.refresh('qol');
  };
  if ($('btnAddQolGemCap')) $('btnAddQolGemCap').onclick = addCap;
  ['qolGemCapName', 'qolGemCapMax'].forEach(id => {
    $(id)?.addEventListener('keydown', e => {
      if (e.key === 'Enter') addCap();
    });
  });

  const master = $('qolFixAct4Softlocks');
  const subGa = $('qolFixAct4GrandArena');
  const subAsc = $('qolFixAct4AscentPortal');
  const syncAct4Master = () => {
    if (!master || !subGa || !subAsc) return;
    master.checked = subGa.checked || subAsc.checked;
    master.indeterminate = subGa.checked !== subAsc.checked;
  };
  if (master) {
    master.indeterminate = act4Any && !act4Both;
    master.onchange = () => {
      const next = !!master.checked;
      master.indeterminate = false;
      if (subGa) subGa.checked = next;
      if (subAsc) subAsc.checked = next;
    };
  }
  if (subGa) subGa.onchange = syncAct4Master;
  if (subAsc) subAsc.onchange = syncAct4Master;
}

function applyLangQolConvenience() {
  const t = qolT();
  const set = (id, v) => { const el = $(id); if (el) el.textContent = v; };
  set('lblQolPageTitle', t.pageTitle);
  set('lblQolPageSub', t.pageSub);
  set('lblQolQuickJump', t.quickJumpLbl);
  set('btnJumpQolConv', t.jumpConv);
  set('btnJumpQolStacks', t.jumpStacks);
  set('btnJumpQolMerge', t.jumpMerge);
  set('btnJumpQolIdentify', t.jumpIdentify);
  set('btnJumpQolLimits', t.jumpLimits);
  if (typeof v14Deposit !== 'undefined') v14Deposit.localize();
  set('lblQolRelated', t.relatedLbl);
  set('btnQolJumpPets', t.jumpPets);
  renderQolConvenience();
}

function setQolConvenienceVisible() {}

function saveQolConvenience(opts = null) {
  return studioSaves.run('btnSaveQolConv', 'qolConvenienceCard', () => submitQolConvenience(opts));
}

async function submitQolConvenience(opts) {
  if (!validQolConvenience()) return false;
  const payload = collectQolConveniencePayload();
  const headers = { 'Content-Type': 'application/json' };
  if (opts?.skipRevision) headers['X-BS-Skip-Revision'] = '1';
  const r = await apiRequest('/api/qol/save', {
    method: 'POST',
    headers,
    body: JSON.stringify(payload),
  });
  if (!r || !r.ok) return false;
  qolConvenienceState = r.data;
  qolGemCapsDraft = { ...((r.data && r.data.config && r.data.config.autoLevelDefaultCaps) || {}) };
  qolConvenienceLoaded = true;
  renderQolConvenience();
  qolConvenienceSaved = collectQolConveniencePayload();
  if (typeof studioNav?.patchBaseline === 'function') {
    studioNav.patchBaseline('qol', { convenience: qolConvenienceSaved });
  }
  if (!opts?.silentToast) {
    if (typeof loadRevisions === 'function') loadRevisions();
    const rem = typeof studioNav?.dirtyCount === 'function' ? studioNav.dirtyCount('qol') : 0;
    const suffix = rem > 0 && typeof LTU === 'function' ? ` ${LTU().unsavedRemain(rem)}` : '';
    toast(qolT().toastSaved + suffix);
  }
  return true;
}

async function saveQolAll() {
  const dirtyTasks = [];
  if (qolConvenienceLoaded && (!qolConvenienceSaved || JSON.stringify(collectQolConveniencePayload()) !== JSON.stringify(qolConvenienceSaved))) {
    dirtyTasks.push({
      key: 'convenience',
      validate: validQolConvenience,
      run: opts => saveQolConvenience(opts),
    });
  }
  if (typeof lootLoaded !== 'undefined' && lootLoaded) {
    if (!qolLootSaved.fullStackDrops || JSON.stringify(collectFullStackConfig()) !== JSON.stringify(qolLootSaved.fullStackDrops)) {
      dirtyTasks.push({
        key: 'fullStackDrops',
        validate: () => typeof validNumbers !== 'function' || validNumbers($('lootFsGrid').querySelectorAll('input[type="number"]:not([hidden])')),
        run: opts => saveLootFullStackSection(opts),
      });
    }
    if (!qolLootSaved.antiClutter || JSON.stringify(collectAntiClutterConfig()) !== JSON.stringify(qolLootSaved.antiClutter)) {
      dirtyTasks.push({
        key: 'antiClutter',
        validate: () => typeof validNumbers !== 'function' || validNumbers($('lootAntiClutterCard').querySelectorAll('input[type="number"]')),
        run: opts => saveLootAntiClutterSection(opts),
      });
    }
    if (!qolLootSaved.smartIdentify || JSON.stringify(collectSmartIdentifyConfig()) !== JSON.stringify(qolLootSaved.smartIdentify)) {
      dirtyTasks.push({
        key: 'smartIdentify',
        validate: () => typeof validNumbers !== 'function' || validNumbers($('lootSiPanel').querySelectorAll('input[type="number"]')),
        run: opts => saveLootSmartIdSection(opts),
      });
    }
  }
  if (typeof isV14LimitsDirty === 'function' && isV14LimitsDirty()) {
    dirtyTasks.push({
      key: 'limits',
      validate: () => typeof validateV14LimitsDraft !== 'function' || validateV14LimitsDraft(true),
      run: opts => saveV14Limits(opts),
    });
  }
  if (dirtyTasks.length === 0) return true;
  for (const task of dirtyTasks) {
    if (!task.validate()) return false;
  }
  for (let i = 0; i < dirtyTasks.length; i++) {
    const ok = await dirtyTasks[i].run({
      skipRevision: i < dirtyTasks.length - 1,
      silentToast: dirtyTasks.length > 1,
    });
    if (!ok) return false;
  }
  if (dirtyTasks.length > 1) {
    if (typeof loadRevisions === 'function') loadRevisions();
    toast(qolT().toastAllSaved);
  }
  return true;
}

async function discardQolAll() {
  if (qolConvenienceLoaded && qolConvenienceState) {
    qolGemCapsDraft = { ...((qolConvenienceState.config && qolConvenienceState.config.autoLevelDefaultCaps) || {}) };
    renderQolConvenience();
    qolConvenienceSaved = collectQolConveniencePayload();
  }
  if (typeof lootLoaded !== 'undefined' && lootLoaded && typeof lootConfig !== 'undefined' && lootConfig && typeof fillLootQolInputs === 'function') {
    fillLootQolInputs(lootConfig);
    qolSyncLootSectionsBaseline();
  }
  if (typeof discardV14Limits === 'function') {
    discardV14Limits();
  }
  if (typeof studioNav !== 'undefined') studioNav.baseline('qol');
}

function wireQolConvenienceEvents() {
  const btnSave = $('btnSaveQolConv');
  if (btnSave) btnSave.onclick = () => saveQolConvenience();
  const btnReset = $('btnResetQolConv');
  if (btnReset) {
    btnReset.onclick = async () => {
      if (!(await bsConfirm(qolT().confirmReset))) return;
      const r = await apiRequest('/api/qol/reset', { method: 'POST' });
      if (!r || !r.ok) {
        toast(qolT().toastErr);
        return;
      }
      qolConvenienceState = r.data;
      qolGemCapsDraft = {};
      qolConvenienceLoaded = true;
      renderQolConvenience();
      qolConvenienceSaved = collectQolConveniencePayload();
      if (typeof studioNav?.patchBaseline === 'function') {
        studioNav.patchBaseline('qol', { convenience: qolConvenienceSaved });
      }
      if (typeof loadRevisions === 'function') loadRevisions();
      const rem = typeof studioNav?.dirtyCount === 'function' ? studioNav.dirtyCount('qol') : 0;
      const suffix = rem > 0 && typeof LTU === 'function' ? ` ${LTU().unsavedRemain(rem)}` : '';
      toast(qolT().toastReset + suffix);
    };
  }
  const btnPets = $('btnQolJumpPets');
  if (btnPets) {
    btnPets.onclick = () => {
      if (typeof switchTab === 'function') switchTab('cosmetics');
      if (typeof switchCosmSubtab === 'function') switchCosmSubtab('pets');
    };
  }
  if (typeof studioNav !== 'undefined') {
    studioNav.register('qol', { save: saveQolAll, discard: discardQolAll });
  }
}
