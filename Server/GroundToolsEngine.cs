using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>Only changes items on the same instance ground, using the gateway's normal visibility path.</summary>
internal sealed class GroundToolsEngine : IDisposable
{
    readonly BalanceStudioState state;
    readonly Action<string> log;
    readonly IDisposable command;
    readonly ConditionalWeakTable<Player, Gate> players = new();
    int disposed;
    sealed class Gate { public int Running; }

    internal GroundToolsEngine(BalanceStudioState state, string owner, Action<string> log)
    {
        this.state = state;
        this.log = log;
        command = GameEvents.Command(owner, "bs_loot", "/bs_loot magnet | merge", Run);
        // DirectAutoGold remains unavailable. AddGold clamps and changes memory before
        // Persist. Neither Drops nor ChestDrops can atomically couple that save to removal.
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0) return;
        command.Dispose();
        players.Clear();
    }

    internal static int MergeLimit(int maxStack, int fullStackRow) =>
        Math.Clamp(maxStack - (fullStackRow >= 0 ? 1 : 0), 0, ushort.MaxValue);

    internal sealed record Source(uint Id, WorldItemObject Drop, Item Contents, object? By, bool Shared,
        GroundAllocation? Allocation)
    {
        public static Source Snapshot(InstanceGround ground, uint id, WorldItemObject item)
        {
            var (by, shared) = ground.Origin(id);
            return new(id, item, item.Item, by, shared, ground.AllocationOf(id));
        }

        public bool Current(InstanceGround ground, Player player)
        {
            var (by, shared) = ground.Origin(Id);
            return ReferenceEquals(ground.Get(Id), Drop) && ReferenceEquals(Drop.Item, Contents)
                && !Drop.PlayerDropped && !Contents.Stolen && Contents.Reservation is null && Contents.StackSize > 0
                && Shared == shared && ReferenceEquals(By, by) && (shared || ReferenceEquals(by, player))
                && ReferenceEquals(Allocation, ground.AllocationOf(Id)) && !ground.AllocatedToOther(Id, player)
                && (Allocation is null or { Released: true } || Allocation.ExpiresAt > Environment.TickCount64);
        }

        public bool Compatible(Source other) =>
            ReferenceEquals(By, other.By) && Shared == other.Shared && Allocation == other.Allocation
            && Contents.VisualIdentity == other.Contents.VisualIdentity && Contents.Identified == other.Contents.Identified
            && Contents.Note == other.Contents.Note && PlayerInventories.CanStackTogether(Contents, other.Contents);
    }

    sealed class Group(Source first, int cap)
    {
        public readonly List<Source> Sources = [first];
        public readonly int Limit = cap;
    }

    static bool Mergeable(Item item, int limit) =>
        limit > 1 && item.StackSize > 0 && item.StackSize < limit && item.Rarity == ItemRarity.Normal
        && !item.Corrupted && !item.Mirrored && item.Quality == 0 && item.Mods.Count == 0
        && item.Sockets.Count == 0 && item.NameWords.Count == 0 && item.CustomName is null
        && PlayerInventories.CanStackTogether(item, item);

    // Validate every source before taking any. Take's admission callback runs inside the
    // same re-entrant ground lock used by manual pickup, pet deposits, allocation and Redrop.
    // Publish after committing, never await, touch a save or send output under this lock.
    internal static List<(uint Id, WorldItemObject Drop)> Replace(InstanceGround ground, Player player,
        List<Source> sources, int limit, (int X, int Y) position, Func<uint, bool> admit)
    {
        List<(uint Id, WorldItemObject Drop)> placed = [];
        if (sources.Count is 0 or > 64) return placed;
        var first = sources[0];
        bool merge = limit > 0;
        if (!merge && sources.Count != 1 || merge && sources.Count < 2 || limit > ushort.MaxValue) return placed;
        long total = 0;
        HashSet<uint> ids = [];
        foreach (var entry in sources)
        {
            if (!ids.Add(entry.Id) || merge && (!Mergeable(entry.Contents, limit) || !first.Compatible(entry))) return placed;
            total += entry.Contents.StackSize;
        }
        if (total <= 0) return placed;
        int outputs = merge ? (int)((total + limit - 1) / limit) : 1;
        if (merge && outputs >= sources.Count) return placed;
        List<WorldItemObject> replacements = [];
        for (int i = 0; i < outputs; i++)
        {
            var item = merge ? first.Contents with { StackSize = (ushort)Math.Min(total, limit) } : first.Contents;
            var drop = sources[i].Drop;
            replacements.Add(drop with
            {
                GridX = merge ? drop.GridX : position.X,
                GridY = merge ? drop.GridY : position.Y,
                Item = item
            });
            total -= item.StackSize;
        }
        if (total != 0) return placed;
        placed.EnsureCapacity(outputs);
        ground.Take(first.Id, first.Drop, () =>
        {
            foreach (var entry in sources)
                if (!admit(entry.Id) || !entry.Current(ground, player)) return false;
            int taken = 1;
            try
            {
                for (; taken < sources.Count; taken++)
                    if (ground.Take(sources[taken].Id, sources[taken].Drop) is null)
                        return false;
                foreach (var drop in replacements)
                    placed.Add((ground.Redrop(drop, first.By, first.Shared, first.Allocation), drop));
                return true;
            }
            finally
            {
                if (placed.Count != outputs)
                {
                    foreach (var (id, item) in placed) ground.Take(id, item);
                    placed.Clear();
                    for (int i = 1; i < taken; i++)
                    {
                        var e = sources[i];
                        ground.Restore(e.Id, e.Drop, e.By, e.Shared, e.Allocation);
                    }
                }
            }
        });
        return placed;
    }

    static bool Active(Player player) => Game.CurrentGameWork && !player.Closed && !player.LeavingArea
        && !player.Paused && !player.RageRetired && player.PlayerLife > 0 && player.Connection.PlayerSent;
    static bool Conflict => Program.ServerMods.IsLoaded("loottools") || Program.ServerMods.IsLoaded("qol");

    Task Run(Player player, string[] args)
    {
        var cfg = state.Current.EffectiveAutomation;
        if (Volatile.Read(ref disposed) != 0 || !cfg.Magnet && !cfg.Merge || !Active(player)) return Task.CompletedTask;
        bool magnet = args.Length == 1 && args[0].Equals("magnet", StringComparison.OrdinalIgnoreCase);
        bool merge = args.Length == 1 && args[0].Equals("merge", StringComparison.OrdinalIgnoreCase);
        if (Conflict) return Program.PlayerOf(player).Tell(cfg.English
            ? "Ground tools disabled while loottools or qol is loaded."
            : "Команды недоступны при активном loottools или qol.");
        if (!magnet && !merge) return Program.PlayerOf(player).Tell("/bs_loot magnet | merge");
        if (magnet ? !cfg.Magnet : !cfg.Merge)
            return Program.PlayerOf(player).Tell(cfg.English ? "Command disabled." : "Команда отключена.");
        var gate = players.GetValue(player, static _ => new());
        return Interlocked.Exchange(ref gate.Running, 1) == 0 ? Execute(player, cfg, merge, gate) : Task.CompletedTask;
    }

    async Task Execute(Player player, AutomationConfig cfg, bool merge, Gate gate)
    {
        try
        {
            var ground = player.Instance.Ground;
            var catalog = Game.ItemsFor(player);
            var pos = player.Walk.Position(Game.AreaTime(player));
            int radius = Math.Clamp(cfg.Radius, 1, 80);
            int leave = Math.Min(6, radius / 4);
            static int DistanceSquared(WorldItemObject item, (int X, int Y) centre)
            {
                int dx = item.GridX - centre.X, dy = item.GridY - centre.Y;
                return dx * dx + dy * dy;
            }
            bool SameArea() => ReferenceEquals(player.Instance.Ground, ground) && !player.Closed && !player.LeavingArea;
            bool Admit(uint id) => Volatile.Read(ref disposed) == 0 && SameArea() && Active(player)
                && ReferenceEquals(state.Current.EffectiveAutomation, cfg)
                && Game.CanClaimGroundItem(player, id) && Game.IsGroundItemPublishedTo(player, id);
            int remaining = Math.Clamp(cfg.Batch, 1, 64);
            List<Group> groups = [];
            foreach (var (id, item) in ground.Within(pos.X, pos.Y, radius, static item =>
                !item.PlayerDropped && !item.Item.Stolen && item.Item.Reservation is null))
            {
                if (!Admit(id) || catalog.ByHash(item.Item.TypeHash) is not { Supported: true, Quest: null } type) continue;
                var source = Source.Snapshot(ground, id, item);
                if (!source.Current(ground, player)) continue;
                if (merge)
                {
                    int cap = MergeLimit(type.MaxStack, type.FullStackRow);
                    if (!Mergeable(source.Contents, cap)) continue;
                    var group = groups.Find(g => g.Sources[0].Compatible(source));
                    if (group is null) groups.Add(new(source, cap));
                    else group.Sources.Add(source);
                }
                else
                {
                    if (DistanceSquared(item, pos) <= leave * leave) continue;
                    groups.Add(new(source, 0));
                }
                if (--remaining == 0) break;
            }

            int changed = 0;
            foreach (var group in groups)
            {
                if (!SameArea() || !Active(player) || Conflict) break;
                var here = player.Walk.Position(Game.AreaTime(player));
                if (group.Sources.Any(source => DistanceSquared(source.Drop, here) > radius * radius)) continue;
                int distance = DistanceSquared(group.Sources[0].Drop, here);
                if (!merge && distance <= leave * leave) continue;
                var destination = merge || distance <= 49 ? here : Game.ScatterDropPosition(player, here, Game.AreaRng(player));
                var placed = Replace(ground, player, group.Sources, group.Limit, destination, Admit);
                if (placed.Count == 0) continue;
                changed += group.Sources.Count;
                foreach (var source in group.Sources)
                    await Game.SendWorldRemoval(player, source.Id, "Balance Studio ground tools", still: SameArea);
                foreach (var (id, item) in placed)
                    await Game.SendGroundItem(player, id, item, "Balance Studio ground tools", justDropped: false, still: SameArea);
            }
            if (SameArea() && Volatile.Read(ref disposed) == 0)
                await Program.PlayerOf(player).Tell((merge
                    ? cfg.English ? "Stacks merged" : "Объединено стопок"
                    : cfg.English ? "Items moved" : "Перемещено предметов") + $" · {changed}");
        }
        catch (Exception ex)
        {
            log($"[ground] {ex.GetType().Name}");
            throw;
        }
        finally { Volatile.Write(ref gate.Running, 0); }
    }
}
