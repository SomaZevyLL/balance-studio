// ===== TAB: CONSOLE (server chat commands with Minecraft-style completion) =====
let consoleLoaded = false;
let conMetaVersion = 0;
let conRunning = false;
let conActiveSub = 'console';

function conSyncSend() {
  const button = $('btnConSend');
  button.disabled = conRunning || !conSelectedPlayer() || !$('conInput').value.trim();
  button.title = !conSelectedPlayer() ? CT().noPlayer : '';
  for (const chip of $('conQuick').children) {
    chip.disabled = conRunning || (!conSelectedPlayer() && !chip.dataset.cmd.endsWith(' '));
    chip.title = chip.disabled ? button.title : '';
  }
}
let conMeta = { selectedPlayer: null, players: [], commands: [] };
let conSugg = [];            // [{ insert, label, detail, from, to, isCommand, cmd }]
let conSuggIdx = 0;
let conSuggOpen = false;
let conHistory = [];
let conHistIdx = -1;         // -1: not browsing history
let conHistDraft = '';
let conCompTimer = null;
let conCompSeq = 0;

const CON_HISTORY_KEY = 'bs_console_history';
const CON_PLAYER_KEY = 'bs_console_player';
const CON_ECHO_KEY = 'bs_console_echo';
const CON_HISTORY_MAX = 100;
const CON_KINDS = ['area', 'monster', 'item', 'gem', 'stat', 'npc', 'quest_flag', 'player'];
const CON_QUICK = ['/commands', '/pos', '/idols', '/tp ', '/item ', '/gem ', '/spawn_mob '];

// Only display text is translated. The actual command names and argument values
// are supplied by the active server and always remain valid chat syntax.
const CON_HELP_RU = {
  "accuracy": "Меткость и вероятность попадания атакой",
  "add_passive": "Выдать пассивное умение",
  "add_passive_points": "Добавить очки пассивных умений",
  "add_refund_points": "Добавить очки сброса",
  "add_xp": "Начислить опыт",
  "adorned": "Выдать осквернённый самоцвет The Adorned",
  "afk": "Управление режимом отсутствия",
  "age": "Возраст персонажа",
  "ai": "Управление преследованием монстрами",
  "anim": "Воспроизвести анимацию ближайшего монстра",
  "ascendancy": "Управление классом восхождения",
  "ascendancy_points": "Изменить очки восхождения",
  "atlas": "Выбор базовой планировки карт",
  "atlaspassives": "Распределение очков пассивных умений Атласа",
  "atlas_complete": "Отметить прохождение карт Атласа",
  "atlas_points": "Посмотреть или задать запас очков Атласа",
  "atlas_reset": "Очистить список пройденных карт Атласа",
  "atlas_scry": "Открыть Атлас в режиме провидения",
  "atlas_tree": "Открыть дерево пассивных умений Атласа",
  "atlas_unlock": "Выдать маяки, приглашения и ключи Атласа",
  "auras": "Сведения об аурах",
  "autoreply": "Управление автоответом",
  "base_defence": "Базовые показатели защиты",
  "blind": "Проверить ослепление с учётом иммунитета",
  "block": "Показатели блока",
  "blockhit": "Проверить попадание с учётом блока и сопротивлений",
  "block_luck": "Влияние удачи на блок",
  "bs_admins": "Статус ограничений команд и список администраторов",
  "bs_cosmetics": "Состояние косметики и питомцев",
  "bs_exciting": "Настройки необычного лута и проверка следующего выпадения",
  "bs_fast": "Показать состояние ускорения кампании, включить или выключить его",
  "bs_fast_speed": "Изменить бонус скорости передвижения в процентах",
  "bs_fast_xp": "Изменить множитель опыта за убийства",
  "bs_gamba_info": "Действующие правила сфер и наборов карт",
  "bs_gem": "Создать гем с выбранными уровнем и качеством",
  "bs_give_tab": "Выдать вкладки сундука аккаунту в указанной лиге",
  "bs_idol": "Создать идол с текущими настройками",
  "bs_idol_rescale": "Пересчитать неуникальные идолы в панели Атласа",
  "bs_loot_info": "Показать изменения правил добычи и весов",
  "bs_unique": "Создать уникальный предмет с текущими настройками",
  "bs_url": "Показать адрес веб-панели Balance Studio",
  "challenges": "Прогресс достижений",
  "charges": "Заряды персонажа",
  "claim": "Получить доступные награды",
  "cluster_jewel": "Выдать кластерный самоцвет",
  "commands": "Показать страницу списка команд или справку по имени",
  "corrupt": "Осквернение предмета",
  "cosmetic": "Изменить внешний вид портала",
  "cosmetics": "Коллекция косметики, источники и доступность",
  "crit": "Шанс и множитель критического удара",
  "deaths": "Число смертей персонажа",
  "death_screen": "Управление экраном смерти",
  "deepwater_voyage": "Открыть текущее плавание",
  "defences": "Показатели защиты",
  "delve_chart": "Карта Азуритовой шахты",
  "delve_crawler": "Управление вагонеткой Спуска",
  "descendancy": "Дополнительная специализация восхождения",
  "despawn": "Убрать объект из зоны",
  "dnd": "Режим «Не беспокоить»",
  "donotdisturb": "Режим «Не беспокоить»",
  "entity": "Сведения об объекте",
  "exchange": "Открыть обмен валюты",
  "expedition_refresh": "Обновить ассортимент торговца Экспедиции за валюту фракции",
  "gem": "Выдать гем в инвентарь",
  "gem_xp": "Изменить опыт гема",
  "god": "Режим неуязвимости",
  "gold": "Изменение количества золота",
  "goto": "Перейти в другую игровую зону",
  "guild_stash_place": "Положение и поворот гильдейского сундука",
  "heal": "Восстановить здоровье",
  "hideout_keys": "Ключи убежища",
  "hit": "Проверка входящего попадания",
  "idols": "Состояние идолов Атласа",
  "impossible_escape": "Самоцвет Impossible Escape",
  "invite": "Пригласить игрока",
  "item": "Создать предмет по базе, имени или идентификатору",
  "itemlevel": "Уровень предмета на курсоре",
  "item_give": "Создать предмет из JSON",
  "item_max": "Максимальные значения свойств предмета",
  "item_mod": "Настроить свойство предмета",
  "item_mods": "Список свойств предмета",
  "item_state": "Изменить флаги и влияние предмета",
  "item_tab": "Выдать вкладки сундука с заданным именем",
  "journey_makanui": "Татуировка путешествия Макануи",
  "kill": "Управление гибелью монстров в зоне",
  "kills": "Число убийств",
  "lab_layout": "Планировка Лабиринта",
  "ladder": "Таблица лидеров",
  "lastpackets": "Записать последние сообщения подключения в журнал сервера",
  "league_flag": "Флаги прогресса лиги",
  "map_portal": "Портал карты",
  "mobs": "Список монстров",
  "mob_mods": "Модификаторы монстра",
  "mob_move": "Изменить скорость движения монстра",
  "mob_tp": "Перемещение монстра",
  "mob_walk": "Проверка перемещения монстра",
  "mod": "Список модов и состояние загрузки",
  "module": "Список загруженных модулей сервера",
  "module_reload": "Перезагрузить модули и их зависимости",
  "mod_disable": "Выключить мод",
  "mod_enable": "Включить мод",
  "mod_reload": "Перезагрузить моды",
  "npc": "Информация о персонаже мира",
  "npcs": "Список персонажей мира",
  "npc_face": "Изменить направление взгляда персонажа мира",
  "npc_place": "Разместить персонажа мира",
  "oos": "Синхронизировать позиции персонажа и монстров",
  "oosme": "Синхронизировать позицию персонажа с сервером",
  "pantheon": "Управление Пантеоном",
  "paragon": "Уровень и опыт Парагона",
  "passives": "Распределение очков пассивных умений",
  "pet": "Состояние питомца, радиус и фильтры автоподбора",
  "played": "Время в игре",
  "portal_rotation": "Повернуть порталы карты",
  "pos": "Текущие координаты",
  "quest_flag": "Флаг задания",
  "quest_preset": "Набор выполненных заданий",
  "radius_jewel": "Выдать уникальный самоцвет с радиусом действия",
  "rarity": "Редкость предмета на курсоре",
  "raw": "Диагностическое сообщение клиента",
  "reload": "Перезагрузить игровые данные из world.db",
  "remaining": "Число оставшихся монстров",
  "reset_ascendancy": "Сбросить восхождение",
  "reset_passives": "Сбросить пассивные умения",
  "resistances": "Сопротивления персонажа",
  "roll": "Изменить аффиксы и имя предмета на курсоре",
  "save_hideout": "Сохранить убежище",
  "set_aoe": "Размер области действия",
  "set_level": "Задать уровень персонажа",
  "set_speed": "Задать скорость персонажа",
  "set_stat": "Задать значение характеристики",
  "skipcampaign": "Статус и применение пропуска кампании, выбор восхождения",
  "sockets": "Гнёзда предмета",
  "spawn_mob": "Добавить монстра по имени или идентификатору",
  "spellhit": "Проверить попадание чар с учётом подавления и сопротивлений",
  "stash": "Открыть сундук",
  "stash_add": "Добавить обычные вкладки сундука",
  "stash_place": "Изменить положение сундука до выхода из зоны",
  "stat": "Найти характеристику по имени или номеру",
  "state": "Получить состояние зоны и персонажа в JSON",
  "statue": "Установить статую монстра у персонажа",
  "sulphite": "Количество сульфита",
  "suppression": "Подавление урона от чар",
  "suppression_luck": "Влияние удачи на подавление урона от чар",
  "synth_reroll": "Заменить собственные свойства синтезированного предмета на курсоре",
  "tattoo": "Выдать татуировку",
  "tattoo_apply": "Применить татуировку к выбранному умению",
  "tattoo_remove": "Снять татуировку с пассивного умения",
  "timeless": "Выдать вневременной самоцвет Легиона",
  "tour": "Обойти зоны по списку для записи маршрутов",
  "tp": "Переместиться по координатам или к объекту",
  "transition": "Переход между зонами",
  "trials": "Прогресс испытаний восхождения",
  "trial_dart_poison": "Яд в испытаниях восхождения",
  "trial_lava": "Урон горячего пола в испытаниях",
  "trial_roomba_damage": "Урон движущейся ловушки в испытаниях",
  "trial_saw_damage": "Урон пил в испытаниях",
  "trial_spike_anim": "Время анимации шипов в испытаниях",
  "trial_spike_hit": "Задержка урона от шипов в испытаниях",
  "trial_spike_step": "Интервал между шипами в испытаниях",
  "ui": "Открыть игровое окно",
  "unique_jewel": "Выдать уникальный самоцвет",
  "vendor_refresh": "Обновить ассортимент торговца",
  "voices": "Выдать большой кластерный самоцвет Voices",
  "waypoints": "Список путевых точек",
  "whois": "Информация об игроке",
  "wp_place": "Изменить положение путевой точки",
  "wp_state": "Состояние путевой точки"
};
const CON_HELP_EN = {
  bs_fast: 'Show, enable or disable Fast Campaign',
  bs_fast_speed: 'Set the movement speed bonus in percent',
  bs_fast_xp: 'Set the experience multiplier for kills',
  bs_exciting: 'Show loot settings or test the next drop',
  pet: 'Manage pet pickup filters, range and instant mode',
  spawn_mob: 'Spawn a monster by name or ID'
};
function conDescription(cmd) {
  if (lang === 'ru') return Object.hasOwn(CON_HELP_RU, cmd.name) ? CON_HELP_RU[cmd.name] : '';
  return cmd.description || (Object.hasOwn(CON_HELP_EN, cmd.name) ? CON_HELP_EN[cmd.name] : '');
}

const CON_T = {
  ru: {
    title: 'Консоль',
    sub: 'Серверные чат-команды от имени онлайн-персонажа. Tab — подставить, ↑/↓ — выбор или история, Esc — закрыть, Enter — выполнить.',
    player: 'Персонаж',
    refresh: 'Обновить',
    echo: 'Дублировать ответ в чат игры',
    clear: 'Очистить лог',
    send: 'Выполнить',
    placeholder: '/commands — список команд…',
    noPlayers: 'Нет игроков онлайн', pick: 'Выберите персонажа',
    offline: 'Доступны поиск команд и подсказки. Чтобы выполнить команду, войдите в игру и обновите список.',
    available: n => 'Команд в каталоге — ' + n,
    noPlayer: 'Выберите онлайн-персонажа.',
    welcome: 'Консоль готова. Введите / и начните печатать — подсказки появятся над полем ввода.',
    loadErr: 'Не удалось загрузить список команд',
    netErr: 'Ошибка запроса',
    hintNone: 'Введите команду, например /commands',
    hintUnknown: 'Неизвестная команда',
  },
  en: {
    title: 'Console',
    sub: 'Server chat commands as an online character. Tab — accept, ↑/↓ — pick or history, Esc — close, Enter — run.',
    player: 'Character',
    refresh: 'Refresh',
    echo: 'Echo reply to in-game chat',
    clear: 'Clear log',
    send: 'Run',
    placeholder: '/commands — list commands…',
    noPlayers: 'No players online', pick: 'Select a character',
    offline: 'Search commands and browse suggestions. To run a command, join the game and refresh the list.',
    available: n => n + ' commands available',
    noPlayer: 'Select an online character.',
    welcome: 'Console ready. Type / and start typing — suggestions appear above the input.',
    loadErr: 'Failed to load the command list',
    netErr: 'Request failed',
    hintNone: 'Type a command, e.g. /commands',
    hintUnknown: 'Unknown command',
  },
};
const CT = () => CON_T[lang] || CON_T.en;

function conSelectedPlayer() { return $('conPlayer') ? $('conPlayer').value : ''; }

function switchConsoleSub(sub, opts = {}) {
  const next = sub === 'moderation' ? 'moderation' : 'console';
  conActiveSub = next;
  if ($('conSubBtnConsole')) {
    $('conSubBtnConsole').classList.toggle('active', next === 'console');
    $('conSubBtnConsole').setAttribute('aria-selected', next === 'console' ? 'true' : 'false');
  }
  if ($('conSubBtnModeration')) {
    $('conSubBtnModeration').classList.toggle('active', next === 'moderation');
    $('conSubBtnModeration').setAttribute('aria-selected', next === 'moderation' ? 'true' : 'false');
  }
  if ($('conToolbarWrap')) $('conToolbarWrap').classList.toggle('hidden', next !== 'console');
  if ($('conPaneConsole')) $('conPaneConsole').classList.toggle('hidden', next !== 'console');
  if ($('conPaneModeration')) $('conPaneModeration').classList.toggle('hidden', next !== 'moderation');
  if ($('conCount')) $('conCount').classList.toggle('hidden', next !== 'console');
  if (opts.persist !== false && typeof bsStorage !== 'undefined') {
    bsStorage.setSubtab(ADMIN_SUBTABS_KEY, 'console', next);
  }
  applyLangConsoleHeader();
  if (!opts.skipLoad) {
    if (next === 'moderation') {
      if (typeof loadModeration === 'function') loadModeration();
    } else {
      loadConsoleSub();
    }
  }
}

function applyLangConsoleHeader() {
  const t = CT();
  if (!$('lblConTitle')) return;
  if (conActiveSub === 'moderation' && typeof MOD_I18N !== 'undefined') {
    const mt = MOD_I18N[lang] || MOD_I18N.en;
    $('lblConTitle').textContent = mt.subTitle;
    $('lblConSub').textContent = mt.subDesc;
  } else {
    $('lblConTitle').textContent = t.title;
    $('lblConSub').textContent = t.sub;
  }
}

async function loadConsoleSub() {
  $('conInput').focus();
  await conReloadMeta();
  if (!$('conOutput').children.length) {
    conAppendInfo(CT().welcome);
    $('conOutput').lastElementChild.id = 'conWelcome';
  }
}

async function loadConsole(force) {
  if (conActiveSub === 'moderation') {
    if (typeof loadModeration === 'function') await loadModeration(force);
    return;
  }
  await loadConsoleSub();
}

async function conReloadMeta() {
  const version = ++conMetaVersion;
  const sel = $('conPlayer');
  const wanted = sel.value || (typeof bsStorage !== 'undefined' ? bsStorage.get(CON_PLAYER_KEY) : '') || '';
  try {
    const r = await apiRequest('/api/console/meta?player=' + encodeURIComponent(wanted), { cache: 'no-store' }, () => version === conMetaVersion);
    if (version !== conMetaVersion) return;
    if (!r.ok) throw new Error(r.message);
    consoleLoaded = true;
    conMeta = r.data;
  } catch (e) {
    conAppendLine(`${CT().loadErr}: ${e.message}`, 'err');
    return;
  }
  conRenderPlayers(wanted);
  conUpdateSuggestions();
}

function conRenderPlayers(wanted) {
  const sel = $('conPlayer');
  const players = conMeta.players || [];
  $('conCount').textContent = CT().available(conMeta.commands.length);
  $('conPresence').textContent = players.length ? '' : CT().offline;
  $('conPresence').classList.toggle('hidden', !!players.length);
  const known = new Set(conMeta.commands.map(c => c.name));
  for (const chip of $('conQuick').children) chip.hidden = !known.has(chip.dataset.cmd.trim().slice(1));
  if (!players.length) {
    sel.innerHTML = `<option value="">${esc(CT().noPlayers)}</option>`;
    return;
  }
  sel.innerHTML = players.map(p =>
    `<option value="${esc(p.name)}">${esc(p.name)} · ${esc(p.account || '')}${p.location ? ' · ' + esc(p.location) : ''}</option>`).join('');
  const match = players.find(p => p.name.toLowerCase() === (wanted || '').toLowerCase());
  if (!match) sel.prepend(new Option(CT().pick, ''));
  sel.value = match?.name || '';
  if (match && typeof bsStorage !== 'undefined') bsStorage.set(CON_PLAYER_KEY, sel.value);
}

// ---- output -------------------------------------------------------------------------------------

function conStamp() {
  const d = new Date();
  const p = n => String(n).padStart(2, '0');
  return `${p(d.getHours())}:${p(d.getMinutes())}:${p(d.getSeconds())}`;
}

function conPush(el) {
  const out = $('conOutput');
  out.appendChild(el);
  while (out.children.length > 1000) out.removeChild(out.firstChild);
  out.scrollTop = out.scrollHeight;
}

function conAppendLine(text, cls) {
  const el = document.createElement('div');
  el.className = 'con-line' + (cls ? ' ' + cls : '');
  el.textContent = text;
  conPush(el);
}

function conAppendInfo(text) { conAppendLine(text, 'info'); }

function conAppendEntry(player, command, result) {
  const wrap = document.createElement('div');
  wrap.className = 'con-entry';
  const head = document.createElement('div');
  head.className = 'con-line con-cmd';
  head.innerHTML = `<span class="con-time">${esc(conStamp())}</span> <span class="con-who">${esc(player)}</span> <span class="con-sym">&gt;</span> ${esc(command)}`;
  wrap.appendChild(head);
  const lines = (result && result.lines) || [];
  for (const l of lines) {
    const el = document.createElement('div');
    el.className = 'con-line con-reply';
    el.textContent = l.length ? l : ' ';
    wrap.appendChild(el);
  }
  if (result && (result.error || result.ok === false)) {
    const el = document.createElement('div');
    el.className = 'con-line err';
    el.textContent = result.error || CT().netErr;
    wrap.appendChild(el);
  }
  conPush(wrap);
}

// ---- history ------------------------------------------------------------------------------------

function conLoadHistory() {
  try {
    const raw = JSON.parse(localStorage.getItem(CON_HISTORY_KEY) || '[]');
    conHistory = Array.isArray(raw) ? raw.filter(s => typeof s === 'string').slice(-CON_HISTORY_MAX) : [];
  } catch { conHistory = []; }
}

function conPushHistory(cmd) {
  if (!cmd) return;
  if (conHistory[conHistory.length - 1] !== cmd) conHistory.push(cmd);
  if (conHistory.length > CON_HISTORY_MAX) conHistory = conHistory.slice(-CON_HISTORY_MAX);
  try { localStorage.setItem(CON_HISTORY_KEY, JSON.stringify(conHistory)); } catch { }
  conHistIdx = -1;
}

function conHistoryStep(dir) {
  if (!conHistory.length) return;
  const input = $('conInput');
  if (conHistIdx === -1) {
    if (dir > 0) return;
    conHistDraft = input.value;
    conHistIdx = conHistory.length - 1;
  } else {
    conHistIdx += dir < 0 ? -1 : 1;
    if (conHistIdx < 0) conHistIdx = 0;
    if (conHistIdx >= conHistory.length) {
      conHistIdx = -1;
      input.value = conHistDraft;
      conCloseSuggestions();
      conUpdateHint();
      return;
    }
  }
  input.value = conHistory[conHistIdx];
  input.setSelectionRange(input.value.length, input.value.length);
  conCloseSuggestions();
  conUpdateHint();
}

// ---- suggestions --------------------------------------------------------------------------------

function conFindCommand(name) {
  name = (name || '').replace(/^\//, '').toLowerCase();
  return (conMeta.commands || []).find(c => c.name.toLowerCase() === name) || null;
}

function conParseInput() {
  const input = $('conInput');
  const caret = input.selectionStart ?? input.value.length;
  const text = input.value.slice(0, caret);
  const rest = input.value.slice(caret);
  const firstSpace = text.search(/\s/);
  if (firstSpace < 0) return { text, rest, caret, first: true, word: text.replace(/^\//, ''), start: 0 };
  const cmdName = text.slice(0, firstSpace).replace(/^\//, '');
  const argsText = text.slice(firstSpace + 1).trimStart();
  const parts = argsText.split(/ +/);
  const idx = parts.length - 1;
  const partial = parts[idx];
  return { text, rest, caret, first: false, cmdName, idx, partial, start: text.length - partial.length };
}

function conScoreCommand(c, q) {
  if (!q) return 3;
  const n = c.name.toLowerCase();
  if (n.startsWith(q)) return 0;
  if (n.includes(q)) return 1;
  if (conDescription(c).toLowerCase().includes(q) || (c.usage || '').toLowerCase().includes(q)) return 2;
  return -1;
}

function conCommandSuggestions(p) {
  const q = p.word.toLowerCase();
  const scored = [];
  for (const c of conMeta.commands || []) {
    const s = conScoreCommand(c, q);
    if (s >= 0) scored.push({ s, c });
  }
  scored.sort((a, b) => a.s - b.s || a.c.name.localeCompare(b.c.name));
  return scored.slice(0, 30).map(({ c }) => ({
    insert: '/' + c.name + ' ', label: '/' + c.name, detail: conDescription(c) || c.shortUsage || '',
    from: 0, to: p.caret, isCommand: true, cmd: c,
  }));
}

function conLocalChoices(cmd, idx, partial) {
  const opts = (cmd && cmd.choices && cmd.choices[idx]) || [];
  const q = partial.toLowerCase();
  return opts.filter(o => o.toLowerCase().startsWith(q))
    .map(o => ({ value: o, detail: lang === 'ru' ? 'вариант' : 'option' }));
}

function conUpdateSuggestions() {
  conSyncSend();
  conUpdateHint();
  const input = $('conInput');
  if (!input) return;
  const p = conParseInput();
  clearTimeout(conCompTimer);
  conCompSeq++;
  if (p.first) {
    conSugg = p.text.length ? conCommandSuggestions(p) : [];
    // Hide when the only match is exactly what is typed.
    if (conSugg.length === 1 && conSugg[0].label.toLowerCase() === ('/' + p.word.toLowerCase())) conSugg = [];
    conSuggIdx = 0;
    conRenderSuggestions(true);
    return;
  }
  const cmd = conFindCommand(p.cmdName);
  if (!cmd) { conSugg = []; conRenderSuggestions(false); return; }
  const local = conLocalChoices(cmd, p.idx, p.partial);
  const kind = (cmd.arguments || [])[p.idx];
  const toSugg = items => items.map(it => ({
    insert: it.value, label: it.value, detail: it.detail || '', from: p.start, to: p.caret, isCommand: false, cmd,
  }));
  conSugg = toSugg(local);
  conSuggIdx = 0;
  conRenderSuggestions(true);
  if (kind && CON_KINDS.includes(kind)) {
    const seq = conCompSeq;
    conCompTimer = setTimeout(async () => {
      try {
        const r = await apiRequest(`/api/console/complete?kind=${encodeURIComponent(kind)}&q=${encodeURIComponent(p.partial)}&limit=25`, { cache: 'no-store' }, () => seq === conCompSeq);
        if (!r.ok) return;
        const items = r.data;
        if (seq !== conCompSeq) return; // stale
        const seen = new Set(local.map(l => l.value.toLowerCase()));
        const merged = local.concat(items.filter(i => !seen.has(String(i.value).toLowerCase())));
        const prevLabel = conSugg[conSuggIdx] ? conSugg[conSuggIdx].label : null;
        conSugg = toSugg(merged);
        const keep = prevLabel ? conSugg.findIndex(s => s.label === prevLabel) : -1;
        conSuggIdx = keep >= 0 ? keep : 0;
        conRenderSuggestions(true);
      } catch { /* ignore */ }
    }, 80);
  }
}

function conRenderSuggestions(open) {
  const box = $('conSuggest');
  conSuggOpen = !!open && conSugg.length > 0;
  if (!conSuggOpen) { box.classList.add('hidden'); box.innerHTML = ''; return; }
  box.innerHTML = conSugg.map((s, i) =>
    `<div class="con-sg${i === conSuggIdx ? ' sel' : ''}" data-i="${i}"><span class="con-sg-v">${esc(s.label)}</span><span class="con-sg-d">${esc(s.detail)}</span></div>`).join('');
  box.classList.remove('hidden');
  const sel = box.querySelector('.con-sg.sel');
  if (sel) sel.scrollIntoView({ block: 'nearest' });
  conUpdateHint();
}

function conCloseSuggestions() {
  conCompSeq++;
  clearTimeout(conCompTimer);
  conSuggOpen = false;
  $('conSuggest').classList.add('hidden');
}

function conAccept(i) {
  const s = conSugg[i];
  if (!s) return;
  const input = $('conInput');
  const p = conParseInput();
  const after = p.rest.replace(/^\S*\s*/, '');
  const before = input.value.slice(0, s.from);
  const value = s.insert + (s.isCommand ? '' : ' ');
  input.value = before + value + (after ? after : '');
  const pos = (before + value).length;
  input.setSelectionRange(pos, pos);
  input.focus();
  conHistIdx = -1;
  conUpdateSuggestions();
}

function conUpdateHint() {
  const el = $('conHint');
  if (!el) return;
  let cmd = null;
  const p = conParseInput();
  if (p.first) {
    if (conSuggOpen && conSugg[conSuggIdx] && conSugg[conSuggIdx].cmd) cmd = conSugg[conSuggIdx].cmd;
    else cmd = conFindCommand(p.word);
  } else {
    cmd = conFindCommand(p.cmdName);
  }
  if (cmd) {
    el.innerHTML = `<span class="con-hint-u">${esc(cmd.shortUsage || cmd.usage)}</span>` +
      (conDescription(cmd) ? `<span class="con-hint-d"> — ${esc(conDescription(cmd))}</span>` : '');
  } else if (!p.first && p.cmdName) {
    el.innerHTML = `<span class="con-hint-bad">${esc(CT().hintUnknown)}: /${esc(p.cmdName)}</span>`;
  } else {
    el.innerHTML = `<span class="con-hint-d">${esc(CT().hintNone)}</span>`;
  }
}

// ---- execute ------------------------------------------------------------------------------------

async function conExecute() {
  if (conRunning || !conSelectedPlayer()) return;
  const input = $('conInput');
  const command = input.value.trim();
  if (!command) return;
  const player = conSelectedPlayer();
  conCloseSuggestions();
  conPushHistory(command);
  input.value = '';
  conUpdateHint();
  conRunning = true;
  conSyncSend();
  try {
    const r = await apiRequest('/api/console/execute', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ player, command, echoToChat: $('conEcho').checked }),
    });
    if (!r.ok) {
      conAppendEntry(player, command, { ok: false, error: r.message, lines: [] });
      if (r.code === 'console_offline') await conReloadMeta();
      if (!input.value) input.value = command;
      return;
    }
    const res = r.data;
    conAppendEntry(player, command, res);
  } catch (e) {
    conAppendEntry(player, command, { ok: false, lines: [], error: `${CT().netErr}: ${e.message}` });
  } finally {
    conRunning = false;
    conSyncSend();
    if (document.activeElement === document.body && input.offsetWidth) input.focus();
  }
}

// ---- wiring -------------------------------------------------------------------------------------

function wireConsoleEvents() {
  const input = $('conInput');
  if (!input) return;
  if ($('conSubBtnConsole')) $('conSubBtnConsole').onclick = () => switchConsoleSub('console');
  if ($('conSubBtnModeration')) $('conSubBtnModeration').onclick = () => switchConsoleSub('moderation');
  if (typeof wireModerationEvents === 'function') wireModerationEvents();
  conLoadHistory();
  $('conEcho').checked = (typeof bsStorage !== 'undefined' ? bsStorage.get(CON_ECHO_KEY) : '1') !== '0';
  $('conEcho').onchange = () => { if (typeof bsStorage !== 'undefined') bsStorage.set(CON_ECHO_KEY, $('conEcho').checked ? '1' : '0'); };
  $('btnConRefresh').onclick = () => { input.focus(); conReloadMeta(); };
  $('btnConClear').onclick = () => { $('conOutput').innerHTML = ''; input.focus(); };
  $('btnConSend').onclick = conExecute;
  $('conPlayer').onchange = async () => {
    if (typeof bsStorage !== 'undefined') bsStorage.set(CON_PLAYER_KEY, $('conPlayer').value);
    await conReloadMeta();
  };

  const quick = $('conQuick');
  quick.innerHTML = CON_QUICK.map(c => `<button type="button" class="con-chip" data-cmd="${esc(c)}">${esc(c)}</button>`).join('');
  quick.onclick = e => {
    if (conRunning) return;
    const b = e.target.closest('.con-chip');
    if (!b) return;
    const cmd = b.dataset.cmd;
    if (cmd.endsWith(' ')) {
      input.value = cmd;
      input.focus();
      input.setSelectionRange(cmd.length, cmd.length);
      conUpdateSuggestions();
    } else {
      input.value = cmd;
      conSyncSend();
      conExecute();
    }
  };

  input.addEventListener('input', () => { conHistIdx = -1; conUpdateSuggestions(); });
  input.addEventListener('click', conUpdateSuggestions);
  input.addEventListener('blur', () => setTimeout(() => { if (document.activeElement !== input) conCloseSuggestions(); }, 150));
  input.addEventListener('keydown', e => {
    if (e.isComposing) return;
    switch (e.key) {
      case 'ArrowDown':
      case 'ArrowUp': {
        const dir = e.key === 'ArrowDown' ? 1 : -1;
        if (conSuggOpen && conSugg.length) {
          e.preventDefault();
          conSuggIdx = (conSuggIdx + dir + conSugg.length) % conSugg.length;
          conRenderSuggestions(true);
        } else {
          e.preventDefault();
          conHistoryStep(dir);
          conSyncSend();
        }
        break;
      }
      case 'Tab':
        if (e.shiftKey || !conSuggOpen || !conSugg.length) return;
        e.preventDefault();
        conAccept(conSuggIdx);
        break;
      case 'Escape':
        if (conSuggOpen) { e.preventDefault(); conCloseSuggestions(); }
        break;
      case 'Enter':
        e.preventDefault();
        conExecute();
        break;
    }
  });

  const box = $('conSuggest');
  box.addEventListener('mousedown', e => e.preventDefault()); // keep focus in the input
  box.addEventListener('click', e => {
    const row = e.target.closest('.con-sg');
    if (!row) return;
    conAccept(parseInt(row.dataset.i, 10));
    input.focus();
  });
}

function applyLangConsole() {
  const t = CT();
  if (!$('lblConTitle')) return;
  applyLangConsoleHeader();
  $('lblConPlayer').textContent = t.player;
  $('btnConRefresh').textContent = t.refresh;
  $('lblConEcho').textContent = t.echo;
  $('btnConClear').textContent = t.clear;
  $('btnConSend').textContent = t.send;
  $('conInput').placeholder = t.placeholder;
  if ($('conWelcome')) $('conWelcome').textContent = t.welcome;
  if (consoleLoaded) conRenderPlayers(conSelectedPlayer());
  conSyncSend();
  if (conSuggOpen) conUpdateSuggestions();
  else conUpdateHint();
  if (typeof applyLangModeration === 'function') applyLangModeration();
}
