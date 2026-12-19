namespace BalanceStudio;

/// <summary>
/// Manages Crafting Bench runtime integration (UnlockAllRecipes via Game.SetLeagueQuestFlags +
/// safe Program.Bench sync & rollback) and coordinates full Crafting & Pools overlay lifecycle.
/// </summary>
public sealed class CraftingPoolsEngine : IDisposable
{
    readonly BalanceStudioState _state;
    readonly ModCatalogBridge _bridge;
    readonly Action<string> _log;
    readonly BenchCrafting _stockBench;
    readonly object _benchLock = new();
    int _disposed;

    public CraftingPoolsEngine(BalanceStudioState state, ModCatalogBridge bridge, Action<string> log)
    {
        _state = state;
        _bridge = bridge;
        _log = log;
        _stockBench = Program.Bench;
    }

    public void Register(string ownerId)
    {
        _bridge.SetOwner(ownerId);
        SyncAll();
        GameEvents.PlayerEntered.Add(ownerId, OnPlayerEnteredAsync);
    }

    /// <summary>
    /// Applies all ModCatalog / ModRangeCoordinator overlays and synchronizes Program.Bench.
    /// When disabled or reset, cleanly restores vanilla overlays and the original stock Program.Bench.
    /// </summary>
    public void SyncAll()
    {
        lock (_benchLock)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            var cfg = _state.Current.Crafting;
            _bridge.SyncOverlays(cfg);
            SyncBench(cfg.Bench);
        }
    }

    void SyncBench(BenchConfig bench)
    {
        bool needsRebuild = bench.Enabled
            && (Math.Abs(bench.RollMultiplier - 1.0) >= 1e-6 || bench.ModOverrides.Count > 0);
        if (needsRebuild)
        {
            try
            {
                if (Program.Items is not null && Program.Rolls is not null)
                    Program.Bench = new BenchCrafting(Program.Items, Program.Rolls);
            }
            catch (Exception ex)
            {
                _log($"failed to rebuild Program.Bench: {ex.Message}");
            }
        }
        else if (_stockBench is not null && !ReferenceEquals(Program.Bench, _stockBench))
        {
            Program.Bench = _stockBench;
        }
    }

    async Task OnPlayerEnteredAsync(Player player)
    {
        var bench = _state.Current.Crafting.Bench;
        if (!bench.Enabled || !bench.UnlockAllRecipes) return;
        if (player.Closed || player.Character is null) return;

        var currentBench = Program.Bench;
        if (currentBench is null) return;

        var owned = player.Character.LeagueQuestFlags;
        var missing = currentBench.UnlockFlags.Where(id => id > 0 && !owned.Contains(id)).ToList();
        if (missing.Count == 0) return;

        try
        {
            await Game.SetLeagueQuestFlags(player, missing);
        }
        catch (Exception ex)
        {
            _log($"[crafting] failed to grant bench recipe unlocks to {player.Character.Name}: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        lock (_benchLock)
        {
            if (_stockBench is not null && !ReferenceEquals(Program.Bench, _stockBench))
                Program.Bench = _stockBench;
        }
        _bridge.ClearOverlays();
    }
}
