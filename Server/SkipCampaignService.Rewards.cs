using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class SkipCampaignService
{
    internal const string RewardClaimKey = "balance-studio.skip-campaign.rewards.v1";
    static bool Grantable(ItemCatalog.BaseType? bt) => bt is
        { Supported: true, Width: > 0, Height: > 0, Quest: null, QuestContract: null }
        && !FullStackDropsEngine.IsGold(bt) && !Program.Items.Stash.IsQuestItem(bt.Hash);

    // Search suggestions may be approximate. A persisted reward must refer to an
    // exact base ID, unique key or unambiguous display name.
    internal static bool ResolveReward(SkipCampaignRewardEntry? entry, UniqueCatalogBridge catalog,
        out ItemCatalog.BaseType? bt, out UniqueDescriptor? unique, out int maximum)
    {
        bt = null;
        unique = null;
        maximum = 0;
        if (Program.Items is null || entry is null || string.IsNullOrWhiteSpace(entry.Target)
            || entry.Target.Length > 200) return false;
        string q = entry.Target.Trim();
        string kind = entry.Kind?.Trim().ToLowerInvariant() ?? "";
        if (kind is not ("unique" or "currency" or "item" or "auto")) return false;
        if (kind != "unique")
        {
            bt = Program.Items.ById(q);
            if (bt is null)
            {
                var bases = Program.Items.All.Where(b => b.Name.Equals(q, StringComparison.OrdinalIgnoreCase) && Grantable(b))
                    .Take(2).ToArray();
                if (bases.Length > 1) return false;
                bt = bases.FirstOrDefault();
            }
            if (bt is not null)
            {
                if (!Grantable(bt) || kind == "currency" && bt.Class != "StackableCurrency") return false;
                maximum = bt.MaxStack > 1 ? 100_000 : 20;
                return true;
            }
        }
        if (kind is not ("auto" or "unique")) return false;
        unique = catalog.ByKey(q);
        if (unique is null)
        {
            var matches = catalog.All.Where(u => u.Name.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                $"{u.Name} ({u.BaseName})".Equals(q, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            if (matches.Length != 1) return false;
            unique = matches[0];
        }
        if (!Grantable(Program.Items.ById(unique.BaseTypeId))) return false;
        maximum = 20;
        return true;
    }

    internal bool ValidateRewards(SkipCampaignConfig cfg, out int[] limits, out int row) =>
        ValidateRewards(cfg, _uniqueCatalog, out limits, out row);

    internal static bool ValidateRewards(SkipCampaignConfig cfg, UniqueCatalogBridge catalog, out int[] limits, out int row)
    {
        row = 0;
        limits = [];
        if (cfg.ExtraRewards is not { Count: <= 100 } rewards) return false;
        var totals = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        limits = new int[rewards.Count];
        foreach (var entry in rewards)
        {
            ++row;
            if (!ResolveReward(entry, catalog, out var bt, out var unique, out int max)
                || entry.Amount < 1 || entry.Amount > max) return false;
            var key = unique?.Key ?? bt!.Id;
            int total = totals.GetValueOrDefault(key) + entry.Amount;
            if (total > max) return false;
            totals[key] = total;
            limits[row - 1] = max;
        }
        return true;
    }

    internal int[] RewardLimits(SkipCampaignConfig cfg) => cfg.ExtraRewards.Select(e =>
        ResolveReward(e, _uniqueCatalog, out _, out _, out int max) ? max : 0).ToArray();

    // The personal stash is already keyed by account and league. A pending batch
    // belongs to the original character even after a change of payout policy.
    internal static bool ReserveRewards(AccountStash stash, string owner, SkipCampaignConfig cfg, SkipCampaignProgress progress)
    {
        if (progress.PerCharacterRewards ?? cfg.PerCharacterRewards) return true;
        if (progress.PendingRewards is not null && progress.GoldGranted)
        {
            // Also adopt pre-6.2c pending rewards. Never discard an existing entitlement.
            if (progress.PerCharacterRewards is null)
            {
                stash.ChangeModuleData(RewardClaimKey, prior => prior is null ? owner : null);
                return true;
            }
            if (stash.ModuleData(RewardClaimKey) != owner)
                throw new InvalidOperationException("Pending Skip Campaign reward owner changed.");
            return true;
        }
        if (cfg.StartingGold == 0 && cfg.ExtraRewards.Count == 0) return true;
        if (!PersonalStashRouter.IsPersonalStash(stash) || string.IsNullOrWhiteSpace(owner))
            throw new InvalidOperationException("Personal reward target unavailable.");
        return stash.ChangeModuleData(RewardClaimKey, prior => prior is null ? owner : null);
    }

    internal static int RouteReward(PlayerInventories inv, AccountStash stash, Item item, bool expanded,
        List<(byte Row, PlayerInventories.Stacking Changes)> inventory, List<(int Tab, AccountStash.Stacking Changes)> deposits)
    {
        int left = Math.Max(1, (int)item.StackSize);
        void TryBag(byte row)
        {
            var result = inv.AddStacked(row, item with { StackSize = (ushort)left }, Game.ShapeOf);
            if (!result.Any) return;
            inventory.Add((row, result));
            left = result.Left;
        }
        TryBag(PlayerInventories.MainInventory);
        if (left > 0 && expanded) TryBag(PlayerInventories.ExpandedInventory);
        if (left == 0 || !PersonalStashRouter.IsPersonalStash(stash)) return left;
        for (int i = 0; i < stash.Count && left > 0; ++i)
        {
            if (!PersonalStashRouter.IsEligibleOrdinaryTab(stash, i)) continue;
            var result = stash.AddStacked(i, item with { StackSize = (ushort)left }, Game.ShapeOf, out _);
            if (result is not { Any: true }) continue;
            deposits.Add((i, result));
            left = result.Left;
        }
        return left;
    }
}
