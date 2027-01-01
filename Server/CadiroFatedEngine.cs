using System.Runtime.CompilerServices;
using GameServer.Core.Chat;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public enum CadiroOfferCategory
{
    FatedUnique,
    RegularUnique,
    Currency,
}

public sealed class CadiroOffer
{
    public CadiroOffer(
        int index,
        CadiroOfferCategory category,
        string uniqueKey,
        string displayName,
        string? tier,
        long goldPrice,
        Item item)
    {
        Index = index;
        Category = category;
        UniqueKey = uniqueKey;
        DisplayName = displayName;
        Tier = tier;
        GoldPrice = goldPrice;
        Item = item;
    }

    public int Index { get; }
    public CadiroOfferCategory Category { get; }
    public string UniqueKey { get; }
    public string DisplayName { get; }
    public string? Tier { get; }
    public long GoldPrice { get; }
    public Item Item { get; }
    public bool Purchased { get; internal set; }
}

public enum CadiroPurchaseStatus
{
    Success,
    AlreadyPurchased,
    InvalidOffer,
    InsufficientGold,
    InventoryFull,
    TransactionFailed,
}

public sealed record CadiroPurchaseResult(
    CadiroPurchaseStatus Status,
    CadiroOffer? Offer = null,
    long GoldSpent = 0,
    long MissingGold = 0,
    uint RemainingGold = 0,
    IReadOnlyList<InventoryItem>? AddedItems = null);

/// <summary>
/// Server-side engine for Cadiro Perandus map encounters (regular 3.29 Gold only)
/// and retired Fated Uniques (exclusively through Cadiro's offer pool).
/// Strictly zero-allocation on disabled hot paths.
/// </summary>
public sealed class CadiroFatedEngine : IDisposable
{
    const uint CadiroTabId = NpcShops.FirstTabId + 0x3A;
    const int ChestInteractReach = 4;

    static readonly Task<bool> FalseTask = Task.FromResult(false);

    static readonly string[] ExcludedAreaTokens =
    [
        "town",
        "hideout",
        "labyrinth",
        "lab_",
        "shaper",
        "elder",
        "sirus",
        "maven",
        "exarch",
        "eater",
        "cleansingfire",
        "tangle",
        "cortex",
        "synthesis",
        "atziri",
        "izaro",
        "sanctum",
        "delve",
        "heist",
        "simulacrum",
        "affliction",
        "betrayal",
        "classictreasury",
        "mapatlasencounter_perandus",
        "pinnacle",
        "uber",
        "bossarena",
        "crucible",
        "menagerie",
        "epilogue",
        "aspiration",
        "tutorial",
    ];

    internal sealed class CadiroGoldChest
    {
        public uint ObjectId;
        public string ChestType = "";
        public int X;
        public int Y;
        public bool Opened;
    }

    internal sealed class PlayerWindow
    {
        public uint NpcId;
        public uint Revision;
        public readonly Dictionary<uint, int> ShopItemToOfferIndex = [];
    }

    public sealed class CadiroInstanceState
    {
        public readonly object Gate = new();
        public CadiroInstanceState() { }

        // Stock is shared under the same lock. NPC ids, windows and chest ids
        // remain local to the instance where those objects were actually spawned.
        internal CadiroInstanceState(CadiroInstanceState source)
        {
            Gate = source.Gate;
            lock (Gate)
            {
                Offers = source.Offers;
                CadiroX = source.CadiroX;
                CadiroY = source.CadiroY;
                AreaLevel = source.AreaLevel;
                Spawned = true;
            }
        }
        public int CadiroX;
        public int CadiroY;
        public byte AreaLevel;
        public List<CadiroOffer> Offers = [];
        internal readonly Dictionary<uint, CadiroGoldChest> ChestsById = [];
        internal sealed record Npc(uint Id);
        internal readonly ConditionalWeakTable<Player, Npc> NpcIdByPlayer = new();
        internal readonly Dictionary<Player, PlayerWindow> OpenWindows = [];
        public bool Spawned;
    }

    readonly BalanceStudioState _state;
    readonly CadiroFatedCatalogBridge _catalog;
    readonly Action<string> _log;
    readonly ConditionalWeakTable<InstanceState, CadiroInstanceState> _instances = new();

    IDisposable? _areaPopulatedSub;
    IDisposable? _playerEnteredSub;
    IDisposable? _npcTalkSub;
    IDisposable? _npcClosingSub;
    IDisposable? _playerLeavingSub;
    IDisposable? _playerDiedSub;
    IDisposable? _buyPacketSub;
    IDisposable? _ctrlBuyPacketSub;
    IDisposable? _objectUseSub;
    int _disposed;

    public CadiroFatedEngine(BalanceStudioState state, CadiroFatedCatalogBridge catalog, Action<string> log)
    {
        _state = state;
        _catalog = catalog;
        _log = log;
    }

    public CadiroFatedCatalogBridge Catalog => _catalog;

    public void Register(string ownerId)
    {
        if (_disposed != 0) return;
        string id = string.IsNullOrWhiteSpace(ownerId) ? "balance-studio-cadiro" : ownerId;
        _areaPopulatedSub ??= GameEvents.AreaPopulated.Add(id, OnAreaPopulated);
        _playerEnteredSub ??= GameEvents.PlayerEntered.Add(id, OnPlayerEntered);
        _npcTalkSub ??= GameEvents.NpcTalk.Add(id, OnNpcTalk);
        _npcClosingSub ??= GameEvents.NpcDialogueClosing.Add(id, OnDialogueClosing);
        _playerLeavingSub ??= GameEvents.PlayerLeaving.Add(id, (p, _) => OnLeaving(p));
        _playerDiedSub ??= GameEvents.PlayerDied.Add(id, (p, _) => OnDialogueClosing(p));
        _buyPacketSub ??= GameEvents.Packet(InstanceNpcs.BuyId).Add(id, OnBuyPacket);
        _ctrlBuyPacketSub ??= GameEvents.Packet(InstanceNpcs.CtrlBuyId).Add(id, OnCtrlBuyPacket);
        _objectUseSub ??= GameEvents.ObjectUse.Add(id, OnObjectUse);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _areaPopulatedSub?.Dispose(); _areaPopulatedSub = null;
        _playerEnteredSub?.Dispose(); _playerEnteredSub = null;
        _npcTalkSub?.Dispose(); _npcTalkSub = null;
        _npcClosingSub?.Dispose(); _npcClosingSub = null;
        _playerLeavingSub?.Dispose(); _playerLeavingSub = null;
        _playerDiedSub?.Dispose(); _playerDiedSub = null;
        _buyPacketSub?.Dispose(); _buyPacketSub = null;
        _ctrlBuyPacketSub?.Dispose(); _ctrlBuyPacketSub = null;
        _objectUseSub?.Dispose(); _objectUseSub = null;
        _instances.Clear();
    }

    public static bool IsEligibleMapAreaId(string? areaId, bool isMapAreaFlag)
    {
        if (!isMapAreaFlag || string.IsNullOrWhiteSpace(areaId)) return false;
        string id = areaId.Trim();
        if (!id.StartsWith("Map", StringComparison.OrdinalIgnoreCase)) return false;
        for (int i = 0; i < ExcludedAreaTokens.Length; i++)
        {
            if (id.Contains(ExcludedAreaTokens[i], StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
    }

    static bool IsEligibleMapPlayer(Player player)
    {
        if (player.Instance is null) return false;
        string areaId = player.Layout.Id;
        if (string.IsNullOrEmpty(areaId)) return false;
        if (Game.IsCampaignCombatArea(areaId)) return false;
        bool isMap = ServerLevels.IsMapArea(areaId) || (Game.MapDevices?.IsMapArea(player.Layout.Hash) ?? false);
        return IsEligibleMapAreaId(areaId, isMap);
    }

    // Zero-allocation fast path when Cadiro is disabled (even if FatedUniquesEnabled == true).
    internal Task OnAreaPopulated(AreaPopulated area)
    {
        if (_disposed != 0) return Task.CompletedTask;
        var cfg = _state.Current.EffectiveCadiroFated;
        if (!cfg.CadiroEnabled) return Task.CompletedTask;
        if (cfg.MapSpawnChancePct <= 0.0) return Task.CompletedTask;
        return HandleAreaPopulatedAsync(area, cfg);
    }

    // Zero-allocation fast path when Cadiro is disabled.
    internal Task OnPlayerEntered(Player player)
    {
        if (_disposed != 0) return Task.CompletedTask;
        var cfg = _state.Current.EffectiveCadiroFated;
        if (!cfg.CadiroEnabled) return Task.CompletedTask;
        if (player.Instance is not { } instance || !_instances.TryGetValue(instance, out var st))
            return Task.CompletedTask;
        return EnsureSpawnedForPlayerAsync(player, st);
    }

    // Zero-allocation fast path when Cadiro is disabled.
    internal Task<bool> OnNpcTalk(Player player, uint npcId, SpawnedNpc npc)
    {
        if (_disposed != 0) return FalseTask;
        var cfg = _state.Current.EffectiveCadiroFated;
        if (!cfg.CadiroEnabled) return FalseTask;
        if (player.Instance is not { } instance || !_instances.TryGetValue(instance, out var st))
            return FalseTask;
        bool isOurs;
        lock (st.Gate)
            isOurs = st.NpcIdByPlayer.TryGetValue(player, out var expected) && expected.Id == npcId;
        if (!isOurs) return FalseTask;
        return OpenCadiroDialogueAsync(player, st, npcId);
    }

    internal Task OnLeaving(Player player)
    {
        if (player.Instance is { } instance && _instances.TryGetValue(instance, out var st))
            lock (st.Gate) st.NpcIdByPlayer.Remove(player);
        return OnDialogueClosing(player);
    }

    internal Task OnDialogueClosing(Player player)
    {
        if (_disposed != 0) return Task.CompletedTask;
        if (player.Instance is { } instance && _instances.TryGetValue(instance, out var st))
        {
            lock (st.Gate) st.OpenWindows.Remove(player);
        }
        return Task.CompletedTask;
    }

    // Zero-allocation fast path when Cadiro is disabled.
    internal Task<bool> OnBuyPacket(Player player, byte[] bytes)
    {
        if (_disposed != 0) return FalseTask;
        var cfg = _state.Current.EffectiveCadiroFated;
        if (!cfg.CadiroEnabled) return FalseTask;
        if (InstanceNpcs.BuyLength(bytes) is null) return FalseTask;
        return TryHandleBuyAsync(player, InstanceNpcs.ReadBuy(bytes).ItemId);
    }

    // Zero-allocation fast path when Cadiro is disabled.
    internal Task<bool> OnCtrlBuyPacket(Player player, byte[] bytes)
    {
        if (_disposed != 0) return FalseTask;
        var cfg = _state.Current.EffectiveCadiroFated;
        if (!cfg.CadiroEnabled) return FalseTask;
        if (InstanceNpcs.CtrlBuyLength(bytes) is null) return FalseTask;
        return TryHandleBuyAsync(player, InstanceNpcs.ReadCtrlBuy(bytes).ItemId);
    }

    // Zero-allocation fast path when Cadiro is disabled.
    internal Task<bool> OnObjectUse(Player player, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        if (_disposed != 0) return FalseTask;
        var cfg = _state.Current.EffectiveCadiroFated;
        if (!cfg.CadiroEnabled) return FalseTask;
        if (player.Instance is not { } instance || !_instances.TryGetValue(instance, out var st))
            return FalseTask;
        CadiroGoldChest? chest;
        lock (st.Gate)
            st.ChestsById.TryGetValue(use.TargetId, out chest);
        if (chest is null) return FalseTask;
        return OpenGoldChestAsync(player, st, chest, cfg, requestedAt);
    }

    internal static int EncounterSeed(int seed, ulong number, bool copy) =>
        unchecked(seed ^ 0x50455241 ^ (copy ? (int)(number ^ (number >> 32)) ^ 0x3546524E : 0));

    async Task HandleAreaPopulatedAsync(AreaPopulated area, CadiroFatedConfig cfg)
    {
        var player = area.Player;
        if (player.Closed || player.LeavingArea || !IsEligibleMapPlayer(player)) return;
        if (player.Instance is not { } instance) return;

        bool copy = MirageRestoredEngine.IsRecreatedMirageStats(instance.KeptAreaStats)
            || instance.ContentState.ContainsKey(MirageRestoredEngine.RealmKey)
            || Game.MapModsOf(player)?.Get(Stat.MapIsDjinnRecreatedArea) > 0;
        if (copy && !cfg.AllowSecondCadiroInMirage)
        {
            if (instance.Holds is not { } origin || !_instances.TryGetValue(origin, out var source)) return;
            var mirror = _instances.GetOrAdd(instance, static (_, state) => new CadiroInstanceState(state), source);
            await EnsureSpawnedForPlayerAsync(player, mirror);
            return; // the source owns the chance, guards and gold chests
        }

        var st = _instances.GetOrCreateValue(instance);
        lock (st.Gate)
        {
            if (st.Spawned) return;
            st.Spawned = true;
        }

        var rng = new Random(EncounterSeed(area.Seed, player.InstanceNumber, copy));
        if (cfg.MapSpawnChancePct < 100.0 && rng.NextDouble() * 100.0 >= cfg.MapSpawnChancePct)
            return;

        if (Game.Npcs?.Find(CadiroFatedCatalogBridge.CadiroNpcId) is not { Supported: true })
            return;

        var items = Game.ItemsFor(player);
        var uniques = Game.UniquesFor(player);
        byte areaLevel = (byte)Math.Clamp(area.Level > 0 ? area.Level : 68, 1, 100);
        var offers = GenerateOffers(cfg, areaLevel, items, uniques, rng);
        if (offers.Count == 0) return;

        var (cx, cy) = PickOpenCell(player.Layout, area.Taken, rng);
        lock (st.Gate)
        {
            st.CadiroX = cx;
            st.CadiroY = cy;
            st.AreaLevel = areaLevel;
            st.Offers = offers;
        }

        await EnsureSpawnedForPlayerAsync(player, st);
        foreach (var peer in instance.InGamePlayers())
        {
            if (peer != player)
                await EnsureSpawnedForPlayerAsync(peer, st);
        }

        if (cfg.SpawnGuards)
            await SpawnPerandusGuardsAsync(player, cx, cy, areaLevel, rng);

        if (cfg.PerandusGoldChestsEnabled)
            await SpawnPerandusGoldChestsAsync(player, st, cfg, cx, cy, rng);
    }

    async Task EnsureSpawnedForPlayerAsync(Player player, CadiroInstanceState st)
    {
        if (player.Closed || player.LeavingArea) return;
        int cx, cy;
        lock (st.Gate)
        {
            if (st.Offers.Count == 0 || st.NpcIdByPlayer.TryGetValue(player, out _)) return;
            cx = st.CadiroX;
            cy = st.CadiroY;
        }
        if (Game.Npcs?.Find(CadiroFatedCatalogBridge.CadiroNpcId) is not { Supported: true } npc) return;
        uint npcId = await Game.SpawnNpc(player, npc, cx, cy, 0f);
        lock (st.Gate) st.NpcIdByPlayer.AddOrUpdate(player, new(npcId));
    }

    async Task SpawnPerandusGuardsAsync(Player player, int cx, int cy, byte level, Random rng)
    {
        var guardIds = _catalog.GuardMonsterIds;
        if (guardIds.Count == 0) return;
        int packSize = rng.Next(3, 6);
        for (int i = 0; i < packSize; i++)
        {
            string guardId = guardIds[rng.Next(guardIds.Count)];
            if (Game.Monsters?.Find(guardId) is not { } variety) continue;
            int ox = rng.Next(-14, 15);
            int oy = rng.Next(-14, 15);
            if (Math.Abs(ox) < 4 && Math.Abs(oy) < 4) ox = ox < 0 ? -6 : 6;
            var at = player.Layout.Near((cx + ox, cy + oy));
            if (!player.Layout.WalkableFor(at.X, at.Y, 0)) continue;
            var rarity = i == 0 ? MonsterRarity.Magic : MonsterRarity.Normal;
            try
            {
                await Game.SpawnMonster(player, variety, level, rarity, at.X, at.Y);
            }
            catch (Exception ex)
            {
                _log($"[cadiro] failed to spawn guard {guardId}: {ex.Message}");
            }
        }
    }

    async Task SpawnPerandusGoldChestsAsync(Player player, CadiroInstanceState st, CadiroFatedConfig cfg, int cx, int cy, Random rng)
    {
        var chestIds = _catalog.GoldChestIds;
        if (chestIds.Count == 0) return;
        int count = rng.Next(cfg.GoldChestsMin, cfg.GoldChestsMax + 1);
        for (int i = 0; i < count; i++)
        {
            string chestType = chestIds[rng.Next(chestIds.Count)];
            if (QuestObjectTypes.Find(chestType) is not { } info || !QuestObject.CanSerialize(info.Components))
                continue;
            int ox = rng.Next(-22, 23);
            int oy = rng.Next(-22, 23);
            if (Math.Abs(ox) < 5 && Math.Abs(oy) < 5) oy = oy < 0 ? -7 : 7;
            var at = player.Layout.Near((cx + ox, cy + oy));
            if (!player.Layout.WalkableFor(at.X, at.Y, 0)) continue;

            uint objId = player.TakeObjectId();
            var chest = new CadiroGoldChest
            {
                ObjectId = objId,
                ChestType = chestType,
                X = at.X,
                Y = at.Y,
                Opened = false,
            };
            lock (st.Gate) st.ChestsById[objId] = chest;

            var obj = new QuestObject(at.X, at.Y, info.Components, Opened: false)
            {
                Model = info.AnimatedModel,
                Rarity = (byte)ItemRarity.Magic,
            };
            await Game.SendWorldCreate(
                player,
                objId,
                () => InstanceEntities.CreateObject(objId, InstanceEntities.ObjectTypeHash(chestType), obj.Blob()),
                $"0x02bb Perandus gold chest 0x{objId:x} at ({at.X}, {at.Y})",
                wake: true);
        }
    }

    internal static uint PlaceChestGold(Player player, WorldItemObject ground, out int placed)
    {
        uint expected = ground.Item.TypeHash;
        uint id = player.Instance!.Ground.Add(ground, player, shared: true);
        placed = id != 0 && ground.Item.TypeHash == expected ? ground.Item.StackSize : 0;
        return id;
    }

    async Task<bool> OpenGoldChestAsync(
        Player player,
        CadiroInstanceState st,
        CadiroGoldChest chest,
        CadiroFatedConfig cfg,
        double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        if (!Game.TryBeginObjectWalk(player, requestedAt, chest.X, chest.Y, ChestInteractReach, out var walk))
            return true;
        var (action, now, _, stop, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return true;
        if (Math.Max(Math.Abs(stop.X - chest.X), Math.Abs(stop.Y - chest.Y)) > ChestInteractReach + 2)
            return true;

        byte areaLevel;
        lock (st.Gate)
        {
            if (chest.Opened) return true;
            chest.Opened = true;
            areaLevel = st.AreaLevel;
        }

        if (QuestObjectTypes.Find(chest.ChestType) is { } info && QuestObject.CanSerialize(info.Components))
        {
            var openedObj = new QuestObject(chest.X, chest.Y, info.Components, Opened: true)
            {
                Model = info.AnimatedModel,
                Rarity = (byte)ItemRarity.Magic,
            };
            await Game.SendWorldCreate(
                player,
                chest.ObjectId,
                () => InstanceEntities.CreateObject(chest.ObjectId, InstanceEntities.ObjectTypeHash(chest.ChestType), openedObj.Blob()),
                $"0x02bb Perandus gold chest opened 0x{chest.ObjectId:x}",
                wake: false);
        }

        if (!GameEvents.AllowsLoot(player)) return true;
        var items = Game.ItemsFor(player);
        if (items.ById(ItemDrops.GoldId) is not { Supported: true } goldType) return true;

        // Drop regular 3.29 Gold piles only (never Perandus Coins, never Fated Uniques).
        var rng = Random.Shared;
        int piles = rng.Next(3, 6);
        int basePerPile = Math.Max(40, (int)areaLevel * 12);
        long totalDropped = 0;
        for (int i = 0; i < piles; i++)
        {
            ushort amount = (ushort)Math.Clamp(
                (int)Math.Round(rng.Next(basePerPile, basePerPile * 2 + 1) * cfg.GoldChestDropMultiplier),
                1,
                Math.Max(1, (int)goldType.MaxStack));
            var goldItem = ItemCatalog.Create(goldType) with { StackSize = amount };
            var spot = player.Layout.Near((chest.X + rng.Next(-4, 5), chest.Y + rng.Next(-4, 5)));
            if (!player.Layout.WalkableFor(spot.X, spot.Y, 0)) spot = (chest.X, chest.Y);
            var ground = new WorldItemObject(spot.X, spot.Y, goldItem);
            uint dropId = PlaceChestGold(player, ground, out int placed);
            if (dropId == 0) continue;
            totalDropped += placed;
            await Game.SendGroundItem(player, dropId, ground, $"Perandus gold chest ({placed} gold)", justDropped: true);
        }
        await TellAsync(player, InGameText.L(
            $"Сундук Перандуса открыт: {totalDropped:N0} золота.",
            $"Perandus chest opened: {totalDropped:N0} Gold."));
        return true;
    }

    async Task<bool> OpenCadiroDialogueAsync(Player player, CadiroInstanceState st, uint npcId)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        var catalog = Game.ItemsFor(player);
        var goldType = catalog.ById(ItemDrops.GoldId);
        if (goldType is null)
        {
            await TellAsync(player, InGameText.L(
                "Валюта Gold недоступна в каталоге.",
                "Gold currency is unavailable in catalog."));
            return true;
        }

        List<CadiroOffer> remaining;
        lock (st.Gate)
        {
            remaining = st.Offers.Where(o => !o.Purchased).ToList();
        }

        if (remaining.Count == 0)
        {
            player.TalkingTo = 0;
            player.InNpcTalk = false;
            player.NpcWindowOpen = false;
            await TellAsync(player, InGameText.L(
                "У Кадиро больше нет предложений в этой зоне.",
                "Cadiro has no more offers in this area."));
            return true;
        }

        // Send private clickable S->C 0x0017 item links so the player can inspect mods/rolls/sockets in chat too.
        for (int i = 0; i < remaining.Count; i++)
        {
            await SendPrivateOfferLinkAsync(player, remaining[i]);
        }

        var items = Game.ItemsOf(player);
        var pricedEntries = new List<(uint Id, Item Item)>(remaining.Count);
        var shopMap = new Dictionary<uint, int>(remaining.Count);
        for (int i = 0; i < remaining.Count; i++)
        {
            var offer = remaining[i];
            uint shopItemId = items.NewItemId();
            var priced = offer.GoldPrice > 0
                ? offer.Item with { Price = [(goldType.Hash, (uint)Math.Min(uint.MaxValue, offer.GoldPrice))] }
                : offer.Item with { Price = [] };
            pricedEntries.Add((shopItemId, priced));
            shopMap[shopItemId] = offer.Index;
        }

        var arranged = QuestRewardCatalog.Arrange(pricedEntries, catalog);
        lock (st.Gate)
        {
            var win = new PlayerWindow { NpcId = npcId, Revision = 0 };
            foreach (var kv in shopMap) win.ShopItemToOfferIndex[kv.Key] = kv.Value;
            st.OpenWindows[player] = win;
        }

        player.Shop = null;
        player.InNpcTalk = false;
        player.NpcWindowOpen = true;

        var stash = Game.PersonalStashOf(player);
        await SendPacketAsync(player, InstanceEntities.Gold(stash.Gold), "0x02aa Cadiro gold sync");
        await SendPacketAsync(
            player,
            InstanceInventories.AddInventory(CadiroTabId, NpcShops.Tab, NpcShops.Manager, arranged),
            $"0x00c0 Cadiro offers: {arranged.Count} item(s)");
        await SendPacketAsync(
            player,
            InstanceNpcs.Dialogue(npcId, 0, false, [CadiroTabId], [new InstanceNpcs.Choice(0, "Cadiro's Offer")]),
            "0x008c Cadiro's Offer");
        return true;
    }

    async Task<bool> TryHandleBuyAsync(Player player, uint shopItemId)
    {
        lock (player.Npcs)
            if (player.TalkingTo == 0 || player.Shop != null) return false;
        if (player.ModuleWindow != null || player.StashOpen || Volatile.Read(ref player.BenchOpen))
            return false;
        if (player.Instance is not { } instance || !_instances.TryGetValue(instance, out var st))
            return false;

        int offerIndex;
        uint npcId;
        lock (st.Gate)
        {
            if (!st.OpenWindows.TryGetValue(player, out var win) || win.NpcId != player.TalkingTo)
                return false;
            if (!win.ShopItemToOfferIndex.TryGetValue(shopItemId, out offerIndex))
                return false;
            npcId = win.NpcId;
        }

        if (player.Closed || player.LeavingArea || player.PlayerLife == 0 || !GameEvents.AllowsLoot(player))
            return true;

        var items = Game.ItemsOf(player);
        var stash = Game.PersonalStashOf(player);
        var result = TryPurchaseOffer(st, offerIndex, items, stash, Game.ShapeOf);

        switch (result.Status)
        {
            case CadiroPurchaseStatus.AlreadyPurchased:
                await TellAsync(player, InGameText.L(
                    "Это предложение уже выкуплено.",
                    "This offer has already been purchased."));
                return true;

            case CadiroPurchaseStatus.InsufficientGold:
                await TellAsync(
                    player,
                    InGameText.L(
                        $"Недостаточно золота: нужно {result.Offer!.GoldPrice:N0}, не хватает {result.MissingGold:N0}.",
                        $"Not enough Gold: need {result.Offer.GoldPrice:N0}, missing {result.MissingGold:N0}."));
                return true;

            case CadiroPurchaseStatus.InventoryFull:
                await TellAsync(
                    player,
                    InGameText.L(
                        "В основном инвентаре нет свободного места. Золото не списано.",
                        "Not enough space in main inventory. No Gold was spent."));
                return true;

            case CadiroPurchaseStatus.Success:
                const byte mainRow = PlayerInventories.MainInventory;
                if (result.AddedItems is { Count: > 0 } added)
                {
                    await SendPacketAsync(
                        player,
                        InstanceItems.InventoryChange(PlayerInventories.InventoryId(mainRow), items.NextRevision(mainRow), [], added),
                        "0x00bf Cadiro purchase");
                }
                await SendPacketAsync(player, InstanceEntities.Gold(result.RemainingGold), "0x02aa Cadiro gold balance");

                bool anyRemaining;
                uint nextRev = 1;
                lock (st.Gate)
                {
                    if (st.OpenWindows.TryGetValue(player, out var win))
                    {
                        win.ShopItemToOfferIndex.Remove(shopItemId);
                        nextRev = ++win.Revision;
                    }
                    anyRemaining = st.Offers.Any(o => !o.Purchased);
                    if (!anyRemaining) st.OpenWindows.Remove(player);
                }

                await SendPacketAsync(
                    player,
                    InstanceItems.InventoryChange(CadiroTabId, nextRev, [shopItemId], [], NpcShops.Manager),
                    "0x00bf remove purchased Cadiro offer");

                await TellAsync(
                    player,
                    InGameText.L(
                        $"Куплено у Кадиро: {result.Offer!.DisplayName} за {result.GoldSpent:N0} золота (осталось {result.RemainingGold:N0}).",
                        $"Purchased from Cadiro: {result.Offer.DisplayName} for {result.GoldSpent:N0} Gold ({result.RemainingGold:N0} remaining)."));

                if (!anyRemaining)
                {
                    await Program.WorldOf(player).NpcClose("0x0084 close Cadiro");
                    SpawnedNpc? spawned;
                    lock (player.Npcs) spawned = player.Npcs.GetValueOrDefault(npcId);
                    if (spawned is not null && player.Instance == instance)
                    {
                        var complete = Game.Npcs?.TalksOf(spawned.Npc).FirstOrDefault(t => t.Option == "_trade_complete_");
                        if (complete?.TextAudio is { Count: > 0 } lines)
                        {
                            await SendPacketAsync(
                                player,
                                InstanceNpcs.TextAudio(npcId, (ushort)spawned.Npc.Row, (ushort)lines[Random.Shared.Next(lines.Count)]),
                                "0x01c7 Cadiro trade complete");
                        }
                    }
                }
                return true;

            default:
                await TellAsync(player, InGameText.L(
                    "Не удалось завершить покупку у Кадиро.",
                    "Could not complete Cadiro purchase."));
                return true;
        }
    }

    /// <summary>
    /// Thread-safe, atomic purchase core (protected against double-click and co-op race conditions).
    /// </summary>
    public static CadiroPurchaseResult TryPurchaseOffer(
        CadiroInstanceState state,
        int offerIndex,
        PlayerInventories items,
        AccountStash stash,
        Func<Item, PlayerInventories.Shape?> shapeOf)
    {
        lock (state.Gate)
        {
            CadiroOffer? offer = offerIndex >= 0 && offerIndex < state.Offers.Count && state.Offers[offerIndex].Index == offerIndex
                ? state.Offers[offerIndex]
                : state.Offers.FirstOrDefault(o => o.Index == offerIndex);
            if (offer is null)
                return new(CadiroPurchaseStatus.InvalidOffer);

            if (offer.Purchased)
                return new(CadiroPurchaseStatus.AlreadyPurchased, Offer: offer);

            var cleanItem = offer.Item with { Price = [] };
            if (!items.Fits(PlayerInventories.MainInventory, cleanItem, shapeOf))
                return new(CadiroPurchaseStatus.InventoryFull, Offer: offer, RemainingGold: stash.Gold);

            long cost = Math.Max(0, offer.GoldPrice);
            long currentGold = stash.Gold;
            if (currentGold < cost)
                return new(CadiroPurchaseStatus.InsufficientGold, Offer: offer, MissingGold: cost - currentGold, RemainingGold: stash.Gold);

            IReadOnlyList<InventoryItem>? placed = null;
            uint remaining = stash.Gold;
            bool committed = Saves.Atomically(() =>
            {
                if (offer.Purchased) return false;
                if (!items.Fits(PlayerInventories.MainInventory, cleanItem, shapeOf)) return false;
                if (cost > 0)
                {
                    if (stash.TrySpendGold(cost) is not uint left) return false;
                    remaining = left;
                }
                else
                {
                    remaining = stash.Gold;
                }
                var added = items.AddStacked(PlayerInventories.MainInventory, cleanItem, shapeOf);
                if (added.Left != 0)
                    throw new InvalidOperationException("Inventory no longer fits Cadiro item after gold deduction");
                placed = [.. added.Changed, .. added.Added];
                offer.Purchased = true;
                return true;
            });

            if (!committed)
                return new(CadiroPurchaseStatus.TransactionFailed, Offer: offer, RemainingGold: stash.Gold);

            return new(
                CadiroPurchaseStatus.Success,
                Offer: offer,
                GoldSpent: cost,
                RemainingGold: remaining,
                AddedItems: placed);
        }
    }

    public List<CadiroOffer> GenerateOffers(
        CadiroFatedConfig cfg,
        byte areaLevel,
        ItemCatalog itemCatalog,
        UniqueCatalog uniqueCatalog,
        Random rng)
    {
        int targetCount = Math.Clamp(cfg.OffersPerSpawn, CadiroFatedConfig.MinOffersPerSpawn, CadiroFatedConfig.MaxOffersPerSpawn);
        var result = new List<CadiroOffer>(targetCount);
        var usedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int slot = 0; slot < targetCount; slot++)
        {
            int offerIndex = result.Count;
            CadiroOffer? offer = null;
            for (int attempt = 0; attempt < 24 && offer is null; attempt++)
            {
                var category = RollCategory(cfg, rng);
                if (category is null) break;
                offer = category.Value switch
                {
                    CadiroOfferCategory.FatedUnique => RollFatedOffer(cfg, offerIndex, areaLevel, uniqueCatalog, rng, usedKeys),
                    CadiroOfferCategory.RegularUnique => RollRegularUniqueOffer(cfg, offerIndex, areaLevel, uniqueCatalog, rng, usedKeys),
                    CadiroOfferCategory.Currency => RollCurrencyOffer(cfg, offerIndex, areaLevel, itemCatalog, rng, usedKeys),
                    _ => null,
                };
            }
            if (offer is not null)
            {
                usedKeys.Add(offer.UniqueKey);
                result.Add(offer);
            }
        }
        return result;
    }

    CadiroOfferCategory? RollCategory(CadiroFatedConfig cfg, Random rng)
    {
        double wf = (cfg.FatedUniquesEnabled && _catalog.HasAnyActiveFated(cfg)) ? Math.Max(0.0, cfg.CategoryWeightFated) : 0.0;
        double wr = _catalog.HasAnyActiveRegularTier(cfg) ? Math.Max(0.0, cfg.CategoryWeightRegularUnique) : 0.0;
        double wc = _catalog.CurrencyOffers.Count > 0 ? Math.Max(0.0, cfg.CategoryWeightCurrency) : 0.0;
        double total = wf + wr + wc;
        if (total <= 0.0) return null;

        double r = rng.NextDouble() * total;
        if (r < wf) return CadiroOfferCategory.FatedUnique;
        r -= wf;
        if (r < wr) return CadiroOfferCategory.RegularUnique;
        return CadiroOfferCategory.Currency;
    }

    CadiroOffer? RollFatedOffer(
        CadiroFatedConfig cfg,
        int index,
        byte areaLevel,
        UniqueCatalog uniqueCatalog,
        Random rng,
        HashSet<string> usedKeys)
    {
        var fated = _catalog.FatedUniques;
        double total = 0.0;
        for (int i = 0; i < fated.Count; i++)
        {
            var e = fated[i];
            if (usedKeys.Contains("fated:" + e.Id)) continue;
            double w = _catalog.EffectiveFatedWeight(cfg, e);
            if (w > 0.0) total += w;
        }
        if (total <= 0.0) return null;

        double roll = rng.NextDouble() * total;
        FatedUniqueCatalogEntry? chosen = null;
        for (int i = 0; i < fated.Count; i++)
        {
            var e = fated[i];
            if (usedKeys.Contains("fated:" + e.Id)) continue;
            double w = _catalog.EffectiveFatedWeight(cfg, e);
            if (w <= 0.0) continue;
            if (roll < w)
            {
                chosen = e;
                break;
            }
            roll -= w;
            chosen = e;
        }
        if (chosen is null) return null;

        byte ilvl = Math.Max((byte)1, areaLevel);
        var liveDef = CadiroFatedCatalogBridge.ResolveLiveDefinition(uniqueCatalog, chosen.Name, chosen.BaseTypeId, chosen.Definition);
        var item = uniqueCatalog.Create(liveDef with { ItemLevel = ilvl }, rng);
        if (item is null) return null;
        item = item with { ItemLevel = ilvl, Identified = true };
        int basePrice = _catalog.EffectiveFatedBasePrice(cfg, chosen);
        long goldPrice = cfg.ApplyPriceMultiplier(basePrice);
        return new CadiroOffer(index, CadiroOfferCategory.FatedUnique, "fated:" + chosen.Id, chosen.Name, "Fated", goldPrice, item);
    }

    CadiroOffer? RollRegularUniqueOffer(
        CadiroFatedConfig cfg,
        int index,
        byte areaLevel,
        UniqueCatalog uniqueCatalog,
        Random rng,
        HashSet<string> usedKeys)
    {
        double totalTierWeight = 0.0;
        foreach (string t in CadiroFatedConfig.ValidTiers)
        {
            if (_catalog.RegularUniquesForTier(t).Count == 0) continue;
            double w = cfg.GetTierWeight(t);
            if (w > 0.0) totalTierWeight += w;
        }
        if (totalTierWeight <= 0.0) return null;

        double r = rng.NextDouble() * totalTierWeight;
        string? selectedTier = null;
        foreach (string t in CadiroFatedConfig.ValidTiers)
        {
            if (_catalog.RegularUniquesForTier(t).Count == 0) continue;
            double w = cfg.GetTierWeight(t);
            if (w <= 0.0) continue;
            if (r < w)
            {
                selectedTier = t;
                break;
            }
            r -= w;
            selectedTier = t;
        }
        if (selectedTier is null) return null;

        var bucket = _catalog.RegularUniquesForTier(selectedTier);
        if (bucket.Count == 0) return null;

        CadiroRegularUniqueEntry? chosen = null;
        for (int tries = 0; tries < 12; tries++)
        {
            var candidate = bucket[rng.Next(bucket.Count)];
            if (!usedKeys.Contains("unique:" + candidate.Key))
            {
                chosen = candidate;
                break;
            }
        }
        if (chosen is null) return null;

        byte ilvl = Math.Max((byte)1, areaLevel);
        var liveDef = CadiroFatedCatalogBridge.ResolveLiveDefinition(uniqueCatalog, chosen.Name, chosen.BaseTypeId, chosen.Definition);
        var item = uniqueCatalog.Create(liveDef with { ItemLevel = ilvl }, rng);
        if (item is null) return null;
        item = item with { ItemLevel = ilvl, Identified = true };
        int basePrice = cfg.GetTierGoldPrice(selectedTier);
        long goldPrice = cfg.ApplyPriceMultiplier(basePrice);
        return new CadiroOffer(index, CadiroOfferCategory.RegularUnique, "unique:" + chosen.Key, chosen.Name, selectedTier, goldPrice, item);
    }

    CadiroOffer? RollCurrencyOffer(
        CadiroFatedConfig cfg,
        int index,
        byte areaLevel,
        ItemCatalog itemCatalog,
        Random rng,
        HashSet<string> usedKeys)
    {
        var list = _catalog.CurrencyOffers;
        double total = 0.0;
        for (int i = 0; i < list.Count; i++)
        {
            if (usedKeys.Contains("currency:" + list[i].Id)) continue;
            total += Math.Max(0.0, list[i].DefaultWeight);
        }
        if (total <= 0.0) return null;

        double r = rng.NextDouble() * total;
        CadiroCurrencyOfferEntry? chosen = null;
        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            if (usedKeys.Contains("currency:" + e.Id)) continue;
            double w = Math.Max(0.0, e.DefaultWeight);
            if (w <= 0.0) continue;
            if (r < w)
            {
                chosen = e;
                break;
            }
            r -= w;
            chosen = e;
        }
        if (chosen is null) return null;
        if (itemCatalog.ById(chosen.BaseTypeId) is not { Supported: true } baseType) return null;

        var item = ItemCatalog.Create(baseType) with
        {
            StackSize = (ushort)Math.Clamp(chosen.StackSize, 1, Math.Max(1, (int)baseType.MaxStack)),
            ItemLevel = Math.Max((byte)1, areaLevel),
            Identified = true,
        };
        long goldPrice = cfg.ApplyPriceMultiplier(chosen.DefaultGoldPrice);
        string label = chosen.StackSize > 1 ? $"{chosen.StackSize}x {chosen.Name}" : chosen.Name;
        return new CadiroOffer(index, CadiroOfferCategory.Currency, "currency:" + chosen.Id, label, "Currency", goldPrice, item);
    }

    public async Task SpawnCadiroAtPlayerAsync(Player player)
    {
        if (player.Closed || player.LeavingArea || player.Instance is not { } instance) return;
        if (Game.Npcs?.Find(CadiroFatedCatalogBridge.CadiroNpcId) is not { Supported: true } npc)
        {
            await TellAsync(player, InGameText.L(
                "NPC Cadiro Perandus недоступен в client.db.",
                "Cadiro Perandus NPC is unavailable in client.db."));
            return;
        }

        var cfg = _state.Current.EffectiveCadiroFated;
        byte level = (byte)Math.Clamp(Game.MapRunOf(player)?.Area.Level ?? ServerLevels.AreaLevel(player.Layout.Id), 1, 100);
        if (level < 68) level = 68;
        var offers = GenerateOffers(cfg, level, Game.ItemsFor(player), Game.UniquesFor(player), Random.Shared);
        if (offers.Count == 0)
        {
            await TellAsync(player, InGameText.L(
                "Все категории предложений Кадиро имеют нулевой вес.",
                "All Cadiro offer categories have zero weight."));
            return;
        }

        var here = Program.PlayerOf(player).Position;
        var at = player.Layout.Near((here.X + 6, here.Y + 4));
        if (!player.Layout.WalkableFor(at.X, at.Y, 0)) at = here;

        var st = _instances.GetOrCreateValue(instance);
        uint npcId = await Game.SpawnNpc(player, npc, at.X, at.Y, 0f);
        lock (st.Gate)
        {
            st.Spawned = true;
            st.CadiroX = at.X;
            st.CadiroY = at.Y;
            st.AreaLevel = level;
            st.Offers = offers;
            st.NpcIdByPlayer.AddOrUpdate(player, new(npcId));
            st.OpenWindows.Remove(player);
        }

        bool ru = InGameText.IsRu;
        string disabledHint = cfg.CadiroEnabled
            ? ""
            : InGameText.L(ru,
                " (Внимание: включите CadiroEnabled в настройках для взаимодействия)",
                " (Note: enable CadiroEnabled in settings to interact)");
        await TellAsync(
            player,
            InGameText.L(ru,
                $"Кадиро Перандус заспавнен рядом ({offers.Count} предл.). Поговорите с ним для просмотра и покупки за золото.{disabledHint}",
                $"Cadiro Perandus spawned nearby ({offers.Count} offer(s)). Talk to him to inspect and buy with Gold.{disabledHint}"));
    }

    public async Task SpawnFatedUniqueAtPlayerAsync(Player player, string? query)
    {
        if (player.Closed || player.LeavingArea || player.Instance is not { } instance) return;
        bool ru = InGameText.IsRu;
        if (_catalog.FatedUniques.Count == 0)
        {
            await TellAsync(player, InGameText.L(ru,
                "Каталог Fated-уников пуст.",
                "Fated Uniques catalog is empty."));
            return;
        }

        FatedUniqueCatalogEntry? chosen = string.IsNullOrWhiteSpace(query)
            ? _catalog.FatedUniques[Random.Shared.Next(_catalog.FatedUniques.Count)]
            : _catalog.SearchFated(query);
        if (chosen is null)
        {
            await TellAsync(player, InGameText.L(ru,
                $"Fated-уник «{query}» не найден (всего {_catalog.FatedUniques.Count}).",
                $"Fated Unique \"{query}\" not found ({_catalog.FatedUniques.Count} total)."));
            return;
        }

        byte level = (byte)Math.Clamp(Game.MapRunOf(player)?.Area.Level ?? ServerLevels.AreaLevel(player.Layout.Id), 68, 100);
        var uniques = Game.UniquesFor(player);
        var liveDef = CadiroFatedCatalogBridge.ResolveLiveDefinition(uniques, chosen.Name, chosen.BaseTypeId, chosen.Definition);
        var item = uniques.Create(liveDef with { ItemLevel = level }, Random.Shared);
        if (item is null)
        {
            await TellAsync(player, InGameText.L(ru,
                $"Не удалось создать {chosen.Name}.",
                $"Failed to materialize {chosen.Name}."));
            return;
        }

        item = item with { ItemLevel = level, Identified = true };

        var here = Program.PlayerOf(player).Position;
        var at = player.Layout.Near(here);
        if (!player.Layout.WalkableFor(at.X, at.Y, 0)) at = here;
        var ground = new WorldItemObject(at.X, at.Y, item);
        uint objId;
        using (DropFeedService.Suppress())
            objId = instance.Ground.Add(ground, player, shared: false);
        if (objId == 0)
        {
            await TellAsync(player, InGameText.L(ru,
                "Не удалось выдать предмет.",
                "Item delivery failed."));
            return;
        }
        await Game.SendGroundItem(player, objId, ground, $"/bs_fated {chosen.Name}", justDropped: true);
        await TellAsync(player, InGameText.L(ru,
            $"Выдан Fated-уник: {chosen.Name} (база: {chosen.BaseUniqueName}).",
            $"Dropped Fated Unique: {chosen.Name} (base: {chosen.BaseUniqueName})."));
    }

    internal static (string Text, ChatLineItem? Link) BuildOfferChatLine(CadiroOffer offer)
    {
        string prefix = $"[Cadiro] #{offer.Index + 1}: ";
        string suffix = $" — {offer.GoldPrice:N0} Gold";
        uint markAt = (uint)prefix.Length;
        string text = prefix + ChatWire.ItemMark + suffix;

        byte[]? wire = null;
        try { wire = offer.Item.Wire(); }
        catch { }

        var link = wire is { Length: > 0 } ? new ChatLineItem(markAt, wire) : null;
        return (text, link);
    }

    static async Task SendPrivateOfferLinkAsync(Player player, CadiroOffer offer)
    {
        if (player is not { HasClient: true, Closed: false, LeavingArea: false, Connection.Outbox: { } outbox })
            return;
        var (text, link) = BuildOfferChatLine(offer);
        IReadOnlyList<ChatLineItem>? links = link is not null ? [link] : null;
        byte[] packet = InstanceChat.ChatLine(text, sender: "", flags: InstanceChat.SystemBypassFlag, items: links);
        try
        {
            await outbox(packet, "0x0017 Cadiro offer link");
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
    }

    static (int X, int Y) PickOpenCell(AreaLayout layout, IReadOnlyList<(int X, int Y)> taken, Random rng)
    {
        int w = layout.GridW;
        int h = layout.GridH;
        if (w > 24 && h > 24)
        {
            for (int attempt = 0; attempt < 60; attempt++)
            {
                int rx = rng.Next(8, w - 8);
                int ry = rng.Next(8, h - 8);
                int dxSpawn = rx - layout.SpawnX;
                int dySpawn = ry - layout.SpawnY;
                if (dxSpawn * dxSpawn + dySpawn * dySpawn < 25 * 25) continue;
                if (!layout.WalkableFor(rx, ry, 2)) continue;
                bool tooClose = false;
                for (int i = 0; i < taken.Count; i++)
                {
                    int dx = rx - taken[i].X;
                    int dy = ry - taken[i].Y;
                    if (dx * dx + dy * dy < 10 * 10)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (!tooClose) return (rx, ry);
            }
        }
        var fallback = layout.Near((layout.SpawnX + 18, layout.SpawnY + 12));
        return layout.WalkableFor(fallback.X, fallback.Y, 0) ? fallback : (layout.SpawnX, layout.SpawnY);
    }

    static async Task SendPacketAsync(Player player, byte[] packet, string log)
    {
        if (player is not { HasClient: true, Closed: false, Connection.Outbox: { } outbox })
            return;
        try
        {
            await outbox(packet, log);
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
    }

    static Task TellAsync(Player player, string text) =>
        Program.GameLogicOrNull is null
            ? Task.CompletedTask
            : Program.PlayerOf(player).Tell("[Cadiro] " + text);
}
