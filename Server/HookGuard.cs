namespace BalanceStudio;

// One throttle per registered handler. Allocate wrappers only at registration.
internal sealed class HookGuard(string name, Action<string> log)
{
    long _nextLog;

    internal void Report(Exception error)
    {
        long now = Environment.TickCount64;
        long next = Volatile.Read(ref _nextLog);
        if (now < next || Interlocked.CompareExchange(ref _nextLog, now + 30000, next) != next) return;
        try { log($"[balance-studio] {name}: {error}"); }
        catch (Exception) { /* A failing log sink must not interrupt the game. */ }
    }

    internal Action<T> Wrap<T>(Action<T> run) => value =>
    {
        try { run(value); }
        catch (Exception ex) { Report(ex); }
    };

    internal Func<Player, Dictionary<uint, int>, Dictionary<uint, int>> Stats(
        Func<Player, Dictionary<uint, int>, Dictionary<uint, int>> run) => (player, sources) =>
    {
        try { return run(player, sources); }
        catch (Exception ex) { Report(ex); return sources; }
    };
}
