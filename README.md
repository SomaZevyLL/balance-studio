# Balance Studio v1.4.0

**Waypoint → LocalExile → v0.10.0-beta / Source, main (e7fd7541c+)** · [SomaZevyLL](https://github.com/SomaZevyLL/balance-studio)

**EN** Requires `LocalExile v0.10.0-beta` (`PoE 3.29.3c-d`) or `Source, main` (`e7fd7541c+`, verified on `1d20d43df`; includes `#2549` hooks: `CurrencyMore`, `AreaQuantityRarity`, `TierPicksHook`, `GroundItemViewCellsHook`, `SkillCatalog.CooldownHook`). Older Release `0.9.1-beta` lacks required APIs. If compilation reports missing `SourceRevisionClock` or `DropRoll.Context`, update LocalExile to `0.10.0-beta` or `Source, main`.

**RU** Требуется `LocalExile v0.10.0-beta` (`PoE 3.29.3c-d`) или `Source, main` (`e7fd7541c+`, проверено на `1d20d43df`; включая хуки `#2549`: `CurrencyMore`, `AreaQuantityRarity`, `TierPicksHook`, `GroundItemViewCellsHook`, `SkillCatalog.CooldownHook`). В старом Release `0.9.1-beta` нет нужных API. При ошибках `SourceRevisionClock` или `DropRoll.Context` обновите LocalExile до `0.10.0-beta` или `Source, main`.

## Installation & first launch / Установка и запуск

1. **Waypoint** (recommended / рекомендуется) → Mods → Browse → Balance Studio.
2. **Manual / Вручную** · Alternatively, extract only `balance-studio-1.4.0-manual.zip` into an empty `Mods/Binaries/balance-studio/`. Check for `mod.json` directly inside and scripts in `Server/`. Keep Game and Cosmetics enabled. Do not mix ZIPs.
   Вместо Waypoint распакуйте только `balance-studio-1.4.0-manual.zip` в пустую папку `Mods/Binaries/balance-studio/`. Проверьте `mod.json` в корне и `.cs` в `Server/`. Нужны Game и Cosmetics. Не смешивайте архивы.

**Required / Обязательно** · Stop server → Leagues → Refresh → enable Balance Studio in your league → Save → Start server. Без включения мода в лиге [localhost:7075](http://localhost:7075/) не откроется. The editor requires the mod enabled in your league.

**FAQ** · Passive, Atlas and Breach edits are server-side. Client tooltips stay unchanged. Check [the guest portal](http://localhost:7076/). Правки деревьев действуют на сервере. Текст клиента остаётся прежним, изменения видны на гостевом портале.

## Нейтральный старт

При чистой установке счётчик показывает **0 правок**. Баланс, выпадение предметов, экономика и прогрессия остаются ванильными. Выпадение Awakened-гемов, система идолов, пропуск кампании и автоматические снимки выключены. Ладдер доступен для просмотра. Сохранённые настройки из `data/mods/` имеют приоритет при обновлении.

- [Веб-редактор · localhost:7075](http://localhost:7075/) — выберите механику, включите её и сохраните изменения. **Ctrl+K** открывает поиск по разделам.
- [Гостевой портал · localhost:7076](http://localhost:7076/) — только чтение. Гости видят опубликованные изменения, ладдер и билды без доступа к редактированию.

## Возможности (12 разделов редактора)

- **Баланс (`#balance`).** Гемы и 38 Awakened-гемов (характеристики «Было → Стало», шансы по источникам, веса, исключения), уники и их Foulborn/Vestigial-варианты, а также деревья пассивных навыков (персонаж, Атлас, Breach) и предпросмотр самоцветов Бездны.
- **Бой (`#combat`).** Защита и криты, девять состояний и проклятия, восстановление (Ward/ES/Leech/Recoup), заряды и ярость, флаконы и настойки, навыки и призыв, групповая игра и каталог формул сервера (136 настраиваемых параметров, 33 калькулятора и диагностика ядра).
- **Сложность (`#difficulty`).** Базовые множители монстров, усложнения для игроков, правила по уровням локаций, точечная настройка пиннакл/убер/актовых боссов и масштабирование 26 лиговых механик.
- **Лут (`#loot`).** Сравнение весов с `world.db`, таблицы боссов и Pity, необычные предметы и умный лут, генератор с фиксированным seed, студия фильтров, избранные области и правила карточек гадания.
- **Крафт (`#crafting`).** Правила осквернения Vaal, веса Synthesis, гнёзда и свойства, допуск валют, сферы карт, пулы модов, верстак и классический Harvest, симулятор крафта и сравнение A/B Recombinator.
- **Экономика (`#economy`).** Гамба (Chance, Ancient, Voidborn, Stacked Decks, Valdo's Puzzle Box), биржа Фаустуса (SSF), рецепты торговцев SSF, баланс находок, асинхронная торговля и публикация курсов.
- **Лиги (`#leagues`).** Единый хаб лиг: общие правила карт (модули, Кирак, бури), 36 карточек механик, расчёты 15 лиг, волны Симулякра, баланс Sanctum, Глубоководье (3.29), Наёмники Трартуса и сочетания святилищ.
- **Контент (`#content`).** Система идолов Атласа, Affliction (That Which Was Taken, чармы, вход в Wildwood; приостанавливается при внешнем `afflictionrelics`), Cadiro и Fated-уники, сфера Лабиринта, возвращённые татуировки и Парагон (101–120).
- **QoL (`#qol`).** Акты, ускорение (приостанавливается при внешнем `fastcampaign`) и пропуск кампании, синхронизация прогрессии, лимиты персонажа и золото, QoL (полные стаки, очистка лута, умное опознавание, автоуровни камней) и приоритет вкладок при `Ctrl+Click`.
- **Косметика (`#cosmetics`).** Настройка источников MTX, трекер коллекции и категории автосбора питомцами.
- **Игроки (`#players`).** Ладдер и снимки лиги, экспорт билдов в Path of Building, достижения и этапы, статистика персонажей, лента редкого дропа и разбор смертей (включая личные сводки).
- **Сервер (`#server`).** Права доступа и фаервол команд, настройки портала и подключения, игровой чат, вкладки и инспектор тайника, резервные копии и расписание, история ревизий с откатом, совместимость билдов и модов, консоль и конструктор предметов. Профили лиги доступны в шапке, а патчноут можно скопировать для Discord или скачать в Markdown и HTML.

## Навигация и маршруты

- **Админка (`:7075`, 12 разделов):** `#balance` (`gems`, `uniques`, `trees`), `#combat` (`guard`, `ailments`, `recovery`, `charges`, `flasks`, `skills`, `party`, `formulas`), `#difficulty`, `#loot` (`exciting`, `lootgenerator`, `filter`, `favoured`, `cards`), `#crafting` (`synthesis`, `sockets`, `currency`, `maporbs`, `pools`, `bench`, `simulator`, `recombinator`), `#economy` (`faustus`, `recipes`, `flows`, `trade`, `rates`), `#leagues`, `#content` (`affliction`, `cadiro`, `laborb`, `tattoos`, `paragon`), `#qol` (`acts`, `skip`, `progression`, `limits`, `qol`, `deposit`), `#cosmetics`, `#players` (`builds`, `stats`, `dropfeed`, `deaths`), `#server` (`access`, `stash`, `backups`, `history`, `compatibility`, `tools`).
- **Гостевой портал (`:7076`, 9 вкладок, только чтение):** Изменения (`Правила` / `Патчноут`), Справочники (`Проверка билда` / `Контент` / `Моды` / `Варианты уников`), Деревья (`Персонаж` / `Атлас` / `Breach` / `Самоцветы Бездны`), Лабиринт, Лут-фильтр, Косметика, Ладдер и достижения, Лента дропа (`События` / `Находки за час`), Смерти.
- **Совместимость старых ссылок:** прежние маршруты v1.3 и ранней v1.4 (`#campaign` → `#qol`, `#campaign/*` → `#qol/*`, `#campaign/paragon` и `#qol/paragon` → `#content/paragon`, `#difficulty/guard` → `#combat/guard`, `#gems/skills` → `#combat/skills`, `#difficulty/formulas` → `#combat/formulas`, `#difficulty/party` → `#combat/party`, `#idols/seeds` → `#balance/trees/seeds`, `#idols/tattoos` → `#content/tattoos`, `#uniques/variants` → `#balance/uniques/variants`, `#access/backups` → `#server/backups`, `#gamba/faustus` → `#economy/faustus`, `#core` → `#server/compatibility`, `#console/builder` → `#server/tools/builder` и др.) автоматически открывают соответствующие новые экраны.

## Важно перед удалением / отключением

**При запуске с включённым модом LocalExile автоматически применяет SQL-миграцию** `sql/updates/world/2026_11_18_192952_idol_uniques.sql` **к** `data/world.db`. Она добавляет 41 уникальный идол с признаком `encounter_only`, исключающим их из обычного дропа. Миграция выполняется и при выключенной системе идолов. Удаление папки мода не откатывает эти записи.

1. Остановите сервер и сделайте полную резервную копию `data/`. Для следующих шагов снова запустите сервер с модом.
2. Отключите в редакторе бонусы прогрессии, Парагона и дополнительных очков. Сохраните настройки и проверьте очки затронутых персонажей. Уже выданные предметы и пройденные через Skip Campaign задания могут сохраниться.
3. Пока система идолов доступна, проверьте панель Атласа (строка инвентаря `62`) у каждого персонажа. Перенесите идолы в обычный инвентарь или тайник. Команда `/idols` показывает состояние панели.
4. Проверьте незавершённые выдачи Builder и Challenges. Освободите место в инвентаре и получите ожидающие предметы через `/bs_claim`, награды достижений через `/claim`.
5. Отключите мод во всех лигах, где он подключён, и перезапустите сервер. Проверьте персонажей перед удалением папки. Сохраните резервную копию.

## Команды чата

Доступ зависит от прав игрока и включённых механик.

- `/bs_stats [имя]` — статистика своего персонажа.
- `/bs_fast status`, `/bs_fast_xp 5`, `/bs_fast_speed 50` — состояние и параметры ускоренной кампании.
- `/skipcampaign status` — доступность пропуска кампании.
- `/bs_affliction` — состояние реликвий, шансы и конфликт с внешним модом.
- `/wildwood`, `/wildwood remove` — вступить в Wildwood Primalist или выйти, если команда разрешена.
- `/pet status`, `/pet help` — состояние и настройки автосбора.
- `/synth_reroll` — перебросить имплиситы синтезированного предмета на курсоре.
- `/challenges` — достижения и ожидающие награды.
