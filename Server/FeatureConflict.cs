namespace BalanceStudio;

// GameEvents.Command uses TryAdd. Release the subscription when a donor appears so its command is not shadowed.
internal sealed class FeatureConflict(string owner, string donor, Action sync) : IDisposable
{
    IDisposable? loaded, unloaded;
    volatile bool announced;

    // The host holds its lock during unload and Dispose. Read the running snapshot under service locks.
    internal static bool Detected(string id) => ModHost.RankOf(id) != null;
    internal bool Active => announced || Detected(donor);

    // Called under the owning service's subscription lock.
    internal void Watch(bool enabled)
    {
        if (!enabled) { Dispose(); return; }
        loaded ??= GameEvents.ModLoaded.Add(owner, (id, _, _) => Changed(id, true));
        unloaded ??= GameEvents.ModUnloaded.Add(owner, (id, _) => Changed(id, false));
    }

    void Changed(string id, bool present)
    {
        if (!string.Equals(id, donor, StringComparison.OrdinalIgnoreCase)) return;
        announced = present;
        sync();
    }

    public void Dispose()
    {
        loaded?.Dispose();
        unloaded?.Dispose();
        loaded = unloaded = null;
        announced = false;
    }
}
