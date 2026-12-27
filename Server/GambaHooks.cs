using System.Globalization;
using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed class GambaHooks : IDisposable
{
    const string VoidbornAreaId = "ClassicTreasury_Cosmic";
    const byte VoidbornItemLevel = 75;
    public const string ValdoBoxId = "Metadata/Items/Currency/CurrencyValdoPuzzleBox";
    public const string ValdoMapId = "Metadata/Items/Maps/MapKeyReliquary";
    const string ValdoAreaKey = "valdo.area", ValdoRewardKey = "valdo.reward", ValdoFoilKey = "valdo.foil";
    const string ValdoVoidModId = "MapSupporterVoidOnDeath";
    const byte ValdoAreaLevel = 84;
    // ClientStrings row 8009 SpecificDivinationCardHasBeenDrawnFromDeck; 0x0018 expects row + 1.
    const ushort CardDrawnFromDeckString = 8009 + 1;

    static bool DeckIsGroundFlag(byte flag) => (flag & Game.DeckOpenToGround) != 0;

    readonly BalanceStudioState _state;
    readonly GambaCatalogBridge _catalog;
    readonly ExcitingHooks _excitingHooks;
    readonly Action<string> _log;
    readonly SystemSettingsCoordinator? _settingsCoordinator;

    readonly ConditionalWeakTable<Item, object> _voidbornProcessed = new();
    static readonly object Marker = new();

    // Cached pools (rebuilt only when state version or game catalog revision changes)
    sealed record ChancePoolCache(
        BalanceSnapshot State,
        ItemCatalog Items,
        UniqueCatalog Uniques,
        long ItemRev,
        long UniqueRev,
        Dictionary<string, OrbOfChanceUnique.BaseUniquePool> ByBase);

    sealed record VoidbornOutcome(string Reward, byte Foil, double CumWeight);
    sealed record VoidbornPoolCache(VoidbornGambaConfig State, VoidbornOutcome[] Outcomes, double TotalWeight);

    sealed record CardOutcome(string BaseTypeId, double CumWeight);
    sealed record StackedDeckPoolCache(BalanceSnapshot State, CardOutcome[] Cards, double TotalWeight);

    sealed record ValdoPoolEntry(ValdoOutcomeRow Row, double CumWeight);
    sealed record ValdoPoolCache(BalanceSnapshot State, ValdoPoolEntry[] Outcomes, double TotalWeight);
    sealed record ValdoAreaInfo(ushort Hash16, string Id, string Name);

    readonly object _cacheLock = new();
    ChancePoolCache? _chanceCache;
    VoidbornPoolCache? _voidbornCache;
    StackedDeckPoolCache? _stackedCache;
    ValdoPoolCache? _valdoCache;
    Dictionary<string, ValdoAreaInfo>? _valdoAreas;
    ValdoAreaInfo[]? _valdoFallbackLayouts;
    int _disposed;
    IDisposable? _gamblesSub;
    IDisposable? _currencySub;
    IDisposable? _groundSub;
    IDisposable? _useClickSub;
    IDisposable? _useItemSub;

    internal enum CoreGamblePriceGroup { Heavy, Light, Quiver, Belt, Ring, Amulet }

    const string GambleTabWeapons = "Weapons";
    const string GambleTabOffHand = "Off hand";
    const string GambleTabArmour = "Armour";
    const string GambleTabJewellery = "Jewellery";
    static readonly string[] GambleArmourVariants = ["Str", "Dex", "Int", "StrDex", "StrInt", "DexInt"];
    static readonly Dictionary<(string Id, string Tab), CoreGamblePriceGroup> CoreOfferGroups = BuildCoreOfferGroups();

    internal static int CoreOfferCount => CoreOfferGroups.Count;

    static Dictionary<(string Id, string Tab), CoreGamblePriceGroup> BuildCoreOfferGroups()
    {
        var map = new Dictionary<(string Id, string Tab), CoreGamblePriceGroup>(49);
        void Add(string id, string tab, CoreGamblePriceGroup group) => map[(id, tab)] = group;
        void AddArmours(string path, string tab, CoreGamblePriceGroup group)
        {
            foreach (string variant in GambleArmourVariants)
                Add($"Metadata/Items/Armours/{path}{variant}Gamble", tab, group);
        }

        // Matches the 49 core BaseItemTypes ...Gamble rows in Core NPC/Vendors/Gambling.cs.
        Add("Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordGamble", GambleTabWeapons, CoreGamblePriceGroup.Heavy);
        Add("Metadata/Items/Weapons/TwoHandWeapons/TwoHandAxes/TwoHandAxeGamble", GambleTabWeapons, CoreGamblePriceGroup.Heavy);
        Add("Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordGamble", GambleTabWeapons, CoreGamblePriceGroup.Light);
        Add("Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMaceGamble", GambleTabWeapons, CoreGamblePriceGroup.Heavy);
        Add("Metadata/Items/Weapons/TwoHandWeapons/Staves/WarstaffGamble", GambleTabWeapons, CoreGamblePriceGroup.Heavy);
        Add("Metadata/Items/Weapons/OneHandWeapons/OneHandAxes/OneHandAxeGamble", GambleTabWeapons, CoreGamblePriceGroup.Light);
        Add("Metadata/Items/Weapons/TwoHandWeapons/Staves/StaffGamble", GambleTabWeapons, CoreGamblePriceGroup.Heavy);
        Add("Metadata/Items/Weapons/TwoHandWeapons/Bows/BowGamble", GambleTabWeapons, CoreGamblePriceGroup.Heavy);
        Add("Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/OneHandMaceGamble", GambleTabWeapons, CoreGamblePriceGroup.Heavy);
        Add("Metadata/Items/Weapons/OneHandWeapons/OneHandMaces/SceptreGamble", GambleTabWeapons, CoreGamblePriceGroup.Light);
        Add("Metadata/Items/Weapons/OneHandWeapons/Claws/ClawGamble", GambleTabWeapons, CoreGamblePriceGroup.Light);
        Add("Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/ThrustingOneHandSwordGamble", GambleTabWeapons, CoreGamblePriceGroup.Light);
        Add("Metadata/Items/Weapons/OneHandWeapons/Daggers/DaggerGamble", GambleTabWeapons, CoreGamblePriceGroup.Light);
        Add("Metadata/Items/Weapons/OneHandWeapons/Daggers/RuneDaggerGamble", GambleTabWeapons, CoreGamblePriceGroup.Light);
        Add("Metadata/Items/Weapons/OneHandWeapons/Wands/WandGamble", GambleTabWeapons, CoreGamblePriceGroup.Light);

        AddArmours("Shields/Shield", GambleTabOffHand, CoreGamblePriceGroup.Light);
        Add("Metadata/Items/Quivers/QuiverGamble", GambleTabOffHand, CoreGamblePriceGroup.Quiver);

        AddArmours("BodyArmours/Body", GambleTabArmour, CoreGamblePriceGroup.Heavy);
        AddArmours("Helmets/Helmet", GambleTabArmour, CoreGamblePriceGroup.Light);
        AddArmours("Gloves/Gloves", GambleTabArmour, CoreGamblePriceGroup.Light);
        AddArmours("Boots/Boots", GambleTabArmour, CoreGamblePriceGroup.Light);

        Add("Metadata/Items/Belts/BeltGamble", GambleTabJewellery, CoreGamblePriceGroup.Belt);
        Add("Metadata/Items/Amulets/AmuletGamble", GambleTabJewellery, CoreGamblePriceGroup.Amulet);
        Add("Metadata/Items/Rings/RingGamble", GambleTabJewellery, CoreGamblePriceGroup.Ring);

        return map;
    }

    public GambaHooks(
        BalanceStudioState state,
        GambaCatalogBridge catalog,
        ExcitingHooks excitingHooks,
        Action<string> log,
        SystemSettingsCoordinator? settingsCoordinator = null)
    {
        _state = state;
        _catalog = catalog;
        _excitingHooks = excitingHooks;
        _log = log;
        _settingsCoordinator = settingsCoordinator;
        _state.GambaChanged += OnGambaStateChanged;
    }

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        _gamblesSub?.Dispose();
        _currencySub?.Dispose();
        _groundSub?.Dispose();
        _useClickSub?.Dispose();
        _useItemSub?.Dispose();
        _gamblesSub = GameEvents.Gambles.Add(ownerId, OnGambles);
        _currencySub = GameEvents.CurrencyUse.Add(ownerId, OnCurrencyUse);
        _groundSub = GameEvents.GroundItemPreparing.Add(ownerId, OnGroundItemPreparing);
        _useClickSub = GameEvents.Packet(InstanceItems.UseItemClickId).Add(ownerId, (player, bytes) => OnUseItemPacketAsync(player, bytes, sendResult: true));
        _useItemSub = GameEvents.Packet(InstanceItems.UseItemId).Add(ownerId, (player, bytes) => OnUseItemPacketAsync(player, bytes, sendResult: false));
        SyncValdoSystemSettings();
    }

    void OnGambaStateChanged()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        SyncValdoSystemSettings();
    }

    public void SyncValdoSystemSettings()
    {
        if (_settingsCoordinator is null || Volatile.Read(ref _disposed) != 0) return;
        var vd = _state.Current.Gamba.Valdo;
        if (!vd.Enabled)
        {
            _settingsCoordinator.ClearLayer("gamba_valdo");
            return;
        }
        var overrides = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        if (vd.MapModsMin != ValdoGambaConfig.DefaultMapModsMin)
            overrides["valdo_map_mods_min"] = vd.MapModsMin;
        if (vd.MapModsMax != ValdoGambaConfig.DefaultMapModsMax)
            overrides["valdo_map_mods_max"] = vd.MapModsMax;
        if (Math.Abs(vd.VoidMapChancePct - ValdoGambaConfig.DefaultVoidMapChancePct) > 1e-6)
            overrides["valdo_void_map_chance_pct"] = vd.VoidMapChancePct;
        if (overrides.Count == 0)
            _settingsCoordinator.ClearLayer("gamba_valdo");
        else
            _settingsCoordinator.SetLayer("gamba_valdo", overrides: overrides);
    }

    async Task<bool> OnUseItemPacketAsync(Player player, byte[] bytes, bool sendResult)
    {
        if (Volatile.Read(ref _disposed) != 0) return false;
        if (await OnValdoBoxPacketAsync(player, bytes, sendResult)) return true;
        return await OnStackedDeckPacketAsync(player, bytes, sendResult);
    }

    // ---- 0) Vendor Gold Gambling (GameEvents.Gambles) ----

    /// <summary>Core 3.29 vendor gamble gold price formula (mirrors Core NPC/Vendors/Gambling.cs).</summary>
    internal static uint GamblePrice(CoreGamblePriceGroup group, int characterLevel)
    {
        int level = Math.Clamp(characterLevel, 4, 83);
        double price = group switch
        {
            CoreGamblePriceGroup.Heavy => Math.Pow(1.035, level) * (17.36 + 1.9328 * level),
            CoreGamblePriceGroup.Light => Math.Pow(1.035, level) * (12.51 + 1.9328 * level),
            CoreGamblePriceGroup.Quiver => 42.97 * Math.Pow(1.047, level),
            CoreGamblePriceGroup.Belt => 71.635 * Math.Pow(1.047, level),
            CoreGamblePriceGroup.Ring => 90.74 * Math.Pow(1.047, level),
            _ => 133.717 * Math.Pow(1.047, level),
        };
        return (uint)Math.Max(1, Math.Truncate(price));
    }

    /// <summary>Reprices untouched core offers from the league floor (<see cref="GambleWindow.PriceLevel"/>) down to <see cref="GambleWindow.CharacterLevel"/>.</summary>
    internal static int RepriceCoreOffers(GambleWindow window)
    {
        if (window.PriceLevel <= window.CharacterLevel) return 0;

        int changed = 0;
        var offers = window.Offers;
        for (int i = 0; i < offers.Count; i++)
        {
            var offer = offers[i];
            if (offer?.Shown is null) continue;
            if (!CoreOfferGroups.TryGetValue((offer.Shown.Id, offer.Tab), out var group)) continue;

            uint vanillaFloorGold = GamblePrice(group, window.PriceLevel);
            if (offer.Gold != vanillaFloorGold) continue;

            uint charLevelGold = GamblePrice(group, window.CharacterLevel);
            if (charLevelGold == offer.Gold) continue;

            offers[i] = offer with { Gold = charLevelGold };
            changed++;
        }
        return changed;
    }

    void OnGambles(GambleWindow window)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        if (!_state.Current.Gamba.PriceByCharacterLevel) return;
        if (window.PriceLevel <= window.CharacterLevel) return;
        RepriceCoreOffers(window);
    }

    // ---- 1 & 2) Orb of Chance + Ancient Orb (GameEvents.CurrencyUse, Hinekora's Lock safe) ----

    Task OnCurrencyUse(CurrencyUseContext ctx)
    {
        var snap = _state.Current;
        var gamba = snap.Gamba;
        // Vanilla draws from the live global overlay. Explicitly isolate both orbs
        // from it when their "Use loot weights" option is off.
        bool global = snap.Loot.UniqueWeights.Count != 0 || snap.Loot.TierBoosts.RareUniques.IsActive;
        if (!global && gamba.Chance.IsDefault && gamba.Ancient.IsDefault)
            return Task.CompletedTask;

        var items = Game.ItemsFor(ctx.Player);
        if (items.ByHash(ctx.Currency.TypeHash) is not { } curType)
            return Task.CompletedTask;

        if (curType.Id == CurrencyEffects.OrbOfChance && (global || !gamba.Chance.IsDefault))
        {
            HandleOrbOfChance(ctx, items, snap);
            return Task.CompletedTask;
        }

        if (curType.Id == CurrencyEffects.AncientOrb && (global || !gamba.Ancient.IsDefault))
        {
            HandleAncientOrb(ctx, items, snap);
            return Task.CompletedTask;
        }

        return Task.CompletedTask;
    }

    void HandleOrbOfChance(CurrencyUseContext ctx, ItemCatalog items, BalanceSnapshot snap)
    {
        var rolls = Game.RollsFor(ctx.Player);
        var uniques = Game.UniquesFor(ctx.Player);
        var target = ctx.Target;

        if (!TryAdmitChance(items, rolls, target, out var targetType))
            return; // let vanilla handle refusal/error cleanly

        if (!target.Synthesised && target.FracturedCount == 0 && !ItemRolls.HasRunesmithingEnchant(target, items))
        {
            var poolMap = GetChancePool(items, uniques, snap);
            if (poolMap.TryGetValue(targetType.Id, out var pool) && pool.Candidates.Length > 0 && pool.TotalWeight > 0)
            {
                double uniqueChance = snap.Gamba.Chance.Probability(pool.TotalWeight, Game.DropsFor(ctx.Player).EffectiveUniquePoolWeightCap());
                if (uniqueChance > 0 && ctx.Random.NextDouble() < uniqueChance)
                {
                    var chosen = OrbOfChanceUnique.PickCandidate(pool, ctx.Random);
                    if (TryBuildChancedUnique(items, uniques, targetType, target, chosen.Definition, ctx.Random) is { } uniqueItem)
                    {
                        ctx.Result = uniqueItem;
                        return;
                    }
                }
            }
        }

        var magicOrRare = rolls.Chance(target, ctx.Random);
        if (magicOrRare is not null)
            ctx.Result = magicOrRare;
    }

    void HandleAncientOrb(CurrencyUseContext ctx, ItemCatalog items, BalanceSnapshot snap)
    {
        var target = ctx.Target;
        if (target.Rarity != ItemRarity.Unique
            || target.Corrupted
            || target.Mirrored
            || target.Sockets.Any(s => s.Gem is not null)
            || items.ByHash(target.TypeHash) is not { } current
            || !ItemDrops.EquipmentClasses.Contains(current.Class) || current.Class is "Jewel" or "AbyssJewel")
            return; // let vanilla handle refusal

        var cfg = snap.Gamba.Ancient;
        var loot = snap.Loot;
        var reforged = Game.UniquesFor(ctx.Player).Reforge(
            target,
            name => _catalog.EffectiveAncientWeight(name, cfg, loot),
            ctx.Random);

        if (reforged is not null)
            ctx.Result = reforged;
        else
            ctx.Refusal = "No eligible unique candidates with current Balance Studio Ancient Orb weights.";
    }

    Dictionary<string, OrbOfChanceUnique.BaseUniquePool> GetChancePool(ItemCatalog items, UniqueCatalog uniques, BalanceSnapshot snap)
    {
        long itemRev = items.Revision;
        long uniqRev = uniques.Revision;
        var cur = Volatile.Read(ref _chanceCache);
        if (cur is not null
            && ReferenceEquals(cur.State, snap)
            && ReferenceEquals(cur.Items, items)
            && ReferenceEquals(cur.Uniques, uniques)
            && cur.ItemRev == itemRev
            && cur.UniqueRev == uniqRev)
            return cur.ByBase;

        lock (_cacheLock)
        {
            cur = _chanceCache;
            if (cur is not null
                && ReferenceEquals(cur.State, snap)
                && ReferenceEquals(cur.Items, items)
                && ReferenceEquals(cur.Uniques, uniques)
                && cur.ItemRev == itemRev
                && cur.UniqueRev == uniqRev)
                return cur.ByBase;

            var cfg = snap.Gamba.Chance;
            var loot = snap.Loot;
            var built = OrbOfChanceUnique.BuildLookup(items, uniques, name => _catalog.EffectiveChanceWeight(name, cfg, loot));
            var next = new ChancePoolCache(snap, items, uniques, itemRev, uniqRev, built);
            Volatile.Write(ref _chanceCache, next);
            return built;
        }
    }

    static bool TryAdmitChance(ItemCatalog catalog, ItemRolls rolls, Item item, out ItemCatalog.BaseType type)
    {
        type = null!;
        if (item.Rarity != ItemRarity.Normal
            || ItemModStats.IsLockedByCorruption(item, catalog.Mods)
            || item.Mirrored
            || item.Vestigial
            || !item.Components.Contains("Mods")
            || item.Components.Contains("Flask")
            || item.Components.Contains("Tincture")
            || rolls.HasEldritchImplicit(item))
            return false;

        if (catalog.ByHash(item.TypeHash) is not { Supported: true, Unmodifiable: false } found
            || !found.Components.Contains("Mods")
            || rolls.Pool(found, item).Count == 0)
            return false;

        type = found;
        return true;
    }

    static Item? TryBuildChancedUnique(ItemCatalog catalog, UniqueCatalog uniques,
        ItemCatalog.BaseType targetType, Item target, UniqueCatalog.Definition definition, Random random)
    {
        if (uniques.Create(definition with { ItemLevel = target.ItemLevel }, random) is not { } created)
            return null;

        if (created.TypeHash != target.TypeHash)
            return null;

        bool keepTargetImplicits = definition.Implicits is null;
        var mergedMods = new List<ItemMod>(created.Mods.Count + target.Mods.Count);
        for (int i = 0; i < target.Mods.Count; i++)
        {
            var m = target.Mods[i];
            if (m.Section == ModSection.Enchant || (keepTargetImplicits && m.Section == ModSection.Implicit))
                mergedMods.Add(m);
        }
        for (int i = 0; i < created.Mods.Count; i++)
        {
            var m = created.Mods[i];
            if (m.Section == ModSection.Enchant || (keepTargetImplicits && m.Section == ModSection.Implicit))
                continue;
            mergedMods.Add(m);
        }

        var chanced = created with
        {
            ItemLevel = target.ItemLevel,
            Quality = target.Quality,
            AlternateQualityType = target.AlternateQualityType,
            DefenceBaseRoll = target.DefenceBaseRoll,
            Sockets = target.Sockets,
            Links = target.Links,
            Influences = target.Influences | created.Influences,
            SkinTransferSource = target.SkinTransferSource,
            MemoryStrands = target.MemoryStrands,
            Intangibility = target.Intangibility,
            Split = target.Split,
            Note = target.Note,
            ContentData = target.ContentData,
            Corrupted = target.Corrupted,
            Mods = mergedMods,
            Identified = true,
        };

        if (!RequiresUniqueFixedSockets(chanced, targetType, definition, catalog))
            return chanced;

        bool hasSocketedGem = false;
        for (int i = 0; i < target.Sockets.Count; i++)
        {
            if (target.Sockets[i].Gem is not null)
            {
                hasSocketedGem = true;
                break;
            }
        }

        var withFixedSockets = UniqueCatalog.WithUniqueSockets(chanced, targetType, catalog, random, fixedOnly: true);
        if (!hasSocketedGem || ReferenceEquals(withFixedSockets, chanced))
            return withFixedSockets;

        bool noWhite = ItemModStats.Local(chanced, catalog.Mods).ContainsKey(Stat.LocalSocketsCannotBeWhite);
        var preserved = new ItemSocket[withFixedSockets.Sockets.Count];
        for (int i = 0; i < preserved.Length; i++)
            preserved[i] = withFixedSockets.Sockets[i];

        for (int i = 0; i < target.Sockets.Count; i++)
        {
            var gem = target.Sockets[i].Gem;
            if (gem is null)
                continue;
            if (i >= preserved.Length)
                return null;
            var nextColour = preserved[i].Colour;
            if (nextColour == SocketColour.Abyss)
                return null;
            if (nextColour == SocketColour.White)
            {
                preserved[i] = preserved[i] with { Gem = gem };
                continue;
            }
            var targetColour = target.Sockets[i].Colour;
            if (targetColour == SocketColour.Abyss || (noWhite && targetColour == SocketColour.White))
                return null;
            preserved[i] = new ItemSocket(targetColour, gem);
        }

        return withFixedSockets with { Sockets = preserved };
    }

    static bool RequiresUniqueFixedSockets(Item chanced, ItemCatalog.BaseType targetType,
        UniqueCatalog.Definition definition, ItemCatalog catalog)
    {
        if (chanced.Rarity == ItemRarity.Unique
            && targetType.Id == "Metadata/Items/Armours/BodyArmours/BodyInt1")
        {
            bool hasExplicit = false;
            for (int i = 0; i < chanced.Mods.Count; i++)
            {
                if (chanced.Mods[i].Section == ModSection.Explicit)
                {
                    hasExplicit = true;
                    break;
                }
            }
            if (!hasExplicit)
                return true;
        }

        bool uniqueOwnsImplicits = definition.Implicits is not null;
        for (int i = 0; i < chanced.Mods.Count; i++)
        {
            var mod = chanced.Mods[i];
            if (mod.Section is not (ModSection.Explicit or ModSection.Hidden)
                && !(uniqueOwnsImplicits && mod.Section == ModSection.Implicit))
                continue;
            if (catalog.Mods.ByHash(mod.Hash) is not { } row)
                continue;
            for (int s = 0; s < row.Stats.Count; s++)
            {
                if (row.Stats[s].Id is Stat.LocalHasNoSockets
                    or Stat.LocalHasXAbyssSockets
                    or Stat.LocalCannotHaveNonAbyssalSockets
                    or Stat.LocalSixLinkedRandomSockets
                    or Stat.LocalAllSocketsAreWhite
                    or Stat.LocalHasXSockets)
                    return true;
            }
        }

        return false;
    }

    // ---- 3) Voidborn Reliquary Key (GameEvents.GroundItemPreparing) ----

    Item OnGroundItemPreparing(Player player, Item item)
    {
        var cfg = _state.Current.Gamba.Voidborn;
        if (!cfg.IsActive) return item;
        if (player.Layout.Id != VoidbornAreaId) return item;
        if (item.RelicStyle is null or 0) return item;
        if (_voidbornProcessed.TryGetValue(item, out _)) return item;

        _voidbornProcessed.AddOrUpdate(item, Marker);

        var pool = GetVoidbornPool(cfg);
        if (pool.Outcomes.Length == 0 || pool.TotalWeight <= 0)
            return item;

        var rng = Game.AreaRng(player);
        for (int attempt = 0; attempt < 6; attempt++)
        {
            double pick = rng.NextDouble() * pool.TotalWeight;
            int idx = BinarySearchVoidborn(pool.Outcomes, pick);
            var chosen = pool.Outcomes[idx];
            if (CreateFoilReward(player, chosen.Reward, rng, VoidbornItemLevel) is { } created)
            {
                var replaced = created with { RelicStyle = chosen.Foil };
                _voidbornProcessed.AddOrUpdate(replaced, Marker);
                _excitingHooks.MarkProcessed(replaced);
                _log($"[gamba] Voidborn Reliquary rerolled -> {chosen.Reward} (foil {chosen.Foil})");
                return replaced;
            }
        }

        return item;
    }

    VoidbornPoolCache GetVoidbornPool(VoidbornGambaConfig cfg)
    {
        var cur = Volatile.Read(ref _voidbornCache);
        if (cur is not null && ReferenceEquals(cur.State, cfg)) return cur;

        lock (_cacheLock)
        {
            cur = _voidbornCache;
            if (cur is not null && ReferenceEquals(cur.State, cfg)) return cur;

            var list = new List<VoidbornOutcome>();
            double acc = 0;
            foreach (var u in _catalog.VoidbornUniques)
            {
                double mult = _catalog.EffectiveVoidbornMultiplier(u, cfg);
                if (!double.IsFinite(mult) || mult <= 0) continue;
                foreach (var f in u.Foils)
                {
                    double w = f.Weight * mult;
                    if (!double.IsFinite(w) || w <= 0) continue;
                    acc += w;
                    list.Add(new VoidbornOutcome(u.Name, f.Foil, acc));
                }
            }
            var built = new VoidbornPoolCache(cfg, [.. list], acc);
            Volatile.Write(ref _voidbornCache, built);
            return built;
        }
    }

    static int BinarySearchVoidborn(VoidbornOutcome[] arr, double pick)
    {
        int lo = 0, hi = arr.Length - 1;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (arr[mid].CumWeight < pick) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }

    internal static UniqueCatalog.Definition? PickFoilDefinition(UniqueCatalog uniques, string name, Random random, byte? level)
    {
        string key = UniqueCatalog.NameKey(name);
        int variant = name.LastIndexOf(" (", StringComparison.Ordinal);
        UniqueCatalog.Definition definition;
        if (variant > 0 && name.EndsWith(')') && uniques.Find(name) is { CreationVariant: not null } chosen
            && UniqueCatalog.NameKey(chosen.Name).Equals(UniqueCatalog.NameKey(name[..variant]), StringComparison.OrdinalIgnoreCase))
            definition = chosen;
        else
        {
            var matches = uniques.All.Where(d => UniqueCatalog.NameKey(d.Name).Equals(key, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length == 0) return null;
            definition = matches[random.Next(matches.Length)];
        }
        return level is byte ilvl ? definition with { ItemLevel = ilvl } : definition;
    }

    static Item? CreateFoilReward(Player player, string name, Random random, byte? level = null)
    {
        var uniques = Game.UniquesFor(player);
        if (PickFoilDefinition(uniques, name, random, level) is { } definition)
            return uniques.Create(definition, random);

        // Stock maps and the catalogue fallback have no definition to pass to Create.
        string key = UniqueCatalog.NameKey(name);
        if (uniques.NamedMap(name, random) is { } map) return level is byte ilvl ? map with { ItemLevel = ilvl } : map;
        if (key.Equals("Impossible Escape", StringComparison.OrdinalIgnoreCase) && ImpossibleEscapeCatalogue.All is { Count: > 0 } keystones)
        {
            var jewel = ImpossibleEscapeCatalogue.Create(Game.ItemsFor(player), keystones[random.Next(keystones.Count)].Name);
            return jewel is not null && level is byte lvl ? jewel with { ItemLevel = lvl } : jewel;
        }
        return null;
    }

    // ---- 4) Valdo's Puzzle Box (GameEvents.Packet 0x57 / 0x58, atomic consume + cursor sync) ----

    internal ValdoOutcomeRow? PickValdoOutcome(BalanceSnapshot snap, Random rng)
    {
        var pool = GetValdoPool(snap);
        if (pool.Outcomes.Length == 0 || pool.TotalWeight <= 0) return null;
        double pick = rng.NextDouble() * pool.TotalWeight;
        int idx = BinarySearchValdo(pool.Outcomes, pick);
        return pool.Outcomes[idx].Row;
    }

    ValdoPoolCache GetValdoPool(BalanceSnapshot snap)
    {
        var cur = Volatile.Read(ref _valdoCache);
        if (cur is not null && ReferenceEquals(cur.State, snap)) return cur;

        lock (_cacheLock)
        {
            cur = _valdoCache;
            if (cur is not null && ReferenceEquals(cur.State, snap)) return cur;

            var vdCfg = snap.Gamba.Valdo;
            var loot = snap.Loot;
            var list = new List<ValdoPoolEntry>(_catalog.ValdoOutcomes.Count);
            double acc = 0;
            foreach (var row in _catalog.ValdoOutcomes)
            {
                double w = _catalog.EffectiveValdoOutcomeWeight(row, vdCfg, loot);
                if (!double.IsFinite(w) || w <= 0) continue;
                acc += w;
                list.Add(new ValdoPoolEntry(row, acc));
            }
            var built = new ValdoPoolCache(snap, [.. list], acc);
            Volatile.Write(ref _valdoCache, built);
            return built;
        }
    }

    static int BinarySearchValdo(ValdoPoolEntry[] arr, double pick)
    {
        int lo = 0, hi = arr.Length - 1;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (arr[mid].CumWeight < pick) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }

    void EnsureValdoAreas()
    {
        if (Volatile.Read(ref _valdoAreas) is not null) return;
        lock (_cacheLock)
        {
            if (_valdoAreas is not null) return;
            var map = new Dictionary<string, ValdoAreaInfo>(StringComparer.Ordinal);
            var fallback = new List<ValdoAreaInfo>();
            foreach (var row in ClientTables.TableOrEmpty("WorldAreas"))
            {
                if (row.Text("Id") is not { Length: > 0 } id || row.IntOrNull("HASH16") is not int hash) continue;
                var info = new ValdoAreaInfo((ushort)hash, id, row.Text("Name") ?? id);
                if (map.TryAdd(id, info)
                    && id.StartsWith("MapWorlds", StringComparison.Ordinal)
                    && row.BoolOrNull("IsMapArea") == true
                    && row.BoolOrNull("IsUniqueMapArea") != true)
                {
                    fallback.Add(info);
                }
            }
            Volatile.Write(ref _valdoFallbackLayouts, [.. fallback]);
            Volatile.Write(ref _valdoAreas, map);
        }
    }

    async Task<bool> OnValdoBoxPacketAsync(Player player, byte[] bytes, bool sendResult)
    {
        var snap = _state.Current;
        if (!snap.Gamba.Valdo.Enabled) return false;
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return false;

        int minLen = sendResult ? 10 : InstanceItems.UseItemLength;
        if (bytes.Length < minLen) return false;

        var use = sendResult ? InstanceItems.ReadUseItemClick(bytes) : InstanceItems.ReadUseItem(bytes);
        var items = Game.ItemsOf(player);
        var itemCatalog = Game.ItemsFor(player);

        byte? row = null;
        foreach (uint inv in new[] { use.InventoryId, use.InventoryId + 1 })
        {
            if (PlayerInventories.Row(inv) is byte candidate && items.Items(candidate).Any(i => i.Id == use.ItemId))
            {
                row = candidate;
                break;
            }
        }
        if (row is not (PlayerInventories.MainInventory or PlayerInventories.ExpandedInventory))
            return false;
        if (items.Items(row.Value).FirstOrDefault(i => i.Id == use.ItemId) is not { } item)
            return false;
        if (item.Item.MercenaryLocked || GameEvents.HoldsItems(player, row.Value))
            return false;
        if (itemCatalog.ByHash(item.Item.TypeHash) is not { } type || !type.Id.Equals(ValdoBoxId, StringComparison.Ordinal))
            return false; // not a Valdo's Puzzle Box -> let vanilla / other handlers handle

        var modPlayer = Program.PlayerOf(player);
        uint sourceInvId = PlayerInventories.InventoryId(row.Value);
        if (items.Items(PlayerInventories.Cursor).Count > 0)
        {
            await modPlayer.Tell("Empty your cursor before opening Valdo's Puzzle Box.");
            await SendUseResultIfNeeded(player, sourceInvId, item.Id, sendResult, ok: false);
            return true;
        }

        var rng = Game.AreaRng(player);
        var outcome = PickValdoOutcome(snap, rng);
        var map = outcome is not null ? CreateValdoMap(player, outcome, snap.Gamba.Valdo, rng) : null;
        if (outcome is null || map is null)
        {
            await modPlayer.Tell("Valdo's Puzzle Box cannot open: no eligible outcomes with current Balance Studio weights.");
            await SendUseResultIfNeeded(player, sourceInvId, item.Id, sendResult, ok: false);
            return true;
        }

        PlayerInventories.Consumption? consumed = null;
        InventoryItem? held = null;
        Saves.Atomically(() =>
        {
            if (items.Items(PlayerInventories.Cursor).Count > 0) return;
            if (items.ConsumeOne(row.Value, item.Id) is not { } taken) return;
            consumed = taken;
            held = items.Put(PlayerInventories.Cursor, new InventoryItem(items.NewItemId(), 0, 0, map));
        });
        if (consumed is null || held is null)
        {
            await SendUseResultIfNeeded(player, sourceInvId, item.Id, sendResult, ok: false);
            return true;
        }

        uint cursorInvId = PlayerInventories.InventoryId(PlayerInventories.Cursor);
        await modPlayer.Send(InstanceItems.InventoryChange(sourceInvId, items.NextRevision(row.Value), [item.Id],
            consumed.Left is { } left ? [left] : []), $"0x00bf inventory {sourceInvId}: Valdo's Puzzle Box {item.Id} consumed (gamba)");
        await modPlayer.Send(InstanceItems.ItemUsed(item.Item.TypeHash, sourceInvId, item.Id),
            $"0x0263 Valdo's Puzzle Box {item.Id} used");
        await modPlayer.Send(InstanceItems.InventoryChange(cursorInvId, items.NextRevision(PlayerInventories.Cursor), [], [held]),
            $"0x00bf cursor ({cursorInvId}): Valdo Map {held.Id} ({outcome.Reward})");
        await SendUseResultIfNeeded(player, sourceInvId, consumed.Left?.Id ?? item.Id, sendResult, ok: true);
        _log($"[gamba] Valdo's Puzzle Box -> {map.ContentData?.GetValueOrDefault(ValdoAreaKey) ?? "no layout"}, reward {outcome.Reward} (foil {map.RelicStyle})");
        return true;
    }

    Item? CreateValdoMap(Player player, ValdoOutcomeRow outcome, ValdoGambaConfig cfg, Random rng)
    {
        var catalog = Game.ItemsFor(player);
        if (catalog.Find(ValdoMapId) is not { Supported: true } mapType) return null;

        var pool = new List<(ModCatalog.Mod Mod, int Weight)>(_catalog.ValdoMapMods.Count);
        foreach (var entry in _catalog.ValdoMapMods)
        {
            int w = _catalog.EffectiveValdoMapModWeight(entry, cfg);
            if (w <= 0) continue;
            if (catalog.Mods.ById(entry.ModId) is { } mod)
                pool.Add((mod, w));
        }
        if (pool.Count == 0)
        {
            // Fallback to unweighted stock pool if user disabled every single Valdo map mod
            foreach (var entry in _catalog.ValdoMapMods)
                if (entry.BaseWeight > 0 && catalog.Mods.ById(entry.ModId) is { } mod)
                    pool.Add((mod, entry.BaseWeight));
        }
        if (pool.Count == 0) return null;

        int min = Math.Clamp(cfg.MapModsMin, 1, pool.Count);
        int max = Math.Clamp(cfg.MapModsMax, min, pool.Count);
        int count = rng.Next(min, max + 1);
        var chosen = new List<ModCatalog.Mod>(count);
        var families = new HashSet<int>();

        if (cfg.VoidMapChancePct > 0 && rng.NextDouble() * 100.0 < cfg.VoidMapChancePct
            && catalog.Mods.ById(ValdoVoidModId) is { } voidMod)
        {
            chosen.Add(voidMod);
            families.UnionWith(voidMod.Families);
        }

        while (chosen.Count < count)
        {
            var open = pool.Where(m => !chosen.Contains(m.Mod) && !m.Mod.Families.Any(families.Contains)).ToList();
            long total = 0;
            for (int i = 0; i < open.Count; i++) total += open[i].Weight;
            if (total <= 0) break;
            long pick = rng.NextInt64(total);
            ModCatalog.Mod next = open[^1].Mod;
            for (int i = 0; i < open.Count; i++)
            {
                pick -= open[i].Weight;
                if (pick < 0) { next = open[i].Mod; break; }
            }
            chosen.Add(next);
            families.UnionWith(next.Families);
        }

        // MapSupporterAdditionalModifiers: "Area has N additional random Modifiers", rolled as ordinary T16 map affixes.
        int extra = chosen.Sum(m => m.Stats.Where(s => s.Id == Stat.MapNumberOfAdditionalMods).Sum(s => s.Min));
        if (extra > 0)
        {
            var tags = (catalog.Find("Metadata/Items/Maps/MapKeyTier16") ?? mapType).Tags;
            var affixes = catalog.Mods.All.Where(m => m.Domain == 5 && m.GenerationType is 1 or 2 && m.Level <= ValdoAreaLevel
                && m.WeightFor(tags) > 0).ToList();
            for (int i = 0; i < extra; i++)
            {
                var open = affixes.Where(m => !chosen.Contains(m) && !m.Families.Any(families.Contains)).ToList();
                int total = open.Sum(m => m.WeightFor(tags));
                if (total <= 0) break;
                int pick = rng.Next(total);
                var next = open.First(m => (pick -= m.WeightFor(tags)) < 0);
                chosen.Add(next);
                families.UnionWith(next.Families);
            }
        }

        byte foil = cfg.FoilOverride is >= 7 and <= 12 ? (byte)cfg.FoilOverride : outcome.Foil;
        var content = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [ValdoRewardKey] = outcome.Reward,
            [ValdoFoilKey] = foil.ToString(CultureInfo.InvariantCulture),
        };

        EnsureValdoAreas();
        ValdoAreaInfo? layout = outcome.AreaId is { } areaId && _valdoAreas is { } areaMap && areaMap.TryGetValue(areaId, out var found)
            ? found
            : (_valdoFallbackLayouts is { Length: > 0 } fb ? fb[rng.Next(fb.Length)] : null);
        if (layout is not null) content[ValdoAreaKey] = layout.Id;

        uint? rewardWord = CreateFoilReward(player, outcome.Reward, rng) is { NameWords.Count: > 0 } rewardItem
            ? rewardItem.NameWords[0] : null;
        return ItemCatalog.Create(mapType) with
        {
            ItemLevel = ValdoAreaLevel,
            Rarity = ItemRarity.Rare,
            Identified = true,
            NameWords = Game.RollsFor(player).RareName(mapType, rng),
            RelicStyle = foil,
            Mods = [.. chosen.Select(m => m.Roll(ModSection.Explicit, rng))],
            ContentData = content,
            MapKey = new MapKeyData(RewardWord: rewardWord, Area: layout?.Hash16),
        };
    }

    // ---- 5) Stacked Deck (GameEvents.Packet 0x57 / 0x58, atomic consume + sync) ----

    async Task<bool> OnStackedDeckPacketAsync(Player player, byte[] bytes, bool sendResult)
    {
        var snap = _state.Current;
        if (!snap.Gamba.StackedDeck.IsActive) return false;
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return false;

        int minLen = sendResult ? 10 : InstanceItems.UseItemLength;
        if (bytes.Length < minLen) return false;

        var use = sendResult ? InstanceItems.ReadUseItemClick(bytes) : InstanceItems.ReadUseItem(bytes);
        var items = Game.ItemsOf(player);
        var itemCatalog = Game.ItemsFor(player);

        // Check Stash first (identical order to Items.UseItemCore)
        bool stashAllowed = Game.StashItemsUsable(player);
        if (stashAllowed && Game.StashOf(player) is { } stash && stash.TabOf(use.InventoryId) is int stashTab)
        {
            if (stash.Inventory(stashTab).Items.FirstOrDefault(i => i.Id == use.ItemId) is not { } stashItem
                || itemCatalog.ByHash(stashItem.Item.TypeHash) is not { } stashType
                || stashType.Id != Game.StackedDeck)
                return false; // not a Stacked Deck -> let vanilla handle

            uint stashInvId = stash.InventoryOf(stashTab);
            if (stash.IsTrade || stash.IsPublic(stashTab))
            {
                await SendUseResultIfNeeded(player, stashInvId, use.ItemId, sendResult, ok: false);
                return true;
            }

            var (ok, leftId) = await UseStackedDeckFromStashCustomAsync(player, items, stash, stashTab, stashItem, stashType, use.Flag, snap);
            await SendUseResultIfNeeded(player, stashInvId, ok ? leftId : use.ItemId, sendResult, ok);
            return true;
        }

        // Check Player Inventory
        byte? row = null;
        foreach (uint inv in new[] { use.InventoryId, use.InventoryId + 1 })
        {
            if (PlayerInventories.Row(inv) is byte candidate && items.Items(candidate).Any(i => i.Id == use.ItemId))
            {
                row = candidate;
                break;
            }
        }
        if (row is not byte r || items.Items(r).FirstOrDefault(i => i.Id == use.ItemId) is not { } item)
            return false;

        if (item.Item.MercenaryLocked || r == PlayerInventories.MercenaryTemporary || GameEvents.HoldsItems(player, r))
            return false;

        if (itemCatalog.ByHash(item.Item.TypeHash) is not { } type || type.Id != Game.StackedDeck)
            return false; // not a Stacked Deck -> let vanilla handle

        uint rowInvId = PlayerInventories.InventoryId(r);
        var (invOk, invLeftId) = await UseStackedDeckCustomAsync(player, items, r, item, type, use.Flag, snap);
        await SendUseResultIfNeeded(player, rowInvId, invOk ? invLeftId : use.ItemId, sendResult, invOk);
        return true;
    }

    static async Task SendUseResultIfNeeded(Player player, uint invId, uint? flashItemId, bool sendResult, bool ok)
    {
        if (sendResult && !player.Closed && !player.LeavingArea && flashItemId is uint targetId)
            await Program.Send(player, InstanceItems.ItemUseResult(invId, targetId, ok ? (byte)1 : (byte)0),
                $"0x0174 item use result inv=0x{invId:x} item=0x{targetId:x} ok={(ok ? 1 : 0)}");
    }

    internal string? PickStackedCardId(BalanceSnapshot snap, Random rng)
    {
        var pool = GetStackedDeckPool(snap);
        if (pool.Cards.Length == 0 || pool.TotalWeight <= 0) return null;
        double pick = rng.NextDouble() * pool.TotalWeight;
        int idx = BinarySearchCard(pool.Cards, pick);
        return pool.Cards[idx].BaseTypeId;
    }

    Item? DrawCustomStackedCard(Player player, BalanceSnapshot snap)
    {
        if (PickStackedCardId(snap, Game.AreaRng(player)) is not { } cardId) return null;
        var catalog = Game.ItemsFor(player);
        return catalog.Find(cardId) is { Supported: true } bt
            ? ItemCatalog.Create(bt) with { StackSize = 1 }
            : null;
    }

    StackedDeckPoolCache GetStackedDeckPool(BalanceSnapshot snap)
    {
        var cur = Volatile.Read(ref _stackedCache);
        if (cur is not null && ReferenceEquals(cur.State, snap)) return cur;

        lock (_cacheLock)
        {
            cur = _stackedCache;
            if (cur is not null && ReferenceEquals(cur.State, snap)) return cur;

            var sdCfg = snap.Gamba.StackedDeck;
            var loot = snap.Loot;
            var list = new List<CardOutcome>();
            double acc = 0;
            foreach (var card in _catalog.StackedCards)
            {
                double w = _catalog.EffectiveStackedCardWeight(card, sdCfg, loot);
                if (!double.IsFinite(w) || w <= 0) continue;
                acc += w;
                list.Add(new CardOutcome(card.Id, acc));
            }
            var built = new StackedDeckPoolCache(snap, [.. list], acc);
            Volatile.Write(ref _stackedCache, built);
            return built;
        }
    }

    static int BinarySearchCard(CardOutcome[] arr, double pick)
    {
        int lo = 0, hi = arr.Length - 1;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (arr[mid].CumWeight < pick) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }

    async Task<(bool Ok, uint? LeftId)> UseStackedDeckCustomAsync(Player player, PlayerInventories items, byte row, InventoryItem item, ItemCatalog.BaseType type, byte flag, BalanceSnapshot snap)
    {
        if (DeckIsGroundFlag(flag))
        {
            if (Game.InTown(player) || !GameEvents.AllowsLoot(player)) return (false, null);
            if (DrawCustomStackedCard(player, snap) is not { } groundCard) return (false, null);
            if (Saves.Atomically(() => items.ConsumeOne(row, item.Id, freshId: true)) is not { } taken) return (false, null);
            uint invId = PlayerInventories.InventoryId(row);
            await Program.Send(player, InstanceItems.InventoryChange(invId, items.NextRevision(row), [item.Id],
                taken.Left is { } left ? [left] : []), $"0x00bf inventory {invId}: {type.Name} consumed (gamba)");
            await Program.Send(player, InstanceItems.ItemUsed(item.Item.TypeHash, invId, item.Id), $"0x0263 {type.Name} used");
            await DropDrawnCardAsync(player, groundCard);
            await SendCardDrawnAsync(player, groundCard);
            return (true, taken.Left?.Id);
        }

        bool allowCursor = flag != Game.DeckOpenToInventory;
        bool announce = flag == Game.DeckOpenToInventory;
        if (DrawCustomStackedCard(player, snap) is not { } card) return (false, null);

        var drawn = Saves.Atomically<
            (PlayerInventories.Consumption Taken, byte DestRow, IReadOnlyList<uint> Removed, IReadOnlyList<InventoryItem> Added)?>
            (() =>
        {
            bool toCursor = allowCursor && row != PlayerInventories.Cursor && items.Items(PlayerInventories.Cursor).Count == 0;
            if (!toCursor && !items.Fits(PlayerInventories.MainInventory, card, Game.ShapeOf)) return null;
            if (items.ConsumeOne(row, item.Id, freshId: true) is not { } consumed) return null;
            if (toCursor)
            {
                var onCursor = items.Add(PlayerInventories.Cursor, 0, 0, card);
                return (consumed, PlayerInventories.Cursor, [], [onCursor]);
            }
            var stacked = items.AddStacked(PlayerInventories.MainInventory, card, Game.ShapeOf);
            return (consumed, PlayerInventories.MainInventory, [.. stacked.Changed.Select(i => i.Id)], [.. stacked.Changed, .. stacked.Added]);
        });

        if (drawn is not { } result) return (false, null);

        uint sourceInvId = PlayerInventories.InventoryId(row);
        if (result.DestRow == row)
        {
            var removed = new List<uint> { item.Id };
            foreach (uint cid in result.Removed) if (!removed.Contains(cid)) removed.Add(cid);
            var added = new List<InventoryItem>();
            if (result.Taken.Left is { } left) added.Add(left);
            added.AddRange(result.Added);
            await Program.Send(player,
                InstanceItems.InventoryChange(sourceInvId, items.NextRevision(row), removed, added),
                $"0x00bf inventory {sourceInvId}: {type.Name} opened into same inventory (gamba)");
        }
        else
        {
            await Program.Send(player,
                InstanceItems.InventoryChange(sourceInvId, items.NextRevision(row), [item.Id],
                    result.Taken.Left is { } left ? [left] : []),
                $"0x00bf inventory {sourceInvId}: {type.Name} consumed (gamba)");
            uint destInvId = PlayerInventories.InventoryId(result.DestRow);
            await Program.Send(player,
                InstanceItems.InventoryChange(destInvId, items.NextRevision(result.DestRow), result.Removed, result.Added),
                $"0x00bf inventory {destInvId}: {type.Name} drew divination card (gamba)");
        }
        await Program.Send(player, InstanceItems.ItemUsed(item.Item.TypeHash, sourceInvId, item.Id), $"0x0263 {type.Name} used");
        if (announce) await SendCardDrawnAsync(player, card);
        return (true, result.Taken.Left?.Id);
    }

    async Task<(bool Ok, uint? LeftId)> UseStackedDeckFromStashCustomAsync(Player player, PlayerInventories items, AccountStash stash, int tab, InventoryItem item, ItemCatalog.BaseType type, byte flag, BalanceSnapshot snap)
    {
        if (DeckIsGroundFlag(flag))
        {
            if (Game.InTown(player) || !GameEvents.AllowsLoot(player)) return (false, null);
            if (DrawCustomStackedCard(player, snap) is not { } groundCard) return (false, null);
            var taken = Saves.Atomically<(bool Ok, InventoryItem? Left)>(() =>
            {
                if (stash.IsTrade || stash.IsPublic(tab)) return (false, null);
                if (stash.Inventory(tab).Items.FirstOrDefault(i => i.Id == item.Id) is not { } now) return (false, null);
                if (now.Item.StackSize <= 1) return (stash.Take(tab, item.Id) is not null, null);
                return stash.Shrink(tab, item.Id, 1, freshId: true) is { } shrunk ? (true, shrunk) : (false, null);
            });
            if (!taken.Ok) return (false, null);
            await Game.SendTabChange(player, stash, tab, [item.Id], taken.Left is { } rem ? [rem] : [],
                taken.Left is null ? $"0x00bf stash tab {tab}: {type.Name} emptied (gamba)" : $"0x00bf stash tab {tab}: {type.Name} now {taken.Left.Item.StackSize} (gamba)");
            await Program.Send(player, InstanceItems.ItemUsed(item.Item.TypeHash, stash.InventoryOf(tab), item.Id), $"0x0263 {type.Name} used");
            await DropDrawnCardAsync(player, groundCard);
            await SendCardDrawnAsync(player, groundCard);
            return (true, taken.Left?.Id);
        }

        bool allowCursor = flag != Game.DeckOpenToInventory;
        bool announce = flag == Game.DeckOpenToInventory;
        if (DrawCustomStackedCard(player, snap) is not { } card) return (false, null);

        var drawn = Saves.Atomically<
            (InventoryItem? Left, byte DestRow, IReadOnlyList<uint> Removed, IReadOnlyList<InventoryItem> Added)?>
            (() =>
        {
            if (stash.IsTrade || stash.IsPublic(tab)) return null;
            if (stash.Inventory(tab).Items.FirstOrDefault(i => i.Id == item.Id) is not { } current) return null;
            bool toCursor = allowCursor && items.Items(PlayerInventories.Cursor).Count == 0;
            if (!toCursor && !items.Fits(PlayerInventories.MainInventory, card, Game.ShapeOf)) return null;
            InventoryItem? left = null;
            if (current.Item.StackSize <= 1)
            {
                if (stash.Take(tab, item.Id) is null) return null;
            }
            else
            {
                if (stash.Shrink(tab, item.Id, 1, freshId: true) is not { } shrunk) return null;
                left = shrunk;
            }
            if (toCursor)
            {
                var onCursor = items.Add(PlayerInventories.Cursor, 0, 0, card);
                return (left, PlayerInventories.Cursor, [], [onCursor]);
            }
            var stacked = items.AddStacked(PlayerInventories.MainInventory, card, Game.ShapeOf);
            return (left, PlayerInventories.MainInventory, [.. stacked.Changed.Select(i => i.Id)], [.. stacked.Changed, .. stacked.Added]);
        });

        if (drawn is not { } result) return (false, null);

        await Game.SendTabChange(player, stash, tab, [item.Id],
            result.Left is { } remaining ? [remaining] : [],
            result.Left is null ? $"0x00bf stash tab {tab}: {type.Name} emptied (gamba)" : $"0x00bf stash tab {tab}: {type.Name} now {result.Left.Item.StackSize} (gamba)");
        uint destInvId = PlayerInventories.InventoryId(result.DestRow);
        await Program.Send(player,
            InstanceItems.InventoryChange(destInvId, items.NextRevision(result.DestRow), result.Removed, result.Added),
            $"0x00bf inventory {destInvId}: {type.Name} drew divination card (gamba)");
        await Program.Send(player, InstanceItems.ItemUsed(item.Item.TypeHash, stash.InventoryOf(tab), item.Id), $"0x0263 {type.Name} used");
        if (announce) await SendCardDrawnAsync(player, card);
        return (true, result.Left?.Id);
    }

    static async Task SendCardDrawnAsync(Player player, Item card)
    {
        string name = Game.ItemsFor(player).ByHash(card.TypeHash)?.Name ?? $"0x{card.TypeHash:x8}";
        await Program.Send(player, InstanceProtocol.GameMessage(InstanceProtocol.GameMessageSource.ClientString,
            CardDrawnFromDeckString, stringArgs: [name]), $"0x0018 card drawn from the deck: {name}");
    }

    static async Task DropDrawnCardAsync(Player player, Item card)
    {
        var (x, y) = player.Walk.Position(Game.AreaTime(player));
        var rng = Game.AreaRng(player);
        var cell = player.Layout.Near((x + rng.Next(-2, 3), y + rng.Next(-2, 3)));
        var ground = new WorldItemObject(cell.X, cell.Y, card) { PlayerDropped = true };
        uint id = player.Instance.Ground.Add(ground, player);
        string name = Game.ItemsFor(player).ByHash(card.TypeHash)?.Name ?? $"0x{card.TypeHash:x8}";
        await Game.SendGroundItem(player, id, ground, $"0x02bb Stacked Deck drew {name} onto the ground (gamba)", justDropped: true);
    }

    public string BuildChatSummary()
    {
        var g = _state.Current.Gamba;
        if (!g.AnyActive)
            return "[balance-studio] Gamba: OFF (vanilla). Configure Orb of Chance, Ancient Orb, Voidborn Reliquary, Stacked Deck & Valdo's Puzzle Box in the web editor.";

        var parts = new List<string>();
        if (g.PriceByCharacterLevel)
            parts.Add("VendorPrice=CharLevel");
        if (!g.Chance.IsDefault)
            parts.Add($"Chance({g.Chance.BaseUniqueChancePct:0.##}%, {(g.Chance.UseLootWeights ? "+Loot, " : "")}{(g.Chance.RareUniques.IsActive ? $"T0/T1×{g.Chance.RareUniques.Multiplier:0.##}, " : "")}{g.Chance.UniqueWeights.Count} ov)");
        if (!g.Ancient.IsDefault)
            parts.Add($"Ancient({(g.Ancient.UseLootWeights ? "+Loot, " : "")}{(g.Ancient.RareUniques.IsActive ? $"T0/T1×{g.Ancient.RareUniques.Multiplier:0.##}, " : "")}{g.Ancient.UniqueWeights.Count} ov)");
        if (g.Voidborn.IsActive)
            parts.Add($"Voidborn({(g.Voidborn.RareUniques.IsActive ? $"Rare×{g.Voidborn.RareUniques.Multiplier:0.##}, " : "")}{g.Voidborn.UniqueWeights.Count} ov)");
        if (g.StackedDeck.IsActive)
            parts.Add($"StackedDeck({(g.StackedDeck.UseLootWeights ? "+Loot, " : "")}{(g.StackedDeck.RareCards.IsActive ? $"Rare×{g.StackedDeck.RareCards.Multiplier:0.##}, " : "")}{g.StackedDeck.CardWeights.Count} ov)");
        if (g.Valdo.IsActive)
            parts.Add($"Valdo({g.Valdo.MapModsMin}-{g.Valdo.MapModsMax} mods, Void {g.Valdo.VoidMapChancePct:0.##}%, {(g.Valdo.UseLootWeights ? "+Loot, " : "")}{(g.Valdo.RareRewards.IsActive ? $"Rare×{g.Valdo.RareRewards.Multiplier:0.##}, " : "")}{g.Valdo.RewardWeights.Count} rw/{g.Valdo.MapModWeights.Count} mod)");
        return "[balance-studio] Gamba: " + string.Join("; ", parts);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _state.GambaChanged -= OnGambaStateChanged;
        _settingsCoordinator?.ClearLayer("gamba_valdo");
        Interlocked.Exchange(ref _gamblesSub, null)?.Dispose();
        Interlocked.Exchange(ref _currencySub, null)?.Dispose();
        Interlocked.Exchange(ref _groundSub, null)?.Dispose();
        Interlocked.Exchange(ref _useClickSub, null)?.Dispose();
        Interlocked.Exchange(ref _useItemSub, null)?.Dispose();
        Volatile.Write(ref _chanceCache, null);
        Volatile.Write(ref _voidbornCache, null);
        Volatile.Write(ref _stackedCache, null);
        Volatile.Write(ref _valdoCache, null);
        _voidbornProcessed.Clear();
    }
}
