using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

// Ordinary crafting, Harvest and Builder all use the same local stat calculation, including other mods.
internal static class ItemCapacity
{
    public static (int Prefix, int Suffix) Of(ItemRolls rolls, Item item) => item.Rarity switch
    {
        ItemRarity.Normal => (0, 0),
        ItemRarity.Magic => (1, 1),
        _ => rolls.RareMaxAffixes(item)
    };

    public static (int Prefix, int Suffix) Used(ItemCatalog items, Item item)
    {
        int prefix = 0, suffix = 0;
        foreach (var mod in item.Mods)
            if (mod.Section == ModSection.Explicit)
                switch (items.Mods.ByHash(mod.Hash)?.GenerationType)
                {
                    case 1: prefix++; break;
                    case 2: suffix++; break;
                }
        return (prefix, suffix);
    }

    internal static bool Fits(ItemCatalog items, ItemRolls rolls, Item item)
    {
        var used = Used(items, item);
        var cap = Of(rolls, item);
        return used.Prefix <= cap.Prefix && used.Suffix <= cap.Suffix;
    }
}

internal sealed class ClassAffixOverlay : IDisposable
{
    internal const string ModId = "BalanceStudioClassAffixDelta";
    readonly Dictionary<string, ItemMod[]> _byClass;
    readonly HashSet<ItemMod> _hidden;
    readonly Func<Item, IReadOnlyList<ItemMod>?>? _prior;
    readonly Func<Item, IReadOnlyList<ItemMod>?> _wire;
    readonly IDisposable _overlay;
    readonly IDisposable _subscription;
    readonly ushort _hash;
    int _disposed;

    internal ClassAffixOverlay(string owner, ClassAffixes[] rows)
    {
        _ = GameEvents.ItemExtraMods.Revision;
        _prior = Item.ExtraModsOf;
        _wire = Visible;
        var catalog = Program.Items.Mods;
        ushort hash = ushort.MaxValue;
        while (hash != 0 && catalog.ByHash(hash) != null) hash--;
        if (hash == 0 || catalog.ById(ModId) != null) throw new InvalidDataException("affix_owner");
        _hash = hash;
        _byClass = rows.Where(row => row.Prefix != 0 || row.Suffix != 0).ToDictionary(row => row.ItemClass,
            row => new ItemMod[] { new(ModSection.Hidden, hash, [row.Prefix, row.Suffix]) }, StringComparer.Ordinal);
        _hidden = new(_byClass.Values.SelectMany(x => x), ReferenceEqualityComparer.Instance);
        _overlay = ModCatalog.RegisterOverlay(owner, new(-1, ModId, hash, "", -1, 3, 0,
            [new(Stat.LocalMaximumPrefixesAllowedPlus, 0, 0, Local: true) { Scalable = false },
             new(Stat.LocalMaximumSuffixesAllowedPlus, 0, 0, Local: true) { Scalable = false }]));
        try
        {
            Item.ExtraModsOf = _wire;
            _subscription = GameEvents.ItemExtraMods.Add(owner, Extra);
        }
        catch
        {
            if (ReferenceEquals(Item.ExtraModsOf, _wire)) Item.ExtraModsOf = _prior;
            _overlay.Dispose();
            throw;
        }
    }

    internal bool Owned => ReferenceEquals(Item.ExtraModsOf, _wire) && Program.Items.Mods.ByHash(_hash)?.Id == ModId;

    IReadOnlyList<ItemMod>? Extra(Item item)
    {
        if (Volatile.Read(ref _disposed) != 0 || Program.Items.ByHash(item.TypeHash) is not { } type ||
            !_byClass.TryGetValue(type.Class, out var extra) || Program.Items.Mods.ByHash(_hash)?.Id != ModId) return null;
        return extra;
    }

    // Only the wire consults this delegate. Preserve foreign rows, even if the hash has been reused.
    IReadOnlyList<ItemMod>? Visible(Item item)
    {
        var all = _prior?.Invoke(item);
        if (all == null) return null;
        for (int i = 0; i < all.Count; i++)
            if (_hidden.Contains(all[i])) return all.Count == 1 ? null : all.Where(m => !_hidden.Contains(m)).ToArray();
        return all;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _subscription.Dispose();
        _overlay.Dispose();
        if (ReferenceEquals(Item.ExtraModsOf, _wire)) Item.ExtraModsOf = _prior;
    }
}
