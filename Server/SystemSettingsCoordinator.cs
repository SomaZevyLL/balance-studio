using GameServer.Core.World;

namespace BalanceStudio;

public sealed record ProgressionMetricDiagnostic(
    string Key,
    double Base,
    double Actual,
    bool Owned,
    bool Mismatch,
    bool ExternalConflict = false);

/// <summary>
/// Coordinates all Balance Studio mutations to <see cref="SystemSettings.Default"/> across multiple engines
/// (e.g. "leagues" and "difficulty"/"campaign") so shared keys such as <c>monster_pack_density_multiplier</c>
/// and <c>monster_pack_size_multiplier</c> compose multiplicatively instead of overwriting each other.
/// Captures vanilla values lazily before first mutation, detects external Progression.* edits without
/// overwriting foreign values, watches <see cref="GameData.Current"/> revisions on a 2s timer while layers
/// are active, and cleanly restores everything on clear or Dispose.
/// </summary>
public sealed class SystemSettingsCoordinator : IDisposable
{
    const string TreeLayer = "v14-tree-points", LevelKey = "passive_points_per_level";
    static readonly string[] LayerOrder = ["leagues", "difficulty", "campaign", TreeLayer, "loot", "gamba_valdo", "v14-waves", "v14-limits", "v14-guard", "v14-ailments", "v14-sockets"];
    const int DefaultRevisionPollMs = 2000;

    sealed record LayerContribution(
        Dictionary<string, double> Overrides,
        Dictionary<string, double> Multipliers);

    readonly Action<string> _log;
    readonly Func<int> _revisionProvider;
    readonly int _revisionPollMs;
    readonly object _lock = new();
    readonly Dictionary<string, (bool Existed, double Value)> _originals = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, LayerContribution> _layers = new(StringComparer.OrdinalIgnoreCase);
    Timer? _revisionTimer;
    int _observedGameDataRevision;

    bool _progressionCaptured;
    double _origProgressionXpMult = 1.0;
    double _appliedProgressionXpMult = 1.0;
    bool _progressionExternalConflict;

    bool _passivePtsCaptured;
    int _origPassivePointsPerLevel = 1;
    int _appliedPassivePointsPerLevel = 1;
    bool _passivePtsExternalConflict;

    bool _maxLevelCaptured;
    int _origMaxLevel = Progression.MaxLevelCeiling;
    int _appliedMaxLevel = Progression.MaxLevelCeiling;
    bool _maxLevelExternalConflict;

    bool _appliedAny;
    int _disposed;

    public SystemSettingsCoordinator(Action<string> log)
        : this(log, null, DefaultRevisionPollMs)
    {
    }

    internal SystemSettingsCoordinator(Action<string> log, Func<int>? revisionProvider, int revisionPollMs = DefaultRevisionPollMs)
    {
        _log = log;
        _revisionProvider = revisionProvider ?? (static () => GameData.Current.Revision);
        _revisionPollMs = Math.Clamp(revisionPollMs, 20, 60_000);
        _observedGameDataRevision = SafeReadRevision();
    }

    internal bool HasActiveRevisionTimer => Volatile.Read(ref _revisionTimer) is not null;

    internal bool TreeLevelConflict
    {
        get
        {
            lock (_lock)
            {
                if (_disposed != 0) return true;
                if (_layers.Count != 0) CheckGameDataRevisionLocked();
                DetectExternalProgressionEditsLocked();
                // Also recognize an owner that predates our first layer.
                return _passivePtsExternalConflict || Progression.PassivePointsPerLevel != SystemSettings.Default.PassivePointsPerLevel;
            }
        }
    }

    internal int PreviewPassivePoints(int factor)
    {
        lock (_lock)
        {
            if (TreeLevelConflict) return Progression.PassivePointsPerLevel;
            double value = ResolveBaseDoubleLocked(SystemSettings.Default.Values, LevelKey, 1, 1, 100);
            double multiplier = Math.Clamp(factor, 1, 100);
            foreach (string name in OrderedLayers())
            {
                if (name.Equals(TreeLayer, StringComparison.OrdinalIgnoreCase)) continue;
                var layer = _layers[name];
                if (layer.Overrides.TryGetValue(LevelKey, out var original)) value = original;
                if (layer.Multipliers.TryGetValue(LevelKey, out var rate)) multiplier *= rate;
            }
            return (int)Math.Clamp(Math.Round(value * multiplier, MidpointRounding.AwayFromZero), 1, 100);
        }
    }

    internal bool TrySetTreeLevel(int factor)
    {
        lock (_lock)
        {
            if (factor == 1)
            {
                if (_layers.ContainsKey(TreeLayer)) ClearLayer(TreeLayer);
                return true;
            }
            if (factor is < 1 or > 100 || TreeLevelConflict) return false;
            SetLayer(TreeLayer, multipliers: new Dictionary<string, double> { [LevelKey] = factor });
            return _passivePtsCaptured && !_passivePtsExternalConflict;
        }
    }

    int SafeReadRevision()
    {
        try { return _revisionProvider(); }
        catch { return _observedGameDataRevision; }
    }

    /// <summary>
    /// Updates a named layer's SystemSettings contributions and immediately recomputes
    /// <see cref="SystemSettings.Default"/>. Passing empty/null dictionaries clears that layer.
    /// </summary>
    public void SetLayer(
        string layerId,
        IReadOnlyDictionary<string, double>? overrides = null,
        IReadOnlyDictionary<string, double>? multipliers = null) =>
        SetLayer(layerId, overrides, multipliers, reclaimProgression: false);

    public void SetLayer(
        string layerId,
        IReadOnlyDictionary<string, double>? overrides,
        IReadOnlyDictionary<string, double>? multipliers,
        bool reclaimProgression)
    {
        if (string.IsNullOrWhiteSpace(layerId)) return;

        lock (_lock)
        {
            if (Volatile.Read(ref _disposed) != 0) return;

            if (_layers.Count == 0)
                _observedGameDataRevision = SafeReadRevision();
            else
                CheckGameDataRevisionLocked();

            bool xpWasConflicted = _progressionExternalConflict;
            bool ppWasConflicted = _passivePtsExternalConflict;
            bool mlWasConflicted = _maxLevelExternalConflict;

            DetectExternalProgressionEditsLocked();

            var ov = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            if (overrides is not null)
            {
                foreach (var (k, v) in overrides)
                {
                    if (!string.IsNullOrWhiteSpace(k) && double.IsFinite(v))
                        ov[k] = v;
                }
            }

            var mult = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            if (multipliers is not null)
            {
                foreach (var (k, v) in multipliers)
                {
                    if (!string.IsNullOrWhiteSpace(k) && double.IsFinite(v) && Math.Abs(v - 1.0) > 1e-6)
                        mult[k] = v;
                }
            }

            _layers.TryGetValue(layerId, out var prevLayer);
            var nextLayer = ov.Count == 0 && mult.Count == 0 ? null : new LayerContribution(ov, mult);

            // Allow a new explicit application to reclaim a previously conflicted Progression.* property
            // when the caller explicitly requests reclaim or explicitly changes that key in this layer.
            if (reclaimProgression || (xpWasConflicted && LayerKeyExplicitlyChanged(prevLayer, nextLayer, "experience_multiplier")))
                _progressionExternalConflict = false;
            if (!_layers.ContainsKey(TreeLayer) && !layerId.Equals(TreeLayer, StringComparison.OrdinalIgnoreCase)
                && (reclaimProgression || (ppWasConflicted && LayerKeyExplicitlyChanged(prevLayer, nextLayer, LevelKey))))
                _passivePtsExternalConflict = false;
            if (reclaimProgression || (mlWasConflicted && LayerKeyExplicitlyChanged(prevLayer, nextLayer, "max_level")))
                _maxLevelExternalConflict = false;

            if (nextLayer is null)
                _layers.Remove(layerId);
            else
                _layers[layerId] = nextLayer;

            RecomputeLocked();
            SyncRevisionTimerLocked();
        }
    }

    public void ClearLayer(string layerId)
    {
        if (string.IsNullOrWhiteSpace(layerId)) return;
        lock (_lock)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            CheckGameDataRevisionLocked();
            DetectExternalProgressionEditsLocked();
            if (_layers.Remove(layerId))
                RecomputeLocked();
            SyncRevisionTimerLocked();
        }
    }

    /// <summary>
    /// Explicitly re-claims and reapplies any active Progression.* layers after an external edit conflict.
    /// </summary>
    public void ReapplyProgression()
    {
        lock (_lock)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            CheckGameDataRevisionLocked();
            DetectExternalProgressionEditsLocked();
            _progressionExternalConflict = false;
            if (!_layers.ContainsKey(TreeLayer)) _passivePtsExternalConflict = false;
            _maxLevelExternalConflict = false;
            if (_layers.Count > 0)
                RecomputeLocked();
            SyncRevisionTimerLocked();
        }
    }

    internal bool CheckGameDataRevisionNow()
    {
        lock (_lock)
        {
            if (Volatile.Read(ref _disposed) != 0) return false;
            return CheckGameDataRevisionLocked();
        }
    }

    /// <summary>
    /// Returns live read-only diagnostics comparing server baseline/map values with actual
    /// <see cref="Progression"/> setters and current Balance Studio ownership.
    /// </summary>
    public ProgressionMetricDiagnostic[] GetProgressionDiagnostics()
    {
        lock (_lock)
        {
            if (Volatile.Read(ref _disposed) == 0)
            {
                if (_layers.Count > 0)
                    CheckGameDataRevisionLocked();
                DetectExternalProgressionEditsLocked();
            }

            var values = SystemSettings.Default.Values;

            double xpBase = ResolveBaseDoubleLocked(values, "experience_multiplier", 1.0, 0.0, 1000.0);
            double xpExpected = ResolveMapDouble(values, "experience_multiplier", 1.0, 0.0, 1000.0);
            double xpActual = Progression.ExperienceMultiplier;
            bool xpMismatch = _progressionExternalConflict || Math.Abs(xpActual - xpExpected) > 1e-6;

            int maxBase = ResolveBaseIntLocked(values, "max_level", Progression.MaxLevelCeiling, 1, Progression.MaxLevelCeiling);
            int maxExpected = ResolveMapInt(values, "max_level", Progression.MaxLevelCeiling, 1, Progression.MaxLevelCeiling);
            int maxActual = Progression.MaxLevel;
            bool maxMismatch = _maxLevelExternalConflict || maxActual != maxExpected;

            int ppBase = ResolveBaseIntLocked(values, "passive_points_per_level", 1, 1, 100);
            int ppExpected = ResolveMapInt(values, "passive_points_per_level", 1, 1, 100);
            int ppActual = Progression.PassivePointsPerLevel;
            bool ppMismatch = _passivePtsExternalConflict || ppActual != ppExpected;

            return
            [
                new("experience_multiplier", xpBase, xpActual, _progressionCaptured, xpMismatch, _progressionExternalConflict),
                new("max_level", maxBase, maxActual, _maxLevelCaptured, maxMismatch, _maxLevelExternalConflict),
                new("passive_points_per_level", ppBase, ppActual, _passivePtsCaptured, ppMismatch, _passivePtsExternalConflict),
            ];
        }
    }

    double ResolveBaseDoubleLocked(IReadOnlyDictionary<string, double> values, string key, double fallback, double min, double max)
    {
        if (_originals.TryGetValue(key, out var orig))
            return orig.Existed && double.IsFinite(orig.Value) ? Math.Clamp(orig.Value, min, max) : fallback;
        return ResolveMapDouble(values, key, fallback, min, max);
    }

    int ResolveBaseIntLocked(IReadOnlyDictionary<string, double> values, string key, int fallback, int min, int max)
    {
        if (_originals.TryGetValue(key, out var orig))
            return orig.Existed && double.IsFinite(orig.Value)
                ? Math.Clamp((int)Math.Round(orig.Value, MidpointRounding.AwayFromZero), min, max)
                : fallback;
        return ResolveMapInt(values, key, fallback, min, max);
    }

    static double ResolveMapDouble(IReadOnlyDictionary<string, double> values, string key, double fallback, double min, double max) =>
        values.TryGetValue(key, out double v) && double.IsFinite(v) ? Math.Clamp(v, min, max) : fallback;

    static int ResolveMapInt(IReadOnlyDictionary<string, double> values, string key, int fallback, int min, int max) =>
        values.TryGetValue(key, out double v) && double.IsFinite(v)
            ? Math.Clamp((int)Math.Round(v, MidpointRounding.AwayFromZero), min, max)
            : fallback;

    static bool LayerKeyExplicitlyChanged(LayerContribution? prev, LayerContribution? next, string key)
    {
        if (next is null) return false;
        bool nextHasOv = next.Overrides.TryGetValue(key, out double nextOv);
        bool nextHasMult = next.Multipliers.TryGetValue(key, out double nextMult);
        if (!nextHasOv && !nextHasMult) return false;
        if (prev is null) return true;
        bool prevHasOv = prev.Overrides.TryGetValue(key, out double prevOv);
        bool prevHasMult = prev.Multipliers.TryGetValue(key, out double prevMult);
        return prevHasOv != nextHasOv
            || prevHasMult != nextHasMult
            || (nextHasOv && Math.Abs(nextOv - prevOv) > 1e-9)
            || (nextHasMult && Math.Abs(nextMult - prevMult) > 1e-9);
    }

    void DetectExternalProgressionEditsLocked()
    {
        if (_layers.ContainsKey(TreeLayer) && _passivePtsCaptured
            && SystemSettings.Default.PassivePointsPerLevel != _appliedPassivePointsPerLevel)
        {
            // A foreign settings-map replacement must survive both recomposition and Dispose.
            var values = SystemSettings.Default.Values;
            _originals[LevelKey] = (values.TryGetValue(LevelKey, out var actual), actual);
            _passivePtsExternalConflict = true;
        }
        if (_progressionCaptured && Math.Abs(Progression.ExperienceMultiplier - _appliedProgressionXpMult) > 1e-9)
        {
            _progressionCaptured = false;
            _progressionExternalConflict = true;
            _log($"[system-settings] external edit detected on Progression.ExperienceMultiplier (expected {_appliedProgressionXpMult}, actual {Progression.ExperienceMultiplier}); releasing ownership");
        }
        if (_passivePtsCaptured && Progression.PassivePointsPerLevel != _appliedPassivePointsPerLevel)
        {
            _passivePtsCaptured = false;
            _passivePtsExternalConflict = true;
            _log($"[system-settings] external edit detected on Progression.PassivePointsPerLevel (expected {_appliedPassivePointsPerLevel}, actual {Progression.PassivePointsPerLevel}); releasing ownership");
        }
        if (_maxLevelCaptured && Progression.MaxLevel != _appliedMaxLevel)
        {
            _maxLevelCaptured = false;
            _maxLevelExternalConflict = true;
            _log($"[system-settings] external edit detected on Progression.MaxLevel (expected {_appliedMaxLevel}, actual {Progression.MaxLevel}); releasing ownership");
        }
    }

    bool CheckGameDataRevisionLocked()
    {
        int rev = SafeReadRevision();
        if (rev == _observedGameDataRevision) return false;
        _observedGameDataRevision = rev;

        // GameData.Reload overwrites SystemSettings and Progression.* before advancing Revision.
        // Drop old captures WITHOUT calling RestoreAllLocked, re-capture fresh base values, and re-apply layers.
        _appliedAny = false;
        _originals.Clear();
        _progressionCaptured = false;
        _passivePtsCaptured = false;
        _maxLevelCaptured = false;
        _progressionExternalConflict = false;
        _passivePtsExternalConflict = _layers.ContainsKey(TreeLayer)
            && Progression.PassivePointsPerLevel != SystemSettings.Default.PassivePointsPerLevel;
        _maxLevelExternalConflict = false;

        if (_layers.Count > 0)
            RecomputeLocked();

        return true;
    }

    void SyncRevisionTimerLocked()
    {
        if (Volatile.Read(ref _disposed) != 0 || _layers.Count == 0)
        {
            var old = Interlocked.Exchange(ref _revisionTimer, null);
            old?.Dispose();
            return;
        }
        if (Volatile.Read(ref _revisionTimer) is null)
        {
            var timer = new Timer(OnRevisionTimerTick, null, _revisionPollMs, _revisionPollMs);
            if (Interlocked.CompareExchange(ref _revisionTimer, timer, null) is not null)
                timer.Dispose();
        }
    }

    void OnRevisionTimerTick(object? _)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        if (!Monitor.TryEnter(_lock)) return;
        try
        {
            if (Volatile.Read(ref _disposed) != 0 || _layers.Count == 0) return;
            CheckGameDataRevisionLocked();
            DetectExternalProgressionEditsLocked();
        }
        catch (Exception ex)
        {
            _log($"[system-settings] revision watch tick failed: {ex.Message}");
        }
        finally
        {
            Monitor.Exit(_lock);
        }
    }

    List<string> OrderedLayers()
    {
        var orderedKeys = new List<string>(_layers.Count);
        foreach (var known in LayerOrder)
            if (_layers.ContainsKey(known)) orderedKeys.Add(known);
        foreach (var k in _layers.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            if (!orderedKeys.Contains(k, StringComparer.OrdinalIgnoreCase)) orderedKeys.Add(k);
        return orderedKeys;
    }

    void RecomputeLocked()
    {
        if (_layers.Count == 0)
        {
            if (_appliedAny)
                RestoreAllLocked();
            else
            {
                _progressionExternalConflict = false;
                _passivePtsExternalConflict = false;
                _maxLevelExternalConflict = false;
            }
            return;
        }

        var current = SystemSettings.Default.Values;
        var touched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var layer in _layers.Values)
        {
            touched.UnionWith(layer.Overrides.Keys);
            touched.UnionWith(layer.Multipliers.Keys);
        }
        bool xpTouched = touched.Contains("experience_multiplier");
        bool passivePtsTouched = touched.Contains("passive_points_per_level");
        bool maxLevelTouched = touched.Contains("max_level");
        if (xpTouched && !_progressionCaptured && !_progressionExternalConflict)
        {
            _origProgressionXpMult = Progression.ExperienceMultiplier;
            _progressionCaptured = true;
        }
        if (passivePtsTouched && !_passivePtsCaptured && !_passivePtsExternalConflict)
        {
            _origPassivePointsPerLevel = Progression.PassivePointsPerLevel;
            _passivePtsCaptured = true;
        }
        if (maxLevelTouched && !_maxLevelCaptured && !_maxLevelExternalConflict)
        {
            _origMaxLevel = Progression.MaxLevel;
            _maxLevelCaptured = true;
        }
        foreach (var key in touched) CaptureOriginalLocked(current, key);

        // Start from current SystemSettings, resetting every tracked key back to vanilla first.
        var next = new Dictionary<string, double>(current, StringComparer.OrdinalIgnoreCase);
        foreach (var (k, orig) in _originals)
        {
            if (orig.Existed) next[k] = orig.Value;
            else next.Remove(k);
        }

        // Deterministic layer ordering: known layers first, then any custom layer alphabetically.
        var orderedKeys = OrderedLayers();

        // 1) Apply direct overrides in layer order.
        foreach (var layerId in orderedKeys)
        {
            var layer = _layers[layerId];
            foreach (var (k, v) in layer.Overrides)
                next[k] = v;
        }

        // 2) Compose multipliers multiplicatively across all layers.
        foreach (var layerId in orderedKeys)
        {
            var layer = _layers[layerId];
            foreach (var (k, factor) in layer.Multipliers)
            {
                double baseVal = next.TryGetValue(k, out double curVal) ? curVal : DefaultBaseForMultiplier(k);
                next[k] = baseVal * factor;
            }
        }

        // 3) Enforce known safety invariants & bounds.
        if (touched.Contains("monster_pack_density_multiplier") && next.TryGetValue("monster_pack_density_multiplier", out double pd))
            next["monster_pack_density_multiplier"] = Math.Clamp(pd, 0.0, 100.0);
        if (touched.Contains("monster_pack_size_multiplier") && next.TryGetValue("monster_pack_size_multiplier", out double ps))
            next["monster_pack_size_multiplier"] = Math.Clamp(ps, 0.0, 50.0);
        if (touched.Contains("experience_multiplier") && next.TryGetValue("experience_multiplier", out double xp))
            next["experience_multiplier"] = Math.Clamp(xp, 0.0, 1000.0);
        if (passivePtsTouched && next.TryGetValue("passive_points_per_level", out double pp))
            next["passive_points_per_level"] = Math.Clamp(Math.Round(pp, MidpointRounding.AwayFromZero), 1.0, 100.0);
        if (maxLevelTouched && next.TryGetValue("max_level", out double ml))
            next["max_level"] = Math.Clamp(Math.Round(ml, MidpointRounding.AwayFromZero), 1.0, Progression.MaxLevelCeiling);
        if (touched.Contains("campaign_chest_density_multiplier") && next.TryGetValue("campaign_chest_density_multiplier", out double cd))
            next["campaign_chest_density_multiplier"] = Math.Clamp(cd, 0.0, 100.0);
        if (touched.Contains("drop_campaign_map_chance_multiplier") && next.TryGetValue("drop_campaign_map_chance_multiplier", out double cm))
            next["drop_campaign_map_chance_multiplier"] = Math.Clamp(cm, 0.0, 100.0);
        if (touched.Contains("drop_penalty_level_offset") && next.TryGetValue("drop_penalty_level_offset", out double dpo))
            next["drop_penalty_level_offset"] = Math.Clamp(Math.Round(dpo, MidpointRounding.AwayFromZero), 0.0, 100.0);
        if (touched.Contains("drop_penalty_per_level_pct") && next.TryGetValue("drop_penalty_per_level_pct", out double dpp))
            next["drop_penalty_per_level_pct"] = Math.Clamp(dpp, 0.0, 100.0);
        if (touched.Contains("drop_penalty_character_level_cap") && next.TryGetValue("drop_penalty_character_level_cap", out double dpc))
            next["drop_penalty_character_level_cap"] = Math.Clamp(Math.Round(dpc, MidpointRounding.AwayFromZero), 1.0, 100.0);
        if (touched.Contains("monster_base_crit_chance_permyriad") && next.TryGetValue("monster_base_crit_chance_permyriad", out double mbc))
            next["monster_base_crit_chance_permyriad"] = Math.Clamp(Math.Round(mbc, MidpointRounding.AwayFromZero), 0.0, 10_000.0);
        if (touched.Contains("monster_ailment_threshold_scaling") && next.TryGetValue("monster_ailment_threshold_scaling", out double mat))
            next["monster_ailment_threshold_scaling"] = Math.Clamp(mat, 0.0, 100.0);
        foreach (string key in touched)
        {
            if (key.StartsWith("drop_multiplier_", StringComparison.OrdinalIgnoreCase) && next.TryGetValue(key, out double dm))
                next[key] = Math.Clamp(dm, 0.0, 100.0);
            else if (key.Equals("socket_max_belt", StringComparison.OrdinalIgnoreCase) && next.ContainsKey(key))
                next[key] = 0.0;
            else if (key.StartsWith("socket_max_", StringComparison.OrdinalIgnoreCase) && next.TryGetValue(key, out double sm))
                next[key] = Math.Clamp(Math.Round(sm, MidpointRounding.AwayFromZero), 0.0, SocketLayout.MaximumSockets);
            else if ((key.Equals("rare_max_prefixes", StringComparison.OrdinalIgnoreCase)
                || key.Equals("rare_max_suffixes", StringComparison.OrdinalIgnoreCase)
                || key.Equals("rare_jewel_max_prefixes", StringComparison.OrdinalIgnoreCase)
                || key.Equals("rare_jewel_max_suffixes", StringComparison.OrdinalIgnoreCase))
                && next.TryGetValue(key, out double ra))
                next[key] = Math.Clamp(Math.Round(ra, MidpointRounding.AwayFromZero), 0.0, SystemSettings.MaxRareAffixesPerSide);
        }

        const string minKey = "delve_reward_min_items", maxKey = "delve_reward_max_items";
        if ((touched.Contains(minKey) || touched.Contains(maxKey))
            && next.TryGetValue(minKey, out double dMin) && next.TryGetValue(maxKey, out double dMax) && dMin > dMax)
        {
            // If just one endpoint is overridden, temporarily move the other bound.
            // Capture it too, or the change survives disabling the module.
            string other = touched.Contains(minKey) ? maxKey : minKey;
            CaptureOriginalLocked(current, other);
            touched.Add(other);
            next[other] = other == maxKey ? dMin : dMax;
        }

        if (_passivePtsExternalConflict && _layers.ContainsKey(TreeLayer))
        {
            if (current.TryGetValue(LevelKey, out var foreign)) next[LevelKey] = foreign;
            else next.Remove(LevelKey);
        }
        SystemSettings.Default.Replace(next);

        if (xpTouched)
        {
            if (_progressionCaptured && !_progressionExternalConflict)
            {
                Progression.ExperienceMultiplier = SystemSettings.Default.ExperienceMultiplier;
                _appliedProgressionXpMult = Progression.ExperienceMultiplier;
            }
        }
        else
        {
            if (_progressionCaptured)
            {
                Progression.ExperienceMultiplier = _origProgressionXpMult;
                _progressionCaptured = false;
            }
            _progressionExternalConflict = false;
        }

        if (passivePtsTouched)
        {
            if (_passivePtsCaptured && !_passivePtsExternalConflict)
            {
                Progression.PassivePointsPerLevel = SystemSettings.Default.PassivePointsPerLevel;
                _appliedPassivePointsPerLevel = Progression.PassivePointsPerLevel;
            }
        }
        else
        {
            if (_passivePtsCaptured)
            {
                Progression.PassivePointsPerLevel = _origPassivePointsPerLevel;
                _passivePtsCaptured = false;
            }
            _passivePtsExternalConflict = false;
        }

        if (maxLevelTouched)
        {
            if (_maxLevelCaptured && !_maxLevelExternalConflict)
            {
                Progression.MaxLevel = SystemSettings.Default.MaxLevel;
                _appliedMaxLevel = Progression.MaxLevel;
            }
        }
        else
        {
            if (_maxLevelCaptured)
            {
                Progression.MaxLevel = _origMaxLevel;
                _maxLevelCaptured = false;
            }
            _maxLevelExternalConflict = false;
        }

        foreach (var key in _originals.Keys.Where(k => !touched.Contains(k)).ToArray()) _originals.Remove(key);

        _appliedAny = true;
    }

    void CaptureOriginalLocked(IReadOnlyDictionary<string, double> current, string key)
    {
        if (_originals.ContainsKey(key)) return;
        if (current.TryGetValue(key, out double val))
            _originals[key] = (true, val);
        else
            _originals[key] = (false, 0.0);
    }

    static double DefaultBaseForMultiplier(string key) => key.ToLowerInvariant() switch
    {
        "drop_campaign_map_chance_multiplier" => 0.18,
        _ => 1.0,
    };

    void RestoreAllLocked()
    {
        if (!_appliedAny) return;
        try
        {
            var next = new Dictionary<string, double>(SystemSettings.Default.Values, StringComparer.OrdinalIgnoreCase);
            foreach (var (k, orig) in _originals)
            {
                if (orig.Existed) next[k] = orig.Value;
                else next.Remove(k);
            }
            SystemSettings.Default.Replace(next);
            if (_progressionCaptured && !_progressionExternalConflict)
                Progression.ExperienceMultiplier = _origProgressionXpMult;
            if (_passivePtsCaptured && Progression.PassivePointsPerLevel == _appliedPassivePointsPerLevel)
                Progression.PassivePointsPerLevel = _origPassivePointsPerLevel;
            if (_maxLevelCaptured && !_maxLevelExternalConflict)
                Progression.MaxLevel = _origMaxLevel;
        }
        catch (Exception ex)
        {
            _log($"[system-settings] failed to restore SystemSettings: {ex.Message}");
        }
        finally
        {
            _appliedAny = false;
            _originals.Clear();
            _progressionCaptured = false;
            _passivePtsCaptured = false;
            _maxLevelCaptured = false;
            _progressionExternalConflict = false;
            _passivePtsExternalConflict = false;
            _maxLevelExternalConflict = false;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        // Stop the timer outside _lock so Dispose can never deadlock against a running tick.
        var timer = Interlocked.Exchange(ref _revisionTimer, null);
        timer?.Dispose();
        lock (_lock)
        {
            DetectExternalProgressionEditsLocked();
            _layers.Clear();
            RestoreAllLocked();
        }
    }
}
