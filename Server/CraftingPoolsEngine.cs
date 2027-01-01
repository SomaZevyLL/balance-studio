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
    BenchCrafting? _publishedBench;
    readonly object _benchLock = new();
    int _disposed;

    public CraftingPoolsEngine(BalanceStudioState state, ModCatalogBridge bridge, Action<string> log)
    {
        _state = state;
        _bridge = bridge;
        _log = log;
        _stockBench = Program.Bench;
    }

    internal bool IsRegistered { get; private set; }

    IDisposable? _enteredSub;

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        IsRegistered = true;
        _bridge.SetOwner(ownerId);
        _state.CraftingChanged += SyncAll;
        SyncAll();
        Interlocked.Exchange(ref _enteredSub, GameEvents.PlayerEntered.Add(ownerId, OnPlayerEnteredAsync))?.Dispose();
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
                var expected = _publishedBench ?? _stockBench;
                if (!ReferenceEquals(Volatile.Read(ref Program.Bench), expected)
                    || Program.Items is null || Program.Rolls is null) return;
                var next = new BenchCrafting(Program.Items, Program.Rolls);
                if (ReferenceEquals(Interlocked.CompareExchange(ref Program.Bench, next, expected), expected))
                    _publishedBench = next;
            }
            catch (Exception ex)
            {
                _log($"failed to rebuild Program.Bench: {ex.Message}");
            }
        }
        else RestoreBench();
    }

    void RestoreBench()
    {
        if (_publishedBench is not { } published) return;
        Interlocked.CompareExchange(ref Program.Bench, _stockBench, published);
        _publishedBench = null;
    }

    async Task OnPlayerEnteredAsync(Player player)
    {
        var bench = _state.Current.Crafting.Bench;
        if (!bench.Enabled || !bench.UnlockAllRecipes) return;
        var res = await UnlockBenchRecipesAsync(player, includeAll: true);
        if (res.Status == "error")
            _log($"[crafting] failed to grant bench recipe unlocks to {player.Character?.Name ?? "player"}: {res.Error}");
    }

    public readonly record struct RecipeUnlockResult(string Status, int Added, int AlreadyOwned, int TotalTarget, string? Error = null);

    public static bool IsCampaignRecipeAreaId(string? areaId)
    {
        if (string.IsNullOrWhiteSpace(areaId)) return false;
        if (areaId.Contains("Labyrinth", StringComparison.OrdinalIgnoreCase)) return false;
        return areaId.StartsWith("1_", StringComparison.Ordinal) || areaId.StartsWith("2_", StringComparison.Ordinal);
    }

    public static IReadOnlyList<int> ResolveUnlockRecipeIds(
        IEnumerable<int> allRecipeIds,
        IEnumerable<(int RecipeId, string? AreaId)> unlockSources,
        bool includeAll)
    {
        var all = allRecipeIds.Where(id => id > 0).Distinct().Order().ToList();
        if (includeAll) return all;

        var campaignIds = new HashSet<int>();
        foreach (var (recipeId, areaId) in unlockSources)
        {
            if (recipeId > 0 && IsCampaignRecipeAreaId(areaId))
                campaignIds.Add(recipeId);
        }
        return all.Where(campaignIds.Contains).ToList();
    }

    public static IReadOnlyList<int> ResolveUnlockRecipeIds(BenchCrafting bench, bool includeAll)
    {
        ArgumentNullException.ThrowIfNull(bench);
        if (includeAll)
            return bench.UnlockFlags.Where(id => id > 0).Distinct().Order().ToList();

        var sources = bench.UnlockObjects
            .Select(u => (u.RecipeId, (string?)u.AreaId))
            .Concat(bench.RecipeUnlocks.Select(u => (u.RecipeId, u.UnlockAreaId)));
        return ResolveUnlockRecipeIds(bench.UnlockFlags, sources, includeAll: false);
    }

    public static async Task<RecipeUnlockResult> UnlockBenchRecipesAsync(Player player, bool includeAll)
    {
        if (player.Closed || player.Character is null)
            return new("no_character", 0, 0, 0);
        if (Game.HardcoreProgressBlocked(player))
            return new("hardcore_blocked", 0, 0, 0);

        var currentBench = Program.Bench;
        if (currentBench is null)
            return new("bench_unavailable", 0, 0, 0);

        var target = ResolveUnlockRecipeIds(currentBench, includeAll);
        var owned = player.Character.LeagueQuestFlags;
        var missing = target.Where(id => id > 0 && !owned.Contains(id)).ToList();
        int alreadyOwned = target.Count - missing.Count;
        if (missing.Count == 0)
            return new("already_unlocked", 0, alreadyOwned, target.Count);

        try
        {
            await Game.SetLeagueQuestFlags(player, missing);
            return new("ok", missing.Count, alreadyOwned, target.Count);
        }
        catch (Exception ex)
        {
            return new("error", 0, alreadyOwned, target.Count, ex.Message);
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        IsRegistered = false;
        _state.CraftingChanged -= SyncAll;
        try { Interlocked.Exchange(ref _enteredSub, null)?.Dispose(); } catch { }
        lock (_benchLock)
        {
            RestoreBench();
        }
        _bridge.ClearOverlays();
    }
}
