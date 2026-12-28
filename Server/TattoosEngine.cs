using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record TattooCatalogRow(
    string Id,
    string Name,
    string Kind,
    bool Available,
    string? ReasonRu,
    string? ReasonEn,
    string? ClassRu,
    string? ClassEn,
    int SortOrder);

public sealed record VerifiedAtlasArea(
    string Id,
    string Name,
    ushort Hash16,
    bool UsesAtlas);

/// <summary>
/// V14-28 Restored tattoos runtime engine:
/// - Indexes eligible non-Runegraft <c>DropDisabled</c> (40) and verified <c>Forbidden</c> (7) tattoos,
///   filtering <c>!ItemDrops.IsRetired(id)</c>, <c>Program.Items.ById(id)?.Supported == true</c>,
///   enabled <c>GameDataCatalog.TattooEffects</c> (for disabled) and non-empty <c>ForbiddenTattoo.Pool</c> (for forbidden);
/// - Indexes ordinary Atlas <c>WorldAreas</c> per revision using <c>MapDevice.IsRandomLeagueMapArea</c> and <c>UsesAtlas</c>,
///   excluding acts, unique maps, recipe destinations, and any case-insensitive collision with tags or other areas;
/// - Scopes allowed leagues strictly to active online players' <c>Program.LeagueFor(player).Id</c> (enabling is blocked when empty,
///   disabling is always allowed);
/// - Registers positive weights via <see cref="DropPoolOverlays.RegisterRange"/> with atomic replace/rollback,
///   strips stale entries immediately on <c>GameData.Validating</c> revision changes before re-verifying,
///   and maintains a zero-allocation / zero-subscription disabled hot path with idempotent <see cref="Dispose"/>.
/// </summary>
public sealed class TattoosEngine : IDisposable
{
    static readonly HashSet<string> ExcludedGuardianAreaIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "MapWorldsMinotaur",
        "MapWorldsChimera",
        "MapWorldsPhoenix",
        "MapWorldsHydra",
    };

    readonly Action<string> _log;
    readonly object _gate = new();
    readonly object _indexLock = new();

    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    IDisposable? _overlayHandle;
    IDisposable? _validatingHandle;
    IDisposable? _oneShotDropsHandle;
    string _ownerId = "balance-studio";
    TattoosConfig _lastCommittedConfig = TattoosConfig.Default;
    DropPoolEntry[] _lastCommittedEntries = [];
    long _activationGen;
    int _activeFlag;
    int _needsRevalidation;
    int _revalidationTargetRev;
    int _disposed;

    CachedIndex? _cachedIndex;

    internal Func<IReadOnlyList<string>>? ActiveLeaguesProvider { get; set; }
    internal Func<MapDevice?>? MapDevicesProvider { get; set; }
    internal IReadOnlyCollection<string>? ExtraCollisionTags { get; set; }
    internal Func<string, IEnumerable<DropPoolEntry>, IDisposable>? RegisterRangeHook { get; set; }
    internal Action? BeforeRegisterHook { get; set; }

    public TattoosEngine(Action<string> log)
    {
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Zero-allocation hot-path status check when disabled.</summary>
    public bool HasActiveOverrides => Volatile.Read(ref _activeFlag) != 0;

    internal int ActiveOverlayCount
    {
        get
        {
            lock (_gate)
                return _overlayHandle is not null ? _lastCommittedEntries.Length : 0;
        }
    }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(TattoosEngine));
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _ownerId = v14Engine.OwnerId;
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachTattoos(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = TattoosConfig.SectionSlug,
        ParentTab = "idols",
        PresetScope = "idols",
        TargetKey = "v1428",
        TitleRu = "Возвращённые татуировки",
        TitleEn = "Restored tattoos",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Tattoos",
        DefaultConfig = static () => TattoosConfig.DefaultJsonElement,
        Validate = ValidateSection,
        IsActive = static el => TattoosConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap, ru: true),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildTattoosMetaFromContext(ctx, snap, this),
        DescribeChange = static el => TattoosConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => TattoosConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    public V14ValidationResult ValidateSection(JsonElement raw, bool strict)
    {
        if (!TattoosConfig.TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid restored tattoos configuration.");

        if (!strict)
            return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);

        var idx = GetIndex();
        if (!cfg.Enabled)
        {
            // Disabling is always allowed even when active player leagues are empty.
            // Still reject unknown tattoo identifiers when the catalog is loaded.
            if (idx.CatalogLoaded && cfg.Weights.Count > 0)
            {
                foreach (string id in cfg.Weights.Keys)
                {
                    if (!idx.TattoosById.ContainsKey(id))
                        return V14ValidationResult.Fail(422, "range", $"Unknown or ineligible tattoo identifier '{id}'.");
                }
            }
            return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), isActive: false);
        }

        var resolution = ResolveActiveEntries(cfg, idx);
        if (!resolution.Ok)
            return V14ValidationResult.Fail(resolution.ErrorStatus, resolution.ErrorCode ?? "range", resolution.ErrorMessage ?? "Cannot enable restored tattoos.");

        var canonical = cfg with
        {
            Leagues = resolution.CanonicalLeagues,
            AreaIds = resolution.CanonicalAreas,
        };
        return V14ValidationResult.Success(canonical.ToCanonicalJsonElement(), canonical.HasActiveEffect);
    }

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(TattoosEngine));
        if (!TattoosConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid restored tattoos configuration.");

        if (!parsed.HasActiveEffect)
            return new PreparedActivation(parsed, []);

        var idx = GetIndex();
        var resolution = ResolveActiveEntries(parsed, idx);
        if (!resolution.Ok)
        {
            if (resolution.ErrorStatus == 409)
                throw new InvalidOperationException(resolution.ErrorMessage ?? "Area filter collision detected.");
            throw new ArgumentException(resolution.ErrorMessage ?? "Cannot activate restored tattoos.");
        }

        var canonical = parsed with
        {
            Leagues = resolution.CanonicalLeagues,
            AreaIds = resolution.CanonicalAreas,
        };
        return new PreparedActivation(canonical, resolution.Entries);
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(TattoosEngine));
        var plan = prepared as PreparedActivation ?? new PreparedActivation(TattoosConfig.Default, []);

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(TattoosEngine));
            _ownerId = string.IsNullOrWhiteSpace(ownerId) ? _ownerId : ownerId;

            var prevEntries = _lastCommittedEntries;
            var prevConfig = _lastCommittedConfig;
            bool prevActive = _activeFlag != 0;

            // Remove old registration strictly BEFORE registering the new one.
            DisposeOverlayHandleLocked();
            DisposeOneShotDropsLocked();
            Volatile.Write(ref _needsRevalidation, 0);

            var register = RegisterRangeHook ?? DropPoolOverlays.RegisterRange;
            try
            {
                BeforeRegisterHook?.Invoke();
                if (plan.Entries.Length > 0)
                    _overlayHandle = register(_ownerId, plan.Entries);
            }
            catch
            {
                // Restore previous overlay list on registration failure before propagating error.
                if (prevEntries.Length > 0)
                {
                    try { _overlayHandle = register(_ownerId, prevEntries); }
                    catch (Exception rbEx) { _log($"[v14-tattoos] rollback restore failed: {rbEx.Message}"); }
                }
                _lastCommittedConfig = prevConfig;
                _lastCommittedEntries = prevEntries;
                Volatile.Write(ref _activeFlag, prevActive ? 1 : 0);
                throw;
            }

            _lastCommittedConfig = plan.Config;
            _lastCommittedEntries = plan.Entries;
            bool nowActive = plan.Entries.Length > 0;
            Volatile.Write(ref _activeFlag, nowActive ? 1 : 0);

            if (nowActive)
                EnsureValidatingSubscriptionLocked();
            else
                DisposeValidatingHandleLocked();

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
            DisposeOverlayHandleLocked();
            DisposeValidatingHandleLocked();
            DisposeOneShotDropsLocked();
            Volatile.Write(ref _needsRevalidation, 0);
            _lastCommittedConfig = TattoosConfig.Default;
            _lastCommittedEntries = [];
            Volatile.Write(ref _activeFlag, 0);
        }
    }

    void EnsureValidatingSubscriptionLocked()
    {
        if (_validatingHandle is not null || IsDisposed) return;
        _validatingHandle = GameData.Validating.Add(_ownerId, OnGameDataValidating);
    }

    void OnGameDataValidating(GameData.Snapshot nextSnapshot)
    {
        if (IsDisposed) return;
        lock (_gate)
        {
            if (IsDisposed || _lastCommittedEntries.Length == 0) return;
            // Strip stale DropPoolOverlays immediately before new revision data goes live.
            DisposeOverlayHandleLocked();
            Volatile.Write(ref _activeFlag, 0);
            Volatile.Write(ref _revalidationTargetRev, nextSnapshot.Revision);
            Volatile.Write(ref _needsRevalidation, 1);
            if (_oneShotDropsHandle is null)
                _oneShotDropsHandle = GameEvents.Drops.Add(_ownerId, OnOneShotDropsRevalidate);
        }
    }

    void OnOneShotDropsRevalidate(DropRoll _)
    {
        if (Volatile.Read(ref _needsRevalidation) == 0 || IsDisposed)
            return;
        if (GameData.Current.Revision < Volatile.Read(ref _revalidationTargetRev))
            return;
        RevalidateForCurrentRevision();
    }

    /// <summary>
    /// Strips any existing registration, rebuilds the revision index, re-verifies all eligibility/collision rules,
    /// and re-registers entries only if the filter remains guaranteed accurate on the current revision.
    /// </summary>
    public bool RevalidateForCurrentRevision()
    {
        if (IsDisposed) return false;
        lock (_gate)
        {
            if (IsDisposed) return false;
            DisposeOverlayHandleLocked();
            DisposeOneShotDropsLocked();
            Volatile.Write(ref _needsRevalidation, 0);

            if (!_lastCommittedConfig.HasActiveEffect)
            {
                _lastCommittedEntries = [];
                Volatile.Write(ref _activeFlag, 0);
                DisposeValidatingHandleLocked();
                return true;
            }

            InvalidateIndex();
            var idx = GetIndex();
            var res = ResolveActiveEntries(_lastCommittedConfig, idx);
            if (!res.Ok || res.Entries.Length == 0)
            {
                _lastCommittedEntries = [];
                Volatile.Write(ref _activeFlag, 0);
                if (!res.Ok)
                    _log($"[v14-tattoos] revision revalidation kept overlays off: {res.ErrorMessage}");
                return false;
            }

            try
            {
                var register = RegisterRangeHook ?? DropPoolOverlays.RegisterRange;
                _overlayHandle = register(_ownerId, res.Entries);
                _lastCommittedEntries = res.Entries;
                Volatile.Write(ref _activeFlag, 1);
                EnsureValidatingSubscriptionLocked();
                return true;
            }
            catch (Exception ex)
            {
                _lastCommittedEntries = [];
                Volatile.Write(ref _activeFlag, 0);
                _log($"[v14-tattoos] revision re-registration failed: {ex.Message}");
                return false;
            }
        }
    }

    public IReadOnlyList<string> GetActiveLeagueIds()
    {
        if (ActiveLeaguesProvider is { } custom)
            return NormalizeLeagueList(custom());

        var players = CollectOnlinePlayers();
        if (players.Count == 0)
            return [];

        var names = new List<string>(players.Count);
        foreach (var player in players)
        {
            if (player is null || player.Closed || player.LeavingArea) continue;
            try
            {
                string? leagueId = Program.LeagueFor(player)?.Id;
                if (!string.IsNullOrWhiteSpace(leagueId))
                    names.Add(leagueId.Trim());
            }
            catch { }
        }
        return NormalizeLeagueList(names);
    }

    static IReadOnlyList<string> NormalizeLeagueList(IEnumerable<string>? source)
    {
        if (source is null) return [];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<string>();
        foreach (string raw in source)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string clean = raw.Trim();
            if (clean.Length > TattoosConfig.MaxLeagueIdLength) continue;
            if (seen.Add(clean))
                list.Add(clean);
        }
        list.Sort(StringComparer.Ordinal);
        return list;
    }

    static List<Player> CollectOnlinePlayers()
    {
        var result = new List<Player>();
        var seen = new HashSet<Player>(ReferenceEqualityComparer.Instance);
        try
        {
            foreach (var p in StashAdminService.GetOnlinePlayers())
            {
                if (p is not null && seen.Add(p))
                    result.Add(p);
            }
        }
        catch { }

        try
        {
            foreach (var p in Program.InGame.Keys)
            {
                if (p is not null && seen.Add(p))
                    result.Add(p);
            }
        }
        catch { }
        return result;
    }

    internal IReadOnlyList<TattooCatalogRow> GetCatalogRows() => GetIndex().Rows;

    internal IReadOnlyList<VerifiedAtlasArea> GetVerifiedAreas() => GetIndex().VerifiedAreas;

    internal bool HasAreaCollision(string areaId, out string? reason)
    {
        var idx = GetIndex();
        return CheckAreaCollision(areaId, idx, out reason);
    }

    public object BuildMeta(BalanceSnapshot snap, bool ru)
    {
        if (Volatile.Read(ref _needsRevalidation) != 0
            && GameData.Current.Revision >= Volatile.Read(ref _revalidationTargetRev))
        {
            RevalidateForCurrentRevision();
        }

        var cfg = TattoosConfig.ReadFromV14(snap.EffectiveV14);
        var idx = GetIndex();
        var activeLeagues = GetActiveLeagueIds();

        var rows = new object[idx.Rows.Length];
        for (int i = 0; i < idx.Rows.Length; i++)
        {
            var row = idx.Rows[i];
            double w = cfg.Weights.TryGetValue(row.Id, out double configured) ? configured : 0.0;
            rows[i] = new
            {
                Id = row.Id,
                Name = row.Name,
                Kind = row.Kind,
                Available = row.Available,
                Weight = w,
                Reason = row.Available ? null : (ru ? row.ReasonRu : row.ReasonEn),
                ClassRu = row.ClassRu,
                ClassEn = row.ClassEn,
            };
        }

        var areas = new object[idx.VerifiedAreas.Length];
        for (int i = 0; i < idx.VerifiedAreas.Length; i++)
        {
            var a = idx.VerifiedAreas[i];
            areas[i] = new { Id = a.Id, Name = a.Name };
        }

        bool canEnable = idx.CatalogLoaded && idx.AreasLoaded && activeLeagues.Count > 0 && idx.VerifiedAreas.Length > 0;
        string? blockedRu = null;
        string? blockedEn = null;
        if (!idx.CatalogLoaded || !idx.AreasLoaded)
        {
            blockedRu = "Каталоги татуировок или областей карт ещё не загружены.";
            blockedEn = "Tattoo or map area catalogs are not loaded yet.";
        }
        else if (activeLeagues.Count == 0)
        {
            blockedRu = "Нет активных игроков в лигах: включение недоступно, отключение разрешено.";
            blockedEn = "No active players in any league: enabling is unavailable, turning off is allowed.";
        }
        else if (idx.VerifiedAreas.Length == 0)
        {
            blockedRu = "Не найдено ни одной проверенной обычной области Атласа без коллизий.";
            blockedEn = "No verified collision-free ordinary Atlas map areas were found.";
        }

        return new
        {
            Rows = rows,
            Leagues = activeLeagues,
            Areas = areas,
            CanEnable = canEnable,
            EnableBlockedReason = ru ? blockedRu : blockedEn,
            EnableBlockedReasonRu = blockedRu,
            EnableBlockedReasonEn = blockedEn,
            CatalogLoaded = idx.CatalogLoaded,
            AreasLoaded = idx.AreasLoaded,
            MinLevelMin = TattoosConfig.MinLevelMin,
            MinLevelMax = TattoosConfig.MinLevelMax,
            DefaultMinLevel = TattoosConfig.DefaultMinLevel,
            MaxLeagues = TattoosConfig.MaxLeagues,
            MaxWeights = TattoosConfig.MaxWeights,
            WeightMin = TattoosConfig.MinWeight,
            WeightMax = TattoosConfig.MaxWeight,
            WeightStep = TattoosConfig.WeightStep,
        };
    }

    ResolutionResult ResolveActiveEntries(TattoosConfig cfg, CachedIndex idx)
    {
        if (!idx.CatalogLoaded || !idx.AreasLoaded)
            return ResolutionResult.Fail(503, "unavailable", "Tattoo or Atlas area catalogs are currently unavailable.");

        var activeLeagues = GetActiveLeagueIds();
        if (activeLeagues.Count == 0)
            return ResolutionResult.Fail(503, "unavailable", "No active leagues from online players are available; enabling is unavailable.");

        var activeLeagueLookup = new Dictionary<string, string>(activeLeagues.Count, StringComparer.OrdinalIgnoreCase);
        foreach (string lg in activeLeagues)
            activeLeagueLookup[lg] = lg;

        var canonicalLeagues = new List<string>(cfg.Leagues.Length);
        foreach (string requestedLeague in cfg.Leagues)
        {
            if (!activeLeagueLookup.TryGetValue(requestedLeague, out string? exactLeague))
                return ResolutionResult.Fail(422, "range", $"League '{requestedLeague}' is not among active server leagues.");
            canonicalLeagues.Add(exactLeague);
        }
        canonicalLeagues.Sort(StringComparer.Ordinal);

        var canonicalAreas = new List<string>(cfg.AreaIds.Length);
        var selectedAreaSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string requestedArea in cfg.AreaIds)
        {
            if (CheckAreaCollision(requestedArea, idx, out string? collisionReason))
                return ResolutionResult.Fail(409, "conflict", collisionReason ?? $"Area '{requestedArea}' collides with an area tag or another area.");
            if (!idx.VerifiedAreasById.TryGetValue(requestedArea, out var verified))
                return ResolutionResult.Fail(422, "range", $"Area '{requestedArea}' is not a verified ordinary Atlas map area.");
            canonicalAreas.Add(verified.Id);
            selectedAreaSet.Add(verified.Id);
        }
        canonicalAreas.Sort(StringComparer.Ordinal);

        if (canonicalLeagues.Count == 0 || canonicalAreas.Count == 0)
            return ResolutionResult.Fail(422, "range", "Both active leagues and verified Atlas areas are required when enabled.");

        // Validate every configured weight entry against the catalog and retired list.
        var entries = new List<DropPoolEntry>(cfg.Weights.Count);
        string[] leagueArr = [.. canonicalLeagues];
        string[] areaArr = [.. canonicalAreas];

        foreach (var (id, weight) in cfg.Weights.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            if (weight <= 0.0) continue;
            if (!idx.TattoosById.TryGetValue(id, out var row))
                return ResolutionResult.Fail(422, "range", $"Unknown or ineligible tattoo identifier '{id}'.");
            if (ItemDrops.IsRetired(row.Id))
                return ResolutionResult.Fail(422, "range", $"Tattoo '{row.Name}' is retired and cannot be enabled.");
            if (!row.Available)
                return ResolutionResult.Fail(422, "range", row.ReasonEn ?? $"Tattoo '{row.Name}' has no active server effect.");

            var entry = new DropPoolEntry(DropPoolCategory.Currency, row.Id, weight)
            {
                Leagues = leagueArr,
                MinAreaLevel = cfg.MinLevel,
                Sources = DropSourceMask.MonsterKill,
                AreaTags = areaArr,
                StackSize = 1,
            };
            entries.Add(entry);
        }

        // Control context filter verification: guarantee precision before allowing DropPoolOverlays registration.
        if (entries.Count > 0 && !VerifyFilterPrecision(entries[0], canonicalLeagues, canonicalAreas, selectedAreaSet, cfg.MinLevel, idx, out string? precisionReason))
            return ResolutionResult.Fail(409, "conflict", precisionReason ?? "Drop filter precision could not be guaranteed.");

        return new ResolutionResult(true, 200, null, null, [.. canonicalLeagues], [.. canonicalAreas], [.. entries]);
    }

    static bool VerifyFilterPrecision(
        DropPoolEntry sample,
        IReadOnlyList<string> leagues,
        IReadOnlyList<string> areaIds,
        HashSet<string> selectedAreaSet,
        int minLevel,
        CachedIndex idx,
        out string? reason)
    {
        string sampleLeague = leagues[0];
        string sampleArea = areaIds[0];

        // 1. Selected Atlas area + selected league + MonsterKill at minLevel MUST match.
        var validCtx = DropContext.MonsterKill(MonsterRarity.Normal, areaId: sampleArea, leagueId: sampleLeague);
        idx.WorldAreaTagsById.TryGetValue(sampleArea, out var sampleTags);
        if (!sample.Matches(minLevel, validCtx, sampleTags))
        {
            reason = $"Control drop context did not match selected area '{sampleArea}' in league '{sampleLeague}'.";
            return false;
        }

        // 2. Empty context, foreign league, Container source, and below minLevel MUST NOT match.
        if (sample.Matches(minLevel, default, null))
        {
            reason = "Drop filter matched an empty drop context.";
            return false;
        }

        const string foreignLeague = "__v14_foreign_league_guard__";
        var foreignCtx = DropContext.MonsterKill(MonsterRarity.Normal, areaId: sampleArea, leagueId: foreignLeague);
        if (sample.Matches(minLevel, foreignCtx, sampleTags))
        {
            reason = "Drop filter matched an external league.";
            return false;
        }

        var containerCtx = DropContext.Container(areaId: sampleArea, leagueId: sampleLeague);
        if (sample.Matches(minLevel, containerCtx, sampleTags))
        {
            reason = "Drop filter matched a non-MonsterKill source.";
            return false;
        }

        if (minLevel > 1 && sample.Matches(minLevel - 1, validCtx, sampleTags))
        {
            reason = "Drop filter matched below minimum area level.";
            return false;
        }

        // 3. Exhaustive cross-check across ALL WorldAreas rows: no unselected area (act, unique map, recipe, other map)
        //    may accidentally match via AreaId or resolved WorldAreaTags.
        foreach (var other in idx.AllAreas)
        {
            if (selectedAreaSet.Contains(other.Id))
                continue;
            var otherCtx = DropContext.MonsterKill(MonsterRarity.Normal, areaId: other.Id, leagueId: sampleLeague);
            idx.WorldAreaTagsById.TryGetValue(other.Id, out var otherTags);
            if (sample.Matches(minLevel, otherCtx, otherTags))
            {
                reason = $"Selected area filter collides with unselected area '{other.Id}'.";
                return false;
            }
        }

        reason = null;
        return true;
    }

    static bool CheckAreaCollision(string areaId, CachedIndex idx, out string? reason)
    {
        if (string.IsNullOrWhiteSpace(areaId))
        {
            reason = "Area identifier must not be empty.";
            return true;
        }
        if (idx.AllTagIds.Contains(areaId))
        {
            reason = $"Area identifier '{areaId}' collides (case-insensitive) with a WorldAreas tag.";
            return true;
        }
        if (idx.AreaIdCounts.TryGetValue(areaId, out int count) && count > 1)
        {
            reason = $"Area identifier '{areaId}' collides (case-insensitive) with another WorldAreas entry.";
            return true;
        }
        reason = null;
        return false;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static MapDevice? TryGetGameMapDevices()
    {
        // Guard against triggering Game..cctor() before Gateway/WorldLoader initializes Program.Skills and Program.Items.
        if (Program.Skills is null || Program.Items is null)
            return null;
        try { return ReadGameMapDevices(); }
        catch (TypeInitializationException) { return null; }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static MapDevice? ReadGameMapDevices() => Game.MapDevices;

    internal void InvalidateIndex()
    {
        lock (_indexLock)
            _cachedIndex = null;
    }

    CachedIndex GetIndex()
    {
        var devices = MapDevicesProvider is not null ? MapDevicesProvider() : TryGetGameMapDevices();
        var dropSnap = DropDataProvider.Default.Current;
        var extraTags = ExtraCollisionTags;
        var stamp = new IndexStamp(
            GameData.Current.Revision,
            GameDataCatalog.Revision,
            dropSnap,
            Program.Items?.Revision ?? -1,
            devices,
            TattooCatalogue.All,
            extraTags);

        var cur = Volatile.Read(ref _cachedIndex);
        if (cur is not null && cur.Stamp.Equals(stamp))
            return cur;

        lock (_indexLock)
        {
            cur = _cachedIndex;
            if (cur is not null && cur.Stamp.Equals(stamp))
                return cur;

            var rebuilt = BuildIndex(stamp, devices, extraTags);
            Volatile.Write(ref _cachedIndex, rebuilt);
            return rebuilt;
        }
    }

    static CachedIndex BuildIndex(IndexStamp stamp, MapDevice? devices, IReadOnlyCollection<string>? extraCollisionTags)
    {
        // 1. Build Tattoo catalog index
        var rows = new List<TattooCatalogRow>();
        var tattoosById = new Dictionary<string, TattooCatalogRow>(StringComparer.Ordinal);
        bool catalogLoaded = false;

        var allTattoos = TattooCatalogue.All;
        if (allTattoos is not null && allTattoos.Count > 0)
        {
            catalogLoaded = true;
            var items = Program.Items;
            var tattooEffects = GameDataCatalog.TattooEffects;

            foreach (var entry in allTattoos)
            {
                if (entry.IsRunegraft) continue;
                if (!entry.DropDisabled && !entry.EventOnly) continue;
                if (ItemDrops.IsRetired(entry.Id)) continue;

                bool isForbidden = ForbiddenTattoo.IsForbidden(entry.Name);
                if (entry.EventOnly && !isForbidden)
                    continue; // Never enable non-Forbidden EventOnly entries.

                string? classRu = null;
                string? classEn = null;
                int sortOrder = 0;

                if (isForbidden)
                {
                    if (!TattoosConfig.TryGetForbiddenClass(entry.Id, out var clsInfo))
                        continue; // Reject any unverified Forbidden ID.
                    classRu = clsInfo.LabelRu;
                    classEn = clsInfo.LabelEn;
                    sortOrder = 1000 + clsInfo.Order;
                }

                bool baseSupported = items?.ById(entry.Id) is { Supported: true };
                bool effectAvailable;
                string? reasonRu = null;
                string? reasonEn = null;

                if (!baseSupported)
                {
                    effectAvailable = false;
                    reasonRu = "Базовый предмет не поддерживается каталогом предметов.";
                    reasonEn = "Base item is not supported by the item catalog.";
                }
                else if (isForbidden)
                {
                    var pool = TryGetForbiddenPool(entry.Name);
                    effectAvailable = pool is { Count: > 0 };
                    if (!effectAvailable)
                    {
                        reasonRu = "Пул заметных пассивных умений Восхождения отсутствует.";
                        reasonEn = "Ascendancy notable pool is unavailable.";
                    }
                }
                else
                {
                    effectAvailable = tattooEffects.TryGetValue(entry.Name, out var stats) && stats.Length > 0;
                    if (!effectAvailable)
                    {
                        reasonRu = "Серверный эффект татуировки отсутствует или отключён.";
                        reasonEn = "Server tattoo effect is missing or disabled.";
                    }
                }

                var row = new TattooCatalogRow(
                    Id: entry.Id,
                    Name: entry.Name,
                    Kind: isForbidden ? "forbidden" : "disabled",
                    Available: baseSupported && effectAvailable,
                    ReasonRu: reasonRu,
                    ReasonEn: reasonEn,
                    ClassRu: classRu,
                    ClassEn: classEn,
                    SortOrder: sortOrder);

                if (tattoosById.TryAdd(row.Id, row))
                    rows.Add(row);
            }

            rows.Sort((a, b) =>
            {
                int cmp = a.SortOrder.CompareTo(b.SortOrder);
                if (cmp != 0) return cmp;
                cmp = StringComparer.Ordinal.Compare(a.Name, b.Name);
                return cmp != 0 ? cmp : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });
        }

        // 2. Build WorldAreas & Tags index per revision
        var allTagIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "map", "unique_map" };
        if (extraCollisionTags is not null)
        {
            foreach (string t in extraCollisionTags)
            {
                if (!string.IsNullOrWhiteSpace(t))
                    allTagIds.Add(t.Trim());
            }
        }

        var tagNamesByRow = new Dictionary<int, string>();
        if (ClientTables.Has("Tags"))
        {
            foreach (var tagRow in ClientTables.Table("Tags"))
            {
                string tagId = tagRow.TextOrNull("Id") ?? "";
                if (tagId.Length > 0)
                {
                    tagNamesByRow[tagRow.Index] = tagId;
                    allTagIds.Add(tagId);
                }
            }
        }

        var areaIdCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var worldAreaTagsById = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var allAreas = new List<(string Id, string Name, ushort Hash16, bool IsMapArea, bool IsUniqueMapArea)>();
        bool areasLoaded = false;

        if (ClientTables.Has("WorldAreas") && devices is not null)
        {
            areasLoaded = true;
            foreach (var wa in ClientTables.Table("WorldAreas"))
            {
                string id = wa.TextOrNull("Id") ?? "";
                if (id.Length == 0) continue;
                int hashInt = wa.IntOrNull("HASH16") ?? 0;
                ushort hash16 = hashInt is > 0 and <= ushort.MaxValue ? (ushort)hashInt : (ushort)0;
                string name = wa.TextOrNull("Name") ?? id;
                bool isMapArea = wa.BoolOrNull("IsMapArea") == true;
                bool isUniqueMapArea = wa.BoolOrNull("IsUniqueMapArea") == true;

                areaIdCounts[id] = areaIdCounts.GetValueOrDefault(id) + 1;
                allAreas.Add((id, name, hash16, isMapArea, isUniqueMapArea));

                var tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (int k in wa.Ints("AreaTypeTags"))
                    if (tagNamesByRow.TryGetValue(k, out string? t) && t.Length > 0) tags.Add(t);
                foreach (int k in wa.Ints("Tags"))
                    if (tagNamesByRow.TryGetValue(k, out string? t) && t.Length > 0) tags.Add(t);
                if (isMapArea) tags.Add("map");
                if (isUniqueMapArea) tags.Add("unique_map");
                if (extraCollisionTags is not null)
                {
                    foreach (string t in extraCollisionTags)
                        if (!string.IsNullOrWhiteSpace(t)) tags.Add(t.Trim());
                }
                if (tags.Count > 0)
                    worldAreaTagsById[id] = tags;
            }
        }

        var verifiedAreas = new List<VerifiedAtlasArea>();
        var verifiedById = new Dictionary<string, VerifiedAtlasArea>(StringComparer.OrdinalIgnoreCase);
        if (areasLoaded && devices is not null)
        {
            var atlas = devices.Atlas;
            bool hasAtlasLayouts = atlas is { Layouts.Count: > 0 };

            foreach (var a in allAreas)
            {
                if (a.Hash16 == 0) continue;
                if (!a.IsMapArea || a.IsUniqueMapArea) continue;
                if (!devices.IsRandomLeagueMapArea(a.Hash16)) continue;
                if (devices.IsUniqueMapArea(a.Hash16) || devices.IsRecipeArea(a.Hash16)) continue;
                if (ExcludedGuardianAreaIds.Contains(a.Id)) continue;
                if (a.Id.Contains("Invitation", StringComparison.OrdinalIgnoreCase)
                    || a.Id.Contains("PrimordialBoss", StringComparison.OrdinalIgnoreCase)
                    || a.Id.Contains("Maven", StringComparison.OrdinalIgnoreCase)
                    || a.Id.Contains("ShapersRealm", StringComparison.OrdinalIgnoreCase)
                    || a.Id.Contains("ElderArena", StringComparison.OrdinalIgnoreCase)
                    || a.Id.Contains("AtlasExilesBoss", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                bool usesAtlas;
                if (hasAtlasLayouts)
                {
                    var layout = atlas!.ByHash16(a.Hash16);
                    if (layout is null || layout.RequiresSpecificItem)
                        continue;
                    usesAtlas = true;
                }
                else
                {
                    if (!a.Id.StartsWith("MapWorlds", StringComparison.Ordinal)
                        && !a.Id.StartsWith("MapAtlas", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    usesAtlas = true;
                }

                // Exclude any area colliding case-insensitively with a tag or another WorldAreas row.
                if (allTagIds.Contains(a.Id) || areaIdCounts.GetValueOrDefault(a.Id) != 1)
                    continue;

                var verified = new VerifiedAtlasArea(a.Id, a.Name, a.Hash16, usesAtlas);
                if (verifiedById.TryAdd(verified.Id, verified))
                    verifiedAreas.Add(verified);
            }

            verifiedAreas.Sort((x, y) =>
            {
                int cmp = StringComparer.Ordinal.Compare(x.Name, y.Name);
                return cmp != 0 ? cmp : StringComparer.Ordinal.Compare(x.Id, y.Id);
            });
        }

        return new CachedIndex(
            stamp,
            catalogLoaded,
            areasLoaded,
            [.. rows],
            tattoosById,
            [.. verifiedAreas],
            verifiedById,
            allTagIds,
            areaIdCounts,
            worldAreaTagsById,
            [.. allAreas.Select(x => (x.Id, x.Hash16))]);
    }

    static IReadOnlyList<ushort>? TryGetForbiddenPool(string tattooName)
    {
        try { return ForbiddenTattoo.Pool(tattooName); }
        catch { return null; }
    }

    void DisposeOverlayHandleLocked()
    {
        var handle = _overlayHandle;
        _overlayHandle = null;
        if (handle is not null)
        {
            try { handle.Dispose(); }
            catch (Exception ex) { _log($"[v14-tattoos] overlay dispose warning: {ex.Message}"); }
        }
    }

    void DisposeValidatingHandleLocked()
    {
        var handle = _validatingHandle;
        _validatingHandle = null;
        if (handle is not null)
        {
            try { handle.Dispose(); }
            catch (Exception ex) { _log($"[v14-tattoos] validating dispose warning: {ex.Message}"); }
        }
    }

    void DisposeOneShotDropsLocked()
    {
        var handle = _oneShotDropsHandle;
        _oneShotDropsHandle = null;
        if (handle is not null)
        {
            try { handle.Dispose(); }
            catch (Exception ex) { _log($"[v14-tattoos] drops revalidator dispose warning: {ex.Message}"); }
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        IDisposable? v14Reg;
        V14Engine? v14ToDetach;
        lock (_gate)
        {
            Interlocked.Increment(ref _activationGen);
            DisposeOverlayHandleLocked();
            DisposeValidatingHandleLocked();
            DisposeOneShotDropsLocked();
            Volatile.Write(ref _needsRevalidation, 0);
            _lastCommittedConfig = TattoosConfig.Default;
            _lastCommittedEntries = [];
            Volatile.Write(ref _activeFlag, 0);

            v14Reg = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
        }

        lock (_indexLock)
            _cachedIndex = null;

        v14ToDetach?.DetachTattoos(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed record PreparedActivation(TattoosConfig Config, DropPoolEntry[] Entries);

    sealed record ResolutionResult(
        bool Ok,
        int ErrorStatus,
        string? ErrorCode,
        string? ErrorMessage,
        ImmutableArray<string> CanonicalLeagues,
        ImmutableArray<string> CanonicalAreas,
        DropPoolEntry[] Entries)
    {
        public static ResolutionResult Fail(int status, string code, string message) =>
            new(false, status, code, message, ImmutableArray<string>.Empty, ImmutableArray<string>.Empty, []);
    }

    sealed record IndexStamp(
        int GameDataRevision,
        long CatalogRevision,
        object DropSnapshot,
        long ItemsRevision,
        MapDevice? MapDevices,
        IReadOnlyList<TattooCatalogue.Entry>? TattooEntries,
        IReadOnlyCollection<string>? ExtraCollisionTags);

    sealed record CachedIndex(
        IndexStamp Stamp,
        bool CatalogLoaded,
        bool AreasLoaded,
        ImmutableArray<TattooCatalogRow> Rows,
        Dictionary<string, TattooCatalogRow> TattoosById,
        ImmutableArray<VerifiedAtlasArea> VerifiedAreas,
        Dictionary<string, VerifiedAtlasArea> VerifiedAreasById,
        HashSet<string> AllTagIds,
        Dictionary<string, int> AreaIdCounts,
        Dictionary<string, HashSet<string>> WorldAreaTagsById,
        ImmutableArray<(string Id, ushort Hash16)> AllAreas);

    sealed class ActivationHandle(TattoosEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
