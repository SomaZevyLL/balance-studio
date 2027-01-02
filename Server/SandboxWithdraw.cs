using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using Inv = PlayerInventories;

namespace BalanceStudio;

internal sealed class SandboxWithdraw : IDisposable
{
    readonly BalanceStudioState state;
    readonly AccessControl access;
    readonly List<IDisposable> hooks = [];
    int stopped;

    internal SandboxWithdraw(BalanceStudioState state, AccessControl access, string owner)
    {
        this.state = state;
        this.access = access;
        try
        {
            foreach (ushort op in new ushort[] {
                InstanceItems.PickUpItemId, InstanceItems.SplitStackId, InstanceStash.TakeFromTabId,
                InstanceStash.SubTabClickId, InstanceStash.TakeBlightOilId, InstanceHarvest.MoveItemId })
                hooks.Add(GameEvents.Packet(op).Add(owner, (player, bytes) => Dispatch(op, player, bytes)));
        }
        catch { Dispose(); throw; }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref stopped, 1) != 0) return;
        foreach (var hook in hooks) hook.Dispose();
    }

    // 0x2b addresses a cell and can also place the held item. 0xf5 can feed an anoint
    // slot. Harvest has module priority over 0xf9 and can move a stash item to its station.
    // Leave all three entirely to their native handlers, including their fallbacks.
    internal static bool CanCopy(ushort opcode) =>
        opcode is InstanceItems.PickUpItemId or InstanceItems.SplitStackId or InstanceStash.TakeFromTabId;

    internal Task<bool> Dispatch(ushort opcode, Player player, byte[] bytes)
    {
        var cfg = state.Current.EffectiveSandbox;
        if (!cfg.Enabled || Volatile.Read(ref stopped) != 0 || !CanCopy(opcode)
            || !DepositEngine.Open(player) || SandboxConfig.WithdrawConflict)
            return Task.FromResult(false);
        return Withdraw(cfg, player, opcode, bytes);
    }

    internal readonly record struct Request(int Tab, uint Id, byte Row, ushort? Amount = null, InstanceItems.PickUpItem? Pick = null);

    internal static Request? Decode(ushort opcode, byte[] bytes)
    {
        if (bytes.Length < 2 || BinaryPrimitives.ReadUInt16BigEndian(bytes) != opcode) return null;
        static int? Tab(uint id) => id is >= AccountStash.FirstInventoryId and < AccountStash.GuildFirstInventoryId
            ? (int)(id - AccountStash.FirstInventoryId) : null;
        switch (opcode)
        {
            case InstanceItems.PickUpItemId when bytes.Length == 13:
                var pick = InstanceItems.ReadPickUpItem(bytes);
                return Tab(pick.InventoryId) is int from ? new(from, pick.ItemId, Inv.Cursor, Pick: pick) : null;
            case InstanceItems.SplitStackId when bytes.Length == InstanceItems.SplitStackLength:
                var split = InstanceItems.ReadSplitStack(bytes);
                return split.Amount is > 0 and <= ushort.MaxValue && Tab(split.InventoryId) is int tab
                    ? new(tab, split.ItemId, Inv.Cursor, (ushort)split.Amount) : null;
            case InstanceStash.TakeFromTabId when bytes.Length == InstanceStash.TakeFromTabLength:
                var take = InstanceStash.ReadTakeFromTab(bytes);
                return take.Kind == InstanceStash.Personal && take.Bulk == 0
                    ? new(take.Tab, take.ItemId, Inv.MainInventory) : null;
            default: return null;
        }
    }

    // Ordinary, premium and quad grids only. No hidden child, folder, special storage
    // or crafting slot can be reached by using a generic inventory packet instead.
    static bool Grid(byte type, string name, ushort parent) => type is 0 or 1 or 7 && parent == ushort.MaxValue
        && !name.Contains("~price", StringComparison.OrdinalIgnoreCase)
        && !name.Contains("~b/o", StringComparison.OrdinalIgnoreCase)
        && !name.Contains("~exact", StringComparison.OrdinalIgnoreCase);

    internal static bool AllowedTab(AccountStash.SavedTab tab) =>
        !tab.Public && !tab.Hidden && tab.UniqueCategory == 0 && Grid(tab.Type, tab.Name, tab.Parent);

    static bool AllowedTab(AccountStash stash, int tab)
    {
        if (!PersonalStashRouter.IsEligibleOrdinaryTab(stash, tab)) return false;
        var record = stash.Records(null)[tab];
        return record.Inventory == AccountStash.InventoryId(tab) && Grid(record.Type, record.Name, record.Parent);
    }

    internal static bool AllowedItem(Item item, Func<Item, bool> ordinary) =>
        item.StackSize > 0 && !item.Stolen && !item.MercenaryLocked && item.Reservation == null
        && !item.Foreseeing && item.HeaderFlags == 0 && !SymbioticPairs.Tagged(item) && !ItemDropPipeline.Reserved(item)
        && item.Note == null && item.Price.Count == 0 && !item.ExplicitEmptyPrice
        && item.OriginalItem == null && item.SkinTransferSource == null && item.MercenaryContract == null
        && item.CapturedVariety == 0 && item.HeistBlueprint == null
        && item.ContentData?.ContainsKey(Item.HeistObjectiveContentKey) != true
        && item.ContentData?.ContainsKey(Item.HeistContractContentKey) != true
        && !item.Components.Any(c => c is "Quest" or "ItemisedCorpse" or "Contraband" or "HoldsItems")
        && ordinary(item) && item.Sockets.All(s => s.Gem == null || AllowedItem(s.Gem, ordinary));

    // Game.IsItemisedCorpseBody tests a monster variety after placement. For the
    // actual inventory item, Game.TryUseItemisedCorpse keys on ItemisedCorpse.BaseItem.
    static readonly ConditionalWeakTable<ClientTable, HashSet<int>> corpseBases = new();

    internal static bool Ordinary(ItemCatalog catalog, Item item)
    {
        if (!catalog.Stash.Loaded || catalog.ByHash(item.TypeHash) is not { Supported: true, Quest: null, QuestContract: null } type
            || ItemDrops.IsRetired(type.Id) || catalog.Stash.IsQuestItem(item.TypeHash)) return false;
        if (ClientTables.StockTableOrNull("ItemisedCorpse") is not { Count: > 0 } table
            || !ReferenceEquals(table, ClientTables.TableOrNull("ItemisedCorpse"))) return false;
        var blocked = corpseBases.GetValue(table, static t => t.Select(r => r.Int("BaseItem")).ToHashSet());
        return blocked.Count == table.Count && !blocked.Contains(type.Row);
    }

    internal static Item CleanClone(Item source)
    {
        if ((source.HeaderFlags & Item.TradeLockedHeaderFlag) != 0)
            throw new InvalidOperationException("trade_locked");
        var data = source.ContentData;
        if (data?.ContainsKey(SymbioticRegistry.ItemKey) == true)
        {
            var clean = new Dictionary<string, string>(data, StringComparer.Ordinal);
            clean.Remove(SymbioticRegistry.ItemKey);
            data = clean.Count == 0 ? null : clean;
        }
        return source with
        {
            SkillBarGemId = null, ContentData = data,
            OriginalItem = source.OriginalItem == null ? null : CleanClone(source.OriginalItem),
            SkinTransferSource = source.SkinTransferSource == null ? null : CleanClone(source.SkinTransferSource),
            Sockets = [.. source.Sockets.Select(s => s.Gem == null ? s : s with { Gem = CleanClone(s.Gem) })]
        };
    }

    // No packet carries a reliable request nonce. A personal stash ID can therefore
    // mint at most once, across opcodes, tabs, characters and reloads. Stash undo
    // restores tab contents but keeps current ModuleData. Claim and grant commit together.
    internal static InventoryItem? Commit(AccountStash stash, Inv inventory, int tab, InventoryItem snapshot,
        byte row, ushort amount, Func<bool> admit, Func<Item, bool> ordinary, Func<Item, Inv.Shape?> shapeOf) =>
        Saves.Atomically<InventoryItem?>(() =>
        {
            if (!admit() || !AllowedTab(stash, tab) || row is not (Inv.Cursor or Inv.MainInventory)
                || snapshot.Id is < AccountStash.FirstItemId or >= AccountStash.GuildFirstItemId
                || !ReferenceEquals(stash.Inventory(tab).Items.SingleOrDefault(i => i.Id == snapshot.Id), snapshot)
                || !AllowedItem(snapshot.Item, ordinary) || shapeOf(snapshot.Item) is not { Width: > 0, Height: > 0 } shape
                || amount == 0 || amount > snapshot.Item.StackSize || amount > Inv.EffectiveMaxStack(snapshot.Item, shape)
                || (shape.FullStack != null && amount >= shape.MaxStack))
                throw new InvalidOperationException("sandbox_source_changed");

            if (inventory.Items(Inv.Cursor).Count != 0 || inventory.Offered().Count != 0) return null;
            (byte X, byte Y) cell = (0, 0);
            if (row == Inv.MainInventory)
            {
                if (inventory.Items(row).Any(i => shapeOf(i.Item) == null)
                    || inventory.FreeCell(row, shape.Width, shape.Height, shapeOf) is not { } free) return null;
                cell = free;
            }
            if (!stash.ChangeModuleData($"balance-studio.withdraw.v1.{snapshot.Id:x8}", old => old == null ? "1" : null))
                return null;
            var added = inventory.Add(row, cell.X, cell.Y, CleanClone(snapshot.Item) with { StackSize = amount });
            if (added.Id is 0 or >= AccountStash.FirstItemId) throw new InvalidOperationException("sandbox_item_id");
            return added;
        });

    async Task<bool> Withdraw(SandboxConfig cfg, Player p, ushort opcode, byte[] bytes)
    {
        if (Decode(opcode, bytes) is not { } req || !cfg.TabIds.Contains(req.Tab)
            || !SandboxGuard.Allows(cfg, access, p)) return false;
        var stash = Game.PersonalStashOf(p);
        if (!AllowedTab(stash, req.Tab)) return false;
        var inventory = Game.ItemsOf(p);
        var catalog = Game.ItemsFor(p);
        bool Admit() => Volatile.Read(ref stopped) == 0 && state.Current.EffectiveSandbox == cfg
            && cfg.Enabled && cfg.AdminOnly && !SandboxConfig.WithdrawConflict && cfg.TabIds.Contains(req.Tab)
            && SandboxGuard.Allows(cfg, access, p) && DepositEngine.Open(p)
            && !p.Closed && !p.LeavingArea && p.PlayerLife > 0 && p.Connection.PlayerSent
            && p.ModuleWindow == null && !p.BenchOpen && p.Shop == null && !StashRouteExplainer.Busy(p, inventory)
            && !GameEvents.HoldsItems(p, req.Row) && !GameEvents.HoldsItems(p, InstanceStash.TabRow)
            && ReferenceEquals(stash, Game.PersonalStashOf(p)) && ReferenceEquals(inventory, Game.ItemsOf(p))
            && ReferenceEquals(catalog, Game.ItemsFor(p));

        // Once this handler owns a sandbox request, even a send failure must return
        // true. Letting an exception escape AnyPacket would run the native withdrawal.
        const string command = "sandbox.withdraw";
        bool committed = false;
        try
        {
            var snapshot = stash.Inventory(req.Tab).Items.SingleOrDefault(i => i.Id == req.Id);
            bool OrdinaryItem(Item item) => Ordinary(catalog, item);
            if (snapshot == null || !Admit() || !AllowedItem(snapshot.Item, OrdinaryItem)
                || (req.Amount != null && !snapshot.Item.Components.Contains("Stack"))
                || (req.Pick != null && await GameEvents.AnyInventoryPick(p, req.Pick)))
            {
                access.RecordLog(p, command, "blocked", "sandbox_guard");
                return true;
            }
            if (!StashCommandsEngine.OutsideTransaction()) throw new InvalidOperationException("nested");
            var added = Commit(stash, inventory, req.Tab, snapshot, req.Row, req.Amount ?? snapshot.Item.StackSize,
                Admit, OrdinaryItem, Game.ShapeOf);
            if (added == null)
            {
                access.RecordLog(p, command, "blocked", "repeat_or_no_room");
                return true;
            }
            committed = true;
            access.RecordLog(p, command, "admin", $"0x{opcode:x4} tab={req.Tab} source={req.Id} copy={added.Id}");
            try
            {
                if (!p.Closed && !p.LeavingArea && p.Connection.PlayerSent)
                    await Program.Send(p, InstanceItems.InventoryChange(Inv.InventoryId(req.Row),
                        inventory.NextRevision(req.Row), [], [added]), "sandbox withdrawal");
            }
            finally
            {
                await GameEvents.RunInventoryChanged(p, req.Row);
            }
        }
        catch (Exception ex)
        {
            access.RecordLog(p, command, committed ? "error" : "blocked",
                (committed ? "sync_" : "refused_") + ex.GetType().Name);
        }
        return true;
    }
}
