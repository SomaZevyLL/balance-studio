using GameServer.Core.Protocol.Instance;
using System.Text.Json;

namespace BalanceStudio;

internal sealed partial class StashCommandsEngine
{
    sealed record MapInput(int Tab, InventoryItem Item);
    sealed record MapPage(int Index, ulong Key, string Name, InventoryItem[] Before);
    sealed record Exchange(int Parent, string Name, uint Mask, int Count, MapInput[] Inputs,
        MapPage[] Sources, MapPage Target, Item Result);

    static ItemCatalog.BaseType? PlainType(ItemCatalog catalog, int tier)
    {
        var type = catalog.ById($"Metadata/Items/Maps/MapKeyTier{tier}");
        return tier is >= 1 and <= 16 && type is { Supported: true } && catalog.Stash.MapTier(type.Hash) == tier
            && !ItemDrops.IsRetired(type.Id) && type.Components.Contains("MapKey") ? type : null;
    }

    // Only plain, identical map keys. A reward, an area binding or another saved property
    // must never silently disappear in a 3-to-1 conversion.
    static bool Plain(Job job, Item item, ItemCatalog.BaseType type)
    {
        if (item.TypeHash != type.Hash || item.Rarity != ItemRarity.Normal || !item.Identified
            || item.StackSize != 1 || item.Mirrored || item.Corrupted || item.Influences != ItemInfluence.None
            || item.MapKey != null || item.Mods.Count != 0 || item.Note != null || item.Quality != 0
            || StashRouteExplainer.Protected(item, job.Catalog) || job.Stash.MapIdentity(item).Group != 0) return false;
        var plain = ItemCatalog.Create(type) with { ItemLevel = item.ItemLevel };
        return JsonSerializer.Serialize(CharacterSaves.ToSaved(item)) == JsonSerializer.Serialize(CharacterSaves.ToSaved(plain));
    }

    static Exchange? NextExchange(Job job, StashRouteBudget budget)
    {
        var stash = job.Stash;
        MapPage Snapshot(int i) => new(i, stash.PageKeyOf(i), stash.NameOf(i), [.. stash.Inventory(i).Items]);
        if (!budget.Spend(stash.Count)) throw new Refusal("budget");
        for (int parent = 0; parent < stash.Count; parent++)
        {
            if (stash.TabType(parent) != StashRules.Map || stash.PageKeyOf(parent) != 0
                || !PersonalStashRouter.IsEligibleTab(stash, parent)) continue;
            var groups = new Dictionary<(uint Type, byte Level), List<MapInput>>();
            if (!budget.Spend(stash.Count)) throw new Refusal("budget");
            foreach (int page in stash.MapChildren(parent))
            {
                ulong key = stash.PageKeyOf(page);
                uint hash = AccountStash.MapTypeHashOf(key);
                if (!Page(stash, parent, page, key) || AccountStash.MapGroupOf(key) != 0
                    || job.Catalog.Stash.MapTier(hash) is not int tier || tier is < 1 or >= 16
                    || PlainType(job.Catalog, tier) is not { } type || type.Hash != hash) continue;
                foreach (var it in stash.Inventory(page).Items)
                {
                    if (!budget.Spend(8)) throw new Refusal("budget");
                    if (!Plain(job, it.Item, type)) continue;
                    var group = (hash, it.Item.ItemLevel);
                    if (!groups.TryGetValue(group, out var list)) groups[group] = list = [];
                    list.Add(new(page, it));
                    if (list.Count != 3) continue;
                    var next = PlainType(job.Catalog, tier + 1) ?? throw new Refusal("changed");
                    var output = ItemCatalog.Create(next) with { ItemLevel = (byte)(68 + tier) };
                    Require(Plain(job, output, next));
                    int dest = stash.MapDestination(parent, output, Game.ShapeOf);
                    Require(dest >= 0 && dest != parent && Page(stash, parent, dest, stash.PageKeyOf(dest))
                        && stash.MapPageTakes(stash.PageKeyOf(dest), output) && stash.Holds(dest, output));
                    return new(parent, stash.NameOf(parent), stash.AffinitiesOfTab(parent), stash.Count, [.. list],
                        list.Select(i => i.Tab).Distinct().Select(Snapshot).ToArray(), Snapshot(dest), output);
                }
            }
        }
        return null;
    }

    static InventoryItem TradeThree(Job job, Exchange plan)
    {
        var stash = job.Stash;
        var target = plan.Target;
        var pages = plan.Sources.Append(target).ToArray();
        var contents = pages.ToDictionary(p => p.Index, p => p.Before.ToList());
        void CheckPages()
        {
            job.Guard();
            Require(stash.Count == plan.Count && stash.NameOf(plan.Parent) == plan.Name
                && stash.TabType(plan.Parent) == StashRules.Map && stash.AffinitiesOfTab(plan.Parent) == plan.Mask);
            foreach (var page in pages)
                Require(Page(stash, plan.Parent, page.Index, page.Key) && page.Name == stash.NameOf(page.Index)
                    && Same(stash.Inventory(page.Index).Items, contents[page.Index]));
        }

        CheckPages();
        var ids = pages.SelectMany(p => p.Before).Select(it => it.Id).ToArray();
        Require(!ids.Contains(0u) && ids.Distinct().Count() == ids.Length && plan.Inputs.Length == 3
            && plan.Inputs.Select(i => i.Item.Id).Distinct().Count() == 3
            && plan.Inputs.All(i => i.Tab != target.Index && contents[i.Tab].Contains(i.Item)
                && !StashRouteExplainer.Protected(i.Item.Item, job.Catalog) && stash.MapPageTakes(stash.PageKeyOf(i.Tab), i.Item.Item))
            && stash.MapDestination(plan.Parent, plan.Result, Game.ShapeOf) == target.Index);
        foreach (var input in plan.Inputs)
        {
            CheckPages();
            Require(stash.Take(input.Tab, input.Item.Id) == input.Item && contents[input.Tab].Remove(input.Item));
        }
        // Confirm the real three removals, including unchanged neighbours, before any output.
        CheckPages();
        Require(plan.Inputs.All(i => !stash.Inventory(i.Tab).Items.Any(actual => actual.Id == i.Item.Id))
            && stash.MapDestination(plan.Parent, plan.Result, Game.ShapeOf) == target.Index
            && stash.Holds(target.Index, plan.Result));
        if (stash.AddStacked(target.Index, plan.Result, Game.ShapeOf, out _) is not
            { Left: 0, Added.Count: 1, Changed.Count: 0 } put) throw new Refusal("full");
        var result = put.Added[0];
        Require(result.Id != 0 && !ids.Contains(result.Id) && result.Item == plan.Result);
        contents[target.Index].Add(result);
        CheckPages();
        return result;
    }

    static async Task<string> UpgradeMaps(Job job)
    {
        var budget = new StashRouteBudget(200_000, 200);
        for (int i = 0; i < 32; i++)
        {
            job.Guard();
            var plan = NextExchange(job, budget);
            if (plan == null) return job.Done == 0 ? "empty" : "ok";
            budget.Pause();
            var result = job.Commit(() => TradeThree(job, plan));
            job.Done++;
            foreach (var group in plan.Inputs.GroupBy(i => i.Tab))
                await Game.SendTabChange(job.Player, job.Stash, group.Key, group.Select(i => i.Item.Id).ToArray(), [],
                    "BS map upgrade inputs");
            await Game.SendTabChange(job.Player, job.Stash, plan.Target.Index, [], [result], "BS map upgrade output");
            budget.Resume();
        }
        return "budget";
    }
}
