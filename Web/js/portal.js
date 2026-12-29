// ===== GUEST PORTAL (READ-ONLY PLAYER CHANGELOG) =====
(function () {
  const PT = {
    ru: {
      readOnly: 'Гостевой портал · Только просмотр',
      copyPatch: 'Скопировать текстовый патчноут',
      copied: 'Скопировано в буфер обмена!',
      copyRule: 'Скопировать правило',
      noChanges: 'Без изменений (ваниль)',
      searchPh: 'Поиск по названию...',
      tabGems: 'Гемы',
      tabAwk: 'Пробуждённые камни',
      tabUniques: 'Уники',
      tabIdols: 'Восстановленный контент',
      tabLoot: 'Лут и веса',
      tabExciting: 'Необычные и Умный лут',
      tabGamba: 'Гамба',
      tabCosmetics: 'Косметика и питомцы',
      tabCrafting: 'Крафт и пулы',
      tabLeagues: 'Лиговые механики',
      tabDifficulty: 'Сложность', tabCampaign: 'Кампания', tabCore: 'Справочники', tabChanges: 'Изменения', tabPatchNotesSub: 'Патчноут', tabCoreSub: 'Билд, контент и моды', tabTreesSub: 'Деревья пассивок', tabDropEventsSub: 'События', cDefault: 'Доступно по умолчанию', cProgress: 'Прогресс коллекции',
      tabChallenges: 'Достижения',
      tabLadder: 'Ладдер',
      tabDropFeed: 'Лента дропа',
      tabDeaths: 'Разбор смертей',
      ldDisabled: 'Ладдер сейчас отключён на сервере.',
      ldKpiPlayers: 'Персонажей',
      ldKpiOnline: 'Онлайн сейчас',
      ldKpiKills: 'Всего убийств',
      ldKpiDeaths: 'Всего смертей',
      ldKpiSnaps: 'Снимки',
      ldAllLeagues: 'Все лиги',
      ldAllClasses: 'Все классы / восхождения',
      ldSearchPh: 'Поиск по персонажу, аккаунту или скиллу...',
      ldSortXp: 'Опыт и уровень',
      ldSortKills: 'Убийства',
      ldSortBosses: 'Боссы',
      ldSortDeaths: 'Смерти',
      ldSortPlaytime: 'Часы в игре',
      ldSortChallenges: 'Достижения',
      ldSortDelve: 'Шахта',
      ldSortMaps: 'Карты',
      ldThRank: '#',
      ldThChar: 'Персонаж',
      ldThClass: 'Класс / Восхождение',
      ldThLvl: 'Уровень',
      ldThSkill: 'Главный скилл',
      ldThKills: 'Убийства',
      ldThDeaths: 'Смерти',
      ldThHours: 'Часы',
      ldThChal: 'Достиж.',
      ldThDelve: 'Шахта',
      ldThSnaps: 'Снапш.',
      ldInspectBtn: 'Смотреть билд',
      ldCheckBuildBtn: 'Проверить билд',
      ldPobShort: 'PoB',
      ldCopyPob: 'Скопировать PoB',
      ldPobCopied: 'Код PoB скопирован. Вставьте его в окно импорта билда в Path of Building.',
      ldPobErr: 'Не удалось сгенерировать код PoB.',
      ldPobExportNote: 'Экспорт в Path of Building включает выбор разбойника из снимка (старые снимки без данных — «Убить всех» с пометкой) и ограничивает уровень XML 1–100, вынося дополнительные уровни Paragon (+N) в заметки сборки.',
      ldTmTitle: 'Машина времени:',
      ldTmLive: 'Текущий',
      ldEquipTitle: 'Экипировка и Самоцветы (кликните по предмету для тултипа)',
      ldEquipList: 'Полный список предметов',
      ldSocketedGems: 'Вложенные камни',
      ldLvlShort: 'Ур.',
      ldUbersShort: 'Уберы',
      ldPassivesShort: 'Пассивки',
      ldPassivesCount: (p, c, m) => `${p} пассивок · ${c} кластерных · ${m} мастерств`,
      ldNone: 'Нет',
      ldSkillsTitle: 'Скиллы и линки',
      ldPassivesTitle: 'Дерево пассивок и Атлас',
      ldKeystones: 'Ключевые умения',
      ldNotables: 'Значимые пассивки',
      ldAscendancy: 'Восхождение',
      ldPantheon: 'Пантеон',
      ldAtlas: 'Атлас',
      ldClose: 'Закрыть',
      ldEmpty: 'В ладдере пока нет персонажей.',
      ldNoChars: 'Персонажи по выбранным фильтрам не найдены.',
      ldLoadingChar: 'Загрузка билда персонажа...',
      ldSlotNames: {
        Weapon1: 'Оружие 1', Offhand1: 'Левая рука 1', Weapon2: 'Оружие 2 (смена)', Offhand2: 'Левая рука 2 (смена)',
        Helmet: 'Шлем', BodyArmour: 'Нагрудник', Amulet: 'Амулет', Ring1: 'Кольцо 1', Ring2: 'Кольцо 2', Ring3: 'Кольцо 3',
        Gloves: 'Перчатки', Boots: 'Ботинки', Belt: 'Пояс', Flask: 'Флакон', PassiveJewel: 'Самоцвет дерева',
      },
      chDisabled: 'Система достижений на сервере сейчас отключена.',
      chAccLabel: 'Показать прогресс игрока:',
      chAllRot: 'Все ротации',
      chAllDiff: 'Любая сложность',
      chDiff: { easy: 'Лёгкое', medium: 'Среднее', hard: 'Сложное', uber: 'Убер' },
      chKpiDone: 'Выполнено',
      chKpiPts: 'Очки достижений',
      chKpiClaim: 'Ожидает /claim',
      chKpiStats: 'Статистика аккаунта',
      chMilestonesTitle: 'Вехи лиги',
      chCmdHint: 'Команды в игре: /challenges (прогресс) и /claim (забрать награды в инвентарь / на аккаунт).',
      chDoneBadge: 'Выполнено',
      chClaimedBadge: 'Получено',
      chWaitClaimBadge: 'Заберите по /claim',
      chCompletedBy: pct => `Выполнили: ${pct}%`,
      chPts: n => `${n} очк.`,
      chRefresh: 'Обновить',
      dcSummary: n => `Активно правил: ${n}`,
      dcMonstersTitle: 'Монстры и Боссы',
      dcPrivateTitle: 'Усложнения и испытания (Gauntlet)',
      dcCampaignTitle: 'Кампания и дополнительные очки навыков',
      dcParagonTitle: 'Сверх-уровни Paragon (101–120)',
      dcParagonCmd: 'Команда в игре: /paragon — показывает ваш сверх-уровень, прогресс XP и активные бонусы.',
      dcMapsOnly: 'только карты',
      lgNonAtlas: 'Применяется также к не-Атласным картам',
      lgCustomTitle: 'Дополнительные статы карт',
      lgSummary: (g, p) => `Активно разделов: ${g} · Параметров: ${p}`,
      crVaalTitle: 'Кастомные Корапты (Сфера Ваал и Алтарь)',
      crEq: 'Экипировка', crJw: 'Самоцветы', crGm: 'Камни умений', crDc: 'Двойной корапт (Алтарь)',
      crVaalInjected: 'Добавленные ваал-имплиситы (инжекция)',
      crVaalOverrides: 'Изменённые / удалённые нативные ваал-имплиситы',
      crSynthTitle: 'Возвращение Synthesis (1–3 имплисита)',
      crSynthSources: 'Шансы выпадения по источникам',
      crSynthDist: 'Распределение 1 / 2 / 3 имплиситов',
      crSynthReroll: 'Переролл имплиситов',
      crSynthInjected: 'Добавленные имплиситы Synthesis',
      crSynthOverrides: 'Изменённые нативные имплиситы Synthesis',
      crPoolsTitle: 'Изменённые пулы крафта (Влияния / Эссенции / Ископаемые)',
      crPoolsInf: 'Множитель влияний', crPoolsDelve: 'Множитель Delve', crPoolsHigh: 'Буст верхних тиров',
      crPoolsRules: 'Индивидуальные правки модов в пулах',
      crBenchTitle: 'Станок крафта',
      crBenchAllOpen: 'Все рецепты станка открыты для лиги',
      crBenchMult: 'Множитель роллов станка',
      crBenchOverrides: 'Индивидуальные правки рецептов станка',
      crBefore: 'Было', crAfter: 'Стало', crRemoved: 'Удалён из пула', crVerify: 'Проверить в бою',
      crMinLvl: 'Мин. ур. зоны', crUniquesOn: 'Разрешено на униках', crKeepAffixes: 'Сохраняет обычные аффиксы',
      crDropsToo: 'Применяется и к осквернённым дропам',
      loading: 'Загрузка изменений сервера...',
      loadErr: 'Не удалось загрузить данные портала.',
      loadRetry: 'Повторить',
      loadOfflineHint: label => `Сервер временно недоступен. Выбранный раздел «${label}» откроется сразу после восстановления ответа.`,
      lvl: 'Ур.',
      disabled: 'Отключён',
      added: 'Добавлено',
      modified: 'Изменено',
      reqLvl: 'Требуемый уровень',
      implicits: 'Имплициты',
      explicits: 'Явные свойства',
      dmgPct: 'Общий урон',
      dmgPerLvl: 'Урон за ур.',
      speedPct: 'Скорость',
      flatRad: 'Радиус',
      aoePct: 'AoE',
      effPct: 'Эффект',
      bonusLvl: 'Уровень',
      bonusQual: 'Качество',
      awkOff: 'Выпадение пробуждённых камней выключено на сервере.',
      awkSourcesTitle: 'Изменённые шансы выпадения по источникам',
      awkGemsTitle: 'Изменённые / отключённые пробуждённые камни',
      srcNames: {
        atlas10: '10-босс приглашение Мейвен',
        endgameInv: 'Эндгейм-приглашения (Void1..6)',
        normalMaven: 'Обычная Мейвен',
        uberMaven: 'Убер Мейвен',
        excUber: 'Exceptional (Убер Мейвен)',
        excNormal: 'Exceptional (Обычная Мейвен)',
        regBoss: 'Обычные боссы Атласа',
      },
      idolGlobalScale: 'Общий множитель роллов Идолов',
      idolScalingTitle: 'Усложнение карт от Идолов',
      idolModsTitle: 'Изменённые свойства Идолов',
      idolUniquesTitle: 'Изменённые уникальные Идолы',
      idolScen: {
        scen1: '1 идол (1×1, 4 мода)',
        scen10: '~10 клеток (мини)',
        scen16: '16 клеток (полдоски)',
        scen32: '32 клетки (полная доска)',
      },
      thScen: 'Сценарий', thUnits: 'Очки (эфф.)', thLife: 'ХП монстров', thDmg: 'Урон', thSpd: 'Скорость', thExtra: 'Доп. стат',
      lootScenTitle: 'Итоговые множители добычи (4 сценария)',
      lootScen: { normal: 'Обычный монстр', rare4: 'Редкий (4 аффикса)', mapBoss: 'Босс карты', uber: 'Убер-босс' },
      lootGlobal: 'Глобальные множители',
      lootCats: 'Категории предметов',
      lootProfiles: 'Профили монстров',
      lootAffixes: 'Бонус за аффиксы редких монстров',
      lootDanger: 'Опасные свойства монстров',
      lootChests: 'Сундуки, ларцы и сосуды Ваал',
      lootTiers: 'Ускорение редких тиров',
      lootItems: 'Индивидуальные веса предметов',
      lootUniques: 'Индивидуальные веса уников (по источникам)',
      profileNames: {
        normal: 'Обычные', magic: 'Магические', rare: 'Редкие', unique: 'Уникальные',
        map_boss: 'Босс карты', pinnacle_boss: 'Пиннакл-босс', uber_boss: 'Убер-босс',
        rogue_exile: 'Бродячий изгнанник', essence: 'Сущность', tormented: 'Одержимый', league: 'Лиговый монстр',
      },
      excEffectsTitle: 'Активные эффекты Умного лута и Необычных предметов',
      excScenTitle: 'Эффективные шансы по типам врагов (4 сценария)',
      excFilterTitle: 'Готовое правило для лут-фильтра (NeverSink / свой фильтр)',
      excFilterHint: 'Добавьте этот блок в начало файла .filter, чтобы не пропустить особые предметы на полу.',
      excWr: 'Умный лут (Well-Rolled)',
      excFrac: 'Расколотые (Fractured)',
      excAlva: 'Храм Альвы (Incursion)',
      excVeiled: 'Синдикат (Betrayal)',
      excDelve: 'Delve',
      excImp: 'Уникальные имплициты',
      excEmp: 'Усиленное свойство (Empowered)',
      excExtra: 'Доп. расколотое сверх лимита',
      gambaChance: 'Сфера удачи (Orb of Chance)',
      gambaAncient: 'Древняя сфера (Ancient Orb)',
      gambaVoidborn: 'Ключ Реликвария (Voidborn Reliquary)',
      gambaStacked: 'Набор гадальных карт (Stacked Deck)',
      gambaValdo: 'Шкатулка Вальдо',
      useLootW: 'Учитывает веса из «Лута»',
      baseChance: 'Базовый шанс уника',
      tierBoost: 'Тир-буст редких',
      cosmeticsTitle: 'Косметика и питомцы — Правила сервера',
      cosmeticsSub: 'Отслеживайте свою коллекцию, узнавайте, где выбить нужный скин, и проверяйте текущий тир автосбора питомцем.',
      cDropsOn: 'Дроп MTX включён', cDropsOff: 'Дроп MTX выключен',
      cOpen: 'Вся косметика доступна всем игрокам по умолчанию',
      cSaved: 'Счётчики показывают сохранённый прогресс дропа без бесплатных предметов.',
      cAvailable: 'Доступно (дроп выкл.)', cTotal: 'Общий прогресс', cCategory: 'Категория',
      cAllKinds: 'Все типы', cAllStatus: 'Все статусы', cAllCategories: 'Все категории',
      cUnlocked: 'Открытые', cMissing: 'Неоткрытые', cUnknown: 'Нет аккаунта',
      cPetsOn: 'Автосбор питомцем: ВКЛ', cPetsOff: 'Автосбор питомцем: ВЫКЛ',
      cFirstPet: (n, b, r, sb) => `Буст первого питомца (до ${n} шт.): Боссы 1/${b}, Редкие 1/${r}, Ларцы 1/${sb}`,
      cThematic: (r, s) => `Тематический бонус лиги: +${r}% радиус / +${s}% скорость`,
      cDualSlots: '2 слота параллельно', cSingleSlot: '1 питомец',
      cModeTiered: 'Прогрессия по тирам 0..4', cModeFree: 'Свободный режим',
      cPickWalk: 'Питомец подбегает', cPickInstant: 'Мгновенный подбор',
      cCmdHint: 'Команды в игре:',
      cThTier: 'Тир', cThThresh: 'Порог (цена пета / открыто)', cThRange: 'Радиус', cThSpeed: 'Скорость', cThCats: 'Категории лута',
      cTierNames: ['Тир 0 (нет пета)', 'Тир 1 (любой)', 'Тир 2 (средний)', 'Тир 3 (редкий)', 'Тир 4 (убер)'],
      cCats: {
        gold: 'Золото', basic_currency: 'Баз. валюта', splinters: 'Осколки', essences: 'Эссенции',
        divination_cards: 'Гад. карты', scarabs: 'Скарабы', fragments: 'Фрагменты',
        special_currency: 'Фоссилы/Масла/Кат.', maps: 'Карты', uniques: 'Уники', rare_jewels: 'Редк. самоцветы'
      },
      cAccLabel: 'Учётная запись:', cAccRefresh: 'Обновить', cNoAccs: '— нет аккаунтов —',
      cAllShort: 'Все', cTotalShort: 'всего',
      cKpiCosm: 'Косметика', cKpiHo: 'Убежища', cKpiPets: 'Питомцы', cKpiTier: 'Тир автосбора',
      cOnlineBadge: 'Онлайн', cCollectionBadge: 'По коллекции',
      cSourcesTitle: 'Прогресс по источникам (кликните для фильтра)',
      cSrcClear: 'Показать все источники',
      cGrpBosses: 'Боссы', cGrpLeagues: 'Лиги', cGrpMaps: 'Карты и ларцы',
      cCatalogTitle: 'Каталог «Где выбить»',
      cSearchPh: 'Поиск по названию, типу или источнику...',
      cFiltAll: 'Всё', cFiltOwned: 'Собрано', cFiltMissing: 'Ещё не собрано', cFiltPets: 'Только питомцы', cFiltHideouts: 'Только убежища',
      cThName: 'Название', cThKind: 'Тип', cThSource: 'Где выбить', cThVal: 'Ценность', cThStatus: 'Статус',
      cOwned: 'Собрано', cFree: 'Бесплатно', cLocked: 'Ещё не собрано',
      cPrev: '← Назад', cNext: 'Вперёд →',
      cPageInfo: (p, tp, tot) => `Стр. ${p} из ${tp} (всего найдено: ${tot})`,
      cNoItems: 'По заданным фильтрам ничего не найдено.',
      cLoadingTracker: 'Загрузка трекера коллекции...',
      cPetTierAll: 'Все тиры',
      cPetTierShort: ['', 'T1', 'T2', 'T3', 'T4'],
      cPetTierFull: ['', 'Тир 1 · Обычный', 'Тир 2 · Средний', 'Тир 3 · Редкий', 'Тир 4 · Убер'],
      cPetLegendTitle: 'Редкость питомцев и тиры автосбора',
      cPetLegendAny: 'Любой пет',
      cPetLegendPrice: v => `цена ≥ ${v}`,
      cPetLegendOwned: n => `или ${n} петов`,
      cPetLegendFree: 'Свободный режим: любой надетый питомец собирает все выбранные категории',
      cPetRangeSpeed: (r, s, inst) => `Радиус ${r} · ×${s}${inst ? ' · мгнов.' : ''}`,
      v14RulesTab: 'Правила',
      v14Title: 'Состояние и публичные правила',
      v14Main: 'Правила',
      v14Second: 'Действующие изменения',
      v14More: 'Действуют стандартные правила',
      v14MoreHint: 'Активных расширенных правил сейчас нет — действуют стандартные настройки сервера.',
      v14SearchLbl: 'Поиск',
      v14SearchPh: 'Поиск по правилам...',
      v14Refresh: 'Обновить',
      v14NoResults: 'Ничего не найдено',
      v14Prev: 'Назад',
      v14Next: 'Далее',
      v14ThRule: 'Название',
      v14ThValue: 'Значение',
      v14ResultsLbl: 'Результаты',
      v14Count: n => `Активных правил: ${n}`,
      v14VariantsTab: 'Варианты уников',
      v14VariantsTitle: 'Варианты уникальных предметов',
      v14VariantsMain: 'Изменённые свойства',
      v14VariantsSecond: 'Наследные свойства',
      v14VariantsMore: 'Исходное свойство',
      v14VariantsNew: 'Новое свойство',
      v14VariantsLegacy: 'Наследное свойство',
      v14VariantsSearchPh: 'Название предмета или свойства...',
      v14VariantsHint: 'Один уникальный предмет может иметь несколько замен, поэтому строк свойств больше, чем предметов. Счётчики двух наборов показываются раздельно и не суммируются.',
      v14VariantsCount: (items, rows) => `${items} / ${rows}`,
      v14VariantsCounterDetail: (items, rows) => `Предметов: ${items} · строк свойств: ${rows}`,
      v14VariantsModCount: n => `Свойств: ${n}`,
      v14VariantsErr: 'Не удалось загрузить варианты уникальных предметов.',
      v14SeedsTab: 'Вневременные самоцветы',
      v14SeedsTitle: 'Вневременные самоцветы',
      v14SeedsMain: 'Версия',
      v14SeedsSecond: 'Номер самоцвета',
      v14SeedsMore: 'Узел дерева',
      v14SeedsCalc: 'Рассчитать',
      v14SeedsPickerTitle: 'Выбор узла пассивного дерева',
      v14SeedsPickerPh: 'Поиск узла по названию или ID…',
      v14SeedsKindAll: 'Все',
      v14SeedsKindKeystone: 'Ключевые',
      v14SeedsKindNotable: 'Значимые',
      v14SeedsKindSmall: 'Малые',
      v14SeedsPickerLoading: 'Загрузка узлов дерева…',
      v14SeedsPickerFallback: 'Введите числовой ID узла справа, если список узлов не загружен.',
      v14SeedsIfAffected: 'Если узел затронут: расчёт показывает эффект преобразования при попадании узла в область действия самоцвета (принадлежность зависит от гнезда, пути и класса).',
      v14SeedsV11Path: 'Вневременной самоцвет №11 (Reclaimed Malevolence) зависит от проложенного пути от гнезда самоцвета до старта класса персонажа.',
      v14SeedsIdle: 'Выберите узел в списке слева или введите его ID, укажите версию (7…11) и номер (100…8000), затем нажмите «Рассчитать».',
      v14SeedsNodePh: 'Например, 26725',
      v14SeedsNodeHint: 'Числовой идентификатор узла пассивного дерева (1…65535).',
      v14SeedsVer7: 'Вневременной самоцвет №7',
      v14SeedsVer8: 'Вневременной самоцвет №8',
      v14SeedsVer9: 'Вневременной самоцвет №9',
      v14SeedsVer10: 'Вневременной самоцвет №10',
      v14SeedsVer11: 'Вневременной самоцвет №11 · зависимость от пути',
      v14SeedsReplaces: 'Заменяет узел',
      v14SeedsAdds: 'Добавляет к узлу',
      v14SeedsCondBadge: 'Если узел затронут',
      v14SeedsEmpty: 'Узел не преобразуется этим самоцветом.',
      v14SeedsThStat: 'Эффект',
      v14SeedsThValue: 'Значение',
      v14SeedsErrRange: 'Проверьте значения: версия 7…11, номер 100…8000, узел 1…65535.',
      v14SeedsErrNotFound: 'Узел с указанным идентификатором не найден.',
      v14SeedsErrRate: 'Превышен лимит расчётов (до 10 в секунду). Подождите секунду и нажмите «Рассчитать» вручную.',
      v14SeedsErrUnavailable: 'Каталоги самоцветов или пассивного дерева недоступны.',
      v14SeedsNodeFmt: (id, name) => name ? `Узел #${id} — ${name}` : `Узел #${id}`,
      v14EconomyTab: 'Находки за час',
      v14EconomyTitle: 'Находки за час',
      v14EconomyHint: 'Отображаются только завершённые часы UTC при достижении порога от 5 разных аккаунтов без имён.',
      v14EconomyBadgeHours: 'Завершённые часы UTC',
      v14EconomyBadgeThresh: 'Порог: от 5 разных аккаунтов',
      v14EconomySearchPh: 'Фильтр предметов…',
      v14EconomyThHour: 'Час (UTC)',
      v14EconomyThItem: 'Предмет',
      v14EconomyThPicked: 'Поднято',
      v14EconomyEmpty: 'Нет опубликованных находок за выбранный период.',
      v14EconomyErr: 'Сводка находок сейчас недоступна.',
      v14EconomyErrSub: 'Публикация отключена, данные ещё не накоплены или сервер временно недоступен.',
      v14EconomyPrev: 'Назад',
      v14EconomyNext: 'Далее',
    },
    en: {
      readOnly: 'Guest Portal · View only',
      copyPatch: 'Copy text patchnotes',
      copied: 'Copied to clipboard!',
      copyRule: 'Copy filter rule',
      noChanges: 'No changes (vanilla)',
      searchPh: 'Search by name...',
      tabGems: 'Gems',
      tabAwk: 'Awakened',
      tabUniques: 'Uniques',
      tabIdols: 'Restored Content',
      tabLoot: 'Loot & Weights',
      tabExciting: 'Exciting & Well-Rolled',
      tabGamba: 'Gamba',
      tabCosmetics: 'Cosmetics & Pets',
      tabCrafting: 'Crafting & Pools',
      tabLeagues: 'League Mechanics',
      tabDifficulty: 'Difficulty', tabCampaign: 'Campaign', tabCore: 'References', tabChanges: 'Changes', tabPatchNotesSub: 'Patch Notes', tabCoreSub: 'Build, content & mods', tabTreesSub: 'Passive trees', tabDropEventsSub: 'Events', cDefault: 'Available by default', cProgress: 'Collection progress',
      tabChallenges: 'Challenges',
      tabLadder: 'Ladder',
      tabDropFeed: 'Drop Feed',
      tabDeaths: 'Death Recap',
      ldDisabled: 'Ladder is currently disabled on this server.',
      ldKpiPlayers: 'Characters',
      ldKpiOnline: 'Online Now',
      ldKpiKills: 'Total Kills',
      ldKpiDeaths: 'Total Deaths',
      ldKpiSnaps: 'Snapshots',
      ldAllLeagues: 'All Leagues',
      ldAllClasses: 'All Classes / Ascendancies',
      ldSearchPh: 'Search character, account, or main skill...',
      ldSortXp: 'Level & XP',
      ldSortKills: 'Kills',
      ldSortBosses: 'Bosses',
      ldSortDeaths: 'Deaths',
      ldSortPlaytime: 'Hours Played',
      ldSortChallenges: 'Challenges',
      ldSortDelve: 'Delve',
      ldSortMaps: 'Maps',
      ldThRank: '#',
      ldThChar: 'Character',
      ldThClass: 'Class / Ascendancy',
      ldThLvl: 'Level',
      ldThSkill: 'Main Skill',
      ldThKills: 'Kills',
      ldThDeaths: 'Deaths',
      ldThHours: 'Hours',
      ldThChal: 'Chal.',
      ldThDelve: 'Delve',
      ldThSnaps: 'Snaps',
      ldInspectBtn: 'Inspect Build',
      ldCheckBuildBtn: 'Check Build',
      ldPobShort: 'PoB',
      ldCopyPob: 'Copy PoB',
      ldPobCopied: 'PoB code copied — paste into Import/Export Build in Path of Building',
      ldPobErr: 'Failed to generate PoB code.',
      ldPobExportNote: 'Path of Building export includes the snapshot bandit choice (older snapshots default to Kill All with a note) and clamps XML level to 1–100 while exporting Paragon super-levels (+N) separately in Build Notes.',
      ldTmTitle: 'Time Machine:',
      ldTmLive: 'Live (Current)',
      ldEquipTitle: 'Equipment & Jewels (click any item to view PoE tooltip)',
      ldEquipList: 'Full Item List',
      ldSocketedGems: 'Socketed Gems',
      ldLvlShort: 'Lvl',
      ldUbersShort: 'Ubers',
      ldPassivesShort: 'Passives',
      ldPassivesCount: (p, c, m) => `${p} passives · ${c} cluster · ${m} masteries`,
      ldNone: 'None',
      ldSkillsTitle: 'Skills & Links',
      ldPassivesTitle: 'Passive Tree & Atlas',
      ldKeystones: 'Keystones',
      ldNotables: 'Notables',
      ldAscendancy: 'Ascendancy',
      ldPantheon: 'Pantheon',
      ldAtlas: 'Atlas',
      ldClose: 'Close',
      ldEmpty: 'No characters on the ladder yet.',
      ldNoChars: 'No characters match the selected filters.',
      ldLoadingChar: 'Loading character build...',
      ldSlotNames: {
        Weapon1: 'Weapon 1', Offhand1: 'Offhand 1', Weapon2: 'Weapon 2 (Swap)', Offhand2: 'Offhand 2 (Swap)',
        Helmet: 'Helmet', BodyArmour: 'Body Armour', Amulet: 'Amulet', Ring1: 'Ring 1', Ring2: 'Ring 2', Ring3: 'Ring 3',
        Gloves: 'Gloves', Boots: 'Boots', Belt: 'Belt', Flask: 'Flask', PassiveJewel: 'Tree Jewel',
      },
      chDisabled: 'Challenges are currently disabled on this server.',
      chAccLabel: 'Show player progress:',
      chAllRot: 'All Rotations',
      chAllDiff: 'Any Difficulty',
      chDiff: { easy: 'Easy', medium: 'Medium', hard: 'Hard', uber: 'Uber' },
      chKpiDone: 'Completed',
      chKpiPts: 'Challenge Points',
      chKpiClaim: 'Pending /claim',
      chKpiStats: 'Account Stats',
      chMilestonesTitle: 'League Milestones',
      chCmdHint: 'In-game commands: /challenges (check progress) and /claim (collect rewards into inventory / account).',
      chDoneBadge: 'Completed',
      chClaimedBadge: 'Claimed',
      chWaitClaimBadge: 'Use /claim',
      chCompletedBy: pct => `Completed by: ${pct}%`,
      chPts: n => `${n} pts`,
      chRefresh: 'Refresh',
      dcSummary: n => `Active rules: ${n}`,
      dcMonstersTitle: 'Monsters & Bosses',
      dcPrivateTitle: 'Penalties & Gauntlet Challenges',
      dcCampaignTitle: 'Campaign & Bonus Skill Points',
      dcParagonTitle: 'Paragon Super-Levels (101–120)',
      dcParagonCmd: 'In-game command: /paragon — shows your super-level, XP progress, and active bonuses.',
      dcMapsOnly: 'maps only',
      lgNonAtlas: 'Also applies to non-Atlas maps',
      lgCustomTitle: 'Custom Map Stats',
      lgSummary: (g, p) => `Active sections: ${g} · Modifiers: ${p}`,
      crVaalTitle: 'Custom Corruptions (Vaal Orb & Altar)',
      crEq: 'Equipment', crJw: 'Jewels', crGm: 'Skill Gems', crDc: 'Double Corrupt (Altar)',
      crVaalInjected: 'Added Vaal Implicits (Injected)',
      crVaalOverrides: 'Modified / Removed Native Vaal Implicits',
      crSynthTitle: 'Synthesis Return (1–3 Implicits)',
      crSynthSources: 'Drop Chances by Source',
      crSynthDist: '1 / 2 / 3 Implicits Distribution',
      crSynthReroll: 'Implicit Reroll',
      crSynthInjected: 'Added Synthesis Implicits',
      crSynthOverrides: 'Modified Native Synthesis Implicits',
      crPoolsTitle: 'Modified Crafting Pools (Influences / Essences / Fossils)',
      crPoolsInf: 'Influence multiplier', crPoolsDelve: 'Delve multiplier', crPoolsHigh: 'High-tier boost',
      crPoolsRules: 'Per-Mod Pool Rules',
      crBenchTitle: 'Crafting Bench',
      crBenchAllOpen: 'All bench recipes unlocked league-wide',
      crBenchMult: 'Bench roll multiplier',
      crBenchOverrides: 'Per-Recipe Bench Overrides',
      crBefore: 'Before', crAfter: 'After', crRemoved: 'Removed from pool', crVerify: 'Verify in combat',
      crMinLvl: 'Min area lvl', crUniquesOn: 'Allowed on Uniques', crKeepAffixes: 'Keeps regular affixes',
      crDropsToo: 'Also applies to corrupted drops',
      loading: 'Loading server changes...',
      loadErr: 'Failed to load portal data.',
      loadRetry: 'Retry',
      loadOfflineHint: label => `Server is temporarily unavailable. Selected section “${label}” will open as soon as the connection recovers.`,
      lvl: 'Lvl',
      disabled: 'Disabled',
      added: 'Added',
      modified: 'Modified',
      reqLvl: 'Required Level',
      implicits: 'Implicits',
      explicits: 'Explicits',
      dmgPct: 'Total Damage',
      dmgPerLvl: 'Dmg / Lvl',
      speedPct: 'Speed',
      flatRad: 'Radius',
      aoePct: 'AoE',
      effPct: 'Effect',
      bonusLvl: 'Level',
      bonusQual: 'Quality',
      awkOff: 'Awakened gem drops are disabled on this server.',
      awkSourcesTitle: 'Modified Drop Chances by Source',
      awkGemsTitle: 'Modified / Disabled Awakened Gems',
      srcNames: {
        atlas10: '10-Boss Maven Invitation',
        endgameInv: 'Endgame Invitations (Void1..6)',
        normalMaven: 'Normal Maven',
        uberMaven: 'Uber Maven',
        excUber: 'Exceptional (Uber Maven)',
        excNormal: 'Exceptional (Normal Maven)',
        regBoss: 'Regular Atlas Bosses',
      },
      idolGlobalScale: 'Global Idol Roll Scale',
      idolScalingTitle: 'Idol Map Difficulty Scaling',
      idolModsTitle: 'Modified Idol Mods',
      idolUniquesTitle: 'Modified Unique Idols',
      idolScen: {
        scen1: '1 Idol (1×1, 4 mods)',
        scen10: '~10 cells (mini)',
        scen16: '16 cells (half board)',
        scen32: '32 cells (full board)',
      },
      thScen: 'Scenario', thUnits: 'Units (eff.)', thLife: 'Monster Life', thDmg: 'Damage', thSpd: 'Speed', thExtra: 'Extra Stat',
      lootScenTitle: 'Effective Loot Multipliers (4 Scenarios)',
      lootScen: { normal: 'Normal Monster', rare4: 'Rare (4 Affixes)', mapBoss: 'Map Boss', uber: 'Uber Boss' },
      lootGlobal: 'Global Multipliers',
      lootCats: 'Category Weights',
      lootProfiles: 'Monster Profiles',
      lootAffixes: 'Rare Monster Affix Bonus',
      lootDanger: 'Dangerous Monster Mods',
      lootChests: 'Chests, Strongboxes & Vaal Vessels',
      lootTiers: 'Rare Tier Boosts',
      lootItems: 'Per-Item Weights',
      lootUniques: 'Per-Unique Weights (by Source)',
      profileNames: {
        normal: 'Normal', magic: 'Magic', rare: 'Rare', unique: 'Unique',
        map_boss: 'Map Boss', pinnacle_boss: 'Pinnacle Boss', uber_boss: 'Uber Boss',
        rogue_exile: 'Rogue Exile', essence: 'Essence', tormented: 'Tormented', league: 'League Monster',
      },
      excEffectsTitle: 'Active Well-Rolled & Exciting Effects',
      excScenTitle: 'Effective Chances by Monster Type (4 Scenarios)',
      excFilterTitle: 'Ready-to-Use Loot Filter Rule',
      excFilterHint: 'Paste this block near the top of your .filter file so special drops stand out clearly.',
      excWr: 'Well-Rolled Loot',
      excFrac: 'Fractured Items',
      excAlva: 'Alva Temple (Incursion)',
      excVeiled: 'Syndicate (Betrayal)',
      excDelve: 'Delve Underground',
      excImp: 'Unique Implicits',
      excEmp: 'Empowered Mod',
      excExtra: 'Extra Fractured (Experimental)',
      gambaChance: 'Orb of Chance',
      gambaAncient: 'Ancient Orb',
      gambaVoidborn: 'Voidborn Reliquary Key',
      gambaStacked: 'Stacked Deck',
      gambaValdo: 'Valdo\u2019s Puzzle Box',
      useLootW: 'Uses Loot tab weights',
      baseChance: 'Base unique chance',
      tierBoost: 'Rare tier boost',
      cosmeticsTitle: 'Cosmetics & Pets — Server Rules',
      cosmeticsSub: 'Track your collection progress, see where every cosmetic drops, and check your active Pet Auto-Loot tier.',
      cDropsOn: 'MTX drops enabled', cDropsOff: 'MTX drops disabled',
      cOpen: 'All cosmetics are available to everyone by default',
      cSaved: 'Counters show saved drop progress and exclude free items.',
      cAvailable: 'Available (drops off)', cTotal: 'Overall progress', cCategory: 'Category',
      cAllKinds: 'All types', cAllStatus: 'All statuses', cAllCategories: 'All categories',
      cUnlocked: 'Unlocked', cMissing: 'Not unlocked', cUnknown: 'No account',
      cPetsOn: 'Pet Auto-Loot: ON', cPetsOff: 'Pet Auto-Loot: OFF',
      cFirstPet: (n, b, r, sb) => `First-Pet Boost (up to ${n}): Bosses 1/${b}, Rares 1/${r}, Strongboxes 1/${sb}`,
      cThematic: (r, s) => `Thematic League Bonus: +${r}% range / +${s}% speed`,
      cDualSlots: '2 slots in parallel', cSingleSlot: 'Single pet',
      cModeTiered: 'Tiered progression 0..4', cModeFree: 'Free mode',
      cPickWalk: 'Pet walks to item', cPickInstant: 'Instant pickup',
      cCmdHint: 'In-game commands:',
      cThTier: 'Tier', cThThresh: 'Threshold (Pet Value / Owned)', cThRange: 'Range', cThSpeed: 'Speed', cThCats: 'Loot Categories',
      cTierNames: ['Tier 0 (no pet)', 'Tier 1 (any pet)', 'Tier 2 (medium)', 'Tier 3 (rare)', 'Tier 4 (uber)'],
      cCats: {
        gold: 'Gold', basic_currency: 'Basic Currency', splinters: 'Splinters', essences: 'Essences',
        divination_cards: 'Div. Cards', scarabs: 'Scarabs', fragments: 'Fragments',
        special_currency: 'Fossils/Oils/Cat.', maps: 'Maps', uniques: 'Uniques', rare_jewels: 'Rare Jewels'
      },
      cAccLabel: 'Account:', cAccRefresh: 'Refresh', cNoAccs: '— no accounts —',
      cAllShort: 'All', cTotalShort: 'total',
      cKpiCosm: 'Cosmetics', cKpiHo: 'Hideouts', cKpiPets: 'Pets', cKpiTier: 'Auto-Loot Tier',
      cOnlineBadge: 'Online', cCollectionBadge: 'Collection est.',
      cSourcesTitle: 'Progress by Source (click to filter)',
      cSrcClear: 'Show all sources',
      cGrpBosses: 'Bosses', cGrpLeagues: 'Leagues', cGrpMaps: 'Maps & Strongboxes',
      cCatalogTitle: 'Where to Farm Catalog',
      cSearchPh: 'Search by name, kind, or source...',
      cFiltAll: 'All', cFiltOwned: 'Owned', cFiltMissing: 'Missing', cFiltPets: 'Pets only', cFiltHideouts: 'Hideouts only',
      cThName: 'Name', cThKind: 'Kind', cThSource: 'Where to Farm', cThVal: 'Value', cThStatus: 'Status',
      cOwned: 'Owned', cFree: 'Free', cLocked: 'Missing',
      cPrev: '← Prev', cNext: 'Next →',
      cPageInfo: (p, tp, tot) => `Page ${p} of ${tp} (${tot} matched)`,
      cNoItems: 'No items match the current filters.',
      cLoadingTracker: 'Loading collection tracker...',
      cPetTierAll: 'All tiers',
      cPetTierShort: ['', 'T1', 'T2', 'T3', 'T4'],
      cPetTierFull: ['', 'Tier 1 · Common', 'Tier 2 · Medium', 'Tier 3 · Rare', 'Tier 4 · Uber'],
      cPetLegendTitle: 'Pet Rarity & Auto-Loot Tiers',
      cPetLegendAny: 'Any pet',
      cPetLegendPrice: v => `value ≥ ${v}`,
      cPetLegendOwned: n => `or ${n} pets`,
      cPetLegendFree: 'Free mode: any equipped pet collects all configured categories',
      cPetRangeSpeed: (r, s, inst) => `Range ${r} · ×${s}${inst ? ' · instant' : ''}`,
      v14RulesTab: 'Rules',
      v14Title: 'State and public rules',
      v14Main: 'Rules',
      v14Second: 'Active changes',
      v14More: 'Default server rules apply',
      v14MoreHint: 'No extended rules are currently active — default server settings apply.',
      v14SearchLbl: 'Search',
      v14SearchPh: 'Search rules...',
      v14Refresh: 'Refresh',
      v14NoResults: 'No results',
      v14Prev: 'Previous',
      v14Next: 'Next',
      v14ThRule: 'Name',
      v14ThValue: 'Value',
      v14ResultsLbl: 'Results',
      v14Count: n => `Active rules: ${n}`,
      v14VariantsTab: 'Unique variants',
      v14VariantsTitle: 'Unique variants',
      v14VariantsMain: 'Changed modifiers',
      v14VariantsSecond: 'Legacy modifiers',
      v14VariantsMore: 'Original modifier',
      v14VariantsNew: 'New modifier',
      v14VariantsLegacy: 'Legacy modifier',
      v14VariantsSearchPh: 'Item or modifier name...',
      v14VariantsHint: 'A single unique item may have multiple replacements, so modifier rows exceed the number of unique items. Both sets show separate counters and are never summed.',
      v14VariantsCount: (items, rows) => `${items} / ${rows}`,
      v14VariantsCounterDetail: (items, rows) => `Items: ${items} · modifier rows: ${rows}`,
      v14VariantsModCount: n => `Modifiers: ${n}`,
      v14VariantsErr: 'Could not load unique item variants.',
      v14SeedsTab: 'Timeless jewels',
      v14SeedsTitle: 'Timeless jewels',
      v14SeedsMain: 'Version',
      v14SeedsSecond: 'Jewel seed',
      v14SeedsMore: 'Tree node',
      v14SeedsCalc: 'Calculate',
      v14SeedsPickerTitle: 'Pick a passive tree node',
      v14SeedsPickerPh: 'Search node by name or ID…',
      v14SeedsKindAll: 'All',
      v14SeedsKindKeystone: 'Keystones',
      v14SeedsKindNotable: 'Notables',
      v14SeedsKindSmall: 'Small',
      v14SeedsPickerLoading: 'Loading passive tree nodes…',
      v14SeedsPickerFallback: 'Enter a numeric node ID on the right if the node list is unavailable.',
      v14SeedsIfAffected: 'If affected: calculation shows the node transformation when the node falls within the jewel radius or path (membership depends on socket, path, and class).',
      v14SeedsV11Path: 'Reclaimed Malevolence (version 11) depends on the allocated path from the jewel socket to the character class start.',
      v14SeedsIdle: 'Pick a node on the left or enter its ID, choose version (7…11) and seed (100…8000), then click Calculate.',
      v14SeedsNodePh: 'e.g. 26725',
      v14SeedsNodeHint: 'Numeric passive tree node graph ID (1…65535).',
      v14SeedsVer7: '7 · Festering Vengeance',
      v14SeedsVer8: '8 · Extinguishing Grasp',
      v14SeedsVer9: '9 · Baleful Dominion',
      v14SeedsVer10: '10 · Destructive Aspiration',
      v14SeedsVer11: '11 · Reclaimed Malevolence (path-dependent)',
      v14SeedsReplaces: 'Replaces node',
      v14SeedsAdds: 'Adds to node',
      v14SeedsCondBadge: 'If affected',
      v14SeedsEmpty: 'This node is not altered by this jewel.',
      v14SeedsThStat: 'Modifier',
      v14SeedsThValue: 'Value',
      v14SeedsErrRange: 'Check inputs: version 7…11, seed 100…8000, node 1…65535.',
      v14SeedsErrNotFound: 'No passive tree node was found with that ID.',
      v14SeedsErrRate: 'Rate limit exceeded (max 10 calculations per second). Wait a second and click Calculate manually.',
      v14SeedsErrUnavailable: 'Timeless jewel or passive tree catalogs are unavailable.',
      v14SeedsNodeFmt: (id, name) => name ? `Node #${id} — ${name}` : `Node #${id}`,
      v14EconomyTab: 'Hourly finds',
      v14EconomyTitle: 'Hourly finds',
      v14EconomyHint: 'Shows only completed UTC hours meeting the threshold of 5+ distinct accounts with no names.',
      v14EconomyBadgeHours: 'Completed UTC hours',
      v14EconomyBadgeThresh: 'Threshold: 5+ distinct accounts',
      v14EconomySearchPh: 'Filter items…',
      v14EconomyThHour: 'Hour (UTC)',
      v14EconomyThItem: 'Item',
      v14EconomyThPicked: 'Picked up',
      v14EconomyEmpty: 'No published finds for this period.',
      v14EconomyErr: 'Hourly finds summary is currently unavailable.',
      v14EconomyErrSub: 'Publication is disabled, no completed hours qualify yet, or the server is temporarily unavailable.',
      v14EconomyPrev: 'Previous',
      v14EconomyNext: 'Next',
    },
  };

  const PORTAL_TAB_KEY = 'bs_portal_tab';
  const PORTAL_SUBTABS_KEY = 'bs_portal_subtabs';
  const PORTAL_LADDER_LEAGUE_KEY = 'bs_portal_ladder_league';
  const readSavedPortalLadderLeague = () => {
    const saved = typeof bsStorage !== 'undefined' ? bsStorage.get(PORTAL_LADDER_LEAGUE_KEY) : null;
    return typeof saved === 'string' ? saved : '';
  };
  let lang = typeof bsStorage !== 'undefined' ? bsStorage.getLang() : 'ru';
  const tr = (ru, en) => lang === 'ru' ? ru : en;
  let activeTab = 'patchnotes';
  let treeRoute;
  let data = null;
  // Challenges read-only state
  let challengesPortalData = null;
  let challengesPortalLoading = false;
  let challengesPortalAcc = typeof bsStorage !== 'undefined' ? (bsStorage.get('bs_portal_ch_acc') || '') : '';
  let challengesPortalRot = '';
  let challengesPortalDiff = '';

  // Ladder & Build Inspector state
  let ladderPortalData = null;
  let ladderPortalLoading = false;
  let ladderLeague = readSavedPortalLadderLeague();
  let ladderClass = '';
  let ladderSort = 'xp';
  let ladderDir = 'desc';
  let ladderQuery = '';
  let ladderSearchTimer = null;
  let ladderInspectChar = null;       // string | null
  let ladderInspectSnap = 'live';     // 'live' | snapshotId
  let ladderInspectData = null;       // { build, availableSnapshots }
  let ladderInspectLoading = false;
  let ladderSelectedItemIdx = 0;
  let ladderModalTab = 'build';       // 'build' | 'stats'
  let ladderStatsHideZeros = false;

  const $ = id => document.getElementById(id);
  const t = () => PT[lang] || PT.ru;
  const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
  const signed = (n, suf = '') => (n > 0 ? '+' : '') + n + suf;

  // ---- Item icons: /api/portal/icon proxy-cache with built-in SVG placeholders ----
  const ICO_SVG = {
    item: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><rect x="5" y="4" width="14" height="16" rx="2"/><path d="M9 9h6M9 13h6"/></svg>',
    gem: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><path d="M6 4h12l4 6-10 11L2 10z"/><path d="M2 10h20M9 4l3 17M15 4l-3 17"/></svg>',
    currency: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="3"/></svg>',
    unique: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><path d="M12 3l2.6 5.6 6.1.7-4.5 4.2 1.2 6L12 16.5 6.6 19.5l1.2-6L3.3 9.3l6.1-.7z"/></svg>',
    weapon: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><path d="M5 19l10-10M14 5h5v5M5 19l-1 1"/></svg>',
    armour: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><path d="M5 5l4-2h6l4 2v6c0 5-3 8-7 10-4-2-7-5-7-10z"/></svg>',
    jewel: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><circle cx="12" cy="14" r="6"/><path d="M9 5h6l-1 3h-4z"/></svg>',
    flask: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><path d="M10 3h4M11 3v6l-5 9a2 2 0 002 3h8a2 2 0 002-3l-5-9V3"/></svg>',
  };
  const icoKindFor = (cls) => {
    const c = String(cls || '').toLowerCase();
    if (/flask/.test(c)) return 'flask';
    if (/ring|amulet|belt|jewel|talisman/.test(c)) return 'jewel';
    if (/bow|wand|sword|axe|mace|dagger|claw|sceptre|staff|quiver|shield|weapon/.test(c)) return 'weapon';
    if (/helmet|glove|boot|body|armour/.test(c)) return 'armour';
    return 'item';
  };
  const icoFallback = (kind, cls) =>
    `<span class="bs-ico bs-ico-fallback ${esc(cls || '')}" aria-hidden="true">${ICO_SVG[kind] || ICO_SVG.item}</span>`;
  window.bsIconFail = function (img) {
    const kind = img.dataset.kind || 'item';
    const span = document.createElement('span');
    span.className = img.className + ' bs-ico-fallback';
    span.innerHTML = ICO_SVG[kind] || ICO_SVG.item;
    img.replaceWith(span);
  };
  /** <img> for an iconArt path (lazy, cached) or an inline SVG placeholder when no art / load failure. */
  const ico = (art, kind = 'item', cls = '') => {
    const sz = cls.includes('xl') ? 64 : cls.includes('lg') ? 40 : cls.includes('sm') ? 22 : 28;
    return art
      ? `<img class="bs-ico ${esc(cls)}" width="${sz}" height="${sz}" data-kind="${esc(kind)}" loading="lazy" decoding="async" alt="" src="/api/portal/icon?art=${encodeURIComponent(art)}&v=3" onerror="bsIconFail(this)">`
      : icoFallback(kind, cls);
  };

  function showToast(msg, tone) {
    if (typeof bsToast === 'function') {
      bsToast(msg, tone);
      return;
    }
    const el = $('pToast');
    if (!el) return;
    el.textContent = msg;
    el.classList.remove('hidden');
    el.classList.add('show');
    clearTimeout(showToast._tm);
    showToast._tm = setTimeout(() => {
      el.classList.remove('show');
      el.classList.add('hidden');
    }, 2600);
  }

  function portalTabs(language) {
    const d = PT[language];
    return [
      ['patchnotes', d.tabChanges],
      ['core', d.tabCore],
      ['challenges', (language === 'ru' ? 'Ладдер и достижения' : 'Ladder & Achievements')],
      ['cosmetics', d.tabCosmetics],
      ['filter', language === 'ru' ? 'Фильтр лута' : 'Loot Filter'],
      ...typeof labyrinthMap === 'function' ? [['labyrinth', language === 'ru' ? 'Карта лабиринта' : 'Labyrinth Map']] : [],
      ['trees', language === 'ru' ? 'Деревья' : 'Trees'],
      ['dropfeed', d.tabDropFeed],
      ['deaths', d.tabDeaths],
    ];
  }

  function renderTabs() {
    const tabs = $('pTabs');
    for (const [id, label] of portalTabs(lang)) {
      let button = tabs.querySelector('[data-ptab="' + id + '"]');
      if (!button) {
        button = document.createElement('button');
        button.className = 'portal-tab';
        button.dataset.ptab = id;
        button.onclick = () => {
          const ladderOn = data?.counts?.ladderEnabled !== false;
          const savedCh = typeof bsStorage !== 'undefined' ? bsStorage.getSubtab(PORTAL_SUBTABS_KEY, 'challenges') : null;
          const next = id === 'challenges'
            ? (ladderOn && savedCh !== 'challenges' ? 'ladder' : 'challenges')
            : id;
          selectPortalTab(next);
        };
        tabs.append(button);
      }
      const selected = activeTab === id || (id === 'challenges' && activeTab === 'ladder');
      if (button.textContent !== label) button.textContent = label;
      button.classList.toggle('active', selected);
      button.setAttribute('aria-pressed', String(selected));
    }
  }

  let portalLoading = false;
  let portalLoadFailed = false;
  let portalHistoryNavigating = false;

  // Static local read-only subview navigation for guest portal (:7076). Empty by default until V14-02+.
  const portalSubViews = new Map();
  let activePortalSub = '';

  function registerPortalSubView(desc) {
    if (!desc || typeof desc !== 'object') return false;
    const tab = String(desc.tab || '').trim().toLowerCase();
    const key = String(desc.key || '').trim().toLowerCase();
    if (!tab || !/^[a-z0-9][a-z0-9_-]*$/.test(key)) return false;
    const title = desc.title;
    if (!title || typeof title.ru !== 'string' || !title.ru.trim() || typeof title.en !== 'string' || !title.en.trim()) return false;
    if (typeof desc.render !== 'function') return false;
    const routeKey = `${tab}/${key}`;
    if (portalSubViews.has(routeKey)) return false;
    portalSubViews.set(routeKey, {
      tab,
      key,
      title: { ru: title.ru.trim(), en: title.en.trim() },
      aliases: typeof desc.aliases === 'string' ? desc.aliases.trim() : '',
      visible: typeof desc.visible === 'function' ? desc.visible : null,
      render: desc.render,
    });
    return true;
  }

  function getPortalSubView(tab, key) {
    if (!tab || !key) return null;
    const item = portalSubViews.get(`${String(tab).trim().toLowerCase()}/${String(key).trim().toLowerCase()}`) || null;
    if (item && item.visible && !item.visible()) return null;
    return item;
  }

  function portalSubViewsForTab(tab) {
    const out = [];
    const targetTab = String(tab || '').trim().toLowerCase();
    for (const item of portalSubViews.values()) {
      if (item.tab !== targetTab) continue;
      if (item.visible && !item.visible()) continue;
      out.push(item);
    }
    return out;
  }

  function portalSubRootLabel(tab) {
    const d = t();
    if (tab === 'patchnotes') return d.tabPatchNotesSub;
    if (tab === 'core') return d.tabCoreSub;
    if (tab === 'trees') return d.tabTreesSub;
    if (tab === 'dropfeed') return d.tabDropEventsSub;
    return portalTabDisplayLabel(tab);
  }

  function createPortalSubNavBar(tab) {
    const subList = portalSubViewsForTab(tab);
    if (!subList.length) return null;
    const bar = document.createElement('div');
    bar.className = 'bs-subtabs';
    bar.setAttribute('data-portal-v14-subtabs', tab);

    const makeBtn = (subKey, text, isActive) => {
      const btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'bs-subtab' + (isActive ? ' active' : '');
      btn.setAttribute('data-portal-v14-sub', subKey);
      btn.setAttribute('aria-pressed', String(isActive));
      btn.textContent = text;
      btn.onclick = () => selectPortalTab(tab, { subView: subKey, force: tab !== 'patchnotes', renew: tab !== 'patchnotes' });
      return btn;
    };

    bar.append(makeBtn('', portalSubRootLabel(tab), !activePortalSub));
    for (const sv of subList) {
      bar.append(makeBtn(sv.key, sv.title[lang] || sv.title.ru, activePortalSub === sv.key));
    }
    return bar;
  }

  function portalTabDisplayLabel(tabId) {
    const d = t();
    if (tabId === 'ladder') return d.tabLadder;
    if (tabId === 'challenges') return d.tabChallenges;
    return new Map(portalTabs(lang)).get(tabId) || tabId;
  }

  function renderPortalErrorState() {
    const d = t();
    const host = $('pContent');
    if (!host) return;
    const hint = d.loadOfflineHint(portalTabDisplayLabel(activeTab));
    host.innerHTML = `<div class="portal-empty portal-error-state" data-portal-state="error" role="alert">
      <div><strong>${esc(d.loadErr)}</strong></div>
      <div class="u-muted u-sm u-mt-8">${esc(hint)}</div>
      <div class="u-mt-12"><button type="button" class="btn primary" id="btnPortalRetry" data-portal-retry="1">${esc(d.loadRetry)}</button></div>
    </div>`;
    const btn = $('btnPortalRetry');
    if (btn) btn.onclick = () => loadPortal();
  }

  function computePortalCanonicalHash() {
    const getSaved = k => typeof bsStorage !== 'undefined' ? bsStorage.getSubtab(PORTAL_SUBTABS_KEY, k) : null;
    if (activePortalSub && getPortalSubView(activeTab, activePortalSub)) {
      return `${activeTab}/${activePortalSub}`;
    }
    if (activeTab === 'ladder') return 'ladder';
    if (activeTab === 'challenges') return 'challenges';
    if (activeTab === 'trees') {
      const trKey = treeRoute || getSaved('trees') || $('pContent')?.querySelector('[data-tree].active')?.dataset.tree || '';
      return trKey ? `trees/${trKey}` : 'trees';
    }
    if (activeTab === 'core') {
      const cKey = getSaved('core') || $('pContent')?.querySelector('[data-core].active')?.dataset.core || '';
      return cKey && cKey !== 'check' ? `core/${cKey}` : 'core';
    }
    return activeTab || 'patchnotes';
  }

  function syncPortalUrl(replace = false) {
    if (typeof bsStorage === 'undefined' || typeof bsStorage.writeUrlHash !== 'function') return;
    bsStorage.writeUrlHash(computePortalCanonicalHash(), replace);
  }

  function resolvePortalRoute(fallbackTab = 'patchnotes', overrideHash) {
    const validTop = new Set(portalTabs(lang).map(([id]) => id));
    const fallback = (fallbackTab === 'ladder' || validTop.has(fallbackTab)) ? fallbackTab : 'patchnotes';
    const ladderOn = data?.counts?.ladderEnabled !== false;
    const savedSub = name => typeof bsStorage !== 'undefined' ? bsStorage.getSubtab(PORTAL_SUBTABS_KEY, name) : null;
    const url = typeof bsStorage !== 'undefined' ? bsStorage.parseUrlRoute(overrideHash) : { hasUrlTab: false, hashRest: [] };
    let target = fallback;
    let explicitSub = '';
    let fromUrl = false;

    if (url.hasUrlTab) {
      fromUrl = true;
      explicitSub = url.sub || url.hashRest[0] || '';
      if (url.tab === 'ladder') {
        target = ladderOn ? 'ladder' : 'challenges';
      } else if (url.tab === 'challenges') {
        if (explicitSub === 'ladder') target = ladderOn ? 'ladder' : 'challenges';
        else target = 'challenges';
      } else if (validTop.has(url.tab)) {
        target = url.tab;
      } else {
        target = fallback;
      }
    } else {
      const stored = typeof bsStorage !== 'undefined' ? bsStorage.get(PORTAL_TAB_KEY) : null;
      if (stored === 'ladder') {
        target = ladderOn ? 'ladder' : 'challenges';
      } else if (stored === 'challenges') {
        const sub = savedSub('challenges');
        if (sub === 'challenges') target = 'challenges';
        else target = ladderOn ? 'ladder' : 'challenges';
      } else if (stored && validTop.has(stored)) {
        target = stored;
      } else {
        target = fallback;
      }
    }

    activePortalSub = '';
    // Legacy alias: #core/seeds maps smoothly to #trees/seeds alongside Passive Trees.
    if (fromUrl && target === 'core' && (explicitSub || '').toLowerCase() === 'seeds' && getPortalSubView('trees', 'seeds')) {
      target = 'trees';
      activePortalSub = 'seeds';
    } else {
      const v14SubCandidate = fromUrl
        ? (explicitSub || '').toLowerCase()
        : (savedSub('v14:' + target) || '').toLowerCase();
      if (v14SubCandidate && getPortalSubView(target, v14SubCandidate)) {
        activePortalSub = v14SubCandidate;
      }
    }

    if (!activePortalSub && target === 'core' && typeof corePanel !== 'undefined' && typeof corePanel.setView === 'function') {
      const candidate = fromUrl && explicitSub ? explicitSub : savedSub('core');
      if (candidate && ['check', 'content', 'mods'].includes(candidate)) {
        corePanel.setView(candidate, false);
      } else {
        corePanel.setView('check', false);
      }
    }
    if (target === 'trees') treeRoute = activePortalSub ? '' : explicitSub;
    return target;
  }

  function selectPortalTab(next, opts = {}) {
    const ladderOn = data?.counts?.ladderEnabled !== false;
    const validTop = new Set(portalTabs(lang).map(([id]) => id));
    let resolved = next;
    if (resolved === 'ladder' && !ladderOn) resolved = 'challenges';
    if (resolved !== 'ladder' && !validTop.has(resolved)) resolved = 'patchnotes';
    const nextSub = opts.subView && getPortalSubView(resolved, opts.subView)
      ? String(opts.subView).trim().toLowerCase()
      : '';
    if (!opts.skipPersist && typeof bsStorage !== 'undefined') {
      bsStorage.set(PORTAL_TAB_KEY, resolved === 'ladder' ? 'challenges' : resolved);
      if (resolved === 'ladder' || resolved === 'challenges') {
        bsStorage.setSubtab(PORTAL_SUBTABS_KEY, 'challenges', resolved);
      }
      if (nextSub) {
        bsStorage.setSubtab(PORTAL_SUBTABS_KEY, 'v14:' + resolved, nextSub);
      } else if (bsStorage.getSubtab(PORTAL_SUBTABS_KEY, 'v14:' + resolved)) {
        bsStorage.setSubtab(PORTAL_SUBTABS_KEY, 'v14:' + resolved, '');
      }
    }
    const changed = activeTab !== resolved || activePortalSub !== nextSub;
    activeTab = resolved;
    activePortalSub = nextSub;
    if (!opts.fromHistory && !portalHistoryNavigating) {
      syncPortalUrl(false);
    }
    if (!opts.skipTabs) renderTabs();
    if (!data) {
      if (portalLoadFailed && !portalLoading) {
        loadPortal();
      }
      return;
    }
    if (!changed && !opts.force) return;
    renderContent(!!opts.renew);
  }

  const cache = new Map();
  let viewSignal;
  let changesCacheGen = 0;
  let changesCache = {
    key: '',
    shell: null,
    subBar: null,
    pnPane: null,
    rulesPane: null,
    pnMounted: false,
    rulesMounted: false,
    controller: null,
  };

  function invalidateChangesCache() {
    changesCacheGen++;
    try { changesCache.controller?.abort(); } catch {}
    changesCache = {
      key: '',
      shell: null,
      subBar: null,
      pnPane: null,
      rulesPane: null,
      pnMounted: false,
      rulesMounted: false,
      controller: null,
    };
  }

  function syncChangesSubBar(bar, currentSub) {
    if (!bar) return;
    bar.querySelectorAll('[data-portal-v14-sub]').forEach(btn => {
      const isAct = (btn.getAttribute('data-portal-v14-sub') || '') === (currentSub || '');
      btn.classList.toggle('active', isAct);
      btn.setAttribute('aria-pressed', String(isAct));
    });
  }

  function mountCachedChangesView(renew = false) {
    const rev = data?.revision ?? data?.generatedAt ?? data?.counts?.total ?? 0;
    const targetKey = `${lang}:${rev}:${changesCacheGen}`;
    const wantRules = activePortalSub === 'rules';

    if (renew || !changesCache.shell || changesCache.key !== targetKey) {
      invalidateChangesCache();
      const ctrl = typeof AbortController !== 'undefined' ? new AbortController() : { signal: { aborted: false, addEventListener() {}, removeEventListener() {} }, abort() {} };
      const shell = document.createElement('div');
      shell.setAttribute('data-portal-changes-shell', '1');
      const subBar = createPortalSubNavBar('patchnotes');
      const pnPane = document.createElement('div');
      pnPane.setAttribute('data-portal-changes-pane', 'patchnotes');
      const rulesPane = document.createElement('div');
      rulesPane.setAttribute('data-portal-changes-pane', 'rules');
      rulesPane.setAttribute('data-portal-v14-body', 'patchnotes/rules');
      if (subBar) shell.append(subBar);
      shell.append(pnPane, rulesPane);
      changesCache = {
        key: `${lang}:${rev}:${changesCacheGen}`,
        shell,
        subBar,
        pnPane,
        rulesPane,
        pnMounted: false,
        rulesMounted: false,
        controller: ctrl,
      };
    }

    const host = $('pContent');
    if (host.firstElementChild !== changesCache.shell) {
      host.replaceChildren(changesCache.shell);
    }
    syncChangesSubBar(changesCache.subBar, activePortalSub);
    changesCache.pnPane.hidden = wantRules;
    changesCache.rulesPane.hidden = !wantRules;

    const cacheSig = changesCache.controller.signal;
    if (wantRules) {
      if (!changesCache.rulesMounted) {
        changesCache.rulesMounted = true;
        const rulesEntry = getPortalSubView('patchnotes', 'rules');
        if (rulesEntry) {
          const req = viewRequest('patchnotes/rules', cacheSig);
          return rulesEntry.render(changesCache.rulesPane, { lang, request: req, signal: cacheSig, esc, tr, showToast });
        }
      }
      return;
    }

    if (!changesCache.pnMounted) {
      changesCache.pnMounted = true;
      const pnReq = viewRequest('patchnotes', cacheSig);
      pnReq.refresh = () => {
        if (cacheSig.aborted) return;
        for (const [k, entry] of cache) if (entry.tab === 'patchnotes') cache.delete(k);
        invalidateChangesCache();
        renderContent(true);
      };
      const links = [[data.counts?.ladderEnabled === false ? 'challenges' : 'ladder',
        data.counts?.ladderEnabled === false ? t().tabChallenges : t().tabLadder], ['trees', tr('Деревья', 'Trees')]];
      return patchNotes.mount(changesCache.pnPane, lang, true, showToast, pnReq, null, cacheSig,
        links.map(([tab, label]) => ({ label, open: () => selectPortalTab(tab) })));
    }
  }
  function viewRequest(tab, signal) {
    async function request(url, options = {}) {
      const read = (options.method || 'GET').toUpperCase() === 'GET';
      const cacheable = read && !url.startsWith('/api/trees/') && !url.startsWith('/api/filter/') && !url.startsWith('/api/portal/ladder') && !url.startsWith('/api/portal/drop-feed') && !url.startsWith('/api/portal/deaths') && !url.startsWith('/api/portal/v14/');
      async function load() {
        try {
          const collection = url.startsWith('/api/portal/cosmetics/tracker?view=collection');
          const target = collection && collectionCatalog
            ? url + '&catalog=' + encodeURIComponent(collectionCatalog.version) : url;
          let effSignal = signal;
          if (read && options.signal && options.signal !== signal) {
            if (typeof AbortSignal !== 'undefined' && typeof AbortSignal.any === 'function') {
              effSignal = AbortSignal.any([signal, options.signal]);
            } else if (typeof AbortController !== 'undefined') {
              const linked = new AbortController();
              const onAbort = () => { try { linked.abort(); } catch {} };
              if (signal.aborted || options.signal.aborted) linked.abort();
              else {
                signal.addEventListener('abort', onAbort, { once: true });
                options.signal.addEventListener('abort', onAbort, { once: true });
              }
              effSignal = linked.signal;
            } else {
              effSignal = options.signal;
            }
          }
          const res = await fetch(target, read ? { ...options, signal: effSignal } : options);
          const data = await res.json();
          if (collection && res.ok && data.items && !signal.aborted) {
            for (const key of cache.keys()) {
              if (key !== url && key.startsWith('/api/portal/cosmetics/tracker?')) cache.delete(key);
            }
            collectionCatalog = { version: data.catalog, items: data.items };
            data.items = null;
          }
          return { ok: res.ok, status: res.status, data };
        } catch { return { ok: false, status: 0 }; }
      }
      if (!cacheable) return load();
      const now = Date.now();
      for (const [key, entry] of cache) {
        if (entry.until <= now || entry.pending?.aborted) cache.delete(key);
      }
      if (cache.has(url)) return cache.get(url).result;
      const entry = { tab, pending:signal, until:Infinity, result:load() };
      cache.set(url, entry);
      const response = await entry.result;
      if (cache.get(url) === entry) {
        if (!response.ok || signal.aborted) cache.delete(url);
        else {
          entry.pending = null;
          entry.until = Math.min(Date.now() + 60000, Date.parse(response.data?.reset) || Infinity);
        }
      }
      return response;
    }
    request.refresh = () => {
      if (signal.aborted) return;
      for (const [key, entry] of cache) if (entry.tab === tab) cache.delete(key);
      renderContent(true);
    };
    return request;
  }

  function renderContent(renew = false) {
    if (!data) return;
    if (activeTab === 'patchnotes' && (!activePortalSub || activePortalSub === 'rules')) {
      const signal = bsView('patchnotes', false);
      if (viewSignal !== signal) viewSignal = signal;
      return mountCachedChangesView(renew);
    }
    const viewKey = activePortalSub && getPortalSubView(activeTab, activePortalSub)
      ? `${activeTab}/${activePortalSub}`
      : activeTab;
    const signal = bsView(viewKey, renew);
    if (viewSignal !== signal) {
      viewSignal = signal;
      signal.addEventListener('abort', () => {
        clearTimeout(ladderSearchTimer);
        challengesPortalLoading = ladderPortalLoading = ladderInspectLoading = false;
        ladderInspectChar = ladderInspectData = null;
      }, {once:true});
    }
    const request = viewRequest(viewKey, signal);
    const activeSubEntry = activePortalSub ? getPortalSubView(activeTab, activePortalSub) : null;
    if (activeSubEntry) {
      const host = $('pContent');
      host.replaceChildren();
      const subBar = createPortalSubNavBar(activeTab);
      if (subBar) host.append(subBar);
      const body = document.createElement('div');
      body.setAttribute('data-portal-v14-body', `${activeTab}/${activePortalSub}`);
      host.append(body);
      return activeSubEntry.render(body, { lang, request, signal, esc, tr, showToast });
    }
    const attachPortalSubBar = () => {
      const subBar = createPortalSubNavBar(activeTab);
      if (subBar) $('pContent')?.prepend?.(subBar);
    };
    if (activeTab === 'trees') {
      const tree = treeRoute ?? $('pContent').querySelector('[data-tree].active')?.dataset.tree;
      treeRoute = undefined;
      const ret = mountTrees($('pContent'), { lang, request, signal, tree, storage: PORTAL_SUBTABS_KEY });
      attachPortalSubBar();
      return ret;
    }
    if (activeTab === 'labyrinth') return labyrinthMap($('pContent'), lang, request, signal);
    if (activeTab === 'filter') return filterStudio($('pContent'), lang, request, signal);
    if (activeTab === 'cosmetics') return mountCollection(request, signal);
    if (activeTab === 'patchnotes') {
      const links = [[data.counts?.ladderEnabled === false ? 'challenges' : 'ladder',
        data.counts?.ladderEnabled === false ? t().tabChallenges : t().tabLadder], ['trees', tr('Деревья', 'Trees')]];
      const ret = patchNotes.mount($('pContent'), lang, true, showToast, request, null, signal,
        links.map(([tab, label]) => ({ label, open: () => selectPortalTab(tab) })));
      attachPortalSubBar();
      return ret;
    }
    if (activeTab === 'core') {
      const ret = corePanel($('pContent'), lang, request, signal);
      attachPortalSubBar();
      return ret;
    }
    if (activeTab === 'dropfeed' && typeof mountDropFeedPortal === 'function') {
      const ret = mountDropFeedPortal($('pContent'), { lang, request, signal, esc, ico, tr });
      attachPortalSubBar();
      return ret;
    }
    if (activeTab === 'deaths' && typeof mountDeathRecapPortal === 'function')
      return mountDeathRecapPortal($('pContent'), { lang, request, signal, esc, ico, tr });
    let html = '';
    if (activeTab === 'challenges') html = renderChallengesPortal();
    else if (activeTab === 'ladder') html = renderLadderPortal();

    if (['challenges', 'ladder'].includes(activeTab) && data.counts?.ladderEnabled !== false) {
      const buttons = [['ladder', t().tabLadder], ['challenges', t().tabChallenges]].map(([key, label]) =>
        `<button class="bs-subtab ${activeTab === key ? 'active' : ''}" data-player-view="${key}" aria-pressed="${activeTab === key}">${esc(label)}</button>`);
      html = `<div class="bs-subtabs">${buttons.join('')}</div>` + html;
    }
    $('pContent').innerHTML = html;
    $('pContent').querySelectorAll('[data-player-view]').forEach(btn => {
      btn.onclick = () => {
        selectPortalTab(btn.dataset.playerView, { skipTabs: true });
      };
    });
    if (activeTab === 'challenges') bindChallengesPortalEvents();
    if (activeTab === 'ladder') bindLadderPortalEvents();
  }

  let collectionAccount = '';
  let collectionCatalog;

  function collectionProgress(items) {
    const totals = Array.from({ length: 4 }, () => ({ saved: 0, total: 0 }));
    for (const item of items) {
      if (item.free) continue;
      for (const index of [0, item.category]) {
        totals[index].total++;
        if (item.saved) totals[index].saved++;
      }
    }
    return totals;
  }

  function mountCollection(request, signal) {
    const d = t();
    function mtxSvgForKind(kind) {
      const k = String(kind || '').toLowerCase();
      const wrap = (body, tone) => ({
        tone,
        svg: `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${body}</svg>`
      });
      if (k === 'pet') return wrap('<circle cx="7" cy="9" r="1.5"/><circle cx="12" cy="7" r="1.5"/><circle cx="17" cy="9" r="1.5"/><path d="M8 15.5c0-2 1.8-3.5 4-3.5s4 1.5 4 3.5c0 1.5-1.5 2.5-4 2.5s-4-1-4-2.5z"/>', 'ok');
      if (k.includes('hideout')) return wrap('<path d="M3 10.5L12 3l9 7.5V20a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1z"/><path d="M9 21v-7h6v7"/>', 'info');
      if (k === 'portal') return wrap('<circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="4"/><path d="M12 4v2M12 18v2M4 12h2M18 12h2"/>', 'accent');
      if (k.includes('weapon')) return wrap('<path d="M14.5 4.5l5 5L8 21H3v-5z"/><path d="M13 6l5 5"/>', 'accent');
      if (k.includes('gem')) return wrap('<polygon points="6 4 18 4 21 9 12 20 3 9"/><path d="M3 9h18M9 4l3 16 3-16"/>', 'gem');
      if (k.includes('flask')) return wrap('<path d="M9 3h6M10 3v5l-5 9a2 2 0 0 0 1.7 3h10.6A2 2 0 0 0 19 17l-5-9V3"/>', 'gem');
      if (k.includes('armour') || k.includes('helmet') || k.includes('gloves') || k.includes('boots') || k.includes('footprint')) {
        return wrap('<path d="M5 6l4-2h6l4 2v5c0 5-3 8-7 10-4-2-7-5-7-10z"/>', 'accent');
      }
      if (k.includes('ring') || k.includes('amulet') || k.includes('belt') || k.includes('jewel')) {
        return wrap('<circle cx="12" cy="13" r="6"/><path d="M9 5h6l-1.5 3h-3z"/>', 'accent');
      }
      return wrap('<path d="M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z"/>', 'accent');
    }
    const root = document.createElement('div');
    root.className = 'bs-page portal-mtx';
    $('pContent').replaceChildren(root);
    root.innerHTML = `<div class="mtx-hero">
      <div class="mtx-hero-left">
        <div class="mtx-acc-row">
          <label class="mtx-acc-lbl">${d.cAccLabel} <select data-account></select></label>
          <button class="btn" data-refresh>${d.cAccRefresh}</button>
        </div>
        <div class="mtx-summary" data-mtx-summary></div>
      </div>
      <div data-mode class="mtx-hero-right"></div>
    </div><div data-results class="bs-page"></div>`;
    const account = root.querySelector('[data-account]');
    const refresh = root.querySelector('[data-refresh]');
    const mode = root.querySelector('[data-mode]');
    const summaryBar = root.querySelector('[data-mtx-summary]');
    const results = root.querySelector('[data-results]');
    const option = (value, label) => `<option value="${esc(value)}">${esc(label)}</option>`;
    const kindName = kind => lang === 'ru' ? COSM_CATALOG_RU.itemKindMap[kind] || kind : kind;
    const numFmt = n => Number(n || 0).toLocaleString(lang === 'ru' ? 'ru-RU' : 'en-US');

    async function get(path) {
      const response = await request('/api/portal/cosmetics/' + path, { cache: 'no-store' });
      if (!response.ok) throw Error();
      return response.data;
    }

    async function load(reloadAccounts) {
      refresh.disabled = account.disabled = true;
      mode.replaceChildren();
      summaryBar.replaceChildren();
      results.textContent = d.cLoadingTracker;
      const stopSkel = typeof bsDelayedSkeleton === 'function' ? bsDelayedSkeleton(results, 'mtx') : () => {};
      try {
        if (reloadAccounts) {
          const { accounts } = await get('accounts');
          if (!root.isConnected) return;
          account.innerHTML = accounts.map(name => option(name, name)).join('') || option('', d.cNoAccs);
          if (accounts.includes(collectionAccount)) account.value = collectionAccount;
        }
        collectionAccount = account.value;
        const snapshot = await get('tracker?view=collection&account=' + encodeURIComponent(collectionAccount));
        if (!root.isConnected) return;
        if (snapshot.account !== account.value) throw Error();
        if (collectionCatalog?.version !== snapshot.catalog) throw Error();
        const saved = new Set(snapshot.saved);
        stopSkel();
        render({ ...snapshot, items: collectionCatalog.items.map(item => ({ ...item, saved: saved.has(item.id) })) });
      } catch {
        stopSkel();
        if (!signal.aborted && root.isConnected) results.textContent = d.loadErr;
      } finally {
        if (!signal.aborted && root.isConnected) {
          refresh.disabled = false;
          account.disabled = !account.value;
        }
      }
    }

    function render({ items, dropsEnabled, petsEnabled, petTiers, progressionMode, freeMode }) {
      const segLabels = [d.cAllShort, d.cKpiCosm, d.cKpiHo, d.cKpiPets];
      const dotCls = ['mtx-dot-total', 'mtx-dot-cosm', 'mtx-dot-ho', 'mtx-dot-pets'];
      for (const item of items) {
        item.category = item.kind === 'Pet' ? 3 : item.kind === 'Hideout' ? 2 : 1;
        item.search = `${item.name || ''} ${item.sourceLabel || ''}`.toLowerCase();
      }
      const totals = collectionProgress(items);
      const sumParts = totals.map(({ saved, total }, idx) => {
        const lbl = idx === 0 ? d.cTotalShort : segLabels[idx].toLowerCase();
        const val = dropsEnabled && account.value ? `${numFmt(saved)} / ${numFmt(total)}` : numFmt(total);
        return `<span class="mtx-sum-item"><i class="mtx-dot ${dotCls[idx]}" aria-hidden="true"></i><strong>${val}</strong> ${esc(lbl)}</span>`;
      }).join('<span class="mtx-sum-sep" aria-hidden="true">·</span>');
      const heroProgress = dropsEnabled && account.value
        ? `<div class="mtx-hero-prog"><progress aria-label="${esc(d.cTotal)}" value="${totals[0].saved}" max="${totals[0].total || 1}"></progress></div>`
        : '';
      summaryBar.innerHTML = `<div class="mtx-sum-line">${sumParts}</div>${heroProgress}`;

      mode.innerHTML = `<span class="mtx-mode-pill ${dropsEnabled ? 'is-on' : 'is-off'}">${esc(dropsEnabled ? d.cDropsOn : d.cDropsOff)}</span>`
        + (!dropsEnabled ? `<span class="mtx-open-pill">${esc(d.cOpen)}</span>` : '')
        + `<span class="mtx-mode-pill ${petsEnabled ? 'is-on' : ''}">${esc(petsEnabled ? d.cPetsOn : d.cPetsOff)}</span>`;

      const statuses = !dropsEnabled ? option('available', d.cAvailable) : account.value
        ? option('owned', d.cUnlocked) + option('missing', d.cMissing) : '';
      const savedCatRaw = typeof bsStorage !== 'undefined' ? Number(bsStorage.getSubtab(PORTAL_SUBTABS_KEY, 'cosmeticsCat')) : 0;
      let activeCat = [0, 1, 2, 3].includes(savedCatRaw) ? savedCatRaw : 0;
      const savedTierRaw = typeof bsStorage !== 'undefined' ? Number(bsStorage.getSubtab(PORTAL_SUBTABS_KEY, 'cosmeticsPetTier')) : 0;
      let activePetTier = activeCat === 3 && [0, 1, 2, 3, 4].includes(savedTierRaw) ? savedTierRaw : 0;
      const petTierCounts = [0, 0, 0, 0, 0];
      for (const it of items) {
        if (it.category === 3 && it.petTier >= 1 && it.petTier <= 4) {
          petTierCounts[0]++;
          petTierCounts[it.petTier]++;
        }
      }
      const tierInfoByNum = new Map((petTiers || []).map(t => [t.tier, t]));
      const tierCatsText = t => (t?.categories || []).map(k => d.cCats?.[k] || k).join(', ');
      const petTierButtons = [0, 1, 2, 3, 4].map(t => {
        const lbl = t === 0 ? d.cPetTierAll : d.cPetTierShort[t];
        return `<button type="button" class="mtx-tier-btn${t > 0 ? ' is-tier-' + t : ''}${t === 0 ? ' active' : ''}" data-mtx-tier="${t}" aria-pressed="${t === 0}"><span>${esc(lbl)}</span><span class="cnt">${numFmt(petTierCounts[t])}</span></button>`;
      }).join('');
      const legendItemsHtml = progressionMode === 'free' && freeMode
        ? `<div class="mtx-pet-legend-item"><div class="mtx-pet-legend-head"><span class="pet-tier-badge is-tier-1">${esc(d.cPetTierFull[1])}</span><span class="mtx-card-price">${esc(d.cPetRangeSpeed(freeMode.range, freeMode.speedMultiplier, freeMode.allowInstant))}</span></div><div class="mtx-pet-legend-req">${esc(d.cPetLegendFree)}</div><div class="mtx-pet-legend-cats">${esc(tierCatsText(freeMode))}</div></div>`
        : (petTiers || []).map(t => {
            const reqParts = [];
            if (t.minPetValue > 0) reqParts.push(d.cPetLegendPrice(t.minPetValue));
            if (t.minOwnedPets > 0) reqParts.push(d.cPetLegendOwned(t.minOwnedPets));
            const reqStr = reqParts.length ? reqParts.join(' · ') : d.cPetLegendAny;
            return `<div class="mtx-pet-legend-item"><div class="mtx-pet-legend-head"><span class="pet-tier-badge is-tier-${t.tier}">${esc(d.cPetTierFull[t.tier] || ('T' + t.tier))}</span><span class="mtx-card-price">${esc(d.cPetRangeSpeed(t.range, t.speedMultiplier, t.allowInstant))}</span></div><div class="mtx-pet-legend-req">${esc(reqStr)}</div><div class="mtx-pet-legend-cats">${esc(tierCatsText(t))}</div></div>`;
          }).join('');

      const segButtons = segLabels.map((lbl, idx) =>
        `<button type="button" class="mtx-seg-btn ${idx === 0 ? 'active' : ''}" data-mtx-cat="${idx}" aria-pressed="${idx === 0}"><span>${esc(lbl)}</span><span class="cnt">${numFmt(totals[idx].total)}</span></button>`
      ).join('');
      const searchSvg = '<svg class="mtx-search-ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><circle cx="11" cy="11" r="7"/><path d="M20 20l-3.5-3.5"/></svg>';
      results.innerHTML = `<div class="mtx-toolbar">
          <div class="mtx-search-wrap">${searchSvg}<input type="search" class="mtx-search" aria-label="${d.cThName}" placeholder="${d.searchPh}"></div>
          <div class="mtx-seg" role="group" aria-label="${d.cCategory}">${segButtons}</div>
          <select data-kind aria-label="${d.cThKind}"></select>
          <select data-status aria-label="${d.cThStatus}">${option('', d.cAllStatus) + statuses}</select>
        </div>
        <div class="mtx-pet-bar hidden" role="group" aria-label="${esc(d.cPetLegendTitle)}">${petTierButtons}</div>
        <div class="mtx-pet-legend hidden">
          <div class="mtx-pet-legend-title">${esc(d.cPetLegendTitle)}</div>
          <div class="mtx-pet-legend-grid">${legendItemsHtml}</div>
        </div>
        <div class="mtx-row mtx-pager"><span aria-live="polite"></span>
          <button class="btn" data-prev>${d.cPrev}</button><button class="btn" data-next>${d.cNext}</button>
        </div>
        <div class="mtx-list mtx-grid"></div>`;
      const search = results.querySelector('.mtx-search');
      const segBtns = results.querySelectorAll('[data-mtx-cat]');
      const petBar = results.querySelector('.mtx-pet-bar');
      const petLegend = results.querySelector('.mtx-pet-legend');
      const tierBtns = results.querySelectorAll('[data-mtx-tier]');
      const kind = results.querySelector('[data-kind]');
      const status = results.querySelector('[data-status]');
      const prev = results.querySelector('[data-prev]');
      const next = results.querySelector('[data-next]');
      const list = results.querySelector('.mtx-list');
      const size = 60;
      let matches, page;
      const srcDisplay = item => {
        const ru = lang === 'ru' ? COSM_CATALOG_RU : null;
        return ru?.srcLabelMap?.[item.sourceLabel] || ru?.sourceNames?.[item.source] || item.sourceLabel || '';
      };
      function draw() {
        const pages = Math.max(1, Math.ceil(matches.length / size));
        results.querySelector('.mtx-pager').classList.toggle('hidden', pages <= 1);
        prev.disabled = page === 1;
        next.disabled = page === pages;
        results.querySelector('[aria-live]').textContent = d.cPageInfo(page, pages, matches.length);
        list.innerHTML = matches.slice((page - 1) * size, page * size).map(item => {
          const statusLabel = !dropsEnabled ? d.cAvailable : item.free ? d.cFree :
            !account.value ? d.cUnknown : item.saved ? d.cOwned : d.cLocked;
          const marker = mtxSvgForKind(item.kind);
          const isUnlocked = !dropsEnabled || item.free || item.saved;
          const badgeHtml = !dropsEnabled
            ? (item.free ? `<span class="mtx-st-pill is-free">${esc(d.cFree)}</span>` : '')
            : `<span class="mtx-st-pill ${item.free ? 'is-free' : item.saved ? 'is-owned' : 'is-locked'}">${esc(statusLabel)}</span>`;
          const isPetItem = item.category === 3 && item.petTier >= 1;
          const tierObj = isPetItem ? tierInfoByNum.get(item.petTier) : null;
          const tierTip = tierObj ? `${d.cPetTierFull[item.petTier]} · ${tierCatsText(tierObj)}` : (d.cPetTierFull[item.petTier] || '');
          const petTierHtml = isPetItem
            ? `<span class="pet-tier-badge is-tier-${item.petTier}" title="${esc(tierTip)}">${esc(d.cPetTierFull[item.petTier] || ('T' + item.petTier))}</span>`
            : '';
          const priceHtml = isPetItem && item.value > 0
            ? `<span class="mtx-card-price">${numFmt(item.value)}</span>`
            : '';
          const srcTxt = srcDisplay(item);
          const leagueHtml = isPetItem && srcTxt
            ? `<div class="mtx-card-league" title="${esc(srcTxt)}">${esc(srcTxt)}</div>`
            : '';
          return `<article class="mtx-card ${isUnlocked ? 'is-open' : 'is-locked'}" title="${esc(statusLabel)}">
            <span class="mtx-ico mtx-ico-${marker.tone}" aria-hidden="true">${marker.svg}</span>
            <div class="mtx-card-body">
              <div class="mtx-card-name" title="${esc(item.name)}">${esc(item.name)}</div>
              <div class="mtx-card-meta"><span class="mtx-kind-tag">${esc(kindName(item.kind))}</span>${petTierHtml}${priceHtml}${badgeHtml}</div>
              ${leagueHtml}
            </div>
          </article>`;
        }).join('') || `<div class="mtx-empty">${esc(d.cNoItems)}</div>`;
      }
      function filter() {
        const query = search.value.trim().toLowerCase();
        const type = kind.value, state = status.value;
        matches = items.filter(item => (!activeCat || item.category === activeCat)
          && (!activePetTier || (item.category === 3 && item.petTier === activePetTier))
          && (!type || type === item.kind)
          && (!dropsEnabled || !state || (item.free || item.saved) === (state === 'owned'))
          && item.search.includes(query));
        page = 1;
        draw();
      }
      function syncPetControls() {
        const showPets = activeCat === 3 || activePetTier > 0;
        petBar.classList.toggle('hidden', !showPets);
        petLegend.classList.toggle('hidden', activeCat !== 3);
      }
      function updateCategory(nextCat, persist = true) {
        activeCat = [0, 1, 2, 3].includes(nextCat) ? nextCat : 0;
        if (activeCat !== 3) activePetTier = 0;
        if (persist && typeof bsStorage !== 'undefined') {
          bsStorage.setSubtab(PORTAL_SUBTABS_KEY, 'cosmeticsCat', String(activeCat));
          bsStorage.setSubtab(PORTAL_SUBTABS_KEY, 'cosmeticsPetTier', String(activePetTier));
        }
        segBtns.forEach(btn => {
          const isAct = Number(btn.dataset.mtxCat) === activeCat;
          btn.classList.toggle('active', isAct);
          btn.setAttribute('aria-pressed', String(isAct));
        });
        tierBtns.forEach(btn => {
          const isAct = Number(btn.dataset.mtxTier) === activePetTier;
          btn.classList.toggle('active', isAct);
          btn.setAttribute('aria-pressed', String(isAct));
        });
        syncPetControls();
        const kinds = [...new Set(items.filter(x => !activeCat || x.category === activeCat).map(x => x.kind))];
        const prevKind = kind.value;
        kind.innerHTML = option('', d.cAllKinds) + kinds.sort((a, b) => kindName(a).localeCompare(kindName(b), lang))
          .map(k => option(k, kindName(k))).join('');
        if (kinds.includes(prevKind)) kind.value = prevKind;
        filter();
      }
      segBtns.forEach(btn => {
        btn.onclick = () => updateCategory(Number(btn.dataset.mtxCat), true);
      });
      tierBtns.forEach(btn => {
        btn.onclick = () => {
          activePetTier = Number(btn.dataset.mtxTier);
          if (typeof bsStorage !== 'undefined') {
            bsStorage.setSubtab(PORTAL_SUBTABS_KEY, 'cosmeticsPetTier', String(activePetTier));
          }
          tierBtns.forEach(b => {
            const isAct = Number(b.dataset.mtxTier) === activePetTier;
            b.classList.toggle('active', isAct);
            b.setAttribute('aria-pressed', String(isAct));
          });
          syncPetControls();
          filter();
        };
      });
      search.oninput = kind.onchange = status.onchange = filter;
      prev.onclick = () => { page--; draw(); };
      next.onclick = () => { page++; draw(); };
      updateCategory(activeCat, false);
    }
    account.onchange = () => load(false);
    refresh.onclick = request.refresh;
    load(true);
  }

  let challengesSerial = 0, ladderSerial = 0, inspectorSerial = 0;
  function fetchPortalChallenges(force = false) {
    if (challengesPortalLoading && !force) return;
    challengesPortalLoading = true;
    const params = new URLSearchParams();
    if (challengesPortalAcc) params.set('account', challengesPortalAcc);
    if (challengesPortalRot) params.set('rotation', challengesPortalRot);
    const signal = viewSignal, serial = ++challengesSerial;
    const stale = () => signal.aborted || serial !== challengesSerial;
    fetch('/api/portal/challenges' + (params.toString() ? '?' + params.toString() : ''), { cache: 'no-store', signal })
      .then(r => r.ok ? r.json() : null)
      .then(j => {
        if (stale()) return;
        challengesPortalData = j || { enabled: false };
        if (j?.selectedAccount && !challengesPortalAcc) {
          challengesPortalAcc = j.selectedAccount;
        }
        challengesPortalLoading = false;
        if (activeTab === 'challenges') renderContent();
      })
      .catch(() => {
        if (stale()) return;
        challengesPortalData = { enabled: false };
        challengesPortalLoading = false;
        if (activeTab === 'challenges') renderContent();
      });
  }

  function formatPortalRewardPill(r) {
    const cls = r.type === 'mtx' ? 'r-mtx'
      : r.type === 'unique' ? 'r-unique'
      : r.type === 'gold' ? 'r-gold'
      : 'r-currency';
    const text = r.type === 'gold'
      ? `${Number(r.amount || 0).toLocaleString()} ${tr('золота', 'Gold')}`
      : r.type === 'mtx'
        ? `MTX: ${r.label || r.target}`
        : `${r.amount > 1 ? r.amount + '× ' : ''}${r.label || r.target}`;
    const rIco = r.iconArt ? ico(r.iconArt, r.type === 'unique' ? 'unique' : 'currency', `sm ${r.type === 'unique' ? 'bs-ico-unique' : 'bs-ico-currency'}`) : '';
    return `<span class="ch-reward-pill ${cls}">${rIco}${esc(text)}</span>`;
  }

  function renderChallengesPortal() {
    const d = t();
    if (!challengesPortalData) {
      fetchPortalChallenges();
      return `<div class="portal-empty">${esc(d.loading)}</div>`;
    }
    if (!challengesPortalData.enabled) {
      return `<div class="portal-empty">${esc(d.chDisabled)}</div>`;
    }

    const pData = challengesPortalData;
    const accs = pData.accounts || [];
    const ps = pData.playerSummary;
    const rots = pData.rotations || [];
    const rotationName = name => {
      const value = name || 'Постоянные';
      const label = lang === 'en' ? value.replace(/^Постоянные$/, 'Permanent').replace(/^Ротация (\d+)$/, 'Rotation $1') : value;
      return name === pData.activeRotation ? '★ ' + label : label;
    };

    const accOpts = accs.length === 0
      ? `<option value="">${esc(d.cNoAccs)}</option>`
      : accs.map(a => `<option value="${esc(a)}" ${(pData.selectedAccount || '') === a ? 'selected' : ''}>${esc(a)}</option>`).join('');

    const kpiHtml = ps ? `
      <div class="grid-4 u-mt-12">
        <div class="kpi-tile">
          <div class="kpi-lbl">${esc(d.chKpiDone)}</div>
          <div class="kpi-val ok">${ps.completed} / ${pData.totalActive || 0}</div>
        </div>
        <div class="kpi-tile">
          <div class="kpi-lbl">${esc(d.chKpiPts)}</div>
          <div class="kpi-val accent">${ps.points} / ${pData.totalPoints || 0}</div>
        </div>
        <div class="kpi-tile">
          <div class="kpi-lbl">${esc(d.chKpiClaim)}</div>
          <div class="kpi-val ${ps.unclaimed > 0 ? 'warn' : 'u-muted'}">${ps.unclaimed}</div>
        </div>
        <div class="kpi-tile">
          <div class="kpi-lbl">${esc(d.chKpiStats)}</div>
          <div class="u-sm u-mt-4">
            ${lang === 'en' ? 'Lvl' : 'Ур.'} ${ps.maxParagonLevel > 100 ? `100(+${ps.maxParagonLevel - 100})` : ps.maxLevel} · ${Number(ps.totalKills || 0).toLocaleString()} ${lang === 'en' ? 'kills' : 'уб.'} · ${ps.mapsCompleted || 0} ${lang === 'en' ? 'maps' : 'карт'} · ${lang === 'en' ? 'Delve' : 'Шахта'} ${ps.maxDelveDepth || 0}
          </div>
        </div>
      </div>
    ` : '';

    const msList = pData.milestones || [];
    const msHtml = msList.length === 0 ? '' : `
      <div class="portal-card" style="margin-bottom:12px">
        <div class="portal-card-hdr"><div class="portal-card-title">${esc(d.chMilestonesTitle)}</div></div>
        <div class="ch-ms-strip">
          ${msList.map(m => {
            const title = lang === 'en' ? (m.titleEn || m.titleRu) : (m.titleRu || m.titleEn);
            const pct = m.threshold > 0 ? Math.min(100, Math.round((m.progress || 0) * 100 / m.threshold)) : 0;
            const badge = m.completed
              ? (m.claimed ? `<span class="badge ok">${esc(d.chClaimedBadge)}</span>` : `<span class="badge ch-diff-hard">${esc(d.chWaitClaimBadge)}</span>`)
              : `<span class="badge">${m.progress || 0} / ${m.threshold}</span>`;
            return `<div class="ch-ms-card ${m.completed ? 'done' : ''}">
              <div style="display:flex;justify-content:space-between;align-items:center;gap:6px">
                <strong style="font-size:13px">${esc(title)}</strong>
                ${badge}
              </div>
              <div class="portal-bar"><div class="portal-bar-fill ${m.completed ? 'full' : ''}" style="width:${pct}%"></div></div>
              <div class="ch-rewards-row">${(m.rewards || []).map(formatPortalRewardPill).join('')}</div>
            </div>`;
          }).join('')}
        </div>
      </div>
    `;

    const list = (pData.challenges || []).filter(c => {
      if (challengesPortalDiff && c.difficulty !== challengesPortalDiff) return false;
      return true;
    });

    const cardsHtml = list.length === 0
      ? `<div class="portal-empty">${esc(d.cNoItems)}</div>`
      : `<div class="ch-grid">${list.map(c => {
          const title = lang === 'en' ? (c.titleEn || c.titleRu) : (c.titleRu || c.titleEn);
          const desc = lang === 'en' ? (c.descriptionEn || c.descriptionRu) : (c.descriptionRu || c.descriptionEn);
          const diffLbl = d.chDiff[c.difficulty] || c.difficulty;
          const pct = c.targetValue > 0 ? Math.min(100, Math.round((c.progress || 0) * 100 / c.targetValue)) : 0;
          const stateBadge = c.completed
            ? (c.claimed ? `<span class="badge ok">${esc(d.chClaimedBadge)}</span>` : `<span class="badge ch-diff-hard">${esc(d.chWaitClaimBadge)}</span>`)
            : `<span class="badge">${Number(c.progress || 0).toLocaleString()} / ${Number(c.targetValue || 1).toLocaleString()}</span>`;
          return `<div class="ch-card ${c.completed ? 'done' : ''} ${c.status === 'archived' ? 'archived' : ''}">
            <div class="ch-card-top">
              <div>
                <div class="ch-card-title">${esc(title)}</div>
                <div style="display:flex;gap:6px;flex-wrap:wrap;margin-top:4px">
                  <span class="badge ch-diff-${esc(c.difficulty)}">${esc(diffLbl)} · ${esc(d.chPts(c.points))}</span>
                  <span class="badge">${esc(rotationName(c.rotation))}</span>
                  <span class="badge">${esc(d.chCompletedBy(c.completionPct ?? 0))}</span>
                </div>
              </div>
              ${stateBadge}
            </div>
            ${desc ? `<div class="ch-card-desc">${esc(desc)}</div>` : ''}
            <div class="portal-bar"><div class="portal-bar-fill ${c.completed ? 'full' : ''}" style="width:${pct}%"></div></div>
            <div class="ch-rewards-row">${(c.rewards || []).map(formatPortalRewardPill).join('')}</div>
          </div>`;
        }).join('')}</div>`;

    return `
      <div class="portal-card" style="margin-bottom:12px">
        <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap">
          <div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap">
            <label style="font-size:12.5px;color:var(--muted)">${esc(d.chAccLabel)}</label>
            <select id="pChAccSelect" style="min-width:170px">${accOpts}</select>
            <select id="pChRotSelect">
              <option value="">${esc(d.chAllRot)}</option>
              ${rots.map(r => `<option value="${esc(r)}" ${challengesPortalRot === r ? 'selected' : ''}>${esc(rotationName(r))}</option>`).join('')}
            </select>
            <select id="pChDiffSelect">
              <option value="">${esc(d.chAllDiff)}</option>
              ${['easy', 'medium', 'hard', 'uber'].map(k => `<option value="${k}" ${challengesPortalDiff === k ? 'selected' : ''}>${esc(d.chDiff[k])}</option>`).join('')}
            </select>
            <button type="button" class="btn-sm" id="pChRefreshBtn">${esc(d.chRefresh)}</button>
          </div>
          <div class="portal-cmd-grid" style="margin-top:0">
            <span class="portal-cmd-chip">/challenges</span>
            <span class="portal-cmd-chip">/claim</span>
          </div>
        </div>
        <div style="font-size:12px;color:var(--muted);margin-top:6px">${esc(d.chCmdHint)}</div>
        ${kpiHtml}
      </div>
      ${msHtml}
      ${cardsHtml}
    `;
  }

  function bindChallengesPortalEvents() {
    const accSel = $('pChAccSelect');
    if (accSel) accSel.onchange = () => {
      challengesPortalAcc = accSel.value;
      if (typeof bsStorage !== 'undefined') bsStorage.set('bs_portal_ch_acc', challengesPortalAcc);
      fetchPortalChallenges(true);
    };
    const rotSel = $('pChRotSelect');
    if (rotSel) rotSel.onchange = () => {
      challengesPortalRot = rotSel.value;
      fetchPortalChallenges(true);
    };
    const diffSel = $('pChDiffSelect');
    if (diffSel) diffSel.onchange = () => {
      challengesPortalDiff = diffSel.value;
      renderContent();
    };
    const refBtn = $('pChRefreshBtn');
    if (refBtn) refBtn.onclick = () => fetchPortalChallenges(true);
  }

  // ---- LADDER & BUILD INSPECTOR (poe.ninja style + Time Machine + PoB Export) ----

  function fetchPortalLadder(force = false) {
    if (ladderPortalLoading && !force) return;
    ladderPortalLoading = true;
    const stopSkel = !ladderPortalData && activeTab === 'ladder' && typeof bsDelayedSkeleton === 'function'
      ? bsDelayedSkeleton($('pContent'), 'ladder')
      : () => {};
    const params = new URLSearchParams();
    if (ladderLeague) params.set('league', ladderLeague);
    if (ladderClass) params.set('class', ladderClass);
    if (ladderSort) params.set('sort', ladderSort);
    if (ladderDir) params.set('dir', ladderDir);
    if (ladderQuery) params.set('q', ladderQuery);

    const signal = viewSignal, serial = ++ladderSerial;
    const stale = () => signal.aborted || serial !== ladderSerial;
    fetch('/api/portal/ladder' + (params.toString() ? '?' + params.toString() : ''), { cache: 'no-store', signal })
      .then(r => r.ok ? r.json() : null)
      .then(j => {
        if (stale()) return;
        stopSkel();
        if (j && j.enabled && ladderLeague) {
          const availLeagues = Array.isArray(j.leagues) ? j.leagues : [];
          if (!availLeagues.includes(ladderLeague)) {
            ladderLeague = '';
            ladderPortalLoading = false;
            if (availLeagues.length > 0) {
              fetchPortalLadder(true);
              return;
            }
          }
        }
        ladderPortalData = j || { enabled: false };
        ladderPortalLoading = false;
        if (activeTab === 'ladder') renderContent();
      })
      .catch(() => {
        if (stale()) return;
        stopSkel();
        ladderPortalData = { enabled: false };
        ladderPortalLoading = false;
        if (activeTab === 'ladder') renderContent();
      });
  }

  function openLadderInspector(charName, snapId = 'live', resetTab = true) {
    ladderInspectChar = charName;
    ladderInspectSnap = snapId || 'live';
    ladderInspectLoading = true;
    ladderSelectedItemIdx = 0;
    if (resetTab) ladderModalTab = 'build';
    hidePdTip();
    renderContent();
    const skelHost = document.querySelector('#pLdModalBackdrop [data-bs-skel="character"]');
    const stopSkel = skelHost && typeof bsDelayedSkeleton === 'function' ? bsDelayedSkeleton(skelHost, 'character') : () => {};

    const params = new URLSearchParams({ name: charName, snapshot: ladderInspectSnap });
    const signal = viewSignal, serial = ++inspectorSerial;
    const stale = () => signal.aborted || serial !== inspectorSerial;
    fetch('/api/portal/ladder/character?' + params.toString(), { cache: 'no-store', signal })
      .then(r => r.ok ? r.json() : null)
      .then(j => {
        if (stale()) return;
        stopSkel();
        ladderInspectData = j && j.found ? j : null;
        ladderInspectLoading = false;
        if (activeTab === 'ladder') renderContent();
      })
      .catch(() => {
        if (stale()) return;
        stopSkel();
        ladderInspectData = null;
        ladderInspectLoading = false;
        if (activeTab === 'ladder') renderContent();
      });
  }

  async function copyCharacterPob(charName, snapId = 'live') {
    const signal = viewSignal;
    const d = t();
    try {
      const params = new URLSearchParams({ name: charName, snapshot: snapId || 'live' });
      const r = await fetch('/api/portal/ladder/pob?' + params.toString(), { cache: 'no-store', signal });
      if (signal.aborted) return;
      if (!r.ok) { showToast(d.ldPobErr); return; }
      const j = await r.json();
      if (signal.aborted) return;
      if (!j || !j.code) { showToast(d.ldPobErr); return; }
      try {
        await navigator.clipboard.writeText(j.code);
      } catch {
        if (signal.aborted) return;
        const ta = document.createElement('textarea');
        ta.value = j.code;
        document.body.appendChild(ta);
        ta.select();
        document.execCommand('copy');
        ta.remove();
      }
      if (!signal.aborted) showToast(d.ldPobCopied);
    } catch {
      if (!signal.aborted) showToast(d.ldPobErr);
    }
  }

  function checkLadderCharacterCompatibility(charName, snapId = 'live') {
    if (!charName || typeof corePanel?.queueCharacterCheck !== 'function') return;
    ladderInspectChar = null;
    ladderInspectData = null;
    corePanel.queueCharacterCheck(charName, snapId || 'live');
    selectPortalTab('core', { force: true });
  }

  function renderLadderInspectorModal(d) {
    if (!ladderInspectChar) return '';
    const statsHtml = ladderInspectData ? characterStatsHtml(ladderInspectData.stats, lang, esc, { hideZeros: ladderStatsHideZeros }) : '';
    return bsCharacterModalHtml({
      charName: ladderInspectChar,
      loading: ladderInspectLoading,
      inspectData: ladderInspectData,
      snapId: ladderInspectSnap,
      modalTab: ladderModalTab,
      selectedItemIdx: ladderSelectedItemIdx,
      language: lang,
      escape: esc,
      icoFn: ico,
      icoKindFn: icoKindFor,
      statsHtml,
      labels: {
        close: d.ldClose,
        loading: d.ldLoadingChar,
        empty: d.ldNoChars,
        tmLive: d.ldTmLive,
        slotNames: d.ldSlotNames,
      },
      backdropId: 'pLdModalBackdrop',
      closeBtnId: 'btnPLdClose',
      checkBtnId: 'btnPLdCheckBuildModal',
      pobBtnId: 'btnPLdCopyPobModal',
    });
  }

  function renderLadderPortal() {
    const d = t();
    if (!ladderPortalData) {
      fetchPortalLadder();
      return `<div class="portal-empty">${esc(d.loading)}</div>`;
    }
    if (!ladderPortalData.enabled) {
      return `<div class="portal-empty">${esc(d.ldDisabled)}</div>`;
    }

    const sum = ladderPortalData.summary || {};
    const leagues = ladderPortalData.leagues || [];
    const classes = ladderPortalData.classes || [];
    const chars = ladderPortalData.characters || [];

    const sortDefs = [
      ['xp', d.ldSortXp],
      ['kills', d.ldSortKills],
      ['bosses', d.ldSortBosses],
      ['deaths', d.ldSortDeaths],
      ['playtime', d.ldSortPlaytime],
      ['challenges', d.ldSortChallenges],
      ['delve', d.ldSortDelve],
      ['maps', d.ldSortMaps],
    ];

    const rowsHtml = chars.length === 0
      ? `<div class="portal-empty">${esc(!leagues.length && !classes.length || !(ladderQuery || ladderLeague || ladderClass) ? d.ldEmpty : d.ldNoChars)}</div>`
      : `<div class="ld-table-wrap"><table class="ld-table">
          <thead><tr>
            <th>${esc(d.ldThRank)}</th>
            <th>${esc(d.ldThChar)}</th>
            <th>${esc(d.ldThClass)}</th>
            <th>${esc(d.ldThLvl)}</th>
            <th>${esc(d.ldThSkill)}</th>
            <th>${esc(d.ldThKills)}</th>
            <th>${esc(d.ldThDeaths)}</th>
            <th>${esc(d.ldThHours)}</th>
            <th>${esc(d.ldThChal)}</th>
            <th>${esc(d.ldThDelve)}</th>
            <th>${esc(d.ldThSnaps)}</th>
            <th></th>
          </tr></thead>
          <tbody>${chars.map(c => {
            const rankCls = c.rank === 1 ? 'ld-rank-1' : c.rank === 2 ? 'ld-rank-2' : c.rank === 3 ? 'ld-rank-3' : '';
            const lvlHtml = c.paragonLevel > 0
              ? `<strong>${c.level}</strong> <span class="badge ok">+${c.paragonLevel}</span>`
              : `<strong>${c.level}</strong>`;
            return `<tr class="ld-row" data-ld-open="${esc(c.name)}">
              <td class="${rankCls}">#${c.rank}</td>
              <td class="ld-col-char">
                ${c.isOnline ? '<span class="ld-online-dot" title="Online"></span>' : ''}
                <strong>${esc(c.name)}</strong>${c.dead ? ' <span class="u-tone-danger u-xs">[RIP]</span>' : ''}
                <div class="ld-sub">${esc(c.account)} · ${esc(c.league)}</div>
              </td>
              <td class="ld-col-class">${esc(c.ascendancyName || c.className)}${c.ascendancyName ? `<div class="ld-sub">${esc(c.className)}</div>` : ''}</td>
              <td>${lvlHtml}</td>
              <td class="ld-col-skill"><span class="bs-ico-row ld-skill-row">${c.mainSkill ? ico(c.mainSkillIcon, 'gem', 'bs-ico-gem sm') : ''}<span class="ld-skill-name"${c.mainSkill ? ` title="${esc(c.mainSkill)}" tabindex="0"` : ''}>${esc(c.mainSkill || '—')}</span></span></td>
              <td>${Number(c.totalKills || 0).toLocaleString()}</td>
              <td>${Number(c.deaths || 0).toLocaleString()}</td>
              <td>${esc(csFormatPlaytime(c.playtimeSeconds, lang))}</td>
              <td>${c.challengesCompleted || 0} <span class="ld-sub-inline">(${c.challengesPoints || 0})</span></td>
              <td>${c.delveDepth || 0}</td>
              <td><span class="badge">${c.snapshotCount || 0}</span></td>
              <td class="ld-actions-cell">
                <div class="ld-actions">
                  <button type="button" class="btn-sm primary" data-ld-inspect="${esc(c.name)}">${esc(d.ldInspectBtn)}</button>
                  <button type="button" class="btn-sm" data-ld-check="${esc(c.name)}">${esc(d.ldCheckBuildBtn)}</button>
                  <button type="button" class="btn-sm" data-ld-pob="${esc(c.name)}" title="${esc(d.ldCopyPob)}">${esc(d.ldPobShort)}</button>
                </div>
              </td>
            </tr>`;
          }).join('')}</tbody>
        </table></div>`;

    return `
      <div class="ld-kpi-grid">
        <div class="kpi-tile"><div class="kpi-lbl">${esc(d.ldKpiPlayers)}</div><div class="kpi-val">${sum.totalCharacters || 0}</div></div>
        <div class="kpi-tile"><div class="kpi-lbl">${esc(d.ldKpiOnline)}</div><div class="kpi-val ok">${sum.onlineCount || 0}</div></div>
        <div class="kpi-tile"><div class="kpi-lbl">${esc(d.ldKpiKills)}</div><div class="kpi-val accent">${Number(sum.totalKills || 0).toLocaleString()}</div></div>
        <div class="kpi-tile"><div class="kpi-lbl">${esc(d.ldKpiDeaths)}</div><div class="kpi-val danger">${Number(sum.totalDeaths || 0).toLocaleString()}</div></div>
        <div class="kpi-tile"><div class="kpi-lbl">${esc(d.ldKpiSnaps)}</div><div class="kpi-val u-tone-info">${sum.totalSnapshotsCount ?? sum.snapshotGroupsCount ?? 0}</div></div>
      </div>

      <div class="portal-card" style="margin-bottom:12px">
        <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center">
          <select id="pLdLeagueSel" style="min-width:150px">
            <option value="" ${ladderLeague === '' ? 'selected' : ''}>${esc(d.ldAllLeagues)}</option>
            ${leagues.map(l => `<option value="${esc(l)}" ${ladderLeague === l ? 'selected' : ''}>${esc(l)}</option>`).join('')}
          </select>
          <select id="pLdClassSel" style="min-width:170px">
            <option value="">${esc(d.ldAllClasses)}</option>
            ${classes.map(c => `<option value="${esc(c)}" ${ladderClass === c ? 'selected' : ''}>${esc(c)}</option>`).join('')}
          </select>
          <input type="text" id="pLdSearchInput" style="flex:1;min-width:200px" placeholder="${esc(d.ldSearchPh)}" value="${esc(ladderQuery)}">
          <button type="button" class="btn-sm" id="pLdRefreshBtn">${esc(d.chRefresh)}</button>
        </div>
        <div class="ld-sort-bar">
          ${sortDefs.map(([k, lbl]) => `<button type="button" class="ld-sort-btn ${ladderSort === k ? 'active' : ''}" data-ld-sort="${k}">${esc(lbl)}${ladderSort === k ? (ladderDir === 'asc' ? ' ↑' : ' ↓') : ''}</button>`).join('')}
        </div>
      </div>

      <div class="portal-card" style="margin-bottom:12px">
        <div class="field-hint" id="pLdPobExportNote">${esc(d.ldPobExportNote)}</div>
      </div>

      <div class="portal-card">${rowsHtml}</div>
      ${renderLadderInspectorModal(d)}
    `;
  }

  function bindLadderPortalEvents() {
    const lgSel = $('pLdLeagueSel');
    if (lgSel) lgSel.onchange = () => {
      ladderLeague = lgSel.value;
      if (typeof bsStorage !== 'undefined') bsStorage.set(PORTAL_LADDER_LEAGUE_KEY, ladderLeague);
      fetchPortalLadder(true);
    };
    const clsSel = $('pLdClassSel');
    if (clsSel) clsSel.onchange = () => { ladderClass = clsSel.value; fetchPortalLadder(true); };
    const qInp = $('pLdSearchInput');
    if (qInp) qInp.oninput = () => {
      ladderQuery = qInp.value;
      clearTimeout(ladderSearchTimer);
      ladderSearchTimer = setTimeout(() => fetchPortalLadder(true), 220);
    };
    const refBtn = $('pLdRefreshBtn');
    if (refBtn) refBtn.onclick = () => fetchPortalLadder(true);

    document.querySelectorAll('[data-ld-sort]').forEach(btn => {
      btn.onclick = () => {
        const k = btn.dataset.ldSort;
        if (ladderSort === k) ladderDir = ladderDir === 'desc' ? 'asc' : 'desc';
        else { ladderSort = k; ladderDir = 'desc'; }
        fetchPortalLadder(true);
      };
    });

    document.querySelectorAll('[data-ld-open]').forEach(row => {
      row.onclick = e => {
        if (e.target.closest('button')) return;
        openLadderInspector(row.dataset.ldOpen, 'live');
      };
    });
    document.querySelectorAll('[data-ld-inspect]').forEach(btn => {
      btn.onclick = e => { e.stopPropagation(); openLadderInspector(btn.dataset.ldInspect, 'live'); };
    });
    document.querySelectorAll('[data-ld-check]').forEach(btn => {
      btn.onclick = e => {
        e.stopPropagation();
        checkLadderCharacterCompatibility(btn.dataset.ldCheck, 'live');
      };
    });
    document.querySelectorAll('[data-ld-pob]').forEach(btn => {
      btn.onclick = e => { e.stopPropagation(); copyCharacterPob(btn.dataset.ldPob, 'live'); };
    });

    const closeBtn = $('btnPLdClose');
    if (closeBtn) closeBtn.onclick = () => { ladderInspectChar = null; ladderInspectData = null; renderContent(); };
    const backdrop = $('pLdModalBackdrop');
    if (backdrop) backdrop.onclick = e => {
      if (e.target === backdrop) { ladderInspectChar = null; ladderInspectData = null; renderContent(); }
    };
    const checkModalBtn = $('btnPLdCheckBuildModal');
    if (checkModalBtn) checkModalBtn.onclick = () => checkLadderCharacterCompatibility(ladderInspectChar, ladderInspectSnap);
    const pobModalBtn = $('btnPLdCopyPobModal');
    if (pobModalBtn) pobModalBtn.onclick = () => copyCharacterPob(ladderInspectChar, ladderInspectSnap);

    document.querySelectorAll('[data-ld-mtab]').forEach(btn => {
      btn.onclick = () => {
        ladderModalTab = btn.dataset.ldMtab;
        hidePdTip();
        renderContent();
      };
    });
    const zBtn = document.querySelector('#pLdModalBackdrop [data-cs-zeros]');
    if (zBtn) zBtn.onclick = () => { ladderStatsHideZeros = !ladderStatsHideZeros; renderContent(); };
    document.querySelectorAll('[data-ld-snap]').forEach(btn => {
      btn.onclick = () => openLadderInspector(ladderInspectChar, btn.dataset.ldSnap, false);
    });
    document.querySelectorAll('[data-ld-item-idx]').forEach(card => {
      card.onclick = () => {
        ladderSelectedItemIdx = Number(card.dataset.ldItemIdx);
        hidePdTip();
        renderContent();
      };
      if (!card.classList.contains('pd-slot')) {
        card.onmouseenter = ev => showPdTip(Number(card.dataset.ldItemIdx), ev);
        card.onmousemove = ev => movePdTip(ev);
        card.onmouseleave = hidePdTip;
      }
    });
  }

  // ---- Instant floating PoE tooltip (with item art) for paper-doll slots ----
  function hidePdTip() {
    const el = document.getElementById('pdTipFloat');
    if (el) el.remove();
  }
  function movePdTip(ev) {
    const el = document.getElementById('pdTipFloat');
    if (!el) return;
    const w = el.offsetWidth, h = el.offsetHeight;
    let x = ev.clientX + 16, y = ev.clientY + 12;
    if (x + w > window.innerWidth - 8) x = Math.max(8, ev.clientX - w - 16);
    if (y + h > window.innerHeight - 8) y = Math.max(8, window.innerHeight - h - 8);
    el.style.left = x + 'px';
    el.style.top = y + 'px';
  }
  function showPdTip(idx, ev) {
    const it = ladderInspectData?.build?.equipment?.[idx];
    if (!it) return;
    hidePdTip();
    const el = document.createElement('div');
    el.id = 'pdTipFloat';
    el.className = 'pd-tt-float';
    el.innerHTML = bsRenderPoeTooltipHtml(it, t().ldSlotNames, ico, icoKindFor, tr, esc);
    document.body.appendChild(el);
    movePdTip(ev);
  }

  function applyStaticLabels() {
    const d = t();
    document.documentElement.lang = lang;
    $('jumpTitle').textContent = tr('Быстрый переход', 'Quick navigation');
    $('pFind').textContent = $('jumpTitle').textContent + ' · Ctrl+K';
    $('pReadOnlyBadge').textContent = d.readOnly;
    $('pLangBtn').title = tr('Переключить на английский', 'Switch to Russian');
    $('pLangBtn').textContent = lang === 'ru' ? 'RU ⇄ EN' : 'EN ⇄ RU';
    if (data?.portal) {
      $('pTitle').textContent = data.portal.title || 'LocalExile';
      document.title = `${data.portal.title || 'LocalExile'} — Balance Studio`;
      const w = $('pWelcome');
      w.textContent = data.portal.welcome || '';
      w.classList.toggle('hidden', !data.portal.welcome);
    }
  }

  async function loadPortal() {
    if (portalLoading) return;
    portalLoading = true;
    $('pContent').innerHTML = `<div class="portal-empty">${esc(t().loading)}</div>`;
    try {
      const r = await fetch('/api/portal/summary?view=header', { cache: 'no-store' });
      if (!r.ok) throw new Error('HTTP ' + r.status);
      data = await r.json();
      invalidateChangesCache();
      portalLoadFailed = false;
      $('pTabs')?.removeAttribute('data-portal-offline');
      applyStaticLabels();
      activeTab = resolvePortalRoute(activeTab);
      syncPortalUrl(true);
      renderTabs();
      renderContent();
    } catch {
      portalLoadFailed = true;
      $('pTabs')?.setAttribute('data-portal-offline', 'true');
      renderTabs();
      renderPortalErrorState();
    } finally {
      portalLoading = false;
    }
  }

  document.addEventListener('keydown', event => {
    if (!(event.ctrlKey || event.metaKey) || event.altKey || event.shiftKey || event.code !== 'KeyK') return;
    event.preventDefault();
    $('pFind').click();
  });

  let portalJumpOpener = null;
  let portalJumpChosen = false;

  function filterTabs() {
    const query = $('jumpQuery').value.trim().toLowerCase().split(/\s+/);
    const list = $('jumpList');
    list.replaceChildren();
    const d = t();
    const ladderOn = data?.counts?.ladderEnabled !== false;
    const alternate = new Map(portalTabs(lang === 'ru' ? 'en' : 'ru'));
    const extraAliases = {
      patchnotes: ' патчноут патчноуты изменения обновления баланс правила patch notes changelog changes updates rules',
      core: ' справочники совместимость ядро билд pob моды варианты references compatibility build check mods variants',
      cosmetics: ' косметика питомцы убежища скины коллекция pets hideouts collection',
      filter: ' фильтр лута лутфильтр строгость правила loot filter strictness',
      labyrinth: ' лабиринт карта маршрут изаро аргус святыни ключи labyrinth lab map izaro argus',
      trees: ' деревья пассивки дерево вневременные самоцветы бездны trees passives timeless abyss jewels seeds',
      dropfeed: ' лента дропа редкий дроп находки события выпадения drop feed drops events finds',
      deaths: ' разбор смертей смерти смерть гибель урон рип death recap deaths death damage rip',
    };
    const targets = portalTabs(lang).map(([id, label]) => [
      id,
      id === 'challenges' && ladderOn ? d.tabChallenges : label,
      (id === 'challenges' && ladderOn
        ? 'достижения челленджи испытания ачивки вехи прогресс achievements challenges milestones progress'
        : alternate.get(id)) + (id === 'cosmetics' ? ' MTX' : '') + (extraAliases[id] || '')
    ]);
    const treesLabel = new Map(portalTabs(lang)).get('trees');
    targets.push(
      ['character', TREE_I18N[lang].character + ' · ' + treesLabel, 'дерево персонажа пассивки восхождение мастерства character passive tree ascendancy masteries'],
      ['atlas', TREE_I18N[lang].atlas + ' · ' + treesLabel, 'дерево атласа атлас карты atlas passive tree maps'],
      ['breach', TREE_I18N[lang].breach + ' · ' + treesLabel, 'дерево брича брич разлом breach genesis foulborn']
    );
    targets.push(
      ['check', CORE_I18N[lang].check, CORE_I18N.ru.check + ' ' + CORE_I18N.en.check + ' pob билд сборка'],
      ['content', CORE_I18N[lang].content, CORE_I18N.ru.content + ' ' + CORE_I18N.en.content + ' готовность механики'],
      ['mods', CORE_I18N[lang].mods, CORE_I18N.ru.mods + ' ' + CORE_I18N.en.mods + ' моды конфликты совместимость mods conflicts']
    );
    if (ladderOn)
      targets.push(['ladder', d.tabLadder + ' · ' + tr('Статистика персонажа', 'Character statistics'),
        'ладдер рейтинг топ персонажи статистика персонажа ladder leaderboard character statistics /bs_stats']);
    const tabLabelMap = new Map(portalTabs(lang));
    for (const sv of portalSubViews.values()) {
      if (sv.visible && !sv.visible()) continue;
      const parentLbl = tabLabelMap.get(sv.tab) || sv.tab;
      targets.push([
        `v14:${sv.tab}/${sv.key}`,
        `${sv.title[lang] || sv.title.ru} · ${parentLbl}`,
        `${sv.title.ru} ${sv.title.en} ${sv.aliases || ''}`
      ]);
    }
    for (const [key, label, alias] of targets) {
      const text = [key, label, alias].join(' ').toLowerCase();
      if (!query.every(word => text.includes(word))) continue;
      const button = document.createElement('button');
      button.className = 'btn';
      button.textContent = label;
      button.onclick = () => {
        portalJumpChosen = true;
        $('studioJump').close();
        if (key.startsWith('v14:')) {
          const [svTab, svKey] = key.slice(4).split('/');
          selectPortalTab(svTab, { subView: svKey, force: true, renew: true });
          window.scrollTo(0, 0);
          return;
        }
        const core = key === 'check' || key === 'content' || key === 'mods';
        const isTree = key === 'character' || key === 'atlas' || key === 'breach';
        const nextTab = core ? 'core' : (isTree ? 'trees' : key);
        if (core && typeof corePanel !== 'undefined' && typeof corePanel.setView === 'function') corePanel.setView(key, true);
        if (isTree) {
          treeRoute = key;
          bsStorage.setSubtab(PORTAL_SUBTABS_KEY, 'trees', key);
          selectPortalTab('trees', { force: true, renew: true });
        } else selectPortalTab(nextTab, { force: true, renew: nextTab === 'trees' });
        if (core) document.querySelector('[data-core="' + key + '"]')?.click();
        if (key === 'check') document.querySelector('.core-panel input')?.focus();
        window.scrollTo(0, 0);
      };
      list.append(button);
    }
    if (!list.childElementCount) list.textContent = tr('Нет совпадений', 'No matches');
    list.scrollTop = 0;
  }
  $('pFind').onclick = () => {
    portalJumpOpener = document.activeElement instanceof HTMLElement ? document.activeElement : $('pFind');
    portalJumpChosen = false;
    $('jumpQuery').value = '';
    filterTabs();
    $('studioJump').showModal();
    $('jumpQuery').focus();
  };
  $('jumpClose').onclick = () => $('studioJump').close();
  $('studioJump').addEventListener('close', () => {
    const back = portalJumpOpener;
    portalJumpOpener = null;
    if (!portalJumpChosen && back && back.isConnected && typeof back.focus === 'function') {
      try { back.focus({ preventScroll: true }); } catch {}
    }
  });
  $('jumpQuery').oninput = filterTabs;
  $('studioJump').onkeydown = event => {
    if (event.key === 'Escape') {
      event.preventDefault();
      $('studioJump').close();
      return;
    }
    const first = $('jumpList').firstElementChild;
    if (event.key === 'Enter' && event.target === $('jumpQuery')) first?.click();
    if (!['ArrowDown', 'ArrowUp'].includes(event.key)) return;
    event.preventDefault();
    const current = $('jumpList').querySelector(':focus');
    if (event.key === 'ArrowDown') (current?.nextElementSibling || first)?.focus();
    else (current?.previousElementSibling || $('jumpList').lastElementChild)?.focus();
  };

  if (typeof bsStorage !== 'undefined' && typeof bsStorage.onSubtabChange === 'function') {
    bsStorage.onSubtabChange(PORTAL_SUBTABS_KEY, name => {
      if (portalHistoryNavigating || name === 'challenges') return;
      if ((name === 'trees' && activeTab === 'trees') || (name === 'core' && activeTab === 'core')) {
        syncPortalUrl(false);
      }
    });
  }

  let lastPortalHistoryKey = '';
  function applyPortalHistoryNavigation(overrideHash) {
    const url = typeof bsStorage !== 'undefined' ? bsStorage.parseUrlRoute(overrideHash) : null;
    if (!url?.hasUrlTab) return;
    const routeKey = `${url.tab}/${url.view}/${url.sub}/${(url.hashRest || []).join('/')}`;
    if (routeKey === lastPortalHistoryKey) return;
    lastPortalHistoryKey = routeKey;
    queueMicrotask(() => { lastPortalHistoryKey = ''; });
    portalHistoryNavigating = true;
    try {
      const next = resolvePortalRoute('patchnotes', overrideHash);
      const nextSub = activePortalSub;
      const isChanges = next === 'patchnotes' && (!nextSub || nextSub === 'rules');
      selectPortalTab(next, { subView: nextSub, skipPersist: false, fromHistory: true, force: !isChanges && (next === 'core' || next === 'trees' || !!nextSub), renew: !isChanges && (next === 'trees' || !!nextSub) });
    } finally {
      portalHistoryNavigating = false;
    }
  }

  window.addEventListener('popstate', e => {
    const stateHash = e.state?.bsHash ?? window.location.hash;
    applyPortalHistoryNavigation(stateHash);
  });

  window.addEventListener('hashchange', () => {
    applyPortalHistoryNavigation(undefined);
  });

  $('pLangBtn').onclick = () => {
    lang = lang === 'ru' ? 'en' : 'ru';
    if (typeof bsStorage !== 'undefined') bsStorage.setLang(lang);
    invalidateChangesCache();
    applyStaticLabels();
    renderTabs();
    if (!data && portalLoadFailed) renderPortalErrorState();
    else renderContent(true);
  };

  function renderPortalV14Rules(body, ctx) {
    const d = PT[ctx.lang] || PT.ru;
    const card = document.createElement('div');
    card.className = 'v14-card bsu-portal-card';
    card.id = 'v1402';
    card.setAttribute('aria-labelledby', 'v1402Title');

    const hdr = document.createElement('div');
    hdr.className = 'bsu-portal-hdr';
    const titleWrap = document.createElement('div');
    const title = document.createElement('h2');
    title.id = 'v1402Title';
    title.setAttribute('tabindex', '-1');
    title.textContent = d.v14Title;

    const metaBar = document.createElement('div');
    metaBar.className = 'v14-tools';
    metaBar.style.marginTop = '6px';
    const mainTag = document.createElement('span');
    mainTag.id = 'v1402Main';
    mainTag.className = 'badge';
    mainTag.textContent = d.v14Main;
    const secondTag = document.createElement('span');
    secondTag.id = 'v1402Second';
    secondTag.className = 'badge';
    secondTag.textContent = d.v14Second;
    const countOut = document.createElement('output');
    countOut.id = 'v1402Count';
    countOut.className = 'badge ok';
    countOut.setAttribute('aria-live', 'polite');
    metaBar.append(mainTag, secondTag, countOut);
    titleWrap.append(title, metaBar);

    const tools = document.createElement('div');
    tools.className = 'v14-tools';
    const searchLbl = document.createElement('label');
    searchLbl.setAttribute('for', 'v1402Query');
    searchLbl.textContent = d.v14SearchLbl;
    const searchInput = document.createElement('input');
    searchInput.id = 'v1402Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;
    searchInput.autocomplete = 'off';
    searchInput.placeholder = d.v14SearchPh;
    const refreshBtn = document.createElement('button');
    refreshBtn.id = 'v1402Refresh';
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.textContent = d.v14Refresh;
    tools.append(searchLbl, searchInput, refreshBtn);

    hdr.append(titleWrap, tools);

    const stateBox = document.createElement('div');
    stateBox.id = 'v1402State';

    card.append(hdr, stateBox);
    body.replaceChildren(card);

    let currentQuery = '';
    let currentPage = 1;
    let reqGen = 0;
    let searchTimer = null;

    if (ctx.signal && typeof ctx.signal.addEventListener === 'function') {
      ctx.signal.addEventListener('abort', () => {
        if (searchTimer !== null) {
          clearTimeout(searchTimer);
          searchTimer = null;
        }
      }, { once: true });
    }

    function paintLoading() {
      const box = document.createElement('div');
      box.className = 'bsu-state-panel';
      box.setAttribute('role', 'status');
      const p = document.createElement('div');
      p.className = 'bsu-state-panel-title';
      p.textContent = d.loading;
      box.append(p);
      stateBox.replaceChildren(box);
    }

    function paintError() {
      const wrap = document.createElement('div');
      wrap.className = 'bsu-state-panel bsu-state-panel--error';
      wrap.setAttribute('role', 'alert');
      const textWrap = document.createElement('div');
      textWrap.className = 'bsu-state-panel-body';
      const msg = document.createElement('div');
      msg.className = 'bsu-state-panel-title';
      msg.textContent = d.loadErr;
      textWrap.append(msg);
      const retryBtn = document.createElement('button');
      retryBtn.id = 'v1402Retry';
      retryBtn.type = 'button';
      retryBtn.className = 'btn-sm';
      retryBtn.textContent = d.loadRetry;
      retryBtn.onclick = () => loadRules(currentPage);
      wrap.append(textWrap, retryBtn);
      stateBox.replaceChildren(wrap);
    }

    function paintRows(payload) {
      const rows = Array.isArray(payload.rows) ? payload.rows : [];
      const total = Number.isInteger(payload.total) && payload.total >= 0 ? payload.total : rows.length;
      const page = Number.isInteger(payload.page) && payload.page >= 1 ? payload.page : 1;
      const totalPages = Math.max(1, Math.ceil(total / 12));
      currentPage = Math.min(page, totalPages);
      countOut.textContent = d.v14Count(total);

      if (rows.length === 0) {
        const panel = document.createElement('div');
        panel.className = 'bsu-state-panel bsu-state-panel--empty';
        panel.setAttribute('role', 'status');
        const inner = document.createElement('div');
        inner.className = 'bsu-state-panel-body';
        const line = document.createElement('div');
        line.id = 'v1402More';
        line.className = 'bsu-state-panel-title';
        line.textContent = currentQuery ? d.v14NoResults : d.v14More;
        inner.append(line);
        panel.append(inner);
        stateBox.replaceChildren(panel);
        return;
      }

      const region = document.createElement('div');
      region.setAttribute('role', 'region');
      region.setAttribute('aria-label', d.v14ResultsLbl);
      region.setAttribute('tabindex', '0');

      const table = document.createElement('table');
      table.className = 'bsu-table';
      const thead = document.createElement('thead');
      const headRow = document.createElement('tr');
      const thRule = document.createElement('th');
      thRule.setAttribute('scope', 'col');
      thRule.textContent = d.v14ThRule;
      const thVal = document.createElement('th');
      thVal.setAttribute('scope', 'col');
      thVal.textContent = d.v14ThValue;
      headRow.append(thRule, thVal);
      thead.append(headRow);

      const tbody = document.createElement('tbody');
      tbody.id = 'v1402Rows';
      for (const row of rows) {
        const trEl = document.createElement('tr');
        const tdTitle = document.createElement('td');
        tdTitle.textContent = String(row?.title ?? '');
        const tdVal = document.createElement('td');
        tdVal.textContent = String(row?.value ?? '');
        trEl.append(tdTitle, tdVal);
        tbody.append(trEl);
      }

      table.append(thead, tbody);
      region.append(table);

      if (totalPages <= 1) {
        stateBox.replaceChildren(region);
        return;
      }

      const pager = document.createElement('div');
      pager.className = 'v14-tools';
      pager.style.marginTop = '10px';
      const prevBtn = document.createElement('button');
      prevBtn.type = 'button';
      prevBtn.className = 'btn-sm';
      prevBtn.textContent = d.v14Prev;
      prevBtn.disabled = currentPage <= 1;
      prevBtn.onclick = () => { if (currentPage > 1) loadRules(currentPage - 1); };

      const pageOut = document.createElement('output');
      pageOut.setAttribute('aria-live', 'polite');
      pageOut.textContent = `${currentPage} / ${totalPages}`;

      const nextBtn = document.createElement('button');
      nextBtn.type = 'button';
      nextBtn.className = 'btn-sm';
      nextBtn.textContent = d.v14Next;
      nextBtn.disabled = currentPage >= totalPages;
      nextBtn.onclick = () => { if (currentPage < totalPages) loadRules(currentPage + 1); };

      pager.append(prevBtn, pageOut, nextBtn);
      stateBox.replaceChildren(region, pager);
    }

    async function loadRules(targetPage) {
      const myGen = ++reqGen;
      const pageNum = Math.max(1, Number(targetPage) || 1);
      const params = new URLSearchParams();
      params.set('lang', ctx.lang === 'en' ? 'en' : 'ru');
      params.set('page', String(pageNum));
      if (currentQuery) params.set('q', currentQuery);

      refreshBtn.disabled = true;
      paintLoading();
      const res = await ctx.request('/api/portal/v14/rules?' + params.toString(), { cache: 'no-store' });
      if (ctx.signal?.aborted || !body.isConnected || myGen !== reqGen) return;
      refreshBtn.disabled = false;
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        paintError();
        return;
      }
      paintRows(res.data);
    }

    searchInput.oninput = () => {
      currentQuery = String(searchInput.value || '').trim().slice(0, 80);
      currentPage = 1;
      if (searchTimer !== null) clearTimeout(searchTimer);
      searchTimer = setTimeout(() => {
        searchTimer = null;
        if (!ctx.signal?.aborted && body.isConnected) loadRules(1);
      }, 150);
    };
    refreshBtn.onclick = () => loadRules(currentPage);

    return loadRules(1);
  }

  registerPortalSubView({
    tab: 'patchnotes',
    key: 'rules',
    title: { ru: PT.ru.v14RulesTab, en: PT.en.v14RulesTab },
    aliases: 'правила изменения состояние rules changes state',
    render: renderPortalV14Rules,
  });

  function renderPortalV14Variants(body, ctx) {
    const d = PT[ctx.lang] || PT.ru;
    const card = document.createElement('div');
    card.className = 'v14-card bsu-portal-card';
    card.id = 'v1430';
    card.setAttribute('aria-labelledby', 'v1430Title');

    const hdr = document.createElement('div');
    hdr.className = 'bsu-portal-hdr';
    const title = document.createElement('h2');
    title.id = 'v1430Title';
    title.setAttribute('tabindex', '-1');
    title.textContent = d.v14VariantsTitle;

    const tools = document.createElement('div');
    tools.className = 'v14-tools';
    const searchLbl = document.createElement('label');
    searchLbl.setAttribute('for', 'v1430PortalQuery');
    searchLbl.textContent = d.v14SearchLbl;
    const searchInput = document.createElement('input');
    searchInput.id = 'v1430PortalQuery';
    searchInput.type = 'search';
    searchInput.maxLength = 80;
    searchInput.autocomplete = 'off';
    searchInput.placeholder = d.v14VariantsSearchPh;
    const refreshBtn = document.createElement('button');
    refreshBtn.id = 'v1430PortalRefresh';
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.textContent = d.v14Refresh;
    tools.append(searchLbl, searchInput, refreshBtn);
    hdr.append(title, tools);

    // Dual separate non-summed counters for Foulborn (e.g. 248/363) and Vestigial (e.g. 426/476).
    const counters = document.createElement('div');
    counters.className = 'bsu-portal-counters';

    const fbBox = document.createElement('div');
    fbBox.className = 'bsu-portal-counter bsu-portal-counter--active';
    const fbLbl = document.createElement('span');
    fbLbl.className = 'bsu-portal-counter-lbl';
    fbLbl.textContent = d.v14VariantsMain;
    const fbVal = document.createElement('span');
    fbVal.id = 'v1430PortalCountFoulborn';
    fbVal.className = 'bsu-portal-counter-val';
    fbVal.textContent = '—';
    fbBox.append(fbLbl, fbVal);

    const vsBox = document.createElement('div');
    vsBox.className = 'bsu-portal-counter';
    const vsLbl = document.createElement('span');
    vsLbl.className = 'bsu-portal-counter-lbl';
    vsLbl.textContent = d.v14VariantsSecond;
    const vsVal = document.createElement('span');
    vsVal.id = 'v1430PortalCountVestigial';
    vsVal.className = 'bsu-portal-counter-val';
    vsVal.textContent = '—';
    vsBox.append(vsLbl, vsVal);
    counters.append(fbBox, vsBox);

    const modeBar = document.createElement('div');
    modeBar.className = 'bs-subtabs';

    const mainBtn = document.createElement('button');
    mainBtn.type = 'button';
    mainBtn.className = 'bs-subtab active';
    mainBtn.id = 'v1430Main';
    mainBtn.setAttribute('aria-pressed', 'true');
    mainBtn.textContent = d.v14VariantsMain;

    const secondBtn = document.createElement('button');
    secondBtn.type = 'button';
    secondBtn.className = 'bs-subtab';
    secondBtn.id = 'v1430Second';
    secondBtn.setAttribute('aria-pressed', 'false');
    secondBtn.textContent = d.v14VariantsSecond;

    modeBar.append(mainBtn, secondBtn);

    const metaBar = document.createElement('div');
    metaBar.className = 'v14-tools';
    const countOut = document.createElement('output');
    countOut.id = 'v1430PortalCount';
    countOut.className = 'badge';
    countOut.setAttribute('aria-live', 'polite');
    const moreSpan = document.createElement('span');
    moreSpan.id = 'v1430More';
    moreSpan.className = 'muted';
    moreSpan.textContent = d.v14VariantsMore;
    metaBar.append(countOut, moreSpan);

    const hintP = document.createElement('p');
    hintP.className = 'muted';
    hintP.style.margin = '0';
    hintP.textContent = d.v14VariantsHint;

    const stateBox = document.createElement('div');
    stateBox.id = 'v1430PortalState';

    card.append(hdr, counters, modeBar, metaBar, hintP, stateBox);
    body.replaceChildren(card);

    let currentKind = 'foulborn';
    let currentQuery = '';
    let currentPage = 1;
    let reqGen = 0;
    let searchTimer = null;
    let localCtrl = null;
    const totalsByKind = { foulborn: null, vestigial: null };
    let peerFetched = false;

    function syncCounterBoxes() {
      fbBox.className = 'bsu-portal-counter' + (currentKind === 'foulborn' ? ' bsu-portal-counter--active' : '');
      vsBox.className = 'bsu-portal-counter' + (currentKind === 'vestigial' ? ' bsu-portal-counter--active' : '');
      if (totalsByKind.foulborn) {
        fbVal.textContent = d.v14VariantsCount(totalsByKind.foulborn.items, totalsByKind.foulborn.rows);
      }
      if (totalsByKind.vestigial) {
        vsVal.textContent = d.v14VariantsCount(totalsByKind.vestigial.items, totalsByKind.vestigial.rows);
      }
    }

    function abortLocal() {
      if (searchTimer !== null) {
        clearTimeout(searchTimer);
        searchTimer = null;
      }
      if (localCtrl) {
        try { localCtrl.abort(); } catch {}
        localCtrl = null;
      }
    }

    if (ctx.signal && typeof ctx.signal.addEventListener === 'function') {
      ctx.signal.addEventListener('abort', abortLocal, { once: true });
    }

    function paintLoading() {
      const box = document.createElement('div');
      box.className = 'bsu-state-panel';
      box.setAttribute('role', 'status');
      const p = document.createElement('div');
      p.className = 'bsu-state-panel-title';
      p.textContent = d.loading;
      box.append(p);
      stateBox.replaceChildren(box);
    }

    function paintError() {
      const wrap = document.createElement('div');
      wrap.className = 'bsu-state-panel bsu-state-panel--error';
      wrap.setAttribute('role', 'alert');
      const textWrap = document.createElement('div');
      textWrap.className = 'bsu-state-panel-body';
      const msg = document.createElement('div');
      msg.className = 'bsu-state-panel-title';
      msg.textContent = d.v14VariantsErr;
      textWrap.append(msg);
      const retryBtn = document.createElement('button');
      retryBtn.id = 'v1430PortalRetry';
      retryBtn.type = 'button';
      retryBtn.className = 'btn-sm';
      retryBtn.textContent = d.loadRetry;
      retryBtn.onclick = () => loadVariants(currentPage);
      wrap.append(textWrap, retryBtn);
      stateBox.replaceChildren(wrap);
    }

    function paintRows(payload) {
      const rows = Array.isArray(payload.rows) ? payload.rows : [];
      const total = Number.isInteger(payload.total) && payload.total >= 0 ? payload.total : rows.length;
      const totalRows = Number.isInteger(payload.totalRows) && payload.totalRows >= 0 ? payload.totalRows : rows.reduce((a, r) => a + (Array.isArray(r.changes) ? r.changes.length : 0), 0);
      const catNames = Number.isInteger(payload.catalogTotalNames) ? payload.catalogTotalNames : total;
      const catRows = Number.isInteger(payload.catalogTotalRows) ? payload.catalogTotalRows : totalRows;
      const totalPages = Math.max(1, Math.ceil(total / 12));
      currentPage = Math.min(Math.max(1, Number(payload.page) || currentPage), totalPages);
      countOut.textContent = d.v14VariantsCounterDetail(total, totalRows);
      if (!currentQuery || Number.isInteger(payload.catalogTotalNames)) {
        totalsByKind[currentKind] = { items: catNames, rows: catRows };
        syncCounterBoxes();
      }

      if (rows.length === 0) {
        const empty = document.createElement('div');
        empty.className = 'bsu-state-panel bsu-state-panel--empty';
        empty.setAttribute('role', 'status');
        const p = document.createElement('div');
        p.className = 'bsu-state-panel-title';
        p.textContent = d.v14NoResults;
        empty.append(p);
        stateBox.replaceChildren(empty);
        return;
      }

      const region = document.createElement('div');
      region.className = 'bsu-portal-variant-list';
      region.setAttribute('role', 'region');
      region.setAttribute('aria-label', d.v14ResultsLbl);
      region.setAttribute('tabindex', '0');

      for (const item of rows) {
        const itemCard = document.createElement('div');
        itemCard.className = 'bsu-portal-variant-card';
        const changes = Array.isArray(item.changes) ? item.changes : [];

        const head = document.createElement('div');
        head.className = 'bsu-portal-variant-head';
        const nm = document.createElement('strong');
        nm.textContent = String(item.name || '');
        const cnt = document.createElement('span');
        cnt.className = 'badge';
        cnt.textContent = d.v14VariantsModCount(changes.length);
        head.append(nm, cnt);
        itemCard.append(head);

        for (const ch of changes) {
          if (currentKind === 'foulborn') {
            const cmp = document.createElement('div');
            cmp.className = 'bsu-portal-compare';

            const colFrom = document.createElement('div');
            colFrom.className = 'bsu-portal-compare-col';
            const lblFrom = document.createElement('span');
            lblFrom.className = 'bsu-portal-compare-lbl';
            lblFrom.textContent = d.v14VariantsMore;
            const txtFrom = document.createElement('span');
            txtFrom.textContent = String(ch?.from ?? '');
            colFrom.append(lblFrom, txtFrom);

            const colTo = document.createElement('div');
            colTo.className = 'bsu-portal-compare-col bsu-portal-compare-col--new';
            const lblTo = document.createElement('span');
            lblTo.className = 'bsu-portal-compare-lbl';
            lblTo.textContent = d.v14VariantsNew;
            const txtTo = document.createElement('span');
            txtTo.textContent = String(ch?.to ?? '');
            colTo.append(lblTo, txtTo);

            cmp.append(colFrom, colTo);
            itemCard.append(cmp);
          } else {
            const colLeg = document.createElement('div');
            colLeg.className = 'bsu-portal-compare-col';
            const lblLeg = document.createElement('span');
            lblLeg.className = 'bsu-portal-compare-lbl';
            lblLeg.textContent = d.v14VariantsLegacy;
            const txtLeg = document.createElement('span');
            txtLeg.textContent = String(ch?.to ?? '');
            colLeg.append(lblLeg, txtLeg);
            itemCard.append(colLeg);
          }
        }
        region.append(itemCard);
      }

      if (totalPages <= 1) {
        stateBox.replaceChildren(region);
        return;
      }

      const pager = document.createElement('div');
      pager.className = 'v14-tools';
      pager.style.marginTop = '10px';
      const prevBtn = document.createElement('button');
      prevBtn.type = 'button';
      prevBtn.className = 'btn-sm';
      prevBtn.textContent = d.v14Prev;
      prevBtn.disabled = currentPage <= 1;
      prevBtn.onclick = () => { if (currentPage > 1) loadVariants(currentPage - 1); };

      const pageOut = document.createElement('output');
      pageOut.setAttribute('aria-live', 'polite');
      pageOut.textContent = `${currentPage} / ${totalPages}`;

      const nextBtn = document.createElement('button');
      nextBtn.type = 'button';
      nextBtn.className = 'btn-sm';
      nextBtn.textContent = d.v14Next;
      nextBtn.disabled = currentPage >= totalPages;
      nextBtn.onclick = () => { if (currentPage < totalPages) loadVariants(currentPage + 1); };

      pager.append(prevBtn, pageOut, nextBtn);
      stateBox.replaceChildren(region, pager);
    }

    async function prefetchPeerCounter() {
      if (peerFetched) return;
      peerFetched = true;
      const peerKind = currentKind === 'foulborn' ? 'vestigial' : 'foulborn';
      const params = new URLSearchParams({ kind: peerKind, lang: ctx.lang === 'en' ? 'en' : 'ru', page: '1' });
      const res = await ctx.request('/api/portal/v14/variants?' + params.toString(), { cache: 'no-store' });
      if (ctx.signal?.aborted || !body.isConnected || !res?.ok || !res.data || res.data.ok === false) return;
      const items = Number(res.data.catalogTotalNames ?? res.data.total ?? 0);
      const rowsCnt = Number(res.data.catalogTotalRows ?? res.data.totalRows ?? 0);
      if (items > 0 || rowsCnt > 0) {
        totalsByKind[peerKind] = { items, rows: rowsCnt };
        syncCounterBoxes();
      }
    }

    async function loadVariants(targetPage) {
      const myGen = ++reqGen;
      abortLocal();
      localCtrl = typeof AbortController !== 'undefined' ? new AbortController() : null;
      const pageNum = Math.max(1, Number(targetPage) || 1);
      const params = new URLSearchParams();
      params.set('kind', currentKind);
      params.set('lang', ctx.lang === 'en' ? 'en' : 'ru');
      params.set('page', String(pageNum));
      if (currentQuery) params.set('q', currentQuery);

      refreshBtn.disabled = true;
      paintLoading();
      prefetchPeerCounter();
      const res = await ctx.request('/api/portal/v14/variants?' + params.toString(), {
        cache: 'no-store',
        signal: localCtrl?.signal,
      });
      if (ctx.signal?.aborted || !body.isConnected || myGen !== reqGen) return;
      refreshBtn.disabled = false;
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        paintError();
        return;
      }
      paintRows(res.data);
    }

    function setKind(next) {
      const norm = next === 'vestigial' ? 'vestigial' : 'foulborn';
      if (currentKind === norm) return;
      currentKind = norm;
      currentPage = 1;
      mainBtn.classList.toggle('active', currentKind === 'foulborn');
      mainBtn.setAttribute('aria-pressed', String(currentKind === 'foulborn'));
      secondBtn.classList.toggle('active', currentKind === 'vestigial');
      secondBtn.setAttribute('aria-pressed', String(currentKind === 'vestigial'));
      loadVariants(1);
    }

    mainBtn.onclick = () => setKind('foulborn');
    secondBtn.onclick = () => setKind('vestigial');
    searchInput.oninput = () => {
      currentQuery = String(searchInput.value || '').trim().slice(0, 80);
      currentPage = 1;
      if (searchTimer !== null) clearTimeout(searchTimer);
      searchTimer = setTimeout(() => {
        searchTimer = null;
        if (!ctx.signal?.aborted && body.isConnected) loadVariants(1);
      }, 150);
    };
    refreshBtn.onclick = () => loadVariants(currentPage);

    return loadVariants(1);
  }

  let portalTreeNodesCache = null;

  function renderPortalV14Seeds(body, ctx) {
    const d = PT[ctx.lang] || PT.ru;
    const card = document.createElement('div');
    card.className = 'v14-card bsu-portal-card';
    card.id = 'v1431';
    card.setAttribute('aria-labelledby', 'v1431Title');

    const title = document.createElement('h2');
    title.id = 'v1431Title';
    title.setAttribute('tabindex', '-1');
    title.textContent = d.v14SeedsTitle;

    // Mandatory "If affected" notice visible BEFORE calculation.
    const noticeP = document.createElement('div');
    noticeP.id = 'v1431PortalNotice';
    noticeP.className = 'bsu-state-panel bsu-state-panel--warn';
    noticeP.setAttribute('role', 'note');
    noticeP.textContent = d.v14SeedsIfAffected;

    const pathP = document.createElement('div');
    pathP.id = 'v1431PortalPathNote';
    pathP.className = 'bsu-state-panel';
    pathP.hidden = true;
    pathP.textContent = d.v14SeedsV11Path;

    const split = document.createElement('div');
    split.className = 'bsu-portal-seeds-split';

    // Left column: Searchable passive tree node picker.
    const pickerPane = document.createElement('div');
    pickerPane.className = 'bsu-portal-node-picker';
    const pickerTitle = document.createElement('strong');
    pickerTitle.textContent = d.v14SeedsPickerTitle;

    const nodeSearchIn = document.createElement('input');
    nodeSearchIn.id = 'v1431PortalNodeSearch';
    nodeSearchIn.type = 'search';
    nodeSearchIn.maxLength = 80;
    nodeSearchIn.autocomplete = 'off';
    nodeSearchIn.placeholder = d.v14SeedsPickerPh;
    nodeSearchIn.setAttribute('aria-label', d.v14SeedsPickerTitle);

    const kindBar = document.createElement('div');
    kindBar.className = 'v14-tools';
    let pickerKind = 'all';
    const kindBtns = [];
    for (const [k, lbl] of [
      ['all', d.v14SeedsKindAll],
      ['keystone', d.v14SeedsKindKeystone],
      ['notable', d.v14SeedsKindNotable],
      ['small', d.v14SeedsKindSmall],
    ]) {
      const b = document.createElement('button');
      b.type = 'button';
      b.className = 'qchip' + (k === 'all' ? ' active' : '');
      b.textContent = lbl;
      b.onclick = () => {
        pickerKind = k;
        for (const [bk, btn] of kindBtns) btn.classList.toggle('active', bk === k);
        paintNodePicker();
      };
      kindBtns.push([k, b]);
      kindBar.append(b);
    }

    const nodeList = document.createElement('div');
    nodeList.id = 'v1431PortalNodeList';
    nodeList.className = 'bsu-portal-node-list';
    const pickerStatus = document.createElement('p');
    pickerStatus.className = 'muted';
    pickerStatus.style.margin = '0';
    pickerStatus.textContent = d.v14SeedsPickerLoading;
    nodeList.append(pickerStatus);

    pickerPane.append(pickerTitle, nodeSearchIn, kindBar, nodeList);

    // Right column: Controls + Result panel.
    const rightCol = document.createElement('div');
    rightCol.className = 'bsu-portal-card';

    const row = document.createElement('div');
    row.className = 'v14-row';

    const verLbl = document.createElement('label');
    verLbl.setAttribute('for', 'v1431PortalVer');
    const mainSpan = document.createElement('span');
    mainSpan.id = 'v1431Main';
    mainSpan.textContent = d.v14SeedsMain;
    const verSel = document.createElement('select');
    verSel.id = 'v1431PortalVer';
    for (const [v, text] of [
      ['7', d.v14SeedsVer7],
      ['8', d.v14SeedsVer8],
      ['9', d.v14SeedsVer9],
      ['10', d.v14SeedsVer10],
      ['11', d.v14SeedsVer11],
    ]) {
      const opt = document.createElement('option');
      opt.value = v;
      opt.textContent = text;
      verSel.append(opt);
    }
    verLbl.append(mainSpan, verSel);

    const seedLbl = document.createElement('label');
    seedLbl.setAttribute('for', 'v1431PortalSeed');
    const secondSpan = document.createElement('span');
    secondSpan.id = 'v1431Second';
    secondSpan.textContent = d.v14SeedsSecond;
    const seedIn = document.createElement('input');
    seedIn.id = 'v1431PortalSeed';
    seedIn.type = 'number';
    seedIn.min = '100';
    seedIn.max = '8000';
    seedIn.step = '1';
    seedIn.value = '100';
    seedLbl.append(secondSpan, seedIn);

    const nodeLbl = document.createElement('label');
    nodeLbl.setAttribute('for', 'v1431PortalNode');
    const nodeSpan = document.createElement('span');
    nodeSpan.textContent = d.v14SeedsMore;
    const nodeIn = document.createElement('input');
    nodeIn.id = 'v1431PortalNode';
    nodeIn.type = 'number';
    nodeIn.min = '1';
    nodeIn.max = '65535';
    nodeIn.step = '1';
    nodeIn.placeholder = d.v14SeedsNodePh;
    nodeLbl.append(nodeSpan, nodeIn);

    row.append(verLbl, seedLbl, nodeLbl);

    const tools = document.createElement('div');
    tools.className = 'v14-tools';
    const calcBtn = document.createElement('button');
    calcBtn.type = 'button';
    calcBtn.className = 'btn-sm primary';
    calcBtn.id = 'v1431PortalCalc';
    calcBtn.textContent = d.v14SeedsCalc;
    const chosenNodeBadge = document.createElement('span');
    chosenNodeBadge.id = 'v1431PortalChosenNode';
    chosenNodeBadge.className = 'badge';
    chosenNodeBadge.hidden = true;
    tools.append(calcBtn, chosenNodeBadge);

    const det = document.createElement('details');
    det.id = 'v1431PortalDet';
    det.open = false;
    const sum = document.createElement('summary');
    sum.id = 'v1431More';
    sum.textContent = d.v14SeedsMore;
    const detHint = document.createElement('p');
    detHint.textContent = d.v14SeedsNodeHint;
    det.append(sum, detHint);

    const resultBox = document.createElement('div');
    resultBox.id = 'v1431PortalResult';
    const idleBox = document.createElement('div');
    idleBox.className = 'bsu-state-panel bsu-state-panel--empty';
    idleBox.textContent = d.v14SeedsIdle;
    resultBox.append(idleBox);

    rightCol.append(row, tools, det, resultBox);
    split.append(pickerPane, rightCol);
    card.append(title, noticeP, pathP, split);
    body.replaceChildren(card);

    let reqGen = 0;
    let localCtrl = null;

    function abortLocal() {
      reqGen++;
      if (localCtrl) {
        try { localCtrl.abort(); } catch {}
        localCtrl = null;
      }
      calcBtn.disabled = false;
    }

    if (ctx.signal && typeof ctx.signal.addEventListener === 'function') {
      ctx.signal.addEventListener('abort', abortLocal, { once: true });
    }

    function paintNodePicker() {
      nodeList.replaceChildren();
      if (!Array.isArray(portalTreeNodesCache) || portalTreeNodesCache.length === 0) {
        const fb = document.createElement('p');
        fb.className = 'muted';
        fb.style.margin = '0';
        fb.textContent = d.v14SeedsPickerFallback;
        nodeList.append(fb);
        return;
      }
      const q = String(nodeSearchIn.value || '').trim().toLowerCase();
      const curId = String(nodeIn.value || '').trim();
      const matched = [];
      for (const n of portalTreeNodesCache) {
        if (pickerKind !== 'all' && n.kind !== pickerKind) continue;
        if (q && !n.search.includes(q)) continue;
        matched.push(n);
        if (matched.length >= 120) break;
      }
      if (matched.length === 0) {
        const emp = document.createElement('p');
        emp.className = 'muted';
        emp.style.margin = '0';
        emp.textContent = d.v14NoResults;
        nodeList.append(emp);
        return;
      }
      for (const n of matched) {
        const item = document.createElement('button');
        item.type = 'button';
        item.className = 'bsu-portal-node-item' + (String(n.id) === curId ? ' is-selected' : '');
        const left = document.createElement('span');
        left.textContent = n.name;
        const right = document.createElement('span');
        right.className = 'muted mono';
        right.textContent = '#' + n.id;
        item.append(left, right);
        item.onclick = () => {
          nodeIn.value = String(n.id);
          chosenNodeBadge.textContent = d.v14SeedsNodeFmt(n.id, n.name);
          chosenNodeBadge.hidden = false;
          abortLocal();
          paintNodePicker();
        };
        nodeList.append(item);
      }
    }

    async function loadTreePickerNodes() {
      if (Array.isArray(portalTreeNodesCache)) {
        paintNodePicker();
        return;
      }
      const res = await ctx.request('/api/trees/graph?tree=character', { cache: 'no-store' });
      if (ctx.signal?.aborted || !body.isConnected) return;
      const rawNodes = Array.isArray(res?.data?.nodes) ? res.data.nodes : [];
      if (rawNodes.length > 0) {
        const parsed = [];
        for (const n of rawNodes) {
          const id = Number(n.graphId ?? n.id ?? 0);
          const name = String(n.name || '').trim();
          if (!Number.isInteger(id) || id < 1 || !name || n.isMastery || n.isJewelSocket || n.isAscendancyStart) continue;
          const kind = n.isKeystone ? 'keystone' : n.isNotable ? 'notable' : 'small';
          parsed.push({ id, name, kind, search: (name + ' ' + id).toLowerCase() });
        }
        const order = { keystone: 0, notable: 1, small: 2 };
        parsed.sort((a, b) => (order[a.kind] - order[b.kind]) || a.name.localeCompare(b.name));
        portalTreeNodesCache = parsed;
      }
      paintNodePicker();
    }

    function paintErr(msg) {
      const wrap = document.createElement('div');
      wrap.className = 'bsu-state-panel bsu-state-panel--error';
      wrap.setAttribute('role', 'alert');
      const p = document.createElement('div');
      p.className = 'bsu-state-panel-title';
      p.textContent = msg;
      wrap.append(p);
      resultBox.replaceChildren(wrap);
    }

    function paintData(payload) {
      const wrap = document.createElement('div');
      const head = document.createElement('div');
      head.className = 'v14-tools';
      head.style.marginBottom = '8px';
      const jw = document.createElement('strong');
      jw.textContent = `${payload.jewelName || ''} · #${payload.seed}`;
      const nd = document.createElement('span');
      nd.textContent = d.v14SeedsNodeFmt(payload.node, payload.nodeName);
      const badge = document.createElement('span');
      badge.className = 'badge warn';
      badge.textContent = d.v14SeedsCondBadge;
      head.append(jw, nd, badge);
      wrap.append(head);

      if (payload.note) {
        const np = document.createElement('p');
        np.className = 'muted';
        np.textContent = String(payload.note);
        wrap.append(np);
      }

      const rows = Array.isArray(payload.rows) ? payload.rows : [];
      if (rows.length === 0) {
        if (!payload.note) {
          const ep = document.createElement('div');
          ep.className = 'bsu-state-panel bsu-state-panel--empty';
          ep.setAttribute('role', 'status');
          ep.textContent = d.v14SeedsEmpty;
          wrap.append(ep);
        }
        resultBox.replaceChildren(wrap);
        return;
      }

      const region = document.createElement('div');
      region.setAttribute('role', 'region');
      region.setAttribute('aria-label', d.v14ResultsLbl);
      region.setAttribute('tabindex', '0');

      for (const r of rows) {
        const sh = document.createElement('div');
        sh.className = 'v14-tools';
        sh.style.margin = '8px 0 6px';
        const nm = document.createElement('strong');
        nm.textContent = String(r.name || '');
        const mb = document.createElement('span');
        mb.className = 'badge' + (r.replaces ? ' warn' : ' ok');
        mb.textContent = r.replaces ? d.v14SeedsReplaces : d.v14SeedsAdds;
        sh.append(nm, mb);
        region.append(sh);

        const tbl = document.createElement('table');
        tbl.className = 'bsu-table';
        const thead = document.createElement('thead');
        const htr = document.createElement('tr');
        const thS = document.createElement('th');
        thS.setAttribute('scope', 'col');
        thS.textContent = d.v14SeedsThStat;
        const thV = document.createElement('th');
        thV.setAttribute('scope', 'col');
        thV.textContent = d.v14SeedsThValue;
        htr.append(thS, thV);
        thead.append(htr);

        const tb = document.createElement('tbody');
        for (const st of Array.isArray(r.stats) ? r.stats : []) {
          const trEl = document.createElement('tr');
          const tdS = document.createElement('td');
          tdS.textContent = String(st?.label ?? '');
          const tdV = document.createElement('td');
          tdV.textContent = String(st?.value ?? '');
          trEl.append(tdS, tdV);
          tb.append(trEl);
        }
        tbl.append(thead, tb);
        region.append(tbl);
      }

      wrap.append(region);
      resultBox.replaceChildren(wrap);
    }

    async function runCalc() {
      const vStr = String(verSel.value || '').trim();
      const sStr = String(seedIn.value || '').trim();
      const nStr = String(nodeIn.value || '').trim();
      const vNum = /^\d+$/.test(vStr) ? Number(vStr) : NaN;
      const sNum = /^\d+$/.test(sStr) ? Number(sStr) : NaN;
      const nNum = /^\d+$/.test(nStr) ? Number(nStr) : NaN;
      if (!Number.isInteger(vNum) || vNum < 7 || vNum > 11
        || !Number.isInteger(sNum) || sNum < 100 || sNum > 8000
        || !Number.isInteger(nNum) || nNum < 1 || nNum > 65535) {
        paintErr(d.v14SeedsErrRange);
        return;
      }

      abortLocal();
      const myGen = reqGen;
      localCtrl = typeof AbortController !== 'undefined' ? new AbortController() : null;
      calcBtn.disabled = true;
      const lp = document.createElement('div');
      lp.className = 'bsu-state-panel';
      lp.textContent = d.loading;
      resultBox.replaceChildren(lp);

      const params = new URLSearchParams();
      params.set('v', String(vNum));
      params.set('seed', String(sNum));
      params.set('node', String(nNum));
      params.set('lang', ctx.lang === 'en' ? 'en' : 'ru');

      const res = await ctx.request('/api/portal/v14/seeds?' + params.toString(), {
        cache: 'no-store',
        signal: localCtrl?.signal,
      });
      if (ctx.signal?.aborted || !body.isConnected || myGen !== reqGen) return;
      calcBtn.disabled = false;

      if (!res || !res.ok || !res.data || res.data.ok === false) {
        const st = Number(res?.status || 0);
        // Never auto-retry on 429 rate limit.
        if (st === 404) paintErr(d.v14SeedsErrNotFound);
        else if (st === 429) paintErr(d.v14SeedsErrRate);
        else if (st === 503) paintErr(d.v14SeedsErrUnavailable);
        else if (st === 422) paintErr(d.v14SeedsErrRange);
        else paintErr(d.loadErr);
        return;
      }
      paintData(res.data);
    }

    nodeSearchIn.oninput = () => paintNodePicker();
    verSel.onchange = () => {
      pathP.hidden = verSel.value !== '11';
      abortLocal();
    };
    seedIn.oninput = () => abortLocal();
    nodeIn.oninput = () => {
      const hit = Array.isArray(portalTreeNodesCache) ? portalTreeNodesCache.find(n => String(n.id) === String(nodeIn.value || '').trim()) : null;
      if (hit) {
        chosenNodeBadge.textContent = d.v14SeedsNodeFmt(hit.id, hit.name);
        chosenNodeBadge.hidden = false;
      } else {
        chosenNodeBadge.hidden = true;
      }
      abortLocal();
      paintNodePicker();
    };
    nodeIn.onkeydown = e => { if (e.key === 'Enter') { e.preventDefault(); runCalc(); } };
    calcBtn.onclick = () => runCalc();

    loadTreePickerNodes();
  }

  function renderPortalV14Economy(body, ctx) {
    const d = PT[ctx.lang] || PT.ru;
    const card = document.createElement('div');
    card.className = 'v14-card bsu-portal-card';
    card.id = 'v1441Portal';
    card.setAttribute('aria-labelledby', 'v1441PortalTitle');

    const hdr = document.createElement('div');
    hdr.className = 'bsu-portal-hdr';
    const titleWrap = document.createElement('div');
    const title = document.createElement('h2');
    title.id = 'v1441PortalTitle';
    title.setAttribute('tabindex', '-1');
    title.textContent = d.v14EconomyTitle;

    const badgesRow = document.createElement('div');
    badgesRow.className = 'bsu-portal-econ-badges';
    badgesRow.style.marginTop = '6px';
    const bHours = document.createElement('span');
    bHours.className = 'badge';
    bHours.textContent = d.v14EconomyBadgeHours;
    const bThresh = document.createElement('span');
    bThresh.className = 'badge';
    bThresh.textContent = d.v14EconomyBadgeThresh;
    badgesRow.append(bHours, bThresh);
    titleWrap.append(title, badgesRow);

    const tools = document.createElement('div');
    tools.className = 'v14-tools';
    const searchLbl = document.createElement('label');
    searchLbl.setAttribute('for', 'v1441PortalQuery');
    searchLbl.textContent = d.v14SearchLbl;
    const searchIn = document.createElement('input');
    searchIn.id = 'v1441PortalQuery';
    searchIn.type = 'search';
    searchIn.maxLength = 80;
    searchIn.placeholder = d.v14EconomySearchPh;
    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.textContent = d.v14Refresh;
    tools.append(searchLbl, searchIn, refreshBtn);

    hdr.append(titleWrap, tools);

    const hint = document.createElement('p');
    hint.className = 'muted';
    hint.style.margin = '0';
    hint.textContent = d.v14EconomyHint;

    const stateBox = document.createElement('div');
    stateBox.id = 'v1441PortalState';

    const region = document.createElement('div');
    region.id = 'v1441PortalRegion';
    region.setAttribute('role', 'region');
    region.setAttribute('aria-label', d.v14EconomyTitle);
    region.setAttribute('tabindex', '0');
    region.hidden = true;
    const table = document.createElement('table');
    table.className = 'bsu-table';
    const thead = document.createElement('thead');
    const htr = document.createElement('tr');
    for (const label of [d.v14EconomyThHour, d.v14EconomyThItem, d.v14EconomyThPicked]) {
      const th = document.createElement('th');
      th.setAttribute('scope', 'col');
      th.textContent = label;
      htr.append(th);
    }
    thead.append(htr);
    const tbody = document.createElement('tbody');
    table.append(thead, tbody);
    region.append(table);

    const pager = document.createElement('div');
    pager.id = 'v1441PortalPager';
    pager.className = 'v14-tools';
    pager.hidden = true;
    const prevBtn = document.createElement('button');
    prevBtn.type = 'button'; prevBtn.className = 'btn-sm'; prevBtn.textContent = d.v14EconomyPrev;
    const pageOut = document.createElement('output');
    pageOut.setAttribute('aria-live', 'polite');
    pageOut.textContent = '1 / 1';
    const nextBtn = document.createElement('button');
    nextBtn.type = 'button'; nextBtn.className = 'btn-sm'; nextBtn.textContent = d.v14EconomyNext;
    pager.append(prevBtn, pageOut, nextBtn);

    card.append(hdr, hint, stateBox, region, pager);
    body.replaceChildren(card);

    let reqGen = 0;
    let curPage = 1;
    let curQuery = '';
    let localCtrl = null;
    let timer = null;

    if (ctx.signal && typeof ctx.signal.addEventListener === 'function') {
      ctx.signal.addEventListener('abort', () => {
        reqGen++;
        if (timer !== null) { clearTimeout(timer); timer = null; }
        if (localCtrl) { try { localCtrl.abort(); } catch {} localCtrl = null; }
      }, { once: true });
    }

    function showPanel(cls, role, msg, sub, withRetry) {
      region.hidden = true;
      pager.hidden = true;
      tbody.replaceChildren();
      stateBox.hidden = false;
      const box = document.createElement('div');
      box.className = cls;
      box.setAttribute('role', role);
      const inner = document.createElement('div');
      inner.className = 'bsu-state-panel-body';
      const ttl = document.createElement('div');
      ttl.className = 'bsu-state-panel-title';
      ttl.textContent = msg;
      inner.append(ttl);
      if (sub) {
        const sb = document.createElement('div');
        sb.className = 'bsu-state-panel-sub';
        sb.textContent = sub;
        inner.append(sb);
      }
      if (withRetry) {
        const rBtn = document.createElement('button');
        rBtn.id = 'v1441PortalRetry';
        rBtn.type = 'button';
        rBtn.className = 'btn-sm';
        rBtn.textContent = d.loadRetry;
        rBtn.onclick = () => loadEconomy(curPage);
        box.append(inner, rBtn);
      } else {
        box.append(inner);
      }
      stateBox.replaceChildren(box);
    }

    async function loadEconomy(page) {
      reqGen++;
      const myGen = reqGen;
      if (localCtrl) { try { localCtrl.abort(); } catch {} localCtrl = null; }
      localCtrl = typeof AbortController !== 'undefined' ? new AbortController() : null;
      showPanel('bsu-state-panel', 'status', d.loading, '', false);

      const params = new URLSearchParams();
      if (curQuery) params.set('q', curQuery);
      params.set('page', String(Math.max(1, page || 1)));

      const res = await ctx.request('/api/portal/v14/economy?' + params.toString(), {
        cache: 'no-store',
        signal: localCtrl?.signal,
      });
      if (ctx.signal?.aborted || !body.isConnected || myGen !== reqGen) return;

      if (!res || !res.ok || !res.data || res.data.ok === false) {
        showPanel('bsu-state-panel bsu-state-panel--warn', 'alert', d.v14EconomyErr, d.v14EconomyErrSub, true);
        return;
      }

      const rows = Array.isArray(res.data.rows) ? res.data.rows.slice(0, 12).map(({ hour, label, picked }) => ({ hour, label, picked })) : [];
      const total = Number(res.data.total || 0);
      curPage = Number(res.data.page || 1);
      const totalPages = Math.max(1, Math.ceil(total / 12));

      if (rows.length === 0) {
        showPanel('bsu-state-panel bsu-state-panel--empty', 'status', d.v14EconomyEmpty, '', false);
        return;
      }

      stateBox.hidden = true;
      stateBox.replaceChildren();
      tbody.replaceChildren();

      for (const r of rows) {
        const tr = document.createElement('tr');
        for (const text of [
          String(r.hour || '').replace('T', ' ').replace(':00:00Z', ':00'),
          String(r.label || ''),
          String(r.picked ?? 0),
        ]) {
          const td = document.createElement('td');
          td.textContent = text;
          tr.append(td);
        }
        tbody.append(tr);
      }

      region.hidden = false;
      pager.hidden = totalPages <= 1;
      pageOut.textContent = `${curPage} / ${totalPages}`;
      prevBtn.disabled = curPage <= 1;
      nextBtn.disabled = curPage >= totalPages;
    }

    prevBtn.onclick = () => { if (curPage > 1) loadEconomy(curPage - 1); };
    nextBtn.onclick = () => loadEconomy(curPage + 1);
    refreshBtn.onclick = () => loadEconomy(curPage);
    searchIn.oninput = () => {
      curQuery = String(searchIn.value || '').trim().slice(0, 80);
      curPage = 1;
      if (timer !== null) clearTimeout(timer);
      timer = setTimeout(() => { timer = null; if (!ctx.signal?.aborted && body.isConnected) loadEconomy(1); }, 150);
    };

    return loadEconomy(1);
  }

  registerPortalSubView({
    tab: 'core',
    key: 'variants',
    title: { ru: PT.ru.v14VariantsTab, en: PT.en.v14VariantsTab },
    aliases: 'уники варианты замена наследие foulborn vestigial unique variants',
    render: renderPortalV14Variants,
  });

  registerPortalSubView({
    tab: 'trees',
    key: 'seeds',
    title: { ru: PT.ru.v14SeedsTab, en: PT.en.v14SeedsTab },
    aliases: 'вневременные самоцветы исторический самоцвет бездна сид timeless abyss seed jewel festering vengeance extinguishing grasp baleful dominion destructive aspiration reclaimed malevolence',
    render: renderPortalV14Seeds,
  });

  registerPortalSubView({
    tab: 'dropfeed',
    key: 'economy',
    title: { ru: PT.ru.v14EconomyTab, en: PT.en.v14EconomyTab },
    aliases: 'находки экономика сводка finds economy hourly',
    visible: () => data?.counts?.economyFlowsEnabled === true,
    render: renderPortalV14Economy,
  });

  try {
    activeTab = resolvePortalRoute(activeTab);
    // Resolve gated finds only after the header tells us if publication is enabled.
    if (activeTab !== 'dropfeed') syncPortalUrl(true);
    applyStaticLabels();
    renderTabs();
  } finally {
    if (typeof bsFinishBoot === 'function') bsFinishBoot();
  }
  loadPortal();
})();
