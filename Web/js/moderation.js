// ===== SUBTAB: PLAYERS & MODERATION (Admin 7075 only) =====
const MOD_I18N = {
  ru: {
    subConsole: 'Консоль',
    subModeration: 'Игроки и модерация',
    subTitle: 'Управление игроками и модерация',
    subDesc: 'Кик, бан по аккаунту/IP, мут и шадоу-мут, тихий шадоу-бан, персональные баффы и безопасное удаление персонажей. Изменения изолированы от патчноутов и портала 7076.',
    refresh: 'Обновить',
    searchPh: 'Поиск по аккаунту, персонажу или IP…',
    filterAll: 'Все',
    filterOnline: 'Онлайн',
    filterSanctioned: 'Санкции',
    kpiOnline: 'Онлайн',
    kpiAccounts: 'Аккаунты',
    kpiSanctions: 'Санкции',
    manualTargetLabel: 'Ручной выбор аккаунта или IP',
    manualTargetPh: 'Имя аккаунта или IPv4…',
    manualTargetBtn: 'Выбрать',
    noAccounts: 'Игроки или аккаунты не найдены. Вы можете ввести аккаунт или IP вручную выше.',
    selectPrompt: 'Выберите аккаунт слева или укажите цель вручную, чтобы открыть инструменты модерации.',
    statusOnline: 'Онлайн',
    statusOffline: 'Оффлайн',
    badgeBan: 'БАН',
    badgeMute: 'МУТ',
    badgeShadowMute: 'ШАДОУ-МУТ',
    badgeShadowBan: 'ШАДОУ-БАН',
    badgeBuffs: 'БАФФЫ',
    charsHeading: 'Персонажи аккаунта',
    noChars: 'Нет сохранённых персонажей',
    activeSanctions: 'Активные санкции',
    noSanctions: 'Активных санкций нет',
    permanent: 'Перманентно',
    until: 'до',
    kickTitle: 'Кик онлайн-игрока',
    kickChar: 'Персонаж',
    kickReason: 'Причина кика',
    kickReasonPh: 'Причина, которую увидит игрок…',
    kickLogout: 'Разлогинить на экран входа (Auth logout)',
    kickBtn: 'Кикнуть',
    kickNoOnline: 'У выбранного аккаунта нет персонажей онлайн.',
    banTitle: 'Бан аккаунта / IP',
    banAccount: 'Аккаунт',
    banIp: 'IP-адрес (нормализуется в IPv4)',
    banIpPh: 'Напр. 192.168.1.50 (необязательно)',
    banDuration: 'Срок (мин., 0 = перманентно)',
    banReason: 'Причина бана',
    banReasonPh: 'Нарушение правил сервера…',
    banBtn: 'Забанить',
    unbanBtn: 'Разбанить',
    activeBansList: 'Активные баны сервера',
    noActiveBans: 'Активных банов нет',
    dur15m: '15 мин',
    dur1h: '1 ч',
    dur24h: '24 ч',
    dur7d: '7 д',
    durPerm: 'Перм.',
    muteTitle: 'Мут и шадоу-мут чата',
    muteMode: 'Режим',
    muteHard: 'Жёсткий мут (блокировка с уведомлением)',
    muteShadow: 'Шадоу-мут (эхо только отправителю)',
    muteDuration: 'Срок (мин., 0 = перманентно)',
    muteReason: 'Причина мута',
    muteReasonPh: 'Спам / флуд / оскорбления…',
    muteApply: 'Выдать мут',
    muteClear: 'Снять мут',
    shadowTitle: 'Шадоу-бан аккаунта',
    shadowDesc: 'Тихий срез лута, золота и опыта без отображения в окне статов клиента, плюс скрытие со всех публичных разделов портала 7076.',
    shadowQty: 'Множитель количества лута',
    shadowRar: 'Множитель редкости лута',
    shadowGold: 'Множитель золота',
    shadowXp: 'Множитель опыта',
    shadowNoUniq: 'Подавлять выпадение уников',
    shadowHidePortal: 'Скрывать с гостевого портала 7076',
    shadowDuration: 'Срок (мин., 0 = перманентно)',
    shadowReason: 'Внутренняя заметка',
    shadowReasonPh: 'Причина шадоу-бана…',
    shadowApply: 'Применить шадоу-бан',
    shadowClear: 'Снять шадоу-бан',
    buffsTitle: 'Персональные баффы / дебаффы',
    buffsDesc: 'Применяются на лету без релога через PlayerStatSources (пересчитывает Life/Mana/ES) + множители XP и дропа.',
    buffXp: 'Множитель XP',
    buffQty: 'Множитель IIQ дропа',
    buffRar: 'Множитель IIR дропа',
    buffNote: 'Заметка',
    buffNotePh: 'Например: бонус ивента или штраф…',
    buffPresets: 'Быстрые пресеты статов',
    buffStatsList: 'Модификаторы характеристик',
    buffAddStat: '+ Добавить стат',
    buffCustomId: 'Произвольный Stat ID',
    buffValue: 'Значение',
    buffRemove: 'Удалить',
    buffSave: 'Сохранить и применить живо',
    buffClear: 'Сбросить баффы',
    delTitle: 'Безопасное удаление персонажа',
    delWarn: 'Перед удалением персонаж будет кикнут (если онлайн), а его полный JSON-бэкап сохранится в data/mods/balance-studio-backups/deleted-characters/.',
    delChar: 'Персонаж для удаления',
    delConfirmLabel: 'Введите точное имя персонажа для подтверждения',
    delConfirmPh: 'Повторите имя персонажа…',
    delBtn: 'Удалить персонажа',
    delBackups: 'Последние бэкапы удалённых персонажей',
    delNoBackups: 'Бэкапов пока нет',
    auditTitle: 'Журнал модерации (последние 200 действий)',
    auditEmpty: 'Записей модерации пока нет.',
    auditTime: 'Время (UTC)',
    auditAction: 'Действие',
    auditTarget: 'Цель',
    auditDetails: 'Подробности',
    errLoad: 'Не удалось загрузить данные модерации',
    errNeedTarget: 'Укажите аккаунт или IP',
    errNeedAccount: 'Сначала выберите аккаунт',
    errNeedChar: 'Выберите персонажа',
    errConfirmMismatch: 'Имя подтверждения не совпадает с выбранным персонажем',
    toastKicked: 'Игрок отключён от сервера',
    toastBanned: 'Бан применён',
    toastUnbanned: 'Бан снят',
    toastMuted: 'Мут применён',
    toastUnmuted: 'Мут снят',
    toastShadowApplied: 'Шадоу-бан применён',
    toastShadowRemoved: 'Шадоу-бан снят',
    toastBuffsSaved: 'Персональные баффы применены',
    toastBuffsCleared: 'Персональные баффы сброшены',
    toastCharDeleted: 'Персонаж удалён, бэкап сохранён',
    actLabels: {
      kick: 'Кик',
      ban: 'Бан',
      unban: 'Разбан',
      mute: 'Мут',
      shadow_mute: 'Шадоу-мут',
      unmute: 'Снятие мута',
      shadow_ban: 'Шадоу-бан',
      shadow_unban: 'Снятие шадоу-бана',
      buff_save: 'Баффы сохранены',
      buff_clear: 'Баффы сброшены',
      delete_character: 'Удаление персонажа',
    },
  },
  en: {
    subConsole: 'Console',
    subModeration: 'Players & Moderation',
    subTitle: 'Players & Moderation',
    subDesc: 'Kick, account/IP bans, hard & shadow mutes, silent shadow-bans, live personal buffs, and safe character deletion. Strictly isolated from Patch Notes and guest portal 7076.',
    refresh: 'Refresh',
    searchPh: 'Search by account, character, or IP…',
    filterAll: 'All',
    filterOnline: 'Online',
    filterSanctioned: 'Sanctioned',
    kpiOnline: 'Online',
    kpiAccounts: 'Accounts',
    kpiSanctions: 'Sanctions',
    manualTargetLabel: 'Direct account or IP target',
    manualTargetPh: 'Account name or IPv4…',
    manualTargetBtn: 'Select',
    noAccounts: 'No players or accounts found. You can enter an account name or IP manually above.',
    selectPrompt: 'Select an account on the left or enter a target manually to manage moderation actions.',
    statusOnline: 'Online',
    statusOffline: 'Offline',
    badgeBan: 'BAN',
    badgeMute: 'MUTE',
    badgeShadowMute: 'SHADOW MUTE',
    badgeShadowBan: 'SHADOW BAN',
    badgeBuffs: 'BUFFS',
    charsHeading: 'Account Characters',
    noChars: 'No saved characters',
    activeSanctions: 'Active Sanctions',
    noSanctions: 'No active sanctions',
    permanent: 'Permanent',
    until: 'until',
    kickTitle: 'Kick Online Player',
    kickChar: 'Character',
    kickReason: 'Kick reason',
    kickReasonPh: 'Reason displayed to the player…',
    kickLogout: 'Logout to Login Screen (Auth logout)',
    kickBtn: 'Kick',
    kickNoOnline: 'Selected account has no characters currently online.',
    banTitle: 'Account / IP Ban',
    banAccount: 'Account',
    banIp: 'IP Address (normalized to IPv4)',
    banIpPh: 'e.g. 192.168.1.50 (optional)',
    banDuration: 'Duration (min, 0 = permanent)',
    banReason: 'Ban reason',
    banReasonPh: 'Server rule violation…',
    banBtn: 'Ban',
    unbanBtn: 'Unban',
    activeBansList: 'Active Server Bans',
    noActiveBans: 'No active bans',
    dur15m: '15m',
    dur1h: '1h',
    dur24h: '24h',
    dur7d: '7d',
    durPerm: 'Perm',
    muteTitle: 'Chat Mute & Shadow-Mute',
    muteMode: 'Mode',
    muteHard: 'Hard Mute (blocked with notice)',
    muteShadow: 'Shadow-Mute (echo to sender only)',
    muteDuration: 'Duration (min, 0 = permanent)',
    muteReason: 'Mute reason',
    muteReasonPh: 'Spam / flood / abuse…',
    muteApply: 'Apply Mute',
    muteClear: 'Unmute',
    shadowTitle: 'Account Shadow-Ban',
    shadowDesc: 'Silent loot, gold, and XP reduction (hidden from client stats) plus automatic hiding across all public portal 7076 feeds.',
    shadowQty: 'Drop Quantity Mult',
    shadowRar: 'Drop Rarity Mult',
    shadowGold: 'Gold Mult',
    shadowXp: 'XP Mult',
    shadowNoUniq: 'Suppress unique drops',
    shadowHidePortal: 'Hide from guest portal 7076',
    shadowDuration: 'Duration (min, 0 = permanent)',
    shadowReason: 'Internal note',
    shadowReasonPh: 'Shadow-ban reason…',
    shadowApply: 'Apply Shadow-Ban',
    shadowClear: 'Remove Shadow-Ban',
    buffsTitle: 'Personal Buffs / Debuffs',
    buffsDesc: 'Applied live without relogging via PlayerStatSources (recalculates Life/Mana/ES) plus XP and drop multipliers.',
    buffXp: 'XP Multiplier',
    buffQty: 'Drop Quantity Mult',
    buffRar: 'Drop Rarity Mult',
    buffNote: 'Note',
    buffNotePh: 'e.g. event bonus or penalty…',
    buffPresets: 'Quick Stat Presets',
    buffStatsList: 'Stat Modifiers',
    buffAddStat: '+ Add Stat',
    buffCustomId: 'Custom Stat ID',
    buffValue: 'Value',
    buffRemove: 'Remove',
    buffSave: 'Save & Apply Live',
    buffClear: 'Clear Buffs',
    delTitle: 'Safe Character Deletion',
    delWarn: 'Before deletion the character is kicked (if online) and a full JSON backup is saved to data/mods/balance-studio-backups/deleted-characters/.',
    delChar: 'Character to delete',
    delConfirmLabel: 'Type exact character name to confirm',
    delConfirmPh: 'Repeat character name…',
    delBtn: 'Delete Character',
    delBackups: 'Recent Deleted Character Backups',
    delNoBackups: 'No backups yet',
    auditTitle: 'Moderation Audit Log (last 200 actions)',
    auditEmpty: 'No moderation actions recorded yet.',
    auditTime: 'Time (UTC)',
    auditAction: 'Action',
    auditTarget: 'Target',
    auditDetails: 'Details',
    errLoad: 'Failed to load moderation data',
    errNeedTarget: 'Enter an account or IP',
    errNeedAccount: 'Select an account first',
    errNeedChar: 'Select a character',
    errConfirmMismatch: 'Confirmation name does not match the selected character',
    toastKicked: 'Player disconnected from server',
    toastBanned: 'Ban applied',
    toastUnbanned: 'Ban removed',
    toastMuted: 'Mute applied',
    toastUnmuted: 'Mute removed',
    toastShadowApplied: 'Shadow-ban applied',
    toastShadowRemoved: 'Shadow-ban removed',
    toastBuffsSaved: 'Personal buffs applied',
    toastBuffsCleared: 'Personal buffs cleared',
    toastCharDeleted: 'Character deleted and backup saved',
    actLabels: {
      kick: 'Kick',
      ban: 'Ban',
      unban: 'Unban',
      mute: 'Mute',
      shadow_mute: 'Shadow-Mute',
      unmute: 'Unmute',
      shadow_ban: 'Shadow-Ban',
      shadow_unban: 'Shadow-Unban',
      buff_save: 'Buffs Saved',
      buff_clear: 'Buffs Cleared',
      delete_character: 'Delete Character',
    },
  },
};

(function initModerationModule() {
  let modData = null;
  let modLoaded = false;
  let modFilter = 'all';
  let modSelectedAccount = '';
  let modSelectedChar = '';
  let modBuffRows = [];
  let modLastBackupPath = '';
  let modLoadVersion = 0;

  const MT = () => MOD_I18N[lang] || MOD_I18N.en;

  function notify(msg, tone) {
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function fmtUtc(iso) {
    if (!iso) return '';
    return String(iso).replace('T', ' ').slice(0, 19);
  }

  function fmtExpiry(expiresUtc) {
    const t = MT();
    if (!expiresUtc) return t.permanent;
    return `${t.until} ${fmtUtc(expiresUtc)} UTC`;
  }

  function selectedAccountRecord() {
    if (!modData || !modSelectedAccount) return null;
    return (modData.accounts || []).find(a => a.account.toLowerCase() === modSelectedAccount.toLowerCase()) || null;
  }

  async function loadModeration(force) {
    const version = ++modLoadVersion;
    try {
      const r = await apiRequest('/api/moderation/overview', { cache: 'no-store' }, () => version === modLoadVersion);
      if (version !== modLoadVersion) return;
      if (!r.ok) throw new Error(r.message || MT().errLoad);
      applyOverviewData(r.data);
    } catch (e) {
      notify(`${MT().errLoad}: ${e.message}`, 'err');
    }
  }

  function applyOverviewData(data) {
    if (!data) return;
    modData = data;
    modLoaded = true;
    const accounts = data.accounts || [];
    if (modSelectedAccount) {
      const still = accounts.find(a => a.account.toLowerCase() === modSelectedAccount.toLowerCase());
      if (still) modSelectedAccount = still.account;
    } else if (accounts.length > 0) {
      modSelectedAccount = accounts[0].account;
    }
    syncFormFromSelected();
    renderModerationAll();
  }

  function syncFormFromSelected() {
    const acc = selectedAccountRecord();
    if (!acc) {
      modBuffRows = [];
      if ($('modBanAccount')) $('modBanAccount').value = modSelectedAccount || '';
      if ($('modBanIp')) $('modBanIp').value = '';
      if ($('modDelConfirm')) $('modDelConfirm').value = '';
      return;
    }

    const chars = acc.characters || [];
    if (!modSelectedChar || !chars.some(c => c.character.toLowerCase() === modSelectedChar.toLowerCase())) {
      modSelectedChar = (chars.find(c => c.online) || chars[0])?.character || '';
    }

    if ($('modBanAccount')) $('modBanAccount').value = acc.account;
    if ($('modBanIp')) $('modBanIp').value = acc.ip || '';
    if ($('modBanReason')) $('modBanReason').value = acc.activeBan?.reason || '';

    if ($('modMuteMode')) $('modMuteMode').value = acc.activeMute?.mode || 'hard';
    if ($('modMuteReason')) $('modMuteReason').value = acc.activeMute?.reason || '';

    const sb = acc.activeShadowBan;
    if ($('modShadowQty')) $('modShadowQty').value = sb ? sb.dropQuantityMult : 0.15;
    if ($('modShadowRar')) $('modShadowRar').value = sb ? sb.dropRarityMult : 0.15;
    if ($('modShadowGold')) $('modShadowGold').value = sb ? sb.goldMult : 0.15;
    if ($('modShadowXp')) $('modShadowXp').value = sb ? sb.xpMult : 0.25;
    if ($('modShadowNoUniq')) $('modShadowNoUniq').checked = sb ? !!sb.suppressUniqueDrops : true;
    if ($('modShadowHidePortal')) $('modShadowHidePortal').checked = sb ? !!sb.hideFromPublicPortal : true;
    if ($('modShadowReason')) $('modShadowReason').value = sb?.reason || '';

    const bf = acc.activeBuff;
    if ($('modBuffXp')) $('modBuffXp').value = bf ? bf.xpMult : 1;
    if ($('modBuffQty')) $('modBuffQty').value = bf ? bf.dropQuantityMult : 1;
    if ($('modBuffRar')) $('modBuffRar').value = bf ? bf.dropRarityMult : 1;
    if ($('modBuffNote')) $('modBuffNote').value = bf?.note || '';
    modBuffRows = (bf?.statMods || []).map(m => ({ statId: Number(m.statId) || 0, value: Number(m.value) || 0 }));

    if ($('modDelConfirm')) $('modDelConfirm').value = '';
  }

  function renderModerationAll() {
    renderKpis();
    renderAccountList();
    renderDetailPane();
    renderActiveBansList();
    renderAuditLog();
    renderDeletedBackups();
  }

  function renderKpis() {
    if (!modData) return;
    const accounts = modData.accounts || [];
    const sanctioned = accounts.filter(a => a.banned || a.muted || a.shadowMuted || a.shadowBanned || a.hasBuffs).length;
    if ($('modKpiOnlineVal')) $('modKpiOnlineVal').textContent = String(modData.onlineCount || 0);
    if ($('modKpiAccountsVal')) $('modKpiAccountsVal').textContent = String(accounts.length);
    if ($('modKpiSanctionsVal')) $('modKpiSanctionsVal').textContent = String(sanctioned);
  }

  function renderAccountList() {
    const listEl = $('modAccountList');
    if (!listEl) return;
    const t = MT();
    const accounts = (modData?.accounts || []).slice();
    const q = ($('modSearch')?.value || '').trim().toLowerCase();

    const filtered = accounts.filter(a => {
      if (modFilter === 'online' && !a.online) return false;
      if (modFilter === 'sanctioned' && !(a.banned || a.muted || a.shadowMuted || a.shadowBanned || a.hasBuffs)) return false;
      if (!q) return true;
      if (a.account.toLowerCase().includes(q)) return true;
      if ((a.ip || '').toLowerCase().includes(q)) return true;
      return (a.characters || []).some(c =>
        c.character.toLowerCase().includes(q) || (c.league || '').toLowerCase().includes(q));
    });

    if (!filtered.length) {
      listEl.innerHTML = `<div class="mod-empty">${esc(t.noAccounts)}</div>`;
      return;
    }

    listEl.innerHTML = filtered.map(a => {
      const sel = modSelectedAccount && a.account.toLowerCase() === modSelectedAccount.toLowerCase();
      const badges = [];
      if (a.banned) badges.push(`<span class="mod-badge danger">${esc(t.badgeBan)}</span>`);
      if (a.muted) badges.push(`<span class="mod-badge warn">${esc(t.badgeMute)}</span>`);
      if (a.shadowMuted) badges.push(`<span class="mod-badge warn">${esc(t.badgeShadowMute)}</span>`);
      if (a.shadowBanned) badges.push(`<span class="mod-badge shadow">${esc(t.badgeShadowBan)}</span>`);
      if (a.hasBuffs) badges.push(`<span class="mod-badge ok">${esc(t.badgeBuffs)}</span>`);
      const metaParts = [];
      if (a.activeCharacter) metaParts.push(`${a.activeCharacter} Lv.${a.activeLevel}`);
      if (a.activeLeague) metaParts.push(a.activeLeague);
      if (a.ip) metaParts.push(a.ip);
      return `<button type="button" class="mod-acc-row${sel ? ' active' : ''}" data-mod-acc="${esc(a.account)}">
        <div class="mod-acc-top">
          <span class="mod-dot${a.online ? ' on' : ''}" title="${esc(a.online ? t.statusOnline : t.statusOffline)}"></span>
          <span class="mod-acc-name">${esc(a.account)}</span>
          <span class="mod-acc-count">${(a.characters || []).length}</span>
        </div>
        ${metaParts.length ? `<div class="mod-acc-meta">${esc(metaParts.join(' · '))}</div>` : ''}
        ${badges.length ? `<div class="mod-badges">${badges.join('')}</div>` : ''}
      </button>`;
    }).join('');
  }

  function renderDetailPane() {
    const t = MT();
    const emptyEl = $('modDetailEmpty');
    const bodyEl = $('modDetailBody');
    if (!emptyEl || !bodyEl) return;

    const acc = selectedAccountRecord();
    const hasTarget = !!modSelectedAccount;
    emptyEl.classList.toggle('hidden', hasTarget);
    bodyEl.classList.toggle('hidden', !hasTarget);
    if (!hasTarget) return;

    const accName = acc ? acc.account : modSelectedAccount;
    const isOnline = acc ? !!acc.online : false;
    const ip = acc?.ip || '';
    $('modSelTitle').textContent = accName;
    $('modSelMeta').innerHTML = `<span class="mod-pill ${isOnline ? 'ok' : ''}">${esc(isOnline ? t.statusOnline : t.statusOffline)}</span>`
      + (ip ? `<span class="mod-pill mono">${esc(ip)}</span>` : '');

    // Characters strip
    const chars = acc?.characters || [];
    const charsEl = $('modCharChips');
    if (!chars.length) {
      charsEl.innerHTML = `<span class="mod-muted">${esc(t.noChars)}</span>`;
    } else {
      charsEl.innerHTML = chars.map(c => {
        const active = c.character.toLowerCase() === (modSelectedChar || '').toLowerCase();
        return `<button type="button" class="mod-char-chip${active ? ' active' : ''}${c.online ? ' online' : ''}" data-mod-char="${esc(c.character)}">
          <span class="mod-dot${c.online ? ' on' : ''}"></span>
          <strong>${esc(c.character)}</strong>
          <span>Lv.${c.level} ${esc(c.className)}</span>
          <span class="mod-muted">${esc(c.league)}</span>
        </button>`;
      }).join('');
    }

    // Active sanctions summary
    const sancEl = $('modActiveSanctions');
    const pills = [];
    if (acc?.activeBan) {
      pills.push(`<div class="mod-sanc-pill danger"><span><strong>${esc(t.badgeBan)}</strong> ${esc(fmtExpiry(acc.activeBan.expiresUtc))} — ${esc(acc.activeBan.reason)}</span><button type="button" class="btn sm" data-quick-unban="${esc(acc.activeBan.id)}">${esc(t.unbanBtn)}</button></div>`);
    }
    if (acc?.activeMute) {
      const lbl = acc.activeMute.mode === 'shadow' ? t.badgeShadowMute : t.badgeMute;
      pills.push(`<div class="mod-sanc-pill warn"><span><strong>${esc(lbl)}</strong> ${esc(fmtExpiry(acc.activeMute.expiresUtc))} — ${esc(acc.activeMute.reason)}</span><button type="button" class="btn sm" data-quick-unmute="${esc(acc.account)}">${esc(t.muteClear)}</button></div>`);
    }
    if (acc?.activeShadowBan) {
      const sb = acc.activeShadowBan;
      pills.push(`<div class="mod-sanc-pill shadow"><span><strong>${esc(t.badgeShadowBan)}</strong> ${esc(fmtExpiry(sb.expiresUtc))} · IIQ ${sb.dropQuantityMult}× · XP ${sb.xpMult}×</span><button type="button" class="btn sm" data-quick-unshadow="${esc(acc.account)}">${esc(t.shadowClear)}</button></div>`);
    }
    if (acc?.activeBuff) {
      const bf = acc.activeBuff;
      pills.push(`<div class="mod-sanc-pill ok"><span><strong>${esc(t.badgeBuffs)}</strong> ${bf.statMods.length} stats · XP ${bf.xpMult}× · IIQ ${bf.dropQuantityMult}×</span><button type="button" class="btn sm" data-quick-unbuff="${esc(acc.account)}">${esc(t.buffClear)}</button></div>`);
    }
    sancEl.innerHTML = pills.length ? pills.join('') : `<span class="mod-muted">${esc(t.noSanctions)}</span>`;

    // Kick online char select
    const onlineChars = chars.filter(c => c.online);
    const kickSel = $('modKickChar');
    if (onlineChars.length) {
      kickSel.innerHTML = onlineChars.map(c =>
        `<option value="${esc(c.character)}"${c.character === modSelectedChar ? ' selected' : ''}>${esc(c.character)} (Lv.${c.level} · ${esc(c.areaId || '-')})</option>`).join('');
      kickSel.disabled = false;
      $('btnModKick').disabled = false;
      $('modKickOfflineHint').classList.add('hidden');
    } else {
      kickSel.innerHTML = `<option value="">${esc(t.kickNoOnline)}</option>`;
      kickSel.disabled = true;
      $('btnModKick').disabled = true;
      $('modKickOfflineHint').textContent = t.kickNoOnline;
      $('modKickOfflineHint').classList.remove('hidden');
    }

    // Delete char select
    const delSel = $('modDelChar');
    if (chars.length) {
      delSel.innerHTML = chars.map(c =>
        `<option value="${esc(c.character)}"${c.character === modSelectedChar ? ' selected' : ''}>${esc(c.character)} (Lv.${c.level} · ${esc(c.league)})</option>`).join('');
      delSel.disabled = false;
    } else {
      delSel.innerHTML = `<option value="">${esc(t.noChars)}</option>`;
      delSel.disabled = true;
    }
    syncDeleteButton();

    // Backup notice
    const backupNotice = $('modDelBackupNotice');
    if (modLastBackupPath) {
      backupNotice.textContent = modLastBackupPath;
      backupNotice.classList.remove('hidden');
    } else {
      backupNotice.classList.add('hidden');
    }

    // Buff presets & rows
    renderBuffPresets();
    renderBuffRows();
  }

  function renderBuffPresets() {
    const el = $('modBuffPresetChips');
    if (!el) return;
    const presets = modData?.statPresets || [];
    el.innerHTML = presets.map(p =>
      `<button type="button" class="con-chip" data-buff-preset="${esc(p.id)}">${esc(lang === 'ru' ? p.labelRu : p.labelEn)}</button>`).join('');
  }

  function renderBuffRows() {
    const el = $('modBuffRows');
    if (!el) return;
    const t = MT();
    const catalog = modData?.statCatalog || [];
    if (!modBuffRows.length) {
      el.innerHTML = `<div class="mod-muted">${esc(t.buffStatsList)}: 0</div>`;
      return;
    }
    el.innerHTML = modBuffRows.map((row, idx) => {
      const options = [`<option value="0">${esc(t.buffCustomId)}</option>`]
        .concat(catalog.map(c => `<option value="${c.statId}"${Number(row.statId) === Number(c.statId) ? ' selected' : ''}>${esc(lang === 'ru' ? c.labelRu : c.labelEn)} (#${c.statId})</option>`))
        .join('');
      return `<div class="mod-stat-row" data-stat-idx="${idx}">
        <select class="input-sm mod-stat-sel" data-stat-sel="${idx}">${options}</select>
        <input type="number" class="input-sm mod-stat-id" data-stat-id="${idx}" min="1" max="999999" step="1" value="${row.statId || ''}" placeholder="Stat ID">
        <input type="number" class="input-sm mod-stat-val" data-stat-val="${idx}" min="-100000" max="100000" step="1" value="${row.value}" placeholder="${esc(t.buffValue)}">
        <button type="button" class="btn sm danger" data-stat-del="${idx}">${esc(t.buffRemove)}</button>
      </div>`;
    }).join('');
  }

  function renderActiveBansList() {
    const el = $('modActiveBansList');
    if (!el) return;
    const t = MT();
    const bans = modData?.bans || [];
    if (!bans.length) {
      el.innerHTML = `<div class="mod-muted">${esc(t.noActiveBans)}</div>`;
      return;
    }
    el.innerHTML = bans.map(b => {
      const target = [b.account, b.ip].filter(Boolean).join(' · ');
      return `<div class="mod-ban-row">
        <div class="mod-ban-info">
          <strong>${esc(target || b.id)}</strong>
          <span class="mod-muted">${esc(fmtExpiry(b.expiresUtc))}</span>
          <span class="mod-ban-reason">${esc(b.reason)}</span>
        </div>
        <button type="button" class="btn sm" data-quick-unban="${esc(b.id)}">${esc(t.unbanBtn)}</button>
      </div>`;
    }).join('');
  }

  function renderDeletedBackups() {
    const el = $('modDelBackupsList');
    if (!el) return;
    const t = MT();
    const backups = modData?.deletedBackups || [];
    if (!backups.length) {
      el.innerHTML = `<div class="mod-muted">${esc(t.delNoBackups)}</div>`;
      return;
    }
    el.innerHTML = backups.slice(0, 8).map(b =>
      `<div class="mod-backup-row"><span class="mono">${esc(b.fileName)}</span><span class="mod-muted">${esc(fmtUtc(b.modifiedUtc))}</span></div>`).join('');
  }

  function renderAuditLog() {
    const body = $('modAuditBody');
    if (!body) return;
    const t = MT();
    const entries = modData?.auditLog || [];
    if (!entries.length) {
      body.innerHTML = `<tr><td colspan="4" class="mod-muted">${esc(t.auditEmpty)}</td></tr>`;
      return;
    }
    body.innerHTML = entries.map(e => {
      const actLabel = t.actLabels[e.action] || e.action;
      return `<tr>
        <td class="mono">${esc(fmtUtc(e.timestampUtc))}</td>
        <td><span class="mod-badge">${esc(actLabel)}</span></td>
        <td class="mono">${esc(e.target)}</td>
        <td>${esc(e.details)}</td>
      </tr>`;
    }).join('');
  }

  function syncDeleteButton() {
    const charName = $('modDelChar')?.value || '';
    const confirmVal = ($('modDelConfirm')?.value || '').trim();
    const btn = $('btnModDelChar');
    if (btn) btn.disabled = !charName || confirmVal !== charName;
  }

  async function postMod(url, payload, successMsg) {
    const r = await apiRequest(url, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload),
    });
    if (!r.ok) {
      notify(r.message || r.data?.error || MT().errLoad, 'err');
      return null;
    }
    if (r.data?.overview) applyOverviewData(r.data.overview);
    else await loadModeration(true);
    if (successMsg) notify(successMsg, 'ok');
    return r.data;
  }

  function readDuration(inputId) {
    const raw = parseInt($(inputId)?.value || '0', 10);
    return Number.isFinite(raw) && raw > 0 ? raw : null;
  }

  function wireDurationChips(containerId, inputId) {
    const box = $(containerId);
    if (!box) return;
    box.onclick = e => {
      const btn = e.target.closest('[data-dur]');
      if (!btn) return;
      const input = $(inputId);
      if (input) input.value = btn.dataset.dur;
    };
  }

  function wireModerationEvents() {
    if (!$('conPaneModeration')) return;

    $('btnModRefresh').onclick = () => loadModeration(true);
    $('modSearch').oninput = () => renderAccountList();

    for (const [id, mode] of [['modFilterAll', 'all'], ['modFilterOnline', 'online'], ['modFilterSanctioned', 'sanctioned']]) {
      $(id).onclick = () => {
        modFilter = mode;
        for (const [bid, bmode] of [['modFilterAll', 'all'], ['modFilterOnline', 'online'], ['modFilterSanctioned', 'sanctioned']]) {
          $(bid).classList.toggle('active', bmode === modFilter);
        }
        renderAccountList();
      };
    }

    $('btnModManualTarget').onclick = () => {
      const raw = ($('modManualTarget').value || '').trim();
      if (!raw) return notify(MT().errNeedTarget, 'warn');
      if (/^(?:\d{1,3}\.){3}\d{1,3}$|:/.test(raw)) {
        modSelectedAccount = modSelectedAccount || 'IP';
        syncFormFromSelected();
        renderDetailPane();
        $('modBanAccount').value = '';
        $('modBanIp').value = raw;
      } else {
        modSelectedAccount = raw;
        modSelectedChar = '';
        syncFormFromSelected();
        renderAccountList();
        renderDetailPane();
      }
    };

    $('modAccountList').onclick = e => {
      const row = e.target.closest('[data-mod-acc]');
      if (!row) return;
      modSelectedAccount = row.dataset.modAcc;
      modSelectedChar = '';
      modLastBackupPath = '';
      syncFormFromSelected();
      renderAccountList();
      renderDetailPane();
    };

    $('modCharChips').onclick = e => {
      const chip = e.target.closest('[data-mod-char]');
      if (!chip) return;
      modSelectedChar = chip.dataset.modChar;
      if ($('modDelConfirm')) $('modDelConfirm').value = '';
      renderDetailPane();
    };

    $('modActiveSanctions').onclick = async e => {
      const unban = e.target.closest('[data-quick-unban]');
      if (unban) { await postMod('/api/moderation/unban', { id: unban.dataset.quickUnban }, MT().toastUnbanned); return; }
      const unmute = e.target.closest('[data-quick-unmute]');
      if (unmute) { await postMod('/api/moderation/unmute', { account: unmute.dataset.quickUnmute }, MT().toastUnmuted); return; }
      const unshadow = e.target.closest('[data-quick-unshadow]');
      if (unshadow) { await postMod('/api/moderation/shadow-unban', { account: unshadow.dataset.quickUnshadow }, MT().toastShadowRemoved); return; }
      const unbuff = e.target.closest('[data-quick-unbuff]');
      if (unbuff) { await postMod('/api/moderation/buffs/clear', { account: unbuff.dataset.quickUnbuff }, MT().toastBuffsCleared); }
    };

    $('modActiveBansList').onclick = async e => {
      const unban = e.target.closest('[data-quick-unban]');
      if (unban) await postMod('/api/moderation/unban', { id: unban.dataset.quickUnban }, MT().toastUnbanned);
    };

    wireDurationChips('modBanDurChips', 'modBanDuration');
    wireDurationChips('modMuteDurChips', 'modMuteDuration');
    wireDurationChips('modShadowDurChips', 'modShadowDuration');

    // Kick
    $('btnModKick').onclick = async () => {
      const ch = $('modKickChar').value;
      if (!ch) return notify(MT().errNeedChar, 'warn');
      await postMod('/api/moderation/kick', {
        account: modSelectedAccount,
        character: ch,
        reason: $('modKickReason').value,
        logout: $('modKickLogout').checked,
      }, MT().toastKicked);
    };

    // Ban
    $('btnModBan').onclick = async () => {
      const account = ($('modBanAccount').value || '').trim();
      const ip = ($('modBanIp').value || '').trim();
      if (!account && !ip) return notify(MT().errNeedTarget, 'warn');
      await postMod('/api/moderation/ban', {
        account,
        ip,
        reason: $('modBanReason').value,
        durationMinutes: readDuration('modBanDuration'),
      }, MT().toastBanned);
    };

    // Mute
    $('btnModMute').onclick = async () => {
      if (!modSelectedAccount) return notify(MT().errNeedAccount, 'warn');
      await postMod('/api/moderation/mute', {
        account: modSelectedAccount,
        mode: $('modMuteMode').value,
        reason: $('modMuteReason').value,
        durationMinutes: readDuration('modMuteDuration'),
      }, MT().toastMuted);
    };
    $('btnModUnmute').onclick = async () => {
      if (!modSelectedAccount) return notify(MT().errNeedAccount, 'warn');
      await postMod('/api/moderation/unmute', { account: modSelectedAccount }, MT().toastUnmuted);
    };

    // Shadow-Ban
    $('btnModShadowApply').onclick = async () => {
      if (!modSelectedAccount) return notify(MT().errNeedAccount, 'warn');
      await postMod('/api/moderation/shadow-ban', {
        account: modSelectedAccount,
        dropQuantityMult: parseFloat($('modShadowQty').value),
        dropRarityMult: parseFloat($('modShadowRar').value),
        goldMult: parseFloat($('modShadowGold').value),
        xpMult: parseFloat($('modShadowXp').value),
        suppressUniqueDrops: $('modShadowNoUniq').checked,
        hideFromPublicPortal: $('modShadowHidePortal').checked,
        reason: $('modShadowReason').value,
        durationMinutes: readDuration('modShadowDuration'),
      }, MT().toastShadowApplied);
    };
    $('btnModShadowClear').onclick = async () => {
      if (!modSelectedAccount) return notify(MT().errNeedAccount, 'warn');
      await postMod('/api/moderation/shadow-unban', { account: modSelectedAccount }, MT().toastShadowRemoved);
    };

    // Personal Buffs
    $('modBuffPresetChips').onclick = e => {
      const btn = e.target.closest('[data-buff-preset]');
      if (!btn) return;
      const preset = (modData?.statPresets || []).find(p => p.id === btn.dataset.buffPreset);
      if (!preset) return;
      for (const m of preset.mods || []) {
        const existing = modBuffRows.find(r => Number(r.statId) === Number(m.statId));
        if (existing) existing.value = Number(existing.value) + Number(m.value);
        else modBuffRows.push({ statId: Number(m.statId), value: Number(m.value) });
      }
      renderBuffRows();
    };
    $('btnModBuffAddStat').onclick = () => {
      const first = (modData?.statCatalog || [])[0];
      modBuffRows.push({ statId: first ? first.statId : 180, value: first ? first.defaultValue : 20 });
      renderBuffRows();
    };
    $('modBuffRows').onchange = e => {
      const sel = e.target.closest('[data-stat-sel]');
      if (sel) {
        const idx = parseInt(sel.dataset.statSel, 10);
        const sid = parseInt(sel.value, 10) || 0;
        if (modBuffRows[idx] && sid > 0) {
          modBuffRows[idx].statId = sid;
          const cat = (modData?.statCatalog || []).find(c => Number(c.statId) === sid);
          if (cat && modBuffRows[idx].value === 0) modBuffRows[idx].value = cat.defaultValue;
          renderBuffRows();
        }
      }
    };
    $('modBuffRows').oninput = e => {
      const idIn = e.target.closest('[data-stat-id]');
      if (idIn) {
        const idx = parseInt(idIn.dataset.statId, 10);
        if (modBuffRows[idx]) modBuffRows[idx].statId = parseInt(idIn.value, 10) || 0;
      }
      const valIn = e.target.closest('[data-stat-val]');
      if (valIn) {
        const idx = parseInt(valIn.dataset.statVal, 10);
        if (modBuffRows[idx]) modBuffRows[idx].value = parseInt(valIn.value, 10) || 0;
      }
    };
    $('modBuffRows').onclick = e => {
      const del = e.target.closest('[data-stat-del]');
      if (!del) return;
      const idx = parseInt(del.dataset.statDel, 10);
      modBuffRows.splice(idx, 1);
      renderBuffRows();
    };
    $('btnModBuffSave').onclick = async () => {
      if (!modSelectedAccount) return notify(MT().errNeedAccount, 'warn');
      const statMods = modBuffRows.filter(r => r.statId > 0 && r.value !== 0);
      await postMod('/api/moderation/buffs/save', {
        account: modSelectedAccount,
        statMods,
        xpMult: parseFloat($('modBuffXp').value),
        dropQuantityMult: parseFloat($('modBuffQty').value),
        dropRarityMult: parseFloat($('modBuffRar').value),
        note: $('modBuffNote').value,
      }, MT().toastBuffsSaved);
    };
    $('btnModBuffClear').onclick = async () => {
      if (!modSelectedAccount) return notify(MT().errNeedAccount, 'warn');
      await postMod('/api/moderation/buffs/clear', { account: modSelectedAccount }, MT().toastBuffsCleared);
    };

    // Safe Character Deletion (custom in-UI exact-name confirmation, zero native confirm/prompt)
    $('modDelChar').onchange = () => {
      modSelectedChar = $('modDelChar').value;
      $('modDelConfirm').value = '';
      syncDeleteButton();
    };
    $('modDelConfirm').oninput = syncDeleteButton;
    $('btnModDelChar').onclick = async () => {
      const charName = $('modDelChar').value;
      const confirmName = ($('modDelConfirm').value || '').trim();
      if (!charName) return notify(MT().errNeedChar, 'warn');
      if (confirmName !== charName) return notify(MT().errConfirmMismatch, 'warn');
      const res = await postMod('/api/moderation/character/delete', {
        account: modSelectedAccount,
        character: charName,
        confirmName,
      }, MT().toastCharDeleted);
      if (res?.ok && res.backupPath) {
        modLastBackupPath = res.backupPath;
        $('modDelConfirm').value = '';
        renderDetailPane();
      }
    };
  }

  function applyLangModeration() {
    if (!$('conPaneModeration')) return;
    const t = MT();
    const set = (id, text) => { if ($(id)) $(id).textContent = text; };
    const setPh = (id, text) => { if ($(id)) $(id).placeholder = text; };

    set('conSubBtnConsole', t.subConsole);
    set('conSubBtnModeration', t.subModeration);
    set('btnModRefresh', t.refresh);
    setPh('modSearch', t.searchPh);
    set('modFilterAll', t.filterAll);
    set('modFilterOnline', t.filterOnline);
    set('modFilterSanctioned', t.filterSanctioned);
    set('lblModKpiOnline', t.kpiOnline);
    set('lblModKpiAccounts', t.kpiAccounts);
    set('lblModKpiSanctions', t.kpiSanctions);
    set('lblModManualTarget', t.manualTargetLabel);
    setPh('modManualTarget', t.manualTargetPh);
    set('btnModManualTarget', t.manualTargetBtn);
    set('modDetailEmpty', t.selectPrompt);
    set('lblModCharsHeading', t.charsHeading);
    set('lblModSanctionsHeading', t.activeSanctions);
    set('lblModKickTitle', t.kickTitle);
    set('lblModKickChar', t.kickChar);
    set('lblModKickReason', t.kickReason);
    setPh('modKickReason', t.kickReasonPh);
    set('lblModKickLogout', t.kickLogout);
    set('btnModKick', t.kickBtn);
    set('lblModBanTitle', t.banTitle);
    set('lblModBanAccount', t.banAccount);
    set('lblModBanIp', t.banIp);
    setPh('modBanIp', t.banIpPh);
    set('lblModBanDuration', t.banDuration);
    set('lblModBanReason', t.banReason);
    setPh('modBanReason', t.banReasonPh);
    set('btnModBan', t.banBtn);
    set('lblModActiveBans', t.activeBansList);
    set('lblModMuteTitle', t.muteTitle);
    set('lblModMuteMode', t.muteMode);
    set('optModMuteHard', t.muteHard);
    set('optModMuteShadow', t.muteShadow);
    set('lblModMuteDuration', t.muteDuration);
    set('lblModMuteReason', t.muteReason);
    setPh('modMuteReason', t.muteReasonPh);
    set('btnModMute', t.muteApply);
    set('btnModUnmute', t.muteClear);
    set('lblModShadowTitle', t.shadowTitle);
    set('lblModShadowDesc', t.shadowDesc);
    set('lblModShadowQty', t.shadowQty);
    set('lblModShadowRar', t.shadowRar);
    set('lblModShadowGold', t.shadowGold);
    set('lblModShadowXp', t.shadowXp);
    set('lblModShadowNoUniq', t.shadowNoUniq);
    set('lblModShadowHidePortal', t.shadowHidePortal);
    set('lblModShadowDuration', t.shadowDuration);
    set('lblModShadowReason', t.shadowReason);
    setPh('modShadowReason', t.shadowReasonPh);
    set('btnModShadowApply', t.shadowApply);
    set('btnModShadowClear', t.shadowClear);
    set('lblModBuffsTitle', t.buffsTitle);
    set('lblModBuffsDesc', t.buffsDesc);
    set('lblModBuffXp', t.buffXp);
    set('lblModBuffQty', t.buffQty);
    set('lblModBuffRar', t.buffRar);
    set('lblModBuffNote', t.buffNote);
    setPh('modBuffNote', t.buffNotePh);
    set('lblModBuffPresets', t.buffPresets);
    set('lblModBuffStats', t.buffStatsList);
    set('btnModBuffAddStat', t.buffAddStat);
    set('btnModBuffSave', t.buffSave);
    set('btnModBuffClear', t.buffClear);
    set('lblModDelTitle', t.delTitle);
    set('lblModDelWarn', t.delWarn);
    set('lblModDelChar', t.delChar);
    set('lblModDelConfirm', t.delConfirmLabel);
    setPh('modDelConfirm', t.delConfirmPh);
    set('btnModDelChar', t.delBtn);
    set('lblModDelBackups', t.delBackups);
    set('lblModAuditTitle', t.auditTitle);
    set('thModAuditTime', t.auditTime);
    set('thModAuditAction', t.auditAction);
    set('thModAuditTarget', t.auditTarget);
    set('thModAuditDetails', t.auditDetails);

    for (const boxId of ['modBanDurChips', 'modMuteDurChips', 'modShadowDurChips']) {
      const box = $(boxId);
      if (!box) continue;
      for (const b of box.querySelectorAll('[data-dur]')) {
        const d = b.dataset.dur;
        b.textContent = d === '15' ? t.dur15m : d === '60' ? t.dur1h : d === '1440' ? t.dur24h : d === '10080' ? t.dur7d : t.durPerm;
      }
    }

    if (modLoaded) renderModerationAll();
  }

  window.loadModeration = loadModeration;
  window.wireModerationEvents = wireModerationEvents;
  window.applyLangModeration = applyLangModeration;
})();
