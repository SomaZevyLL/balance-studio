namespace BalanceStudio;

public sealed class UniqueBalanceHooks : IDisposable
{
    const string LevelOverrideModId = "LevelRequirementOverrideUnique__1";

    readonly BalanceStudioState _state;
    readonly UniqueCatalogBridge _catalog;
    internal UniqueCatalogBridge Catalog => _catalog;
    readonly LootCatalogBridge _lootCatalog;
    readonly Action<string> _log;
    readonly object _overlayLock = new();
    readonly Dictionary<string, IDisposable> _activeOverlays = new(StringComparer.OrdinalIgnoreCase);
    string _ownerId = "";
    static readonly string TwwtKey = UniqueCatalogBridge.MakeKey(AfflictionEngine.TwwtName, AfflictionEngine.TwwtBase);
    AfflictionConfig? _affliction;

    internal void SetAffliction(AfflictionConfig? active)
    {
        lock (_overlayLock)
        {
            if (_affliction == active) return;
            _affliction = active;
            SyncOne(TwwtKey);
        }
    }

    public UniqueBalanceHooks(BalanceStudioState state, UniqueCatalogBridge catalog, LootCatalogBridge lootCatalog, Action<string> log)
    {
        _state = state;
        _catalog = catalog;
        _lootCatalog = lootCatalog;
        _log = log;
    }

    internal bool IsRegistered => !string.IsNullOrEmpty(_ownerId);

    public void Register(string ownerId)
    {
        _ownerId = ownerId;
        _state.UniquesChanged += SyncAll;
        _state.LootChanged += SyncAll;
        SyncAll();
    }

    public void SyncAll()
    {
        lock (_overlayLock)
        {
            foreach (var handle in _activeOverlays.Values)
                handle.Dispose();
            _activeOverlays.Clear();

            var snap = _state.Current;
            var resolvedOverrides = _catalog.ResolveOverrideMap(snap.UniquesByKey);
            var keys = new HashSet<string>(resolvedOverrides.Keys, StringComparer.OrdinalIgnoreCase);
            if (_affliction is not null) keys.Add(TwwtKey);
            if (snap.Loot?.UniqueWeights is not null)
                foreach (var k in snap.Loot.UniqueWeights.Keys) keys.Add(_catalog.ResolveCanonicalKey(k));

            // If rare-unique tier boost is active, include every droppable unique below the threshold
            var rareRule = snap.Loot?.TierBoosts?.RareUniques;
            if (rareRule is { IsActive: true })
            {
                foreach (var u in _lootCatalog.Uniques)
                {
                    double rw = _lootCatalog.StockRuthlessUniqueWeight(u.Name);
                    if ((u.BaseWeight > 0 && u.BaseWeight <= rareRule.MaxBaseWeight)
                        || (rw > 0 && rw <= rareRule.MaxBaseWeight))
                        keys.Add(u.Key);
                }
            }

            foreach (string key in keys)
                SyncKeyLocked(key, snap, resolvedOverrides);
        }
    }

    public void SyncOne(string key)
    {
        lock (_overlayLock)
        {
            string canonical = _catalog.ResolveCanonicalKey(key);
            if (_activeOverlays.Remove(canonical, out var oldCanon))
                oldCanon.Dispose();
            if (!string.Equals(key, canonical, StringComparison.OrdinalIgnoreCase)
                && _activeOverlays.Remove(key, out var oldAlias))
                oldAlias.Dispose();

            SyncKeyLocked(canonical, _state.Current);
        }
    }

    void SyncKeyLocked(string key, BalanceSnapshot snap, IReadOnlyDictionary<string, UniqueOverride>? resolvedOverrides = null)
    {
        if (string.IsNullOrEmpty(_ownerId)) return;
        var desc = _catalog.ByKey(key);
        string canonicalKey = desc?.Key ?? _catalog.ResolveCanonicalKey(key);
        var affliction = TwwtKey.Equals(canonicalKey, StringComparison.OrdinalIgnoreCase) ? _affliction : null;
        if (desc is null && affliction is null) return;

        UniqueOverride? statOv = null;
        if (resolvedOverrides is not null)
            resolvedOverrides.TryGetValue(canonicalKey, out statOv);
        else
            _catalog.TryGetOverride(snap.UniquesByKey, canonicalKey, out statOv, out _);
        bool hasStatEdit = desc is not null && statOv is { IsEmpty: false };

        try
        {
            var def = hasStatEdit ? BuildModifiedDefinition(desc!, statOv!) : desc?.StockDefinition;
            double? effectiveDropWeight, effectiveRuthlessWeight;
            if (affliction is not null)
            {
                // Keep edited affixes available for boss rewards only.
                def = AfflictionEngine.Twwt(def ?? AfflictionEngine.Stock, affliction);
                effectiveDropWeight = effectiveRuthlessWeight = 0;
            }
            else
            {
                (effectiveDropWeight, effectiveRuthlessWeight) = ResolveGlobalDropWeights(desc!, snap);
                if (!hasStatEdit && effectiveDropWeight is null && effectiveRuthlessWeight is null) return;
            }
            var handle = UniqueCatalog.RegisterOverlay(_ownerId, def!, dropWeight: effectiveDropWeight, ruthlessDropWeight: effectiveRuthlessWeight);
            _activeOverlays[canonicalKey] = handle;
        }
        catch (Exception ex)
        {
            _log($"failed to register unique overlay for {canonicalKey}: {ex.Message}");
        }
    }

    (double? Normal, double? Ruthless) ResolveGlobalDropWeights(UniqueDescriptor desc, BalanceSnapshot snap)
    {
        double baseN = _lootCatalog.StockUniqueWeight(desc.Name);
        double baseR = _lootCatalog.StockRuthlessUniqueWeight(desc.Name);

        string weightKey = desc.Key;
        if (!snap.Loot.UniqueWeights.ContainsKey(weightKey))
        {
            foreach (string alias in _catalog.LegacyAliasKeys(desc.Key))
                if (snap.Loot.UniqueWeights.ContainsKey(alias)) { weightKey = alias; break; }
        }

        double? norm = GlobalWeight(weightKey, baseN, snap.Loot);
        double? ruth = GlobalWeight(weightKey, baseR, snap.Loot);
        if (norm is null && ruth is null) return (null, null);

        // UniqueCatalog.RegisterOverlay falls back ruthless -> normal when ruthless is null,
        // so always pass Ruthless's own weight whenever Normal is overridden.
        return (norm ?? (baseN > 0 ? baseN : (double?)null), ruth ?? baseR);
    }

    internal static double? GlobalWeight(string key, double stock, LootBalanceConfig cfg)
    {
        if (stock <= 0) return null;
        double global = cfg.UniqueWeights.GetValueOrDefault(key)?.GlobalFactor ?? 1;
        double tier = LootCatalogBridge.TierMult("unique", stock, cfg.TierBoosts);
        double factor = LootCatalogBridge.PoolFactor(tier, global);
        return Math.Abs(factor - 1.0) > 1e-6 ? Math.Max(0.0, stock * factor) : null;
    }

    internal static (string Mod, int Level) RequirementRoll(int hiddenLevel, int target) =>
        (hiddenLevel > 0 ? $"LevelRequirementOverrideUnique__{hiddenLevel}" : LevelOverrideModId, Math.Clamp(target, 1, 100));

    internal static UniqueCatalog.Definition BuildModifiedDefinition(UniqueDescriptor desc, UniqueOverride ov)
    {
        var stock = desc.StockDefinition;
        var modCatalog = Program.Items.Mods;

        var rangeMap = new Dictionary<(string Mod, int Stat, bool Implicit), (int Min, int Max)>();
        if (stock.Ranges is { Length: > 0 })
        {
            foreach (var r in stock.Ranges)
                rangeMap[(r.Mod, r.Stat, r.Implicit)] = (r.Min, r.Max);
        }

        // 1) Implicits: keep stock.Implicits (null = base implicits) unless implicits were edited.
        bool implicitsTouched = (ov.DisabledImplicits is { Count: > 0 })
            || (ov.ImplicitRanges is { Count: > 0 })
            || (ov.AddedImplicits is { Count: > 0 });

        string[]? finalImplicits = stock.Implicits;
        if (implicitsTouched)
        {
            var disabledImp = new HashSet<int>(ov.DisabledImplicits ?? []);
            var impList = new List<string>(desc.StockImplicits.Count + (ov.AddedImplicits?.Count ?? 0));
            for (int i = 0; i < desc.StockImplicits.Count; i++)
            {
                if (disabledImp.Contains(desc.StockImplicits[i].Index)) continue;
                impList.Add(desc.StockImplicits[i].ModId);
            }

            if (ov.ImplicitRanges is { Count: > 0 })
            {
                foreach (var r in ov.ImplicitRanges)
                {
                    if (desc.StockImplicits.FirstOrDefault(line => line.Index == r.ModIndex) is not { } line) continue;
                    if (disabledImp.Contains(r.ModIndex)) continue;
                    if (r.Stat < 0 || r.Stat >= line.Stats.Count) continue;
                    if (modCatalog.ById(line.ModId) is not { } modDef || r.Stat >= modDef.Stats.Count) continue;
                    rangeMap[(modDef.Id, r.Stat, true)] = StatBounds.Range(modDef, r.Stat, r.Min, r.Max);
                }
            }

            if (ov.AddedImplicits is { Count: > 0 })
            {
                foreach (var added in ov.AddedImplicits)
                {
                    if (modCatalog.ById(added.ModId) is not { } m) continue;
                    impList.Add(m.Id);
                    if (added.Ranges is { Count: > 0 })
                        foreach (var r in added.Ranges)
                            if (r.Stat >= 0 && r.Stat < m.Stats.Count)
                                rangeMap[(m.Id, r.Stat, true)] = StatBounds.Range(m, r.Stat, r.Min, r.Max);
                }
            }

            finalImplicits = [.. impList];
        }

        // 2) Explicits
        bool explicitsListTouched = (ov.DisabledExplicits is { Count: > 0 })
            || (ov.AddedExplicits is { Count: > 0 })
            || ov.RequiredLevel is not null;

        var disabledExp = new HashSet<int>(ov.DisabledExplicits ?? []);
        string[] finalMods = stock.Mods;
        if (explicitsListTouched)
        {
            var expList = new List<string>(desc.StockExplicits.Count + (ov.AddedExplicits?.Count ?? 0) + 1);
            for (int i = 0; i < desc.StockExplicits.Count; i++)
            {
                if (disabledExp.Contains(desc.StockExplicits[i].Index)) continue;
                expList.Add(desc.StockExplicits[i].ModId);
            }

            if (ov.AddedExplicits is { Count: > 0 })
            {
                foreach (var added in ov.AddedExplicits)
                {
                    if (modCatalog.ById(added.ModId) is not { } m) continue;
                    expList.Add(m.Id);
                    if (added.Ranges is { Count: > 0 })
                        foreach (var r in added.Ranges)
                            if (r.Stat >= 0 && r.Stat < m.Stats.Count)
                                rangeMap[(m.Id, r.Stat, false)] = StatBounds.Range(m, r.Stat, r.Min, r.Max);
                }
            }

            // Hidden and explicit rolls share the same non-implicit range key. For a
            // unique with a built-in level mod, change that mod instead of adding it twice.
            if (ov.RequiredLevel is int reqLvl)
            {
                var (modId, level) = RequirementRoll(desc.HiddenLevelOverride, reqLvl);
                if (modCatalog.ById(modId) is not null)
                {
                    expList.RemoveAll(id => id.StartsWith("LevelRequirementOverrideUnique__", StringComparison.OrdinalIgnoreCase));
                    if (desc.HiddenLevelOverride == 0) expList.Add(modId);
                    rangeMap[(modId, 0, false)] = (level, level);
                }
            }

            finalMods = [.. expList];
        }

        if (ov.ExplicitRanges is { Count: > 0 })
        {
            foreach (var r in ov.ExplicitRanges)
            {
                if (desc.StockExplicits.FirstOrDefault(line => line.Index == r.ModIndex) is not { } line) continue;
                if (disabledExp.Contains(r.ModIndex)) continue;
                if (r.Stat < 0 || r.Stat >= line.Stats.Count) continue;
                if (modCatalog.ById(line.ModId) is not { } modDef || r.Stat >= modDef.Stats.Count) continue;
                rangeMap[(modDef.Id, r.Stat, false)] = StatBounds.Range(modDef, r.Stat, r.Min, r.Max);
            }
        }

        var finalRanges = rangeMap.Count > 0
            ? rangeMap.Select(kv => new UniqueCatalog.RollRange(kv.Key.Mod, kv.Key.Stat, kv.Value.Min, kv.Value.Max, kv.Key.Implicit)).ToArray()
            : null;

        // Using `with` preserves all original service/visual/encounter metadata:
        // ItemLevel, Corrupted, Mirrored, Influences, Fractured, EncounterOnly, RollGroups,
        // JewelLimit, Variants, RollCorruptedImplicit, FlavourText, CustomName, NameWordHash,
        // VisualIdentityHash, DropWeight, RuthlessDropWeight, MinDropLevel, EncounterItemLevelBonus.
        return stock with
        {
            Implicits = finalImplicits,
            Mods = finalMods,
            Ranges = finalRanges,
        };
    }

    public void Dispose()
    {
        _state.UniquesChanged -= SyncAll;
        _state.LootChanged -= SyncAll;
        lock (_overlayLock)
        {
            _ownerId = "";
            foreach (var handle in _activeOverlays.Values)
                handle.Dispose();
            _activeOverlays.Clear();
        }
    }
}
