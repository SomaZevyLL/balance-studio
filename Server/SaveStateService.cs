using System.Reflection;
using System.Security.Cryptography;
using GameServer.Core.Accounts;
using CharacterRecord = GameServer.Core.Accounts.Character;

namespace BalanceStudio;

// A state is a closed league roster and its personal stash, never an Undo image alone.
// Only the selected container may be replaced. The rest are witnesses, not restore sources.
internal sealed partial class SaveStateService : IDisposable
{
    internal sealed record Request(string Account, string League, string Character, string Kind, string Name = "", string? Token = null);
    internal sealed record Result(string? Code = null, string[]? Names = null, Summary? Current = null,
        Summary? Saved = null, string[]? Changed = null, string[]? Risks = null, string? Token = null, string? Backup = null);
    sealed record Target(Guid AccountId, string Account, string League, Guid Id, string Character, string StashKey);
    sealed record Member(CharacterRecord Record, CharacterSaves.Save? Save, bool UnsavedExperience, bool PendingDeath);
    sealed record Slice(Target Target, Member[] Roster, AccountStash.Save? Stash, bool UnverifiedStash)
    {
        internal Member Focus => Roster.Single(x => x.Record.Id == Target.Id);
    }
    sealed record Ticket(string Secret, string DocumentHash, string CurrentHash, long Issued);
    sealed class Refusal(string code) : Exception(code);
    readonly BalanceStudioState _state;
    readonly Func<bool> _conflict;
    readonly object _gate = new();
    Ticket? _ticket;
    bool _disposed;

    internal SaveStateService(BalanceStudioState state, Func<bool>? conflict = null)
    {
        _state = state;
        _conflict = conflict ?? (() => SaveStatesConfig.External);
        state.SaveStatesChanged += Invalidate;
    }

    void Invalidate() => Interlocked.Exchange(ref _ticket, null);

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _state.SaveStatesChanged -= Invalidate;
            Invalidate();
        }
    }

    // GameServer.Storage is runtime-only for mod scripts. Use the Gateway's own
    // connection and typed account interface; never open or attach another database.
    static object Database => typeof(Saves).GetProperty("Db")!.GetValue(null)!;
    internal static IAccountStore Accounts()
    {
        var db = Database;
        return (IAccountStore)Activator.CreateInstance(db.GetType().Assembly
            .GetType("GameServer.Storage.SqliteAccountStore", true)!, [db])!;
    }

    static T Required<T>(Type type, string name) where T : class =>
        type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) as T
            ?? throw new Refusal("unavailable");

    static bool Same(string? a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    static (Target, CharacterRecord[]) Resolve(IAccountStore accounts, Request req)
    {
        if (accounts.FindCharacter(req.Character) is not { } record
            || accounts.GetAccount(record.AccountId) is not { } owner
            || owner.Id == Guid.Empty || owner.Id != record.AccountId || record.Id == Guid.Empty
            || !Same(owner.Name, req.Account) || !Same(record.Name, req.Character) || !Same(record.League, req.League)
            || accounts.FindAccount(req.Account)?.Id != owner.Id)
            throw new Refusal("target_mismatch");
        string key = AccountStash.Key(owner.Name, record.League);
        if (!StashAdminService.PersonalKey(owner.Name, key, record.League)) throw new Refusal("target_mismatch");
        var roster = accounts.CharactersOf(owner.Id).Where(c => Same(c.League, record.League)).OrderBy(c => c.Id).ToArray();
        if (!roster.Contains(record) || roster.Any(c => c.AccountId != owner.Id || c.Id == Guid.Empty
            || string.IsNullOrWhiteSpace(c.Name) || c.League != record.League)
            || roster.Select(c => c.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != roster.Length)
            throw new Refusal("target_mismatch");
        return (new(owner.Id, owner.Name, record.League, record.Id, record.Name, key), roster);
    }

    static void Offline(Dictionary<Guid, Player> holders, Target t, CharacterRecord[] roster)
    {
        // CharacterHolder also covers admission before InGame. Do not filter out closing
        // sessions: their last flush and CharacterAtRest handlers can still be pending.
        if (roster.Any(c => holders.ContainsKey(c.Id) || CharacterBuildImports.IsApplying(c.Id))
            || Program.InGame.Keys.Any(p => Same(p.Character.Account, t.Account) && Same(p.Character.League, t.League)
                || roster.Any(c => p.Character.Id == c.Id || Same(p.Character.Name, c.Name))))
            throw new Refusal("online_blocked");
        // Under the Saves lock, also reject surviving owner entries after a failed
        // unpin/flush. Such a write could otherwise be buffered instead of committed.
        var characters = Required<Dictionary<string, string>>(typeof(Saves), "_characterOwners");
        var stashes = Required<Dictionary<string, string>>(typeof(Saves), "_stashOwners");
        if (stashes.ContainsKey(t.StashKey) || roster.Any(c => characters.ContainsKey(c.Name)))
            throw new Refusal("online_blocked");
    }

    static Slice Capture(Target target, CharacterRecord[] roster)
    {
        // A failed HC write can leave a memory-only death pending even before the
        // module marker reaches disk. Do not call the mutating retry path from a diff.
        var pending = Required<System.Collections.IDictionary>(typeof(HardcoreDeathPersistence), "Pending");
        var deaths = pending.Keys.Cast<(string Database, Guid Id)>().Select(k => k.Id).ToHashSet();
        var members = roster.Select(c =>
        {
            var save = CharacterSaves.Load(c.Name);
            return new Member(c, save, Saves.CharacterExperience(c.Name).Experience != save?.Experience, deaths.Contains(c.Id));
        }).ToArray();
        var header = Saves.LoadStash(target.StashKey);
        bool unverified = header == null;
        if (header != null)
        {
            var image = StashAdminService.Capture(target.StashKey, out bool duplicates);
            unverified = duplicates || header.NextItemId != image.NextItemId;
            header = header with { Tabs = image.Tabs };
        }
        return new(target, members, header, unverified);
    }

    void Ready()
    {
        if (_disposed || !_state.Current.EffectiveSaveStates.Enabled) throw new Refusal("disabled");
        if (_conflict()) { Invalidate(); throw new Refusal("conflict"); }
    }

    internal Result Run(string action, Request req)
    {
        lock (_gate)
        {
            try
            {
                Ready();
                if (action is not ("list" or "capture" or "diff" or "restore") || req.Kind is not ("character" or "stash")
                    || string.IsNullOrWhiteSpace(req.Account) || string.IsNullOrWhiteSpace(req.Character)
                    || string.IsNullOrWhiteSpace(req.League)) throw new Refusal("invalid_request");
                if (action != "list" && (!ValidName(req.Name)
                    || action == "capture" && req.Name.StartsWith(AutoPrefix, StringComparison.OrdinalIgnoreCase)))
                    throw new Refusal("invalid_name");

                // Only the latest safe preview is valid. Consume it before any fallible
                // recheck, including online, disk failure and stale-version refusals.
                Ticket? ticket = null;
                if (action == "restore")
                {
                    ticket = Volatile.Read(ref _ticket);
                    if (ticket is null || ticket.Secret != req.Token || Interlocked.Exchange(ref _ticket, null) != ticket
                        || Environment.TickCount64 - ticket.Issued > 120_000) throw new Refusal("invalid_token");
                }
                if (!Saves.IsOpen || Database.GetType().GetProperty("InAtomic")?.GetValue(Database) is not false)
                    throw new Refusal("unavailable");
                // Admission takes this same monitor in Game.ClaimCharacter. Hold it until
                // after the outer transaction commits and the character caches are retired.
                var holders = Required<Dictionary<Guid, Player>>(typeof(Game), "CharacterHolder");
                lock (holders)
                {
                    var result = Saves.Atomically(() => Execute(action, req, ticket, holders));
                    if (result.Backup != null && req.Kind == "character")
                        CharacterEquipmentState.Replaced(req.Character);
                    return result;
                }
            }
            catch (Refusal ex) { return new(ex.Message); }
            catch (Exception) { return new(action == "restore" ? "restore_failed" : "unavailable"); }
        }
    }

    Result Execute(string action, Request req, Ticket? ticket, Dictionary<Guid, Player> holders)
    {
        var accounts = Accounts();
        var (t, roster) = Resolve(accounts, req);
        Offline(holders, t, roster);
        if (action == "list") return new(Names: List(t, req.Kind));

        var current = Capture(t, roster);
        if (action == "capture")
        {
            Publish(current, req.Kind, req.Name);
            return new();
        }
        var source = Read(t, req.Kind, req.Name);
        var saved = source.Document.State;
        var version = Hash(current, out long size);
        var (risks, changes) = Compare(current, saved, req.Kind);
        if (size > SaveStatesConfig.MaxFileBytes) risks = [.. risks, "snapshot_too_large"];
        if (action == "diff")
        {
            var next = risks.Length == 0 ? new Ticket(Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
                source.Sha256, version, Environment.TickCount64) : null;
            Interlocked.Exchange(ref _ticket, next);
            return new(Current: Describe(current, req.Kind), Saved: Describe(saved, req.Kind),
                Changed: changes, Risks: risks, Token: next?.Secret);
        }
        if (ticket?.DocumentHash != source.Sha256 || ticket.CurrentHash != version) throw new Refusal("stale_version");
        if (risks.Length != 0) throw new Refusal(risks[0]);

        string backup = AutoPrefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
        try { Publish(current, req.Kind, backup); }
        catch (Exception) { throw new Refusal("autobackup_failed"); }

        Ready();
        Offline(holders, t, roster);
        if (Hash(Capture(t, roster)) != version || Read(t, req.Kind, req.Name).Sha256 != source.Sha256)
            throw new Refusal("stale_version");
        Apply(accounts, current, saved, req.Kind);
        return new(Backup: backup);
    }

    static void Apply(IAccountStore accounts, Slice current, Slice saved, string kind)
    {
        var t = current.Target;
        Slice expected;
        if (kind == "character")
        {
            var record = current.Focus.Record;
            // Keep canonical ticket metadata, including LastPlayedUtc. UpdateCharacter
            // updates account_characters in characters.db, not the attached accounts table.
            CharacterSaves.Write(t.Character, saved.Focus.Save!);
            accounts.UpdateCharacter(record);
            expected = current with { Roster = current.Roster.Select(c => c.Record.Id == t.Id
                ? c with { Save = saved.Focus.Save } : c).ToArray() };
        }
        else
        {
            var stash = saved.Stash! with { NextItemId = Math.Max(current.Stash!.NextItemId, saved.Stash!.NextItemId) };
            StashAdminService.StoreImage(t.StashKey, new(stash.Tabs, stash.LastTab, stash.NextItemId));
            expected = current with { Stash = stash };
        }

        // Re-read every witness, not just the written container. Returning false from
        // Atomically commits, so every discrepancy must throw.
        var (owner, roster) = Resolve(accounts, new(t.Account, t.League, t.Character, kind));
        if (owner != t || Hash(Capture(owner, roster)) != Hash(expected)) throw new Refusal("restore_failed");
        if (kind == "character")
        {
            CharacterSaves.ForgetExperience(t.Character);
            PlayerInventories.Invalidate(t.Character);
        }
    }
}
