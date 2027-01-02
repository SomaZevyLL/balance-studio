using GameServer.Core.Protocol.Instance;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BalanceStudio;

internal sealed record PatchEntry(
    string Label,
    string Before,
    string After,
    string Kind,
    string? Art,
    string Entity,
    string Delta = "",
    string ChangeType = "changed",
    string SubgroupId = "",
    string SubgroupTitle = "",
    string NodeKind = "",
    string Badge = "",
    string SubMeta = "");
internal sealed record PatchSection(string Id, string Title, string Symbol, List<PatchEntry> Entries);
internal sealed record AdminChangeItem(string Tab, string View, string Subtab, string TargetKey, string Title, string Detail, string Kind);

internal sealed class PatchNotes(bool ru, string league, long revision, string webRoot, string questStatus = "requested", CadiroFatedCatalogBridge? cadiro = null)
{
    // Release copy is separate from the live league diff. A stock league stays
    // empty and the guest journal never advertises private operator controls.
    internal static string ReleaseV14(bool russian)
    {
        var text = new StringBuilder("Balance Studio v1.4");
        void Package(string key, string ruText, string enText) =>
            text.AppendLine().Append(key).Append(" — ").Append(russian ? ruText : enText);

        Package("P6.1",
            "Обновили совместимость с ядром LocalExile, проверку прав и подсказки о конфликтах модов.",
            "Updated LocalExile core compatibility, permission checks and mod conflict guidance.");
        Package("P6.2",
            "Обновили админку и добавили восемь тем и три раскладки портала. Теперь можно настроить рюкзак, третье кольцо, награды камнями за задания, внешность, свойства и гнёзда добычи. Улучшили подбор предметов питомцами и автоматическое опознание. Сортировку тайника можно отменить. Исправили расчёт здоровья, счётчики убийств, ошибки Миража и перезагрузку настроек.",
            "Redesigned the editor and added eight themes and three portal layouts. New options cover backpacks, a third ring, quest gem rewards, character appearance, item rolls and sockets on drops. Improved pet pickup and automatic identification. Stash sorting can now be undone. Fixed life calculations, kill counters, Mirage encounters and settings reloads.");
        Package("P6.3 [01, 29, 30, 31, 42]",
            "Добавили подробный разбор смертей для администратора. Журнал показывает, какие предметы скрыл бы фильтр, без их удаления. Можно рассчитать доли валют, оценить торговые предложения и проверить нагрузку сервера.",
            "Added detailed death recaps for administrators. The dry run logs which items a filter would hide without deleting them. Operators can calculate currency shares, price trade listings and monitor server load.");
        Package("P6.4 [02, 08, 26, 32, 33]",
            "Флаконы можно применять автоматически, а экипировку носить без ограничения по уровню. Добавили личный учёт уникальных предметов, оценку валюты при подборе, дополнительную валюту, выпадение карт в актах 8–10, притягивание и объединение добычи.",
            "Flasks can trigger automatically and equipment level requirements can be lifted. Added a personal unique item tracker, currency valuation on pickup, bonus currency, map drops in Acts 8–10, loot attraction and stack merging.");
        Package("P6.5 [10, 19, 20, 24]",
            "Вернули рецепты Жатвы 3.11 и расширили генератор предметов. Теперь можно настраивать выпадение уникальных предметов, пары Foulborn, лимиты аффиксов и самоцветов, бонусы атрибутов и базовые характеристики. Монеты умений можно перебросить без повторного осквернения.",
            "Restored Harvest 3.11 recipes and expanded the Item Builder. You can now adjust unique drops, Foulborn pairs, affix and jewel limits, attribute bonuses and base stats. Skill Coins can be rerolled without applying corruption again.");
        Package("P6.6 [21, 25, 27, 28]",
            "Добавили самоцветы Восхождения, усиленные камни, джекпот, парные редкие предметы и отдельные правила наград для Скверны, Rotting Legion, старых боссов и морских перевозок.",
            "Added Ascendant Jewels, Empowered Gems, jackpots, paired rare items and targeted rewards for Blight, Rotting Legion, legacy bosses and Settlers shipments.");
        Package("P6.7 [12, 15]",
            "Наёмника можно вызвать на дуэль за изгнание. Добавили усиление врагов Стражами и предварительный расчёт рекомбинации по правилам 3.18.",
            "Mercenaries can be challenged to an exile duel. Added Sentinel empowerment and a preview of recombination under the 3.18 rules.");
        Package("P6.8 [34, 35]",
            "Проверка маршрута показывает, куда попадёт предмет и почему. Команды тайника и инвентаря используют те же правила распределения.",
            "The stash preview explains which tab an item will enter and why. Stash and inventory commands follow the same routing rules.");
        Package("P6.9 [38, 40]",
            "Сохраняйте, примеряйте и передавайте косметические образы. Namesmith позволяет настраивать имена предметов и редких монстров.",
            "Save, preview and share cosmetic outfits. Namesmith lets you customize the names of items and rare monsters.");
        Package("P6.10 [05, 06]",
            "Добавили библиотеку спектров и оценку их урона. Гости видят только сводку активных спектров в опубликованном текущем билде. Перед сменой множителей очков деревьев проверяется, хватит ли очков на уже выбранные узлы.",
            "Added a spectre library and damage estimates. Guests see only active spectre summaries on published live builds. Tree point multiplier changes are checked against allocated nodes.");
        Package("P6.11 [43]",
            "Снимки персонажей и тайников вне игры поддерживают сравнение, резервное копирование перед восстановлением и проверку на дублирование предметов.",
            "Offline character and stash snapshots support comparisons, automatic backups before restoration and item duplication checks.");
        Package("P6.12 [36, 44]",
            "Копирование предметов при выдаче из тайника и быстрые правки тестовых персонажей доступны только в изолированной песочнице.",
            "Copying items on withdrawal and quick edits to test characters are restricted to the isolated sandbox.");
        Package("P6.13",
            "Добавили фильтр свойств Headhunter, ограничение размера персонажа, раскрытие карты, радар редких монстров, настройку радиуса подбора золота, автоматическое открытие дверей и сундуков, а также фильтры карт для питомцев. По умолчанию новые настройки редкости по правилам 3.30, бросков свойств, наград за перевозки, перезарядки и боевых эффектов сохраняют обычный баланс.",
            "Added a Headhunter modifier filter, a character size cap, map reveal, rare monster radar, adjustable gold pickup radius, automatic door and chest opening, and map filters for pets. The new settings for 3.30 rarity, roll bias, shipping rewards, cooldowns and combat effects preserve normal gameplay by default.");
        return text.ToString();
    }

    internal static string EnglishLabel(string? text, string fallback) =>
        !string.IsNullOrWhiteSpace(text) && !text.Any(c => c is >= (char)0x400 and <= (char)0x52f)
            ? text : fallback.Any(c => c is >= (char)0x400 and <= (char)0x52f) ? "Challenge" : fallback;

    public string Title => $"{league} · {L("Патчноут", "Patch Notes")} v{revision}";
    public string League => league;
    public long Revision => revision;
    internal string SnapshotId { get; private set; } = "";
    internal DateTimeOffset BuiltAt { get; private set; }
    internal WebEditorServer.CachedJson? PageJson, CopyJson;
    internal string QuestStatus => questStatus;
    public List<PatchSection> Sections { get; } = [];
    public Dictionary<string, string> Icons { get; } = new();
    public string Text => Format(false);
    public string Markdown => Format(true);
    public string Empty => L("Нет отличий от базовых настроек.", "No changes from default settings.");
    string L(string russian, string english) => ru ? russian : english;
    void AddPolishChanges(PolishConfig c, List<AdminChangeItem> items)
    {
        if (c.RarityActive)
            items.Add(new("loot", "loot", "categories", "bsRarity", L("Редкость и тиры добычи", "Rarity and loot tiers"),
                L($"Валюта ×{c.CurrencyEffect:G} · Карты гаданий ×{c.DivinationCardsEffect:G} · Уники ×{c.UniquesEffect:G}",
                  $"Currency ×{c.CurrencyEffect:G} · Divination cards ×{c.DivinationCardsEffect:G} · Uniques ×{c.UniquesEffect:G}"), "new"));
        void Bias(int value, string name)
        {
            if (value != 0) items.Add(new("loot", "exciting", "wellrolled", "bsRollBias", name, $"{value:+0;-0;0}%", "new"));
        }
        Bias(c.UniqueModifierBiasPct, L("Смещение свойств уникальных предметов", "Unique modifier bias"));
        Bias(c.BaseDefenceBiasPct, L("Смещение базовой защиты", "Base defence bias"));
        if (c.VoicesActive)
            items.Add(new("uniques", "uniques", "", "bsVoices", L("Голоса · веса 1 / 3 / 5 / 7", "Voices · weights for 1 / 3 / 5 / 7"),
                $"{c.Voices1} / {c.Voices3} / {c.Voices5} / {c.Voices7}", "new"));
        if (c.ShippingActive)
            items.Add(new("leagues", "leagues", "settlers/calculations", "bsShipping", L("Награды за перевозки", "Shipping rewards"),
                L($"Валюта ×{c.ShippingCurrency:G} · Татуировки ×{c.ShippingTattoos:G} · Снаряжение ×{c.ShippingEquipment:G} · Уники ×{c.ShippingUniques:G}",
                  $"Currency ×{c.ShippingCurrency:G} · Tattoos ×{c.ShippingTattoos:G} · Equipment ×{c.ShippingEquipment:G} · Uniques ×{c.ShippingUniques:G}"), "new"));
        if (c.CooldownsActive)
        {
            var edits = new List<string>();
            void Delay(string label, double value)
            {
                if (value != 1) edits.Add($"{label} ×{value:G}");
            }
            Delay("CoC", c.CastOnCriticalStrike);
            Delay("CoMK", c.CastOnMeleeKill);
            Delay("CWDT", c.CastWhenDamageTaken);
            Delay(L("При оглушении", "Cast when Stunned"), c.CastWhenStunned);
            Delay(L("При потере оберега", "Cast on Ward Break"), c.CastOnWardBreak);
            Delay("Spellslinger", c.Spellslinger);
            Delay("Mark on Hit", c.MarkOnHit);
            Delay("Manaforged Arrows", c.ManaforgedArrows);
            Delay("Intuitive Link", c.IntuitiveLink);
            Delay("Autoexertion", c.Autoexertion);
            Delay("Snipe", c.Snipe);
            Delay(L("Предметы", "Item triggers"), c.ItemTriggers);
            Delay("CWC", c.CwcMultiplier);
            Delay(L("Возмездие", "Retaliation"), c.RetaliationMultiplier);
            items.Add(new("gems", "gems", "skills", "bsCooldowns", L("Перезарядка умений", "Skill cooldowns"),
                string.Join(" · ", edits), "new"));
        }
        string enabled = L("Вкл.", "On");
        void Skill(bool active, string title, string target = "bsSandbox")
        {
            if (active) items.Add(new("gems", "gems", "skills", target, title, enabled, "new"));
        }
        Skill(c.ChainIgnites, L("Цепное распространение поджога", "Chained ignite proliferation"));
        Skill(c.ChainElementalAilments, L("Цепное распространение стихийных состояний", "Chained elemental ailment proliferation"));
        Skill(c.Shotgunning, L("Попадания нескольких снарядов в одну цель", "Projectile shotgunning"));
        Skill(c.FireballReturnExplosion, L("Взрыв при возврате огненного шара", "Fireball return explosion"));
        Skill(c.SentinelOfRadiance, L("Страж сияния", "Sentinel of Radiance"), "bsRestored");
        Skill(c.GolemBuffEffect, L("Эффект усилений големов", "Golem buff effect"), "bsRestored");
        Skill(c.Trickster, L("Прежние свойства Плута", "Restored Trickster passives"), "bsRestored");
        Skill(c.DoubleFoulbornBereksRespite, L("Двойная мутация «Передышки Берека»", "Double Foulborn Berek's Respite"), "bsRestored");
        if (c.UnlockCurrencyOrbEffects)
            items.Add(new("cosmetics", "cosmetics", "collection", "bsOrbEffects",
                L("Эффекты зарядов валютных сфер", "Currency orb charge effects"), enabled, "new"));
    }
    static readonly JsonSerializerOptions Options = new() { IgnoreReadOnlyProperties = true };

    internal object BuildAdminChanges(BalanceSnapshot s, AccessConfig access, GemCatalogBridge? gems = null,
        UniqueCatalogBridge? uniques = null, LootCatalogBridge? loot = null, IdolCatalogBridge? idols = null)
    {
        var items = new List<AdminChangeItem>();
        BuildInternal(s, access, gems, uniques, loot, idols, items);

        string TabTitle(string tab) => tab switch
        {
            "gems" => L("Гемы", "Gems"),
            "uniques" => L("Уники", "Uniques"),
            "idols" => L("Восстановленный контент", "Restored Content"),
            "loot" => L("Лут", "Loot"),
            "gamba" => L("Гамба", "Gamba"),
            "trees" => L("Деревья пассивных умений", "Passive trees"),
            "cosmetics" => L("Косметика и питомцы", "Cosmetics & Pets"),
            "crafting" => L("Крафт и пулы", "Crafting & Pools"),
            "leagues" => L("Лиговые механики", "League Mechanics"),
            "difficulty" => L("Сложность", "Difficulty"),
            "campaign" => L("QoL и кампания", "QoL & Campaign"),
            "challenges" => L("Ладдер и достижения", "Ladder & Achievements"),
            "access" => L("Доступ и сервер", "Access & Server"),
            _ => tab,
        };

        string[] tabOrder = ["gems", "uniques", "idols", "loot", "gamba", "trees", "cosmetics", "crafting", "leagues", "difficulty", "campaign", "challenges", "access"];
        var tabCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        var groups = new List<object>();

        foreach (string tab in tabOrder)
        {
            var matched = items.Where(i => i.Tab == tab).ToList();
            if (matched.Count == 0) continue;
            tabCounts[tab] = matched.Count;
            groups.Add(new
            {
                Tab = tab,
                TabLabel = TabTitle(tab),
                Count = matched.Count,
                Items = matched,
            });
        }

        return new
        {
            TotalCount = items.Count,
            TabCounts = tabCounts,
            Groups = groups,
        };
    }

    // Include public settings only. Never serialize access, telemetry, command history or hidden accounts.
    internal void Build(BalanceSnapshot s, AccessConfig access, GemCatalogBridge? gems = null,
        UniqueCatalogBridge? uniques = null, LootCatalogBridge? loot = null, IdolCatalogBridge? idols = null) =>
        BuildInternal(s, access, gems, uniques, loot, idols, null);

    void BuildInternal(BalanceSnapshot s, AccessConfig access, GemCatalogBridge? gems,
        UniqueCatalogBridge? uniques, LootCatalogBridge? loot, IdolCatalogBridge? idols, List<AdminChangeItem>? adminItems)
    {
        SnapshotId = Guid.NewGuid().ToString("N");
        BuiltAt = DateTimeOffset.UtcNow;
        PageJson = CopyJson = null;
        Sections.Clear();
        Icons.Clear();
        void AddAdmin(string tab, string view, string subtab, string targetKey, string title, string detail, string kind)
            => adminItems?.Add(new(tab, view, subtab, targetKey, title, detail, kind));

        void Group(string id, string name, string symbol) => Sections.Add(new(id, name, symbol, []));
        Group("gems", L("Изменения камней умений", "Skill Gem Changes"), "◆");
        var gemSection = Sections[^1];
        var uniqueSection = new PatchSection("uniques", L("Уникальные предметы", "Unique Items"), "♜", []);
        foreach (var (key, value) in s.GemsByEffectId.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            int gemBeforeCount = gemSection.Entries.Count;
            var g = gems?.ByEffectId(key);
            var name = g?.Name ?? Words(key);
            var art = g == null ? null : IconCatalog.NormalizeArt(IconCatalog.ForGem(g.Name, g.BaseItemId));
            string gemBadge = g is null ? "" : g.IsAwakened ? L("Пробуждённый", "Awakened")
                : g.IsExceptional ? L("Особый", "Exceptional")
                : g.IsSupport ? L("Поддержка", "Support")
                : g.IsTransfigured ? L("Преображённый", "Transfigured")
                : L("Умение", "Skill");

            var coarse = value with
            {
                StatOverrides = new(),
                RemovedStats = [],
                QualityOverrides = new(),
                RemovedQualityStats = [],
                CostMultiplierPct = null,
                CooldownMs = null,
                CastTimeMs = null,
            };
            Compare(new GemOverride(), coarse, name, art);
            // Attach gem badge to entries emitted by Compare
            for (int idx = gemBeforeCount; idx < gemSection.Entries.Count; idx++)
            {
                var curEntry = gemSection.Entries[idx];
                if (string.IsNullOrEmpty(curEntry.Badge) && gemBadge.Length > 0)
                    gemSection.Entries[idx] = curEntry with { Badge = gemBadge };
            }

            int inspectLvl = g is not null ? (g.MaxLevel >= 20 ? 20 : g.MaxLevel) : 20;
            if (value.CostMultiplierPct is int cm)
            {
                int? stockCm = g is not null ? gems!.SupportCostMultiplier(g.EffectRow, inspectLvl) : null;
                string beforeCm = stockCm is int bcm ? $"{bcm}%" : L("Ваниль", "Vanilla");
                string kindCm = stockCm is int bcm2 ? (cm < bcm2 ? "buff" : cm > bcm2 ? "nerf" : "neutral") : "neutral";
                string deltaCm = stockCm is int bcm3 && bcm3 != cm ? $"{(cm - bcm3 > 0 ? "+" : "")}{cm - bcm3}%" : "";
                gemSection.Entries.Add(new(L("Множитель маны поддержки", "Support cost multiplier"),
                    beforeCm, $"{cm}%", kindCm, art, name, deltaCm, "changed", "", "", "", gemBadge));
            }
            if (value.CooldownMs is int cd)
            {
                int stockCd = 0;
                if (g is not null)
                {
                    stockCd = GemBalanceHooks.RunWithoutOverrides(() => Program.Skills.CooldownMs(g.EffectRow, inspectLvl));
                    if (stockCd <= 0 && gems!.SecondaryEffectRow(g.EffectRow) is int secRow)
                        stockCd = GemBalanceHooks.RunWithoutOverrides(() => Program.Skills.CooldownMs(secRow, inspectLvl));
                }
                string beforeCd = stockCd > 0 ? $"{stockCd}{L(" мс", " ms")}" : L("Ваниль", "Vanilla");
                string kindCd = stockCd > 0 ? (cd < stockCd ? "buff" : cd > stockCd ? "nerf" : "neutral") : "neutral";
                string deltaCd = stockCd > 0 && stockCd != cd ? $"{(cd - stockCd > 0 ? "+" : "")}{cd - stockCd}{L(" мс", " ms")}" : "";
                gemSection.Entries.Add(new(L("Базовый кулдаун", "Base cooldown"),
                    beforeCd, $"{cd}{L(" мс", " ms")}", kindCd, art, name, deltaCd, "changed", "", "", "", gemBadge));
            }
            if (value.CastTimeMs is int ct)
            {
                int stockCt = g is not null ? Program.Skills.CastTimeMs(g.EffectRow) : 0;
                string beforeCt = stockCt > 0 ? $"{stockCt}{L(" мс", " ms")}" : L("Ваниль", "Vanilla");
                string kindCt = stockCt > 0 ? (ct < stockCt ? "buff" : ct > stockCt ? "nerf" : "neutral") : "neutral";
                string deltaCt = stockCt > 0 && stockCt != ct ? $"{(ct - stockCt > 0 ? "+" : "")}{ct - stockCt}{L(" мс", " ms")}" : "";
                gemSection.Entries.Add(new(L("Базовое время сотворения", "Base cast time"),
                    beforeCt, $"{ct}{L(" мс", " ms")}", kindCt, art, name, deltaCt, "changed", "", "", "", gemBadge));
            }

            var stockStats = g is not null && (value.StatOverrides.Count > 0 || value.RemovedStats.Count > 0)
                ? gems!.ReadBaseStats(g.EffectRow, inspectLvl)
                : null;

            if (value.StatOverrides.Count > 0)
            {
                foreach (var (id, amount) in value.StatOverrides.OrderBy(x => x.Key, StringComparer.Ordinal))
                {
                    var stat = g != null && GemBalanceHooks.ResolveStatKey(id) is uint k ? Program.Stats.Name(k) ?? id : id;
                    int bv = 0;
                    bool hasBefore = stockStats is not null && stockStats.TryGetValue(stat, out bv);
                    string labelTxt = StatTextCatalog.Label(stat, ru);
                    string beforeTxt = hasBefore ? StatTextCatalog.FormatValue(stat, bv, ru) : "—";
                    string afterTxt = StatTextCatalog.FormatValue(stat, amount, ru);
                    if (hasBefore && bv == amount) continue;
                    string statKind = StatTextCatalog.ClassifyStatDelta(stat, hasBefore ? bv : null, amount);
                    string statDelta = hasBefore ? StatTextCatalog.FormatDelta(stat, bv, amount, ru) : "";
                    gemSection.Entries.Add(new(
                        labelTxt,
                        beforeTxt,
                        afterTxt,
                        statKind,
                        art,
                        name,
                        statDelta,
                        hasBefore ? "changed" : "added",
                        "",
                        "",
                        "",
                        gemBadge));
                }
            }

            if (value.RemovedStats is { Count: > 0 })
            {
                foreach (string id in value.RemovedStats.OrderBy(x => x, StringComparer.Ordinal))
                {
                    var stat = g != null && GemBalanceHooks.ResolveStatKey(id) is uint k ? Program.Stats.Name(k) ?? id : id;
                    int bv = 0;
                    bool hasBefore = stockStats is not null && stockStats.TryGetValue(stat, out bv);
                    string labelTxt = StatTextCatalog.Label(stat, ru);
                    string beforeTxt = hasBefore ? StatTextCatalog.FormatValue(stat, bv, ru) : L("База", "Native");
                    string statKind = hasBefore ? StatTextCatalog.ClassifyStatDelta(stat, bv, 0) : "neutral";
                    gemSection.Entries.Add(new(
                        labelTxt,
                        beforeTxt,
                        L("Удалено", "Removed"),
                        statKind,
                        art,
                        name,
                        "",
                        "removed",
                        "",
                        "",
                        "",
                        gemBadge));
                }
            }

            if (value.RemovedQualityStats is { Count: > 0 } || value.QualityOverrides is { Count: > 0 })
            {
                var nativeQ = g is not null ? gems!.QualityStatsFor(g.EffectRow) : [];
                var nativeById = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var q in nativeQ) nativeById[q.StatId] = q.Permille;
                double qFactor = Math.Max(0.0, (100.0 + value.QualityEffectPct) / 100.0);

                if (value.RemovedQualityStats is { Count: > 0 })
                {
                    foreach (string id in value.RemovedQualityStats.OrderBy(x => x, StringComparer.Ordinal))
                    {
                        var stat = g != null && GemBalanceHooks.ResolveStatKey(id) is uint k ? Program.Stats.Name(k) ?? id : id;
                        bool hasNative = nativeById.TryGetValue(stat, out int nativePermille);
                        int b20 = hasNative ? nativePermille * 20 / 1000 : 0;
                        string beforeTxt = hasNative
                            ? (b20 != 0 ? StatTextCatalog.FormatValue(stat, b20, ru) : $"{StatTextCatalog.FormatDoubleValue(stat, nativePermille / 1000.0, ru)}/1%")
                            : L("Качество", "Quality");
                        string qKind = hasNative ? StatTextCatalog.ClassifyStatDelta(stat, b20, 0) : "neutral";
                        gemSection.Entries.Add(new(
                            StatTextCatalog.Label(stat, ru) + L(" (качество 20%)", " (20% quality)"),
                            beforeTxt,
                            L("Удалено", "Removed"),
                            qKind,
                            art,
                            name,
                            "",
                            "removed",
                            "",
                            "",
                            "",
                            gemBadge));
                    }
                }

                if (value.QualityOverrides is { Count: > 0 })
                {
                    foreach (var (id, customPermille) in value.QualityOverrides.OrderBy(x => x.Key, StringComparer.Ordinal))
                    {
                        var stat = g != null && GemBalanceHooks.ResolveStatKey(id) is uint k ? Program.Stats.Name(k) ?? id : id;
                        bool hasNative = nativeById.TryGetValue(stat, out int nativePermille);
                        int b20 = hasNative ? nativePermille * 20 / 1000 : 0;
                        int a20 = (int)Math.Truncate(customPermille * 20.0 * qFactor / 1000.0);
                        double per1After = Math.Round(customPermille * qFactor / 1000.0, 3);
                        string labelTxt = StatTextCatalog.Label(stat, ru) + L(" (качество 20%)", " (20% quality)");
                        string beforeTxt = hasNative
                            ? (b20 != 0 ? StatTextCatalog.FormatValue(stat, b20, ru) : $"{StatTextCatalog.FormatDoubleValue(stat, nativePermille / 1000.0, ru)}/1%")
                            : "—";
                        string afterTxt = a20 != 0
                            ? StatTextCatalog.FormatValue(stat, a20, ru)
                            : $"{StatTextCatalog.FormatDoubleValue(stat, per1After, ru)}/1%";
                        string qKind = StatTextCatalog.ClassifyStatDelta(stat, hasNative ? b20 : null, a20 != 0 ? a20 : customPermille);
                        string qDelta = hasNative && b20 != a20 ? StatTextCatalog.FormatDelta(stat, b20, a20, ru) : "";
                        gemSection.Entries.Add(new(
                            labelTxt,
                            beforeTxt,
                            afterTxt,
                            qKind,
                            art,
                            name,
                            qDelta,
                            hasNative ? "changed" : "added",
                            "",
                            "",
                            "",
                            gemBadge));
                    }
                }
            }
            if (adminItems is not null)
            {
                var added = gemSection.Entries.Skip(gemBeforeCount).ToList();
                string detail = added.Count > 0
                    ? string.Join("; ", added.Take(3).Select(e => $"{e.Label}: {(e.Before == "—" ? "" : e.Before + " → ")}{e.After}"))
                    : L("Переопределение камня", "Gem override");
                string gKind = added.Any(e => e.Kind == "buff") && !added.Any(e => e.Kind == "nerf") ? "buff"
                    : added.Any(e => e.Kind == "nerf") && !added.Any(e => e.Kind == "buff") ? "nerf"
                    : added.FirstOrDefault()?.Kind ?? "neutral";
                AddAdmin("gems", "gems", "", key, name, detail, gKind);
            }
        }
        Sections.Add(uniqueSection);
        foreach (var (key, value) in s.UniquesByKey.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            int uBeforeCount = uniqueSection.Entries.Count;
            var u = uniques?.ByKey(key);
            var name = u?.Name ?? Words(key.Split('|')[0]);
            var art = u == null ? null : IconCatalog.NormalizeArt(IconCatalog.ForUnique(name, u.BaseTypeId, u.BaseName));
            if (value.RequiredLevel is int level)
                Walk(JsonSerializer.SerializeToElement(u?.DefaultRequiredLevel), JsonSerializer.SerializeToElement(level),
                    Caption("RequiredLevel"), "RequiredLevel", art, name);
            Mods(u?.StockImplicits ?? [], value.DisabledImplicits, value.ImplicitRanges, value.AddedImplicits, true);
            Mods(u?.StockExplicits ?? [], value.DisabledExplicits, value.ExplicitRanges, value.AddedExplicits, false);
            if (adminItems is not null)
            {
                var added = uniqueSection.Entries.Skip(uBeforeCount).ToList();
                string detail = added.Count > 0
                    ? string.Join("; ", added.Take(2).Select(e => $"{e.Label}: {(e.Before == "—" ? "" : e.Before + " → ")}{e.After}"))
                    : L("Изменён предмет", "Unique modified");
                string uKind = added.Any(e => e.Kind == "buff") && !added.Any(e => e.Kind == "nerf") ? "buff"
                    : added.Any(e => e.Kind == "nerf") && !added.Any(e => e.Kind == "buff") ? "nerf"
                    : added.FirstOrDefault()?.Kind ?? "neutral";
                AddAdmin("uniques", "uniques", "", key, name, detail, uKind);
            }

            void Mods(IReadOnlyList<UniqueModLine> lines, List<int> disabled, List<UniqueModRangeOverride> ranges,
                List<UniqueAddedMod> added, bool implicitMod)
            {
                var type = implicitMod ? L("Собственное свойство", "Implicit") : L("Явное свойство", "Explicit");
                foreach (var mod in added)
                    uniqueSection.Entries.Add(new(implicitMod ? L("Добавлено собственное свойство", "Added implicit") :
                        L("Добавлено свойство", "Added mod"), "—", Describe(mod.ModId, mod.Ranges), "new", art, name));
                foreach (int index in disabled)
                {
                    var line = lines.FirstOrDefault(x => x.Index == index);
                    uniqueSection.Entries.Add(new(type, line == null ? L("Свойство", "Modifier") : Describe(line.ModId, []),
                        L("Удалено", "Removed"), "neutral", art, name));
                }
                foreach (var set in ranges.GroupBy(x => x.ModIndex).Where(x => !disabled.Contains(x.Key)))
                {
                    var line = lines.FirstOrDefault(x => x.Index == set.Key);
                    var changes = set.ToList();
                    if (!implicitMod && line is not null && changes.All(c =>
                        line.Stats.FirstOrDefault(x => x.StatIndex == c.Stat) is { } st
                        && UniqueBalancePresets.TryDescribeStat(st.StatId, out _)))
                    {
                        static string StatDeltaKind(int defMin, int defMax, int curMin, int curMax, bool lowerIsBetter)
                        {
                            if (curMin == defMin && curMax == defMax) return "neutral";
                            bool onlyUp = curMin >= defMin && curMax >= defMax;
                            bool onlyDown = curMin <= defMin && curMax <= defMax;
                            if (!onlyUp && !onlyDown) return "neutral";
                            return lowerIsBetter ? (onlyDown ? "buff" : "nerf") : (onlyUp ? "buff" : "nerf");
                        }

                        var pairedStats = new HashSet<int>();
                        foreach (var minChange in changes)
                        {
                            var minStat = line.Stats.FirstOrDefault(x => x.StatIndex == minChange.Stat);
                            if (minStat is null || !UniqueBalancePresets.TryDescribeAddedDamagePair(minStat.StatId, out var pairLabels))
                                continue;
                            string maxStatId = minStat.StatId.Replace("_minimum_added_", "_maximum_added_", StringComparison.Ordinal);
                            var maxStat = line.Stats.FirstOrDefault(x => x.StatId == maxStatId);
                            var maxChange = maxStat is null ? null : changes.FirstOrDefault(c => c.Stat == maxStat.StatIndex);
                            if (maxStat is null || maxChange is null)
                                continue;
                            pairedStats.Add(minStat.StatIndex);
                            pairedStats.Add(maxStat.StatIndex);
                            if (minChange.Min == minStat.DefaultMin && minChange.Max == minStat.DefaultMax
                                && maxChange.Min == maxStat.DefaultMin && maxChange.Max == maxStat.DefaultMax)
                                continue;
                            var emptyLabel = new UniqueBalancePresets.StatLabel("", "", false);
                            string beforeDmg = $"{UniqueBalancePresets.FormatStatRange(minStat.DefaultMin, minStat.DefaultMax, emptyLabel, ru)}–{UniqueBalancePresets.FormatStatRange(maxStat.DefaultMin, maxStat.DefaultMax, emptyLabel, ru)}";
                            string afterDmg = $"{UniqueBalancePresets.FormatStatRange(minChange.Min, minChange.Max, emptyLabel, ru)}–{UniqueBalancePresets.FormatStatRange(maxChange.Min, maxChange.Max, emptyLabel, ru)}";
                            string kMin = StatDeltaKind(minStat.DefaultMin, minStat.DefaultMax, minChange.Min, minChange.Max, false);
                            string kMax = StatDeltaKind(maxStat.DefaultMin, maxStat.DefaultMax, maxChange.Min, maxChange.Max, false);
                            string pairKind = kMin == kMax ? kMin : "neutral";
                            uniqueSection.Entries.Add(new(L(pairLabels.Ru, pairLabels.En), beforeDmg, afterDmg, pairKind, art, name));
                        }
                        foreach (var change in changes)
                        {
                            if (pairedStats.Contains(change.Stat)) continue;
                            var stat = line.Stats.FirstOrDefault(x => x.StatIndex == change.Stat);
                            if (stat is null || !UniqueBalancePresets.TryDescribeStat(stat.StatId, out var labels))
                                continue;
                            if (change.Min == stat.DefaultMin && change.Max == stat.DefaultMax)
                                continue;
                            string kind = StatDeltaKind(stat.DefaultMin, stat.DefaultMax, change.Min, change.Max, labels.LowerIsBetter);
                            uniqueSection.Entries.Add(new(L(labels.Ru, labels.En),
                                UniqueBalancePresets.FormatStatRange(stat.DefaultMin, stat.DefaultMax, labels, ru),
                                UniqueBalancePresets.FormatStatRange(change.Min, change.Max, labels, ru), kind, art, name));
                        }
                        continue;
                    }
                    string before = line == null ? "—" : Describe(line.ModId, []);
                    string after = Describe(line?.ModId ?? "", set.Select(x => new UniqueStatRange(x.Stat, x.Min, x.Max)).ToList());
                    if (before != after) uniqueSection.Entries.Add(new(type, before, after, "neutral", art, name));
                }
            }
        }

        string Describe(string id, List<UniqueStatRange> ranges)
        {
            var mod = uniques?.ModById(id);
            var stats = mod?.Stats;
            string? attr = (stats?.Count == 1 ? stats[0].StatId : mod == null ? id : "") switch
            {
                "additional_strength" => L("к силе", "to Strength"),
                "additional_dexterity" => L("к ловкости", "to Dexterity"),
                "additional_intelligence" => L("к интеллекту", "to Intelligence"),
                "base_maximum_life" => L("к максимуму здоровья", "to maximum Life"),
                "base_maximum_mana" => L("к максимуму маны", "to maximum Mana"),
                _ => null
            };
            if (mod == null && id.StartsWith("StrengthUnique", StringComparison.Ordinal)) attr = L("к силе", "to Strength");
            if (attr != null && (ranges.Count > 0 || stats?.Count == 1))
            {
                int min = ranges.FirstOrDefault()?.Min ?? stats![0].DefaultMin;
                int max = ranges.FirstOrDefault()?.Max ?? stats![0].DefaultMax;
                return (min >= 0 ? "+" : "") + Range(min, max) + " " + attr;
            }
            if (uniques != null && id.Length > 0)
            {
                var text = uniques.FormatModWithRanges(id, ranges);
                if (!string.IsNullOrWhiteSpace(text) && !text.Contains(id) && !text.Contains('_'))
                    return Regex.Replace(text, @"(?<=\d)[-…](?=\d)", "–");
            }
            if (stats?.Count > 0)
                return string.Join(", ", stats.Select(x => {
                    var r = ranges.FirstOrDefault(v => v.Stat == x.StatIndex);
                    return Stat(x.StatId) + " " + Range(r?.Min ?? x.DefaultMin, r?.Max ?? x.DefaultMax);
                }));
            return ranges.Count == 0 ? L("Особое свойство", "Special modifier") :
                string.Join(", ", ranges.Select(r => Range(r.Min, r.Max)));
        }
        Group("awakened", L("Пробуждённые камни", "Awakened Gems"), "✦");
        Compare(new AwakenedDropConfig(), s.Awakened);
        Group("idols", L("Восстановленный контент · Идолы", "Restored Content · Idols"), "◈");
        if (s.Idols.Enabled) Compare(new IdolBalanceConfig(), s.Idols with { ModsById = new() });
        foreach (var (id, mod) in s.Idols.ModsById.Where(_ => s.Idols.Enabled).OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            var source = idols?.ById(id);
            var name = source?.DefaultDescription ?? Words(id);
            int beforeCount = Sections[^1].Entries.Count;
            if (mod.Disabled) Compare(true, false, name);
            foreach (var range in mod.Ranges)
            {
                var stat = source?.Stats.FirstOrDefault(x => x.StatIndex == range.Stat);
                Compare(stat == null ? "—" : Range(stat.DefaultMin, stat.DefaultMax), Range(range.Min, range.Max),
                    $"{name} · {Stat(stat?.StatId ?? "")}");
            }
            if (adminItems is not null && Sections[^1].Entries.Count > beforeCount)
            {
                var first = Sections[^1].Entries[beforeCount];
                AddAdmin("idols", "idols", "mods", id, name,
                    $"{(first.Before == "—" ? "" : first.Before + " → ")}{first.After}", first.Kind);
            }
        }
        Group("affliction", L("Восстановленный контент · Реликвии Affliction", "Restored Content · Affliction Relics"), "❖");
        bool paused = adminItems is null && s.Affliction.Enabled && AfflictionEngine.External;
        if (paused)
            Sections[^1].Entries.Add(new("afflictionrelics", "—",
                L("Встроенный модуль приостановлен", "Built-in module paused"), "neutral", null, ""));
        else if (s.Affliction.Enabled) Compare(new AfflictionConfig(), s.Affliction);
        if (!paused && s.Affliction is { Enabled: true } aff)
        {
            string mode = aff.ForestTrials && aff.EnableCharms
                ? L("8 очков сразу · испытания за чармы", "8 points immediately · charm trials")
                : L("8 очков сразу", "8 points immediately");
            string mentorState = aff.Huntress ? L("наставники в лесу", "forest mentors") : L("без наставников", "no mentors");
            if (aff.WildwoodCommand) mentorState += " · /wildwood";
            if (aff.EnablePrimalist)
            {
                string src = aff.Huntress ? L("Первобытная Охотница", "Primal Huntress") : L("Без наставника", "No mentor");
                if (aff.WildwoodCommand) src += " · /wildwood";
                Sections[^1].Entries.Add(new("Wildwood Primalist", "—", $"{src} · {mode}", "new", null, ""));
            }
            if (aff.EnableWarden)
            {
                string detail = aff.FixOathOfTheMajiBootsSpeed
                    ? L("Barkskin · Oath of the Maji (+30% скорости бега без камней в сапогах)", "Barkskin · Oath of the Maji (+30% movement speed with no gems in boots)")
                    : L("Barkskin · Oath of the Maji", "Barkskin · Oath of the Maji");
                Sections[^1].Entries.Add(new("Warden of the Maji", "—", $"{mentorState} · {detail}", "new", null, ""));
            }
            if (aff.EnableWarlock)
            {
                Sections[^1].Entries.Add(new("Warlock of the Mists", "—",
                    $"{mentorState} · Pacify · Penance Mark · Affliction · Ravenous · Dark Effigy", "new", null, ""));
            }
            if (aff.EffectiveFreeClassSwitch)
            {
                Sections[^1].Entries.Add(new(
                    L("Свободная смена ветки Wildwood", "Free Wildwood class switching"), "—",
                    L("У наставников леса при пустом дереве восхождения (без надетых чармов)", "At forest mentors with an empty descendancy tree (and no equipped charms)"),
                    "neutral", null, ""));
            }
            if (aff.EnableWarden || aff.EnableWarlock)
            {
                Sections[^1].Entries.Add(new(
                    L("Примечание о клиентских узлах [DNT - UNUSED]", "Client [DNT - UNUSED] nodes note"), "—",
                    L("Узлы Barkskin3 (62286) и BloodSpells1 (41200) являются клиентскими заглушками без игрового эффекта — не тратьте на них очко.",
                      "Nodes Barkskin3 (62286) and BloodSpells1 (41200) are client placeholders with no gameplay effect — do not spend a point on them."),
                    "neutral", null, ""));
            }
            if (aff.ForestOverride)
                Sections[^1].Entries.Add(new(aff.ForestCampaign ? L("Лес в кампании и на картах", "Campaign and map Wildwood")
                    : L("Вход в лес на картах", "Wildwood on maps"), "—",
                    $"{aff.ForestMinLevel}+ · {aff.ForestChancePct}%", "neutral", null, ""));
            if (aff.EnableCharms)
                Sections[^1].Entries.Add(new(L("Чарм за 100+ огоньков", "Charm for 100+ wisps"), "—",
                    $"{aff.ForestCharmChancePct}%", "neutral", null, ""));
        }
        Group("cadiro", L("Восстановленный контент · Cadiro Perandus и Fated-уники", "Restored Content · Cadiro Perandus & Fated Uniques"), "◈");
        if (s.EffectiveCadiroFated is { CadiroEnabled: true } cf)
        {
            string cfEntity = L("Cadiro Perandus", "Cadiro Perandus");
            var cadiroStock = cadiro ?? new CadiroFatedCatalogBridge(loot);
            var pool = cadiroStock.OfferPool(cf);
            var (fatedPct, regularPct, currencyPct) = pool.Percent();
            var summaryParts = new List<string>(8)
            {
                L($"шанс в картах: {Number(cf.MapSpawnChancePct)}%", $"map spawn chance: {Number(cf.MapSpawnChancePct)}%"),
                L($"предложений: {cf.OffersPerSpawn}", $"offers: {cf.OffersPerSpawn}"),
                cf.AllowSecondCadiroInMirage
                    ? L("в Мираже возможен второй Cadiro с отдельным запасом", "Mirage can roll a second Cadiro with independent stock")
                    : L("в Мираже общий запас Cadiro, сундуки на исходной карте", "Mirage shares Cadiro stock, chests stay on the source map"),
                L($"цены в золоте: ×{Number(cf.PriceMultiplier)}", $"Gold prices: ×{Number(cf.PriceMultiplier)}"),
                cf.SpawnGuards ? L("стража Перандуса: да", "Perandus guards: on") : L("стража Перандуса: нет", "Perandus guards: off"),
            };
            if (cf.PerandusGoldChestsEnabled)
                summaryParts.Add(L($"сундуки с золотом: {cf.GoldChestsMin}–{cf.GoldChestsMax} (×{Number(cf.GoldChestDropMultiplier)})", $"Gold chests: {cf.GoldChestsMin}-{cf.GoldChestsMax} (×{Number(cf.GoldChestDropMultiplier)})"));
            string cfAfter = string.Join(" · ", summaryParts);
            string cfLbl = L("Торговец в картах за золото", "Map dealer for Gold");
            Sections[^1].Entries.Add(new(cfLbl, L("Выкл.", "Off"), cfAfter, "new", null, cfEntity));
            AddAdmin("idols", "cadiro", "", "cfCadiroEnabled", $"{cfEntity} · {cfLbl}", cfAfter, "new");

            string poolAfter = cf.FatedUniquesEnabled
                ? L($"Fated-уники {Number(fatedPct)}% · Обычные уники {Number(regularPct)}% · Валюта {Number(currencyPct)}%",
                    $"Fated Uniques {Number(fatedPct)}% · Regular Uniques {Number(regularPct)}% · Currency {Number(currencyPct)}%")
                : L($"Обычные уники {Number(regularPct)}% · Валюта {Number(currencyPct)}% (Fated выкл.)",
                    $"Regular Uniques {Number(regularPct)}% · Currency {Number(currencyPct)}% (Fated off)");
            string poolLbl = L("Доли при первом выборе категории", "Initial category chances");
            Sections[^1].Entries.Add(new(poolLbl, "—", poolAfter, "neutral", null, cfEntity));
            AddAdmin("idols", "cadiro", "", "cfFatedEnabled", $"{cfEntity} · {poolLbl}", poolAfter, "neutral");

            if (cf.FatedUniquesEnabled)
            {
                int disabledFated = cf.FatedItemOverrides.Values.Count(r => r.Weight <= 0.0);
                int customFated = cf.FatedItemOverrides.Count;
                string fatedAfter = pool.Fated <= 0 ? L("Нет доступных предложений Fated", "No eligible Fated offers")
                    : customFated > 0
                    ? L($"строго через Cadiro · переопределений: {customFated} (выкл.: {disabledFated})",
                        $"Cadiro-only · custom overrides: {customFated} (disabled: {disabledFated})")
                    : L("строго через Cadiro · все активны с базовыми весами и ценами в золоте",
                        "Cadiro-only · all active with default weights and Gold prices");
                string fatedLbl = L("Пул Fated-уников", "Fated Uniques pool");
                Sections[^1].Entries.Add(new(fatedLbl, L("Выкл.", "Off"), fatedAfter, "new", null, cfEntity));
                AddAdmin("idols", "cadiro", "", "cfFatedEnabled", $"{cfEntity} · {fatedLbl}", fatedAfter, "new");
            }
        }
        Group("mirage", L("Восстановленный контент · Мираж (Faridun)", "Restored Content · Mirage (Faridun)"), "✦");
        if (s.EffectiveMirageRestored is { Enabled: true } mr)
        {
            string mrEntity = L("Мираж (Faridun)", "Mirage (Faridun)");
            var wishSource = MirageRestoredEngine.GetActiveWishCatalog(mr);
            int wishPool = wishSource.Count(w => MirageRestoredEngine.AllowedWish(mr, w, 0));
            int byLevel = wishSource.Count(w => MirageRestoredEngine.AllowedWish(mr, w, mr.MinAreaLevel));
            string spawnChanceText = mr.GuaranteeOnMaps
                ? L("100% (гарантия)", "100% (guaranteed)")
                : $"{Number(mr.BaseChancePct)}%";
            var spawnParts = new List<string>(11)
            {
                L($"шанс на картах: {spawnChanceText}", $"map spawn chance: {spawnChanceText}"),
                L($"мин. ур.: {mr.MinAreaLevel}", $"min level: {mr.MinAreaLevel}"),
                L($"вариантов до {mr.WishChoicesCount}, разрешено {wishPool}, на уровне {mr.MinAreaLevel} доступно {byLevel}",
                    $"up to {mr.WishChoicesCount} choices, {wishPool} allowed, {byLevel} eligible at level {mr.MinAreaLevel}"),
                mr.EnableExtendedWishes
                    ? L($"Желания 2.0 ({MirageRestoredEngine.ExtendedWishCatalog.Count} желаний)", $"Wishes 2.0 ({MirageRestoredEngine.ExtendedWishCatalog.Count} wishes)")
                    : L($"базовый пул желаний ({MirageRestoredEngine.ClassicWishCatalog.Count})", $"classic wish pool ({MirageRestoredEngine.ClassicWishCatalog.Count})"),
                L($"вес совпавшего сигила +{Number(mr.SigilWeightBonusPct)}% или ×{Number(1 + mr.SigilWeightBonusPct / 100)}, масштабируемые эффекты ×{Number(1 + mr.SigilWeightBonusPct / 200)}",
                    $"matching sigil weight +{Number(mr.SigilWeightBonusPct)}% or ×{Number(1 + mr.SigilWeightBonusPct / 100)}, scalable effects ×{Number(1 + mr.SigilWeightBonusPct / 200)}"),
                mr.EnableSpecialEncounters
                    ? L("спец-энкаунтеры (Nameless Seer / Reflecting Mist): да", "special encounters (Nameless Seer / Reflecting Mist): on")
                    : L("спец-энкаунтеры (Nameless Seer / Reflecting Mist): нет", "special encounters (Nameless Seer / Reflecting Mist): off"),
                L($"обычный Ridan на последней цепи {Number(mr.RidanBossChancePct)}%, Rust гарантирует усиленного",
                    $"normal Ridan on last chain {Number(mr.RidanBossChancePct)}%, Rust guarantees empowered Ridan"),
                L($"цепей: {mr.AstralChainCount}", $"astral chains: {mr.AstralChainCount}"),
                L($"аномалий Зароха: {mr.ZarokhAnomaliesCount} (тайник {Number(mr.ZarokhCacheChancePct)}%)", $"Zarokh anomalies: {mr.ZarokhAnomaliesCount} (cache {Number(mr.ZarokhCacheChancePct)}%)"),
                mr.EnableFaridunDaemon ? L("демон штатного босса карты включён", "authored map boss daemon enabled")
                    : L("демон штатного босса карты выключен", "authored map boss daemon disabled"),
                mr.ApplyFaridunLeagueVariants ? L("вариации лиг Faridun: да", "Faridun league variants: on") : L("вариации лиг Faridun: нет", "Faridun league variants: off"),
            };
            string mrSpawnAfter = string.Join(" · ", spawnParts);
            string mrSpawnLbl = L("Энкаунтер Миража на картах", "Mirage map encounter");
            Sections[^1].Entries.Add(new(mrSpawnLbl, L("Выкл.", "Off"), mrSpawnAfter, "new",
                IconCatalog.NormalizeArt(IconCatalog.ByBaseId(MirageRestoredEngine.CoinRestoreId)), mrEntity));
            AddAdmin("idols", "mirage", "", "mirageEnabled", $"{mrEntity} · {mrSpawnLbl}", mrSpawnAfter, "new");

            var rewardParts = new List<string>(7)
            {
                L($"The Black Barya (/saresh) — первый подходящий босс и главный тайник по {Number(mr.BlackBaryaDropChancePct)}%, прочие тайники по {Number(0.35 * mr.BlackBaryaDropChancePct)}%",
                    $"The Black Barya (/saresh) — first eligible boss and main cache {Number(mr.BlackBaryaDropChancePct)}% each, other caches {Number(0.35 * mr.BlackBaryaDropChancePct)}% each"),
                L($"попытки тайника ×{Number(mr.RewardMultiplier)}, до 64 дополнительных записей и до 256 за встречу, ключ от R не зависит",
                    $"cache attempts ×{Number(mr.RewardMultiplier)}, up to 64 extra entries and 256 per encounter, R does not affect keys"),
                mr.AllowEncounterOnlyJewels ? L("особые самоцветы встреч разрешены", "encounter-only jewels allowed")
                    : L("только доступные самоцветы", "drop-eligible jewels only"),
                L($"уники Afarud/Maraketh: ×{Number(mr.AfarudUniqueDropMultiplier)}", $"Afarud/Maraketh uniques: ×{Number(mr.AfarudUniqueDropMultiplier)}"),
                L($"монеты желаний: ×{Number(mr.WishCoinsDropMultiplier)}", $"Wish Coins: ×{Number(mr.WishCoinsDropMultiplier)}"),
                L($"Djinn Vaal Orb: ×{Number(mr.DjinnVaalOrbDropMultiplier)}", $"Djinn Vaal Orb: ×{Number(mr.DjinnVaalOrbDropMultiplier)}"),
                L($"Crystallised Rancour: ×{Number(mr.HarvestSeedDropMultiplier)}", $"Crystallised Rancour: ×{Number(mr.HarvestSeedDropMultiplier)}"),
                L($"Астролябии: ×{Number(mr.AstrolabeDropMultiplier)}", $"Astrolabes: ×{Number(mr.AstrolabeDropMultiplier)}"),
            };
            string mrRewardAfter = string.Join(" · ", rewardParts);
            string mrRewardLbl = L("Награды Миража и ключ Saresh", "Mirage rewards & Saresh key");
            Sections[^1].Entries.Add(new(mrRewardLbl, "—", mrRewardAfter, "neutral",
                IconCatalog.NormalizeArt(IconCatalog.ByBaseId(MirageRestoredEngine.BlackBaryaId)), mrEntity));
            AddAdmin("idols", "mirage", "", "mirageBlackBaryaChance", $"{mrEntity} · {mrRewardLbl}", mrRewardAfter, "neutral");

            string coinsAfter = mr.EnableWishCoins
                ? L($"активны (5 монет CurrencyWish*, камни ур. {mr.MinGemLevelForWishCoin}+, 5 пар Afarud ↔ Maraketh)",
                    $"active (5 CurrencyWish* coins, skill gems lvl {mr.MinGemLevelForWishCoin}+, 5 Afarud <-> Maraketh pairs)")
                : L("отключены", "disabled");
            string coinsLbl = L("Использование монет желаний", "Wish Coins usage");
            Sections[^1].Entries.Add(new(coinsLbl, L("Выкл.", "Off"), coinsAfter, mr.EnableWishCoins ? "new" : "neutral",
                IconCatalog.NormalizeArt(IconCatalog.ByBaseId(MirageRestoredEngine.CoinPowerRedId)), mrEntity));
            AddAdmin("idols", "mirage", "", "mirageEnableWishCoins", $"{mrEntity} · {coinsLbl}", coinsAfter, mr.EnableWishCoins ? "new" : "neutral");
        }
        Group("loot", L("Награды и генератор лута", "Drops and Loot Generator"), "⚖");
        Compare(new LootBalanceConfig(), s.Loot with
        {
            BossTables = new(),
            FullStackDrops = s.Loot.FullStackDrops is { IsEmpty: false } fs ? fs : new FullStackDropsConfig(),
            AntiClutter = new LootAntiClutterConfig(),
            SmartIdentify = new SmartIdentifyConfig(),
        });
        var systemWeights = s.Loot.Categories;
        if (systemWeights.Flasks != 1 || systemWeights.Currency != 1 || systemWeights.Gems != 1 || systemWeights.Equipment != 1)
            Sections[^1].Entries.Add(new(L("Системные веса валюты, камней, флаконов и экипировки", "Currency, gem, flask and equipment system weights"),
                "", ProcessSettingsScope.Text(ru), "neutral", null, "SystemSettings"));
        foreach (var (bossKey, rule) in s.Loot.BossTables)
        {
            bool uber = bossKey.EndsWith("|uber", StringComparison.Ordinal);
            if (!BossLootCatalogBridge.Current.Bosses.TryGetValue(bossKey.Split('|')[0], out var boss)) continue;
            string entity = $"{boss.DisplayName} · {(uber ? "Uber" : "Normal")}";
            void BossChange(string label, string before, string after)
            {
                Sections[^1].Entries.Add(new(label, before, after, "neutral", null, entity));
                AddAdmin("loot", "loot", "bosses", bossKey, $"{entity} · {label}", after, "neutral");
            }
            foreach (var pool in boss.Pools(uber))
            foreach (var x in pool.Chances(rule))
            {
                if (!rule.ItemWeightOverrides.ContainsKey(x.Row.RowKey)) continue;
                BossChange(x.Row.Name, $"{x.Row.Weight:G5} ({x.Before:0.####}%)", $"{x.Row.Value(rule, pool.Weighted):G5} ({x.After:0.####}%)");
            }
            if (rule.PityEnabled && boss.Pools(uber).SelectMany(p => p.Rows).FirstOrDefault(r => r.ItemId == rule.PityTargetItem) is { } target)
            {
                string mode = rule.PityMode == "ramp" ? L("Рост до 100%", "Ramp to 100%") : L("Гарантия", "Guarantee");
                BossChange(L("Защита от невезения", "Bad luck protection") + " · " + target.Name,
                    L("Выкл.", "Off"), $"{mode} · {rule.PityDryKillsThreshold} {L("уб.", "kills")}");
            }
        }
        if (s.Loot.AntiClutter is { IsEmpty: false } ac)
        {
            string acEntity = L("Очистка и слияние лута", "Loot Cleanup & Merging");
            if (ac.MergeSmallCurrency)
            {
                var scope = new List<string>(2);
                if (ac.MergeScrolls) scope.Add(L("свитки", "scrolls"));
                if (ac.MergeBasicCurrency) scope.Add(L("базовая валюта", "basic currency"));
                string scopeTxt = scope.Count > 0 ? string.Join(" + ", scope) : L("выключено", "none");
                string after = $"{L("порог", "threshold")} {ac.MergeFactor} · {scopeTxt} · {L($"зона {ac.MinAreaLevel}+", $"area {ac.MinAreaLevel}+")}";
                string lbl = L("Слияние мелкой валюты и свитков", "Merge Small Currency & Scrolls");
                Sections[^1].Entries.Add(new(lbl, L("Выкл.", "Off"), after, "new", null, acEntity));
                AddAdmin("campaign", "qol", "", "AntiClutter", $"{acEntity} · {lbl}", after, "new");
            }
            if (ac.DeleteFilterHidden || ac.DryRun)
            {
                string weightsTxt = ac.UseBalanceFilterWeights
                    ? L("веса баланса", "balance weights")
                    : L("ванильные веса", "stock weights");
                string after = $"S{ac.FilterStrictness} · {weightsTxt} · {L($"зона {ac.DeleteMinAreaLevel}+", $"area {ac.DeleteMinAreaLevel}+")}";
                string lbl = ac.DryRun ? L("Dry Run встроенного фильтра · без удаления", "Built-in filter dry run · no deletion")
                        : L("Удаление встроенным серверным фильтром", "Built-in server filter deletion");
                Sections[^1].Entries.Add(new(lbl, L("Выкл.", "Off"), after, "new", null, acEntity));
                AddAdmin("campaign", "qol", "", "AntiClutter", $"{acEntity} · {lbl}", after, "new");
            }
            if (ac.GroundItemViewCells > 0)
            {
                string after = $"{ac.GroundItemViewCells} {L("кл.", "cells")}";
                string lbl = L("Дальность видимости лута на земле", "Ground Item View Radius");
                Sections[^1].Entries.Add(new(lbl, L("Ваниль", "Vanilla"), after, "changed", null, acEntity));
                AddAdmin("campaign", "qol", "", "AntiClutter", $"{acEntity} · {lbl}", after, "changed");
            }
        }
        if (s.Loot.SmartIdentify is { Enabled: true } si)
        {
            string siEntity = L("Умное опознавание дропа", "Smart Drop Identification");
            var rarities = new List<string>(2);
            if (si.IdentifyRare) rarities.Add(L("редкие", "rare"));
            if (si.IdentifyMagic) rarities.Add(L("магические", "magic"));
            if (si.IdentifyUnique) rarities.Add(L("уникальные без порога", "uniques without threshold"));
            string rarTxt = rarities.Count > 0 ? string.Join(" + ", rarities) : L("нет", "none");
            string emptyTxt = si.IdentifyIfSlotEmpty ? L("пустой слот: да", "empty slot: on") : L("пустой слот: нет", "empty slot: off");
            string uniqTxt = si.CompareUniqueEquipped ? L("сравнивать уники: да", "compare uniques: on") : L("сравнивать уники: нет", "compare uniques: off");
            string after = $"{rarTxt} · +{si.MinUpgradePct}% · {L($"зона {si.MinAreaLevel}+", $"area {si.MinAreaLevel}+")} · {emptyTxt} · {uniqTxt}";
            if (si.EnableScoreCommand) after += " · /bs_score";
            string lbl = L("Автоопознавание улучшений", "Auto-identify upgrades");
            Sections[^1].Entries.Add(new(lbl, L("Выкл.", "Off"), after, "new", null, siEntity));
            AddAdmin("campaign", "qol", "", "SmartIdentify", $"{siEntity} · {lbl}", after, "new");
        }
        Group("exciting", L("Необычный и умный лут", "Exciting and Smart Loot"), "✧");
        var visibleExciting = s.Exciting.WithoutExtras();
        Compare(new ExcitingBalanceConfig(), visibleExciting.PerfectRolls.IsActive ? visibleExciting : visibleExciting with { PerfectRolls = new() });
        if (adminItems != null && s.Exciting.ExtraEdits > 0)
        {
            void Extra(string key, string title, string detail) =>
                AddAdmin("loot", "exciting", "exciting", key + ".Enabled", title, detail, "new");
            if (s.Exciting.AscendantJewels is { IsActive: true } aj)
                Extra("AscendantJewels", L("Самоцветы Восхождения", "Ascendant Jewels"),
                    $"{aj.ChancePct:G}% · " + L("Максимум узлов", "Node cap") + $" {aj.MaxNodes}");
            if (s.Exciting.EmpoweredGems is { IsActive: true } eg)
                Extra("EmpoweredGems", L("Усиленные камни умений", "Empowered Gems"),
                    $"{eg.ChancePct:G}% · " + L("Уровень", "Level") + $" +{eg.MaxOverLevel} · " + L("Качество", "Quality") + $" ≤ {eg.MaxQuality}%");
            if (s.Exciting.Jackpot is { IsActive: true } jp)
                Extra("Jackpot", L("Джекпот", "Jackpot"), $"4 → {jp.FourPct:G}% · 3 → {jp.ThreePct:G}% · 2 → {jp.TwoPct:G}%");
            if (s.Exciting.Symbiotic is { IsActive: true } pair)
                Extra("Symbiotic", L("Парные редкие предметы", "Symbiotic Rare Pairs"),
                    L("Босс", "Boss") + $" {pair.BossChancePct:G}% · " + L("Ларец", "Strongbox") + $" {pair.StrongboxChancePct:G}%");
        }
        Group("gamba", L("Азартные игры", "Gambling"), "⚄");
        var gambaForDiff = s.Gamba.Valdo.Enabled ? s.Gamba : s.Gamba with { Valdo = new ValdoGambaConfig() };
        Compare(new GambaBalanceConfig(), gambaForDiff);
        if (s.EffectiveCurrencyExchange is { Enabled: true } fx)
        {
            string fxEntity = L("Биржа Фаустуса", "Faustus Currency Exchange");
            var fxParts = new List<string>(8);
            if (fx.StrictAllowlist)
            {
                fxParts.Add(fx.AllowedItemIds.Count > 0
                    ? L($"белый список: {fx.AllowedItemIds.Count} поз.", $"allowlist: {fx.AllowedItemIds.Count} items")
                    : L("торговля закрыта (0 поз.)", "trading closed (0 items)"));
                if (fx.AllowedPayItemIds.Count > 0)
                    fxParts.Add(L($"оплата: {fx.AllowedPayItemIds.Count} валют", $"pay with: {fx.AllowedPayItemIds.Count} currencies"));
            }
            else
            {
                fxParts.Add(L("все пары открыты", "all pairs open"));
            }
            if (Math.Abs(fx.GoldFeeMultiplier - 1.0) > 1e-6)
                fxParts.Add(L($"комиссия золота ×{Number(fx.GoldFeeMultiplier)}", $"gold fee ×{Number(fx.GoldFeeMultiplier)}"));
            if (fx.OrderSlots > 0)
                fxParts.Add(L($"слоты: {fx.OrderSlots}", $"slots: {fx.OrderSlots}"));
            if (Math.Abs(fx.SpreadScale - 1.0) > 1e-6)
                fxParts.Add(L($"спред ×{Number(fx.SpreadScale)}", $"spread ×{Number(fx.SpreadScale)}"));
            if (Math.Abs(fx.VolumeShare - 1.0) > 1e-6)
                fxParts.Add(L($"объём ×{Number(fx.VolumeShare)}", $"volume ×{Number(fx.VolumeShare)}"));
            if (fx.PatientRange != 1 || fx.PatientSpeed != 1)
                fxParts.Add(L($"доля спреда {Number(fx.PatientRange)}, скорость ×{Number(fx.PatientSpeed)}",
                    $"spread fraction {Number(fx.PatientRange)}, speed ×{Number(fx.PatientSpeed)}"));
            if (fx.CatchUpHours != 168 || fx.MaxRateAgeDays != 7)
                fxParts.Add(L($"расчёт за {fx.CatchUpHours} ч, срок курсов {Number(fx.MaxRateAgeDays)} дн.",
                    $"catch-up {fx.CatchUpHours} h, maximum rate age {Number(fx.MaxRateAgeDays)} days"));
            if (fx.MaxQuantityPerOrder > 0)
                fxParts.Add(L($"макс. объём ордера: {Number(fx.MaxQuantityPerOrder)}", $"max qty/order: {Number(fx.MaxQuantityPerOrder)}"));
            if (fx.MaxOrdersPerDayPerAccount > 0)
                fxParts.Add(L($"лимит ордеров/сутки: {fx.MaxOrdersPerDayPerAccount}", $"max orders/day: {fx.MaxOrdersPerDayPerAccount}"));

            fxParts.Add("ExchangeOptions · " + ProcessSettingsScope.Text(ru));
            string fxAfter = string.Join(" · ", fxParts);
            string fxLbl = L("Правила SSF-биржи", "SSF exchange rules");
            Sections[^1].Entries.Add(new(fxLbl, L("Ваниль", "Stock"), fxAfter, "new", null, fxEntity));
            AddAdmin("gamba", "gamba", "faustus", "faustusEnabled", $"{fxEntity} · {fxLbl}", fxAfter, "new");
        }
        if (s.Trees is { IsEmpty: false } trees)
        {
            var catalog = PassiveTreesCatalogBridge.Shared;
            Group("trees", L("Деревья пассивных умений", "Passive trees"), "✦");

            string NodeKindCode(string kind, bool isAscendancy, string tree)
            {
                if (isAscendancy) return "ascendancy";
                if (tree == "breach") return "breach";
                if (kind == "keystone") return "keystone";
                if (kind == "notable") return "notable";
                if (kind == "mastery") return "mastery";
                return tree == "atlas" ? "atlas" : "small";
            }

            string NodeKindLabel(string kind) => kind switch
            {
                "keystone" => L("Ключевой", "Keystone"),
                "notable" => L("Значимый", "Notable"),
                "mastery" => L("Мастерство", "Mastery"),
                "jewel" => L("Самоцвет", "Jewel socket"),
                _ => L("Малый", "Small"),
            };

            void AddTreeNodeDiff(
                string adminTree,
                string key,
                string nodeName,
                string subgroupId,
                string subgroupTitle,
                string nodeKind,
                string badge,
                PassiveTreesCatalogBridge.Stat[] vanilla,
                PassiveNodeOverride edit)
            {
                string entity = string.IsNullOrWhiteSpace(nodeName) ? $"#{key}" : nodeName.Trim();
                string subMeta = $"#{key}";
                var afterStats = edit.Zeroed ? (IReadOnlyList<PassiveStatEntry>)[] : edit.Stats;

                // Pair stats by (StatId, occurrence index) so unchanged stats are never duplicated.
                static List<(string StatId, int Occ, int Value)> IndexStats(IEnumerable<(string StatId, int Value)> items)
                {
                    var counts = new Dictionary<string, int>(StringComparer.Ordinal);
                    var list = new List<(string, int, int)>();
                    foreach (var (id, val) in items)
                    {
                        int occ = counts.GetValueOrDefault(id);
                        counts[id] = occ + 1;
                        list.Add((id, occ, val));
                    }
                    return list;
                }

                var beforeIndexed = IndexStats(vanilla.Select(st => (st.StatId, st.Value)));
                var afterIndexed = IndexStats(afterStats.Select(st => (st.StatId, st.Value)));
                var afterLookup = afterIndexed.ToDictionary(x => (x.StatId, x.Occ), x => x.Value);
                var matchedAfter = new HashSet<(string, int)>();
                int startCount = Sections[^1].Entries.Count;

                foreach (var (statId, occ, oldVal) in beforeIndexed)
                {
                    string lbl = StatTextCatalog.Label(statId, ru);
                    string oldStr = StatTextCatalog.FormatValue(statId, oldVal, ru);
                    if (afterLookup.TryGetValue((statId, occ), out int newVal))
                    {
                        matchedAfter.Add((statId, occ));
                        if (newVal == oldVal) continue; // Skip unchanged stats!
                        string newStr = StatTextCatalog.FormatValue(statId, newVal, ru);
                        string kind = StatTextCatalog.ClassifyStatDelta(statId, oldVal, newVal);
                        string delta = StatTextCatalog.FormatDelta(statId, oldVal, newVal, ru);
                        Sections[^1].Entries.Add(new(lbl, oldStr, newStr, kind, null, entity, delta,
                            "changed", subgroupId, subgroupTitle, nodeKind, badge, subMeta));
                    }
                    else
                    {
                        string kind = StatTextCatalog.ClassifyStatDelta(statId, oldVal, null);
                        Sections[^1].Entries.Add(new(lbl, oldStr, L("Удалено", "Removed"), kind, null, entity, "",
                            "removed", subgroupId, subgroupTitle, nodeKind, badge, subMeta));
                    }
                }

                foreach (var (statId, occ, newVal) in afterIndexed)
                {
                    if (matchedAfter.Contains((statId, occ))) continue;
                    string lbl = StatTextCatalog.Label(statId, ru);
                    string newStr = StatTextCatalog.FormatValue(statId, newVal, ru);
                    string kind = StatTextCatalog.ClassifyStatDelta(statId, null, newVal);
                    Sections[^1].Entries.Add(new(lbl, "—", newStr, kind, null, entity, "",
                        "added", subgroupId, subgroupTitle, nodeKind, badge, subMeta));
                }

                // Edge case: node was zeroed or explicitly saved with empty vanilla/after
                if (Sections[^1].Entries.Count == startCount && edit.Zeroed)
                {
                    Sections[^1].Entries.Add(new(L("Эффект узла", "Node effect"), L("Активен", "Active"),
                        L("Обнулён", "Zeroed"), "nerf", null, entity, "",
                        "removed", subgroupId, subgroupTitle, nodeKind, badge, subMeta));
                }

                if (adminItems is not null && Sections[^1].Entries.Count > startCount)
                {
                    var emitted = Sections[^1].Entries.Skip(startCount).ToList();
                    string detail = string.Join("; ", emitted.Take(3).Select(e =>
                        e.ChangeType == "added" ? $"+{e.Label}: {e.After}"
                        : e.ChangeType == "removed" ? $"−{e.Label}: {e.Before}"
                        : $"{e.Label}: {e.Before} → {e.After}"));
                    string overallKind = emitted.Any(e => e.Kind == "buff") && !emitted.Any(e => e.Kind == "nerf") ? "buff"
                        : emitted.Any(e => e.Kind == "nerf") && !emitted.Any(e => e.Kind == "buff") ? "nerf"
                        : emitted.FirstOrDefault()?.Kind ?? "neutral";
                    string adminTitle = badge.Length > 0 ? $"{badge} · {entity} {subMeta}" : $"{entity} {subMeta}";
                    AddAdmin("trees", adminTree, "", key, adminTitle, detail, overallKind);
                }
            }

            // 1) Ascendancies & Descendancies (grouped by Ascendancy class!)
            var ascNodes = trees.CharacterNodes
                .Where(p => catalog.Character.ById.TryGetValue(p.Key, out var n)
                    && (!string.IsNullOrWhiteSpace(n.AscendancyName) || !string.IsNullOrWhiteSpace(n.DescendancyName)))
                .Select(p => (p.Key, Edit: p.Value, Node: catalog.Character.ById[p.Key]))
                .OrderBy(x => x.Node.AscendancyName ?? x.Node.DescendancyName ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Node.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Key)
                .ToList();

            foreach (var (id, edit, node) in ascNodes)
            {
                string ascName = !string.IsNullOrWhiteSpace(node.AscendancyName)
                    ? node.AscendancyName!
                    : node.DescendancyName!;
                bool isDesc = string.IsNullOrWhiteSpace(node.AscendancyName);
                string subId = $"asc:{ascName}";
                string subTitle = isDesc
                    ? L($"Второе Восхождение · {ascName}", $"Descendancy · {ascName}")
                    : L($"Восхождение · {ascName}", $"Ascendancy · {ascName}");
                string badge = $"{ascName} · {NodeKindLabel(node.Kind)}";
                AddTreeNodeDiff("character", id.ToString(), node.Name, subId, subTitle,
                    NodeKindCode(node.Kind, isAscendancy: true, "character"), badge, node.VanillaStats, edit);
            }

            // 2) Main Passive Skill Tree (non-ascendancy character nodes + masteries)
            string charSubId = "tree:character";
            string charSubTitle = L("Дерево пассивных умений", "Passive Skill Tree");
            var regularCharNodes = trees.CharacterNodes
                .Where(p => catalog.Character.ById.TryGetValue(p.Key, out var n)
                    && string.IsNullOrWhiteSpace(n.AscendancyName) && string.IsNullOrWhiteSpace(n.DescendancyName))
                .Select(p => (p.Key, Edit: p.Value, Node: catalog.Character.ById[p.Key]))
                .OrderBy(x => x.Node.Kind == "keystone" ? 0 : x.Node.Kind == "notable" ? 1 : 2)
                .ThenBy(x => x.Node.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Key);

            foreach (var (id, edit, node) in regularCharNodes)
            {
                AddTreeNodeDiff("character", id.ToString(), node.Name, charSubId, charSubTitle,
                    NodeKindCode(node.Kind, isAscendancy: false, "character"), NodeKindLabel(node.Kind), node.VanillaStats, edit);
            }

            foreach (var (hash, edit) in trees.MasteryEffects.OrderBy(p => p.Key))
            {
                if (!catalog.Character.ByHash.TryGetValue(hash, out var effect)) continue;
                string mName = Words(effect.Id);
                AddTreeNodeDiff("mastery", hash.ToString(), mName, charSubId, charSubTitle,
                    "mastery", L("Мастерство", "Mastery"), effect.VanillaStats, edit);
            }

            // 3) Atlas Passive Tree
            string atlasSubId = "tree:atlas";
            string atlasSubTitle = L("Древо Атласа", "Atlas Passive Tree");
            foreach (var (id, edit) in trees.AtlasNodes.OrderBy(p => p.Key))
            {
                if (!catalog.Atlas.ById.TryGetValue(id, out var node)) continue;
                string badge = $"{L("Атлас", "Atlas")} · {NodeKindLabel(node.Kind)}";
                AddTreeNodeDiff("atlas", id.ToString(), node.Name, atlasSubId, atlasSubTitle,
                    NodeKindCode(node.Kind, isAscendancy: false, "atlas"), badge, node.VanillaStats, edit);
            }

            // 4) Breach Genesis Tree
            if (trees.Breach is { IsEmpty: false } breach)
            {
                string breachSubId = "tree:breach";
                string breachSubTitle = L("Дерево Breach", "Breach Genesis Tree");
                string label = L("Дерево Breach", "Breach Tree");
                void Setting(string field, string before, string after, string kind = "neutral")
                {
                    Sections[^1].Entries.Add(new(field, before, after, kind, null, label, "",
                        "changed", breachSubId, breachSubTitle, "breach", L("Breach", "Breach")));
                    AddAdmin("trees", "breach", "", "", label + " · " + field, $"{before} → {after}", kind);
                }
                string[] branches = ru ? ["Снаряжение", "Валюта", "Уники", "Разное"] : ["Equipment", "Currency", "Uniques", "Misc"];
                foreach (var (key, cap) in breach.BranchPointCaps.OrderBy(p => p.Key))
                    Setting(branches[key] + L(" · очки", " · points"), BreachTreeConfig.VanillaCaps[key].ToString(), cap.ToString(),
                        cap > BreachTreeConfig.VanillaCaps[key] ? "buff" : cap < BreachTreeConfig.VanillaCaps[key] ? "nerf" : "neutral");
                if (breach.GlobalNodePowerMultiplier != 1)
                    Setting(L("Сила узлов", "Node power"), "×1", $"×{breach.GlobalNodePowerMultiplier}",
                        breach.GlobalNodePowerMultiplier > 1 ? "buff" : "nerf");
                foreach (var (id, edit) in breach.NodeOverrides.OrderBy(p => p.Key))
                {
                    if (!catalog.Breach.ById.TryGetValue(id, out var node)) continue;
                    string badge = $"{L("Breach", "Breach")} · {NodeKindLabel(node.Kind)}";
                    AddTreeNodeDiff("breach", id.ToString(), node.Name, breachSubId, breachSubTitle,
                        "breach", badge, node.VanillaStats, edit);
                }
                if (breach.RewardTuning is { IsActive: true } r)
                {
                    var fields = new List<string>();
                    if (r.RareMinAffixes > 0) fields.Add(L("Аффиксов от ", "Min affixes ") + r.RareMinAffixes);
                    if (r.RareMaxAffixTier > 0) fields.Add($"T1–T{r.RareMaxAffixTier}");
                    if (r.ExtraDivineRerolls > 0) fields.Add($"Divine +{r.ExtraDivineRerolls}");
                    if (r.RareToUniqueUpgradeChancePct > 0) fields.Add(L("Уник ", "Unique ") + r.RareToUniqueUpgradeChancePct + "%");
                    if (r.FoulbornChanceOverridePct >= 0) fields.Add($"Foulborn {r.FoulbornChanceOverridePct}%");
                    Setting(L("Награды на земле", "Ground rewards"), L("Выкл", "Off"),
                        fields.Count > 0 ? string.Join(", ", fields) : L("Вкл", "On"), "new");
                }
                Sections[^1].Entries.Add(new(L("Ограничения", "Scope"), "—", L(
                    "Подсказки клиента остаются ванильными. Foulborn меняется только для наград дерева, у Grasping Coffer остаётся 20%.",
                    "Client tooltips stay vanilla. Foulborn only affects tree rewards. Grasping Coffer stays at 20%."),
                    "neutral", null, label, "", "changed", breachSubId, breachSubTitle, "breach", L("Breach", "Breach")));
            }
        }
        Group("crafting", L("Изменения крафта", "Crafting Changes"), "⚒");
        Compare(new CraftingPoolsConfig(), s.Crafting with { ClassicHarvest = new ClassicHarvestConfig() });
        if (s.Crafting.ClassicHarvest is { Enabled: true } harvest)
        {
            string chEntity = L("Классический крафт Harvest", "Classic Harvest Crafting");
            var fams = new List<string>(4);
            if (harvest.EnableAugment) fams.Add("Augment");
            if (harvest.EnableRemove) fams.Add("Remove");
            if (harvest.EnableRemoveAdd) fams.Add("Remove-Add");
            if (harvest.EnableKeepPrefixesSuffixes) fams.Add("Keep Pre/Suf");
            fams.AddRange(harvest.RecipePrices().Select(p => $"{p.Command} {p.Amount}"));
            string famText = fams.Count > 0 ? string.Join(", ", fams) : L("нет", "none");
            string infText = harvest.AllowInfluencedItems ? L("влияния: разрешены", "influenced: allowed") : L("влияния: запрещены", "influenced: blocked");
            string metaText = harvest.RespectMetamods ? L("метамоды: учёт", "metamods: respected") : L("метамоды: игнор", "metamods: ignored");
            string elemental = harvest.LiteralElemental ? L("только elemental", "literal elemental") : "elemental + fire/cold/lightning";
            string after = $"{famText} · ×{harvest.CostMultiplier:0.##} · {elemental} · {infText} · {metaText}";
            if (harvest.HasClassicRecipes && !harvest.RespectMetamods)
                after += L(" · новые рецепты защищают метамоды", " · new recipes protect metamods");
            string lbl = L("Рецепты за Lifeforce", "Lifeforce recipes");
            Sections[^1].Entries.Add(new(lbl, L("Выкл.", "Off"), after, "new", null, chEntity));
            AddAdmin("crafting", "crafting", "bench", "ClassicHarvest", $"{chEntity} · {lbl}", after, "new");
        }
        if (s.EffectiveLabEnchantOrb is { Enabled: true } labOrb)
        {
            string loEntity = L("Сфера энчанта Labyrinth", "Labyrinth Enchant Orb");
            var slots = new List<string>(4);
            if (labOrb.AllowHelmet) slots.Add(L("шлем", "helmet"));
            if (labOrb.AllowGloves) slots.Add(L("перчатки", "gloves"));
            if (labOrb.AllowBoots) slots.Add(L("ботинки", "boots"));
            if (labOrb.AllowBelt) slots.Add(L("пояс", "belt"));
            string slotText = slots.Count > 0 ? string.Join(", ", slots) : L("нет", "none");
            string tierText = LabEnchantOrbConfig.NormalizeTierMode(labOrb.TierMode) switch
            {
                LabEnchantOrbConfig.TierNormal => L("Normal", "Normal"),
                LabEnchantOrbConfig.TierCruel => L("Cruel", "Cruel"),
                LabEnchantOrbConfig.TierMerciless => L("Merciless", "Merciless"),
                LabEnchantOrbConfig.TierAll => L("все тиры", "all tiers"),
                _ => L("Eternal", "Eternal"),
            };
            var parts = new List<string>(8)
            {
                $"{L("слоты", "slots")}: {slotText}",
                $"{L("тир", "tier")}: {tierText}",
            };
            if (labOrb.AllowCorrupted)
                parts.Add(L("осквернённые: да", "corrupted: allowed"));
            if (labOrb.EquippedSkillBiasMultiplier > 1.0 + 1e-6)
                parts.Add(L($"приоритет камней: ×{Number(labOrb.EquippedSkillBiasMultiplier)}", $"equipped skill bias: ×{Number(labOrb.EquippedSkillBiasMultiplier)}"));
            if (labOrb.DropFromLabBosses && labOrb.LabBossDropChancePct > 0)
                parts.Add(L($"Изаро: {Number(labOrb.LabBossDropChancePct)}%", $"Izaro: {Number(labOrb.LabBossDropChancePct)}%"));
            if (labOrb.DropFromLabChests && labOrb.LabChestDropChancePct > 0)
                parts.Add(L($"сундуки Labyrinth: {Number(labOrb.LabChestDropChancePct)}%", $"Lab chests: {Number(labOrb.LabChestDropChancePct)}%"));
            if (labOrb.GlobalDropChancePct > 0)
                parts.Add(L($"боссы карт: {Number(labOrb.GlobalDropChancePct)}%", $"map bosses: {Number(labOrb.GlobalDropChancePct)}%"));
            string loAfter = string.Join(" · ", parts);
            string loLbl = L("Зачарование экипировки сферой", "Equipment orb enchanting");
            Sections[^1].Entries.Add(new(loLbl, L("Выкл.", "Off"), loAfter, "new", null, loEntity));
            AddAdmin("idols", "laborb", "", "labOrbEnabled", $"{loEntity} · {loLbl}", loAfter, "new");
        }
        Group("leagues", L("Лиговые механики", "League Mechanics"), "✵");
        var leaguesSection = Sections[^1];
        Compare(new LeagueMechanicsConfig(), s.Leagues with { Wombgifts = new() });
        if (s.Leagues.Enabled && s.Leagues.Wombgifts is { IsDefault: false } wg)
        {
            const string breachEntity = "Breach";
            string policy = wg.ReplaceAncient
                ? L("разрешена замена Ancient, включая гарантию", "Ancient replacement allowed, including guaranteed drops")
                : L("сохраняется входящий Ancient", "incoming Ancient preserved");
            string detail = L("до 10 на исходник, веса с учётом Атласа и персонажа", "up to 10 per source, Atlas and character weights included");
            leaguesSection.Entries.Add(new("Wombgift", "—", policy + " · " + detail, "neutral", null, breachEntity));
            if (wg.ReplaceAncient) AddAdmin("leagues", "leagues", "leagues", "breach_wombgift", "Breach · Ancient", policy, "neutral");
            if (wg.IgnoreDropLevel)
            {
                string lbl = L("Wombgift · игнорировать уровень при замене", "Wombgift · ignore level for replacements");
                leaguesSection.Entries.Add(new(lbl, L("Выкл.", "Off"), L("Вкл.", "On"), "buff", null, breachEntity));
                AddAdmin("leagues", "leagues", "leagues", "breach_wombgift", $"{breachEntity} · {lbl}", $"{L("Выкл.", "Off")} → {L("Вкл.", "On")}", "buff");
            }
            foreach (var desc in WombgiftDropConfig.Catalog)
            {
                double w = wg.GetWeight(desc.Key);
                if (Math.Abs(w - desc.VanillaWeight) > 1e-6)
                {
                    string lbl = L($"Вес {desc.NameRu}", $"{desc.NameEn} weight");
                    string before = Number(desc.VanillaWeight);
                    string after = w <= 0 ? L("0 (Выкл.)", "0 (Off)") : Number(w);
                    string kind = w > desc.VanillaWeight ? "buff" : "nerf";
                    leaguesSection.Entries.Add(new(lbl, before, after, kind, IconCatalog.NormalizeArt(IconCatalog.ByBaseId(desc.BaseItemId)), breachEntity));
                    AddAdmin("leagues", "leagues", "leagues", "breach_wombgift", $"{breachEntity} · {lbl}", $"{before} → {after}", kind);
                }
                double m = wg.GetMultiplier(desc.Key);
                if (Math.Abs(m - 1.0) > 1e-6)
                {
                    string lbl = L($"Множитель {desc.NameRu}", $"{desc.NameEn} multiplier");
                    string before = "×1";
                    string after = m <= 0 ? L("×0 (Выкл.)", "×0 (Off)") : $"×{Number(m)}";
                    string kind = m > 1.0 ? "buff" : "nerf";
                    leaguesSection.Entries.Add(new(lbl, before, after, kind, IconCatalog.NormalizeArt(IconCatalog.ByBaseId(desc.BaseItemId)), breachEntity));
                    AddAdmin("leagues", "leagues", "leagues", "breach_wombgift", $"{breachEntity} · {lbl}", $"{before} → {after}", kind);
                }
            }
        }
        Group("difficulty", L("Баланс монстров", "Monster Balance"), "☠");
        var diffSection = Sections[^1];
        var diffMon = s.Difficulty.Monsters;
        Compare(new MonsterDifficultyConfig(), diffMon with
        {
            AreaLevelRules = [],
            BossOverrides = new(StringComparer.OrdinalIgnoreCase),
            LeagueMechanics = new(StringComparer.OrdinalIgnoreCase),
            PrivateLeague = null,
        });
        if (diffMon.Enabled)
        {
            string DiffPolarity(double before, double after) =>
                after > before ? "nerf" : after < before ? "buff" : "neutral";
            string SignedPct(int v) => (v > 0 ? "+" : "") + v + "%";

            void EmitStatLine(string subtab, string targetKey, string entity, string label, string before, string after, string kind, string badge = "")
            {
                diffSection.Entries.Add(new(label, before, after, kind, null, entity, "", "changed", "", "", "", badge));
                AddAdmin("difficulty", "difficulty", subtab, targetKey, $"{entity} · {label}", $"{before} → {after}", kind);
            }

            if (diffMon.AreaLevelRules is { Count: > 0 })
            {
                foreach (var r in diffMon.AreaLevelRules)
                {
                    if (r is null || r.IsDefault) continue;
                    string cleanLabel = ru ? r.Label : EnglishLabel(r.Label, "");
                    string entity = cleanLabel.Length > 0
                        ? $"{L("Уровень локации", "Area Level")} {r.MinLevel}–{r.MaxLevel} ({cleanLabel})"
                        : $"{L("Уровень локации", "Area Level")} {r.MinLevel}–{r.MaxLevel}";
                    if (Math.Abs(r.HpPct - 100.0) > 1e-6)
                        EmitStatLine("levels", r.Id, entity, L("Здоровье", "Life"), "100%", $"{Number(r.HpPct)}%", DiffPolarity(100.0, r.HpPct));
                    if (Math.Abs(r.DamagePct - 100.0) > 1e-6)
                        EmitStatLine("levels", r.Id, entity, L("Урон", "Damage"), "100%", $"{Number(r.DamagePct)}%", DiffPolarity(100.0, r.DamagePct));
                    if (r.SpeedPct != 0)
                        EmitStatLine("levels", r.Id, entity, L("Скорость", "Speed"), "0%", SignedPct(r.SpeedPct), DiffPolarity(0, r.SpeedPct));
                    if (r.AllEleResPct != 0)
                        EmitStatLine("levels", r.Id, entity, L("Сопротивления стихиям", "Elemental Resistances"), "0%", SignedPct(r.AllEleResPct), DiffPolarity(0, r.AllEleResPct));
                    if (r.ChaosResPct != 0)
                        EmitStatLine("levels", r.Id, entity, L("Сопротивление хаосу", "Chaos Resistance"), "0%", SignedPct(r.ChaosResPct), DiffPolarity(0, r.ChaosResPct));
                    if (r.CritChancePct != 0)
                        EmitStatLine("levels", r.Id, entity, L("Шанс критического удара", "Critical Strike Chance"), "0%", SignedPct(r.CritChancePct), DiffPolarity(0, r.CritChancePct));
                    if (r.CritMultiPct != 0)
                        EmitStatLine("levels", r.Id, entity, L("Множитель критического удара", "Critical Strike Multiplier"), "0%", SignedPct(r.CritMultiPct), DiffPolarity(0, r.CritMultiPct));
                }
            }

            if (diffMon.BossOverrides is { Count: > 0 })
            {
                var bossCat = DifficultyBossCatalog.Shared;
                foreach (var (bossKey, b) in diffMon.BossOverrides.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase))
                {
                    if (b is null || b.IsDefault) continue;
                    var meta = bossCat.ByKey(bossKey);
                    string entity = meta is not null
                        ? L(meta.NameRu, meta.NameEn)
                        : EnglishLabel(Words(bossKey.StartsWith("mv:", StringComparison.OrdinalIgnoreCase) ? bossKey[3..] : bossKey), "Boss");
                    string badge = meta?.IsUber == true ? L("Убер-босс", "Uber Boss")
                        : meta?.Category switch
                        {
                            "pinnacle" => L("Вершинный босс", "Pinnacle Boss"),
                            "guardian" => L("Хранитель", "Guardian"),
                            "league" => L("Лиговый босс", "League Boss"),
                            "act" => L("Босс акта", "Act Boss"),
                            _ => L("Босс", "Boss"),
                        };
                    if (b.IsReplaceCategory)
                    {
                        EmitStatLine("bosses", bossKey, entity, L("Режим профиля", "Profile mode"),
                            L("Умножение с категорией", "Multiply with category"),
                            L("Замена профиля категории", "Replace category profile"), "neutral", badge);
                    }
                    if (Math.Abs(b.HpPct - 100.0) > 1e-6)
                        EmitStatLine("bosses", bossKey, entity, L("Здоровье", "Life"), "100%", $"{Number(b.HpPct)}%", DiffPolarity(100.0, b.HpPct), badge);
                    if (Math.Abs(b.DamagePct - 100.0) > 1e-6)
                        EmitStatLine("bosses", bossKey, entity, L("Урон", "Damage"), "100%", $"{Number(b.DamagePct)}%", DiffPolarity(100.0, b.DamagePct), badge);
                    if (b.AttackCastSpeedPct != 0)
                        EmitStatLine("bosses", bossKey, entity, L("Скорость атаки и сотворения чар", "Attack & Cast Speed"), "0%", SignedPct(b.AttackCastSpeedPct), DiffPolarity(0, b.AttackCastSpeedPct), badge);
                    if (b.MoveSpeedPct != 0)
                        EmitStatLine("bosses", bossKey, entity, L("Скорость передвижения", "Movement Speed"), "0%", SignedPct(b.MoveSpeedPct), DiffPolarity(0, b.MoveSpeedPct), badge);
                    if (b.AllEleResPct != 0)
                        EmitStatLine("bosses", bossKey, entity, L("Сопротивления стихиям", "Elemental Resistances"), "0%", SignedPct(b.AllEleResPct), DiffPolarity(0, b.AllEleResPct), badge);
                    if (b.ChaosResPct != 0)
                        EmitStatLine("bosses", bossKey, entity, L("Сопротивление хаосу", "Chaos Resistance"), "0%", SignedPct(b.ChaosResPct), DiffPolarity(0, b.ChaosResPct), badge);
                    if (b.CritChancePct != 0)
                        EmitStatLine("bosses", bossKey, entity, L("Шанс критического удара", "Critical Strike Chance"), "0%", SignedPct(b.CritChancePct), DiffPolarity(0, b.CritChancePct), badge);
                    if (b.CritMultiPct != 0)
                        EmitStatLine("bosses", bossKey, entity, L("Множитель критического удара", "Critical Strike Multiplier"), "0%", SignedPct(b.CritMultiPct), DiffPolarity(0, b.CritMultiPct), badge);
                    if (b.PhysAsExtraFirePct != 0)
                        EmitStatLine("bosses", bossKey, entity, L("Физ. урон как доп. огонь", "Phys as Extra Fire"), "0%", SignedPct(b.PhysAsExtraFirePct), DiffPolarity(0, b.PhysAsExtraFirePct), badge);
                    if (b.PhysAsExtraColdPct != 0)
                        EmitStatLine("bosses", bossKey, entity, L("Физ. урон как доп. холод", "Phys as Extra Cold"), "0%", SignedPct(b.PhysAsExtraColdPct), DiffPolarity(0, b.PhysAsExtraColdPct), badge);
                    if (b.PhysAsExtraLightningPct != 0)
                        EmitStatLine("bosses", bossKey, entity, L("Физ. урон как доп. молния", "Phys as Extra Lightning"), "0%", SignedPct(b.PhysAsExtraLightningPct), DiffPolarity(0, b.PhysAsExtraLightningPct), badge);
                    if (b.PhysAsExtraChaosPct != 0)
                        EmitStatLine("bosses", bossKey, entity, L("Физ. урон как доп. хаос", "Phys as Extra Chaos"), "0%", SignedPct(b.PhysAsExtraChaosPct), DiffPolarity(0, b.PhysAsExtraChaosPct), badge);
                }
            }

            if (diffMon.LeagueMechanics is { Count: > 0 })
            {
                foreach (var meta in DifficultyLeagueDetector.Mechanics)
                {
                    if (!diffMon.LeagueMechanics.TryGetValue(meta.Key, out var lp) || lp is null || lp.IsDefault) continue;
                    string entity = L(meta.NameRu, meta.NameEn);
                    string badge = L("Лиговая механика", "League Mechanic");
                    if (Math.Abs(lp.HpPct - 100.0) > 1e-6)
                        EmitStatLine("leagues", meta.Key, entity, L("Здоровье", "Life"), "100%", $"{Number(lp.HpPct)}%", DiffPolarity(100.0, lp.HpPct), badge);
                    if (Math.Abs(lp.DamagePct - 100.0) > 1e-6)
                        EmitStatLine("leagues", meta.Key, entity, L("Урон", "Damage"), "100%", $"{Number(lp.DamagePct)}%", DiffPolarity(100.0, lp.DamagePct), badge);
                    if (lp.SpeedPct != 0)
                        EmitStatLine("leagues", meta.Key, entity, L("Скорость", "Speed"), "0%", SignedPct(lp.SpeedPct), DiffPolarity(0, lp.SpeedPct), badge);
                    if (lp.AllEleResPct != 0)
                        EmitStatLine("leagues", meta.Key, entity, L("Сопротивления стихиям", "Elemental Resistances"), "0%", SignedPct(lp.AllEleResPct), DiffPolarity(0, lp.AllEleResPct), badge);
                    if (lp.ChaosResPct != 0)
                        EmitStatLine("leagues", meta.Key, entity, L("Сопротивление хаосу", "Chaos Resistance"), "0%", SignedPct(lp.ChaosResPct), DiffPolarity(0, lp.ChaosResPct), badge);
                    if (lp.CritChancePct != 0)
                        EmitStatLine("leagues", meta.Key, entity, L("Шанс критического удара", "Critical Strike Chance"), "0%", SignedPct(lp.CritChancePct), DiffPolarity(0, lp.CritChancePct), badge);
                    if (lp.CritMultiPct != 0)
                        EmitStatLine("leagues", meta.Key, entity, L("Множитель критического удара", "Critical Strike Multiplier"), "0%", SignedPct(lp.CritMultiPct), DiffPolarity(0, lp.CritMultiPct), badge);
                }
            }
        }
        Group("campaign", L("Кампания и развитие", "Campaign and Progression"), "⚑");
        Compare(new CampaignProgressionConfig(), s.Difficulty.Campaign with { QuestGemsAllClasses = false });
        if (s.Difficulty.Campaign is { Enabled: true, QuestGemsAllClasses: true })
        {
            string questName = L("Квестовые камни всех классов · только GemColour 1–4", "Quest gems for all classes · GemColour 1–4 only");
            string detail = QuestGemsAllClassesEngine.Describe(questStatus, ru) + " · " + ProcessSettingsScope.Text(ru);
            string kind = questStatus == "active" ? "new" : "neutral";
            Sections[^1].Entries.Add(new(questName, L("Выкл.", "Off"), detail, kind, null, L("Кампания", "Campaign")));
            AddAdmin("campaign", "campaign", "", "dcQuestGems", questName, detail, kind);
        }
        Compare(new ParagonConfig(), s.Difficulty.Paragon, L("Парагон", "Paragon"));
        Compare(new SkipCampaignConfig(), s.SkipCampaign, s.SkipCampaign.PerCharacterRewards
            ? L("Пропуск кампании · награды на персонажа", "Skip Campaign · rewards per character")
            : L("Пропуск кампании · награды раз на аккаунт и лигу", "Skip Campaign · rewards once per account and league"));
        if (s.EffectiveConvenience.AnyActive)
        {
            var convEff = s.EffectiveConvenience.AutoLevelGems
                ? s.EffectiveConvenience
                : s.EffectiveConvenience with
                {
                    AutoLevelProtectCwdtLinks = true,
                    AutoLevelDelaySeconds = 0,
                    AutoLevelDefaultCaps = new(StringComparer.OrdinalIgnoreCase),
                };
            if (!convEff.UnlockThirdRingSlot) convEff = convEff with { AutoRescueRing3OnDisable = true };
            if (!convEff.UniversalMapKillCounter) convEff = convEff with { AllowKillCounterCommand = true, LargeMapKillCounter = false };
            // Only the pre-existing public settings belong in the portal's change list.
            static ConvenienceConfig PublicConvenience(ConvenienceConfig c) => new()
            {
                SuppressShroudWalker = c.SuppressShroudWalker,
                AutoOpenCampaignDoors = c.AutoOpenCampaignDoors,
                UnlockThirdRingSlot = c.UnlockThirdRingSlot,
                AutoRescueRing3OnDisable = c.AutoRescueRing3OnDisable,
                UniversalMapKillCounter = c.UniversalMapKillCounter,
                LargeMapKillCounter = c.LargeMapKillCounter,
                AllowKillCounterCommand = c.AllowKillCounterCommand,
                AutoLevelGems = c.AutoLevelGems,
                AutoLevelProtectCwdtLinks = c.AutoLevelProtectCwdtLinks,
                AutoLevelDelaySeconds = c.AutoLevelDelaySeconds,
                AutoLevelDefaultCaps = c.AutoLevelDefaultCaps,
                FixAct4GrandArena = c.FixAct4GrandArena,
                FixAct4AscentPortal = c.FixAct4AscentPortal,
                FixNaturalMapTierDrops = c.FixNaturalMapTierDrops,
            };
            Compare(new ConvenienceConfig(), PublicConvenience(convEff), L("Удобство кампании", "Campaign Convenience"));
        }
        Group("fastcampaign", L("Ускоренная кампания · только боевые зоны актов 1–10", "Fast Campaign · Acts 1–10 combat areas only"), "»");
        Compare(new FastCampaignConfig(), s.FastCampaign);
        if (s.Cosmetics.AnyActive)
        {
            Group("cosmetics", L("MTX и питомцы", "MTX and Pets"), "✥");
            var defCosm = new CosmeticsPetsConfig();
            if (s.Cosmetics.Drops.Enabled)
                Compare(defCosm.Drops, s.Cosmetics.Drops, L("Косметика · 1 бросок по лучшему шансу, вес источника 1/N, первые питомцы отдельно", "Cosmetics · 1 best-chance roll, source weight 1/N, separate first-pet boost"));
            if (s.Cosmetics.CharacterModel.Enabled)
                Compare(defCosm.CharacterModel, s.Cosmetics.CharacterModel, L("Модель персонажа", "Character model"),
                    originSub: "cosmetics:model");
            if (s.Cosmetics.Pets is { Enabled: true } pets)
            {
                const string owner = "cosmetics:pets";
                var stockPet = defCosm.Pets with { NoPetAura = false };
                Compare(stockPet, pets with { ItemRules = new(), MapFilter = stockPet.MapFilter, NoPet = stockPet.NoPet,
                    FreeMode = stockPet.FreeMode, Profiles = stockPet.Profiles }, L("Питомцы и автосбор", "Pets & Auto-Loot"),
                    originSub: owner);
                Compare(0, pets.ItemRules.Count, L("Автосбор · число правил", "Auto-loot · item rule count"),
                    originSub: owner, navTarget: "ItemRules");
                Compare(stockPet.NoPet, pets.NoPet, L("Питомцы · NoPet", "Pets · NoPet"), originSub: owner, navTarget: "NoPet");
                string inactive = L(" (неактивен)", " (inactive)");
                bool free = pets.ProgressionMode == "free";
                Compare(stockPet.FreeMode, pets.FreeMode, L("Питомцы · Free", "Pets · Free") + (free ? "" : inactive),
                    originSub: owner, navTarget: "FreeMode");
                for (int i = 0; i < Math.Min(stockPet.Profiles.Count, pets.Profiles.Count); ++i)
                {
                    string tier = $"T{i}";
                    Compare(stockPet.Profiles[i], pets.Profiles[i], L("Питомцы · ", "Pets · ") + tier + (free ? inactive : ""),
                        originSub: owner, navTarget: tier);
                }
            }
        }
        if (s.Challenges.Enabled)
        {
            Group("challenges", L("Испытания", "Challenges"), "★");
            var challengeSection = Sections[^1];
            Compare(new ChallengesConfig(), s.Challenges with
            {
                ActiveRotation = LocalizeRotation(s.Challenges.ActiveRotation),
                Challenges = [],
                Milestones = [],
            });
            string FormatChallengeRewards(IReadOnlyList<ChallengeReward> rewards)
            {
                if (rewards is null || rewards.Count == 0) return L("Нет наград", "No rewards");
                var parts = new List<string>(rewards.Count);
                foreach (var r in rewards)
                {
                    if (string.Equals(r.Type, "gold", StringComparison.OrdinalIgnoreCase))
                    {
                        parts.Add($"{Number(r.Amount)} {L("золота", "Gold")}");
                        continue;
                    }
                    string fallbackName = loot?.ItemById(r.Target)?.Name ?? Words(r.Target);
                    string label;
                    if (!string.IsNullOrWhiteSpace(r.Label))
                    {
                        string trimmed = r.Label.Trim();
                        label = ru ? trimmed : SanitizeEnglishText(trimmed, fallbackName);
                    }
                    else
                    {
                        label = ru ? fallbackName : SanitizeEnglishText(fallbackName, "Reward");
                    }
                    parts.Add(r.Amount > 1 ? $"{Number(r.Amount)}× {label}" : label);
                }
                return string.Join(", ", parts);
            }
            string FormatChallengeCondition(ChallengeDef ch)
            {
                string f = (ch.OptionalFilter ?? "").Trim();
                string filterWords = ru ? Words(f) : SanitizeEnglishText(Words(f), "Target");
                string cond = ch.ConditionType.ToLowerInvariant() switch
                {
                    "reach_level" => L($"Уровень {Number(ch.TargetValue)}", $"Level {Number(ch.TargetValue)}"),
                    "reach_paragon" => L($"Парагон {Number(ch.TargetValue)}", $"Paragon {Number(ch.TargetValue)}"),
                    "kill_monsters" => f.ToLowerInvariant() switch
                    {
                        "rare" => L($"Редкие монстры: {Number(ch.TargetValue)}", $"Rare monsters: {Number(ch.TargetValue)}"),
                        "map_boss" => L($"Боссы карт: {Number(ch.TargetValue)}", $"Map bosses: {Number(ch.TargetValue)}"),
                        "pinnacle" => L($"Пиннакл-боссы: {Number(ch.TargetValue)}", $"Pinnacle bosses: {Number(ch.TargetValue)}"),
                        "uber" => L($"Убер-боссы: {Number(ch.TargetValue)}", $"Uber bosses: {Number(ch.TargetValue)}"),
                        "league_boss" => L($"Боссы лиг: {Number(ch.TargetValue)}", $"League bosses: {Number(ch.TargetValue)}"),
                        _ => L($"Монстры: {Number(ch.TargetValue)}", $"Monsters: {Number(ch.TargetValue)}"),
                    },
                    "kill_boss_id" => L($"Босс ({filterWords}): {Number(ch.TargetValue)}", $"Boss ({filterWords}): {Number(ch.TargetValue)}"),
                    "complete_maps" => int.TryParse(f, out int minT) && minT > 1
                        ? L($"Карты T{minT}+: {Number(ch.TargetValue)}", $"Maps T{minT}+: {Number(ch.TargetValue)}")
                        : L($"Карты Атласа: {Number(ch.TargetValue)}", $"Atlas maps: {Number(ch.TargetValue)}"),
                    "corrupt_items" => L($"Осквернение: {Number(ch.TargetValue)}", $"Corruptions: {Number(ch.TargetValue)}"),
                    "use_currency" => string.IsNullOrEmpty(f)
                        ? L($"Валюта: {Number(ch.TargetValue)}", $"Currency used: {Number(ch.TargetValue)}")
                        : $"{filterWords}: {Number(ch.TargetValue)}",
                    "drop_uniques" => L($"Уники: {Number(ch.TargetValue)}", $"Unique drops: {Number(ch.TargetValue)}"),
                    "delve_depth" => L($"Глубина Delve: {Number(ch.TargetValue)}", $"Delve depth: {Number(ch.TargetValue)}"),
                    "playtime_hours" => L($"Время в игре: {Number(ch.TargetValue)} ч", $"Playtime: {Number(ch.TargetValue)}h"),
                    "quest_flag" => L($"Задание ({filterWords})", $"Quest ({filterWords})"),
                    _ => L($"Цель: {Number(ch.TargetValue)}", $"Target: {Number(ch.TargetValue)}"),
                };
                return $"{cond} (+{ch.Points} {L("очк.", "pts")})";
            }
            foreach (var ch in s.Challenges.Challenges.OrderBy(c => c.SortOrder).ThenBy(c => c.Id, StringComparer.Ordinal))
            {
                string title = ru
                    ? (string.IsNullOrWhiteSpace(ch.TitleRu) ? ch.TitleEn : ch.TitleRu)
                    : EnglishLabel(ch.TitleEn, EnglishLabel(ch.Id, "Challenge"));
                if (string.IsNullOrWhiteSpace(title)) title = ru ? ch.Id : EnglishLabel(ch.Id, "Challenge");
                string cond = FormatChallengeCondition(ch);
                string rew = FormatChallengeRewards(ch.Rewards);
                string after = $"{cond} · {rew}";
                if (!string.Equals(ch.Status, "hidden", StringComparison.OrdinalIgnoreCase))
                    challengeSection.Entries.Add(new(title, "—", after, "new", null, L("Достижения", "Challenges")));
                AddAdmin("challenges", "challenges", "builder", ch.Id, title, after, "new");
            }
            foreach (var ms in s.Challenges.Milestones)
            {
                string title = ru
                    ? (string.IsNullOrWhiteSpace(ms.TitleRu) ? ms.TitleEn : ms.TitleRu)
                    : EnglishLabel(ms.TitleEn, EnglishLabel(ms.Id, "Milestone"));
                if (string.IsNullOrWhiteSpace(title)) title = ru ? ms.Id : EnglishLabel(ms.Id, "Milestone");
                string metric = string.Equals(ms.Metric, "points", StringComparison.OrdinalIgnoreCase)
                    ? L($"{Number(ms.Threshold)} очк.", $"{Number(ms.Threshold)} pts")
                    : L($"{Number(ms.Threshold)} дост.", $"{Number(ms.Threshold)} challenges");
                string after = $"{metric} · {FormatChallengeRewards(ms.Rewards)}";
                challengeSection.Entries.Add(new(title, "—", after, "new", null, L("Вехи достижений", "Challenge Milestones")));
                AddAdmin("challenges", "challenges", "milestones", ms.Id, title, after, "new");
            }
        }
        Group("players", L("Статистика и команды", "Statistics and Commands"), "Σ");
        var stock = new LadderConfig();
        Compare(stock.Enabled, s.Ladder.Enabled, L("Рейтинг", "Ladder"));
        Compare(stock.AutoSnapshotsEnabled, s.Ladder.AutoSnapshotsEnabled, L("Автоснимки рейтинга", "Automatic ladder snapshots"));
        Compare(stock.LeagueStartUtc, s.Ladder.LeagueStartUtc, L("Старт лиги", "League start"));
        Compare(false, access.CommandFirewallEnabled && !access.EmptyAdminsSafetyActive, L("Ограничения команд", "Command restrictions"));
        foreach (var cmd in new[] { "bs_stats", "skipcampaign", "challenges", "synth_reroll", "idols", "pet", "wildwood", "bug" })
            Compare(true, AccessControl.GuestCommandAllowed(access, cmd), "/" + cmd);
        string respecMode = AccessControl.NormalizeRespecCommandAccess(access.RespecCommandAccess);
        if (respecMode != "off")
        {
            string afterLabel = respecMode == "all" ? L("Все игроки", "All players") : L("Только админы", "Admins only");
            Sections[^1].Entries.Add(new(
                "/bs_respec, /bs_respec_atlas",
                L("Выкл", "Off"),
                afterLabel,
                "buff",
                null,
                L("Игровые команды", "In-Game Commands")));
            AddAdmin("access", "access", "firewall", "respec", L("Команды сброса (/bs_respec)", "Respec commands (/bs_respec)"),
                $"{L("Выкл", "Off")} → {afterLabel}", "buff");
        }
        if (InGameText.Normalize(access.InGameLanguage) == "ru")
        {
            Sections[^1].Entries.Add(new(
                L("Язык игрового чата мода", "Mod in-game chat language"),
                "English",
                L("Русский", "Russian"),
                "neutral",
                null,
                L("Игровые команды", "In-Game Commands")));
            AddAdmin("access", "access", "firewall", "ingame-lang", L("Язык игрового чата", "In-game chat language"),
                $"English → {L("Русский", "Russian")}", "neutral");
        }
        if (s.EffectiveChatHub is { Enabled: true } chatHub)
        {
            var chatParts = new List<string>(5);
            if (chatHub.AutoJoinGlobal) chatParts.Add($"Global #{chatHub.DefaultGlobalChannel}");
            if (chatHub.AutoJoinTrade) chatParts.Add($"Trade ${chatHub.DefaultTradeChannel}");
            chatParts.Add(chatHub.MergeLanguages
                ? L("общие языковые комнаты", "merged language rooms")
                : L("раздельные языковые комнаты", "separate language rooms"));
            if (chatHub.AutoJoinOnSay) chatParts.Add(L("автовход при сообщении", "auto-join on say"));
            if (chatHub.AllowWhisperAcrossLanguages) chatParts.Add(L("межъязыковые шёпоты", "cross-language whispers"));
            string chatAfter = string.Join(" · ", chatParts);
            Sections[^1].Entries.Add(new(
                L("Серверный чат-хаб", "Server chat hub"),
                L("Выкл.", "Off"),
                chatAfter,
                "buff",
                null,
                L("Игровой чат (Global / Trade)", "In-Game Chat (Global / Trade)")));
            AddAdmin("access", "access", "firewall", "chatHubCard",
                L("Игровой чат (Global / Trade)", "In-Game Chat (Global / Trade)"),
                $"{L("Выкл.", "Off")} → {chatAfter}", "buff");
        }
        if (s.EffectiveDropFeed is { Enabled: true } dropFeed)
        {
            var dfParts = new List<string>(16);
            if (dropFeed.AnnounceInChat) dfParts.Add(L("чат игры", "in-game chat"));
            if (dropFeed.PublishToWebFeed && dropFeed.ShowOnPortal) dfParts.Add(L("веб и портал", "web & portal"));
            else if (dropFeed.PublishToWebFeed) dfParts.Add(L("веб-лента", "web feed"));
            if (dropFeed.IncludeUniques) dfParts.Add(L($"уники T0–T{dropFeed.MaxUniqueTier}", $"uniques T0-T{dropFeed.MaxUniqueTier}"));
            if (dropFeed.IncludeUniqueAllowlistEnabled && dropFeed.IncludeUniqueAllowlist.Count > 0)
                dfParts.Add(L($"топ-уники ({dropFeed.IncludeUniqueAllowlist.Count})", $"chase uniques ({dropFeed.IncludeUniqueAllowlist.Count})"));
            if (dropFeed.IncludeUberUniques) dfParts.Add(L("убер-уники", "uber uniques"));
            if (dropFeed.IncludeBossUniques) dfParts.Add(L("босс-уники", "boss uniques"));
            if (dropFeed.IncludeFoulbornAndVestigial) dfParts.Add("Foulborn / Vestigial");
            if (dropFeed.IncludeReliquaryKeys) dfParts.Add(L("ключи и Valdo", "reliquary keys & Valdo"));
            if (dropFeed.IncludeUberFragments) dfParts.Add(L("убер-фрагменты", "uber fragments"));
            if (dropFeed.IncludeIdols) dfParts.Add(L("идолы", "idols"));
            if (dropFeed.IncludeLeagueSpecial) dfParts.Add(L("тату / знамения / Allflame", "tattoos / omens / Allflame"));
            if (dropFeed.IncludeAwakenedAndFoil) dfParts.Add("Awakened / Foil");
            if (dropFeed.IncludeHighLevelGems) dfParts.Add(L("камни 21/20+", "21/20+ gems"));
            if (dropFeed.IncludeCosmetics) dfParts.Add(L("косметика / MTX", "cosmetics / MTX"));
            if (dropFeed.IncludeSixLinks) dfParts.Add("6L");
            if (dropFeed.IncludeFractured) dfParts.Add(L("фрактур", "fractured"));
            if (dropFeed.IncludeSynthesised) dfParts.Add(L("синтез", "synthesised"));
            if (dropFeed.IncludeInfluencedDoubleCorrupt) dfParts.Add(L("2×оскв. / Heist", "double-corrupt / Heist"));
            if (dropFeed.IncludeRareJewelsAndMaps) dfParts.Add(L("T17 / самоцветы", "T17 / jewels"));
            if (dropFeed.IncludeCurrencyAllowlist.Count > 0) dfParts.Add(L($"валюта ({dropFeed.IncludeCurrencyAllowlist.Count})", $"currency ({dropFeed.IncludeCurrencyAllowlist.Count})"));
            if (dropFeed.IncludeCardAllowlist.Count > 0) dfParts.Add(L($"карты ({dropFeed.IncludeCardAllowlist.Count})", $"cards ({dropFeed.IncludeCardAllowlist.Count})"));
            if (dropFeed.IncludeScarabAllowlist.Count > 0) dfParts.Add(L($"скарабеи ({dropFeed.IncludeScarabAllowlist.Count})", $"scarabs ({dropFeed.IncludeScarabAllowlist.Count})"));
            string dfAfter = dfParts.Count > 0 ? string.Join(" · ", dfParts) : L("Вкл.", "On");
            Sections[^1].Entries.Add(new(
                L("Объявления редкого дропа", "Rare drop announcements"),
                L("Выкл.", "Off"),
                dfAfter,
                "buff",
                null,
                L("Лента дропа", "Drop Feed")));
            AddAdmin("challenges", "challenges", "dropfeed", "chSubBtnDropFeed",
                L("Лента дропа", "Drop Feed"),
                $"{L("Выкл.", "Off")} → {dfAfter}", "buff");
        }
        if (s.EffectiveDeathRecap is { Enabled: true } deathRecap)
        {
            var drParts = new List<string>(5);
            string winFmt = deathRecap.WindowSeconds.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            drParts.Add(L($"окно {winFmt} с", $"window {winFmt}s"));
            drParts.Add(L("личный разбор урона и атакующих по /recap", "private damage and attacker summary via /recap"));
            drParts.Add(L("сумма за всё наблюдаемое окно, до 64 строк деталей",
                "totals cover the observed window, up to 64 detail rows"));
            if (deathRecap.ShowOnPortal)
                drParts.Add(deathRecap.PortalDetail switch
                {
                    "summary" => L("на портале только сводка", "portal summary only"),
                    "full" => L("на портале подробности без личных данных Pro", "portal details exclude private Pro data"),
                    _ => L("на портале боевые данные", "combat details on portal"),
                });
            if (deathRecap.MaskAccountNames) drParts.Add(L("маскировка аккаунтов", "masked accounts"));
            if (deathRecap.MaskCharacterNames) drParts.Add(L("маскировка персонажей", "masked characters"));
            drParts.Add(L($"история до {deathRecap.MaxHistoryEntries}", $"history up to {deathRecap.MaxHistoryEntries}"));
            string drAfter = string.Join(" · ", drParts);
            Sections[^1].Entries.Add(new(
                L("Разбор смертей персонажей", "Character death recap"),
                L("Выкл.", "Off"),
                drAfter,
                "buff",
                null,
                L("Разбор смертей", "Death Recap")));
            AddAdmin("challenges", "challenges", "deathrecap", "chSubBtnDeathRecap",
                L("Разбор смертей", "Death Recap"),
                $"{L("Выкл.", "Off")} → {drAfter}", "buff");

            if (deathRecap.ChatEnabled)
            {
                string chatLangLbl = string.Equals(deathRecap.ChatLanguage, "en", StringComparison.OrdinalIgnoreCase)
                    ? L("английский", "English")
                    : L("русский", "Russian");
                string chatAfter = L($"в чат погибшему игроку · язык: {chatLangLbl}", $"private message to dying player · language: {chatLangLbl}");
                Sections[^1].Entries.Add(new(
                    L("Личный разбор смерти", "Private death summary"),
                    L("Выкл.", "Off"),
                    chatAfter,
                    "new",
                    null,
                    L("Разбор смертей", "Death Recap")));
                AddAdmin("challenges", "challenges", "deathrecap", "v1424Title",
                    L("Личный разбор смерти", "Private death summary"),
                    chatAfter, "new");
            }
        }
        if (adminItems is not null)
        {
            if (s.Ladder.HideAccounts.Count > 0)
                AddAdmin("challenges", "challenges", "ladder", "hideAccounts",
                    L("Скрытые аккаунты ладдера", "Hidden ladder accounts"),
                    string.Join(", ", s.Ladder.HideAccounts), "neutral");
            if (s.Ladder.MaxManualSnapshots != stock.MaxManualSnapshots)
                AddAdmin("challenges", "challenges", "ladder", "ldMaxManualInput",
                    L("Лимит ручных снимков", "Max manual snapshots"),
                    $"{stock.MaxManualSnapshots} → {s.Ladder.MaxManualSnapshots}", "neutral");
            if (!s.Ladder.SnapshotMilestonesHours.SequenceEqual(stock.SnapshotMilestonesHours))
                AddAdmin("challenges", "challenges", "ladder", "milestones",
                    L("Расписание снимков ладдера", "Ladder snapshot schedule"),
                    L("Изменено", "Modified"), "neutral");
            if (access.AdminAccounts.Count > 0)
                AddAdmin("access", "access", "firewall", "admins",
                    L("Администраторы сервера", "Server admins"),
                    string.Join(", ", access.AdminAccounts), "neutral");
            if (!new HashSet<string>(access.WhitelistCommands, StringComparer.OrdinalIgnoreCase).SetEquals(AccessConfig.DefaultWhitelist)
                || !new HashSet<string>(access.BlacklistCommands, StringComparer.OrdinalIgnoreCase).SetEquals(AccessConfig.DefaultBlacklist))
                AddAdmin("access", "access", "firewall", "firewallRules",
                    L("Правила команд фаервола", "Firewall command rules"),
                    $"{access.FirewallMode}", "neutral");
        }
        // These settings are private. The guest changelog uses Sections only.
        if (adminItems != null && s.EffectiveAutomation is { ActiveCount: > 0 } automation)
        {
            var a = automation;
            string on = L("Включено", "Enabled");
            if (a.AutoFlask) AddAdmin("difficulty", "difficulty", "flasks", "bsAutoFlasks",
                L("Автофлаконы", "AutoFlask"), L($"Жизнь {a.LifePercent}% · мана {a.ManaPercent}%",
                $"Life {a.LifePercent}% · mana {a.ManaPercent}%"), "new");
            if (a.NoLevelReq) AddAdmin("campaign", "qol", "", "bsAutoGround",
                L("Экипировка без требования уровня", "Equipment level bypass"), on, "new");
            if (a.UniqueTracker) AddAdmin("challenges", "challenges", "dropfeed", "bsAutoUniques",
                L("Личная коллекция", "Private collection"), "/bs_uniques", "new");
            if (a.PickupValue) AddAdmin("gamba", "gamba", "rates", "bsAutoPrices",
                L("Цена при подборе", "Pickup value"), on, "new");
            if (a.CurrencyBonus && a.CurrencyRate > 0) AddAdmin("loot", "loot", "", "bsAutoCurrency",
                L("Дополнительная валюта", "Bonus currency"), $"{a.CurrencyId} ×{a.CurrencyRate:G}", "new");
            if (a.CampaignMaps && a.MapChance > 0) AddAdmin("loot", "loot", "favoured", "bsAutoMaps",
                L("Карты в актах 8–10", "Maps in Acts 8–10"), $"T1 · {a.MapChance:G}%", "new");
            if (a.Magnet) AddAdmin("campaign", "qol", "", "bsAutoGround",
                L("Магнит", "Magnet"), $"/bs_loot magnet · {a.Radius} / {a.Batch}", "new");
            if (a.Merge) AddAdmin("campaign", "qol", "", "bsAutoGround",
                L("Слияние на земле", "Ground merging"), $"/bs_loot merge · {a.Radius} / {a.Batch}", "new");
        }
        if (adminItems != null)
        {
            if (s.EffectivePolish.AnyActive) AddPolishChanges(s.EffectivePolish, adminItems);
            var qol = s.EffectiveConvenience;
            void Qol(string key, string title, string detail) => AddAdmin("campaign", "qol", "", key, title, detail, "new");
            var hh = new List<string>();
            if (qol.SuppressIcePrison) hh.Add("Ice Prison");
            if (qol.SuppressTemporalBubble) hh.Add("Temporal Bubble");
            if (qol.SuppressEchoist) hh.Add("Echoist");
            if (qol.SuppressManaSiphoner) hh.Add("Mana Siphoner");
            if (qol.SuppressMagmaBarrier) hh.Add("Magma Barrier");
            if (qol.SuppressTrickster) hh.Add("Trickster");
            if (hh.Count > 0) Qol("HeadhunterFilter", L("Фильтр украденных свойств", "Stolen modifier filter"), string.Join(", ", hh));
            if (qol.CharacterSizeEnabled)
                Qol("CharacterSize", L("Размер персонажа", "Character size"), qol.FixedVisualScale
                    ? L("Фиксированный · 100%", "Fixed · 100%") : L("Потолок", "Cap") + $" · {qol.MaxVisualScalePct}%");
            if (qol.GoldPickupMultiplier > 1)
                Qol("GoldPickupMultiplier", L("Радиус подбора золота", "Gold pickup radius"), $"×{qol.GoldPickupMultiplier:G}");
            var map = new List<string>();
            if (qol.FullMapReveal) map.Add(L("Вся карта", "Full reveal"));
            if (qol.RareMonsterRadar) map.Add(L("Редкие", "Rare"));
            if (qol.UniqueMonsterRadar) map.Add(L("Уникальные", "Unique"));
            if (qol.GroundItemViewMultiplier > 1) map.Add(L("Предметы", "Ground items") + $" ×{qol.GroundItemViewMultiplier:G}");
            if (map.Count > 0) Qol("MapRadar", L("Мини-карта и радар", "Minimap and radar"), string.Join(", ", map));
            var opens = new List<string>();
            if (qol.AutoOpenMapDoors) opens.Add(L("Двери карт", "Map doors"));
            if (qol.AutoOpenChests) opens.Add(L("Сундуки", "Chests"));
            if (qol.AutoOpenBreakables) opens.Add(L("Бочки", "Breakables"));
            if (opens.Count > 0 || qol.AutoOpenCampaignDoors && qol.AutoOpenRadius != 30)
            {
                opens.Add(L($"{qol.AutoOpenRadius} клеток", $"{qol.AutoOpenRadius} cells"));
                Qol("AutoOpen", L("Автооткрытие", "Auto-open"), string.Join(", ", opens));
            }
            if (s.Cosmetics.Pets is { Enabled: true, MapFilter: { Enabled: true } filter })
            {
                var maps = new List<string> { $"T{filter.MinMapTier}+" };
                if (filter.Normal) maps.Add(L("Обычные", "Normal"));
                if (filter.Magic) maps.Add(L("Волшебные", "Magic"));
                if (filter.Rare) maps.Add(L("Редкие", "Rare"));
                if (filter.Unique) maps.Add(L("Уникальные", "Unique"));
                if (filter.Corrupted) maps.Add(L("Осквернённые", "Corrupted"));
                if (filter.Guardian) maps.Add(L("Хранители", "Guardians"));
                if (filter.Nightmare) maps.Add(L("Кошмар", "Nightmare"));
                if (filter.SkipBlightedMaps) maps.Add(L("Без Скверны", "Skip blighted"));
                if (filter.SkipDeliriousMaps) maps.Add(L("Без Делириума", "Skip delirious"));
                if (filter.ExpeditionLogbooks) maps.Add(L("Журналы экспедиции", "Expedition logbooks"));
                if (filter.HeistContracts) maps.Add(L("Контракты", "Contracts"));
                if (filter.HeistBlueprints) maps.Add(L("Чертежи", "Blueprints"));
                if (filter.DeepwaterCharts) maps.Add(L("Глубоководные карты", "Deepwater charts"));
                AddAdmin("cosmetics", "cosmetics", "pets", "MapFilter", L("Фильтр карт питомца", "Pet map filter"), string.Join(", ", maps), "new");
            }
            if (MercenaryConfig.ReadFromV14(s.EffectiveV14) is { Enabled: true, CampaignLevelGate: int gate }
                && gate != MercenaryConfig.VanillaLevelGate)
                AddAdmin("leagues", "leagues", "mercenary/trarthus", "v1439", L("Лимит уровня в кампании", "Campaign level gate"),
                    gate == 100 ? L("Без ограничения", "Unrestricted") : $"+{gate}", "new");
        }
        if (adminItems != null && MercenaryConfig.ReadFromV14(s.EffectiveV14) is { Enabled: true, ExileDuel: true } exile)
            AddAdmin("leagues", "leagues", "mercenary/trarthus", "v1439", L("Дуэль изгнания", "Exile duel"),
                L($"Встреч · {exile.ExileDuration}", $"Encounters · {exile.ExileDuration}"), "new");
        if (adminItems != null && s.EffectiveOutfits is { Enabled: true } wardrobe)
            AddAdmin("cosmetics", "cosmetics", "collection", "bsOutfits", L("Личные образы", "Private outfits"),
                L($"До {wardrobe.MaxOutfitsPerAccount} образов на аккаунт", $"Up to {wardrobe.MaxOutfitsPerAccount} outfits per account"), "new");
        if (adminItems != null && s.StashAffinitiesActive)
            AddAdmin("campaign", "qol", "deposit", "v1448Title", L("Правила личного тайника", "Personal stash rules"),
                L("Активны правила распределения предметов", "Item routing rules are enabled"), "new");
        if (adminItems != null && s.EffectiveStashCommands is { Requested: not StashAction.None } commands)
        {
            var selected = new List<string>();
            if (commands.EnableDeposit) selected.Add("/bs_deposit");
            if (commands.EnableSort) selected.Add("/bs_sort");
            if (commands.EnableIdentify) selected.Add("/bs_id " + (commands.FreeIdentify
                ? L("(бесплатно)", "(free)") : L("(1 свиток мудрости)", "(1 Scroll of Wisdom)")));
            if (commands.EnableMapUpgrade) selected.Add("/bs_maps_upgrade");
            if (commands.EnablePortal) selected.Add("/bs_portal " + (commands.FreePortal
                ? L("(бесплатно)", "(free)") : L("(платный режим заблокирован)", "(paid mode blocked)")));
            if (commands.EnableShiftCurrencyTab) selected.Add(L("Shift для валюты", "Shift for currency"));
            AddAdmin("campaign", "qol", "deposit", "v1448Title", L("Команды инвентаря", "Inventory commands"),
                string.Join(", ", selected), "new");
        }
        if (adminItems != null && s.EffectiveTreeMultipliers is { Active: true } points)
            AddAdmin("campaign", "qol", "progression", "bsTreeMultipliers", L("Множители очков", "Tree point multipliers"),
                L($"Уровень ×{points.Level}, книги ×{points.Books}, восхождение ×{points.Ascendancy}, Диколесье ×{points.Wildwood}, Атлас ×{points.Atlas}",
                    $"Level ×{points.Level}, books ×{points.Books}, Ascendancy ×{points.Ascendancy}, Wildwood ×{points.Wildwood}, Atlas ×{points.Atlas}"), "new");
        if (adminItems != null && s.EffectiveSandbox.ToolsEnabled)
        {
            AddAdmin("campaign", "qol", "skip", "bsSandboxRoster", L("Тестовый ростер", "Test roster"),
                L("Предпросмотр имён, свободных мест и очков без создания персонажей.",
                    "Preview names, available slots and points without creating characters."), "new");
            AddAdmin("access", "access", "tools", "bsCharacterTools", L("Инструменты персонажа", "Character tools"),
                L("Только для администратора в выделенной тестовой лиге.",
                    "Only for an administrator in the dedicated test league."), "new");
        }
        if (adminItems != null && s.EffectiveSandbox.Enabled)
            AddAdmin("access", "access", "stash", "v1436", L("Копирование из тайника", "Copy on withdrawal"),
                L("Только администратор в изолированной тестовой лиге. Одна копия на ID исходника.",
                    "Admin only in an isolated test league. One copy per source ID."), "new");
        if (adminItems != null && s.EffectiveSaveStates.Enabled)
            AddAdmin("access", "access", "save-states", "v1450Title",
                L("Снимки персонажей и тайников", "Character and stash save states"),
                L("Включено. Только офлайн, с проверкой изменений и резервной копией перед восстановлением.",
                    "Enabled. Offline only, with a diff and automatic backup before restore."), "new");
        if (adminItems != null && s.EffectiveSpectres is { Enabled: true } library)
            AddAdmin("campaign", "players", "spectres", "bsSpectres", L("Библиотека спектров", "Spectre library"),
                L($"/spectres · до {library.Quota} записей на персонажа · расчётный DPS",
                    $"/spectres · up to {library.Quota} entries per character · estimated DPS"), "new");
        if (adminItems != null && s.EffectiveNamesmith is { Enabled: true } names)
        {
            if (names.AllowItemRename) AddAdmin("campaign", "qol", "qol", "bsNamesmith", "Namesmith · /rename",
                L("Только редкие предметы, до 40 символов", "Rare items only, up to 40 characters"), "new");
            if (names.NameRareItems) AddAdmin("campaign", "qol", "qol", "bsNamesmith", L("Имена редких предметов", "Rare item names"),
                $"{names.ItemChancePct}%", "new");
            if (names.NameRareMonsters) AddAdmin("campaign", "qol", "qol", "bsNamesmith", L("Имена редких монстров", "Rare monster names"),
                $"{names.MonsterChancePct}%", "new");
        }
        if (adminItems != null && s.EffectiveSentinel is { Enabled: true } sentinel)
            AddAdmin("leagues", "leagues", "", "bsSentinel", L("Усиление Sentinel", "Sentinel Empower"),
                L($"Целей до {sentinel.Targets} · урон +{sentinel.DamagePct}% · скорость +{sentinel.SpeedPct}% · добыча ×{sentinel.Quantity:G} · опыт ×{sentinel.Experience:G}",
                  $"Up to {sentinel.Targets} targets · damage +{sentinel.DamagePct}% · speed +{sentinel.SpeedPct}% · drops ×{sentinel.Quantity:G} · XP ×{sentinel.Experience:G}"), "new");
        if (adminItems != null && s.EffectiveTargeted is { ActiveCount: > 0 } drops)
        {
            if (drops.BlightActive)
                foreach (var chest in BlightDrops.Catalog)
                    if (drops.BlightMultipliers.TryGetValue(chest.Suffix, out double multiplier))
                        AddAdmin("loot", "loot", "monsters", "bsDropBlight",
                            L("Скверна · ", "Blight · ") + L(chest.Ru, chest.En), $"×{multiplier:G}", "new");
            if (drops.RottingActive)
                AddAdmin("loot", "loot", "monsters", "bsDropBlight", "Rotting Legion", $"{drops.RottingChancePct:G}%", "new");
            if (drops.BossesActive)
                foreach (var boss in LegacyBossDrops.Rows)
                    if (drops.BossChances.TryGetValue(boss.Key, out double pct))
                        AddAdmin("loot", "loot", "bosses", "bsDropBosses", boss.Unique,
                            $"{boss.VarietyId.Split('/')[^1]} · {pct:G}%", "new");
            if (drops.ShippingActive)
            {
                void Shipping(string name, double rate)
                {
                    if (rate > 0) AddAdmin("leagues", "leagues", "settlers/calculations", "bsDropShipping",
                        L("Поставки · ", "Shipping · ") + name, $"{rate:G}%", "new");
                }
                Shipping(ShippingDrops.Alliance, drops.AllianceChancePct);
                Shipping(ShippingDrops.Tale, drops.TaleChancePct);
                Shipping(ShippingDrops.Masterwork, drops.MasterworkChancePct);
            }
        }
        if (adminItems != null && s.EffectiveItemRules is { ActiveCount: > 0 } rules)
        {
            if (rules.Affixes) AddAdmin("crafting", "crafting", "pools", "bsClassAffixes", L("Лимиты аффиксов", "Affix limits"),
                string.Join(" · ", rules.Classes.Where(c => c.Prefix != 0 || c.Suffix != 0)
                    .Select(c => $"{c.ItemClass} {c.Prefix:+0;-0;0}/{c.Suffix:+0;-0;0}")), "new");
            if (rules.Caps) AddAdmin("campaign", "qol", "limits", "bsJewelCaps", L("Лимиты самоцветов", "Jewel limits"),
                ProcessSettingsScope.Text(ru) + " · " + string.Join(", ", rules.Jewels.Select(j => $"{j.Key} = {j.Limit}")), "new");
            if (rules.Attributes) AddAdmin("difficulty", "difficulty", "formulas", "bsAttributeRates",
                L("Бонусы атрибутов", "Attribute bonuses"),
                $"STR ×{rules.Rates.Life:G}/×{rules.Rates.Damage:G} · DEX ×{rules.Rates.Accuracy:G}/×{rules.Rates.Evasion:G} · INT ×{rules.Rates.Mana:G}/×{rules.Rates.Shield:G}", "new");
            if (rules.Standing) AddAdmin("difficulty", "difficulty", "formulas", "bsStanding",
                L("Классы и пороговые бонусы", "Class and threshold bonuses"), L("Правил", "Rules") + $" · {rules.Bonuses.Count(b => b.Value != 0)}", "new");
            if (rules.Anywhere) AddAdmin("uniques", "uniques", "", "bsAnywhere", L("Общий пул уников", "Global unique pool"),
                $"T0–T5 · {rules.Chance:G}% · " + L("Исключения", "Exceptions") + $" {rules.Exceptions.Length}", "new");
            if (rules.Foulborn) AddAdmin("uniques", "uniques", "", "bsFoulborn",
                L("Замены Foulborn", "Foulborn replacements"), L("Уникальные имена", "Unique names") + $" · {rules.Edits.Length}", "new");
        }
        var v14Entries = V14Registry.Shared.CollectPatchEntries(s.EffectiveV14, ru);
        if (v14Entries.Count > 0)
        {
            Group("v14", L("Расширенные правила", "Extended Rules"), "◈");
            var v14Section = Sections[^1];
            string v14Entity = L("Расширенные правила", "Extended Rules");
            foreach (var entry in v14Entries)
            {
                string title = ru ? entry.TitleRu : entry.TitleEn;
                string detail = ru ? entry.DetailRu : entry.DetailEn;
                v14Section.Entries.Add(new(title, L("Выкл.", "Off"), detail, "new", null, v14Entity));
                AddAdmin(entry.ParentTab, entry.ParentTab, entry.Slug, entry.TargetKey, title, detail, "new");
            }
        }
        Sections.RemoveAll(g => g.Entries.Count == 0);

        void Compare(object baseline, object value, string prefix = "", string? art = null,
            string originSub = "", string navTarget = "") =>
            Walk(JsonSerializer.SerializeToElement(baseline, Options), JsonSerializer.SerializeToElement(value, Options), value is string or bool or int ? prefix : "", "", art,
                value is string or bool or int ? "" : prefix, navTarget: navTarget, originSub: originSub);

        void Walk(JsonElement a, JsonElement b, string label, string field, string? art, string entity = "", PatchSection? target = null, string navTarget = "", string originSub = "")
        {
            if (a.ValueKind != JsonValueKind.Undefined && JsonElement.DeepEquals(a, b)) return;
            if (a.ValueKind == JsonValueKind.Undefined && b.ValueKind == JsonValueKind.Null) return;
            var current = target ?? Sections[^1];
            if (b.ValueKind == JsonValueKind.Object)
            {
                if (current.Id == "crafting" && b.TryGetProperty("ModId", out var modId))
                {
                    var id = modId.GetString() ?? "";
                    var ranges = b.GetProperty("Ranges").Deserialize<List<UniqueStatRange>>() ?? [];
                    var title = Describe(id, ranges);
                    var parts = new List<string>();
                    foreach (var property in b.EnumerateObject())
                    {
                        var val = property.Value;
                        if (property.Name is "ModId" or "Ranges" || val.ValueKind == JsonValueKind.Null) continue;
                        if (val.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var entry in val.EnumerateArray())
                                parts.Add(entry.ValueKind == JsonValueKind.String ? Words(entry.GetString()!) :
                                    Words(entry.GetProperty("Tag").GetString()!) + " × " + Number(entry.GetProperty("Weight").GetDouble()));
                            continue;
                        }
                        if (property.Name == "WeightMultiplier" && val.GetDouble() == 1 ||
                            property.Name == "RemoveFromPool" && val.ValueKind == JsonValueKind.False) continue;
                        var amount = val.ValueKind == JsonValueKind.Number ? Number(val.GetDouble()) : Show(val);
                        parts.Add(Caption(property.Name) + " " + amount);
                    }
                    var detail = parts.Count > 0 ? " · " + string.Join(", ", parts) : "";
                    var added = field == "InjectedMods";
                    string afterVal = title + detail;
                    current.Entries.Add(new(Caption(field), added || ranges.Count == 0 ? "—" : Describe(id, []),
                        afterVal, added ? "new" : "neutral", null, entity));
                    AddAdmin("crafting", "crafting", label.Contains("Synth", StringComparison.OrdinalIgnoreCase) || entity.Contains("Синтез", StringComparison.OrdinalIgnoreCase) ? "synthesis" : "pools",
                        id, title, afterVal, added ? "new" : "neutral");
                    return;
                }
                if (field == "CustomMapStats")
                {
                    var stat = b.GetProperty("StatKey").GetString() ?? "";
                    if (stat.Length == 0 && gems != null) stat = Program.Stats.Name(b.GetProperty("StatId").GetUInt32()) ?? "";
                    var amount = b.GetProperty("Value").GetInt32();
                    string formattedVal = uniques?.Formatter.FormatSingleStat(stat, amount) ?? Stat(stat) + " " + Number(amount);
                    current.Entries.Add(new(Caption(field), "—", formattedVal, "new", null, L("Свойства карт", "Map modifiers")));
                    AddAdmin("leagues", "leagues", "custom", stat, formattedVal, L("Свойства карт", "Map modifiers"), "new");
                    return;
                }
                if (field == "ExtraRewards")
                {
                    var id = b.GetProperty("Target").GetString() ?? "";
                    var reward = loot?.ItemById(id)?.Name ?? Words(id);
                    string afterVal = "×" + Number(b.GetProperty("Amount").GetInt32());
                    current.Entries.Add(new(reward, "—", afterVal,
                        "new", IconCatalog.NormalizeArt(IconCatalog.ByBaseId(id)), Caption(field)));
                    AddAdmin("campaign", "campaign", "skip", id, reward, afterVal, "new");
                    return;
                }
                foreach (var p in b.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal))
                {
                    string key = p.Name;
                    if (key == "Comment" || key == (ru ? "TitleEn" : "TitleRu") || key == (ru ? "DescriptionEn" : "DescriptionRu")) continue;
                    JsonElement old = default;
                    if (a.ValueKind == JsonValueKind.Object) a.TryGetProperty(key, out old);
                    string name = Caption(key);
                    string? icon = art;
                    var card = entity;
                    var destination = current;
                    var path = label;
                    var unit = key;
                    var nextOriginSub = originSub;
                    if (current.Id == "gamba" && key is "Chance" or "Ancient" or "Voidborn" or "StackedDeck" or "Valdo")
                        nextOriginSub = "gamba:" + (key == "StackedDeck" ? "stacked" : key.ToLowerInvariant());
                    else if (current.Id == "loot" && key == "UniqueWeights")
                        nextOriginSub = "loot:items";
                    else if (current.Id == "loot" && key == "FullStackDrops")
                        nextOriginSub = "loot:fullstack";
                    var nextTarget = !string.IsNullOrEmpty(navTarget) ? navTarget : key;
                    if (navTarget.Length > 0 && (current.Id == "exciting" || originSub == "cosmetics:pets"))
                        nextTarget = navTarget + "." + key;
                    if (current.Id == "affliction" && key.Contains("twwt", StringComparison.OrdinalIgnoreCase))
                        icon = IconCatalog.ForUnique(AfflictionEngine.TwwtName, AfflictionEngine.TwwtBase);
                    if (current.Id == "affliction" && key.Contains("Charm", StringComparison.Ordinal))
                        icon = IconCatalog.ByBaseId(AfflictionEngine.CharmBases[0]);
                    switch (field)
                    {
                        case "CardWeights":
                        case "ItemWeights":
                            old = JsonSerializer.SerializeToElement(1);
                            card = loot?.ItemById(key)?.Name ?? Words(key);
                            unit = "WeightMultiplier";
                            name = Caption(field);
                            path = "";
                            icon = IconCatalog.ByBaseId(key);
                            nextTarget = key;
                            break;
                        case "RewardWeights":
                            old = JsonSerializer.SerializeToElement(1);
                            card = key;
                            unit = "WeightMultiplier";
                            name = Caption(field);
                            path = "";
                            icon = IconCatalog.ForUnique(GambaCatalogBridge.BaseValdoRewardName(key), null, null);
                            nextTarget = key;
                            break;
                        case "MapModWeights":
                            old = JsonSerializer.SerializeToElement(1);
                            card = Words(key.StartsWith("MapSupporter", StringComparison.Ordinal) ? key["MapSupporter".Length..] : key);
                            unit = "WeightMultiplier";
                            name = Caption(field);
                            path = "";
                            nextTarget = key;
                            break;
                        case "UniqueWeights":
                            old = current.Id == "loot" ? JsonSerializer.SerializeToElement(new UniqueSourceWeights(), Options)
                                : JsonSerializer.SerializeToElement(1);
                            var u = uniques?.ByKey(key) ?? uniques?.All.FirstOrDefault(x =>
                                x.Key.StartsWith(key + "|", StringComparison.OrdinalIgnoreCase));
                            card = u?.Name ?? Words(key.Split('|')[0]);
                            destination = uniqueSection;
                            unit = "WeightMultiplier";
                            name = current.Id == "loot" ? L("Вес выпадения", "Drop weight") : entity + " · " + Caption("Weight");
                            path = "";
                            icon = IconCatalog.ForUnique(card, u?.BaseTypeId, u?.BaseName);
                            nextTarget = key;
                            break;
                        case "Gems" when current.Id == "awakened":
                            old = JsonSerializer.SerializeToElement(new AwakenedGemEntry());
                            card = key;
                            name = L("Выпадение", "Drops");
                            path = "";
                            destination = gemSection;
                            icon = IconCatalog.ForGem(key);
                            nextTarget = key;
                            break;
                        case "MonsterProfiles": old = JsonSerializer.SerializeToElement(new MonsterLootProfile(), Options); break;
                        case "Overrides" when current.Id == "loot":
                            card = L("Полные стаки · Точечные правила", "Full Stack Drops · Overrides");
                            name = key;
                            path = "";
                            unit = "FullStackOverride";
                            icon = IconCatalog.ByBaseId(key);
                            nextTarget = key;
                            break;
                        case "Profiles" when current.Id == "difficulty":
                            old = JsonSerializer.SerializeToElement(new MonsterCategoryProfile(), Options);
                            break;
                        case "Values" when LeagueStatCatalog.ByKey.TryGetValue(key, out var param):
                            old = JsonSerializer.SerializeToElement(param.DefaultValue);
                            name = L(param.NameRu, param.NameEn);
                            if (LeagueMechanicsEngine.IsCount(param.StatId))
                                name += L(" · только подтверждённые встречи на обычных картах", " · confirmed encounters on regular maps only");
                            var group = LeagueStatCatalog.Groups.FirstOrDefault(x => x.Id == param.GroupId);
                            if (group != null) card = L(group.NameRu, group.NameEn);
                            unit = param.Unit switch { "×" => "Multiplier", "%" => "Pct", "s" => "Seconds", _ => key };
                            nextTarget = key;
                            if (param.ControlType == "toggle")
                            {
                                Walk(JsonSerializer.SerializeToElement(param.DefaultValue != 0),
                                    JsonSerializer.SerializeToElement(p.Value.GetDouble() != 0), name, "Enabled", icon, card, destination, key);
                                continue;
                            }
                            break;
                        case "Values": name = Words(key); nextTarget = key; break;
                    }
                    if (key.EndsWith("Factor", StringComparison.Ordinal)
                        && p.Value.ValueKind == JsonValueKind.Number && old.ValueKind == JsonValueKind.Null)
                        old = JsonSerializer.SerializeToElement(1);
                    bool subgroup = card.Length == 0 && p.Value.ValueKind == JsonValueKind.Object
                        || field is "Profiles" or "MonsterProfiles";
                    if (subgroup) card = name;
                    var caption = subgroup ? "" : path.Length == 0 ? name : $"{path} · {name}";
                    Walk(old, p.Value, caption, unit, icon, card, destination, nextTarget, nextOriginSub);
                }
                return;
            }
            if (b.ValueKind == JsonValueKind.Array)
            {
                int n = a.ValueKind == JsonValueKind.Array ? a.GetArrayLength() : 0;
                for (int i = 0; i < Math.Max(n, b.GetArrayLength()); ++i)
                    Walk(i < n ? a[i] : default, i < b.GetArrayLength() ? b[i] : default, $"{label} #{i+1}", field, art, entity, current, navTarget, originSub);
                return;
            }
            string kind = Direction(current.Id, field, a, b);
            if (current.Id == "gems" && field == "Enabled" && b.ValueKind == JsonValueKind.False) kind = "nerf";
            bool fraction = field is "TwwtDropChance" or "CharmDropRate" or "UniqueDropChance";
            bool pct = fraction || field.EndsWith("Pct") || field.Contains('%') || field == "BonusQuality"
                || current.Id == "fastcampaign" && field == "Speed";
            bool mult = field.EndsWith("Multiplier") || field.EndsWith("Factor") || field == "Experience"
                || current.Id == "loot" && field is "Quantity" or "Rarity" or "Gold" or "Maps" or "Cards" or "Scarabs";
            string Value(JsonElement v)
            {
                if (v.ValueKind != JsonValueKind.Number) return Show(v);
                double n = v.GetDouble();
                if (n == 0 && originSub == "loot:items" && field.EndsWith("Factor", StringComparison.Ordinal))
                    return L("Выкл (→ редкий)", "Off (→ rare)");
                if (n == 0 && current.Id == "loot" && field == "WeightMultiplier" && s.Loot.ItemWeights.ContainsKey(navTarget))
                    return L("Выкл", "Off");
                var sign = n > 0 && (current.Id == "gems" && pct || field == "BonusLevel") ? "+" : "";
                return (mult ? "×" : sign) + Number(fraction ? n * 100 : n) + (pct ? "%" : "");
            }
            var delta = "";
            if (mult && a.ValueKind == JsonValueKind.Number && b.ValueKind == JsonValueKind.Number && a.GetDouble() > 0)
            {
                double av = a.GetDouble(), bv = b.GetDouble();
                double ratio = bv / av;
                double d = Math.Round(100 * (ratio - 1), 2);
                if (d != 0 && double.IsFinite(d))
                {
                    if (ratio > 10)
                        delta = Math.Abs(av - 1.0) < 1e-6 ? "" : "×" + Number(Math.Round(ratio, 2));
                    else if (ratio > 0 && ratio < 0.1)
                        delta = Math.Abs(av - 1.0) < 1e-6 ? "" : "/" + Number(Math.Round(1.0 / ratio, 2));
                    else
                        delta = (d > 0 ? "+" : "") + Number(d) + "%";
                }
            }
            string cleanLabel = label.Replace(" (%)", "");
            string valBefore = Value(a), valAfter = Value(b);
            string entityOut = entity.Length > 0 ? entity : L("Общие изменения", "General changes");
            current.Entries.Add(new(cleanLabel, valBefore, valAfter, kind, IconCatalog.NormalizeArt(art), entityOut, delta));

            if (adminItems is not null && current.Id is not "gems" and not "uniques" and not "idols")
            {
                string tKey = originSub == "loot:fullstack" ? "FullStackDrops"
                    : current.Id == "fastcampaign" ? "FastCampaign"
                    : (navTarget.Length > 0 ? navTarget : field);
                string diffTxt = valBefore == "—" ? valAfter : $"{valBefore} → {valAfter}";
                string titleTxt = entity.Length > 0 && cleanLabel.Length > 0 ? $"{entity} · {cleanLabel}" : (cleanLabel.Length > 0 ? cleanLabel : entityOut);
                (string aTab, string aView, string aSub) = ResolveAdminLocation(current.Id, entity, label, field, tKey, originSub, s);
                AddAdmin(aTab, aView, aSub, tKey, titleTxt, diffTxt, kind);
            }
            else if (adminItems is not null && current.Id == "idols" && !string.IsNullOrEmpty(navTarget) && !s.Idols.ModsById.ContainsKey(navTarget))
            {
                string diffTxt = valBefore == "—" ? valAfter : $"{valBefore} → {valAfter}";
                AddAdmin("idols", "idols", "scaling", navTarget, cleanLabel.Length > 0 ? cleanLabel : entityOut, diffTxt, kind);
            }
            else if (adminItems is not null && ReferenceEquals(current, uniqueSection) && (s.Loot.UniqueWeights.ContainsKey(navTarget) || s.Gamba.Chance.UniqueWeights.ContainsKey(navTarget) || s.Gamba.Ancient.UniqueWeights.ContainsKey(navTarget) || s.Gamba.Voidborn.UniqueWeights.ContainsKey(navTarget)))
            {
                string diffTxt = valBefore == "—" ? valAfter : $"{valBefore} → {valAfter}";
                if (originSub == "gamba:chance" || label.Contains(L("Шанс", "Chance"), StringComparison.OrdinalIgnoreCase) || entity.Contains("Шанс") || entity.Contains("Chance"))
                    AddAdmin("gamba", "gamba", "chance", navTarget, $"{entityOut} · {cleanLabel}", diffTxt, kind);
                else if (originSub == "gamba:ancient" || entity.Contains("Древн") || entity.Contains("Ancient"))
                    AddAdmin("gamba", "gamba", "ancient", navTarget, $"{entityOut} · {cleanLabel}", diffTxt, kind);
                else if (originSub == "gamba:voidborn" || entity.Contains("Реликвар") || entity.Contains("Reliquary") || entity.Contains("Voidborn"))
                    AddAdmin("gamba", "gamba", "voidborn", navTarget, $"{entityOut} · {cleanLabel}", diffTxt, kind);
                else if (originSub == "loot:items" || s.Loot.UniqueWeights.ContainsKey(navTarget))
                    AddAdmin("loot", "loot", "items", navTarget, $"{entityOut} · {cleanLabel}", diffTxt, kind);
            }
            else if (adminItems is not null && ReferenceEquals(current, gemSection) && s.Awakened.Gems.ContainsKey(navTarget))
            {
                string diffTxt = valBefore == "—" ? valAfter : $"{valBefore} → {valAfter}";
                AddAdmin("gems", "awakened", "", navTarget, $"{entityOut} · {cleanLabel}", diffTxt, kind);
            }
        }

        (string Tab, string View, string Subtab) ResolveAdminLocation(string sectionId, string entity, string label, string field, string key, string? originSub, BalanceSnapshot snap)
        {
            if (sectionId == "awakened") return ("gems", "awakened", "");
            if (sectionId == "affliction") return ("idols", "affliction", "");
            if (sectionId == "cadiro") return ("idols", "cadiro", "");
            if (sectionId == "loot")
            {
                if (originSub == "loot:fullstack"
                    || key is "FullStackDrops" or "DivCards" or "Fragments" or "MapFragments" or "Azurite" or "Overrides"
                        or "ChancePct" or "Mode" or "FixedCount" or "MinCount" or "MaxCount"
                    || label.Contains("Полн", StringComparison.OrdinalIgnoreCase) || label.Contains("Full Stack", StringComparison.OrdinalIgnoreCase)
                    || entity.Contains("Полн", StringComparison.OrdinalIgnoreCase) || entity.Contains("Full Stack", StringComparison.OrdinalIgnoreCase))
                    return ("campaign", "qol", "");
                if (snap.Loot.ItemWeights.ContainsKey(key)) return ("loot", "loot", "items");
                if (key is "Quantity" or "Rarity" or "Gold" or "Maps" or "Cards" or "Scarabs" or "Equipment" or "Currency" or "Gems" or "Flasks"
                    || label.Contains("Тир") || label.Contains("Tier") || label.Contains("Категор") || label.Contains("Categories") || label.Contains("Глобал") || label.Contains("Global"))
                    return ("loot", "loot", "categories");
                return ("loot", "loot", "monsters");
            }
            if (sectionId == "exciting") return ("loot", "exciting", key.Split('.')[0] switch
            {
                "SpecialMods" => "special",
                "Implicits" or "Empowered" or "ExtraFractured" or "Presentation" => "exciting",
                "Scaling" => "scaling",
                _ => "wellrolled",
            });
            if (sectionId == "gamba")
            {
                if (key == "PriceByCharacterLevel") return ("gamba", "gamba", "rates");
                if (snap.Gamba.Valdo.RewardWeights.ContainsKey(key) || snap.Gamba.Valdo.MapModWeights.ContainsKey(key)
                    || label.Contains("Valdo", StringComparison.OrdinalIgnoreCase) || entity.Contains("Valdo", StringComparison.OrdinalIgnoreCase))
                    return ("gamba", "gamba", "valdo");
                if (snap.Gamba.StackedDeck.CardWeights.ContainsKey(key) || label.Contains("колод", StringComparison.OrdinalIgnoreCase) || label.Contains("Stacked", StringComparison.OrdinalIgnoreCase))
                    return ("gamba", "gamba", "stacked");
                if (label.Contains("Древн", StringComparison.OrdinalIgnoreCase) || label.Contains("Ancient", StringComparison.OrdinalIgnoreCase))
                    return ("gamba", "gamba", "ancient");
                if (label.Contains("Реликвар", StringComparison.OrdinalIgnoreCase) || label.Contains("Reliquary", StringComparison.OrdinalIgnoreCase))
                    return ("gamba", "gamba", "voidborn");
                return ("gamba", "gamba", "chance");
            }
            if (sectionId == "cosmetics") return ("cosmetics", "cosmetics", originSub switch
            {
                "cosmetics:pets" => "pets",
                "cosmetics:model" => "collection",
                _ => "drops",
            });
            if (sectionId == "crafting")
            {
                string hint = $"{entity} {label} {key}";
                return ("crafting", "crafting",
                    hint.Contains("Bench", StringComparison.OrdinalIgnoreCase) || hint.Contains("Станок", StringComparison.OrdinalIgnoreCase) || hint.Contains("Unlock", StringComparison.OrdinalIgnoreCase) ? "bench"
                    : hint.Contains("Synth", StringComparison.OrdinalIgnoreCase) || hint.Contains("Синтез", StringComparison.OrdinalIgnoreCase) ? "synthesis"
                    : hint.Contains("Pool", StringComparison.OrdinalIgnoreCase) || hint.Contains("Пул", StringComparison.OrdinalIgnoreCase) || hint.Contains("Influence", StringComparison.OrdinalIgnoreCase) || hint.Contains("Delve", StringComparison.OrdinalIgnoreCase) || hint.Contains("HighTier", StringComparison.OrdinalIgnoreCase) ? "pools"
                    : "vaal");
            }
            if (sectionId == "leagues")
            {
                string sub = LeagueStatCatalog.ByKey.TryGetValue(key, out var lp)
                    ? (LeagueStatCatalog.Groups.FirstOrDefault(g => g.Id == lp.GroupId)?.Subtab ?? "loot")
                    : "loot";
                return ("leagues", "leagues", sub);
            }
            if (sectionId == "difficulty") return ("difficulty", "difficulty", "base");
            if (sectionId == "campaign")
            {
                if (entity.Contains("Удобств", StringComparison.OrdinalIgnoreCase) || entity.Contains("Convenience", StringComparison.OrdinalIgnoreCase))
                    return ("campaign", "qol", "");
                if (entity.Contains("Пропуск", StringComparison.OrdinalIgnoreCase) || entity.Contains("Skip Campaign", StringComparison.OrdinalIgnoreCase))
                    return ("campaign", "campaign", "skip");
                if (entity.Contains("Парагон", StringComparison.OrdinalIgnoreCase) || entity.Contains("Paragon", StringComparison.OrdinalIgnoreCase))
                    return ("campaign", "campaign", "paragon");
                return ("campaign", "campaign", "campaign");
            }
            if (sectionId == "fastcampaign") return ("campaign", "campaign", "campaign");
            if (sectionId == "challenges") return ("challenges", "challenges", "builder");
            if (sectionId == "players")
            {
                if (label.Contains("Рейтинг") || label.Contains("Ladder") || label.Contains("Старт лиги") || label.Contains("League start") || label.Contains("Автоснимк") || label.Contains("snapshots"))
                    return ("challenges", "challenges", "ladder");
                return ("access", "access", "firewall");
            }
            return (sectionId, sectionId, "");
        }
    }

    static string Number(double n) => n.ToString("#,0.############", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' ');
    static string Range(int lo, int hi) => lo == hi ? Number(lo) : $"({Number(lo)}–{Number(hi)})";
    static string Words(string key) => Regex.Replace(key.Split('/')[^1].Replace('_', ' '), "(?<=[a-z])(?=[A-Z])", " ").Trim();
    string Stat(string key) => StatTextCatalog.Label(key, ru);

    static bool HasCyrillic(string? text) =>
        !string.IsNullOrEmpty(text) && text.Any(c => c is >= (char)0x400 and <= (char)0x52f);

    string LocalizeRotation(string? raw)
    {
        string text = (raw ?? "").Trim();
        if (ru || text.Length == 0 || !HasCyrillic(text)) return text;
        if (text.Equals("Постоянные", StringComparison.OrdinalIgnoreCase)) return "Permanent";
        if (text.Equals("Боссы", StringComparison.OrdinalIgnoreCase)) return "Bosses";
        var rotMatch = Regex.Match(text, @"^Ротация\s*(\d+)$", RegexOptions.IgnoreCase);
        if (rotMatch.Success) return $"Rotation {rotMatch.Groups[1].Value}";
        return SanitizeEnglishText(text, "Rotation 1");
    }

    static string SanitizeEnglishText(string? text, string fallback)
    {
        if (string.IsNullOrWhiteSpace(text)) return fallback;
        string trimmed = text.Trim();
        if (!HasCyrillic(trimmed)) return trimmed;
        if (trimmed.Contains('/'))
        {
            foreach (string part in trimmed.Split('/'))
            {
                string clean = part.Trim();
                if (clean.Length > 0 && !HasCyrillic(clean))
                    return clean;
            }
        }
        var rotMatch = Regex.Match(trimmed, @"^Ротация\s*(\d+)$", RegexOptions.IgnoreCase);
        if (rotMatch.Success) return $"Rotation {rotMatch.Groups[1].Value}";
        if (trimmed.Equals("Постоянные", StringComparison.OrdinalIgnoreCase)) return "Permanent";
        if (trimmed.Equals("Боссы", StringComparison.OrdinalIgnoreCase)) return "Bosses";
        return EnglishLabel(trimmed, fallback);
    }

    string Show(JsonElement v) => v.ValueKind switch
    {
        JsonValueKind.Undefined => "—",
        JsonValueKind.Null => L("По умолчанию", "Default"),
        JsonValueKind.True => L("Вкл.", "On"),
        JsonValueKind.False => L("Выкл.", "Off"),
        JsonValueKind.Object => L("Задано", "Configured"),
        JsonValueKind.String => v.GetString() is { Length: > 0 } s
            ? (ru ? s : (HasCyrillic(s) ? SanitizeEnglishText(s, "Configured") : s))
            : "—",
        _ => v.ToString() is { Length: > 0 } text ? text : "—"
    };

    static string Direction(string section, string field, JsonElement a, JsonElement b)
    {
        if (section == "awakened" && a.ValueKind == JsonValueKind.True && b.ValueKind == JsonValueKind.False)
            return "nerf";
        if (section == "idols" && field == "EnableUniqueIdols")
            return b.ValueKind == JsonValueKind.False ? "nerf" : "buff";
        if (section == "idols" && field == "DropOnlyInNightmareMaps")
            return b.ValueKind == JsonValueKind.True ? "nerf" : "neutral";
        if (a.ValueKind == JsonValueKind.Undefined || (a.ValueKind == JsonValueKind.False && field is "Enabled" or "DropsEnabled")) return "new";
        if (a.ValueKind != JsonValueKind.Number || b.ValueKind != JsonValueKind.Number) return "neutral";
        bool inverse = (field.Contains("mana_cost") && !field.Contains("mana_cost_-%"))
            || field is "RequiredLevel" or "RerollCurrencyCost" or "TwwtMinAreaLevel" or "CharmMinAreaLevel" or "MinDropAreaLevel"
                or "ManaCostPct" or "CostMultiplierPct" or "CooldownMs" or "CastTimeMs"
            || field.EndsWith("OneIn", StringComparison.Ordinal)
            || (section == "difficulty" && Regex.IsMatch(field, "Hp|Damage|Speed|Res|Crit|Penalty|Recovery|Life|PhysAs|Projectiles"));
        if (field is "MaxBaseWeight" or "MinAffixes" or "Stat" or "ModIndex") return "neutral";
        if (section == "uniques" && (field.EndsWith("Factor") || field == "WeightMultiplier"))
            return b.GetDouble() > a.GetDouble() ? "buff" : "nerf";
        if (!inverse && section is not ("gems" or "loot" or "fastcampaign" or "awakened" or "affliction")
            && !Regex.IsMatch(field, "DropRate|DropChance|Bonus|Multiplier|StartingGold|Points|MaxLevel|ChancePct")) return "neutral";
        return (b.GetDouble() > a.GetDouble()) != inverse ? "buff" : "nerf";
    }

    string Caption(string key)
    {
        string words = Words(key).Replace(" Pct", " (%)");
        if (key == "DropsEnabled") return L("Выпадение", "Drops");
        if (key == "Huntress") return L("Наставники Wildwood на полянах леса", "Wildwood mentors in forest clearings");
        if (key == "WildwoodCommand") return L("Запасная команда /wildwood", "Fallback command /wildwood");
        if (key == "EnablePrimalist") return L("Ветка Wildwood Primalist", "Wildwood Primalist branch");
        if (key == "EnableWarden") return L("Ветка Warden of the Maji", "Warden of the Maji branch");
        if (key == "EnableWarlock") return L("Ветка Warlock of the Mists", "Warlock of the Mists branch");
        if (key == "AllowFreeClassSwitch") return L("Свободная смена ветки Wildwood", "Free Wildwood class switching");
        if (key == "FixOathOfTheMajiBootsSpeed") return L("Фикс Oath of the Maji (+30% скорости бега без камней в сапогах)", "Fix Oath of the Maji (+30% movement speed with no gems in boots)");
        if (key == "RoomWeightPrimalist") return L("Вес поляны Primalist", "Primalist clearing weight");
        if (key == "RoomWeightWarden") return L("Вес поляны Warden", "Warden clearing weight");
        if (key == "RoomWeightWarlock") return L("Вес поляны Warlock", "Warlock clearing weight");
        if (key == "MinDropAreaLevel") return L("Мин. уровень локации для дропа", "Min drop area level");
        if (key == "DropOnlyInNightmareMaps") return L("Только с Nightmare-карт", "Nightmare maps only");
        if (key == "EnableUniqueIdols") return L("Уникальные Идолы", "Unique Idols");
        if (key == "ForestTrials") return L("Испытания за чармы", "Charm trials");
        if (key == "ForestOverride") return L("Настроить вход в лес", "Override Wildwood spawn");
        if (key == "ForestMinLevel") return L("Минимальный уровень области леса", "Minimum Wildwood area level");
        if (key == "FullStackDrops") return L("Полные стаки при дропе", "Full Stack Drops");
        if (key == "DivCards") return L("Гадальные карты", "Divination Cards");
        if (key == "MapFragments") return L("Фрагменты карт и ключи", "Map Fragments & Keys");
        if (key == "Azurite") return L("Азурит (Delve)", "Azurite (Delve)");
        if (key == "FixedCount") return L("Фиксированный стак", "Fixed Stack");
        if (key == "MinCount") return L("Мин. стак", "Min Stack");
        if (key == "MaxCount") return L("Макс. стак", "Max Stack");
        if (key == "ChancePct") return L("Шанс (%)", "Chance (%)");
        if (key == "Mode") return L("Режим", "Mode");
        if (key == "Overrides") return L("Точечные правила", "Item Overrides");
        if (key == "ForestCampaign") return L("Вход в лес в кампании", "Wildwood in campaign areas");
        if (key == "ForestChancePct") return L("Шанс входа в лес", "Wildwood spawn chance");
        if (key == "ForestCharmChancePct") return L("Шанс чарма на выходе", "Charm chance on exit");
        if (key == "GlobalCharms") return L("Глобальный дроп чармов", "Global charm drops");
        if (key == "PriceByCharacterLevel") return L("Цена гамбы по уровню текущего персонажа", "Gamble price by current character level");
        if (key == "GuaranteeLevelPlusOne") return L("Гарантированный +1 к уровню", "Guaranteed +1 level");
        if (key == "GuaranteeQuality23") return L("Гарантированные 23% качества", "Guaranteed 23% quality");
        if (key == "GuaranteeVaalGem") return L("Гарантированная Vaal-версия", "Guaranteed Vaal variant");
        if (key == "NoPetAura") return L("Аура без питомца", "No-Pet Aura");
        if (key == "PickupDelaySeconds") return L("Задержка подбора (с)", "Pickup delay (s)");
        if (key == "ItemRules") return L("Правила отдельных предметов", "Per-item rules");
        if (key == "PerfectRolls") return L("Лучшие значения свойств", "Perfect rolls");
        if (key == "ApplyToCurrencyCrafting") return L("Крафт валютой", "Currency crafting");
        if (key == "ApplyToGroundDrops") return L("Предметы на земле", "Ground drops");
        if (key == "ApplyToCraftingBench") return L("Крафт на верстаке", "Crafting bench");
        if (key == "PerfectExplicitMods") return L("Явные свойства", "Explicit modifiers");
        if (key == "PerfectImplicitMods") return L("Собственные свойства", "Implicit modifiers");
        if (key == "PerfectUniqueRolls") return L("Уникальные предметы", "Unique items");
        if (key == "MaxBaseDefencePercentile") return L("Максимальная базовая защита", "Maximum base defence");
        if (key == "AffixTierWindow") return L("Окно тиров аффиксов", "Affix Tier Window");
        if (key == "MinTier") return L("Мин. тир", "Min Tier");
        if (key == "MaxTier") return L("Макс. тир", "Max Tier");
        if (key == "ApplyToDrops") return L("Применять к дропу", "Apply to Drops");
        if (key == "ApplyToCrafting") return L("Применять к крафту", "Apply to Crafting");
        if (key == "ApplyToGamble") return L("Применять к гамбе", "Apply to Gamble");
        if (key == "SuppressShroudWalker") return L("Подавлять украденный Shroud Walker (телепорт и дым)", "Suppress stolen Shroud Walker (blink & smoke)");
        if (key == "AutoOpenCampaignDoors") return L("Автооткрытие обычных дверей кампании", "Auto-open ordinary campaign doors");
        if (key == "AutoLevelGems") return L("Автоповышение готовых камней умений", "Auto-level ready skill gems");
        if (key == "QuestGemsAllClasses") return L("Квестовые камни для всех классов", "Quest gems for all classes");
        if (key == "UnlockThirdRingSlot") return L("Третий слот кольца", "Third ring slot");
        if (key == "AutoRescueRing3OnDisable") return L("Автовозврат третьего кольца", "Automatic third ring return");
        if (key == "UniversalMapKillCounter") return L("Персональный счётчик на картах и в их копиях Миража", "Personal counter on maps and their Mirage copies");
        if (key == "LargeMapKillCounter") return L("Большая панель счётчика", "Large counter panel");
        if (key == "AllowKillCounterCommand") return L("Личная настройка /killcounter", "Personal /killcounter setting");
        if (key == "DefaultModel") return L("Модель по умолчанию", "Default model");
        if (key == "AllowPlayerCommand") return L("Команда /model", "Player command /model");
        if (key == "InstantReloadInHub") return L("Мгновенная смена в хабах", "Instant change in safe hubs");
        if (key == "AutoLevelProtectCwdtLinks") return L("Защита связок CWDT при автоповышении камней", "Protect CWDT-linked gems during auto-level");
        if (key == "AutoLevelDelaySeconds") return L("Задержка перед автоповышением камней (сек)", "Auto-level gem delay (sec)");
        if (key == "AutoLevelDefaultCaps") return L("Серверные лимиты уровней камней по умолчанию", "Default server gem level caps");
        if (key == "IndependentMultipliers") return L("Независимые множители категорий", "Independent Category Multipliers");
        if (key == "Uniques") return L("Уникальные предметы", "Unique Items");
        if (key == "DivinationCards") return L("Гадальные карты", "Divination Cards");
        if (key == "GoldUsesGlobalQuantity") return L("Умножать золото на Global.Quantity", "Multiply gold by Global.Quantity");
        if (key == "MaxGoldPerKill") return L("Золото за убийство, предел в единицах", "Gold per kill, maximum units");
        if (key == "MaxRandomDropsPerKill") return L("Обычные броски за убийство без наград босса", "Ordinary rolls per kill excluding boss rewards");
        if (key == "CurrencyMore") return L("Больше валюты (More Currency)", "More Currency");
        if (key == "AreaIiqBonusPct") return L("Бонус IIQ области (%)", "Area IIQ Bonus (%)");
        if (key == "AreaIirBonusPct") return L("Бонус IIR области (%)", "Area IIR Bonus (%)");
        if (key == "RecoveryFlasks") return L("Флаконы здоровья/маны (доля)", "Recovery Flasks (keep rate)");
        if (key == "UtilityFlasks") return L("Вспомогательные флаконы (доля)", "Utility Flasks (keep rate)");
        if (key == "Tinctures") return L("Настойки (доля)", "Tinctures (keep rate)");
        if (key == "TierPicks") return L("Влияние IIR на тиры дропа", "IIR Tier Upgrades");
        if (key == "CurrencyStrength") return L("Сила IIR для тира валюты", "Currency IIR tier scale");
        if (key == "CardStrength") return L("Сила IIR для тира карт", "Divination Card IIR tier scale");
        if (key == "UniqueStrength") return L("Сила IIR для тира уников", "Unique IIR tier scale");
        if (key == "FixAct4GrandArena") return L("Фикс софтлока Акта 4: The Grand Arena → Daresso", "Act 4 softlock fix: The Grand Arena → Daresso");
        if (key == "FixAct4AscentPortal") return L("Фикс софтлока Акта 4: The Ascent → Oriath Portal (Акт 5)", "Act 4 softlock fix: The Ascent → Oriath Portal (Act 5)");
        if (key == "FixNaturalMapTierDrops") return L("Фикс дропа карт тиром выше (+1/+2 без нодов Атласа)", "Higher-tier map drop fix (+1/+2 without Atlas nodes)");
        if (key == "SmugglersCacheMultiplier") return L("Множитель Smuggler's Cache (Heist)", "Smuggler's Cache (Heist) multiplier");
        if (key == "HeistChestMultiplier") return L("Множитель сундуков Heist", "Heist reward chests multiplier");
        if (key == "LeagueChestMultiplier") return L("Множитель сундуков лиг (Blight / Expedition / Delve / Legion / Labyrinth)", "League chests multiplier (Blight / Expedition / Delve / Legion / Labyrinth)");
        if (!ru) return key switch { "TitleEn" => "Title", "DescriptionEn" => "Description", _ => words };
        return key switch
        {
            "normal" => "Обычные монстры", "rare" => "Редкие монстры", "magic" => "Магические монстры",
            "unique" => "Уникальные монстры", "map_boss" => "Боссы карт", "pinnacle_boss" => "Высшие боссы",
            "uber_boss" => "Убер-боссы", "league_boss" => "Лиговые боссы", "rogue_exile" => "Изгнанники",
            "Enabled" => "Активно", "Disabled" => "Отключено", "Mode" => "Режим", "Weight" => "Вес",
            "DamagePct" => "Урон (%)", "DamagePerLevelPct" => "Урон за уровень (%)", "SpeedPct" => "Скорость (%)",
            "FlatRadius" => "Радиус", "AoePct" => "Область действия (%)", "EffectStrengthPct" => "Сила эффекта (%)",
            "BonusLevel" => "Бонус уровня", "BonusQuality" => "Бонус качества", "QualityEffectPct" => "Масштаб эффекта качества (%)",
            "CostMultiplierPct" => "Множитель маны поддержки (%)", "ManaCostPct" => "Затраты маны (%)",
            "CooldownMs" => "Базовый кулдаун (мс)", "CooldownSpeedPct" => "Скорость перезарядки (%)",
            "CastTimeMs" => "Время сотворения (мс)", "BaseCritBonusPct" => "Базовый шанс крита (%)",
            "StatOverrides" => "Характеристики",
            "RemovedStats" => "Удалённые характеристики",
            "QualityOverrides" => "Эффекты качества",
            "RemovedQualityStats" => "Удалённые эффекты качества",
            "RequiredLevel" => "Требуемый уровень", "DisabledExplicits" => "Отключённые явные свойства",
            "DisabledImplicits" => "Отключённые собственные свойства", "ExplicitRanges" => "Диапазоны явных свойств",
            "ImplicitRanges" => "Диапазоны собственных свойств", "AddedExplicits" => "Добавленные явные свойства",
            "AddedImplicits" => "Добавленные собственные свойства", "Stat" => "Характеристика", "Ranges" => "Диапазоны",
            "ModIndex" => "Номер свойства", "ModId" => "Код свойства", "Min" => "Минимум", "Max" => "Максимум",
            "EnableTWWT" => "Самоцвет TWWT", "TwwtDropWeight" => "Вес TWWT", "TwwtMinAreaLevel" => "Минимальный уровень области для TWWT",
            "TwwtDropChance" => "Шанс выпадения TWWT", "EnableCharms" => "Обереги", "CharmDropRate" => "Частота выпадения оберегов",
            "CharmMinAreaLevel" => "Минимальный уровень области для оберегов", "CharmTwoModifiers" => "Два свойства оберега",
            "ExcludeInertModifiers" => "Исключить неактивные свойства", "Experience" => "Множитель опыта", "Speed" => "Скорость (%)",
            "EnableAtlasTree" => "Древо Атласа", "DropRate" => "Частота выпадения", "UniqueDropChance" => "Шанс уникального предмета",
            "FaustusGambleEnabled" => "Азартные игры Фаустуса", "GlobalRollScalePct" => "Сила свойств (%)",
            "MapScaling" => "Сложность карт", "ModsById" => "Свойства", "Global" => "Общие множители", "Categories" => "Категории",
            "Currency" => "Валюта", "Cards" => "Карты гаданий", "Maps" => "Карты", "Equipment" => "Снаряжение",
            "Scarabs" => "Скарабеи", "Flasks" => "Флаконы", "Gems" => "Камни", "Quantity" => "Количество",
            "Rarity" => "Редкость", "Gold" => "Золото", "ItemWeights" => "Веса предметов", "UniqueWeights" => "Веса уников",
            "MonsterProfiles" => "Группы монстров", "Chests" => "Сундуки", "TierBoosts" => "Бонусы по рангам",
            "Bench" => "Станок", "Pools" => "Пулы свойств", "Synthesis" => "Synthesis", "Vaal" => "Осквернение",
            "UnlockAllRecipes" => "Открыть все рецепты", "RollMultiplier" => "Множитель значений", "Values" => "Значения",
            "Drops" => "Выпадение", "Pets" => "Питомцы", "PickupMode" => "Режим подбора", "ProgressionMode" => "Развитие",
            "LimitHp" => "Ограничение добавки к здоровью", "MaxMonsterHp" => "Верхний предел ХП",
            "MaxDpsMultiplier" => "Предел модельного DPS (×, 0 выкл.)",
            "GlobalHpMultiplier" => "Множитель здоровья", "GlobalDamageMultiplier" => "Фактор прибавки урона (×2 → +100 п.п.)", "GlobalSpeedPct" => "Скорость (%)",
            "GlobalCritChancePct" => "Глобальный шанс крита (%)", "GlobalCritMultiPct" => "Глобальный множитель крита (%)",
            "PlayerPenalties" => "Усложнения для игроков", "AllEleResPenaltyPct" => "Штраф к сопротивлениям стихиям (%)",
            "ChaosResPenaltyPct" => "Штраф к сопротивлению хаосу (%)", "DamageTakenPlusPct" => "Получаемый игроком урон (%)",
            "RecoveryRateMinusPct" => "Штраф к восстановлению (%)",
            "Density" => "Плотность", "Profiles" => "Профили", "PrivateLeague" => "Частная лига", "HpPct" => "Здоровье (%)",
            "ActsXpMultiplier" => "Множитель опыта в актах", "ActsLootQuantityMultiplier" => "Количество добычи в актах",
            "ActsLootRarityMultiplier" => "Редкость добычи в актах", "MaxLevel" => "Максимальный уровень",
            "RequireLeagueCompletion" => "Требовать прогресс в лиге", "PerCharacterRewards" => "Золото и награды на каждого персонажа", "CompletionMinLevel" => "Минимальный уровень в лиге",
            "TargetLevel" => "Итоговый уровень", "StartingGold" => "Начальное золото", "RefundPoints" => "Очки сброса",
            "AscendancyPoints" => "Очки восхождения", "ExtraRewards" => "Дополнительные награды", "DefaultBandit" => "Выбор разбойника",
            "Challenges" => "Испытания", "Milestones" => "Этапы", "Rewards" => "Награды", "TitleRu" => "Название",
            "DescriptionRu" => "Описание", "Amount" => "Количество", "Target" => "Цель", "Type" => "Тип", "Value" => "Значение",
            "ActiveRotation" => "Активная ротация",
            "AllAttributesPerLevel" => "Все характеристики за уровень",
            "AllEleResPct" => "Сопротивления стихиям (%)",
            "AllowExpiredPets" => "Питомцы прошлых сезонов",
            "AllowHideouts" => "Убежища в коробках",
            "AllowPets" => "Питомцы в коробках",
            "AutoDeposit" => "Авто-депозит",
            "AutoDepositAllowInSsf" => "Авто-депозит в SSF",
            "AutoDepositEnabled" => "Авто-депозит в личный сундук",
            "AutoDepositFallback" => "При полном сундуке",
            "AutoDepositNormalTabFallback" => "Обычная личная вкладка как резерв",
            "AutoDepositRequirePlayerOptIn" => "Требовать согласие игрока (/pet deposit)",
            "DefaultBoxTier" => "Базовый тир коробок",
            "IntraTierPriceStrength" => "Внутритировая сила цены",
            "IntraTierPriceWeights" => "Внутритировые веса по цене",
            "ItemOverrides" => "Ручные тиры предметов",
            "KindOverrides" => "Ручные тиры категорий",
            "MysteryBoxes" => "Загадочные коробки",
            "NoPet" => "Профиль без питомца",
            "PreventDuplicates" => "Защита от дубликатов",
            "PricelessFallbackTier" => "Тир неизвестных бесценных",
            "PricelessTagTiers" => "Тиры бесценных по ShopTag",
            "RewardMaxTier" => "Макс. тир награды",
            "RewardMinTier" => "Мин. тир награды",
            "RewardTierWeights" => "Веса тиров коробок",
            "RollMode" => "Режим выборки тиров",
            "ShopTagOverrides" => "Ручные тиры ShopTag",
            "TierSystem" => "Система тиров T0–T6",
            "UseCustomTierWeights" => "Свои веса тиров коробок",
            "AllowFireworks" => "Фейерверки",
            "AllowInstant" => "Мгновенный подбор",
            "AllowMagic" => "Магические предметы",
            "AllowMysteryBoxes" => "Загадочные коробки",
            "AllowOnUniques" => "Для уникальных предметов",
            "AllowPlayerInstantToggle" => "Игрок может включить мгновенный подбор",
            "AllowRare" => "Редкие предметы",
            "AllowShopConsumables" => "Расходники магазина",
            "AllowSynthRerollCommand" => "Команда пересоздания Synthesis",
            "AllowUnique" => "Уникальные предметы",
            "AllowUpgradeScrolls" => "Свитки улучшения",
            "AllWhiteSockets" => "Все гнёзда белые",
            "Alva" => "Альва",
            "AlwaysOwned" => "Всегда доступны",
            "AlwaysOwnedKinds" => "Всегда доступные категории",
            "Ancient" => "Древняя сфера",
            "AnnounceChat" => "Сообщение в чат",
            "AnnounceGlobally" => "Общее объявление",
            "AnnounceLevelUp" => "Уведомление об уровне",
            "ApplyEquipment" => "Снаряжение",
            "ApplyFlasks" => "Флаконы",
            "ApplyJewels" => "Самоцветы",
            "ApplyMagic" => "Магические предметы",
            "ApplyRare" => "Редкие предметы",
            "ApplyToCorruptedDrops" => "Для осквернённой добычи",
            "ApplyToNonAtlasMaps" => "Вне карт Атласа",
            "Atlas10BossChancePct" => "Десять боссов Атласа (%)",
            "AtlasObjectiveBonusPct" => "Бонус заданий Атласа (%)",
            "AttackCastSpeedPct" => "Скорость атаки и сотворения чар (%)",
            "AutoGrantMtxOnComplete" => "Автовыдача MTX",
            "AutoSnapshotsEnabled" => "Автоснимки",
            "AutoUnlockCampaignWaypoints" => "Открывать путевые точки кампании",
            "BaseDamagePct" => "Базовый урон (%)",
            "BaseExtraValue" => "Базовый бонус",
            "BaseLifePct" => "Базовое здоровье (%)",
            "BaseSpeedPct" => "Базовая скорость (%)",
            "BaseUniqueChancePct" => "Базовый шанс уникального предмета (%)",
            "BaseXpFor101" => "Опыт для уровня 101",
            "BasicCurrency" => "Основная валюта",
            "Blacklist" => "Исключения",
            "BonusPassivesPerQuest" => "Пассивные очки за задание",
            "BossChanceOneIn" => "Боссы (1 из)",
            "BoxIncludeHideouts" => "Убежища в коробках",
            "BoxMagic" => "Коробки · магические",
            "BoxMapBoss" => "Коробки · боссы карт",
            "BoxNormal" => "Коробки · обычные",
            "BoxOnlyNew" => "Только новые награды из коробок",
            "BoxPinnacle" => "Коробки · высшие боссы",
            "BoxRare" => "Коробки · редкие",
            "BoxStrongbox" => "Коробки · ларцы",
            "BoxUberBoss" => "Коробки · убер-боссы",
            "BoxUnique" => "Коробки · уникальные",
            "BrickRare" => "Превращение в редкий предмет",
            "Campaign" => "Кампания",
            "CampaignCardChancePct" => "Шанс карты гаданий в кампании (%)",
            "CampaignChestDensityMultiplier" => "Плотность сундуков в кампании",
            "CampaignMagicPackChancePct" => "Магические группы в кампании (%)",
            "CampaignMapDropMultiplier" => "Выпадение карт в кампании",
            "CampaignRarePackChancePct" => "Редкие группы в кампании (%)",
            "CardsPerAffix" => "Карты гаданий за свойство",
            "CardWeights" => "Веса карт гаданий",
            "Chance" => "Шанс",
            "ClassicHarvest" => "Классический Harvest",
            "AllowInfluencedItems" => "Предметы с влиянием",
            "CostMultiplier" => "Множитель цены Lifeforce",
            "EnableAugment" => "Добавление по тегу (Augment)",
            "EnableKeepPrefixesSuffixes" => "Сохранение префиксов и суффиксов",
            "EnableRemove" => "Удаление по тегу (Remove)",
            "EnableRemoveAdd" => "Замена по тегу (Remove-Add)",
            "RespectMetamods" => "Учёт метамодов",
            "ChanceOne" => "Шанс одного свойства",
            "ChanceOneIn" => "Шанс (1 из)",
            "ChanceThree" => "Шанс трёх свойств",
            "ChanceTwo" => "Шанс двух свойств",
            "ChaosResPct" => "Сопротивление хаосу (%)",
            "ChestMultiplier" => "Множитель сундуков",
            "ChestPct" => "Сундуки (%)",
            "Comment" => "Комментарий",
            "ConditionType" => "Условие",
            "ConsumableWeight" => "Вес расходников",
            "ContainerFactor" => "Множитель контейнеров",
            "CopiesDefault" => "Копии по умолчанию",
            "CopiesInvisible" => "Копии невидимых эффектов",
            "CopiesNonStackable" => "Копии нескладываемых предметов",
            "CopiesPet" => "Копии питомцев",
            "CopiesWeaponEffect" => "Копии эффектов оружия",
            "Count" => "Количество",
            "CritChancePct" => "Шанс критического удара (%)",
            "CritMultiPct" => "Множитель критического удара (%)",
            "CustomMapStats" => "Дополнительные свойства карт",
            "CutBottomTiersPct" => "Отсечение низших рангов (%)",
            "DangerousMods" => "Опасные свойства",
            "DeathPenaltyActsPct" => "Штраф за смерть в актах (%)",
            "DeathPenaltyMapsPct" => "Штраф за смерть на картах (%)",
            "DecorationsMax" => "Максимум украшений",
            "DecorationsMin" => "Минимум украшений",
            "Delve" => "Delve",
            "DelveWeightMultiplier" => "Множитель веса свойств Delve",
            "DescriptionEn" => "Описание",
            "Destroy" => "Уничтожение",
            "Difficulty" => "Сложность",
            "DisableCampaignDoors" => "Отключить двери кампании",
            "DisableDropLevelPenalty" => "Отключить штраф за уровень добычи",
            "DivinationCards" => "Карты гаданий",
            "DomainOverride" => "Область применения",
            "DoubleCorrupt" => "Двойное осквернение",
            "Empowered" => "Усиленные свойства",
            "EndgameInvitationChancePct" => "Приглашения финала (%)",
            "Essences" => "Сущности",
            "ExceptionalAllowNormalMaven" => "Особые камни у Мейвен",
            "ExceptionalNormalMavenChancePct" => "Особые камни у Мейвен (%)",
            "ExceptionalUberMavenChancePct" => "Особые камни у убер-Мейвен (%)",
            "Exponent" => "Показатель степени",
            "ExtraFractured" => "Дополнительный раскол",
            "ExtraStat" => "Дополнительная характеристика",
            "ExtraTagWeights" => "Дополнительные веса тегов",
            "FallbackUnbuilt" => "Замена недостроенных убежищ",
            "FirstPetBoost" => "Бонус первого питомца",
            "FlatBonusAtlasPoints" => "Дополнительные очки Атласа",
            "FlatBonusPassives" => "Дополнительные пассивные очки",
            "FlatBonusRefundPoints" => "Дополнительные очки сброса",
            "FlatLifePerLevel" => "Здоровье за уровень",
            "Fractured" => "Расколотые предметы",
            "Fragments" => "Фрагменты",
            "FreeMode" => "Свободный режим",
            "FreeThreshold" => "Порог без штрафа",
            "GlobalFactor" => "Общий множитель",
            "GoldPerAffix" => "Золото за свойство",
            "HideAccounts" => "Скрытые аккаунты",
            "HighTierMinLevel" => "Минимальный уровень высокого ранга",
            "HighTierWeightMultiplier" => "Вес высокого ранга",
            "Hours" => "Часы",
            "Id" => "Код",
            "IgnoreScrollsByDefault" => "Игнорировать свитки по умолчанию",
            "IiqPctPerLevel" => "Количество предметов за уровень (%)",
            "IiqPerAffix" => "Количество предметов за свойство",
            "IirPerAffix" => "Редкость предметов за свойство",
            "Implicit" => "Собственное свойство",
            "Implicits" => "Собственные свойства",
            "InfluencedMods" => "Свойства влияния",
            "InfluencedRare" => "Редкий предмет с влиянием",
            "InfluenceWeightMultiplier" => "Вес влияния",
            "InjectedMods" => "Добавленные свойства",
            "Jewels" => "Самоцветы",
            "KeepRegularAffixes" => "Сохранять обычные свойства",
            "KeepShopGrants" => "Сохранять покупки",
            "Kind" => "Вид",
            "KitavaCustomCompensationPct" => "Компенсация Китавы (%)",
            "KitavaPenaltyMode" => "Штраф Китавы",
            "Label" => "Метка",
            "LabelEn" => "Метка",
            "LabelRu" => "Метка",
            "LeagueDropMultiplier" => "Множитель добычи лиги",
            "LeagueMonsterMultiplier" => "Множитель монстров лиги",
            "LeagueStartUtc" => "Старт лиги",
            "LevelChange" => "Изменение уровня",
            "LevelOverride" => "Замена уровня",
            "LevelUpChancePct" => "Шанс повышения уровня (%)",
            "LockBoughtHideouts" => "Требовать выбивание платных убежищ",
            "LockDecorations" => "Блокировка украшений",
            "LockFoundHideouts" => "Находимые убежища в дропе",
            "MagicMobPct" => "Магические монстры (%)",
            "MapBossPct" => "Боссы карт (%)",
            "MapExtraMagicPacks" => "Дополнительные магические группы",
            "MapExtraNormalPacks" => "Дополнительные обычные группы",
            "MapExtraProjectiles" => "Дополнительные снаряды",
            "MapExtraRarePacks" => "Дополнительные редкие группы",
            "MapMagicExtraMods" => "Дополнительные свойства магических монстров",
            "MapMagicPackChancePct" => "Магические группы на картах (%)",
            "MapPackSizePlusPct" => "Размер групп на картах (%)",
            "MapRareExtraMods" => "Дополнительные свойства редких монстров",
            "MapRarePackChancePct" => "Редкие группы на картах (%)",
            "MarkSynthesised" => "Правило фильтра для синтезированных вещей",
            "MaxManualSnapshots" => "Лимит ручных снимков",
            "MaxPct" => "Максимум (%)",
            "Metric" => "Показатель",
            "MinAffixes" => "Минимум свойств",
            "MinAreaLevel" => "Минимальный уровень области",
            "MinItemLevel" => "Минимальный уровень предмета",
            "MinPct" => "Минимум (%)",
            "MinPetValue" => "Минимальная стоимость питомца",
            "MinPrice" => "Порог цены (питомцы)",
            "ModOverrides" => "Замены свойств",
            "MonsterCritChancePct" => "Шанс критического удара монстров (%)",
            "MonsterCritMultiPct" => "Множитель критического удара монстров (%)",
            "MonsterDamagePlusPct" => "Дополнительный урон монстров (%)",
            "MonsterHpPlusPct" => "Дополнительное здоровье монстров (%)",
            "MonsterKillFactor" => "Множитель за убийство",
            "MonsterMultipliers" => "Множители монстров",
            "MonsterRarity" => "Редкость монстра",
            "Monsters" => "Монстры",
            "MonsterSpeedPlusPct" => "Дополнительная скорость монстров (%)",
            "MoveSpeedPct" => "Скорость передвижения (%)",
            "NewCharacterBonusRefundPoints" => "Стартовые очки сброса",
            "NewCharacterStartingLevel" => "Стартовый уровень",
            "NoChange" => "Без изменений",
            "NormalMavenChancePct" => "Мейвен (%)",
            "NormalMobPct" => "Обычные монстры (%)",
            "NoticeChat" => "Уведомление в чате",
            "NoticeInGame" => "Уведомление в игре",
            "OptionalFilter" => "Дополнительный фильтр",
            "PackDensityMultiplier" => "Множитель плотности групп",
            "PackSizeMultiplier" => "Множитель размера групп",
            "Paragon" => "Парагон",
            "ParallelDualPets" => "Два питомца одновременно",
            "PassivePointsPerLevel" => "Пассивные очки за уровень",
            "PerUnitDamagePct" => "Урон за единицу (%)",
            "PerUnitExtraValue" => "Бонус за единицу",
            "PerUnitLifePct" => "Здоровье за единицу (%)",
            "PerUnitSpeedPct" => "Скорость за единицу (%)",
            "PhysAsExtraChaosPct" => "Физический урон в виде хаоса (%)",
            "PhysAsExtraColdPct" => "Физический урон в виде холода (%)",
            "PhysAsExtraFirePct" => "Физический урон в виде огня (%)",
            "PhysAsExtraLightningPct" => "Физический урон в виде молнии (%)",
            "PlayerAllEleResPenaltyPct" => "Штраф к сопротивлениям стихиям (%)",
            "PlayerChaosResPenaltyPct" => "Штраф к сопротивлению хаосу (%)",
            "PlayerDamageTakenPlusPct" => "Получаемый игроком урон (%)",
            "PlayerRecoveryRateMinusPct" => "Штраф к восстановлению (%)",
            "Points" => "Очки",
            "PoolOverrides" => "Изменения пула",
            "PortraitWeight" => "Вес портретов",
            "Presentation" => "Отображение",
            "PriceStrength" => "Влияние цены",
            "PriceWeights" => "Веса по цене",
            "QualityChange" => "Изменение качества",
            "QualityUpChancePct" => "Шанс повышения качества (%)",
            "Range" => "Радиус",
            "RareAffixBonusPct" => "Бонус за редкое свойство (%)",
            "RareAffixScaling" => "Бонусы за свойства редких монстров",
            "RareCards" => "Редкие карты гаданий",
            "RareChanceOneIn" => "Редкие монстры (1 из)",
            "RareCurrency" => "Редкая валюта",
            "RareJewels" => "Редкие самоцветы",
            "RareMobPct" => "Редкие монстры (%)",
            "Rares" => "Редкие предметы",
            "RareScarabs" => "Редкие скарабеи",
            "RareUniques" => "Редкие уникальные предметы",
            "RarityWeights" => "Веса редкости",
            "RegularAtlasBossChancePct" => "Обычные боссы Атласа (%)",
            "RegularAtlasBossesEnabled" => "Обычные боссы Атласа",
            "RemoveFromPool" => "Убрать из пула",
            "RerollCount" => "Число перебросов",
            "RerollCurrencyCost" => "Стоимость переброса",
            "RerollCurrencyId" => "Валюта переброса",
            "Rotation" => "Ротация",
            "Rules" => "Правила",
            "ScaleWellRolledWithDifficulty" => "Улучшение бросков от сложности",
            "ScaleWithIiq" => "Учитывать количество предметов",
            "Scaling" => "Масштабирование",
            "ScarabsPerAffix" => "Скарабеи за свойство",
            "ShowInMapOverlay" => "Показывать на карте",
            "SnapshotMilestonesHours" => "Периоды снимков",
            "SortOrder" => "Порядок",
            "Sources" => "Источники",
            "SpecialCurrency" => "Особая валюта",
            "SpecialMods" => "Особые свойства",
            "SpeedMultiplier" => "Множитель скорости",
            "Splinters" => "Осколки",
            "StackedDeck" => "Колода карт",
            "StatId" => "Код характеристики",
            "StatKey" => "Ключ характеристики",
            "Status" => "Статус",
            "StrongboxChanceOneIn" => "Ларцы (1 из)",
            "StrongboxFactor" => "Множитель ларцов",
            "StrongboxMultiplier" => "Множитель ларцов",
            "StrongboxPct" => "Ларцы (%)",
            "SynthesisBossPct" => "Боссы Synthesis (%)",
            "TargetCategories" => "Категории предметов",
            "TargetMagic" => "Магические монстры",
            "TargetMapBoss" => "Боссы карт",
            "TargetNormal" => "Обычные монстры",
            "TargetOnlyNew" => "Только новые",
            "TargetPetCount" => "Целевое число питомцев",
            "TargetPinnacle" => "Высшие боссы",
            "TargetRare" => "Редкие монстры",
            "TargetStrongbox" => "Ларцы",
            "TargetUberBoss" => "Убер-боссы",
            "TargetUnique" => "Уникальные монстры",
            "TargetValue" => "Целевое значение",
            "ThematicBonusEnabled" => "Тематический бонус",
            "ThematicRangeBonusPct" => "Тематический бонус радиуса (%)",
            "ThematicSpeedBonusPct" => "Тематический бонус скорости (%)",
            "Threshold" => "Порог",
            "Tier" => "Ранг",
            "Tiers" => "Ранги",
            "TilesetForOtherMaps" => "Оформление других карт",
            "TitleEn" => "Название",
            "TwoImplicits" => "Два собственных свойства",
            "UberMavenChancePct" => "Убер-Мейвен (%)",
            "UniqueChancePct" => "Шанс уникального предмета (%)",
            "UniqueMobPct" => "Уникальные монстры (%)",
            "UniqueModWeight" => "Вес уникального свойства",
            "Uniques" => "Уникальные предметы",
            "UniqueSizeBonus" => "Бонус размера уникального идола",
            "UseLootWeights" => "Использовать веса добычи",
            "VaalGem" => "Камень ваал",
            "VaalUnique" => "Уникальный предмет ваал",
            "VaalVesselMultiplier" => "Множитель сосудов ваал",
            "Veiled" => "Расплывчатые свойства",
            "FoilOverride" => "Цвет фойла",
            "MapModWeights" => "Веса модов карты",
            "MapModsMax" => "Макс. модов карты",
            "MapModsMin" => "Мин. модов карты",
            "RareRewards" => "Редкие награды",
            "RewardWeights" => "Вес награды",
            "Valdo" => "Valdo's Puzzle Box",
            "VoidMapChancePct" => "Шанс Void-карты (%)",
            "Voidborn" => "Рождённые в Пустоте",
            "Weight1Implicit" => "Вес одного собственного свойства",
            "Weight1x1" => "Вес 1×1",
            "Weight2Cell" => "Вес двух ячеек",
            "Weight2Implicits" => "Вес двух собственных свойств",
            "Weight2x2" => "Вес 2×2",
            "Weight3Cell" => "Вес трёх ячеек",
            "Weight3Implicits" => "Вес трёх собственных свойств",
            "WeightMultiplier" => "Множитель веса",
            "WellRolled" => "Улучшенные броски",
            "WhiteSockets" => "Белые гнёзда",
            "XpGrowthFactor" => "Множитель роста опыта",
            "Multiplier" => "Множитель", "MaxBaseWeight" => "Максимальный базовый вес",
            _ => words
        };
    }

    internal PatchNotes ExportCopy()
    {
        var copy = new PatchNotes(ru, league, revision, webRoot, questStatus, cadiro);
        copy.Sections.AddRange(Sections);
        copy.LoadIcons();
        return copy;
    }

    internal void LoadIcons()
    {
        Icons.Clear();
        int remaining = 2_000_000;
        foreach (var art in Sections.SelectMany(s => s.Entries).Select(e => e.Art).OfType<string>().Distinct().Take(256))
            if (IconCatalog.CachedIcon(art) is { } data && data.Length <= remaining)
            {
                Icons[art] = data;
                remaining -= data.Length;
            }
    }

    string Kind(string kind) => kind switch
    {
        "buff" => L("Бафф", "Buff"), "nerf" => L("Нерф", "Nerf"),
        "new" => L("Новое", "New"), _ => L("Нейтрально", "Neutral")
    };

    string Format(bool md)
    {
        string Safe(string s)
        {
            s = s.ReplaceLineEndings(" ");
            return md ? Regex.Replace(s.Replace("@", "@\u200b"), @"([\\*_~|<>\[\]\x60])", @"\$1") : s;
        }
        var sb = new StringBuilder(md ? "# " : "").AppendLine(Safe(Title));
        if (Sections.Count == 0) sb.AppendLine(Empty);
        foreach (var group in Sections)
        {
            sb.AppendLine().Append(md ? "## " : "").AppendLine(group.Title);
            bool hasSubgroups = group.Entries.Any(e => !string.IsNullOrEmpty(e.SubgroupTitle));
            if (hasSubgroups)
            {
                foreach (var sub in group.Entries.GroupBy(e => e.SubgroupTitle))
                {
                    if (!string.IsNullOrEmpty(sub.Key))
                        sb.AppendLine().Append(md ? "### " : "[ ").Append(Safe(sub.Key)).AppendLine(md ? "" : " ]");
                    AppendCards(sub, md ? "#### " : "");
                }
            }
            else
            {
                AppendCards(group.Entries, md ? "### " : "");
            }
        }
        return sb.ToString();

        void AppendCards(IEnumerable<PatchEntry> entries, string cardPrefix)
        {
            foreach (var card in entries.GroupBy(e => (e.Entity, e.Badge, e.SubMeta)))
            {
                sb.Append(cardPrefix).Append(Safe(card.Key.Entity));
                if (!string.IsNullOrEmpty(card.Key.Badge))
                    sb.Append(" [").Append(Safe(card.Key.Badge)).Append(']');
                if (!string.IsNullOrEmpty(card.Key.SubMeta))
                    sb.Append(' ').Append(Safe(card.Key.SubMeta));
                sb.AppendLine();
                foreach (var e in card)
                {
                    sb.Append(md ? "- **" : "• ").Append(Kind(e.Kind)).Append(md ? "** · " : " · ");
                    if (e.ChangeType == "added")
                    {
                        sb.Append("+ ").Append(Safe(e.Label)).Append(": ").Append(Safe(e.After));
                    }
                    else if (e.ChangeType == "removed")
                    {
                        sb.Append("− ").Append(Safe(e.Label)).Append(": ").Append(Safe(e.Before));
                    }
                    else
                    {
                        sb.Append(Safe(e.Label)).Append(": ");
                        if (e.Before != "—") sb.Append(Safe(e.Before)).Append(" → ");
                        sb.Append(Safe(e.After));
                        if (e.Delta.Length > 0) sb.Append(" (").Append(e.Delta).Append(')');
                    }
                    sb.AppendLine();
                }
            }
        }
    }

    internal string Html()
    {
        static string H(string s) => WebUtility.HtmlEncode(s);
        var css = File.ReadAllText(Path.Combine(webRoot, "patchnotes.css")) + "\n"
            + File.ReadAllText(Path.Combine(webRoot, "design.css"));
        var script = File.ReadAllText(Path.Combine(webRoot, "js", "studio-dom.js")) + "\n"
            + File.ReadAllText(Path.Combine(webRoot, "js", "patchnotes.js"));
        // Keep the default JSON encoder: user text must never terminate the inline script.
        var snapshot = JsonSerializer.Serialize(this, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        return $$"""
            <!doctype html><html lang="{{L("ru","en")}}" data-theme="obsidian" data-surface="journal"><meta charset=utf-8>
            <meta name=viewport content="width=device-width,initial-scale=1"><title>{{H(Title)}}</title>
            <style>body{margin:3vw;background:var(--bg);color:var(--text);font:16px/1.55 system-ui}pre{white-space:pre-wrap}{{css}}</style>
            <svg width="0" height="0" aria-hidden="true"></svg>
            <main><h1>◆ {{H(Title)}}</h1><pre>{{H(Text)}}</pre></main>
            <script>{{script}}
            patchNotes.offline(document.querySelector('main'), document.documentElement.lang, {{snapshot}});
            </script></html>
            """;
    }
}

public sealed partial class WebEditorServer
{
    Task WriteAdminChangesAsync(StudioHttpContext ctx, bool ru)
    {
        var access = _access.Current;
        var notes = new PatchNotes(ru, ru && !string.IsNullOrWhiteSpace(access.PortalTitle) ? access.PortalTitle : PatchNotes.EnglishLabel(access.PortalTitle, "LocalExile"), _state.Version, _webRoot, QuestStatus(_state.Current.Difficulty), _state.Current.EffectiveCadiroFated.CadiroEnabled ? EffectiveCadiroFatedCatalog : null);
        ctx.Response.Headers["Cache-Control"] = "no-store";
        var payload = notes.BuildAdminChanges(StashSummary(ctx), access, _catalog, _uniqueCatalog, _lootCatalog, _idolCatalog);
        return WriteJsonAsync(ctx, 200, payload);
    }

    readonly Dictionary<bool, (BalanceSnapshot State, AccessConfig Access, bool External, PatchNotes Notes)> patchCache = new();

    static bool SamePublicSnapshot(BalanceSnapshot a, BalanceSnapshot b) =>
        ReferenceEquals(a, b) || a == (b with { StashAffinitiesActive = a.StashAffinitiesActive, SaveStates = a.SaveStates, Sandbox = a.Sandbox,
            TreeMultipliers = a.TreeMultipliers, Spectres = a.Spectres, StashCommands = a.StashCommands, StashCommandsVersion = a.StashCommandsVersion });

    internal PatchNotes OnlineNotes(bool ru)
    {
        lock (patchCache)
        {
            var access = _access.Current;
            var state = _state.Current;
            long revision = _state.Version;
            bool external = AfflictionEngine.External;
            string currentQuest = QuestStatus(state.Difficulty);
            if (patchCache.TryGetValue(ru, out var hit) && hit.Notes.QuestStatus == currentQuest
                && ReferenceEquals(access, hit.Access) && hit.External == external && hit.Notes.Revision == revision
                && SamePublicSnapshot(state, hit.State))
            {
                if (!ReferenceEquals(state, hit.State)) patchCache[ru] = (state, access, external, hit.Notes);
                return hit.Notes;
            }
            var notes = new PatchNotes(ru, ru && !string.IsNullOrWhiteSpace(access.PortalTitle) ? access.PortalTitle : PatchNotes.EnglishLabel(access.PortalTitle, "LocalExile"), revision, _webRoot, currentQuest, state.EffectiveCadiroFated.CadiroEnabled ? EffectiveCadiroFatedCatalog : null);
            notes.Build(state, access, _catalog, _uniqueCatalog, _lootCatalog, _idolCatalog);
            patchCache[ru] = (state, access, external, notes);
            return notes;
        }
    }

    Task WritePatchNotesAsync(StudioHttpContext ctx, bool ru)
    {
        var notes = OnlineNotes(ru);
        if (ctx.Request.QueryString["format"] == "version")
            return WriteJsonAsync(ctx, 200, new { Ok = true, notes.SnapshotId, notes.Revision, notes.BuiltAt,
                Market = ctx.Request.QueryString["market"] == "1" ? MarketStatus() : null });
        return SendNotesAsync(ctx, notes, _sprites);
    }

    internal static CachedJson NotesJson(PatchNotes notes, bool copy = false)
    {
        // OnlineNotes replaces the document for a new revision, language, portal
        // policy, external provider or effective quest overlay.
        lock (notes)
        {
            if (copy) return notes.CopyJson ??= new(JsonSerializer.SerializeToUtf8Bytes(
                new { Ok = true, notes.Text, notes.Markdown }, JsonOptions));
            return notes.PageJson ??= new(JsonSerializer.SerializeToUtf8Bytes(new
            {
                Ok = true, notes.Title, notes.League, notes.Revision, notes.SnapshotId,
                notes.BuiltAt, notes.Empty, notes.Sections,
            }, JsonOptions));
        }
    }

    internal static async Task SendNotesAsync(StudioHttpContext ctx, PatchNotes notes, LocalSpritePack? sprites = null)
    {
        var format = ctx.Request.QueryString["format"];
        if (format == "copy") { await NotesJson(notes, copy: true).Send(ctx); return; }
        if (format is "md" or "html")
        {
            ctx.Response.Headers["Content-Disposition"] = $"attachment; filename=\"patchnotes.{format}\"";
            if (format == "md")
            {
                await WriteResponseAsync(ctx, 200, "text/markdown; charset=utf-8", notes.Markdown);
                return;
            }
            var copy = notes.ExportCopy();
            if (sprites is not null)
            {
                // Reuse the attachment budget without expanding the cached public response.
                int left = 2_000_000 - copy.Icons.Values.Sum(value => value.Length);
                foreach (var art in copy.Sections.SelectMany(s => s.Entries).Select(e => e.Art).OfType<string>().Distinct().Take(256))
                {
                    if (left < 128) break;
                    if (copy.Icons.ContainsKey(art) || await sprites.ReadAsync(art).ConfigureAwait(false) is not { } png) continue;
                    var uri = "data:image/png;base64," + Convert.ToBase64String(png);
                    if (uri.Length > left) continue;
                    copy.Icons[art] = uri;
                    left -= uri.Length;
                }
            }
            await WriteResponseAsync(ctx, 200, "text/html; charset=utf-8", copy.Html());
            return;
        }
        await NotesJson(notes).Send(ctx);
    }
}
