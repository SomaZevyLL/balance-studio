using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal sealed class ThirdRingSlotEngine(BalanceStudioState state, Action<string> log) : IDisposable
{
    internal const string Marker = "balance-studio:ring3";
    const byte Ring = PlayerInventories.Ring3;
    readonly object _gate = new();
    IDisposable? _stats, _entered, _command;
    string _owner = "";
    volatile bool _disposed;

    internal void Register(string owner)
    {
        lock (_gate)
        {
            if (_disposed || _entered is not null) return;
            _owner = owner;
            _entered = GameEvents.PlayerEntered.Add(owner, OnEntered);
            _command = GameEvents.Command(owner, "bs_unequip_ring3", "/bs_unequip_ring3", (p, _) => Rescue(p, manual: true));
            state.ConvenienceChanged += Sync;
            Sync();
        }
    }

    internal static void Grant(StatSheet sheet) => sheet.Add(Stat.EnableRingSlot3, 1);

    void Sync()
    {
        lock (_gate)
        {
            if (_disposed) return;
            bool enabled = state.Current.EffectiveConvenience.UnlockThirdRingSlot;
            if (enabled == (_stats is not null)) return;
            if (enabled) _stats = GameEvents.Stats.Add(_owner, Grant);
            else Interlocked.Exchange(ref _stats, null)?.Dispose();
            PlayerRuleRefresh.Online(Refresh, log);
        }
    }

    async Task Refresh(Player player)
    {
        if (_disposed || !GameEvents.PlayerEntered.For(player).Contains(OnEntered)) return;
        var cfg = state.Current.EffectiveConvenience;
        // Enabling and disabling within a single frame can precede the first durable marker.
        if (!cfg.UnlockThirdRingSlot && cfg.AutoRescueRing3OnDisable) await Rescue(player, manual: false);
        else await OnEntered(player);
        if (!_disposed && !player.Closed && !player.LeavingArea)
            await PlayerRuleRefresh.Stats(player);
    }

    internal Task OnEntered(Player player)
    {
        if (_disposed || !Saves.IsOpen || player.Closed || player.LeavingArea) return Task.CompletedTask;
        var cfg = state.Current.EffectiveConvenience;
        if (cfg.UnlockThirdRingSlot)
        {
            // The durable marker lets an offline character recover on the next login.
            var data = Program.WorldOf(player).CharacterData;
            if (data.Get(Marker) != "1") data.Change(Marker, _ => "1");
            return Task.CompletedTask;
        }
        // Do not relocate someone else's equipment on first install. A manual rescue is always available.
        if (!cfg.AutoRescueRing3OnDisable || string.IsNullOrEmpty(player.Character.Name)
            || CharacterSaves.ModuleData(player.Character.Name, Marker) != "1") return Task.CompletedTask;
        return Rescue(player, manual: false);
    }

    internal sealed record Move(uint Removed, byte? Row, int Tab, InventoryItem Placed);

    // Nothing is removed until a legal destination has been found. Recheck item identity under the save lock.
    internal static Move? TryMove(PlayerInventories items, AccountStash stash, InventoryItem ring, bool expanded)
    {
        if (Game.ShapeOf(ring.Item) is not { } shape) return null;
        return Saves.Atomically<Move?>(() =>
        {
            byte row = PlayerInventories.MainInventory;
            var cell = items.FreeCell(row, shape.Width, shape.Height, Game.ShapeOf);
            if (cell is null && expanded)
            {
                row = PlayerInventories.ExpandedInventory;
                cell = items.FreeCell(row, shape.Width, shape.Height, Game.ShapeOf);
            }
            int tab = -1;
            if (cell is null && PersonalStashRouter.IsPersonalStash(stash))
            {
                for (int i = 0; i < stash.Count; i++)
                {
                    if (!PersonalStashRouter.IsEligibleOrdinaryTab(stash, i)) continue;
                    cell = stash.FreeCell(i, shape.Width, shape.Height, Game.ShapeOf);
                    if (cell is not null) { tab = i; break; }
                }
            }
            if (cell is not { } at || items.RemoveMatching(Ring, ring.Id, x => ReferenceEquals(x, ring)) is not { } removed)
                return null;
            if (tab < 0)
                return new Move(removed.Id, row, -1, items.Put(row, removed with { X = at.X, Y = at.Y }));
            var placed = stash.Place(tab, at.X, at.Y, removed, Game.ShapeOf, out _);
            if (placed is not { Displaced: null } result)
                throw new InvalidOperationException("Ring destination changed during rescue.");
            return new Move(removed.Id, null, tab, result.Placed);
        });
    }

    static bool Ready(Player player) => Saves.IsOpen && !player.Closed && !player.LeavingArea
        && player.PendingTransfer is null && player.PlayerLife > 0 && !Game.HardcoreProgressBlocked(player);

    async Task Rescue(Player player, bool manual)
    {
        if (_disposed || player.Closed) return;
        var who = Program.PlayerOf(player);
        string L(string ru, string en) => InGameText.L(InGameText.IsRu, ru, en);
        if (!Ready(player) || string.IsNullOrWhiteSpace(player.Character.Name))
        {
            if (manual) await who.Tell(L("Снять кольцо можно живым персонажем вне перехода.",
                "You can remove the ring while alive and outside an area transfer."));
            return;
        }
        var items = Game.ItemsOf(player);
        var ring = items.Items(Ring).FirstOrDefault();
        if (ring is null)
        {
            if (manual) await who.Tell(L("Третий слот кольца пуст.", "The third ring slot is empty."));
            else if (!state.Current.EffectiveConvenience.UnlockThirdRingSlot
                && CharacterSaves.ModuleData(player.Character.Name, Marker) == "1")
                Program.WorldOf(player).CharacterData.Remove(Marker);
            return;
        }
        if (!manual && (state.Current.EffectiveConvenience.UnlockThirdRingSlot
            || Game.Ring3Enabled(player, items.EquipmentSnapshot()))) return;

        var stash = Game.PersonalStashOf(player);
        Move? move;
        try { move = TryMove(items, stash, ring, Game.ExpandedInventoryGranted(player)); }
        catch (Exception ex)
        {
            log($"[ring3] rolled back: {ex.Message}");
            move = null;
        }
        if (move is null)
        {
            await who.Tell(L("Кольцо осталось в третьем слоте. Освободите место и введите /bs_unequip_ring3.",
                "The ring is still in slot three. Free some space and use /bs_unequip_ring3."));
            return;
        }

        Game.InvalidatePlayerStatSources(player);
        if (player.Connection.PlayerSent && !player.Closed && !player.LeavingArea)
        {
            await Program.Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(Ring),
                items.NextRevision(Ring), [move.Removed], []), "0x00bf ring3 removed");
            if (move.Row is byte row)
                await Program.Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(row),
                    items.NextRevision(row), [], [move.Placed]), "0x00bf ring3 returned");
            else await Game.SendTabChange(player, stash, move.Tab, [], [move.Placed], "0x00bf ring3 returned to stash");
            await Game.SendEquipment(player, items);
        }
        await GameEvents.RunInventoryChanged(player, Ring);
        if (move.Row is byte dest) await GameEvents.RunInventoryChanged(player, dest);
        if (!state.Current.EffectiveConvenience.UnlockThirdRingSlot)
            Program.WorldOf(player).CharacterData.Remove(Marker);
        if (!player.Closed)
            await who.Tell(move.Row switch
            {
                PlayerInventories.MainInventory => L("Кольцо перенесено в инвентарь.", "The ring was returned to your inventory."),
                PlayerInventories.ExpandedInventory => L("Кольцо перенесено в рюкзак.", "The ring was returned to your backpack."),
                _ => L($"Кольцо перенесено в личный тайник, вкладка {move.Tab + 1}.", $"The ring was moved to personal stash tab {move.Tab + 1}.")
            });
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            state.ConvenienceChanged -= Sync;
            _command?.Dispose();
            _entered?.Dispose();
            if (Interlocked.Exchange(ref _stats, null) is { } stats)
            {
                stats.Dispose();
                PlayerRuleRefresh.Online(static p => PlayerRuleRefresh.Stats(p), log);
            }
        }
    }
}
