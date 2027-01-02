// ===== TAB 8: ACCESS & SERVER + AUTH GATE =====
const ACCESS_I18N = {
  ru: {
    pageTitle: 'Доступ и сервер',
    pageSub: 'Защита чат-команд для мультиплеера, пароль веб-панели, портал изменений для игроков (/portal) и памятка подключения друзей.',
    save: 'Сохранить',
    reset: 'Сбросить',
    subFirewall: 'Админы и команды',
    subWeb: 'Веб-доступ и портал',
    subConnect: 'Подключение друзей',
    subStash: 'Вкладки тайника',
    stashTargetTitle: 'Аккаунт и тайник лиги',
    stashTargetHlp: 'Выберите аккаунт из data/auth.db и лигу. Онлайн-игрокам новые вкладки приходят в тайник мгновенно с уведомлением в чат. В игре: /bs_give_tab <аккаунт> <тип> [кол-во] [лига].',
    stashAccount: 'Аккаунт игрока',
    stashLeague: 'Лига / тайник',
    stashNoAccounts: 'Аккаунты не найдены',
    stashOnlineTag: (ch, lg) => `Онлайн: ${ch} (${lg})`,
    stashOfflineTag: 'Офлайн',
    stashLeagueExists: 'есть тайник',
    stashLeagueNew: 'создастся при выдаче',
    stashNotCreatedYet: lg => `У выбранного аккаунта ещё нет тайника в лиге «${lg}». При выдаче вкладки будет создан тайник этой лиги со стартовыми и новыми вкладками.`,
    stashGrantTitle: 'Выдать вкладки',
    stashGrantHlp: 'Поддерживаются все типы вкладок сервера. При выдаче нескольких вкладок к имени добавляется номер, например «Лут 1» и «Лут 2».',
    stashQuickTitle: 'Быстрая выдача в один клик:',
    stashQuickQuad: '+1 увеличенная',
    stashQuickPremium: '+1 Премиум',
    stashQuickNormal4: '+4 Обычных',
    stashQuickCurrency: '+1 Валютная',
    stashQuickMap: '+1 Карты',
    stashType: 'Тип вкладки',
    stashCount: 'Количество (1–20)',
    stashName: 'Базовое имя (опционально)',
    stashNamePh: 'По умолчанию по типу...',
    stashColor: 'Цвет вкладки (опционально)',
    stashColorDefault: 'По умолчанию',
    stashBtnGrant: 'Выдать вкладки',
    stashLayout: '9 цветных папок и привязки предметов',
    stashLayoutHelp: 'Перенос в закрытые Dump заменит папки и привязки. По умолчанию содержимое защищённых вкладок остаётся на месте. Разрешения действуют один раз, для совпадений нужны все применимые флажки. Ниже можно включить перенос из отдельных групп.',
    includePriced: 'Перенести ценовые', includePublic: 'Перенести публичные', includeSpecial: 'Перенести специальные',
    pricedSource: 'цена', publicSource: 'публичная', specialSource: 'специальная', moving: 'Перенос', skipping: 'Пропуск',
    stashUnknown: 'неизвестно', stashStale: 'Откат устарел', stashUndoUnknown: 'Не удалось проверить откат. Обновите список.',
    stashIncomplete: 'Сбой чтения количества предметов. Удаление и откат заблокированы. Обновите список.',
    stashDepositReset: 'Подтвердите приоритет Deposit заново.',
    stashOrganise: 'Организовать тайник', stashUndo: 'Откатить изменение', stashActions: 'Действие',
    stashRemove: 'Удалить', stashRemoveHelp: 'Можно удалить только пустую вкладку или пустую папку. Нужна хотя бы одна вкладка.',
    stashNoUndo: 'Нет доступного отката', stashCalc: 'Проверка вместимости…', stashWorking: 'Сохраняем изменения…',
    stashWillMove: (key, p) => 'Заменить папки и привязки «' + key + '» и перенести выбранное в Dump?\nСтопки · ' + p.originalStacks + ' → ' + p.stacks + ', пропуск · ' + p.skippedStacks + '\nЯчейки · ' + p.cells + ' из ' + p.capacity + '\nВкладки Dump · ' + p.dumpTabs + '\nС публичных и ценовых вкладок уйдёт стопок · ' + p.listed + '\nПредыдущий откат будет заменён. Приоритет Deposit потребует нового подтверждения.\n',
    stashWillUndo: key => 'Восстановить тайник «' + key + '» до последнего действия администратора? Золото и прогресс лиги сохранятся. Повторный откат недоступен.',
    stashWillRemove: (key, name) => 'Удалить пустую вкладку или папку «' + name + '» из тайника «' + key + '»? Предыдущий шаг отката будет заменён.',
    stashOrganised: 'Тайник организован. Создано 9 папок, привязки обновлены.', stashUndone: 'Последнее изменение отменено.', stashRemoved: 'Пустая вкладка или папка удалена.',
    stashRefreshLater: 'Изменения сохранены. Клиент обновит вкладки при следующем входе в зону.',
    stashAffinities: 'Привязки', stashAffinityLabels: ['','Инкубаторы','','Валюта','Уники','Карты','Гадальные карты','Поселенцы','Сущности','Фрагменты','Святилище','Наёмники','Спуск','Скверна','Ультиматум','Делириум','Разлом','Флаконы','Камни','Вставки','Экспедиция','Ритуал'],
    stashListTitle: 'Текущие вкладки тайника',
    stashThNum: '#',
    stashThColor: 'Цвет',
    stashThName: 'Название',
    stashThType: 'Тип',
    stashThItems: 'Предметов',
    stashVisibleBadge: n => `Видимых: ${n}`,
    stashHiddenBadge: (n, maps, uniq, breach) => {
      const parts = [];
      if (maps > 0) parts.push(`карты: ${maps}`);
      if (uniq > 0) parts.push(`уники — ${uniq}`);
      if (breach > 0) parts.push(`Разлом — ${breach}`);
      return `Скрытых системных подвкладок: ${n}` + (parts.length ? ` (${parts.join(', ')})` : '');
    },
    stashDeletedBadge: n => `Удалённых: ${n}`,
    stashSubPages: n => `${n} подстр.`,
    stashPublicTag: 'Публ.',
    retry: 'Повторить', stashLoading: 'Загружаю вкладки тайника…', stashFailed: 'Не удалось загрузить тайник. Нажмите «Обновить».',
    noGuest: 'Гостевой порт недоступен. Включите его и сохраните настройки. Административный порт оставьте закрытым.',
    localGuest: 'Портал слушает только локальный адрес. Для подключения по VPN нужен внешний доступ.',
    badHost: 'Укажите IPv4-адрес в локальной сети или VPN.',
    copyFailed: 'Скопировать не удалось. Выделите текст вручную.',
    stashEmptySelect: 'Выберите аккаунт, чтобы увидеть его вкладки тайника.',
    stashEmptyNone: 'Тайник в этой лиге ещё не создан — выдайте первую вкладку выше.',
    stashGrantOkOnline: (cnt, label, names, ch) => `Выдано ${cnt}× ${label} (${names}). Игрок ${ch || ''} онлайн — список вкладок обновлён в реальном времени и отправлено уведомление в чат!`,
    stashGrantOkOtherLeague: (cnt, label, names, lg) => `Выдано ${cnt}× ${label} (${names}) в лигу ${lg}. Игрок онлайн в другой лиге — отправлено уведомление в чат, вкладки сохранены в базу.`,
    stashGrantOkOffline: (cnt, label, names, lg) => `Выдано ${cnt}× ${label} (${names}) в лигу ${lg}. Аккаунт офлайн — вкладки сохранены в базу данных.`,
    stashUniqueNote: 'Примечание: скрытые категории новой вкладки «Уникальные предметы» инициализируются при следующем перезаходе/перезагрузке тайника.',
    stashGrantErr: err => `Ошибка выдачи вкладок: ${err}`,
    stashToastGranted: (cnt, acc) => `Выдано вкладок: ${cnt} (${acc})`,
    stashOpenInspector: 'Инспектор тайника',
    fwTitle: 'Файрвол чат-команд в игре',
    fwEnabled: 'Включить защиту чат-команд',
    fwHlp: 'Перехватывает все слэш-команды (/) до их выполнения. Обычные сообщения в чат не затрагиваются. Админы всегда имеют полный доступ.',
    fwEmptyWarn: 'Внимание: список админов пуст! Чтобы вы случайно не заблокировали сами себя, файрвол поставлен на паузу. Добавьте свой аккаунт ниже или явно подтвердите блокировку для всех.',
    fwAllowEmpty: 'Я понимаю риск — всё равно блокировать команды при пустом списке админов',
    bugTitle: 'Доступ к отчётам об ошибках (/bug)',
    bugFirewall: 'По правилам файрвола',
    bugHelp: 'Отдельное правило имеет приоритет над списками. /bug сохраняет отчёт локально. Если настроена пересылка, /bug confirm может отправить отчёт внешнему получателю.',
    bugAllowed: 'Обычные игроки могут использовать /bug.',
    bugBlocked: 'Обычным игрокам команда /bug недоступна.',
    respecTitle: 'Доступ к командам сброса (/bs_respec, /bs_respec_atlas)',
    respecOff: 'Выкл — команды отключены для всех',
    respecAdmins: 'Только админы — только аккаунты из списка администраторов',
    respecAll: 'Все игроки — доступно всем игрокам сервера',
    respecHlp: 'Команды /bs_respec и /bs_respec_atlas безопасно выдают недостающие очки сброса пассивок персонажа или дерева Атласа. Если режим «Выкл» или «Только админы» (а список админов пуст), команда недоступна. Отражается в Патчноуте, если включено.',
    inGameLangTitle: 'Язык игровых сообщений чата',
    inGameLangEn: 'English (по умолчанию — без кириллицы)',
    inGameLangRu: 'Русский (RU)',
    inGameLangHlp: 'Управляет языком ответов всех команд мода в игровом чате (/skipcampaign, /paragon, /challenges, /harvest, /wildwood, /bs_* и др.). На чистой установке всегда English.',
    adminsTitle: 'Аккаунты администраторов',
    adminsHlp: 'Проверка идёт строго по имени аккаунта (без учёта регистра). В игре статус можно проверить командой /bs_admins.',
    adminPh: 'Имя аккаунта...',
    add: '+ Добавить',
    noAdmins: 'Список админов пуст',
    authDbTitle: 'Быстрое добавление из data/auth.db (только чтение)',
    authDbMissing: 'Файл data/auth.db не найден — введите имя аккаунта вручную.',
    authDbEmpty: 'В data/auth.db пока нет зарегистрированных аккаунтов.',
    refresh: 'Обновить',
    modeTitle: 'Режим фильтрации для обычных игроков',
    modeWhitelist: 'Белый список (рекомендуется) — разрешены ТОЛЬКО указанные команды',
    modeBlacklist: 'Чёрный список — блокировать указанные команды и префиксы',
    modeWlHlp: 'Все команды вне списка (включая /mod*, /module*, /reload, /lastpackets, gm-commands и /bs_*) будут заблокированы с вежливым уведомлением.',
    modeBlHlp: 'Команды и префиксы из списка (например bs_ блокирует все /bs_*) будут запрещены для обычных игроков.',
    cmdPh: 'Добавить команду (без /)...',
    resetList: 'Сбросить список по умолчанию',
    v1403Title: 'Защита команд',
    v1403Main: 'Защищённые команды',
    v1403Second: 'Удалить старое правило',
    v1403More: 'Только администраторы',
    v1403StatusOn: 'Защита включена · 7 команд',
    v1403StatusOff: 'Защита выключена · 7 команд',
    v1403NoteOn: 'Пока файрвол включён, 7 служебных команд Атласа и шахты доступны только аккаунтам из списка администраторов в обоих режимах и даже при пустом списке админов. Обычные команды /atlaspassives, /delve и /pet сохраняются. Действует для загруженного мода и игрового чата.',
    v1403NoteOff: 'Файрвол выключен — защита 7 служебных команд Атласа и шахты не действует. Включите защиту чат-команд выше, чтобы ограничить их только администраторами.',
    v1403LegacyWarn: 'В сохранённом белом списке найдена устаревшая команда /petloot. По умолчанию она больше не добавляется; при желании уберите её из черновика и сохраните настройки.',
    v1403ThCmd: 'Команда',
    v1403ThArea: 'Раздел',
    v1403ThPolicy: 'Статус',
    v1403AreaAtlas: 'Атлас',
    v1403AreaDelve: 'Шахта',
    v1403PolicyOn: 'Только администраторы',
    v1403PolicyOff: 'Файрвол выключен',
    v1403LegacyRemoved: 'Правило /petloot убрано из черновика. Нажмите «Сохранить», чтобы применить.',
    logTitle: 'Журнал событий доступа (последние 50)',
    logClear: 'Очистить',
    logEmpty: 'Событий пока нет.',
    thTime: 'Время', thAcc: 'Аккаунт', thChar: 'Персонаж', thCmd: 'Команда', thStatus: 'Статус',
    stBlocked: 'Заблокировано', stAdmin: 'Админ',
    netTitle: 'Сетевой доступ веб-сервера',
    netExternal: 'Слушать внешние адреса (LAN / Radmin VPN / ZeroTier)',
    netExternalHlp: 'Нужно, чтобы друзья могли открывать портал /portal по вашему VPN/LAN IP. При нехватке прав Windows безопасно откатится на localhost.',
    netStatusLocal: p => `Админка (только этот ПК): ${p}`,
    netStatusExt: p => `Админка (открыта в сеть): ${p}`,
    portalStatusOn: p => `Гостевой портал (только просмотр): ${p}`,
    portalStatusOff: 'Изолированный порт Гостевого портала выключен.',
    portalStatusErr: err => `Порт Гостевого портала: ошибка (${err})`,
    netFallbackWarn: err => `Не удалось открыть внешний порт (${err}). Веб-сервер работает на localhost. Выполните команду в PowerShell от имени администратора и сохраните снова:`,
    copy: 'Копировать',
    passTitle: 'Пароль администратора веб-редактора',
    passSet: 'Пароль установлен',
    passNotSet: 'Пароль не задан',
    passNewPh: 'Новый пароль (мин. 4 символа)...',
    passConfirmPh: 'Повторите пароль...',
    btnSetPass: 'Установить / сменить пароль',
    btnClearPass: 'Убрать пароль',
    bypassLocal: 'Не спрашивать пароль на этом ПК (localhost / 127.0.0.1)',
    bypassLocalHlp: 'Вы работаете локально без входа, а внешние подключения требуют пароль. При установке нового пароля эта галочка автоматически снимается ради безопасности.',
    bypassPortholeWarn: (adminPort, portalPort) => `Внимание для Porthole / локальных прокси: трафик друзей через Porthole приходит на сервер как 127.0.0.1! Открывайте друзьям только порт гостевого портала (${portalPort}), а порт админки (${adminPort}) и Dev host (7000) держите закрытыми.`,
    portalTitle: 'Гостевой портал изменений (/portal)',
    portalHlp: 'На отдельном порту доступны только страницы гостевого портала. Запросы к настройкам сервера и API редактирования отклоняются.',
    lblPortalPortEnabled: 'Включить отдельный порт для гостей',
    hlpPortalPort: 'Дайте друзьям доступ через Porthole или VPN только к гостевому порту. Административный порт оставьте закрытым.',
    lblPortalPortNum: 'Гостевой порт (должен отличаться от административного)',
    lblPortalName: 'Название сервера в шапке портала',
    lblPortalWelcome: 'Приветственное сообщение для игроков',
    portalWelcomePh: 'Например: Сезон друзей 3.29! Все изменения гемов, уников и лута обновляются здесь в реальном времени.',
    btnOpenPortal: port => `Открыть портал (${port})`,
    connTitle: 'Памятка подключения друзей',
    connHlp: 'Выберите способ подключения — Porthole (локальный прокси) или VPN / LAN — и скопируйте готовую инструкцию.',
    connModePorthole: 'Porthole (локальный прокси)',
    connModeVpn: 'VPN / LAN (Radmin / ZeroTier / Tailscale)',
    portholeNote: 'Для Porthole можно оставить стандартный адрес 127.0.0.1 в Config/localexile.conf.',
    portholeShareTitle: 'Какие порты открыть для друзей в Porthole',
    portholeBlockTitle: 'Не открывайте эти порты',
    thPort: 'Порт TCP', thRole: 'Назначение',
    portholePortalTitle: '1. Ссылка на Гостевой портал для друзей',
    portholeLaunchTitle: '2. Запуск клиента из папки проекта',
    lblHostIp: 'Ваш IP в Radmin VPN / ZeroTier / Tailscale',
    hostIpPh: 'Например: 26.123.45.67',
    detectedIps: 'Найденные IP этого ПК:',
    connPortalTitle: '1. Ссылка на портал изменений для друзей',
    connLaunchTitle: '2. Запуск клиента из папки проекта',
    connConfTitle: '3. Что прописать у ХОСТА в Config/localexile.conf и открыть в брандмауэре',
    btnCopyGuide: 'Скопировать полную памятку для друзей',
    toastPortConflict: 'Порт Гостевого портала не может совпадать с портом админки!',
    toastSaved: 'Настройки доступа сохранены и применены!',
    toastRebinding: 'Настройки сохранены. Переподключаем веб-сервер…',
    toastReset: 'Настройки доступа сброшены по умолчанию.',
    toastPassSaved: 'Пароль администратора обновлён!',
    toastPassCleared: 'Пароль администратора снят.',
    toastPassMismatch: 'Пароли не совпадают (мин. 4 символа).',
    toastCopied: 'Скопировано в буфер обмена!',
    authTitle: 'Вход администратора Balance Studio',
    authSub: 'Введите пароль администратора для редактирования настроек сервера.',
    authExtNoPass: 'Внешний доступ к редактору заблокирован, пока на сервере (localhost) не задан пароль администратора. Игроки могут смотреть изменения на странице /portal.',
    authPh: 'Пароль администратора...',
    authBtn: 'Войти',
    authPortalLink: 'Открыть портал изменений (/portal) →',
    authBadPass: 'Неверный пароль.',
    logoutBtn: 'Выйти',
    revTitle: 'История ревизий конфигов (последние 20)',
    revHlp: 'Автоматически сохраняет снапшот balance-studio*.json при каждом сохранении в редакторе или импорте пресета. Перед откатом текущее состояние сохраняется как страховочная ревизия.',
    revPublicNote: 'Откат административных конфигов. Игроки видят только опубликованные правила в «Изменения → Правила» на гостевом портале :7076.',
    revCountBadge: (n, max) => `Снимков: ${n} / ${max}`,
    revEmpty: 'Сохранённых ревизий пока нет.',
    revLoadErr: 'Не удалось загрузить историю ревизий.',
    revThVer: 'Снимок',
    revThTime: 'Время (UTC)',
    revThSection: 'Раздел / причина',
    revThEdits: 'Правок',
    revThAction: 'Откат',
    revBtnRestore: 'Восстановить',
    revSafetyTag: 'страховка',
    revInitialTag: 'исходная',
    revConfirmTitle: 'Подтверждение восстановления ревизии',
    revConfirmOk: 'Восстановить снимок',
    revConfirmCancel: 'Отмена',
    revConfirmRestore: (ts, sec) => `Восстановить конфиг от ${ts} (${sec})? Текущее состояние будет сохранено как страховочная ревизия.`,
    revRestoredToast: 'Конфиг восстановлен из ревизии! Создана страховочная ревизия текущего состояния.',
    revRestoreErr: err => `Ошибка восстановления ревизии: ${err}`,
    revSections: { sandbox: 'Песочница', savestates: 'Снимки персонажей и тайников', stashcommands: 'Команды инвентаря', itemrules: 'Правила предметов', automation: 'Автоматизация', gems: 'Камни', uniques: 'Уники', idols: 'Идолы', loot: 'Лут', exciting: 'Особые моды', gamba: 'Гэмбл', cosmetics: 'Косметика', crafting: 'Крафт', leagues: 'Лиги', difficulty: 'Сложность и кампания', affliction: 'Affliction', cadiro: 'Cadiro и Fated', mirage: 'Мираж (Faridun)', fastcampaign: 'Ускорение актов', skipcampaign: 'Пропуск актов', challenges: 'Испытания', ladder: 'Ладдер', chathub: 'Игровой чат', access: 'Доступ и сервер', presets: 'Пресеты', system: 'Система' },
    revReasons: { before_profile: 'до применения профиля', save: 'сохранение', reset: 'сброс', awakened_save: 'awakened', mod_save: 'свойство идола', mod_reset: 'сброс идола', item_save: 'предмет', unique_save: 'уник', copy_from_loot: 'копия из лута', preset_apply: 'применение пресета', preset_clear: 'снятие пресета', preset_import: 'импорт пресета', safety_before_restore: 'страховка перед откатом', initial: 'до правки' },
  },
  en: {
    pageTitle: 'Access & Server',
    pageSub: 'Multiplayer chat-command firewall, web panel password, read-only player changelog portal (/portal), and friends connection guide.',
    save: 'Save',
    reset: 'Reset',
    subFirewall: 'Admins & Commands',
    subWeb: 'Web Access & Portal',
    subConnect: 'Friends Connection',
    subStash: 'Stash Tabs',
    stashTargetTitle: 'Account & League Stash',
    stashTargetHlp: 'Select an account from data/auth.db and a league. Online players receive new tabs live with a chat notice. In-game: /bs_give_tab <account> <type> [count] [league].',
    stashAccount: 'Player Account',
    stashLeague: 'League / Stash',
    stashNoAccounts: 'No accounts found',
    stashOnlineTag: (ch, lg) => `Online: ${ch} (${lg})`,
    stashOfflineTag: 'Offline',
    stashLeagueExists: 'existing stash',
    stashLeagueNew: 'created on grant',
    stashNotCreatedYet: lg => `This account does not have a stash in "${lg}" yet. Granting tabs will initialize the league stash with starter tabs plus the granted ones.`,
    stashGrantTitle: 'Grant Stash Tabs',
    stashGrantHlp: 'Supports all valid engine stash tab types. When count > 1, numbering is appended automatically (e.g. "Loot 1", "Loot 2").',
    stashQuickTitle: 'One-click quick grant:',
    stashQuickQuad: '+1 Quad',
    stashQuickPremium: '+1 Premium',
    stashQuickNormal4: '+4 Normal',
    stashQuickCurrency: '+1 Currency',
    stashQuickMap: '+1 Map',
    stashType: 'Tab Type',
    stashCount: 'Count (1–20)',
    stashName: 'Base Name (optional)',
    stashNamePh: 'Default for tab type...',
    stashColor: 'Tab Color (optional)',
    stashColorDefault: 'Default',
    stashBtnGrant: 'Grant Tabs',
    stashLayout: '9 colour-coded folders and item affinities',
    stashLayoutHelp: 'Moving into private Dump tabs replaces folders and affinities. Protected tab contents stay in place by default. Each permission applies once. Tabs matching several groups require all applicable permissions.',
    includePriced: 'Move priced tabs', includePublic: 'Move public tabs', includeSpecial: 'Move special tabs',
    pricedSource: 'priced', publicSource: 'public', specialSource: 'special', moving: 'Move', skipping: 'Skip',
    stashUnknown: 'unknown', stashStale: 'Undo expired', stashUndoUnknown: 'Cannot verify Undo. Refresh the list.',
    stashIncomplete: 'Cannot read item counts. Remove and Undo are unavailable. Refresh the list.',
    stashDepositReset: 'Confirm your Deposit priority again.',
    stashOrganise: 'Organise stash', stashUndo: 'Undo stash change', stashActions: 'Action',
    stashRemove: 'Remove', stashRemoveHelp: 'Only empty tabs and folders can be removed. Keep at least one tab.',
    stashNoUndo: 'No undo available', stashCalc: 'Checking capacity…', stashWorking: 'Saving changes…',
    stashWillMove: (key, p) => 'Replace folders and affinities in "' + key + '" and move selected items to Dump?\nStacks · ' + p.originalStacks + ' → ' + p.stacks + ', skipped · ' + p.skippedStacks + '\nCells · ' + p.cells + ' of ' + p.capacity + '\nDump tabs · ' + p.dumpTabs + '\nStacks removed from public or priced tabs · ' + p.listed + '\nThis replaces the previous undo step. Confirm Deposit priority again after the change.\n',
    stashWillUndo: key => 'Restore "' + key + '" to its state before the last admin change? Gold and league progress are preserved. This consumes the undo step.',
    stashWillRemove: (key, name) => 'Delete empty tab or folder "' + name + '" from "' + key + '"? This replaces the previous undo step.',
    stashOrganised: 'Stash organised. Created 9 folders and updated affinities.', stashUndone: 'Last change undone.', stashRemoved: 'Empty tab or folder removed.',
    stashRefreshLater: 'Changes saved. The client will refresh its tab list on the next area entry.',
    stashAffinities: 'Affinities', stashAffinityLabels: ['','Incubators','','Currency','Uniques','Maps','Divination cards','Settlers','Essences','Fragments','Sanctum','Mercenaries','Delve','Blight','Ultimatum','Delirium','Breach','Flasks','Gems','Socketables','Expedition','Ritual'],
    stashListTitle: 'Current Stash Tabs',
    stashThNum: '#',
    stashThColor: 'Color',
    stashThName: 'Name',
    stashThType: 'Type',
    stashThItems: 'Items',
    stashVisibleBadge: n => `Visible: ${n}`,
    stashHiddenBadge: (n, maps, uniq, breach) => {
      const parts = [];
      if (maps > 0) parts.push(`map: ${maps}`);
      if (uniq > 0) parts.push(`unique — ${uniq}`);
      if (breach > 0) parts.push(`Breach — ${breach}`);
      return `Hidden system sub-tabs: ${n}` + (parts.length ? ` (${parts.join(', ')})` : '');
    },
    stashDeletedBadge: n => `Deleted: ${n}`,
    stashSubPages: n => `${n} sub-pages`,
    stashPublicTag: 'Public',
    stashEmptySelect: 'Select an account to view its stash tabs.',
    stashEmptyNone: 'No stash exists for this league yet — grant a tab above to initialize it.',
    stashGrantOkOnline: (cnt, label, names, ch) => `Granted ${cnt}× ${label} (${names}). Player ${ch || ''} is online — tab list synced live and chat notice sent!`,
    stashGrantOkOtherLeague: (cnt, label, names, lg) => `Granted ${cnt}× ${label} (${names}) in ${lg}. Player is online in another league — chat notice sent and saved to DB.`,
    stashGrantOkOffline: (cnt, label, names, lg) => `Granted ${cnt}× ${label} (${names}) in ${lg}. Account is offline — saved to database.`,
    stashUniqueNote: 'Note: hidden category sub-pages for a brand-new Unique tab initialize on next stash load / relog.',
    stashGrantErr: err => `Failed to grant tabs: ${err}`,
    stashToastGranted: (cnt, acc) => `Granted ${cnt} tab(s) to ${acc}`,
    stashOpenInspector: 'Stash inspector',
    fwTitle: 'In-Game Chat Command Firewall',
    fwEnabled: 'Enable chat command protection',
    fwHlp: 'Intercepts all slash commands (/) before execution. Regular chat messages are untouched. Admins always keep full access.',
    fwEmptyWarn: 'Warning: admin list is empty! To prevent locking yourself out, the firewall is paused. Add your account below or explicitly confirm lockout.',
    fwAllowEmpty: 'I understand the risk — still block commands while admin list is empty',
    bugTitle: 'Bug report access (/bug)',
    bugFirewall: 'Follow firewall rules',
    bugHelp: 'A dedicated rule overrides the lists. /bug stores a local report. If a relay is configured, /bug confirm can send the report to an external recipient.',
    bugAllowed: 'Players can use /bug.',
    bugBlocked: 'Players without admin access cannot use /bug.',
    respecTitle: 'Respec commands access (/bs_respec, /bs_respec_atlas)',
    respecOff: 'Off — disabled for everyone',
    respecAdmins: 'Admins only — only accounts in Administrator Accounts',
    respecAll: 'All players — available to every player on the server',
    respecHlp: 'Commands /bs_respec and /bs_respec_atlas safely grant missing passive skill or Atlas passive refund points. Reflected in Patch Notes when enabled.',
    inGameLangTitle: 'In-game chat message language',
    inGameLangEn: 'English (default — zero Cyrillic)',
    inGameLangRu: 'Russian (RU)',
    inGameLangHlp: 'Controls the language of all mod replies and notices in game chat (/skipcampaign, /paragon, /challenges, /harvest, /wildwood, /bs_*, etc.). Clean installs default to English.',
    adminsTitle: 'Administrator Accounts',
    adminsHlp: 'Checked strictly by account name (case-insensitive). In-game status command: /bs_admins.',
    adminPh: 'Account name...',
    add: '+ Add',
    noAdmins: 'No admin accounts yet',
    authDbTitle: 'Quick add from data/auth.db (read-only)',
    authDbMissing: 'data/auth.db not found — enter account names manually.',
    authDbEmpty: 'No registered accounts found in data/auth.db yet.',
    refresh: 'Refresh',
    modeTitle: 'Filtering Mode for Non-Admin Players',
    modeWhitelist: 'Whitelist (recommended) — allow ONLY listed commands',
    modeBlacklist: 'Blacklist — block listed commands and prefixes',
    modeWlHlp: 'Everything outside the list (/mod*, /module*, /reload, /lastpackets, gm-commands, /bs_*) is blocked with a polite chat notice.',
    modeBlHlp: 'Commands and prefixes in the list (e.g. bs_ blocks all /bs_*) are denied for non-admin players.',
    cmdPh: 'Add command (without /)...',
    resetList: 'Reset list to defaults',
    v1403Title: 'Command protection',
    v1403Main: 'Protected commands',
    v1403Second: 'Remove old rule',
    v1403More: 'Administrators only',
    v1403StatusOn: 'Protection on · 7 commands',
    v1403StatusOff: 'Protection off · 7 commands',
    v1403NoteOn: 'While the firewall is enabled, 7 Atlas and Delve dev commands are restricted to administrator accounts in both modes and even with an empty admin list. Regular commands /atlaspassives, /delve and /pet stay available. Applies while the mod is loaded for in-game chat.',
    v1403NoteOff: 'Firewall is off — protection for the 7 Atlas and Delve dev commands is inactive. Enable chat command protection above to restrict them to administrators.',
    v1403LegacyWarn: 'Your saved whitelist contains the legacy /petloot rule. It is no longer included by default; remove it from the draft and save if you no longer need it.',
    v1403ThCmd: 'Command',
    v1403ThArea: 'Area',
    v1403ThPolicy: 'Status',
    v1403AreaAtlas: 'Atlas',
    v1403AreaDelve: 'Delve',
    v1403PolicyOn: 'Administrators only',
    v1403PolicyOff: 'Firewall off',
    v1403LegacyRemoved: 'Removed /petloot from draft. Click Save to apply.',
    logTitle: 'Access Audit Log (last 50)',
    logClear: 'Clear',
    logEmpty: 'No events recorded yet.',
    thTime: 'Time', thAcc: 'Account', thChar: 'Character', thCmd: 'Command', thStatus: 'Status',
    stBlocked: 'Blocked', stAdmin: 'Admin',
    netTitle: 'Web Server Network Access',
    netExternal: 'Listen on external addresses (LAN / Radmin VPN / ZeroTier)',
    netExternalHlp: 'Required so friends can open /portal via your VPN/LAN IP. Safely falls back to localhost if Windows URL ACL permission is missing.',
    netStatusLocal: p => `Admin editor (this PC only): ${p}`,
    netStatusExt: p => `Admin editor (network enabled): ${p}`,
    portalStatusOn: p => `Guest Portal (view only): ${p}`,
    portalStatusOff: 'Isolated Guest Portal port is disabled.',
    portalStatusErr: err => `Guest Portal port error: ${err}`,
    netFallbackWarn: err => `External bind failed (${err}). Fell back to localhost safely. Run this command in an Administrator PowerShell and save again:`,
    copy: 'Copy',
    passTitle: 'Web Editor Admin Password',
    passSet: 'Password is set',
    passNotSet: 'No password set',
    passNewPh: 'New password (min 4 chars)...',
    passConfirmPh: 'Confirm password...',
    btnSetPass: 'Set / Change Password',
    btnClearPass: 'Remove Password',
    bypassLocal: 'Skip password on this PC (localhost / 127.0.0.1)',
    bypassLocalHlp: 'Work locally without logging in while external connections require a password. Automatically unchecked when setting a new password for safety.',
    bypassPortholeWarn: (adminPort, portalPort) => `Porthole / local proxy warning: friends' traffic arrives from 127.0.0.1! Share ONLY the Guest Portal port (${portalPort}) and NEVER share the Admin port (${adminPort}) or Dev host (7000).`,
    portalTitle: 'Guest Changelog Portal (/portal)',
    portalHlp: 'Isolated read-only port for players: serves only /portal and returns 403 Forbidden for any admin UI or editing API request.',
    lblPortalPortEnabled: 'Enable isolated Guest Portal port (recommended)',
    hlpPortalPort: 'Safe to share via Porthole or VPN while keeping the Admin editor port completely private.',
    lblPortalPortNum: 'Guest Portal Port (must differ from Admin port)',
    lblPortalName: 'Server title in portal header',
    lblPortalWelcome: 'Welcome message for players',
    portalWelcomePh: 'Example: Friends League 3.29! All gem, unique, and loot changes are listed live here.',
    btnOpenPortal: port => `Open Portal (${port})`,
    connTitle: 'Friends Connection Cheat-Sheet',
    connHlp: 'Choose Porthole (local proxy) or VPN / LAN to generate ready-to-copy instructions.',
    connModePorthole: 'Porthole (Local Proxy)',
    connModeVpn: 'VPN / LAN (Radmin / ZeroTier / Tailscale)',
    portholeNote: 'In Porthole mode you can keep Config/localexile.conf on default 127.0.0.1 — no IP edits needed!',
    portholeShareTitle: 'Ports to SHARE with friends in Porthole',
    portholeBlockTitle: 'Keep these ports private',
    thPort: 'TCP Port', thRole: 'Purpose',
    portholePortalTitle: '1. Guest Changelog Portal link for friends',
    portholeLaunchTitle: '2. Launch the client from the project folder',
    lblHostIp: 'Your Radmin VPN / ZeroTier / Tailscale IP',
    hostIpPh: 'Example: 26.123.45.67',
    detectedIps: 'Detected local PC IPs:',
    connPortalTitle: '1. Guest Changelog Portal link for friends',
    connLaunchTitle: '2. Launch the client from the project folder',
    connConfTitle: '3. Host Config/localexile.conf settings & required TCP ports',
    btnCopyGuide: 'Copy full friends guide',
    toastPortConflict: 'Guest Portal port cannot match Admin port!',
    toastSaved: 'Access settings saved and applied!',
    toastRebinding: 'Settings saved. Reconnecting web server…',
    toastReset: 'Access settings reset to defaults.',
    toastPassSaved: 'Admin password updated!',
    toastPassCleared: 'Admin password removed.',
    toastPassMismatch: 'Passwords do not match (min 4 chars).',
    toastCopied: 'Copied to clipboard!',
    retry: 'Retry', stashLoading: 'Loading stash tabs…', stashFailed: 'Could not load the stash. Click Refresh.',
    noGuest: 'Guest port unavailable. Enable the dedicated port and save settings. Keep the admin port private.',
    localGuest: 'The portal listens on localhost only. VPN connections need external access.',
    badHost: 'Enter the LAN or VPN IPv4 address.',
    copyFailed: 'Copy failed. Select the text and copy it manually.',
    authTitle: 'Balance Studio Admin Login',
    authSub: 'Enter the admin password to edit server balance settings.',
    authExtNoPass: 'Remote editor access is locked until an admin password is set locally on the server. Players can still view changes at /portal.',
    authPh: 'Admin password...',
    authBtn: 'Sign in',
    authPortalLink: 'Open Guest Portal (/portal) →',
    authBadPass: 'Invalid password.',
    logoutBtn: 'Sign out',
    revTitle: 'Config Revision History (last 20)',
    revHlp: 'Automatically snapshots balance-studio*.json on every editor save or preset import/apply. Saves a safety snapshot of current settings before restoring.',
    revPublicNote: 'Admin config rollback only. Players see published rules separately under Changes → Rules on the :7076 guest portal.',
    revCountBadge: (n, max) => `Snapshots: ${n} / ${max}`,
    revEmpty: 'No saved config revisions yet.',
    revLoadErr: 'Could not load revision history.',
    revThVer: 'Snapshot',
    revThTime: 'Time (UTC)',
    revThSection: 'Section / Reason',
    revThEdits: 'Edits',
    revThAction: 'Rollback',
    revBtnRestore: 'Restore',
    revSafetyTag: 'safety',
    revInitialTag: 'baseline',
    revConfirmTitle: 'Confirm config revision restore',
    revConfirmOk: 'Restore snapshot',
    revConfirmCancel: 'Cancel',
    revConfirmRestore: (ts, sec) => `Restore config snapshot from ${ts} (${sec})? Current settings will be saved as a safety revision first.`,
    revRestoredToast: 'Config restored from revision! Safety snapshot of previous state created.',
    revRestoreErr: err => `Failed to restore revision: ${err}`,
    revSections: { sandbox: 'Sandbox', savestates: 'Character and stash save states', stashcommands: 'Inventory commands', itemrules: 'Item rules', automation: 'Automation', gems: 'Gems', uniques: 'Uniques', idols: 'Idols', loot: 'Loot', exciting: 'Special Drops', gamba: 'Gamba', cosmetics: 'Cosmetics', crafting: 'Crafting', leagues: 'Leagues', difficulty: 'Difficulty & Campaign', affliction: 'Affliction', cadiro: 'Cadiro & Fated', mirage: 'Mirage (Faridun)', fastcampaign: 'Fast Campaign', skipcampaign: 'Skip Campaign', challenges: 'Challenges', ladder: 'Ladder', chathub: 'In-Game Chat', access: 'Access & Server', presets: 'Presets', system: 'System' },
    revReasons: { before_profile: 'before profile application', save: 'save', reset: 'reset', awakened_save: 'awakened', mod_save: 'idol mod', mod_reset: 'idol reset', item_save: 'item', unique_save: 'unique', copy_from_loot: 'copy from loot', preset_apply: 'preset apply', preset_clear: 'preset removal', preset_import: 'preset import', safety_before_restore: 'safety before restore', initial: 'baseline' },
  },
};

const V1403_PROTECTED_COMMANDS = [
  { cmd: 'atlas_unlock', areaKey: 'v1403AreaAtlas' },
  { cmd: 'atlas_complete', areaKey: 'v1403AreaAtlas' },
  { cmd: 'atlas_reset', areaKey: 'v1403AreaAtlas' },
  { cmd: 'atlas_scry', areaKey: 'v1403AreaAtlas' },
  { cmd: 'delve_crawler', areaKey: 'v1403AreaDelve' },
  { cmd: 'sulphite', areaKey: 'v1403AreaDelve' },
  { cmd: 'delve_chart', areaKey: 'v1403AreaDelve' },
];

let accessLoaded = false;
let accessData = null;
let accessSub = 'firewall';
let accessConnMode = 'porthole';
let stashMeta = null;
let stashListData = null;
let stashSelectedAccount = '';
let stashSelectedLeague = 'Standard';
let stashSelectedColor = '';
let stashBusy = false;
const stashMetaRequests = latestRequest(), stashListRequests = latestRequest();
let stashPending = false, stashLoadFailed = false;
let lastAuthStatus;
let accessDraft = {
  commandFirewallEnabled: false,
  allowLockoutWithEmptyAdmins: false,
  firewallMode: 'whitelist',
  bugCommandAccess: 'firewall',
  respecCommandAccess: 'off',
  inGameLanguage: 'en',
  adminAccounts: [],
  whitelistCommands: [],
  blacklistCommands: [],
  bypassPasswordOnLocalhost: true,
  listenExternal: false,
  portalPortEnabled: true,
  portalPort: 7076,
  portalTitle: 'LocalExile',
  portalWelcome: '',
  publicHostHint: '',
};

function AT() { return ACCESS_I18N[lang] || ACCESS_I18N.ru; }

async function copyAccessText(txt) {
  try {
    await navigator.clipboard.writeText(txt);
  } catch {
    const ta = document.createElement('textarea');
    ta.value = txt;
    document.body.appendChild(ta);
    ta.select();
    let ok = false;
    try { ok = document.execCommand('copy'); } catch { /* browser can deny clipboard access */ }
    finally { ta.remove(); }
    if (!ok) { toast(AT().copyFailed); return; }
  }
  toast(AT().toastCopied);
}

async function checkAuthStatus() {
  try {
    const r = await apiRequest('/api/auth/status', { cache: 'no-store' });
    if (!r.ok) return { authorized: false, sessionActive: false, unavailable: true };
    return r.data;
  } catch {
    return { authorized: false, sessionActive: false, unavailable: true };
  }
}

function updateAuthUI(st) {
  const restored = lastAuthStatus?.authorized === false && st?.authorized;
  lastAuthStatus = st;
  globalThis.bsAdmin?.connection(st);
  const t = AT();
  const overlay = $('authOverlay');
  const logoutBtn = $('btnLogoutHdr');
  if (logoutBtn) {
    logoutBtn.textContent = t.logoutBtn;
    logoutBtn.classList.toggle('hidden', !st?.sessionActive);
  }
  if (!overlay) return;
  if (st && !st.authorized) {
    window.bsSandbox?.clear();
    window.bsCharacters?.clear();
    $('authTitle').textContent = t.authTitle;
    $('authSub').textContent = st.unavailable ? T().connectionError : st.externalLockedNoPassword ? t.authExtNoPass : t.authSub;
    $('authPassInput').classList.toggle('hidden', !!st.unavailable);
    $('authPassInput').placeholder = t.authPh;
    $('btnAuthSubmit').textContent = st.unavailable ? t.retry : t.authBtn;
    $('authPortalLink').textContent = t.authPortalLink;
    $('authFormRow').classList.toggle('hidden', !!st.externalLockedNoPassword);
    overlay.classList.remove('hidden');
  } else {
    overlay.classList.add('hidden');
    if (restored && typeof adminRouteActivated !== 'undefined' && adminRouteActivated &&
        studioNav.currentView() === 'access' && accessSub === 'stash') window.bsSandbox?.open(studioSignal);
    if (restored && typeof adminRouteActivated !== 'undefined' && adminRouteActivated) {
      if (studioNav.currentView() === 'campaign') window.bsCharacters?.openRoster(studioSignal);
      if (studioNav.currentView() === 'console' && conActiveSub === 'console') window.bsCharacters?.openTools(studioSignal);
    }
  }
}

const accessRequests = latestRequest();
const revisionRequests = latestRequest();
let accessRevisions = [];
let accessRevisionsMax = 20;
let accessRevisionsFailed = false;
let revBusy = false;

async function loadAccess(forceReload = false) {
  const current = accessRequests.begin();
  const r = await apiRequest('/api/access/config', { cache: 'no-store' }, current);
  if (!current() || !r.ok) return;
  if (accessLoaded && !forceReload) {
    // Refresh the audit log and account list without replacing the form.
    accessData = r.data;
    renderAccessAll();
  } else setAccessConfig(r.data);
  if (accessSub === 'stash') loadStashMeta(true);
  loadRevisions();
}

async function loadRevisions() {
  const current = revisionRequests.begin();
  accessRevisionsFailed = false;
  const r = await apiRequest('/api/revisions', { cache: 'no-store' }, current);
  if (!current()) return;
  if (!r.ok) {
    accessRevisionsFailed = true;
    renderRevisions();
    return;
  }
  accessRevisions = r.data?.revisions || [];
  if (Number(r.data?.maxRevisions) > 0) accessRevisionsMax = Number(r.data.maxRevisions);
  renderRevisions();
}

function setAccessConfig(data) {
  accessRequests.cancel();
  accessData = data;
  accessLoaded = true;
  const c = accessData.config || {};
  accessDraft = {
    commandFirewallEnabled: !!c.commandFirewallEnabled,
    allowLockoutWithEmptyAdmins: !!c.allowLockoutWithEmptyAdmins,
    firewallMode: c.firewallMode || 'whitelist',
    bugCommandAccess: c.bugCommandAccess || 'firewall',
    respecCommandAccess: c.respecCommandAccess || 'off',
    inGameLanguage: c.inGameLanguage === 'ru' ? 'ru' : 'en',
    adminAccounts: [...(c.adminAccounts || [])],
    whitelistCommands: [...(c.whitelistCommands || [])],
    blacklistCommands: [...(c.blacklistCommands || [])],
    bypassPasswordOnLocalhost: c.bypassPasswordOnLocalhost !== false,
    listenExternal: !!c.listenExternal,
    portalPortEnabled: c.portalPortEnabled !== false,
    portalPort: Number(c.portalPort) || 7076,
    portalTitle: c.portalTitle || 'LocalExile',
    portalWelcome: c.portalWelcome || '',
    publicHostHint: c.publicHostHint || '',
  };
  $('aHostIp').value = accessDraft.publicHostHint;
  renderAccessAll();
  studioNav.baseline('access');
}

function switchAccessSub(sub, opts = {}) {
  const valid = sub === 'history' || document.querySelector(`[data-asub="${CSS.escape(String(sub || ''))}"]`) ? sub : 'firewall';
  accessSub = valid;
  if (opts.persist !== false && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', 'access', valid);
  document.querySelectorAll('[data-asub]').forEach(b => b.classList.toggle('active', b.dataset.asub === valid));
  $('aRevisionsCard').classList.toggle('hidden', valid !== 'history');
  $('aSubFirewall').classList.toggle('hidden', valid !== 'firewall');
  $('aSubWeb').classList.toggle('hidden', valid !== 'web');
  $('aSubConnect').classList.toggle('hidden', valid !== 'connect');
  $('aSubStash').classList.toggle('hidden', valid !== 'stash');
  if (valid === 'stash' && !stashMeta && !opts.skipLoad) loadStashMeta();
}

function renderAccessAll() {
  if (!accessData) return;
  const t = AT();
  const c = accessData.config || {};
  const net = accessData.network || {};

  $('aFirewallEnabled').checked = accessDraft.commandFirewallEnabled;
  $('aAllowEmptyAdmins').checked = accessDraft.allowLockoutWithEmptyAdmins;
  const showEmptyWarn = accessDraft.commandFirewallEnabled && accessDraft.adminAccounts.length === 0;
  $('aEmptyAdminsWarnBox').classList.toggle('hidden', !showEmptyWarn);

  $('aFirewallMode').value = accessDraft.firewallMode;
  $('hlpAFirewallMode').textContent = accessDraft.firewallMode === 'blacklist' ? t.modeBlHlp : t.modeWlHlp;
  $('aBugAccess').value = accessDraft.bugCommandAccess;
  $('aRespecAccess').value = accessDraft.respecCommandAccess || 'off';
  $('aInGameLang').value = accessDraft.inGameLanguage === 'ru' ? 'ru' : 'en';

  renderAdminChips();
  renderAuthDbChips();
  renderCommandChips();
  renderAuditLog();

  // Web & Portal
  $('aListenExternal').checked = accessDraft.listenExternal;
  $('aBypassLocal').checked = accessDraft.bypassPasswordOnLocalhost;
  $('aPortalPortEnabled').checked = accessDraft.portalPortEnabled;
  $('aPortalPort').value = accessDraft.portalPort;
  $('aPortalTitle').value = accessDraft.portalTitle;
  $('aPortalWelcome').value = accessDraft.portalWelcome;

  const adminPort = net.port || 7075;
  const pNet = net.portal || {};
  const activePortalPort = pNet.enabled && pNet.running && pNet.port !== adminPort ? pNet.port : null;

  const banner = $('aNetStatusBanner');
  banner.className = 'ok-banner';
  banner.textContent = net.listeningExternal
    ? t.netStatusExt(net.boundPrefix || `http://+:${adminPort}/`)
    : t.netStatusLocal(net.boundPrefix || `http://localhost:${adminPort}/`);

  const pBanner = $('aPortalNetStatusBanner');
  if (!pNet.enabled) {
    pBanner.className = 'warn-banner';
    pBanner.textContent = t.portalStatusOff;
  } else if (pNet.running) {
    pBanner.className = 'ok-banner';
    pBanner.textContent = t.portalStatusOn(pNet.boundPrefix || `http://localhost:${pNet.port || 7076}/`);
  } else {
    pBanner.className = 'warn-banner';
    pBanner.textContent = t.portalStatusErr(pNet.portConflict ? t.toastPortConflict : t.noGuest);
  }

  const warnBypass = $('aBypassPortholeWarn');
  warnBypass.textContent = activePortalPort ? t.bypassPortholeWarn(adminPort, activePortalPort) : t.noGuest;
  warnBypass.classList.toggle('hidden', !accessDraft.bypassPasswordOnLocalhost);

  $('btnAOpenPortal').textContent = t.btnOpenPortal(activePortalPort ?? adminPort);

  const fbBox = $('aNetshBox');
  const fbErr = net.fallbackError || pNet.fallbackError;
  if (fbErr && accessDraft.listenExternal) {
    fbBox.classList.remove('hidden');
    $('aNetshWarnText').textContent = t.netFallbackWarn(fbErr);
    const cmds = [net.netshCommand, pNet.enabled ? pNet.netshCommand : null].filter(Boolean);
    $('aNetshCmd').textContent = cmds.join('\n');
  } else {
    fbBox.classList.add('hidden');
  }

  const pBadge = $('aPassStatus');
  pBadge.textContent = c.hasPassword ? t.passSet : t.passNotSet;
  pBadge.className = c.hasPassword ? 'badge ok' : 'badge';
  $('btnAClearPassword').classList.toggle('hidden', !c.hasPassword);

  // Friends Connection
  if (!$('aHostIp').value && accessDraft.publicHostHint) {
    $('aHostIp').value = accessDraft.publicHostHint;
  }
  renderDetectedIps();
  renderConnectGuide();
}

function renderAdminChips() {
  const t = AT();
  const wrap = $('aAdminChips');
  if (!accessDraft.adminAccounts.length) {
    wrap.innerHTML = `<span style="color:var(--muted);font-size:12.5px">${esc(t.noAdmins)}</span>`;
    return;
  }
  wrap.innerHTML = accessDraft.adminAccounts.map((acc, idx) =>
    `<span class="danger-chip"><strong>${esc(acc)}</strong><button type="button" data-rm-admin="${idx}">×</button></span>`
  ).join('');
  wrap.querySelectorAll('[data-rm-admin]').forEach(btn => {
    btn.onclick = () => {
      accessDraft.adminAccounts.splice(Number(btn.dataset.rmAdmin), 1);
      renderAccessAll();
    };
  });
}

function renderAuthDbChips() {
  const t = AT();
  const wrap = $('aAuthDbAccounts');
  if (!accessData?.authDbFound) {
    wrap.innerHTML = `<span style="color:var(--muted);font-size:12px">${esc(t.authDbMissing)}</span>`;
    return;
  }
  const accounts = accessData.authAccounts || [];
  if (!accounts.length) {
    wrap.innerHTML = `<span style="color:var(--muted);font-size:12px">${esc(t.authDbEmpty)}</span>`;
    return;
  }
  const lowerAdmins = new Set(accessDraft.adminAccounts.map(a => a.toLowerCase()));
  wrap.innerHTML = accounts.map(acc => {
    const isAdded = lowerAdmins.has(acc.toLowerCase());
    return `<button type="button" class="qchip ${isAdded ? 'active' : ''}" data-add-db-acc="${esc(acc)}">${isAdded ? '✓ ' : '+ '}${esc(acc)}</button>`;
  }).join('');
  wrap.querySelectorAll('[data-add-db-acc]').forEach(btn => {
    btn.onclick = () => {
      const name = btn.dataset.addDbAcc;
      if (!accessDraft.adminAccounts.some(a => a.toLowerCase() === name.toLowerCase())) {
        accessDraft.adminAccounts.push(name);
        renderAccessAll();
      }
    };
  });
}

function currentCmdList() {
  return accessDraft.firewallMode === 'blacklist' ? accessDraft.blacklistCommands : accessDraft.whitelistCommands;
}

function hasLegacyPetlootRule() {
  return (accessDraft.whitelistCommands || []).some(
    c => String(c || '').trim().replace(/^\/+/, '').toLowerCase() === 'petloot'
  );
}

function removeLegacyPetlootRule() {
  const before = (accessDraft.whitelistCommands || []).length;
  accessDraft.whitelistCommands = (accessDraft.whitelistCommands || []).filter(
    c => String(c || '').trim().replace(/^\/+/, '').toLowerCase() !== 'petloot'
  );
  if (accessDraft.whitelistCommands.length === before) return;
  renderCommandChips();
  if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
    studioNav.refresh('access');
  }
  if (typeof toast === 'function') toast(AT().v1403LegacyRemoved);
}

function renderV1403CommandProtection() {
  const t = AT();
  const titleEl = $('v1403Title');
  if (!titleEl) return;
  titleEl.textContent = t.v1403Title;
  const mainEl = $('v1403Main');
  if (mainEl) mainEl.textContent = t.v1403Main;
  const secondEl = $('v1403Second');
  if (secondEl) secondEl.textContent = t.v1403Second;
  const moreEl = $('v1403More');
  if (moreEl) moreEl.textContent = t.v1403More;
  const countEl = $('v1403Count');
  if (countEl) countEl.textContent = String(V1403_PROTECTED_COMMANDS.length);

  const fwOn = !!accessDraft.commandFirewallEnabled;
  const statusEl = $('v1403Status');
  if (statusEl) {
    statusEl.className = fwOn ? 'badge ok' : 'badge warn';
    statusEl.textContent = fwOn ? t.v1403StatusOn : t.v1403StatusOff;
  }
  const noteEl = $('v1403Note');
  if (noteEl) noteEl.textContent = fwOn ? t.v1403NoteOn : t.v1403NoteOff;

  const legacyBox = $('v1403LegacyBox');
  const legacyText = $('v1403LegacyText');
  if (legacyText) legacyText.textContent = t.v1403LegacyWarn;
  if (legacyBox) legacyBox.hidden = !hasLegacyPetlootRule();

  const thCmd = $('v1403ThCmd');
  if (thCmd) thCmd.textContent = t.v1403ThCmd;
  const thArea = $('v1403ThArea');
  if (thArea) thArea.textContent = t.v1403ThArea;
  const thPolicy = $('v1403ThPolicy');
  if (thPolicy) thPolicy.textContent = t.v1403ThPolicy;

  const tbody = $('v1403Rows');
  if (tbody) {
    const rows = V1403_PROTECTED_COMMANDS.map(entry => {
      const tr = document.createElement('tr');
      const tdCmd = document.createElement('td');
      const code = document.createElement('code');
      code.textContent = '/' + entry.cmd;
      tdCmd.append(code);

      const tdArea = document.createElement('td');
      tdArea.textContent = t[entry.areaKey];

      const tdPol = document.createElement('td');
      const badge = document.createElement('span');
      badge.className = fwOn ? 'badge ok' : 'badge warn';
      badge.textContent = fwOn ? t.v1403PolicyOn : t.v1403PolicyOff;
      tdPol.append(badge);

      tr.append(tdCmd, tdArea, tdPol);
      return tr;
    });
    if (typeof tbody.replaceChildren === 'function') {
      tbody.replaceChildren(...rows);
    } else {
      while (tbody.firstChild) tbody.removeChild(tbody.firstChild);
      tbody.append(...rows);
    }
  }
}

function renderBugPolicy() {
  const rule = accessDraft.bugCommandAccess || 'firewall';
  const safety = !accessDraft.adminAccounts.length && !accessDraft.allowLockoutWithEmptyAdmins;
  const listed = currentCmdList().some(c => c.trim().toLowerCase() === 'bug');
  const inherited = !accessDraft.commandFirewallEnabled || safety ||
    (accessDraft.firewallMode === 'blacklist' ? !listed : listed);
  const allowed = rule === 'firewall' ? inherited : rule === 'all';
  $('aBugStatus').textContent = allowed ? AT().bugAllowed : AT().bugBlocked;
}

function renderCommandChips() {
  renderBugPolicy();
  const list = currentCmdList();
  const wrap = $('aCmdChips');
  wrap.innerHTML = list.map((cmd, idx) =>
    `<span class="danger-chip"><span>/${esc(cmd)}</span><button type="button" data-rm-cmd="${idx}">×</button></span>`
  ).join('');
  wrap.querySelectorAll('[data-rm-cmd]').forEach(btn => {
    btn.onclick = () => {
      list.splice(Number(btn.dataset.rmCmd), 1);
      renderCommandChips();
    };
  });
  renderV1403CommandProtection();
}

function renderAuditLog() {
  const t = AT();
  const tbody = $('aAuditLogBody');
  const rows = accessData?.auditLog || [];
  if (!rows.length) {
    tbody.innerHTML = `<tr><td colspan="5" style="color:var(--muted);text-align:center;padding:16px">${esc(t.logEmpty)}</td></tr>`;
    return;
  }
  tbody.innerHTML = rows.map(r => {
    const badge = r.status === 'blocked'
      ? `<span class="badge" style="color:var(--danger);border-color:rgba(229,83,75,.45)">${esc(t.stBlocked)}</span>`
      : `<span class="badge ok">${esc(t.stAdmin)}</span>`;
    return `<tr>
      <td style="white-space:nowrap;color:var(--muted)">${esc(r.timestamp)}</td>
      <td><strong>${esc(r.account)}</strong></td>
      <td>${esc(r.character)}</td>
      <td><code>${esc(r.command)}</code></td>
      <td>${badge}</td>
    </tr>`;
  }).join('');
}

function formatRevTime(utcStr) {
  if (!utcStr) return '—';
  const d = new Date(utcStr);
  if (Number.isNaN(d.getTime())) return utcStr;
  return d.toISOString().replace('T', ' ').slice(0, 19);
}

function renderRevisions() {
  const t = AT();
  const tbody = $('aRevisionsBody');
  const badge = $('aRevCountBadge');
  const errBox = $('aRevErrBox');
  const errText = $('aRevErrText');
  const wrap = $('aRevisionsTableWrap');
  if (badge) badge.textContent = t.revCountBadge(accessRevisions.length, accessRevisionsMax);
  if (errText) errText.textContent = t.revLoadErr;
  if (errBox) errBox.classList.toggle('hidden', !accessRevisionsFailed);
  if (wrap) wrap.classList.toggle('hidden', accessRevisionsFailed);
  if (!tbody || accessRevisionsFailed) return;
  if (!accessRevisions.length) {
    tbody.innerHTML = `<tr><td colspan="5" style="color:var(--muted);text-align:center;padding:16px">${esc(t.revEmpty)}</td></tr>`;
    return;
  }
  tbody.innerHTML = accessRevisions.map((rev, idx) => {
    const sec = t.revSections[rev.section] || rev.section || 'system';
    const rsn = t.revReasons[rev.reason] || rev.reason || 'save';
    const shortId = String(rev.id || '').slice(0, 14) || ('#' + (accessRevisions.length - idx));
    const tag = rev.isSafety
      ? ` <span class="badge warn">${esc(t.revSafetyTag)}</span>`
      : rev.reason === 'initial'
        ? ` <span class="badge">${esc(t.revInitialTag)}</span>`
        : '';
    return `<tr>
      <td style="white-space:nowrap"><span class="bsu-rev-id" title="${esc(rev.id || '')}">${esc(shortId)}</span></td>
      <td style="white-space:nowrap;color:var(--muted)"><code>${esc(formatRevTime(rev.createdUtc))}</code></td>
      <td><strong>${esc(sec)}</strong> <span style="color:var(--muted);font-size:12px">(${esc(rsn)})</span>${tag}</td>
      <td><span class="badge">${Number(rev.activeEditsCount || 0)}</span></td>
      <td><button type="button" class="btn-sm" data-rev-restore="${esc(rev.id)}" ${revBusy ? 'disabled' : ''}>${esc(t.revBtnRestore)}</button></td>
    </tr>`;
  }).join('');
  tbody.querySelectorAll('[data-rev-restore]').forEach(btn => {
    btn.onclick = () => restoreRevisionById(btn.dataset.revRestore);
  });
}

async function restoreRevisionById(id) {
  const rev = accessRevisions.find(x => x.id === id);
  if (!rev || revBusy) return;
  const t = AT();
  const sec = `${t.revSections[rev.section] || rev.section} · ${t.revReasons[rev.reason] || rev.reason}`;
  if (!(await bsConfirm(t.revConfirmRestore(formatRevTime(rev.createdUtc), sec), {
    title: t.revConfirmTitle,
    okText: t.revConfirmOk,
    cancelText: t.revConfirmCancel,
    danger: true,
  }))) return;
  revBusy = true;
  renderRevisions();
  try {
    const r = await apiRequest('/api/revisions/restore', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'X-BS-SaveStates': '1', 'X-BS-Sandbox': '1' },
      body: JSON.stringify({ id }),
    });
    if (!r.ok) {
      if (r.code !== 'stash_owner_required' && r.code !== 'lockout')
        toast(t.revRestoreErr(window.bsItemRules?.error(r.code) || r.data?.error || 'HTTP ' + (r.status || '?')));
      return;
    }
    accessRevisions = r.data?.revisions || [];
    await loadAccess(true);
    if (typeof reloadTabsAfterPreset === 'function') await reloadTabsAfterPreset('all', true);
    toast(t.revRestoredToast);
  } finally {
    revBusy = false;
    renderRevisions();
  }
}

function renderDetectedIps() {
  const ips = accessData?.network?.localIps || [];
  const wrap = $('aDetectedIps');
  if (!ips.length) {
    wrap.innerHTML = '';
    return;
  }
  wrap.innerHTML = `<span style="font-size:12px;color:var(--muted);margin-right:6px">${esc(AT().detectedIps)}</span>` +
    ips.map(ip => `<button type="button" class="qchip" data-pick-ip="${esc(ip)}">${esc(ip)}</button>`).join('');
  wrap.querySelectorAll('[data-pick-ip]').forEach(btn => {
    btn.onclick = () => {
      $('aHostIp').value = btn.dataset.pickIp;
      accessDraft.publicHostHint = btn.dataset.pickIp;
      renderConnectGuide();
    };
  });
}

function switchConnMode(mode, opts = {}) {
  const valid = mode === 'vpn' ? 'vpn' : 'porthole';
  accessConnMode = valid;
  if (opts.persist !== false && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', 'accessConnMode', valid);
  renderConnectGuide();
  document.querySelectorAll('#aSubConnect [data-cmode]').forEach(b => b.classList.toggle('active', b.dataset.cmode === valid));
  $('aConnPortholePane').classList.toggle('hidden', valid !== 'porthole');
  $('aConnVpnPane').classList.toggle('hidden', valid !== 'vpn');
}

function buildConnectTexts() {
  const t = AT();
  const ru = lang === 'ru';
  const net = accessData?.network || {}, p = net.portal || {};
  const adminPort = net.port || 7075;
  const saved = p.enabled && p.running && p.port && p.port !== adminPort && ![7000, 20495].includes(p.port);
  const portalPort = saved && accessDraft.portalPortEnabled && Number(accessDraft.portalPort) === p.port ? p.port : null;
  const host = $('aHostIp').value.trim();
  const validIp = host.split('.').length === 4 && host.split('.').every(v => /^(0|[1-9]\d{0,2})$/.test(v) && +v < 256);
  const ip = validIp ? host : '<IPv4>';
  const vpnPortal = !!(portalPort && p.listeningExternal);
  const portalUrl = !portalPort ? t.noGuest : !vpnPortal ? t.localGuest : !validIp ? t.badHost : `http://${ip}:${portalPort}/portal`;
  const portholePortalUrl = portalPort ? `http://127.0.0.1:${portalPort}/portal` : t.noGuest;
  const launch = 'powershell -File .\\scripts\\dev\\live.ps1 -ClientOnly';
  const portholeLaunch = (ru
    ? 'Подключите игровые порты Porthole на этом ПК, затем из корня LocalExile выполните'
    : 'Connect the local Porthole game ports, then run this from the LocalExile root') + '\n' + launch;
  const launchCmd = (ru
    ? `Хост ${ip}. Для -ClientOnly нужны локальные подключения к его игровым портам 12995, 20493 и 6112. После настройки переадресации выполните из корня LocalExile`
    : `Host ${ip}. For -ClientOnly, forward game ports 12995, 20493 and 6112 to local ports first. Run this from the LocalExile root`) + '\n' + launch;
  const excluded = [adminPort, 7000, 20495];
  const ports = [12995, 8080, 20493, 6112, 6113].filter(port => !excluded.includes(port));
  const confSnippet = [
    `Login.BindAddress = ${ip}`, 'Login.Port = 20493',
    `Gateway.BindAddress = ${ip}`, 'Gateway.Port = 6112',
    `Gateway.PublicAddress = ${ip}`, `Chat.BindAddress = ${ip}`, 'Chat.Port = 6113',
    (ru ? '# Игровые порты TCP для доверенной сети — ' : '# Game TCP ports on the trusted network — ') + ports.join(', '),
    vpnPortal && (ru ? '# Чтение портала — ' : '# Read-only portal — ') + portalPort
  ].filter(Boolean).join('\n');
  const porthole = accessConnMode === 'porthole';
  const full = [
    `${accessDraft.portalTitle || 'LocalExile'} · ${porthole ? 'Porthole' : 'VPN / LAN'}`,
    porthole ? portholePortalUrl : portalUrl,
    porthole ? t.portholeNote : (ru ? 'Подключитесь к той же сети VPN или LAN.' : 'Join the same VPN or LAN.'),
    porthole && (ru ? 'Доступ для друзей по TCP — ' : 'Share these TCP ports with friends — ') + [...ports, portalPort].filter(Boolean).join(', '),
    (ru ? 'Оставьте закрытыми служебные порты — ' : 'Keep these internal ports private — ') + excluded.join(', '),
    porthole ? portholeLaunch : launchCmd,
    !porthole && t.connConfTitle, !porthole && confSnippet
  ].filter(Boolean).join('\n');
  return { adminPort, portalPort, portalUrl, portholePortalUrl, portholeLaunch, launchCmd, confSnippet, full, validIp, vpnPortal, excluded };
}

function renderConnectGuide() {
  const g = buildConnectTexts();
  const ru = lang === 'ru';
  const shareRows = [
    ['12995', ru ? 'Patch TCP (пропуск патчера клиента)' : 'Patch TCP (client patch handshake)'],
    ['8080', ru ? 'Patch Web (gateway_list.txt)' : 'Patch Web (gateway_list.txt)'],
    ['20493', ru ? 'Login / Auth сервер' : 'Login / Auth server'],
    ['6112', ru ? 'Gateway (игровой сервер)' : 'Gateway (game server)'],
    ['6113', ru ? 'Chat сервер' : 'Chat server'],
    ...(g.portalPort ? [[String(g.portalPort), ru ? 'Гостевой портал · только чтение' : 'Guest portal · read only']] : []),
  ].filter(([port]) => !g.excluded.includes(Number(port)));
  $('btnACopyPortholePortal').disabled = !g.portalPort;
  $('btnACopyPortal').disabled = !g.vpnPortal || !g.validIp;
  $('btnACopyConf').disabled = $('btnACopyLaunch').disabled = !g.validIp;
  $('btnACopyFullGuide').disabled = accessConnMode === 'vpn' && !g.validIp;
  const blockRows = [
    [String(g.adminPort), ru ? 'Админка Balance Studio (редактирование баланса)' : 'Balance Studio Admin (balance editing)'],
    ['7000', ru ? 'Dev host (служебный)' : 'Dev host (internal)'],
    ['20495', ru ? 'AuthControl (внутренний канал Gateway ↔ Auth)' : 'AuthControl (internal Gateway ↔ Auth)'],
  ];
  $('aPortholeShareBody').innerHTML = shareRows.map(([p, r]) => `<tr><td><code>${esc(p)}</code></td><td>${esc(r)}</td></tr>`).join('');
  $('aPortholeBlockBody').innerHTML = blockRows.map(([p, r]) => `<tr><td><code style="color:var(--danger)">${esc(p)}</code></td><td>${esc(r)}</td></tr>`).join('');
  $('aPortholePortalCode').textContent = g.portholePortalUrl;
  $('aPortholeLaunchCode').textContent = g.portholeLaunch;

  $('aConnPortalCode').textContent = g.portalUrl;
  $('aConnLaunchCode').textContent = g.launchCmd;
  $('aConnConfCode').textContent = g.confSnippet;
}

async function saveAccess() {
  const adminPort = accessData?.network?.port || 7075;
  const pEnabled = $('aPortalPortEnabled').checked;
  if (!validNumbers([$('aPortalPort')])) return;
  const pPort = $('aPortalPort').valueAsNumber;
  if (pEnabled && pPort === adminPort) {
    toast(AT().toastPortConflict);
    return;
  }

  accessDraft.commandFirewallEnabled = $('aFirewallEnabled').checked;
  accessDraft.allowLockoutWithEmptyAdmins = $('aAllowEmptyAdmins').checked;
  accessDraft.firewallMode = $('aFirewallMode').value;
  accessDraft.respecCommandAccess = $('aRespecAccess').value || 'off';
  accessDraft.bugCommandAccess = $('aBugAccess').value || 'firewall';
  accessDraft.inGameLanguage = $('aInGameLang').value === 'ru' ? 'ru' : 'en';
  accessDraft.listenExternal = $('aListenExternal').checked;
  accessDraft.bypassPasswordOnLocalhost = $('aBypassLocal').checked;
  accessDraft.portalPortEnabled = pEnabled;
  accessDraft.portalPort = pPort;
  accessDraft.portalTitle = $('aPortalTitle').value.trim() || 'LocalExile';
  accessDraft.portalWelcome = $('aPortalWelcome').value.trim();
  accessDraft.publicHostHint = $('aHostIp').value.trim();

  const snapshot = JSON.stringify(accessDraft);
  const r = await apiRequest('/api/access/save', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: snapshot,
  });
  if (!r.ok) return;
  if (JSON.stringify(accessDraft) === snapshot) setAccessConfig(r.data);
  else accessData = r.data;
  if (r.data.rebinding) {
    toast(AT().toastRebinding, 'info');
    setTimeout(async () => {
      await loadAccess(true);
      toast(AT().toastSaved, 'ok');
    }, 350);
  } else {
    if (!r.data.config?.bypassPasswordOnLocalhost && r.data.config?.hasPassword) updateAuthUI(await checkAuthStatus());
    toast(AT().toastSaved);
  }
  loadRevisions();
}

async function resetAccess() {
  const r = await apiRequest('/api/access/reset', { method: 'POST' });
  if (!r.ok) return;
  setAccessConfig(r.data);
  if (r.data.rebinding) {
    toast(AT().toastRebinding, 'info');
    setTimeout(async () => {
      await loadAccess(true);
      toast(AT().toastReset, 'ok');
    }, 350);
  } else {
    toast(AT().toastReset);
  }
  loadRevisions();
}

function applyLangAccess() {
  if (lastAuthStatus) updateAuthUI(lastAuthStatus);
  const t = AT();
  $('lblAccessPageTitle').textContent = t.pageTitle;
  $('lblAccessPageSub').textContent = t.pageSub;
  $('btnSaveAccess').textContent = t.save;
  $('btnResetAccess').textContent = t.reset;
  $('aSubBtnFirewall').textContent = t.subFirewall;
  $('aSubBtnWeb').textContent = t.subWeb;
  $('aSubBtnConnect').textContent = t.subConnect;
  $('aSubBtnStash').textContent = t.subStash;

  $('lblAFwTitle').textContent = t.fwTitle;
  $('lblAFwEnabled').textContent = t.fwEnabled;
  $('hlpAFw').textContent = t.fwHlp;
  $('aEmptyAdminsWarnText').textContent = t.fwEmptyWarn;
  $('lblAExceptions').textContent = lang === 'ru' ? 'Исключения' : 'Exceptions';
  $('lblAAllowEmpty').textContent = t.fwAllowEmpty;
  $('lblABugAccess').textContent = t.bugTitle;
  $('optABugFirewall').textContent = t.bugFirewall;
  $('optABugOff').textContent = t.respecOff;
  $('optABugAdmins').textContent = t.respecAdmins;
  $('optABugAll').textContent = t.respecAll;
  $('hlpABugAccess').textContent = t.bugHelp;
  renderBugPolicy();
  $('lblARespecAccess').textContent = t.respecTitle;
  $('optARespecOff').textContent = t.respecOff;
  $('optARespecAdmins').textContent = t.respecAdmins;
  $('optARespecAll').textContent = t.respecAll;
  $('hlpARespecAccess').textContent = t.respecHlp;
  $('lblAInGameLang').textContent = t.inGameLangTitle;
  $('optAInGameLangEn').textContent = t.inGameLangEn;
  $('optAInGameLangRu').textContent = t.inGameLangRu;
  $('hlpAInGameLang').textContent = t.inGameLangHlp;
  $('lblAAdminsTitle').textContent = t.adminsTitle;
  $('hlpAAdmins').textContent = t.adminsHlp;
  $('aAdminInput').placeholder = t.adminPh;
  $('btnAAddAdmin').textContent = t.add;
  $('lblAAuthDbTitle').textContent = t.authDbTitle;
  $('btnARefreshDb').textContent = t.refresh;
  $('lblAModeTitle').textContent = t.modeTitle;
  $('optAModeWl').textContent = t.modeWhitelist;
  $('optAModeBl').textContent = t.modeBlacklist;
  $('aCmdInput').placeholder = t.cmdPh;
  $('btnAAddCmd').textContent = t.add;
  $('btnAResetCmdList').textContent = t.resetList;
  $('lblALogTitle').textContent = t.logTitle;
  $('btnARefreshLog').textContent = t.refresh;
  $('btnAClearLog').textContent = t.logClear;
  $('thATime').textContent = t.thTime;
  $('thAAcc').textContent = t.thAcc;
  $('thAChar').textContent = t.thChar;
  $('thACmd').textContent = t.thCmd;
  $('thAStatus').textContent = t.thStatus;

  $('lblANetTitle').textContent = t.netTitle;
  $('lblAListenExternal').textContent = t.netExternal;
  $('hlpAListenExternal').textContent = t.netExternalHlp;
  $('btnACopyNetsh').textContent = t.copy;
  $('lblAPassTitle').textContent = t.passTitle;
  $('aNewPassword').placeholder = t.passNewPh;
  $('aConfirmPassword').placeholder = t.passConfirmPh;
  $('btnASetPassword').textContent = t.btnSetPass;
  $('btnAClearPassword').textContent = t.btnClearPass;
  $('lblABypassLocal').textContent = t.bypassLocal;
  $('hlpABypassLocal').textContent = t.bypassLocalHlp;
  $('lblAPortalTitle').textContent = t.portalTitle;
  $('hlpAPortal').textContent = t.portalHlp;
  $('lblAPortalPortEnabled').textContent = t.lblPortalPortEnabled;
  $('hlpAPortalPort').textContent = t.hlpPortalPort;
  $('lblAPortalPortNum').textContent = t.lblPortalPortNum;
  $('lblAPortalName').textContent = t.lblPortalName;
  $('lblAPortalWelcome').textContent = t.lblPortalWelcome;
  $('aPortalWelcome').placeholder = t.portalWelcomePh;
  $('btnAOpenPortal').textContent = t.btnOpenPortal(accessDraft.portalPortEnabled ? (accessDraft.portalPort || 7076) : (accessData?.network?.port || 7075));

  $('lblAConnTitle').textContent = t.connTitle;
  $('hlpAConn').textContent = t.connHlp;
  $('aConnModePorthole').textContent = t.connModePorthole;
  $('aConnModeVpn').textContent = t.connModeVpn;
  $('aPortholeNote').textContent = t.portholeNote;
  $('lblAPortholeShareTitle').textContent = t.portholeShareTitle;
  $('lblAPortholeBlockTitle').textContent = t.portholeBlockTitle;
  $('thAPSharePort').textContent = t.thPort;
  $('thAPShareRole').textContent = t.thRole;
  $('thAPBlockPort').textContent = t.thPort;
  $('thAPBlockRole').textContent = t.thRole;
  $('lblAPortholePortal').textContent = t.portholePortalTitle;
  $('lblAPortholeLaunch').textContent = t.portholeLaunchTitle;
  $('btnACopyPortholePortal').textContent = t.copy;
  $('btnACopyPortholeLaunch').textContent = t.copy;

  $('lblAHostIp').textContent = t.lblHostIp;
  $('aHostIp').placeholder = t.hostIpPh;
  $('lblAConnPortal').textContent = t.connPortalTitle;
  $('lblAConnLaunch').textContent = t.connLaunchTitle;
  $('lblAConnConf').textContent = t.connConfTitle;
  $('btnACopyPortal').textContent = t.copy;
  $('btnACopyLaunch').textContent = t.copy;
  $('btnACopyConf').textContent = t.copy;
  $('btnACopyFullGuide').textContent = t.btnCopyGuide;

  // Stash Tabs subtab labels
  window.bsSandbox?.localize();
  $('lblAStashTargetTitle').textContent = t.stashTargetTitle;
  $('hlpAStashTarget').textContent = t.stashTargetHlp;
  if ($('btnAStashOpenInspector')) $('btnAStashOpenInspector').textContent = t.stashOpenInspector;
  $('btnAStashRefresh').textContent = t.refresh;
  $('lblAStashAccount').textContent = t.stashAccount;
  $('lblAStashLeague').textContent = t.stashLeague;
  $('lblAStashGrantTitle').textContent = t.stashGrantTitle;
  $('hlpAStashGrant').textContent = t.stashGrantHlp;
  $('lblAStashQuickTitle').textContent = t.stashQuickTitle;
  $('btnAStashQuickQuad').textContent = t.stashQuickQuad;
  $('btnAStashQuickPremium').textContent = t.stashQuickPremium;
  $('btnAStashQuickNormal4').textContent = t.stashQuickNormal4;
  $('btnAStashQuickCurrency').textContent = t.stashQuickCurrency;
  $('btnAStashQuickMap').textContent = t.stashQuickMap;
  $('lblAStashType').textContent = t.stashType;
  $('lblAStashCount').textContent = t.stashCount;
  $('lblAStashName').textContent = t.stashName;
  $('aStashName').placeholder = t.stashNamePh;
  $('lblAStashColor').textContent = t.stashColor;
  $('btnAStashGrant').textContent = t.stashBtnGrant;
  $('lblAStashListTitle').textContent = t.stashListTitle;
  $('thAStashNum').textContent = t.stashThNum;
  $('thAStashColor').textContent = t.stashThColor;
  $('thAStashName').textContent = t.stashThName;
  $('thAStashType').textContent = t.stashThType;
  $('thAStashItems').textContent = t.stashThItems;
  $('thAStashManage').textContent = t.stashActions;
  $('lblAStashOrganise').textContent = t.stashLayout;
  $('hlpAStashOrganise').textContent = t.stashLayoutHelp;
  $('lblStashPriced').textContent = t.includePriced;
  $('lblStashPublic').textContent = t.includePublic;
  $('lblStashSpecial').textContent = t.includeSpecial;
  $('btnAStashOrganise').textContent = t.stashOrganise;
  $('btnAStashUndo').textContent = t.stashUndo;
  if (!stashBusy) stashMessage('');

  const logoutBtn = $('btnLogoutHdr');
  if (logoutBtn) logoutBtn.textContent = t.logoutBtn;

  $('lblARevTitle').textContent = t.revTitle;
  $('btnARefreshRevisions').textContent = t.refresh;
  $('hlpARev').textContent = t.revHlp;
  if ($('aRevPublicNote')) $('aRevPublicNote').textContent = t.revPublicNote;
  if ($('btnARevRetry')) $('btnARevRetry').textContent = t.retry;
  if ($('thARevVer')) $('thARevVer').textContent = t.revThVer;
  $('thARevTime').textContent = t.revThTime;
  $('thARevSection').textContent = t.revThSection;
  $('thARevEdits').textContent = t.revThEdits;
  $('thARevAction').textContent = t.revThAction;
  renderRevisions();

  renderV1403CommandProtection();
  if (accessData) renderAccessAll();
  if (stashMeta) {
    renderStashSelectors();
    renderStashTypeOptions();
    renderStashColorChips();
    renderStashTable();
  }
}

// ---- Stash Tabs Subtab Logic ----

async function loadStashMeta(keepSelection = true) {
  try {
    const current = stashMetaRequests.begin();
    const r = await apiRequest('/api/access/stash/meta', { cache: 'no-store' }, current);
    if (!current() || !r.ok) return;
    stashMeta = r.data;
    $('aStashCount').max = String(stashMeta.maxGrantCount ?? 20);
    const accounts = stashMeta.accounts || [];
    if (!keepSelection || !stashSelectedAccount || !accounts.some(a => a.account.toLowerCase() === stashSelectedAccount.toLowerCase())) {
      stashSelectedAccount = accounts.length > 0 ? accounts[0].account : '';
      const accObj = accounts.find(a => a.account === stashSelectedAccount);
      stashSelectedLeague = accObj?.onlineLeague || accObj?.stashes?.[0]?.league || 'Standard';
    }
    renderStashSelectors();
    renderStashTypeOptions();
    renderStashColorChips();
    await loadStashList();
  } catch { }
}

function getSelectedStashAccountObj() {
  if (!stashMeta?.accounts) return null;
  return stashMeta.accounts.find(a => a.account.toLowerCase() === (stashSelectedAccount || '').toLowerCase()) || null;
}

function renderStashSelectors() {
  const t = AT();
  const accSel = $('aStashAccount');
  const lgSel = $('aStashLeague');
  const badge = $('aStashOnlineBadge');
  if (!accSel || !lgSel) return;

  const accounts = stashMeta?.accounts || [];
  accSel.replaceChildren();
  if (accounts.length === 0) {
    const opt = document.createElement('option');
    opt.value = '';
    opt.textContent = t.stashNoAccounts;
    accSel.appendChild(opt);
    stashSelectedAccount = '';
  } else {
    accounts.forEach(a => {
      const opt = document.createElement('option');
      opt.value = a.account;
      opt.textContent = a.online
        ? `${a.account} — ${t.stashOnlineTag(a.onlineCharacter || '?', a.onlineLeague || 'Standard')}`
        : a.account;
      if (a.account.toLowerCase() === stashSelectedAccount.toLowerCase()) opt.selected = true;
      accSel.appendChild(opt);
    });
    stashSelectedAccount = accSel.value;
  }

  const accObj = getSelectedStashAccountObj();
  if (badge) {
    if (!accObj) {
      badge.classList.add('hidden');
    } else if (accObj.online) {
      badge.className = 'badge ok';
      badge.textContent = t.stashOnlineTag(accObj.onlineCharacter || '?', accObj.onlineLeague || 'Standard');
    } else {
      badge.className = 'badge';
      badge.textContent = t.stashOfflineTag;
    }
  }

  // Build league dropdown: existing stashes first, then known leagues
  const existingMap = new Map();
  (accObj?.stashes || []).forEach(s => existingMap.set(s.league.toLowerCase(), s));
  const leagues = [];
  const seen = new Set();
  const pushLeague = lg => {
    if (!lg) return;
    const key = lg.toLowerCase();
    if (seen.has(key)) return;
    seen.add(key);
    const ex = existingMap.get(key);
    leagues.push({
      league: ex ? ex.league : lg,
      exists: !!ex?.exists,
      isOnline: !!ex?.isOnlineLeague || (accObj?.online && (accObj.onlineLeague || 'Standard').toLowerCase() === key),
    });
  };
  if (accObj?.onlineLeague) pushLeague(accObj.onlineLeague);
  (accObj?.stashes || []).forEach(s => pushLeague(s.league));
  (stashMeta?.knownLeagues || ['Standard']).forEach(pushLeague);

  if (!leagues.some(l => l.league.toLowerCase() === (stashSelectedLeague || '').toLowerCase())) {
    stashSelectedLeague = leagues[0]?.league || 'Standard';
  }

  lgSel.replaceChildren();
  leagues.forEach(l => {
    const opt = document.createElement('option');
    opt.value = l.league;
    const status = l.exists ? t.stashLeagueExists : t.stashLeagueNew;
    const onlineMark = l.isOnline ? ' ★' : '';
    opt.textContent = `${l.league}${onlineMark} (${status})`;
    if (l.league.toLowerCase() === stashSelectedLeague.toLowerCase()) opt.selected = true;
    lgSel.appendChild(opt);
  });
  stashSelectedLeague = lgSel.value || 'Standard';

  const note = $('aStashTargetNote');
  const selObj = leagues.find(l => l.league.toLowerCase() === stashSelectedLeague.toLowerCase());
  if (note) {
    if (accObj && selObj && !selObj.exists) {
      note.textContent = t.stashNotCreatedYet(selObj.league);
      note.classList.remove('hidden');
    } else {
      note.classList.add('hidden');
    }
  }
}

function renderStashTypeOptions() {
  const sel = $('aStashType');
  if (!sel || !stashMeta?.tabTypes) return;
  const prev = sel.value;
  sel.replaceChildren();
  stashMeta.tabTypes.forEach(tt => {
    const opt = document.createElement('option');
    opt.value = tt.code;
    opt.textContent = lang === 'en' ? tt.labelEn : tt.labelRu;
    sel.appendChild(opt);
  });
  if (prev && stashMeta.tabTypes.some(tt => tt.code === prev)) {
    sel.value = prev;
  } else if (stashMeta.tabTypes.some(tt => tt.code === 'premium')) {
    sel.value = 'premium';
  }
}

function renderStashColorChips() {
  const wrap = $('aStashColorChips');
  if (!wrap || !stashMeta?.colorPresets) return;
  const t = AT();
  wrap.replaceChildren();

  const defBtn = document.createElement('button');
  defBtn.type = 'button';
  defBtn.className = 'stash-color-chip' + (!stashSelectedColor ? ' active' : '');
  defBtn.textContent = t.stashColorDefault;
  defBtn.onclick = () => { stashSelectedColor = ''; renderStashColorChips(); };
  wrap.appendChild(defBtn);

  stashMeta.colorPresets.forEach(c => {
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'stash-color-chip' + (stashSelectedColor.toLowerCase() === c.hex.toLowerCase() ? ' active' : '');
    const dot = document.createElement('span');
    dot.className = 'stash-color-dot';
    dot.style.background = c.hex;
    const lbl = document.createElement('span');
    lbl.textContent = lang === 'en' ? c.nameEn : c.nameRu;
    btn.appendChild(dot);
    btn.appendChild(lbl);
    btn.onclick = () => { stashSelectedColor = c.hex; renderStashColorChips(); };
    wrap.appendChild(btn);
  });
}

async function loadStashList() {
  const current = stashListRequests.begin();
  resetStashSources();
  stashListData = null;
  stashPending = !!stashSelectedAccount;
  stashLoadFailed = false;
  renderStashTable();
  if (!stashPending) return;
  const q = new URLSearchParams({ account: stashSelectedAccount, league: stashSelectedLeague || 'Standard' });
  const r = await apiRequest('/api/access/stash/list?' + q.toString(), { cache: 'no-store' }, current);
  if (!current()) return;
  stashPending = false;
  stashLoadFailed = !r.ok;
  stashListData = r.ok ? r.data : null;
  renderStashTable();
}

function renderStashTable() {
  const t = AT();
  const badges = $('aStashSummaryBadges');
  const empty = $('aStashEmptyNote');
  const wrap = $('aStashTableWrap');
  const tbody = $('aStashTableBody');
  if (!badges || !empty || !wrap || !tbody) return;
  syncStashActions();

  badges.replaceChildren();
  tbody.replaceChildren();

  if (!stashSelectedAccount) {
    empty.textContent = t.stashEmptySelect;
    empty.classList.remove('hidden');
    wrap.classList.add('hidden');
    return;
  }

  if (!stashListData || !stashListData.exists) {
    empty.textContent = stashPending ? t.stashLoading : stashLoadFailed ? t.stashFailed : t.stashEmptyNone;
    empty.classList.remove('hidden');
    wrap.classList.add('hidden');
    return;
  }

  const visBadge = document.createElement('span');
  visBadge.className = 'badge ok';
  visBadge.textContent = t.stashVisibleBadge(stashListData.visibleCount || 0);
  badges.appendChild(visBadge);
  if (stashListData.countsComplete === false || ['unknown','stale'].includes(stashListData.undoStatus)) {
    const warning = document.createElement('span');
    warning.className = 'warn-banner';
    warning.textContent = stashListData.countsComplete === false ? t.stashIncomplete
      : stashListData.undoStatus === 'stale' ? t.stashStale : t.stashUndoUnknown;
    badges.append(warning);
  }

  if ((stashListData.hiddenChildCount || 0) > 0) {
    const hidBadge = document.createElement('span');
    hidBadge.className = 'badge';
    hidBadge.textContent = t.stashHiddenBadge(
      stashListData.hiddenChildCount,
      stashListData.mapChildCount || 0,
      stashListData.uniqueChildCount || 0, stashListData.breachChildCount || 0
    );
    badges.appendChild(hidBadge);
  }

  if ((stashListData.deletedCount || 0) > 0) {
    const delBadge = document.createElement('span');
    delBadge.className = 'badge';
    delBadge.textContent = t.stashDeletedBadge(stashListData.deletedCount);
    badges.appendChild(delBadge);
  }

  const tabs = stashListData.tabs || [];
  if (tabs.length === 0) {
    empty.textContent = t.stashEmptyNone;
    empty.classList.remove('hidden');
    wrap.classList.add('hidden');
    return;
  }

  empty.classList.add('hidden');
  wrap.classList.remove('hidden');

  tabs.forEach(tab => {
    const tr = document.createElement('tr');
    if (tab.isFolder) tr.classList.add('stash-folder');
    const tdNum = document.createElement('td');
    tdNum.style.color = 'var(--muted)';
    tdNum.textContent = String(tab.order);
    if (Number.isInteger(tab.index)) {
      const id = document.createElement('div');
      id.className = 'stash-affinities';
      id.textContent = 'ID ' + tab.index;
      tdNum.append(id);
    }

    const tdCol = document.createElement('td');
    const dot = document.createElement('span');
    dot.className = 'stash-color-dot';
    dot.style.background = tab.colorHex || 'var(--poe-unique-edge)';
    dot.title = tab.colorHex || '';
    tdCol.appendChild(dot);

    const tdName = document.createElement('td');
    tdName.style.fontWeight = '600';
    tdName.textContent = tab.name || '';
    if (tab.parent != null) tdName.classList.add('stash-child');
    if (tab.affinities) {
      const hints = t.stashAffinityLabels.filter((title, i) => title && (tab.affinities & (1 << i)));
      if (hints.length) {
        const detail = document.createElement('div');
        detail.className = 'stash-affinities';
        detail.textContent = t.stashAffinities + ' · ' + hints.join(', ');
        tdName.append(detail);
      }
    }
    if (tab.isPublic) {
      const pub = document.createElement('span');
      pub.className = 'badge';
      pub.style.marginLeft = '6px';
      pub.textContent = t.stashPublicTag;
      tdName.appendChild(pub);
    }

    const tdType = document.createElement('td');
    tdType.style.color = 'var(--muted)';
    tdType.textContent = lang === 'en' ? (tab.typeLabelEn || tab.typeName) : (tab.typeLabelRu || tab.typeName);

    const tdItems = document.createElement('td');
    tdItems.style.textAlign = 'right';
    tdItems.textContent = stashListData.countsComplete === false || tab.itemCount == null ? t.stashUnknown : String(tab.itemCount);
    if ((tab.childPageCount || 0) > 0) {
      const sub = document.createElement('span');
      sub.style.fontSize = '11px';
      sub.style.color = 'var(--muted)';
      sub.style.marginLeft = '6px';
      sub.textContent = `(${t.stashSubPages(tab.childPageCount)})`;
      tdItems.appendChild(sub);
    }

    tr.appendChild(tdNum);
    tr.appendChild(tdCol);
    tr.appendChild(tdName);
    tr.appendChild(tdType);
    tr.appendChild(tdItems);
    const edit = document.createElement('td');
    const remove = document.createElement('button');
    remove.type = 'button';
    remove.className = 'btn sm ghost';
    remove.textContent = t.stashRemove;
    remove.setAttribute('aria-label', t.stashRemove + ' · ' + tab.name);
    remove.title = tab.canRemove ? remove.getAttribute('aria-label') : t.stashRemoveHelp;
    remove.disabled = stashBusy || !tab.canRemove;
    remove.dataset.stashRemove = String(tab.index);
    remove.onclick = () => editStash('remove-tab', tab);
    edit.append(remove);
    tr.append(edit);
    tbody.appendChild(tr);
  });
}

const stashSourceKeys = ['Priced', 'Public', 'Special'];
function resetStashSources() {
  for (const key of stashSourceKeys) $('aStashInclude' + key).checked = false;
}
function syncStashActions() {
  const active = !!stashListData?.exists && !!stashListData.savesOpen && !stashPending && !stashBusy;
  for (const key of stashSourceKeys) $('aStashInclude' + key).disabled = !active;
  $('btnAStashOrganise').disabled = !active;
  $('btnAStashUndo').textContent = stashListData?.undoStatus === 'stale' ? AT().stashStale : AT().stashUndo;
  $('btnAStashUndo').disabled = !active || !stashListData?.undoStamp;
  $('btnAStashUndo').title = stashListData?.undoStamp ? AT().stashUndo : AT().stashNoUndo;
  for (const id of ['aStashAccount', 'aStashLeague', 'btnAStashRefresh', 'btnAStashGrant']) $(id).disabled = stashBusy;
  document.querySelectorAll('#aSubStash [id^="btnAStashQuick"]').forEach(btn => { btn.disabled = stashBusy; });
}

function stashMessage(text, error = false) {
  const box = $('aStashActionStatus');
  box.className = text ? (error ? 'warn-banner' : 'ok-banner') : 'hidden';
  box.textContent = text;
}

async function editStash(op, tab = null) {
  if (stashBusy || stashPending || !stashListData?.exists || !stashSelectedAccount) return;
  const state = stashListData, account = stashSelectedAccount, league = stashSelectedLeague || 'Standard';
  const sameTarget = () => account === stashSelectedAccount && league === (stashSelectedLeague || 'Standard');
  const title = op === 'organise' ? AT().stashOrganise : op === 'undo' ? AT().stashUndo : AT().stashRemove;
  const url = '/api/access/stash/' + op;
  const post = fields => apiRequest(url, { method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ account, league, ...fields }), silentError: true });
  const scope = op === 'organise' ? Object.fromEntries(stashSourceKeys.map(k => ['include' + k, $('aStashInclude' + k).checked])) : {};
  resetStashSources();
  let expected = tab?.stamp || state.undoStamp;
  stashBusy = true;
  stashMessage('');
  $('aStashResultBanner').classList.add('hidden');
  renderStashTable();
  try {
    let prompt;
    if (op === 'organise') {
      stashMessage(AT().stashCalc);
      const preview = await post({ dryRun: true, ...scope });
      if (!sameTarget()) return;
      if (!preview.ok) { stashMessage(preview.message || AT().stashFailed, true); return; }
      expected = preview.data.stamp;
      const t = AT();
      const rows = (preview.data.protectedSources || []).map(r => {
        const why = [r.priced && t.pricedSource, r.public && t.publicSource, r.special && t.specialSource].filter(Boolean).join(', ');
        return (r.included ? t.moving : t.skipping) + ' #' + r.tab + ' ' + r.name + ' · ' + why + ' · ' + r.stacks;
      });
      prompt = [t.stashWillMove(state.stashKey, preview.data), ...rows].join('\n');
      stashMessage('');
    } else if (op === 'undo') {
      const check = await apiRequest('/api/access/stash/list?' + new URLSearchParams({ account, league }), { cache: 'no-store' });
      if (!sameTarget() || !check.ok) return;
      if (!expected || check.data.undoStamp !== expected) {
        stashListData = check.data;
        stashMessage(check.data.undoStatus === 'unknown' ? AT().stashUndoUnknown : AT().stashStale, true);
        return;
      }
      prompt = AT().stashWillUndo(state.stashKey);
    } else {
      if (!tab?.canRemove) return;
      prompt = AT().stashWillRemove(state.stashKey, tab.name);
    }
    if (!expected || !(await bsConfirm(prompt, { title, okText: title })) || !sameTarget() || state !== stashListData) return;
    stashMessage(AT().stashWorking);
    const result = await post({ tab: tab?.index, confirm: true, expected, ...scope });
    if (!sameTarget()) return;
    if (!result.ok) {
      stashMessage(result.message || AT().stashFailed, true);
      if (result.code === 'stash_changed' || result.code === 'stash_not_empty') await loadStashList();
      return;
    }
    const t = AT();
    const done = op === 'undo' ? t.stashUndone : op === 'organise' ? t.stashOrganised : t.stashRemoved;
    stashMessage(done + (result.data.depositReset ? ' ' + t.stashDepositReset : '') + (result.data.deliveryStatus === 'saved_pending_refresh' ? ' ' + t.stashRefreshLater : ''));
    if (result.data.stash?.ok) stashListData = result.data.stash;
    else await loadStashList();
  } finally {
    stashBusy = false;
    renderStashTable();
  }
}

async function grantStashTabs(overrideOpts) {
  if (stashBusy) return;
  const t = AT();
  if (!stashSelectedAccount) {
    toast(t.stashEmptySelect);
    return;
  }

  const typeCode = overrideOpts?.type || $('aStashType').value;
  if (!overrideOpts && !validNumbers([$('aStashCount')])) return;
  const count = overrideOpts?.count ?? $('aStashCount').valueAsNumber;
  const account = stashSelectedAccount, league = stashSelectedLeague;
  stashListRequests.cancel();
  stashMetaRequests.cancel();
  const name = overrideOpts ? '' : ($('aStashName').value || '').trim();
  const colorHex = overrideOpts ? '' : (stashSelectedColor || '');

  stashBusy = true;
  syncStashActions();
  stashMessage('');
  const grantBtn = $('btnAStashGrant');
  if (grantBtn) grantBtn.disabled = true;

  try {
    const r = await apiRequest('/api/access/stash/grant', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        account: stashSelectedAccount,
        league: stashSelectedLeague || 'Standard',
        type: typeCode,
        count,
        name: name || null,
        colorHex: colorHex || null,
      }),
    });
    const j = r.data;
    if (account !== stashSelectedAccount || league !== stashSelectedLeague) {
      if (r.ok) { toast(AT().stashToastGranted(j.addedCount, j.account)); await loadStashMeta(true); }
      return;
    }
    const banner = $('aStashResultBanner');
    if (!r.ok || !j?.ok) {
      if (banner) {
        banner.className = 'warn-banner';
        banner.textContent = t.stashGrantErr(r.message || j?.error || 'HTTP ' + r.status);
        banner.classList.remove('hidden');
      }
      return;
    }

    const label = lang === 'en' ? (j.typeLabelEn || typeCode) : (j.typeLabelRu || typeCode);
    const names = (j.addedTabs || []).map(x => x.name).join(', ');
    let msg = j.deliveryStatus === 'online_synced'
      ? t.stashGrantOkOnline(j.addedCount, label, names, j.onlineCharacter)
      : j.deliveryStatus === 'online_other_league'
        ? t.stashGrantOkOtherLeague(j.addedCount, label, names, j.league)
        : t.stashGrantOkOffline(j.addedCount, label, names, j.league);
    if (j.deliveryStatus === 'saved_pending_refresh') msg = t.stashRefreshLater;
    if (j.uniqueChildrenNote) msg += ' ' + t.stashUniqueNote;

    if (banner) {
      banner.className = 'ok-banner';
      banner.textContent = msg;
      banner.classList.remove('hidden');
    }
    if (!overrideOpts) $('aStashName').value = '';

    if (j.stash) {
      stashListData = j.stash;
      renderStashTable();
    }
    await loadStashMeta(true);
    toast(t.stashToastGranted(j.addedCount, j.account));
  } finally {
    stashBusy = false;
    if (stashPending && account === stashSelectedAccount && league === stashSelectedLeague) loadStashList();
    if (grantBtn) grantBtn.disabled = false;
    renderStashTable();
  }
}

function wireAccessEvents() {
  document.querySelectorAll('[data-asub]').forEach(b => {
    b.onclick = () => switchAccessSub(b.dataset.asub);
  });

  // Stash Tabs subtab events
  $('btnAStashRefresh').onclick = () => loadStashMeta(true);
  if ($('btnAStashOpenInspector')) {
    $('btnAStashOpenInspector').onclick = () => {
      if (typeof switchTab === 'function') switchTab('access', undefined, { v14: 'inspect', force: true });
    };
  }
  $('aStashAccount').onchange = () => {
    stashSelectedAccount = $('aStashAccount').value;
    const accObj = getSelectedStashAccountObj();
    stashSelectedLeague = accObj?.onlineLeague || accObj?.stashes?.[0]?.league || 'Standard';
    $('aStashResultBanner').classList.add('hidden');
    stashMessage('');
    renderStashSelectors();
    loadStashList();
  };
  $('aStashLeague').onchange = () => {
    stashSelectedLeague = $('aStashLeague').value || 'Standard';
    $('aStashResultBanner').classList.add('hidden');
    stashMessage('');
    renderStashSelectors();
    loadStashList();
  };
  window.addEventListener('focus', () => {
    if (stashListData?.undoStamp && !stashBusy && !stashPending && $('aSubStash').getClientRects().length) loadStashList();
  });
  $('btnAStashOrganise').onclick = () => editStash('organise');
  $('btnAStashUndo').onclick = () => editStash('undo');
  $('btnAStashGrant').onclick = () => grantStashTabs(null);
  $('btnAStashQuickQuad').onclick = () => grantStashTabs({ type: 'quad', count: 1 });
  $('btnAStashQuickPremium').onclick = () => grantStashTabs({ type: 'premium', count: 1 });
  $('btnAStashQuickNormal4').onclick = () => grantStashTabs({ type: 'normal', count: 4 });
  $('btnAStashQuickCurrency').onclick = () => grantStashTabs({ type: 'currency', count: 1 });
  $('btnAStashQuickMap').onclick = () => grantStashTabs({ type: 'map', count: 1 });

  const saveAccessAction = async () => {
    $('btnSaveAccess').disabled = true;
    try { await saveAccess(); } finally { $('btnSaveAccess').disabled = false; }
  };
  $('btnSaveAccess').onclick = saveAccessAction;
  studioNav.register('access', {
    save: saveAccessAction,
    discard: async () => { if (accessData) setAccessConfig(accessData); }
  });
  $('btnResetAccess').onclick = async () => {
    if (!(await bsConfirm(lang === 'ru' ? 'Сбросить настройки доступа и портала по умолчанию?' : 'Restore default access and portal settings?'))) return;
    await resetAccess();
  };

  $('aFirewallEnabled').onchange = () => {
    accessDraft.commandFirewallEnabled = $('aFirewallEnabled').checked;
    renderAccessAll();
  };
  $('aAllowEmptyAdmins').onchange = () => {
    accessDraft.allowLockoutWithEmptyAdmins = $('aAllowEmptyAdmins').checked;
    renderBugPolicy();
  };
  $('aFirewallMode').onchange = () => {
    accessDraft.firewallMode = $('aFirewallMode').value;
    renderAccessAll();
  };
  $('aBugAccess').onchange = () => {
    accessDraft.bugCommandAccess = $('aBugAccess').value || 'firewall';
    renderBugPolicy();
  };
  $('aRespecAccess').onchange = () => {
    accessDraft.respecCommandAccess = $('aRespecAccess').value || 'off';
  };
  $('aInGameLang').onchange = () => {
    accessDraft.inGameLanguage = $('aInGameLang').value === 'ru' ? 'ru' : 'en';
  };

  const addAdmin = () => {
    const v = ($('aAdminInput').value || '').trim();
    if (!v) return;
    if (!accessDraft.adminAccounts.some(a => a.toLowerCase() === v.toLowerCase())) {
      accessDraft.adminAccounts.push(v);
    }
    $('aAdminInput').value = '';
    renderAccessAll();
  };
  $('btnAAddAdmin').onclick = addAdmin;
  $('aAdminInput').onkeydown = e => { if (e.key === 'Enter') addAdmin(); };

  const addCmd = () => {
    const v = ($('aCmdInput').value || '').trim().replace(/^\/+/, '').trim().split(/\s+/)[0].toLowerCase();
    if (!v) return;
    const list = currentCmdList();
    if (!list.some(c => c.toLowerCase() === v)) list.push(v);
    $('aCmdInput').value = '';
    renderCommandChips();
  };
  $('btnAAddCmd').onclick = addCmd;
  $('aCmdInput').onkeydown = e => { if (e.key === 'Enter') addCmd(); };

  $('btnAResetCmdList').onclick = () => {
    if (!accessData?.defaults) return;
    if (accessDraft.firewallMode === 'blacklist')
      accessDraft.blacklistCommands = [...(accessData.defaults.blacklist || [])];
    else
      accessDraft.whitelistCommands = [...(accessData.defaults.whitelist || [])];
    renderCommandChips();
  };
  const btnRemoveLegacy = $('v1403Second');
  if (btnRemoveLegacy) btnRemoveLegacy.onclick = removeLegacyPetlootRule;

  $('btnARefreshDb').onclick = loadAccess;
  $('btnARefreshLog').onclick = loadAccess;
  $('btnAClearLog').onclick = async () => {
    const r = await apiRequest('/api/access/log/clear', { method: 'POST' });
    if (!r.ok) return;
    const j = r.data;
    if (accessData) accessData.auditLog = j.auditLog || [];
    renderAuditLog();
  };
  $('btnARefreshRevisions').onclick = () => loadRevisions();
  if ($('btnARevRetry')) $('btnARevRetry').onclick = () => loadRevisions();

  $('btnACopyNetsh').onclick = () => copyAccessText($('aNetshCmd').textContent || '');

  $('btnASetPassword').onclick = async () => {
    const p1 = $('aNewPassword').value || '';
    const p2 = $('aConfirmPassword').value || '';
    if (p1.length < 4 || p1 !== p2) {
      toast(AT().toastPassMismatch);
      return;
    }
    const r = await apiRequest('/api/access/password', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ newPassword: p1, clear: false }),
    });
    if (!r.ok) return;
    const j = r.data;
    $('aNewPassword').value = '';
    $('aConfirmPassword').value = '';
    if (j.data) {
      accessData = j.data;
      accessDraft.bypassPasswordOnLocalhost = !!j.data.config?.bypassPasswordOnLocalhost;
    }
    renderAccessAll();
    updateAuthUI(await checkAuthStatus());
    toast(AT().toastPassSaved);
  };

  $('btnAClearPassword').onclick = async () => {
    const r = await apiRequest('/api/access/password', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ clear: true }),
    });
    if (!r.ok) return;
    const j = r.data;
    if (j.data) {
      accessData = j.data;
      accessDraft.bypassPasswordOnLocalhost = !!j.data.config?.bypassPasswordOnLocalhost;
    }
    renderAccessAll();
    updateAuthUI(await checkAuthStatus());
    toast(AT().toastPassCleared);
  };

  document.querySelectorAll('#aSubConnect [data-cmode]').forEach(b => {
    b.onclick = () => switchConnMode(b.dataset.cmode);
  });

  $('aBypassLocal').onchange = () => {
    accessDraft.bypassPasswordOnLocalhost = $('aBypassLocal').checked;
    renderAccessAll();
  };
  $('aPortalPortEnabled').onchange = () => {
    accessDraft.portalPortEnabled = $('aPortalPortEnabled').checked;
    renderAccessAll();
  };
  $('aListenExternal').onchange = () => { accessDraft.listenExternal = $('aListenExternal').checked; };
  $('aPortalTitle').oninput = () => { accessDraft.portalTitle = $('aPortalTitle').value; renderConnectGuide(); };
  $('aPortalWelcome').oninput = () => { accessDraft.portalWelcome = $('aPortalWelcome').value; };
  $('aPortalPort').oninput = () => {
    accessDraft.portalPort = $('aPortalPort').value;
    renderConnectGuide();
  };

  $('btnAOpenPortal').onclick = () => {
    const pNet = accessData?.network?.portal;
    if (pNet?.enabled && pNet?.running && pNet?.port) {
      window.open(`http://${location.hostname}:${pNet.port}/portal`, '_blank', 'noopener');
    } else {
      window.open('/portal', '_blank', 'noopener');
    }
  };

  $('btnACopyPortholePortal').onclick = () => copyAccessText($('aPortholePortalCode').textContent || '');
  $('btnACopyPortholeLaunch').onclick = () => copyAccessText($('aPortholeLaunchCode').textContent || '');

  $('aHostIp').oninput = () => {
    accessDraft.publicHostHint = $('aHostIp').value.trim();
    renderConnectGuide();
  };
  $('btnACopyPortal').onclick = () => copyAccessText($('aConnPortalCode').textContent || '');
  $('btnACopyLaunch').onclick = () => copyAccessText($('aConnLaunchCode').textContent || '');
  $('btnACopyConf').onclick = () => copyAccessText($('aConnConfCode').textContent || '');
  $('btnACopyFullGuide').onclick = () => copyAccessText(buildConnectTexts().full);

  // Auth overlay & Logout
  const doLogin = async () => {
    if (lastAuthStatus?.unavailable) {
      const status = await checkAuthStatus();
      updateAuthUI(status);
      if (status.authorized) {
        if (typeof activateAdminRouteAfterAuth === 'function') activateAdminRouteAfterAuth();
        else { loadGems(); loadPresetsForScope('gems'); }
      }
      return;
    }
    const pw = $('authPassInput').value || '';
    $('authErr').textContent = '';
    const r = await apiRequest('/api/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ password: pw }),
    });
    if (!r.ok) {
      $('authErr').textContent = r.status === 401 ? AT().authBadPass : r.message;
      return;
    }
    $('authPassInput').value = '';
    const st = await checkAuthStatus();
    updateAuthUI(st);
    if (st.authorized) {
      if (typeof activateAdminRouteAfterAuth === 'function') activateAdminRouteAfterAuth();
      else if (!currentGemDetail) { loadGems(); loadPresetsForScope('gems'); }
    }
  };
  $('btnAuthSubmit').onclick = doLogin;
  $('authPassInput').onkeydown = e => { if (e.key === 'Enter') doLogin(); };

  $('btnLogoutHdr').onclick = async () => {
    window.bsSandbox?.clear();
    window.bsCharacters?.clear();
    if (typeof v14Deposit !== 'undefined' && typeof v14Deposit.resetOnLogout === 'function') v14Deposit.resetOnLogout();
    if (typeof v14Private !== 'undefined' && typeof v14Private.resetAll === 'function') v14Private.resetAll();
    await apiRequest('/api/auth/logout', { method: 'POST' });
    const st = await checkAuthStatus();
    updateAuthUI(st);
  };
}
