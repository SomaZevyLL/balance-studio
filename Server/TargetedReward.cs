using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal static class TargetedReward
{
    // Encounter uniques can have no natural weight. Respect explicit bans without requiring a natural drop.
    internal static bool Allowed(LootBalanceHooks loot, LootBalanceConfig cfg, Player player,
        UniqueCatalog.Definition def, DropContext? context)
    {
        bool hard = player.LeagueModule?.HardMode == true;
        return GameEvents.AllowsLoot(player) && !ItemDrops.IsRetired(def.BaseTypeId) && !loot.IsItemBlocked(cfg, def.BaseTypeId)
            && !loot.BlockedUnique(cfg, def.Name, def.BaseTypeId, context, hard)
            && Game.UniquesFor(player).OverlayWeight(def.Name, hard) is not <= 0
            && !(loot.BossLoot.Moderation?.TryGetActiveShadowBan(player.Character.Account, out var ban) == true
                && ban.SuppressUniqueDrops);
    }
}

internal sealed class ShippingDrops : IDisposable
{
    internal const string Alliance = "Honoured Alliance", Tale = "Warrior's Tale", Masterwork = "Serle's Masterwork";
    readonly BalanceStudioState _state;
    readonly LootBalanceHooks _loot;
    readonly ConditionalWeakTable<List<Item>, object> _prepared = new();
    readonly IDisposable _hook;
    int _disposed;

    internal ShippingDrops(BalanceStudioState state, LootBalanceHooks loot, string owner)
    {
        _state = state;
        _loot = loot;
        _hook = GameEvents.RewardPool.Add(owner, OnPool);
    }

    internal void OnPool(RewardPoolRoll roll)
    {
        var snapshot = _state.Current;
        var cfg = snapshot.EffectiveTargeted;
        if (!cfg.ShippingActive || Volatile.Read(ref _disposed) != 0
            || roll.PoolId != EncountersConfig.SettlersShippingPoolId
            || !roll.Details.TryGetValue("port", out string? port)
            || roll.Player?.Pools is not { } pools || TargetedDropsConfig.External) return;
        bool karui = port is "NgakanuIsland" or "TeOnui" or "MotiAro";
        if (karui ? pools.Level < 20 || roll.Details.GetValueOrDefault("quota") != "1"
                  : port != "Kalguuran" || pools.Level < 53) return;

        // Re-wrapping the same reward list must not retry even a miss. A stale town plan
        // is discarded by the core; its replacement owns a new list, with no external grant here.
        if (!_prepared.TryAdd(roll.Rewards, this)) return;
        var player = roll.Player;
        var uniques = Game.UniquesFor(player);
        var items = Game.ItemsFor(player);
        var rng = Game.AreaRng(player);
        byte level = (byte)Math.Clamp(Math.Max(75, (int)pools.Level + 2), 68, 86);
        void Add(string name, double chance)
        {
            if (chance <= 0 || uniques.Find(name) is not { } def || def.Name != name
                || !TargetedReward.Allowed(_loot, snapshot.Loot, player, def, null)) return;
            foreach (var item in roll.Rewards)
                if (item.Rarity == ItemRarity.Unique && uniques.NameOf(item) == name)
                {
                    ItemDropPipeline.ProtectTargeted(item);
                    return;
                }
            if (rng.NextDouble() * 100 >= chance
                || uniques.Create(def with { ItemLevel = level }, rng) is not { } result
                || items.ByHash(result.TypeHash) is not { Supported: true } type || type.Id != def.BaseTypeId) return;
            // The native shipping store serializes items. Identified survives that round trip
            // and also excludes the item from Anywhere after its weak receipt has gone away.
            var reward = result with { ItemLevel = level, Identified = true };
            ItemDropPipeline.ProtectTargeted(reward);
            roll.Rewards.Add(reward);
        }
        if (karui)
        {
            Add(Alliance, cfg.AllianceChancePct);
            Add(Tale, cfg.TaleChancePct);
        }
        else Add(Masterwork, cfg.MasterworkChancePct);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _hook.Dispose();
        _prepared.Clear();
    }
}
