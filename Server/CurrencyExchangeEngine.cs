using GameServer.Core.Trade;
using GameServer.Core.Protocol.Instance;
using Wire = GameServer.Core.Protocol.Instance.InstanceCurrencyExchange;

namespace BalanceStudio;

/// <summary>
/// Server-side SSF Faustus Currency Exchange controller:
/// - Strict allowlist ("unconfigured items cannot be traded") via packet interception of 0x2f1, 0x2f0, and 0x2ea
///   promoted ahead of CurrencyExchangeModule (ModuleRank = 1), with hot-reload re-promotion.
/// - Never intercepts or blocks C->S 0x2e8 (RequestOrdersId) so the client UI never locks in "Exchange is closed".
/// - Gold fee multiplier, order slots, spread scale, and volume share via ExchangeRateStore.Use and Quantities.SetScoped
///   ("currency_exchange_gold_fee"), never touching ExchangeRateStore.Publish or data/currency-exchange-rates.json.
/// </summary>
public sealed class CurrencyExchangeEngine : IDisposable
{
    public const string GoldFeeQuantityId = "currency_exchange_gold_fee";
    static readonly Task<bool> FalseTask = Task.FromResult(false);

    sealed class CompiledRules
    {
        public static readonly CompiledRules Disabled = new(
            enabled: false,
            strictAllowlist: true,
            notifyReasonInChat: true,
            hasPayList: false,
            allowedWantHashes: new HashSet<uint>(),
            allowedPayHashes: new HashSet<uint>(),
            sortedWantHashes: [],
            sortedPayHashes: [],
            sortedUnionHashes: [],
            maxQuantityPerOrder: 0,
            maxOrdersPerDayPerAccount: 0);

        public readonly bool Enabled;
        public readonly bool StrictAllowlist;
        public readonly bool NotifyReasonInChat;
        public readonly bool HasPayList;
        public readonly HashSet<uint> AllowedWantHashes;
        public readonly HashSet<uint> AllowedPayHashes;
        public readonly uint[] SortedWantHashes;
        public readonly uint[] SortedPayHashes;
        public readonly uint[] SortedUnionHashes;
        public readonly int MaxQuantityPerOrder;
        public readonly int MaxOrdersPerDayPerAccount;

        public CompiledRules(
            bool enabled,
            bool strictAllowlist,
            bool notifyReasonInChat,
            bool hasPayList,
            HashSet<uint> allowedWantHashes,
            HashSet<uint> allowedPayHashes,
            uint[] sortedWantHashes,
            uint[] sortedPayHashes,
            uint[] sortedUnionHashes,
            int maxQuantityPerOrder,
            int maxOrdersPerDayPerAccount)
        {
            Enabled = enabled;
            StrictAllowlist = strictAllowlist;
            NotifyReasonInChat = notifyReasonInChat;
            HasPayList = hasPayList;
            AllowedWantHashes = allowedWantHashes;
            AllowedPayHashes = allowedPayHashes;
            SortedWantHashes = sortedWantHashes;
            SortedPayHashes = sortedPayHashes;
            SortedUnionHashes = sortedUnionHashes;
            MaxQuantityPerOrder = maxQuantityPerOrder;
            MaxOrdersPerDayPerAccount = maxOrdersPerDayPerAccount;
        }

        public bool IsPairAllowed(uint wantHash, uint haveHash)
        {
            if (wantHash == haveHash) return false;
            if (!StrictAllowlist) return true;
            return AllowedWantHashes.Contains(wantHash) && AllowedPayHashes.Contains(haveHash);
        }

        public bool IsMarketPairAllowed(uint lowHash, uint highHash)
        {
            if (lowHash == highHash) return false;
            if (!StrictAllowlist) return true;
            return IsPairAllowed(lowHash, highHash) || IsPairAllowed(highHash, lowHash);
        }

        public uint[] GetAllowedPartners(uint itemHash)
        {
            if (!StrictAllowlist) return [];
            bool inWant = AllowedWantHashes.Contains(itemHash);
            bool inPay = AllowedPayHashes.Contains(itemHash);
            if (!inWant && !inPay) return [];

            uint[] source = (inWant, inPay) switch
            {
                (true, true) => HasPayList ? SortedUnionHashes : SortedWantHashes,
                (true, false) => SortedPayHashes,
                (false, true) => SortedWantHashes,
                _ => [],
            };

            if (source.Length == 0) return [];
            int count = 0;
            for (int i = 0; i < source.Length; i++)
                if (source[i] != itemHash) count++;
            if (count == 0) return [];

            var result = new uint[count];
            int idx = 0;
            for (int i = 0; i < source.Length; i++)
            {
                uint h = source[i];
                if (h != itemHash) result[idx++] = h;
            }
            return result;
        }
    }

    readonly BalanceStudioState _state;
    readonly CurrencyExchangeCatalogBridge _catalog;
    readonly Action<string> _log;
    readonly Func<Player, byte[], string, Task> _sendPacket;
    readonly Func<Player, string, Task> _tellPlayer;
    readonly Func<DateTime> _utcNow;
    readonly Func<Player?, string> _accountKeyResolver;
    readonly object _gate = new();
    readonly object _quotaLock = new();
    readonly AsyncLocal<Player?> _forwarding = new();
    DateOnly _quotaDay;
    IDisposable? _entered;
    readonly Dictionary<string, (DateOnly DayUtc, int Count)> _dailyOrdersByAccount = new(StringComparer.OrdinalIgnoreCase);

    CompiledRules _rules = CompiledRules.Disabled;
    string _ownerId = "";
    bool _registered;
    int _disposed;

    internal Func<string, bool?>? MarketAvailable { private get; init; }
    IDisposable? _partnersSub;
    IDisposable? _marketSub;
    IDisposable? _placeSub;
    IDisposable? _exchangeOptionsHandle;
    ExchangeOptions? _publishedOptions;
    IDisposable? _quantitiesHandle;
    string? _activeGoldFeeFormula;

    internal string? ActiveGoldFeeFormula => Volatile.Read(ref _activeGoldFeeFormula);

    long _revPartners = -1;
    long _revMarket = -1;
    long _revPlace = -1;

    public CurrencyExchangeEngine(
        BalanceStudioState state,
        CurrencyExchangeCatalogBridge catalog,
        Action<string> log,
        Func<Player, byte[], string, Task>? sendPacket = null,
        Func<Player, string, Task>? tellPlayer = null,
        Func<DateTime>? utcNow = null,
        Func<Player?, string>? accountKeyResolver = null)
    {
        _state = state;
        _catalog = catalog;
        _log = log;
        _sendPacket = sendPacket ?? ((player, data, note) => Program.PlayerOf(player).Send(data, note));
        _tellPlayer = tellPlayer ?? ((player, text) => Program.PlayerOf(player).Tell(text));
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
        _accountKeyResolver = accountKeyResolver ?? ResolveAccountKey;
    }

    public bool HasActiveExchangeOptions => ReferenceEquals(Volatile.Read(ref _publishedOptions), ExchangeRateStore.Options);
    public bool HasActiveGoldFeeOverride => Volatile.Read(ref _quantitiesHandle) is not null;

    public void Register(string ownerId)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _disposed) != 0 || _registered) return;
            _ownerId = ownerId;
            _registered = true;

            _partnersSub = GameEvents.Packet(Wire.RequestPartnersId).Add(ownerId, OnRequestPartnersPacket);
            _marketSub = GameEvents.Packet(Wire.RequestMarketId).Add(ownerId, OnRequestMarketPacket);
            _placeSub = GameEvents.Packet(Wire.PlaceOrderId).Add(ownerId, OnPlaceOrderPacket);

            _entered = GameEvents.PlayerEntered.Add(ownerId, player =>
            {
                EnsurePromotedIfNeeded();
                return Task.CompletedTask;
            });
            Program.ServerModules.Reloaded += OnServerModulesReloaded;
            _state.CurrencyExchangeChanged += OnConfigChanged;

            PromoteAllToFrontLocked();
            ApplyConfigLocked(_state.Current.EffectiveCurrencyExchange);
        }
    }

    public void SyncFromState()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        lock (_gate)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            if (_registered) PromoteAllToFrontLocked();
            ApplyConfigLocked(_state.Current.EffectiveCurrencyExchange);
        }
    }

    public void ApplyConfig(CurrencyExchangeConfig? cfg)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        lock (_gate)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            if (_registered) PromoteAllToFrontLocked();
            ApplyConfigLocked(CurrencyExchangeConfig.Normalize(cfg));
        }
    }

    public void EnsurePromotedIfNeeded()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        if (GameEvents.Packet(Wire.RequestPartnersId).Revision == Volatile.Read(ref _revPartners)
            && GameEvents.Packet(Wire.RequestMarketId).Revision == Volatile.Read(ref _revMarket)
            && GameEvents.Packet(Wire.PlaceOrderId).Revision == Volatile.Read(ref _revPlace))
            return;

        lock (_gate)
        {
            if (Volatile.Read(ref _disposed) != 0 || !_registered) return;
            PromoteAllToFrontLocked();
        }
    }

    void OnConfigChanged() => SyncFromState();

    void OnServerModulesReloaded(IReadOnlyList<string> reloadedIds)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        lock (_gate)
        {
            if (Volatile.Read(ref _disposed) != 0 || !_registered) return;
            PromoteAllToFrontLocked();
        }
    }

    void PromoteAllToFrontLocked()
    {
        if (string.IsNullOrEmpty(_ownerId)) return;
        var evPartners = GameEvents.Packet(Wire.RequestPartnersId);
        var evMarket = GameEvents.Packet(Wire.RequestMarketId);
        var evPlace = GameEvents.Packet(Wire.PlaceOrderId);

        Volatile.Write(ref _revPartners, PacketPriority.Ensure(evPartners, _ownerId, OnRequestPartnersPacket, _log));
        Volatile.Write(ref _revMarket, PacketPriority.Ensure(evMarket, _ownerId, OnRequestMarketPacket, _log));
        Volatile.Write(ref _revPlace, PacketPriority.Ensure(evPlace, _ownerId, OnPlaceOrderPacket, _log));
    }

    void ApplyConfigLocked(CurrencyExchangeConfig cfg)
    {
        var compiled = CompileRules(cfg);
        Volatile.Write(ref _rules, compiled);

        // Release previous ExchangeRateStore.Use and Quantities.SetScoped registrations before re-applying.
        Volatile.Write(ref _publishedOptions, null);
        Interlocked.Exchange(ref _exchangeOptionsHandle, null)?.Dispose();
        Volatile.Write(ref _activeGoldFeeFormula, null);
        Interlocked.Exchange(ref _quantitiesHandle, null)?.Dispose();

        if (!cfg.Enabled)
            return;

        string owner = string.IsNullOrEmpty(_ownerId) ? "balance-studio" : _ownerId;

        if (cfg.HasCustomExchangeOptions)
        {
            int slots = cfg.OrderSlots > 0 ? cfg.OrderSlots : CurrencyExchangeConfig.VanillaOrderSlots;
            double volumeShare = Math.Round(CurrencyExchangeConfig.VanillaVolumeShare * cfg.VolumeShare, 6);
            var options = new ExchangeOptions(
                OrderSlots: slots,
                SpreadScale: cfg.SpreadScale,
                VolumeShare: volumeShare,
                PatientRange: cfg.PatientRange,
                PatientSpeed: cfg.PatientSpeed,
                CatchUpHours: cfg.CatchUpHours,
                MaxRateAgeDays: cfg.MaxRateAgeDays,
                GoldFee: cfg.GoldFeeMultiplier);

            var handle = string.IsNullOrEmpty(_ownerId)
                ? ExchangeRateStore.Use(options)
                : ExchangeRateStore.Use(owner, options);
            Volatile.Write(ref _exchangeOptionsHandle, handle);
            Volatile.Write(ref _publishedOptions, options);
        }

        if (cfg.HasCustomGoldFee)
        {
            string expr = GoldFeeFormula;
            var overrides = new Dictionary<string, string>(1, StringComparer.Ordinal)
            {
                [GoldFeeQuantityId] = expr,
            };
            var qHandle = Quantities.SetScoped(overrides);
            Volatile.Write(ref _activeGoldFeeFormula, expr);
            Volatile.Write(ref _quantitiesHandle, qHandle);
        }
    }

    // The Gateway passes the *current* ExchangeOptions.GoldFee into FeeOf, including
    // a newer publisher's value. FormulaLab reserves the expression, never the multiplier.
    internal const string GoldFeeFormula =
        "gold_fee <= 0 ? 0 : (items_per_gold > 0 ? max(1, round_even(base_fee / max(0.01, gold_fee))) : max(1, round_even(base_fee * gold_fee)))";

    CompiledRules CompileRules(CurrencyExchangeConfig cfg)
    {
        if (!cfg.Enabled) return CompiledRules.Disabled;

        var wantHashes = new HashSet<uint>();
        foreach (string id in cfg.AllowedItemIds)
        {
            if (_catalog.HashById.TryGetValue(id, out uint hash))
                wantHashes.Add(hash);
        }

        bool hasPayList = cfg.AllowedPayItemIds.Count > 0;
        HashSet<uint> payHashes;
        if (hasPayList)
        {
            payHashes = new HashSet<uint>();
            foreach (string id in cfg.AllowedPayItemIds)
            {
                if (_catalog.HashById.TryGetValue(id, out uint hash))
                    payHashes.Add(hash);
            }
        }
        else
        {
            payHashes = wantHashes;
        }

        uint[] sortedWant = [.. wantHashes];
        Array.Sort(sortedWant);
        uint[] sortedPay = hasPayList ? [.. payHashes] : sortedWant;
        if (hasPayList) Array.Sort(sortedPay);

        uint[] sortedUnion;
        if (hasPayList)
        {
            var union = new HashSet<uint>(wantHashes);
            union.UnionWith(payHashes);
            sortedUnion = [.. union];
            Array.Sort(sortedUnion);
        }
        else
        {
            sortedUnion = sortedWant;
        }

        return new CompiledRules(
            enabled: true,
            strictAllowlist: cfg.StrictAllowlist,
            notifyReasonInChat: cfg.NotifyReasonInChat,
            hasPayList: hasPayList,
            allowedWantHashes: wantHashes,
            allowedPayHashes: payHashes,
            sortedWantHashes: sortedWant,
            sortedPayHashes: sortedPay,
            sortedUnionHashes: sortedUnion,
            maxQuantityPerOrder: cfg.MaxQuantityPerOrder,
            maxOrdersPerDayPerAccount: cfg.MaxOrdersPerDayPerAccount);
    }

    // Zero-alloc O(1) fast path when disabled or StrictAllowlist is off.
    internal Task<bool> OnRequestPartnersPacket(Player player, byte[] bytes)
    {
        if (Volatile.Read(ref _disposed) != 0) return FalseTask;
        var rules = Volatile.Read(ref _rules);
        if (!rules.Enabled || !rules.StrictAllowlist) return FalseTask;
        return HandleRequestPartnersAsync(player, bytes, rules);
    }

    async Task<bool> HandleRequestPartnersAsync(Player player, byte[] bytes, CompiledRules rules)
    {
        if (bytes.Length < Wire.RequestPartnersLength) return false;
        uint itemHash = Wire.ReadU32(bytes);
        uint[] partners = MarketAvailable?.Invoke(player.Character.League ?? ExchangeRates.Standard) == false
            ? [] : rules.GetAllowedPartners(itemHash);
        await _sendPacket(player, Wire.Partners(itemHash, partners),
            $"0x02f2 SSF Currency Exchange partners ({partners.Length})");
        return true;
    }

    // Zero-alloc O(1) fast path when disabled or StrictAllowlist is off.
    internal Task<bool> OnRequestMarketPacket(Player player, byte[] bytes)
    {
        if (Volatile.Read(ref _disposed) != 0) return FalseTask;
        var rules = Volatile.Read(ref _rules);
        if (!rules.Enabled || !rules.StrictAllowlist) return FalseTask;
        return HandleRequestMarketAsync(player, bytes, rules);
    }

    async Task<bool> HandleRequestMarketAsync(Player player, byte[] bytes, CompiledRules rules)
    {
        if (bytes.Length < Wire.RequestMarketLength) return false;
        var (low, high) = Wire.ReadRequestMarket(bytes);
        if (rules.IsMarketPairAllowed(low, high)) return false;

        await _sendPacket(player, Wire.Market(low, high, Array.Empty<Wire.MarketLevel>(), Array.Empty<Wire.MarketLevel>()),
            $"0x02f4 SSF Currency Exchange blocked market {low:x8}/{high:x8}");
        return true;
    }

    // Zero-alloc O(1) fast path when disabled.
    internal Task<bool> OnPlaceOrderPacket(Player player, byte[] bytes)
    {
        if (Volatile.Read(ref _disposed) != 0) return FalseTask;
        var rules = Volatile.Read(ref _rules);
        if (!rules.Enabled) return FalseTask;
        if (player is not null && ReferenceEquals(_forwarding.Value, player)) return FalseTask;
        return HandlePlaceOrderAsync(player!, bytes, rules);
    }

    async Task<bool> HandlePlaceOrderAsync(Player player, byte[] bytes, CompiledRules rules)
    {
        if (bytes.Length < Wire.PlaceOrderLength) return false;
        var req = Wire.ReadPlaceOrder(bytes);

        if (rules.StrictAllowlist && !rules.IsPairAllowed(req.Want, req.Have))
        {
            await _sendPacket(player, Wire.Error(Wire.ErrorMarketDisabled),
                "0x02f9 SSF Currency Exchange pair not in allowlist");
            if (rules.NotifyReasonInChat)
                await _tellPlayer(player, "Currency Exchange: this item pair is not allowed by server SSF rules.");
            return true;
        }

        if (rules.MaxQuantityPerOrder > 0
            && (req.WantCount > (uint)rules.MaxQuantityPerOrder || req.HaveCount > (uint)rules.MaxQuantityPerOrder))
        {
            await _sendPacket(player, Wire.Error(Wire.ErrorInvalidRequest),
                "0x02f9 SSF Currency Exchange max quantity per order exceeded");
            if (rules.NotifyReasonInChat)
                await _tellPlayer(player, $"Currency Exchange: order quantity exceeds the server limit ({rules.MaxQuantityPerOrder}).");
            return true;
        }

        if (rules.MaxOrdersPerDayPerAccount > 0)
        {
            bool validShape = req.Want != req.Have
                && req.WantCount is > 0 and < 1_000_000
                && req.HaveCount is > 0 and < 1_000_000
                && _catalog.ByHash.ContainsKey(req.Want)
                && _catalog.ByHash.ContainsKey(req.Have);

            if (validShape)
            {
                string accountKey = _accountKeyResolver(player);
                var day = DateOnly.FromDateTime(_utcNow());
                if (!TryReserve(accountKey, day, rules.MaxOrdersPerDayPerAccount, out int usedToday))
                {
                    await _sendPacket(player, Wire.Error(Wire.ErrorTooManyOrders),
                        "0x02f9 SSF Currency Exchange daily order limit reached");
                    if (rules.NotifyReasonInChat)
                        await _tellPlayer(player, $"Currency Exchange: daily order limit reached ({usedToday}/{rules.MaxOrdersPerDayPerAccount} UTC).");
                    return true;
                }
                // Forward through Gateway's normal owner/league checks exactly once. Only
                // a committed order advances NextId, including an immediately filled order.
                bool accepted = false;
                try
                {
                    if (player is null) return false;
                    var data = Program.WorldOf(player).AccountData;
                    uint before = ExchangeBook.Parse(data.Get("currency-exchange")).NextId;
                    _forwarding.Value = player;
                    await GameEvents.AnyPacket(player, Wire.PlaceOrderId, bytes);
                    accepted = ExchangeBook.Parse(data.Get("currency-exchange")).NextId != before;
                    return true;
                }
                finally
                {
                    _forwarding.Value = null;
                    if (!accepted) ReleaseReservation(accountKey, day);
                }
            }
        }

        return false;
    }

    void ReleaseReservation(string account, DateOnly day)
    {
        lock (_quotaLock)
        {
            if (!_dailyOrdersByAccount.TryGetValue(account, out var row) || row.DayUtc != day) return;
            if (row.Count <= 1) _dailyOrdersByAccount.Remove(account);
            else _dailyOrdersByAccount[account] = (day, row.Count - 1);
        }
    }

    internal bool TryReserve(string accountKey, DateOnly today, int dailyLimit, out int currentCount)
    {
        lock (_quotaLock)
        {
            if (_quotaDay != today)
            {
                _dailyOrdersByAccount.Clear();
                _quotaDay = today;
            }
            currentCount = _dailyOrdersByAccount.GetValueOrDefault(accountKey).Count;
            if (currentCount >= dailyLimit) return false;
            _dailyOrdersByAccount[accountKey] = (today, ++currentCount);
            return true;
        }
    }

    public void ClearDailyQuotas()
    {
        lock (_quotaLock) _dailyOrdersByAccount.Clear();
    }

    public int GetDailyOrderCount(string accountKey)
    {
        DateOnly today = DateOnly.FromDateTime(_utcNow());
        lock (_quotaLock)
        {
            return _dailyOrdersByAccount.TryGetValue(accountKey, out var entry) && entry.DayUtc == today
                ? entry.Count
                : 0;
        }
    }

    static string ResolveAccountKey(Player? player)
    {
        if (player is null) return "anonymous";
        if (!string.IsNullOrWhiteSpace(player.Character?.Account)) return player.Character.Account.Trim();
        if (!string.IsNullOrWhiteSpace(player.Character?.Name)) return "char:" + player.Character.Name.Trim();
        return "anonymous";
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        lock (_gate)
        {
            if (_registered)
            {
                Program.ServerModules.Reloaded -= OnServerModulesReloaded;
                _state.CurrencyExchangeChanged -= OnConfigChanged;
                _registered = false;
            }

            Volatile.Write(ref _rules, CompiledRules.Disabled);
            Interlocked.Exchange(ref _entered, null)?.Dispose();
            Interlocked.Exchange(ref _partnersSub, null)?.Dispose();
            Interlocked.Exchange(ref _marketSub, null)?.Dispose();
            Interlocked.Exchange(ref _placeSub, null)?.Dispose();
            Volatile.Write(ref _publishedOptions, null);
            Interlocked.Exchange(ref _exchangeOptionsHandle, null)?.Dispose();
            Volatile.Write(ref _activeGoldFeeFormula, null);
            Interlocked.Exchange(ref _quantitiesHandle, null)?.Dispose();
        }
    }
}
