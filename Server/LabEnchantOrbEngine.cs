using System.Runtime.CompilerServices;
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
    readonly object _overlayGate = new();

    string? _ownerId;
    IDisposable? _currencyUseSub;
    IDisposable? _mirroredCurrencyUseSub;
    IDisposable? _dropsSub;
    IDisposable? _chestDropsSub;
    IDisposable? _chestOverlay;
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
        _ownerId = ownerId;
        _currencyUseSub ??= GameEvents.CurrencyUse.Add(ownerId, OnCurrencyUse);
        _mirroredCurrencyUseSub ??= GameEvents.MirroredCurrencyUse.Add(ownerId, OnMirroredCurrencyUse);
        _dropsSub ??= GameEvents.Drops.Add(ownerId, OnDrops);
        _chestDropsSub ??= GameEvents.ChestDrops.Add(ownerId, OnChestDrops);
        _state.LabEnchantOrbChanged -= SyncFromState;
        _state.LabEnchantOrbChanged += SyncFromState;
        SyncFromState();
    }

    public void SyncFromState()
    {
        lock (_overlayGate)
        {
            _chestOverlay?.Dispose();
            _chestOverlay = null;
            if (_disposed != 0 || string.IsNullOrWhiteSpace(_ownerId)) return;

            var cfg = _state.Current.EffectiveLabEnchantOrb;
            if (!cfg.Enabled || !cfg.DropFromLabChests || cfg.LabChestDropChancePct <= 0) return;
            if (!_catalog.OrbExists || _catalog.ChamberAreaIds.Count == 0) return;

            double chance = Math.Clamp(cfg.LabChestDropChancePct / 100.0, 0.0, 1.0);
            if (chance <= 0) return;

            try
            {
                _chestOverlay = DropPoolOverlays.Register(_ownerId, new DropPoolEntry(
                    DropPoolCategory.General,
                    LabEnchantCatalogBridge.OrbBaseTypeId,
                    0)
                {
                    Sources = DropSourceMask.Container,
                    Chance = chance,
                    AreaTags = _catalog.ChamberAreaIds,
                    StackSize = 1,
                });
            }
            catch (Exception ex)
            {
                _log($"[lab-orb] failed to register chest overlay: {ex.Message}");
            }
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _state.LabEnchantOrbChanged -= SyncFromState;
        _currencyUseSub?.Dispose();
        _currencyUseSub = null;
        _mirroredCurrencyUseSub?.Dispose();
        _mirroredCurrencyUseSub = null;
        _dropsSub?.Dispose();
        _dropsSub = null;
        _chestDropsSub?.Dispose();
        _chestDropsSub = null;
        lock (_overlayGate)
        {
            _chestOverlay?.Dispose();
            _chestOverlay = null;
        }
    }

    // Zero-allocation fast path when disabled or when any other currency is used.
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
        string message = reason switch
        {
            "mirrored" => "[Lab Enchant] Нельзя зачаровать отражённый предмет. / Cannot enchant a mirrored item.",
            "corrupted" => "[Lab Enchant] Осквернённые предметы отключены в настройках Сферы Лабиринта. / Corrupted items are disabled in Lab Enchant Orb settings.",
            "slot_disabled" => "[Lab Enchant] Этот слот экипировки отключён в настройках Сферы Лабиринта. / This equipment slot is disabled in Lab Enchant Orb settings.",
            "wrong_slot" => "[Lab Enchant] Сфера применяется только к шлему, перчаткам, ботинкам или поясу (в инвентаре/сундуке). / Orb applies only to Helmet, Gloves, Boots, or Belt (in inventory/stash).",
            "empty_pool" => "[Lab Enchant] Для этого слота и тира нет доступных энчантов. / No enchants available for this slot and tier.",
            _ => "[Lab Enchant] Нельзя применить Сферу Лабиринта к этому предмету. / Cannot apply Lab Enchant Orb to this item.",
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
            if (_disposed != 0 || roll.Cancel || monster?.CorpseLooted == true) return;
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
        HandleChestDrops(player, id, drops, cfg);
    }

    void HandleChestDrops(Player player, string chestId, List<ItemDrops.Drop> drops, LabEnchantOrbConfig cfg)
    {
        if (!_catalog.OrbExists || _catalog.OrbBaseType is not { } orbType) return;
        string areaId = player.Layout.Id;
        bool isLabChest = LabyrinthDay.IsChamber(areaId)
            || (LabyrinthDay.DifficultyOf(areaId) is not null && chestId.Contains("Labyrinth", StringComparison.OrdinalIgnoreCase));
        if (!isLabChest) return;

        // Avoid double-drop if DropPoolOverlays already rolled an orb in this container.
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
