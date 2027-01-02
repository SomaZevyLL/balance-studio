using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal sealed partial class PolishLoot
{
    IDisposable? _pool;
    PolishConfig? _shipping;
    readonly ConditionalWeakTable<List<Item>, object> _processed = new();
    // Keep the configured port bonus exact even when that subscriber ran first. This receipt is shipment-local.
    static readonly ConditionalWeakTable<List<Item>, Item> Quotas = new();
    static int _shippingOwners;
    internal static void ReserveQuota(List<Item> rewards, Item stack)
    {
        if (Volatile.Read(ref _shippingOwners) > 0) Quotas.AddOrUpdate(rewards, stack);
    }

    void SetShipping(PolishConfig? cfg)
    {
        Volatile.Write(ref _shipping, cfg);
        if (cfg is not null && _pool is null)
        {
            _pool = GameEvents.RewardPool.Add(owner, OnPool);
            Interlocked.Increment(ref _shippingOwners);
        }
        else if (cfg is null && Interlocked.Exchange(ref _pool, null) is { } old)
        {
            Interlocked.Decrement(ref _shippingOwners);
            old.Dispose();
        }
    }

    void OnPool(RewardPoolRoll roll)
    {
        if (Volatile.Read(ref _shipping) is not { } cfg || roll.PoolId != EncountersConfig.SettlersShippingPoolId
            || roll.Rewards.Count == 0 || !_processed.TryAdd(roll.Rewards, this)) return;
        try
        {
            // The same plan can be wrapped more than once. Commit only after every roll has succeeded.
            var scaled = ScaleShipment(roll.Player, roll.Rewards, cfg, Game.AreaRng(roll.Player));
            roll.Rewards.Clear();
            roll.Rewards.AddRange(scaled);
        }
        catch (Exception ex) { log($"[shipping] Keeping the original rewards: {ex.Message}"); }
    }

    internal static long RoundShipment(double amount, Random rng)
    {
        long whole = (long)Math.Floor(amount);
        double fraction = amount - whole;
        return fraction > 0 && rng.NextDouble() < fraction ? whole + 1 : whole;
    }

    internal static List<Item> ScaleShipment(Player player, List<Item> rewards, PolishConfig cfg, Random rng)
    {
        var catalog = Game.ItemsFor(player);
        var result = new List<Item>(rewards.Count);
        Quotas.TryGetValue(rewards, out var quota);
        // A split currency reward has one fractional roll for the total. Never merge different item states.
        var stacks = new Dictionary<(uint, byte, bool, bool), (Item First, int Max, long Count, double Factor)>();
        foreach (var item in rewards)
        {
            if (ReferenceEquals(item, quota) || ItemDropPipeline.Reserved(item) || catalog.ByHash(item.TypeHash) is not
                { Supported: true, Quest: null, QuestContract: null } type || type.Class is "Map" or "MapKey"
                || type.Id.StartsWith("Metadata/Items/Scarabs/", StringComparison.Ordinal))
            {
                result.Add(item);
                continue;
            }
            if (item.Rarity == ItemRarity.Unique)
            {
                var uniques = Game.UniquesFor(player);
                // Protect the P6.6b items even when its subscriber runs later or the weak receipt is gone.
                if (cfg.ShippingUniques == 1 || uniques.DefinitionOf(item) is not { } definition
                    || definition.Name is ShippingDrops.Alliance or ShippingDrops.Tale or ShippingDrops.Masterwork)
                {
                    result.Add(item);
                    continue;
                }
                long copies = RoundShipment(cfg.ShippingUniques, rng);
                if (copies > 0) result.Add(item);
                for (int n = 1; n < copies; n++)
                    if (uniques.Create(definition, rng) is { } extra)
                        result.Add(extra with { ItemLevel = item.ItemLevel, Identified = item.Identified });
                continue;
            }

            bool tattoo = type.Id.StartsWith("Metadata/Items/Currency/AncestralTattoo", StringComparison.Ordinal)
                || type.Id.StartsWith("Metadata/Items/Currency/Runegraft", StringComparison.Ordinal);
            if ((tattoo || type.Class == "StackableCurrency") && item.Mods.Count == 0)
            {
                double factor = tattoo ? cfg.ShippingTattoos : cfg.ShippingCurrency;
                if (factor == 1) { result.Add(item); continue; }
                var key = (type.Hash, item.ItemLevel, item.Identified, item.Corrupted);
                int count = Math.Max(1, (int)item.StackSize);
                stacks[key] = stacks.TryGetValue(key, out var old)
                    ? old with { Count = old.Count + count }
                    : (item, Math.Max(1, (int)type.MaxStack), count, factor);
                continue;
            }
            if (cfg.ShippingEquipment == 1 || !LootBalanceHooks.IsEquipmentClass(type.Class) || type.Stackable
                || item.Rarity is not (ItemRarity.Rare or ItemRarity.Magic))
            {
                result.Add(item);
                continue;
            }
            long pieces = RoundShipment(cfg.ShippingEquipment, rng);
            if (pieces > 0) result.Add(item);
            for (int n = 1; n < pieces; n++)
            {
                var fresh = ItemCatalog.Create(type, random: rng) with { ItemLevel = item.ItemLevel };
                result.Add(Game.RollsFor(player).Roll(fresh, item.Rarity, rng) with { Identified = item.Identified });
            }
        }
        foreach (var (first, max, count, factor) in stacks.Values)
            for (long left = RoundShipment(count * factor, rng); left > 0; left -= max)
                result.Add(first with { StackSize = (ushort)Math.Min(left, max) });
        return result;
    }
}
