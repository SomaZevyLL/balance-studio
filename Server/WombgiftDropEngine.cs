using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>
/// Controls Breach Wombgift world drops without patching core:
/// 1) Wraps <c>BreachTables.CreateWombgift</c> (with hot-reload rebinding) to apply custom per-type weights
///    and optional DropLevel bypass, tagging each genuine world-dropped <see cref="Item"/> in a
///    <see cref="ConditionalWeakTable{TKey, TValue}"/> so player-dropped inventory items can never be duped.
/// 2) Hooks <see cref="GameEvents.GroundItemClaiming"/> (before <see cref="DropFeedService"/>) to consume each
///    tag once, apply the global <c>breach_wombgift</c> quantity multiplier (without core 1.5/2/0.95 caps),
///    perform independent weighted type rolls for extra rolls, and apply per-type multipliers cleanly.
/// </summary>
internal sealed class WombgiftDropEngine : IDisposable
{
    internal sealed class WombgiftBirthTag
    {
        public required string BaseItemId { get; init; }
        public required string TypeKey { get; init; }
        public required int AreaLevel { get; init; }
        public required bool Suppress { get; init; }
        public bool ProtectedAncient { get; init; }
        public Func<Player, string, int, Random, Item?>? OriginalFactory { get; init; }
        int _consumed;
        public bool TryConsume() => Interlocked.Exchange(ref _consumed, 1) == 0;
    }

    internal readonly record struct ClaimResolution(bool SuppressOriginal, List<Item>? Extras);

    static readonly AsyncLocal<bool> InExtraSpawn = new();

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly ConditionalWeakTable<Item, WombgiftBirthTag> _births = new();
    readonly object _gate = new();
    IDisposable? _claimSub;
    Action? _detach;
    volatile bool _disposed;

    internal WombgiftDropEngine(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _log = log;
    }

    public void Register(string ownerId)
    {
        lock (_gate)
        {
            if (_disposed) return;
            _claimSub?.Dispose();
            _claimSub = GameEvents.GroundItemClaiming.Add(ownerId, OnGroundItemClaiming);
        }
        Program.ServerModules.Reloaded += OnModulesReloaded;
        Connect();
    }

    void OnModulesReloaded(IReadOnlyList<string> ids)
    {
        if (_disposed) return;
        if (ids.Any(id => string.Equals(id, "Breach", StringComparison.OrdinalIgnoreCase)
            || id.EndsWith("/Breach", StringComparison.OrdinalIgnoreCase)
            || id.EndsWith(".Breach", StringComparison.OrdinalIgnoreCase)))
        {
            Connect();
        }
    }

    internal static Type? FindBreachTablesApi()
    {
        var candidates = new List<Type>();
        foreach (var alc in AssemblyLoadContext.All)
        {
            foreach (var asm in alc.Assemblies)
            {
                Type? t;
                try { t = asm.GetType("GameServer.Modules.Breach.BreachTables"); }
                catch { continue; }
                if (t is null) continue;
                var prop = t.GetProperty("CreateWombgift", BindingFlags.Public | BindingFlags.Static);
                if (prop is null || prop.PropertyType != typeof(Func<Player, string, int, Random, Item?>)) continue;
                candidates.Add(t);
            }
        }
        if (candidates.Count == 0) return null;

        foreach (var t in candidates)
        {
            try
            {
                if (t.GetProperty("CreateWombgift", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) is not null)
                    return t;
            }
            catch { }
        }
        return candidates[^1];
    }

    internal bool Connect()
    {
        var api = FindBreachTablesApi();
        Bind(api);
        lock (_gate) return _detach is not null;
    }

    internal void Bind(Type? api)
    {
        lock (_gate)
        {
            if (_disposed) return;
            DetachLocked();
            if (api is null) return;
            try
            {
                var prop = api.GetProperty("CreateWombgift", BindingFlags.Public | BindingFlags.Static);
                if (prop is null) return;
                var previous = prop.GetValue(null) as Func<Player, string, int, Random, Item?>;
                bool attached = true;
                Func<Player, string, int, Random, Item?> wrapper = (player, baseId, areaLevel, rng) =>
                {
                    if (_disposed || !Volatile.Read(ref attached) || InExtraSpawn.Value)
                        return InvokeFactory(previous, player, baseId, areaLevel, rng, ignoreDropLevel: false);
                    return OnCreateWombgift(player, baseId, areaLevel, rng, previous);
                };
                _detach = () =>
                {
                    Volatile.Write(ref attached, false);
                    try
                    {
                        if (ReferenceEquals(prop.GetValue(null), wrapper))
                            prop.SetValue(null, previous);
                    }
                    catch { }
                };
                prop.SetValue(null, wrapper);
            }
            catch (Exception ex)
            {
                DetachLocked();
                _log($"[wombgift] BreachTables.CreateWombgift hook binding failed ({ex.GetType().Name})");
            }
        }
    }

    internal static bool IsWombgiftConfigActive(LeagueMechanicsConfig cfg) =>
        cfg.Enabled && (cfg.GetValue("breach_wombgift", 0) > 1e-6 || cfg.Wombgifts is { IsDefault: false });

    internal const int MaxPerSource = 10;
    internal static int RollCount(double factor, Random rng)
    {
        if (!double.IsFinite(factor) || factor <= 0) return 0;
        if (factor >= MaxPerSource) return MaxPerSource;
        int whole = (int)Math.Floor(factor);
        double frac = factor - whole;
        return whole + (frac > 1e-9 && rng.NextDouble() < frac ? 1 : 0);
    }

    internal static bool IsDropLevelEligible(Player? player, WombgiftTypeDescriptor desc, int areaLevel)
    {
        if (player is not null)
        {
            try
            {
                var bt = Game.ItemsFor(player).ById(desc.BaseItemId);
                if (bt is not null) return bt.Supported && bt.DropLevel <= areaLevel;
            }
            catch { }
        }
        return desc.DropLevel <= areaLevel;
    }

    // BreachAtlas.From prefers area stats over map stats. Retain the core's 5/3 floors
    // and scale the effective weight by the ratio of the editor weight to the vanilla weight.
    internal static double EffectiveWeight(WombgiftTypeDescriptor type, double configured, int area, int character)
    {
        double minimum = type.Key is "EquipmentFruit" or "CurrencyFruit" ? 5 : 3;
        return configured <= 0 ? 0 : configured / type.VanillaWeight *
            Math.Max(minimum, type.VanillaWeight * (1 + ((double)area + character) / 100));
    }

    static readonly (uint Atlas, uint Character)[] WeightStats =
    [
        (Stat.MapBreachProvisioningWombgiftChancePlusPct, Stat.BrequelEquipmentFruitFoundChancePlusPct),
        (Stat.MapBreachLavishWombgiftChancePlusPct, Stat.BrequelCurrencyFruitFoundChancePlusPct),
        (Stat.MapBreachAncientWombgiftChancePlusPct, Stat.BrequelUniqueFruitFoundChancePlusPct),
        (Stat.MapBreachMysteriousWombgiftChancePlusPct, Stat.BrequelMiscFruitFoundChancePlusPct)
    ];

    internal static WombgiftTypeDescriptor? RollWeightedType(WombgiftDropConfig wg, Player? player, int areaLevel, Random rng)
    {
        double total = 0;
        Span<double> weights = stackalloc double[4];
        var catalog = WombgiftDropConfig.Catalog;
        var area = player is null ? null : player.Instance?.KeptAreaStats ?? Game.AreaLeagueStats(player);
        var map = player is null ? null : Game.MapModsOf(player);
        var ps = player is null ? null : Game.CharacterPlayerStats(player);
        for (int i = 0; i < catalog.Count; i++)
        {
            var desc = catalog[i];
            bool eligible = wg.IgnoreDropLevel || IsDropLevelEligible(player, desc, areaLevel);
            var stat = WeightStats[i];
            int levelBonus = area?.GetValueOrDefault(stat.Atlas) ?? 0;
            if (levelBonus == 0) levelBonus = map?.Get(stat.Atlas) ?? 0;
            double w = eligible ? EffectiveWeight(desc, wg.GetWeight(desc.Key), levelBonus,
                ps?.GetValueOrDefault(stat.Character) ?? 0) : 0;
            weights[i] = w > 0 ? w : 0;
            total += weights[i];
        }
        if (total <= 0) return null;
        double roll = rng.NextDouble() * total;
        for (int i = 0; i < catalog.Count; i++)
        {
            if (weights[i] <= 0) continue;
            if ((roll -= weights[i]) < 0) return catalog[i];
        }
        for (int i = catalog.Count - 1; i >= 0; i--)
        {
            if (weights[i] > 0) return catalog[i];
        }
        return null;
    }

    internal static Item? InvokeFactory(
        Func<Player, string, int, Random, Item?>? factory,
        Player? player,
        string baseId,
        int areaLevel,
        Random rng,
        bool ignoreDropLevel)
    {
        string fullId = baseId.Contains('/', StringComparison.Ordinal)
            ? baseId
            : $"Metadata/Items/Chayula/{baseId}";

        if (factory is not null)
        {
            var made = factory(player!, fullId, areaLevel, rng);
            if (made is not null) return made;
        }

        if (player is not null)
        {
            try
            {
                var bt = Game.ItemsFor(player).ById(fullId);
                if (bt is { Supported: true } && (ignoreDropLevel || bt.DropLevel <= areaLevel))
                {
                    byte ilvl = (byte)Math.Clamp(areaLevel, 1, 100);
                    return ItemCatalog.Create(bt, random: rng) with { ItemLevel = ilvl, BrequelFruitLevel = ilvl };
                }
            }
            catch { }
        }
        return null;
    }

    /// <summary>
    /// Core interception for <c>BreachTables.CreateWombgift</c>. Never returns <see langword="null"/> when the
    /// original factory can produce a valid item (otherwise core <c>MakeWombgift</c> falls back to a broken item
    /// without the <c>BrequelFruit</c> component). Instead marks suppressed drops on <see cref="WombgiftBirthTag"/>.
    /// </summary>
    internal Item? OnCreateWombgift(
        Player? player,
        string baseId,
        int areaLevel,
        Random rng,
        Func<Player, string, int, Random, Item?>? originalFactory)
    {
        var cfg = _state.Current.Leagues;
        if (!IsWombgiftConfigActive(cfg))
            return InvokeFactory(originalFactory, player, baseId, areaLevel, rng, ignoreDropLevel: false);

        var wg = cfg.Wombgifts ?? new();
        var origDesc = WombgiftDropConfig.FindDescriptor(baseId);
        string chosenBaseId = origDesc?.BaseItemId ?? baseId;
        string chosenKey = origDesc?.Key ?? baseId;
        bool suppress = false;

        // The core factory receives only the selected base id, including Hive Colony guarantees.
        bool protectedAncient = origDesc?.Key == "UniqueItemFruit" && !wg.ReplaceAncient;
        if (!protectedAncient && (wg.HasWeightOverrides || wg.IgnoreDropLevel))
        {
            var picked = RollWeightedType(wg, player, areaLevel, rng);
            if (picked is not null)
            {
                chosenBaseId = picked.BaseItemId;
                chosenKey = picked.Key;
            }
            else
            {
                // All eligible types have weight 0: keep original baseId so the factory succeeds,
                // then suppress cleanly in GroundItemClaiming.
                suppress = true;
            }
        }

        Item? created = InvokeFactory(originalFactory, player, chosenBaseId, areaLevel, rng, wg.IgnoreDropLevel);
        if (created is null && !string.Equals(chosenBaseId, baseId, StringComparison.OrdinalIgnoreCase))
        {
            created = InvokeFactory(originalFactory, player, baseId, areaLevel, rng, ignoreDropLevel: false);
            if (origDesc is not null)
            {
                chosenBaseId = origDesc.BaseItemId;
                chosenKey = origDesc.Key;
            }
        }

        if (created is not null)
        {
            _births.AddOrUpdate(created, new WombgiftBirthTag
            {
                BaseItemId = chosenBaseId,
                TypeKey = chosenKey,
                AreaLevel = areaLevel,
                Suppress = suppress,
            ProtectedAncient = protectedAncient,
                OriginalFactory = originalFactory,
            });
        }
        return created;
    }

    internal ClaimResolution ResolveClaim(Player? player, WorldItemObject ground, Random rng)
    {
        if (_disposed || InExtraSpawn.Value || ground is null || ground.PlayerDropped)
            return new(false, null);

        var item = ground.Item;
        if (item is null || !_births.TryGetValue(item, out var tag))
            return new(false, null);

        if (!tag.TryConsume())
            return new(false, null);

        if (tag.Suppress)
            return new(true, null);

        var cfg = _state.Current.Leagues;
        if (!cfg.Enabled)
            return new(false, null);

        double pct = Math.Max(0, cfg.GetValue("breach_wombgift", 0));
        double globalMult = 1.0 + pct / 100.0;
        var wg = cfg.Wombgifts ?? new();
        int totalRolls = RollCount(globalMult, rng);
        if (totalRolls <= 0)
            return new(true, null);

        List<Item>? extras = null;

        // Roll #1: the original item of type tag.TypeKey.
        int q1 = RollCount(wg.GetMultiplier(tag.TypeKey), rng);
        if (tag.ProtectedAncient) q1 = Math.Max(1, q1);
        bool suppressOriginal = q1 <= 0;
        if (q1 > 1)
        {
            extras ??= new List<Item>(q1 - 1);
            for (int c = 1; c < q1; c++)
            {
                var copy = CreateExtraCopy(tag.OriginalFactory, player, tag.BaseItemId, tag.AreaLevel, rng, wg.IgnoreDropLevel, item);
                if (copy is not null) extras.Add(copy);
            }
        }

        // Additional rolls 2..totalRolls: fresh independent weighted type rolls.
        int remaining = MaxPerSource - q1;
        for (int r = 1; r < totalRolls && remaining > 0; r++)
        {
            var rolled = RollWeightedType(wg, player, tag.AreaLevel, rng);
            if (rolled is null) continue;
            int qk = Math.Min(remaining, RollCount(wg.GetMultiplier(rolled.Key), rng));
            remaining -= qk;
            if (qk <= 0) continue;
            extras ??= new List<Item>(qk);
            for (int c = 0; c < qk; c++)
            {
                var extra = CreateExtraCopy(tag.OriginalFactory, player, rolled.BaseItemId, tag.AreaLevel, rng, wg.IgnoreDropLevel, template: null);
                if (extra is not null) extras.Add(extra);
            }
        }

        return new(suppressOriginal, extras);
    }

    static Item? CreateExtraCopy(
        Func<Player, string, int, Random, Item?>? originalFactory,
        Player? player,
        string baseItemId,
        int areaLevel,
        Random rng,
        bool ignoreDropLevel,
        Item? template)
    {
        bool prev = InExtraSpawn.Value;
        InExtraSpawn.Value = true;
        try
        {
            var made = InvokeFactory(originalFactory, player, baseItemId, areaLevel, rng, ignoreDropLevel);
            if (made is not null) return made;
            if (template is not null)
                return template with { };
            return null;
        }
        finally
        {
            InExtraSpawn.Value = prev;
        }
    }

    bool OnGroundItemClaiming(Player player, WorldItemObject ground)
    {
        if (_disposed || InExtraSpawn.Value || ground is null || ground.PlayerDropped)
            return false;

        // Fast zero-allocation exit for non-Wombgift items and untagged items (including player drops).
        if (ground.Item is null || !_births.TryGetValue(ground.Item, out _))
            return false;

        Random rng;
        try { rng = player is not null ? Game.AreaRng(player) : Random.Shared; }
        catch { rng = Random.Shared; }

        var resolution = ResolveClaim(player, ground, rng);
        if (resolution.Extras is { Count: > 0 } && player?.Instance is { } instance)
        {
            var spawned = new List<(uint Id, WorldItemObject Ground)>(resolution.Extras.Count);
            bool prev = InExtraSpawn.Value;
            InExtraSpawn.Value = true;
            try
            {
                for (int i = 0; i < resolution.Extras.Count; i++)
                {
                    var extraItem = resolution.Extras[i];
                    var cell = ResolveExtraSpot(player, ground.GridX, ground.GridY, i);
                    var extraGround = new WorldItemObject(cell.X, cell.Y, extraItem);
                    uint id = instance.Ground.Add(extraGround, player);
                    if (id != 0) spawned.Add((id, extraGround));
                }
            }
            finally
            {
                InExtraSpawn.Value = prev;
            }

            if (spawned.Count > 0)
                DeliverSpawnedAsync(player, instance, spawned);
        }

        return resolution.SuppressOriginal;
    }

    static (int X, int Y) ResolveExtraSpot(Player player, int gx, int gy, int index)
    {
        double angle = (index + 1) * 2.399963229728653;
        double radius = 3.0 + Math.Sqrt(index + 1) * 2.0;
        int tx = (int)Math.Round(gx + Math.Cos(angle) * radius);
        int ty = (int)Math.Round(gy + Math.Sin(angle) * radius);
        try
        {
            if (player.Layout is { } layout)
                return layout.Near((tx, ty));
        }
        catch { }
        return (gx, gy);
    }

    void DeliverSpawnedAsync(Player player, InstanceState instance, List<(uint Id, WorldItemObject Ground)> spawned)
    {
        async Task SendAll()
        {
            if (_disposed || player.Closed || player.LeavingArea || !ReferenceEquals(player.Instance, instance))
                return;
            foreach (var (id, g) in spawned)
            {
                if (player.Closed || player.LeavingArea || !ReferenceEquals(player.Instance, instance))
                    break;
                try
                {
                    await Game.SendGroundItem(player, id, g, "Balance Studio Wombgift", justDropped: true);
                }
                catch (Exception ex)
                {
                    _log($"[wombgift] Failed to send extra Wombgift 0x{id:x}: {ex.Message}");
                }
            }
        }

        try
        {
            var frames = player.Frames;
            if (frames is { Running: true })
            {
                _ = frames.Run(SendAll).ContinueWith(
                    t => { if (t.Exception is { } ex) _log($"[wombgift] Delivery error: {ex.GetBaseException().Message}"); },
                    TaskContinuationOptions.OnlyOnFaulted);
                return;
            }
        }
        catch { }

        _ = Task.Run(SendAll).ContinueWith(
            t => { if (t.Exception is { } ex) _log($"[wombgift] Delivery error: {ex.GetBaseException().Message}"); },
            TaskContinuationOptions.OnlyOnFaulted);
    }

    void DetachLocked()
    {
        _detach?.Invoke();
        _detach = null;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            Program.ServerModules.Reloaded -= OnModulesReloaded;
            _claimSub?.Dispose();
            _claimSub = null;
            DetachLocked();
        }
    }
}
