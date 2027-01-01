using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class StashAdminService
{
    // StashTabAffinities from 0.11.0. Breach uses affinity 16 on tab type 22.
    static readonly (string Name, byte R, byte G, byte B)[] Folders =
    [
        ("Currency", 218, 174, 55), ("Fragments/Maps", 73, 152, 209),
        ("League Mechanics", 143, 100, 208), ("Crafting/Essences", 94, 188, 104),
        ("Gems", 39, 185, 161), ("Flasks/Jewels", 207, 76, 96),
        ("Uniques", 199, 109, 48), ("Gear", 168, 180, 199), ("Dump", 123, 119, 113),
    ];
    const int GearGroup = 7, DumpGroup = 8;

    static (int Group, byte Affinity) Category(byte type) => type switch
    {
        StashRules.Currency => (0, 3), StashRules.Divination => (0, 6),
        StashRules.Map => (1, 5), StashRules.Fragment => (1, 9),
        StashRules.Blight => (2, 13), StashRules.Ultimatum => (2, 14),
        StashRules.Delirium => (2, 15), StashRules.Breach => (2, 16),
        StashRules.Essence => (3, 8), StashRules.Delve => (3, 12),
        StashRules.Gem => (4, 18), StashRules.Flask => (5, 17),
        StashRules.Unique => (6, 4), _ => (GearGroup, 0),
    };

    static bool Shown(AccountStash.SavedTab t) => !t.Hidden && t.UniqueCategory == 0;
    static bool Ordinary(AccountStash.SavedTab t, int index) => StashRules.IsGrid(t.Type)
        && PersonalStashRouter.IsEligibleTab(index, Shown(t), t.Public, t.Type, t.Name);

    static bool Removable(IReadOnlyList<AccountStash.SavedTab> tabs, int index)
    {
        if (index < 0 || index >= tabs.Count || !Shown(tabs[index]) || tabs[index].Items.Count > 0) return false;
        if (tabs.Any(t => t.Parent == index && (t.Items.Count != 0 || Shown(t)))) return false;
        return tabs[index].Type == StashRules.Folder || tabs.Count(t => Shown(t) && t.Type != StashRules.Folder) > 1;
    }

    // A monotonic scan per shape. A rejected rectangle can never become available during packing.
    sealed class DumpGrid(int index, int width, int height)
    {
        readonly bool[] used = new bool[width * height];
        readonly Dictionary<(int W, int H), int> cursor = [];
        internal readonly int Index = index;
        internal readonly List<CharacterSaves.SavedPlacement> Items = [];
        public int Area => used.Length;

        public bool Place(CharacterSaves.SavedPlacement p, int w, int h)
        {
            for (int i = cursor.GetValueOrDefault((w, h)); i < used.Length; i++)
            {
                int x = i % width, y = i / width;
                if (x + w > width || y + h > height || used[i]) continue;
                bool clear = true;
                for (int row = 0; row < h; row++)
                    if (used.AsSpan(i + row * width, w).Contains(true)) { clear = false; break; }
                if (!clear) continue;
                for (int row = 0; row < h; row++) used.AsSpan(i + row * width, w).Fill(true);
                cursor[(w, h)] = i + 1;
                Items.Add(p with { X = (byte)x, Y = (byte)y });
                return true;
            }
            cursor[(w, h)] = used.Length;
            return false;
        }
    }

    sealed record Layout(Dictionary<int, int> Groups, Dictionary<int, uint> Masks, Dictionary<int, DumpGrid> Dump,
        uint NextId, int Stacks, int Cells, int Capacity, int Listed, int OriginalStacks,
        int Preserved, HashSet<int> Keep, StashEditResult.ProtectedSource[] Protected);

    static Layout Plan(StashImage source, ItemCatalog catalog, StashEditRequest req)
    {
        var tabs = source.Tabs;
        var keep = new HashSet<int>();
        var protectedRows = new Dictionary<int, StashEditResult.ProtectedSource>();
        int preserved = 0;
        var groups = new Dictionary<int, int>();
        var masks = new Dictionary<int, uint>();
        var grids = new List<DumpGrid>();
        var occupied = new List<(CharacterSaves.SavedPlacement Placement, int W, int H, int Limit)>();
        uint claimed = 0;
        int capacity = 0, listed = 0;
        long cells = 0;
        if (tabs.Count + Math.Max(0, Folders.Length - tabs.Count(t => t.Type == StashRules.Folder)) > ushort.MaxValue)
            throw new Refusal("stash_overflow");

        for (int i = 0; i < tabs.Count; i++)
        {
            var tab = tabs[i];
            bool folder = tab.Type == StashRules.Folder;
            if (tab.Items.Count > 0 && (tab.Hidden || folder || tab.UniqueCategory != 0
                && (tab.Parent >= tabs.Count || !Shown(tabs[tab.Parent])))) throw new Refusal("stash_invalid");
            if (Shown(tab) && !folder)
            {
                var (group, affinity) = Category(tab.Type);
                groups[i] = group;
                bool eligible = PersonalStashRouter.IsEligibleTab(i, true, tab.Public, tab.Type, tab.Name);
                if (eligible && affinity > 0 && (claimed & (1u << affinity)) == 0)
                {
                    masks[i] = 1u << affinity;
                    claimed |= masks[i];
                }
                if (Ordinary(tab, i))
                {
                    var (w, h) = AccountStash.GridOf(tab.Type);
                    if (w == 0 || h == 0) throw new Refusal("stash_invalid");
                    grids.Add(new(i, w, h));
                    capacity = checked(capacity + w * h);
                }
            }
            if (folder || tab.Hidden) continue;
            int owner = tab.UniqueCategory != 0 && tab.Parent < tabs.Count ? tab.Parent : i;
            var parent = tabs[owner];
            bool priced = PersonalStashRouter.IsPricedTabName(parent.Name) || PersonalStashRouter.IsPricedTabName(tab.Name);
            bool published = parent.Public || tab.Public;
            bool special = !StashRules.IsGrid(parent.Type) || parent.Type == StashRules.Trade || tab.UniqueCategory != 0;
            if (priced || published || special)
            {
                bool include = (!priced || req.IncludePriced) && (!published || req.IncludePublic)
                    && (!special || req.IncludeSpecial);
                if (tab.Items.Count > 0 || i == owner)
                {
                    var previous = protectedRows.GetValueOrDefault(owner);
                    int target = previous is not null && (previous.Included != include || previous.Priced != priced ||
                        previous.Public != published || previous.Special != special) ? i : owner;
                    protectedRows[target] = new(target, tabs[target].Name, priced, published, special, include,
                        (protectedRows.GetValueOrDefault(target)?.Stacks ?? 0) + tab.Items.Count);
                }
                if (!include)
                {
                    if (tab.Items.Count > 0) keep.Add(i);
                    preserved += tab.Items.Count;
                    continue;
                }
                if (priced || published) listed += tab.Items.Count;
            }
            foreach (var p in tab.Items)
            {
                var type = catalog.ByHash(p.Item.Type);
                if (type is not { Supported: true, Width: > 0, Height: > 0, Quest: null, QuestContract: null }
                    || !catalog.Stash.Holds(7, p.Item.Type) || p.Item.StackSize == 0) throw new Refusal("stash_item");
                int limit = 1;
                if (p.Item.StackSize > 1)
                {
                    var item = CharacterSaves.FromSaved(p.Item, catalog);
                    if (!item.Components.Contains("Stack") || item.Sockets.Any(s => s.Gem is not null)
                        || type.MaxStack <= 1) throw new Refusal("stash_item");
                    limit = PlayerInventories.EffectiveMaxStack(item, new(type.Width, type.Height, type.Class, type.MaxStack));
                    if (type.BecomesWhenFull) limit = Math.Min(limit, type.MaxStack);
                }
                cells += (long)type.Width * type.Height * ((p.Item.StackSize + limit - 1) / limit);
                occupied.Add((p, type.Width, type.Height, limit));
            }
        }
        if (grids.Count == 0 || cells > capacity) throw new Refusal("stash_overflow");

        grids.Sort((a, b) => a.Area != b.Area ? b.Area.CompareTo(a.Area) : a.Index.CompareTo(b.Index));
        uint next = source.NextItemId;
        int stacks = 0;
        var start = new Dictionary<(int W, int H), int>();
        foreach (var (p, w, h, limit) in occupied.OrderByDescending(o => o.W * o.H).ThenByDescending(o => o.H).ThenBy(o => o.Placement.Id))
        {
            for (int left = p.Item.StackSize; left > 0; left -= limit)
            {
                if (next >= AccountStash.GuildFirstItemId) throw new Refusal("stash_overflow");
                var stack = p.Item.StackSize <= limit ? p : p with
                {
                    Id = left == p.Item.StackSize ? p.Id : next++,
                    Item = p.Item with { StackSize = (ushort)Math.Min(left, limit) },
                };
                int grid = start.GetValueOrDefault((w, h));
                while (grid < grids.Count && !grids[grid].Place(stack, w, h)) grid++;
                if (grid == grids.Count) throw new Refusal("stash_overflow");
                start[(w, h)] = grid;
                stacks++;
            }
        }

        var dump = grids.Where(g => g.Items.Count > 0).ToDictionary(g => g.Index);
        dump.TryAdd(grids[0].Index, grids[0]);
        foreach (int i in dump.Keys) groups[i] = DumpGroup;
        // Reserve the first spare grid for gear. A second spare can take league mechanics
        // without a dedicated tab. Never route items to a sale tab or a full dump.
        var league = grids.Where(g => !dump.ContainsKey(g.Index)).Skip(1).FirstOrDefault();
        if (league is not null)
        {
            groups[league.Index] = 2;
            masks[league.Index] = (1u << 7) | (1u << 10) | (1u << 11) | (1u << 21);
        }
        return new(groups, masks, dump, next, stacks, (int)cells, capacity, listed, occupied.Count,
            preserved, keep, protectedRows.Values.ToArray());
    }

    static void ApplyPlan(string key, AccountStash stash, StashImage original, Layout plan)
    {
        // The native API makes a folder from a visible tab. Its previous folder survives
        // empty, so the same anchor works even if an account has no tab for a category.
        for (int i = 0; i < original.Tabs.Count; i++)
            if (original.Tabs[i] is { Type: StashRules.Folder, Hidden: false } && !stash.DeleteFolder(i))
                throw new Refusal("stash_changed");
        int anchor = plan.Dump.First().Key;
        var folders = new int[Folders.Length];
        for (int g = 0; g < folders.Length; g++)
        {
            int folder = stash.MoveToFolder(anchor, anchor) ?? throw new Refusal("stash_invalid");
            if (!stash.Rename(folder, Folders[g].Name)) throw new Refusal("stash_invalid");
            folders[g] = folder;
        }
        var order = new List<(ushort Index, ushort Position)>();
        for (int g = 0; g < folders.Length; g++)
        {
            order.Add(((ushort)folders[g], (ushort)order.Count));
            foreach (int i in plan.Groups.Keys.Where(i => plan.Groups[i] == g)
                .OrderBy(i => original.Tabs[i].Position ?? i).ThenBy(i => i))
            {
                if (stash.MoveToFolder(i, folders[g]) != folders[g]) throw new Refusal("stash_invalid");
                order.Add(((ushort)i, (ushort)order.Count));
                uint mask = plan.Masks.GetValueOrDefault(i);
                if (stash.AffinitiesOfTab(i) != mask)
                {
                    var changes = Enumerable.Range(1, 31).Select(a => ((byte)a, (mask & (1u << a)) != 0));
                    if (stash.SetAffinities(i, changes) != mask) throw new Refusal("stash_invalid");
                }
            }
        }
        stash.SetPositions(order);
        var image = Capture(key);
        var tabs = image.Tabs;
        for (int i = 0; i < tabs.Count; i++)
            tabs[i] = tabs[i] with { Items = plan.Keep.Contains(i) ? original.Tabs[i].Items
                : plan.Dump.TryGetValue(i, out var grid) ? grid.Items : [] };
        // SetColour accepts premium inventories only. Folders carry RGB in their saved
        // headers and the native tab list includes these fields even for a folder.
        for (int g = 0; g < folders.Length; g++)
        {
            var color = Folders[g];
            int id = folders[g];
            tabs[id] = tabs[id] with { R = color.R, G = color.G, B = color.B };
        }
        StoreImage(key, image with { LastTab = anchor, NextItemId = Math.Max(plan.NextId, image.NextItemId) });
    }
}
