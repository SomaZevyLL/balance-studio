using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed class IdolBalanceHooks : IDisposable
{
    public const byte VanillaPanelRow = 62;   // MapDeviceStorage1 (4x5 Atlas side panel)

    readonly BalanceStudioState _state;
    readonly IdolCatalogBridge _catalog;
    readonly Action<string> _log;
    readonly object _rangeLock = new();
    int _disposed;

    public IdolBalanceHooks(BalanceStudioState state, IdolCatalogBridge catalog, Action<string> log)
    {
        _state = state;
        _catalog = catalog;
        _log = log;

        // Snapshot stock ModRangeProvider entries excluding Domain 37 Idol mods so hot-reloads never bake stale overrides.
        ModRangeCoordinator.InitStockExcluding(modId => _catalog.ById(modId) is not null);
    }

    internal bool IsRegistered { get; private set; }

    readonly List<IDisposable> _subs = [];

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        IsRegistered = true;
        _state.IdolsChanged += SyncRanges;
        SyncRanges();
        _subs.Add(GameEvents.GroundItemPreparing.Add(ownerId, OnGroundItemPreparing));
        _subs.Add(GameEvents.CurrencyCrafted.Add(ownerId, OnCurrencyCrafted));
        _subs.Add(GameEvents.MapOpening.Add(ownerId, OnMapOpening));
    }

    public void SyncRanges()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        lock (_rangeLock)
        {
            var cfg = _state.Current.Idols;
            var idolLayer = new Dictionary<(string ModId, int Index), (int Min, int Max)>();

            bool hasGlobal = Math.Abs(cfg.GlobalRollScalePct - 100.0) >= 1e-6;
            if (cfg.Enabled && (hasGlobal || cfg.ModsById.Count > 0))
            {
                foreach (var entry in _catalog.Mods)
                {
                    for (int i = 0; i < entry.Stats.Count; i++)
                    {
                        var st = entry.Stats[i];
                        var (effMin, effMax) = IdolCatalogBridge.ComputeEffectiveRange(entry, i, cfg);
                        if (effMin != st.DefaultMin || effMax != st.DefaultMax)
                            idolLayer[(entry.ModId, i)] = (effMin, effMax);
                    }
                }
            }

            ModRangeCoordinator.SetLayer("idols", idolLayer);
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        IsRegistered = false;
        _state.IdolsChanged -= SyncRanges;
        foreach (var sub in _subs) { try { sub.Dispose(); } catch { } }
        _subs.Clear();
        lock (_rangeLock)
        {
            ModRangeCoordinator.ClearLayer("idols");
        }
    }

    Item OnGroundItemPreparing(Player player, Item item)
    {
        if (!IdolCatalogBridge.IsIdolItem(item)) return item;
        return FilterDisabledMods(item, Game.AreaRng(player));
    }

    void OnCurrencyCrafted(CurrencyCraftedContext ctx)
    {
        if (!IdolCatalogBridge.IsIdolItem(ctx.Result)) return;
        var filtered = FilterDisabledMods(ctx.Result, ctx.Random);
        if (!ReferenceEquals(filtered, ctx.Result))
            ctx.Result = filtered;
    }

    public Item FilterDisabledMods(Item item, Random rng) => FilterDisabledMods(item, rng, _state.Current.Idols);

    internal Item FilterDisabledMods(Item item, Random rng, IdolBalanceConfig cfg)
    {
        if (item.Rarity == ItemRarity.Unique || item.Mods.Count == 0) return item;
        if (!cfg.Enabled || cfg.ModsById.Count == 0) return item;

        List<(int Index, int Generation)>? disabled = null;
        for (int i = 0; i < item.Mods.Count; i++)
        {
            var m = item.Mods[i];
            if (m.Section == ModSection.Explicit && _catalog.ByHash(m.Hash) is { } entry
                && cfg.ModsById.TryGetValue(entry.ModId, out var ov) && ov.Disabled)
                (disabled ??= []).Add((i, entry.GenerationType));
        }
        if (disabled is null || Program.Items.ByHash(item.TypeHash) is not { } bt) return item;

        int ilvl = Math.Max(1, (int)item.ItemLevel);
        var mods = item.Mods.ToArray();
        bool changed = false;
        foreach (var (index, generation) in disabled)
        {
            // Reserve every other affix, including disabled ones that may have to stay.
            var hashes = new HashSet<ushort>();
            var families = new HashSet<int>();
            for (int i = 0; i < mods.Length; i++)
            {
                if (i == index || mods[i].Section != ModSection.Explicit) continue;
                hashes.Add(mods[i].Hash);
                if (Program.Items.Mods.ByHash(mods[i].Hash) is { } other)
                    families.UnionWith(other.Families);
            }
            var picked = PickEnabledMod(generation, ilvl, bt.Tags, hashes, families, cfg, rng);
            if (picked is null) continue; // Leave the original roll in its slot.
            mods[index] = picked.Roll(ModSection.Explicit, rng);
            changed = true;
        }
        return changed ? item with { Mods = mods } : item;
    }

    ModCatalog.Mod? PickEnabledMod(
        int generationType,
        int itemLevel,
        IReadOnlySet<string> baseTags,
        HashSet<ushort> usedHashes,
        HashSet<int> usedFamilies,
        IdolBalanceConfig cfg,
        Random rng)
    {
        var candidates = new List<(ModCatalog.Mod Mod, int Weight)>();
        long totalWeight = 0;

        foreach (var entry in _catalog.Mods)
        {
            if (entry.GenerationType != generationType) continue;
            if (entry.Level > itemLevel) continue;
            if (usedHashes.Contains(entry.Hash)) continue;
            if (cfg.ModsById.TryGetValue(entry.ModId, out var ov) && ov.Disabled) continue;

            var mod = Program.Items.Mods.ById(entry.ModId);
            if (mod is null) continue;
            if (mod.MaxLevel > 0 && itemLevel > mod.MaxLevel) continue;
            if (mod.Families.Any(f => usedFamilies.Contains(f))) continue;

            int w = mod.WeightFor(baseTags);
            if (w <= 0) continue;

            candidates.Add((mod, w));
            totalWeight += w;
        }

        if (candidates.Count == 0 || totalWeight <= 0) return null;
        long roll = rng.NextInt64(totalWeight);
        long acc = 0;
        foreach (var (mod, w) in candidates)
        {
            acc += w;
            if (roll < acc) return mod;
        }
        return candidates[^1].Mod;
    }

    public static (int LifePct, int DamagePct, int SpeedPct, int ExtraValue) ComputeMapBonuses(IdolMapScalingConfig ms, double rawUnits)
    {
        if (!ms.Enabled) return (0, 0, 0, 0);
        double effective = Math.Max(0.0, rawUnits - ms.FreeThreshold);
        if (effective <= 0.0) return (0, 0, 0, 0);
        double factor = Math.Pow(effective, ms.Exponent);
        int life = Math.Max(0, (int)Math.Round(ms.BaseLifePct + ms.PerUnitLifePct * factor, MidpointRounding.AwayFromZero));
        int dmg = Math.Max(0, (int)Math.Round(ms.BaseDamagePct + ms.PerUnitDamagePct * factor, MidpointRounding.AwayFromZero));
        int spd = Math.Max(0, (int)Math.Round(ms.BaseSpeedPct + ms.PerUnitSpeedPct * factor, MidpointRounding.AwayFromZero));
        int extra = Math.Max(0, (int)Math.Round(ms.BaseExtraValue + ms.PerUnitExtraValue * factor, MidpointRounding.AwayFromZero));
        return (life, dmg, spd, extra);
    }

    public static double MeasureBoardUnits(IReadOnlyList<Item> activeIdols, IdolMapScalingConfig ms) =>
        MeasureBoardUnits(activeIdols, ms, cfg: null, catalog: null);

    public static double MeasureBoardUnits(
        IReadOnlyList<Item> activeIdols,
        IdolMapScalingConfig ms,
        IdolBalanceConfig? cfg,
        IdolCatalogBridge? catalog)
    {
        double total = 0.0;
        foreach (var item in activeIdols)
        {
            var (w, h) = IdolCatalogBridge.DimensionsOf(item);
            int cells = w * h;
            bool isUnique = item.Rarity == ItemRarity.Unique;

            switch (ms.Mode)
            {
                case "mods":
                    if (isUnique)
                        total += ms.UniqueModWeight;
                    else
                        total += CountActiveExplicitMods(item, cfg, catalog);
                    break;

                case "size":
                    double sizeW = cells <= 1 ? ms.Weight1x1
                        : cells == 2 ? ms.Weight2Cell
                        : cells == 3 ? ms.Weight3Cell
                        : ms.Weight2x2;
                    total += sizeW + (isUnique ? ms.UniqueSizeBonus : 0.0);
                    break;

                case "cells":
                    total += cells;
                    break;

                case "count":
                    total += 1.0;
                    break;
            }
        }
        return total;
    }

    static int CountActiveExplicitMods(Item item, IdolBalanceConfig? cfg, IdolCatalogBridge? catalog)
    {
        int count = 0;
        for (int i = 0; i < item.Mods.Count; i++)
        {
            var m = item.Mods[i];
            if (m.Section != ModSection.Explicit) continue;
            if (cfg is not null && catalog is not null)
            {
                var catEntry = catalog.ByHash(m.Hash);
                if (catEntry is not null && cfg.ModsById.TryGetValue(catEntry.ModId, out var ov) && ov.Disabled)
                    continue;
            }
            count++;
        }
        return count;
    }

    void OnMapOpening(MapOpening request)
    {
        if (request.Campaign || request.Opening is not { Area.UsesAtlas: true } opening) return;
        var cfg = _state.Current.Idols;
        if (!cfg.Enabled) return;
        var ms = cfg.MapScaling;
        if (!ms.Enabled) return;

        var inv = Game.ItemsOf(request.Player);
        var activeIdols = new List<Item>();

        // Sum identified idols from the native 4x5 Atlas side panel (row 62).
        foreach (var slot in inv.Items(VanillaPanelRow))
        {
            if (!slot.Item.Identified || !IdolCatalogBridge.IsIdolItem(slot.Item)) continue;
            if (!cfg.EnableUniqueIdols && slot.Item.Rarity == ItemRarity.Unique) continue;
            activeIdols.Add(slot.Item);
        }

        if (activeIdols.Count == 0) return;

        double rawUnits = MeasureBoardUnits(activeIdols, ms, cfg, _catalog);
        var (life, dmg, spd, extra) = ComputeMapBonuses(ms, rawUnits);
        if (life == 0 && dmg == 0 && spd == 0 && extra == 0) return;

        var add = new Dictionary<uint, int>();
        void AddStat(uint statId, int delta)
        {
            if (delta == 0) return;
            int current = add.TryGetValue(statId, out int cur) ? cur : opening.Mods.Fragments.GetValueOrDefault(statId);
            add[statId] = checked(current + delta);
        }

        AddStat(Stat.MapMonstersLifePlusPct, life);
        AddStat(Stat.MapMonstersDamagePlusPct, dmg);
        if (spd > 0)
        {
            AddStat(Stat.MapMonstersAttackSpeedPlusPct, spd);
            AddStat(Stat.MapMonstersCastSpeedPlusPct, spd);
            AddStat(Stat.MapMonstersMovementSpeedPlusPct, spd);
        }

        if (extra > 0)
        {
            switch (ms.ExtraStat)
            {
                case "phys_dr":
                    AddStat(Stat.MapMonstersAdditionalPhysicalDamageReduction, extra);
                    break;
                case "ele_res":
                    AddStat(Stat.MapMonstersAdditionalElementalResistance, extra);
                    break;
                case "crit":
                    AddStat(Stat.MapMonstersCriticalStrikeChancePlusPct, extra);
                    int critMult = Math.Max(1, (int)Math.Round(extra * 0.25, MidpointRounding.AwayFromZero));
                    AddStat(Stat.MapMonstersCriticalStrikeMultiplierPlus, critMult);
                    break;
                case "life_as_es":
                    AddStat(Stat.MapMonstersMaximumLifePctToAddToMaximumEnergyShield, extra);
                    break;
            }
        }

        if (add.Count > 0)
            request.Opening = opening with { Mods = opening.Mods.WithFragmentStats(add) };
    }

    public async Task<(int Updated, int SkippedUniques, int ReplacedDisabled)> RescaleBoardIdolsAsync(Player player)
    {
        var cfg = _state.Current.Idols;
        if (!cfg.Enabled) return (0, 0, 0);
        var inv = Game.ItemsOf(player);
        var rng = Game.AreaRng(player);

        int updatedCount = 0;
        int skippedUniques = 0;
        int replacedDisabled = 0;

        byte row = VanillaPanelRow;
        {
            var itemsInRow = inv.Items(row);
            var changedItems = new List<InventoryItem>();

            foreach (var entry in itemsInRow)
            {
                if (!entry.Item.Identified || !IdolCatalogBridge.IsIdolItem(entry.Item)) continue;

                if (entry.Item.Rarity == ItemRarity.Unique)
                {
                    skippedUniques++;
                    continue;
                }

                var before = entry.Item;
                var afterDisabled = FilterDisabledMods(before, rng, cfg);
                if (!ReferenceEquals(afterDisabled, before)) replacedDisabled++;

                var rescaled = RescaleItemMods(afterDisabled, cfg, before);
                if (Equals(rescaled, before)) continue;

                var committed = inv.Change(row, entry.Id, _ => rescaled);
                if (committed is not null)
                {
                    changedItems.Add(committed);
                    updatedCount++;
                }
            }

            if (changedItems.Count > 0)
            {
                var ids = changedItems.Select(c => c.Id).ToArray();
                await Program.Send(
                    player,
                    InstanceItems.InventoryChange(PlayerInventories.InventoryId(row), inv.NextRevision(row), ids, changedItems),
                    $"0x00bf balance-studio rescale row {row} ({changedItems.Count} idol(s))");

                foreach (var (owner, run) in GameEvents.InventoryChanged.Subscribers(player))
                {
                    try { await run(player, row); }
                    catch (Exception ex) { _log($"InventoryChanged notify ({owner}) failed: {ex.Message}"); }
                }
            }
        }

        return (updatedCount, skippedUniques, replacedDisabled);
    }

    const string RollKey = "balance-studio.idol-rolls.v1";
    readonly record struct AppliedRoll(ModSection Section, ushort Hash, int Stat, int Min, int Max, int Value);

    // ContentData follows an item through inventory moves and CharacterSaves. Don't trust a
    // previous range after a craft changed the affix or its value.
    internal Item RescaleItemMods(Item item, IdolBalanceConfig cfg, Item? beforeReplacement = null)
    {
        if (item.Mods.Count == 0 || item.Rarity == ItemRarity.Unique) return item;
        string? raw = item.ContentData?.GetValueOrDefault(RollKey);
        AppliedRoll[] previous = [];
        if (raw != null)
        {
            try { previous = JsonSerializer.Deserialize<AppliedRoll[]>(raw) ?? []; }
            catch (JsonException) { /* Legacy roll without usable metadata. */ }
        }

        List<AppliedRoll> applied = [];
        ItemMod[]? mods = null;
        for (int slot = 0; slot < item.Mods.Count; slot++)
        {
            var mod = item.Mods[slot];
            if (_catalog.ByHash(mod.Hash) is not { } entry) continue;
            // PickEnabledMod.Roll already uses the active ModRangeProvider.
            bool replaced = beforeReplacement != null && beforeReplacement.Mods[slot].Hash != mod.Hash;
            int[]? values = null;
            for (int i = 0; i < Math.Min(mod.Values.Count, entry.Stats.Count); i++)
            {
                int value = mod.Values[i];
                var stat = entry.Stats[i];
                var stock = (Min: stat.DefaultMin, Max: stat.DefaultMax);
                var target = IdolCatalogBridge.ComputeEffectiveRange(entry, i, cfg);
                var source = stock;
                foreach (var roll in previous)
                    if (roll.Section == mod.Section && roll.Hash == mod.Hash && roll.Stat == i
                        && roll.Value == value && roll.Min <= value && value <= roll.Max)
                    {
                        source = (roll.Min, roll.Max);
                        break;
                    }

                // A legacy value outside stock but inside the active range is already scaled.
                if ((replaced || value < source.Min || value > source.Max)
                    && value >= target.Min && value <= target.Max)
                    source = target;
                int next = value;
                if (source != target || value < target.Min || value > target.Max)
                {
                    double fraction = source.Min == source.Max ? 0 :
                        Math.Clamp(((double)value - source.Min) / ((double)source.Max - source.Min), 0, 1);
                    next = (int)Math.Round(target.Min + fraction * ((double)target.Max - target.Min),
                        MidpointRounding.AwayFromZero);
                }
                if (next != value) (values ??= mod.Values.ToArray())[i] = next;
                if (target != stock) applied.Add(new(mod.Section, mod.Hash, i, target.Min, target.Max, next));
            }
            if (values != null) (mods ??= item.Mods.ToArray())[slot] = mod with { Values = values };
        }

        if (mods != null) item = item with { Mods = mods };
        if (applied.SequenceEqual(previous)) return item;
        var data = item.ContentData is null ? [] : new Dictionary<string, string>(item.ContentData, StringComparer.Ordinal);
        if (applied.Count == 0) data.Remove(RollKey);
        else data[RollKey] = JsonSerializer.Serialize(applied);
        return item with { ContentData = data.Count == 0 ? null : data, RequiredLevel = item.RequiredLevel };
    }
}
