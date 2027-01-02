// Routes are page/view/subtab button/tree. Only header actions may click a command.
const quickSearch = (() => {
  const catalog = [
    ["gems/gems", "#gemSearch", "Редактор гемов", "Gem editor", "Урон, радиус, скорость, уровень и качество камня", "Adjust damage, area, speed, level and quality", "камни скиллы поддержка skill support gems"],
    ["gems/gems", "#exactStatsDetails", "Характеристики камня", "Gem stats", "Изменить отдельные параметры выбранного гема", "Edit individual stats of the selected gem", "статы override"],
    ["gems/awakened", "#aDropsEnabled", "Пробуждённые камни", "Awakened Gems", "Настроить выпадение с Мейвен и других боссов", "Set drops from Maven and other bosses", "авейк пробуды awake"],
    ["gems//v1411Btn", "#v1411Title", "Навыки и призыв", "Skills and summons", "Настроить души Ваал, затраты маны, резервирование, пределы призыва, область и ауры", "Tune Vaal souls, mana cost, reservation, summon limits, area, chains and auras", "ваал ловушки мины клейма тотемы зомби големы mana brand mines trap minion totem перезарядка область цепочки снаряды cooldown area chains projectile rf death"],
    ["uniques", "#uniqueSearch", "Редактор уников", "Unique editor", "Выбрать предмет и изменить его свойства", "Pick an item and edit its modifiers", "уникальные предметы uniques implicit explicit"],
    ["uniques", "#bsVoices1", "Голоса · веса пассивных умений", "Voices passive weights", "Веса вариантов с 1, 3, 5 и 7 умениями", "Weights for 1, 3, 5 and 7 passives", "самоцвет голоса cluster jewel voices"],
    ["gems//v1411Btn", "#bsCooldownsEnabled", "Перезарядка триггеров", "Trigger cooldowns", "Перезарядка поддержки, предметов и возмездия", "Support, item trigger and retaliation cooldowns", "кд чары coc cwc cwdt retaliation spellslinger snipe mark on hit"],
    ["gems//v1411Btn", "#bsChainIgnites", "Распространение и снаряды", "Proliferation and projectiles", "Цепной поджог, попадания и Огненный шар", "Chain ignites, shotgunning and returning Fireballs", "шок заморозка поджог снаряды proliferation nimis"],
    ["gems//v1411Btn", "#bsSentinelOfRadiance", "Возврат прежних свойств", "Restore previous effects", "Страж сияния, големы, Плут и Передышка Берека", "Sentinel of Radiance, golems, Trickster and Berek’s Respite", "ослабления восстановить свойства restored nerfs foulborn"],
    ["uniques", "#uDrop", "Тиры уников", "Unique tiers", "T0–T6, запрет дропа и синхронизация гадальных карт", "Set T0–T6, Never drop and sync target divination cards", "тиры т0 t1 t2 t3 t4 t5 вес синхронизация целевые карты"],
    ["uniques", "#uReqLvl", "Уровень для экипировки", "Required level", "Изменить требования уникального предмета", "Change the level needed to equip a unique", "требования"],
    ["uniques//v1430Btn", "#v1430Title", "Варианты уникальных предметов", "Unique variants", "Сравнить изменённые и наследные свойства уникальных предметов", "Compare changed and legacy modifiers of unique items", "уники варианты замена наследие foulborn vestigial unique"],
    ["idols/idols/iSubScaling", "#iSysEnabled", "Идолы", "Idols", "Включить идолы, дроп и торговлю у Фаустуса", "Enable idols, drops and Faustus trading", "идол фрекия phrecia idols"],
    ["idols/idols/iSubScaling", "#iSysMinLevel", "Мин. уровень локации для Идолов", "Idol min area level", "Уровень зоны, с которого начинают падать идолы (ниже 68 — включая акты)", "Minimum zone level for idol drops (below 68 includes campaign)", "уровень идолы акты карты"],
    ["idols/idols/iSubScaling", "#iSysNightmareOnly", "Идолы только с Nightmare-карт", "Idols on Nightmare maps only", "Ограничить дроп идолов только T17 Nightmare-картами", "Restrict idol drops to T17 Nightmare maps only", "nightmare найтмар t17 sanctuary citadel fortress abomination ziggurat"],
    ["idols/idols/iSubScaling", "#iSysUniqueIdols", "Уникальные Идолы (вкл/выкл)", "Unique Idols toggle", "Полностью включить или отключить дроп, Фаустуса и эффекты уникальных идолов", "Toggle unique idol drops, Faustus gambles, and 4x5 panel effects", "уникальные идолы отключить"],
    ["idols/idols/iSubScaling", "#iMapEnabled", "Сложность карт с идолами", "Idol map scaling", "Настроить влияние размера и числа идолов", "Scale monsters by idol size and count", "скейлинг"],
    ["idols/idols/iSubMods", "#idolModSearch", "Моды идолов", "Idol modifiers", "Найти и изменить свойства идолов", "Find and edit idol stats", "аффиксы"],
    ["idols/idols/iSubUniques", "#idolUniqueSearch", "Уникальные идолы", "Unique idols", "Посмотреть доступные уникальные идолы", "Browse unique idols", "уники"],
    ["idols/affliction", "#aff-forestChancePct", "Чармы и Viridian Wildwood", "Charms and Wildwood", "Шанс леса и награды Affliction", "Configure forest encounters and Affliction rewards", "виспы огоньки primalist чармы прималист дикий лес диколесье wildwood"],
    ["idols/affliction", "#aff-enableWarden", "Хранитель Маджи (Warden of the Maji)", "Warden of the Maji", "Настойки, Barkskin и Oath of the Maji в Viridian Wildwood", "Tinctures, Barkskin and Oath of the Maji in Viridian Wildwood", "warden maji хранитель маджи barkskin настойки дикий лес диколесье wildwood"],
    ["idols/affliction", "#aff-fixOathOfTheMajiBootsSpeed", "Клятва Маджи (Oath of the Maji)", "Oath of the Maji (+30% Boots MS)", "Серверный фикс +30% скорости бега без камней в сапогах", "Server fix for +30% movement speed with no gems in boots", "oath of the maji сапоги boots speed скорость бега клятва маджи"],
    ["idols/affliction", "#aff-enableWarlock", "Чернокнижник Туманов (Warlock of the Mists)", "Warlock of the Mists", "Pacify, Penance Mark, Affliction, Ravenous, Dark Effigy и магия крови", "Pacify, Penance Mark, Affliction, Ravenous, Dark Effigy and blood magic", "warlock mists чернокнижник туманов pacify penance mark affliction ravenous dark effigy shaman"],
    ["idols/affliction", "#aff-twwtDropChance", "То, что было отнято", "That Which Was Taken", "Задать шанс выпадения самоцвета", "Set the unique jewel drop chance", "twwt"],
    ["idols/affliction", "#aff-charmDropRate", "Выпадение чармов", "Charm drops", "Изменить частоту выпадения амулетов леса", "Tune the Wildwood charm drop rate", "талисманы"],
    ["idols/cadiro", "#cfCadiroEnabled", "Cadiro Perandus (за золото)", "Cadiro Perandus (Gold)", "Торговец Cadiro на картах за обычное золото 3.29", "Cadiro Perandus map merchant for regular 3.29 Gold", "кадиро перандус cadiro perandus золото gold торговец"],
    ["idols/cadiro", "#cfFatedEnabled", "Fated-уники (через Cadiro)", "Fated Uniques (Cadiro-only)", "Восстановление отключённых Fated-уников в ассортименте Cadiro", "Restore retired Fated Uniques exclusively via Cadiro offers", "fated уники судьбы кадиро asenath kaom tempest"],
    ["idols/cadiro", "#cfGoldChestsEnabled", "Сундуки Перандуса (золото)", "Perandus Gold Chests", "Опциональные сундуки с обычным золотом на картах с Cadiro", "Optional Perandus chests dropping regular Gold in maps", "сундуки перандус золото chest"],
    ["idols/cadiro", "#cfTiersTable", "Тиры уников Cadiro (T0–T5)", "Cadiro unique tiers (T0-T5)", "Веса и базовые цены обычных уников у Cadiro по тирам", "Weights and Gold prices for regular uniques at Cadiro", "тиры кадиро цены золото"],
    ["idols/cadiro", "#cfFatedSearch", "Каталог Fated-уников", "Fated Uniques catalog", "Настройка весов и цен в золоте каждого Fated-уника", "Configure individual weight and Gold price per Fated Unique", "каталог fated вес цена"],
  ["idols/mirage", "#mirageEnabled", "Восстановленный Мираж (Faridun)", "Restored Mirage (Faridun)", "Энкаунтер Миража на картах, Варашта, желания и копия карты", "Mirage map encounter, Varashta wishes, and recreated map copy", "мираж фаридун варашта mirage faridun varashta djinn portal wish"],
  ["idols/mirage", "#mirageBlackBaryaChance", "The Black Barya (босс Saresh)", "The Black Barya (Saresh boss)", "Шанс дропа ключа Saresh и множители наград Миража", "Drop chance for Saresh boss key and Mirage reward multipliers", "black barya saresh бария сареш босс ключ астролябия astrolabe"],
  ["idols/mirage", "#mirageEnableWishCoins", "Монеты желаний (CurrencyWish*)", "Wish Coins (CurrencyWish*)", "5 монет Миража: имбюирование камней и пары Афаруд ↔ Маракетов", "5 Mirage coins: skill gem imbuing and Afarud <-> Maraketh unique pairs", "coin of restoration desecration knowledge power skill монеты желаний"],
    ["idols//v1428Btn", "#v1428Title", "Возвращённые татуировки", "Restored tattoos", "Настроить выпадение отключённых и запретных татуировок на картах Атласа", "Configure disabled and forbidden tattoo drops in Atlas maps", "татуировки запретные маканга ascendancy tattoo forbidden makanga"],
    ["idols//v1431Btn", "#v1431Title", "Вневременные самоцветы", "Timeless jewels", "Проверить эффект номера вневременного самоцвета на выбранном узле дерева", "Preview a Timeless jewel seed effect on a selected passive tree node", "вневременные самоцветы исторический самоцвет бездна сид timeless abyss seed jewel festering vengeance extinguishing grasp baleful dominion destructive aspiration reclaimed malevolence"],
    ["loot/loot/lSubBosses", "#bossEditor", "Дроп-таблицы боссов и Pity", "Boss drops and Pity", "Гарант награды после серии неудач", "Set up Bad Luck Protection for boss rewards", "пити pity гарант босс боссы шейпер древний сирус мейвен убер shaper elder sirus maven uber"],
    ["loot/loot/lSubCategories", "#lootGlobalCard", "Веса дропа", "Drop weights", "Общие множители добычи", "Adjust global loot multipliers", "дроп лут loot"],
    ["loot/loot/lSubCategories", "#lootKindsCard", "Категории добычи", "Loot categories", "Настроить частоту выпадения по типам", "Change drop rates by item type", "веса"],
    ["loot/loot/lSubCategories", "#tierCardCurr", "Веса валюты", "Currency weights", "Пороги редкости и множители валюты", "Set currency rarity thresholds and multipliers", "валюта диваны divine chaos"],
    ["loot/loot/lSubCategories", "#tierCardCard", "Веса гадальных карт", "Divination card weights", "Изменить дроп редких карт, включая The Apothecary", "Tune chase cards such as The Apothecary", "гадалки аптекарь апотекари chase"],
    ["loot/loot/lSubCategories", "#tierCardScarab", "Веса скарабеев", "Scarab weights", "Изменить дроп по тирам", "Adjust scarab drops by tier", "скарабеи скарабы"],
    ["loot/loot/lSubCategories", "#tierCardUniq", "Веса уникальных предметов", "Unique drop weights", "Настроить множители тиров уников", "Change drop multipliers by unique tier", "уники"],
    ["campaign/qol", "#lootFullStackCard", "Полные стаки", "Full Stack Drops", "Валюта и карты выпадают целыми пачками", "Drop currency and cards in full stacks", "стак стаки пачки фулстак qol"],
    ["campaign/qol", "#bsNamesmith", "Имена предметов и монстров", "Item and monster names", "Namesmith для редких предметов и монстров", "Namesmith for rare items and monsters", "rename /rename имя переименование"],
    ["campaign/qol", "#lAcMergeEnabled", "Очистка и слияние лута", "Loot Cleanup & Merging", "Слияние свитков и мелкой валюты", "Merge scrolls and small currency drops", "мусор объединение очистка анти-клаттер антиклаттер clutter anti-clutter qol"],
    ["campaign/qol", "#lAcDeleteEnabled", "Удаление скрытого лута", "Delete hidden loot", "Убирать предметы, скрытые фильтром", "Remove items hidden by the filter", "антиклаттер анти-клаттер clutter очистка qol"],
    ["campaign/qol", "#lSiEnabled", "Умное опознавание дропа", "Smart Identify", "Опознавать потенциальные улучшения экипировки", "Identify possible equipment upgrades", "идентификация автоопознание qol"],
    ["loot/loot/lSubItems", "#lootItemSearch", "Вес отдельного предмета", "Individual item weight", "Найти валюту, карту или уник по имени", "Search for a currency, card or unique by name", "каталог"],
    ["loot/loot/lSubMonsters", "#lootProfilesBody", "Дроп монстров", "Monster drops", "Задать награды для разных групп монстров", "Tune rewards by monster group", "профили"],
    ["loot/loot/lSubMonsters", "#lootAffixCard", "Награды за опасные моды", "Dangerous modifier rewards", "Количество, редкость и золото за сложные свойства", "Adjust quantity, rarity and gold for dangerous mods", "iiq iir"],
    ["access//v1445Btn", "#v1445Title", "Инспектор тайника", "Stash inspector", "Проверить тайник и права гильдии", "Inspect saved stash and guild permissions", "тайник сундук инспектор ячейки stash inspect slots гильдия права guild permissions"],
    ["loot/loot/lSubMonsters", "#lootChestsCard", "Дроп сундуков", "Chest loot", "Обычные сундуки, Strongboxes, Smuggler's Cache (Heist) и сундуки лиг", "Regular chests, Strongboxes, Smuggler's Cache (Heist) and league chests", "ларцы strongbox smuggler cache heist blight expedition delve legion labyrinth тайник контрабандиста"],
    ["loot/loot/lSubMonsters", "#bsDropBlight", "Сундуки Скверны", "Blight chests", "Множители по типам и шанс Rotting Legion", "Per-type multipliers and Rotting Legion chance", "blight скверна"],
    ["loot/loot/lSubBosses", "#bsDropBosses", "Раритетные награды боссов", "Legacy Boss Drops", "Дополнительные шансы на уникальные предметы", "Extra chances for boss uniques", "legacydrops faridun atziri"],
    ["leagues//lgSubBtnLeagues", "#bsSentinel", "Усиление Sentinel", "Sentinel Empower", "Одна группа монстров, опыт и добыча", "One monster group, XP and drops", "bs_sentinel стражи группа"],
    ["leagues//lgSubBtnLeagues", "#bsDropShipping", "Награды за поставки", "Settlers Shipping", "Уникальные предметы за поставки в порты", "Unique rewards for port shipments", "поселенцы honoured alliance warrior's tale serle"],
    ["leagues//lgSubBtnLeagues", "#bsShippingEnabled", "Множители поставок", "Shipping multipliers", "Валюта, татуировки, снаряжение и уники", "Currency, tattoos, equipment and uniques", "поселенцы порт поставки shipping rewards"],
    ["loot/loot/lSubCategories", "#bsRarityEnabled", "Редкость 3.30", "3.30 rarity", "Влияние редкости на тиры валюты, карт и уников", "Rarity scaling for currency, card and unique tiers", "редкость тиры iir rarity"],
    ["loot/exciting/eSubWellRolled", "#bsUniqueModifierBiasPct", "Смещение значений свойств", "Roll bias", "Свойства уников и базовая защита", "Unique modifiers and base defences", "ролл смещение защита bias range"],
    ["loot/exciting/eSubWellRolled", "#eTwEnabled", "Окно тиров аффиксов", "Affix tier window", "Ограничить тиры модов для дропа, крафта и гамбы", "Limit mod tiers for drops, crafting and gambling", "t1 t2 t3 т1 т2 т3"],
    ["loot/exciting/eSubWellRolled", "#eWrEnabled", "Удачные броски", "Well-rolled items", "Перебрасывать слабые свойства", "Reroll weak modifiers", "реролл"],
    ["loot/exciting/eSubSpecial", "#excSpecialGrid", "Особые предметы", "Special items", "Настроить особые варианты дропа", "Configure special drops", "special"],
    ["loot/exciting/eSubExciting", "#excCardImp", "Случайные имплиситы", "Random implicits", "Шансы и исключения для собственных свойств", "Set implicit chances and exclusions", "имплисит"],
    ["loot/exciting/eSubExciting", "#excAscendantJewels", "Самоцветы Восхождения", "Ascendant Jewels", "Шанс и число узлов Восхождения", "Set chance and maximum Ascendancy nodes", "пассивки"],
    ["loot/exciting/eSubExciting", "#excEmpoweredGems", "Усиленные камни", "Empowered Gems", "Уровень и качество камней умений", "Set skill gem level and quality caps", "гемы"],
    ["loot/exciting/eSubExciting", "#excJackpot", "Джекпот", "Jackpot", "Шансы на два, три или четыре свойства", "Set chances for two, three or four effects", "свойства"],
    ["loot/exciting/eSubExciting", "#excSymbiotic", "Парные редкие предметы", "Symbiotic Rare Pairs", "Пары с боссов и из ларцов", "Set pair chances for bosses and strongboxes", "симбиоз"],
    ["loot/exciting/eSubScaling", "#excSubScaling", "Масштабирование лута", "Loot scaling", "Настроить рост наград", "Adjust reward scaling", "скейлинг"],
    ["loot/lootgenerator", "#panelLootGenerator", "Генератор лута", "Loot generator", "Смоделировать выпадение предметов", "Simulate item drops", "симулятор"],
    ["loot/filter", "#panelLootFilter", "Студия лут-фильтра", "Loot Filter Studio", "Генератор фильтра с учётом изменённых весов и сдвига тиров", "Generate a filter with adjusted weights and tier shifts", "фильтр лута лутфильтр lootfilter"],
    ["gamba//gSubChance", "#gPriceByCharacterLevel", "Цена гамбы", "Gambling price", "Считать стоимость по уровню текущего персонажа", "Use current character level for pricing", "гамба гвеннен торговцы gwennen"],
    ["gamba//gSubChance", "#gChanceBasePct", "Шанс получить уник", "Chance Orb", "Настроить превращение базы в уник", "Tune base-to-unique chances", "гамба шансы"],
    ["gamba//gSubChance", "#btnGChanceSimRun", "Симулятор гамбы", "Gambling simulator", "Проверить результат 10 000 попыток", "Simulate 10 000 attempts", "10000"],
    ["gamba//gSubAncient", "#gAncientUseLoot", "Древняя сфера", "Ancient Orb", "Связать веса с настройками лута", "Use loot weights for rerolls", "аншент"],
    ["gamba//gSubVoidborn", "#gVoidbornEnabled", "Ключ пустоты", "Voidborn Reliquary Key", "Настроить веса наград", "Adjust reward weights", "войдборн"],
    ["gamba//gSubStacked", "#gStackedEnabled", "Наборы гадальных карт", "Stacked Decks", "Настроить шансы карт из колод", "Tune card odds from decks", "деки стаки"],
    ["gamba//gSubValdo", "#gValdoEnabled", "Шкатулка Вальдо", "Valdo's Puzzle Box", "Веса наград, моды карт, шанс Void и симулятор", "Reward weights, map mods, Void chance and simulator", "вальдо valdo puzzle box пазл бокс шкатулка фойл"],
    ["gamba//gSubFaustus", "#faustusEnabled", "Биржа Фаустуса (SSF)", "Faustus Currency Exchange (SSF)", "Строгий белый список валют, комиссия в золоте, слоты и лимиты ордеров", "Strict currency allowlist, gold fee multiplier, order slots and limits", "фаустус биржа обмен валюты faustus currency exchange allowlist ssf комиссия"],
    ["gamba//v1435Btn", "#v1435Title", "Рецепты торговцев", "Vendor recipes", "Настроить обмен валют для соло-лиги с проверкой циклов", "Configure SSF vendor currency exchange rules with cycle checks", "соло обмен рецепт торговец ssf vendor recipe barter"],
    ["gamba//v1443Btn", "#v1443Title", "Асинхронная торговля", "Asynchronous trade", "Проверить цены объявлений", "Check listing prices", "асинхронный трейд лоты лилли trade listings buyout lilly"],
    ["gamba//v1444Btn", "#v1444Title", "Публикация курсов", "Publish rates", "Сравнить цены валют перед публикацией", "Compare prices before publishing", "курсы цены фаустус биржа rates faustus publish"],
    ["gamba//v1441Btn", "#v1441Title", "Баланс находок", "Economy flows", "Сравнить найденные валюты, продажи и изменение золота по часам", "Compare hourly pickups, vendor sales and gold change", "экономика приток расход золото тир economy sink gold tier"],
    ["cosmetics//cSubBtnDrops", "#cDropsEnabled", "Выдача косметики", "Cosmetic drops", "Включить получение косметических эффектов", "Enable cosmetic rewards", "mtx мтх скины"],
    ["cosmetics//cSubBtnPets", "#cPetsEnabled", "Питомцы", "Pets", "Настроить награды и тиры питомцев", "Set pet rewards and tiers", "петы /pet"],
    ["cosmetics//cSubBtnPets", "#cMapFilterEnabled", "Фильтр карт питомца", "Pet map filter", "Тиры, редкость, особые карты и контракты", "Map tier, rarity, special maps and contracts", "журналы чертежи карты автосбор map filter logbooks blueprints"],
    ["cosmetics//cSubBtnCollection", "#cColSearch", "Трекер коллекции", "Collection tracker", "Поиск открытой и недостающей косметики", "Find owned and missing cosmetics", "mtx"],
    ["cosmetics//cSubBtnCollection", "#bsOutfits", "Личные образы", "Private outfits", "Сохранение, примерка и обмен кодами", "Save, preview and share outfit codes", "mtx /outfit трансмог образ"],
    ["cosmetics//cSubBtnCollection", "#bsUnlockCurrencyOrbEffects", "Эффекты зарядов", "Currency Orb Charge Effects", "Открыть валютные сферы для эффекта зарядов", "Unlock orb variants for charge effects", "валюта сферы эффекты mtx"],
    ["trees///character", "[data-tree=character]", "Дерево пассивок и Восхождения", "Passive and Ascendancy tree", "Изменить узлы персонажа", "Edit character passives", "деревья дерьвя асценданси ноды"],
    ["trees///character", ".tree-bulk", "Массовые правки дерева", "Bulk tree edits", "Менять сразу несколько узлов", "Edit multiple nodes together", "массовое"],
    ["trees///character", ".tree-build", "Оверлей персонажа", "Character overlay", "Показать распределённые очки", "Show allocated passives", "билд"],
    ["trees///character", ".tree-semantic", "Цвета категорий", "Category colors", "Подсветить группы узлов", "Color nodes by category", "цвет"],
    ["trees///atlas", "[data-tree=atlas]", "Дерево Атласа", "Atlas tree", "Изменить пассивки карт", "Edit map passives", "атлас дерево атласа карты atlas passive tree maps"],
    ["loot//v1437Btn", "#v1437Title", "Избранные области", "Favoured areas", "Повысить шанс ключа в выбранных областях", "Increase map key drop chance in selected areas", "избранные карты атлас ключ favoured favorite map key"],
    ["loot//v1442Btn", "#v1442Title", "Карточки гадания", "Divination cards", "Проверить награды и добавить правила выпадения и обмена карточек", "Inspect native rewards and add additive drop and bonus exchange rules", "гадание карты набор награда divination reward area set"],
    ["trees///breach", ".tree-breach", "Дерево Разлома", "Breach Genesis Tree", "Очки веток, множитель нодов и награды Foulborn", "Branch points, node multiplier and Foulborn rewards", "брич брича разлом genesis breach"],
    ["console//conSubBtnBuilder", "[data-search]", "Конструктор предметов", "Item Builder", "Найти базу и добавить моды", "Choose a base and add modifiers", "базы конструктор кастом"],
    ["console//conSubBtnBuilder", "[data-give]", "Выдача предмета", "Give item", "Выбрать получателя готового предмета", "Select a character for the finished item", "выдать"],
    ["crafting//cSubVaal", "#cVaalEnabled", "Коррапт предметов", "Item corruption", "Настроить исходы сферы Ваал", "Tune Vaal Orb outcomes", "осквернение"],
    ["crafting//cSubVaal", "#btnVGmPreset2123", "Ваал-коррапт камней", "Vaal gem corruption", "Гарантии +1 уровня, 23% качества и ваал-версии", "Guarantee +1 level, 23% quality and Vaal conversion", "камни гемы 21/23 ваал коррапт"],
    ["crafting//cSubSynth", "#cSynthEnabled", "Предметы Synthesis", "Item synthesis", "Синтезированные свойства и переброс", "Adjust synthesized implicits and rerolls", "синтез синтеза synthesis /synth_reroll"],
    ["crafting//cSubPools", "#cPoolsEnabled", "Веса модов крафта", "Crafting mod weights", "Изменить пулы свойств и влияние", "Adjust modifier pools and influence", "веса модов"],
    ["crafting//cSubBench", "#cBenchUnlockAll", "Рецепты верстака", "Bench recipes", "Разблокировать все рецепты", "Unlock all crafting recipes", "/recipes_unlock разблокировка"],
    ["crafting//cSubBench", "#cHarvestEnabled", "Классический крафт Harvest", "Classic Harvest Crafting", "Добавлять и удалять моды за жизненную силу", "Augment, remove or keep prefixes and suffixes for Lifeforce", "жатва жатвы harvest харвест /harvest keep prefixes suffixes removenon randomise lucky reforge fracture upgrade magic elemental 3.11"],
    ["crafting//cSubBench", "#cHarvestKeepPreSuf", "Сохранение префиксов и суффиксов", "Keep prefixes or suffixes", "Защитить часть свойств при перековке", "Protect modifiers when reforging", "жатва harvest"],
    ["idols/laborb", "#labOrbEnabled", "Сфера Labyrinth", "Labyrinth Enchant Orb", "Зачарование шлема, перчаток, ботинок и пояса + дроп с Изаро и сундуков", "Enchant helmet, gloves, boots and belt + Izaro and Lab chest drops", "лаб лабиринт лабиринта энчант зачарование сфера lab enchant labyrinth orb divine font изаро izaro"],
    ["crafting//cSubSim", "#cSimMode", "Симулятор крафта", "Crafting simulator", "Проверить вероятности без расхода валюты", "Test odds without spending currency", "симуляция"],
    ["crafting//routeCrafting3Recombinator", "#v1449Title", "Сравнение вариантов Recombinator", "Compare recombinator options", "Сравнить стоимость в золоте и пыли и шанс двух вариантов", "Compare gold, dust cost and transfer chance for two options", "рекомбинатор пыль recombinator dust sentinel 3.18"],
    ["crafting//v1420Btn", "#v1420Title", "Гнёзда и свойства", "Sockets and affixes", "Настроить шанс цветных гнёзд, пределы префиксов и суффиксов и максимум гнёзд по классам", "Tune coloured socket chance, rare affix limits and max sockets by item class", "сокеты линки цвет аффиксы socket rare prefix suffix"],
    ["crafting//v1432Btn", "#v1432Title", "Правила применения валют", "Currency permissions", "Запретить группы валют, защита 6-линка и статус слепка", "Block currency groups, protect six-links and view imprint status", "конфликт господство раскол туман ваал eldritch conflict dominance fracturing mist volatile tainted 6-link 6-линк слепок вечная сфера eternal imprint монеты навыков skill coins /bs_reroll_imbue"],
    ["crafting//v1433Btn", "#v1433Title", "Сферы карт", "Map orbs", "Настроить повышение ступени и смену обычных карт", "Configure map tier upgrades and legacy map rerolls", "горизонты предвестник horizon harbinger maps"],
    ["leagues//lgSubBtnCustom", "#lgCustomSearch", "Свои свойства карт", "Custom map stats", "Добавить параметр по имени или ID", "Find a stat by name or ID", "статы"],
    ["difficulty//dcSubBtnBase", "#dcGlobalHp", "Здоровье монстров", "Monster health", "Множитель запаса жизни врагов", "Scale enemy life", "хп hp"],
    ["difficulty//dcSubBtnBase", "#dcGlobalDmg", "Урон монстров", "Monster damage", "Изменить силу атак врагов", "Scale incoming monster damage", "дамаг"],
    ["difficulty//dcSubBtnBase", "#dcMapPackSize", "Группы монстров на картах", "Map pack size", "Изменить плотность противников", "Scale monster density on maps", "скейлинг карт"],
    ["difficulty//dcSubBtnBase", "#dcPlayerElePen", "Усложнения для игроков", "Player penalties", "Штрафы резистов, получаемый урон, восстановление и Tab-оверлей", "Resistance penalties, damage taken, recovery rate and Tab overlay", "приватная лига private league gauntlet модификаторы штрафы"],
    ["difficulty//dcSubBtnLevels", "#dcPaneLevels", "Сложность по уровню локации", "Difficulty by area level", "Диапазоны уровней 1–100: акты, белые, жёлтые, красные карты и T17+", "Area level brackets 1–100: acts, white, yellow, red maps & T17+", "уровни локаций тиры карт t17 area level"],
    ["difficulty//dcSubBtnBosses", "#dcPaneBosses", "Настройка конкретных боссов", "Specific boss overrides", "Точечное усиление вершинных, убер, лиговых, актовых и карточных боссов", "Tune individual Pinnacle, Uber, League, Act & Map bosses", "сирус мейвен шейпер древний сириус китава дарессо боссы sirus maven shaper elder kitava"],
    ["difficulty//dcSubBtnLeagues", "#dcPaneLeagues", "Сложность лиговых механик", "League mechanic difficulty", "Отдельные множители для Breach, Legion, Delirium, Harvest, Essence и др.", "Per-mechanic scaling for Breach, Legion, Delirium, Harvest, Essence, etc.", "разлом легион делириум жатва сущности ларцы изгнанники экспедиция спуск breach legion essence harvest"],
    ["difficulty//v1405Btn", "#v1405Title", "Каталог и движок формул", "Formula library", "Просмотр всех расчётов сервера, источников и версий правил", "Browse all server calculations, value sources and rule versions", "формулы расчёты песочница formula math sandbox"],
    ["difficulty//v1406Btn", "#v1406Title", "Защита и криты", "Defences and critical strikes", "Настроить броню, пределы, криты, укрепление, неуловимость и восстановление после удара", "Tune armour, caps, critical strikes, fortification, elusive and hit recovery", "уклонение блок подавление crit suppression evade укрепление неуловимость оглушение монстры fortification elusive stun recovery regen"],
    ["difficulty//v1407Btn", "#v1407Title", "Девять состояний и проклятия", "Nine ailments and curses", "Настроить длительность и силу состояний, проклятия, прокол, иссушение и порог монстров", "Tune ailment durations and effects, curses, impale, withered and monster threshold", "состояния состояниями дебаффы поджог кровь яд холод шок заморозка опаление хрупкость ошеломление метки ailments ignite bleed poison chill freeze shock scorch brittle sap hex mark прокол иссушение порог impale withered corrupted blood"],
    ["difficulty//v1408Btn", "#v1408Title", "Восстановление", "Recovery", "Настроить задержку оберега и щита, перезарядку, похищение и возврат урона", "Tune ward and shield delay, recharge, leech limits, recoup and deferred loss", "лич рекуп отложенный урон ward es leech recoup"],
    ["difficulty//v1409Btn", "#v1409Title", "Заряды", "Charges", "Настроить длительность, пределы, снижение урона, силу свойств за заряд и ярость", "Tune charge duration, caps, damage reduction, per-charge scaling and Rage", "заряды выносливость ярость энергия charge endurance frenzy power rage спад"],
    ["difficulty//v1410Btn", "#v1410Title", "Флаконы и настойки", "Flasks and tinctures", "Настроить вместимость, расход зарядов, силу флаконов и параметры настоек", "Tune flask capacity, charge cost, effect scaling, recovery and tinctures", "фласки тинктуры flask tincture burn"],
    ["difficulty//v1422Btn", "#v1422Title", "Групповая игра", "Party play", "Настроить здоровье врагов и количество добычи в группе, расчёт доли опыта", "Tune party monster life and item quantity scaling and experience share", "кооп пати группа coop party multiplayer xp"],
    ["campaign/qol", "#qolAutoLevelGems", "Автоповышение готовых камней", "Auto-Level Ready Gems", "Автоуровни, /bs_gemcap, защита CWDT, лимиты и задержка", "Auto-level gems, /bs_gemcap, CWDT guard, caps and delay", "автокамни камни авто автокач lockgem cwdt gemcap gemlock bs_gemcap qol удобства"],
    ["loot/loot/lSubCategories", "#lootIndepCard", "Независимые множители категорий", "Independent Category Multipliers", "Усиливают или урезают валюту, уники, камни, флаконы, экипировку, карты и скарабеев отдельно", "Scale currency, uniques, gems, flasks, equipment, cards or scarabs independently", "независимые уники uniques валюта currency флаконы flasks экипировка equipment камни gems карты скарабеи"],
    ["loot/loot/lSubCategories", "#lootFlaskSubCard", "Подпулы флаконов (сохранение 0–1)", "Flask Sub-Pools (Keep Rate 0–1)", "Флаконы здоровья/маны, вспомогательные, настойки и % долей", "Recovery/Utility flasks, tinctures and live drop share %", "флаконы flasks recovery utility tincture доли share"],
    ["loot/loot/lSubCategories", "#lootIirPicksWrap", "Влияние IIR на тиры дропа", "IIR Tier Upgrades", "Редкость улучшает тиры валюты, гадальных карт и уников", "Item Rarity upgrades currency, div card and unique tiers", "tierpicks iir редкость тир валюта currency more area iiq"],
    ["campaign/qol", "#qolAutoOpenDoors", "Автооткрытие дверей", "Auto-open doors", "Открывать двери кампании рядом с игроком", "Open nearby campaign doors", "двери /auto_doors qol удобства"],
    ["campaign/qol", "#qolSuppressShroudWalker", "Фильтр Headhunter", "Headhunter filter", "Убрать Shroud Walker и другие украденные свойства", "Suppress Shroud Walker and other stolen modifiers", "hh хх хедхантер /bs_hhfilter Inspired Learning Ice Prison Temporal Bubble Echoist Mana Siphoner Magma Barrier Trickster"],
    ["campaign/qol", "#qolCharacterSizeEnabled", "Размер персонажа", "Character size", "Фиксированный масштаб или предел роста", "Fixed size or visual cap", "размер рост scale size cap"],
    ["campaign/qol", "#qolFullMapReveal", "Мини-карта и радар", "Minimap and radar", "Раскрытие карты, видимость добычи и метки монстров", "Map reveal, ground item range and monster icons", "радар туман монстры loot reveal radar"],
    ["campaign/qol", "#qolGoldPickupMultiplier", "Множитель подбора золота", "Gold pickup multiplier", "Увеличить радиус подбора золота", "Extend gold pickup range", "золото автоподбор gold radius"],
    ["campaign/qol", "#qolAutoOpenChests", "Сундуки и бочки", "Chests and barrels", "Автооткрытие обычных сундуков и дверей карт", "Automatically open regular chests and map doors", "двери карты бочки автооткрытие auto open"],
    ["campaign/qol", "#qolFixAct4Softlocks", "Фиксы софтлоков Акта 4", "Act 4 softlock fixes", "Двери The Grand Arena (Daresso) и Oriath Portal в The Ascent", "The Grand Arena (Daresso) doors and The Ascent Oriath Portal", "софтлок softlock акт 4 act 4 daresso дарессо grand arena ascent oriath resonator резонатор портал"],
    ["campaign/qol", "#qolFixNaturalMapTierDrops", "Естественный дроп карт +1/+2 тира", "Natural +1/+2 map tier drops", "Восстановить базовый апгрейд тира карт без нодов Атласа и Voidstones", "Restore natural higher-tier map drops without Atlas nodes or Voidstones", "карты тир tier +1 +2 map drop qol удобства"],
    ["campaign/qol/btnJumpQolDeposit", "#v1448Title", "Личный тайник и команды", "Personal stash and commands", "Приоритет вкладок при Ctrl+Click, правила и команды инвентаря", "Ctrl+Click tab priority, rules and inventory commands", "тайник назначение проверка маршрута рюкзак qol stash deposit affinity affinities route inspector keep backpack ctrl click /bs_deposit /bs_sort /bs_id /bs_maps_upgrade /bs_portal shift"],
    ["campaign/qol/btnJumpQolLimits", "#v1421Title", "Лимиты персонажа и золото", "Character limits and gold", "Радиус автоподбора золота и ограничения татуировок и самоцветов", "Gold auto-pickup radius and tattoo and jewel limits", "золото подбор вневременной радиус qol gold timeless impossible escape"],
    ["campaign/campaign/v1404Btn", "#v1404Title", "Синхронизация прогрессии", "Progression sync", "Возврат потери XP, кривая штрафа добычи, сверка прогрессии и правила лиги", "XP penalty recovery, drop penalty curve, progression sync and league rules", "опыт очки уровень xp passive points level штраф добыча лига опыт камней penalty drop league gem"],
    ["campaign/campaign/v1404Btn", "#treePointsPanel", "Множители очков деревьев", "Tree point multipliers", "Проверка очков персонажей во всех лигах", "Check character points across all leagues", "очки дерево книги восхождение диколесье атлас books ascendancy wildwood atlas lockout"],
    ["campaign/campaign/dcSubBtnCampaign", "#dcActsXp", "Опыт в актах", "Campaign XP", "Множитель опыта в кампании", "Scale experience in acts", "опыт xp экспа"],
    ["campaign/campaign/dcSubBtnCampaign", "#dcActsIiq", "Количество добычи в актах", "Act item quantity", "Изменить количество дропа", "Scale campaign drops", "iiq скейлинг актов"],
    ["campaign/campaign/dcSubBtnCampaign", "#dcActsIir", "Редкость добычи в актах", "Act item rarity", "Изменить редкость дропа", "Scale campaign rarity", "iir"],
    ["campaign/campaign/dcSubBtnCampaign", "#dcAutoWp", "Путевые точки", "Waypoints", "Автоматически открывать точки кампании", "Automatically unlock campaign waypoints", "вейпоинты вп waypoint"],
    ["idols/paragon", "#dcPaneParagon", "Парагон", "Paragon", "Прогресс после сотого уровня", "Progress beyond level 100", "опыт"],
    ["campaign/campaign/dcSubBtnSkip", "#scEnabled", "Пропуск кампании", "Skip campaign", "Стартовый уровень, награды и очки", "Set starting level, rewards and points", "скип пропустить акты"],
    ["campaign/campaign/dcSubBtnSkip", "#bsSandboxRoster", "Тестовый ростер", "Sandbox roster", "Проверить имена, восхождения и свободные слоты", "Check names, ascendancies and free slots", "песочница персонажи предпросмотр roster preview"],
    ["campaign/campaign/dcSubBtnFast", "#fcEnabled", "Ускорение кампании", "Faster campaign", "Увеличить опыт и скорость прохождения", "Boost experience and movement speed", "быстрые акты"],
    ["challenges//chSubBtnLadder", "#chSubBtnLadder", "Ладдер", "Ladder", "Рейтинг персонажей и снимки лиги", "View rankings and league snapshots", "топ"],
    ["challenges//chSubBtnBuilds", "#v1425Title", "Экспорт сборки", "Build export", "Выбор разбойника и дополнительные уровни Paragon при экспорте в Path of Building", "Bandit choice and Paragon levels in Path of Building export", "разбойник парагон экспорт поб pob bandit paragon"],
    ["challenges//chSubBtnBuilder", "#chSubBtnBuilder", "Достижения", "Challenges", "Создать испытания и награды", "Build challenges and rewards", "ачивки"],
    ["challenges//chSubBtnMilestones", "#chSubBtnMilestones", "Этапы достижений", "Milestones", "Настроить награды за прогресс", "Set progress rewards", "этапы"],
    ["challenges//chSubBtnPlayers", "#chSubBtnPlayers", "Прогресс игроков", "Player progress", "Проверить выполнение испытаний", "Review challenge completion", "игроки"],
    ["challenges//chSubBtnStats", "#chSubBtnStats", "Статистика игроков", "Player statistics", "Посмотреть показатели персонажей", "Inspect character stats", "/bs_stats"],
    ["challenges//chSubBtnDropFeed", "#dfEnabled", "Лента редкого дропа", "Drop Feed", "Объявления в чат с линками и настройкой тиров", "Announce rare drops with item links and tier filters", "дропфид линки"],
    ["challenges//chSubBtnSpectres", "#spectresEnabled", "Библиотека спектров", "Spectre library", "Личная книга и расчётный DPS", "Personal book and estimated DPS", "призраки тела избранное spectres corpse favorites dps"],
    ["challenges//chSubBtnDeathRecap", "#drEnabled", "Разбор смертей", "Death Recap", "Таймлайн урона и дебаффы перед смертью", "Inspect damage timeline and debuffs before death", "смерти смукти смерть гибель урон рип deaths death recap rip"],
    ["challenges//chSubBtnDeathRecap", "#v1424Title", "Личный разбор смерти", "Private death summary", "Отправлять краткую строку с последним ударом, уроном и потерей опыта в личный чат", "Send a short private chat summary with last hit, window damage and XP lost", "смерть удар опыт личный recap death hit whisper"],
    ["access//aSubBtnFirewall", "#aFirewallEnabled", "Фаервол команд", "Command firewall", "Управлять правами и списком администраторов", "Manage permissions and administrators", "фаервол доступ"],
    ["access//aSubBtnFirewall", "#v1403Title", "Защита команд", "Command protection", "Ограничить служебные команды Атласа и шахты только администраторами", "Restrict Atlas and Delve dev commands to administrators only", "атлас шахта сульфит питомец atlas delve sulphite pet"],
    ["access//aSubBtnFirewall", "#chatHubCard", "Игровой чат", "Game chat", "Общие каналы Global и Trade", "Manage Global and Trade channels", "чат chat chathub торговля"],
    ["access//aSubBtnFirewall", "#chatHubMergeLanguages", "Объединение языков чата", "Merge chat languages", "Объединить каналы RU и EN", "Share channels across RU and EN", "chathub"],
    ["access//aSubBtnFirewall", "#chatHubAutoJoinGlobal", "Автовход в Global", "Auto-join Global", "Подключать к общему каналу", "Join global chat on login", "чат"],
    ["access//aSubBtnFirewall", "#chatHubAutoJoinTrade", "Автовход в Trade", "Auto-join Trade", "Подключать к торговому каналу", "Join trade chat on login", "чат"],
    ["access//aSubBtnFirewall", "#chatHubBroadcastInput", "Системное объявление", "System broadcast", "Написать всем игрокам", "Send a server-wide message", "анонс чат"],
    ["access//routeServer0History", "#aRevisionsCard", "История ревизий", "Revision history", "Откатить сохранённые изменения", "Roll back saved changes", "ревизии ревизия история откат журнал изменений revisions revision history rollback"],
    ["access//aSubBtnWeb", "#aNewPassword", "Пароль администратора", "Admin password", "Защитить доступ к панели", "Protect admin access", "пароль"],
    ["access//aSubBtnWeb", "#aPortalPortEnabled", "Гостевой портал 7076", "Guest portal 7076", "Настроить режим доступа, порт и приветствие", "Configure access, port and welcome message", "гости режимы"],
    ["access//aSubBtnConnect", "#aSubConnect", "Подключение игроков", "Player connections", "Подготовить инструкции подключения", "Prepare connection instructions", "vpn porthole"],
    ["access//aSubBtnStash", "#aSubStash", "Вкладки сундука", "Stash tabs", "Настроить хранилище аккаунта", "Manage account storage", "тайник"],
    ["access//aSubBtnStash", "#v1436", "Копирование при изъятии", "Copy on withdrawal", "Личные вкладки тестовой лиги", "Personal tabs in the test league", "песочница копировать sandbox copy withdraw"],
    ["access//v1426Btn", "#v1426Title", "Резервная копия", "Database backup", "Создать проверенную копию баз персонажей и аккаунтов", "Create a verified copy of character and account databases", "база персонажи аккаунты копия vacuum backup auth characters"],
    ["access//v1427Btn", "#v1427Title", "Расписание копий", "Backup schedule", "Интервал автоматического резервного копирования и предел копий", "Automatic backup interval and backup set limit", "таймер бэкап автоматически schedule backup timer"],
    ["access//v1450Btn", "#v1450Title", "Снимки персонажей и тайников", "Character and stash save states", "Сравнить или восстановить офлайн-снимок", "Compare or restore an offline snapshot", "снимки сохранения тайник персонаж snapshot restore save states"],
    ["core", "[data-core=mods]", "Конфликты модов", "Mod conflicts", "Проверить совместимость модификаций", "Check mod compatibility", "совместимость"],
    ["core", "[data-core=check]", "Проверка билда", "Build check", "Проверить сборку персонажа", "Check a character build", "pob"],
    ["core", "[data-core=content]", "Готовность контента", "Content readiness", "Посмотреть поддержку механик", "Review supported mechanics", "реестр"],
    ["console//conSubBtnConsole", "#conInput", "Команды", "Commands", "Ввести команду для выбранного игрока", "Enter a command for a player", "команды commands сброс квестов вейпоинтов quest_preset waypoints"],
    ["console//conSubBtnConsole", "#bsCharacterTools", "Быстрые инструменты персонажа", "Quick character tools", "Уровень, золото и Пантеон в песочнице", "Level, gold and Pantheon in the sandbox", "песочница сброс очки персонаж sandbox tools refund"],
    ["loot/exciting/eSubExciting", "#eExpEnabled", "Превышение лимита 3+3", "Exceed the 3+3 cap", "Разрешить дополнительные свойства", "Allow extra modifiers", "лимит"],
    ["loot/exciting/eSubExciting", "#eEmpEnabled", "Усиленный модификатор", "Empowered modifier", "Увеличить значение одного свойства", "Boost one modifier", "усиление"],
    ["loot/exciting/eSubExciting", "#excCardPres", "Уведомления о луте", "Loot notifications", "Отображение особых предметов и оповещения", "Set special item and chat alerts", "оповещения"],
    ["campaign/qol", "#lAcMergeScrolls", "Слияние свитков", "Merge scrolls", "Объединять выпавшие свитки", "Combine dropped scrolls", "свитки qol"],
    ["campaign/qol", "#lAcMergeBasic", "Слияние мелкой валюты", "Merge basic currency", "Объединять мелкую валюту в пачки", "Combine small currency drops", "мелочь qol"],
    ["cosmetics//cSubBtnDrops", "#cFpbEnabled", "Буст первого питомца", "First-pet boost", "Ускорить получение первого питомца", "Increase first pet drop odds", "автосбор"],
    ["crafting//cSubBench", "#cBenchEnabled", "Верстак", "Crafting bench", "Изменить рецепты и силу модов", "Tune recipes and modifier strength", "верстак"],
    ["crafting//cSubBench", "#cHarvestAugment", "Добавление свойства", "Harvest Augment", "Добавить мод через Harvest", "Add a modifier with Harvest", "аугмент жатва harvest"],
    ["crafting//cSubBench", "#cHarvestRemove", "Удаление свойства", "Harvest Remove", "Удалить мод через Harvest", "Remove a modifier with Harvest", "ремув жатва harvest"],
    ["crafting//cSubBench", "#cHarvestRemoveAdd", "Замена свойства", "Harvest Remove and Add", "Заменить мод через Harvest", "Replace a modifier with Harvest", "ремув адд жатва harvest"],
    ["crafting//cSubBench", "#cHarvestCostMult", "Стоимость Harvest", "Harvest cost", "Изменить расход жизненной силы", "Scale Lifeforce cost", "lifeforce жатва harvest"],
    ["campaign/campaign/dcSubBtnCampaign", "#dcBonusPerQuest", "Очки за квесты", "Quest passive points", "Дополнительные пассивки за задания кампании", "Add passive points to campaign quest rewards", "квесты"],
    ["campaign/campaign/dcSubBtnCampaign", "#dcFlatRefund", "Очки сброса", "Refund points", "Дополнительные очки возврата пассивок", "Grant extra passive refunds", "сброс"],
    ["campaign/campaign/dcSubBtnCampaign", "#dcFlatAtlas", "Дополнительные очки Атласа", "Bonus Atlas points", "Изменить запас очков карт", "Grant extra Atlas passives", "атлас"],
    ["challenges//chSubBtnDropFeed", "#dfAnnounceInChat", "Объявления о дропе", "Drop announcements", "Публиковать ссылки на предметы в чате", "Share item links in chat", "линки"],
    ["challenges//chSubBtnDropFeed", "#dfMaxUniqueTier", "Порог тира для ленты", "Drop feed tier cutoff", "Ограничить объявления по редкости уников", "Filter unique announcements by tier", "тиры"],
    ["challenges//chSubBtnDeathRecap", "#drWindowSec", "Окно разбора смерти", "Death recap window", "Сколько секунд хранить перед смертью", "Set how many seconds to capture before death", "таймлайн"],
    ["access//aSubBtnFirewall", "#chatHubEnabled", "Включение игровых каналов", "Enable chat channels", "Включить Global и Trade", "Enable Global and Trade", "каналы"],
    ["access//aSubBtnFirewall", "#aRespecAccess", "Доступ к сбросу", "Respec permissions", "Настроить права на сброс", "Set who can respec", "сброс"],
    ["access//aSubBtnWeb", "#aListenExternal", "Внешние подключения", "External connections", "Разрешить доступ из сети", "Allow network access", "сеть"],
    ["!", "#btnLeagueProfiles", "Профили лиги", "League profiles", "Открыть готовые пресеты баланса", "Browse balance presets", "пресеты vanilla ssf+ turbo endgame challenge sandbox"],
    ["!", "#btnCopyPatchHdr", "Патчноут", "Patch notes", "Экспортировать список изменений", "Export the change log", "экспорт патчноут patchnotes"],
    ["!", "#langBtn", "Переключить язык", "Switch language", "Сменить RU / EN", "Toggle RU / EN", "язык"],
    ["!", "#hdrModified", "Активные правки", "Active edits", "Открыть счётчик изменений", "Browse modified settings", "счётчик"],
    ["leagues//lgSubBtnMapsCore", "[data-lg-group=global_maps]", "Карты и общие шансы лиг", "Maps & Global League Chances", "Настроить параметры механики на картах", "Customize map encounter settings", "карты паки глобальный шанс лиг global_maps maps"],
    ["leagues//lgSubBtnMapsCore", "#v1412Title", "Переопределения модулей", "Module overrides", "Настройки модулей и режим ИИ монстров", "Module overrides and monster AI timing mode", "модуль настройки перезагрузка modules overrides reload ИИ бюджет ai timing budgeted"],
    ["leagues//lgSubBtnMapsCore", "[data-lg-group=atlas_endgame]", "Атлас и боссы карт", "Atlas & Map Bosses", "Настроить параметры механики на картах", "Customize map encounter settings", "атлас боссы карт iiq iir atlas_endgame atlas"],
    ["leagues//lgSubBtnMapsCore", "[data-lg-group=strongbox]", "Strongboxes", "Strongboxes", "Настроить параметры механики на картах", "Customize map encounter settings", "ларцы сундуки стронгбоксы ambush"],
    ["leagues//lgSubBtnMapsCore", "[data-lg-group=shrine]", "Shrines", "Shrines", "Настроить параметры механики на картах", "Customize map encounter settings", "алтари святилища шрайны domination"],
    ["leagues//lgSubBtnMapsCore", "#v1440Title", "Сочетания святилищ", "Shrine combinations", "Настроить пару эффектов святилища и длительность", "Pair a main shrine effect with an extra blessing and duration", "святилище благословение шрайн shrine buff custom"],
    ["leagues//lgSubBtnMapsCore", "#v1413Third", "Эволюция святилища", "Shrine evolution", "Настройка снижения шанса эволюции святилища", "Configure Shrine evolution decline coefficient", "эволюция святилище шрайн shrine evolution decline"],
    ["leagues//lgSubBtnMapsCore", "[data-lg-group=anarchy]", "Rogue Exiles", "Rogue Exiles", "Настроить параметры механики на картах", "Customize map encounter settings", "бродячие изгнанники anarchy"],
    ["leagues//lgSubBtnMapsCore", "[data-lg-group=torment]", "Torment", "Torment", "Настроить параметры механики на картах", "Customize map encounter settings", "терзаемые мучительные духи spirits"],
    ["leagues//lgSubBtnMapsCore", "[data-lg-group=vaal_side]", "Vaal Side Areas", "Vaal Side Areas", "Настроить параметры механики на картах", "Customize map encounter settings", "побочные зоны ваал vaal_side"],
    ["leagues//lgSubBtnMapsCore", "[data-lg-group=allflame_embers]", "Allflame Embers", "Allflame Embers", "Настроить параметры механики на картах", "Customize map encounter settings", "всепламя угли паки allflame_embers"],
    ["leagues//lgSubBtnMapsCore", "#v1419Title", "Бури", "Tempests", "Сияющая буря и относительные веса храмовых бурь для новых карт", "Radiant storm and relative temple storm weights for new maps", "бури храм сияние tempest storm radiant"],
    ["leagues//lgSubBtnMapsCore", "#v1438Title", "Правила устройства карт", "Map device rules", "Бесплатное усиление карт, защита и Натиск монстров", "Free map enhancement, guards and Monster Onslaught", "кирак крафты устройство усиления kirac device crafts защита регенерация натиск onslaught recharge"],
    ["leagues//lgSubBtnLeagues", "#v1439Title", "Наёмники Трартуса", "Mercenaries of Trarthus", "Шанс встречи, порог уровня в актах, спутник и ставка", "Encounter chance, campaign level gate, companion and wager", "наёмник ставка дуэль изгнание экипировка trarthus mercenary wager hire companion exile banish bs_merc"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=deepwater]", "Curse of the Allflame (3.29)", "Curse of the Allflame (3.29)", "Настроить параметры механики на картах", "Customize map encounter settings", "глубоководье плавания фонари дукаты deepwater sulphur сера бутылки bottle подлодка сундуки cursed ducat проклятые дукаты craiceann kindling allflame"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=faridun]", "Mirage (Faridun)", "Mirage (Faridun)", "Настроить параметры механики на картах", "Customize map encounter settings", "фаридун мираж faridun"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=mercenary]", "Mercenaries", "Mercenaries", "Настроить параметры механики на картах", "Customize map encounter settings", "наёмники наемники mercenary"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=wildwood]", "Viridian Wildwood", "Viridian Wildwood", "Настроить параметры механики на картах", "Customize map encounter settings", "виридианский дикий лес диколесье огоньки wisps wildwood"],
    ["leagues//lgSubBtnLeagues", "#v1413Second", "Дикий лес · нативный модуль", "Wildwood · native module", "Шанс появления леса, мин. уровень карты, огоньки и запас света", "Forest spawn chance, min map level, wisp yield and light fuel", "дикий лес огоньки свет топливо wisps fuel wildwood native"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=harvest]", "Harvest", "Harvest", "Настроить параметры механики на картах", "Customize map encounter settings", "священная роща харвест lifeforce"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=breach]", "Breach", "Breach", "Настроить параметры механики на картах", "Customize map encounter settings", "разломы ульи брич brequel hive wombgift дары утробы provisioning lavish ancient mysterious"],
    ["leagues//lgSubBtnLeagues", "#lgWombBox", "Соотношение и множители Wombgifts", "Wombgift Weights & Multipliers", "Веса, отключение и индивидуальные множители 4 видов Wombgifts", "Weights, disable toggle and per-type multipliers for all 4 Wombgifts", "wombgift wombgifts дары утробы provisioning lavish ancient mysterious breach брич разлом"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=expedition]", "Expedition", "Expedition", "Настроить параметры механики на картах", "Customize map encounter settings", "экспедиция журналы logbooks"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=legion]", "Legion", "Legion", "Настроить параметры механики на картах", "Customize map encounter settings", "легион монолиты генералы"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=blight]", "Blight", "Blight", "Настроить параметры механики на картах", "Customize map encounter settings", "скверна блайт башни масла"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=abyss]", "Abyss", "Abyss", "Настроить параметры механики на картах", "Customize map encounter settings", "бездна глубины шпиль стигии"],
    ["leagues//lgSubBtnLeagues", "#v1415Title", "Симулякр (волны)", "Simulacrum waves", "Нагрузка волн Симулякра, прогресс, шансы боссов и бонусная стопка", "Simulacrum wave pacing, progress, boss chances and wave bonus stack", "симулякр омни коссис волны simulacrum kosis omniphobia waves бонус награды reward bonus"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=delirium]", "Delirium", "Delirium", "Настроить параметры механики на картах", "Customize map encounter settings", "делириум туман симулякр кластеры"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=ritual]", "Ritual", "Ritual", "Настроить параметры механики на картах", "Customize map encounter settings", "ритуал дань сосуды"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=essence]", "Essence", "Essence", "Настроить параметры механики на картах", "Customize map encounter settings", "сущность эссенции сущности монолиты"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=beyond]", "Beyond", "Beyond", "Настроить параметры механики на картах", "Customize map encounter settings", "потусторонний мир бейонд"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=betrayal]", "Betrayal (Jun)", "Betrayal (Jun)", "Настроить параметры механики на картах", "Customize map encounter settings", "предательство синдикат джун"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=incursion]", "Incursion (Alva)", "Incursion (Alva)", "Настроить параметры механики на картах", "Customize map encounter settings", "вмешательство храм альва"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=bestiary]", "Bestiary (Einhar)", "Bestiary (Einhar)", "Настроить параметры механики на картах", "Customize map encounter settings", "бестиарий звери эйнар морриган"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=ultimatum]", "Ultimatum", "Ultimatum", "Настроить параметры механики на картах", "Customize map encounter settings", "ультиматум мастер испытаний"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=harbinger]", "Harbinger", "Harbinger", "Настроить параметры механики на картах", "Customize map encounter settings", "предвестники харбингеры осколки"],
    ["leagues//lgSubBtnLeagues", "[data-lg-group=heist]", "Heist", "Heist", "Настроить параметры механики на картах", "Customize map encounter settings", "кража ограбление тайники контрабандиста"],
    ["leagues//lgSubBtnLeagues", "#v1418Title", "Расчёты лиг", "League calculations", "Расчёты 15 лиг, квота портов Поселенцев и витрины Grand Heist", "Calculations for 15 leagues, Settlers port quota and Grand Heist curios", "кража ритуал экспедиция скверна жатва спуск бездна делирий ультиматум предательство потусторонние духи heist ritual expedition blight harvest delve abyss delirium ultimatum betrayal beyond torment квота пыль витрина легион вмешательство quota dust curio legion incursion settlers"],
    ["leagues//lgSubBtnEndgame", "[data-lg-group=delve]", "Delve (Niko)", "Delve (Niko)", "Настроить параметры механики на картах", "Customize map encounter settings", "спуск шахта нико сульфит азурит"],
    ["leagues//lgSubBtnEndgame", "[data-lg-group=settlers]", "Settlers (Kingsmarch)", "Settlers (Kingsmarch)", "Настроить параметры механики на картах", "Customize map encounter settings", "поселенцы калгуур руда кингсмарч"],
    ["leagues//lgSubBtnEndgame", "#v1413Title", "Кингсмарш, Дикий лес и эволюция", "Kingsmarch, Wildwood and evolution", "Настройки поселенцев Кингсмарша: руда, зарплаты, порт и карты", "Kingsmarch settlers native module: ore, wages, shipping and maps", "поселенцы руда поселение кингсмарш settlers ore kingsmarch town native"],
    ["leagues//lgSubBtnEndgame", "#v1417Title", "Святилище", "Sanctum", "Потеря решимости, ловушки, поглощение, комнаты и цены торговца", "Resolve loss, traps, absorption, visible rooms and merchant prices", "решимость вдохновение ловушки ауреусы sanctum inspiration merchant trap"],
    ["leagues//lgSubBtnEndgame", "[data-lg-group=sanctum]", "Forbidden Sanctum", "Forbidden Sanctum", "Сложность монстров Святилища и ссылка на дроп Lycia", "Forbidden Sanctum monster difficulty and Lycia boss drop link", "санктум святилище запретное лиция lycia sanctum"]
  ];
  const descriptions = {
    balance: ['Гемы, уники и деревья', 'Gems, uniques and trees'],
    combat: ['Механики боя и формулы', 'Combat mechanics and formulas'],
    content: ['Идолы, чармы, татуировки и Парагон', 'Idols, charms, tattoos and Paragon'],
    economy: ['Валюта, Фаустус и торговля', 'Currency, Faustus and trade'],
    players: ['Ладдер, сборки, достижения и статистика', 'Ladder, builds, achievements and stats'],
    server: ['Доступ, копии, совместимость и инструменты', 'Access, backups, compatibility and tools'],
    gems: ['Камни умений и пробуждённые поддержки', 'Edit skill gems and awakened supports'],
    uniques: ['Свойства и тиры уникальных предметов', 'Edit unique modifiers and tiers'],
    idols: ['Идолы, Viridian Wildwood и чармы', 'Configure idols, Wildwood and charms'],
    loot: ['Веса, боссы, генератор и фильтр', 'Tune weights, bosses, generator and filter'],
    gamba: ['Гамба и биржа Фаустуса', 'Gamba and Faustus exchange'],
    cosmetics: ['Эффекты, питомцы и коллекция', 'Manage effects, pets and collections'],
    trees: ['Пассивки, Атлас и Breach', 'Edit passive, Atlas and Breach trees'],
    crafting: ['Ваал, Synthesis, Harvest и верстак', 'Adjust corruption, synthesis, Harvest and bench'],
    leagues: ['Встречи и награды на картах', 'Tune map encounters and rewards'],
    difficulty: ['Монстры, уровни локаций, боссы и лиги', 'Scale monsters, area levels, bosses and leagues'],
    campaign: ['QoL, полные стаки, акты, ускорение и пропуск', 'QoL, full stacks, acts, fast mode and skip'],
    challenges: ['Рейтинг, испытания, дроп и смерти', 'Browse rankings, challenges, drops and deaths'],
    access: ['Права, чат, портал и история', 'Manage permissions, chat, portal and history'],
    core: ['Проверить билды, контент и моды', 'Check builds, content and mods'],
    console: ['Команды, модерация и конструктор предметов', 'Commands, moderation and item builder']
  };
  const recentKey = 'bs_admin_search_recent';
  const popular = ['#qolAutoLevelGems', '#bossEditor', '#scEnabled', '#lootFullStackCard',
    '#cHarvestEnabled', '.tree-breach', '#chatHubCard', '#panelLootFilter', '#drEnabled', '#btnLeagueProfiles'];
  const tr = pair => pair[lang === 'ru' ? 0 : 1];
  const fold = text => text.toLowerCase().replaceAll('ё', 'е');
  const normalize = text => fold(text).replace(/[^a-zа-я0-9+%]+/g, ' ').trim();
  const latin = "qwertyuiop[]asdfghjkl;'zxcvbnm,.`";
  const russian = 'йцукенгшщзхъфывапролджэячсмитьбюё';
  const swap = new Map([...latin + russian].map((c, i) => [c, (russian + latin)[i]]));
  const convert = text => [...text.toLowerCase()].map(c => swap.get(c) || c).join('');
  const buttonSelector = '.subtab,.bs-subtab,.sub-tab,[data-sub],.view-btn';
  const scan = buttonSelector + ',.card h2,.card h3,.card h4,.card-title,.section-head,label,.toggle-row,.chk-row,[data-lgkey]';
  const select = selector => document.querySelector(selector);
  function selectorOf(node) {
    if (node.id) return '#' + CSS.escape(node.id);
    if (node.dataset.open) return '[data-open="' + CSS.escape(node.dataset.open) + '"]';
    if (node.name && node.closest('#panelAffliction')) return '#panelAffliction [name="' + CSS.escape(node.name) + '"]';
    return '';
  }
  let cached, locale, observer, translations, serial = 0;

  function translateLabels() {
    const labels = new Map();
    for (const dict of [I18N, AFF_I18N, CADIRO_I18N, MIRAGE_I18N, QOL_CONV_I18N, DROP_FEED_I18N, ACCESS_I18N, CHAT_HUB_I18N,
      DEATH_RECAP_I18N, FAUSTUS_I18N, CON_T, CH_T, CORE_I18N, COSM_I18N, CRAFT_I18N, DC_I18N, EXC_UI_I18N,
      LEAGUES_I18N, LEAGUES_HUB_I18N, SKIP_CAMPAIGN_I18N, LOOT_UI_I18N, TREE_I18N, TREE_EDIT_I18N, V14_I18N, V14_PROG_I18N, V14_FORMULAS_I18N, fastCampaignLabels]) {
      for (const key of Object.keys(dict.ru)) {
        const pair = [dict.ru[key], dict.en[key]];
        if (pair.every(v => typeof v === 'string')) labels.set(tr(pair).trim(), pair);
      }
    }
    return labels;
  }

  function pairFor(text) {
    return translations.get(text) || [text, text];
  }

  function routeFor(node) {
    const page = node.closest('[data-domain]');
    const view = node.closest('[data-view]');
    const scope = view || page;
    let sub = node.matches(buttonSelector) ? node : null;
    for (let parent = node; !sub && parent && parent !== scope; parent = parent.parentElement) {
      const suffix = parent.id.match(/(?:Sub|Pane)([A-Z]\w*)$/)?.[1];
      if (parent.id) sub = scope.querySelector('.bs-subtabs [aria-controls="' + CSS.escape(parent.id) + '"]');
      if (!sub && suffix) sub = [...scope.querySelectorAll('.bs-subtabs button')].find(b => b.id.endsWith(suffix));
      if (parent.id === 'chContent') sub = scope.querySelector('.bs-subtabs .active');
    }
    const pane = node.closest('[id^="craftSub"],[id^="aSub"],#aRevisionsCard,#v1449Details,#v1421Card,#v1448Card,#v1404Card');
    if (pane) sub = select('[data-route][aria-controls="' + CSS.escape(pane.id) + '"]') || sub;
    if (node.closest('#aSubConnect')) sub = $('aSubBtnConnect');
    return [page.dataset.domain, node.dataset.open || view?.dataset.view, sub?.id,
      page.dataset.domain === 'trees' ? scope.querySelector('[data-tree].active')?.dataset.tree : ''].join('/');
  }

  function build() {
    if (cached && locale === lang && !observer.takeRecords().length) return cached;
    if (locale !== lang) translations = translateLabels();
    locale = lang;
    if (!observer) {
      observer = new MutationObserver(() => { cached = null; });
      observer.observe(select('main'), { subtree: true, childList: true, characterData: true });
    }
    const items = [], targets = new Map(), names = new Map();
    const tabs = new Map([...document.querySelectorAll('#studioHeader .tab')].map(b => {
      return [b.dataset.tab, studioRoutes.titles[b.dataset.tab]];
    }));

    function add(route, selector, titles, descriptions, aliases, kind, node) {
      const [tab, view, sub, tree] = route.split('/');

      const label = sub && $(sub)?.textContent.trim();
      const v14Sub = sub && /^v14\d{2}Btn$/.test(sub) && typeof BS14 !== 'undefined' && typeof BS14.byButtonId === 'function'
        ? BS14.byButtonId(sub) : null;
      const page = studioRoutes.page(v14Sub ? v14Sub.tab + '/' + v14Sub.key : tab);
      const section = tabs.get(page) || ['Действия', 'Actions'];
      const child = v14Sub ? [v14Sub.title.ru, v14Sub.title.en]
        : view === 'paragon' ? ['Парагон', 'Paragon']
        : view === 'qol' ? ['QoL', 'QoL'] : tree ? [TREE_I18N.ru[tree], TREE_I18N.en[tree]]
        : label ? pairFor(label) : view && view !== tab ? pairFor(select('[data-open="' + view + '"]')?.textContent.trim() || '') : null;
      const crumbs = section.map((s,i) => child?.[i] ? s + ' → ' + child[i] : s);
      const name = [tab,view || tab,sub || '',tree || '',normalize(tr(titles))].join('/');
      const prior = targets.get(selector) || names.get(name);
      // An additional localized label is searchable even when its target already has a curated name.
      if (prior && kind === 'dom') {
        prior.search += ' ' + normalize(titles.join(' ') + ' ' + aliases);
        return;
      }
      const item = { tab, page, view, sub, tree, selector, node, kind, titles, title: tr(titles),
        hint: tr(crumbs), desc: tr(descriptions), key: selector || name,
        exact: titles.map(normalize), keywords: normalize(aliases).split(' '),
        search: normalize([...titles, ...descriptions, ...crumbs, aliases].join(' ')) };
      if (selector) targets.set(selector, item);
      names.set(name, item);
      items.push(item);
    }

    for (const [route,selector,ru,en,dr,de,aliases] of catalog)
      add(route, selector, [ru,en], [dr,de], aliases, route === '!' ? 'action' : 'feature');
    if (typeof BS14 !== 'undefined' && typeof BS14.list === 'function') {
      for (const entry of BS14.list()) {
        const selector = '#' + entry.id + 'Title';
        if (targets.has(selector)) continue;
        const route = `${entry.tab}/${entry.view || ''}/${entry.id}Btn`;
        add(route, selector, [entry.title.ru, entry.title.en], [entry.desc.ru, entry.desc.en], entry.aliases || '', 'feature');
      }
    }
    for (const [tab,titles] of tabs)
      add(tab, '[data-tab=' + tab + ']', titles, descriptions[tab], '', 'tab');

    const params = new Map((leaguesData?.params || []).map(p => [p.key,p]));
    for (const el of document.querySelectorAll('main [data-page] :is(' + scan + ')')) {
      if (el.closest('[hidden],dialog,[data-v14-panel],#v1448Card') || el.matches('[data-tree]')) continue;
      const isLabel = el.matches('label,.toggle-row,.chk-row');
      const node = isLabel ? el.control || el.querySelector('input,select,button') ||
        el.closest('.field')?.querySelector('input,select') : el;
      if (!node || (isLabel && !selectorOf(node)) || !node.closest('[data-domain]')) continue;
      const text = (el.getAttribute('aria-label') || (isLabel && el.querySelector('span:not(:empty),strong')?.textContent) || el.textContent).trim().replace(/\s+/g, ' ');
      if (text.length < 2 || text.length > 110 || (lang === 'en' && /[а-яё]/i.test(text))) continue;
      const route = routeFor(node);
      const param = params.get(el.dataset.lgkey);
      const titles = param?.nameRu && param.nameEn ? [param.nameRu,param.nameEn] : pairFor(text);
      const selector = param ? '[data-lgkey="' + CSS.escape(param.key) + '"]' : selectorOf(node);
      const hint = isLabel || param ? ['Перейти к настройке','Go to setting'] : descriptions[route.split('/')[0]];
      add(route, selector, titles, hint, '', 'dom', node);
    }
    if (leaguesData?.params?.length) {
      const groupsById = new Map((leaguesData.groups || []).map(g => [g.id, g]));
      for (const p of leaguesData.params) {
        const g = groupsById.get(p.groupId);
        const subId = g?.subtab === 'maps_core' ? 'lgSubBtnMapsCore' : g?.subtab === 'endgame' ? 'lgSubBtnEndgame' : 'lgSubBtnLeagues';
        const sel = '[data-lgkey="' + CSS.escape(p.key) + '"]';
        const extraAlias = [p.key, p.settingKey || '', p.statName || '', p.groupId === 'deepwater' ? 'deepwater подлодка сера sulphur' : ''].filter(Boolean).join(' ');
        add('leagues//' + subId, sel, [p.nameRu, p.nameEn], [p.hintRu || 'Перейти к настройке', p.hintEn || 'Go to setting'], extraAlias, 'dom', null);
      }
    }
    // Only offer controls from the moderation view when the console actually provides it.
    const moderation = [...document.querySelectorAll('#panelConsole .bs-subtabs button')].find(b =>
      /модерац|moderation/i.test(b.textContent));
    if (moderation?.id) {
      const pane = $(moderation.getAttribute('aria-controls'));
      for (const node of pane?.querySelectorAll('button[id],input[id],select[id]') || []) {
        const title = (node.getAttribute('aria-label') || node.labels?.[0]?.textContent || node.textContent).trim();
        if (!title || (lang === 'en' && /[а-яё]/i.test(title))) continue;
        const alias = [
          [/kick|кик|исключить/i,'kick кик'], [/ban|бан/i,'ban бан аккаунт account ip'],
          [/mute|мут/i,'mute мут'], [/shadow|шадоу|тенев/i,'shadow шадоу'],
          [/buff|бафф/i,'personal buff персональные баффы'], [/delete|удал/i,'delete character удаление персонажа']
        ].filter(([pattern]) => pattern.test(title)).map(([,words]) => words).join(' ');
        add('console//' + moderation.id, selectorOf(node), pairFor(title), pairFor(moderation.textContent.trim()), alias, 'dom', node);
      }
    }
    cached = items;
    return items;
  }

  function score(item, query, words) {
    if (!query || !words.every(w => item.search.includes(w))) return 0;
    const priority = item.kind === 'tab' && query.length > 2 ? -60 : item.kind === 'dom' ? -2 : 0;
    if (item.exact.includes(query) || item.keywords.includes(query)) return 100 + priority;
    if (item.exact.some(t => t.startsWith(query))) return 90 + priority;
    if (words.every(w => item.exact.some(t => (' ' + t).includes(' ' + w)))) return 80 + priority;
    return (words.every(w => (' ' + item.search).includes(' ' + w)) ? 75 : 70) + priority;
  }

  function results(items, raw) {
    const direct = normalize(raw), other = normalize(convert(raw));
    const a = direct.split(' '), b = other.split(' ');
    return items.map(item => {
      const rank = score(item, direct, a);
      // A layout typo can accidentally occur inside a longer word (ken in Awakened).
      const converted = score(item, other, b);
      if (converted >= 98 && !(' ' + item.search).includes(' ' + direct)) return { item, words: b, rank: converted + 100 };
      return { item, words: rank ? a : b, rank: rank ? rank + 110 : converted };
    }).filter(r => r.rank).sort((x,y) => y.rank - x.rank);
  }

  function recent() {
    try {
      const keys = JSON.parse(window.bsStorage.get(recentKey));
      if (Array.isArray(keys)) return keys.filter(k => typeof k === 'string').slice(0,6);
    } catch {}
    return [];
  }

  function mark(parent, text, words) {
    if (!words.length) return parent.append(text);
    const normalized = fold(text);
    let pos = 0;
    for (const match of normalized.matchAll(new RegExp(words.map(w => w.replaceAll('+', '\\+')).join('|'), 'g'))) {
      const tag = document.createElement('mark');
      tag.textContent = text.slice(match.index, match.index + match[0].length);
      parent.append(text.slice(pos, match.index), tag);
      pos = match.index + match[0].length;
    }
    parent.append(text.slice(pos));
  }

  let matches, index;
  function highlight(next) {
    $('jumpOption' + index)?.setAttribute('aria-selected', 'false');
    index = next;
    const row = $('jumpOption' + index);
    row.setAttribute('aria-selected', 'true');
    row.scrollIntoView({ block: 'nearest' });
    $('jumpQuery').setAttribute('aria-activedescendant', row.id);
  }

  function render(items) {
    const list = $('jumpList'), input = $('jumpQuery'), raw = input.value.trim();
    list.replaceChildren();
    input.removeAttribute('aria-activedescendant');
    matches = [];
    function option(item, words = []) {
      const i = matches.push(item) - 1;
      const row = document.createElement('div'), copy = document.createElement('div');
      const desc = document.createElement('span'), hint = document.createElement('small');
      row.id = 'jumpOption' + i;
      row.setAttribute('role','option');
      mark(copy, item.title, words);
      mark(desc, item.desc, words);
      hint.textContent = item.hint;
      copy.append(desc);
      row.append(copy, hint);
      row.onclick = () => choose(i);
      list.append(row);
    }
    function group(title, entries, clear = false) {
      if (!entries.length) return;
      const head = document.createElement('div');
      head.className = 'jump-group';
      head.textContent = tr(title);
      if (clear) {
        const btn = document.createElement('button');
        btn.className = 'btn btn-sm';
        btn.textContent = tr(['Очистить','Clear']);
        btn.onclick = () => { window.bsStorage.remove(recentKey); input.focus(); render(items); };
        head.append(btn);
      }
      list.append(head);
      entries.forEach(item => option(item));
    }
    if (raw) {
      for (const {item,words} of results(items, raw)) option(item, words);
      if (!matches.length) list.textContent = tr(['Ничего не найдено. Попробуйте «пити», «автокамни», «стаки», «чат» или «брич».',
        'No results. Try “pity”, “auto gems”, “stacks”, “chat” or “breach”.']);
    } else {
      const byKey = key => items.find(item => item.key === key);
      const last = recent().map(byKey).filter(Boolean);
      group(['Недавние','Recent'], last, true);
      group(['Популярные функции','Popular Features'], popular.map(byKey).filter(item => item && !last.includes(item)));
      group(['Все разделы','All Sections'], items.filter(item => item.kind === 'tab'));
    }
    const count = $('jumpCount');
    if (count) count.textContent = tr(['Найдено', 'Matches']) + ' · ' + matches.length;
    list.scrollTop = 0;
    if (matches.length) highlight(0);
  }

  let previous, timer, jumpOpener = null, jumpChosen = false;
  function choose(i) {
    const item = matches[i];
    if (!item) return;
    jumpChosen = true;
    $('studioJump').close();
    const keys = [item.key, ...recent().filter(k => k !== item.key)];
    window.bsStorage.set(recentKey, JSON.stringify(keys.slice(0,6)));
    const token = ++serial;
    previous?.classList.remove('bs-search-highlight');
    clearTimeout(timer);
    if (item.kind === 'action') return select(item.selector).click();
    const button = item.sub ? $(item.sub) : null;
    const v14Entry = item.sub && /^v14\d{2}Btn$/.test(item.sub) && typeof BS14 !== 'undefined' && typeof BS14.byButtonId === 'function'
      ? BS14.byButtonId(item.sub)
      : null;
    const direct = {
      '#v1404Title': 'campaign/progression', '#v1421Title': 'campaign/limits',
      '#treePointsPanel': 'campaign/progression',
      '#v1448Title': 'campaign/deposit', '#v1449Title': 'crafting/recombinator',
      '#dcPaneParagon': 'content/paragon',
      '#aRevisionsCard': 'server/history',
    }[item.selector] || button?.dataset?.route;
    if (item.kind === 'tab') {
      openAdminRoute(item.tab);
    } else if (direct && !v14Entry) {
      openAdminRoute(studioRoutes.canonical(direct));
    } else if (v14Entry) {
      switchTab(item.tab, item.view, { tree: item.tree, v14: v14Entry.key, focusV14: true, force: true });
    } else {
      switchTab(item.tab, item.view, { tree: item.tree, consoleSub: button?.dataset?.consub });
    }
    if (item.kind === 'tab') return select(item.selector).focus({ preventScroll: true });
    let handledLeagueCard = false;
    if (item.tab === 'leagues' && typeof openLeagueCard === 'function') {
      if (item.selector === '#lgWombBox') {
        openLeagueCard('breach', 'wombgifts', '#lgWombBox');
        handledLeagueCard = true;
      } else if (item.selector === '#v1412Title') {
        openLeagueCard('global_maps', 'modules', '#v1412Title');
        handledLeagueCard = true;
      } else if (item.selector === '#v1413Title') {
        openLeagueCard('settlers', 'native', '#v1413Title');
        handledLeagueCard = true;
      } else if (item.selector === '#v1413Second') {
        openLeagueCard('wildwood', 'native', '#v1413Second');
        handledLeagueCard = true;
      } else if (item.selector === '#v1413Third') {
        openLeagueCard('shrine', 'evolution', '#v1413Third');
        handledLeagueCard = true;
      } else if (item.selector === '#v1415Title') {
        openLeagueCard('delirium', 'simulacrum', '#v1415Title');
        handledLeagueCard = true;
      } else if (item.selector === '#v1417Title') {
        openLeagueCard('sanctum', 'formulas', '#v1417Title');
        handledLeagueCard = true;
      } else if (item.selector === '#bsSentinel') {
        switchLeaguesSub('all');
        window.bsFeatures.focus($('bsSentinel'));
        handledLeagueCard = true;
      } else if (item.selector === '#bsDropShipping' || item.selector === '#bsShippingEnabled') {
        openLeagueCard('settlers', 'calculations', item.selector);
      } else if (item.selector === '#v1418Title') {
        const rawQ = normalize($('jumpQuery')?.value || '');
        const lgMatch = [
          ['settlers', ['квот', 'пыл', 'поселенц', 'settler', 'quota', 'dust']],
          ['delve', ['спуск', 'delve', 'наклон']],
          ['ritual', ['ритуал', 'ritual', 'дань', 'повтор', 'отсрочк']],
          ['expedition', ['экспедиц', 'expedition', 'запал', 'взрыв']],
          ['blight', ['скверн', 'blight', 'башн']],
          ['harvest', ['жатв', 'harvest', 'цветен', 'семен']],
          ['abyss', ['бездн', 'abyss', 'разлом']],
          ['delirium', ['делир', 'delirium', 'осколк', 'туман']],
          ['ultimatum', ['ультиматум', 'ultimatum', 'выживан']],
          ['betrayal', ['предательств', 'betrayal', 'ранг']],
          ['beyond', ['потусторон', 'beyond', 'слиян']],
          ['torment', ['мучен', 'дух', 'torment', 'spirit']],
          ['incursion', ['вмешательств', 'incursion']],
          ['legion', ['легион', 'legion', 'домен']],
          ['heist', ['краж', 'витрин', 'тревог', 'heist', 'curio']]
        ].find(([, keys]) => keys.some(k => rawQ.includes(k)));
        openLeagueCard(lgMatch ? lgMatch[0] : 'heist', 'calculations', '#v1418Title');
        handledLeagueCard = true;
      } else if (item.selector === '#v1419Title') {
        openLeagueCard('tempest', 'tempest', '#v1419Title');
        handledLeagueCard = true;
      } else if (item.selector === '#v1438Title') {
        openLeagueCard('global_maps', 'kirac', '#v1438Title');
        handledLeagueCard = true;
      } else if (item.selector === '#v1440Title') {
        openLeagueCard('shrine', 'combinations', '#v1440Title');
        handledLeagueCard = true;
      } else if (item.selector === '#v1439Title') {
        openLeagueCard('mercenary', 'trarthus', '#v1439Title');
        handledLeagueCard = true;
      } else {
        const gm = item.selector?.match(/^\[data-lg-group=(\w+)\]$/);
        const km = item.selector?.match(/^\[data-lgkey="([^"]+)"\]$/);
        if (gm) {
          openLeagueCard(gm[1]);
          handledLeagueCard = true;
        } else if (km) {
          const param = (typeof leaguesData !== 'undefined' && leaguesData?.params || []).find(p => p.key === km[1]);
          if (param) {
            openLeagueCard(param.groupId, typeof getLeagueParamInnerTab === 'function' ? getLeagueParamInnerTab(param) : 'map', item.selector);
            handledLeagueCard = true;
          }
        }
      }
    }
    if (!handledLeagueCard && !direct && !v14Entry && button && !button.classList.contains('active')) button.click();
    if (item.node?.closest('#aConnVpnPane')) $('aConnModeVpn').click();
    if (item.node?.closest('#aConnPortholePane')) $('aConnModePorthole').click();
    if (item.tab === 'leagues' && !handledLeagueCard && item.selector && !select(item.selector)) {
      if ($('lgLeagueFilter')?.value) {
        $('lgLeagueFilter').value = '';
        $('lgLeagueFilter').dispatchEvent(new Event('input'));
      }
    }
    const end = performance.now() + (item.tab === 'leagues' ? 1800 : 700);
    function reveal() {
      if (token !== serial || !select('[data-tab=' + item.page + '].active')) return;
      if (item.tab === 'leagues' && typeof leaguesLoaded !== 'undefined' && !leaguesLoaded && performance.now() < end)
        return requestAnimationFrame(reveal);
      let node = item.selector ? select(item.selector) : item.node;
      if (item.tree && node?.matches('[data-tree]')) {
        const route = item.tree === 'character' ? 'trees' : 'trees/' + item.tree;
        node = select('[data-branch="trees"] [data-route="' + route + '"]');
      }
      if (!item.selector && !node?.isConnected) node = build().find(entry => entry.key === item.key)?.node;
      if (node?.matches('button[data-core],button[data-cmode],button.sub-tab:not([id]),button[data-sub]:not([id])') &&
          !node.classList.contains('active')) node.click();
      if (node?.closest?.('[data-mr-group][hidden]') && typeof selectMirageGroup === 'function') selectMirageGroup('all');
      for (let el = node; el; el = el.parentElement) {
        if (el.matches('details')) el.open = true;
        if (el.classList?.contains('bs-collapse-body') && el.classList.contains('hidden')) {
          el.classList.remove('hidden');
          if (el.id) document.querySelector(`[data-bs-collapse="${CSS.escape(el.id)}"]`)?.setAttribute('aria-expanded', 'true');
        }
      }
      if (item.selector === '#dcPaneParagon' && typeof difficultyLoaded !== 'undefined' && !difficultyLoaded && performance.now() < end)
        return requestAnimationFrame(reveal);
      if (item.selector.startsWith('#qol') && !qolConvenienceLoaded && performance.now() < end)
        return requestAnimationFrame(reveal);
      if (item.view === 'qol' && !item.selector.startsWith('#qol') && item.selector !== '#v1421Title' && item.selector !== '#v1448Title' && typeof lootLoaded !== 'undefined' && !lootLoaded && performance.now() < end)
        return requestAnimationFrame(reveal);
      if (!node?.getClientRects().length) {
        if (performance.now() < end) return requestAnimationFrame(reveal);
        node = button || select('[data-page=' + item.page + ']');
        bsToast(tr(['Настройка недоступна. Открыт раздел.', 'Setting unavailable. Opened its section.']));
      }
      node.scrollIntoView({ behavior: 'smooth', block: 'center' });
      if (node.matches('input,select,button,textarea,h2[tabindex]')) node.focus({ preventScroll: true });
      node.classList.add('bs-search-highlight');
      previous = node;
      timer = setTimeout(() => node.classList.remove('bs-search-highlight'), 2200);
    }
    requestAnimationFrame(reveal);
  }

  function open() {
    const input = $('jumpQuery'), dialog = $('studioJump'), items = build();
    jumpOpener = document.activeElement instanceof HTMLElement ? document.activeElement : $('studioFind');
    jumpChosen = false;
    input.value = '';
    dialog.showModal();
    input.focus();
    render(items);
    input.oninput = () => render(items);
    input.onkeydown = e => {
      if (e.isComposing) return;
      if (e.key === 'Escape') { e.preventDefault(); dialog.close(); return; }
      if (!matches.length) return;
      if (e.key === 'Enter') { e.preventDefault(); choose(index); }
      if (e.key === 'ArrowUp' || e.key === 'ArrowDown') {
        e.preventDefault();
        highlight((index + (e.key === 'ArrowUp' ? -1 : 1) + matches.length) % matches.length);
      }
    };
    dialog.onclose = () => {
      if (dialog.open) return;
      matches = [];
      input.oninput = input.onkeydown = null;
      $('jumpList').replaceChildren();
      const back = jumpOpener;
      jumpOpener = null;
      if (!jumpChosen && back && back.isConnected && typeof back.focus === 'function') {
        try { back.focus({ preventScroll: true }); } catch {}
      }
    };
  }

  return { open, build, catalog, results };
})();
