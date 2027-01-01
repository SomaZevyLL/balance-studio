using System.Security.Cryptography;
using GameServer.Core.Accounts;

namespace BalanceStudio;

internal sealed class StudioOperationError(int status) : Exception
{
    internal int Status => status;
}

internal sealed class InspectEngine : IDisposable
{
    internal sealed record Target(string Account, string League, string Key)
    {
        internal bool Matches(Player p) => p.Listed && !p.Closed && !p.LeavingArea &&
            (p.Character.Account ?? Program.CharacterName(p)) == Account &&
            (string.IsNullOrEmpty(p.Character.League) ? LeagueCatalog.Standard : p.Character.League) == League &&
            AccountStash.Key(Account, League) == Key;

        internal Player? Online() => StashAdminService.GetOnlinePlayers().FirstOrDefault(Matches);
    }

    internal sealed record Session(string Id, Func<bool> Valid, long ExpiresAt = long.MaxValue);
    internal sealed record Entry(string Token, Target Target, DateTimeOffset Until);
    internal sealed record ItemRow(int X, int Y, int W, int H, string Name, int Stack);
    readonly object gate = new();
    readonly Dictionary<string, List<Entry>> targets = [];
    readonly Dictionary<string, DateTimeOffset> locals = [];
    readonly Func<DateTimeOffset> now;
    readonly Func<IEnumerable<Target>> discover;
    bool stopped;
    object? currentSource;

    void CheckSource()
    {
        var source = StashAdminService.StashSource;
        if (ReferenceEquals(source, currentSource)) return;
        targets.Clear();
        currentSource = source;
    }

    internal InspectEngine(Func<DateTimeOffset>? clock = null, Func<IEnumerable<Target>>? source = null)
    {
        now = clock ?? (() => DateTimeOffset.UtcNow);
        discover = source ?? StashAdminService.PersonalTargets;
    }

    internal static string RandomId() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24));

    internal Session Local(string ip, string? cookie, Func<bool> authorized, out string? issued)
    {
        lock (gate)
        {
            if (stopped) throw new StudioOperationError(503);
            issued = null;
            var time = now();
            foreach (string old in locals.Where(x => x.Value <= time).Select(x => x.Key).ToArray())
            {
                locals.Remove(old);
                targets.Remove(old);
            }
            string id = ip + "/" + cookie;
            if (!locals.TryGetValue(id, out var until))
            {
                if (locals.Count >= 512) throw new StudioOperationError(503);
                issued = RandomId();
                id = ip + "/" + issued;
                locals[id] = until = time.AddMinutes(5);
            }
            return new(id, () => now() < until && authorized() && IsLive(id),
                Environment.TickCount64 + (long)(until - time).TotalMilliseconds);
        }
    }

    bool IsLive(string id) { lock (gate) return !stopped && locals.ContainsKey(id); }
    internal void Revoke(string id) { lock (gate) { locals.Remove(id); targets.Remove(id); } }

    internal Entry[] List(Session session, string query)
    {
        lock (gate)
        {
            if (stopped || !session.Valid()) throw new StudioOperationError(403);
            CheckSource();
            var time = now();
            foreach (string key in targets.Keys.ToArray())
            {
                targets[key].RemoveAll(x => x.Until <= time);
                if (targets[key].Count == 0) targets.Remove(key);
            }
            if (!targets.TryGetValue(session.Id, out var previous)) previous = [];
            var rows = discover().Where(x => x.Account.Contains(query, StringComparison.OrdinalIgnoreCase)
                || x.League.Contains(query, StringComparison.OrdinalIgnoreCase)).Take(100)
                .Select(x => previous.FirstOrDefault(e => e.Target == x) ?? new Entry(RandomId(), x, time.AddMinutes(5))).ToList();
            targets[session.Id] = rows;
            return rows.ToArray();
        }
    }

    internal Target Resolve(Session session, string token)
    {
        lock (gate)
        {
            CheckSource();
            if (stopped || !session.Valid() || !targets.TryGetValue(session.Id, out var rows) ||
                rows.Find(e => e.Token == token && e.Until > now()) is not { Target: var target } ||
                AccountStash.Key(target.Account, target.League) != target.Key || !discover().Contains(target))
                throw new StudioOperationError(404);
            return target;
        }
    }

    internal static string Permission(bool active, bool ssf, bool subscribed, Func<string?> key, Func<bool> canManage)
    {
        if (!active || ssf || !subscribed || string.IsNullOrWhiteSpace(key())) return "unknown";
        return canManage() ? "allowed" : "denied";
    }

    static string Guild(Target target)
    {
        try
        {
            if (!Saves.IsOpen || target.Online() is not { } p) return "unknown";
            long revision = GameEvents.GuildCanManageStash.Revision;
            string result = Permission(target.Matches(p), p.Character.Ssf,
                GameEvents.GuildCanManageStash.Subscribers(p).Any(),
                () => GameEvents.ResolveGuildStorageKey(p), () => GameEvents.CanManageGuildStash(p));
            return revision == GameEvents.GuildCanManageStash.Revision && target.Matches(p) ? result : "unknown";
        }
        catch { return "unknown"; }
    }

    internal static ItemRow ItemInfo(CharacterSaves.SavedPlacement placement, bool en)
    {
        var item = Program.Items?.ByHash(placement.Item.Type);
        if (item is null || ItemDrops.IsRetired(item.Id))
            return new(placement.X, placement.Y, 1, 1, en ? "Unknown item" : "Неизвестный предмет", placement.Item.StackSize);
        return new(placement.X, placement.Y, item.Width, item.Height, item.Name, placement.Item.StackSize);
    }

    internal static object Read(Target target, int? tab, int page, string query, bool en)
    {
        var save = Saves.LoadStash(target.Key) ?? throw new StudioOperationError(404);
        return Project(save, tab, page, query, i => Saves.LoadStashTab(target.Key, i), p => ItemInfo(p, en), Guild(target));
    }

    internal static object Project(AccountStash.Save save, int? tab, int page, string query,
        Func<int,List<CharacterSaves.SavedPlacement>?> load, Func<CharacterSaves.SavedPlacement, ItemRow> describe, string manage)
    {
        var tabs = save.Tabs.Select((t, index) => new { index, t.Name, t.Type, t.Hidden })
            .Where(t => !t.Hidden).Select(t => new { t.index, t.Name, t.Type }).ToArray();
        int index = tab ?? tabs.FirstOrDefault()?.index ?? -1;
        if (tab.HasValue && !tabs.Any(t => t.index == index)) throw new StudioOperationError(404);
        var items = index < 0 ? [] : load(index) ?? save.Tabs[index].Items;
        var rows = items.OrderBy(p => p.Y).ThenBy(p => p.X).ThenBy(p => p.Id)
            .Select(describe).Where(r => r.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        var size = index < 0 ? default : AccountStash.Types.GetValueOrDefault(save.Tabs[index].Type);
        return new { ok = true, source = "saved", tabs, tab = index, page, total = rows.Length,
            width = size.Width, height = size.Height, rows = rows.Skip((page-1)*12).Take(12), guild = new { manage } };
    }

    public void Dispose() { lock (gate) { stopped = true; currentSource = null; targets.Clear(); locals.Clear(); } }
}
