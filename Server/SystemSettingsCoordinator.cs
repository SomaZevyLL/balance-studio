using GameServer.Core.World;

namespace BalanceStudio;

/// <summary>
/// Coordinates all Balance Studio mutations to <see cref="SystemSettings.Default"/> across multiple engines
/// (e.g. "leagues" and "difficulty"/"campaign") so shared keys such as <c>monster_pack_density_multiplier</c>
/// and <c>monster_pack_size_multiplier</c> compose multiplicatively instead of overwriting each other.
/// Captures vanilla values lazily before first mutation and cleanly restores everything on clear or Dispose.
/// </summary>
public sealed class SystemSettingsCoordinator : IDisposable
{
    static readonly string[] LayerOrder = ["leagues", "difficulty", "campaign", "loot", "gamba_valdo"];

    sealed record LayerContribution(
        Dictionary<string, double> Overrides,
        Dictionary<string, double> Multipliers);

    readonly Action<string> _log;
    readonly object _lock = new();
    readonly Dictionary<string, (bool Existed, double Value)> _originals = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, LayerContribution> _layers = new(StringComparer.OrdinalIgnoreCase);
    bool _progressionCaptured;
    double _origProgressionXpMult = 1.0;
    bool _passivePtsCaptured;
    int _origPassivePointsPerLevel = 1;
    bool _maxLevelCaptured;
    int _origMaxLevel = Progression.MaxLevelCeiling;
    bool _appliedAny;
    int _disposed;

    public SystemSettingsCoordinator(Action<string> log)
    {
        _log = log;
    }

    /// <summary>
    /// Updates a named layer's SystemSettings contributions and immediately recomputes
    /// <see cref="SystemSettings.Default"/>. Passing empty/null dictionaries clears that layer.
    /// </summary>
    public void SetLayer(
        string layerId,
        IReadOnlyDictionary<string, double>? overrides = null,
        IReadOnlyDictionary<string, double>? multipliers = null)
    {
        if (string.IsNullOrWhiteSpace(layerId)) return;

        lock (_lock)
        {
            if (Volatile.Read(ref _disposed) != 0) return;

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

            if (ov.Count == 0 && mult.Count == 0)
                _layers.Remove(layerId);
            else
                _layers[layerId] = new LayerContribution(ov, mult);

            RecomputeLocked();
        }
    }

    public void ClearLayer(string layerId)
    {
        if (string.IsNullOrWhiteSpace(layerId)) return;
        lock (_lock)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            if (_layers.Remove(layerId))
                RecomputeLocked();
        }
    }

    void RecomputeLocked()
    {
        if (_layers.Count == 0)
        {
            if (_appliedAny)
                RestoreAllLocked();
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
        if (xpTouched && !_progressionCaptured)
        {
            _origProgressionXpMult = Progression.ExperienceMultiplier;
            _progressionCaptured = true;
        }
        if (passivePtsTouched && !_passivePtsCaptured)
        {
            _origPassivePointsPerLevel = Progression.PassivePointsPerLevel;
            _passivePtsCaptured = true;
        }
        if (maxLevelTouched && !_maxLevelCaptured)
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
        var orderedKeys = new List<string>(_layers.Count);
        foreach (var known in LayerOrder)
            if (_layers.ContainsKey(known)) orderedKeys.Add(known);
        foreach (var k in _layers.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            if (!orderedKeys.Contains(k, StringComparer.OrdinalIgnoreCase)) orderedKeys.Add(k);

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
        foreach (string key in touched)
        {
            if (key.StartsWith("drop_multiplier_", StringComparison.OrdinalIgnoreCase) && next.TryGetValue(key, out double dm))
                next[key] = Math.Clamp(dm, 0.0, 100.0);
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

        SystemSettings.Default.Replace(next);
        if (xpTouched) Progression.ExperienceMultiplier = SystemSettings.Default.ExperienceMultiplier;
        else if (_progressionCaptured)
        {
            Progression.ExperienceMultiplier = _origProgressionXpMult;
            _progressionCaptured = false;
        }
        if (passivePtsTouched) Progression.PassivePointsPerLevel = SystemSettings.Default.PassivePointsPerLevel;
        else if (_passivePtsCaptured)
        {
            Progression.PassivePointsPerLevel = _origPassivePointsPerLevel;
            _passivePtsCaptured = false;
        }
        if (maxLevelTouched) Progression.MaxLevel = SystemSettings.Default.MaxLevel;
        else if (_maxLevelCaptured)
        {
            Progression.MaxLevel = _origMaxLevel;
            _maxLevelCaptured = false;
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
            if (_progressionCaptured)
                Progression.ExperienceMultiplier = _origProgressionXpMult;
            if (_passivePtsCaptured)
                Progression.PassivePointsPerLevel = _origPassivePointsPerLevel;
            if (_maxLevelCaptured)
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
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        lock (_lock)
        {
            _layers.Clear();
            RestoreAllLocked();
        }
    }
}
