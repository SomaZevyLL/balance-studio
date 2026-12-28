using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record MapOrbTierMetaDto(
    int Tier,
    int Generic,
    int Legacy,
    int HorizonAlternatives,
    string GenericName,
    bool UpgradePossible);

/// <summary>
/// V14-33 Map orbs engine (F-profile section <c>"maporbs"</c>):
/// - Registers <c>GameEvents.ItemCurrencyEffect</c> strictly when enabled with <c>upgrade</c> or <c>horizonLegacy</c>;
/// - Precomputes per-<see cref="ItemCatalog"/> immutable indexes for exact <c>MapKeyTier1..16</c> (1 generic key per tier,
///   excluding special keys) and legacy named map bases from <c>items.All</c>, always filtering <c>!ItemDrops.IsRetired(t.Id)</c>;
/// - Harbinger's Orb upgrades only clean normal identified generic map keys below <c>maxTier</c>, preserving ItemLevel;
/// - Orb of Horizons rerolls only clean normal identified legacy named maps within the same tier (blocked on generic keys);
/// - Pure functions guarantee identical preview (Hinekora's Lock) and live crafting results with the same RNG;
/// - Zero-allocation disabled hot path and idempotent <see cref="Dispose"/>.
/// </summary>
public sealed class MapOrbsEngine : IDisposable
{
    readonly Action<string> _log;
    readonly object _gate = new();

    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    IDisposable? _effectSubscription;
    string _ownerId = "balance-studio";
    long _activationGen;
    int _activeFlag;
    int _disposed;

    MapOrbsConfig _activeConfig = MapOrbsConfig.Default;
    readonly ConditionalWeakTable<ItemCatalog, CachedMapIndex> _catalogIndexes = new();

    internal Func<MapDevice?>? MapDevicesProvider { get; set; }
    internal Action? BeforeCommitHook { get; set; }

    public MapOrbsEngine(Action<string> log)
    {
        _log = log;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Zero-allocation hot-path check when disabled.</summary>
    public bool HasActiveOverrides => Volatile.Read(ref _activeFlag) != 0;

    internal bool IsSubscribed
    {
        get
        {
            lock (_gate)
                return _effectSubscription is not null;
        }
    }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(MapOrbsEngine));
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _ownerId = v14Engine.OwnerId;
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachMapOrbs(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = MapOrbsConfig.SectionSlug,
        ParentTab = "crafting",
        PresetScope = "crafting",
        TargetKey = "v1433",
        TitleRu = "Сферы карт",
        TitleEn = "Map orbs",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14MapOrbs",
        DefaultConfig = static () => MapOrbsConfig.DefaultJsonElement,
        Validate = MapOrbsConfig.ValidateStatic,
        IsActive = static el => MapOrbsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap, ru: true),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildMapOrbsMetaFromContext(ctx, snap, this),
        DescribeChange = static el => MapOrbsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => MapOrbsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(MapOrbsEngine));
        if (!MapOrbsConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid map orbs configuration.");
        return parsed;
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(MapOrbsEngine));
        var nextCfg = prepared as MapOrbsConfig ?? MapOrbsConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(MapOrbsEngine));
            _ownerId = string.IsNullOrWhiteSpace(ownerId) ? _ownerId : ownerId;

            var prevCfg = _activeConfig;
            bool prevActive = _activeFlag != 0;

            try
            {
                BeforeCommitHook?.Invoke();
                Volatile.Write(ref _activeConfig, nextCfg);
                if (nextCfg.HasActiveEffect)
                {
                    Volatile.Write(ref _activeFlag, 1);
                    if (_effectSubscription is null)
                        _effectSubscription = GameEvents.ItemCurrencyEffect.Add(_ownerId, OnItemCurrencyEffect);
                }
                else
                {
                    Volatile.Write(ref _activeFlag, 0);
                    DisposeSubscriptionLocked();
                }
            }
            catch
            {
                Volatile.Write(ref _activeConfig, prevCfg);
                Volatile.Write(ref _activeFlag, prevActive ? 1 : 0);
                if (prevActive && _effectSubscription is null)
                {
                    try { _effectSubscription = GameEvents.ItemCurrencyEffect.Add(_ownerId, OnItemCurrencyEffect); }
                    catch (Exception rbEx) { _log($"[v14-maporbs] rollback resubscribe failed: {rbEx.Message}"); }
                }
                else if (!prevActive)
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
            Volatile.Write(ref _activeConfig, MapOrbsConfig.Default);
            Volatile.Write(ref _activeFlag, 0);
            DisposeSubscriptionLocked();
        }
    }

    void DisposeSubscriptionLocked()
    {
        var sub = Interlocked.Exchange(ref _effectSubscription, null);
        if (sub is null) return;
        try { sub.Dispose(); }
        catch (Exception ex) { _log($"[v14-maporbs] unsubscribe failed: {ex.Message}"); }
    }

    Func<Item, Random, Item?>? OnItemCurrencyEffect(Player player, ItemCatalog.BaseType currencyType)
    {
        if (Volatile.Read(ref _activeFlag) == 0)
            return null;
        var cfg = Volatile.Read(ref _activeConfig);
        if (!cfg.HasActiveEffect)
            return null;

        if (cfg.Upgrade && string.Equals(currencyType.Id, MapOrbsConfig.UpgradeMapTierId, StringComparison.Ordinal))
        {
            ItemCatalog catalog = ResolveCatalogForPlayer(player);
            int maxTier = cfg.MaxTier;
            var index = GetOrBuildIndex(catalog);
            return (target, rng) => ApplyUpgradeTier(target, rng, index, maxTier);
        }

        if (cfg.HorizonLegacy && string.Equals(currencyType.Id, MapOrbsConfig.RerollMapTypeId, StringComparison.Ordinal))
        {
            ItemCatalog catalog = ResolveCatalogForPlayer(player);
            var index = GetOrBuildIndex(catalog);
            return (target, rng) => ApplyHorizonLegacy(target, rng, index);
        }

        return null;
    }

    internal Func<Item, Random, Item?>? ResolveEffectForCatalog(ItemCatalog catalog, ItemCatalog.BaseType currencyType)
    {
        if (Volatile.Read(ref _activeFlag) == 0)
            return null;
        var cfg = Volatile.Read(ref _activeConfig);
        if (!cfg.HasActiveEffect)
            return null;

        if (cfg.Upgrade && string.Equals(currencyType.Id, MapOrbsConfig.UpgradeMapTierId, StringComparison.Ordinal))
        {
            int maxTier = cfg.MaxTier;
            var index = GetOrBuildIndex(catalog);
            return (target, rng) => ApplyUpgradeTier(target, rng, index, maxTier);
        }

        if (cfg.HorizonLegacy && string.Equals(currencyType.Id, MapOrbsConfig.RerollMapTypeId, StringComparison.Ordinal))
        {
            var index = GetOrBuildIndex(catalog);
            return (target, rng) => ApplyHorizonLegacy(target, rng, index);
        }

        return null;
    }

    static bool IsCleanNormalIdentifiedMap(Item target) =>
        target.Rarity == ItemRarity.Normal
        && target.Identified
        && !target.Corrupted
        && !target.Mirrored
        && target.Influences == ItemInfluence.None
        && string.IsNullOrEmpty(target.Note)
        && target.Mods.Count == 0
        && target.Sockets.Count == 0;

    static Item? ApplyUpgradeTier(Item target, Random rng, CachedMapIndex index, int maxTier)
    {
        if (!IsCleanNormalIdentifiedMap(target))
            return null;
        if (!index.GenericHashToTier.TryGetValue(target.TypeHash, out int tier))
            return null;
        if (tier >= maxTier || tier >= 16)
            return null;
        if (!index.GenericKeysByTier.TryGetValue(tier + 1, out var next) || !next.Supported || IsRetiredSafe(next.Id))
            return null;
        return ItemCatalog.Create(next, random: rng) with { ItemLevel = target.ItemLevel };
    }

    static Item? ApplyHorizonLegacy(Item target, Random rng, CachedMapIndex index)
    {
        if (!IsCleanNormalIdentifiedMap(target))
            return null;
        // Explicitly blocked on generic MapKeyTier* bases.
        if (index.GenericHashToTier.ContainsKey(target.TypeHash))
            return null;
        if (index.MapDevices is null)
            return null;
        var area = index.MapDevices.AreaOf(target.TypeHash);
        if (area is null || !area.IsMapArea || area.IsUniqueMapArea)
            return null;
        if (!index.LegacyByTier.TryGetValue(area.Tier, out var pool) || pool.Length <= 1)
            return null;

        int altCount = 0;
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i].Hash != target.TypeHash)
                altCount++;
        }
        if (altCount == 0)
            return null;

        int pick = rng.Next(altCount);
        int seen = 0;
        for (int i = 0; i < pool.Length; i++)
        {
            var candidate = pool[i];
            if (candidate.Hash == target.TypeHash) continue;
            if (seen == pick)
            {
                if (!candidate.Supported || IsRetiredSafe(candidate.Id))
                    return null;
                return ItemCatalog.Create(candidate, random: rng) with { ItemLevel = target.ItemLevel };
            }
            seen++;
        }
        return null;
    }

    CachedMapIndex GetOrBuildIndex(ItemCatalog catalog)
    {
        int rev = CurrentDataRevision();
        var mapDevices = MapDevicesProvider is not null ? MapDevicesProvider() : TryGetGameMapDevices();

        if (_catalogIndexes.TryGetValue(catalog, out var existing)
            && existing.DataRevision == rev
            && ReferenceEquals(existing.MapDevices, mapDevices))
        {
            return existing;
        }

        var built = BuildIndex(catalog, mapDevices, rev);
        _catalogIndexes.AddOrUpdate(catalog, built);
        return built;
    }

    static CachedMapIndex BuildIndex(ItemCatalog catalog, MapDevice? mapDevices, int rev)
    {
        var genericByTier = new Dictionary<int, ItemCatalog.BaseType>();
        var genericHashToTier = new Dictionary<uint, int>();

        for (int tier = 1; tier <= 16; tier++)
        {
            string id = MapOrbsConfig.GenericMapKeyPrefix + tier;
            if (IsRetiredSafe(id)) continue;
            var bt = catalog.ById(id);
            if (bt is not { Supported: true }) continue;
            genericByTier[tier] = bt;
            genericHashToTier[bt.Hash] = tier;
        }

        var legacyBuckets = new Dictionary<int, List<ItemCatalog.BaseType>>();
        if (mapDevices is not null)
        {
            foreach (var bt in catalog.All)
            {
                if (!bt.Supported || IsRetiredSafe(bt.Id)) continue;
                if (genericHashToTier.ContainsKey(bt.Hash)) continue;
                if (bt.Id.StartsWith("Metadata/Items/Maps/MapKey", StringComparison.Ordinal)) continue;
                var area = mapDevices.AreaOf(bt.Hash);
                if (area is null || !area.IsMapArea || area.IsUniqueMapArea) continue;
                if (area.Tier is < 1 or > 16) continue;
                if (!legacyBuckets.TryGetValue(area.Tier, out var bucket))
                {
                    bucket = [];
                    legacyBuckets[area.Tier] = bucket;
                }
                bucket.Add(bt);
            }
        }

        var legacyImmutable = new Dictionary<int, ImmutableArray<ItemCatalog.BaseType>>(legacyBuckets.Count);
        foreach (var (tier, list) in legacyBuckets)
        {
            list.Sort(static (a, b) => a.Hash.CompareTo(b.Hash));
            legacyImmutable[tier] = [.. list];
        }

        return new CachedMapIndex(
            rev,
            mapDevices,
            genericByTier.ToImmutableDictionary(),
            genericHashToTier.ToImmutableDictionary(),
            legacyImmutable.ToImmutableDictionary());
    }

    static ItemCatalog ResolveCatalogForPlayer(Player player)
    {
        try { return Game.ItemsFor(player); }
        catch { return Program.Items; }
    }

    static ItemCatalog? TryGetProgramItems()
    {
        try { return Program.Items; }
        catch { return null; }
    }

    static MapDevice? TryGetGameMapDevices()
    {
        try { return ReadGameMapDevices(); }
        catch { return null; }
    }

    static MapDevice? ReadGameMapDevices() => Game.MapDevices;

    static bool IsRetiredSafe(string id)
    {
        try { return ItemDrops.IsRetired(id); }
        catch { return false; }
    }

    static int CurrentDataRevision()
    {
        try { return GameData.Current.Revision; }
        catch { return -1; }
    }

    public object BuildMeta(BalanceSnapshot snapshot, bool ru)
    {
        var cfg = MapOrbsConfig.ReadFromV14(snapshot.EffectiveV14);
        var catalog = TryGetProgramItems();
        bool upgradeOrbAvail = catalog is not null
            && !IsRetiredSafe(MapOrbsConfig.UpgradeMapTierId)
            && catalog.ById(MapOrbsConfig.UpgradeMapTierId) is { Supported: true };
        bool horizonOrbAvail = catalog is not null
            && !IsRetiredSafe(MapOrbsConfig.RerollMapTypeId)
            && catalog.ById(MapOrbsConfig.RerollMapTypeId) is { Supported: true };

        var index = catalog is not null ? GetOrBuildIndex(catalog) : null;
        var tiers = new MapOrbTierMetaDto[16];
        for (int tier = 1; tier <= 16; tier++)
        {
            int genericCount = 0;
            string genericName = ru ? $"Карта (ур. {tier})" : $"Map (Tier {tier})";
            if (index is not null && index.GenericKeysByTier.TryGetValue(tier, out var g))
            {
                genericCount = 1;
                if (!string.IsNullOrWhiteSpace(g.Name))
                    genericName = g.Name;
            }
            int legacyCount = index is not null && index.LegacyByTier.TryGetValue(tier, out var l) ? l.Length : 0;
            bool nextExists = tier < 16 && tier < cfg.MaxTier && index is not null && index.GenericKeysByTier.ContainsKey(tier + 1);
            tiers[tier - 1] = new MapOrbTierMetaDto(
                Tier: tier,
                Generic: genericCount,
                Legacy: legacyCount,
                HorizonAlternatives: legacyCount > 1 ? legacyCount - 1 : 0,
                GenericName: genericName,
                UpgradePossible: genericCount == 1 && nextExists);
        }

        return new
        {
            Available = upgradeOrbAvail || horizonOrbAvail,
            UpgradeOrbAvailable = upgradeOrbAvail,
            HorizonOrbAvailable = horizonOrbAvail,
            Tiers = tiers,
            Note = ru
                ? "Смена на общий ключ карты отключена. Карта T16 не превращается в особый ключ."
                : "Orb of Horizons on generic map keys is blocked. Tier 16 keys never turn into special keys.",
        };
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        IDisposable? reg;
        V14Engine? v14;
        lock (_gate)
        {
            Volatile.Write(ref _activeConfig, MapOrbsConfig.Default);
            Volatile.Write(ref _activeFlag, 0);
            DisposeSubscriptionLocked();
            _catalogIndexes.Clear();
            reg = _v14Registration;
            _v14Registration = null;
            v14 = _attachedV14;
            _attachedV14 = null;
        }
        v14?.DetachMapOrbs(this);
        try { reg?.Dispose(); }
        catch { }
    }

    sealed record CachedMapIndex(
        int DataRevision,
        MapDevice? MapDevices,
        ImmutableDictionary<int, ItemCatalog.BaseType> GenericKeysByTier,
        ImmutableDictionary<uint, int> GenericHashToTier,
        ImmutableDictionary<int, ImmutableArray<ItemCatalog.BaseType>> LegacyByTier);

    sealed class ActivationHandle(MapOrbsEngine owner, long gen) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                owner.DeactivateIfGeneration(gen);
        }
    }
}
