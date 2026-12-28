using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record EconomyAdminRowDto(
    string Hour,
    string Base,
    string Label,
    long Picked,
    long Sold,
    long Reward,
    long CraftEvents,
    long GoldDelta,
    string? Tier);

public sealed record EconomyPortalRowDto(
    string Hour,
    string Label,
    long Picked);

/// <summary>
/// V14-41 Economy flows telemetry engine (private F-profile section <c>"flows"</c>).
/// Strictly neutral on defaults: zero event subscriptions, zero timer, zero allocations.
/// When enabled, registers exactly 3 event handlers (<see cref="GameEvents.GroundItemPicked"/>,
/// <see cref="GameEvents.VendorSaleCompleted"/>, <see cref="GameEvents.CurrencyCrafted"/>)
/// plus one 60-second gold sampling timer over active online stashes.
/// Guest portal aggregates require completed UTC hours and at least 5 distinct publicly visible accounts
/// tracked solely via salted opaque hashes (never raw account names).
/// </summary>
public sealed class EconomyEngine : IDisposable
{
    public const int GoldSampleIntervalSeconds = 60;
    public const int PublicAccountThreshold = 5;
    const uint GoldBucketHash = 0xFFFFFFFEu;
    const string GoldBucketId = "gold";

    readonly Action<string> _log;
    readonly Func<DateTimeOffset> _utcNow;
    readonly Func<ItemCatalog?> _catalogProvider;
    readonly Func<string, bool>? _isAccountPubliclyVisible;
    readonly Func<string, double>? _stockWeightLookup;
    readonly byte[] _hashSalt = RandomNumberGenerator.GetBytes(16);
    readonly object _gate = new();
    readonly object _goldLock = new();

    EconomyConfig? _activeConfig;
    HourSlot[] _ring = [];
    int _ringHours;
    Dictionary<string, uint> _prevGoldByStash = new(StringComparer.OrdinalIgnoreCase);
    bool _hasGoldGaps;

    IDisposable? _pickedSub;
    IDisposable? _vendorSub;
    IDisposable? _craftSub;
    Timer? _goldTimer;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    string _ownerId = "balance-studio";
    long _activationGen;
    int _disposed;

    public EconomyEngine(
        Action<string> log,
        Func<DateTimeOffset>? utcNow = null,
        Func<ItemCatalog?>? catalogProvider = null,
        Func<string, bool>? isAccountPubliclyVisible = null,
        Func<string, double>? stockWeightLookup = null)
    {
        _log = log;
        _utcNow = utcNow ?? (static () => DateTimeOffset.UtcNow);
        _catalogProvider = catalogProvider ?? TryGetProgramItems;
        _isAccountPubliclyVisible = isAccountPubliclyVisible;
        _stockWeightLookup = stockWeightLookup;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;
    public bool IsActive => Volatile.Read(ref _activeConfig) is not null;
    public bool IsPublishing => Volatile.Read(ref _activeConfig) is { Enabled: true, Publish: true };
    public bool HasGoldTimer => Volatile.Read(ref _goldTimer) is not null;

    public int SubscriptionCount
    {
        get
        {
            lock (_gate)
            {
                return (_pickedSub is not null ? 1 : 0)
                    + (_vendorSub is not null ? 1 : 0)
                    + (_craftSub is not null ? 1 : 0);
            }
        }
    }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(EconomyEngine));
        _ownerId = v14Engine.OwnerId;
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachEconomy(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = EconomyConfig.SectionSlug,
        ParentTab = "gamba",
        PresetScope = "gamba",
        TargetKey = "v1441",
        TitleRu = "Баланс находок",
        TitleEn = "Economy flows",
        Kind = V14SheetKind.F,
        IsPrivate = true,
        PublishRules = false,
        AllowSettingsRevision = true,
        CompatibilitySubsystem = "v14Flows",
        DefaultConfig = static () => EconomyConfig.DefaultJsonElement,
        Validate = EconomyConfig.Validate,
        IsActive = static el => EconomyConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildAdminMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildEconomyMetaFromContext(ctx, snap, this),
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        _ = ownerId;
        if (IsDisposed) throw new ObjectDisposedException(nameof(EconomyEngine));
        if (!EconomyConfig.TryParse(config, strict: true, out var cfg, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid economy flows configuration.");
        return cfg;
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(EconomyEngine));
        var cfg = prepared as EconomyConfig ?? EconomyConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(EconomyEngine));
            _ownerId = string.IsNullOrWhiteSpace(ownerId) ? _ownerId : ownerId;

            if (cfg.HasActiveEffect)
            {
                ResetRingLocked(cfg.Hours);
                Volatile.Write(ref _activeConfig, cfg);
                EnsureSubscriptionsAndTimerLocked();
            }
            else
            {
                Volatile.Write(ref _activeConfig, null);
                DisposeSubscriptionsAndTimerLocked();
                ResetRingLocked(0);
            }

            long gen = Interlocked.Increment(ref _activationGen);
            return new ActivationHandle(this, gen);
        }
    }

    void ResetRingLocked(int hours)
    {
        if (hours <= 0)
        {
            _ring = [];
            _ringHours = 0;
        }
        else
        {
            var next = new HourSlot[hours];
            for (int i = 0; i < hours; i++)
                next[i] = new HourSlot();
            _ring = next;
            _ringHours = hours;
        }

        lock (_goldLock)
        {
            _prevGoldByStash.Clear();
            _hasGoldGaps = false;
        }
    }

    void EnsureSubscriptionsAndTimerLocked()
    {
        _pickedSub ??= GameEvents.GroundItemPicked.Add(_ownerId, OnGroundItemPicked);
        _vendorSub ??= GameEvents.VendorSaleCompleted.Add(_ownerId, OnVendorSaleCompleted);
        _craftSub ??= GameEvents.CurrencyCrafted.Add(_ownerId, OnCurrencyCrafted);
        if (_goldTimer is null)
        {
            var period = TimeSpan.FromSeconds(GoldSampleIntervalSeconds);
            var timer = new Timer(OnGoldTimerTick, null, period, period);
            Volatile.Write(ref _goldTimer, timer);
        }
    }

    void DisposeSubscriptionsAndTimerLocked()
    {
        var timer = Interlocked.Exchange(ref _goldTimer, null);
        try { timer?.Dispose(); } catch { }

        DisposeOne(ref _pickedSub);
        DisposeOne(ref _vendorSub);
        DisposeOne(ref _craftSub);
    }

    static void DisposeOne(ref IDisposable? sub)
    {
        var taken = Interlocked.Exchange(ref sub, null);
        if (taken is null) return;
        try { taken.Dispose(); } catch { }
    }

    void DeactivateIfGeneration(long gen)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _activationGen) != gen) return;
            Volatile.Write(ref _activeConfig, null);
            DisposeSubscriptionsAndTimerLocked();
            ResetRingLocked(0);
        }
    }

    void OnGoldTimerTick(object? state)
    {
        _ = state;
        if (IsDisposed || Volatile.Read(ref _activeConfig) is null)
            return;
        try
        {
            SampleGoldOnce(overrideSamples: null);
        }
        catch (Exception ex)
        {
            _log($"[v14-flows] gold sample failed: {ex.Message}");
        }
    }

    Task OnGroundItemPicked(Player player, Item item, int quantity)
    {
        HandleGroundItemPicked(player?.Character?.Account, item, quantity);
        return Task.CompletedTask;
    }

    Task OnVendorSaleCompleted(Player player, IReadOnlyList<InventoryItem> offered, IReadOnlyList<Item> rewards)
    {
        _ = player;
        HandleVendorSaleCompleted(offered, rewards);
        return Task.CompletedTask;
    }

    void OnCurrencyCrafted(CurrencyCraftedContext ctx)
    {
        HandleCurrencyCrafted(ctx);
    }

    internal void HandleGroundItemPicked(string? account, Item? item, int quantity)
    {
        var cfg = Volatile.Read(ref _activeConfig);
        if (cfg is null || item is null || quantity <= 0)
            return;

        var slot = GetCurrentHourSlot(out _);
        if (slot is null) return;

        var catalog = _catalogProvider();
        var bt = catalog?.ByHash(item.TypeHash);
        bool isGold = bt is not null && string.Equals(bt.Id, ItemDrops.GoldId, StringComparison.Ordinal);
        uint bucketKey = isGold ? GoldBucketHash : item.TypeHash;
        string baseId = isGold ? GoldBucketId : (bt?.Id ?? $"hash:{item.TypeHash}");
        string label = isGold ? "Gold" : (bt?.Name ?? baseId);
        double stockWeight = isGold || bt is null ? 0 : (_stockWeightLookup?.Invoke(bt.Id) ?? 0);

        var bucket = slot.GetOrCreate(bucketKey, baseId, label, ResolveTierLabel(bt, stockWeight));
        Interlocked.Add(ref bucket.Picked, quantity);

        if (cfg.Publish && !isGold && !string.IsNullOrWhiteSpace(account)
            && (_isAccountPubliclyVisible is null || _isAccountPubliclyVisible(account)))
        {
            bucket.RecordOpaqueAccount(ComputeOpaqueAccountHash(account));
        }
    }

    internal void HandleVendorSaleCompleted(IReadOnlyList<InventoryItem>? offered, IReadOnlyList<Item>? rewards)
    {
        if (Volatile.Read(ref _activeConfig) is null)
            return;

        var slot = GetCurrentHourSlot(out _);
        if (slot is null) return;

        var catalog = _catalogProvider();
        if (offered is not null)
        {
            for (int i = 0; i < offered.Count; i++)
            {
                var item = offered[i]?.Item;
                if (item is null) continue;
                int qty = item.StackSize > 0 ? item.StackSize : 1;
                var bt = catalog?.ByHash(item.TypeHash);
                bool isGold = bt is not null && string.Equals(bt.Id, ItemDrops.GoldId, StringComparison.Ordinal);
                uint key = isGold ? GoldBucketHash : item.TypeHash;
                string baseId = isGold ? GoldBucketId : (bt?.Id ?? $"hash:{item.TypeHash}");
                string label = isGold ? "Gold" : (bt?.Name ?? baseId);
                var bucket = slot.GetOrCreate(key, baseId, label, ResolveTierLabel(bt, isGold || bt is null ? 0 : (_stockWeightLookup?.Invoke(bt.Id) ?? 0)));
                Interlocked.Add(ref bucket.Sold, qty);
            }
        }

        if (rewards is not null)
        {
            for (int i = 0; i < rewards.Count; i++)
            {
                var item = rewards[i];
                if (item is null) continue;
                int qty = item.StackSize > 0 ? item.StackSize : 1;
                var bt = catalog?.ByHash(item.TypeHash);
                bool isGold = bt is not null && string.Equals(bt.Id, ItemDrops.GoldId, StringComparison.Ordinal);
                uint key = isGold ? GoldBucketHash : item.TypeHash;
                string baseId = isGold ? GoldBucketId : (bt?.Id ?? $"hash:{item.TypeHash}");
                string label = isGold ? "Gold" : (bt?.Name ?? baseId);
                var bucket = slot.GetOrCreate(key, baseId, label, ResolveTierLabel(bt, isGold || bt is null ? 0 : (_stockWeightLookup?.Invoke(bt.Id) ?? 0)));
                Interlocked.Add(ref bucket.Reward, qty);
            }
        }
    }

    internal void HandleCurrencyCrafted(CurrencyCraftedContext? ctx)
    {
        if (Volatile.Read(ref _activeConfig) is null || ctx is null)
            return;
        if (ctx.Preview || ctx.Currency is null)
            return;

        var slot = GetCurrentHourSlot(out _);
        if (slot is null) return;

        var catalog = _catalogProvider();
        var bt = catalog?.ByHash(ctx.CurrencyTypeHash);
        string baseId = bt?.Id ?? $"hash:{ctx.CurrencyTypeHash}";
        string label = bt?.Name ?? baseId;
        var bucket = slot.GetOrCreate(ctx.CurrencyTypeHash, baseId, label, ResolveTierLabel(bt, bt is null ? 0 : (_stockWeightLookup?.Invoke(bt.Id) ?? 0)));
        Interlocked.Increment(ref bucket.CraftEvents);
    }

    internal void SampleGoldOnce(IReadOnlyList<(string StashKey, uint Gold)>? overrideSamples = null)
    {
        if (Volatile.Read(ref _activeConfig) is null)
            return;

        var current = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        if (overrideSamples is not null)
        {
            for (int i = 0; i < overrideSamples.Count; i++)
            {
                var (key, gold) = overrideSamples[i];
                if (!string.IsNullOrWhiteSpace(key))
                    current[key.Trim()] = gold;
            }
        }
        else
        {
            var catalog = _catalogProvider();
            if (catalog is null) return;
            IReadOnlyList<Player> online;
            try { online = StashAdminService.GetOnlinePlayers(); }
            catch { return; }

            var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < online.Count; i++)
            {
                var p = online[i];
                if (p is null) continue;
                string? acc = p.Character?.Account;
                if (string.IsNullOrWhiteSpace(acc)) continue;
                string league;
                try { league = Program.LeagueFor(p)?.Id ?? "Standard"; }
                catch { continue; }
                string stashKey = $"{acc.Trim()}:{league}";
                if (!seenKeys.Add(stashKey))
                    continue;
                try
                {
                    var stash = AccountStash.For(stashKey, catalog);
                    current[stashKey] = stash.Gold;
                }
                catch { }
            }
        }

        long deltaTotal = 0;
        lock (_goldLock)
        {
            // Remove stashes that went offline since the previous sample (forces fresh baseline on return).
            if (_prevGoldByStash.Count > 0)
            {
                List<string>? missing = null;
                foreach (string prevKey in _prevGoldByStash.Keys)
                {
                    if (!current.ContainsKey(prevKey))
                        (missing ??= []).Add(prevKey);
                }
                if (missing is not null)
                {
                    _hasGoldGaps = true;
                    foreach (string k in missing)
                        _prevGoldByStash.Remove(k);
                }
            }

            foreach (var (stashKey, curGold) in current)
            {
                if (_prevGoldByStash.TryGetValue(stashKey, out uint prevGold))
                    deltaTotal += (long)curGold - (long)prevGold;
                _prevGoldByStash[stashKey] = curGold;
            }
        }

        if (deltaTotal == 0) return;
        var slot = GetCurrentHourSlot(out _);
        if (slot is null) return;
        var bucket = slot.GetOrCreate(GoldBucketHash, GoldBucketId, "Gold", tier: null);
        Interlocked.Add(ref bucket.GoldDelta, deltaTotal);
    }

    internal static string? ResolveTierLabel(ItemCatalog.BaseType? bt, double stockWeight)
    {
        _ = bt;
        return DropFeedService.TierLabelForStockWeight(stockWeight);
    }

    ulong ComputeOpaqueAccountHash(string account)
    {
        string norm = account.Trim().ToLowerInvariant();
        byte[] nameBytes = Encoding.UTF8.GetBytes(norm);
        byte[] combined = new byte[_hashSalt.Length + nameBytes.Length];
        _hashSalt.CopyTo(combined, 0);
        nameBytes.CopyTo(combined, _hashSalt.Length);
        Span<byte> digest = stackalloc byte[32];
        SHA256.HashData(combined, digest);
        return BitConverter.ToUInt64(digest[..8]);
    }

    HourSlot? GetCurrentHourSlot(out long hourTicks)
    {
        var now = _utcNow().ToUniversalTime();
        hourTicks = now.Ticks - (now.Ticks % TimeSpan.TicksPerHour);
        var ring = Volatile.Read(ref _ring);
        int hours = Volatile.Read(ref _ringHours);
        if (hours <= 0 || ring.Length == 0)
            return null;
        int idx = (int)(((hourTicks / TimeSpan.TicksPerHour) % hours + hours) % hours);
        var slot = ring[idx];
        slot.EnsureHour(hourTicks);
        return slot;
    }

    public object BuildAdminMeta(BalanceSnapshot snap)
    {
        _ = snap;
        var now = _utcNow().ToUniversalTime();
        long currentHourTicks = now.Ticks - (now.Ticks % TimeSpan.TicksPerHour);
        var cfg = Volatile.Read(ref _activeConfig) ?? EconomyConfig.ReadFromV14(snap.EffectiveV14);
        int hours = Math.Clamp(cfg.Hours, EconomyConfig.MinHours, EconomyConfig.MaxHours);
        long fromTicks = currentHourTicks - TimeSpan.TicksPerHour * (hours - 1);

        var rows = new List<EconomyAdminRowDto>();
        var ring = Volatile.Read(ref _ring);
        for (int i = 0; i < ring.Length; i++)
        {
            var slot = ring[i];
            long slotHour = Volatile.Read(ref slot.HourStartUtcTicks);
            if (slotHour <= 0 || slotHour < fromTicks || slotHour > currentHourTicks)
                continue;
            string hourIso = new DateTimeOffset(slotHour, TimeSpan.Zero).ToString("yyyy-MM-ddTHH:00:00Z");
            foreach (var b in slot.SnapshotBuckets())
            {
                if (b.HourTicks != slotHour) continue;
                rows.Add(new EconomyAdminRowDto(
                    Hour: hourIso,
                    Base: b.BaseId,
                    Label: b.Label,
                    Picked: b.Picked,
                    Sold: b.Sold,
                    Reward: b.Reward,
                    CraftEvents: b.CraftEvents,
                    GoldDelta: b.GoldDelta,
                    Tier: b.Tier));
            }
        }

        rows.Sort(static (a, b) =>
        {
            int hc = StringComparer.Ordinal.Compare(b.Hour, a.Hour);
            return hc != 0 ? hc : StringComparer.Ordinal.Compare(a.Label, b.Label);
        });

        bool gaps;
        lock (_goldLock) gaps = _hasGoldGaps;

        return new
        {
            FromUtc = new DateTimeOffset(fromTicks, TimeSpan.Zero).ToString("yyyy-MM-ddTHH:00:00Z"),
            ToUtc = new DateTimeOffset(currentHourTicks, TimeSpan.Zero).ToString("yyyy-MM-ddTHH:00:00Z"),
            Coverage = new
            {
                GroundPicked = IsActive,
                VendorSale = IsActive,
                CurrencyCrafted = IsActive,
                GoldSample = IsActive,
                GoldIntervalSeconds = GoldSampleIntervalSeconds,
            },
            HasGoldGaps = gaps,
            Publish = cfg.Publish,
            Hours = cfg.Hours,
            Rows = rows,
        };
    }

    public (bool Available, EconomyPortalRowDto[] Rows, int Total, int Page) QueryPortalEconomy(
        bool allowPlayerPublication,
        string query,
        int requestedPage,
        int pageSize)
    {
        var cfg = Volatile.Read(ref _activeConfig);
        if (cfg is null || !cfg.Enabled || !cfg.Publish || !allowPlayerPublication)
            return (false, [], 0, 1);

        var now = _utcNow().ToUniversalTime();
        long currentHourTicks = now.Ticks - (now.Ticks % TimeSpan.TicksPerHour);
        long fromTicks = currentHourTicks - TimeSpan.TicksPerHour * cfg.Hours;
        var matched = new List<EconomyPortalRowDto>();

        var ring = Volatile.Read(ref _ring);
        for (int i = 0; i < ring.Length; i++)
        {
            var slot = ring[i];
            long slotHour = Volatile.Read(ref slot.HourStartUtcTicks);
            // Strictly completed UTC hours only.
            if (slotHour <= 0 || slotHour >= currentHourTicks || slotHour < fromTicks)
                continue;
            string hourIso = new DateTimeOffset(slotHour, TimeSpan.Zero).ToString("yyyy-MM-ddTHH:00:00Z");
            foreach (var b in slot.SnapshotBuckets())
            {
                if (b.HourTicks != slotHour || b.IsGold || b.Picked <= 0)
                    continue;
                if (b.DistinctAccounts < PublicAccountThreshold)
                    continue;
                if (query.Length > 0 && !b.Label.Contains(query, StringComparison.OrdinalIgnoreCase))
                    continue;
                matched.Add(new EconomyPortalRowDto(hourIso, b.Label, b.Picked));
            }
        }

        matched.Sort(static (a, b) =>
        {
            int hc = StringComparer.Ordinal.Compare(b.Hour, a.Hour);
            return hc != 0 ? hc : StringComparer.Ordinal.Compare(a.Label, b.Label);
        });

        int total = matched.Count;
        int totalPages = Math.Max(1, (total + pageSize - 1) / pageSize);
        int page = Math.Clamp(requestedPage, 1, totalPages);
        int skip = (page - 1) * pageSize;
        var rows = matched.Skip(skip).Take(pageSize).ToArray();
        return (true, rows, total, page);
    }

    static ItemCatalog? TryGetProgramItems()
    {
        try { return Program.Items; }
        catch { return null; }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        IDisposable? v14Reg;
        V14Engine? v14ToDetach;
        lock (_gate)
        {
            Interlocked.Increment(ref _activationGen);
            Volatile.Write(ref _activeConfig, null);
            DisposeSubscriptionsAndTimerLocked();
            ResetRingLocked(0);
            v14Reg = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
        }

        v14ToDetach?.DetachEconomy(this);
        try { v14Reg?.Dispose(); } catch { }
    }

    sealed class HourSlot
    {
        readonly object _rollLock = new();
        public long HourStartUtcTicks;
        ConcurrentDictionary<uint, BucketCounters> _buckets = new();

        public void EnsureHour(long targetTicks)
        {
            if (Volatile.Read(ref HourStartUtcTicks) == targetTicks)
                return;
            lock (_rollLock)
            {
                if (HourStartUtcTicks == targetTicks)
                    return;
                _buckets = new ConcurrentDictionary<uint, BucketCounters>();
                Volatile.Write(ref HourStartUtcTicks, targetTicks);
            }
        }

        public BucketCounters GetOrCreate(uint key, string baseId, string label, string? tier)
        {
            var dict = Volatile.Read(ref _buckets);
            return dict.GetOrAdd(key, _ => new BucketCounters(baseId, label, tier, key == GoldBucketHash));
        }

        public List<BucketSnapshot> SnapshotBuckets()
        {
            long ticks;
            ConcurrentDictionary<uint, BucketCounters> dict;
            lock (_rollLock)
            {
                ticks = HourStartUtcTicks;
                dict = _buckets;
            }
            var list = new List<BucketSnapshot>(dict.Count);
            foreach (var b in dict.Values)
            {
                list.Add(new BucketSnapshot(
                    ticks,
                    b.BaseId,
                    b.Label,
                    b.Tier,
                    b.IsGold,
                    Volatile.Read(ref b.Picked),
                    Volatile.Read(ref b.Sold),
                    Volatile.Read(ref b.Reward),
                    Volatile.Read(ref b.CraftEvents),
                    Volatile.Read(ref b.GoldDelta),
                    b.DistinctAccountCount));
            }
            return list;
        }
    }

    sealed class BucketCounters(string baseId, string label, string? tier, bool isGold)
    {
        readonly object _accLock = new();
        ulong[]? _opaqueAccounts;
        int _accCount;

        public string BaseId { get; } = baseId;
        public string Label { get; } = label;
        public string? Tier { get; } = tier;
        public bool IsGold { get; } = isGold;

        public long Picked;
        public long Sold;
        public long Reward;
        public long CraftEvents;
        public long GoldDelta;

        public int DistinctAccountCount => Volatile.Read(ref _accCount);

        public void RecordOpaqueAccount(ulong hash)
        {
            if (Volatile.Read(ref _accCount) >= PublicAccountThreshold)
                return;
            lock (_accLock)
            {
                if (_accCount >= PublicAccountThreshold)
                    return;
                _opaqueAccounts ??= new ulong[PublicAccountThreshold];
                for (int i = 0; i < _accCount; i++)
                {
                    if (_opaqueAccounts[i] == hash)
                        return;
                }
                _opaqueAccounts[_accCount] = hash;
                Volatile.Write(ref _accCount, _accCount + 1);
            }
        }
    }

    readonly record struct BucketSnapshot(
        long HourTicks,
        string BaseId,
        string Label,
        string? Tier,
        bool IsGold,
        long Picked,
        long Sold,
        long Reward,
        long CraftEvents,
        long GoldDelta,
        int DistinctAccounts);

    sealed class ActivationHandle(EconomyEngine owner, long gen) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                owner.DeactivateIfGeneration(gen);
        }
    }
}
