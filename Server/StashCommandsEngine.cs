using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using static BalanceStudio.InGameText;

namespace BalanceStudio;

internal sealed partial class StashCommandsEngine : IDisposable
{
    static readonly (StashAction Action, string Name)[] Commands =
    [
        (StashAction.Deposit, "bs_deposit"), (StashAction.Sort, "bs_sort"), (StashAction.Identify, "bs_id"),
        (StashAction.Maps, "bs_maps_upgrade"), (StashAction.Portal, "bs_portal")
    ];
    internal static bool IsGameOnly(string name) => Commands.Any(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    readonly BalanceStudioState state;
    readonly DepositEngine deposit;
    readonly AccessControl access;
    readonly Action<string> log;
    readonly string owner;
    readonly (FeatureConflict Watcher, StashAction Blocks)[] conflicts;
    readonly Dictionary<StashAction, IDisposable> hooks = [];
    readonly object gate = new();
    volatile StashAction active;
    long generation;
    bool disposed;
    internal StashAction Active => active;

    internal StashCommandsEngine(BalanceStudioState state, string owner, DepositEngine deposit, AccessControl access, Action<string> log)
    {
        this.state = state;
        this.deposit = deposit;
        this.access = access;
        this.owner = owner;
        this.log = log;
        conflicts = StashCommandsConfig.Donors.Select(d => (new FeatureConflict(owner, d.Id, Sync), d.Blocks)).ToArray();
        state.StashCommandsChanged += Sync;
        Sync();
    }

    void Sync()
    {
        lock (gate)
        {
            if (disposed) return;
            var requested = state.Current.EffectiveStashCommands.Requested;
            var allowed = requested;
            foreach (var (watcher, blocks) in conflicts)
            {
                watcher.Watch((requested & blocks) != 0);
                if ((requested & blocks) != 0 && watcher.Active) allowed &= ~blocks;
            }
            active = allowed;
            Interlocked.Increment(ref generation);
            foreach (var key in hooks.Keys.ToArray())
                if ((allowed & key) == 0 && hooks.Remove(key, out var hook)) hook.Dispose();
            foreach (var (action, name) in Commands)
                if ((allowed & action) != 0 && !hooks.ContainsKey(action))
                    hooks[action] = GameEvents.Command(owner, name, "/" + name, (p, args) => Chat(p, action, name, args));
            if ((allowed & StashAction.Shift) != 0 && !hooks.ContainsKey(StashAction.Shift))
                hooks[StashAction.Shift] = GameEvents.ObjectUse.Add(owner, Shift);
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            active = StashAction.None;
            Interlocked.Increment(ref generation);
            state.StashCommandsChanged -= Sync;
            foreach (var hook in hooks.Values) hook.Dispose();
            hooks.Clear();
            foreach (var (watcher, _) in conflicts) watcher.Dispose();
        }
    }

    sealed class Flight
    {
        internal int Busy;
        internal long NextPortal;
    }
    readonly ConditionalWeakTable<Player, Flight> flights = new();
    internal sealed record Outcome(string Code, int Done = 0, int Skipped = 0);
    sealed class Refusal(string reason) : Exception(reason);

    static void Require(bool condition, string reason = "changed")
    {
        if (!condition) throw new Refusal(reason);
    }

    // The mod host does not reference Storage. A nested Atomically would join its caller,
    // making post-commit sends and a guaranteed abort on mismatch impossible here.
    internal static bool OutsideTransaction()
    {
        object? db = typeof(Saves).GetProperty("Db")?.GetValue(null);
        return db?.GetType().GetProperty("InAtomic")?.GetValue(db) is false;
    }

    static bool Ready(Player p) => Game.CurrentGameWork && !p.Closed && !p.LeavingArea && p.Connection.PlayerSent
        && p.PlayerLife > 0 && !Game.HardcoreProgressBlocked(p) && p.Frames.Running && p.Frames.Area is { Owned: true }
        && p.Character.Id is Guid id && id != Guid.Empty && !string.IsNullOrWhiteSpace(p.Character.Account)
        && !string.IsNullOrWhiteSpace(p.Character.Name) && Saves.IsOpen;

    static bool NearStash(Player p) => p.StashObject != 0 && PlayerWalk.InWalkUpRange(
        p.Walk.Position(Game.AreaTime(p)), p.StashAt, Player.StashBlockerSize);

    sealed class Job(StashCommandsEngine engine, Player player, StashAction action, StashCommandsConfig config,
        long generation, AccessConfig acl, uint shiftTarget)
    {
        readonly Guid? id = player.Character.Id;
        readonly string? name = player.Character.Name, account = player.Character.Account, league = player.Character.League;
        readonly object frames = player.Frames;
        readonly object? area = player.Frames.Area, instance = player.Instance;
        internal readonly Player Player = player;
        internal readonly StashCommandsConfig Config = config;
        internal readonly ItemCatalog Catalog = Game.ItemsFor(player);
        internal readonly PlayerInventories Items = Game.ItemsOf(player);
        internal readonly AccountStash? Personal = action is StashAction.Deposit or StashAction.Maps or StashAction.Shift
            ? Game.PersonalStashOf(player) : null;
        internal AccountStash Stash => Personal ?? throw new Refusal("stash");
        internal int Done, Skipped;
        internal bool Committing;

        internal void Guard()
        {
            Require(Ready(Player) && id == Player.Character.Id && account == Player.Character.Account
                && name == Player.Character.Name && league == Player.Character.League
                && ReferenceEquals(frames, Player.Frames) && ReferenceEquals(area, Player.Frames.Area)
                && ReferenceEquals(instance, Player.Instance) && ReferenceEquals(Catalog, Game.ItemsFor(Player))
                && generation == Interlocked.Read(ref engine.generation) && (engine.active & action) != 0
                && ReferenceEquals(Config, engine.state.Current.EffectiveStashCommands)
                && ReferenceEquals(acl, engine.access.Current), "session");
            Require(ReferenceEquals(Items, Game.ItemsOf(Player)) && !StashRouteExplainer.Busy(Player, Items), "busy");
            if (Personal != null)
                Require(PersonalStashRouter.ValidatePlayerPersonalStash(Player, Personal, allowInSsf: true) && NearStash(Player)
                    && (action == StashAction.Shift
                        ? !Player.GuildStashOpen && !Player.TradeStashOpen && Player.StashObject == shiftTarget
                        : DepositEngine.Open(Player)), "stash");
        }

        internal bool Backpack => Config.IncludeBackpackRow84 && Game.ExpandedInventoryGranted(Player);
        internal byte[] Rows => Backpack ? [0, PlayerInventories.ExpandedInventory] : [0];
        internal bool RowAllowed(byte row) => (row == 0 || row == PlayerInventories.ExpandedInventory && Backpack)
            && !GameEvents.HoldsItems(Player, row);
        internal bool Safe(InventoryItem i) => i.Id != 0 && i.Item.StackSize > 0 && !Items.IsOffered(i.Id)
            && !StashRouteExplainer.Protected(i.Item, Catalog);

        internal void CheckSource(byte row, InventoryItem source)
        {
            Guard();
            Require(RowAllowed(row) && Safe(source) && Items.RowOf(source.Id) == row
                && Items.Items(row).SingleOrDefault(i => i.Id == source.Id) == source);
        }

        internal T Commit<T>(Func<T> work)
        {
            Require(OutsideTransaction(), "nested");
            Committing = true;
            var result = Saves.Atomically(() =>
            {
                Guard();
                var value = work();
                Guard();
                return value;
            });
            Committing = false;
            return result;
        }
    }

    internal async Task<Outcome> Execute(Player player, StashAction action, uint shiftTarget = 0)
    {
        if ((active & action) == 0) return new("off");
        if (!Ready(player)) return new("session");
        if (!OutsideTransaction()) return new("nested");
        var flight = flights.GetOrCreateValue(player);
        if (Interlocked.CompareExchange(ref flight.Busy, 1, 0) != 0) return new("busy");
        Job? job = null;
        try
        {
            var cfg = state.Current.EffectiveStashCommands;
            var acl = access.Current;
            if ((cfg.Requested & action) == 0) return new("off");
            if (action != StashAction.Shift && !access.IsAdminAccount(player.Character.Account)
                && !AccessControl.GuestCommandAllowed(acl, Commands.Single(c => c.Action == action).Name)) return new("access");
            if (action is StashAction.Deposit or StashAction.Maps && (!DepositEngine.Open(player) || !NearStash(player)))
                return new("stash");
            job = new(this, player, action, cfg, Interlocked.Read(ref generation), acl, shiftTarget);
            job.Guard();
            string code = action switch
            {
                StashAction.Deposit => await Deposit(job),
                StashAction.Sort => await Sort(job),
                StashAction.Identify => await Identify(job),
                StashAction.Maps => await UpgradeMaps(job),
                StashAction.Portal => await Portal(job, flight),
                StashAction.Shift => SelectCurrency(job),
                _ => "off"
            };
            return new(code, job.Done, job.Skipped);
        }
        catch (Exception ex)
        {
            // Only the outer boundary catches failures. Discard every plan and stale save reference.
            bool rollback = job?.Committing == true;
            if (rollback && Saves.IsOpen)
            {
                try
                {
                    _ = Game.ItemsOf(player).Items(0);
                    if (job!.Personal != null) _ = Game.PersonalStashOf(player).Count;
                }
                catch (Exception readError) { log($"stash commands reload failed ({readError.GetType().Name})"); }
            }
            if (ex is not Refusal || rollback) log($"stash commands {action} stopped ({ex.GetType().Name}, rollback={rollback})");
            return new(rollback ? "rollback" : ex is Refusal refusal ? refusal.Message : "stopped", job?.Done ?? 0, job?.Skipped ?? 0);
        }
        finally { Volatile.Write(ref flight.Busy, 0); }
    }

    async Task Chat(Player player, StashAction action, string name, string[] args)
    {
        if ((active & action) == 0 || !Ready(player) || !OutsideTransaction()) return;
        var result = args.Length == 0 ? await Execute(player, action) : new Outcome("usage");
        if (!Ready(player)) return;
        string status = result.Code switch
        {
            "ok" => L("Готово.", "Done."),
            "empty" => L("Нет подходящих предметов.", "No eligible items."),
            "busy" => L("Завершите обмен, продажу или просмотр и освободите курсор.", "Finish trading, selling or previewing and clear your cursor."),
            "stash" => L("Откройте рядом личный тайник.", "Open your personal stash nearby."),
            "partial" => L("Места хватило только на часть стопки.", "Only part of the stack fit."),
            "full" => L("Нет места на подходящих вкладках.", "No space in eligible tabs."),
            "wisdom" => L("Нужен свиток мудрости.", "A Scroll of Wisdom is required."),
            "budget" => L("Достигнут предел одной команды.", "Command work limit reached."),
            "protected" => L("Инвентарь содержит защищённый предмет.", "The inventory contains a protected item."),
            "pack" => L("Не удалось разместить все предметы.", "Could not fit every item."),
            "paid" => L("Платный портал недоступен. Свиток сохранён.", "Paid portals are unavailable. No scroll was spent."),
            "cooldown" => L("Подождите перед следующим порталом.", "Please wait before opening another portal."),
            "zone" => L("Здесь нельзя открыть портал.", "A portal cannot be opened here."),
            "rollback" => L("Последняя операция отменена. Серия остановлена.", "Last operation rolled back. Batch stopped."),
            "usage" => L("Введите команду без аргументов.", "Run the command without arguments."),
            _ => L("Операция остановлена.", "Operation stopped.")
        };
        await Program.PlayerOf(player).Tell($"/{name} · {status} " +
            L($"Выполнено {result.Done}, пропущено {result.Skipped}.", $"Completed {result.Done}, skipped {result.Skipped}."));
    }

    async Task<bool> Shift(Player player, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        if ((active & StashAction.Shift) == 0 || use.TargetId == 0 || use.TargetId != player.StashObject
            || (use.Flags & 1) == 0 || !NearStash(player)) return false;
        await Execute(player, StashAction.Shift, use.TargetId);
        return false; // Core owns the walk, close/open sequence and all packets.
    }

    static string SelectCurrency(Job job)
    {
        var stash = job.Stash;
        bool Eligible(int i) => stash.TabType(i) == StashRules.Currency && PersonalStashRouter.IsEligibleTab(stash, i);
        int tab = Enumerable.Range(0, stash.Count).FirstOrDefault(Eligible, -1);
        if (tab < 0) return "empty";
        string name = stash.NameOf(tab);
        job.Commit(() =>
        {
            Require(Eligible(tab) && name == stash.NameOf(tab));
            stash.SetLastTab(tab);
            Require(stash.LastTab == tab && Eligible(tab) && name == stash.NameOf(tab));
            return tab;
        });
        job.Player.StashOpened = false;
        job.Done++;
        return "ok";
    }

    static async Task<string> Portal(Job job, Flight flight)
    {
        // ff78341afe has no synchronous portal receipt or undo. A refusal can follow an
        // awaited world-create and even a true RequestPortal result is not proof of creation.
        if (!job.Config.FreePortal) return "paid";
        var p = job.Player;
        long now = Environment.TickCount64;
        if (now < flight.NextPortal) return "cooldown";
        flight.NextPortal = now + 2000;
        if (p.Paused || GameEvents.IsPortalBlocked(p) || Game.IsNonCombatHub(p)
            || WaypointCatalog.Areas.IsTown(p.Layout.Hash) || HideoutCatalog.Hideouts.Any(h => h.AreaHash16 == p.Layout.Hash)
            || p.Layout.Id.StartsWith("Sanctum", StringComparison.OrdinalIgnoreCase)
            || p.Layout.Id.StartsWith("Heist", StringComparison.OrdinalIgnoreCase)
            || LabyrinthDay.DifficultyOf(p.Layout.Id) != null) return "zone";
        // PortalsModule also checks the area's own mods before creating a world object.
        job.Guard();
        var (x, y) = p.Walk.Position(Game.AreaTime(p));
        uint? previous = p.ReturnPortal?.Id;
        if (!await GameEvents.RequestPortal(p, x, y, "bs_portal") || p.ReturnPortal is not { Id: > 0 } created
            || created.Id == previous) return "zone";
        job.Done++;
        return "ok";
    }
}
