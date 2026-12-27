using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>
/// Workaround for core Wildwood (<c>Modules/Core/Content/Wildwood/WildwoodEncounter.cs</c>) creating
/// <c>WoodsEntranceTransition</c> entities (<c>BurrowTransitionId</c> and <c>ExitTransitionId</c>)
/// with object flags <c>0x00</c> and without <c>wake: true</c> / <c>S→C 0x01a9 EnterWakeZone</c>.
/// Unwoken transitions are never drawn or targetable on the client. Emits <c>0x01a9</c> once per
/// unwoken transition entity and becomes a no-op if upstream marks them awake on creation.
/// </summary>
internal sealed class WildwoodEntranceFix(string owner) : IDisposable
{
    internal const string TransitionType = "Metadata/Terrain/Leagues/Azmeri/WoodsEntranceTransition";
    internal static readonly uint TransitionTypeHash = InstanceEntities.ObjectTypeHash(TransitionType);

    internal static bool IsNeeded(BalanceSnapshot snap) =>
        snap.Affliction.Enabled
        || (snap.Leagues.Enabled && snap.Leagues.GetValue("wildwood_force", 0) >= 0.5);

    readonly List<IDisposable> handles = [];
    volatile bool disposed;
    internal sealed class ScanState(bool enabled)
    {
        public readonly bool Enabled = enabled;
        public readonly HashSet<uint> Woken = [];
        public long ScannedThrough = -1;
        public long NextScan;
        public int Scans;
        public bool Busy;
    }

    readonly ConditionalWeakTable<InstanceState, ScanState> instances = new();

    internal ScanState StateFor(Player player)
    {
        if (instances.TryGetValue(player.Instance, out var state)) return state;
        return CreateState(player);
    }

    ScanState CreateState(Player player) =>
        instances.GetValue(player.Instance, _ => new ScanState(HasWildwoodSubArea(player)));

    public void Register()
    {
        handles.Add(GameEvents.PlayerEntered.Add(owner, WakePendingTransitionsAsync));
        handles.Add(GameEvents.AreaTick.Add(owner, BindTick));
    }

    Func<Player, double, Task>? BindTick(Player player)
    {
        if (player.Instance is null) return null;
        var state = StateFor(player);
        if (!state.Enabled) return null;
        return (p, _) => Environment.TickCount64 < Volatile.Read(ref state.NextScan)
            || Volatile.Read(ref state.ScannedThrough) == p.NextObjectId
            ? Task.CompletedTask : WakePendingTransitionsAsync(p);
    }

    internal static bool HasWildwoodSubArea(Player player)
    {
        if (player.Layout.Level is not { } level) return false;
        foreach (dynamic record in ((dynamic)level).Records)
        {
            if ((string?)record.FeatureRow == "AzmeriWoods") return true;
        }
        return false;
    }

    internal async Task WakePendingTransitionsAsync(Player player)
    {
        if (disposed || player.Instance is null || player.Closed || player.LeavingArea) return;
        var state = StateFor(player);
        if (!state.Enabled) return;

        // Both native transitions use TakeObjectId. AreaObjectRecords exposes no change counter.
        uint next = player.NextObjectId;
        lock (state)
        {
            if (state.Busy || state.ScannedThrough == next) return;
            state.Busy = true;
            Volatile.Write(ref state.NextScan, Environment.TickCount64 + 350);
            state.Scans++;
        }
        try
        {
            if (await ScanAsync(player, state.Woken)) Volatile.Write(ref state.ScannedThrough, next);
        }
        finally { lock (state) state.Busy = false; }
    }

    static async Task<bool> ScanAsync(Player player, HashSet<uint> woken)
    {
        var creates = player.Area.Objects.SnapshotCreates();
        bool found = false, retry = false;
        var output = player.Connection.WorldOutput;

        foreach (var (id, typeHash, blob) in creates)
        {
            if (typeHash != TransitionTypeHash) continue;
            if (blob.Length == 0) continue;
            found = true;
            if ((blob[0] & 0x02) != 0 || woken.Contains(id)) continue;
            if (output.Started && !player.Area.Owned && player.Connection.LockstepClient
                && !output.IsReady(output.PublishedObject(id)))
            {
                retry = true;
                continue;
            }

            if (await Game.SendWorldRecord(player, id, () => InstanceProtocol.EnterWakeZone(id),
                $"balance-studio: wake Wildwood transition 0x{id:x}"))
                woken.Add(id);
            else retry = true;
        }
        return found && !retry;
    }

    public void Dispose()
    {
        disposed = true;
        for (int i = handles.Count - 1; i >= 0; i--) handles[i].Dispose();
        handles.Clear();
    }
}
