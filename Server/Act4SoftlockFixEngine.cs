using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>
/// Optional, off-by-default server-side fixes for two Act 4 campaign softlocks in core LocalExile (e7fd7541c):
/// 1) The Grand Arena (<c>1_4_5_2</c>): core <c>CampaignTransitions</c> gates all 4
///    <c>AreaTransitionToggleableReverse</c> exits (including the door to Daresso's Arena) on
///    <c>a4q4-FinishedArenas</c>, spawning them asleep/unclickable. Rewriting those exits to standard awake
///    <c>AreaTransition</c> entities restores native click-to-enter behavior without GM rights or quest flag cheats.
/// 2) The Ascent (<c>1_4_7</c>): after pulling the Resonator lever (<c>PortalDeviceLever</c>), the
///    <c>Oriath Portal</c> (<c>PortalDeviceTransition</c> to <c>1_5_1</c>) was created asleep on area entry and
///    in-place <c>0x02bc</c> updates fail to make it appear until re-entering the zone. Watching for
///    <c>a5q1-UsedResonator</c> in <c>1_4_7</c> and performing a private <c>0x02bd</c> removal + fresh awake
///    <c>0x02bb</c> recreate spawns the clickable portal immediately for players in the area.
/// </summary>
public sealed class Act4SoftlockFixEngine : IDisposable
{
    public const string GrandArenaAreaId = "1_4_5_2";
    public const string AscentAreaId = "1_4_7";
    public const string SlavePensAreaId = "1_5_1";
    public const string GrandArenaDoorType = "Metadata/MiscellaneousObjects/AreaTransitionToggleableReverse";
    public const string AscentPortalType = "Metadata/Terrain/Act4/Area7/Objects/PortalDeviceTransition";
    public const string ResonatorFlag = "a5q1-UsedResonator";

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly List<IDisposable> _handles = [];
    OptionalAreaTick? _tick;
    int _disposed;

    sealed class AscentPlayerState
    {
        public InstanceState? Instance;
        public bool HadFlagOnEntry;
        public bool RecreatedPortal;
        public bool Busy;
    }

    readonly ConditionalWeakTable<Player, AscentPlayerState> _ascentStates = new();

    public Act4SoftlockFixEngine(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _log = log;
    }

    public void Register(string owner)
    {
        if (Volatile.Read(ref _disposed) != 0 || _tick != null) return;
        _handles.Add(AreaTransitionCatalog.RegisterLayoutTransitionHook(owner, OnLayoutTransitions));
        _handles.Add(GameEvents.PlayerEntered.Add(owner, OnPlayerEnteredAsync));
        _tick = new(owner, () => AscentPortalEnabled, BindAreaTick);
        _state.ConvenienceChanged += _tick.Sync;
        _tick.Sync();
    }

    bool GrandArenaEnabled => Volatile.Read(ref _disposed) == 0 && _state.Current.EffectiveConvenience.FixAct4GrandArena;
    bool AscentPortalEnabled => Volatile.Read(ref _disposed) == 0 && _state.Current.EffectiveConvenience.FixAct4AscentPortal;

    /// <summary>
    /// Pure helper for The Grand Arena (<c>1_4_5_2</c>): converts a gated
    /// <c>AreaTransitionToggleableReverse</c> transition into an awake, natively clickable plain
    /// <c>AreaTransition</c> while leaving all other areas and transition types untouched.
    /// </summary>
    public static bool TryRewriteGrandArenaTransition(
        string? areaId,
        AreaTransitionObject transition,
        bool enabled,
        out AreaTransitionObject updated)
    {
        updated = transition;
        if (!enabled || !string.Equals(areaId, GrandArenaAreaId, StringComparison.OrdinalIgnoreCase))
            return false;
        string effectiveType = transition.SourceType ?? transition.Type;
        if (!string.Equals(effectiveType, GrandArenaDoorType, StringComparison.OrdinalIgnoreCase))
            return false;

        updated = transition with
        {
            Type = AreaTransitionObject.MetadataPath,
            SourceType = AreaTransitionObject.MetadataPath,
            Components = null,
            TransitionState = null,
            StateMachine = null,
            InteractionState = 1,
            Wake = true,
        };
        return true;
    }

    /// <summary>
    /// Pure helper for The Ascent (<c>1_4_7</c>): checks whether the <c>Oriath Portal</c>
    /// (<c>PortalDeviceTransition</c>) should be freshly recreated live for a player in the instance.
    /// </summary>
    public static bool ShouldRecreateAscentPortal(
        string? areaId,
        bool enabled,
        bool hasUsedResonatorFlag,
        bool hadFlagOnEntry,
        bool alreadyRecreated) =>
        enabled
        && string.Equals(areaId, AscentAreaId, StringComparison.OrdinalIgnoreCase)
        && hasUsedResonatorFlag
        && !hadFlagOnEntry
        && !alreadyRecreated;

    /// <summary>
    /// Pure helper for The Ascent (<c>1_4_7</c>): upgrades <c>PortalDeviceTransition</c> to the exact
    /// awake, interactive state (<c>TransitionState = 2, InteractionState = 1, Wake = true</c>) used on
    /// clean area re-entry. Leaves all other areas and transition types untouched.
    /// </summary>
    public static bool TryBuildOpenAscentPortal(
        string? areaId,
        AreaTransitionObject transition,
        bool enabled,
        out AreaTransitionObject updated)
    {
        updated = transition;
        if (!enabled || !string.Equals(areaId, AscentAreaId, StringComparison.OrdinalIgnoreCase))
            return false;
        string effectiveType = transition.SourceType ?? transition.Type;
        if (!string.Equals(effectiveType, AscentPortalType, StringComparison.OrdinalIgnoreCase))
            return false;

        var components = AreaTransitionCatalog.ComponentsOf(transition.Type) ?? transition.Components;
        updated = transition with
        {
            Components = components,
            TransitionState = 2,
            InteractionState = 1,
            Wake = true,
        };
        return true;
    }

    bool OnLayoutTransitions(AreaTransitionCatalog.LayoutTransitionContext ctx)
    {
        if (!GrandArenaEnabled) return false;
        if (!string.Equals(ctx.AreaId, GrandArenaAreaId, StringComparison.OrdinalIgnoreCase))
            return false;

        int rewritten = 0;
        dynamic dctx = ctx;
        foreach (dynamic exit in dctx.Exits)
        {
            dynamic obj = exit.Object;
            string? objType = (string?)obj.Type;
            if (!string.Equals(objType, GrandArenaDoorType, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.Equals(Convert.ToString(exit.Kind), "Teleport", StringComparison.Ordinal))
                continue;
            if (exit.Target is null)
                continue;

            (int X, int Y) target = ((int)exit.Target.Item1, (int)exit.Target.Item2);
            float rawZ = (float)obj.Z;
            float? height = float.IsNaN(rawZ) ? null : rawZ;
            string? rawModel = (string?)obj.Model;
            string? model = string.IsNullOrEmpty(rawModel) ? null : rawModel;
            var openDoor = new AreaTransitionObject(
                (int)obj.X,
                (int)obj.Y,
                ctx.AreaHash,
                model,
                Rotation: (float)obj.Rotation,
                Height: height,
                Type: AreaTransitionObject.MetadataPath)
            {
                TeleportTo = target,
                Kind = 1,
                Label = AreaTransitionCatalog.LabelHash((string?)exit.Label),
                SourceType = AreaTransitionObject.MetadataPath,
                LayoutDisabled = false,
                TeleportNumber = (int)exit.Number,
                InteractionState = 1,
                Wake = true,
            };
            ctx.Placed.Add(openDoor);
            dctx.HandledExits.Add(exit);
            rewritten++;
        }

        if (rewritten > 0)
            ctx.Notes.Add($"balance-studio: Act 4 Grand Arena fix opened {rewritten} AreaTransitionToggleableReverse exit(s)");
        return false;
    }

    async Task OnPlayerEnteredAsync(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0 || player.Closed || player.LeavingArea) return;
        string areaId = player.Layout.Id;

        if (string.Equals(areaId, GrandArenaAreaId, StringComparison.OrdinalIgnoreCase))
        {
            if (!GrandArenaEnabled) return;
            await RepairGrandArenaTransitionsForPlayerAsync(player);
            return;
        }

        if (string.Equals(areaId, AscentAreaId, StringComparison.OrdinalIgnoreCase))
        {
            var st = _ascentStates.GetOrCreateValue(player);
            lock (st)
            {
                st.Instance = player.Instance;
                st.HadFlagOnEntry = Game.ClientHasQuestFlag(player, ResonatorFlag);
                st.RecreatedPortal = false;
                st.Busy = false;
            }
        }
    }

    Func<Player, double, Task>? BindAreaTick(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0) return null;
        if (!string.Equals(player.Layout.Id, AscentAreaId, StringComparison.OrdinalIgnoreCase))
            return null;
        return (p, _) => TickAscentAsync(p);
    }

    async Task TickAscentAsync(Player player)
    {
        if (!AscentPortalEnabled || player.Closed || player.LeavingArea || !player.Connection.PlayerSent)
            return;
        if (!string.Equals(player.Layout.Id, AscentAreaId, StringComparison.OrdinalIgnoreCase))
            return;

        var st = _ascentStates.GetOrCreateValue(player);
        bool hasFlag = Game.ClientHasQuestFlag(player, ResonatorFlag);
        bool shouldRun;
        lock (st)
        {
            if (!ReferenceEquals(st.Instance, player.Instance))
            {
                st.Instance = player.Instance;
                st.HadFlagOnEntry = false;
                st.RecreatedPortal = false;
                st.Busy = false;
            }
            shouldRun = !st.Busy && ShouldRecreateAscentPortal(
                player.Layout.Id,
                enabled: true,
                hasUsedResonatorFlag: hasFlag,
                hadFlagOnEntry: st.HadFlagOnEntry,
                alreadyRecreated: st.RecreatedPortal);
            if (shouldRun) st.Busy = true;
        }
        if (!shouldRun) return;

        bool recreatedAny = false;
        try
        {
            recreatedAny = await RecreateAscentPortalForPlayerAsync(player);
        }
        finally
        {
            lock (st)
            {
                st.Busy = false;
                if (recreatedAny) st.RecreatedPortal = true;
            }
        }
    }

    async Task RepairGrandArenaTransitionsForPlayerAsync(Player player)
    {
        var entries = player.Layout.AreaTransitions.ToArray();
        int repaired = 0;
        foreach (var (id, transition) in entries)
        {
            if (!TryRewriteGrandArenaTransition(player.Layout.Id, transition, enabled: true, out var updated))
                continue;
            player.ReplaceAreaTransition(id, updated);
            repaired++;
            if (player.Connection.PlayerSent && !player.Closed && !player.LeavingArea)
            {
                await RecreateTransitionPrivatelyAsync(
                    player,
                    id,
                    updated,
                    $"balance-studio: Act 4 Grand Arena door 0x{id:x} opened");
            }
        }
        if (repaired > 0)
            _log($"Act 4 Grand Arena fix: opened {repaired} transition(s) in {GrandArenaAreaId}");
    }

    async Task<bool> RecreateAscentPortalForPlayerAsync(Player player)
    {
        var entries = player.Layout.AreaTransitions.ToArray();
        bool any = false;
        foreach (var (id, transition) in entries)
        {
            if (!TryBuildOpenAscentPortal(player.Layout.Id, transition, enabled: true, out var openPortal))
                continue;
            player.ReplaceAreaTransition(id, openPortal);
            bool sent = await RecreateTransitionPrivatelyAsync(
                player,
                id,
                openPortal,
                $"balance-studio: Act 4 Ascent Oriath Portal 0x{id:x} live respawn");
            if (sent) any = true;
        }
        if (any)
            _log($"Act 4 Ascent fix: live-respawned Oriath Portal in {AscentAreaId} for {player.Character.Name}");
        return any;
    }

    static async Task<bool> RecreateTransitionPrivatelyAsync(
        Player player,
        uint id,
        AreaTransitionObject transition,
        string reason)
    {
        if (player.Closed || player.LeavingArea || !player.Connection.PlayerSent)
            return false;

        var previousView = Program.ViewOf.Value;
        Program.ViewOf.Value = player;
        try
        {
            await Game.TrySendWorldRemoval(player, id, $"0x02bd remove transition 0x{id:x} ({reason})");
            bool created = await Game.SendWorldCreate(
                player,
                id,
                () => InstanceEntities.CreateObject(
                    id,
                    InstanceEntities.ObjectTypeHash(transition.Type),
                    global::VaalSideAreas.TransitionBlob(player, transition)),
                $"0x02bb create transition 0x{id:x} ({reason})",
                wake: true,
                awaitBirth: false);
            if (created)
            {
                lock (player.Connection.ShownTransitions)
                    player.Connection.ShownTransitions.Add(id);
            }
            return created;
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
        {
            return false;
        }
        finally
        {
            Program.ViewOf.Value = previousView;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        if (_tick != null)
        {
            _state.ConvenienceChanged -= _tick.Sync;
            _tick.Dispose();
        }
        for (int i = _handles.Count - 1; i >= 0; i--)
        {
            try { _handles[i].Dispose(); } catch { }
        }
        _handles.Clear();
    }
}
