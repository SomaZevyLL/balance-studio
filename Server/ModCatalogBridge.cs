using GameServer.Core.Protocol.Instance;

using Ranges = System.Collections.Generic.Dictionary<(string ModId, int Index), (int Min, int Max)>;

namespace BalanceStudio;

/// <summary>Rebase both layers against the current provider. Only undo values we still own.</summary>
public static class ModRangeCoordinator
{
    static readonly object Sync = new();
    static readonly Dictionary<string, Ranges> Layers = new(StringComparer.OrdinalIgnoreCase);
    static Ranges _applied = new(), _original = new();
    static HashSet<(string, int)> _foreign = [];
    static int _revision = -1;
    static bool _retry;
    static RevisionWatch? _watch;

    internal static IDisposable Watch(Action<string> log)
    {
        lock (Sync)
        {
            _watch?.Dispose();
            _watch = new RevisionWatch(log);
            _watch.Arm();
            return _watch;
        }
    }

    sealed class RevisionWatch(Action<string> log) : IDisposable
    {
        Timer? _timer;

        public void Arm()
        {
            if (Layers.Count != 0 || _retry) _timer ??= new Timer(Tick, null, 500, 500);
            else Interlocked.Exchange(ref _timer, null)?.Dispose();
        }

        void Tick(object? _)
        {
            if (!Monitor.TryEnter(Sync)) return;
            try
            {
                if (!ReferenceEquals(this, _watch) || (!_retry && (Layers.Count == 0 || GameData.Current.Revision == _revision))) return;
                RebuildLocked();
                Arm();
                log($"[ranges] GameData r{_revision}, active {_applied.Count}, external conflicts {_foreign.Count}");
            }
            catch (Exception ex) { log($"[ranges] restore failed: {ex.Message}"); }
            finally { Monitor.Exit(Sync); }
        }

        public void Dispose()
        {
            lock (Sync)
            {
                if (ReferenceEquals(this, _watch)) _watch = null;
                Interlocked.Exchange(ref _timer, null)?.Dispose();
            }
        }
    }

    internal static (int Revision, int Active, int Conflicts) Status
    {
        get { lock (Sync) return (_revision, _applied.Count, _foreign.Count); }
    }

    public static void SetLayer(string layerName, IReadOnlyDictionary<(string ModId, int Index), (int Min, int Max)> entries)
    {
        if (entries is not { Count: > 0 }) { ClearLayer(layerName); return; }
        lock (Sync)
        {
            Layers[layerName] = new Ranges(entries);
            _watch?.Arm();
            RebuildLocked();
        }
    }

    public static void ClearLayer(string layerName)
    {
        lock (Sync)
        {
            if (!Layers.Remove(layerName)) return;
            RebuildLocked();
            _watch?.Arm();
        }
    }

    static void RebuildLocked()
    {
        // Reload replaces the entire provider before publishing the new snapshot. Never
        // restore a pre-reload value over a new world.db generation.
        for (int attempt = 0; attempt < 4; attempt++)
        {
            int revision = GameData.Current.Revision;
            var current = ModRangeProvider.Default.All;
            var merged = new Ranges(current);
            var desired = new Ranges();
            foreach (var layer in Layers.Values)
                foreach (var (key, value) in layer)
                    desired[key] = value;

            HashSet<(string, int)> foreign = [];
            if (revision == _revision)
            {
                foreach (var key in _foreign)
                    if (desired.ContainsKey(key) && current.ContainsKey(key)) foreign.Add(key);
                foreach (var (key, value) in _applied)
                {
                    if (!current.TryGetValue(key, out var actual)) continue;
                    if (actual != value)
                    {
                        if (desired.ContainsKey(key)) foreign.Add(key);
                        continue;
                    }
                    if (_original.TryGetValue(key, out var stock)) merged[key] = stock;
                    else merged.Remove(key);
                }
            }

            var original = new Ranges();
            foreach (var key in desired.Keys)
                if (merged.TryGetValue(key, out var actual) &&
                    (!GameData.Current.ModRanges.TryGetValue(key, out var stock) || actual != stock))
                    foreign.Add(key);
            foreach (var key in foreign) desired.Remove(key);
            foreach (var (key, value) in desired)
            {
                if (merged.TryGetValue(key, out var prior)) original[key] = prior;
                merged[key] = value;
            }

            // v0.11 exposes Replace, without compare-exchange. Retry on a changed reference.
            if (revision != GameData.Current.Revision || !ReferenceEquals(current, ModRangeProvider.Default.All)) continue;
            ModRangeProvider.Default.Replace(merged);
            _revision = revision;
            _retry = false;
            _original = original;
            _applied = desired;
            _foreign = foreign;
            return;
        }
        _retry = true; // Retry on the next tick if another writer kept publishing.
    }
}

public sealed record ModStatInfo(int Index, uint StatId, string StatName, int Min, int Max, bool Local);

public sealed record CatalogModEntry(
    string ModId,
    ushort Hash,
    string Name,
    string Description,
    int Level,
    int MaxLevel,
    int Domain,
    int GenerationType,
    string SourceKind,
    bool VerifyInCombat,
    IReadOnlyList<ModStatInfo> Stats,
    IReadOnlyList<(string Tag, int Weight)> SpawnWeights);

public sealed record TargetCategoryInfo(string Id, string LabelRu, string LabelEn, string SampleTag);

public sealed class ModCatalogBridge : IDisposable
{
    public const string CraftingRangeLayer = "crafting";

    static readonly string[] ExoticTriggerKeywords =
    [
        "trigger", "skill", "minion_explode", "on_kill", "corpse", "warcry", "offering",
        "curse", "brand", "totem", "trap", "mine", "shrine", "herald", "tincture", "spectre",
        "consecrated_ground", "culling", "mark_", "rampage", "adrenaline", "onslaught_on",
        "phasing_on", "unholy_might", "wither", "prolif", "explode", "display_", "banner",
        "flask_charges_gained_when", "taunt", "intimidate", "unnerve", "blind_on", "maim",
        "hinder", "impale_on", "fortify_on", "arcane_surge_on", "tailwind", "elusive",
        "rage_on", "power_charge_on", "frenzy_charge_on", "endurance_charge_on", "steal_charges",
        "debuff", "nearby_enemies", "nearby_allies", "aura_effect_of_", "grant_skill",
        "chance_to_gain_", "chance_to_create_", "chance_to_cast_", "when_hit", "on_hit",
    ];

    static readonly string[] InfluenceKeywords =
    [
        "shaper", "elder", "crusader", "redeemer", "hunter", "warlord",
        "eyrie", "basilisk", "adjudicator", "eldritch", "eater", "exarch",
        "tangle", "cleansing", "influenced",
    ];

    public static readonly IReadOnlyList<TargetCategoryInfo> TargetCategories =
    [
        new("jewel", "Самоцветы (обычные / кластерные)", "Jewels (Regular / Cluster)", "jewel"),
        new("abyss_jewel", "Самоцветы Бездны", "Abyss Jewels", "abyss_jewel"),
        new("body_armour", "Нагрудники", "Body Armour", "body_armour"),
        new("helmet", "Шлемы", "Helmets", "helmet"),
        new("gloves", "Перчатки", "Gloves", "gloves"),
        new("boots", "Ботинки", "Boots", "boots"),
        new("shield", "Щиты", "Shields", "shield"),
        new("ring", "Кольца", "Rings", "ring"),
        new("amulet", "Амулеты", "Amulets", "amulet"),
        new("belt", "Пояса", "Belts", "belt"),
        new("quiver", "Колчаны", "Quivers", "quiver"),
        new("wand", "Жезлы", "Wands", "wand"),
        new("bow", "Луки", "Bows", "bow"),
        new("staff", "Посохи", "Staves", "staff"),
        new("claw", "Когти", "Claws", "claw"),
        new("dagger", "Кинжалы", "Daggers", "dagger"),
        new("sceptre", "Скипетры", "Sceptres", "sceptre"),
        new("one_hand_weapon", "Одноручное оружие", "One-Hand Weapons", "one_hand_weapon"),
        new("two_hand_weapon", "Двуручное оружие", "Two-Hand Weapons", "two_hand_weapon"),
        new("all_equipment", "Вся экипировка (оружие/броня/бижутерия)", "All Equipment (Weapons/Armour/Jewellery)", "default"),
    ];

    readonly StatDescriptionFormatter _formatter;
    readonly Action<string> _log;
    readonly object _overlayLock = new();
    readonly List<ModCatalog.Mod> _stockAll;
    readonly Dictionary<string, ModCatalog.Mod> _stockById;
    readonly Dictionary<ushort, ModCatalog.Mod> _stockByHash;
    readonly List<CatalogModEntry> _indexed;
    readonly Dictionary<string, CatalogModEntry> _indexedById;
    readonly List<CatalogModEntry> _synthesisStock;
    readonly List<CatalogModEntry> _vaalStock;
    readonly List<CatalogModEntry> _charmStock;
    readonly List<CatalogModEntry> _benchStock;
    readonly List<CatalogModEntry> _affixStock;
    readonly List<IDisposable> _activeOverlays = [];
    string _ownerId = "balance-studio";
    int _disposed;

    public ModCatalogBridge(StatDescriptionFormatter formatter, Action<string> log)
    {
        _formatter = formatter;
        _log = log;

        var catalog = Program.Items?.Mods;
        _stockAll = catalog is not null ? [.. catalog.All] : [];
        _stockById = new Dictionary<string, ModCatalog.Mod>(_stockAll.Count, StringComparer.OrdinalIgnoreCase);
        _stockByHash = new Dictionary<ushort, ModCatalog.Mod>(_stockAll.Count);
        _indexed = new List<CatalogModEntry>(_stockAll.Count);
        _indexedById = new Dictionary<string, CatalogModEntry>(_stockAll.Count, StringComparer.OrdinalIgnoreCase);
        _synthesisStock = [];
        _vaalStock = [];
        _charmStock = [];
        _benchStock = [];
        _affixStock = [];

        var synthWeights = SynthesisWeights.Build(Program.Items, _stockAll, log);
        foreach (var m in _stockAll)
        {
            if (string.IsNullOrEmpty(m.Id)) continue;
            _stockById.TryAdd(m.Id, m);
            _stockByHash.TryAdd(m.Hash, m);

            string src = ClassifySource(m);
            bool verify = NeedsCombatVerification(m);
            var stats = new ModStatInfo[m.Stats.Count];
            for (int i = 0; i < m.Stats.Count; i++)
            {
                var st = m.Stats[i];
                int lo = Math.Min(st.Min, st.Max);
                int hi = Math.Max(st.Min, st.Max);
                stats[i] = new ModStatInfo(i, st.Id, st.Name, lo, hi, st.Local);
            }
            string desc = _formatter.FormatMod(m);
            var entry = new CatalogModEntry(
                m.Id, m.Hash, m.Name, desc,
                m.Level, m.MaxLevel, m.Domain, m.GenerationType,
                src, verify, stats, src == "synthesis" && m.SpawnWeights.Count == 0
                    ? synthWeights.GetValueOrDefault(m.Id) ?? [] : m.SpawnWeights);

            _indexed.Add(entry);
            _indexedById.TryAdd(m.Id, entry);

            if (src == "synthesis") _synthesisStock.Add(entry);
            else if (src == "vaal") _vaalStock.Add(entry);
            else if (src == "charm") _charmStock.Add(entry);
            else if (src == "bench") _benchStock.Add(entry);

            if (m.GenerationType is ItemRolls.Prefix or ItemRolls.Suffix && m.Domain is 1 or 2 or 10 or 13 && !m.EssenceOnly)
                _affixStock.Add(entry);
        }
    }

    public int TotalModsCount => _indexed.Count;
    public int SynthesisModsCount => _synthesisStock.Count;
    public int VaalModsCount => _vaalStock.Count;
    public int CharmModsCount => _charmStock.Count;
    public int BenchModsCount => _benchStock.Count;

    public ModCatalog.Mod? StockById(string modId) =>
        string.IsNullOrWhiteSpace(modId) ? null : _stockById.GetValueOrDefault(modId.Trim());

    public ModCatalog.Mod? StockByHash(ushort hash) => _stockByHash.GetValueOrDefault(hash);

    public CatalogModEntry? EntryById(string modId) =>
        string.IsNullOrWhiteSpace(modId) ? null : _indexedById.GetValueOrDefault(modId.Trim());

    public IReadOnlyList<CatalogModEntry> SynthesisMods => _synthesisStock;
    public IReadOnlyList<CatalogModEntry> VaalMods => _vaalStock;
    public IReadOnlyList<CatalogModEntry> CharmMods => _charmStock;
    public IReadOnlyList<CatalogModEntry> BenchMods => _benchStock;

    public string FormatWithRanges(string modId, IReadOnlyList<UniqueStatRange>? customRanges)
    {
        if (StockById(modId) is not { } mod) return modId;
        if (customRanges is null || customRanges.Count == 0)
            return _formatter.FormatMod(mod);
        var list = new (int Min, int Max)[mod.Stats.Count];
        for (int i = 0; i < mod.Stats.Count; i++)
        {
            var ov = customRanges.FirstOrDefault(r => r.Stat == i);
            list[i] = ov is not null
                ? (Math.Min(ov.Min, ov.Max), Math.Max(ov.Min, ov.Max))
                : (Math.Min(mod.Stats[i].Min, mod.Stats[i].Max), Math.Max(mod.Stats[i].Min, mod.Stats[i].Max));
        }
        return _formatter.FormatMod(mod, list);
    }

    /// <summary>
    /// Wire-protocol safe ItemMod constructor: ALWAYS emits exact row.Stats.Count values,
    /// preventing client stream desyncs on every injected or overridden mod.
    /// </summary>
    public static ItemMod CreateSafeItemMod(ModCatalog.Mod mod, ModSection section, Random rng, IReadOnlyList<UniqueStatRange>? customRanges = null)
    {
        int count = mod.Stats.Count;
        var values = new int[count];
        for (int i = 0; i < count; i++)
        {
            int min, max;
            var ov = customRanges is not null ? customRanges.FirstOrDefault(r => r.Stat == i) : null;
            if (ov is not null)
            {
                min = Math.Min(ov.Min, ov.Max);
                max = Math.Max(ov.Min, ov.Max);
            }
            else
            {
                (min, max) = mod.RangeAt(i);
                if (min > max) (min, max) = (max, min);
            }
            values[i] = min == max ? min : (int)rng.NextInt64(min, (long)max + 1);
        }
        if (values.Length != mod.Stats.Count)
            throw new InvalidOperationException($"Wire safety check failed for mod {mod.Id}: values={values.Length}, stats={mod.Stats.Count}");
        return new ItemMod(section, mod.Hash, values);
    }

    public void SetOwner(string ownerId) => _ownerId = ownerId;

    public static (int Min, int Max) ComputeEffectiveBenchRange(ModCatalog.Mod mod, int statIndex, BenchConfig bench)
    {
        var st = mod.Stats[statIndex];
        int baseMin = Math.Min(st.Min, st.Max);
        int baseMax = Math.Max(st.Min, st.Max);
        if (!bench.Enabled) return (baseMin, baseMax);

        var ov = bench.ModOverrides.FirstOrDefault(o => o.ModId.Equals(mod.Id, StringComparison.OrdinalIgnoreCase));
        var statOv = ov?.Ranges?.FirstOrDefault(r => r.Stat == statIndex);
        if (statOv is not null)
            return (Math.Min(statOv.Min, statOv.Max), Math.Max(statOv.Min, statOv.Max));

        if (Math.Abs(bench.RollMultiplier - 1.0) < 1e-6)
            return (baseMin, baseMax);

        // Skip binary flag stats (0..1, 1..1, 0..0)
        if ((baseMin == 0 && baseMax == 0) || (baseMin == 1 && baseMax == 1) || (baseMin == 0 && baseMax == 1))
            return (baseMin, baseMax);

        int sMin = (int)Math.Round(baseMin * bench.RollMultiplier, MidpointRounding.AwayFromZero);
        int sMax = (int)Math.Round(baseMax * bench.RollMultiplier, MidpointRounding.AwayFromZero);
        return (Math.Min(sMin, sMax), Math.Max(sMin, sMax));
    }

    static List<(string Tag, int Weight)> ScaleSpawnWeights(IReadOnlyList<(string Tag, int Weight)> weights, double mult)
    {
        var list = new List<(string Tag, int Weight)>(weights.Count);
        for (int i = 0; i < weights.Count; i++)
        {
            var (tag, w) = weights[i];
            if (w <= 0)
            {
                list.Add((tag, w));
                continue;
            }
            int scaled = mult <= 0 ? 0 : (int)Math.Clamp(Math.Round(w * mult, MidpointRounding.AwayFromZero), 1, int.MaxValue);
            list.Add((tag, scaled));
        }
        return list;
    }

    internal static ModCatalog.Mod ApplyPoolRule(ModCatalog.Mod stock, CraftPoolsConfig pools,
        CraftPoolRule? rule, string source)
    {
        if (!pools.Enabled) return stock;
        double mult = 1;
        if (source == "influence" && stock.GenerationType is ItemRolls.Prefix or ItemRolls.Suffix or ItemRolls.ExarchImplicit or ItemRolls.EaterImplicit)
            mult *= pools.InfluenceWeightMultiplier;
        if (source == "delve") mult *= pools.DelveWeightMultiplier;
        if (stock.GenerationType is ItemRolls.Prefix or ItemRolls.Suffix && stock.Domain is 1 or 2 or 10 or 13
            && stock.Level >= pools.HighTierMinLevel)
            mult *= pools.HighTierWeightMultiplier;
        if (rule is null && (Math.Abs(mult - 1) < 1e-6 || stock.SpawnWeights.Count == 0)) return stock;
        IReadOnlyList<(string Tag, int Weight)> weights = stock.SpawnWeights;
        if (rule?.RemoveFromPool == true) weights = [];
        else
        {
            if (Math.Abs(mult - 1) >= 1e-6) weights = ScaleSpawnWeights(weights, mult);
            if (rule is not null && Math.Abs(rule.WeightMultiplier - 1) >= 1e-6)
                weights = ScaleSpawnWeights(weights, rule.WeightMultiplier);
            // Explicit tag weights take precedence, including exclusions with weight 0.
            if (rule?.ExtraTagWeights is { Count: > 0 } extra)
                weights = [.. extra.Select(t => (t.Tag, t.Weight)),
                    .. weights.Where(w => !extra.Any(t => t.Tag.Equals(w.Tag, StringComparison.OrdinalIgnoreCase)))];
        }
        // Mod.WeightFor multiplies two ints before dividing by 100.
        int cap = int.MaxValue / Math.Max(1, stock.GenerationWeights.Select(w => w.Weight).DefaultIfEmpty().Max());
        if (weights.Any(w => w.Weight > cap))
            weights = [.. weights.Select(w => (w.Tag, Math.Min(cap, w.Weight)))];
        return stock with
        {
            SpawnWeights = weights, Level = rule?.LevelOverride ?? stock.Level,
            Domain = rule?.DomainOverride ?? stock.Domain,
        };
    }

    void BuildPoolOverlays(CraftPoolsConfig pools, Dictionary<string, ModCatalog.Mod> overlays,
        Dictionary<(string ModId, int Index), (int Min, int Max)> ranges)
    {
        if (!pools.Enabled) return;
        var rules = pools.Rules.ToDictionary(r => r.ModId, StringComparer.OrdinalIgnoreCase);
        foreach (var entry in _indexed)
        {
            if (StockById(entry.ModId) is not { } stock) continue;
            var rule = rules.GetValueOrDefault(entry.ModId);
            var mod = ApplyPoolRule(stock, pools, rule, entry.SourceKind);
            if (!ReferenceEquals(mod, stock)) overlays[stock.Id] = mod;
            if (rule is null) continue;
            foreach (var r in rule.Ranges)
                if (r.Stat >= 0 && r.Stat < stock.Stats.Count)
                    ranges[(stock.Id, r.Stat)] = (Math.Min(r.Min, r.Max), Math.Max(r.Min, r.Max));
        }
    }

    // Reconstruct from the captured catalog. ItemRolls.Pool already contains the SAVED
    // overlays, so it cannot preview a draft that restores an excluded mod or changes its domain.
    internal IEnumerable<(ModCatalog.Mod Mod, int Weight, IReadOnlyList<UniqueStatRange>? Ranges, bool Modified)>
        PreviewAffixes(CraftPoolsConfig pools, int domain, int ilvl, IReadOnlySet<string> tags)
    {
        var rules = pools.Rules.ToDictionary(r => r.ModId, StringComparer.OrdinalIgnoreCase);
        foreach (var stock in _stockAll)
        {
            if (stock.GenerationType is not (ItemRolls.Prefix or ItemRolls.Suffix) || stock.EssenceOnly) continue;
            var rule = pools.Enabled ? rules.GetValueOrDefault(stock.Id) : null;
            if ((rule?.DomainOverride ?? stock.Domain) != domain || (rule?.LevelOverride ?? stock.Level) > ilvl
                || ilvl > stock.MaxLevel) continue;
            var mod = ApplyPoolRule(stock, pools, rule, EntryById(stock.Id)?.SourceKind ?? "other");
            int weight = mod.WeightFor(tags);
            if (weight > 0) yield return (mod, weight, rule?.Ranges, !ReferenceEquals(mod, stock));
        }
    }

    /// <summary>
    /// Applies or removes all ModCatalog overlays and ModRangeProvider range overrides for Crafting & Pools.
    /// When all modules are disabled (or config is reset), 100% restores vanilla catalog & ranges.
    /// </summary>
    public void SyncOverlays(CraftingPoolsConfig cfg)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        lock (_overlayLock)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            ClearOverlaysLocked();

            var rangeOverrides = new Dictionary<(string ModId, int Index), (int Min, int Max)>();
            var pendingOverlays = new Dictionary<string, ModCatalog.Mod>(StringComparer.OrdinalIgnoreCase);

            // The custom Vaal pool is applied locally by VaalCorruptionEngine. A global
            // overlay would change unmodified drops even with ApplyToCorruptedDrops off.
            // 2) Synthesis range overrides
            if (cfg.Synthesis.Enabled)
            {
                foreach (var ov in cfg.Synthesis.PoolOverrides)
                {
                    if (string.IsNullOrWhiteSpace(ov.ModId)) continue;
                    var stock = StockById(ov.ModId);
                    if (stock is null) continue;

                    if (ov.Ranges is { Count: > 0 })
                    {
                        foreach (var r in ov.Ranges)
                            if (r.Stat >= 0 && r.Stat < stock.Stats.Count)
                                rangeOverrides[(stock.Id, r.Stat)] = (Math.Min(r.Min, r.Max), Math.Max(r.Min, r.Max));
                    }
                }
            }

            BuildPoolOverlays(cfg.Pools, pendingOverlays, rangeOverrides);

            // 4) Crafting Bench (Domain == 9) range scaling & per-mod overrides
            if (cfg.Bench.Enabled && (Math.Abs(cfg.Bench.RollMultiplier - 1.0) >= 1e-6 || cfg.Bench.ModOverrides.Count > 0))
            {
                foreach (var entry in _benchStock)
                {
                    var stock = StockById(entry.ModId);
                    if (stock is null) continue;
                    for (int i = 0; i < stock.Stats.Count; i++)
                    {
                        var st = stock.Stats[i];
                        int bMin = Math.Min(st.Min, st.Max);
                        int bMax = Math.Max(st.Min, st.Max);
                        var (eMin, eMax) = ComputeEffectiveBenchRange(stock, i, cfg.Bench);
                        if (eMin != bMin || eMax != bMax)
                            rangeOverrides[(stock.Id, i)] = (eMin, eMax);
                    }
                }
            }

            foreach (var (_, overlayMod) in pendingOverlays)
                _activeOverlays.Add(ModCatalog.RegisterOverlay(_ownerId, overlayMod));

            ModRangeCoordinator.SetLayer(CraftingRangeLayer, rangeOverrides);
        }
    }

    public void ClearOverlays()
    {
        lock (_overlayLock)
        {
            ClearOverlaysLocked();
            ModRangeCoordinator.ClearLayer(CraftingRangeLayer);
        }
    }

    void ClearOverlaysLocked()
    {
        foreach (var h in _activeOverlays)
        {
            try { h.Dispose(); } catch { }
        }
        _activeOverlays.Clear();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        ClearOverlays();
    }

    public (IReadOnlyList<CatalogModEntry> Items, int Total) SearchMods(
        string? source,
        string? query,
        string? tagOrCategory,
        int page,
        int pageSize)
    {
        string src = (source ?? "all").Trim().ToLowerInvariant();
        string q = (query ?? "").Trim();
        string tag = (tagOrCategory ?? "").Trim().ToLowerInvariant();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 10, 100);

        IEnumerable<CatalogModEntry> seq = src switch
        {
            "charm" => _charmStock,
            "synthesis" => _synthesisStock,
            "vaal" => _vaalStock,
            "bench" => _benchStock,
            "affix" => _affixStock,
            "influence" => _indexed.Where(m => m.SourceKind == "influence"),
            "essence" => _indexed.Where(m => m.SourceKind == "essence"),
            "delve" => _indexed.Where(m => m.SourceKind == "delve"),
            _ => _indexed,
        };

        if (!string.IsNullOrEmpty(tag) && tag != "all")
        {
            seq = seq.Where(m => MatchesTagFilter(m, tag));
        }

        if (!string.IsNullOrEmpty(q))
        {
            string[] tokens = q.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            seq = seq.Where(m =>
            {
                for (int i = 0; i < tokens.Length; i++)
                {
                    string tok = tokens[i];
                    bool hit = m.ModId.Contains(tok, StringComparison.OrdinalIgnoreCase)
                        || m.Description.Contains(tok, StringComparison.OrdinalIgnoreCase)
                        || m.Name.Contains(tok, StringComparison.OrdinalIgnoreCase)
                        || m.Stats.Any(s => s.StatName.Contains(tok, StringComparison.OrdinalIgnoreCase));
                    if (!hit) return false;
                }
                return true;
            });
        }

        var matched = seq.ToList();
        int total = matched.Count;
        int skip = (page - 1) * pageSize;
        var slice = skip >= total ? [] : matched.Skip(skip).Take(pageSize).ToList();
        return (slice, total);
    }

    /// <summary>
    /// Curated set of guaranteed numeric/passive Affliction Charms (Domain 35, !VerifyInCombat)
    /// for the 1-click "Quick Add Top Stat Affliction Charms to Jewel Corruptions" button.
    /// </summary>
    public IReadOnlyList<CatalogModEntry> GetQuickStatAfflictionCharms(int maxCount = 12)
    {
        string[] preferredStatSubstrings =
        [
            "spell_suppression_chance",
            "critical_strike_multiplier",
            "mana_reservation_efficiency",
            "cooldown_recovery_speed",
            "base_movement_velocity",
            "maximum_life",
            "maximum_energy_shield",
            "all_attributes",
            "resist",
            "aura_effect",
            "attack_and_cast_speed",
            "block_chance",
            "item_rarity",
            "armour",
            "evasion",
        ];

        var picked = new List<CatalogModEntry>();
        var seenDesc = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string kw in preferredStatSubstrings)
        {
            if (picked.Count >= maxCount) break;
            var cand = _charmStock
                .Where(m => !m.VerifyInCombat && m.Stats.Count > 0 && m.Stats.Any(s => s.StatName.Contains(kw, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(m => m.Level)
                .FirstOrDefault(m => seenDesc.Add(m.Description));
            if (cand is not null)
                picked.Add(cand);
        }

        if (picked.Count < maxCount)
        {
            foreach (var m in _charmStock.Where(m => !m.VerifyInCombat && m.Stats.Count > 0).OrderByDescending(m => m.Level))
            {
                if (picked.Count >= maxCount) break;
                if (seenDesc.Add(m.Description))
                    picked.Add(m);
            }
        }

        return picked;
    }

    public static bool MatchesCategory(ItemCatalog.BaseType type, string category)
    {
        string cat = (category ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(cat)) return false;

        string cls = type.Class ?? "";
        var tags = type.Tags;

        return cat switch
        {
            "jewel" => cls == "Jewel",
            "abyss_jewel" => cls == "AbyssJewel",
            "body_armour" => cls == "Body Armour" || tags.Contains("body_armour"),
            "helmet" => cls == "Helmet" || tags.Contains("helmet"),
            "gloves" => cls == "Gloves" || tags.Contains("gloves"),
            "boots" => cls == "Boots" || tags.Contains("boots"),
            "shield" => cls == "Shield" || tags.Contains("shield"),
            "ring" => cls == "Ring" || tags.Contains("ring"),
            "amulet" => cls == "Amulet" || tags.Contains("amulet"),
            "belt" => cls == "Belt" || tags.Contains("belt"),
            "quiver" => cls == "Quiver" || tags.Contains("quiver"),
            "wand" => cls == "Wand" || tags.Contains("wand"),
            "bow" => cls == "Bow" || tags.Contains("bow"),
            "staff" => cls is "Staff" or "Warstaff" || tags.Contains("staff"),
            "claw" => cls == "Claw" || tags.Contains("claw"),
            "dagger" => cls is "Dagger" or "Rune Dagger" || tags.Contains("dagger"),
            "sceptre" => cls == "Sceptre" || tags.Contains("sceptre"),
            "one_hand_weapon" => tags.Contains("one_hand_weapon"),
            "two_hand_weapon" => tags.Contains("two_hand_weapon"),
            "all_equipment" => type.CanBeMirrored || cls is "Jewel" or "AbyssJewel" or "FishingRod",
            _ => tags.Contains(cat) || cls.Equals(cat, StringComparison.OrdinalIgnoreCase),
        };
    }

    public static bool MatchesAnyCategory(ItemCatalog.BaseType type, IReadOnlyList<string>? categories)
    {
        if (categories is null || categories.Count == 0) return false;
        for (int i = 0; i < categories.Count; i++)
            if (MatchesCategory(type, categories[i]))
                return true;
        return false;
    }

    public static ItemCatalog.BaseType? FindSampleBaseType(ItemCatalog items, string categoryOrTag)
    {
        string key = (categoryOrTag ?? "").Trim().ToLowerInvariant();
        string? preferredId = key switch
        {
            "crimson_jewel" or "jewel" => "Metadata/Items/Jewels/JewelStr",
            "viridian_jewel" => "Metadata/Items/Jewels/JewelDex",
            "cobalt_jewel" => "Metadata/Items/Jewels/JewelInt",
            "abyss_jewel" => "Metadata/Items/Jewels/JewelAbyssMelee",
            "ring" => "Metadata/Items/Rings/Ring10",
            "amulet" => "Metadata/Items/Amulets/Amulet10",
            "belt" => "Metadata/Items/Belts/Belt3",
            "body_armour" => "Metadata/Items/Armours/BodyArmours/BodyInt16",
            "helmet" => "Metadata/Items/Armours/Helmets/HelmetInt11",
            "gloves" => "Metadata/Items/Armours/Gloves/GlovesInt9",
            "boots" => "Metadata/Items/Armours/Boots/BootsInt9",
            "shield" => "Metadata/Items/Armours/Shields/ShieldInt16",
            "quiver" => "Metadata/Items/Quivers/QuiverNew10",
            "wand" => "Metadata/Items/Weapons/OneHandWeapons/Wands/Wand19",
            "bow" => "Metadata/Items/Weapons/TwoHandWeapons/Bows/Bow20",
            "staff" => "Metadata/Items/Weapons/TwoHandWeapons/Staves/Staff19",
            "claw" => "Metadata/Items/Weapons/OneHandWeapons/Claws/Claw19",
            "dagger" => "Metadata/Items/Weapons/OneHandWeapons/Daggers/Dagger19",
            "sceptre" => "Metadata/Items/Weapons/OneHandWeapons/Sceptres/Sceptre19",
            "one_hand_weapon" => "Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword19",
            "two_hand_weapon" => "Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSword19",
            _ => null,
        };

        if (preferredId is not null && items.Find(preferredId) is { Supported: true } exact)
            return exact;

        return items.All.FirstOrDefault(b => b.Supported && b.Components.Contains("Mods") && MatchesCategory(b, key));
    }

    static bool MatchesTagFilter(CatalogModEntry m, string tag)
    {
        if (m.SourceKind == "synthesis" && m.SpawnWeights.Count > 0)
            return tag == "default" || m.SpawnWeights.Any(w => w.Tag == tag && w.Weight > 0);
        string[] candidates = tag switch
        {
            "jewel" => ["jewel", "strjewel", "dexjewel", "intjewel", "expansion_jewel"],
            "abyss_jewel" => ["abyss_jewel", "abyss_jewel_melee", "abyss_jewel_ranged", "abyss_jewel_caster", "abyss_jewel_summoner"],
            "one_hand_weapon" => ["one_hand_weapon", "sword", "axe", "mace", "claw", "dagger", "sceptre", "wand"],
            "two_hand_weapon" => ["two_hand_weapon", "bow", "staff", "warstaff", "two_hand_sword", "two_hand_axe", "two_hand_mace"],
            "armour" => ["armour", "body_armour", "helmet", "gloves", "boots", "shield"],
            _ => [tag],
        };

        foreach (var (swTag, swWeight) in m.SpawnWeights)
        {
            if (swWeight <= 0) continue;
            for (int i = 0; i < candidates.Length; i++)
                if (swTag.Equals(candidates[i], StringComparison.OrdinalIgnoreCase)
                    || swTag.Contains(candidates[i], StringComparison.OrdinalIgnoreCase))
                    return true;
        }
        return false;
    }

    static string ClassifySource(ModCatalog.Mod m)
    {
        if (m.Domain == 9)
            return "bench";
        if (m.Domain == 35 || m.Id.StartsWith("AnimalCharm", StringComparison.OrdinalIgnoreCase))
            return "charm";
        if (m.Domain == 1 && m.GenerationType == 3 && m.Id.StartsWith("SynthesisImplicit", StringComparison.OrdinalIgnoreCase))
            return "synthesis";
        if (m.GenerationType == ItemRolls.CorruptedImplicit)
            return "vaal";
        if ((m.GenerationType is ItemRolls.ExarchImplicit or ItemRolls.EaterImplicit && m.Domain is 1 or 2 or 10 or 13)
            || IsInfluenceMod(m))
            return "influence";
        if (m.EssenceOnly || m.Id.StartsWith("Essence", StringComparison.OrdinalIgnoreCase))
            return "essence";
        if (m.Id.StartsWith("Delve", StringComparison.OrdinalIgnoreCase)
            || m.Id.Contains("Subterranean", StringComparison.OrdinalIgnoreCase)
            || m.Id.Contains("Fossil", StringComparison.OrdinalIgnoreCase))
            return "delve";
        return "other";
    }

    static bool IsInfluenceMod(ModCatalog.Mod m)
    {
        if (m.Domain is not (1 or 2 or 10 or 13))
            return false;
        if (m.GenerationType is not (ItemRolls.Prefix or ItemRolls.Suffix or ItemRolls.ExarchImplicit or ItemRolls.EaterImplicit))
            return false;
        if (m.Id.StartsWith("Monster", StringComparison.OrdinalIgnoreCase)
            || m.Id.StartsWith("Map", StringComparison.OrdinalIgnoreCase)
            || m.Id.StartsWith("ElderGuardian", StringComparison.OrdinalIgnoreCase)
            || m.Id.StartsWith("ShaperGuardian", StringComparison.OrdinalIgnoreCase)
            || m.Id.StartsWith("Stance", StringComparison.OrdinalIgnoreCase))
            return false;
        for (int i = 0; i < InfluenceKeywords.Length; i++)
        {
            string kw = InfluenceKeywords[i];
            if (m.Id.Contains(kw, StringComparison.OrdinalIgnoreCase))
                return true;
            foreach (var (tag, w) in m.SpawnWeights)
                if (w > 0 && tag.Contains(kw, StringComparison.OrdinalIgnoreCase))
                    return true;
        }
        return false;
    }

    static bool NeedsCombatVerification(ModCatalog.Mod m)
    {
        // Standard item/jewel/flask domains with no granted skill/buff are native
        bool exoticDomain = m.Domain is not (1 or 2 or 3 or 10 or 11 or 13 or 21);
        if (!exoticDomain) return false;
        if (m.GrantedEffects > 0 || m.BuffTemplate is not null || !string.IsNullOrEmpty(m.MonsterOnDeath))
            return true;
        if (m.Stats.Count == 0) return true;

        foreach (var st in m.Stats)
        {
            string name = st.Name;
            if (string.IsNullOrEmpty(name)) return true;
            for (int i = 0; i < ExoticTriggerKeywords.Length; i++)
                if (name.Contains(ExoticTriggerKeywords[i], StringComparison.OrdinalIgnoreCase))
                    return true;
        }
        return false;
    }
}
