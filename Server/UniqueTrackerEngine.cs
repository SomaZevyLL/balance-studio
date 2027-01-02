using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>Personal collection feedback. Neither the catalogue nor any stash data leaves the game.</summary>
internal sealed class UniqueTrackerEngine : IDisposable
{
    readonly BalanceStudioState state;
    readonly Action<string> log;
    readonly IDisposable command;
    readonly OptionalAreaTick tick;
    readonly ConditionalWeakTable<InstanceGround, ConditionalWeakTable<Player, Cursor>> watches = new();
    readonly ConditionalWeakTable<ClientTable, Catalog> catalogs = new();
    int disposed;

    internal UniqueTrackerEngine(BalanceStudioState state, string owner, Action<string> log)
    {
        this.state = state;
        this.log = log;
        command = GameEvents.Command(owner, "bs_uniques", "/bs_uniques", Progress);
        tick = new(owner, () => Enabled, GameEvents.Always(Tick));
        state.AutomationChanged += tick.Sync;
        tick.Sync();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0) return;
        state.AutomationChanged -= tick.Sync;
        tick.Dispose();
        command.Dispose();
        watches.Clear();
        catalogs.Clear();
    }

    internal readonly record struct Slot(ulong Category, byte X, byte Y);
    internal static Slot Position(UniqueStashLayout.Cell c) => new(c.Category, c.X, c.Y);

    internal sealed class Catalog
    {
        readonly Dictionary<(uint, ushort), UniqueStashLayout.Cell> pairs = [];
        public int Total { get; }

        public Catalog(IEnumerable<UniqueStashLayout.Cell> cells)
        {
            HashSet<Slot> slots = [];
            foreach (var cell in cells)
            {
                if (cell.Word == 0 || cell.Visual == 0 || string.IsNullOrWhiteSpace(cell.Name)) continue;
                if (pairs.TryAdd((cell.Word, cell.Visual), cell)) slots.Add(Position(cell));
            }
            Total = slots.Count;
        }

        public UniqueStashLayout.Cell? Find(Item item)
        {
            if (item.Rarity == ItemRarity.Unique)
                foreach (uint word in item.NameWords)
                    if (pairs.TryGetValue((word, item.VisualIdentity), out var match)) return match;
            return null;
        }
    }

    Catalog? Layout() => ClientTables.TableOrNull("UniqueStashLayout") is { } table
        ? catalogs.GetValue(table, static _ => new Catalog(UniqueStashLayout.Load("data").Cells)) : null;

    // null means that no accessible collection data could be read. A different
    // artwork in the same cell already counts towards progress.
    internal static int? Collected(AccountStash stash, Catalog catalog, Item? candidate = null)
    {
        if (catalog.Total == 0) return null;
        var target = candidate is null ? null : catalog.Find(candidate);
        if (candidate is not null && target is null) return null;
        HashSet<Slot> found = [];
        bool readable = false;
        for (int tab = 0; tab < stash.Count; tab++)
        {
            if (!stash.IsShownTab(tab) || stash.TabType(tab) != StashRules.Unique) continue;
            var children = stash.UniqueChildren(tab);
            int destination = candidate is null ? -1 : stash.UniqueDestination(tab, candidate);
            foreach (int child in children)
            {
                if (candidate is not null && destination != child) continue;
                var (_, items) = stash.Inventory(child);
                readable = true;
                foreach (var entry in items)
                    if (catalog.Find(entry.Item) is { } cell)
                    {
                        if (target is null) found.Add(Position(cell));
                        else if (Position(target) == Position(cell)) return 1;
                    }
            }
        }
        return readable ? found.Count : null;
    }

    int? Read(Player player, Catalog catalog, Item? candidate = null)
    {
        try { return Collected(Game.PersonalStashOf(player), catalog, candidate); }
        catch (Exception ex)
        {
            log($"[uniques] Collection unavailable ({ex.GetType().Name}).");
            return null;
        }
    }

    static bool Active(Player player) => !player.Closed && !player.LeavingArea && !player.RageRetired
        && player.Connection.PlayerSent && !string.IsNullOrWhiteSpace(player.Character.Account)
        && !string.IsNullOrWhiteSpace(player.Character.League);

    bool Enabled => Volatile.Read(ref disposed) == 0 && state.Current.EffectiveAutomation.UniqueTracker;
    static bool Conflict => Program.ServerMods.IsLoaded("uniquetracker");

    async Task Progress(Player player, string[] args)
    {
        if (!Enabled || !Active(player) || Conflict) return;
        var layout = Layout();
        bool en = state.Current.EffectiveAutomation.English;
        string message = layout is not null && Read(player, layout) is int count
            ? (en ? "Unique collection" : "Коллекция уникальных предметов") + $" · {count}/{layout.Total}"
            : en ? "Unique collection · unknown" : "Коллекция уникальных предметов · неизвестно";
        if (Enabled && Active(player)) await Program.PlayerOf(player).Tell(message);
    }

    internal sealed class Cursor
    {
        const int MaxPending = 512, MaxSent = 2048;
        const long RetainMs = 300000;
        readonly Queue<(uint Id, long Until)> pending = [], sent = [];
        readonly HashSet<uint> notified = [];
        public uint Next = InstanceGround.FirstItemId;
        public double Seconds;
        public int Running;

        public void Retry(uint id, long until)
        {
            if (pending.Count < MaxPending) pending.Enqueue((id, until));
        }

        public int Waiting => pending.Count;
        public (uint Id, long Until) Pop() => pending.Dequeue();

        public bool First(uint id, long now)
        {
            while (sent.Count >= MaxSent || sent.TryPeek(out var oldest) && oldest.Until <= now)
                notified.Remove(sent.Dequeue().Id);
            if (!notified.Add(id)) return false;
            sent.Enqueue((id, now + RetainMs));
            return true;
        }
    }

    internal static bool Visible(InstanceGround ground, uint id, WorldItemObject item, Player viewer)
    {
        var origin = ground.Origin(id);
        return !item.PlayerDropped && (origin.Shared || ReferenceEquals(origin.By, viewer))
            && !ground.AllocatedToOther(id, viewer) && !ground.WasTaken(id) && ReferenceEquals(ground.Get(id), item);
    }

    internal static string Message(bool en, Item item, string name, int? owned)
    {
        string label = item.Identified ? name : en ? "Unidentified unique" : "Неопознанный уникальный предмет";
        return label + (owned.HasValue
            ? (en ? " · missing from collection" : " · нет в коллекции")
            : (en ? " · collection unknown" : " · коллекция неизвестна"));
    }

    internal Task Tick(Player player, double seconds)
    {
        if (!Enabled || !Active(player) || player.Paused || player.PlayerLife <= 0) return Task.CompletedTask;
        var ground = player.Instance.Ground;
        var cursor = watches.GetValue(ground, static _ => new()).GetValue(player, static _ => new());
        cursor.Seconds += seconds;
        if (cursor.Seconds < .2 || Interlocked.Exchange(ref cursor.Running, 1) != 0) return Task.CompletedTask;
        cursor.Seconds = 0;
        try
        {
            if (!Conflict)
            {
                long now = Environment.TickCount64;
                int retries = Math.Min(8, cursor.Waiting);
                for (int i = 0; i < retries; i++)
                {
                    var (id, until) = cursor.Pop();
                    if (until > now && TryNotify(player, ground, cursor, id, now, until, out var delivery)) return delivery;
                }
                for (int i = 0; i < 32; i++)
                {
                    uint id = cursor.Next;
                    if (ground.Get(id) is null && !ground.WasTaken(id)) break;
                    cursor.Next++;
                    if (TryNotify(player, ground, cursor, id, now, now + 120000, out var delivery)) return delivery;
                }
            }
        }
        catch
        {
            Volatile.Write(ref cursor.Running, 0);
            throw;
        }
        Volatile.Write(ref cursor.Running, 0);
        return Task.CompletedTask;
    }

    bool TryNotify(Player player, InstanceGround ground, Cursor cursor, uint id, long now, long until, out Task delivery)
    {
        delivery = Task.CompletedTask;
        if (ground.Get(id) is not { PlayerDropped: false, Item.Rarity: ItemRarity.Unique } drop
            || Layout() is not { } layout || layout.Find(drop.Item) is not { } cell) return false;
        bool Eligible() => Enabled && Active(player) && ReferenceEquals(player.Instance.Ground, ground)
            && Visible(ground, id, drop, player) && Game.CanClaimGroundItem(player, id)
            && Game.IsGroundItemPublishedTo(player, id);
        if (!Eligible()) { cursor.Retry(id, until); return false; }
        var owned = Read(player, layout, drop.Item);
        if (owned > 0) return false;
        var message = Message(state.Current.EffectiveAutomation.English, drop.Item, cell.Name, owned);
        // Check identity, allocation and publication together under the ground lock. Always veto removal.
        bool ready = false;
        ground.Take(id, drop, () => { ready = Eligible(); return false; });
        if (!ready) { cursor.Retry(id, until); return false; }
        if (!cursor.First(id, now)) return false;
        delivery = Deliver(player, cursor, message);
        return true;
    }

    static async Task Deliver(Player viewer, Cursor cursor, string message)
    {
        try { await Program.PlayerOf(viewer).Tell(message); }
        finally { Volatile.Write(ref cursor.Running, 0); }
    }
}
