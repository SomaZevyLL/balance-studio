using System.Collections.Immutable;
using System.Reflection;
using System.Text.Json;

namespace BalanceStudio;

public sealed record ResolvedShrineMixPair(
    ushort SourceBuffRow,
    ShrineCatalog.ShrineDefinition Source,
    ShrineCatalog.ShrineDefinition Bonus,
    int Seconds);

/// <summary>
/// V14-40 Shrine Combinations runtime engine.
/// Piggybacks strictly on the single existing <see cref="GameEvents.ShrineBuffGranted"/> handler in
/// <see cref="LeagueMechanicsEngine"/> (<c>LeagueRewards.cs</c>), never registers new ids into ShrineRegistry,
/// never retains stale <see cref="Type"/> references across module reloads, and rejects conflicts with v1.3 random extras.
/// </summary>
public sealed class ShrineMixEngine : IDisposable
{
    const string ShrinesNamespace = "GameServer.Modules.Shrines.";

    static readonly Dictionary<string, (string Ru, string En)> ShrineTitles = new(StringComparer.Ordinal)
    {
        ["Acceleration"] = ("Ускорение", "Acceleration"),
        ["Lightning"] = ("Молния", "Lightning"),
        ["Cold"] = ("Холод", "Freezing"),
        ["Criticals"] = ("Алмаз", "Diamond"),
        ["Brutal"] = ("Свирепость", "Brutal"),
        ["Regen"] = ("Восстановление", "Replenishing"),
        ["Massive"] = ("Исполин", "Massive"),
        ["Defence"] = ("Несокрушимость", "Impenetrable"),
        ["Resistance"] = ("Стихийное сопротивление", "Resistance"),
        ["GodMode"] = ("Божественность", "Divine"),
        ["Multi"] = ("Эхо", "Echoing"),
        ["Skeletons"] = ("Скелеты", "Skeletal"),
        ["Smoke"] = ("Пелена", "Shrouded"),
        ["Resonating"] = ("Резонанс", "Resonating"),
        ["Gloom"] = ("Мрак", "Gloom"),
    };

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly Func<IReadOnlyList<ShrineCatalog.ShrineDefinition>> _standardProvider;
    readonly Func<bool>? _moduleAvailableOverride;
    readonly object _gate = new();

    ImmutableDictionary<ushort, ResolvedShrineMixPair>? _activeByBuffRow;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    LeagueMechanicsEngine? _attachedLeagues;
    long _activationGen;
    int _disposed;

    public ShrineMixEngine(
        BalanceStudioState state,
        Action<string> log,
        Func<IReadOnlyList<ShrineCatalog.ShrineDefinition>>? standardProvider = null,
        Func<bool>? moduleAvailableOverride = null)
    {
        _state = state;
        _log = log;
        _standardProvider = standardProvider ?? (static () => ShrineCatalog.Standard);
        _moduleAvailableOverride = moduleAvailableOverride;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;
    public bool IsActive => Volatile.Read(ref _activeByBuffRow) is not null;

    public IDisposable Register(V14Engine v14Engine, LeagueMechanicsEngine? leaguesEngine = null)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(ShrineMixEngine));
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _v14Registration = reg;
            _attachedV14 = v14Engine;
            _attachedLeagues = leaguesEngine;
        }
        leaguesEngine?.AttachShrineMix(this);
        v14Engine.AttachShrineMix(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = ShrineMixConfig.SectionSlug,
        ParentTab = "leagues",
        PresetScope = "leagues",
        TargetKey = "v1440",
        TitleRu = "Сочетания святилищ",
        TitleEn = "Shrine combinations",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14ShrineMix",
        DefaultConfig = static () => ShrineMixConfig.DefaultJsonElement,
        Validate = ShrineMixConfig.Validate,
        IsActive = static el => ShrineMixConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap, ru: true),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildShrineMixMetaFromContext(ctx, snap, this),
        DescribeChange = el => ShrineMixConfig.TryParse(el, strict: false, out var c, out _, out _, out _)
            ? c.DescribeChange(ResolveDisplayTitle)
            : null,
        BuildRules = el => ShrineMixConfig.TryParse(el, strict: false, out var c, out _, out _, out _)
            ? c.BuildPublicRules(ResolveDisplayTitle)
            : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    public static string ResolveDisplayTitle(string shrineId, bool ru)
    {
        if (ShrineTitles.TryGetValue(shrineId, out var pair))
            return ru ? pair.Ru : pair.En;
        var found = ShrineCatalog.Standard.FirstOrDefault(s => string.Equals(s.Id, shrineId, StringComparison.Ordinal));
        if (found is not null && !string.IsNullOrWhiteSpace(found.Name))
        {
            string clean = found.Name.Trim();
            if (!ru && V14JsonStrict.HasCyrillic(clean)) return shrineId;
            return clean;
        }
        return shrineId;
    }

    public bool IsShrineModuleAvailable()
    {
        if (_moduleAvailableOverride is not null)
            return _moduleAvailableOverride();
        return TryResolveGrantMethod(out _, out _);
    }

    /// <summary>
    /// Resolves <c>GameServer.Modules.Shrines.ShrineManager.GrantRandomShrine</c> fresh against the latest
    /// loaded assembly so module hot-reload never holds a stale <see cref="Type"/>.
    /// </summary>
    internal static bool TryResolveGrantMethod(out MethodInfo? grantMethod, out Type? contextType)
    {
        grantMethod = null;
        contextType = null;
        var manager = AppDomain.CurrentDomain.GetAssemblies()
            .Reverse()
            .Select(static a => a.GetType(ShrinesNamespace + "ShrineManager", throwOnError: false))
            .FirstOrDefault(static t => t is not null);
        if (manager is null) return false;
        var ctx = manager.Assembly.GetType(ShrinesNamespace + "ShrineContext", throwOnError: false);
        if (ctx is null) return false;
        var method = manager.GetMethod(
            "GrantRandomShrine",
            [typeof(Player), typeof(IReadOnlyList<ShrineCatalog.ShrineDefinition>), typeof(int), ctx]);
        if (method is null) return false;
        grantMethod = method;
        contextType = ctx;
        return true;
    }

    IReadOnlyDictionary<string, ShrineCatalog.ShrineDefinition> BuildStandardLookup()
    {
        var dict = new Dictionary<string, ShrineCatalog.ShrineDefinition>(StringComparer.Ordinal);
        foreach (var s in _standardProvider())
        {
            if (s is null || s.Lesser || s.PvPOnly || string.IsNullOrWhiteSpace(s.Id))
                continue;
            dict.TryAdd(s.Id, s);
        }
        return dict;
    }

    public ResolvedShrineMixPair? FindPairByBuffRow(ushort buffRow)
    {
        var map = Volatile.Read(ref _activeByBuffRow);
        if (map is null) return null;
        return map.TryGetValue(buffRow, out var pair) ? pair : null;
    }

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(ShrineMixEngine));
        if (!ShrineMixConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid shrine combinations configuration.");

        if (!parsed.HasActiveEffect)
            return ImmutableDictionary<ushort, ResolvedShrineMixPair>.Empty;

        if (ShrineMixConfig.HasV13ShrineConflict(_state.Current.Leagues))
        {
            throw new InvalidOperationException(
                "Disable random extra shrine effects in League Mechanics before enabling shrine combinations.");
        }

        if (!IsShrineModuleAvailable())
            throw new V14StatusException(503, "unavailable", "Shrines module is not currently loaded.");

        var lookup = BuildStandardLookup();
        var builder = ImmutableDictionary.CreateBuilder<ushort, ResolvedShrineMixPair>();
        var seenBuffRows = new HashSet<ushort>();
        foreach (var pair in parsed.Pairs)
        {
            if (!lookup.TryGetValue(pair.Source, out var srcDef))
                throw new ArgumentException($"Shrine '{pair.Source}' is not an eligible standard shrine.");
            if (!lookup.TryGetValue(pair.Bonus, out var bonDef))
                throw new ArgumentException($"Shrine '{pair.Bonus}' is not an eligible standard shrine.");
            if (srcDef.BuffRow == bonDef.BuffRow)
                throw new ArgumentException("Main and extra shrine effects must map to different buffs.");
            if (!seenBuffRows.Add(srcDef.BuffRow))
                throw new ArgumentException("Duplicate main shrine buff configured.");

            builder[srcDef.BuffRow] = new ResolvedShrineMixPair(srcDef.BuffRow, srcDef, bonDef, pair.Seconds);
        }
        return builder.ToImmutable();
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(ShrineMixEngine));
        var map = prepared as ImmutableDictionary<ushort, ResolvedShrineMixPair>;
        bool active = map is { Count: > 0 };

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(ShrineMixEngine));
            if (active && ShrineMixConfig.HasV13ShrineConflict(_state.Current.Leagues))
            {
                throw new InvalidOperationException(
                    "Disable random extra shrine effects in League Mechanics before enabling shrine combinations.");
            }
            Volatile.Write(ref _activeByBuffRow, active ? map : null);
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
            Volatile.Write(ref _activeByBuffRow, null);
        }
    }

    public object BuildMeta(BalanceSnapshot snap, bool ru)
    {
        var seen = new HashSet<ushort>();
        var list = new List<object>();
        foreach (var s in _standardProvider())
        {
            if (s is null || s.Lesser || s.PvPOnly || !seen.Add(s.BuffRow))
                continue;
            list.Add(new
            {
                Id = s.Id,
                Title = ResolveDisplayTitle(s.Id, ru),
                Seconds = Math.Clamp(s.Duration > 0 ? s.Duration : 15, ShrineMixConfig.MinSeconds, ShrineMixConfig.MaxSeconds),
            });
        }
        return new
        {
            Effects = list,
            Available = IsShrineModuleAvailable(),
            ConflictV13 = ShrineMixConfig.HasV13ShrineConflict(snap.Leagues),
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
            Volatile.Write(ref _activeByBuffRow, null);
            v14Reg = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
            leaguesToDetach = _attachedLeagues;
            _attachedLeagues = null;
        }

        leaguesToDetach?.DetachShrineMix(this);
        v14ToDetach?.DetachShrineMix(this);
        try { v14Reg?.Dispose(); }
        catch (Exception ex) { _log($"[v14-shrines] dispose warning: {ex.Message}"); }
    }

    sealed class ActivationHandle(ShrineMixEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
