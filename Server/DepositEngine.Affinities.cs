using GameServer.Core.Protocol.Instance;
using System.Runtime.CompilerServices;
using Book = BalanceStudio.StashAffinityStore.Book;
using Owner = BalanceStudio.StashAffinityStore.Owner;

namespace BalanceStudio;

internal sealed partial class DepositEngine
{
    // The hook supplies one Item per call, with no packet ID. Charge the
    // entire player's burst, including MoveAllOfType, against one allowance.
    sealed class Burst
    {
        long last;
        StashRouteBudget? current;
        internal StashRouteBudget Begin()
        {
            if (current == null || Environment.TickCount64 - last > 250) current = new(96_000, 75);
            current.Resume();
            return current;
        }
        internal void End()
        {
            current!.Pause();
            last = Environment.TickCount64;
        }
    }
    readonly ConditionalWeakTable<Player, Burst> clicks = new();
    volatile StashAffinityStore? affinities;
    BalanceStudioState? state;
    FeatureConflict? conflict;
    internal bool Conflict => conflict?.Active ?? FeatureConflict.Detected("stashaffinities");

    internal void StartAffinities(StashAffinityStore store, BalanceStudioState? studio = null)
    {
        lock (gate)
        {
            if (stopped) throw new ObjectDisposedException(nameof(DepositEngine));
            affinities = store;
            state = studio;
            Maintain();
        }
        studio?.StashAffinitiesChanged(store.Active);
    }

    void SyncSubscription()
    {
        lock (gate) Maintain();
    }

    internal Book BookFor(Player player) => affinities?.Read(Owner.Of(player)) ?? Book.Empty;

    internal ConfirmedPriority? PriorityFor(Player player, bool requireSession)
    {
        var account = Owner.Of(player);
        string key = AccountStash.Key(account.Account, account.League);
        lock (gate)
        {
            if (stopped || !confirmedByKey.TryGetValue(key, out var p) || !p.Target.Matches(player)) return null;
            if (requireSession && !bindings.Values.Any(b => ReferenceEquals(player, b.Player)
                && ReferenceEquals(b.Order, p.Order) && b.Valid)) return null;
            return p;
        }
    }

    internal StashRouteExplainer.Plan Route(Player player, AccountStash stash, Item item, StashRouteBudget budget, bool explain)
    {
        if (stopped || Conflict) return new() { Stop = "conflict" };
        return StashRouteExplainer.Build(player, stash, item, BookFor(player),
            PriorityFor(player, requireSession: false), budget, explain: explain);
    }

    Binding RequireBinding(InspectEngine.Session session, string? token)
    {
        lock (gate)
        {
            if (stopped || !session.Valid() || !bindings.TryGetValue(session.Id, out var b) || !b.Valid
                || token != null && token != b.Token) throw new StudioOperationError(403);
            if (!Open(b.Player) || !PersonalStashRouter.IsPersonalStash(b.Stash)
                || !ReferenceEquals(b.Stash, Game.PersonalStashOf(b.Player))) throw new StudioOperationError(409);
            return b;
        }
    }

    internal object ReadRules(InspectEngine.Session session)
    {
        var b = RequireBinding(session, null);
        var owner = new Owner(b.Target.Account, b.Target.League);
        var stash = b.Stash!;
        var catalog = Game.ItemsFor(b.Player);
        var tabs = Enumerable.Range(0, stash.Count)
            .Where(i => PersonalStashRouter.IsEligibleTab(stash, i))
            .Select(i => new StashAffinityRules.Target(i, stash.NameOf(i), stash.TabType(i)!.Value)).ToArray();
        // Never return raw Item data, names generated from affixes or unique art.
        var inventory = Game.ItemsOf(b.Player).Items(0).Select(i =>
        {
            var type = catalog.ByHash(i.Item.TypeHash);
            return new
            {
                i.Id, i.X, i.Y, i.Item.Identified, i.Item.StackSize, baseType = type?.Name,
                itemClass = type?.Class, rarity = i.Item.Rarity.ToString(),
                iconArt = type == null ? null : IconCatalog.NormalizeArt(IconCatalog.ByBaseId(type.Id))
            };
        }).ToArray();
        RequireBinding(session, b.Token);
        return new { ok = true, binding = b.Token, book = affinities?.Read(owner) ?? Book.Empty, tabs, inventory, conflict = Conflict };
    }

    internal object Unbind(InspectEngine.Session session, string token)
    {
        lock (gate)
        {
            if (stopped || !session.Valid() || !bindings.TryGetValue(session.Id, out var b) || b.Token != token)
                throw new StudioOperationError(403);
            bindings.Remove(session.Id);
            challenges.Remove(session.Id);
            Maintain();
            return new { ok = true };
        }
    }

    internal object WriteRules(InspectEngine.Session session, string binding, long version, Book? book)
    {
        var b = RequireBinding(session, binding);
        var store = affinities ?? throw new StudioOperationError(503);
        if (book != null)
        {
            if (book.Enabled && Conflict) throw new StudioOperationError(409);
            var stash = b.Stash!;
            foreach (var rule in StashAffinityRules.Validate(book).Rules)
                foreach (var tab in rule.Tabs)
                    if (!PersonalStashRouter.IsEligibleTab(stash, tab.Index) || stash.NameOf(tab.Index) != tab.Name
                        || stash.TabType(tab.Index) != tab.Type) throw new StudioOperationError(409);
        }
        RequireBinding(session, binding);
        store.Write(new(b.Target.Account, b.Target.League), version, book);
        state?.StashAffinitiesChanged(store.Active);
        SyncSubscription();
        return ReadRules(session);
    }

    internal object Explain(InspectEngine.Session session, string binding, long version, uint id)
    {
        var b = RequireBinding(session, binding);
        var book = BookFor(b.Player);
        var items = Game.ItemsOf(b.Player);
        if (version != book.Version || items.Items(0).FirstOrDefault(i => i.Id == id) is not { } slot)
            throw new StudioOperationError(409);
        var plan = Route(b.Player, b.Stash!, slot.Item, new(), explain: true);
        if (StashRouteExplainer.Busy(b.Player, items) || items.IsOffered(id) || GameEvents.HoldsItems(b.Player, 0))
        {
            plan.Choices.Clear();
            plan.Stop = "protected";
        }
        RequireBinding(session, binding);
        if (!ReferenceEquals(book, BookFor(b.Player)) || !ReferenceEquals(items, Game.ItemsOf(b.Player))
            || !items.Items(0).Contains(slot)) throw new StudioOperationError(409);
        return plan.Report();
    }
}
