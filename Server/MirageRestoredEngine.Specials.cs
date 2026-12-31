using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class MirageRestoredEngine
{
    // ---- Verified client.db / v0.11.0 Core Special Encounter Constants ----

    public const string NamelessSeerPrimaryId = "Metadata/NPC/League/Azmeri/UniqueDealerMaps";
    public const string NamelessSeerFallbackId = "Metadata/NPC/League/Azmeri/UniqueDealerSpecialNode";
    public const uint NamelessSeerOfferTabId = 0x0438u; // Distinct from AtlasAnomalyOffers (0x0430)
    public const int NamelessSeerOfferMin = 8;
    public const int NamelessSeerOfferMax = 13;
    public const string NamelessSeerWindowTitle = "The Nameless Seer's Gift";

    public const string ReflectingMistObjectId = "Metadata/Terrain/Leagues/Lake/Objects/CraftingObjectRandomAtlasContent";
    public const string LakeCraftingRulesetId = "LakeCraftingRules";
    public const byte DefaultLakeCraftingRulesetRow = 158;
    public const byte LakeUiKind = 0x43;
    public const uint LakeInventoryId = 0x7b43u;
    public const string MirageReflectionWindowKey = "Mirage/reflection";

    public const string AudioVarashtaMinibossId = "Varashta_Wish_FaridunMiniboss";

    // InstanceState.ContentState keys for P5.6 special encounters
    const string ContentKeyRealmSeer = "bs.mirage.seer";
    const string ContentKeyRealmSeerSeed = "bs.mirage.seer.seed";
    const string ContentKeyRealmSeerPos = "bs.mirage.seer.pos";
    const string ContentKeyRealmMist = "bs.mirage.mist";
    const string ContentKeyRealmMistPair = "bs.mirage.mist.pair";
    const string ContentKeyRealmMistPos = "bs.mirage.mist.pos";

    static readonly string[] RidanCoinPool =
    [
        CoinSkillGreenId,
        CoinRestoreId,
        CoinDesecrateId,
    ];

    static readonly JsonSerializerOptions SpecialJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public enum SeerClaimOutcome
    {
        None = 0,
        ClaimedToInventory = 1,
        DroppedAtFeet = 2,
        AlreadyClaimed = 3,
        InvalidOffer = 4,
    }

    public enum MistPickOutcome
    {
        None = 0,
        PickedToInventory = 1,
        DroppedAtFeet = 2,
        AlreadySpent = 3,
        InvalidItem = 4,
    }

    sealed class ActiveSeerOffer(
        InstanceState instance,
        MirageRunState run,
        uint npcObjectId,
        string npcPath,
        Dictionary<uint, InventoryItem> offers)
    {
        public readonly SemaphoreSlim Gate = new(1, 1);
        public InstanceState Instance { get; } = instance;
        public MirageRunState Run { get; } = run;
        public uint NpcObjectId { get; } = npcObjectId;
        public string NpcPath { get; } = npcPath;
        public Dictionary<uint, InventoryItem> Offers { get; } = offers;
        public uint Revision;
    }

    readonly ConditionalWeakTable<Player, ActiveSeerOffer> _activeSeerOffers = new();

    static string MistInventoryKey(Player p) => $"{MirageReflectionWindowKey}/{p.Id}";

    static T RunAtomicWithStateGuard<T>(InstanceState instance, string stateKey, Func<T> action, Func<T, bool> succeeded)
    {
        T Execute()
        {
            if (!instance.SetState(stateKey))
                return default!;
            bool committed = false;
            try
            {
                T res = action();
                committed = succeeded(res);
                return res;
            }
            finally
            {
                if (!committed) instance.ClearState(stateKey);
            }
        }

        if (!Saves.IsOpen) return Execute();
        bool txOk = false;
        try
        {
            T result = Saves.Atomically(Execute);
            txOk = succeeded(result);
            return result;
        }
        finally
        {
            if (!txOk) instance.ClearState(stateKey);
        }
    }

    public static byte ResolveLakeCraftingRulesetRow() =>
        GetRegisterCache().RulesetRows.TryGetValue(LakeCraftingRulesetId, out byte row)
            ? row
            : DefaultLakeCraftingRulesetRow;

    public static bool IsNamelessSeerNpcId(string? npcId) =>
        string.Equals(npcId, NamelessSeerPrimaryId, StringComparison.Ordinal)
        || string.Equals(npcId, NamelessSeerFallbackId, StringComparison.Ordinal);

    public static string? ResolveNamelessSeerNpcId()
    {
        if (Game.Npcs is not null)
        {
            if (Game.Npcs.Find(NamelessSeerPrimaryId) is { Supported: true })
                return NamelessSeerPrimaryId;
            if (Game.Npcs.Find(NamelessSeerFallbackId) is { Supported: true })
                return NamelessSeerFallbackId;
        }
        var cache = GetRegisterCache();
        if (cache.NpcRows.ContainsKey(NamelessSeerPrimaryId)) return NamelessSeerPrimaryId;
        if (cache.NpcRows.ContainsKey(NamelessSeerFallbackId)) return NamelessSeerFallbackId;
        return null;
    }

    static bool IsNamelessSeerGiftOption(NpcOption option)
    {
        var talkRows = GetRegisterCache().NamelessSeerGiftTalkRows;
        if (talkRows.Count > 0 && talkRows.Contains(option.Row))
            return true;
        if (option.Row is 3468 or 3526 or 3528 or 3529)
            return true;
        return string.Equals(option.Option, "Choose Gift", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsReflectingMistSupported() =>
        QuestObjectTypes.Find(ReflectingMistObjectId) is { } info
        && GetRegisterCache().ReflectingMistStateMachine is not null
        && QuestObject.CanSerialize(info.Components, haveStateMachine: true);

    bool HasReflectingMistWish(Player player)
    {
        if (player.Instance is { } inst)
        {
            if (inst.KeptAreaStats is { } kept
                && kept.TryGetValue(Stat.FaridunSpawnReflectingMistOnBreakingChain, out int kv) && kv > 0)
                return true;
            if (_mirageRuns.TryGetValue(inst, out var run))
            {
                lock (run.Gate)
                {
                    if (run.Wish?.ExtraStats.ContainsKey(Stat.FaridunSpawnReflectingMistOnBreakingChain) == true
                        || run.ReflectingMistSpawned)
                        return true;
                }
            }
        }
        return Game.MapModsOf(player)?.Get(Stat.FaridunSpawnReflectingMistOnBreakingChain) > 0;
    }

    /// <summary>
    /// Attaches native <c>LakeCraftingRules</c> (<c>Rulesets.dat</c> row 158) in <c>S-&gt;C 0x001d</c> BEFORE
    /// <c>EnterArea</c> inside recreated Mirage copies whose active wish is <c>Wish for Reflection</c>.
    /// Strict O(1) zero-allocation exit when disabled or outside Mirage.
    /// </summary>
    internal (byte Row, byte? PreloadGroup)? OnLakeAreaRuleset(Player player)
    {
        if (_disposed != 0) return null;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled || !cfg.EnableSpecialEncounters) return null;
        if (!IsRecreatedMirage(player)) return null;
        if (!HasReflectingMistWish(player)) return null;
        return (ResolveLakeCraftingRulesetRow(), null);
    }

    // =========================================================================
    // 1. NAMELESS SEER (Wish for Providence — MapModWishNamelessSeer)
    // =========================================================================

    bool SeerOfferWindowOpen(Player player, ActiveSeerOffer? expected = null)
    {
        lock (player.Npcs)
        {
            return _activeSeerOffers.TryGetValue(player, out var active)
                && (expected is null || ReferenceEquals(active, expected))
                && active.NpcObjectId != 0
                && player.TalkingTo == active.NpcObjectId
                && ReferenceEquals(active.Instance, player.Instance)
                && !player.Closed && !player.LeavingArea && player.PlayerLife > 0
                && player.NpcWindowOpen
                && player.Shop is null && player.Sale is null && player.ModuleWindow is null
                && !Volatile.Read(ref player.BenchOpen)
                && !player.StashOpen && !player.GuildStashOpen && !player.TradeStashOpen;
        }
    }

    internal Task OnSeerDialogueClosingAsync(Player player)
    {
        if (_disposed != 0) return Task.CompletedTask;
        lock (player.Npcs) _activeSeerOffers.Remove(player);
        return Task.CompletedTask;
    }

    async Task SpawnNamelessSeerForRunAsync(
        Player player,
        InstanceState instance,
        MirageRunState run,
        int chainX,
        int chainY,
        IReadOnlyList<(int X, int Y)> usedSpots,
        bool[]? reach,
        Random rng)
    {
        if (player.Closed || player.LeavingArea) return;
        string? npcPath = ResolveNamelessSeerNpcId();
        if (string.IsNullOrEmpty(npcPath))
        {
            _log("[mirage] Nameless Seer NPC missing from catalog; skipping Wish for Providence spawn.");
            return;
        }

        lock (run.Gate)
        {
            if (run.SeerSpawned) return;
        }

        // Guarantee free reachable cell with >= 3-cell open walkable neighborhood clearance
        var pos = FindSpacedMainMapCell(
            player.Layout, chainX, chainY,
            minDist: 7, maxDist: 16,
            usedSpots, minAvoidDist: 6,
            reach, angleSeed: rng.Next(360), minClearanceRadius: 3);

        int seerSeed = rng.Next(1, int.MaxValue);
        lock (run.Gate)
        {
            if (run.SeerSpawned) return;
            run.SeerSpawned = true;
            run.SeerNpcPath = npcPath;
            run.SeerX = pos.X;
            run.SeerY = pos.Y;
            run.SeerOfferSeed = seerSeed;
        }

        instance.ContentState[ContentKeyRealmSeerPos] = $"{pos.X},{pos.Y}|{npcPath}";
        instance.ContentState.TryAdd(ContentKeyRealmSeerSeed, seerSeed.ToString(CultureInfo.InvariantCulture));

        var recipients = CollectInstancePlayers(player);
        for (int i = 0; i < recipients.Count; i++)
            await EnsureNamelessSeerSpawnedForPlayerAsync(recipients[i], instance, run);

        _log($"[mirage] {player.Layout.Id}: Nameless Seer ({npcPath}) spawned at ({pos.X},{pos.Y})");
        await TellAsync(player, InGameText.L(
            "Безымянный Провидец (Nameless Seer) явился у разрушенной цепи — выберите 1 бесплатный уникальный предмет!",
            "The Nameless Seer has appeared by the shattered chain — choose 1 free Unique item!"));
    }

    async Task EnsureNamelessSeerSpawnedForPlayerAsync(Player player, InstanceState instance, MirageRunState run)
    {
        if (player.Closed || player.LeavingArea) return;

        int sx, sy;
        string npcPath;
        bool claimed;
        lock (run.Gate)
        {
            if (!run.SeerSpawned) return;
            if (run.SeerByPlayer.TryGetValue(player, out _)) return;
            sx = run.SeerX;
            sy = run.SeerY;
            npcPath = string.IsNullOrEmpty(run.SeerNpcPath) ? NamelessSeerPrimaryId : run.SeerNpcPath;
            claimed = run.SeerClaimed || instance.HasState(ContentKeyRealmSeer);
        }

        if (Game.Npcs?.Find(npcPath) is not { Supported: true } baseNpc)
        {
            npcPath = npcPath == NamelessSeerPrimaryId ? NamelessSeerFallbackId : NamelessSeerPrimaryId;
            if (Game.Npcs?.Find(npcPath) is not { Supported: true } fallbackNpc) return;
            baseNpc = fallbackNpc;
        }

        StateMachineData? sm = baseNpc.StateMachine;
        if (sm is not null)
        {
            if (sm.IndexOf("spawned") >= 0) sm = sm.Set("spawned", 1);
            if (sm.IndexOf("seen") >= 0) sm = sm.Set("seen", claimed ? 1 : 0);
        }

        var spawnNpc = sm is not null ? baseNpc with { StateMachine = sm } : baseNpc;
        uint npcId = await Game.SpawnNpc(player, spawnNpc, sx, sy, 0f);
        lock (run.Gate)
            run.SeerByPlayer.AddOrUpdate(player, new SourceEncounterState.NpcRef(npcId));

        if (claimed)
            await TransitionSeerForPlayerAsync(player, npcId, baseNpc, npcPath);
    }

    public static List<Item> RollNamelessSeerOffer(
        ItemCatalog catalog,
        UniqueCatalog uniques,
        ItemDrops drops,
        int areaLevel,
        string areaId,
        string leagueId,
        bool hardMode,
        int seed)
    {
        int offerLevel = Math.Clamp(areaLevel > 0 ? areaLevel : 83, 68, 100);
        var rng = new Random(seed == 0 ? 0x53454552 : seed);
        int count = rng.Next(NamelessSeerOfferMin, NamelessSeerOfferMax + 1);
        var context = DropContext.Container(areaId: areaId, leagueId: leagueId, hardMode: hardMode);

        var pool = uniques.All
            .Where(d => drops.IsDropEligibleUnique(d, offerLevel, context)
                && catalog.Find(d.BaseTypeId) is { Supported: true } type
                && ItemDrops.Droppable(type))
            .ToList();

        var result = new List<Item>(count);
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int attempt = 0; attempt < 600 && result.Count < count && pool.Count > 0; attempt++)
        {
            if (drops.PickUnique(pool, rng, offerLevel, context) is not { } def) continue;
            if (seenNames.Contains(def.Name)) continue;
            if (uniques.Create(def with { ItemLevel = (byte)offerLevel }, rng) is not { } item) continue;
            seenNames.Add(def.Name);
            result.Add(item with { Identified = true });
        }

        // Fit strictly inside the 12x11 vendor grid so QuestRewardCatalog.Arrange never throws.
        while (result.Count > 0)
        {
            try
            {
                QuestRewardCatalog.Arrange(result.Select((it, idx) => ((uint)(idx + 1), it)), catalog);
                break;
            }
            catch (InvalidOperationException)
            {
                result.RemoveAt(result.Count - 1);
            }
        }

        return result;
    }

    List<Item> GetOrRollSeerOfferForRun(Player player, InstanceState instance, MirageRunState run)
    {
        lock (run.Gate)
        {
            if (run.SeerOfferedItems is { Count: > 0 } cached)
                return cached;
        }

        int seed = run.SeerOfferSeed;
        if (seed == 0
            && instance.ContentState.TryGetValue(ContentKeyRealmSeerSeed, out var rawSeed)
            && int.TryParse(rawSeed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            seed = parsed;
        }
        if (seed == 0) seed = Random.Shared.Next(1, int.MaxValue);

        string leagueId = player.LeagueModule?.Id ?? "Standard";
        bool hardMode = player.LeagueModule?.HardMode ?? false;
        var rolled = RollNamelessSeerOffer(
            Game.ItemsFor(player),
            Game.UniquesFor(player),
            Game.DropsFor(player),
            run.AreaLevel > 0 ? run.AreaLevel : ResolveAreaLevel(player),
            player.Layout.Id ?? "",
            leagueId,
            hardMode,
            seed);

        lock (run.Gate)
        {
            if (run.SeerOfferedItems is { Count: > 0 } existing)
                return existing;
            run.SeerOfferSeed = seed;
            run.SeerOfferedItems = rolled;
            return rolled;
        }
    }

    async Task<bool> HandleNamelessSeerOptionAsync(NpcOption option, MirageRunState run)
    {
        var player = option.Player;
        if (player.Closed || player.LeavingArea || player.Instance is not { } instance) return false;
        if (!IsNamelessSeerNpcId(option.Npc) || !IsNamelessSeerGiftOption(option)) return false;

        bool spawned;
        lock (run.Gate) spawned = run.SeerSpawned;
        if (!spawned) return false;

        uint npcObjectId;
        string npcPath;
        lock (player.Npcs)
        {
            npcObjectId = player.TalkingTo;
            if (npcObjectId == 0 || !player.Npcs.TryGetValue(npcObjectId, out var talking)
                || !IsNamelessSeerNpcId(talking.Npc.Id))
                return false;
            npcPath = talking.Npc.Id;
        }

        bool alreadyClaimed;
        lock (run.Gate) alreadyClaimed = run.SeerClaimed || instance.HasState(ContentKeyRealmSeer);
        if (alreadyClaimed || !GameEvents.AllowsLoot(player))
        {
            if (Program.GameLogicOrNull is not null)
            {
                try { await Program.WorldOf(player).NpcClose("0x0084 close Nameless Seer dialogue (already claimed)"); }
                catch { /* ignore on disconnected player */ }
            }
            if (alreadyClaimed)
            {
                await TellAsync(player, InGameText.L(
                    "Безымянный Провидец уже даровал вам уникальный предмет в этом Мираже.",
                    "The Nameless Seer has already granted a gift in this Mirage."));
            }
            return true;
        }

        var offered = GetOrRollSeerOfferForRun(player, instance, run);
        if (offered.Count == 0)
        {
            await TellAsync(player, InGameText.L(
                "У Безымянного Провидца нет доступных предметов.",
                "The Nameless Seer has nothing on offer."));
            return true;
        }

        var items = Game.ItemsOf(player);
        var arranged = QuestRewardCatalog.Arrange(offered.Select(i => (items.NewItemId(), i)), Game.ItemsFor(player));
        var active = new ActiveSeerOffer(instance, run, npcObjectId, npcPath, arranged.ToDictionary(i => i.Id));

        lock (player.Npcs)
        {
            if (player.TalkingTo != npcObjectId || player.Sale is not null || run.SeerClaimed || instance.HasState(ContentKeyRealmSeer))
                return true;
            _activeSeerOffers.AddOrUpdate(player, active);
            player.Shop = null;
            player.InNpcTalk = false;
            player.NpcWindowOpen = true;
            Game.CloseBenchState(player);
            player.ModuleWindow = null;
            player.ModuleWindowAnchor = null;
        }

        bool Current() => SeerOfferWindowOpen(player, active);
        var display = arranged.Select(i => i with { Item = i.Item with { ExplicitEmptyPrice = true } }).ToArray();
        await SendPacketIfAsync(
            player,
            InstanceInventories.AddInventory(NamelessSeerOfferTabId, NpcShops.Tab, NpcShops.Manager, display),
            $"0x00c0 Mirage Nameless Seer offer tab 0x{NamelessSeerOfferTabId:x}: {arranged.Count} unique(s)",
            Current);
        await SendPacketIfAsync(
            player,
            InstanceNpcs.Dialogue(npcObjectId, 0, false, [NamelessSeerOfferTabId], [new InstanceNpcs.Choice(0, NamelessSeerWindowTitle)]),
            $"0x008c open {NamelessSeerWindowTitle}",
            Current);
        return true;
    }

    internal async Task<bool> OnSeerBuyPacketAsync(Player player, byte[] bytes)
    {
        if (_disposed != 0) return false;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled || !cfg.EnableSpecialEncounters) return false;
        if (!SeerOfferWindowOpen(player)) return false;
        if (InstanceNpcs.BuyLength(bytes) is null) return true;
        var buy = InstanceNpcs.ReadBuy(bytes);
        if (PlayerInventories.Row(buy.InventoryId) is byte row)
            await TakeNamelessSeerOfferAsync(player, buy.ItemId, row, buy.X, buy.Y);
        return true;
    }

    internal async Task<bool> OnSeerCtrlBuyPacketAsync(Player player, byte[] bytes)
    {
        if (_disposed != 0) return false;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled || !cfg.EnableSpecialEncounters) return false;
        if (!SeerOfferWindowOpen(player)) return false;
        if (InstanceNpcs.CtrlBuyLength(bytes) is null) return true;
        var buy = InstanceNpcs.ReadCtrlBuy(bytes);
        await TakeNamelessSeerOfferAsync(player, buy.ItemId);
        return true;
    }

    async Task TakeNamelessSeerOfferAsync(Player player, uint offerId, byte? destination = null, byte x = 0, byte y = 0)
    {
        if (!_activeSeerOffers.TryGetValue(player, out var active) || player.Instance is not { } instance)
            return;

        await active.Gate.WaitAsync();
        bool gateReleased = false;
        void ReleaseGateOnce() { if (!gateReleased) { gateReleased = true; active.Gate.Release(); } }
        try
        {
            if (!SeerOfferWindowOpen(player, active) || !GameEvents.AllowsLoot(player)) return;
            if (!active.Offers.TryGetValue(offerId, out var offer)) return;

            var outcome = await ClaimNamelessSeerGiftCoreAsync(
                player, instance, active.Run, offer.Item,
                destination, x, y,
                requireWindowOpen: () => SeerOfferWindowOpen(player, active));

            if (outcome is SeerClaimOutcome.None or SeerClaimOutcome.InvalidOffer)
                return;

            lock (player.Npcs)
            {
                if (_activeSeerOffers.TryGetValue(player, out var cur) && ReferenceEquals(cur, active))
                    _activeSeerOffers.Remove(player);
            }
            ReleaseGateOnce();

            if (outcome == SeerClaimOutcome.AlreadyClaimed)
            {
                await TellAsync(player, InGameText.L(
                    "Безымянный Провидец уже даровал свой подарок в этом Мираже.",
                    "The Nameless Seer has already granted a gift in this Mirage."));
                return;
            }

            await SendPacketIfAsync(
                player,
                InstanceItems.InventoryChange(NamelessSeerOfferTabId, ++active.Revision, [.. active.Offers.Keys], [], NpcShops.Manager),
                "0x00bf Mirage Nameless Seer: remaining offers removed",
                () => !player.Closed && !player.LeavingArea && player.TalkingTo == active.NpcObjectId);

            await TransitionNamelessSeerForInstanceAsync(player, active.Run, active.NpcPath);

            if (Program.GameLogicOrNull is not null)
            {
                try { await Program.WorldOf(player).NpcClose("0x0084 close Mirage Nameless Seer dialogue after claim"); }
                catch { /* ignore on disconnected player */ }
            }

            await TellAsync(player, outcome == SeerClaimOutcome.DroppedAtFeet
                ? InGameText.L(
                    "Инвентарь заполнен — подарок Безымянного Провидца сброшен к вашим ногам.",
                    "Inventory full — the Nameless Seer's gift was dropped at your feet.")
                : InGameText.L(
                    "Безымянный Провидец даровал вам уникальный предмет.",
                    "The Nameless Seer grants you a Unique gift."));
        }
        finally
        {
            ReleaseGateOnce();
        }
    }

    /// <summary>
    /// Atomically claims 1 free unique from the Nameless Seer for this Mirage instance.
    /// Commits <c>bs.mirage.seer</c> and inventory placement together inside <see cref="Saves.Atomically"/>
    /// (with rollback on DB failure), or atomically drops at the player's feet when inventory has no free space.
    /// Guarantees single-use with zero duplication or re-claims.
    /// </summary>
    internal async Task<SeerClaimOutcome> ClaimNamelessSeerGiftCoreAsync(
        Player player,
        InstanceState instance,
        MirageRunState run,
        Item offeredItem,
        byte? destination,
        byte x,
        byte y,
        Func<bool>? requireWindowOpen = null)
    {
        lock (run.Gate)
        {
            if (run.SeerClaimed || instance.HasState(ContentKeyRealmSeer))
                return SeerClaimOutcome.AlreadyClaimed;
        }

        var items = Game.ItemsOf(player);
        var item = offeredItem with { Price = [] };
        byte row = destination ?? PlayerInventories.MainInventory;
        bool expanded = Game.ExpandedInventoryGranted(player);
        bool dropAtFeet = false;

        if (destination is null)
        {
            if (Game.ShapeOf(item) is not { } shape) return SeerClaimOutcome.InvalidOffer;
            var cell = items.FreeCell(row, shape.Width, shape.Height, Game.ShapeOf);
            if (cell is null && expanded)
            {
                row = PlayerInventories.ExpandedInventory;
                cell = items.FreeCell(row, shape.Width, shape.Height, Game.ShapeOf);
            }
            if (cell is { } at)
            {
                (x, y) = at;
            }
            else
            {
                dropAtFeet = true;
            }
        }

        if (!dropAtFeet)
        {
            bool alreadyTaken = false;
            var itemLimits = PlayerInventories.ResolveStackLimits(item, Game.ShapeOf);

            PlayerInventories.Placement? Claim()
            {
                lock (player.Npcs)
                {
                    if (requireWindowOpen is not null && !requireWindowOpen()) return null;
                    if (instance.HasState(ContentKeyRealmSeer))
                    {
                        alreadyTaken = true;
                        return null;
                    }
                    return RunAtomicWithStateGuard(instance, ContentKeyRealmSeer, ClaimPlaceOnly, static p => p is not null);
                }
            }

            PlayerInventories.Placement? ClaimPlaceOnly()
            {
                if (row == PlayerInventories.Cursor)
                {
                    if (items.Items(row).Count != 0)
                        return null;
                    var placed = items.Add(row, 0, 0, item);
                    return new PlayerInventories.Placement(row, placed, placed, null);
                }
                return items.PlaceIncoming(row, x, y, item, Game.ShapeOf, out _, itemLimits, expanded,
                    allowDisplace: row is not (PlayerInventories.MainInventory or PlayerInventories.ExpandedInventory));
            }

            bool claimed = await Game.ClaimNpcItemAt(player, item, row, x, y, Claim);
            if (alreadyTaken)
            {
                lock (run.Gate) run.SeerClaimed = true;
                return SeerClaimOutcome.AlreadyClaimed;
            }
            if (claimed)
            {
                lock (run.Gate) run.SeerClaimed = true;
                return SeerClaimOutcome.ClaimedToInventory;
            }
            // If explicit click destination failed (e.g. player's cursor or slot occupied), do not silently drop unless quick-claim.
            if (destination is not null)
                return SeerClaimOutcome.None;
            dropAtFeet = true;
        }

        // Full inventory safe fallback: atomically consume Seer gift & drop unique at player's feet.
        bool consumedForDrop = RunAtomicWithStateGuard(
            instance,
            ContentKeyRealmSeer,
            () => requireWindowOpen is null || requireWindowOpen(),
            static ok => ok);

        if (!consumedForDrop)
        {
            if (instance.HasState(ContentKeyRealmSeer))
            {
                lock (run.Gate) run.SeerClaimed = true;
                return SeerClaimOutcome.AlreadyClaimed;
            }
            return SeerClaimOutcome.None;
        }

        lock (run.Gate) run.SeerClaimed = true;

        var pos = player.Walk.Position(Game.AreaTime(player));
        var spot = FindNearbyWalkable(player.Layout, pos.X, pos.Y, 0, 0);
        var prepared = GameEvents.PrepareGroundItem(player, item);
        var ground = new WorldItemObject(spot.X, spot.Y, prepared);
        uint dropId = instance.Ground.Add(ground, player, shared: false);
        if (dropId != 0)
            await Game.SendGroundItem(player, dropId, ground, "Mirage Nameless Seer gift (inventory full)", justDropped: true);
        return SeerClaimOutcome.DroppedAtFeet;
    }

    async Task TransitionNamelessSeerForInstanceAsync(Player primary, MirageRunState run, string npcPath)
    {
        var baseNpc = Game.Npcs?.Find(npcPath);
        var recipients = CollectInstancePlayers(primary);
        for (int i = 0; i < recipients.Count; i++)
        {
            var member = recipients[i];
            uint npcId = 0;
            lock (run.Gate)
            {
                if (run.SeerByPlayer.TryGetValue(member, out var nRef))
                    npcId = nRef.Id;
            }
            if (npcId != 0 && baseNpc is not null)
                await TransitionSeerForPlayerAsync(member, npcId, baseNpc, npcPath);
        }
    }

    async Task TransitionSeerForPlayerAsync(Player player, uint npcId, NpcCatalog.Npc baseNpc, string npcPath)
    {
        if (player.Closed || player.LeavingArea || npcId == 0 || baseNpc.Components is null) return;
        int transIdx = baseNpc.Components.ToList().IndexOf("Transitionable");
        int smIdx = baseNpc.Components.ToList().IndexOf("StateMachine");

        var previous = Program.ViewOf.Value;
        Program.ViewOf.Value = player;
        try
        {
            if (transIdx >= 0)
            {
                var pkt = InstanceEntities.TransitionableUpdate(npcId, (byte)transIdx, 2);
                if (PacketSink is { } sink) await sink(player, pkt, $"0x02bc Nameless Seer 0x{npcId:x} Transitionable=2");
                await Game.SendWorldRecord(player, npcId, pkt, $"0x02bc Nameless Seer 0x{npcId:x} Transitionable=2");
            }
            if (smIdx >= 0 && baseNpc.StateMachine is { } sm && sm.IndexOf("seen") >= 0)
            {
                var nextSm = sm.IndexOf("spawned") >= 0 ? sm.Set("spawned", 1).Set("seen", 1) : sm.Set("seen", 1);
                var pkt = InstanceEntities.StateMachineUpdate(npcId, (byte)smIdx, nextSm);
                if (PacketSink is { } sink) await sink(player, pkt, $"0x02bc Nameless Seer 0x{npcId:x} seen=1");
                await Game.SendWorldRecord(player, npcId, pkt, $"0x02bc Nameless Seer 0x{npcId:x} seen=1");
            }
        }
        finally
        {
            Program.ViewOf.Value = previous;
        }
    }

    // =========================================================================
    // 2. REFLECTING MIST (Wish for Reflection — MapModWishReflectingMist)
    // =========================================================================

    async Task SpawnReflectingMistForRunAsync(
        Player player,
        InstanceState instance,
        MirageRunState run,
        int chainX,
        int chainY,
        IReadOnlyList<(int X, int Y)> usedSpots,
        bool[]? reach,
        Random rng)
    {
        if (player.Closed || player.LeavingArea) return;
        if (QuestObjectTypes.Find(ReflectingMistObjectId) is not { } info)
        {
            _log("[mirage] Reflecting Mist object type missing from QuestObjectTypes; skipping.");
            return;
        }
        if (GetRegisterCache().ReflectingMistStateMachine is not { } sm
            || !QuestObject.CanSerialize(info.Components, haveStateMachine: true))
        {
            _log("[mirage] Reflecting Mist StateMachine could not be serialized; skipping.");
            return;
        }

        lock (run.Gate)
        {
            if (run.ReflectingMistSpawned) return;
        }

        var pos = FindSpacedMainMapCell(
            player.Layout, chainX, chainY,
            minDist: 7, maxDist: 16,
            usedSpots, minAvoidDist: 6,
            reach, angleSeed: rng.Next(360), minClearanceRadius: 3);

        uint mistId = player.TakeObjectId();
        lock (run.Gate)
        {
            if (run.ReflectingMistSpawned) return;
            run.ReflectingMistSpawned = true;
            run.ReflectingMistObjectId = mistId;
            run.ReflectingMistX = pos.X;
            run.ReflectingMistY = pos.Y;
        }

        instance.ContentState[ContentKeyRealmMistPos] = $"{pos.X},{pos.Y}|{mistId}";

        var obj = new QuestObject(pos.X, pos.Y, info.Components, Rotation: 0f, Model: info.OwnModel ? null : info.AnimatedModel)
        {
            Awake = true,
            StateMachine = sm,
            InteractionFlags = 1,
        };
        await Game.SendWorldCreate(
            player,
            mistId,
            () => InstanceEntities.CreateObject(mistId, InstanceEntities.ObjectTypeHash(ReflectingMistObjectId), obj.Blob()),
            $"0x02bb Mirage Reflecting Mist 0x{mistId:x} at ({pos.X},{pos.Y})",
            wake: true);

        _log($"[mirage] {player.Layout.Id}: Reflecting Mist spawned at ({pos.X},{pos.Y})");
        await TellAsync(player, InGameText.L(
            "Отражающий Туман (Reflecting Mist) возник у разрушенной цепи — отразите бижутерию или получите сферу Тумана!",
            "A Reflecting Mist has manifested by the shattered chain — reflect mirrored Jewellery or claim a Reflective Mist!"));
    }

    static InventoryItem[] LoadMirageReflections(Player player, InstanceState instance)
    {
        if (!instance.ContentState.TryGetValue(ContentKeyRealmMistPair, out var saved) || string.IsNullOrEmpty(saved))
            return [];
        try
        {
            var catalog = Game.ItemsFor(player);
            var parsed = JsonSerializer.Deserialize<CharacterSaves.SavedPlacement[]>(saved, SpecialJson);
            if (parsed is null || parsed.Length == 0) return [];
            var result = new InventoryItem[parsed.Length];
            for (int i = 0; i < parsed.Length; i++)
                result[i] = new InventoryItem(parsed[i].Id, parsed[i].X, parsed[i].Y, CharacterSaves.FromSaved(parsed[i].Item, catalog));
            return result;
        }
        catch
        {
            return [];
        }
    }

    bool IsReflectingMistOpen(Player player, MirageRunState run)
    {
        if (player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0)
            return false;
        if (player.Instance is not { } instance || !GameEvents.AllowsLoot(player)) return false;
        if (player.ModuleWindow != MirageReflectionWindowKey) return false;
        if (!instance.HasState(MistInventoryKey(player)) || instance.HasState(ContentKeyRealmMist)) return false;

        int mx, my;
        bool valid;
        lock (run.Gate)
        {
            valid = run.ReflectingMistSpawned && !run.ReflectingMistSpent && run.ReflectingMistObjectId != 0;
            mx = run.ReflectingMistX;
            my = run.ReflectingMistY;
        }
        if (!valid) return false;
        int size = QuestObjectTypes.Find(ReflectingMistObjectId)?.Size ?? ObjectInteractReach;
        int reach = Math.Max(size, ObjectInteractReach) + 6;
        var pos = player.Walk.Position(Game.AreaTime(player));
        long dx = pos.X - mx;
        long dy = pos.Y - my;
        return dx * dx + dy * dy <= (long)reach * reach;
    }

    async Task<bool> HandleReflectingMistUseAsync(Player player, MirageRunState run, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0)
            return true;
        if (player.Instance is not { } instance) return true;

        int mx, my;
        bool spent;
        lock (run.Gate)
        {
            spent = run.ReflectingMistSpent || instance.HasState(ContentKeyRealmMist);
            mx = run.ReflectingMistX;
            my = run.ReflectingMistY;
        }
        if (spent) return true;

        int size = QuestObjectTypes.Find(ReflectingMistObjectId)?.Size ?? ObjectInteractReach;
        if (!Game.TryBeginObjectWalk(player, requestedAt, mx, my, Math.Max(size, ObjectInteractReach), out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0 || !ReferenceEquals(player.Instance, instance))
            return true;

        if (instance.HasState(ContentKeyRealmMist) || !GameEvents.AllowsLoot(player)) return true;

        var here = player.Walk.Position(Game.AreaTime(player));
        player.ModuleWindow = MirageReflectionWindowKey;
        player.ModuleWindowAnchor = (MirageReflectionWindowKey, here.X, here.Y);

        if (instance.SetState(MistInventoryKey(player)))
        {
            var choices = LoadMirageReflections(player, instance);
            await SendPacketAsync(
                player,
                InstanceInventories.AddInventory(
                    LakeInventoryId,
                    new InstanceInventories.Slot(26, 0x33, 2, 1),
                    items: choices,
                    flags: choices.Length == 0 ? (byte)0 : InstanceInventories.FlagNotWritable),
                "0x00c0 Mirage LakeCraftingInventory");
        }
        await SendPacketAsync(player, InstanceWaypoints.OpenUi(LakeUiKind, LakeInventoryId), "0x007b Mirage LakeCraftingWindow");
        return true;
    }

    /// <summary>
    /// Generates a native Reflecting Mist mirrored jewellery pair using LocalExile v0.11.0
    /// <see cref="ItemRolls.Reflect"/> (<see cref="ItemRolls.ReflectHalf"/>).
    /// </summary>
    public static (Item Kept, Item Copy)? BuildReflectingMistPair(ItemCatalog catalog, ItemRolls rolls, int areaLevel, Random rng)
    {
        int offerLevel = Math.Clamp(areaLevel > 0 ? areaLevel : 83, 68, 100);
        var pool = catalog.All
            .Where(t => t.Supported
                && t.Class is "Ring" or "Amulet"
                && t.DropLevel <= offerLevel
                && t.CanBeMirrored
                && !t.Unmodifiable
                && !t.Components.Contains("Sockets")
                && ItemDrops.Droppable(t))
            .ToArray();
        if (pool.Length == 0) return null;

        for (int attempt = 0; attempt < 24; attempt++)
        {
            var type = ItemDrops.PickLevelWeighted(pool, offerLevel, rng);
            var rare = rolls.Roll(ItemCatalog.Create(type) with { ItemLevel = (byte)offerLevel }, ItemRarity.Rare, rng) with { Identified = true };
            if (rolls.ReflectRefusal(rare) is not null) continue;
            return rolls.Reflect(rare, rng);
        }
        return null;
    }

    internal async Task<bool> OnLakeRulesetActionAsync(Player player, ReadOnlyMemory<byte> payload)
    {
        if (_disposed != 0) return false;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled || !cfg.EnableSpecialEncounters) return false;
        if (player.Instance is not { } instance || !_mirageRuns.TryGetValue(instance, out var run))
            return false;

        // InstanceRulesets.ReadAction strips opcode (2B) + row (1B) + compact-uint len (1B), leaving [subtype=0, u32 LE invId].
        if (payload.Length < 5 || payload.Span[0] != 0) return false;
        if (BinaryPrimitives.ReadUInt32LittleEndian(payload.Span.Slice(1, 4)) != LakeInventoryId) return false;

        if (!IsReflectingMistOpen(player, run)) return true;
        if (instance.ContentState.ContainsKey(ContentKeyRealmMistPair) || instance.HasState(ContentKeyRealmMist))
            return true;
        if (Game.ItemsOf(player).Items(PlayerInventories.Cursor).Count != 0)
            return true;

        var rng = Game.AreaRng(player);
        var catalog = Game.ItemsFor(player);
        byte offerLevel = (byte)Math.Clamp(run.AreaLevel > 0 ? run.AreaLevel : ResolveAreaLevel(player), 68, 100);

        // 25% canonical chance: Reflecting Mist collapses directly into a Reflective Mist currency orb.
        if (catalog.ById(ReflectingMistCurrencyId) is { Supported: true } mistType && rng.Next(4) == 0)
        {
            bool spent = RunAtomicWithStateGuard(instance, ContentKeyRealmMist, static () => true, static ok => ok);
            if (!spent) return true;

            uint mistObjId;
            lock (run.Gate)
            {
                run.ReflectingMistSpent = true;
                mistObjId = run.ReflectingMistObjectId;
            }

            var location = player.Walk.Position(Game.AreaTime(player));
            var spot = FindNearbyWalkable(player.Layout, location.X, location.Y, 0, 0);
            var ground = new WorldItemObject(spot.X, spot.Y, ItemCatalog.Create(mistType) with { ItemLevel = offerLevel, StackSize = 1 });
            uint dropId = instance.Ground.Add(ground, player, shared: false);
            if (dropId != 0)
                await Game.SendGroundItem(player, dropId, ground, "Mirage Reflecting Mist currency", justDropped: true);

            await CloseReflectingMistUiAsync(player, leaving: false);
            if (mistObjId != 0)
                await Game.SendWorldDestroy(player, mistObjId, "Mirage Reflecting Mist spent (currency)");
            await TellAsync(player, InGameText.L(
                "Отражающий Туман воплотился в сферу Reflective Mist!",
                "The Reflecting Mist condensed into a Reflective Mist currency!"));
            return true;
        }

        // 75% canonical outcome: roll a Rare Ring/Amulet and mirror it via native ItemRolls.Reflect (ReflectHalf).
        var rolls = Game.RollsFor(player);
        if (BuildReflectingMistPair(catalog, rolls, offerLevel, rng) is not var (first, second))
            return true;

        var inv = Game.ItemsOf(player);
        CharacterSaves.SavedPlacement[] pair =
        [
            new(inv.NewItemId(), 0, 0, CharacterSaves.ToSaved(first, catalog.Mods)),
            new(inv.NewItemId(), 1, 0, CharacterSaves.ToSaved(second, catalog.Mods)),
        ];
        if (!instance.ContentState.TryAdd(ContentKeyRealmMistPair, JsonSerializer.Serialize(pair, SpecialJson)))
            return true;

        await SendPacketAsync(
            player,
            InstanceItems.InventoryChange(LakeInventoryId, 1, [], LoadMirageReflections(player, instance)),
            "0x00bf Mirage Reflecting Mist mirrored pair");
        await SendPacketAsync(
            player,
            InstanceInventories.InventoryPermissions(LakeInventoryId, notWritable: true),
            "0x00c2 Mirage Reflecting Mist select one reflection");
        return true;
    }

    internal Task<bool> OnReflectingMistInventoryPickAsync(Player player, InstanceItems.PickUpItem pick)
    {
        if (_disposed != 0 || pick.InventoryId != LakeInventoryId) return FalseTask;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled || !cfg.EnableSpecialEncounters) return FalseTask;
        if (player.Instance is not { } instance || !_mirageRuns.TryGetValue(instance, out var run))
            return FalseTask;
        return HandleChooseMirageReflectionPacketAsync(player, instance, run, pick.ItemId, quick: false);
    }

    internal Task<bool> OnReflectingMistQuickPickAsync(Player player, byte[] bytes)
    {
        if (_disposed != 0 || bytes.Length != 12 || bytes[11] != 0) return FalseTask;
        if (BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(7)) != LakeInventoryId) return FalseTask;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled || !cfg.EnableSpecialEncounters) return FalseTask;
        if (player.Instance is not { } instance || !_mirageRuns.TryGetValue(instance, out var run))
            return FalseTask;
        uint itemId = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(2));
        return HandleChooseMirageReflectionPacketAsync(player, instance, run, itemId, quick: true);
    }

    async Task<bool> HandleChooseMirageReflectionPacketAsync(Player player, InstanceState instance, MirageRunState run, uint itemId, bool quick)
    {
        if (!IsReflectingMistOpen(player, run)) return true;
        await ChooseMirageReflectionCoreAsync(player, instance, run, itemId, quick);
        return true;
    }

    internal async Task<MistPickOutcome> ChooseMirageReflectionCoreAsync(
        Player player,
        InstanceState instance,
        MirageRunState run,
        uint itemId,
        bool quick)
    {
        if (instance.HasState(ContentKeyRealmMist))
        {
            lock (run.Gate) run.ReflectingMistSpent = true;
            return MistPickOutcome.AlreadySpent;
        }

        var pair = LoadMirageReflections(player, instance);
        var pick = pair.FirstOrDefault(i => i.Id == itemId);
        if (pick is null) return MistPickOutcome.InvalidItem;

        var items = Game.ItemsOf(player);
        if (items.Items(PlayerInventories.Cursor).Count != 0) return MistPickOutcome.None;

        byte row = quick ? PlayerInventories.MainInventory : PlayerInventories.Cursor;
        var cell = items.FreeCell(row, 1, 1, Game.ShapeOf);
        if (cell is null && quick && Game.ExpandedInventoryGranted(player))
        {
            row = PlayerInventories.ExpandedInventory;
            cell = items.FreeCell(row, 1, 1, Game.ShapeOf);
        }

        InventoryItem? received = null;
        bool dropAtFeet = false;
        if (cell is { } at)
        {
            received = RunAtomicWithStateGuard(
                instance,
                ContentKeyRealmMist,
                () => items.Add(row, at.X, at.Y, pick.Item),
                static added => added is not null);
            if (received is null)
                return instance.HasState(ContentKeyRealmMist) ? MistPickOutcome.AlreadySpent : MistPickOutcome.None;
        }
        else if (quick)
        {
            // Full inventory fallback on quick-pick: atomically consume Mist & drop selected reflection at feet
            bool spent = RunAtomicWithStateGuard(instance, ContentKeyRealmMist, static () => true, static ok => ok);
            if (!spent)
                return instance.HasState(ContentKeyRealmMist) ? MistPickOutcome.AlreadySpent : MistPickOutcome.None;
            dropAtFeet = true;
        }
        else
        {
            await TellAsync(player, InGameText.L(
                "Недостаточно места в инвентаре для отражённого предмета.",
                "Not enough room in your inventory for this reflected item."));
            return MistPickOutcome.None;
        }

        uint mistObjId;
        lock (run.Gate)
        {
            run.ReflectingMistSpent = true;
            mistObjId = run.ReflectingMistObjectId;
        }
        instance.ContentState.TryRemove(ContentKeyRealmMistPair, out _);

        // Clear both reflection slots first so the native client cannot re-request the other half.
        await SendPacketAsync(
            player,
            InstanceItems.InventoryChange(LakeInventoryId, 2, [.. pair.Select(i => i.Id)], []),
            "0x00bf clear Mirage reflections");
        await CloseReflectingMistUiAsync(player, leaving: false);

        if (dropAtFeet)
        {
            var pos = player.Walk.Position(Game.AreaTime(player));
            var spot = FindNearbyWalkable(player.Layout, pos.X, pos.Y, 0, 0);
            var ground = new WorldItemObject(spot.X, spot.Y, GameEvents.PrepareGroundItem(player, pick.Item));
            uint dropId = instance.Ground.Add(ground, player, shared: false);
            if (dropId != 0)
                await Game.SendGroundItem(player, dropId, ground, "Mirage Reflecting Mist item (inventory full)", justDropped: true);
        }
        else if (received is not null)
        {
            await SendPacketAsync(
                player,
                InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), items.NextRevision(row), [], [received]),
                "0x00bf keep Mirage reflection");
            await GameEvents.RunInventoryChanged(player, row);
        }

        if (mistObjId != 0)
            await Game.SendWorldDestroy(player, mistObjId, "Mirage Reflecting Mist spent");

        return dropAtFeet ? MistPickOutcome.DroppedAtFeet : MistPickOutcome.PickedToInventory;
    }

    internal Task<bool> OnReflectingMistClosePacketAsync(Player player, byte[] bytes)
    {
        if (_disposed != 0 || bytes.Length < InstanceBench.CloseLength) return FalseTask;
        if (InstanceBench.ReadClose(bytes).UiKind != LakeUiKind) return FalseTask;
        if (player.ModuleWindow != MirageReflectionWindowKey) return FalseTask;
        return CloseReflectingMistUiAsync(player, leaving: false);
    }

    async Task<bool> CloseReflectingMistUiAsync(Player player, bool leaving)
    {
        if (player.Instance is not { } instance) return false;
        bool hadWindow = player.ModuleWindow == MirageReflectionWindowKey;
        if (hadWindow)
        {
            player.ModuleWindow = null;
            player.ModuleWindowAnchor = null;
        }
        bool hadInv = instance.ClearState(MistInventoryKey(player));
        if (hadInv && !leaving && !player.Closed)
            await SendPacketAsync(player, InstanceInventories.RemoveInventory(LakeInventoryId), "0x00c1 close Mirage Reflection");
        return hadWindow || hadInv;
    }

    // =========================================================================
    // 3. MINIBOSS RIDAN (Afarud Commander on Final Astral Chain)
    // =========================================================================

    public static bool ShouldSpawnRidanOnFinalChain(MirageRestoredConfig cfg, MirageWishDefinition? wish, Random rng)
    {
        if (wish?.ExtraStats.ContainsKey(Stat.MapContainsFaridunMiniboss) == true)
            return true;
        double chance = Math.Clamp(cfg.RidanBossChancePct, MirageRestoredConfig.MinChancePct, MirageRestoredConfig.MaxChancePct);
        if (chance >= 100.0) return true;
        if (chance <= 0.0) return false;
        return rng.NextDouble() * 100.0 < chance;
    }

    public static Dictionary<uint, int> BuildRidanMinibossSpawnStats(int areaLevel, IReadOnlyDictionary<int, int>? lifeScalingByLevel, bool empoweredByWish)
    {
        int lvl = Math.Clamp(areaLevel, 1, 100);
        var stats = new Dictionary<uint, int>(6)
        {
            [Stat.MaximumLifePlusPct] = empoweredByWish ? 125 : 85,
            [Stat.DamagePlusPct] = empoweredByWish ? 45 : 30,
            [Stat.AttackSpeedPlusPct] = 15,
            [Stat.BaseCastSpeedPlusPct] = 15,
        };
        if (lifeScalingByLevel is not null && lifeScalingByLevel.TryGetValue(lvl, out int moreLife) && moreLife > 0)
            stats[MonsterModCatalog.EncounterLifeStat] = moreLife;
        return stats;
    }

    async Task SpawnRidanMinibossAsync(
        Player player,
        MirageRunState run,
        MirageRestoredConfig cfg,
        int chainX,
        int chainY,
        byte level,
        bool[]? reach,
        Random rng)
    {
        var wish = run.Wish;
        if (!ShouldSpawnRidanOnFinalChain(cfg, wish, rng))
            return;

        bool empowered = wish?.ExtraStats.ContainsKey(Stat.MapContainsFaridunMiniboss) == true;
        var pos = FindSpacedMainMapCell(
            player.Layout, chainX, chainY,
            minDist: 6, maxDist: 14,
            [(chainX, chainY)], minAvoidDist: 5,
            reach, angleSeed: rng.Next(360), minClearanceRadius: 2);

        uint ridanId = await TrySpawnSingleMonsterAsync(player, WildBossId, level, MonsterRarity.Unique, pos.X, pos.Y, reach);
        if (ridanId == 0) return;

        lock (run.Gate)
        {
            run.RidanMonsterId = ridanId;
            run.RidanSpawned = true;
            run.RidanEmpoweredByWish = empowered;
        }

        // Spawn Ridan's elite Afarud escort from verified FaridunOverworldMinibossPack
        int escortCount = empowered ? 4 : 2;
        int spawnedEscorts = await SpawnPackVarietiesAtAsync(player, FaridunMinibossPackId, pos.X, pos.Y, level, escortCount, rng, reach);
        if (spawnedEscorts == 0)
            await SpawnAfarudPackAtAsync(player, pos.X, pos.Y, level, rng, reach);

        if (empowered && ResolveTextAudioRow(AudioVarashtaMinibossId).HasValue)
        {
            var recipients = CollectInstancePlayers(player);
            for (int i = 0; i < recipients.Count; i++)
                await SendMirageTextAudioAsync(recipients[i], 0, VarashtaNpcId, AudioVarashtaMinibossId, "0x01c7 Varashta: Ridan miniboss");
        }

        _log($"[mirage] {player.Layout.Id}: Ridan, Afarud Commander spawned at ({pos.X},{pos.Y}) [empowered={empowered}, escort={spawnedEscorts}]");
    }

    public static void RollRidanMinibossDrops(
        ItemCatalog items,
        UniqueCatalog? uniques,
        MirageRestoredConfig cfg,
        bool empoweredByWish,
        byte ilvl,
        Random rng,
        List<ItemDrops.Drop> drops)
    {
        // Elevated Restored Maraketh unique roll (50% base, 75% under Wish for Rust, scaled by AfarudUniqueDropMultiplier * RewardMultiplier)
        if (cfg.AfarudUniqueDropMultiplier > 0.0)
        {
            double baseUniqueChance = empoweredByWish ? 0.75 : 0.50;
            double chance = Math.Clamp(baseUniqueChance * cfg.AfarudUniqueDropMultiplier * cfg.RewardMultiplier, 0.0, 1.0);
            if (chance >= 1.0 || rng.NextDouble() < chance)
            {
                if (TryRollCanonicalMirageUnique(items, uniques, restoredMarakethPool: true, ilvl, rng) is { } mDrop)
                    drops.Add(mDrop);
            }
        }

        // Elevated Coin of Skill / Coin of Restoration / Coin of Desecration bonus drops
        if (cfg.WishCoinsDropMultiplier > 0.0)
        {
            double firstCoinChance = empoweredByWish
                ? 1.0
                : Math.Clamp(0.75 * cfg.WishCoinsDropMultiplier * cfg.RewardMultiplier, 0.0, 1.0);
            if (firstCoinChance >= 1.0 || rng.NextDouble() < firstCoinChance)
            {
                string coinId = RidanCoinPool[rng.Next(RidanCoinPool.Length)];
                if (items.ById(coinId) is { Supported: true } coinType)
                    drops.Add(new ItemDrops.Drop(ItemCatalog.Create(coinType) with { ItemLevel = ilvl }, coinType));
            }

            if (empoweredByWish)
            {
                double extraCoinChance = Math.Clamp(0.35 * cfg.WishCoinsDropMultiplier * cfg.RewardMultiplier, 0.0, 1.0);
                if (extraCoinChance >= 1.0 || rng.NextDouble() < extraCoinChance)
                {
                    string coinId = RidanCoinPool[rng.Next(RidanCoinPool.Length)];
                    if (items.ById(coinId) is { Supported: true } coinType)
                        drops.Add(new ItemDrops.Drop(ItemCatalog.Create(coinType) with { ItemLevel = ilvl }, coinType));
                }
            }
        }
    }

    async Task SendPacketIfAsync(Player player, byte[] bytes, string? log, Func<bool> still)
    {
        if (!still()) return;
        if (PacketSink is { } sink)
            await sink(player, bytes, log);
        await Program.Send(player, bytes, log, still: still);
    }
}
