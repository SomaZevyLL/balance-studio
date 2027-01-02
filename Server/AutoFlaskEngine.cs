using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal sealed class AutoFlaskEngine : IDisposable
{
    const int EnemyRadius = 60;
    const string QuicksilverId = "Metadata/Items/Flasks/FlaskUtility6";
    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly OptionalAreaTick _tick;
    readonly IDisposable[] _subscriptions;
    readonly ConditionalWeakTable<Player, Watch> _sessions = new();
    volatile AutomationConfig? _config;
    int _disposed;

    internal sealed class Watch
    {
        internal volatile bool Paused;
        internal volatile bool Retired;
        bool _busy;
        double _next;
        readonly double[] _retry = new double[5];
        readonly uint[] _ids = new uint[5];
        readonly int[] _failures = new int[5];

        internal bool Enter(double now)
        {
            lock (this)
            {
                if (Paused || Retired || _busy || now < _next) return false;
                _busy = true;
                _next = now + .2;
                return true;
            }
        }
        // An already admitted use may still be awaiting core completion at area exit.
        // Keep the gate until it finishes, even if the next area has started ticking.
        internal bool Retire()
        {
            lock (this)
            {
                if (Retired) return false;
                Retired = true;
                return !_busy;
            }
        }
        internal bool Exit(bool failed = false)
        {
            lock (this)
            {
                if (failed) _next += 5;
                _busy = false;
                return Retired;
            }
        }
        internal bool Ready(InventoryItem flask, double now) =>
            flask.X < 5 && (flask.Id != _ids[flask.X] || now >= _retry[flask.X]);

        internal void Record(InventoryItem flask, double now, bool success)
        {
            byte x = flask.X;
            if (_ids[x] != flask.Id) _failures[x] = 0;
            _ids[x] = flask.Id;
            _failures[x] = success ? 0 : Math.Min(5, _failures[x] + 1);
            _retry[x] = now + (1 << _failures[x]);
        }
    }

    internal AutoFlaskEngine(BalanceStudioState state, string owner, Action<string> log)
    {
        _state = state;
        _log = log;
        _tick = new(owner, RefreshConfig, GameEvents.Always(Tick));
        _subscriptions =
        [
            GameEvents.PlayerLeaving.Add(owner, (player, _) => Forget(player)),
            GameEvents.CharacterAtRest.Add(owner, Forget),
            GameEvents.Command(owner, "bs_autoflask", "/bs_autoflask [on|off]", Command)
        ];
        state.AutomationChanged += Sync;
        Sync();
    }

    internal void Sync() => _tick.Sync();

    bool RefreshConfig()
    {
        var settings = _state.Current.EffectiveAutomation;
        _config = Volatile.Read(ref _disposed) == 0 && settings.AutoFlask ? settings : null;
        return _config != null;
    }

    Task Forget(Player player)
    {
        if (_sessions.TryGetValue(player, out var watch) && watch.Retire()) _sessions.Remove(player);
        return Task.CompletedTask;
    }

    Task Command(Player player, string[] args)
    {
        if (player.Closed || player.LeavingArea || Volatile.Read(ref _disposed) != 0) return Task.CompletedTask;
        bool en = _state.Current.EffectiveAutomation.English;
        var recipient = Program.PlayerOf(player);
        if (_config is null || Program.ServerMods.IsLoaded("qolhub"))
            return recipient.Tell(en ? "AutoFlask is disabled or handled by qolhub." : "Автофлаконы выключены или управляются qolhub.");
        var watch = _sessions.GetValue(player, static _ => new());
        if (args.Length > 1 || args.Length == 1 && args[0] is not ("on" or "off"))
            return recipient.Tell("/bs_autoflask [on|off]");
        if (args.Length == 1) watch.Paused = args[0] == "off";
        return recipient.Tell(watch.Paused
            ? en ? "AutoFlask paused in this area." : "Автофлаконы приостановлены в этой области."
            : en ? "AutoFlask enabled." : "Автофлаконы включены.");
    }

    internal static bool InCombatArea(Player player) =>
        !player.Closed && !player.LeavingArea && player.PendingTransfer is null && !player.Paused
        && player.PlayerLife > 0 && player.Instance is not null && !string.IsNullOrWhiteSpace(player.Character.Name)
        && !Game.IsNonCombatHub(player) && !Game.InGracePeriod(player);

    internal Task Tick(Player player, double _)
    {
        if (_config is not { } config || Volatile.Read(ref _disposed) != 0 || player.Closed || player.LeavingArea
            || player.PlayerLife == 0 || player.Paused) return Task.CompletedTask;
        double now = Game.AreaTime(player);
        var watch = _sessions.GetValue(player, static _ => new());
        return watch.Enter(now) ? TryUse(player, watch, config, now) : Task.CompletedTask;
    }

    internal static bool Below(uint current, long cap, int threshold) =>
        cap > 0 && threshold > 0 && current * 100L < cap * threshold;

    internal static int RecoveryPriority(Flasks.Flask use, bool lowLife, bool lowMana,
        (bool Any, bool Life, bool Mana) active)
    {
        bool life = use.LifePerUse > 0, mana = use.ManaPerUse > 0;
        if (life && active.Life || mana && active.Mana) return 0;
        return life && lowLife ? 3 : mana && lowMana ? 2 : 0;
    }

    internal static bool Allowed(Player player, InventoryItem flask, ItemCatalog.BaseType type,
        Flasks.Flask? recovery, Func<uint, int> get)
    {
        if (Game.ItemsFor(player).TinctureOf(type) is not null || get(Stat.CannotBeAffectedByFlasks) != 0
            || Game.IsFlaskSlotBlockedByAffix(flask.X, get)
            || Game.MagebloodBlocksFlaskUse(player, flask.Item, get)) return false;
        if (recovery is null) return get(Stat.DisableUtilityFlasks) == 0;
        return (recovery.LifePerUse <= 0 || get(Stat.CannotUseLifeFlasks) == 0)
            && (recovery.ManaPerUse <= 0 || get(Stat.CannotUseManaFlasks) == 0);
    }

    static bool EnemiesNear(Player player, double now)
    {
        var at = player.Walk.Position(now);
        foreach (var (_, monster) in player.Area.MonstersNear(at, EnemyRadius))
        {
            if (!monster.Hostile || monster.Dead || monster.Life == 0 || monster.OwnerId is not null) continue;
            var enemy = monster.Walk.Position(now);
            double x = (double)enemy.X - at.X, y = (double)enemy.Y - at.Y;
            if (x * x + y * y <= EnemyRadius * EnemyRadius) return true;
        }
        return false;
    }

    static bool SameEffect(Player player, IReadOnlyList<InventoryItem> bar, uint hash, double now)
    {
        for (int i = 0; i < bar.Count; i++)
            if (bar[i].Item.TypeHash == hash && player.UtilityFlaskEffects.ActiveAt(bar[i].Id, now)) return true;
        return false;
    }

    readonly record struct Choice(InventoryItem Flask, ItemCatalog.BaseType Type, UtilityFlasks.Utility? Utility);

    static Choice? Choose(Player player, Watch watch, AutomationConfig cfg, double now)
    {
        var active = player.FlaskEffects.CategoriesAt(now);
        bool life = cfg.LifePercent > 0 && !active.Life && Below(player.PlayerLife, Game.LifeCap(player), cfg.LifePercent);
        bool mana = cfg.ManaPercent > 0 && !active.Mana && Below(player.PlayerMana, Game.UnreservedMana(player), cfg.ManaPercent);
        bool moving = cfg.Quicksilver && player.Walk.ArrivesAt > now && player.Walk.Destination != player.Walk.Position(now);
        if (!life && !mana && !moving && !cfg.Utility) return null;
        var items = Game.ItemsFor(player);
        var bar = Game.ItemsOf(player).Items(PlayerInventories.Flask);
        Func<uint, int>? get = null;
        bool? near = null;
        Choice? choice = null;
        int best = 0;
        for (int i = 0; i < bar.Count; i++)
        {
            var flask = bar[i];
            if (!watch.Ready(flask, now) || items.ByHash(flask.Item.TypeHash) is not { } type
                || items.TinctureOf(type) is not null) continue;
            var recovery = items.FlaskOf(type);
            UtilityFlasks.Utility? utility = null;
            int priority;
            if (recovery is not null)
                priority = RecoveryPriority(recovery, life, mana, active);
            else
            {
                if (best > 1 || (utility = items.UtilityFlaskOf(type)) is null
                    || SameEffect(player, bar, type.Hash, now)) continue;
                if (type.Id == QuicksilverId ? !moving : !cfg.Utility || !(near ??= EnemiesNear(player, now))) continue;
                priority = 1;
            }
            if (priority == 0 || priority < best || priority == best && choice is { } old && old.Flask.X <= flask.X) continue;
            get ??= Game.CharacterPlayerStats(player).GetValueOrDefault;
            if (!Allowed(player, flask, type, recovery, get)) continue;
            var charges = FlaskCharges.Of(recovery ?? utility!.Charges, ItemModStats.Local(flask.Item, items.Mods), get);
            if (Flasks.Spend(flask.Item, charges, consumeCharges: false) is null) continue;
            best = priority;
            choice = new(flask, type, utility);
        }
        return choice;
    }

    async Task TryUse(Player player, Watch watch, AutomationConfig cfg, double now)
    {
        bool failed = false;
        try
        {
            if (!InCombatArea(player) || !Game.CurrentGameWork || Program.ServerMods.IsLoaded("qolhub")
                || Choose(player, watch, cfg, now) is not { } choice) return;
            var flask = choice.Flask;
            var bar = Game.ItemsOf(player);
            if (watch.Paused || watch.Retired || !ReferenceEquals(cfg, _config) || !InCombatArea(player)
                || !bar.Items(PlayerInventories.Flask).Any(f => f.X == flask.X && f.Id == flask.Id && ReferenceEquals(f.Item, flask.Item))) return;
            bool accepted = false;
            try
            {
                if (choice.Utility is { } utility)
                    accepted = await Game.UseUtilityFlask(player, flask.X, flask, choice.Type, utility);
                else
                {
                    uint life = player.PlayerLife, mana = player.PlayerMana;
                    await Game.UseFlask(player, flask.X);
                    if (!watch.Retired && !watch.Paused && !player.Closed && !player.LeavingArea)
                        accepted = player.PlayerLife > life || player.PlayerMana > mana
                            || bar.Items(PlayerInventories.Flask).Any(f => f.Id == flask.Id && f.Item.Charges < flask.Item.Charges);
                }
            }
            finally { watch.Record(flask, now, accepted); }
        }
        catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or IOException) { failed = true; }
        catch (Exception ex) { failed = true; _log($"[autoflask] {ex.GetType().Name}"); }
        finally { if (watch.Exit(failed)) _sessions.Remove(player); }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _state.AutomationChanged -= Sync;
        _tick.Dispose();
        _config = null;
        foreach (var sub in _subscriptions) sub.Dispose();
        _sessions.Clear();
    }
}
