using System.Collections.Immutable;
using System.Reflection;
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
}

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
public sealed class ClassicHarvestEngine : IDisposable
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
    };

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly List<IDisposable> _subs = [];
    readonly object _tableLock = new();
    List<NativeHarvestAugmentRecipe>? _nativeAugments;
    Dictionary<ushort, NativeHarvestAugmentRecipe>? _nativeByHash;
    Dictionary<string, NativeHarvestAugmentRecipe>? _nativeByTag;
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

    public IReadOnlyList<NativeHarvestAugmentRecipe> LoadNativeAugments()
    {
        EnsureNativeRecipesLoaded();
        return _nativeAugments ?? [];
    }

    public bool TryGetNativeAugment(ushort hash, out NativeHarvestAugmentRecipe recipe)
    {
        EnsureNativeRecipesLoaded();
        if (_nativeByHash is not null && _nativeByHash.TryGetValue(hash, out var found))
        {
            recipe = found;
            return true;
        }
        recipe = null!;
        return false;
    }

    void EnsureNativeRecipesLoaded()
    {
        if (_nativeAugments is not null) return;
        lock (_tableLock)
        {
            if (_nativeAugments is not null) return;
            var list = new List<NativeHarvestAugmentRecipe>();
            var byHash = new Dictionary<ushort, NativeHarvestAugmentRecipe>();
            var byTag = new Dictionary<string, NativeHarvestAugmentRecipe>(StringComparer.OrdinalIgnoreCase);

            if (ClientTables.Has("HarvestCraftOptions"))
            {
                foreach (var row in ClientTables.Table("HarvestCraftOptions"))
                {
                    string cmd = row.Text("Command") ?? "";
                    if (!string.Equals(cmd, "remove_type_and_add_type_mod", StringComparison.Ordinal))
                        continue;

                    var parts = (row.Text("Parameters") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    int forIdx = Array.IndexOf(parts, "FOR");
                    if (forIdx < 0 || forIdx + 1 >= parts.Length)
                        continue;

                    string? normTag = NormalizeTag(parts[forIdx + 1]);
                    if (normTag is null)
                        continue;

                    ushort hash = (ushort)row.Int("HASH16");
                    string id = row.Text("Id") ?? $"Augment_{normTag}";
                    int lfType = row.Int("LifeforceType");
                    int lfCost = row.Int("LifeforceCost");
                    int sacredCost = row.Int("SacredCost");

                    var rec = new NativeHarvestAugmentRecipe(hash, id, normTag, lfType, lfCost, sacredCost);
                    list.Add(rec);
                    byHash.TryAdd(hash, rec);
                    byTag.TryAdd(normTag, rec);
                }
            }

            _nativeAugments = list;
            _nativeByHash = byHash;
            _nativeByTag = byTag;
        }
    }

    public static object BuildUiMetadata()
    {
        int nativeCount = 0;
        var recipes = new List<object>();
        if (ClientTables.Has("HarvestCraftOptions"))
        {
            foreach (var row in ClientTables.Table("HarvestCraftOptions"))
            {
                if (!string.Equals(row.Text("Command"), "remove_type_and_add_type_mod", StringComparison.Ordinal))
                    continue;
                var parts = (row.Text("Parameters") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
                int forIdx = Array.IndexOf(parts, "FOR");
                if (forIdx < 0 || forIdx + 1 >= parts.Length) continue;
                string? normTag = NormalizeTag(parts[forIdx + 1]);
                if (normTag is null) continue;
                nativeCount++;
                recipes.Add(new
                {
                    Hash = (ushort)row.Int("HASH16"),
                    Id = row.Text("Id") ?? "",
                    Tag = normTag,
                    LifeforceType = row.Int("LifeforceType"),
                    LifeforceCost = row.Int("LifeforceCost"),
                    SacredCost = row.Int("SacredCost"),
                });
            }
        }

        return new
        {
            NativeAugmentCount = nativeCount,
            Tags = SupportedTags,
            KeepAffixesBaseCost,
            NativeAugments = recipes,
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
        double costMultiplier)
    {
        int lfType;
        int baseLifeforce;
        int baseSacred = 0;

        if (kind is ClassicHarvestKind.KeepPrefixes)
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

            EnsureNativeRecipesLoaded();
            int augCost;
            int augSacred;
            if (_nativeByTag is not null && _nativeByTag.TryGetValue(normTag, out var native))
            {
                lfType = native.LifeforceType is >= 1 and <= 3 ? native.LifeforceType : 1;
                augCost = Math.Max(1, native.LifeforceCost);
                augSacred = Math.Max(0, native.SacredCost);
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
        if (catalog.Find(lfId) is { } lfBase)
        {
            int scaledLf = ScaleCost(baseLifeforce, costMultiplier);
            if (scaledLf > 0) costs.Add((lfBase.Hash, scaledLf));
        }

        if (baseSacred > 0 && catalog.Find(SacredLifeforceId) is { } sacredBase)
        {
            int scaledSacred = ScaleCost(baseSacred, costMultiplier);
            if (scaledSacred > 0) costs.Add((sacredBase.Hash, scaledSacred));
        }

        return costs;
    }

    public static bool IsFamilyEnabled(ClassicHarvestConfig cfg, ClassicHarvestKind kind) => kind switch
    {
        ClassicHarvestKind.Augment => cfg.EnableAugment,
        ClassicHarvestKind.Remove => cfg.EnableRemove,
        ClassicHarvestKind.RemoveAdd => cfg.EnableRemoveAdd,
        ClassicHarvestKind.KeepPrefixes or ClassicHarvestKind.KeepSuffixes => cfg.EnableKeepPrefixesSuffixes,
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

    public ClassicHarvestOutcome TryCraft(
        ItemCatalog catalog,
        ItemRolls rolls,
        Item item,
        ClassicHarvestKind kind,
        string? tag,
        ClassicHarvestConfig cfg,
        Random rng,
        AffixTierWindowConfig? tierWindow = null)
    {
        if (!cfg.Enabled)
            return new(null, [], "disabled");
        if (!IsFamilyEnabled(cfg, kind))
            return new(null, [], "family_disabled");

        string? normTag = null;
        if (kind is ClassicHarvestKind.Augment or ClassicHarvestKind.Remove or ClassicHarvestKind.RemoveAdd)
        {
            normTag = NormalizeTag(tag);
            if (normTag is null)
                return new(null, [], "invalid_tag");
        }

        if (item.Corrupted || ItemModStats.IsLockedByCorruption(item, catalog.Mods))
            return new(null, [], "corrupted");
        if (item.Mirrored)
            return new(null, [], "mirrored");
        if (item.Vestigial)
            return new(null, [], "vestigial");
        if (!item.Identified)
            return new(null, [], "unidentified");
        if (item.Rarity == ItemRarity.Unique)
            return new(null, [], "unique");
        if (HasSocketedGems(item))
            return new(null, [], "socketed_gems");
        if (!item.Components.Contains("Mods"))
            return new(null, [], "no_mods");
        if (catalog.ByHash(item.TypeHash) is not { } baseType || !IsHarvestCraftBase(baseType))
            return new(null, [], "unsupported_base");

        if (kind is ClassicHarvestKind.Augment or ClassicHarvestKind.Remove or ClassicHarvestKind.RemoveAdd)
        {
            if (item.Rarity is not (ItemRarity.Magic or ItemRarity.Rare))
                return new(null, [], "invalid_rarity");
            if (!cfg.AllowInfluencedItems && (item.Influences != ItemInfluence.None || rolls.HasEldritchImplicit(item) || item.Synthesised))
                return new(null, [], "influenced_blocked");
        }
        else if (item.Rarity != ItemRarity.Rare)
        {
            return new(null, [], "rare_only");
        }

        var costs = ComputeCosts(catalog, kind, normTag, cfg.CostMultiplier);
        if (costs.Count == 0)
            return new(null, [], "missing_currency_def");

        var max = item.Rarity == ItemRarity.Magic ? (Prefix: 1, Suffix: 1) : rolls.RareMaxAffixes(item);
        var fractured = item.FracturedIndexes();
        var rules = cfg.RespectMetamods ? new MetacraftRules(item, catalog.Mods) : null;

        bool IsProtected(int index) =>
            fractured.Contains(index) || (rules is not null && rules.Protected(index));

        return kind switch
        {
            ClassicHarvestKind.Augment => ApplyAugment(catalog, rolls, item, max, normTag!, rules, rng, tierWindow, costs),
            ClassicHarvestKind.Remove => ApplyRemove(catalog, item, normTag!, rules, IsProtected, rng, costs),
            ClassicHarvestKind.RemoveAdd => ApplyRemoveAdd(catalog, rolls, item, max, normTag!, rules, IsProtected, rng, tierWindow, costs),
            ClassicHarvestKind.KeepPrefixes => ApplyKeepSide(catalog, rolls, item, max, keepSide: ItemRolls.Prefix, rules, IsProtected, rng, tierWindow, costs),
            ClassicHarvestKind.KeepSuffixes => ApplyKeepSide(catalog, rolls, item, max, keepSide: ItemRolls.Suffix, rules, IsProtected, rng, tierWindow, costs),
            _ => new(null, [], "unsupported_operation"),
        };
    }

    static ClassicHarvestOutcome ApplyAugment(
        ItemCatalog catalog,
        ItemRolls rolls,
        Item item,
        (int Prefix, int Suffix) max,
        string tag,
        MetacraftRules? rules,
        Random rng,
        AffixTierWindowConfig? tierWindow,
        IReadOnlyList<(uint Currency, int Amount)> costs)
    {
        var allowed = rolls.AffixesToAdd(item, max, respectMetamods: rules is not null, requiredTag: tag);
        if (allowed.Count == 0)
            return new(null, [], "no_eligible_add");

        var added = PickWeighted(allowed, rng);
        var (withAdded, addedIndex) = AddExplicitWithIndex(catalog.Mods, item, added, rng);
        withAdded = AffixTierWindowEngine.ApplyToCraftedIndices(catalog, rolls, withAdded, tierWindow, rng, [addedIndex]);
        return new(ItemRolls.ClearForesee(withAdded with { Identified = true, RequiredLevel = null }), costs);
    }

    static ClassicHarvestOutcome ApplyRemove(
        ItemCatalog catalog,
        Item item,
        string tag,
        MetacraftRules? rules,
        Func<int, bool> isProtected,
        Random rng,
        IReadOnlyList<(uint Currency, int Amount)> costs)
    {
        var candidates = new List<int>();
        for (int i = 0; i < item.Mods.Count; i++)
        {
            var m = item.Mods[i];
            if (m.Section != ModSection.Explicit) continue;
            if (isProtected(i)) continue;
            if (catalog.Mods.ByHash(m.Hash) is not { } mod) continue;
            if (!mod.Tags.Contains(tag)) continue;
            if (rules is not null && !rules.Allows(mod)) continue;
            candidates.Add(i);
        }

        if (candidates.Count == 0)
            return new(null, [], "no_eligible_remove");

        int removeIdx = candidates[rng.Next(candidates.Count)];
        var remaining = new List<ItemMod>(item.Mods.Count - 1);
        for (int i = 0; i < item.Mods.Count; i++)
            if (i != removeIdx) remaining.Add(item.Mods[i]);

        return new(ItemRolls.ClearForesee(item with { Mods = remaining, Identified = true, RequiredLevel = null }), costs);
    }

    static ClassicHarvestOutcome ApplyRemoveAdd(
        ItemCatalog catalog,
        ItemRolls rolls,
        Item item,
        (int Prefix, int Suffix) max,
        string tag,
        MetacraftRules? rules,
        Func<int, bool> isProtected,
        Random rng,
        AffixTierWindowConfig? tierWindow,
        IReadOnlyList<(uint Currency, int Amount)> costs)
    {
        var viable = new List<(int RemoveIndex, Item Without, List<(ModCatalog.Mod Mod, int Weight)> Pool)>();
        for (int i = 0; i < item.Mods.Count; i++)
        {
            var m = item.Mods[i];
            if (m.Section != ModSection.Explicit) continue;
            if (isProtected(i)) continue;
            if (catalog.Mods.ByHash(m.Hash) is not { } mod) continue;
            if (!mod.Tags.Contains(tag)) continue;
            if (rules is not null && !rules.Allows(mod)) continue;

            var modsWithout = new List<ItemMod>(item.Mods.Count - 1);
            for (int j = 0; j < item.Mods.Count; j++)
                if (j != i) modsWithout.Add(item.Mods[j]);

            var without = item with { Mods = modsWithout };
            var pool = rolls.AffixesToAdd(without, max, respectMetamods: false, requiredTag: tag)
                .Where(p => rules is null || rules.Allows(p.Mod))
                .ToList();

            if (pool.Count > 0)
                viable.Add((i, without, pool));
        }

        if (viable.Count == 0)
            return new(null, [], "no_eligible_remove_add");

        var pick = viable[rng.Next(viable.Count)];
        var added = PickWeighted(pick.Pool, rng);
        var (withAdded, addedIndex) = AddExplicitWithIndex(catalog.Mods, pick.Without, added, rng);
        withAdded = AffixTierWindowEngine.ApplyToCraftedIndices(catalog, rolls, withAdded, tierWindow, rng, [addedIndex]);
        return new(ItemRolls.ClearForesee(withAdded with { Identified = true, RequiredLevel = null }), costs);
    }

    static ClassicHarvestOutcome ApplyKeepSide(
        ItemCatalog catalog,
        ItemRolls rolls,
        Item item,
        (int Prefix, int Suffix) max,
        int keepSide,
        MetacraftRules? rules,
        Func<int, bool> isProtected,
        Random rng,
        AffixTierWindowConfig? tierWindow,
        IReadOnlyList<(uint Currency, int Amount)> costs)
    {
        int rerollSide = keepSide == ItemRolls.Prefix ? ItemRolls.Suffix : ItemRolls.Prefix;
        int sideCap = rerollSide == ItemRolls.Prefix ? max.Prefix : max.Suffix;

        var keptMods = new List<ItemMod>(item.Mods.Count);
        int removedCount = 0;
        int keptOnRerollSide = 0;

        for (int i = 0; i < item.Mods.Count; i++)
        {
            var m = item.Mods[i];
            if (m.Section != ModSection.Explicit)
            {
                keptMods.Add(m);
                continue;
            }

            if (isProtected(i))
            {
                keptMods.Add(m);
                if (catalog.Mods.ByHash(m.Hash)?.GenerationType == rerollSide)
                    keptOnRerollSide++;
                continue;
            }

            int genType = catalog.Mods.ByHash(m.Hash)?.GenerationType ?? 0;
            if (genType == rerollSide)
            {
                removedCount++;
                continue;
            }

            keptMods.Add(m);
        }

        int sideTarget = sideCap <= 1
            ? sideCap
            : Math.Min(sideCap, rng.Next(12) switch { < 8 => 1, < 11 => 2, _ => 3 });
        int desiredOnSide = Math.Min(sideCap, Math.Max(sideTarget, keptOnRerollSide + (keptOnRerollSide < sideCap ? 1 : 0)));
        int toAdd = Math.Max(0, desiredOnSide - keptOnRerollSide);

        var current = item with { Mods = keptMods };
        var addedIndices = new HashSet<int>();
        int addedCount = 0;

        for (int k = 0; k < toAdd; k++)
        {
            var pool = rolls.AffixesToAdd(current, max, respectMetamods: false)
                .Where(p => p.Mod.GenerationType == rerollSide && (rules is null || rules.Allows(p.Mod)))
                .ToList();
            if (pool.Count == 0) break;

            var chosen = PickWeighted(pool, rng);
            var (next, insertedAt) = AddExplicitWithIndex(catalog.Mods, current, chosen, rng);

            if (addedIndices.Count > 0)
            {
                var shifted = new HashSet<int>(addedIndices.Count + 1);
                foreach (int prevIdx in addedIndices)
                    shifted.Add(prevIdx >= insertedAt ? prevIdx + 1 : prevIdx);
                addedIndices = shifted;
            }
            addedIndices.Add(insertedAt);
            current = next;
            addedCount++;
        }

        if (removedCount == 0 && addedCount == 0)
            return new(null, [], "no_eligible_reroll");

        current = AffixTierWindowEngine.ApplyToCraftedIndices(catalog, rolls, current, tierWindow, rng, addedIndices);
        return new(ItemRolls.ClearForesee(current with { Identified = true, RequiredLevel = null }), costs);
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

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;

        var packetEvent = GameEvents.Packet(InstanceHarvest.CraftId);
        var packetSub = packetEvent.Add(ownerId, OnHarvestCraftPacketAsync);
        _subs.Add(packetSub);
        PromoteOwnSubscriberToFront(packetEvent, ownerId);

        _subs.Add(GameEvents.Command(ownerId, "harvest",
            "/harvest [aug|remove|remadd <tag> | keep_prefixes | keep_suffixes | status | help] — classic Harvest crafting (Horticrafting slot or cursor)",
            HandleHarvestCommandAsync));
    }

    // Ensures our 0x274 handler sees Augment* requests before HarvestModule while keeping
    // our original Owner, Rank, and Id intact for AppliesTo, Dispose, and Release.
    void PromoteOwnSubscriberToFront<T>(GameEvent<T> gameEvent, string ownerId) where T : Delegate
    {
        try
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var field = typeof(GameEvent<T>).GetField("_subscribers", flags);
            if (field is null) return;

            var value = field.GetValue(gameEvent);
            if (value is null) return;

            var arrType = value.GetType();
            var lenProp = arrType.GetProperty("Length");
            if (lenProp is null || (int)lenProp.GetValue(value)! < 2) return;

            int len = (int)lenProp.GetValue(value)!;
            var indexer = arrType.GetProperty("Item");
            if (indexer is null) return;

            object? targetSub = null;
            int targetIdx = -1;
            for (int i = 0; i < len; i++)
            {
                var elem = indexer.GetValue(value, [i]);
                if (elem is null) continue;
                var ownerProp = elem.GetType().GetProperty("Owner");
                var ownerVal = ownerProp?.GetValue(elem) as string;
                if (string.Equals(ownerVal, ownerId, StringComparison.Ordinal))
                {
                    targetSub = elem;
                    targetIdx = i;
                }
            }

            if (targetSub is null || targetIdx <= 0) return;

            var removeAt = arrType.GetMethod("RemoveAt", [typeof(int)]);
            var insert = arrType.GetMethod("Insert", [typeof(int), targetSub.GetType()]);
            if (removeAt is null || insert is null) return;

            var updated = removeAt.Invoke(value, [targetIdx]);
            updated = insert.Invoke(updated, [0, targetSub]);
            field.SetValue(gameEvent, updated);
        }
        catch (Exception ex)
        {
            _log($"[classic-harvest] could not promote 0x274 handler ordering: {ex.Message}");
        }
    }

    async Task<bool> OnHarvestCraftPacketAsync(Player player, byte[] bytes)
    {
        if (Volatile.Read(ref _disposed) != 0) return false;

        var cfg = _state.Current.Crafting.ClassicHarvest;
        if (!cfg.Enabled || !cfg.EnableAugment) return false;
        if (bytes.Length < InstanceHarvest.CraftLength) return false;

        ushort recipeHash = InstanceHarvest.ReadCraft(bytes);
        if (!TryGetNativeAugment(recipeHash, out var native))
            return false;

        var world = Program.WorldOf(player);
        if (world.OpenWindowOwner != HarvestWindowOwner)
            return false;

        var modPlayer = Program.PlayerOf(player);
        var catalog = Game.ItemsFor(player);
        var rolls = Game.RollsFor(player);
        var items = Game.ItemsOf(player);
        var stash = Game.PersonalStashOf(player);
        var tierWindow = _state.Current.Exciting.AffixTierWindow;
        var rng = Game.AreaRng(player);

        string? refusal = null;
        uint removedId = 0;

        var outcome = Saves.Atomically<ItemMoves.SlotCraft?>(() =>
        {
            var targets = items.Items(HarvestStationSlot);
            if (targets.Count != 1)
            {
                refusal = "empty_slot";
                return null;
            }

            var crafted = TryCraft(catalog, rolls, targets[0].Item, ClassicHarvestKind.Augment, native.Tag, cfg, rng, tierWindow);
            if (crafted.Item is null)
            {
                refusal = crafted.RefusalReason;
                return null;
            }

            foreach (var (currency, amount) in crafted.Costs)
            {
                if (amount < 0 || (long)items.Count(PlayerInventories.MainInventory, currency) + stash.CountOf(currency) < amount)
                {
                    refusal = "insufficient_lifeforce";
                    return null;
                }
            }

            removedId = targets[0].Id;
            return ItemMoves.CraftInSlot(items, stash, HarvestStationSlot, _ => new CraftResult(crafted.Item, crafted.Costs));
        });

        await modPlayer.Send(InstanceHarvest.CraftResult(0), $"0x0276 Classic Harvest {native.Id}").ConfigureAwait(false);
        if (outcome is null)
        {
            await modPlayer.Tell(FormatRefusalMessage(refusal, ClassicHarvestKind.Augment, native.Tag)).ConfigureAwait(false);
            return true;
        }

        uint invId = PlayerInventories.InventoryId(HarvestStationSlot);
        await Program.Send(player,
            InstanceItems.InventoryChange(invId, items.NextRevision(HarvestStationSlot), [removedId], [outcome.Changed]),
            $"Classic Harvest {native.Id}: replace item {removedId} in Horticrafting slot").ConfigureAwait(false);

        foreach (var payment in outcome.Payments)
        {
            if (payment.Inventory is { } paid)
            {
                await Program.Send(player,
                    InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                        items.NextRevision(PlayerInventories.MainInventory),
                        [.. paid.Removed, .. paid.Changed.Select(c => c.Id)],
                        paid.Changed),
                    $"Classic Harvest {native.Id}: paid from inventory").ConfigureAwait(false);
            }
            await Game.SendStashPayment(player, stash, payment.Stash).ConfigureAwait(false);
        }

        return true;
    }

    async Task HandleHarvestCommandAsync(Player player, string[] args)
    {
        var who = Program.PlayerOf(player);
        var cfg = _state.Current.Crafting.ClassicHarvest;

        if (args.Length == 0 || args[0].Equals("help", StringComparison.OrdinalIgnoreCase))
        {
            await who.Tell(
                "Классический крафт Жатвы / Classic Harvest (/harvest):\n"
                + "  /harvest aug <tag>      — добавить мод тега / add a modifier with tag\n"
                + "  /harvest remove <tag>   — удалить мод тега / remove a modifier with tag\n"
                + "  /harvest remadd <tag>   — заменить мод тега / remove & add a modifier with tag\n"
                + "  /harvest keep_prefixes  — перероллить суффиксы / reforge keeping prefixes\n"
                + "  /harvest keep_suffixes  — перероллить префиксы / reforge keeping suffixes\n"
                + "  /harvest status         — статус и множитель цены / status & cost multiplier\n"
                + "Tags: " + string.Join(", ", SupportedTags));
            return;
        }

        string action = args[0].Trim().ToLowerInvariant();
        if (action == "status")
        {
            string fams = string.Join(", ", new[]
            {
                cfg.EnableAugment ? "Augment" : null,
                cfg.EnableRemove ? "Remove" : null,
                cfg.EnableRemoveAdd ? "Remove-Add" : null,
                cfg.EnableKeepPrefixesSuffixes ? "Keep Pre/Suf" : null,
            }.Where(x => x is not null));
            await who.Tell(
                $"[classic-harvest] {(cfg.Enabled ? "ON" : "OFF")} · ×{cfg.CostMultiplier:0.##} · "
                + $"families: {(fams.Length > 0 ? fams : "none")} · "
                + $"influenced: {(cfg.AllowInfluencedItems ? "yes" : "no")} · "
                + $"metamods: {(cfg.RespectMetamods ? "yes" : "no")}");
            return;
        }

        if (!cfg.Enabled)
        {
            await who.Tell("Классический крафт Жатвы выключен в Balance Studio. / Classic Harvest crafting is disabled in Balance Studio.");
            return;
        }

        ClassicHarvestKind? kind = action switch
        {
            "aug" or "augment" => ClassicHarvestKind.Augment,
            "rem" or "remove" => ClassicHarvestKind.Remove,
            "ra" or "remadd" or "removeadd" or "remove-add" => ClassicHarvestKind.RemoveAdd,
            "kp" or "keep_prefixes" or "keepprefixes" or "keep_prefix" => ClassicHarvestKind.KeepPrefixes,
            "ks" or "keep_suffixes" or "keepsuffixes" or "keep_suffix" => ClassicHarvestKind.KeepSuffixes,
            _ => null,
        };

        if (kind is null)
        {
            await who.Tell("Неизвестная команда Жатвы. Введите /harvest help. / Unknown Harvest subcommand. Use /harvest help.");
            return;
        }

        string? tag = null;
        if (kind is ClassicHarvestKind.Augment or ClassicHarvestKind.Remove or ClassicHarvestKind.RemoveAdd)
        {
            if (args.Length < 2)
            {
                await who.Tell($"Укажите тег ({string.Join(", ", SupportedTags)}). / Specify a tag.");
                return;
            }
            tag = NormalizeTag(args[1]);
            if (tag is null)
            {
                await who.Tell($"Неизвестный тег '{args[1]}'. Доступно / Available: {string.Join(", ", SupportedTags)}");
                return;
            }
        }

        var items = Game.ItemsOf(player);
        byte targetRow;
        if (items.Items(HarvestStationSlot).Count == 1)
            targetRow = HarvestStationSlot;
        else if (items.Items(PlayerInventories.Cursor).Count == 1)
            targetRow = PlayerInventories.Cursor;
        else
        {
            await who.Tell("Поместите предмет в слот Horticrafting Station или возьмите на курсор. / Place an item in the Horticrafting slot or hold it on your cursor.");
            return;
        }

        var catalog = Game.ItemsFor(player);
        var rolls = Game.RollsFor(player);
        var stash = Game.PersonalStashOf(player);
        var tierWindow = _state.Current.Exciting.AffixTierWindow;
        var rng = Game.AreaRng(player);

        string? refusal = null;
        IReadOnlyList<(uint Currency, int Amount)>? paidCosts = null;

        var craftedSlot = await Program.WorldOf(player).CraftInSlot(targetRow, item =>
        {
            var res = TryCraft(catalog, rolls, item, kind.Value, tag, cfg, rng, tierWindow);
            if (res.Item is null)
            {
                refusal = res.RefusalReason;
                return null;
            }
            foreach (var (currency, amount) in res.Costs)
            {
                if (amount < 0 || (long)items.Count(PlayerInventories.MainInventory, currency) + stash.CountOf(currency) < amount)
                {
                    refusal = "insufficient_lifeforce";
                    return null;
                }
            }
            paidCosts = res.Costs;
            return new CraftResult(res.Item, res.Costs);
        }, $"/harvest {action} {tag ?? ""}").ConfigureAwait(false);

        if (craftedSlot is null)
        {
            await who.Tell(FormatRefusalMessage(refusal, kind.Value, tag)).ConfigureAwait(false);
            return;
        }

        string costSummary = paidCosts is null || paidCosts.Count == 0
            ? ""
            : " (" + string.Join(", ", paidCosts.Select(c => $"{c.Amount}× {catalog.ByHash(c.Currency)?.Name ?? "Lifeforce"}")) + ")";
        await who.Tell($"[classic-harvest] OK: {action}{(tag is not null ? " " + tag : "")}{costSummary}").ConfigureAwait(false);
    }

    static string FormatRefusalMessage(string? reason, ClassicHarvestKind kind, string? tag) => reason switch
    {
        "disabled" => "Классический крафт Жатвы выключен. / Classic Harvest is disabled.",
        "family_disabled" => "Этот тип рецепта Жатвы отключён в настройках. / This Harvest recipe family is disabled.",
        "corrupted" => "Осквернённый предмет нельзя изменить. / Corrupted items cannot be modified.",
        "mirrored" => "Отражённый предмет нельзя изменить. / Mirrored items cannot be modified.",
        "unique" => "Уникальный предмет нельзя изменить. / Unique items cannot be modified.",
        "unidentified" => "Сначала опознайте предмет. / Identify the item first.",
        "socketed_gems" => "Извлеките камни из гнёзд предмета. / Remove socketed gems first.",
        "influenced_blocked" => "Предметы с влиянием/Синтезом запрещены настройками. / Influenced or Synthesised items are disallowed by settings.",
        "rare_only" => "Требуется редкий предмет. / A Rare item is required.",
        "invalid_rarity" => "Требуется магический или редкий предмет. / A Magic or Rare item is required.",
        "no_eligible_add" => $"Нет свободного слота или доступного мода '{tag}'. / No open affix slot or eligible '{tag}' modifier.",
        "no_eligible_remove" => $"Нет снимаемого мода с тегом '{tag}' (учитываются Fractured и метамоды). / No removable '{tag}' modifier (Fractured and metamods protected).",
        "no_eligible_remove_add" => $"Невозможно заменить мод с тегом '{tag}'. / Cannot replace a '{tag}' modifier on this item.",
        "no_eligible_reroll" => "Нельзя перероллить выбранную сторону (защищена Fractured или метамодами). / Selected side cannot be rerolled (protected by Fractured or metamods).",
        "insufficient_lifeforce" => "Недостаточно Lifeforce в инвентаре или сундуке. / Insufficient Lifeforce in inventory or stash.",
        "empty_slot" => "Поместите предмет в слот Horticrafting Station. / Place an item in the Horticrafting Station slot.",
        _ => $"Крафт Жатвы отклонён ({kind}). / Harvest craft refused ({kind}).",
    };

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        for (int i = 0; i < _subs.Count; i++)
        {
            try { _subs[i].Dispose(); }
            catch (Exception ex) { _log($"[classic-harvest] failed to dispose subscription: {ex.Message}"); }
        }
        _subs.Clear();
    }
}
