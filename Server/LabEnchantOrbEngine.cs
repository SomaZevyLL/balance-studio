using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record LabEnchantApplyResult(
    bool Ok,
    Item? Result,
    LabEnchantEntry? Chosen,
    string? RefusalReason,
    ushort? ErrorCode);

/// <summary>
/// Server-side engine for native CurrencyLabyrinthEnchant (right-click -> left-click via 0x0071 / GameEvents.CurrencyUse)
/// and configurable Labyrinth / Izaro / Chest / Global drop sources.
/// Strictly zero-allocation on disabled or non-target hot paths.
/// </summary>
public sealed class LabEnchantOrbEngine : IDisposable
{
    public const ushort ItemErrorWrongBaseType = 0x04F2;
    public const ushort ItemErrorFailedToGenerateMod = 0x04E0;
    internal const string IzaroChestsStateKey = "Labyrinth/IzaroChests";
    internal const string IzaroReliquaryType = "Metadata/Chests/Labyrinth/LabyrinthTrinketChest";

    sealed record SavedIzaroChest(uint Id, string Type, int X, int Y, float Rotation, bool Opened);

    sealed class IzaroChestWatchState
    {
        public readonly object Gate = new();
        public bool Initialized;
        public string? LastJson;
        public readonly HashSet<string> CheckedKeys = new(StringComparer.Ordinal);
    }

    static readonly byte[] EquippedGemRows =
    [
        PlayerInventories.Weapon1,
        PlayerInventories.Offhand1,
        PlayerInventories.BodyArmour,
        PlayerInventories.Helmet,
        PlayerInventories.Gloves,
        PlayerInventories.Boots,
        PlayerInventories.Ring1,
        PlayerInventories.Ring2,
        PlayerInventories.Ring3,
        PlayerInventories.Amulet,
        PlayerInventories.Belt,
    ];

    readonly BalanceStudioState _state;
    readonly LabEnchantCatalogBridge _catalog;
    readonly Action<string> _log;
    readonly uint _orbTypeHash;
    readonly ConditionalWeakTable<InstanceState, HashSet<uint>> _seenKills = new();
    readonly ConditionalWeakTable<InstanceState, IzaroChestWatchState> _izaroChestWatches = new();

    IDisposable? _currencyUseSub;
    IDisposable? _mirroredCurrencyUseSub;
    IDisposable? _dropsSub;
    IDisposable? _chestDropsSub;
    IDisposable? _areaTickSub;
    int _disposed;

    public LabEnchantOrbEngine(BalanceStudioState state, LabEnchantCatalogBridge catalog, Action<string> log)
    {
        _state = state;
        _catalog = catalog;
        _log = log;
        _orbTypeHash = catalog.OrbTypeHash;
    }

    public LabEnchantCatalogBridge Catalog => _catalog;

    public void Register(string ownerId)
    {
        if (_disposed != 0) return;
        _currencyUseSub ??= GameEvents.CurrencyUse.Add(ownerId, OnCurrencyUse);
        _mirroredCurrencyUseSub ??= GameEvents.MirroredCurrencyUse.Add(ownerId, OnMirroredCurrencyUse);
        _dropsSub ??= GameEvents.Drops.Add(ownerId, OnDrops);
        _chestDropsSub ??= GameEvents.ChestDrops.Add(ownerId, OnChestDrops);
        _areaTickSub ??= GameEvents.AreaTick.Add(ownerId, BindLabyrinthChestWatch);
    }

    internal ModerationStore? Moderation { get; set; }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _currencyUseSub?.Dispose();
        _currencyUseSub = null;
        _mirroredCurrencyUseSub?.Dispose();
        _mirroredCurrencyUseSub = null;
        _dropsSub?.Dispose();
        _dropsSub = null;
        _chestDropsSub?.Dispose();
        _chestDropsSub = null;
        _areaTickSub?.Dispose();
        _areaTickSub = null;
    }

    internal Task OnCurrencyUse(CurrencyUseContext ctx)
    {
        if (_disposed != 0) return Task.CompletedTask;
        var cfg = _state.Current.EffectiveLabEnchantOrb;
        if (!cfg.Enabled) return Task.CompletedTask;
        uint orbHash = _orbTypeHash;
        if (orbHash == 0 || ctx.Currency.TypeHash != orbHash) return Task.CompletedTask;
        return HandleCurrencyUseAsync(ctx, cfg);
    }

    // Zero-allocation fast path when disabled or when any other currency is used on a mirrored item.
    internal Task OnMirroredCurrencyUse(CurrencyUseContext ctx)
    {
        if (_disposed != 0) return Task.CompletedTask;
        var cfg = _state.Current.EffectiveLabEnchantOrb;
        if (!cfg.Enabled) return Task.CompletedTask;
        uint orbHash = _orbTypeHash;
        if (orbHash == 0 || ctx.Currency.TypeHash != orbHash) return Task.CompletedTask;

        ctx.Refusal = "mirrored";
        ctx.ErrorCode = InstanceItems.ItemErrorItemMirrored;
        if (!ctx.Preview)
            return NotifyRefusalAsync(ctx.Player, "mirrored");
        return Task.CompletedTask;
    }

    async Task HandleCurrencyUseAsync(CurrencyUseContext ctx, LabEnchantOrbConfig cfg)
    {
        var catalog = Game.ItemsFor(ctx.Player);
        HashSet<string>? skillKeys = null;
        if (cfg.EquippedSkillBiasMultiplier > 1.0 + 1e-6)
            skillKeys = CollectEquippedSkillKeys(ctx.Player, catalog);

        var applied = TryApplyEnchant(catalog, ctx.Target, cfg, ctx.Random, skillKeys);
        if (!applied.Ok || applied.Result is null)
        {
            ctx.Refusal = applied.RefusalReason ?? "refused";
            ctx.ErrorCode = applied.ErrorCode ?? ItemErrorWrongBaseType;
            if (!ctx.Preview)
                await NotifyRefusalAsync(ctx.Player, applied.RefusalReason ?? "refused").ConfigureAwait(false);
            return;
        }

        ctx.Result = applied.Result;
        if (!ctx.Preview && cfg.AnnounceRollInChat && applied.Chosen is { } chosen)
        {
            try
            {
                await Program.PlayerOf(ctx.Player).Tell(
                    $"[Lab Enchant] {chosen.Description} ({chosen.SlotKey} / {chosen.Tier})").ConfigureAwait(false);
            }
            catch
            {
                // Ignore chat delivery errors on disconnected test players.
            }
        }
    }

    static async Task NotifyRefusalAsync(Player player, string reason)
    {
        bool ru = InGameText.IsRu;
        string message = reason switch
        {
            "mirrored" => InGameText.L(ru,
                "[Lab Enchant] Нельзя зачаровать отражённый предмет.",
                "[Lab Enchant] Cannot enchant a mirrored item."),
            "corrupted" => InGameText.L(ru,
                "[Lab Enchant] Осквернённые предметы отключены в настройках Сферы Лабиринта.",
                "[Lab Enchant] Corrupted items are disabled in Lab Enchant Orb settings."),
            "slot_disabled" => InGameText.L(ru,
                "[Lab Enchant] Этот слот экипировки отключён в настройках Сферы Лабиринта.",
                "[Lab Enchant] This equipment slot is disabled in Lab Enchant Orb settings."),
            "wrong_slot" => InGameText.L(ru,
                "[Lab Enchant] Сфера применяется только к шлему, перчаткам, ботинкам или поясу (в инвентаре/сундуке).",
                "[Lab Enchant] Orb applies only to Helmet, Gloves, Boots, or Belt (in inventory/stash)."),
            "empty_pool" => InGameText.L(ru,
                "[Lab Enchant] Для этого слота и тира нет доступных энчантов.",
                "[Lab Enchant] No enchants available for this slot and tier."),
            _ => InGameText.L(ru,
                "[Lab Enchant] Нельзя применить Сферу Лабиринта к этому предмету.",
                "[Lab Enchant] Cannot apply Lab Enchant Orb to this item."),
        };
        try
        {
            await Program.PlayerOf(player).Tell(message).ConfigureAwait(false);
        }
        catch
        {
            // Ignore chat delivery errors on disconnected test players.
        }
    }

    /// <summary>
    /// Pure, deterministic-given-rng enchant application for both live CurrencyUse and unit tests.
    /// Replaces only existing Labyrinth enchant mods (GenerationType == 10), keeping implicits, explicits,
    /// sockets, quality, corruption state, and any non-Labyrinth enchants intact.
    /// </summary>
    public LabEnchantApplyResult TryApplyEnchant(
        ItemCatalog catalog,
        Item target,
        LabEnchantOrbConfig cfg,
        Random rng,
        IReadOnlySet<string>? equippedSkillKeys = null)
    {
        if (target.Mirrored)
            return new(false, null, null, "mirrored", InstanceItems.ItemErrorItemMirrored);

        if (target.Corrupted && !cfg.AllowCorrupted)
            return new(false, null, null, "corrupted", InstanceItems.ItemErrorTargetCorrupted);

        if (target.StackSize > 1)
            return new(false, null, null, "wrong_base_type", ItemErrorWrongBaseType);

        if (catalog.ByHash(target.TypeHash) is not { Supported: true, Unmodifiable: false } baseType)
            return new(false, null, null, "wrong_base_type", ItemErrorWrongBaseType);

        if (!LabEnchantCatalogBridge.TryResolveItemSlot(baseType, out var slot))
            return new(false, null, null, "wrong_slot", ItemErrorWrongBaseType);

        bool slotAllowed = slot switch
        {
            LabEnchantSlot.Helmet => cfg.AllowHelmet,
            LabEnchantSlot.Gloves => cfg.AllowGloves,
            LabEnchantSlot.Boots => cfg.AllowBoots,
            LabEnchantSlot.Belt => cfg.AllowBelt,
            _ => false,
        };
        if (!slotAllowed)
            return new(false, null, null, "slot_disabled", ItemErrorWrongBaseType);

        var pool = _catalog.GetRollPool(slot, cfg.TierMode);
        if (pool.Count == 0)
            return new(false, null, null, "empty_pool", ItemErrorFailedToGenerateMod);

        ushort? existingLabHash = null;
        for (int i = 0; i < target.Mods.Count; i++)
        {
            var m = target.Mods[i];
            if (m.Section == ModSection.Enchant && _catalog.IsLabyrinthEnchantHash(m.Hash))
            {
                existingLabHash = m.Hash;
                break;
            }
        }

        bool excludeCurrent = cfg.PreventRepeatCurrentEnchant && existingLabHash is not null && pool.Count > 1;
        bool useSkillBias = slot == LabEnchantSlot.Helmet
            && cfg.EquippedSkillBiasMultiplier > 1.0 + 1e-6
            && equippedSkillKeys is { Count: > 0 };
        double bias = useSkillBias ? cfg.EquippedSkillBiasMultiplier : 1.0;

        double totalWeight = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var entry = pool[i];
            if (excludeCurrent && entry.Hash == existingLabHash) continue;
            double w = Math.Max(1, entry.Weight);
            if (useSkillBias && MatchesAnySkill(entry.SkillKeys, equippedSkillKeys!))
                w *= bias;
            totalWeight += w;
        }

        if (totalWeight <= 0)
            return new(false, null, null, "empty_pool", ItemErrorFailedToGenerateMod);

        double roll = rng.NextDouble() * totalWeight;
        LabEnchantEntry? chosen = null;
        for (int i = 0; i < pool.Count; i++)
        {
            var entry = pool[i];
            if (excludeCurrent && entry.Hash == existingLabHash) continue;
            double w = Math.Max(1, entry.Weight);
            if (useSkillBias && MatchesAnySkill(entry.SkillKeys, equippedSkillKeys!))
                w *= bias;
            roll -= w;
            if (roll <= 0)
            {
                chosen = entry;
                break;
            }
            chosen = entry;
        }

        if (chosen is null)
            return new(false, null, null, "empty_pool", ItemErrorFailedToGenerateMod);

        var rolledMod = chosen.Mod.Roll(ModSection.Enchant, rng);
        var kept = new List<ItemMod>(target.Mods.Count + 1);
        for (int i = 0; i < target.Mods.Count; i++)
        {
            var m = target.Mods[i];
            if (m.Section == ModSection.Enchant && _catalog.IsLabyrinthEnchantHash(m.Hash))
                continue;
            kept.Add(m);
        }

        int insertAt = kept.FindLastIndex(m => m.Section == ModSection.Enchant) + 1;
        kept.Insert(insertAt, rolledMod);

        var updated = target with { Mods = kept };
        return new(true, updated, chosen, null, null);
    }

    static bool MatchesAnySkill(IReadOnlyList<string> entryKeys, IReadOnlySet<string> equippedKeys)
    {
        for (int i = 0; i < entryKeys.Count; i++)
        {
            if (equippedKeys.Contains(entryKeys[i]))
                return true;
        }
        return false;
    }

    public HashSet<string> CollectEquippedSkillKeys(Player player, ItemCatalog catalog)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var inv = Game.ItemsOf(player);
        for (int r = 0; r < EquippedGemRows.Length; r++)
        {
            var rowItems = inv.Items(EquippedGemRows[r]);
            for (int i = 0; i < rowItems.Count; i++)
            {
                var sockets = rowItems[i].Item.Sockets;
                for (int s = 0; s < sockets.Count; s++)
                {
                    if (sockets[s].Gem is { } gem)
                        _catalog.CollectGemSkillKeys(catalog, gem, keys);
                }
            }
        }
        return keys;
    }

    // Zero-allocation fast path when disabled or non-Unique monster.
    internal void OnDrops(DropRoll roll)
    {
        if (_disposed != 0) return;
        var cfg = _state.Current.EffectiveLabEnchantOrb;
        if (!cfg.Enabled) return;
        if (!cfg.DropFromLabBosses && cfg.GlobalDropChancePct <= 0) return;
        if (roll.Monster.Rarity != MonsterRarity.Unique) return;
        HandleMonsterDrops(roll, cfg);
    }

    void HandleMonsterDrops(DropRoll roll, LabEnchantOrbConfig cfg)
    {
        if (!_catalog.OrbExists || _catalog.OrbBaseType is not { } orbType) return;

        var player = roll.Player;
        string areaId = player.Layout.Id;
        bool isIzaro = IsIzaroVariety(roll.Monster.VarietyId);

        double chancePct = 0;
        if (isIzaro)
        {
            if (!cfg.DropFromLabBosses || cfg.LabBossDropChancePct <= 0) return;
            var trial = IzaroFights.For(areaId, player.Seed);
            bool isFinalIzaro = trial is not null ? trial.Last : LabyrinthDay.IsChamber(areaId);
            if (!isFinalIzaro) return;
            chancePct = cfg.LabBossDropChancePct;
        }
        else
        {
            if (cfg.GlobalDropChancePct <= 0) return;
            bool isMapOrEndgame = roll.Monster.Level >= 68 || Game.MapRunOf(player) is not null;
            if (!isMapOrEndgame) return;
            chancePct = cfg.GlobalDropChancePct;
        }

        SpawnedMonster? monster = null;
        player.Area?.Monsters.TryGetValue(roll.Monster.ObjectId, out monster);
        if (monster?.CorpseLooted == true) return;

        int level = LabyrinthDay.AreaLevel(areaId, player.Seed) is > 0 and var labLvl ? labLvl : roll.Monster.Level;
        byte ilvl = (byte)Math.Clamp(level, 1, 100);
        double chance = Math.Clamp(chancePct / 100.0, 0.0, 1.0);
        var rng = Game.AreaRng(player);

        // Inject strictly in AddPlacing (never during award:false preview) with per-(Instance, ObjectId) dedup against Warcry corpse-loot.
        roll.AddPlacing(drops =>
        {
            if (_disposed != 0 || roll.Cancel || roll.Quantity <= 0 || monster?.CorpseLooted == true) return;
            if (Moderation?.TryGetActiveShadowBan(player.Character?.Account, out var ban) == true
                && (ban.DropQuantityMult <= 0 || ban.DropQuantityMult < 1 && rng.NextDouble() >= ban.DropQuantityMult)) return;
            if (roll.Monster.ObjectId != 0 && player.Instance is { } inst)
            {
                var seen = _seenKills.GetOrCreateValue(inst);
                lock (seen)
                {
                    if (!seen.Add(roll.Monster.ObjectId)) return;
                }
            }
            if (chance >= 1.0 || rng.NextDouble() < chance)
                drops.Add(new ItemDrops.Drop(ItemCatalog.Create(orbType) with { ItemLevel = ilvl }, orbType));
        });
    }

    // Zero-allocation fast path when disabled.
    internal void OnChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        if (_disposed != 0) return;
        var cfg = _state.Current.EffectiveLabEnchantOrb;
        if (!cfg.Enabled || !cfg.DropFromLabChests || cfg.LabChestDropChancePct <= 0) return;
        if (Moderation?.TryGetActiveShadowBan(player.Character?.Account, out var ban) == true && ban.DropQuantityMult <= 0) return;
        HandleChestDrops(player, id, drops, cfg);
    }

    void HandleChestDrops(Player player, string chestId, List<ItemDrops.Drop> drops, LabEnchantOrbConfig cfg)
    {
        if (!_catalog.OrbExists || _catalog.OrbBaseType is not { } orbType) return;
        string areaId = player.Layout.Id;
        bool isLabChest = LabyrinthDay.IsChamber(areaId)
            || (LabyrinthDay.DifficultyOf(areaId) is not null && chestId.Contains("Labyrinth", StringComparison.OrdinalIgnoreCase));
        if (!isLabChest) return;

        for (int i = 0; i < drops.Count; i++)
        {
            if (drops[i].Item.TypeHash == _orbTypeHash) return;
        }

        double chance = Math.Clamp(cfg.LabChestDropChancePct / 100.0, 0.0, 1.0);
        if (chance <= 0) return;
        var rng = Game.AreaRng(player);
        if (chance >= 1.0 || rng.NextDouble() < chance)
        {
            int level = LabyrinthDay.AreaLevel(areaId, player.Seed) is > 0 and var labLvl ? labLvl : 75;
            drops.Add(new ItemDrops.Drop(ItemCatalog.Create(orbType) with { ItemLevel = (byte)Math.Clamp(level, 1, 100) }, orbType));
        }
    }

    // Zero overhead outside Labyrinth areas: only binds AreaTick inside Labyrinth layouts.
    Func<Player, double, Task>? BindLabyrinthChestWatch(Player start)
    {
        if (_disposed != 0) return null;
        if (LabyrinthDay.DifficultyOf(start.Layout.Id) is null) return null;
        return TickLabyrinthIzaroChestsAsync;
    }

    Task TickLabyrinthIzaroChestsAsync(Player player, double seconds)
    {
        if (_disposed != 0 || player.Closed || player.LeavingArea || player.Instance is not { } instance)
            return Task.CompletedTask;

        var newlyOpened = CollectNewlyOpenedIzaroChests(instance);
        if (newlyOpened is null || newlyOpened.Count == 0)
            return Task.CompletedTask;

        var cfg = _state.Current.EffectiveLabEnchantOrb;
        if (!cfg.Enabled || !cfg.DropFromLabChests || cfg.LabChestDropChancePct <= 0)
            return Task.CompletedTask;
        if (Environment.GetEnvironmentVariable("Game_DROPS") == "0" || !GameEvents.AllowsLoot(player))
            return Task.CompletedTask;
        if (!_catalog.OrbExists || _catalog.OrbBaseType is not { } orbType)
            return Task.CompletedTask;
        if (Moderation?.TryGetActiveShadowBan(player.Character?.Account, out var ban) == true && ban.DropQuantityMult <= 0)
            return Task.CompletedTask;

        double chance = Math.Clamp(cfg.LabChestDropChancePct / 100.0, 0.0, 1.0);
        if (chance <= 0) return Task.CompletedTask;

        var rng = Game.AreaRng(player);
        int level = LabyrinthDay.AreaLevel(player.Layout.Id, player.Seed) is > 0 and var labLvl ? labLvl : 75;
        byte ilvl = (byte)Math.Clamp(level, 1, 100);

        List<(int X, int Y, Item Item)>? drops = null;
        for (int i = 0; i < newlyOpened.Count; i++)
        {
            if (Moderation?.TryGetActiveShadowBan(player.Character?.Account, out var rollBan) == true
                && (rollBan.DropQuantityMult <= 0 || rollBan.DropQuantityMult < 1 && rng.NextDouble() >= rollBan.DropQuantityMult))
                continue;
            if (chance >= 1.0 || rng.NextDouble() < chance)
            {
                var chest = newlyOpened[i];
                var orb = ItemCatalog.Create(orbType) with { ItemLevel = ilvl };
                (drops ??= []).Add((chest.X, chest.Y, orb));
            }
        }

        if (drops is null || drops.Count == 0)
            return Task.CompletedTask;

        _ = SpawnIzaroChestOrbsAsync(player, instance, drops);
        return Task.CompletedTask;
    }

    async Task SpawnIzaroChestOrbsAsync(Player player, InstanceState instance, List<(int X, int Y, Item Item)> drops)
    {
        try
        {
            // Match Rules.IzaroChests.cs 0.6s opening animation so the orb drops alongside chest treasure.
            await Game.AreaDelay(player, 0.6).ConfigureAwait(false);
            if (_disposed != 0) return;

            var carrier = !player.Closed && !player.LeavingArea && ReferenceEquals(player.Instance, instance)
                ? player
                : instance.PlayersSnapshot.FirstOrDefault(p => !p.Closed && !p.LeavingArea && ReferenceEquals(p.Instance, instance));
            if (carrier is null) return;

            var rng = Game.AreaRng(carrier);
            for (int i = 0; i < drops.Count; i++)
            {
                var (cx, cy, orb) = drops[i];
                var at = carrier.Layout.Near((cx + rng.Next(-3, 4), cy + rng.Next(-3, 4)));
                var ground = new WorldItemObject(at.X, at.Y, orb);
                uint id = instance.Ground.Add(ground, carrier);
                if (id != 0)
                    await Game.SendGroundItem(carrier, id, ground, "Izaro's Treasure drops Lab Enchant Orb", justDropped: true)
                        .ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException)
        {
            // Ignore disconnects during chest open delay.
        }
        catch (Exception ex)
        {
            _log($"LabEnchantOrbEngine: Izaro chest orb drop failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Reads <c>InstanceState.ContentState["Labyrinth/IzaroChests"]</c> with per-chest deduplication
    /// (<c>Type:X,Y</c>). Already-opened chests observed on initial snapshot are recorded without firing drops.
    /// Reliquary trinket chests are excluded.
    /// </summary>
    List<SavedIzaroChest>? CollectNewlyOpenedIzaroChests(InstanceState instance)
    {
        if (!instance.ContentState.TryGetValue(IzaroChestsStateKey, out var json) || string.IsNullOrEmpty(json))
            return null;

        var watch = _izaroChestWatches.GetOrCreateValue(instance);
        lock (watch.Gate)
        {
            if (string.Equals(watch.LastJson, json, StringComparison.Ordinal))
                return null;
            watch.LastJson = json;

            SavedIzaroChest[]? chests;
            try { chests = JsonSerializer.Deserialize<SavedIzaroChest[]>(json); }
            catch (JsonException) { return null; }
            if (chests is null || chests.Length == 0)
            {
                watch.Initialized = true;
                return null;
            }

            if (!watch.Initialized)
            {
                watch.Initialized = true;
                for (int i = 0; i < chests.Length; i++)
                {
                    if (chests[i].Opened)
                        watch.CheckedKeys.Add(IzaroChestKey(chests[i]));
                }
                return null;
            }

            List<SavedIzaroChest>? newlyOpened = null;
            for (int i = 0; i < chests.Length; i++)
            {
                var c = chests[i];
                if (!c.Opened) continue;
                if (string.Equals(c.Type, IzaroReliquaryType, StringComparison.OrdinalIgnoreCase)) continue;
                if (!watch.CheckedKeys.Add(IzaroChestKey(c))) continue;
                (newlyOpened ??= []).Add(c);
            }
            return newlyOpened;
        }
    }

    static string IzaroChestKey(SavedIzaroChest chest) => $"{chest.Type}:{chest.X},{chest.Y}";

    internal int ProcessIzaroChestsSnapshot(
        InstanceState instance,
        string areaId,
        uint seed,
        LabEnchantOrbConfig cfg,
        Random rng,
        Action<(int X, int Y, Item Item)> onDrop)
    {
        var newlyOpened = CollectNewlyOpenedIzaroChests(instance);
        if (newlyOpened is null || newlyOpened.Count == 0) return 0;
        if (!cfg.Enabled || !cfg.DropFromLabChests || cfg.LabChestDropChancePct <= 0) return 0;
        if (!_catalog.OrbExists || _catalog.OrbBaseType is not { } orbType) return 0;

        double chance = Math.Clamp(cfg.LabChestDropChancePct / 100.0, 0.0, 1.0);
        if (chance <= 0) return 0;
        int level = LabyrinthDay.AreaLevel(areaId, seed) is > 0 and var labLvl ? labLvl : 75;
        byte ilvl = (byte)Math.Clamp(level, 1, 100);

        int dropped = 0;
        for (int i = 0; i < newlyOpened.Count; i++)
        {
            if (chance >= 1.0 || rng.NextDouble() < chance)
            {
                var chest = newlyOpened[i];
                var orb = ItemCatalog.Create(orbType) with { ItemLevel = ilvl };
                onDrop((chest.X, chest.Y, orb));
                dropped++;
            }
        }
        return dropped;
    }

    public static bool IsIzaroVariety(string? varietyId)
    {
        if (string.IsNullOrEmpty(varietyId)) return false;
        for (int i = 0; i < IzaroFights.Varieties.Length; i++)
        {
            if (string.Equals(varietyId, IzaroFights.Varieties[i], StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
