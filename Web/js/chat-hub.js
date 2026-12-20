let chatHubLoaded = false;
let chatHubState = null;

const CHAT_HUB_I18N = {
  ru: {
    title: 'Игровой чат (Global / Trade)',
    sub: 'Встроенный TCP-хаб чата (вкл/выкл на лету). Объединяет языковые комнаты, автоматически подключает игроков к каналам и сохраняет линки предметов.',
    badgeOff: 'Выкл.',
    badgeOn: port => `Активен · :${port}`,
    badgeErr: 'Ошибка',
    save: 'Сохранить',
    reset: 'Сбросить',
    refresh: 'Обновить',
    kpiStatus: 'Статус хаба',
    kpiStatusOff: 'Выключен',
    kpiStatusOn: 'Работает',
    kpiSessions: 'Сессии',
    kpiGlobalTrade: 'Global / Trade',
    kpiRelayed: 'Сообщений',
    enabled: 'Включить встроенный чат-хаб (Global / Trade / шёпоты)',
    enabledHint: 'При отключении серверный хаб полностью остановлен и чат работает в штатном локальном режиме.',
    mergeLanguages: 'Объединять языковые комнаты (EN / RU / другие)',
    mergeLanguagesHint: 'Игроки на разных языках клиента видят один общий Global и Trade без ручного переключения.',
    autoJoinGlobal: 'Автоподключение к Global',
    autoJoinTrade: 'Автоподключение к Trade',
    channelNum: 'Канал',
    autoJoinOnSay: 'Автовход при сообщении (# / $) без предварительного join',
    autoJoinOnSayHint: 'Если игрок пишет в Global или Trade до входа в канал, сервер подключает его автоматически вместо потери сообщения.',
    allowWhisperAcross: 'Разрешать межъязыковые шёпоты (@)',
    allowWhisperAcrossHint: 'Доставляет личные сообщения и линки предметов между игроками с разными языками клиента.',
    broadcastNotice: 'Отправлять уведомление о канале при автовходе (0x0135)',
    broadcastNoticeHint: 'Активирует вкладки Global и Trade в клиенте сразу после входа в игру.',
    broadcastTitle: 'Системное объявление в игровой чат',
    broadcastPh: 'Введите текст объявления для онлайн-игроков...',
    broadcastSend: 'Отправить',
    broadcastEmpty: 'Введите непустое сообщение.',
    broadcastOk: n => `Отправлено игрокам онлайн: ${n}.`,
    broadcastErr: err => `Ошибка отправки: ${err}`,
    savedToast: 'Настройки игрового чата сохранены.',
    resetToast: 'Настройки игрового чата сброшены (выкл.).',
    errToast: err => `Не удалось сохранить настройки чата: ${err}`,
    confirmReset: 'Сбросить настройки игрового чата и остановить встроенный чат-хаб?',
  },
  en: {
    title: 'In-Game Chat (Global / Trade)',
    sub: 'Built-in TCP chat hub (live toggle). Merges language rooms, auto-joins players into default channels, and preserves linked items.',
    badgeOff: 'Off',
    badgeOn: port => `Active · :${port}`,
    badgeErr: 'Error',
    save: 'Save',
    reset: 'Reset',
    refresh: 'Refresh',
    kpiStatus: 'Hub Status',
    kpiStatusOff: 'Stopped',
    kpiStatusOn: 'Running',
    kpiSessions: 'Sessions',
    kpiGlobalTrade: 'Global / Trade',
    kpiRelayed: 'Relayed',
    enabled: 'Enable built-in chat hub (Global / Trade / whispers)',
    enabledHint: 'When disabled, the embedded hub is stopped and chat uses the default local server.',
    mergeLanguages: 'Merge language rooms (EN / RU / others)',
    mergeLanguagesHint: 'Players using different client languages share the same Global and Trade channels.',
    autoJoinGlobal: 'Auto-join Global',
    autoJoinTrade: 'Auto-join Trade',
    channelNum: 'Channel',
    autoJoinOnSay: 'Auto-join on say (# / $) without prior join',
    autoJoinOnSayHint: 'Automatically joins players to the default channel instead of silently dropping messages.',
    allowWhisperAcross: 'Allow cross-language whispers (@)',
    allowWhisperAcrossHint: 'Routes private messages and item links between players on different client languages.',
    broadcastNotice: 'Send channel joined notice on auto-join (0x0135)',
    broadcastNoticeHint: 'Activates Global and Trade tabs in the client right after entering the game.',
    broadcastTitle: 'Server Chat Announcement',
    broadcastPh: 'Enter announcement text for online players...',
    broadcastSend: 'Send',
    broadcastEmpty: 'Enter a non-empty message.',
    broadcastOk: n => `Delivered to online players: ${n}.`,
    broadcastErr: err => `Broadcast failed: ${err}`,
    savedToast: 'In-game chat settings saved.',
    resetToast: 'In-game chat settings reset (disabled).',
    errToast: err => `Failed to save chat settings: ${err}`,
    confirmReset: 'Reset in-game chat settings and stop the built-in chat hub?',
  },
};

function chatHubT() {
  return CHAT_HUB_I18N[lang] || CHAT_HUB_I18N.ru;
}

function defaultChatHubConfig() {
  return {
    enabled: false,
    mergeLanguages: true,
    autoJoinGlobal: true,
    defaultGlobalChannel: 1,
    autoJoinTrade: true,
    defaultTradeChannel: 1,
    autoJoinOnSay: true,
    allowWhisperAcrossLanguages: true,
    broadcastJoinNotice: true,
  };
}

function clampChatChannel(value) {
  const n = Number(value);
  if (!Number.isFinite(n) || n <= 0) return 1;
  return Math.min(9999, Math.max(1, Math.trunc(n)));
}

async function loadChatHub() {
  const r = await apiRequest('/api/chat/config', { cache: 'no-store' });
  if (!r || !r.ok) return;
  chatHubState = r.data;
  chatHubLoaded = true;
  renderChatHub();
}

function renderChatHub() {
  const card = $('chatHubCard');
  if (!card) return;
  const t = chatHubT();
  const cfg = (chatHubState && chatHubState.config) || defaultChatHubConfig();
  const st = (chatHubState && chatHubState.status) || {
    enabled: !!cfg.enabled,
    running: false,
    port: 0,
    connectedSessions: 0,
    globalChannelUsers: 0,
    tradeChannelUsers: 0,
    messagesRelayed: 0,
    uptimeSeconds: 0,
  };

  card.classList.toggle('is-modified', !!cfg.enabled);

  const badge = $('chatHubStatusBadge');
  if (badge) {
    badge.classList.remove('ok', 'is-modified', 'danger');
    if (st.running) {
      badge.textContent = t.badgeOn(st.port);
      badge.classList.add('ok', 'is-modified');
    } else if (cfg.enabled) {
      badge.textContent = t.badgeErr;
      badge.classList.add('danger');
    } else {
      badge.textContent = t.badgeOff;
    }
  }

  $('lblChatHubTitle').textContent = t.title;
  $('hlpChatHub').textContent = t.sub;
  $('btnRefreshChatHub').textContent = t.refresh;
  $('btnSaveChatHub').textContent = t.save;
  $('btnResetChatHub').textContent = t.reset;

  $('lblChatKpiStatus').textContent = t.kpiStatus;
  $('valChatKpiStatus').textContent = st.running ? `${t.kpiStatusOn} :${st.port}` : t.kpiStatusOff;
  $('lblChatKpiSessions').textContent = t.kpiSessions;
  $('valChatKpiSessions').textContent = String(st.connectedSessions || 0);
  $('lblChatKpiChannels').textContent = t.kpiGlobalTrade;
  $('valChatKpiChannels').textContent = `${st.globalChannelUsers || 0} / ${st.tradeChannelUsers || 0}`;
  $('lblChatKpiRelayed').textContent = t.kpiRelayed;
  $('valChatKpiRelayed').textContent = String(st.messagesRelayed || 0);

  $('lblChatHubEnabled').textContent = t.enabled;
  $('hlpChatHubEnabled').textContent = t.enabledHint;
  $('lblChatHubMergeLanguages').textContent = t.mergeLanguages;
  $('hlpChatHubMergeLanguages').textContent = t.mergeLanguagesHint;
  $('lblChatHubAutoJoinGlobal').textContent = t.autoJoinGlobal;
  $('lblChatHubDefaultGlobalChannel').textContent = t.channelNum;
  $('lblChatHubAutoJoinTrade').textContent = t.autoJoinTrade;
  $('lblChatHubDefaultTradeChannel').textContent = t.channelNum;
  $('lblChatHubAutoJoinOnSay').textContent = t.autoJoinOnSay;
  $('hlpChatHubAutoJoinOnSay').textContent = t.autoJoinOnSayHint;
  $('lblChatHubAllowWhisperAcross').textContent = t.allowWhisperAcross;
  $('hlpChatHubAllowWhisperAcross').textContent = t.allowWhisperAcrossHint;
  $('lblChatHubBroadcastNotice').textContent = t.broadcastNotice;
  $('hlpChatHubBroadcastNotice').textContent = t.broadcastNoticeHint;

  $('lblChatBroadcast').textContent = t.broadcastTitle;
  $('chatHubBroadcastInput').placeholder = t.broadcastPh;
  $('btnSendChatBroadcast').textContent = t.broadcastSend;

  $('chatHubEnabled').checked = !!cfg.enabled;
  $('chatHubMergeLanguages').checked = cfg.mergeLanguages !== false;
  $('chatHubAutoJoinGlobal').checked = cfg.autoJoinGlobal !== false;
  $('chatHubDefaultGlobalChannel').value = String(clampChatChannel(cfg.defaultGlobalChannel));
  $('chatHubAutoJoinTrade').checked = cfg.autoJoinTrade !== false;
  $('chatHubDefaultTradeChannel').value = String(clampChatChannel(cfg.defaultTradeChannel));
  $('chatHubAutoJoinOnSay').checked = cfg.autoJoinOnSay !== false;
  $('chatHubAllowWhisperAcrossLanguages').checked = cfg.allowWhisperAcrossLanguages !== false;
  $('chatHubBroadcastJoinNotice').checked = cfg.broadcastJoinNotice !== false;
}

function readChatHubForm() {
  return {
    enabled: !!$('chatHubEnabled').checked,
    mergeLanguages: !!$('chatHubMergeLanguages').checked,
    autoJoinGlobal: !!$('chatHubAutoJoinGlobal').checked,
    defaultGlobalChannel: clampChatChannel($('chatHubDefaultGlobalChannel').value),
    autoJoinTrade: !!$('chatHubAutoJoinTrade').checked,
    defaultTradeChannel: clampChatChannel($('chatHubDefaultTradeChannel').value),
    autoJoinOnSay: !!$('chatHubAutoJoinOnSay').checked,
    allowWhisperAcrossLanguages: !!$('chatHubAllowWhisperAcrossLanguages').checked,
    broadcastJoinNotice: !!$('chatHubBroadcastJoinNotice').checked,
  };
}

function applyLangChatHub() {
  renderChatHub();
}

function wireChatHubEvents() {
  const btnRefresh = $('btnRefreshChatHub');
  if (btnRefresh) {
    btnRefresh.onclick = () => loadChatHub();
  }

  const btnSave = $('btnSaveChatHub');
  if (btnSave) {
    btnSave.onclick = async () => {
      btnSave.disabled = true;
      try {
        const r = await apiRequest('/api/chat/config', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(readChatHubForm()),
        });
        if (!r || !r.ok) {
          toast(chatHubT().errToast(r?.data?.error || 'HTTP ' + (r?.status || '?')));
          return;
        }
        chatHubState = r.data;
        chatHubLoaded = true;
        renderChatHub();
        if (typeof loadRevisions === 'function') loadRevisions();
        if (typeof refreshStudioChanges === 'function') refreshStudioChanges();
        toast(chatHubT().savedToast);
      } finally {
        btnSave.disabled = false;
      }
    };
  }

  const btnReset = $('btnResetChatHub');
  if (btnReset) {
    btnReset.onclick = async () => {
      if (!(await bsConfirm(chatHubT().confirmReset))) return;
      btnReset.disabled = true;
      try {
        const r = await apiRequest('/api/chat/reset', { method: 'POST' });
        if (!r || !r.ok) {
          toast(chatHubT().errToast(r?.data?.error || 'HTTP ' + (r?.status || '?')));
          return;
        }
        chatHubState = r.data;
        chatHubLoaded = true;
        renderChatHub();
        if (typeof loadRevisions === 'function') loadRevisions();
        if (typeof refreshStudioChanges === 'function') refreshStudioChanges();
        toast(chatHubT().resetToast);
      } finally {
        btnReset.disabled = false;
      }
    };
  }

  const sendBroadcast = async () => {
    const input = $('chatHubBroadcastInput');
    const status = $('chatHubBroadcastStatus');
    const btn = $('btnSendChatBroadcast');
    const msg = (input?.value || '').trim();
    if (!msg) {
      if (status) status.textContent = chatHubT().broadcastEmpty;
      toast(chatHubT().broadcastEmpty);
      return;
    }
    if (btn) btn.disabled = true;
    try {
      const r = await apiRequest('/api/chat/broadcast', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ message: msg }),
      });
      if (!r || !r.ok) {
        const errText = chatHubT().broadcastErr(r?.data?.error || 'HTTP ' + (r?.status || '?'));
        if (status) status.textContent = errText;
        toast(errText);
        return;
      }
      const okText = chatHubT().broadcastOk(Number(r.data?.recipients || 0));
      if (status) status.textContent = okText;
      if (input) input.value = '';
      toast(okText);
    } finally {
      if (btn) btn.disabled = false;
    }
  };

  const btnSend = $('btnSendChatBroadcast');
  if (btnSend) btnSend.onclick = sendBroadcast;
  const input = $('chatHubBroadcastInput');
  if (input) {
    input.onkeydown = e => {
      if (e.key === 'Enter') {
        e.preventDefault();
        sendBroadcast();
      }
    };
  }
}
