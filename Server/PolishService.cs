namespace BalanceStudio;

internal sealed class PolishService : IDisposable
{
    readonly BalanceStudioState _state;
    readonly PolishLoot _loot;
    readonly PolishCombat _combat;
    readonly object _gate = new();
    PolishConfig _last = PolishConfig.Default;
    bool _disposed;

    internal PolishService(BalanceStudioState state, string owner, Action<string> log, LootBalanceHooks? loot = null)
    {
        _state = state;
        _loot = new(owner, log, loot);
        _combat = new(owner, log);
        _state.PolishChanged += Refresh;
        try { Refresh(); }
        catch { Dispose(); throw; }
    }

    void Refresh()
    {
        lock (_gate)
        {
            if (_disposed) return;
            var next = _state.Current.EffectivePolish;
            if (_last == next) return;
            if (_last.LootActive || next.LootActive) _loot.Apply(next);
            if (_last.CombatActive || next.CombatActive) _combat.Apply(next);
            _last = next;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _state.PolishChanged -= Refresh;
            try { _combat.Dispose(); }
            finally { _loot.Dispose(); }
        }
    }
}
