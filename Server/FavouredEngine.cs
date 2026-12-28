using System.Collections.Immutable;
using System.Text.Json;
using GameServer.Core;

namespace BalanceStudio;

public sealed record FavouredAreaOption(string Id, string Name, ushort Hash16);

/// <summary>
/// V14-37 Favoured Areas runtime engine.
/// Subscribes to <see cref="GameEvents.Drops"/> strictly when at least one verified regular Atlas map area
/// has a multiplier above 100%; removes the subscription completely on disable or dispose (zero hot-path overhead).
/// </summary>
public sealed class FavouredEngine : IDisposable
{
    readonly Action<string> _log;
    readonly Func<MapDevice?> _mapDeviceProvider;
    readonly Func<IReadOnlyList<FavouredAreaOption>>? _catalogOverride;
    readonly object _gate = new();

    ImmutableDictionary<string, int>? _activePercents;
    IDisposable? _dropSub;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    string _ownerId = "balance-studio";
    long _activationGen;
    int _cachedGameDataRev = -1;
    ImmutableArray<FavouredAreaOption> _catalog = ImmutableArray<FavouredAreaOption>.Empty;
    ImmutableDictionary<string, FavouredAreaOption> _catalogById =
        ImmutableDictionary<string, FavouredAreaOption>.Empty.WithComparers(StringComparer.Ordinal);
    int _disposed;

    public FavouredEngine(
        Action<string> log,
        Func<MapDevice?>? mapDeviceProvider = null,
        Func<IReadOnlyList<FavouredAreaOption>>? catalogOverride = null)
    {
        _log = log;
        _mapDeviceProvider = mapDeviceProvider ?? (static () => Program.Skills is null ? null : Game.MapDevices);
        _catalogOverride = catalogOverride;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;
    public bool IsActive => Volatile.Read(ref _activePercents) is not null;
    public bool HasDropSubscription => Volatile.Read(ref _dropSub) is not null;

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(FavouredEngine));
        _ownerId = v14Engine.OwnerId;
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachFavoured(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = FavouredConfig.SectionSlug,
        ParentTab = "loot",
        PresetScope = "loot",
        TargetKey = "v1437",
        TitleRu = "Избранные области",
        TitleEn = "Favoured areas",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Favoured",
        DefaultConfig = static () => FavouredConfig.DefaultJsonElement,
        Validate = FavouredConfig.Validate,
        IsActive = static el => FavouredConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildFavouredMetaFromContext(ctx, snap, this),
        DescribeChange = el => FavouredConfig.TryParse(el, strict: false, out var c, out _, out _, out _)
            ? c.DescribeChange(ResolveAreaDisplayName)
            : null,
        BuildRules = el => FavouredConfig.TryParse(el, strict: false, out var c, out _, out _, out _)
            ? c.BuildPublicRules(ResolveAreaDisplayName)
            : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    string? ResolveAreaDisplayName(string areaId)
    {
        EnsureCatalog();
        return _catalogById.TryGetValue(areaId, out var opt) ? opt.Name : null;
    }

    public ImmutableArray<FavouredAreaOption> GetCatalog()
    {
        EnsureCatalog();
        return _catalog;
    }

    public bool TryResolveArea(string areaId, out FavouredAreaOption option)
    {
        EnsureCatalog();
        return _catalogById.TryGetValue(areaId, out option!);
    }

    MapDevice? ReadMapDevices()
    {
        // Game may already have failed static initialization before the skill tables loaded.
        // Treat only that failure as unavailable. Empty catalogs are retried on the next read.
        try { return _mapDeviceProvider(); }
        catch (TypeInitializationException ex) when (ex.TypeName == typeof(Game).FullName)
        {
            return null;
        }
    }

    void EnsureCatalog()
    {
        int rev = GameData.Current.Revision;
        lock (_gate)
        {
            if (rev == _cachedGameDataRev && !_catalog.IsDefaultOrEmpty)
                return;

            var built = _catalogOverride is not null
                ? BuildVerifiedCatalog(_catalogOverride())
                : BuildCatalogFromClientTables(ReadMapDevices());

            var byId = ImmutableDictionary.CreateBuilder<string, FavouredAreaOption>(StringComparer.Ordinal);
            foreach (var item in built)
                byId[item.Id] = item;

            _catalog = built;
            _catalogById = byId.ToImmutable();
            _cachedGameDataRev = rev;
        }
    }

    static ImmutableArray<FavouredAreaOption> BuildVerifiedCatalog(IReadOnlyList<FavouredAreaOption> raw)
    {
        var seen = new Dictionary<string, ushort>(StringComparer.Ordinal);
        var ambiguous = new HashSet<string>(StringComparer.Ordinal);
        var rows = new List<FavouredAreaOption>(raw.Count);
        foreach (var item in raw)
        {
            if (string.IsNullOrWhiteSpace(item.Id) || item.Id.Length > FavouredConfig.MaxIdLength || item.Hash16 == 0)
                continue;
            if (seen.TryGetValue(item.Id, out ushort prevHash))
            {
                if (prevHash != item.Hash16) ambiguous.Add(item.Id);
                continue;
            }
            seen[item.Id] = item.Hash16;
            string name = string.IsNullOrWhiteSpace(item.Name) ? item.Id : item.Name.Trim();
            rows.Add(new FavouredAreaOption(item.Id, name, item.Hash16));
        }
        return rows
            .Where(r => !ambiguous.Contains(r.Id))
            .OrderBy(static r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static r => r.Id, StringComparer.Ordinal)
            .ToImmutableArray();
    }

    static ImmutableArray<FavouredAreaOption> BuildCatalogFromClientTables(MapDevice? devices)
    {
        if (devices is null || ClientTables.TableOrNull("WorldAreas") is not { } table)
            return ImmutableArray<FavouredAreaOption>.Empty;

        var byId = new Dictionary<string, (ushort Hash16, string Name, bool IsRegular)>(StringComparer.Ordinal);
        var ambiguous = new HashSet<string>(StringComparer.Ordinal);

        foreach (var row in table)
        {
            string id = (row.TextOrNull("Id") ?? "").Trim();
            if (id.Length is 0 or > FavouredConfig.MaxIdLength) continue;
            if (row.IntOrNull("HASH16") is not int rawHash || rawHash is <= 0 or > ushort.MaxValue)
                continue;
            ushort hash16 = (ushort)rawHash;
            bool isMapArea = row.BoolOrNull("IsMapArea") == true;
            bool isUnique = row.BoolOrNull("IsUniqueMapArea") == true;
            bool isRegular = isMapArea
                && !isUnique
                && devices.IsRandomLeagueMapArea(hash16)
                && devices.Atlas?.ByHash16(hash16) is not { RequiresSpecificItem: true };

            string name = (row.TextOrNull("Name") ?? "").Trim();
            if (name.Length == 0) name = id;

            if (byId.TryGetValue(id, out var existing))
            {
                if (existing.Hash16 != hash16 || existing.IsRegular != isRegular)
                    ambiguous.Add(id);
                continue;
            }
            byId[id] = (hash16, name, isRegular);
        }

        var builder = ImmutableArray.CreateBuilder<FavouredAreaOption>();
        foreach (var (id, info) in byId)
        {
            if (ambiguous.Contains(id) || !info.IsRegular) continue;
            builder.Add(new FavouredAreaOption(id, info.Name, info.Hash16));
        }

        return builder
            .OrderBy(static r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static r => r.Id, StringComparer.Ordinal)
            .ToImmutableArray();
    }

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(FavouredEngine));
        if (!FavouredConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid Favoured Areas configuration.");

        if (!parsed.HasActiveEffect)
            return ImmutableDictionary<string, int>.Empty.WithComparers(StringComparer.Ordinal);

        EnsureCatalog();
        if (_catalogById.IsEmpty)
            throw new V14StatusException(503, "unavailable", "World area catalog is not available.");

        var builder = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.Ordinal);
        foreach (var rule in parsed.Areas)
        {
            if (!_catalogById.ContainsKey(rule.Id))
                throw new ArgumentException($"Area '{rule.Id}' is not an eligible regular Atlas map area.");
            if (rule.Percent > FavouredConfig.MinPercent)
                builder[rule.Id] = rule.Percent;
        }
        return builder.ToImmutable();
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(FavouredEngine));
        var map = prepared as ImmutableDictionary<string, int>;
        bool active = map is { Count: > 0 };

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(FavouredEngine));
            _ownerId = string.IsNullOrWhiteSpace(ownerId) ? _ownerId : ownerId;
            Volatile.Write(ref _activePercents, active ? map : null);

            if (active && _dropSub is null)
            {
                _dropSub = GameEvents.Drops.Add(_ownerId, OnDrops);
            }
            else if (!active && _dropSub is not null)
            {
                var old = _dropSub;
                _dropSub = null;
                old.Dispose();
            }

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
            Volatile.Write(ref _activePercents, null);
            var old = _dropSub;
            _dropSub = null;
            old?.Dispose();
        }
    }

    void OnDrops(DropRoll roll)
    {
        var idx = Volatile.Read(ref _activePercents);
        if (idx is null || roll.Cancel || roll.Context is not { } ctx)
            return;

        var player = roll.Player;
        if (player is null || player.Closed) return;

        var devices = ReadMapDevices();
        if (devices is null) return;

        string? playerLeague = Program.LeagueFor(player)?.Id ?? player.Character?.League;
        ApplyToRoll(idx, roll, player.Layout?.Id, Game.MapRunOf(player), devices, playerLeague);
    }

    /// <summary>
    /// Applies favoured area map-key multiplier when the kill context, live layout, active Atlas map run,
    /// league, and regular-map eligibility all match strictly (ordinal). Zero allocations on miss or off.
    /// </summary>
    internal bool ApplyToRoll(
        DropRoll roll,
        string? layoutId,
        MapDevice.Run? run,
        MapDevice devices,
        string? playerLeague)
    {
        var idx = Volatile.Read(ref _activePercents);
        if (idx is null) return false;
        return ApplyToRoll(idx, roll, layoutId, run, devices, playerLeague);
    }

    internal static bool ApplyToRoll(
        ImmutableDictionary<string, int> activePercents,
        DropRoll roll,
        string? layoutId,
        MapDevice.Run? run,
        MapDevice devices,
        string? playerLeague)
    {
        if (activePercents.Count == 0 || roll.Cancel || roll.Context is not { } ctx)
            return false;
        if (string.IsNullOrEmpty(layoutId) || string.IsNullOrEmpty(ctx.AreaId))
            return false;
        if (string.IsNullOrEmpty(ctx.LeagueId) || string.IsNullOrEmpty(playerLeague))
            return false;
        if (!string.Equals(ctx.LeagueId, playerLeague, StringComparison.OrdinalIgnoreCase))
            return false;
        if (run is null || !run.Atlas || !run.Area.UsesAtlas || run.Area.IsUniqueMapArea)
            return false;
        if (!string.Equals(layoutId, ctx.AreaId, StringComparison.Ordinal)
            || !string.Equals(layoutId, run.Area.Id, StringComparison.Ordinal))
            return false;
        if (!devices.IsRandomLeagueMapArea(run.Area.Hash16))
            return false;
        if (devices.Atlas?.ByHash16(run.Area.Hash16) is { RequiresSpecificItem: true })
            return false;
        if (!activePercents.TryGetValue(layoutId, out int percent) || percent <= FavouredConfig.MinPercent)
            return false;

        double next = roll.MapRelated * (percent / 100d);
        if (!double.IsFinite(next)) return false;
        roll.MapRelated = next;
        return true;
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        _ = snap;
        EnsureCatalog();
        var areas = new object[_catalog.Length];
        for (int i = 0; i < _catalog.Length; i++)
        {
            var a = _catalog[i];
            areas[i] = new { Id = a.Id, Name = a.Name };
        }
        return new
        {
            Areas = areas,
            Mode = "source",
        };
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        IDisposable? dropSub;
        IDisposable? v14Reg;
        V14Engine? v14ToDetach;
        lock (_gate)
        {
            Interlocked.Increment(ref _activationGen);
            Volatile.Write(ref _activePercents, null);
            dropSub = _dropSub;
            _dropSub = null;
            v14Reg = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
        }

        v14ToDetach?.DetachFavoured(this);
        try { dropSub?.Dispose(); }
        catch (Exception ex) { _log($"[v14-favoured] drop dispose warning: {ex.Message}"); }
        try { v14Reg?.Dispose(); }
        catch (Exception ex) { _log($"[v14-favoured] registration dispose warning: {ex.Message}"); }
    }

    sealed class ActivationHandle(FavouredEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
