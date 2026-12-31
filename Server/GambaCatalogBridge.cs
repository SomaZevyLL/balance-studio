namespace BalanceStudio;

public sealed record VoidbornFoilEntry(byte Foil, double Weight);

public sealed record VoidbornUniqueEntry(
    string Name,
    double TotalBaseWeight,
    IReadOnlyList<VoidbornFoilEntry> Foils);

public sealed record ValdoOutcomeRow(
    string MapName,
    string? AreaId,
    string Reward,
    byte Foil,
    double Weight);

public sealed record ValdoRewardEntry(
    string Name,
    double TotalBaseWeight,
    int MapCount,
    IReadOnlyList<ValdoOutcomeRow> Outcomes);

public sealed record ValdoMapModEntry(
    string ModId,
    string Label,
    int BaseWeight);

public sealed record ChanceBaseEntry(
    string BaseTypeId,
    string BaseName,
    string ItemClass,
    IReadOnlyList<string> UniqueNames,
    double StockTotalWeight);

public sealed record AncientGroupEntry(
    string GroupKey,
    string ItemClass,
    int Width,
    int Height,
    int UniqueCount);

public sealed record GambaUniqueEntry(
    string NameKey,
    string Name,
    string BaseName,
    string BaseTypeId,
    string ItemClass,
    int Width,
    int Height,
    int MinDropLevel,
    double BaseWeight);

public sealed record GambaSimRow(
    string Name,
    int Hits,
    double HitPct,
    double AvgPerHit,
    double BaseWeight,
    double EffectiveWeight);

public sealed record GambaSimResult(
    string Mode,
    int Rolls,
    int TotalHits,
    double TotalHitPct,
    double EffectiveUniqueChancePct,
    string? TargetName,
    int TargetHits,
    double TargetHitPct,
    double TargetAvgRolls,
    int PoolSize,
    IReadOnlyList<GambaSimRow> TopDrops,
    IReadOnlyList<GambaSimRow> RareDrops,
    string? Note = null,
    double? VoidMapPct = null,
    IReadOnlyDictionary<string, int>? FoilCounts = null);

public sealed class GambaCatalogBridge
{
    readonly LootCatalogBridge _lootCatalog;
    readonly List<GambaUniqueEntry> _chanceUniques = [];
    readonly Dictionary<string, GambaUniqueEntry> _chanceUniqueByKey = new(StringComparer.OrdinalIgnoreCase);
    readonly List<ChanceBaseEntry> _chanceBases = [];

    readonly List<GambaUniqueEntry> _ancientUniques = [];
    readonly Dictionary<string, GambaUniqueEntry> _ancientUniqueByKey = new(StringComparer.OrdinalIgnoreCase);
    readonly List<AncientGroupEntry> _ancientGroups = [];

    readonly List<VoidbornUniqueEntry> _voidbornUniques = [];
    readonly Dictionary<string, VoidbornUniqueEntry> _voidbornByName = new(StringComparer.OrdinalIgnoreCase);

    readonly List<LootItemEntry> _stackedCards = [];
    readonly Dictionary<string, LootItemEntry> _stackedCardById = new(StringComparer.Ordinal);

    readonly List<ValdoOutcomeRow> _valdoOutcomes = [];
    readonly List<ValdoRewardEntry> _valdoRewards = [];
    readonly Dictionary<string, ValdoRewardEntry> _valdoRewardByName = new(StringComparer.OrdinalIgnoreCase);
    readonly List<ValdoMapModEntry> _valdoMapMods = [];
    readonly Dictionary<string, ValdoMapModEntry> _valdoMapModById = new(StringComparer.Ordinal);

    public GambaCatalogBridge(LootCatalogBridge lootCatalog)
    {
        _lootCatalog = lootCatalog;
        Build();
    }

    public IReadOnlyList<GambaUniqueEntry> ChanceUniques => _chanceUniques;
    public IReadOnlyList<ChanceBaseEntry> ChanceBases => _chanceBases;
    public IReadOnlyList<GambaUniqueEntry> AncientUniques => _ancientUniques;
    public IReadOnlyList<AncientGroupEntry> AncientGroups => _ancientGroups;
    public IReadOnlyList<VoidbornUniqueEntry> VoidbornUniques => _voidbornUniques;
    public IReadOnlyList<LootItemEntry> StackedCards => _stackedCards;
    public IReadOnlyList<ValdoOutcomeRow> ValdoOutcomes => _valdoOutcomes;
    public IReadOnlyList<ValdoRewardEntry> ValdoRewards => _valdoRewards;
    public IReadOnlyList<ValdoMapModEntry> ValdoMapMods => _valdoMapMods;

    public GambaUniqueEntry? ChanceUniqueByKey(string key) => _chanceUniqueByKey.GetValueOrDefault(UniqueCatalog.NameKey(key));
    public GambaUniqueEntry? AncientUniqueByKey(string key) => _ancientUniqueByKey.GetValueOrDefault(UniqueCatalog.NameKey(key));
    public VoidbornUniqueEntry? VoidbornByName(string name) => _voidbornByName.GetValueOrDefault(name.Trim());
    public LootItemEntry? StackedCardById(string id) => _stackedCardById.GetValueOrDefault(id);
    public ValdoRewardEntry? ValdoRewardByName(string name) => _valdoRewardByName.GetValueOrDefault(name.Trim());
    public ValdoMapModEntry? ValdoMapModById(string id) => _valdoMapModById.GetValueOrDefault(id.Trim());

    void Build()
    {
        var items = Program.Items;
        if (items is null) return;
        var uniques = new UniqueCatalog(items);

        var dropLevels = ReadUniqueDropLevels();

        // 1) Chanceable uniques & bases (exact OrbOfChanceUnique.IsChanceable eligibility)
        var chanceSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var stockChanceLookup = OrbOfChanceUnique.BuildLookup(items, uniques, _lootCatalog.StockUniqueWeight);
        foreach (var (baseId, pool) in stockChanceLookup)
        {
            var bt = items.Find(baseId);
            string baseName = bt?.Name ?? baseId;
            string itemClass = bt?.Class ?? "";
            var names = pool.Candidates.Select(c => c.Definition.Name).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
            _chanceBases.Add(new ChanceBaseEntry(baseId, baseName, itemClass, names, Math.Round(pool.TotalWeight, 6)));

            foreach (var cand in pool.Candidates)
            {
                string nk = UniqueCatalog.NameKey(cand.Definition.Name);
                if (!chanceSeen.Add(nk)) continue;
                int minLvl = Math.Max(bt?.DropLevel ?? 1, cand.Definition.MinDropLevel ?? 0);
                if (dropLevels.TryGetValue(cand.Definition.Name, out int dl)) minLvl = Math.Max(minLvl, dl);
                var entry = new GambaUniqueEntry(
                    nk,
                    cand.Definition.Name,
                    baseName,
                    baseId,
                    itemClass,
                    bt?.Width ?? 1,
                    bt?.Height ?? 1,
                    minLvl,
                    Math.Round(cand.Weight, 6));
                _chanceUniques.Add(entry);
                _chanceUniqueByKey[nk] = entry;
            }
        }
        _chanceBases.Sort((a, b) => string.Compare(a.BaseName, b.BaseName, StringComparison.OrdinalIgnoreCase));
        _chanceUniques.Sort((a, b) =>
        {
            int w = a.BaseWeight.CompareTo(b.BaseWeight);
            return w != 0 ? w : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        });

        // 2) Ancient Orb eligible uniques & (Class, W, H) groups (matches UniqueCatalog.Reforge eligibility)
        var ancientSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var groupCounts = new Dictionary<(string Class, int W, int H), int>();
        foreach (var def in uniques.All)
        {
            if (def.EncounterOnly || def.Corrupted || def.Name.StartsWith("Replica ", StringComparison.Ordinal)) continue;
            double w = _lootCatalog.StockUniqueWeight(def.Name);
            if (!double.IsFinite(w) || w <= 0) continue;
            if (items.Find(def.BaseTypeId) is not { Supported: true } bt) continue;
            if (!ItemDrops.EquipmentClasses.Contains(bt.Class) || bt.Class is "Jewel" or "AbyssJewel") continue;
            if (uniques.NameWord(def) is null) continue;

            var gk = (bt.Class, bt.Width, bt.Height);
            groupCounts[gk] = groupCounts.GetValueOrDefault(gk) + 1;

            string nk = UniqueCatalog.NameKey(def.Name);
            if (!ancientSeen.Add(nk)) continue;
            int minLvl = Math.Max(bt.DropLevel, def.MinDropLevel ?? 0);
            if (dropLevels.TryGetValue(def.Name, out int dl)) minLvl = Math.Max(minLvl, dl);
            var entry = new GambaUniqueEntry(
                nk,
                def.Name,
                bt.Name,
                bt.Id,
                bt.Class,
                bt.Width,
                bt.Height,
                minLvl,
                Math.Round(w, 6));
            _ancientUniques.Add(entry);
            _ancientUniqueByKey[nk] = entry;
        }
        _ancientUniques.Sort((a, b) =>
        {
            int w = a.BaseWeight.CompareTo(b.BaseWeight);
            return w != 0 ? w : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        });
        foreach (var ((cls, w, h), count) in groupCounts)
        {
            if (count < 2) continue; // Ancient Orb requires at least 2 distinct uniques in the class+size pool to reforge
            _ancientGroups.Add(new AncientGroupEntry($"{cls}|{w}x{h}", cls, w, h, count));
        }
        _ancientGroups.Sort((a, b) =>
        {
            int c = string.Compare(a.ItemClass, b.ItemClass, StringComparison.OrdinalIgnoreCase);
            if (c != 0) return c;
            int aw = (a.Width * 10 + a.Height).CompareTo(b.Width * 10 + b.Height);
            return aw;
        });

        // 3) Voidborn Reliquary outcomes from world.db (read-only via GameData.Store reflection to avoid GameServer.Storage ref)
        LoadVoidbornOutcomes();

        // 4) Valdo's Puzzle Box outcomes & map mods from world.db
        LoadValdoOutcomes();
        LoadValdoMapMods();

        // 5) Stacked Deck divination cards
        foreach (var item in _lootCatalog.Items)
        {
            if (item.Category != "card") continue;
            _stackedCards.Add(item);
            _stackedCardById[item.Id] = item;
        }
        _stackedCards.Sort((a, b) =>
        {
            int w = a.BaseWeight.CompareTo(b.BaseWeight);
            return w != 0 ? w : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        });
    }

    static Dictionary<string, int> ReadUniqueDropLevels()
    {
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var snap = DropDataProvider.Default.Current;
            var dictObj = snap.GetType().GetProperty("UniqueDropLevelsOrEmpty")?.GetValue(snap);
            if (dictObj is System.Collections.IEnumerable entries)
            {
                foreach (var entry in entries)
                {
                    if (entry is null) continue;
                    var t = entry.GetType();
                    string? key = t.GetProperty("Key")?.GetValue(entry) as string;
                    var val = t.GetProperty("Value")?.GetValue(entry);
                    if (string.IsNullOrEmpty(key) || val is null) continue;
                    if (val.GetType().GetProperty("MinDropLevel")?.GetValue(val) is int lvl)
                        result[key] = lvl;
                }
            }
        }
        catch { }
        return result;
    }

    void LoadVoidbornOutcomes()
    {
        try
        {
            var store = typeof(GameData).GetProperty("Store")?.GetValue(null);
            if (store is null) return;
            var loadRows = store.GetType().GetMethod("LoadRows", [typeof(string), typeof(string)]);
            if (loadRows?.Invoke(store, ["voidborn_reliquary_outcomes", "reward, foil"]) is not System.Collections.IEnumerable rows)
                return;

            var grouped = new Dictionary<string, List<VoidbornFoilEntry>>(StringComparer.OrdinalIgnoreCase);
            foreach (var rowObj in rows)
            {
                if (rowObj is not IDictionary<string, object?> r) continue;
                string reward = ((string?)r["reward"] ?? "").Trim();
                if (string.IsNullOrEmpty(reward)) continue;
                byte foil = (byte)Convert.ToInt64(r["foil"]);
                double weight = Convert.ToDouble(r["weight"]);
                if (!double.IsFinite(weight) || weight <= 0) continue;
                if (!grouped.TryGetValue(reward, out var list))
                    grouped[reward] = list = [];
                list.Add(new VoidbornFoilEntry(foil, weight));
            }
            foreach (var (name, foils) in grouped)
            {
                double total = foils.Sum(f => f.Weight);
                var entry = new VoidbornUniqueEntry(name, Math.Round(total, 6), foils);
                _voidbornUniques.Add(entry);
                _voidbornByName[name] = entry;
            }
            _voidbornUniques.Sort((a, b) =>
            {
                int w = a.TotalBaseWeight.CompareTo(b.TotalBaseWeight);
                return w != 0 ? w : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
        }
        catch
        {
            // Table absent or unreadable — keep empty list gracefully.
        }
    }

    void LoadValdoOutcomes()
    {
        try
        {
            var store = typeof(GameData).GetProperty("Store")?.GetValue(null);
            if (store is null) return;
            var loadRows = store.GetType().GetMethod("LoadRows", [typeof(string), typeof(string)]);
            if (loadRows?.Invoke(store, ["valdo_box_outcomes", "id"]) is not System.Collections.IEnumerable rows)
                return;

            var grouped = new Dictionary<string, List<ValdoOutcomeRow>>(StringComparer.OrdinalIgnoreCase);
            foreach (var rowObj in rows)
            {
                if (rowObj is not IDictionary<string, object?> r) continue;
                string reward = ((string?)r["reward"] ?? "").Trim();
                if (string.IsNullOrEmpty(reward)) continue;
                string mapName = ((string?)r["map_name"] ?? "Valdo Map").Trim();
                string? areaId = r["area_id"] as string;
                if (string.IsNullOrWhiteSpace(areaId)) areaId = null;
                byte foil = (byte)Math.Clamp(Convert.ToInt64(r["foil"]), 0, 255);
                double weight = Convert.ToDouble(r["weight"]);
                if (!double.IsFinite(weight) || weight <= 0) continue;

                var outcome = new ValdoOutcomeRow(mapName, areaId, reward, foil, weight);
                _valdoOutcomes.Add(outcome);
                if (!grouped.TryGetValue(reward, out var list))
                    grouped[reward] = list = [];
                list.Add(outcome);
            }
            foreach (var (name, list) in grouped)
            {
                double total = list.Sum(o => o.Weight);
                var entry = new ValdoRewardEntry(name, Math.Round(total, 6), list.Count, list);
                _valdoRewards.Add(entry);
                _valdoRewardByName[name] = entry;
            }
            _valdoRewards.Sort((a, b) =>
            {
                int w = a.TotalBaseWeight.CompareTo(b.TotalBaseWeight);
                return w != 0 ? w : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
        }
        catch
        {
            // Table absent or unreadable — keep empty list gracefully.
        }
    }

    void LoadValdoMapMods()
    {
        try
        {
            var store = typeof(GameData).GetProperty("Store")?.GetValue(null);
            if (store is null) return;
            var loadRows = store.GetType().GetMethod("LoadRows", [typeof(string), typeof(string)]);
            if (loadRows?.Invoke(store, ["valdo_map_mods", "mod_id"]) is not System.Collections.IEnumerable rows)
                return;

            var modCatalog = Program.Items?.Mods;
            foreach (var rowObj in rows)
            {
                if (rowObj is not IDictionary<string, object?> r) continue;
                string modId = ((string?)r["mod_id"] ?? "").Trim();
                if (string.IsNullOrEmpty(modId)) continue;
                int weight = (int)Convert.ToInt64(r["weight"]);
                if (weight <= 0) continue;
                string label = FormatValdoModLabel(modId, modCatalog);
                var entry = new ValdoMapModEntry(modId, label, weight);
                _valdoMapMods.Add(entry);
                _valdoMapModById[modId] = entry;
            }
            _valdoMapMods.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            // Table absent or unreadable — keep empty list gracefully.
        }
    }

    static string FormatValdoModLabel(string modId, ModCatalog? modCatalog)
    {
        if (modCatalog?.ById(modId) is { Name.Length: > 0 } mod)
            return mod.Name;
        string clean = modId.StartsWith("MapSupporter", StringComparison.Ordinal)
            ? modId["MapSupporter".Length..]
            : modId;
        clean = clean.TrimEnd('_');
        if (clean.Length == 0) return modId;
        var sb = new System.Text.StringBuilder(clean.Length + 8);
        for (int i = 0; i < clean.Length; i++)
        {
            char c = clean[i];
            if (c == '_') { sb.Append(' '); continue; }
            if (i > 0 && char.IsUpper(c) && (char.IsLower(clean[i - 1]) || (i + 1 < clean.Length && char.IsLower(clean[i + 1]))))
                sb.Append(' ');
            sb.Append(c);
        }
        return sb.ToString().Trim();
    }

    public static string BaseValdoRewardName(string reward)
    {
        int idx = reward.LastIndexOf(" (", StringComparison.Ordinal);
        return idx > 0 && reward.EndsWith(')') ? reward[..idx].Trim() : reward.Trim();
    }

    // ---- Shared weight evaluators (used by both live hooks and 10,000-roll simulator) ----

    public double ResolveLootGlobalUniqueFactor(string uniqueName, LootBalanceConfig? loot)
    {
        if (loot is null || loot.IsEmpty) return 1.0;
        double stock = _lootCatalog.StockUniqueWeight(uniqueName);
        if (stock <= 0) return 1.0;

        double mult = 1.0;
        if (loot.TierBoosts?.RareUniques is { IsActive: true } tier && stock <= tier.MaxBaseWeight)
            mult *= tier.Multiplier;

        string nk = UniqueCatalog.NameKey(uniqueName);
        foreach (var u in _lootCatalog.Uniques)
        {
            if (!UniqueCatalog.NameKey(u.Name).Equals(nk, StringComparison.OrdinalIgnoreCase)) continue;
            if (loot.UniqueWeights.TryGetValue(u.Key, out var w) && w.GlobalFactor is double gf)
            {
                mult *= gf;
                break;
            }
        }
        return double.IsFinite(mult) && mult >= 0 ? mult : 1.0;
    }

    public double EffectiveChanceWeight(string uniqueName, ChanceGambaConfig cfg, LootBalanceConfig? loot)
    {
        double stock = _lootCatalog.StockUniqueWeight(uniqueName);
        if (!double.IsFinite(stock) || stock <= 0) return 0.0;

        double mult = 1.0;
        if (cfg.UseLootWeights)
            mult *= ResolveLootGlobalUniqueFactor(uniqueName, loot);
        if (cfg.RareUniques is { IsActive: true } tier && stock <= tier.MaxBaseWeight)
            mult *= tier.Multiplier;
        string nk = UniqueCatalog.NameKey(uniqueName);
        if (cfg.UniqueWeights is not null && cfg.UniqueWeights.TryGetValue(nk, out double ov))
            mult *= ov;

        double w = stock * mult;
        return double.IsFinite(w) && w > 0 ? w : 0.0;
    }

    public double EffectiveAncientWeight(string uniqueName, AncientGambaConfig cfg, LootBalanceConfig? loot)
    {
        double stock = _lootCatalog.StockUniqueWeight(uniqueName);
        if (!double.IsFinite(stock) || stock <= 0) return 0.0;

        double mult = 1.0;
        if (cfg.UseLootWeights)
            mult *= ResolveLootGlobalUniqueFactor(uniqueName, loot);
        if (cfg.RareUniques is { IsActive: true } tier && stock <= tier.MaxBaseWeight)
            mult *= tier.Multiplier;
        string nk = UniqueCatalog.NameKey(uniqueName);
        if (cfg.UniqueWeights is not null && cfg.UniqueWeights.TryGetValue(nk, out double ov))
            mult *= ov;

        double w = stock * mult;
        return double.IsFinite(w) && w > 0 ? w : 0.0;
    }

    public double EffectiveVoidbornMultiplier(VoidbornUniqueEntry entry, VoidbornGambaConfig cfg)
    {
        if (!cfg.Enabled) return 1.0;
        double mult = 1.0;
        if (cfg.RareUniques is { IsActive: true } tier && entry.TotalBaseWeight <= tier.MaxBaseWeight)
            mult *= tier.Multiplier;
        if (cfg.UniqueWeights is not null && cfg.UniqueWeights.TryGetValue(entry.Name, out double ov))
            mult *= ov;
        return double.IsFinite(mult) && mult >= 0 ? mult : 0.0;
    }

    public double EffectiveStackedCardWeight(LootItemEntry card, StackedDeckGambaConfig cfg, LootBalanceConfig? loot)
    {
        if (card.BaseWeight <= 0) return 0.0;
        if (!cfg.Enabled) return card.BaseWeight;

        double mult = 1.0;
        if (cfg.UseLootWeights && loot is not null)
        {
            if (loot.TierBoosts?.RareCards is { IsActive: true } lt && card.BaseWeight <= lt.MaxBaseWeight)
                mult *= lt.Multiplier;
            if (loot.ItemWeights is not null && loot.ItemWeights.TryGetValue(card.Id, out double lw))
                mult *= lw;
        }
        if (cfg.RareCards is { IsActive: true } tier && card.BaseWeight <= tier.MaxBaseWeight)
            mult *= tier.Multiplier;
        if (cfg.CardWeights is not null && cfg.CardWeights.TryGetValue(card.Id, out double ov))
            mult *= ov;

        double w = card.BaseWeight * mult;
        return double.IsFinite(w) && w > 0 ? w : 0.0;
    }

    public double EffectiveValdoOutcomeWeight(ValdoOutcomeRow row, ValdoGambaConfig cfg, LootBalanceConfig? loot)
    {
        if (!double.IsFinite(row.Weight) || row.Weight <= 0) return 0.0;
        if (!cfg.Enabled) return row.Weight;

        double mult = 1.0;
        string baseName = BaseValdoRewardName(row.Reward);
        if (cfg.UseLootWeights)
            mult *= ResolveLootGlobalUniqueFactor(baseName, loot);

        double totalBase = _valdoRewardByName.TryGetValue(row.Reward, out var entry) ? entry.TotalBaseWeight : row.Weight;
        if (cfg.RareRewards is { IsActive: true } tier && totalBase <= tier.MaxBaseWeight)
            mult *= tier.Multiplier;

        if (cfg.RewardWeights is not null)
        {
            if (cfg.RewardWeights.TryGetValue(row.Reward, out double exactOv))
                mult *= exactOv;
            else if (!baseName.Equals(row.Reward, StringComparison.OrdinalIgnoreCase)
                && cfg.RewardWeights.TryGetValue(baseName, out double baseOv))
                mult *= baseOv;
        }

        double w = row.Weight * mult;
        return double.IsFinite(w) && w > 0 ? w : 0.0;
    }

    public double EffectiveValdoRewardWeight(ValdoRewardEntry entry, ValdoGambaConfig cfg, LootBalanceConfig? loot)
    {
        double sum = 0;
        for (int i = 0; i < entry.Outcomes.Count; i++)
            sum += EffectiveValdoOutcomeWeight(entry.Outcomes[i], cfg, loot);
        return double.IsFinite(sum) && sum > 0 ? sum : 0.0;
    }

    public int EffectiveValdoMapModWeight(ValdoMapModEntry mod, ValdoGambaConfig cfg)
    {
        if (mod.BaseWeight <= 0) return 0;
        if (!cfg.Enabled || cfg.MapModWeights is null || !cfg.MapModWeights.TryGetValue(mod.ModId, out double factor))
            return mod.BaseWeight;
        if (!double.IsFinite(factor) || factor <= 0) return 0;
        return (int)Math.Clamp(Math.Round(mod.BaseWeight * factor, MidpointRounding.AwayFromZero), 1, 1_000_000_000);
    }

    // ---- 10,000-roll Server Simulators ----

    public GambaSimResult SimulateChance(GambaBalanceConfig gamba, LootBalanceConfig loot, string baseTypeId, string? targetUnique, int rolls = 10_000)
    {
        rolls = Math.Clamp(rolls, 100, 100_000);
        var items = Program.Items;
        if (items is null || string.IsNullOrWhiteSpace(baseTypeId))
            return EmptySim("chance", rolls, targetUnique, "Invalid base type.");
        var uniques = new UniqueCatalog(items);

        var cfg = gamba.Chance ?? new ChanceGambaConfig();
        var lookup = OrbOfChanceUnique.BuildLookup(items, uniques, name => EffectiveChanceWeight(name, cfg, loot));
        if (!lookup.TryGetValue(baseTypeId, out var pool) || pool.Candidates.Length == 0 || pool.TotalWeight <= 0)
            return EmptySim("chance", rolls, targetUnique, "No eligible chanceable uniques on this base with current weights.");

        double effProb = cfg.Probability(pool.TotalWeight, LootCatalogBridge.EffectiveUniquePoolWeightCapSafe());

        var rng = Random.Shared;
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var effMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var baseMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in pool.Candidates)
        {
            effMap[c.Definition.Name] = effMap.GetValueOrDefault(c.Definition.Name) + c.Weight;
            baseMap[c.Definition.Name] = _lootCatalog.StockUniqueWeight(c.Definition.Name);
        }

        int totalUniques = 0;
        for (int i = 0; i < rolls; i++)
        {
            if (effProb <= 0 || rng.NextDouble() >= effProb) continue;
            var picked = OrbOfChanceUnique.PickCandidate(pool, rng);
            totalUniques++;
            counts[picked.Definition.Name] = counts.GetValueOrDefault(picked.Definition.Name) + 1;
        }

        return BuildSimResult("chance", rolls, totalUniques, effProb * 100.0, targetUnique, effMap.Count, counts, baseMap, effMap);
    }

    public GambaSimResult SimulateAncient(GambaBalanceConfig gamba, LootBalanceConfig loot, string itemClass, int width, int height, int ilvl, string? targetUnique, int rolls = 10_000, string? sourceName = null)
    {
        rolls = Math.Clamp(rolls, 100, 100_000);
        ilvl = Math.Clamp(ilvl, UniqueCatalog.AncientOrbMinimumItemLevel, 100);
        var cfg = gamba.Ancient ?? new AncientGambaConfig();

        var candidates = new List<(string Name, double BaseW, double EffW)>();
        foreach (var u in _ancientUniques)
        {
            if (!u.ItemClass.Equals(itemClass, StringComparison.OrdinalIgnoreCase)
                || u.Width != width || u.Height != height
                || u.MinDropLevel > ilvl
                || (!string.IsNullOrWhiteSpace(sourceName)
                    && UniqueCatalog.NameKey(u.Name).Equals(UniqueCatalog.NameKey(sourceName), StringComparison.OrdinalIgnoreCase)))
                continue;
            double ew = EffectiveAncientWeight(u.Name, cfg, loot);
            if (ew > 0) candidates.Add((u.Name, u.BaseWeight, ew));
        }

        if (candidates.Count == 0)
            return EmptySim("ancient", rolls, targetUnique, "No eligible uniques for this class/size/ilvl with current weights.");

        // Build cumulative weights (note: in-game Ancient Orb excludes the current item itself, so we track the rolled item across consecutive reforges!)
        var rng = Random.Shared;
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var baseMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var effMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        double totalWeight = 0;
        foreach (var c in candidates)
        {
            baseMap[c.Name] = c.BaseW;
            effMap[c.Name] = c.EffW;
            totalWeight += c.EffW;
        }

        int currentIdx = -1;
        int totalHits = 0;
        for (int i = 0; i < rolls; i++)
        {
            double avail = currentIdx >= 0 && candidates.Count > 1 ? totalWeight - candidates[currentIdx].EffW : totalWeight;
            if (avail <= 0) break;
            double pick = rng.NextDouble() * avail;
            int chosen = candidates.Count - 1;
            for (int k = 0; k < candidates.Count; k++)
            {
                if (k == currentIdx && candidates.Count > 1) continue;
                pick -= candidates[k].EffW;
                if (pick < 0) { chosen = k; break; }
            }
            currentIdx = chosen;
            totalHits++;
            string name = candidates[chosen].Name;
            counts[name] = counts.GetValueOrDefault(name) + 1;
        }

        return BuildSimResult("ancient", rolls, totalHits, totalHits * 100.0 / rolls, targetUnique, candidates.Count, counts, baseMap, effMap);
    }

    public GambaSimResult SimulateVoidborn(GambaBalanceConfig gamba, string? targetUnique, int rolls = 10_000)
    {
        rolls = Math.Clamp(rolls, 100, 100_000);
        var cfg = gamba.Voidborn ?? new VoidbornGambaConfig();

        var pool = new List<(string Name, double BaseW, double EffW)>();
        double totalWeight = 0;
        foreach (var u in _voidbornUniques)
        {
            double mult = EffectiveVoidbornMultiplier(u, cfg);
            double ew = u.TotalBaseWeight * mult;
            if (double.IsFinite(ew) && ew > 0)
            {
                pool.Add((u.Name, u.TotalBaseWeight, ew));
                totalWeight += ew;
            }
        }

        if (pool.Count == 0 || totalWeight <= 0)
            return EmptySim("voidborn", rolls, targetUnique, "Voidborn Reliquary pool is empty (world.db table missing or all weights 0).");

        var cum = new double[pool.Count];
        double acc = 0;
        var baseMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var effMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < pool.Count; i++)
        {
            acc += pool[i].EffW;
            cum[i] = acc;
            baseMap[pool[i].Name] = pool[i].BaseW;
            effMap[pool[i].Name] = pool[i].EffW;
        }

        var rng = Random.Shared;
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < rolls; i++)
        {
            double pick = rng.NextDouble() * acc;
            int idx = Array.BinarySearch(cum, pick);
            if (idx < 0) idx = ~idx;
            if (idx >= pool.Count) idx = pool.Count - 1;
            string name = pool[idx].Name;
            counts[name] = counts.GetValueOrDefault(name) + 1;
        }

        return BuildSimResult("voidborn", rolls, rolls, 100.0, targetUnique, pool.Count, counts, baseMap, effMap);
    }

    public GambaSimResult SimulateStackedDeck(GambaBalanceConfig gamba, LootBalanceConfig loot, string? targetCardIdOrName, int rolls = 10_000)
    {
        rolls = Math.Clamp(rolls, 100, 100_000);
        var cfg = gamba.StackedDeck ?? new StackedDeckGambaConfig();

        string? resolvedTargetName = null;
        if (!string.IsNullOrWhiteSpace(targetCardIdOrName))
        {
            if (_stackedCardById.TryGetValue(targetCardIdOrName, out var byId))
                resolvedTargetName = byId.Name;
            else
                resolvedTargetName = targetCardIdOrName.Trim();
        }

        var pool = new List<(string Name, double BaseW, double EffW)>();
        foreach (var card in _stackedCards)
        {
            double ew = EffectiveStackedCardWeight(card, cfg, loot);
            if (ew > 0) pool.Add((card.Name, card.BaseWeight, ew));
        }

        if (pool.Count == 0)
            return EmptySim("stacked", rolls, resolvedTargetName, "No eligible divination cards in pool with current weights.");

        var cum = new double[pool.Count];
        double acc = 0;
        var baseMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var effMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < pool.Count; i++)
        {
            acc += pool[i].EffW;
            cum[i] = acc;
            baseMap[pool[i].Name] = pool[i].BaseW;
            effMap[pool[i].Name] = pool[i].EffW;
        }

        var rng = Random.Shared;
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < rolls; i++)
        {
            double pick = rng.NextDouble() * acc;
            int idx = Array.BinarySearch(cum, pick);
            if (idx < 0) idx = ~idx;
            if (idx >= pool.Count) idx = pool.Count - 1;
            string name = pool[idx].Name;
            counts[name] = counts.GetValueOrDefault(name) + 1;
        }

        return BuildSimResult("stacked", rolls, rolls, 100.0, resolvedTargetName, pool.Count, counts, baseMap, effMap);
    }

    public GambaSimResult SimulateValdo(GambaBalanceConfig gamba, LootBalanceConfig loot, string? targetReward, int rolls = 10_000)
    {
        rolls = Math.Clamp(rolls, 100, 100_000);
        var cfg = gamba.Valdo ?? new ValdoGambaConfig();

        var pool = new List<(ValdoOutcomeRow Row, double EffW)>(_valdoOutcomes.Count);
        double acc = 0;
        var baseMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var effMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in _valdoRewards)
            baseMap[r.Name] = r.TotalBaseWeight;

        foreach (var row in _valdoOutcomes)
        {
            double ew = EffectiveValdoOutcomeWeight(row, cfg, loot);
            if (double.IsFinite(ew) && ew > 0)
            {
                pool.Add((row, ew));
                acc += ew;
                effMap[row.Reward] = effMap.GetValueOrDefault(row.Reward) + ew;
            }
        }

        if (pool.Count == 0 || acc <= 0)
            return EmptySim("valdo", rolls, targetReward, "Valdo's Puzzle Box pool is empty (world.db table missing or all weights 0).");

        var cum = new double[pool.Count];
        double running = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            running += pool[i].EffW;
            cum[i] = running;
        }

        double voidPct = cfg.Enabled ? cfg.VoidMapChancePct : ValdoGambaConfig.DefaultVoidMapChancePct;
        byte foilOv = cfg.Enabled && cfg.FoilOverride is >= 7 and <= 12 ? (byte)cfg.FoilOverride : (byte)0;

        var rng = Random.Shared;
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var foilCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        int voidHits = 0;
        for (int i = 0; i < rolls; i++)
        {
            double pick = rng.NextDouble() * running;
            int idx = Array.BinarySearch(cum, pick);
            if (idx < 0) idx = ~idx;
            if (idx >= pool.Count) idx = pool.Count - 1;
            var chosen = pool[idx].Row;
            counts[chosen.Reward] = counts.GetValueOrDefault(chosen.Reward) + 1;
            byte foil = foilOv != 0 ? foilOv : chosen.Foil;
            string fKey = foil.ToString(System.Globalization.CultureInfo.InvariantCulture);
            foilCounts[fKey] = foilCounts.GetValueOrDefault(fKey) + 1;
            if (voidPct > 0 && rng.NextDouble() * 100.0 < voidPct)
                voidHits++;
        }

        var result = BuildSimResult("valdo", rolls, rolls, 100.0, targetReward, effMap.Count, counts, baseMap, effMap);
        return result with
        {
            VoidMapPct = Math.Round(voidHits * 100.0 / rolls, 2),
            FoilCounts = foilCounts,
        };
    }

    static GambaSimResult BuildSimResult(
        string mode,
        int rolls,
        int totalHits,
        double effChancePct,
        string? targetName,
        int poolSize,
        Dictionary<string, int> counts,
        Dictionary<string, double> baseMap,
        Dictionary<string, double> effMap)
    {
        int targetHits = 0;
        if (!string.IsNullOrWhiteSpace(targetName))
            counts.TryGetValue(targetName.Trim(), out targetHits);

        double targetPct = targetHits * 100.0 / rolls;
        double targetAvg = targetHits > 0 ? (double)rolls / targetHits : 0.0;

        GambaSimRow MakeRow(string name, int hits) => new(
            name,
            hits,
            Math.Round(hits * 100.0 / rolls, 4),
            hits > 0 ? Math.Round((double)rolls / hits, 1) : 0.0,
            baseMap.GetValueOrDefault(name),
            effMap.GetValueOrDefault(name));

        var topDrops = counts
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Take(15)
            .Select(kv => MakeRow(kv.Key, kv.Value))
            .ToList();

        var rareDrops = counts
            .OrderBy(kv => baseMap.GetValueOrDefault(kv.Key, double.MaxValue))
            .ThenByDescending(kv => kv.Value)
            .Take(15)
            .Select(kv => MakeRow(kv.Key, kv.Value))
            .ToList();

        return new GambaSimResult(
            mode,
            rolls,
            totalHits,
            Math.Round(totalHits * 100.0 / rolls, 4),
            Math.Round(effChancePct, 4),
            string.IsNullOrWhiteSpace(targetName) ? null : targetName.Trim(),
            targetHits,
            Math.Round(targetPct, 4),
            Math.Round(targetAvg, 1),
            poolSize,
            topDrops,
            rareDrops);
    }

    static GambaSimResult EmptySim(string mode, int rolls, string? target, string note) =>
        new(mode, rolls, 0, 0, 0, target, 0, 0, 0, 0, [], [], note);

    public void AppendPatchNotes(List<string> lines, BalanceSnapshot snap, bool ru)
    {
        var cfg = snap.Gamba;
        if (cfg is null || cfg.IsEmpty) return;

        lines.Add("");
        lines.Add(ru ? "=== Гамба (Chance / Ancient / Реликварий / Stacked Deck / Valdo) ===" : "=== Gamba (Chance / Ancient / Reliquary / Stacked Deck / Valdo's Puzzle Box) ===");

        if (cfg.Chance is { IsDefault: false } ch)
        {
            var parts = new List<string>();
            if (Math.Abs(ch.BaseUniqueChancePct - ChanceGambaConfig.ServerChancePct) > 1e-6)
                parts.Add((ru ? "баз. шанс" : "base chance") + $" {ch.BaseUniqueChancePct:0.##}%");
            if (ch.UseLootWeights)
                parts.Add(ru ? "+веса Лута" : "+Loot weights");
            if (ch.RareUniques.IsActive)
                parts.Add($"T0/T1(≤{ch.RareUniques.MaxBaseWeight:0.####}) ×{ch.RareUniques.Multiplier:0.##}");
            if (ch.UniqueWeights.Count > 0)
                parts.Add((ru ? $"уников: {ch.UniqueWeights.Count}" : $"{ch.UniqueWeights.Count} uniques"));
            lines.Add($"• {(ru ? "Сфера удачи (Orb of Chance)" : "Orb of Chance")}: {string.Join(", ", parts)}");
        }

        if (cfg.Ancient is { IsDefault: false } anc)
        {
            var parts = new List<string>();
            if (anc.UseLootWeights)
                parts.Add(ru ? "+веса Лута" : "+Loot weights");
            if (anc.RareUniques.IsActive)
                parts.Add($"T0/T1(≤{anc.RareUniques.MaxBaseWeight:0.####}) ×{anc.RareUniques.Multiplier:0.##}");
            if (anc.UniqueWeights.Count > 0)
                parts.Add((ru ? $"уников: {anc.UniqueWeights.Count}" : $"{anc.UniqueWeights.Count} uniques"));
            lines.Add($"• {(ru ? "Древняя сфера (Ancient Orb)" : "Ancient Orb")}: {string.Join(", ", parts)}");
        }

        if (cfg.Voidborn is { IsActive: true } vb)
        {
            var parts = new List<string>();
            if (vb.RareUniques.IsActive)
                parts.Add((ru ? "редкие" : "rare") + $"(≤{vb.RareUniques.MaxBaseWeight:0.####}) ×{vb.RareUniques.Multiplier:0.##}");
            if (vb.UniqueWeights.Count > 0)
                parts.Add((ru ? $"уников: {vb.UniqueWeights.Count}" : $"{vb.UniqueWeights.Count} uniques"));
            lines.Add($"• {(ru ? "Ключ реликвария (Voidborn Reliquary)" : "Voidborn Reliquary Key")}: {string.Join(", ", parts)}");
        }

        if (cfg.StackedDeck is { IsActive: true } sd)
        {
            var parts = new List<string>();
            if (sd.UseLootWeights)
                parts.Add(ru ? "+веса Лута" : "+Loot weights");
            if (sd.RareCards.IsActive)
                parts.Add((ru ? "редкие" : "rare") + $"(≤{sd.RareCards.MaxBaseWeight:0.##}) ×{sd.RareCards.Multiplier:0.##}");
            if (sd.CardWeights.Count > 0)
                parts.Add((ru ? $"карт: {sd.CardWeights.Count}" : $"{sd.CardWeights.Count} cards"));
            lines.Add($"• {(ru ? "Набор гадальных карт (Stacked Deck)" : "Stacked Deck")}: {string.Join(", ", parts)}");
        }

        if (cfg.Valdo is { IsActive: true } vd)
        {
            var parts = new List<string>();
            if (vd.UseLootWeights)
                parts.Add(ru ? "+веса Лута" : "+Loot weights");
            if (vd.MapModsMin != ValdoGambaConfig.DefaultMapModsMin || vd.MapModsMax != ValdoGambaConfig.DefaultMapModsMax)
                parts.Add((ru ? "моды" : "mods") + $" {vd.MapModsMin}–{vd.MapModsMax}");
            if (Math.Abs(vd.VoidMapChancePct - ValdoGambaConfig.DefaultVoidMapChancePct) > 1e-6)
                parts.Add($"Void {vd.VoidMapChancePct:0.##}%");
            if (vd.FoilOverride != 0)
                parts.Add((ru ? "фойл" : "foil") + $" #{vd.FoilOverride}");
            if (vd.RareRewards.IsActive)
                parts.Add((ru ? "редкие" : "rare") + $"(≤{vd.RareRewards.MaxBaseWeight:0.####}) ×{vd.RareRewards.Multiplier:0.##}");
            if (vd.RewardWeights.Count > 0)
                parts.Add((ru ? $"наград: {vd.RewardWeights.Count}" : $"{vd.RewardWeights.Count} rewards"));
            if (vd.MapModWeights.Count > 0)
                parts.Add((ru ? $"модов карты: {vd.MapModWeights.Count}" : $"{vd.MapModWeights.Count} map mods"));
            lines.Add($"• Valdo's Puzzle Box: {string.Join(", ", parts)}");
        }
    }
}
