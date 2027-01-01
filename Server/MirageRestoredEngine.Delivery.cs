using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class MirageRestoredEngine
{
    const string DeliveryPrefix = "balance-studio.mirage.pending.";
    sealed record Delivery(string Owner, string Kind, CharacterSaves.SavedItem Item);
    sealed class PendingDeliveries { public int Busy; }
    readonly ConditionalWeakTable<Player, PendingDeliveries> _pendingDelivery = new();
    IDisposable? _deliverySub;

    // The short-lived lease is separate from both the durable reservation and the
    // completed flag. No locks are held across awaits, including NPC callbacks.
    sealed class GiftLease(InstanceState instance, string lease) : IDisposable
    {
        public void Dispose() => instance.ClearState(lease);
    }

    static GiftLease? TryLease(InstanceState instance, string key)
    {
        string lease = key + ".busy";
        return instance.SetState(lease) ? new(instance, lease) : null;
    }

    static void ConfirmGift(InstanceState instance, MirageRunState run, string key)
    {
        instance.SetState(key);
        instance.ContentState.TryRemove(key + ".pending", out _);
        lock (run.Gate)
        {
            if (key == ContentKeyRealmSeer) run.SeerClaimed = true;
            else
            {
                run.ReflectingMistSpent = true;
                instance.ContentState.TryRemove(ContentKeyRealmMistPair, out _);
            }
            SaveRun(run);
        }
    }

    async Task<SeerClaimOutcome> DropOrReserveAsync(Player player, InstanceState instance, MirageRunState run,
        string key, Item item, string label)
    {
        var at = player.Walk.Position(Game.AreaTime(player));
        var spot = FindNearbyWalkable(player.Layout, at.X, at.Y, 0, 0);
        var ground = new WorldItemObject(spot.X, spot.Y, item);
        var inventory = Game.ItemsOf(player);
        long revision = inventory.Changes;
        uint id = instance.Ground.Add(ground, player, shared: false);
        if (id != 0)
        {
            ConfirmGift(instance, run, key);
            await Game.SendGroundItem(player, id, ground, label, justDropped: true);
            return SeerClaimOutcome.DroppedAtFeet;
        }

        // A claiming hook can transfer the actual item. A veto returning 0
        // without a receipt must never consume the choice.
        if (revision != inventory.Changes && new[] { PlayerInventories.MainInventory, PlayerInventories.ExpandedInventory }
            .Any(row => inventory.Items(row).Any(i => ReferenceEquals(i.Item, ground.Item))))
        {
            ConfirmGift(instance, run, key);
            return SeerClaimOutcome.ClaimedToInventory;
        }

        string ticket = DeliveryPrefix + Guid.NewGuid().ToString("N");
        var delivery = new Delivery(CharacterKeyOf(player), key, CharacterSaves.ToSaved(item, Game.ItemsFor(player).Mods));
        string pending = JsonSerializer.Serialize(delivery, SpecialJson);
        if (!Program.WorldOf(player).CharacterData.Change(ticket, current => current is null ? pending : null))
            throw new InvalidOperationException("Cannot reserve Mirage reward");
        instance.ContentState[key + ".pending"] = ticket;
        _pendingDelivery.GetOrCreateValue(player);
        await TellAsync(player, InGameText.L(
            "Награда Миража сохранена за персонажем. Освободите место в инвентаре для повторной выдачи.",
            "Mirage reward reserved for this character. Free inventory space to collect it."));
        return SeerClaimOutcome.Pending;
    }

    Task OnDeliveryInventoryChanged(Player player, byte row) =>
        _disposed == 0 && _state.Current.EffectiveMirageRestored.Enabled
        && row is PlayerInventories.MainInventory or PlayerInventories.ExpandedInventory
        && _pendingDelivery.TryGetValue(player, out _)
            ? RetryDeliveriesAsync(player) : Task.CompletedTask;

    // Removal of this exact ticket and placement share a save transaction.
    // Retries only go to inventory, never back into a vetoing ground hook.
    internal async Task RetryDeliveriesAsync(Player player)
    {
        if (_disposed != 0 || player.Closed || player.LeavingArea || !Saves.IsOpen
            || Program.GameLogicOrNull is null || !GameEvents.AllowsLoot(player)) return;
        var pending = _pendingDelivery.GetOrCreateValue(player);
        if (Interlocked.Exchange(ref pending.Busy, 1) != 0) return;
        try
        {
            var data = Program.WorldOf(player).CharacterData;
            var keys = data.Keys(DeliveryPrefix);
            if (keys.Count == 0) { _pendingDelivery.Remove(player); return; }
            foreach (string ticket in keys)
            {
                if (_disposed != 0 || player.Closed || player.LeavingArea || !GameEvents.AllowsLoot(player)) break;
                string? text = data.Get(ticket);
                if (text is null) continue;
                var d = JsonSerializer.Deserialize<Delivery>(text, SpecialJson);
                if (d is null || d.Owner != CharacterKeyOf(player) || d.Kind is not (ContentKeyRealmSeer or ContentKeyRealmMist)) continue;
                var item = CharacterSaves.FromSaved(d.Item, Game.ItemsFor(player));
                if (Game.ShapeOf(item) is not { } shape) continue;
                var items = Game.ItemsOf(player);
                byte row = PlayerInventories.MainInventory;
                var cell = items.FreeCell(row, shape.Width, shape.Height, Game.ShapeOf);
                if (cell is null && Game.ExpandedInventoryGranted(player))
                {
                    row = PlayerInventories.ExpandedInventory;
                    cell = items.FreeCell(row, shape.Width, shape.Height, Game.ShapeOf);
                }
                if (cell is not { } at) continue;
                var placed = Saves.Atomically(() =>
                {
                    if (data.Get(ticket) != text || !data.Remove(ticket)) return null;
                    return items.Add(row, at.X, at.Y, item);
                });
                if (placed is null) continue;
                if (player.Instance is { } instance && instance.ContentState.GetValueOrDefault(d.Kind + ".pending") == ticket
                    && TryBindSavedRun(instance, out var run))
                    ConfirmGift(instance, run, d.Kind);
                await SendPacketAsync(player,
                    InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), items.NextRevision(row), [], [placed]),
                    "0x00bf reserved Mirage reward");
                await GameEvents.RunInventoryChanged(player, row);
                await TellAsync(player, InGameText.L("Награда Миража выдана.", "Mirage reward delivered."));
            }
            if (data.Keys(DeliveryPrefix).Count == 0) _pendingDelivery.Remove(player);
        }
        catch (Exception ex) { _log($"[mirage] reserved reward delivery failed: {ex.Message}"); }
        finally { Volatile.Write(ref pending.Busy, 0); }
    }
}
