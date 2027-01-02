using System.Diagnostics;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal sealed partial class StashCommandsEngine
{
    sealed record RowPlan(byte Row, InventoryItem[] Before, InventoryItem[] After)
    {
        internal uint[] Removed => Before.Except(After).Select(i => i.Id).ToArray();
        internal InventoryItem[] Placed => After.Except(Before).ToArray();
    }

    static bool Same(IReadOnlyList<InventoryItem> actual, IReadOnlyList<InventoryItem> expected) =>
        actual.Count == expected.Count && actual.OrderBy(i => i.Id).SequenceEqual(expected.OrderBy(i => i.Id));

    static void UniqueIds(PlayerInventories items)
    {
        var ids = new HashSet<uint>();
        foreach (var i in items.Items(0).Concat(items.Items(PlayerInventories.ExpandedInventory)))
            Require(i.Id != 0 && ids.Add(i.Id));
    }

    static void CheckRows(Job job, List<RowPlan> rows, long mutations, bool after)
    {
        job.Guard();
        UniqueIds(job.Items);
        foreach (var plan in rows)
        {
            Require(job.RowAllowed(plan.Row), "protected");
            Require(Same(job.Items.Items(plan.Row), after ? plan.After : plan.Before));
        }
        Require(mutations == job.Items.Mutations);
    }

    static async Task SendRows(Job job, List<RowPlan> rows)
    {
        foreach (var plan in rows)
            await Program.Send(job.Player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(plan.Row),
                job.Items.NextRevision(plan.Row), plan.Removed, plan.Placed), "0x00bf BS inventory");
        foreach (var plan in rows) await GameEvents.RunInventoryChanged(job.Player, plan.Row);
    }

    static ulong Cells(int x, int y, int w, int h, int width, int height)
    {
        Require(w > 0 && h > 0 && x + w <= width && y + h <= height && width * height <= 64, "pack");
        ulong mask = 0;
        for (int j = y; j < y + h; j++) mask |= ((1UL << w) - 1) << (j * width + x);
        return mask;
    }

    static int Area(byte row, IReadOnlyList<InventoryItem> items)
    {
        var grid = PlayerInventories.SlotFor(row);
        int area = 0;
        ulong occupied = 0;
        Require(items.Count <= grid.Width * grid.Height, "pack");
        foreach (var it in items)
        {
            var shape = Game.ShapeOf(it.Item) ?? throw new Refusal("pack");
            var mask = Cells(it.X, it.Y, shape.Width, shape.Height, grid.Width, grid.Height);
            Require((occupied & mask) == 0, "pack");
            occupied |= mask;
            area += shape.Width * shape.Height;
        }
        return area;
    }

    // Each grid is at most 60 cells. The two grids share one search deadline and attempt limit.
    sealed class PackGrid
    {
        readonly Stopwatch clock = Stopwatch.StartNew();
        int attempts = 80_000;

        internal RowPlan Plan(Job job, byte row)
        {
            var grid = PlayerInventories.SlotFor(row);
            var before = job.Items.Items(row).ToArray();
            Require(job.RowAllowed(row) && before.All(job.Safe), "protected");
            int area = Area(row, before);
            var sorted = before.Select(i => (Item: i, Shape: Game.ShapeOf(i.Item)!.Value,
                    Name: job.Catalog.ByHash(i.Item.TypeHash)?.Name ?? ""))
                .OrderByDescending(t => t.Shape.Width * t.Shape.Height)
                .ThenByDescending(t => t.Shape.Height).ThenByDescending(t => t.Shape.Width)
                .ThenBy(t => t.Shape.Class, StringComparer.Ordinal).ThenBy(t => t.Name, StringComparer.Ordinal)
                .ThenByDescending(t => t.Item.Item.Rarity).ThenByDescending(t => t.Item.Item.StackSize)
                .ThenBy(t => t.Item.Id).ToArray();
            var after = new InventoryItem[before.Length];
            bool Place(int index, ulong occupied)
            {
                if (index == sorted.Length) return true;
                var (item, s, _) = sorted[index];
                for (byte y = 0; y + s.Height <= grid.Height; y++)
                    for (byte x = 0; x + s.Width <= grid.Width; x++)
                    {
                        if (--attempts < 0 || clock.ElapsedMilliseconds >= 75) throw new Refusal("budget");
                        ulong mask = Cells(x, y, s.Width, s.Height, grid.Width, grid.Height);
                        if ((occupied & mask) != 0) continue;
                        after[index] = item with { X = x, Y = y };
                        if (Place(index + 1, occupied | mask)) return true;
                    }
                return false;
            }
            Require(Place(0, 0) && area == Area(row, after), "pack");
            return new(row, before, after);
        }
    }

    static void VerifySort(Job job, RowPlan plan)
    {
        var old = plan.Before.ToDictionary(i => i.Id);
        foreach (var item in plan.After)
            Require(job.Safe(item) && old.Remove(item.Id, out var prev)
                && item == (prev with { X = item.X, Y = item.Y }), "protected");
        Require(old.Count == 0 && Area(plan.Row, plan.Before) == Area(plan.Row, plan.After));
    }

    static async Task<string> Sort(Job job)
    {
        long stamp = job.Items.Mutations;
        UniqueIds(job.Items);
        var pack = new PackGrid();
        var plans = job.Rows.Select(row => pack.Plan(job, row)).ToList();
        var changed = plans.Where(p => p.Removed.Length > 0).ToList();
        if (changed.Count == 0) return "ok";
        int count = changed.Sum(p => p.Removed.Length);
        job.Commit(() =>
        {
            CheckRows(job, plans, stamp, after: false);
            foreach (var plan in plans) VerifySort(job, plan);
            foreach (var plan in changed)
            {
                var moved = plan.Placed;
                foreach (var it in plan.Before.Except(plan.After))
                {
                    job.CheckSource(plan.Row, it);
                    Require(job.Items.Remove(plan.Row, it.Id) == it);
                }
                foreach (var it in moved)
                {
                    job.Guard();
                    Require(job.RowAllowed(plan.Row) && job.Safe(it) && job.Items.RowOf(it.Id) == null);
                    Require(job.Items.Put(plan.Row, it) == it);
                }
            }
            CheckRows(job, plans, stamp + 2 * count, after: true);
            foreach (var plan in plans) VerifySort(job, plan);
            return count;
        });
        job.Done = count;
        await SendRows(job, changed);
        return "ok";
    }

    const string Wisdom = "Metadata/Items/Currency/CurrencyIdentification";
    sealed record Identification(byte Row, InventoryItem Source, byte ScrollRow, InventoryItem? Scroll);
    static InventoryItem? SpendOne(InventoryItem scroll) => scroll.Item.StackSize == 1 ? null
        : scroll with { Item = scroll.Item with { StackSize = (ushort)(scroll.Item.StackSize - 1) } };

    // Before ee5d86f853, Persist counted Change a second time. Measure once on an
    // ownerless inventory so the live transaction still requires an exact delta.
    static readonly Lazy<long> MutationsPerIdentify = new(() =>
    {
        var probe = new PlayerInventories();
        var item = probe.Add(0, 0, 0, new Item(0, ["Mods"], 0) { Identified = false });
        long before = probe.Mutations;
        var result = probe.Change(0, item.Id, i => i with { Identified = true });
        long delta = probe.Mutations - before;
        Require(result?.Item.Identified == true && delta is 1 or 2);
        return delta;
    });

    static async Task<string> Identify(Job job)
    {
        long stamp = job.Items.Mutations;
        UniqueIds(job.Items);
        var rows = job.Rows.Where(job.RowAllowed).ToDictionary(row => row, row => job.Items.Items(row).ToArray());
        var expected = rows.ToDictionary(p => p.Key, p => p.Value.ToDictionary(i => i.Id));
        var work = new List<Identification>();
        var scrolls = new Queue<(byte Row, uint Id)>();
        foreach (var (row, items) in rows)
        {
            Area(row, items);
            foreach (var item in items)
                if (!job.Config.FreeIdentify && job.Safe(item) && job.Catalog.ByHash(item.Item.TypeHash)?.Id == Wisdom)
                    scrolls.Enqueue((row, item.Id));
        }
        bool shortfall = false;
        foreach (var (row, items) in rows)
            foreach (var item in items)
            {
                if (item.Item.Identified || !item.Item.Components.Contains("Mods")) continue;
                if (!job.Safe(item) || job.Catalog.ByHash(item.Item.TypeHash) is not { Supported: true } type
                    || type.Id == Wisdom || ItemDrops.IsRetired(type.Id)) { job.Skipped++; continue; }
                byte pay = 0;
                InventoryItem? scroll = null;
                if (!job.Config.FreeIdentify)
                {
                    if (!scrolls.TryPeek(out var next)) { shortfall = true; job.Skipped++; continue; }
                    pay = next.Row;
                    var source = expected[pay];
                    scroll = source[next.Id];
                    if (SpendOne(scroll) is { } left) source[next.Id] = left;
                    else { source.Remove(next.Id); scrolls.Dequeue(); }
                }
                work.Add(new(row, item, pay, scroll));
                expected[row][item.Id] = item with { Item = item.Item with { Identified = true } };
            }
        if (work.Count == 0) return shortfall ? "wisdom" : "empty";
        long mutationsPerItem = MutationsPerIdentify.Value + (job.Config.FreeIdentify ? 0 : 1);
        var plans = rows.Select(kv => new RowPlan(kv.Key, kv.Value, [.. expected[kv.Key].Values])).ToList();
        job.Commit(() =>
        {
            CheckRows(job, plans, stamp, after: false);
            foreach (var task in work)
            {
                job.CheckSource(task.Row, task.Source);
                if (task.Scroll is { } scroll)
                {
                    job.CheckSource(task.ScrollRow, scroll);
                    Require(!job.Config.FreeIdentify && job.Catalog.ByHash(scroll.Item.TypeHash)?.Id == Wisdom);
                    var taken = job.Items.ConsumeOne(task.ScrollRow, scroll.Id);
                    var left = SpendOne(scroll);
                    Require(taken != null && taken.Removed == (left == null) && taken.Left == left
                        && job.Items.Items(task.ScrollRow).SingleOrDefault(i => i.Id == scroll.Id) == left);
                    job.CheckSource(task.Row, task.Source);
                }
                else Require(job.Config.FreeIdentify);
                var result = job.Items.Change(task.Row, task.Source.Id, i => i with { Identified = true });
                Require(result == expected[task.Row][task.Source.Id]);
            }
            CheckRows(job, plans, stamp + work.Count * mutationsPerItem, after: true);
            return work.Count;
        });
        job.Done = work.Count;
        await SendRows(job, plans.Where(p => p.Removed.Length > 0).ToList());
        return shortfall ? "wisdom" : "ok";
    }
}
