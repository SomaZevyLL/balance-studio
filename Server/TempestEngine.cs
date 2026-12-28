using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-19 Map Tempests runtime engine.
/// Integrates strictly into the single v1.3 map composition branch of <see cref="LeagueMechanicsEngine"/>
/// (Atlas maps add weights once in <c>OnMapAtlas</c>; non-Atlas maps only when <c>ApplyToNonAtlasMaps</c> is enabled),
/// rejects <c>CustomMapStats</c> collisions with 409 Conflict, and executes with zero allocations when disabled.
/// </summary>
public sealed class TempestEngine : IDisposable
{
    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly object _gate = new();

    TempestConfig? _activeConfig;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    LeagueMechanicsEngine? _attachedLeagues;
    long _activationGen;
    int _disposed;

    public TempestEngine(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Zero-allocation hot-path snapshot of active Tempest settings (null when off or disposed).</summary>
    public TempestConfig? ActiveConfig => Volatile.Read(ref _activeConfig);

    public bool IsActive => Volatile.Read(ref _activeConfig) is not null;

    public IDisposable Register(V14Engine v14Engine, LeagueMechanicsEngine? leaguesEngine = null)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(TempestEngine));
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _v14Registration = reg;
            _attachedV14 = v14Engine;
            _attachedLeagues = leaguesEngine;
        }
        leaguesEngine?.AttachTempest(this);
        v14Engine.AttachTempest(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = TempestConfig.SectionSlug,
        ParentTab = "leagues",
        PresetScope = "leagues",
        TargetKey = "v1419",
        TitleRu = "Бури",
        TitleEn = "Tempests",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Tempest",
        DefaultConfig = static () => TempestConfig.DefaultJsonElement,
        Validate = TempestConfig.Validate,
        IsActive = static el => TempestConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildTempestMetaFromContext(ctx, snap, this),
        DescribeChange = static el => TempestConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => TempestConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(TempestEngine));
        if (!TempestConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid Tempest configuration.");

        if (parsed.TryFindCustomMapStatConflict(_state.Current.Leagues, out uint conflictStat))
        {
            throw new InvalidOperationException(
                $"Tempest stat #{conflictStat} conflicts with an active CustomMapStats entry in League Mechanics.");
        }

        return parsed;
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(TempestEngine));
        var cfg = prepared as TempestConfig ?? TempestConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(TempestEngine));

            if (cfg.TryFindCustomMapStatConflict(_state.Current.Leagues, out uint conflictStat))
            {
                throw new InvalidOperationException(
                    $"Tempest stat #{conflictStat} conflicts with an active CustomMapStats entry in League Mechanics.");
            }

            Volatile.Write(ref _activeConfig, cfg.HasActiveEffect ? cfg : null);
            long gen = Interlocked.Increment(ref _activationGen);
            return new ActivationHandle(this, gen);
        }
    }

    void DeactivateIfGeneration(long gen)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _activationGen) != gen)
                return;
            Volatile.Write(ref _activeConfig, null);
        }
    }

    /// <summary>
    /// Adds active Tempest stat weights to <paramref name="target"/> exactly once per call.
    /// Zero allocations when <paramref name="cfg"/> is null or inactive.
    /// </summary>
    public static bool ApplyConfigToStats(
        TempestConfig? cfg,
        Dictionary<uint, int> target,
        LeagueMechanicsConfig? leaguesCfg = null)
    {
        if (cfg is null || !cfg.HasActiveEffect)
            return false;

        bool customActive = leaguesCfg is { Enabled: true, CustomMapStats.Count: > 0 };

        static bool HasCustomCollision(LeagueMechanicsConfig? leagues, uint statId)
        {
            if (leagues is not { Enabled: true, CustomMapStats: { Count: > 0 } list }) return false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].StatId == statId && list[i].Value != 0)
                    return true;
            }
            return false;
        }

        static void AddClamped(Dictionary<uint, int> dict, uint id, int delta)
        {
            if (delta == 0) return;
            dict[id] = (int)Math.Clamp((long)dict.GetValueOrDefault(id) + delta, int.MinValue, int.MaxValue);
        }

        if (cfg.Radiant)
        {
            if (customActive && HasCustomCollision(leaguesCfg, TempestConfig.RadiantStatId))
                return false;
            AddClamped(target, TempestConfig.RadiantStatId, 1);
            return true;
        }

        bool addedAny = false;
        for (int i = 0; i < TempestConfig.Rows.Count; i++)
        {
            var spec = TempestConfig.Rows[i];
            if (!cfg.Weights.TryGetValue(spec.Key, out int weight) || weight <= 0)
                continue;
            if (customActive && HasCustomCollision(leaguesCfg, spec.StatId))
                continue;
            AddClamped(target, spec.StatId, weight);
            addedAny = true;
        }
        return addedAny;
    }

    /// <summary>Checks whether a candidate <see cref="LeagueMechanicsConfig"/> collides with the currently active Tempest.</summary>
    public bool ConflictsWith(LeagueMechanicsConfig? candidateLeagues, out uint conflictingStatId)
    {
        var active = Volatile.Read(ref _activeConfig);
        if (active is null)
        {
            conflictingStatId = 0;
            return false;
        }
        return active.TryFindCustomMapStatConflict(candidateLeagues, out conflictingStatId);
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        var cfg = TempestConfig.ReadFromV14(snap.EffectiveV14);
        var leagues = snap.Leagues;
        var rows = new object[TempestConfig.Rows.Count];
        for (int i = 0; i < TempestConfig.Rows.Count; i++)
        {
            var spec = TempestConfig.Rows[i];
            int val = cfg.Weights.TryGetValue(spec.Key, out int w) ? w : 0;
            bool customConflict = leagues is { Enabled: true, CustomMapStats.Count: > 0 }
                && leagues.CustomMapStats.Any(x => x.StatId == spec.StatId && x.Value != 0);
            rows[i] = new
            {
                Key = spec.Key,
                Value = val,
                LabelRu = spec.LabelRu,
                LabelEn = spec.LabelEn,
                Min = TempestConfig.MinWeight,
                Max = TempestConfig.MaxWeight,
                Conflict = customConflict,
            };
        }

        bool radiantConflict = leagues is { Enabled: true, CustomMapStats.Count: > 0 }
            && leagues.CustomMapStats.Any(x => x.StatId == TempestConfig.RadiantStatId && x.Value != 0);

        return new
        {
            Rows = rows,
            Precedence = "radiant",
            RadiantConflict = radiantConflict,
            ApplyToNonAtlasMaps = leagues?.ApplyToNonAtlasMaps ?? false,
        };
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        IDisposable? v14Reg;
        V14Engine? v14ToDetach;
        LeagueMechanicsEngine? leaguesToDetach;
        lock (_gate)
        {
            Interlocked.Increment(ref _activationGen);
            Volatile.Write(ref _activeConfig, null);
            v14Reg = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
            leaguesToDetach = _attachedLeagues;
            _attachedLeagues = null;
        }

        leaguesToDetach?.DetachTempest(this);
        v14ToDetach?.DetachTempest(this);
        try { v14Reg?.Dispose(); }
        catch (Exception ex) { _log($"[v14-tempest] dispose warning: {ex.Message}"); }
    }

    sealed class ActivationHandle(TempestEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
