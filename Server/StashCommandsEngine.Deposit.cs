using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using Choice = BalanceStudio.StashRouteExplainer.Choice;

namespace BalanceStudio;

internal sealed partial class StashCommandsEngine
{
    static bool Page(AccountStash stash, int parent, int tab, ulong key) =>
        PersonalStashRouter.IsEligibleTab(stash, parent) && stash.PageKeyOf(tab) == key
        && stash.UniqueParent(tab) == parent && stash.TabType(tab) == stash.TabType(parent)
        && (tab == parent ? key == 0 : key != 0)
        && !stash.IsPublic(tab) && !PersonalStashRouter.IsPricedTabName(stash.NameOf(tab));

    static bool Destination(AccountStash stash, Choice c) =>
        stash.NameOf(c.Tab) == c.Name && stash.TabType(c.Tab) == c.Type && stash.AffinitiesOfTab(c.Tab) == c.Mask
        && Page(stash, c.Tab, c.Physical, c.Page);

    // Compare persisted contents as well as core stack compatibility. In particular, a slotted
    // tab may accept a merge solely on TypeHash. Never silently drop notes or other properties.
    static bool SameUnit(Item a, Item b) => PlayerInventories.CanStackTogether(a, b) && a.Note == b.Note &&
        (a == (b with { StackSize = a.StackSize }) ||
         JsonSerializer.Serialize(CharacterSaves.ToSaved(a with { StackSize = 1 })) ==
         JsonSerializer.Serialize(CharacterSaves.ToSaved(b with { StackSize = 1 })));

    static void VerifyGain(Job job, Item source, Choice choice, IReadOnlyList<InventoryItem> before,
        ItemMoves.Transfer t, int moved)
    {
        var expected = before.ToDictionary(i => i.Id);
        var touched = new HashSet<uint>();
        long gain = 0;
        var shape = Game.ShapeOf(source) ?? throw new Refusal("changed");
        foreach (var now in t.TabChanged)
        {
            var old = expected[now.Id];
            Require(touched.Add(now.Id) && old.Item.StackSize < now.Item.StackSize
                && !StashRouteExplainer.Protected(old.Item, job.Catalog) && SameUnit(old.Item, source)
                && now == (old with { Item = old.Item with { StackSize = now.Item.StackSize } }));
            expected[now.Id] = now;
            gain += now.Item.StackSize - old.Item.StackSize;
        }
        foreach (var added in t.TabAdded)
        {
            Require(added.Id != 0 && added.Item.StackSize > 0 && touched.Add(added.Id) && expected.TryAdd(added.Id, added)
                && added.Item == (source with { StackSize = added.Item.StackSize }));
            gain += added.Item.StackSize;
        }
        if (StashRules.IsGrid(choice.Type))
            Require(touched.All(id => expected[id].Item.StackSize <= Math.Max(1, (int)shape.MaxStack)));
        var actual = job.Stash.Inventory(choice.Physical).Items;
        Require(gain == moved && Same(actual, [.. expected.Values]));
        if (choice.Type == StashRules.Currency)
            Require(!actual.Any(i => Game.ShapeOf(i.Item) is { FullStack: not null, MaxStack: > 1 } s && i.Item.StackSize >= s.MaxStack));
    }

    static void VerifyTransfer(Job job, byte row, InventoryItem source, IReadOnlyList<InventoryItem> from,
        Choice c, IReadOnlyList<InventoryItem> before, ItemMoves.Transfer t)
    {
        Require(t.Tab == c.Physical && t.Row == row && t.InventoryItemId == source.Id && t.TabItemId == 0
            && t.LeftInTab == null && t.InventoryStacking == null && t.InventoryChanged.Count == 0
            && t.InventoryAdded.Count == 0 && t.ExtraInventory.Count == 0 && t.InventoryGone.Count == 0);
        int remaining = t.LeftInInventory?.Item.StackSize ?? 0;
        Require(remaining < source.Item.StackSize);
        var expected = from.Where(i => i.Id != source.Id).ToList();
        if (t.LeftInInventory is { } left)
        {
            Require(remaining > 0 && left == (source with { Item = source.Item with { StackSize = (ushort)remaining } })
                && job.Items.RowOf(source.Id) == row);
            expected.Add(left);
        }
        else Require(job.Items.RowOf(source.Id) == null);
        Require(Same(job.Items.Items(row), expected));
        VerifyGain(job, source.Item, c, before, t, source.Item.StackSize - remaining);
    }

    async Task<string> Deposit(Job job)
    {
        var stash = job.Stash;
        var budget = new StashRouteBudget(160_000, 150);
        var book = deposit.BookFor(job.Player);
        long order = deposit.RouteRevision, stamp = job.Items.Mutations;
        int tabCount = stash.Count, attempts = 0;
        bool Current() => deposit.RouteRevision == order && ReferenceEquals(book, deposit.BookFor(job.Player))
            && tabCount == stash.Count;
        bool full = false;
        UniqueIds(job.Items);
        foreach (byte row in job.Rows)
        {
            var items = job.Items.Items(row);
            if (!job.RowAllowed(row)) { job.Skipped += items.Count; continue; }
            Area(row, items);
            foreach (var source in items)
            {
                job.Guard();
                Require(Current() && job.Items.Mutations == stamp);
                if (!job.Safe(source)) { job.Skipped++; continue; }
                job.CheckSource(row, source);
                var plan = deposit.Route(job.Player, stash, source.Item, budget, explain: false);
                if (plan.Stop is "budget" or "conflict") return plan.Stop;
                if (plan.Stop != null) { job.Skipped++; continue; }
                bool moved = false;
                foreach (var c in plan.Choices)
                {
                    if (++attempts > 128 || !budget.Spend()) return "budget";
                    job.CheckSource(row, source);
                    Require(Current() && Destination(stash, c) && job.Items.Mutations == stamp);
                    var from = job.Items.Items(row);
                    var before = stash.Inventory(c.Physical).Items;
                    int last = stash.LastTab;
                    if (!budget.Spend(before.Count + from.Count)) return "budget";
                    budget.Pause();
                    var transfer = job.Commit(() =>
                    {
                        job.CheckSource(row, source);
                        UniqueIds(job.Items);
                        Require(Current() && Destination(stash, c) && stash.LastTab == last
                            && job.Items.Mutations == stamp && Same(job.Items.Items(row), from)
                            && Same(stash.Inventory(c.Physical).Items, before)
                            && !StashRouteExplainer.Converts(c.Type, source.Item, before)
                            && PersonalStashRouter.ResolvePhysicalTab(stash, c.Tab, source.Item, Game.ShapeOf) == c.Physical);
                        var t = ItemMoves.InventoryToStash(stash, job.Items, c.Tab, source.Id, Game.ShapeOf, out string why);
                        if (t == null)
                        {
                            // A full destination is the sole non-mutating retry case.
                            Require(why == "the tab is full" && stamp == job.Items.Mutations && last == stash.LastTab
                                && Same(job.Items.Items(row), from) && Same(stash.Inventory(c.Physical).Items, before));
                        }
                        else
                        {
                            VerifyTransfer(job, row, source, from, c, before, t);
                            Require(job.Items.Mutations == stamp + 1 && stash.LastTab == c.Tab);
                        }
                        UniqueIds(job.Items);
                        Require(Current() && Destination(stash, c) && job.RowAllowed(row));
                        return t;
                    });
                    if (transfer == null) { budget.Resume(); continue; }
                    stamp++;
                    job.Done++;
                    moved = true;
                    await Game.SendTransfer(job.Player, job.Items, stash, transfer, tabFirst: false);
                    if (transfer.LeftInInventory != null) return "partial";
                    budget.Resume();
                    break;
                }
                if (!moved) { job.Skipped++; full = true; }
            }
        }
        return full ? "full" : job.Done == 0 ? "empty" : "ok";
    }
}
