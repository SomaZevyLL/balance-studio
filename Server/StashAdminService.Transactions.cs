using System.Text.Json;
using System.Text.Json.Serialization;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record StashEditRequest
{
    public string Account { get; init; } = "";
    public string? StashKey { get; init; }
    public string? League { get; init; }
    public int Tab { get; init; } = -1;
    public bool DryRun { get; init; }
    public bool IncludePriced { get; init; }
    public bool IncludePublic { get; init; }
    public bool IncludeSpecial { get; init; }
    public bool Confirm { get; init; }
    public string Expected { get; init; } = "";
}

internal sealed record StashEditResult(bool Ok, string? Code = null)
{
    public string? Error => Ok ? null : Code;
    public string? Account { get; init; }
    public string? StashKey { get; init; }
    public string? League { get; init; }
    public bool DryRun { get; init; }
    public string? Stamp { get; init; }
    public int Folders { get; init; }
    public int DumpTabs { get; init; }
    public int AffinityTabs { get; init; }
    public int Cells { get; init; }
    public int Capacity { get; init; }
    public sealed record ProtectedSource(int Tab, string Name, bool Priced, bool Public, bool Special, bool Included, int Stacks);
    public IReadOnlyList<ProtectedSource> ProtectedSources { get; init; } = [];
    public int SkippedStacks { get; init; }
    public bool DepositReset { get; init; }
    public int Listed { get; init; }
    public int OriginalStacks { get; init; }
    public int Stacks { get; init; }
    public bool ExistedBefore { get; init; }
    public byte? Type { get; init; }
    public string? TypeCode { get; init; }
    public string? TypeLabelRu { get; init; }
    public string? TypeLabelEn { get; init; }
    public sealed record AddedTab(int Index, string Name);
    public List<AddedTab> AddedTabs { get; init; } = [];
    public int AddedCount => AddedTabs.Count;
    public bool UniqueChildrenNote { get; init; }
    public string? DeliveryStatus { get; init; }
    public string? OnlineCharacter { get; init; }
    public object? Stash { get; init; }
}

public sealed partial class StashAdminService
{
    // HTTP actions also use WebEditorServer._mutationGate. A grant may arrive via /bs_give_tab.
    readonly object _edits = new();
    sealed record Grant(StashTabTypeInfo Info, int Count, string Prefix, string Name, byte R, byte G, byte B);

    internal Task<StashEditResult> OrganiseStashAsync(StashEditRequest request, string actor, string remote) =>
        EditAsync(request, "organise", actor, remote);

    internal Task<StashEditResult> UndoStashAsync(StashEditRequest request, string actor, string remote) =>
        EditAsync(request, "undo", actor, remote);

    internal Task<StashEditResult> RemoveTabAsync(StashEditRequest request, string actor, string remote) =>
        EditAsync(request, "remove_tab", actor, remote);

    static bool SameStash(Player p, string key) =>
        string.Equals(AccountStash.Key(p.Character.Account ?? Program.CharacterName(p), p.Character.League),
            key, StringComparison.OrdinalIgnoreCase);

    static StashEditResult AddTabs(AccountStash stash, Grant grant, StashEditResult result)
    {
        var info = grant.Info;
        bool exact = grant.Count == 1 && grant.Name.Length > 0 && info.IsPremium
            && !Enumerable.Range(0, stash.Count).Any(i => stash.NameOf(i).Equals(grant.Name, StringComparison.OrdinalIgnoreCase));
        var created = stash.AddTabs(info.Type, grant.Count, grant.Prefix, grant.R, grant.G, grant.B);
        if (created.Count != grant.Count || exact && !stash.Rename(created[0], grant.Name))
            throw new Refusal("stash_invalid");
        if (info.Type == StashRules.Map) stash.EnsureMapChildren();
        if (info.Type == StashRules.Breach) stash.EnsureBreachChildren();
        return result with
        {
            Type = info.Type, TypeCode = info.Code, TypeLabelRu = info.LabelRu, TypeLabelEn = info.LabelEn,
            AddedTabs = created.Select(i => new StashEditResult.AddedTab(i, stash.NameOf(i))).ToList(),
            UniqueChildrenNote = info.Type == StashRules.Unique && stash.UniqueChildren(created[0]).Count == 0,
        };
    }

    static void RemoveEmpty(AccountStash stash, int tab, StashImage before)
    {
        // The core's RemoveTab can delete items, including those on child pages. Verify twice,
        // and abort the outer transaction if the core reports even one removed placement.
        if (!Removable(before.Tabs, tab) || !stash.IsShownTab(tab)) throw new Refusal("stash_not_empty");
        for (int i = 0; i < before.Tabs.Count; i++)
            if ((i == tab || before.Tabs[i].Parent == tab) && stash.Inventory(i).Items.Count != 0)
                throw new Refusal("stash_not_empty");
        if (before.Tabs[tab].Type == StashRules.Folder ? !stash.DeleteFolder(tab) : stash.RemoveTab(tab) != 0)
            throw new Refusal("stash_changed");
    }

    static StashEditResult Change(string key, StashEditRequest req, string action, Grant? grant,
        UndoStep undo, ItemCatalog catalog)
    {
        var header = Saves.LoadStash(key);
        if (header is null)
        {
            if (grant is null) throw new Refusal("stash_missing");
            // First grant: materialise the native starter inventory inside this transaction.
            // Undo then returns the account to its starter tabs without deleting a save.
            undo.Started = true;
            _ = AccountStash.For(key, catalog);
        }

        var before = Capture(key);
        var result = new StashEditResult(true) { ExistedBefore = header is not null };
        if (action == "undo")
        {
            var previous = undo.Read(req.Expected, before);
            undo.Started = true;
            StoreImage(key, previous);
            undo.Consume();
            return result;
        }

        Layout? layout = null;
        if (action == "organise")
        {
            _ = Fingerprint(before);
            layout = Plan(before, catalog, req);
            string stamp = Fingerprint(new { Key = key.ToUpperInvariant(), before.Tabs, before.NextItemId,
                req.IncludePriced, req.IncludePublic, req.IncludeSpecial,
                layout.Capacity, layout.Groups, layout.Masks, layout.Cells, layout.Stacks });
            result = result with
            {
                DryRun = req.DryRun, Stamp = stamp, Folders = Folders.Length, DumpTabs = layout.Dump.Count,
                AffinityTabs = layout.Masks.Count, OriginalStacks = layout.OriginalStacks, Stacks = layout.Stacks,
                Cells = layout.Cells, Capacity = layout.Capacity, Listed = layout.Listed,
                ProtectedSources = layout.Protected, SkippedStacks = layout.Preserved,
            };
            if (req.DryRun) return result;
            if (req.Expected != stamp) throw new Refusal("stash_changed");
        }
        else if (action == "remove_tab")
        {
            if (!Removable(before.Tabs, req.Tab)) throw new Refusal("stash_not_empty");
            if (req.Expected != TabStamp(key, req.Tab, before.Tabs[req.Tab])) throw new Refusal("stash_changed");
        }
        else if (grant is null) throw new Refusal("stash_invalid");

        undo.Prepare(action, before);
        undo.Started = true;
        var stash = AccountStash.For(key, catalog);
        if (stash.IsTrade || stash.IsGuild || stash.Count != before.Tabs.Count
            || Fingerprint(Capture(key).Tabs) != Fingerprint(before.Tabs)) throw new Refusal("stash_changed");
        if (grant is not null) result = AddTabs(stash, grant, result);
        else if (layout is not null) ApplyPlan(key, stash, before, layout);
        else RemoveEmpty(stash, req.Tab, before);

        // On this core the unique-page initialiser is private and runs on a fresh For().
        if (grant?.Info.Type == StashRules.Unique)
        {
            AccountStash.Forget(key);
            stash = AccountStash.For(key, catalog);
            result = result with { UniqueChildrenNote = stash.UniqueChildren(result.AddedTabs[0].Index).Count == 0 };
        }
        var after = Capture(key);
        int expected = layout is null ? before.Tabs.Sum(t => t.Items.Count) : layout.Stacks + layout.Preserved;
        if (layout != null)
            foreach (int i in layout.Keep)
                if (Fingerprint(before.Tabs[i].Items) != Fingerprint(after.Tabs[i].Items)) throw new Refusal("stash_verify");
        if (after.Tabs.Sum(t => t.Items.Count) != expected) throw new Refusal("stash_verify");
        undo.Publish(after);
        return result;
    }

    StashEditResult Transaction(string account, string league, string key, StashEditRequest request, string action,
        Grant? grant, ItemCatalog catalog)
    {
        lock (_edits)
        {
            using var undo = new UndoStep(UndoPath(account, league), key, _log);
            try
            {
                var result = Saves.Atomically(() => Change(key, request, action, grant, undo, catalog));
                undo.Committed = true;
                if (!request.DryRun && Deposit is { } deposit)
                    result = result with { DepositReset = deposit.InvalidateStash(key) };
                return result with { Account = account, League = league, StashKey = key };
            }
            catch
            {
                if (undo.Started) AccountStash.Forget(key);
                throw;
            }
        }
    }

    internal static async Task RefreshClient(Player p)
    {
        var sent = p.Connection.StashTabsSent;
        int[] old;
        lock (sent)
        {
            old = [.. sent];
            sent.Clear();
        }
        p.Connection.StashTabsPreloadedOnly.Clear();
        foreach (int tab in old)
        {
            if (p.Closed || p.LeavingArea || p.PendingTransfer is not null) return;
            await Program.Send(p, InstanceInventories.RemoveInventory(AccountStash.InventoryId(tab), (byte)0), "refresh personal stash");
        }
        if (!p.Closed && !p.LeavingArea && p.PendingTransfer is null)
            await Game.SendTabListAgain(p, InstanceStash.Personal);
    }

    async Task<StashEditResult> EditAsync(StashEditRequest req, string action, string actor, string remote, Grant? grant = null)
    {
        if (string.IsNullOrWhiteSpace(req.Account) || !Saves.IsOpen || Program.Items is null)
            return new(false, "stash_missing");
        string account = req.Account.Trim();
        var (key, league) = ResolveStashTarget(account, string.IsNullOrWhiteSpace(req.StashKey) ? req.League : req.StashKey);
        if (!PersonalKey(account, key, league) || !string.IsNullOrWhiteSpace(req.League)
            && !string.Equals(req.League.Trim(), league, StringComparison.OrdinalIgnoreCase)) return new(false, "stash_target");
        if (req.DryRun ? action != "organise" || req.Confirm : !req.Confirm)
            return new(false, "stash_confirm");

        var online = GetOnlinePlayers().Where(p =>
            string.Equals(p.Character.Account ?? Program.CharacterName(p), account, StringComparison.OrdinalIgnoreCase)).ToArray();
        var players = online.Where(p => SameStash(p, key)).ToArray();
        string label = $"stash:{action} {key}" + (grant is null ? action == "remove_tab" ? $" #{req.Tab}" : "" : $" +{grant.Count} {grant.Info.Code}");
        StashEditResult? result = null;
        try
        {
            if (players.Length == 0)
            {
                if (Program.InGame.Keys.Any(p => !p.Closed && SameStash(p, key))) throw new Refusal("stash_busy");
                if (action == "remove_tab" && ReadOfflineStashItemCounts(key) is null) throw new Refusal("stash_changed");
                result = Transaction(account, league, key, req, action, grant, Program.Items);
            }
            else
            {
                var owner = players[0];
                var frames = owner.Frames;
                if (!frames.Running || players.Any(p => !ReferenceEquals(frames, p.Frames)))
                    throw new Refusal("stash_busy");
                await frames.Run(() =>
                {
                    if (frames.Area is not { Owned: true } || !ReferenceEquals(frames, owner.Frames) || owner.Closed
                        || owner.LeavingArea || owner.PendingTransfer is not null || !owner.Connection.PlayerSent || !SameStash(owner, key))
                        throw new Refusal("stash_busy");
                    result = Transaction(account, league, key, req, action, grant, Game.ItemsFor(owner));
                    return Task.CompletedTask;
                });
            }
        }
        catch (Exception e)
        {
            string code = e switch
            {
                Refusal refusal => refusal.Message,
                JsonException => "stash_invalid",
                OperationCanceledException => "stash_busy",
                _ => "stash_write",
            };
            if (e is not Refusal) _log($"[{label}] {e.GetType().Name}: {e.Message}");
            if (!req.DryRun) _access.RecordLogRaw(actor, remote, label, "blocked", code);
            return new(false, code);
        }

        if (result is null) return new(false, "stash_busy");
        if (req.DryRun) return result;
        bool synced = false;
        foreach (var p in online)
        {
            bool matching = SameStash(p, key);
            if (!matching && grant is null) continue;
            await PlayerRuleRefresh.RunAsync(p, async player =>
            {
                if (matching && SameStash(player, key))
                {
                    await RefreshClient(player);
                    synced |= !player.Closed && !player.LeavingArea && player.PendingTransfer is null;
                }
                if (grant is not null && !player.Closed && !player.LeavingArea)
                {
                    string names = string.Join(", ", result.AddedTabs.Select(t => t.Name));
                    await Program.PlayerOf(player).Tell(InGameText.L(
                        $"[balance-studio] Администратор выдал {grant.Count}× «{grant.Info.LabelRu}» ({names}) в тайник ({league}).",
                        $"[balance-studio] Admin granted {grant.Count}× {grant.Info.LabelEn} stash tab(s) ({names}) in {league}."));
                }
            }, _log);
        }
        string delivery = synced ? "online_synced" : players.Length > 0 ? "saved_pending_refresh"
            : online.Length > 0 ? "online_other_league" : "offline_saved";
        _access.RecordLogRaw(actor, remote, label, "admin", delivery);
        _log($"[{label}] {delivery}");
        object? list = null;
        try { list = GetStashTabs(account, key); }
        catch (Exception e) { _log($"[{label}] refreshed tab listing failed: {e.Message}"); }
        return result with
        {
            DeliveryStatus = delivery, Stash = list,
            OnlineCharacter = (players.FirstOrDefault() ?? online.FirstOrDefault()) is { } who ? Program.CharacterName(who) : null,
        };
    }
}
