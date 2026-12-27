using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>
/// Scales Dead Man's Sulphur (<c>Metadata/Items/Currency/CurrencyDeepwater</c>) hauls dropped on deck
/// after ascending from Curse of the Allflame (3.29) dives without patching core:
/// hooks <see cref="GameEvents.GroundItemClaiming"/> strictly before <see cref="DropFeedService"/>,
/// ignores player-dropped stacks (<see cref="WorldItemObject.PlayerDropped"/>) so inventory drops can
/// never be duped, and re-emits scaled stacks split at the item's <c>MaxStack</c> (50 000) under an
/// <see cref="AsyncLocal{T}"/> re-entrancy guard.
/// </summary>
internal sealed class DeepwaterSulphurEngine : IDisposable
{
    internal const string SulphurBaseId = "Metadata/Items/Currency/CurrencyDeepwater";
    internal const uint FallbackSulphurHash = 3261077767u;
    internal const int FallbackMaxStack = 50_000;
    const int MaxGeneratedStacks = 1000;

    static readonly AsyncLocal<bool> InExtraSpawn = new();
    readonly ConditionalWeakTable<Item, Claim> _claims = new();

    sealed class Claim
    {
        int _consumed;
        public bool TryConsume() => Interlocked.Exchange(ref _consumed, 1) == 0;
    }

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly object _gate = new();
    IDisposable? _claimSub;
    bool _disposed;

    public DeepwaterSulphurEngine(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _log = log;
    }

    public void Register(string ownerId)
    {
        lock (_gate)
        {
            if (_disposed) return;
            _claimSub?.Dispose();
            _claimSub = GameEvents.GroundItemClaiming.Add(ownerId, OnGroundItemClaiming);
        }
    }

    internal static bool IsDeepwaterAreaId(string? areaId) =>
        areaId is "DeepwaterEncounter" or "DeepwaterEncounterVoyage";

    internal static bool IsDeepwaterArea(Player? player)
    {
        if (player is null) return false;
        if (IsDeepwaterAreaId(player.Layout?.Id)) return true;
        if (IsDeepwaterAreaId(player.Instance?.Map?.Area.Id)) return true;
        return false;
    }

    internal static (uint Hash, int MaxStack) ResolveSulphurMeta(Player? player = null)
    {
        try
        {
            ItemCatalog.BaseType? def = null;
            if (player is not null)
                def = Game.ItemsFor(player)?.Find(SulphurBaseId);
            def ??= Program.Items?.Find(SulphurBaseId);
            if (def is not null && def.Hash != 0)
            {
                int maxStack = def.MaxStack > 0 ? Math.Min((int)def.MaxStack, ushort.MaxValue) : FallbackMaxStack;
                return (def.Hash, maxStack);
            }
        }
        catch { }
        return (FallbackSulphurHash, FallbackMaxStack);
    }

    /// <summary>
    /// Computes the scaled stack sizes for a Dead Man's Sulphur drop, split into valid stacks of at most
    /// <paramref name="maxStack"/> (default 50 000). Returns <c>null</c> when the drop should stay untouched.
    /// </summary>
    internal static List<ushort>? SplitScaledStacks(int origStack, double mult, int maxStack = FallbackMaxStack)
    {
        if (origStack <= 0 || !double.IsFinite(mult) || Math.Abs(mult - 1.0) < 1e-6)
            return null;

        int cap = Math.Clamp(maxStack, 1, ushort.MaxValue);
        long scaled = Math.Max(1L, (long)Math.Round(origStack * mult, MidpointRounding.AwayFromZero));
        if (scaled == origStack)
            return null;

        int estimated = (int)Math.Min(MaxGeneratedStacks, (scaled + cap - 1) / cap);
        var stacks = new List<ushort>(estimated);
        long remaining = scaled;
        while (remaining > 0 && stacks.Count < MaxGeneratedStacks)
        {
            int chunk = (int)Math.Min(remaining, cap);
            stacks.Add((ushort)chunk);
            remaining -= chunk;
        }
        return stacks.Count > 0 ? stacks : null;
    }

    internal List<ushort>? EvaluateClaim(Player? player, WorldItemObject? ground, bool checkArea = true, string? areaIdOverride = null)
    {
        if (_disposed || InExtraSpawn.Value || ground is null || ground.PlayerDropped)
            return null;

        var cfg = _state.Current.Leagues;
        if (!cfg.Enabled)
            return null;

        double mult = cfg.GetValue("dw_sulphur_mult", 1.0);
        if (!double.IsFinite(mult) || Math.Abs(mult - 1.0) < 1e-6)
            return null;

        if (ground.Item is not { } item || item.StackSize == 0)
            return null;

        if (checkArea)
        {
            bool inArea = areaIdOverride is not null
                ? IsDeepwaterAreaId(areaIdOverride)
                : IsDeepwaterArea(player);
            if (!inArea)
                return null;
        }

        var (sulphurHash, maxStack) = ResolveSulphurMeta(player);
        if (item.TypeHash != sulphurHash)
            return null;

        return SplitScaledStacks(item.StackSize, mult, maxStack);
    }

    // A repeated claim must also hide the original, without spawning the replacement again.
    internal bool TryClaim(Player? player, WorldItemObject ground, out List<ushort>? stacks, string? areaIdOverride = null)
    {
        stacks = null;
        if (_disposed || InExtraSpawn.Value || ground.PlayerDropped) return false;
        if (_claims.TryGetValue(ground.Item, out _)) return true;
        var scaled = EvaluateClaim(player, ground, areaIdOverride: areaIdOverride);
        if (scaled is not { Count: > 0 }) return false;
        if (_claims.GetValue(ground.Item, static _ => new()).TryConsume()) stacks = scaled;
        return true;
    }

    bool OnGroundItemClaiming(Player player, WorldItemObject ground)
    {
        if (player.Instance is not { } instance || !TryClaim(player, ground, out var stacks)) return false;
        if (stacks is null) return true;
        var item = ground.Item;
        var spawned = new List<(uint Id, WorldItemObject Ground)>(stacks.Count);
        bool prev = InExtraSpawn.Value;
        InExtraSpawn.Value = true;
        try
        {
            for (int i = 0; i < stacks.Count; i++)
            {
                var copy = item with { StackSize = stacks[i] };
                var (px, py) = ResolveSpot(player, ground.GridX, ground.GridY, i);
                var extraGround = new WorldItemObject(px, py, copy);
                uint id = instance.Ground.Add(extraGround, player, shared: true, justDropped: false);
                if (id != 0)
                    spawned.Add((id, extraGround));
            }
        }
        finally
        {
            InExtraSpawn.Value = prev;
        }

        // Fall back to the original once. Keep the claim so a retry cannot also pay the replacement.
        if (spawned.Count == 0) return false;

        DeliverSpawnedAsync(player, instance, spawned);
        return true;
    }

    static (int X, int Y) ResolveSpot(Player player, int gx, int gy, int index)
    {
        if (index == 0)
            return (gx, gy);
        int tx = gx + index;
        try
        {
            if (player.Layout is { } layout)
                return layout.Near((tx, gy));
        }
        catch { }
        return (tx, gy);
    }

    void DeliverSpawnedAsync(Player player, InstanceState instance, List<(uint Id, WorldItemObject Ground)> spawned)
    {
        async Task SendAll()
        {
            if (_disposed || player.Closed || player.LeavingArea || !ReferenceEquals(player.Instance, instance))
                return;
            foreach (var (id, g) in spawned)
            {
                if (player.Closed || player.LeavingArea || !ReferenceEquals(player.Instance, instance))
                    break;
                try
                {
                    await Game.SendGroundItem(player, id, g, "Balance Studio Deepwater Sulphur", justDropped: true)
                        .ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _log($"[deepwater-sulphur] Failed to send scaled Sulphur 0x{id:x}: {ex.Message}");
                }
            }
        }

        try
        {
            var frames = player.Frames;
            if (frames is { Running: true })
            {
                _ = frames.Run(SendAll).ContinueWith(
                    t => { if (t.Exception is { } ex) _log($"[deepwater-sulphur] Delivery error: {ex.GetBaseException().Message}"); },
                    TaskContinuationOptions.OnlyOnFaulted);
                return;
            }
        }
        catch { }

        _ = Task.Run(SendAll).ContinueWith(
            t => { if (t.Exception is { } ex) _log($"[deepwater-sulphur] Delivery error: {ex.GetBaseException().Message}"); },
            TaskContinuationOptions.OnlyOnFaulted);
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _claimSub?.Dispose();
            _claimSub = null;
        }
    }
}
