using GameServer.Core.Protocol.Instance;
using System.Security.Cryptography;

namespace BalanceStudio;

internal sealed partial class DepositEngine(string owner, Func<InspectEngine.Target,Player?>? findOnline = null,
    Func<Player,string,Task>? deliver = null) : IDisposable
{
    internal sealed record Priority(int Affinity, string[] Tabs);
    internal sealed record Tab(int Index, string Name, byte Type, uint Mask, uint RawMask = 0);
    internal sealed record Option(string Id, Tab Tab);
    internal sealed record Challenge(InspectEngine.Target Target, Player Player, string Code, DateTimeOffset Until)
    {
        internal int Attempts;
        internal bool Accept(string code, DateTimeOffset time) => ++Attempts <= 3 && time < Until && code == Code;
    }

    sealed class Binding(InspectEngine.Session session, InspectEngine.Target target, Player player)
    {
        internal readonly InspectEngine.Session Session = session;
        internal readonly InspectEngine.Target Target = target;
        internal readonly Player Player = player;
        internal readonly string Token = InspectEngine.RandomId();
        internal AccountStash? Stash;
        internal int TabCount;
        internal string Version = "";
        internal DateTimeOffset Until;
        internal Priority[] Rows = [];
        internal Option[] Snapshot = [];
        internal (int Tab, byte Affinity)[] Order = [];
        internal bool Valid => Session.Valid() && Saves.IsOpen && Target.Matches(Player);
    }

    internal sealed class ConfirmedPriority(
        InspectEngine.Target target,
        AccountStash stash,
        int tabCount,
        Tab[] snapshot,
        (int Tab, byte Affinity)[] order)
    {
        internal readonly InspectEngine.Target Target = target;
        internal readonly WeakReference<AccountStash> Stash = new(stash);
        internal readonly int TabCount = tabCount;
        internal readonly Tab[] Snapshot = snapshot;
        internal readonly (int Tab, byte Affinity)[] Order = order;
    }

    readonly object gate = new();
    readonly Dictionary<string, Challenge> challenges = [];
    readonly Dictionary<string, DateTimeOffset> throttle = [];
    readonly Dictionary<string, Binding> bindings = [];
    readonly Dictionary<string, ConfirmedPriority> confirmedByKey = new(StringComparer.OrdinalIgnoreCase);
    IDisposable? subscription;
    Timer? cleanup;
    volatile bool stopped;
    long routeRevision;
    internal long RouteRevision => Interlocked.Read(ref routeRevision);
    volatile bool active;

    internal static bool Personal(bool open, bool trade, bool guild) => open && !trade && !guild;
    internal static bool Open(Player p) => Personal(p.StashOpen, p.TradeStashOpen, p.GuildStashOpen);
    internal static bool Eligible(int index, bool shown, bool isPublic, byte? type, string? name = null) =>
        PersonalStashRouter.IsEligibleTab(index, shown, isPublic, type, name);

    internal static bool Has(uint mask, int affinity) => PersonalStashRouter.HasAffinity(mask, affinity);

    static Tab[] Snapshot(AccountStash stash)
    {
        List<Tab> tabs = [];
        var rules = Program.Items.Stash;
        var supported = new Dictionary<byte,uint>();
        for (int i = 0; i < stash.Count; i++)
        {
            var type = stash.TabType(i);
            string name = stash.NameOf(i);
            if (!Eligible(i, stash.IsShownTab(i), stash.IsPublic(i), type, name) || type is not byte t || stash.AffinitiesOfTab(i) == 0) continue;
            if (!supported.TryGetValue(t, out uint real))
            {
                foreach (var item in Program.Items.All)
                {
                    if (!item.Supported || ItemDrops.IsRetired(item.Id) || !rules.Holds(t, item.Hash)) continue;
                    foreach (int affinity in rules.AffinitiesOf(item.Hash))
                        if (affinity is > 0 and < 32 && !InstanceStash.IsLockerAffinity((byte)affinity)) real |= 1u << affinity;
                }
                supported[t] = real;
            }
            uint mask = real & stash.AffinitiesOfTab(i);
            if (mask != 0) tabs.Add(new(i, name, t, mask, stash.AffinitiesOfTab(i)));
        }
        return tabs.ToArray();
    }

    internal static (int Tab, byte Affinity)[] Compile(Option[] options, Priority[] rows)
    {
        var seen = new HashSet<int>();
        List<(int,byte)> order = [];
        foreach (var row in rows)
        {
            if (row.Affinity is < 1 or > 31 || !seen.Add(row.Affinity) || row.Tabs.Length is < 1 or > 8)
                throw new StudioOperationError(422);
            var used = new HashSet<string>();
            foreach (string id in row.Tabs)
            {
                if (!used.Add(id) || Array.Find(options, x => x.Id == id) is not { Tab: var t } || !Has(t.Mask, row.Affinity))
                    throw new StudioOperationError(422);
                order.Add((t.Index, (byte)row.Affinity));
            }
        }
        return order.ToArray();
    }

    internal async Task<object> Request(InspectEngine.Session session, InspectEngine.Target target)
    {
        Challenge check;
        lock (gate)
        {
            Sweep();
            var now = DateTimeOffset.UtcNow;
            if (stopped || !session.Valid() || !Saves.IsOpen || (findOnline == null ? target.Online() : findOnline(target)) is not { } p || !target.Matches(p) || !Open(p))
                throw new StudioOperationError(403);
            if (throttle.ContainsKey(session.Id) || throttle.ContainsKey("player:" + target.Key))
                throw new StudioOperationError(409);
            throttle[session.Id] = throttle["player:" + target.Key] = now.AddSeconds(30);
            check = new(target, p, RandomNumberGenerator.GetInt32(100000, 1000000).ToString(), now.AddMinutes(2));
            challenges[session.Id] = check;
            Maintain();
        }
        try
        {
            if (deliver != null) await deliver(check.Player, check.Code);
            else await Program.PlayerOf(check.Player).Tell(InGameText.L(
                $"Код для раздела «Тайник и команды» — {check.Code}. Введите код только в своей панели. Никому не сообщайте код.",
                $"Your code for Stash and commands is {check.Code}. Enter only in your own panel. Never share this code."));
            return new { ok = true };
        }
        catch
        {
            lock (gate) challenges.Remove(session.Id);
            throw new StudioOperationError(503);
        }
    }

    internal object Confirm(InspectEngine.Session session, string code)
    {
        lock (gate)
        {
            Sweep();
            if (stopped || !session.Valid() || !challenges.TryGetValue(session.Id, out var check) ||
                !check.Accept(code, DateTimeOffset.UtcNow) || !check.Target.Matches(check.Player) || !Open(check.Player))
                throw new StudioOperationError(403);
            challenges.Remove(session.Id);
            var binding = new Binding(session, check.Target, check.Player);
            Refresh(binding, Game.PersonalStashOf(check.Player));
            foreach (var pair in bindings.Where(x => x.Value.Target == binding.Target).ToArray()) bindings.Remove(pair.Key);
            bindings[session.Id] = binding;
            Maintain();
            return View(binding);
        }
    }

    static void Refresh(Binding b, AccountStash stash)
    {
        var snapshot = Snapshot(stash).Select(t => new Option(InspectEngine.RandomId(), t)).ToArray();
        b.TabCount = stash.Count;
        b.Stash = stash;
        b.Snapshot = snapshot;
        b.Version = InspectEngine.RandomId();
        b.Until = DateTimeOffset.UtcNow.AddMinutes(5);
        b.Order = [];
        b.Rows = [];
    }

    static object View(Binding b) => new { ok = true, b.Version, binding = b.Token, enabled = b.Order.Length != 0, priorities = b.Rows,
        eligible = b.Snapshot.Select(o => new { o.Id, o.Tab.Name,
            affinities = Enumerable.Range(1,31).Where(a => Has(o.Tab.Mask,a)).ToArray() }) };

    internal object ReadOrSet(InspectEngine.Session session, string? version = null, bool enabled = false, Priority[]? rows = null)
    {
        lock (gate)
        {
            Sweep();
            if (stopped || !bindings.TryGetValue(session.Id, out var b)) throw new StudioOperationError(403);
            if (version != null && !enabled)
            {
                b.Order = []; b.Rows = []; b.Version = InspectEngine.RandomId();
                if (confirmedByKey.Remove(b.Target.Key)) Interlocked.Increment(ref routeRevision);
                Maintain();
                return View(b);
            }
            if (!Open(b.Player)) throw new StudioOperationError(409);
            var stash = Game.PersonalStashOf(b.Player);
            if (stash.Count != b.TabCount || !ReferenceEquals(stash,b.Stash) ||
                !Snapshot(stash).SequenceEqual(b.Snapshot.Select(o => o.Tab)))
            {
                if (confirmedByKey.Remove(b.Target.Key)) Interlocked.Increment(ref routeRevision);
                Refresh(b, stash);
                Maintain();
            }
            // Expire browser identifiers independently of an already confirmed owner's preferences.
            if (b.Until <= DateTimeOffset.UtcNow)
            {
                var fresh = b.Snapshot.Select(o => new Option(InspectEngine.RandomId(),o.Tab)).ToArray();
                var renewed = b.Snapshot.Zip(fresh).ToDictionary(x => x.First.Id, x => x.Second.Id);
                b.Rows = b.Rows.Select(r => new Priority(r.Affinity,r.Tabs.Select(id => renewed[id]).ToArray())).ToArray();
                b.Snapshot = fresh;
                b.Version = InspectEngine.RandomId();
                b.Until = DateTimeOffset.UtcNow.AddMinutes(5);
            }
            if (version == null) return View(b);
            if (version != b.Version) throw new StudioOperationError(409);
            var order = Compile(b.Snapshot, rows ?? []);
            if (order.Length == 0) throw new StudioOperationError(422);
            b.Rows = rows!;
            b.Order = order;
            b.Version = InspectEngine.RandomId();
            confirmedByKey[b.Target.Key] = new ConfirmedPriority(
                b.Target,
                stash,
                b.TabCount,
                b.Snapshot.Select(o => o.Tab).ToArray(),
                order);
            Interlocked.Increment(ref routeRevision);
            Maintain();
            return View(b);
        }
    }

    internal IReadOnlyList<(int Tab, byte Affinity)>? ChooseTabs(Player player, AccountStash stash, Item item)
    {
        if (!active) return null;
        return ChooseActive(player, stash, item);
    }

    IReadOnlyList<(int Tab, byte Affinity)>? ChooseActive(Player player, AccountStash stash, Item item)
    {
        if (stopped || Conflict || !Open(player) || !PersonalStashRouter.IsPersonalStash(stash)
            || !ReferenceEquals(stash, Game.PersonalStashOf(player))) return null;
        var book = BookFor(player);
        var priority = PriorityFor(player, requireSession: true);
        if (!book.Active && priority == null) return null;
        if (book.Active && (!player.Listed || !player.Connection.PlayerSent ||
            !PersonalStashRouter.ValidatePlayerPersonalStash(player, stash, allowInSsf: true) ||
            StashRouteExplainer.Busy(player, Game.ItemsOf(player)))) return null;
        var burst = clicks.GetOrCreateValue(player);
        lock (burst)
        {
            var budget = burst.Begin();
            try
            {
                if (!budget.Spend()) return null;
                var plan = StashRouteExplainer.Build(player, stash, item, book, priority, budget, hook: true);
                if (plan.Stop != null || !active || Conflict || !ReferenceEquals(book, BookFor(player))) return null;
                return plan.Choices.Select(x => (x.Tab, x.Affinity)).ToArray();
            }
            finally { burst.End(); }
        }
    }

    /// <summary>
    /// Returns the player's confirmed personal-stash tab priority for combat auto-deposit.
    /// Does NOT require an open stash panel or active 2-minute web session, while strictly verifying
    /// account, league, stash identity, and tab metadata integrity via PersonalStashRouter.
    /// </summary>
    internal IReadOnlyList<(int Tab, byte Affinity)>? GetConfirmedTabsForCombat(
        Player player,
        AccountStash stash,
        Item item,
        Func<Item, PlayerInventories.Shape?> shapeOf)
    {
        if (stopped || Conflict || !PersonalStashRouter.IsPersonalStash(stash)
            || !ReferenceEquals(stash, Game.PersonalStashOf(player))
            || PriorityFor(player, requireSession: false) is not { } saved
            || stash.Count != saved.TabCount || !saved.Stash.TryGetTarget(out var current)
            || !ReferenceEquals(stash, current)) return null;
        return PersonalStashRouter.MatchConfirmedTabs(stash, saved.Snapshot, saved.Order, item, shapeOf);
    }

    internal bool InvalidateStash(string key)
    {
        lock (gate)
        {
            bool changed = confirmedByKey.Remove(key);
            if (changed) Interlocked.Increment(ref routeRevision);
            foreach (var b in bindings.Values)
            {
                if (!string.Equals(b.Target.Key, key, StringComparison.OrdinalIgnoreCase)) continue;
                changed |= b.Order.Length > 0;
                b.Order = []; b.Rows = []; b.Snapshot = []; b.Stash = null; b.TabCount = -1;
            }
            Maintain();
            return changed;
        }
    }

    void Maintain()
    {
        bool wanted = !stopped && (affinities?.Active == true || bindings.Values.Any(b => b.Order.Length != 0));
        if (wanted) conflict ??= new FeatureConflict(owner, "stashaffinities", SyncSubscription);
        conflict?.Watch(wanted);
        active = wanted && !Conflict;
        if (active) subscription ??= GameEvents.StashDepositTabs.Add(owner, ChooseTabs);
        else { subscription?.Dispose(); subscription = null; clicks.Clear(); }
        if (bindings.Count + challenges.Count + throttle.Count > 0)
            cleanup ??= new Timer(_ =>
            {
                lock (gate)
                {
                    try { Sweep(); }
                    catch { bindings.Clear(); challenges.Clear(); throttle.Clear(); Maintain(); }
                }
            }, null, 1000, 1000);
        else { cleanup?.Dispose(); cleanup = null; }
    }

    void Sweep()
    {
        var time = DateTimeOffset.UtcNow;
        foreach (var (id, b) in bindings.ToArray())
        {
            if (!b.Valid) bindings.Remove(id);
        }
        foreach (var (key, saved) in confirmedByKey.ToArray())
            if (!saved.Stash.TryGetTarget(out _) && confirmedByKey.Remove(key)) Interlocked.Increment(ref routeRevision);
        foreach (var (id, c) in challenges.ToArray())
            if (time >= c.Until || c.Attempts >= 3 || !c.Target.Matches(c.Player)) challenges.Remove(id);
        foreach (var (id, until) in throttle.ToArray()) if (until <= time) throttle.Remove(id);
        Maintain();
    }

    public void Dispose()
    {
        lock (gate)
        {
            stopped = true;
            Interlocked.Increment(ref routeRevision);
            bindings.Clear(); challenges.Clear(); throttle.Clear(); confirmedByKey.Clear();
            affinities = null;
            Maintain();
        }
    }
}
