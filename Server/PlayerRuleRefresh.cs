namespace BalanceStudio;

/// <summary>Publish settings to each connected player on the frame that owns that character.</summary>
internal static class PlayerRuleRefresh
{
    internal static void Online(Func<Player, Task> refresh, Action<string> log)
    {
        foreach (var player in Program.InGame.Keys)
            if (!player.Closed && !player.LeavingArea) _ = RunAsync(player, refresh, log);
    }

    internal static async Task RunAsync(Player player, Func<Player, Task> refresh, Action<string> log)
    {
        try
        {
            var frames = player.Frames;
            if (!frames.Running || player.Closed || player.LeavingArea) return;
            await frames.Run(async () =>
            {
                // Frames.Run may fall back to a worker as an area unloads.
                if (!ReferenceEquals(frames, player.Frames) || frames.Area is not { Owned: true }
                    || player.Closed || player.LeavingArea || !player.Connection.PlayerSent || player.PendingTransfer is not null) return;
                await refresh(player);
            });
        }
        catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or IOException) { }
        catch (Exception ex) { log($"[balance-studio] player refresh failed ({ex.GetType().Name}): {ex.Message}"); }
    }

    internal static async Task Stats(Player player, bool backpack = false)
    {
        Game.InvalidatePlayerStatSources(player);
        Game.MarkPlayerStats(player, PlayerStatStep.Subscribers);
        using (new Game.PlayerStatScope(player, fresh: true)) Game.RecomputePoolsAndSpeed(player);
        await Game.SendCharacterStats(player, PlayerStatChange.Build);
        if (backpack && !player.Closed && !player.LeavingArea) await Game.SyncExpandedInventory(player);
    }
}
