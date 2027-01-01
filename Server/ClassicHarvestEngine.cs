using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public enum ClassicHarvestKind
{
    Augment,
    Remove,
    RemoveAdd,
    KeepPrefixes,
    KeepSuffixes,
    RemoveNon,
    Randomise,
    LuckyPrefixes,
    LuckySuffixes,
    LuckyAll,
    AugmentLucky,
    Reforge,
    ReforgeMore,
    ReforgeBest,
    Fracture,
    FracturePrefix,
    FractureSuffix,
    UpgradeMagic,
    UpgradeMagicHigh,
}

public readonly record struct ClassicHarvestRecipe(ClassicHarvestKind Kind, string? Tag = null, int Count = 0);

public sealed record NativeHarvestAugmentRecipe(
    ushort Hash,
    string Id,
    string Tag,
    int LifeforceType,
    int LifeforceCost,
    int SacredCost);

public sealed record ClassicHarvestOutcome(
    Item? Item,
    IReadOnlyList<(uint Currency, int Amount)> Costs,
    string? RefusalReason = null);

/// <summary>
/// Optional classic Harvest crafting engine:
/// - Augment (tag): adds a new modifier with the requested tag.
///   All 11 Augment* rows exist natively in client 3.29 HarvestCraftOptions.dat; when enabled,
///   C->S 0x274 for those HASH16 values executes classic Augment semantics instead of native
///   remove-and-add while keeping all other 63 Harvest recipes untouched.
/// - Remove (tag), Remove-Add (tag), and Reforge Keep Prefixes / Keep Suffixes are absent from
///   the 3.29 client HarvestCraftOptions.dat table, so they are exposed cleanly via /harvest
///   without modifying client archives, operating on the Horticrafting Station slot (row 43)
///   or the cursor item and charging real Lifeforce (Wild / Vivid / Primal + Sacred) from
///   inventory and stash.
/// </summary>
public sealed partial class ClassicHarvestEngine : IDisposable
{
    public const byte HarvestStationSlot = 43;
    public const string HarvestWindowOwner = "harvest";

    public const string WildLifeforceId = "Metadata/Items/Currency/HarvestSeedRed";
    public const string VividLifeforceId = "Metadata/Items/Currency/HarvestSeedGreen";
    public const string PrimalLifeforceId = "Metadata/Items/Currency/HarvestSeedBlue";
    public const string SacredLifeforceId = "Metadata/Items/Currency/HarvestSeedBoss";

    public const int KeepAffixesBaseCost = 2500;

    public static readonly IReadOnlyList<string> SupportedTags =
    [
        "fire", "cold", "lightning", "chaos", "physical",
        "life", "defences", "attack", "caster", "speed", "critical",
        "influence", "minion", "mana", "attribute", "elemental",
    ];

    static readonly Dictionary<string, (int LifeforceType, int AugmentCost, int SacredCost)> FallbackTagCosts =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["fire"] = (1, 15000, 1),
            ["cold"] = (2, 15000, 1),
            ["lightning"] = (3, 15000, 1),
            ["physical"] = (2, 15000, 1),
            ["life"] = (1, 17500, 1),
            ["defences"] = (3, 17500, 1),
            ["chaos"] = (2, 17500, 1),
            ["attack"] = (1, 17500, 1),
            ["caster"] = (3, 17500, 1),
            ["speed"] = (2, 20000, 1),
            ["critical"] = (3, 20000, 1),
            ["influence"] = (3, 20000, 1),
            ["minion"] = (3, 17500, 1),
            ["mana"] = (3, 17500, 1),
            ["attribute"] = (1, 17500, 1),
            ["elemental"] = (1, 17500, 1),
        };

    static readonly Dictionary<string, string> TagAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["fire"] = "fire",
        ["cold"] = "cold",
        ["lightning"] = "lightning",
        ["light"] = "lightning",
        ["chaos"] = "chaos",
        ["physical"] = "physical",
        ["phys"] = "physical",
        ["life"] = "life",
        ["defences"] = "defences",
        ["defence"] = "defences",
        ["defense"] = "defences",
        ["defenses"] = "defences",
        ["attack"] = "attack",
        ["caster"] = "caster",
        ["spell"] = "caster",
        ["speed"] = "speed",
        ["critical"] = "critical",
        ["crit"] = "critical",
        ["influence"] = "influence",
        ["minion"] = "minion",
        ["mana"] = "mana",
        ["attribute"] = "attribute",
        ["elemental"] = "elemental",
    };

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly List<IDisposable> _subs = [];
    sealed record NativeCatalog(IReadOnlyList<NativeHarvestAugmentRecipe> Rows,
        Dictionary<ushort, NativeHarvestAugmentRecipe> ByHash, Dictionary<string, NativeHarvestAugmentRecipe> ByTag);
    readonly Lazy<NativeCatalog> _native = new(ReadNativeCatalog);
    int _disposed;

    public ClassicHarvestEngine(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _log = log;
    }

    public static string? NormalizeTag(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return TagAliases.GetValueOrDefault(raw.Trim());
    }

    public IReadOnlyList<NativeHarvestAugmentRecipe> LoadNativeAugments() => _native.Value.Rows;

    public bool TryGetNativeAugment(ushort hash, out NativeHarvestAugmentRecipe recipe) =>
        _native.Value.ByHash.TryGetValue(hash, out recipe!);

    // One parser for the station, price calculation and admin display. Publish both indexes together.
    static NativeCatalog ReadNativeCatalog()
    {
        var byHash = new Dictionary<ushort, NativeHarvestAugmentRecipe>();
        var byTag = new Dictionary<string, NativeHarvestAugmentRecipe>(StringComparer.OrdinalIgnoreCase);
        if (ClientTables.Has("HarvestCraftOptions"))
        {
            foreach (var row in ClientTables.Table("HarvestCraftOptions"))
            {
                if (row.Text("Command") != "remove_type_and_add_type_mod") continue;
                var parts = (row.Text("Parameters") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
                int index = Array.IndexOf(parts, "FOR");
                if (index < 0 || index + 1 >= parts.Length || NormalizeTag(parts[index + 1]) is not { } tag) continue;
                var recipe = new NativeHarvestAugmentRecipe((ushort)row.Int("HASH16"), row.Text("Id") ?? $"Augment_{tag}",
                    tag, row.Int("LifeforceType"), row.Int("LifeforceCost"), row.Int("SacredCost"));
                if (recipe.LifeforceType is < 1 or > 3 || recipe.LifeforceCost < 1 || recipe.SacredCost < 0) continue;
                if (byHash.TryAdd(recipe.Hash, recipe)) byTag.TryAdd(tag, recipe);
            }
        }
        return new(byHash.Values.ToList().AsReadOnly(), byHash, byTag);
    }

    public static object BuildUiMetadata()
    {
        var recipes = ReadNativeCatalog().Rows;
        return new
        {
            NativeAugmentCount = recipes.Count,
            Tags = SupportedTags,
            KeepAffixesBaseCost,
            NativeAugments = recipes,
            DefaultPrices = ClassicHarvestPrices.Default,
            Conflict = Program.ServerMods.IsLoaded("harvestcrafts"),
            LifeforceIcons = new[] { WildLifeforceId, VividLifeforceId, PrimalLifeforceId }
                .Select(id => IconCatalog.ByBaseId(id)).ToArray(),
            MaxPrice = ClassicHarvestPrices.Maximum,
            TagLifeforce = FallbackTagCosts.ToDictionary(kv => kv.Key, kv => kv.Value.LifeforceType),
        };
    }

    public static int ScaleCost(int baseAmount, double multiplier)
    {
        if (baseAmount <= 0) return 0;
        double m = double.IsFinite(multiplier) ? Math.Clamp(multiplier, 0.1, 10.0) : 1.0;
        long scaled = (long)Math.Round(baseAmount * m, MidpointRounding.AwayFromZero);
        return (int)Math.Clamp(scaled, 1L, int.MaxValue);
    }

    public static string LifeforceIdForType(int lifeforceType) => lifeforceType switch
    {
        1 => WildLifeforceId,
        2 => VividLifeforceId,
        3 => PrimalLifeforceId,
        _ => WildLifeforceId,
    };

    public IReadOnlyList<(uint Currency, int Amount)> ComputeCosts(
        ItemCatalog catalog,
        ClassicHarvestKind kind,
        string? tag,
        double costMultiplier,
        ClassicHarvestPrices? prices = null)
    {
        int lfType;
        int baseLifeforce;
        int baseSacred = 0;

        if (kind >= ClassicHarvestKind.RemoveNon)
        {
            prices ??= ClassicHarvestPrices.Default;
            string? key = NormalizeTag(tag);
            if (key is null && (NeedsTag(kind) || tag is not null)) return [];
            int byTag = key is null ? 1 : FallbackTagCosts[key].LifeforceType;
            (lfType, baseLifeforce) = kind switch
            {
                ClassicHarvestKind.RemoveNon => (byTag, prices.RemoveNon),
                ClassicHarvestKind.Randomise => (byTag, prices.Randomise),
                ClassicHarvestKind.LuckyPrefixes => (1, prices.LuckyPrefixes),
                ClassicHarvestKind.LuckySuffixes => (2, prices.LuckySuffixes),
                ClassicHarvestKind.LuckyAll => (3, prices.LuckyAll),
                ClassicHarvestKind.AugmentLucky => (byTag, prices.AugmentLucky),
                ClassicHarvestKind.Reforge => (byTag, prices.Reforge),
                ClassicHarvestKind.ReforgeMore => (byTag, prices.ReforgeMore),
                ClassicHarvestKind.ReforgeBest => (3, prices.ReforgeBest),
                ClassicHarvestKind.Fracture or ClassicHarvestKind.FracturePrefix or ClassicHarvestKind.FractureSuffix => (3, prices.Fracture),
                ClassicHarvestKind.UpgradeMagic => (1, prices.UpgradeMagic),
                ClassicHarvestKind.UpgradeMagicHigh => (1, prices.UpgradeMagicHigh),
                _ => (0, 0),
            };
            if (baseLifeforce is < 1 or > ClassicHarvestPrices.Maximum) return [];
        }
        else if (kind is ClassicHarvestKind.KeepPrefixes)
        {
            lfType = 1; // Wild
            baseLifeforce = KeepAffixesBaseCost;
        }
        else if (kind is ClassicHarvestKind.KeepSuffixes)
        {
            lfType = 3; // Primal
            baseLifeforce = KeepAffixesBaseCost;
        }
        else
        {
            string? normTag = NormalizeTag(tag);
            if (normTag is null) return [];

            int augCost;
            int augSacred;
            if (_native.Value.ByTag.TryGetValue(normTag, out var native))
            {
                lfType = native.LifeforceType;
                augCost = native.LifeforceCost;
                augSacred = native.SacredCost;
            }
            else if (FallbackTagCosts.TryGetValue(normTag, out var fb))
            {
                lfType = fb.LifeforceType;
                augCost = fb.AugmentCost;
                augSacred = fb.SacredCost;
            }
            else
            {
                return [];
            }

            switch (kind)
            {
                case ClassicHarvestKind.Augment:
                    baseLifeforce = augCost;
                    baseSacred = augSacred;
                    break;
                case ClassicHarvestKind.Remove:
                    baseLifeforce = Math.Max(1000, augCost / 5);
                    baseSacred = 0;
                    break;
                case ClassicHarvestKind.RemoveAdd:
                    baseLifeforce = Math.Max(2500, (int)Math.Round(augCost * 0.6));
                    baseSacred = augSacred;
                    break;
                default:
                    return [];
            }
        }

        var costs = new List<(uint Currency, int Amount)>(2);
        string lfId = LifeforceIdForType(lfType);
        if (catalog.Find(lfId) is not { } lfBase || baseLifeforce <= 0) return [];
        costs.Add((lfBase.Hash, ScaleCost(baseLifeforce, costMultiplier)));
        if (baseSacred > 0)
        {
            if (catalog.Find(SacredLifeforceId) is not { } sacredBase) return [];
            costs.Add((sacredBase.Hash, ScaleCost(baseSacred, costMultiplier)));
        }

        return costs;
    }

    public static bool IsFamilyEnabled(ClassicHarvestConfig cfg, ClassicHarvestKind kind) => kind switch
    {
        ClassicHarvestKind.Augment => cfg.EnableAugment,
        ClassicHarvestKind.Remove => cfg.EnableRemove,
        ClassicHarvestKind.RemoveAdd => cfg.EnableRemoveAdd,
        ClassicHarvestKind.KeepPrefixes or ClassicHarvestKind.KeepSuffixes => cfg.EnableKeepPrefixesSuffixes,
        ClassicHarvestKind.RemoveNon => cfg.EnableRemoveNon,
        ClassicHarvestKind.Randomise => cfg.EnableRandomise,
        ClassicHarvestKind.LuckyPrefixes or ClassicHarvestKind.LuckySuffixes or ClassicHarvestKind.LuckyAll => cfg.EnableLucky,
        ClassicHarvestKind.AugmentLucky => cfg.EnableAugmentLucky,
        ClassicHarvestKind.Reforge or ClassicHarvestKind.ReforgeMore or ClassicHarvestKind.ReforgeBest => cfg.EnableReforge,
        ClassicHarvestKind.Fracture or ClassicHarvestKind.FracturePrefix or ClassicHarvestKind.FractureSuffix => cfg.EnableFracture,
        ClassicHarvestKind.UpgradeMagic or ClassicHarvestKind.UpgradeMagicHigh => cfg.EnableUpgradeMagic,
        _ => false,
    };

    static bool IsHarvestCraftBase(ItemCatalog.BaseType type) =>
        type.Supported
        && !type.Unmodifiable
        && type.ModDomain is 1 or 10 or 13 or 21
        && !string.Equals(type.Class, "HiddenItem", StringComparison.OrdinalIgnoreCase);

    static bool HasSocketedGems(Item item)
    {
        for (int i = 0; i < item.Sockets.Count; i++)
            if (item.Sockets[i].Gem is not null) return true;
        return false;
    }

    static bool NeedsTag(ClassicHarvestKind kind) => kind is ClassicHarvestKind.Augment or ClassicHarvestKind.Remove
        or ClassicHarvestKind.RemoveAdd or ClassicHarvestKind.RemoveNon or ClassicHarvestKind.Randomise
        or ClassicHarvestKind.Reforge or ClassicHarvestKind.ReforgeMore;

    internal static bool Matches(ModCatalog.Mod mod, string tag, bool literalElemental)
    {
        if (tag == "influence")
        {
            foreach (var (name, weight) in mod.SpawnWeights)
            {
                if (weight <= 0) continue;
                if (name.EndsWith("_shaper", StringComparison.Ordinal) || name.EndsWith("_elder", StringComparison.Ordinal)
                    || name.EndsWith("_crusader", StringComparison.Ordinal) || name.EndsWith("_eyrie", StringComparison.Ordinal)
                    || name.EndsWith("_basilisk", StringComparison.Ordinal) || name.EndsWith("_adjudicator", StringComparison.Ordinal))
                    return true;
            }
            return false;
        }
        return mod.Tags.Contains(tag) || tag == "elemental" && !literalElemental
            && (mod.Tags.Contains("fire") || mod.Tags.Contains("cold") || mod.Tags.Contains("lightning"));
    }

    public ClassicHarvestOutcome TryCraft(ItemCatalog catalog, ItemRolls rolls, Item item,
        ClassicHarvestKind kind, string? tag, ClassicHarvestConfig cfg, Random rng,
        AffixTierWindowConfig? tierWindow = null, int count = 0, PerfectRollsConfig? perfect = null)
    {
        if (Volatile.Read(ref _disposed) != 0 || !cfg.Enabled) return new(null, [], "disabled");
        if (!IsFamilyEnabled(cfg, kind)) return new(null, [], "family_disabled");
        bool upgrade = kind is ClassicHarvestKind.UpgradeMagic or ClassicHarvestKind.UpgradeMagicHigh;
        string? normTag = NormalizeTag(tag);
        if (tag is null ? NeedsTag(kind) : normTag is null || !NeedsTag(kind) && kind != ClassicHarvestKind.AugmentLucky)
            return new(null, [], "invalid_tag");
        if (upgrade ? count is < 2 or > 4 : count != 0) return new(null, [], "invalid_count");
        if (item.Corrupted || ItemModStats.IsLockedByCorruption(item, catalog.Mods)) return new(null, [], "corrupted");
        if (item.Mirrored) return new(null, [], "mirrored");
        if (item.Vestigial || item.MercenaryLocked || item.Foreseeing) return new(null, [], "locked");
        if (!item.Identified) return new(null, [], "unidentified");
        if (item.Rarity == ItemRarity.Unique) return new(null, [], "unique");
        if (HasSocketedGems(item)) return new(null, [], "socketed_gems");
        if (!item.Components.Contains("Mods") || item.StackSize > 1 ||
            catalog.ByHash(item.TypeHash) is not { } baseType || !IsHarvestCraftBase(baseType))
            return new(null, [], "unsupported_base");

        bool fracture = kind is ClassicHarvestKind.Fracture or ClassicHarvestKind.FracturePrefix or ClassicHarvestKind.FractureSuffix;
        bool influenced = item.Influences != ItemInfluence.None || rolls.HasEldritchImplicit(item) || item.Synthesised;
        if (fracture && (!baseType.CanBeFractured || influenced || item.FracturedCount > 0))
            return new(null, [], "cannot_fracture");
        if (upgrade && item.Rarity != ItemRarity.Magic) return new(null, [], "magic_only");
        if ((fracture || kind is ClassicHarvestKind.KeepPrefixes or ClassicHarvestKind.KeepSuffixes
            or ClassicHarvestKind.Reforge or ClassicHarvestKind.ReforgeMore or ClassicHarvestKind.ReforgeBest)
            && item.Rarity != ItemRarity.Rare) return new(null, [], "rare_only");
        if (item.Rarity is not (ItemRarity.Magic or ItemRarity.Rare)) return new(null, [], "invalid_rarity");
        if (!cfg.AllowInfluencedItems && influenced && kind is not (ClassicHarvestKind.KeepPrefixes or ClassicHarvestKind.KeepSuffixes))
            return new(null, [], "influenced_blocked");
        if (!ItemCapacity.Fits(catalog, rolls, item)) return new(null, [], "capacity");

        var costs = ComputeCosts(catalog, kind, normTag, cfg.CostMultiplier, cfg.Prices);
        if (costs.Count == 0) return new(null, [], "missing_currency_def");
        var craft = new HarvestRoll(catalog, rolls, item, new(kind, normTag, count), cfg, rng, tierWindow, perfect);
        var result = craft.Run();
        if (result is null) return new(null, [], craft.Refusal);
        if (result.TypeHash != item.TypeHash || !ItemCapacity.Fits(catalog, rolls, result))
            return new(null, [], "capacity");
        return new(ItemRolls.ClearForesee(result with { RequiredLevel = null }), costs);
    }

    static (Item Item, int AddedIndex) AddExplicitWithIndex(ModCatalog mods, Item item, ModCatalog.Mod added, Random rng)
    {
        var list = item.Mods.ToList();
        int at = added.GenerationType == ItemRolls.Prefix
            ? list.FindLastIndex(m => m.Section == ModSection.Explicit && mods.ByHash(m.Hash)?.GenerationType == ItemRolls.Prefix) + 1
            : list.Count;
        if (at == 0)
            at = list.FindIndex(m => m.Section == ModSection.Explicit) is int firstExplicit and >= 0
                ? firstExplicit
                : list.Count;

        var fractured = item.FracturedIndexes();
        if (fractured.Count > 0)
            at = Math.Max(at, fractured.Max() + 1);

        list.Insert(at, added.Roll(ModSection.Explicit, rng));
        return (item with { Mods = list }, at);
    }

    static ModCatalog.Mod PickWeighted(IReadOnlyList<(ModCatalog.Mod Mod, int Weight)> pool, Random rng)
    {
        long total = 0;
        for (int i = 0; i < pool.Count; i++)
            if (pool[i].Weight > 0) total += pool[i].Weight;

        if (total <= 0)
            return pool[rng.Next(pool.Count)].Mod;

        long pick = rng.NextInt64(total);
        for (int i = 0; i < pool.Count; i++)
        {
            int w = pool[i].Weight;
            if (w <= 0) continue;
            if (pick < w) return pool[i].Mod;
            pick -= w;
        }
        return pool[^1].Mod;
    }

    string? _packetOwner;

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0 || _packetOwner != null) return;

        var packetEvent = GameEvents.Packet(InstanceHarvest.CraftId);
        var packetSub = packetEvent.Add(ownerId, OnHarvestCraftPacketAsync);
        _subs.Add(packetSub);
        _packetOwner = ownerId;
        Program.ServerModules.Reloaded += OnReloaded;
        PacketPriority.Ensure(packetEvent, ownerId, OnHarvestCraftPacketAsync, _log);

        _subs.Add(GameEvents.Command(ownerId, "harvest",
            "/harvest [preview] <recipe> | status | help — Classic Harvest (station or cursor)",
            HandleHarvestCommandAsync));
    }

    void OnReloaded(IReadOnlyList<string> _)
    {
        if (_disposed == 0 && _packetOwner is { } owner)
            PacketPriority.Ensure(GameEvents.Packet(InstanceHarvest.CraftId), owner, OnHarvestCraftPacketAsync, _log);
    }

    internal static ClassicHarvestRecipe? ParseRecipe(string[] args)
    {
        if (args.Length is < 1 or > 4) return null;
        var words = args.Select(word => word.Trim().ToLowerInvariant()).ToArray();
        ClassicHarvestRecipe? parsed = words switch
        {
            ["aug" or "augment", "lucky"] => new(ClassicHarvestKind.AugmentLucky),
            ["aug" or "augment", var t, "lucky"] => new(ClassicHarvestKind.AugmentLucky, t),
            ["aug" or "augment", var t] => new(ClassicHarvestKind.Augment, t),
            ["rem" or "remove", var t] => new(ClassicHarvestKind.Remove, t),
            ["ra" or "remadd" or "removeadd" or "remove-add", var t] => new(ClassicHarvestKind.RemoveAdd, t),
            ["kp" or "keep_prefixes" or "keepprefixes" or "keep_prefix"] => new(ClassicHarvestKind.KeepPrefixes),
            ["ks" or "keep_suffixes" or "keepsuffixes" or "keep_suffix"] => new(ClassicHarvestKind.KeepSuffixes),
            ["removenon", var t] => new(ClassicHarvestKind.RemoveNon, t),
            ["randomise" or "randomize", var t] => new(ClassicHarvestKind.Randomise, t),
            ["lucky", "prefixes" or "prefix"] => new(ClassicHarvestKind.LuckyPrefixes),
            ["lucky", "suffixes" or "suffix"] => new(ClassicHarvestKind.LuckySuffixes),
            ["lucky", "all"] => new(ClassicHarvestKind.LuckyAll),
            ["reforge", "best"] => new(ClassicHarvestKind.ReforgeBest),
            ["reforge", var t] => new(ClassicHarvestKind.Reforge, t),
            ["reforge", var t, "more"] => new(ClassicHarvestKind.ReforgeMore, t),
            ["fracture"] => new(ClassicHarvestKind.Fracture),
            ["fracture", "prefix" or "prefixes"] => new(ClassicHarvestKind.FracturePrefix),
            ["fracture", "suffix" or "suffixes"] => new(ClassicHarvestKind.FractureSuffix),
            ["upgrade", "magic", "2" or "3" or "4"] => new(ClassicHarvestKind.UpgradeMagic, Count: words[2][0] - '0'),
            ["upgrade", "magic", "2" or "3" or "4", "high"] => new(ClassicHarvestKind.UpgradeMagicHigh, Count: words[2][0] - '0'),
            _ => null,
        };
        if (parsed is not { Tag: { } tag } recipe) return parsed;
        return NormalizeTag(tag) is { } key ? recipe with { Tag = key } : null;
    }

    internal sealed record Request(BalanceSnapshot Snapshot, byte Row, InventoryItem Expected,
        ClassicHarvestRecipe Recipe, ushort? NativeHash = null);

    // Called inside the native slot transaction for both entry points. A quote has no CraftResult and
    // uses its own random stream, so previewing the price cannot advance the live RNG or take payment.
    internal CraftResult? Prepare(Player player, Request request, Item target, bool preview, out ClassicHarvestOutcome result)
    {
        result = new(null, [], "stale");
        var (snapshot, row, expected, recipe, nativeHash) = request;
        if (Volatile.Read(ref _disposed) != 0 || !ReferenceEquals(snapshot, _state.Current)
            || player.Closed || player.LeavingArea || player.PlayerLife == 0 || !player.Connection.PlayerSent
            || !ReferenceEquals(expected.Item, target) || expected.Item.TypeHash != target.TypeHash) return null;
        var items = Game.ItemsOf(player);
        var current = items.Items(row);
        if (current.Count != 1 || current[0].Id != expected.Id || !ReferenceEquals(current[0].Item, target)
            || items.IsOffered(expected.Id) || target.Stolen || target.Reservation != null) return null;
        if (Program.ServerMods.IsLoaded("harvestcrafts"))
        {
            result = new(null, [], "conflict");
            return null;
        }
        if (row == HarvestStationSlot)
        {
            if (Program.WorldOf(player).OpenWindowOwner != HarvestWindowOwner
                || nativeHash == null && items.Items(PlayerInventories.Cursor).Count != 0) return null;
        }
        else if (row != PlayerInventories.Cursor || items.Items(HarvestStationSlot).Count != 0) return null;
        if (nativeHash is { } hash && (row != HarvestStationSlot || !TryGetNativeAugment(hash, out var native)
            || recipe != new ClassicHarvestRecipe(ClassicHarvestKind.Augment, native.Tag))) return null;
        var cfg = snapshot.Crafting.ClassicHarvest;
        if (!cfg.Enabled || !IsFamilyEnabled(cfg, recipe.Kind))
        {
            result = new(null, [], "family_disabled");
            return null;
        }

        var catalog = Game.ItemsFor(player);
        var stash = Game.PersonalStashOf(player);
        var costs = ComputeCosts(catalog, recipe.Kind, recipe.Tag, cfg.CostMultiplier, cfg.Prices);
        if (costs.Count == 0) return null;
        if (!preview && costs.Any(c => c.Amount <= 0
            || (long)items.Count(PlayerInventories.MainInventory, c.Currency) + stash.CountOf(c.Currency) < c.Amount))
        {
            result = new(null, [], "insufficient_lifeforce");
            return null;
        }

        result = TryCraft(catalog, Game.RollsFor(player), target, recipe.Kind, recipe.Tag, cfg,
            preview ? new Random(0) : Game.AreaRng(player), snapshot.Exciting.AffixTierWindow,
            recipe.Count, snapshot.Exciting.PerfectRolls);
        if (preview || result.Item is null) return null;
        if (!ReferenceEquals(snapshot, _state.Current) || !costs.SequenceEqual(result.Costs) || Volatile.Read(ref _disposed) != 0)
        {
            result = new(null, [], "stale");
            return null;
        }
        return new CraftResult(result.Item, costs);
    }

    Task<bool> OnHarvestCraftPacketAsync(Player player, byte[] bytes)
    {
        var snapshot = _state.Current;
        var cfg = snapshot.Crafting.ClassicHarvest;
        if (Volatile.Read(ref _disposed) != 0 || !cfg.Enabled || !cfg.EnableAugment
            || bytes.Length < InstanceHarvest.CraftLength || Program.ServerMods.IsLoaded("harvestcrafts"))
            return Task.FromResult(false);
        ushort hash = InstanceHarvest.ReadCraft(bytes);
        return TryGetNativeAugment(hash, out var native)
            ? ApplyNativeAsync(player, snapshot, hash, native) : Task.FromResult(false);
    }

    async Task<bool> ApplyNativeAsync(Player player, BalanceSnapshot snapshot, ushort recipeHash, NativeHarvestAugmentRecipe native)
    {
        var world = Program.WorldOf(player);
        if (world.OpenWindowOwner != HarvestWindowOwner)
            return false;

        var modPlayer = Program.PlayerOf(player);
        var items = Game.ItemsOf(player);
        var stash = Game.PersonalStashOf(player);
        var targets = items.Items(HarvestStationSlot);
        ClassicHarvestOutcome applied = new(null, [], "empty_slot");
        ItemMoves.SlotCraft? outcome = null;
        if (targets.Count == 1)
        {
            var request = new Request(snapshot, HarvestStationSlot, targets[0],
                new(ClassicHarvestKind.Augment, native.Tag), recipeHash);
            outcome = Saves.Atomically(() => ItemMoves.CraftInSlot(items, stash, request.Row,
                item => Prepare(player, request, item, false, out applied)));
        }

        await modPlayer.Send(InstanceHarvest.CraftResult(0), $"0x0276 Classic Harvest {native.Id}");
        if (outcome is null)
        {
            await modPlayer.Tell(FormatRefusalMessage(applied.RefusalReason, ClassicHarvestKind.Augment, native.Tag));
            return true;
        }

        uint removedId = outcome.Changed.Id;
        uint invId = PlayerInventories.InventoryId(HarvestStationSlot);
        await Program.Send(player,
            InstanceItems.InventoryChange(invId, items.NextRevision(HarvestStationSlot), [removedId], [outcome.Changed]),
            $"Classic Harvest {native.Id}: replace item {removedId} in Horticrafting slot");

        foreach (var payment in outcome.Payments)
        {
            if (payment.Inventory is { } paid)
            {
                await Program.Send(player,
                    InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                        items.NextRevision(PlayerInventories.MainInventory),
                        [.. paid.Removed, .. paid.Changed.Select(c => c.Id)],
                        paid.Changed),
                    $"Classic Harvest {native.Id}: paid from inventory");
            }
            await Game.SendStashPayment(player, stash, payment.Stash);
        }

        return true;
    }

    internal async Task HandleHarvestCommandAsync(Player player, string[] args)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var who = Program.PlayerOf(player);
        var snapshot = _state.Current;
        var cfg = snapshot.Crafting.ClassicHarvest;
        if (args.Length == 0 || args[0].Equals("help", StringComparison.OrdinalIgnoreCase))
        {
            await who.Tell(InGameText.L(
                "Жатва. Поместите предмет в станок или возьмите на курсор. preview показывает цену без расхода.\n",
                "Harvest. Put the item in the station or hold it on the cursor. Use preview for a free price check.\n")
                + "/harvest [preview] aug|remove|remadd|removenon|randomise <tag>\n"
                + "keep_prefixes | keep_suffixes | lucky prefixes|suffixes|all | augment [tag] lucky\n"
                + "reforge <tag> [more] | reforge best | fracture [prefix|suffix] | upgrade magic 2|3|4 [high]\n"
                + InGameText.L("Теги ", "Tags ") + string.Join(", ", SupportedTags));
            return;
        }

        if (args[0].Equals("status", StringComparison.OrdinalIgnoreCase))
        {
            var enabled = Enum.GetValues<ClassicHarvestKind>().Where(k => IsFamilyEnabled(cfg, k));
            await who.Tell($"[classic-harvest] {(cfg.Enabled ? "ON" : "OFF")} · ×{cfg.CostMultiplier:0.##} · "
                + string.Join(", ", enabled) + " · " + (cfg.LiteralElemental ? "elemental" : "elemental + fire/cold/lightning"));
            return;
        }

        if (!cfg.Enabled)
        {
            await who.Tell(InGameText.L("Классическая Жатва отключена.", "Classic Harvest is disabled."));
            return;
        }

        bool preview = args[0].Equals("preview", StringComparison.OrdinalIgnoreCase);
        if (ParseRecipe(preview ? args[1..] : args) is not { } recipe)
        {
            await who.Tell(InGameText.L("Проверьте рецепт и тег через /harvest help.", "Check the recipe and tag with /harvest help."));
            return;
        }

        var items = Game.ItemsOf(player);
        var station = items.Items(HarvestStationSlot);
        var cursor = items.Items(PlayerInventories.Cursor);
        if (station.Count + cursor.Count != 1)
        {
            await who.Tell(InGameText.L("Оставьте один предмет в станке или на курсоре.", "Leave exactly one item in the station or on the cursor."));
            return;
        }
        var request = station.Count == 1 ? new Request(snapshot, HarvestStationSlot, station[0], recipe)
            : new Request(snapshot, PlayerInventories.Cursor, cursor[0], recipe);

        ClassicHarvestOutcome outcome = new(null, [], "stale");
        if (preview)
            Saves.Atomically(() => Prepare(player, request, request.Expected.Item, true, out outcome));
        else if (await Program.WorldOf(player).CraftInSlot(request.Row,
            item => Prepare(player, request, item, false, out outcome), $"/harvest {recipe.Kind} {recipe.Tag}") is null)
            outcome = new(null, [], outcome.RefusalReason ?? "stale");
        if (outcome.Item is null)
        {
            await who.Tell(FormatRefusalMessage(outcome.RefusalReason, recipe.Kind, recipe.Tag));
            return;
        }
        var catalog = Game.ItemsFor(player);
        string summary = string.Join(", ", outcome.Costs.Select(c => $"{c.Amount}× {catalog.ByHash(c.Currency)?.Name ?? "Lifeforce"}"));
        string status = preview ? InGameText.L("Цена без списания", "Price only") : InGameText.L("Готово", "Done");
        await who.Tell($"[classic-harvest] {status} · {recipe.Kind} {recipe.Tag} · {summary}");
    }

    static string FormatRefusalMessage(string? reason, ClassicHarvestKind kind, string? tag)
    {
        bool ru = InGameText.IsRu;
        return reason switch
        {
            "disabled" => InGameText.L(ru, "Классический крафт Жатвы выключен.", "Classic Harvest is disabled."),
            "family_disabled" => InGameText.L(ru, "Этот тип рецепта Жатвы отключён в настройках.", "This Harvest recipe family is disabled."),
            "corrupted" => InGameText.L(ru, "Осквернённый предмет нельзя изменить.", "Corrupted items cannot be modified."),
            "mirrored" => InGameText.L(ru, "Отражённый предмет нельзя изменить.", "Mirrored items cannot be modified."),
            "unique" => InGameText.L(ru, "Уникальный предмет нельзя изменить.", "Unique items cannot be modified."),
            "unidentified" => InGameText.L(ru, "Сначала опознайте предмет.", "Identify the item first."),
            "socketed_gems" => InGameText.L(ru, "Извлеките камни из гнёзд предмета.", "Remove socketed gems first."),
            "influenced_blocked" => InGameText.L(ru, "Предметы с влиянием/Синтезом запрещены настройками.", "Influenced or Synthesised items are disallowed by settings."),
            "rare_only" => InGameText.L(ru, "Требуется редкий предмет.", "A Rare item is required."),
            "invalid_rarity" => InGameText.L(ru, "Требуется магический или редкий предмет.", "A Magic or Rare item is required."),
            "no_eligible_add" => InGameText.L(ru, $"Нет свободного слота или доступного мода '{tag}'.", $"No open affix slot or eligible '{tag}' modifier."),
            "no_eligible_remove" => InGameText.L(ru, $"Нет снимаемого мода с тегом '{tag}' (учитываются Fractured и метамоды).", $"No removable '{tag}' modifier (Fractured and metamods protected)."),
            "no_eligible_remove_add" => InGameText.L(ru, $"Невозможно заменить мод с тегом '{tag}'.", $"Cannot replace a '{tag}' modifier on this item."),
            "no_eligible_reroll" => InGameText.L(ru, "Нельзя перероллить выбранную сторону (защищена Fractured или метамодами).", "Selected side cannot be rerolled (protected by Fractured or metamods)."),
            "insufficient_lifeforce" => InGameText.L(ru, "Недостаточно Lifeforce в инвентаре или сундуке.", "Insufficient Lifeforce in inventory or stash."),
            "conflict" => InGameText.L(ru, "Рецепты Жатвы уже обслуживает harvestcrafts.", "Harvest recipes are already handled by harvestcrafts."),
            "locked" => InGameText.L(ru, "Снимите предвидение или блокировку предмета.", "Remove the lock or foresight first."),
            "stale" => InGameText.L(ru, "Слот, предмет или рецепт изменился. Повторите действие.", "The slot, item or recipe changed. Try again."),
            "capacity" => InGameText.L(ru, "Для всех модов недостаточно подходящих мест.", "There are too few eligible slots for all modifiers."),
            "cannot_fracture" => InGameText.L(ru, "Эту базу нельзя расколоть. Проверьте влияние, Синтез и раскол.", "Cannot fracture this base. Check influence, synthesis and existing fractures."),
            "fracture_threshold" => InGameText.L(ru, "Нужно 5 модов либо 3 на выбранной стороне и доступный мод.", "Requires 5 modifiers or 3 on the selected side and an eligible modifier."),
            "magic_only" => InGameText.L(ru, "Требуется магический предмет.", "A Magic item is required."),
            "empty_slot" => InGameText.L(ru, "Поместите предмет в слот Horticrafting Station.", "Place an item in the Horticrafting Station slot."),
            _ => InGameText.L(ru, $"Крафт Жатвы отклонён ({kind}).", $"Harvest craft refused ({kind})."),
        };
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        Program.ServerModules.Reloaded -= OnReloaded;
        _packetOwner = null;
        for (int i = 0; i < _subs.Count; i++)
        {
            try { _subs[i].Dispose(); }
            catch (Exception ex) { _log($"[classic-harvest] failed to dispose subscription: {ex.Message}"); }
        }
        _subs.Clear();
    }
}
