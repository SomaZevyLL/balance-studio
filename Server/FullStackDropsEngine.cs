using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>
/// Adjusts ground-drop stack sizes across monsters, chests, strongboxes, Vaal vessels, and league rewards
/// via <see cref="GameEvents.GroundItemPreparing"/> (zero overlap with <see cref="LootBalanceHooks"/>'s
/// Drops/ChestDrops subscriptions). Delve Azurite is emitted directly as non-item shards by core, so active
/// Azurite rules track collected balance deltas in Delve mine instances via a scoped <see cref="GameEvents.AreaTick"/>.
/// </summary>
public sealed class FullStackDropsEngine : IDisposable
{
    sealed class CompiledConfig
    {
        public required FullStackDropsConfig Source { get; init; }
        public required Dictionary<string, FullStackParsedOverride> Overrides { get; init; }
    }

    sealed class AzuriteState
    {
        public bool Initialized;
        public uint LastBalance;
    }

    static readonly object SeenMarker = new();

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly List<IDisposable> _subscriptions = [];
    readonly ConditionalWeakTable<Item, object> _seenItems = new();
    readonly ConditionalWeakTable<Player, AzuriteState> _azuriteStates = new();

    CompiledConfig? _compiled;
    int _disposed;

    public FullStackDropsEngine(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _log = log;
    }

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        _subscriptions.Add(GameEvents.GroundItemPreparing.Add(ownerId, OnGroundItemPreparing));
        _subscriptions.Add(GameEvents.AreaTick.Add(ownerId, BindDelveAreaTick));
    }

    CompiledConfig GetCompiled(FullStackDropsConfig cfg)
    {
        var cached = Volatile.Read(ref _compiled);
        if (cached is not null && ReferenceEquals(cached.Source, cfg))
            return cached;

        var map = new Dictionary<string, FullStackParsedOverride>(StringComparer.OrdinalIgnoreCase);
        if (cfg.Overrides is { Count: > 0 })
        {
            foreach (var (k, raw) in cfg.Overrides)
            {
                if (string.IsNullOrWhiteSpace(k)) continue;
                int limit = string.Equals(k.Trim(), "Gold", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(k.Trim(), ItemDrops.GoldId, StringComparison.OrdinalIgnoreCase)
                    ? FullStackDropsConfig.MaxGoldStack
                    : FullStackDropsConfig.MaxItemStack;
                if (FullStackDropsConfig.TryParseOverride(raw, out var parsed, limit))
                    map[k.Trim()] = parsed;
            }
        }

        var next = new CompiledConfig { Source = cfg, Overrides = map };
        Volatile.Write(ref _compiled, next);
        return next;
    }

    internal Item OnGroundItemPreparing(Player player, Item item)
    {
        var cfg = _state.Current.Loot.FullStackDrops;
        if (cfg is null || !cfg.Enabled || cfg.IsEmpty) return item;

        if (_seenItems.TryGetValue(item, out _))
            return item;

        var catalog = Game.ItemsFor(player);
        var type = catalog.ByHash(item.TypeHash);
        if (type is null) return item;

        ushort current = item.StackSize == 0 ? (ushort)1 : item.StackSize;
        ushort next = ComputeStack(type, current, cfg, Game.AreaRng(player), GetCompiled(cfg));
        if (next == current)
        {
            _seenItems.AddOrUpdate(item, SeenMarker);
            return item;
        }

        var updated = item with { StackSize = next };
        _seenItems.AddOrUpdate(item, SeenMarker);
        _seenItems.AddOrUpdate(updated, SeenMarker);
        return updated;
    }

    public static bool IsExcludedBase(ItemCatalog.BaseType type)
    {
        if (type.Quest is not null) return true;
        string cls = type.Class ?? "";
        if (cls.Equals("QuestItem", StringComparison.OrdinalIgnoreCase)) return true;
        if (cls is "LifeFlask" or "ManaFlask" or "HybridFlask" or "UtilityFlask" or "Tincture") return true;
        string id = type.Id ?? "";
        if (id.StartsWith("Metadata/Items/Flasks/", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public static bool IsGold(ItemCatalog.BaseType type) =>
        string.Equals(type.Class, ItemDrops.GoldClass, StringComparison.OrdinalIgnoreCase)
        || string.Equals(type.Id, ItemDrops.GoldId, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Classifies an item base into one of the five item-based Full Stack Drops groups
    /// (<c>gold</c>, <c>divCards</c>, <c>fragments</c>, <c>mapFragments</c>, <c>currency</c>),
    /// or returns <c>null</c> for excluded or non-stackable bases.
    /// </summary>
    public static string? ClassifyItemGroup(ItemCatalog.BaseType type)
    {
        if (IsExcludedBase(type)) return null;
        if (IsGold(type)) return FullStackDropsConfig.GroupGold;
        if (type.MaxStack <= 1) return null;

        string cls = type.Class ?? "";
        string id = type.Id ?? "";

        if (cls.Equals("DivinationCard", StringComparison.OrdinalIgnoreCase))
            return FullStackDropsConfig.GroupDivCards;

        // Scarabs, Delirium Orbs, Simulacrum/Breach/Legion/Ritual splinters, Breachstones, Emblems, stacked incubators.
        if (id.Contains("/Scarabs/", StringComparison.OrdinalIgnoreCase)
            || id.EndsWith("/CurrencyStackedScarab", StringComparison.OrdinalIgnoreCase)
            || id.Contains("AfflictionOrb", StringComparison.OrdinalIgnoreCase)
            || id.Contains("DeliriumOrb", StringComparison.OrdinalIgnoreCase)
            || id.Contains("AfflictionShard", StringComparison.OrdinalIgnoreCase)
            || id.Contains("RitualSplinter", StringComparison.OrdinalIgnoreCase)
            || (id.Contains("Breach", StringComparison.OrdinalIgnoreCase)
                && (id.Contains("Shard", StringComparison.OrdinalIgnoreCase)
                    || id.Contains("Splinter", StringComparison.OrdinalIgnoreCase)
                    || id.Contains("Stone", StringComparison.OrdinalIgnoreCase)))
            || (id.Contains("Legion", StringComparison.OrdinalIgnoreCase)
                && (id.Contains("Shard", StringComparison.OrdinalIgnoreCase)
                    || id.Contains("Splinter", StringComparison.OrdinalIgnoreCase)
                    || id.Contains("Fragment", StringComparison.OrdinalIgnoreCase)))
            || (cls.Equals("MapFragment", StringComparison.OrdinalIgnoreCase)
                && id.Contains("AfflictionFragment", StringComparison.OrdinalIgnoreCase))
            || cls.Equals("IncubatorStackable", StringComparison.OrdinalIgnoreCase))
        {
            return FullStackDropsConfig.GroupFragments;
        }

        // Boss/Atlas map fragments and reliquary/vault keys (excluding scarabs and league emblems handled above).
        if (cls.Equals("MapFragment", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("VaultKey", StringComparison.OrdinalIgnoreCase))
        {
            return FullStackDropsConfig.GroupMapFragments;
        }

        // Standard and Delve stackable currency (orbs, scrolls, shards, essences, fossils, resonators, omens, etc.).
        if (cls.Equals("StackableCurrency", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("DelveStackableSocketableCurrency", StringComparison.OrdinalIgnoreCase))
        {
            return FullStackDropsConfig.GroupCurrency;
        }

        return null;
    }

    internal static ushort ComputeStack(
        ItemCatalog.BaseType type,
        ushort currentStack,
        FullStackDropsConfig? cfg,
        Random rng)
    {
        if (cfg is null || cfg.IsEmpty) return currentStack;
        return ComputeStack(type, currentStack, cfg, rng, compiled: null);
    }

    static ushort ComputeStack(
        ItemCatalog.BaseType type,
        ushort currentStack,
        FullStackDropsConfig cfg,
        Random rng,
        CompiledConfig? compiled)
    {
        if (cfg.IsEmpty || IsExcludedBase(type)) return currentStack;

        bool isGold = IsGold(type);
        if (!isGold && type.MaxStack <= 1) return currentStack;

        string? group = ClassifyItemGroup(type);
        if (group is null) return currentStack;

        int maxLimit = isGold
            ? Math.Clamp(type.MaxStack > 1 ? (int)type.MaxStack : FullStackDropsConfig.MaxGoldStack, 1, FullStackDropsConfig.MaxGoldStack)
            : Math.Clamp((int)type.MaxStack, 1, FullStackDropsConfig.MaxItemStack);

        if (TryFindOverride(type, cfg, compiled, out var ov))
        {
            if (ov.Disabled) return currentStack;
            if (!RollChance(ov.ChancePct, rng)) return currentStack;
            int ovTarget = RollTarget(ov.Mode, ov.FixedCount, ov.MinCount, ov.MaxCount, maxLimit, rng);
            return ApplyTarget(currentStack, ovTarget, maxLimit);
        }

        var rule = cfg.RuleForGroup(group);
        if (rule is null || !rule.IsActive) return currentStack;

        string mode = FullStackDropsConfig.NormalizeMode(rule.Mode);
        // Group random mode applies to every drop without requiring a chance percentage.
        if (mode != FullStackDropsConfig.ModeRandom && !RollChance(rule.ChancePct, rng))
            return currentStack;

        int target = RollTarget(mode, rule.FixedCount, rule.MinCount, rule.MaxCount, maxLimit, rng);
        return ApplyTarget(currentStack, target, maxLimit);
    }

    /// <summary>
    /// Computes the adjusted Delve Azurite amount using the configured group rule.
    /// Non-gold rules never decrease an already-rolled amount.
    /// </summary>
    internal static uint ComputeAzurite(uint currentAmount, FullStackGroupRule? rule, Random rng)
    {
        if (rule is null || !rule.IsActive || currentAmount == 0) return currentAmount;

        string mode = FullStackDropsConfig.NormalizeMode(rule.Mode);
        if (mode == FullStackDropsConfig.ModeFull)
            return currentAmount;

        if (mode != FullStackDropsConfig.ModeRandom && !RollChance(rule.ChancePct, rng))
            return currentAmount;

        int target = RollTarget(mode, rule.FixedCount, rule.MinCount, rule.MaxCount, FullStackDropsConfig.MaxAzuriteAmount, rng);
        return Math.Max(currentAmount, (uint)Math.Clamp(target, 1, FullStackDropsConfig.MaxAzuriteAmount));
    }

    static bool TryFindOverride(
        ItemCatalog.BaseType type,
        FullStackDropsConfig cfg,
        CompiledConfig? compiled,
        out FullStackParsedOverride ov)
    {
        ov = default!;
        int limit = IsGold(type) ? FullStackDropsConfig.MaxGoldStack : FullStackDropsConfig.MaxItemStack;

        if (compiled is not null)
        {
            if (compiled.Overrides.Count == 0) return false;
            if (!string.IsNullOrEmpty(type.Name) && compiled.Overrides.TryGetValue(type.Name, out var byName))
            {
                ov = byName;
                return true;
            }
            if (!string.IsNullOrEmpty(type.Id) && compiled.Overrides.TryGetValue(type.Id, out var byId))
            {
                ov = byId;
                return true;
            }
            return false;
        }

        if (cfg.Overrides is null || cfg.Overrides.Count == 0) return false;
        if (!string.IsNullOrEmpty(type.Name) && cfg.Overrides.TryGetValue(type.Name, out var rawName)
            && FullStackDropsConfig.TryParseOverride(rawName, out ov, limit))
            return true;
        if (!string.IsNullOrEmpty(type.Id) && cfg.Overrides.TryGetValue(type.Id, out var rawId)
            && FullStackDropsConfig.TryParseOverride(rawId, out ov, limit))
            return true;
        return false;
    }

    static bool RollChance(double chancePct, Random rng)
    {
        if (chancePct <= 0.0) return false;
        if (chancePct >= 100.0) return true;
        return rng.NextDouble() * 100.0 < chancePct;
    }

    static int RollTarget(string mode, int fixedCount, int minCount, int maxCount, int maxLimit, Random rng)
    {
        if (mode == FullStackDropsConfig.ModeFull)
            return maxLimit;
        if (mode == FullStackDropsConfig.ModeFixed)
            return Math.Clamp(fixedCount, 1, maxLimit);

        int lo = Math.Clamp(Math.Min(minCount, maxCount), 1, maxLimit);
        int hi = Math.Clamp(Math.Max(minCount, maxCount), 1, maxLimit);
        return lo >= hi ? lo : rng.Next(lo, hi + 1);
    }

    static ushort ApplyTarget(ushort currentStack, int target, int maxLimit)
    {
        int clamped = Math.Clamp(target, 1, maxLimit);
        return currentStack >= clamped ? currentStack : (ushort)clamped;
    }

    Func<Player, double, Task>? BindDelveAreaTick(Player start)
    {
        string areaId = start.Layout.Id;
        if (!areaId.StartsWith("Delve", StringComparison.Ordinal)
            || string.Equals(areaId, "Delve_Hub", StringComparison.Ordinal))
            return null;
        return TickDelveAzuriteAsync;
    }

    async Task TickDelveAzuriteAsync(Player player, double _)
    {
        if (player.Closed || player.LeavingArea) return;
        var fsCfg = _state.Current.Loot.FullStackDrops;
        var rule = fsCfg is { Enabled: true } ? fsCfg.Azurite : null;
        if (rule is null || !rule.IsActive)
        {
            if (_azuriteStates.TryGetValue(player, out var inactive))
                inactive.Initialized = false;
            return;
        }

        var world = Program.WorldOf(player);
        uint bal = ReadAzuriteBalance(world.AccountData.Get("delve"));
        var tracker = _azuriteStates.GetValue(player, _ => new AzuriteState());
        if (!tracker.Initialized)
        {
            tracker.Initialized = true;
            tracker.LastBalance = bal;
            return;
        }

        if (bal <= tracker.LastBalance)
        {
            tracker.LastBalance = bal;
            return;
        }

        uint delta = bal - tracker.LastBalance;
        uint target = ComputeAzurite(delta, rule, Game.AreaRng(player));
        if (target <= delta)
        {
            tracker.LastBalance = bal;
            return;
        }

        uint bonus = target - delta;
        uint finalBalance = bal;
        bool updated = world.AccountData.Change("delve", raw =>
        {
            JsonObject obj;
            try
            {
                obj = !string.IsNullOrWhiteSpace(raw) && JsonNode.Parse(raw) is JsonObject parsed
                    ? parsed
                    : new JsonObject();
            }
            catch
            {
                return null;
            }

            string key = obj.ContainsKey("Azurite") ? "Azurite"
                : obj.ContainsKey("azurite") ? "azurite"
                : "Azurite";
            uint cur = ReadUint(obj[key]);
            long next = Math.Clamp((long)cur + bonus, 0L, uint.MaxValue);
            finalBalance = (uint)next;
            obj[key] = finalBalance;
            return obj.ToJsonString();
        });

        tracker.LastBalance = updated ? finalBalance : bal;
        if (updated)
        {
            try
            {
                await Program.PlayerOf(player).Send(
                    InstanceDelve.AzuriteChanged(finalBalance),
                    $"0x0227 Full Stack Drops azurite bonus (+{bonus}) -> {finalBalance}").ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _log($"[fullstackdrops] failed to sync azurite balance: {ex.Message}");
            }
        }
    }

    static uint ReadAzuriteBalance(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0;
        try
        {
            if (JsonNode.Parse(raw) is not JsonObject obj) return 0;
            if (obj.TryGetPropertyValue("Azurite", out var n) || obj.TryGetPropertyValue("azurite", out n))
                return ReadUint(n);
            return 0;
        }
        catch
        {
            return 0;
        }
    }

    static uint ReadUint(JsonNode? node)
    {
        if (node is null) return 0;
        try
        {
            if (node is JsonValue v && v.TryGetValue<uint>(out uint u)) return u;
            if (node is JsonValue v2 && v2.TryGetValue<long>(out long l)) return (uint)Math.Clamp(l, 0, uint.MaxValue);
            return 0;
        }
        catch
        {
            return 0;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        foreach (var sub in _subscriptions)
        {
            try { sub.Dispose(); }
            catch { }
        }
        _subscriptions.Clear();
    }
}
