using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed class AutoLevelGemsEngine : IDisposable
{
    public const double CheckIntervalSeconds = 0.75;

    sealed class AutoGemState
    {
        public volatile bool Dirty;
        public double LastCheckTime = double.NegativeInfinity;
        public int LastAreaHash;
        public int InFlight;
        public int StateVersion;
        public bool SkipUntilStateChanges;
        public int LastBlockedLevel;
        public int LastBlockedStateVersion;
        public long LastBlockedMutations;
        public long LastBlockedChanges;
        public long LastBlockedSources;
        public (int Strength, int Dexterity, int Intelligence, bool Ignore) LastAttributes;
        public int LastBlockedPassivesCount;
        public Func<uint, Item, bool>? ReadyPredicate;
    }

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly List<IDisposable> _subs = [];
    readonly Func<Player, double, Task> _onAreaTick;
    ConditionalWeakTable<Player, AutoGemState> _states = new();
    int _disposed;
    long _scanCount;
    long _levelUpAttempts;

    public long ScanCount => Volatile.Read(ref _scanCount);
    public long LevelUpAttempts => Volatile.Read(ref _levelUpAttempts);

    public AutoLevelGemsEngine(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _log = log;
        _onAreaTick = OnAreaTick;
    }

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;

        _subs.Add(GameEvents.Kill.Add(ownerId, OnKill));
        _subs.Add(GameEvents.Experience.Add(ownerId, OnExperience));
        _subs.Add(GameEvents.PlayerEntered.Add(ownerId, OnPlayerEntered));
        _subs.Add(GameEvents.PlayerLevelUp.Add(ownerId, OnPlayerLevelUp));
        _subs.Add(GameEvents.LevelUp.Add(ownerId, OnLevelUp));
        _subs.Add(GameEvents.InventoryChanged.Add(ownerId, OnInventoryChanged));
        _subs.Add(GameEvents.AreaTick.Add(ownerId, _ => _onAreaTick));
        _subs.Add(GameEvents.PlayerLeaving.Add(ownerId, OnPlayerLeaving));
        _subs.Add(GameEvents.CharacterAtRest.Add(ownerId, OnCharacterAtRest));
    }

    void OnKill(KillContext kill)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems) return;
        MarkDirty(kill.Player, invalidateCache: false);
    }

    void OnExperience(ExperienceGain gain)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems) return;
        MarkDirty(gain.Player, invalidateCache: false);
    }

    Task OnPlayerEntered(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems)
            return Task.CompletedTask;
        MarkDirty(player, invalidateCache: true);
        return Task.CompletedTask;
    }

    Task OnPlayerLevelUp(Player player, int _)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems)
            return Task.CompletedTask;
        MarkDirty(player, invalidateCache: true);
        return Task.CompletedTask;
    }

    Task OnLevelUp(Player player, int _, int __)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems)
            return Task.CompletedTask;
        MarkDirty(player, invalidateCache: true);
        return Task.CompletedTask;
    }

    Task OnInventoryChanged(Player player, byte _)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems)
            return Task.CompletedTask;
        MarkDirty(player, invalidateCache: true);
        return Task.CompletedTask;
    }

    Task OnAreaTick(Player player, double _)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems)
            return Task.CompletedTask;
        return TickAsync(player, Game.AreaTime(player));
    }

    Task OnPlayerLeaving(Player player, string _)
    {
        _states.Remove(player);
        return Task.CompletedTask;
    }

    Task OnCharacterAtRest(Player player)
    {
        _states.Remove(player);
        return Task.CompletedTask;
    }

    public void MarkDirty(Player player, bool invalidateCache = false)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems || player.Closed)
            return;
        var st = _states.GetOrCreateValue(player);
        if (invalidateCache)
        {
            Interlocked.Increment(ref st.StateVersion);
            st.SkipUntilStateChanges = false;
        }
        st.Dirty = true;
    }

    public void MarkAllOnlineDirty()
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems) return;
        foreach (var player in StashAdminService.GetOnlinePlayers())
            MarkDirty(player, invalidateCache: true);
    }

    public Task TickAsync(Player player, double nowSeconds)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_state.Current.EffectiveConvenience.AutoLevelGems)
            return Task.CompletedTask;
        if (player.Closed || player.LeavingArea || player.Paused || player.Character is null)
            return Task.CompletedTask;
        if (!_states.TryGetValue(player, out var st) || !st.Dirty || Volatile.Read(ref st.InFlight) != 0)
            return Task.CompletedTask;

        int areaHash = player.Layout?.Hash ?? 0;
        if (st.LastAreaHash != areaHash || nowSeconds < st.LastCheckTime)
        {
            st.LastAreaHash = areaHash;
            st.LastCheckTime = double.NegativeInfinity;
        }
        if (nowSeconds - st.LastCheckTime < CheckIntervalSeconds)
            return Task.CompletedTask;
        st.LastCheckTime = nowSeconds;

        var items = Game.ItemsOf(player);
        int level = player.Pools.Level;
        int stateVer = Volatile.Read(ref st.StateVersion);
        long mutations = items.Mutations;
        long changes = items.Changes;
        int passivesCount = player.Character.Passives.Count;
        long sources = SourceRevisionClock.Value;
        var attributes = (player.Pools.Strength, player.Pools.Dexterity, player.Pools.Intelligence,
            player.Pools.IgnoreAttributeRequirements);
        if (st.SkipUntilStateChanges
            && sources == st.LastBlockedSources
            && st.LastAttributes == attributes
            && level == st.LastBlockedLevel
            && stateVer == st.LastBlockedStateVersion
            && mutations == st.LastBlockedMutations
            && changes == st.LastBlockedChanges
            && passivesCount == st.LastBlockedPassivesCount)
        {
            st.Dirty = false;
            return Task.CompletedTask;
        }

        if (!HasEligibleReadyGem(player, items, st))
        {
            st.LastBlockedSources = sources;
            st.LastAttributes = attributes;
            st.LastBlockedLevel = level;
            st.LastBlockedStateVersion = stateVer;
            st.LastBlockedMutations = mutations;
            st.LastBlockedChanges = changes;
            st.LastBlockedPassivesCount = passivesCount;
            st.SkipUntilStateChanges = true;
            st.Dirty = false;
            return Task.CompletedTask;
        }

        if (Interlocked.CompareExchange(ref st.InFlight, 1, 0) != 0)
            return Task.CompletedTask;

        st.Dirty = false;
        st.SkipUntilStateChanges = false;
        return ExecuteLevelUpAsync(player, st);
    }

    bool HasEligibleReadyGem(Player player, PlayerInventories items, AutoGemState st)
    {
        var predicate = st.ReadyPredicate;
        if (predicate is null)
        {
            predicate = (itemId, gem) =>
                (gem.GemFlags & 4) == 0
                && Game.GemLevelUpReady(player, gem)
                && Game.NextGemLevel(player, gem, out _) is not null;
            st.ReadyPredicate = predicate;
        }

        Interlocked.Increment(ref _scanCount);
        return items.AnySocketedGem(predicate);
    }

    async Task ExecuteLevelUpAsync(Player player, AutoGemState st)
    {
        try
        {
            if (Volatile.Read(ref _disposed) != 0
                || player.Closed
                || player.LeavingArea
                || !_state.Current.EffectiveConvenience.AutoLevelGems)
                return;

            Interlocked.Increment(ref _levelUpAttempts);
            if (SynchronizationContext.Current is AreaFrames.FrameContext || !player.Frames.Running)
                await Game.LevelUpAllGems(player);
            else
                await player.Frames.Run(() => Game.LevelUpAllGems(player));
        }
        catch (Exception ex)
        {
            if (!player.Closed && !player.LeavingArea)
                _log($"[qol] auto_level_gems failed: {ex.Message}");
        }
        finally
        {
            Volatile.Write(ref st.InFlight, 0);
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        foreach (var sub in _subs)
        {
            try { sub.Dispose(); } catch { }
        }
        _subs.Clear();
        _states = new();
    }
}
