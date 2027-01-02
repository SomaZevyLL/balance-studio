using System.Security.Cryptography;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Accounts;
using static BalanceStudio.InGameText;

namespace BalanceStudio;

internal sealed record SpectreEntry(string Id, string Name, bool Favorite, bool CanPlace, bool Itemised);
internal sealed record SpectreResult(string Code, SpectreEntry[] Entries, int Laid, SpectreDetail[]? Spectres = null);

internal sealed class SpectreLibraryService : IDisposable
{
    internal sealed record Identity(string Account, string League, string Character);

    // Nothing here is a spawn credit. Keep the key in the document too, so a misplaced
    // file or a future schema can never silently replace another character's book.
    internal sealed class Book
    {
        sealed record Document(int Schema, Identity Key, Dictionary<string, bool> Entries);
        readonly Document data;
        readonly string path;

        internal Book(string directory, Identity key)
        {
            if (string.IsNullOrWhiteSpace(key.Account) || string.IsNullOrWhiteSpace(key.League)
                || string.IsNullOrWhiteSpace(key.Character)) throw new InvalidDataException();
            string hash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(key)));
            path = Path.Combine(directory, hash + ".json");
            try
            {
                using var file = File.OpenRead(path);
                if (file.Length > 1024 * 1024) throw new InvalidDataException();
                data = JsonSerializer.Deserialize<Document>(file) ?? throw new InvalidDataException();
                if (data.Schema != 1 || data.Key != key || data.Entries is not { Count: <= 256 }
                    || data.Entries.Keys.Any(id => !Valid(id))) throw new InvalidDataException();
            }
            catch (FileNotFoundException) { data = new(1, key, []); }
            catch (DirectoryNotFoundException) { data = new(1, key, []); }
        }

        static bool Valid(string id) => !string.IsNullOrWhiteSpace(id) && id.Length <= 512;
        internal string[] Ids => data.Entries.Keys.ToArray();
        internal bool Favorite(string id) => data.Entries.GetValueOrDefault(id);

        internal string Edit(string action, string id, int quota, IEnumerable<string> bank)
        {
            var entries = data.Entries;
            bool full = false;
            if (action == "import")
            {
                int before = entries.Count;
                foreach (var variety in bank)
                {
                    if (!Valid(variety) || entries.ContainsKey(variety)) continue;
                    if (entries.Count >= Math.Clamp(quota, 1, 256)) { full = true; break; }
                    entries.Add(variety, false);
                }
                if (before == entries.Count) return full ? "quota" : "ok";
            }
            else if (!entries.TryGetValue(id, out bool favorite)) return "missing";
            else if (action == "favorite") entries[id] = !favorite;
            else if (action == "remove") entries.Remove(id);
            else return "invalid";

            BalanceJsonFile.Write(path, data, JsonSerializerOptions.Default, static _ => { });
            return full ? "quota" : "ok";
        }
    }

    internal sealed record Usage(string Character, int? Live, int? Saved);
    internal static int? InUse(IEnumerable<Usage> rows, int laid, int pending)
    {
        if (laid < 0 || pending < 0) return null;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long total = (long)laid + pending;
        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.Character) || !seen.Add(row.Character)
                || (row.Live ?? row.Saved) is not int count || count < 0) return null;
            total += count;
        }
        return seen.Count == 0 || total > int.MaxValue ? null : (int)total;
    }

    // One reservation per account/league/raised variety. No monitor is held across
    // a game await. Count and admission are serialized even for two different players.
    internal sealed class Ledger
    {
        readonly Dictionary<(string Account, string League, string Body), Identity> pending = [];
        internal bool Reserve(Identity who, string id, bool itemised, Func<int?> count)
        {
            var key = (who.Account, who.League, id);
            lock (pending)
            {
                if (pending.ContainsKey(key) || count() != 0) return false;
                // ff78341afe saves a variety + gem source, never the consumed item's
                // identity. Neither a bank entry nor zero usage proves an entitlement.
                return !itemised && pending.TryAdd(key, who);
            }
        }

        internal void Cancel(Identity who, string id)
        {
            var key = (who.Account, who.League, id);
            lock (pending)
                if (pending.GetValueOrDefault(key) == who) pending.Remove(key);
        }
    }

    sealed class Session
    {
        internal long Next;
        internal readonly Dictionary<uint, string> Roster = [];
        internal Work? Queued;
        internal bool Running;
    }

    sealed record Work(string Action, string Id, TaskCompletionSource<SpectreResult> Completion);

    readonly BalanceStudioState state;
    readonly string owner;
    readonly Action<string> log;
    readonly StatDescriptionFormatter? formatter;
    readonly FeatureConflict conflict;
    readonly object gate = new();
    readonly object books = new();
    readonly Ledger ledger = new();
    readonly Dictionary<Player, Session> sessions = [];
    readonly Dictionary<SpawnedMonster, Player> laid = new(ReferenceEqualityComparer.Instance);
    readonly HashSet<string> admitting = new(ReferenceEqualityComparer.Instance);
    readonly List<IDisposable> hooks = [];
    static readonly string DirectoryPath = Path.ChangeExtension(BalanceStudioState.SpectresFilePath, null);
    const string Donor = "spectremanager";
    internal static bool External => Program.ServerMods.IsLoaded(Donor);
    volatile bool active;
    long raiseRevision;
    bool disposed;
    internal bool Active => active;
    internal int LaidCount { get { lock (gate) return laid.Count; } }

    internal SpectreLibraryService(BalanceStudioState state, string owner, Action<string> log,
        StatDescriptionFormatter? formatter = null)
    {
        this.state = state;
        this.owner = owner;
        this.log = log;
        this.formatter = formatter;
        conflict = new(owner, Donor, Sync);
        state.SpectresChanged += Sync;
        Program.ServerMods.Changed += Changed;
        Sync();
    }

    void Changed(string id) { if (id.Equals(Donor, StringComparison.OrdinalIgnoreCase)) Sync(); }

    void Sync()
    {
        lock (gate)
        {
            if (disposed) return;
            bool enabled = state.Current.EffectiveSpectres.Enabled;
            conflict.Watch(enabled);
            if (!enabled || conflict.Active) { Stop(); return; }
            if (active) return;
            hooks.Add(GameEvents.Command(owner, "spectres", "/spectres [list|search|favorites|favorite|import|remove|info|place]", Chat));
            hooks.Add(GameEvents.CorpseRaisable.Add(owner, OnRaise));
            raiseRevision = GameEvents.CorpseRaisable.Revision;
            hooks.Add(GameEvents.PlayerLeaving.Add(owner, (p, _) => Forget(p)));
            hooks.Add(GameEvents.PlayerDeath.Add(owner, e => Forget(e.Player)));
            hooks.Add(GameEvents.AreaTick.Add(owner, GameEvents.Always(Tick)));
            active = true;
        }
    }

    void Stop()
    {
        active = false;
        foreach (var corpse in laid.Keys) corpse.CorpseConsumed = true;
        laid.Clear();
        foreach (var session in sessions.Values) session.Queued?.Completion.TrySetResult(new("off", [], 0));
        sessions.Clear();
        foreach (var hook in hooks) hook.Dispose();
        hooks.Clear();
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            state.SpectresChanged -= Sync;
            Program.ServerMods.Changed -= Changed;
            conflict.Dispose();
            Stop();
        }
    }

    Task Forget(Player p)
    {
        lock (gate)
        {
            if (sessions.Remove(p, out var session)) session.Queued?.Completion.TrySetResult(new("unsafe", [], 0));
            foreach (var (corpse, who) in laid)
                if (who == p) { corpse.CorpseConsumed = true; laid.Remove(corpse); }
        }
        return Task.CompletedTask;
    }

    internal static bool? Raisable(Player owner, Player player, string family) =>
        ReferenceEquals(owner, player) && family == "Spectre" ? null : false;

    bool? OnRaise(Player p, SpawnedMonster corpse, string family)
    {
        lock (gate)
        {
            if (laid.TryGetValue(corpse, out var who))
                return !active || corpse.CorpseConsumed || who.PlayerLife == 0 ? false : Raisable(who, p, family);
            // PlaceSpectralCorpse publishes the monster before its Task returns.
            // Refuse all raises in that short window, including the owner's.
            return corpse.Variety is { } v && admitting.Contains(v.Id) ? false : null;
        }
    }

    internal void Track(Player player, SpawnedMonster corpse)
    {
        lock (gate)
            if (!active) corpse.CorpseConsumed = true;
            else laid[corpse] = player;
    }

    static bool Same(string? a, string? b) => !string.IsNullOrWhiteSpace(a) && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    internal static Player? Online(string account, string league, string character)
    {
        Player? found = null;
        foreach (var p in Program.InGame.Keys)
        {
            if (!Ready(p) || !Same(p.Character.Account, account) || !Same(p.Character.League, league)
                || !Same(p.Character.Name, character)) continue;
            if (found != null) return null;
            found = p;
        }
        return found;
    }

    static bool Ready(Player p) => !p.Closed && !p.LeavingArea && p.PendingTransfer == null && p.Connection.PlayerSent
        && p.Character.Id.HasValue && !string.IsNullOrWhiteSpace(p.Character.Account) && !string.IsNullOrWhiteSpace(p.Character.League)
        && !string.IsNullOrWhiteSpace(p.Character.Name);

    static Identity Key(Player p) => new(p.Character.Account!.ToUpperInvariant(), p.Character.League!.ToUpperInvariant(),
        p.Character.Id!.Value.ToString("N"));

    Session GetSession(Player p)
    {
        if (!sessions.TryGetValue(p, out var session)) sessions.Add(p, session = new());
        return session;
    }

    // Only an AreaTick of this exact player can claim HTTP work. A timeout removes
    // the unclaimed operation before the caller gets a response.
    internal async Task<SpectreResult> Request(Player player, string action, string id = "")
    {
        var work = new Work(action, id, new(TaskCreationOptions.RunContinuationsAsynchronously));
        Session session;
        lock (gate)
        {
            if (!active) return new("off", [], 0);
            if (!Ready(player)) return new("unsafe", [], 0);
            session = GetSession(player);
            if (session.Running || session.Queued != null) return new("busy", [], 0);
            session.Queued = work;
        }
        try { return await work.Completion.Task.WaitAsync(TimeSpan.FromSeconds(2)); }
        catch (TimeoutException)
        {
            lock (gate)
                if (session.Queued == work) { session.Queued = null; return new("busy", [], 0); }
            // Never report a cancelled mutation if the game already admitted it.
            if (action is "inspect" or "list") return new("busy", [], 0);
            return await work.Completion.Task;
        }
    }

    internal Task Tick(Player p, double _)
    {
        if (!active || !Ready(p)) return Task.CompletedTask;
        Session session;
        Work? request;
        bool save = false;
        lock (gate)
        {
            if (!active) return Task.CompletedTask;
            // RunCorpseRaisable keeps the last non-null answer. If a later hook
            // can override our veto, retire the bodies before the next scan.
            if (raiseRevision != GameEvents.CorpseRaisable.Revision)
            {
                foreach (var corpse in laid.Keys) corpse.CorpseConsumed = true;
                laid.Clear();
                raiseRevision = GameEvents.CorpseRaisable.Revision;
            }
            session = GetSession(p);
            request = session.Queued;
            if (request != null)
            {
                session.Queued = null;
                session.Running = true;
            }
            if (request == null)
            {
                long now = Environment.TickCount64;
                if (now < session.Next) return Task.CompletedTask;
                session.Next = now + 1500;
                foreach (var (corpse, player) in laid)
                    if (player == p && corpse.CorpseConsumed) { laid.Remove(corpse); save = true; }
            }
        }
        if (request != null) return Complete(p, session, request);
        if (!p.Summons.Restored || p.PlayerLife == 0 || p.Summons.LostPersistentOnDeath || Game.InTown(p)) return Task.CompletedTask;
        if (save) Game.SaveSummons(p);
        if (!Changed(p, session.Roster)) return Task.CompletedTask;
        try
        {
            lock (books)
            {
                if (!active || !Ready(p)) return Task.CompletedTask;
                var book = new Book(DirectoryPath, Key(p));
                book.Edit("import", "", state.Current.EffectiveSpectres.Quota, session.Roster.Values);
            }
        }
        catch (Exception ex) { Failed(ex); }
        return Task.CompletedTask;
    }

    // Called once per interval, including for an empty roster. Dictionary enumeration
    // uses the concrete struct enumerator and never constructs a LINQ snapshot.
    static bool Changed(Player p, Dictionary<uint, string> roster)
    {
        int count = 0;
        bool changed = false;
        foreach (var (id, g) in p.Summons.Fighters)
        {
            if (g.Definition.Kind != "Spectre" || g.Monster.Dead || g.Monster.Life == 0 || g.Monster.Variety == null) continue;
            count++;
            if (!roster.TryGetValue(id, out var previous) || previous != g.Monster.Variety.Id) { changed = true; break; }
        }
        if (!changed && count == roster.Count) return false;
        roster.Clear();
        foreach (var (id, g) in p.Summons.Fighters)
            if (g.Definition.Kind == "Spectre" && !g.Monster.Dead && g.Monster.Life > 0 && g.Monster.Variety is { } v)
                roster.Add(id, v.Id);
        return roster.Count != 0;
    }

    async Task Complete(Player p, Session session, Work request)
    {
        try { request.Completion.TrySetResult(await Execute(p, session, request.Action, request.Id)); }
        catch (Exception ex) { Failed(ex); request.Completion.TrySetResult(new("storage", [], 0)); }
        finally { lock (gate) session.Running = false; }
    }

    void Failed(Exception ex) => log($"[spectres] Operation refused ({ex.GetType().Name}).");

    static MonsterCatalog.Variety? Find(string id) =>
        Game.Monsters.Find(id) is { Supported: true } v && v.Id == id ? v : null;
    static bool Itemised(MonsterCatalog.Variety v) =>
        Game.IsItemisedCorpseBody(v) || Game.IsItemisedCorpseBody(Game.RaisedSpectreVariety(v));

    static bool InBank(Player p, string id) => p.Summons.SpectreBankLoaded && p.Summons.SpectreBank.Contains(id);
    internal static bool Safe(bool restored, bool inTown, bool alive, bool walkable) => restored && !inTown && alive && walkable;
    static bool Safe(Player p, (int X, int Y) at) => Ready(p) && Game.CurrentGameWork && !p.Paused
        && !p.Summons.LostPersistentOnDeath && Safe(p.Summons.Restored, Game.InTown(p), p.PlayerLife > 0,
            p.Layout.WalkableFor(at.X, at.Y, 0) && !p.Barrier.Contains(at));

    async Task<SpectreResult> Execute(Player p, Session session, string action, string id)
    {
        if (!active || !Ready(p)) return new("off", [], 0);
        if (action == "inspect") return new("ok", [], 0, SpectreStatsInspector.Inspect(p));
        var key = Key(p);
        Book book;
        string code = "ok";
        lock (books)
        {
            if (!active || !Ready(p)) return new("off", [], 0);
            book = new(DirectoryPath, key);
            if (action == "import" && !p.Summons.SpectreBankLoaded) code = "bank";
            else if (action is "favorite" or "remove" or "import")
                code = book.Edit(action, id, state.Current.EffectiveSpectres.Quota, p.Summons.SpectreBank);
            else if (action is not ("list" or "place")) code = "invalid";
        }
        if (action == "place")
            code = book.Ids.Contains(id) && Find(id) is { } body ? await Place(p, session, key, body) : "missing";

        if (!active || !Ready(p) || Key(p) != key) return new("unsafe", [], 0);
        bool canPlace = p.Summons.Restored && !p.Summons.LostPersistentOnDeath && p.PlayerLife > 0 && !p.Paused && !Game.InTown(p);
        var entries = book.Ids.Select(path =>
        {
            var v = Find(path);
            bool rare = v != null && Itemised(v);
            return new SpectreEntry(path, v?.Name ?? path, book.Favorite(path),
                canPlace && !rare && v != null && InBank(p, path), rare);
        }).ToArray();
        int count;
        lock (gate) count = laid.Count(x => x.Value == p && !x.Key.CorpseConsumed);
        return new(code, entries, count, SpectreStatsInspector.Inspect(p, formatter));
    }

    // Storage is deliberately outside the script's compile-time references.
    // Only use the public account store interface, never query a database directly.
    static IAccountStore Accounts()
    {
        var db = typeof(Saves).GetProperty("Db")!.GetValue(null)!;
        var type = db.GetType().Assembly.GetType("GameServer.Storage.SqliteAccountStore", true)!;
        return (IAccountStore)Activator.CreateInstance(type, [db])!;
    }

    int? Count(Player owner, Identity key, string id)
    {
        var accounts = Accounts();
        if (owner.Character.Id is not Guid cid || accounts.GetCharacter(cid) is not { } current
            || !Same(current.Name, owner.Character.Name) || !Same(current.League, key.League)) return null;
        if (Guid.TryParse(key.Account, out Guid accountId) ? accountId != current.AccountId
            : !Same(accounts.GetAccount(current.AccountId)?.Name, key.Account)) return null;

        var online = Program.InGame.Keys.ToArray();
        var roster = new List<Usage>();
        bool ownerSeen = false;
        foreach (var row in accounts.CharactersOf(current.AccountId))
        {
            if (row.AccountId != current.AccountId || string.IsNullOrWhiteSpace(row.League)) return null;
            if (!Same(row.League, key.League)) continue;
            var live = online.SingleOrDefault(p => p.Character.Id == row.Id || Same(p.Character.Name, row.Name));
            if (live != null)
            {
                if (!Ready(live) || live.Character.Id != row.Id || !Same(live.Character.Account, key.Account)
                    || !Same(live.Character.League, key.League) || !live.Summons.Restored || live.Summons.LostPersistentOnDeath)
                    return null;
                if (live == owner) ownerSeen = true;
                int used = 0;
                foreach (var fighter in live.Summons.Fighters.Values)
                {
                    if (fighter.Monster.Variety is not { } v) return null;
                    if (Game.RaisedSpectreVariety(v).Id == id) used++;
                }
                roster.Add(new(row.Name, used, null));
            }
            else
            {
                var save = CharacterSaves.Load(row.Name);
                if (save?.ModuleData == null) return null;
                // A missing module key is the vanilla representation of no saved summons.
                int used = 0;
                if (save.ModuleData.TryGetValue("Game.SummonedMinions", out var json))
                {
                    var saved = JsonSerializer.Deserialize<SummonedMinions.Saved[]>(json);
                    if (saved == null) return null;
                    foreach (var minion in saved)
                    {
                        if (minion == null || string.IsNullOrWhiteSpace(minion.Effect)
                            || string.IsNullOrWhiteSpace(minion.Variety) || Find(minion.Variety) is not { } v) return null;
                        if (Game.RaisedSpectreVariety(v).Id == id) used++;
                    }
                }
                roster.Add(new(row.Name, null, used));
            }
        }
        if (!ownerSeen) return null;
        lock (gate)
        {
            int bodies = 0;
            foreach (var (corpse, p) in laid)
                if (Same(p.Character.Account, key.Account) && Same(p.Character.League, key.League)
                    && corpse.Variety is { } body && Game.RaisedSpectreVariety(body).Id == id) bodies++;
            return InUse(roster, bodies, 0); // Ledger already excluded any in-flight operation for this body.
        }
    }

    async Task<string> Place(Player p, Session session, Identity key, MonsterCatalog.Variety body)
    {
        if (!p.Summons.Restored || p.PlayerLife == 0 || Game.InTown(p)) return "unsafe";
        if (GameEvents.CorpseRaisable.All.LastOrDefault() != OnRaise) return "unsafe";
        long revision = GameEvents.CorpseRaisable.Revision;
        var at = Game.NextToPlayer(p, bodySize: 0);
        if (!Safe(p, at)) return "unsafe";
        var area = p.Area;
        int epoch = p.ProjectileEpoch;
        string id = Game.RaisedSpectreVariety(body).Id;
        bool rare = Itemised(body);
        if (!rare && !InBank(p, body.Id)) return "bank";
        // An unavailable or partially initialized item table is not proof of an ordinary body.
        var table = ClientTables.Table("ItemisedCorpse");
        if (table.Count == 0 || table.Any(r => Game.Monsters.Find(r.Int("MonsterVariety")) is not { } v
            || !Game.IsItemisedCorpseBody(v))) return "unsafe";
        if (!ledger.Reserve(key, id, rare, () => Count(p, key, id))) return rare ? "itemised" : "unsafe";

        // The core uses a shallow copy of Variety on placement. A private string
        // reference tags the in-flight corpse without changing the actual metadata.
        string marker = new(body.Id.AsSpan());
        bool SameSession()
        {
            lock (gate)
                return active && sessions.GetValueOrDefault(p) == session && p.ProjectileEpoch == epoch
                    && revision == GameEvents.CorpseRaisable.Revision && Ready(p) && p.PlayerLife > 0
                    && p.Summons.Restored && !p.Summons.LostPersistentOnDeath && ReferenceEquals(area, p.Area)
                    && Key(p) == key && InBank(p, body.Id);
        }
        bool Current() => SameSession() && Safe(p, at) && !Itemised(body);
        bool admitted = false;
        bool Admit() => admitted = Current();
        try
        {
            if (!Current()) return "unsafe";
            lock (gate) admitting.Add(marker);
            byte level = (byte)Math.Clamp(Game.Packs.For(p.Layout.Id)?.AreaLevel ?? 1, 1, 100);
            uint placed = await Game.PlaceSpectralCorpse(p, body with { Id = marker }, at, level, Current, Admit);
            if (placed == 0 || !area.Monsters.TryGetValue(placed, out var corpse)) return "unsafe";
            lock (gate)
            {
                if (!SameSession() || !ReferenceEquals(corpse.Variety?.Id, marker))
                {
                    corpse.CorpseConsumed = true;
                    return "unsafe";
                }
                Track(p, corpse);
                admitted = false;
                return "ok";
            }
        }
        finally
        {
            try
            {
                if (admitted)
                    foreach (var monster in area.Monsters.Values)
                        if (ReferenceEquals(monster.Variety?.Id, marker)) monster.CorpseConsumed = true;
            }
            finally
            {
                lock (gate) admitting.Remove(marker);
                ledger.Cancel(key, id);
            }
        }
    }

    async Task Chat(Player p, string[] args)
    {
        if (!active || !Ready(p)) return;
        Session session;
        lock (gate)
        {
            if (!active) return;
            session = GetSession(p);
            if (session.Running || session.Queued != null) return;
            session.Running = true;
        }
        try
        {
            string op = args.FirstOrDefault()?.ToLowerInvariant() ?? "list";
            bool paged = op is "list" or "favorites" or "search";
            int page = 1;
            bool numbered = paged && args.Length > 1 && int.TryParse(args[1], out page);
            page = Math.Clamp(page, 1, 32);
            string query = string.Join(" ", args.Skip(numbered ? 2 : 1));
            var result = await Execute(p, session, op == "import" ? "import" : "list", "");
            if (op == "info")
            {
                var activeMatches = (result.Spectres ?? []).Where(s => s.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).Take(8).ToArray();
                foreach (var s in activeMatches)
                    await Program.PlayerOf(p).Tell($"{s.Name} · {s.Level} · HP {s.Hp?.ToString() ?? "?"} · ES {s.Es?.ToString("N0") ?? "?"} · " +
                        L("оценка DPS", "estimated DPS") + $" {s.Dps?.ToString("N0") ?? "?"}");
                if (activeMatches.Length == 0) await Program.PlayerOf(p).Tell(L("Нет подходящих спектров.", "No matching spectres."));
                return;
            }
            if (op is "place" or "favorite" or "remove")
            {
                if (!int.TryParse(query, out int number) || number < 1 || number > result.Entries.Length)
                    result = result with { Code = "missing" };
                else result = await Execute(p, session, op, result.Entries[number - 1].Id);
            }
            if (result.Code != "ok" || op is "place" or "remove" or "favorite" or "import")
            {
                string text = result.Code switch
                {
                    "ok" => L("Готово.", "Done."),
                    "itemised" => L("Нельзя подтвердить право на редкое тело.", "Cannot verify ownership of the corpse item."),
                    "quota" => L("Книга заполнена.", "The book is full."),
                    "missing" => L("Укажите номер из списка.", "Use a number from the list."),
                    "bank" => L("Тела нет в банке спектров.", "Body unavailable in the spectre bank."),
                    _ => L("Размещение недоступно. Проверьте зону, призыв и занятые тела.",
                        "Placement unavailable. Check the area, your summons and bodies already in use.")
                };
                await Program.PlayerOf(p).Tell("/spectres · " + text);
                return;
            }

            await Program.PlayerOf(p).Tell("/spectres list [1..32] | search [1..32] … | favorites [1..32] | import | info | favorite/remove/place #");
            if (!paged) return;
            int hits = 0;
            for (int i = 0; i < result.Entries.Length; i++)
            {
                var entry = result.Entries[i];
                if (op == "favorites" && !entry.Favorite || op == "search"
                    && !entry.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                    && !entry.Id.Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
                if (++hits <= (page - 1) * 8) continue;
                if (hits > page * 8 || !active || !Ready(p)) break;
                await Program.PlayerOf(p).Tell($"{i + 1}. {(entry.Favorite ? "★ " : "")}{entry.Name}" +
                    (entry.CanPlace ? "" : L(" (недоступно)", " (unavailable)")));
            }
            if (hits <= (page - 1) * 8) await Program.PlayerOf(p).Tell(L("Нет записей.", "No entries."));
        }
        catch (Exception ex)
        {
            Failed(ex);
            if (active && Ready(p)) await Program.PlayerOf(p).Tell(L("Операция остановлена.", "Operation stopped."));
        }
        finally { lock (gate) session.Running = false; }
    }
}
