using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal static class StashRouteExplainer
{
    internal sealed record Choice(int Tab, int Physical, byte Affinity, string Name, byte Type, uint Mask, ulong Page);
    internal sealed record Step(string Source, string? Rule, int Tab, string? Name, int? Physical, byte Affinity, string? Reason);
    internal sealed record Verdict(string Id, string Status, string[] Conditions);

    internal sealed class Plan
    {
        internal readonly List<Choice> Choices = [];
        internal readonly List<Step> Steps = [];
        internal readonly List<Verdict> Rules = [];
        internal string? Stop;
        internal object Report() => new
        {
            ok = true, stop = Stop, rules = Rules, steps = Steps,
            physical = Choices.FirstOrDefault()?.Physical, spaceGuaranteed = false
        };
    }

    internal static bool Protected(Item item, ItemCatalog catalog) => item.Reservation != null || item.Stolen
        || (item.HeaderFlags & 2) != 0 || item.MercenaryLocked || item.Foreseeing || item.Components.Contains("Quest")
        || catalog.Stash.IsQuestItem(item.TypeHash);

    internal static bool Busy(Player player, PlayerInventories items) => player.Trade != null || player.Sale != null
        || player.ForesightRequest != null || items.Items(PlayerInventories.Cursor).Count != 0 || items.Offered().Count != 0;

    // Full shards can change type during AddStacked, or later during SendTransfer for Currency.
    // Refuse just that destination before the move. Manual affinity clicks retain core behaviour.
    internal static bool Converts(byte type, Item item, IReadOnlyList<InventoryItem> contents)
    {
        var shape = Game.ShapeOf(item);
        if (shape is { FullStack: not null, MaxStack: > 1 } s && (item.StackSize >= s.MaxStack ||
            contents.Any(i => i.Item.TypeHash == item.TypeHash && i.Item.StackSize + item.StackSize >= s.MaxStack)))
            return true;
        return type == StashRules.Currency && contents.Any(i => Game.ShapeOf(i.Item) is { FullStack: not null, MaxStack: > 1 } old
            && i.Item.StackSize >= old.MaxStack);
    }

    // No movement, reservation, page creation or trial insertion. In hook mode
    // the client/core supplies the fallback, and Keep deliberately has no effect.
    internal static Plan Build(Player player, AccountStash stash, Item item, StashAffinityStore.Book book,
        DepositEngine.ConfirmedPriority? confirmed, StashRouteBudget budget, bool hook = false, bool explain = false)
    {
        var plan = new Plan();
        var catalog = Game.ItemsFor(player);
        var type = catalog.ByHash(item.TypeHash);
        if (!PersonalStashRouter.IsPersonalStash(stash) || type is not { Supported: true }
            || ItemDrops.IsRetired(type.Id) || Protected(item, catalog))
        {
            plan.Stop = "protected";
            return plan;
        }
        // Native map destination/affinity checks also inspect item rolls.
        if (!item.Identified && item.Mods.Any(m => m.Section is ModSection.Explicit or ModSection.Hidden))
            item = item with { Mods = [.. item.Mods.Where(m => m.Section is not (ModSection.Explicit or ModSection.Hidden))] };
        bool keep = !hook && book.Keep.Any(k => StashAffinityRules.BaseMatches(type, k));
        var seen = new HashSet<int>();
        var changed = new HashSet<int>();
        var affinities = catalog.Stash.AffinitiesOf(item.TypeHash);
        byte Compatible(uint mask)
        {
            if (item.Rarity == ItemRarity.Unique && PersonalStashRouter.HasAffinity(mask, StashRules.Unique))
                return StashRules.Unique;
            foreach (int a in affinities)
                if (PersonalStashRouter.HasAffinity(mask, a)) return (byte)a;
            return 0;
        }

        void Consider(int tab, string source, string? rule = null, StashAffinityRules.Target? expected = null,
            byte priority = 0, bool stale = false)
        {
            if (!budget.Spend(4)) return;
            byte? tabType = stash.TabType(tab);
            string name = stash.NameOf(tab);
            uint mask = stash.AffinitiesOfTab(tab);
            string? reason = PersonalStashRouter.Rejection(tab, stash.IsShownTab(tab), stash.IsPublic(tab), tabType, name);
            if (reason == null && (stale || expected != null && (expected.Name != name || expected.Type != tabType)))
            {
                reason = "stale";
                if (expected != null) changed.Add(tab);
            }
            if (source is "affinity" or "reserve" && changed.Contains(tab)) reason = "stale";
            byte affinity = priority == 0 ? Compatible(mask) :
                affinities.Contains(priority) && PersonalStashRouter.HasAffinity(mask, priority) ? priority : (byte)0;
            if (reason == null && affinity == 0 && (hook || priority != 0)) reason = "mask";
            if (reason == null && seen.Contains(tab)) reason = "duplicate";
            int physical = -1;
            if (reason == null)
            {
                if (tabType is StashRules.Map or StashRules.Unique or StashRules.Breach && !budget.Spend(stash.Count)) return;
                physical = PersonalStashRouter.ResolvePhysicalTab(stash, tab, item, Game.ShapeOf);
                if (physical < 0) reason = "incompatible";
                else if (!hook && (tabType == StashRules.Currency || Game.ShapeOf(item)?.FullStack != null)
                    && stash.Inventory(physical).Items is var contents
                    && (!budget.Spend(contents.Count) || Converts(tabType!.Value, item, contents))) reason = "conversion";
                else
                {
                    seen.Add(tab);
                    if (keep) reason = "keep";
                    else plan.Choices.Add(new(tab, physical, affinity, name, tabType!.Value, mask, stash.PageKeyOf(physical)));
                }
            }
            if (explain && plan.Steps.Count < 512)
                plan.Steps.Add(new(source, rule, tab, physical >= 0 ? name : null, physical >= 0 ? physical : null, affinity, reason));
        }

        if (book.Enabled && book.Rules.Length != 0)
        {
            var facts = new StashAffinityRules(catalog, Game.RollsFor(player), item, type, budget);
            foreach (var rule in book.Rules)
            {
                if (!budget.Spend()) break;
                if (!rule.Enabled)
                {
                    if (explain) plan.Rules.Add(new(rule.Id, "disabled", []));
                    continue;
                }
                bool match = true;
                List<string>? outcomes = explain ? [] : null;
                foreach (var c in rule.Conditions)
                {
                    var outcome = facts.Check(c);
                    outcomes?.Add(outcome);
                    match &= outcome == "match";
                    if (budget.Exhausted) break;
                }
                if (explain) plan.Rules.Add(new(rule.Id, match ? "match" : "miss", outcomes!.ToArray()));
                if (match)
                    foreach (var tab in rule.Tabs) Consider(tab.Index, "rule", rule.Id, tab);
            }
        }
        if (!budget.Exhausted && confirmed != null)
        {
            bool stale = confirmed.TabCount != stash.Count || !confirmed.Stash.TryGetTarget(out var old) || !ReferenceEquals(stash, old)
                || confirmed.Snapshot.Any(t => !budget.Spend() || !PersonalStashRouter.IsEligibleTab(stash, t.Index)
                    || stash.TabType(t.Index) != t.Type || stash.NameOf(t.Index) != t.Name || stash.AffinitiesOfTab(t.Index) != t.RawMask);
            foreach (var pair in confirmed.Order)
                if (affinities.Contains(pair.Affinity)) Consider(pair.Tab, "priority", priority: pair.Affinity, stale: stale);
        }
        if (!hook && budget.Spend(stash.Count))
        {
            int? primary = stash.FindAffinityTab(item, Game.ShapeOf);
            if (primary is int first) Consider(first, "affinity");
            List<int> reserve = [];
            for (int i = 0; i < stash.Count && budget.Spend(); i++)
            {
                if (i == primary || stash.PageKeyOf(i) != 0) continue;
                if (Compatible(stash.AffinitiesOfTab(i)) != 0) Consider(i, "affinity");
                else if (stash.TabType(i) is byte t && StashRules.IsGrid(t)) reserve.Add(i);
            }
            foreach (int i in reserve) Consider(i, "reserve");
        }
        if (budget.Exhausted)
        {
            plan.Stop = "budget";
            plan.Choices.Clear();
        }
        else if (keep) plan.Stop = "keep";
        else if (plan.Choices.Count == 0) plan.Stop = "none";
        return plan;
    }
}
