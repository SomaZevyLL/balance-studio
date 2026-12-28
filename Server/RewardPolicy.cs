using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record AllowedRewardCurrency(
    string ItemKey,
    string NameRu,
    string NameEn);

/// <summary>
/// Shared strict reward allowlist for V14-15 (Simulacrum wave bonus) and V14-18 (league reward bonuses).
/// Only the 7 approved base currency items from BaseItemTypes are permitted; arbitrary paths, retired items
/// (<see cref="ItemDrops.IsRetired"/>), unsupported bases, and out-of-range stacks are rejected at save time
/// and re-verified before every runtime grant.
/// </summary>
public static class RewardPolicy
{
    public const string CurrencyPrefix = "Metadata/Items/Currency/";

    public static readonly IReadOnlyList<AllowedRewardCurrency> AllowedCurrencies =
    [
        new(CurrencyPrefix + "CurrencyIdentification", "Свиток мудрости", "Scroll of Wisdom"),
        new(CurrencyPrefix + "CurrencyUpgradeToMagic", "Сфера превращения", "Orb of Transmutation"),
        new(CurrencyPrefix + "CurrencyRerollMagic", "Сфера перемен", "Orb of Alteration"),
        new(CurrencyPrefix + "CurrencyUpgradeRandomly", "Сфера алхимии", "Orb of Alchemy"),
        new(CurrencyPrefix + "CurrencyUpgradeToRare", "Царская сфера", "Regal Orb"),
        new(CurrencyPrefix + "CurrencyRerollRare", "Сфера хаоса", "Chaos Orb"),
        new(CurrencyPrefix + "CurrencyModValues", "Божественная сфера", "Divine Orb"),
    ];

    public static readonly IReadOnlyDictionary<string, AllowedRewardCurrency> ByItemKey =
        AllowedCurrencies.ToDictionary(c => c.ItemKey, StringComparer.Ordinal);

    public static bool IsAllowedKey(string? itemKey) =>
        !string.IsNullOrEmpty(itemKey) && ByItemKey.ContainsKey(itemKey);

    public static ItemCatalog.BaseType? DefaultBaseLookup(string itemKey)
    {
        if (string.IsNullOrEmpty(itemKey)) return null;
        try { return Program.Items?.ById(itemKey); }
        catch { return null; }
    }

    public static ItemCatalog.BaseType? DefaultBaseLookupByHash(uint typeHash)
    {
        if (typeHash == 0) return null;
        try { return Program.Items?.ByHash(typeHash); }
        catch { return null; }
    }

    public static bool IsCompatibleAreaLevel(ItemCatalog.BaseType? baseType, int areaLevel) =>
        baseType is { Supported: true }
        && areaLevel is >= 1 and <= 100
        && baseType.DropLevel <= areaLevel;

    public static int MaxAllowedStack(
        Func<string, ItemCatalog.BaseType?>? baseLookup = null,
        Func<string, bool>? isRetired = null)
    {
        var lookup = baseLookup ?? DefaultBaseLookup;
        var retiredCheck = isRetired ?? DefaultIsRetired;
        int maxStack = 0;
        foreach (var spec in AllowedCurrencies)
        {
            if (retiredCheck(spec.ItemKey)) continue;
            var bt = lookup(spec.ItemKey);
            if (bt is null || !bt.Supported) continue;
            maxStack = Math.Max(maxStack, Math.Max(1, (int)bt.MaxStack));
        }
        return maxStack > 0 ? maxStack : 40;
    }

    public static bool DefaultIsRetired(string itemKey)
    {
        if (string.IsNullOrEmpty(itemKey)) return true;
        try { return ItemDrops.IsRetired(itemKey); }
        catch { return false; }
    }

    public static bool TryResolve(
        string? itemKey,
        int count,
        out ItemCatalog.BaseType? baseType,
        out int maxStack,
        out string? error,
        Func<string, ItemCatalog.BaseType?>? baseLookup = null,
        Func<string, bool>? isRetired = null)
    {
        baseType = null;
        maxStack = 0;
        error = null;

        if (string.IsNullOrWhiteSpace(itemKey))
        {
            error = "Bonus reward item must be selected.";
            return false;
        }

        string trimmed = itemKey.Trim();
        if (!ByItemKey.ContainsKey(trimmed))
        {
            error = "Selected reward item is not in the approved currency list.";
            return false;
        }

        var retiredCheck = isRetired ?? DefaultIsRetired;
        if (retiredCheck(trimmed))
        {
            error = "Selected reward item is retired and cannot be granted.";
            return false;
        }

        var lookup = baseLookup ?? DefaultBaseLookup;
        var resolved = lookup(trimmed);
        if (resolved is null || !resolved.Supported)
        {
            error = "Selected reward item is unavailable in the active item catalog.";
            return false;
        }

        maxStack = Math.Max(1, (int)resolved.MaxStack);
        if (count < 1 || count > maxStack)
        {
            error = $"Stack size must be an integer between 1 and {maxStack}.";
            return false;
        }

        baseType = resolved;
        return true;
    }

    public static bool TryCreateStack(
        string? itemKey,
        int count,
        byte itemLevel,
        out Item? item,
        out string? error,
        Func<string, ItemCatalog.BaseType?>? baseLookup = null,
        Func<string, bool>? isRetired = null)
    {
        item = null;
        if (!TryResolve(itemKey, count, out var baseType, out _, out error, baseLookup, isRetired) || baseType is null)
            return false;

        try
        {
            byte clampedLevel = (byte)Math.Clamp((int)itemLevel, 1, 100);
            item = ItemCatalog.Create(baseType) with
            {
                StackSize = (ushort)count,
                ItemLevel = clampedLevel,
            };
            return true;
        }
        catch (Exception ex)
        {
            error = $"Could not create reward stack: {ex.Message}";
            item = null;
            return false;
        }
    }

    public static (object[] BonusItems, Dictionary<string, int> MaxStackByKey) BuildMeta(
        Func<string, ItemCatalog.BaseType?>? baseLookup = null,
        Func<string, bool>? isRetired = null)
    {
        var lookup = baseLookup ?? DefaultBaseLookup;
        var retiredCheck = isRetired ?? DefaultIsRetired;
        var items = new List<object>(AllowedCurrencies.Count);
        var maxStacks = new Dictionary<string, int>(AllowedCurrencies.Count, StringComparer.Ordinal);

        foreach (var spec in AllowedCurrencies)
        {
            if (retiredCheck(spec.ItemKey)) continue;
            var baseType = lookup(spec.ItemKey);
            if (baseType is null || !baseType.Supported) continue;
            int maxStack = Math.Max(1, (int)baseType.MaxStack);
            string displayName = string.IsNullOrWhiteSpace(baseType.Name) ? spec.NameEn : baseType.Name;
            maxStacks[spec.ItemKey] = maxStack;
            items.Add(new
            {
                ItemKey = spec.ItemKey,
                Name = displayName,
                NameRu = spec.NameRu,
                NameEn = spec.NameEn,
                MaxStack = maxStack,
            });
        }

        return (items.ToArray(), maxStacks);
    }
}
