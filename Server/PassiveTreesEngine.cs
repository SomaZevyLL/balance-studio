using Stats = System.Collections.Generic.IReadOnlyList<(uint Key, int Value)>;

namespace BalanceStudio;

internal sealed class PassiveTreesEngine : IDisposable
{
    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly object _gate = new();
    volatile bool _disposed;
    readonly Func<PassiveTree.Node, Stats, Stats?>? _prevCharacterHook;
    readonly Func<PassiveTree.MasteryEffect, Stats, Stats?>? _prevMasteryHook;
    readonly Func<AtlasPassives.Node, Stats, Stats?>? _prevAtlasHook;
    Func<PassiveTree.Node, Stats, Stats?>? _character;
    Func<PassiveTree.MasteryEffect, Stats, Stats?>? _mastery;
    Func<AtlasPassives.Node, Stats, Stats?>? _atlas;
    volatile Dictionary<int, Stats> _characterMap = [];
    volatile Dictionary<uint, Stats> _masteryMap = [];
    volatile Dictionary<int, Stats> _atlasMap = [];
    PassiveTreesConfig _last = new();

    internal PassiveTreesEngine(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _log = log;
        _prevCharacterHook = PassiveTree.StatsHook;
        _prevMasteryHook = PassiveTree.MasteryStatsHook;
        _prevAtlasHook = AtlasPassives.StatsHook;
        _state.TreesChanged += ApplyConfig;
        ApplyConfig();
    }

    static Dictionary<T, Stats> Compile<T>(Dictionary<T, PassiveNodeOverride> entries) where T : notnull =>
        entries.ToDictionary(p => p.Key, p => (Stats)PassiveTreesCatalogBridge.Shared.Resolve(p.Value));

    static bool Same<T>(Dictionary<T, PassiveNodeOverride> before, Dictionary<T, PassiveNodeOverride> after)
        where T : notnull => before.Count == after.Count && before.All(p =>
            after.TryGetValue(p.Key, out var edit) && p.Value.Zeroed == edit.Zeroed && p.Value.Stats.SequenceEqual(edit.Stats));

    internal void ApplyConfig()
    {
        bool refresh;
        lock (_gate)
        {
            if (_disposed) return;
            var config = _state.Current.EffectiveTrees;
            var character = Compile(config.CharacterNodes);
            var mastery = Compile(config.MasteryEffects);
            var atlas = Compile(config.AtlasNodes);
            _characterMap = character;
            _masteryMap = mastery;
            _atlasMap = atlas;
            refresh = !Same(_last.CharacterNodes, config.CharacterNodes) || !Same(_last.MasteryEffects, config.MasteryEffects)
                || !Same(_last.AtlasNodes, config.AtlasNodes);
            _last = config;

            // Each closure creates a new delegate identity so the core invalidates its per-node caches,
            // while reading the volatile maps keeps wrapped hooks up to date if another mod chains on top.
            if (ReferenceEquals(PassiveTree.StatsHook, _character ?? _prevCharacterHook))
                PassiveTree.StatsHook = _character = (node, stats) =>
                {
                    if (_disposed) return _prevCharacterHook?.Invoke(node, stats);
                    var map = _characterMap;
                    return map.Count != 0 && map.TryGetValue(node.GraphId, out var replacement)
                        ? replacement : _prevCharacterHook?.Invoke(node, stats);
                };
            if (ReferenceEquals(PassiveTree.MasteryStatsHook, _mastery ?? _prevMasteryHook))
                PassiveTree.MasteryStatsHook = _mastery = (effect, stats) =>
                {
                    if (_disposed) return _prevMasteryHook?.Invoke(effect, stats);
                    var map = _masteryMap;
                    return map.Count != 0 && map.TryGetValue(effect.Hash, out var replacement)
                        ? replacement : _prevMasteryHook?.Invoke(effect, stats);
                };
            if (ReferenceEquals(AtlasPassives.StatsHook, _atlas ?? _prevAtlasHook))
                AtlasPassives.StatsHook = _atlas = (node, stats) =>
                {
                    if (_disposed) return _prevAtlasHook?.Invoke(node, stats);
                    var map = _atlasMap;
                    return map.Count != 0 && map.TryGetValue(node.GraphId, out var replacement)
                        ? replacement : _prevAtlasHook?.Invoke(node, stats);
                };
        }
        if (refresh) _ = RefreshOnlinePlayers();
    }

    async Task RefreshOnlinePlayers()
    {
        foreach (var player in Program.InGame.Keys)
        {
            if (_disposed) return;
            try
            {
                var frames = player.Frames;
                if (player.Closed || player.LeavingArea || !frames.Running) continue;
                await frames.Run(async () =>
                {
                    // Run can fall back to a worker during shutdown. Only touch a player in their current frame.
                    if (_disposed || player.Closed || player.LeavingArea || !player.Connection.PlayerSent ||
                        !ReferenceEquals(frames, player.Frames) || frames.Area is not { Owned: true }) return;
                    Game.InvalidatePlayerStatSources(player);
                    using (new Game.PlayerStatScope(player, fresh: true))
                        Game.RecomputePoolsAndSpeed(player);
                    using (new Game.PlayerStatScope(player, fresh: true))
                        player.PlayerMana = Math.Min(player.PlayerMana, (uint)Game.UnreservedMana(player));
                    await Game.SendCharacterStats(player, PlayerStatChange.Build);
                    if (!player.Closed && !player.LeavingArea) await Game.SendPlayerMana(player);
                }).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException) { }
            catch (Exception ex)
            {
                _log($"Не удалось обновить характеристики / Player stat refresh failed ({ex.GetType().Name})");
            }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _state.TreesChanged -= ApplyConfig;
            if (ReferenceEquals(PassiveTree.StatsHook, _character)) PassiveTree.StatsHook = _prevCharacterHook;
            if (ReferenceEquals(PassiveTree.MasteryStatsHook, _mastery)) PassiveTree.MasteryStatsHook = _prevMasteryHook;
            if (ReferenceEquals(AtlasPassives.StatsHook, _atlas)) AtlasPassives.StatsHook = _prevAtlasHook;
        }
    }
}
