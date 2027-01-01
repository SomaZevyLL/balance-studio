using System.Collections.Immutable;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record CurrencyMemberDto(string Name, bool Available);

public sealed record CurrencyGroupRowDto(
    string Group,
    string Category,
    string Label,
    string Description,
    bool Available,
    bool Blocked,
    int ItemCount,
    int AvailableCount,
    CurrencyMemberDto[] Members);

/// <summary>
/// V14-32 Currency permissions engine:
/// - Maintains a prebuilt HASH32 refusal index (filtering <c>!ItemDrops.IsRetired(id)</c>);
/// - Subscribes to <c>GameEvents.CurrencyRefusal</c> ONLY when enabled with at least one denial or six-link protection;
/// - Uses the exact same predicate for preview (Hinekora's Lock) and actual crafting use;
/// - Never intercepts Reflecting Mist success and never charges currency or alters targets on refusal;
/// - Keeps Eternal Orb (<c>CurrencyImprintOrb</c>) strictly informational (<c>imprintAvailable: false</c>);
/// - Zero-allocation disabled hot path and idempotent <see cref="Dispose"/>.
/// </summary>
public sealed class CurrencyEngine : IDisposable
{
    const string RefusalGroupBlocked = "Currency group blocked by server rule.";
    const string RefusalVaalFlaskBlocked = "Vaal Orb on flasks blocked by server rule.";
    const string RefusalVaalMapBlocked = "Vaal Orb on maps blocked by server rule.";
    const string RefusalSixLinkProtected = "Target has a six-link protected by server rule.";

    readonly Action<string> _log;
    readonly object _gate = new();

    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    IDisposable? _refusalSubscription;
    string _ownerId = "balance-studio";
    long _activationGen;
    int _activeFlag;
    int _disposed;

    ActiveRuleIndex? _activeIndex;
    CachedCatalogMeta? _cachedMeta;

    internal Action? BeforeCommitHook { get; set; }

    public CurrencyEngine(Action<string> log)
    {
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Zero-allocation hot-path status check when disabled.</summary>
    public bool HasActiveOverrides => Volatile.Read(ref _activeFlag) != 0;

    internal bool IsSubscribed
    {
        get
        {
            lock (_gate)
                return _refusalSubscription is not null;
        }
    }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(CurrencyEngine));
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _ownerId = v14Engine.OwnerId;
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachCurrency(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = CurrencyConfig.SectionSlug,
        ParentTab = "crafting",
        PresetScope = "crafting",
        TargetKey = "v1432",
        TitleRu = "Правила применения валют",
        TitleEn = "Currency permissions",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Currency",
        DefaultConfig = static () => CurrencyConfig.DefaultJsonElement,
        Validate = CurrencyConfig.ValidateStatic,
        IsActive = static el => CurrencyConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap, ru: true),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildCurrencyMetaFromContext(ctx, snap, this),
        DescribeChange = static el => CurrencyConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => CurrencyConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(CurrencyEngine));
        if (!CurrencyConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid currency permissions configuration.");

        if (!parsed.HasRefusals)
            return new PreparedPlan(parsed, null);

        var idx = BuildActiveIndex(parsed);
        return new PreparedPlan(parsed, idx);
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(CurrencyEngine));
        var plan = prepared as PreparedPlan ?? new PreparedPlan(CurrencyConfig.Default, null);

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(CurrencyEngine));
            _ownerId = string.IsNullOrWhiteSpace(ownerId) ? _ownerId : ownerId;

            var prevIndex = _activeIndex;
            bool prevActive = _activeFlag != 0;

            try
            {
                BeforeCommitHook?.Invoke();
                if (plan.Index is not null)
                {
                    Volatile.Write(ref _activeIndex, plan.Index);
                    Volatile.Write(ref _activeFlag, 1);
                    if (_refusalSubscription is null)
                        _refusalSubscription = GameEvents.CurrencyRefusal.Add(_ownerId, OnCurrencyRefusal);
                }
                else
                {
                    Volatile.Write(ref _activeIndex, null);
                    Volatile.Write(ref _activeFlag, 0);
                    DisposeSubscriptionLocked();
                }
            }
            catch
            {
                Volatile.Write(ref _activeIndex, prevIndex);
                Volatile.Write(ref _activeFlag, prevActive ? 1 : 0);
                if (prevIndex is not null && _refusalSubscription is null)
                {
                    try { _refusalSubscription = GameEvents.CurrencyRefusal.Add(_ownerId, OnCurrencyRefusal); }
                    catch (Exception rbEx) { _log($"[v14-currency] rollback resubscribe failed: {rbEx.Message}"); }
                }
                else if (prevIndex is null)
                {
                    DisposeSubscriptionLocked();
                }
                throw;
            }

            long gen = Interlocked.Increment(ref _activationGen);
            return new ActivationHandle(this, gen);
        }
    }

    void DeactivateIfGeneration(long gen)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _activationGen) != gen) return;
            Volatile.Write(ref _activeIndex, null);
            Volatile.Write(ref _activeFlag, 0);
            DisposeSubscriptionLocked();
        }
    }

    void DisposeSubscriptionLocked()
    {
        var sub = Interlocked.Exchange(ref _refusalSubscription, null);
        if (sub is null) return;
        try { sub.Dispose(); }
        catch (Exception ex) { _log($"[v14-currency] unsubscribe failed: {ex.Message}"); }
    }

    /// <summary>
    /// Gateway <c>GameEvents.CurrencyRefusal</c> callback (shared by preview and real currency use).
    /// Zero allocations on disabled and non-matching paths.
    /// </summary>
    string? OnCurrencyRefusal(Player player, Item target, uint currencyTypeHash)
    {
        if (Volatile.Read(ref _activeFlag) == 0)
            return null;
        var idx = Volatile.Read(ref _activeIndex);
        if (idx is null)
            return null;
        ItemCatalog? catalog = null;
        try { catalog = Game.ItemsFor(player); }
        catch { catalog = TryGetProgramItems(); }
        return Evaluate(idx, target, currencyTypeHash, catalog);
    }

    /// <summary>Pure shared predicate for both preview and live application checks.</summary>
    internal string? CheckRefusal(Item target, uint currencyTypeHash, ItemCatalog? catalog = null)
    {
        if (Volatile.Read(ref _activeFlag) == 0)
            return null;
        var idx = Volatile.Read(ref _activeIndex);
        if (idx is null)
            return null;
        return Evaluate(idx, target, currencyTypeHash, catalog ?? TryGetProgramItems());
    }

    public static bool HasSixLink(Item target)
    {
        var links = target.Links;
        if (links is null || links.Count == 0) return false;
        for (int i = 0; i < links.Count; i++)
        {
            if (links[i] == 6) return true;
        }
        return false;
    }

    static string? Evaluate(ActiveRuleIndex idx, Item target, uint currencyTypeHash, ItemCatalog? catalog)
    {
        if (idx.BlockedHashes.Contains(currencyTypeHash))
            return RefusalGroupBlocked;

        if (idx.VaalOrbHash != 0 && currencyTypeHash == idx.VaalOrbHash)
        {
            if (idx.DenyVaalFlask && HasComponent(target.Components, "Flask"))
                return RefusalVaalFlaskBlocked;

            if (idx.DenyVaalMap && IsTargetMap(target, catalog))
                return RefusalVaalMapBlocked;
        }

        if (idx.ProtectSixLink && idx.SixLinkHashes.Contains(currencyTypeHash) && HasSixLink(target))
            return RefusalSixLinkProtected;

        return null;
    }

    static bool HasComponent(IReadOnlyList<string>? components, string name)
    {
        if (components is null) return false;
        for (int i = 0; i < components.Count; i++)
        {
            if (string.Equals(components[i], name, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    static bool IsTargetMap(Item target, ItemCatalog? catalog)
    {
        if (HasComponent(target.Components, "Map") || HasComponent(target.Components, "MapKey"))
            return true;
        var targetType = catalog?.ByHash(target.TypeHash);
        return targetType is not null && CurrencyEffects.IsMap(target, targetType);
    }

    static ActiveRuleIndex BuildActiveIndex(CurrencyConfig cfg)
    {
        var catalog = TryGetProgramItems();
        var deniedSet = new HashSet<string>(cfg.Deny, StringComparer.Ordinal);
        var blockedHashes = new HashSet<uint>();
        bool denyVaalFlask = deniedSet.Contains(CurrencyConfig.GroupVaalFlask);
        bool denyVaalMap = deniedSet.Contains(CurrencyConfig.GroupVaalMap);

        foreach (var group in CurrencyConfig.Groups)
        {
            if (group.Key is CurrencyConfig.GroupVaalFlask or CurrencyConfig.GroupVaalMap)
                continue;
            if (!deniedSet.Contains(group.Key))
                continue;
            foreach (string id in group.MemberIds)
            {
                if (IsRetiredSafe(id)) continue;
                uint hash = ResolveHash(catalog, id);
                if (hash != 0)
                    blockedHashes.Add(hash);
            }
        }

        uint vaalOrbHash = 0;
        if ((denyVaalFlask || denyVaalMap) && !IsRetiredSafe(CurrencyEffects.VaalOrb))
            vaalOrbHash = ResolveHash(catalog, CurrencyEffects.VaalOrb);

        var sixLinkHashes = new HashSet<uint>();
        if (cfg.ProtectSixLink)
        {
            foreach (string id in CurrencyConfig.SixLinkProtectedIds)
            {
                if (IsRetiredSafe(id)) continue;
                uint hash = ResolveHash(catalog, id);
                if (hash != 0)
                    sixLinkHashes.Add(hash);
            }
        }

        return new ActiveRuleIndex(
            blockedHashes.ToImmutableHashSet(),
            denyVaalFlask,
            denyVaalMap,
            vaalOrbHash,
            cfg.ProtectSixLink,
            sixLinkHashes.ToImmutableHashSet());
    }

    static uint ResolveHash(ItemCatalog? catalog, string id)
    {
        if (catalog?.ById(id) is { Supported: true } bt)
            return bt.Hash;
        try { return ItemCatalog.ComputeHash32(id); }
        catch { return 0; }
    }

    static bool IsRetiredSafe(string id)
    {
        try { return ItemDrops.IsRetired(id); }
        catch { return false; }
    }

    static ItemCatalog? TryGetProgramItems()
    {
        try { return Program.Items; }
        catch { return null; }
    }

    static int CurrentDataRevision()
    {
        try { return GameData.Current.Revision; }
        catch { return -1; }
    }

    CachedCatalogMeta GetOrBuildCatalogMeta()
    {
        int rev = CurrentDataRevision();
        var cached = Volatile.Read(ref _cachedMeta);
        if (cached is not null && cached.Revision == rev)
            return cached;

        var catalog = TryGetProgramItems();
        var groupEntries = new List<CachedGroupMeta>(CurrencyConfig.Groups.Length);

        foreach (var group in CurrencyConfig.Groups)
        {
            var members = new List<CurrencyMemberDto>(group.MemberIds.Length);
            int availableCount = 0;
            foreach (string id in group.MemberIds)
            {
                var bt = catalog?.ById(id);
                bool retired = IsRetiredSafe(id);
                bool avail = catalog is not null && bt is { Supported: true } && !retired;
                if (avail) availableCount++;
                string displayName = bt is not null && !string.IsNullOrWhiteSpace(bt.Name)
                    ? bt.Name
                    : FriendlyCurrencyFallback(id);
                members.Add(new CurrencyMemberDto(displayName, avail));
            }
            groupEntries.Add(new CachedGroupMeta(group, availableCount > 0, availableCount, [.. members]));
        }

        int sixLinkAvail = 0;
        if (catalog is not null)
        {
            foreach (string id in CurrencyConfig.SixLinkProtectedIds)
            {
                if (!IsRetiredSafe(id) && catalog.ById(id) is { Supported: true })
                    sixLinkAvail++;
            }
        }

        var next = new CachedCatalogMeta(rev, [.. groupEntries], sixLinkAvail > 0, sixLinkAvail);
        Volatile.Write(ref _cachedMeta, next);
        return next;
    }

    static string FriendlyCurrencyFallback(string id) => id switch
    {
        CurrencyEffects.LesserEldritchIchor => "Lesser Eldritch Ichor",
        CurrencyEffects.GreaterEldritchIchor => "Greater Eldritch Ichor",
        CurrencyEffects.GrandEldritchIchor => "Grand Eldritch Ichor",
        CurrencyEffects.ExceptionalEldritchIchor => "Exceptional Eldritch Ichor",
        CurrencyEffects.LesserEldritchEmber => "Lesser Eldritch Ember",
        CurrencyEffects.GreaterEldritchEmber => "Greater Eldritch Ember",
        CurrencyEffects.GrandEldritchEmber => "Grand Eldritch Ember",
        CurrencyEffects.ExceptionalEldritchEmber => "Exceptional Eldritch Ember",
        CurrencyEffects.EldritchChaosOrb => "Eldritch Chaos Orb",
        CurrencyEffects.EldritchExaltedOrb => "Eldritch Exalted Orb",
        CurrencyEffects.EldritchAnnulmentOrb => "Eldritch Orb of Annulment",
        CurrencyEffects.OrbOfConflict => "Orb of Conflict",
        CurrencyEffects.OrbOfDominance => "Orb of Dominance",
        CurrencyEffects.FracturingOrb => "Fracturing Orb",
        CurrencyEffects.ReflectingMist => "Reflecting Mist",
        CurrencyEffects.TaintedChaosOrb => "Tainted Chaos Orb",
        CurrencyEffects.TaintedExaltedOrb => "Tainted Exalted Orb",
        CurrencyEffects.TaintedChromaticOrb => "Tainted Chromatic Orb",
        CurrencyEffects.TaintedOrbOfFusing => "Tainted Orb of Fusing",
        CurrencyEffects.TaintedJewellersOrb => "Tainted Jeweller's Orb",
        CurrencyEffects.TaintedArmourersScrap => "Tainted Armourer's Scrap",
        CurrencyEffects.TaintedBlacksmithsWhetstone => "Tainted Blacksmith's Whetstone",
        CurrencyEffects.TaintedCatalyst => "Tainted Catalyst",
        CurrencyEffects.TaintedMythicOrb => "Tainted Mythic Orb",
        CurrencyEffects.TaintedDivineTeardrop => "Tainted Divine Teardrop",
        VaalCorruption.VolatileOrb => "Volatile Vaal Orb",
        CurrencyEffects.VaalOrb => "Vaal Orb",
        _ => "Currency",
    };

    public object BuildMeta(BalanceSnapshot snapshot, bool ru)
    {
        var cfg = CurrencyConfig.ReadFromV14(snapshot.EffectiveV14);
        var meta = GetOrBuildCatalogMeta();
        var denied = new HashSet<string>(cfg.Deny, StringComparer.Ordinal);

        var rows = new CurrencyGroupRowDto[meta.Groups.Length];
        for (int i = 0; i < meta.Groups.Length; i++)
        {
            var gm = meta.Groups[i];
            rows[i] = new CurrencyGroupRowDto(
                Group: gm.Descriptor.Key,
                Category: gm.Descriptor.Category,
                Label: ru ? gm.Descriptor.LabelRu : gm.Descriptor.LabelEn,
                Description: ru ? gm.Descriptor.DescRu : gm.Descriptor.DescEn,
                Available: gm.Available,
                Blocked: cfg.Enabled && denied.Contains(gm.Descriptor.Key),
                ItemCount: gm.Members.Length,
                AvailableCount: gm.AvailableCount,
                Members: gm.Members);
        }

        return new
        {
            Rows = rows,
            SkillCoinConflict = Program.ServerMods.IsLoaded("qolcheats"),
            SkillCoinIcons = new[] { MirageRestoredEngine.CoinPowerRedId, MirageRestoredEngine.CoinSkillGreenId,
                MirageRestoredEngine.CoinKnowledgeBlueId }.Select(id => IconCatalog.ByBaseId(id)).ToArray(),
            SkillCoinMinLevel = snapshot.EffectiveMirageRestored.MinGemLevelForWishCoin,
            SixLinkSupported = meta.SixLinkSupported,
            SixLinkCount = meta.SixLinkCount,
            ImprintAvailable = false,
            ImprintName = ru ? "Вечная сфера" : "Eternal Orb",
            ImprintStatus = ru ? "Слепок недоступен" : "Imprint unavailable",
        };
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        IDisposable? reg;
        V14Engine? v14;
        lock (_gate)
        {
            Volatile.Write(ref _activeIndex, null);
            Volatile.Write(ref _activeFlag, 0);
            DisposeSubscriptionLocked();
            Volatile.Write(ref _cachedMeta, null);
            reg = _v14Registration;
            _v14Registration = null;
            v14 = _attachedV14;
            _attachedV14 = null;
        }
        v14?.DetachCurrency(this);
        try { reg?.Dispose(); }
        catch { }
    }

    sealed record PreparedPlan(CurrencyConfig Config, ActiveRuleIndex? Index);

    sealed record ActiveRuleIndex(
        ImmutableHashSet<uint> BlockedHashes,
        bool DenyVaalFlask,
        bool DenyVaalMap,
        uint VaalOrbHash,
        bool ProtectSixLink,
        ImmutableHashSet<uint> SixLinkHashes);

    sealed record CachedGroupMeta(
        CurrencyConfig.GroupDescriptor Descriptor,
        bool Available,
        int AvailableCount,
        CurrencyMemberDto[] Members);

    sealed record CachedCatalogMeta(
        int Revision,
        CachedGroupMeta[] Groups,
        bool SixLinkSupported,
        int SixLinkCount);

    sealed class ActivationHandle(CurrencyEngine owner, long gen) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                owner.DeactivateIfGeneration(gen);
        }
    }
}
