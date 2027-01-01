namespace BalanceStudio;

public sealed record LootItemEntry(
    string Id,
    string Name,
    string Category, // "currency" | "card" | "scarab"
    double BaseWeight,
    int DropLevel,
    string? DropScope = null,
    string? DropSourceSummary = null);

public sealed record LootUniqueEntry(
    string Key,
    string Name,
    string BaseName,
    string BaseTypeId,
    string ItemClass,
    double BaseWeight,
    bool EncounterOnly);

public sealed partial class LootCatalogBridge
{
    readonly List<LootItemEntry> _items = [];
    readonly Dictionary<string, LootItemEntry> _itemsById = new(StringComparer.Ordinal);
    readonly List<LootUniqueEntry> _uniques = [];
    readonly Dictionary<string, LootUniqueEntry> _uniquesByKey = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, double> _stockUniqueWeights = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, double> _stockRuthlessUniqueWeights = new(StringComparer.OrdinalIgnoreCase);

    public LootCatalogBridge(UniqueCatalogBridge uniqueCatalog)
    {
        Build(uniqueCatalog);
        LoadTargetCards();
    }

    public IReadOnlyList<LootItemEntry> Items => _items;
    public IReadOnlyList<LootUniqueEntry> Uniques => _uniques;
    public LootItemEntry? ItemById(string id) => _itemsById.GetValueOrDefault(id);
    public LootUniqueEntry? UniqueByKey(string key) => _uniquesByKey.GetValueOrDefault(key);

    public double StockUniqueWeight(string name) =>
        _stockUniqueWeights.TryGetValue(UniqueCatalog.NameKey(name), out double w) ? w : 0.0;

    public double StockRuthlessUniqueWeight(string name) =>
        _stockRuthlessUniqueWeights.TryGetValue(UniqueCatalog.NameKey(name), out double w) ? w : 0.0;

    // GameServer.Storage isn't a reference of the script host. The published rows are
    // exposed by the Gateway, so read their public fields once when the catalog is built.
    internal static (double Weight, int Level) CurrencyRow(object data)
    {
        var type = data.GetType();
        return type.GetProperty("Enabled")?.GetValue(data) is true
            && type.GetProperty("Weight")?.GetValue(data) is double weight && weight > 0
            && type.GetProperty("DropLevel")?.GetValue(data) is int level ? (weight, level) : default;
    }

    internal static Dictionary<string, (double Weight, int Level)> CurrencyPool(
        System.Collections.IDictionary? rows, Func<string, bool> supported)
    {
        var result = new Dictionary<string, (double Weight, int Level)>(StringComparer.Ordinal);
        if (rows is not null)
            foreach (System.Collections.DictionaryEntry row in rows)
            {
                if (row.Key is not string id || row.Value is not { } data || !supported(id)) continue;
                var entry = CurrencyRow(data);
                if (entry.Weight > 0) result[id] = entry;
            }
        // Match ItemDrops: use the compiled weights only if no usable published row exists.
        if (result.Count == 0)
            foreach (var (id, weight) in ItemDrops.Currency)
                if (supported(id)) result[id] = (weight, 0);
        return result;
    }

    void Build(UniqueCatalogBridge uniqueCatalog)
    {
        var items = Program.Items;
        if (items is null) return;

        // Fresh ItemDrops with uniques: null reads stock VillageUniqueDisenchantValues without any UniqueCatalog overlays.
        var stockDrops = new ItemDrops(items);
        var data = DropDataProvider.Default.Current;
        var currency = CurrencyPool(data.GetType().GetProperty("CurrencyWeights")?.GetValue(data) as System.Collections.IDictionary,
            id => items.Find(id) is { Supported: true } type && type.Id == id);

        // 1) Currency, Divination Cards, Scarabs
        var disabledCardRows = DisabledCardRows();
        var disabledCardIds = DisabledCardIds(data);
        var cardSources = BuildCardSourceIndex(data);
        foreach (var bt in items.All)
        {
            if (!bt.Supported || string.IsNullOrWhiteSpace(bt.Name)) continue;

            if (currency.ContainsKey(bt.Id) || (bt.Class == "StackableCurrency" && !bt.Id.Contains("/Scarabs/", StringComparison.Ordinal)))
            {
                var (weight, floor) = currency.GetValueOrDefault(bt.Id);
                var entry = new LootItemEntry(bt.Id, bt.Name, "currency", weight, Math.Max(floor, bt.DropLevel));
                _items.Add(entry);
                _itemsById[bt.Id] = entry;
            }
            else if (bt.Class == "DivinationCard")
            {
                if (disabledCardRows.Contains(bt.Row) || disabledCardIds.Contains(bt.Id)) continue;
                double w = stockDrops.PublishedCategoryWeight("card", bt.Id);
                var (scope, summary) = cardSources.Resolve(bt);
                var entry = new LootItemEntry(bt.Id, bt.Name, "card", w, bt.DropLevel, scope, summary);
                _items.Add(entry);
                _itemsById[bt.Id] = entry;
            }
            else if (bt.Id.Contains("/Scarabs/", StringComparison.Ordinal))
            {
                double w = stockDrops.PublishedCategoryWeight("scarab", bt.Id);
                var entry = new LootItemEntry(bt.Id, bt.Name, "scarab", w, bt.DropLevel);
                _items.Add(entry);
                _itemsById[bt.Id] = entry;
            }
        }

        _items.Sort((a, b) =>
        {
            int c = string.Compare(a.Category, b.Category, StringComparison.Ordinal);
            if (c != 0) return c;
            int w = a.BaseWeight.CompareTo(b.BaseWeight);
            return w != 0 ? w : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        });

        // 2) Uniques
        var stockRuthlessDrops = new ItemDrops(items, hardMode: true);
        foreach (var u in uniqueCatalog.All)
        {
            double w = stockDrops.UniqueWeight(u.Name);
            double rw = stockRuthlessDrops.UniqueWeight(u.Name);
            _stockUniqueWeights[UniqueCatalog.NameKey(u.Name)] = w;
            _stockRuthlessUniqueWeights[UniqueCatalog.NameKey(u.Name)] = rw;
            var entry = new LootUniqueEntry(
                u.Key,
                u.Name,
                u.BaseName,
                u.BaseTypeId,
                u.ItemClass,
                w,
                u.StockDefinition.EncounterOnly);
            _uniques.Add(entry);
            _uniquesByKey[u.Key] = entry;
        }
    }

    static HashSet<int> DisabledCardRows()
    {
        var result = new HashSet<int>();
        if (GameServer.Core.ClientTables.TableOrNull("CurrencyItems") is not { } table) return result;
        foreach (var row in table)
            if (string.Equals(row.Text("Description"), "Disabled", StringComparison.OrdinalIgnoreCase)
                && row.IntOrNull("BaseItemTypesKey") is int key)
                result.Add(key);
        return result;
    }

    static HashSet<string> DisabledCardIds(object dropData)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (dropData.GetType().GetProperty("ItemWeights")?.GetValue(dropData) is not System.Collections.IDictionary weights)
            return result;
        foreach (System.Collections.DictionaryEntry entry in weights)
        {
            if (entry.Value is not { } row) continue;
            var t = row.GetType();
            if (t.GetProperty("Category")?.GetValue(row) is string cat
                && string.Equals(cat, "card", StringComparison.OrdinalIgnoreCase)
                && t.GetProperty("Enabled")?.GetValue(row) is false
                && t.GetProperty("ItemId")?.GetValue(row) is string id
                && !string.IsNullOrWhiteSpace(id))
                result.Add(id);
        }
        return result;
    }

    sealed class CardSourceIndex
    {
        readonly Dictionary<string, HashSet<string>> _maps = new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, HashSet<string>> _campaign = new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, HashSet<string>> _bosses = new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, HashSet<string>> _leagues = new(StringComparer.OrdinalIgnoreCase);

        static void Add(Dictionary<string, HashSet<string>> dict, string cardKey, string label)
        {
            if (string.IsNullOrWhiteSpace(cardKey) || string.IsNullOrWhiteSpace(label)) return;
            if (!dict.TryGetValue(cardKey, out var set))
                dict[cardKey] = set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            set.Add(label.Trim());
        }

        public void AddMap(string cardKey, string label) => Add(_maps, cardKey, label);
        public void AddCampaign(string cardKey, string label) => Add(_campaign, cardKey, label);
        public void AddBoss(string cardKey, string label) => Add(_bosses, cardKey, label);
        public void AddLeague(string cardKey, string label) => Add(_leagues, cardKey, label);

        HashSet<string> Merge(Dictionary<string, HashSet<string>> dict, ItemCatalog.BaseType bt)
        {
            var merged = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (dict.TryGetValue(bt.Id, out var byId)) merged.UnionWith(byId);
            if (dict.TryGetValue(bt.Name, out var byName)) merged.UnionWith(byName);
            return merged;
        }

        static string FormatSummary(IEnumerable<string> names)
        {
            var list = names.Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (list.Count == 0) return "";
            if (list.Count <= 3) return string.Join(", ", list);
            return $"{string.Join(", ", list.Take(3))} +{list.Count - 3}";
        }

        public (string Scope, string? Summary) Resolve(ItemCatalog.BaseType bt)
        {
            var maps = Merge(_maps, bt);
            var bosses = Merge(_bosses, bt);
            var leagues = Merge(_leagues, bt);
            var campaign = Merge(_campaign, bt);
            bool hasBossTag = bt.Tags.Contains("boss_drop_card");

            if (maps.Count > 0 && (bosses.Count > 0 || hasBossTag))
            {
                var combined = maps.Concat(bosses);
                string sum = FormatSummary(combined);
                return ("map_boss", sum.Length > 0 ? sum : null);
            }
            if (maps.Count > 0)
            {
                string sum = FormatSummary(maps);
                return ("map", sum.Length > 0 ? sum : null);
            }
            if (bosses.Count > 0 || hasBossTag)
            {
                string sum = FormatSummary(bosses);
                return ("boss", sum.Length > 0 ? sum : null);
            }
            if (leagues.Count > 0)
            {
                string sum = FormatSummary(leagues);
                return ("league", sum.Length > 0 ? sum : null);
            }
            if (campaign.Count > 0)
            {
                string sum = FormatSummary(campaign);
                return ("campaign", sum.Length > 0 ? sum : null);
            }
            return ("global", null);
        }
    }

    static string CleanAreaLabel(string raw, Dictionary<string, string> worldAreaNames)
    {
        string label = worldAreaNames.TryGetValue(raw, out var named) && !string.IsNullOrWhiteSpace(named) ? named : raw;
        const string mapSuffix = " Map";
        if (label.EndsWith(mapSuffix, StringComparison.OrdinalIgnoreCase) && label.Length > mapSuffix.Length)
            label = label[..^mapSuffix.Length];
        return label.Trim();
    }

    static string CleanBossLabel(string bossId, Dictionary<string, string> bossNames)
    {
        if (bossNames.TryGetValue(bossId, out var named) && !string.IsNullOrWhiteSpace(named))
            return named.Trim();
        int slash = bossId.LastIndexOf('/');
        string tail = slash >= 0 && slash + 1 < bossId.Length ? bossId[(slash + 1)..] : bossId;
        return tail.Trim();
    }

    static CardSourceIndex BuildCardSourceIndex(object dropData)
    {
        var index = new CardSourceIndex();
        var worldAreaNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (GameServer.Core.ClientTables.TableOrNull("WorldAreas") is { } areas)
        {
            foreach (var row in areas)
            {
                if (row.TextOrNull("Id") is { Length: > 0 } id && row.TextOrNull("Name") is { Length: > 0 } name)
                    worldAreaNames.TryAdd(id, name);
            }
        }

        var dt = dropData.GetType();
        var bossNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (dt.GetProperty("Bosses")?.GetValue(dropData) is System.Collections.IDictionary bosses)
        {
            foreach (System.Collections.DictionaryEntry entry in bosses)
            {
                if (entry.Value is not { } row) continue;
                var bt = row.GetType();
                if (bt.GetProperty("BossId")?.GetValue(row) is string bid
                    && bt.GetProperty("BossName")?.GetValue(row) is string bname
                    && !string.IsNullOrWhiteSpace(bid) && !string.IsNullOrWhiteSpace(bname))
                    bossNames.TryAdd(bid, bname);
            }
        }

        if (dt.GetProperty("CardAreas")?.GetValue(dropData) is System.Collections.IDictionary cardAreas)
        {
            foreach (System.Collections.DictionaryEntry entry in cardAreas)
            {
                if (entry.Value is not { } row) continue;
                var rt = row.GetType();
                if (rt.GetProperty("CardId")?.GetValue(row) is not string cardId || string.IsNullOrWhiteSpace(cardId))
                    continue;
                int minTier = rt.GetProperty("MinMapTier")?.GetValue(row) is int mt ? mt : 0;
                string areaName = rt.GetProperty("AreaName")?.GetValue(row) as string ?? "";
                string areaId = rt.GetProperty("AreaId")?.GetValue(row) as string ?? "";
                string label = !string.IsNullOrWhiteSpace(areaName)
                    ? CleanAreaLabel(areaName, worldAreaNames)
                    : CleanAreaLabel(areaId, worldAreaNames);
                if (minTier == 0) index.AddCampaign(cardId, label);
                else index.AddMap(cardId, label);
            }
        }

        if (dt.GetProperty("CardSources")?.GetValue(dropData) is System.Collections.IDictionary cardSources)
        {
            foreach (System.Collections.DictionaryEntry entry in cardSources)
            {
                if (entry.Value is not { } row) continue;
                var rt = row.GetType();
                if (rt.GetProperty("CardId")?.GetValue(row) is not string cardId || string.IsNullOrWhiteSpace(cardId))
                    continue;
                string kind = rt.GetProperty("SourceKind")?.GetValue(row) as string ?? "";
                string srcId = rt.GetProperty("SourceId")?.GetValue(row) as string ?? "";
                if (kind.Equals("area", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(srcId))
                {
                    index.AddMap(cardId, CleanAreaLabel(srcId, worldAreaNames));
                }
                else if (kind.Equals("boss", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(srcId))
                {
                    index.AddBoss(cardId, CleanBossLabel(srcId, bossNames));
                }
                else if (kind.Equals("league", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(srcId))
                {
                    if (srcId.Equals("GlobalMaps", StringComparison.OrdinalIgnoreCase)) continue;
                    if (srcId.StartsWith("AreaCard:", StringComparison.OrdinalIgnoreCase))
                    {
                        string areaList = srcId["AreaCard:".Length..];
                        foreach (var part in areaList.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                            index.AddMap(cardId, CleanAreaLabel(part, worldAreaNames));
                    }
                    else
                    {
                        index.AddLeague(cardId, srcId);
                    }
                }
            }
        }

        if (dt.GetProperty("BossItems")?.GetValue(dropData) is System.Collections.IDictionary bossItems)
        {
            foreach (System.Collections.DictionaryEntry entry in bossItems)
            {
                if (entry.Value is not { } row) continue;
                var rt = row.GetType();
                string itemId = rt.GetProperty("ItemId")?.GetValue(row) as string ?? "";
                string kind = rt.GetProperty("ItemKind")?.GetValue(row) as string ?? "";
                string bossId = rt.GetProperty("BossId")?.GetValue(row) as string ?? "";
                if (string.IsNullOrWhiteSpace(itemId)) continue;
                if (kind.Equals("card", StringComparison.OrdinalIgnoreCase)
                    || itemId.Contains("DivinationCard", StringComparison.OrdinalIgnoreCase))
                    index.AddBoss(itemId, CleanBossLabel(bossId, bossNames));
            }
        }

        if (dt.GetProperty("BossPoolsOrEmpty")?.GetValue(dropData) is System.Collections.IDictionary bossPools)
        {
            foreach (System.Collections.DictionaryEntry entry in bossPools)
            {
                if (entry.Value is not System.Collections.IEnumerable rows) continue;
                foreach (var row in rows)
                {
                    if (row is null) continue;
                    var rt = row.GetType();
                    if (rt.GetProperty("Enabled")?.GetValue(row) is false) continue;
                    string itemId = rt.GetProperty("ItemId")?.GetValue(row) as string ?? "";
                    string kind = rt.GetProperty("ItemKind")?.GetValue(row) as string ?? "";
                    string bossId = rt.GetProperty("BossId")?.GetValue(row) as string ?? "";
                    if (string.IsNullOrWhiteSpace(itemId)) continue;
                    if (kind.Equals("card", StringComparison.OrdinalIgnoreCase)
                        || itemId.Contains("DivinationCard", StringComparison.OrdinalIgnoreCase))
                        index.AddBoss(itemId, CleanBossLabel(bossId, bossNames));
                }
            }
        }

        return index;
    }

    public void AppendPatchNotes(List<string> lines, BalanceSnapshot snap, bool ru)
    {
        var cfg = snap.Loot;
        if (cfg is null || cfg.IsEmpty) return;

        lines.Add("");
        lines.Add(ru ? "=== Лут и веса выпадения ===" : "=== Loot & Drop Weights ===");

        if (!cfg.Global.IsDefault)
        {
            var g = cfg.Global;
            var parts = new List<string>();
            if (Math.Abs(g.Quantity - 1.0) > 1e-6) parts.Add($"IIQ ×{g.Quantity:0.##}");
            if (Math.Abs(g.Rarity - 1.0) > 1e-6) parts.Add($"IIR ×{g.Rarity:0.##}");
            if (Math.Abs(g.Gold - 1.0) > 1e-6) parts.Add((ru ? "Золото" : "Gold") + $" ×{g.Gold:0.##}");
            if (Math.Abs(g.Maps - 1.0) > 1e-6) parts.Add((ru ? "Карты" : "Maps") + $" ×{g.Maps:0.##}");
            if (parts.Count > 0) lines.Add($"• {(ru ? "Глобально" : "Global")}: {string.Join(", ", parts)}");
        }

        if (!cfg.Categories.IsDefault)
        {
            var c = cfg.Categories;
            var parts = new List<string>();
            if (Math.Abs(c.Currency - 1.0) > 1e-6) parts.Add($"Currency ×{c.Currency:0.##}");
            if (Math.Abs(c.Gems - 1.0) > 1e-6) parts.Add($"Gems ×{c.Gems:0.##}");
            if (Math.Abs(c.Flasks - 1.0) > 1e-6) parts.Add($"Flasks ×{c.Flasks:0.##}");
            if (Math.Abs(c.Equipment - 1.0) > 1e-6) parts.Add($"Equipment ×{c.Equipment:0.##}");
            if (Math.Abs(c.Cards - 1.0) > 1e-6) parts.Add($"Cards ×{c.Cards:0.##}");
            if (Math.Abs(c.Scarabs - 1.0) > 1e-6) parts.Add($"Scarabs ×{c.Scarabs:0.##}");
            if (parts.Count > 0) lines.Add($"• {(ru ? "Категории" : "Categories")}: {string.Join(", ", parts)}");
        }

        foreach (var (key, p) in cfg.MonsterProfiles.OrderBy(kv => kv.Key))
        {
            if (p.IsDefault) continue;
            var parts = new List<string>();
            if (Math.Abs(p.Quantity - 1.0) > 1e-6) parts.Add($"IIQ ×{p.Quantity:0.##}");
            if (Math.Abs(p.Rarity - 1.0) > 1e-6) parts.Add($"IIR ×{p.Rarity:0.##}");
            if (Math.Abs(p.Gold - 1.0) > 1e-6) parts.Add($"Gold ×{p.Gold:0.##}");
            if (Math.Abs(p.Maps - 1.0) > 1e-6) parts.Add($"Maps ×{p.Maps:0.##}");
            if (Math.Abs(p.Cards - 1.0) > 1e-6) parts.Add($"Cards ×{p.Cards:0.##}");
            if (Math.Abs(p.Scarabs - 1.0) > 1e-6) parts.Add($"Scarabs ×{p.Scarabs:0.##}");
            if (parts.Count > 0) lines.Add($"• {(ru ? "Монстры" : "Monsters")} [{key}]: {string.Join(", ", parts)}");
        }

        if (cfg.RareAffixScaling is { Enabled: true } aff && !aff.IsDefault)
        {
            lines.Add(ru
                ? $"• Скейлинг редких аффиксов (от {aff.MinAffixes}+): +{aff.IiqPerAffix * 100:0.#}% IIQ, +{aff.IirPerAffix * 100:0.#}% IIR, +{aff.GoldPerAffix * 100:0.#}% Gold, +{aff.CardsPerAffix * 100:0.#}% Cards, +{aff.ScarabsPerAffix * 100:0.#}% Scarabs"
                : $"• Rare Affix Scaling ({aff.MinAffixes}+): +{aff.IiqPerAffix * 100:0.#}% IIQ, +{aff.IirPerAffix * 100:0.#}% IIR, +{aff.GoldPerAffix * 100:0.#}% Gold, +{aff.CardsPerAffix * 100:0.#}% Cards, +{aff.ScarabsPerAffix * 100:0.#}% Scarabs");
        }

        if (cfg.RareAffixScaling?.DangerousMods is { Count: > 0 } dm)
        {
            var dParts = dm.Select(kv => $"{kv.Key} ×{kv.Value:0.##}");
            lines.Add($"• {(ru ? "Опасные моды монстров" : "Dangerous Monster Mods")}: {string.Join(", ", dParts)}");
        }

        if (!cfg.Chests.IsDefault)
        {
            var ch = cfg.Chests;
            var parts = new List<string>();
            if (Math.Abs(ch.ChestMultiplier - 1.0) > 1e-6) parts.Add($"Chests ×{ch.ChestMultiplier:0.##}");
            if (Math.Abs(ch.StrongboxMultiplier - 1.0) > 1e-6) parts.Add($"Strongboxes ×{ch.StrongboxMultiplier:0.##}");
            if (Math.Abs(ch.VaalVesselMultiplier - 1.0) > 1e-6) parts.Add($"Vaal Vessels ×{ch.VaalVesselMultiplier:0.##}");
            if (parts.Count > 0) lines.Add($"• {(ru ? "Сундуки" : "Containers")}: {string.Join(", ", parts)}");
        }

        if (!cfg.TierBoosts.IsDefault)
        {
            var tb = cfg.TierBoosts;
            var parts = new List<string>();
            if (tb.RareCurrency.IsActive) parts.Add($"Currency(≤{tb.RareCurrency.MaxBaseWeight:0.####}) ×{tb.RareCurrency.Multiplier:0.##}");
            if (tb.RareCards.IsActive) parts.Add($"Cards(≤{tb.RareCards.MaxBaseWeight:0.##}) ×{tb.RareCards.Multiplier:0.##}");
            if (tb.RareScarabs.IsActive) parts.Add($"Scarabs(≤{tb.RareScarabs.MaxBaseWeight:0.##}) ×{tb.RareScarabs.Multiplier:0.##}");
            if (tb.RareUniques.IsActive) parts.Add($"Uniques(≤{tb.RareUniques.MaxBaseWeight:0.####}) ×{tb.RareUniques.Multiplier:0.##}");
            if (parts.Count > 0) lines.Add($"• {(ru ? "Буст редких тиров" : "Rare Tier Boosts")}: {string.Join(", ", parts)}");
        }

        if (cfg.ItemWeights.Count > 0)
        {
            var itemsList = cfg.ItemWeights.OrderBy(kv => _itemsById.GetValueOrDefault(kv.Key)?.Name ?? kv.Key)
                .Select(kv => $"{_itemsById.GetValueOrDefault(kv.Key)?.Name ?? kv.Key}: {(kv.Value == 0 ? (ru ? "Выкл" : "Off") : $"×{kv.Value:0.#########}")}");
            lines.Add($"• {(ru ? "Отдельные предметы" : "Single Items")} ({cfg.ItemWeights.Count}): {string.Join(", ", itemsList)}");
        }

        if (cfg.UniqueWeights.Count > 0)
        {
            var uList = cfg.UniqueWeights.OrderBy(kv => _uniquesByKey.GetValueOrDefault(kv.Key)?.Name ?? kv.Key)
                .Select(kv =>
                {
                    string name = _uniquesByKey.GetValueOrDefault(kv.Key)?.Name ?? kv.Key;
                    var w = kv.Value;
                    var srcs = new List<string>();
                    string Weight(double f) => f == 0 ? (ru ? "Выкл (→ редкий)" : "Off (→ rare)") : $"×{f:0.#########}";
                    if (w.GlobalFactor is double gf) srcs.Add($"{(ru ? "Общий" : "Global")} {Weight(gf)}");
                    if (w.MonsterKillFactor is double mf) srcs.Add($"{(ru ? "Монстры" : "Mobs")}({w.MonsterRarity}) {Weight(mf)}");
                    if (w.StrongboxFactor is double sf) srcs.Add($"{(ru ? "Ларцы" : "Strongboxes")} {Weight(sf)}");
                    if (w.ContainerFactor is double cf) srcs.Add($"{(ru ? "Сундуки" : "Containers")} {Weight(cf)}");
                    return $"{name} [{string.Join(", ", srcs)}]";
                });
            lines.Add($"• {(ru ? "Веса уников" : "Unique Weights")} ({cfg.UniqueWeights.Count}): {string.Join("; ", uList)}");
        }
    }
}
