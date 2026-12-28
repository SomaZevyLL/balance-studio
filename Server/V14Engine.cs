using System.Collections.Immutable;
using System.Text.Json;

namespace BalanceStudio;

public sealed record V14ApplyOutcome(
    bool Ok,
    int Status,
    string? Code,
    string? Error,
    long Version,
    JsonElement Config,
    object? Meta);

public sealed class V14StatusException(int status, string code, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}

/// <summary>
/// Manages v1.4 runtime handles, immutable active indexes, and public rules projection
/// under a single mod owner lifetime with zero-allocation disabled hot paths.
/// </summary>
public sealed class V14Engine : IDisposable
{
    readonly BalanceStudioState _state;
    readonly V14Registry _registry;
    readonly string _ownerId;
    readonly Action<string> _log;
    readonly object _syncLock = new();
    readonly Dictionary<string, (JsonElement Config, IDisposable? Handle)> _activeHandles = new(StringComparer.Ordinal);
    readonly List<IDisposable> _ownedRegistrations = [];

    ImmutableDictionary<string, JsonElement> _activeIndex = ImmutableDictionary<string, JsonElement>.Empty.WithComparers(StringComparer.Ordinal);
    ImmutableArray<V14PublicRule> _allPublicRules = ImmutableArray<V14PublicRule>.Empty;
    V14Config? _lastSyncedConfig;
    long _lastSyncedRegistryRev = -1;
    int _activeSectionCount;
    int _started;
    int _disposed;
    FormulaLabEngine? _formulaLab;
    ModulesEngine? _modules;
    BackupEngine? _backup;
    ScheduleEngine? _schedule;
    WavesEngine? _waves;
    SanctumEngine? _sanctum;
    EncountersEngine? _encounters;
    TempestEngine? _tempest;
    LimitsEngine? _limits;
    DefenceEngine? _defence;
    AilmentsEngine? _ailments;
    RecoveryEngine? _recovery;
    ChargesEngine? _charges;
    FlasksEngine? _flasks;
    SkillCostsEngine? _skillCosts;
    SocketsEngine? _sockets;
    PartyEngine? _party;
    TattoosEngine? _tattoos;
    VariantsEngine? _variants;
    SeedsEngine? _seeds;
    CurrencyEngine? _currency;
    MapOrbsEngine? _mapOrbs;
    RecipesEngine? _recipes;
    RecombinatorPreview? _recombinator;
    FavouredEngine? _favoured;
    KiracEngine? _kirac;
    ShrineMixEngine? _shrineMix;
    MercenaryEngine? _mercenary;
    EconomyEngine? _economy;
    CardsEngine? _cards;

    public V14Engine(BalanceStudioState state, string ownerId, Action<string> log, V14Registry? registry = null)
    {
        _state = state;
        _ownerId = string.IsNullOrWhiteSpace(ownerId) ? "balance-studio" : ownerId;
        _log = log;
        _registry = registry ?? V14Registry.Shared;
    }

    public string OwnerId => _ownerId;
    public V14Registry Registry => _registry;
    public FormulaLabEngine? FormulaLab => Volatile.Read(ref _formulaLab);
    public ModulesEngine? Modules => Volatile.Read(ref _modules);
    public BackupEngine? Backup => Volatile.Read(ref _backup);
    public ScheduleEngine? Schedule => Volatile.Read(ref _schedule);
    public WavesEngine? Waves => Volatile.Read(ref _waves);
    public SanctumEngine? Sanctum => Volatile.Read(ref _sanctum);
    public EncountersEngine? Encounters => Volatile.Read(ref _encounters);
    public TempestEngine? Tempest => Volatile.Read(ref _tempest);
    public LimitsEngine? Limits => Volatile.Read(ref _limits);
    public DefenceEngine? Defence => Volatile.Read(ref _defence);
    public AilmentsEngine? Ailments => Volatile.Read(ref _ailments);
    public RecoveryEngine? Recovery => Volatile.Read(ref _recovery);
    public ChargesEngine? Charges => Volatile.Read(ref _charges);
    public FlasksEngine? Flasks => Volatile.Read(ref _flasks);
    public SkillCostsEngine? SkillCosts => Volatile.Read(ref _skillCosts);
    public SocketsEngine? Sockets => Volatile.Read(ref _sockets);
    public PartyEngine? Party => Volatile.Read(ref _party);
    public TattoosEngine? Tattoos => Volatile.Read(ref _tattoos);
    public VariantsEngine? Variants => Volatile.Read(ref _variants);
    public SeedsEngine? Seeds => Volatile.Read(ref _seeds);
    public CurrencyEngine? Currency => Volatile.Read(ref _currency);
    public MapOrbsEngine? MapOrbs => Volatile.Read(ref _mapOrbs);
    public RecipesEngine? Recipes => Volatile.Read(ref _recipes);
    public RecombinatorPreview? Recombinator => Volatile.Read(ref _recombinator);
    public FavouredEngine? Favoured => Volatile.Read(ref _favoured);
    public KiracEngine? Kirac => Volatile.Read(ref _kirac);
    public ShrineMixEngine? ShrineMix => Volatile.Read(ref _shrineMix);
    public MercenaryEngine? Mercenary => Volatile.Read(ref _mercenary);
    public EconomyEngine? Economy => Volatile.Read(ref _economy);
    public CardsEngine? Cards => Volatile.Read(ref _cards);
    internal InspectEngine? Inspect { get; set; }
    internal TradeEngine? Trade { get; set; }
    internal RatesEngine? Rates { get; set; }
    internal DepositEngine? Deposit { get; set; }
    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;
    public bool HasAnyActiveSections => Volatile.Read(ref _activeSectionCount) > 0;

    internal void AttachFormulaLab(FormulaLabEngine lab) => Volatile.Write(ref _formulaLab, lab);

    internal void DetachFormulaLab(FormulaLabEngine lab) => Interlocked.CompareExchange(ref _formulaLab, null, lab);

    internal void AttachModules(ModulesEngine modules) => Volatile.Write(ref _modules, modules);

    internal void DetachModules(ModulesEngine modules) => Interlocked.CompareExchange(ref _modules, null, modules);

    internal void AttachBackup(BackupEngine backup) => Volatile.Write(ref _backup, backup);

    internal void DetachBackup(BackupEngine backup) => Interlocked.CompareExchange(ref _backup, null, backup);

    internal void AttachSchedule(ScheduleEngine schedule) => Volatile.Write(ref _schedule, schedule);

    internal void DetachSchedule(ScheduleEngine schedule) => Interlocked.CompareExchange(ref _schedule, null, schedule);

    internal void AttachWaves(WavesEngine waves) => Volatile.Write(ref _waves, waves);

    internal void DetachWaves(WavesEngine waves) => Interlocked.CompareExchange(ref _waves, null, waves);

    internal void AttachSanctum(SanctumEngine sanctum) => Volatile.Write(ref _sanctum, sanctum);

    internal void DetachSanctum(SanctumEngine sanctum) => Interlocked.CompareExchange(ref _sanctum, null, sanctum);

    internal void AttachEncounters(EncountersEngine encounters) => Volatile.Write(ref _encounters, encounters);

    internal void DetachEncounters(EncountersEngine encounters) => Interlocked.CompareExchange(ref _encounters, null, encounters);

    internal void AttachTempest(TempestEngine tempest) => Volatile.Write(ref _tempest, tempest);

    internal void DetachTempest(TempestEngine tempest) => Interlocked.CompareExchange(ref _tempest, null, tempest);

    internal void AttachLimits(LimitsEngine limits) => Volatile.Write(ref _limits, limits);

    internal void DetachLimits(LimitsEngine limits) => Interlocked.CompareExchange(ref _limits, null, limits);

    internal void AttachDefence(DefenceEngine defence) => Volatile.Write(ref _defence, defence);

    internal void DetachDefence(DefenceEngine defence) => Interlocked.CompareExchange(ref _defence, null, defence);

    internal void AttachAilments(AilmentsEngine ailments) => Volatile.Write(ref _ailments, ailments);

    internal void DetachAilments(AilmentsEngine ailments) => Interlocked.CompareExchange(ref _ailments, null, ailments);

    internal void AttachRecovery(RecoveryEngine recovery) => Volatile.Write(ref _recovery, recovery);

    internal void DetachRecovery(RecoveryEngine recovery) => Interlocked.CompareExchange(ref _recovery, null, recovery);

    internal void AttachCharges(ChargesEngine charges) => Volatile.Write(ref _charges, charges);

    internal void DetachCharges(ChargesEngine charges) => Interlocked.CompareExchange(ref _charges, null, charges);

    internal void AttachFlasks(FlasksEngine flasks) => Volatile.Write(ref _flasks, flasks);

    internal void DetachFlasks(FlasksEngine flasks) => Interlocked.CompareExchange(ref _flasks, null, flasks);

    internal void AttachSkillCosts(SkillCostsEngine skillCosts) => Volatile.Write(ref _skillCosts, skillCosts);

    internal void DetachSkillCosts(SkillCostsEngine skillCosts) => Interlocked.CompareExchange(ref _skillCosts, null, skillCosts);

    internal void AttachSockets(SocketsEngine sockets) => Volatile.Write(ref _sockets, sockets);

    internal void DetachSockets(SocketsEngine sockets) => Interlocked.CompareExchange(ref _sockets, null, sockets);

    internal void AttachParty(PartyEngine party) => Volatile.Write(ref _party, party);

    internal void DetachParty(PartyEngine party) => Interlocked.CompareExchange(ref _party, null, party);

    internal void AttachTattoos(TattoosEngine tattoos) => Volatile.Write(ref _tattoos, tattoos);

    internal void DetachTattoos(TattoosEngine tattoos) => Interlocked.CompareExchange(ref _tattoos, null, tattoos);

    internal void AttachVariants(VariantsEngine variants) => Volatile.Write(ref _variants, variants);

    internal void DetachVariants(VariantsEngine variants) => Interlocked.CompareExchange(ref _variants, null, variants);

    internal void AttachSeeds(SeedsEngine seeds) => Volatile.Write(ref _seeds, seeds);

    internal void DetachSeeds(SeedsEngine seeds) => Interlocked.CompareExchange(ref _seeds, null, seeds);

    internal void AttachCurrency(CurrencyEngine currency) => Volatile.Write(ref _currency, currency);

    internal void DetachCurrency(CurrencyEngine currency) => Interlocked.CompareExchange(ref _currency, null, currency);

    internal void AttachMapOrbs(MapOrbsEngine mapOrbs) => Volatile.Write(ref _mapOrbs, mapOrbs);

    internal void DetachMapOrbs(MapOrbsEngine mapOrbs) => Interlocked.CompareExchange(ref _mapOrbs, null, mapOrbs);

    internal void AttachRecipes(RecipesEngine recipes) => Volatile.Write(ref _recipes, recipes);

    internal void DetachRecipes(RecipesEngine recipes) => Interlocked.CompareExchange(ref _recipes, null, recipes);

    internal void AttachRecombinator(RecombinatorPreview recombinator) => Volatile.Write(ref _recombinator, recombinator);

    internal void DetachRecombinator(RecombinatorPreview recombinator) => Interlocked.CompareExchange(ref _recombinator, null, recombinator);

    internal void AttachFavoured(FavouredEngine favoured) => Volatile.Write(ref _favoured, favoured);

    internal void DetachFavoured(FavouredEngine favoured) => Interlocked.CompareExchange(ref _favoured, null, favoured);

    internal void AttachKirac(KiracEngine kirac) => Volatile.Write(ref _kirac, kirac);

    internal void DetachKirac(KiracEngine kirac) => Interlocked.CompareExchange(ref _kirac, null, kirac);

    internal void AttachShrineMix(ShrineMixEngine shrineMix) => Volatile.Write(ref _shrineMix, shrineMix);

    internal void DetachShrineMix(ShrineMixEngine shrineMix) => Interlocked.CompareExchange(ref _shrineMix, null, shrineMix);

    internal void AttachMercenary(MercenaryEngine mercenary) => Volatile.Write(ref _mercenary, mercenary);

    internal void DetachMercenary(MercenaryEngine mercenary) => Interlocked.CompareExchange(ref _mercenary, null, mercenary);

    internal void AttachEconomy(EconomyEngine economy) => Volatile.Write(ref _economy, economy);

    internal void DetachEconomy(EconomyEngine economy) => Interlocked.CompareExchange(ref _economy, null, economy);

    internal void AttachCards(CardsEngine cards) => Volatile.Write(ref _cards, cards);

    internal void DetachCards(CardsEngine cards) => Interlocked.CompareExchange(ref _cards, null, cards);

    /// <summary>Zero-allocation hot-path check when no v1.4 sections are active.</summary>
    public bool IsSectionActive(string slug)
    {
        if (Volatile.Read(ref _activeSectionCount) == 0)
            return false;
        return Volatile.Read(ref _activeIndex).ContainsKey(slug);
    }

    /// <summary>Zero-allocation hot-path lookup when no v1.4 sections are active.</summary>
    public bool TryGetActiveConfig(string slug, out JsonElement config)
    {
        if (Volatile.Read(ref _activeSectionCount) == 0)
        {
            config = default;
            return false;
        }
        return Volatile.Read(ref _activeIndex).TryGetValue(slug, out config);
    }

    public IDisposable Register(V14SectionDescriptor descriptor)
    {
        if (IsDisposed)
            throw new ObjectDisposedException(nameof(V14Engine));
        var reg = _registry.RegisterScoped(descriptor);
        lock (_syncLock)
        {
            if (IsDisposed)
            {
                reg.Dispose();
                throw new ObjectDisposedException(nameof(V14Engine));
            }
            _ownedRegistrations.Add(reg);
            if (Volatile.Read(ref _started) != 0)
                SyncLocked(_state.Current.EffectiveV14, force: true);
        }
        return reg;
    }

    public void Start()
    {
        if (IsDisposed) return;
        if (Interlocked.Exchange(ref _started, 1) != 0) return;
        _state.V14Changed += OnV14Changed;
        SyncFromState(force: true);
    }

    void OnV14Changed()
    {
        if (IsDisposed) return;
        SyncFromState(force: false);
    }

    public void SyncFromState(bool force = false)
    {
        if (IsDisposed) return;
        var current = _state.Current.EffectiveV14;
        lock (_syncLock)
        {
            if (IsDisposed) return;
            SyncLocked(current, force);
        }
    }

    public ImmutableArray<V14PublicRule> GetPublicRules(bool allowPlayerPublication)
    {
        if (IsDisposed) return ImmutableArray<V14PublicRule>.Empty;
        if (Volatile.Read(ref _lastSyncedRegistryRev) != _registry.Revision
            || !ReferenceEquals(Volatile.Read(ref _lastSyncedConfig), _state.Current.EffectiveV14))
        {
            SyncFromState(force: false);
        }
        var snapshot = _allPublicRules;
        if (snapshot.IsEmpty || allowPlayerPublication)
            return snapshot;

        var filtered = ImmutableArray.CreateBuilder<V14PublicRule>(snapshot.Length);
        foreach (var rule in snapshot)
        {
            if (!rule.RequiresPlayerPublication)
                filtered.Add(rule);
        }
        return filtered.Count == 0 ? ImmutableArray<V14PublicRule>.Empty : filtered.ToImmutable();
    }

    public V14ApplyOutcome ApplySectionUpdate(
        V14SectionDescriptor desc,
        long expectedVersion,
        JsonElement rawConfig,
        StudioHttpContext? ctx = null)
    {
        if (IsDisposed)
            return new(false, 503, "unavailable", "V14 engine is not running.", _state.Version, default, null);
        if (desc.Kind != V14SheetKind.F)
            return new(false, 405, "method", "Section does not accept configuration updates.", _state.Version, default, null);

        // 1. Pre-validate full candidate before touching resources, disk, or state.
        JsonElement normalized;
        bool isActive;
        if (desc.Validate is not null)
        {
            var validation = desc.Validate(rawConfig, true);
            if (!validation.Ok)
            {
                return new(false, validation.ErrorStatus, validation.ErrorCode ?? "invalid",
                    validation.ErrorMessage ?? "Invalid section configuration.", _state.Version, default, null);
            }
            normalized = validation.NormalizedConfig.Clone();
            isActive = validation.IsActive;
        }
        else
        {
            if (rawConfig.ValueKind != JsonValueKind.Object)
                return new(false, 400, "invalid", "Section config must be a JSON object.", _state.Version, default, null);
            normalized = rawConfig.Clone();
            isActive = desc.IsActive?.Invoke(normalized) ?? false;
        }

        var defaultCfg = (desc.DefaultConfig?.Invoke() ?? V14JsonStrict.EmptyObjectElement).Clone();
        JsonElement? storeValue = !isActive && JsonElement.DeepEquals(normalized, defaultCfg) ? null : normalized;

        long newVersion;
        BalanceSnapshot committedSnap;
        lock (_syncLock)
        {
            if (IsDisposed)
                return new(false, 503, "unavailable", "V14 engine is not running.", _state.Version, default, null);

            if (_state.Version != expectedVersion)
            {
                return new(false, 409, "conflict",
                    "Configuration version conflict. Reload and retry.", _state.Version, default, null);
            }

            // 2. Prepare runtime resources before committing to disk.
            object? prepared = null;
            if (isActive && desc.PrepareActivation is not null)
            {
                try
                {
                    prepared = desc.PrepareActivation(normalized, _ownerId);
                }
                catch (V14StatusException ex)
                {
                    return new(false, ex.Status, ex.Code, ex.Message, _state.Version, default, null);
                }
                catch (ArgumentException ex)
                {
                    return new(false, 422, "range", ex.Message, _state.Version, default, null);
                }
                catch (InvalidOperationException ex)
                {
                    return new(false, 409, "conflict", ex.Message, _state.Version, default, null);
                }
                catch (Exception ex)
                {
                    _log($"[v14] prepare failed for '{desc.Slug}': {ex.Message}");
                    return new(false, 500, "io", "Failed to prepare section resources.", _state.Version, default, null);
                }
            }

            // 3. Atomic disk + state commit under _state.SaveLock.
            bool prevFileExisted;
            BalanceSnapshot prevSnap;
            long prevVersion;
            V14Config nextV14;
            try
            {
                if (!_state.TryCommitV14Section(desc.Slug, storeValue, expectedVersion,
                    out prevFileExisted, out prevSnap, out prevVersion, out nextV14, out newVersion))
                {
                    DisposeQuietly(prepared as IDisposable, desc.Slug);
                    return new(false, 409, "conflict",
                        "Configuration version conflict. Reload and retry.", _state.Version, default, null);
                }
            }
            catch (BalanceSaveException ex)
            {
                DisposeQuietly(prepared as IDisposable, desc.Slug);
                _log($"[v14] disk save failed for '{desc.Slug}': {ex.Message}");
                return new(false, 500, "io", "Could not save V14 configuration to disk.", _state.Version, default, null);
            }

            // 4. Activate runtime handle; on activation failure, compensate both disk and in-memory state.
            try
            {
                IDisposable? newHandle = isActive && desc.CommitActivation is not null
                    ? desc.CommitActivation(prepared, _ownerId)
                    : null;

                if (_activeHandles.TryGetValue(desc.Slug, out var prevEntry))
                {
                    if (!ReferenceEquals(prevEntry.Handle, newHandle))
                        DisposeQuietly(prevEntry.Handle, desc.Slug);
                }

                if (isActive)
                    _activeHandles[desc.Slug] = (normalized, newHandle);
                else
                    _activeHandles.Remove(desc.Slug);

                RebuildIndexesLocked(nextV14);
                committedSnap = _state.Current;
            }
            catch (Exception ex)
            {
                DisposeQuietly(prepared as IDisposable, desc.Slug);
                _log($"[v14] activation failed for '{desc.Slug}' ({ex.GetType().Name}); rolling back disk and state");
                try
                {
                    _state.RollbackV14(prevSnap, prevVersion, prevFileExisted);
                }
                catch (Exception rbEx)
                {
                    _log($"[v14] rollback failed for '{desc.Slug}': {rbEx.Message}");
                }
                int status = ex is V14StatusException vse ? vse.Status : ex is ArgumentException ? 422 : ex is InvalidOperationException ? 409 : 500;
                string code = ex is V14StatusException vce ? vce.Code : status == 422 ? "range" : status == 409 ? "conflict" : "io";
                return new(false, status, code, ex.Message, _state.Version, default, null);
            }
        }

        // 5. Notify external listeners strictly outside _saveLock and _syncLock.
        _state.NotifyV14Changed();
        object? meta = desc.BuildMetaForContext is not null
            ? desc.BuildMetaForContext(ctx, committedSnap)
            : desc.BuildMeta?.Invoke(committedSnap);
        return new(true, 200, null, null, newVersion, normalized, meta);
    }

    void SyncLocked(V14Config current, bool force)
    {
        long regRev = _registry.Revision;
        if (!force && ReferenceEquals(current, _lastSyncedConfig) && regRev == _lastSyncedRegistryRev)
            return;

        var descriptors = _registry.SnapshotAll();
        var fBySlug = new Dictionary<string, V14SectionDescriptor>(StringComparer.Ordinal);
        foreach (var d in descriptors)
        {
            if (d.Kind == V14SheetKind.F)
                fBySlug[d.Slug] = d;
        }

        // Dispose handles for sections no longer registered or no longer active.
        foreach (string existingSlug in _activeHandles.Keys.ToList())
        {
            if (!fBySlug.TryGetValue(existingSlug, out var desc) || !_registry.IsSectionActive(desc, current))
            {
                var prev = _activeHandles[existingSlug];
                _activeHandles.Remove(existingSlug);
                DisposeQuietly(prev.Handle, existingSlug);
            }
        }

        // Activate or update active F-sections.
        foreach (var (slug, desc) in fBySlug)
        {
            if (!_registry.IsSectionActive(desc, current))
                continue;
            var targetCfg = current.Sections[slug];
            if (_activeHandles.TryGetValue(slug, out var prev) && JsonElement.DeepEquals(prev.Config, targetCfg))
                continue;

            object? prepared = null;
            try
            {
                prepared = desc.PrepareActivation?.Invoke(targetCfg, _ownerId);
                IDisposable? nextHandle = desc.CommitActivation?.Invoke(prepared, _ownerId);
                if (prev.Handle is not null && !ReferenceEquals(prev.Handle, nextHandle))
                    DisposeQuietly(prev.Handle, slug);
                _activeHandles[slug] = (targetCfg.Clone(), nextHandle);
            }
            catch (Exception ex)
            {
                DisposeQuietly(prepared as IDisposable, slug);
                _log($"[v14] sync activation failed for '{slug}': {ex.Message}");
            }
        }

        RebuildIndexesLocked(current);
    }

    void RebuildIndexesLocked(V14Config current)
    {
        if (_activeHandles.Count == 0)
        {
            Volatile.Write(ref _activeIndex, ImmutableDictionary<string, JsonElement>.Empty.WithComparers(StringComparer.Ordinal));
            Volatile.Write(ref _activeSectionCount, 0);
        }
        else
        {
            var idx = ImmutableDictionary.CreateBuilder<string, JsonElement>(StringComparer.Ordinal);
            foreach (var (slug, entry) in _activeHandles)
                idx[slug] = entry.Config;
            Volatile.Write(ref _activeIndex, idx.ToImmutable());
            Volatile.Write(ref _activeSectionCount, _activeHandles.Count);
        }

        _allPublicRules = _registry.BuildPublicRules(current, allowPlayerPublication: true);
        Volatile.Write(ref _lastSyncedConfig, current);
        Volatile.Write(ref _lastSyncedRegistryRev, _registry.Revision);
    }

    void DisposeQuietly(IDisposable? handle, string slug)
    {
        if (handle is null) return;
        try { handle.Dispose(); }
        catch (Exception ex) { _log($"[v14] handle dispose failed for '{slug}': {ex.Message}"); }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _state.V14Changed -= OnV14Changed;
        lock (_syncLock)
        {
            foreach (var (slug, entry) in _activeHandles)
                DisposeQuietly(entry.Handle, slug);
            _activeHandles.Clear();

            Volatile.Write(ref _activeIndex, ImmutableDictionary<string, JsonElement>.Empty.WithComparers(StringComparer.Ordinal));
            Volatile.Write(ref _activeSectionCount, 0);
            _allPublicRules = ImmutableArray<V14PublicRule>.Empty;
            Volatile.Write(ref _lastSyncedConfig, null);
            Volatile.Write(ref _lastSyncedRegistryRev, -1);

            foreach (var reg in _ownedRegistrations)
            {
                try { reg.Dispose(); }
                catch { }
            }
            _ownedRegistrations.Clear();
            Volatile.Write(ref _formulaLab, null);
            Volatile.Write(ref _modules, null);
            Volatile.Write(ref _backup, null);
            Volatile.Write(ref _schedule, null);
            Volatile.Write(ref _waves, null);
            Volatile.Write(ref _sanctum, null);
            Volatile.Write(ref _encounters, null);
            Volatile.Write(ref _tempest, null);
            Volatile.Write(ref _limits, null);
            Volatile.Write(ref _defence, null);
            Volatile.Write(ref _ailments, null);
            Volatile.Write(ref _recovery, null);
            Volatile.Write(ref _charges, null);
            Volatile.Write(ref _flasks, null);
            Volatile.Write(ref _skillCosts, null);
            Volatile.Write(ref _sockets, null);
            Volatile.Write(ref _party, null);
            Volatile.Write(ref _tattoos, null);
            Volatile.Write(ref _variants, null);
            Volatile.Write(ref _seeds, null);
            Volatile.Write(ref _currency, null);
            Volatile.Write(ref _mapOrbs, null);
            Volatile.Write(ref _recipes, null);
            Volatile.Write(ref _recombinator, null);
            Volatile.Write(ref _favoured, null);
            Volatile.Write(ref _kirac, null);
            Volatile.Write(ref _shrineMix, null);
            Volatile.Write(ref _mercenary, null);
            Volatile.Write(ref _economy, null);
            Volatile.Write(ref _cards, null);
        }
    }
}
