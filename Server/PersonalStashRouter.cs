using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>
/// Shared personal-stash tab router used by both DepositEngine (V14-48 manual Ctrl+click priorities)
/// and PetAutoLootEngine (combat auto-deposit without requiring an open stash panel or active web session).
/// Strictly isolates operations to Game.PersonalStashOf(player), excluding guild, trade, public/priced,
/// hidden, folder, and unsupported special tabs.
/// </summary>
internal static class PersonalStashRouter
{
    internal static bool IsPersonalStash(AccountStash? stash) =>
        stash is not null && !stash.IsGuild && !stash.IsTrade;

    internal static bool IsPricedTabName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        string s = name.TrimStart();
        return s.StartsWith("~price", StringComparison.OrdinalIgnoreCase)
            || s.StartsWith("~b/o", StringComparison.OrdinalIgnoreCase)
            || s.StartsWith("~exact", StringComparison.OrdinalIgnoreCase);
    }

    internal static string? Rejection(int index, bool shown, bool isPublic, byte? type, string? name = null) =>
        index is < 0 or >= ushort.MaxValue || type is not byte t ? "stale" :
        !shown ? "hidden" : t == StashRules.Folder ? "folder" : t == StashRules.Trade ? "trade" :
        isPublic ? "public" : IsPricedTabName(name) ? "priced" :
        !AccountStash.Types.ContainsKey(t) ? "unsupported" : null;

    internal static bool IsEligibleTab(int index, bool shown, bool isPublic, byte? type, string? name = null) =>
        Rejection(index, shown, isPublic, type, name) == null;

    internal static bool IsEligibleTab(AccountStash stash, int index)
    {
        if (!IsPersonalStash(stash) || index < 0 || index >= stash.Count) return false;
        return IsEligibleTab(index, stash.IsShownTab(index), stash.IsPublic(index), stash.TabType(index), stash.NameOf(index));
    }

    internal static bool IsEligibleOrdinaryTab(AccountStash stash, int index)
    {
        if (!IsEligibleTab(stash, index)) return false;
        return stash.TabType(index) is byte t
            && t != StashRules.Trade
            && t != StashRules.Folder
            && StashRules.IsGrid(t);
    }

    internal static bool HasAffinity(uint mask, int affinity) =>
        affinity is > 0 and < 32
        && !InstanceStash.IsLockerAffinity((byte)affinity)
        && (mask & (1u << affinity)) != 0;

    internal static string PlayerAccount(Player player) =>
        player.Character.Account ?? Program.CharacterName(player);

    internal static string PlayerLeague(Player player) =>
        string.IsNullOrEmpty(player.Character.League) ? LeagueCatalog.Standard : player.Character.League;

    internal static string PlayerStashKey(Player player) =>
        AccountStash.Key(PlayerAccount(player), PlayerLeague(player));

    /// <summary>
    /// Enforces strict personal-stash isolation: alive player, same account/league personal stash,
    /// SSF permission check, and zero guild/trade access.
    /// </summary>
    internal static bool ValidatePlayerPersonalStash(Player player, AccountStash? stash, bool allowInSsf)
    {
        if (player is null || stash is null) return false;
        if (player.Closed || player.LeavingArea || player.PlayerLife <= 0 || Game.HardcoreProgressBlocked(player))
            return false;
        if (player.Character.Ssf && !allowInSsf) return false;
        if (!IsPersonalStash(stash)) return false;
        return ReferenceEquals(stash, Game.PersonalStashOf(player));
    }

    /// <summary>
    /// Resolves the physical destination tab inside a personal stash (handling UniqueDestination for uniques
    /// and MapDestination for maps/breach sub-pages, following ItemMoves.cs:140-207).
    /// Returns -1 when the logical parent tab is ineligible or cannot hold the item.
    /// </summary>
    internal static int ResolvePhysicalTab(AccountStash stash, int logicalTab, Item item, Func<Item, PlayerInventories.Shape?> shapeOf)
    {
        if (!IsEligibleTab(stash, logicalTab)) return -1;
        int dest = stash.UniqueDestination(logicalTab, item);
        if (dest < 0) return -1;
        dest = stash.MapDestination(dest, item, shapeOf);
        if (dest < 0 || dest >= stash.Count) return -1;
        // A collection page is deliberately not a shown tab. Only accept
        // a page resolved by the core for this exact, eligible parent.
        if (dest != logicalTab && (stash.UniqueParent(dest) != logicalTab || stash.PageKeyOf(dest) == 0
            || stash.TabType(dest) != stash.TabType(logicalTab) || stash.IsPublic(dest)
            || IsPricedTabName(stash.NameOf(dest)))) return -1;
        if (!stash.Holds(dest, item)) return -1;
        return dest;
    }

    /// <summary>
    /// Validates a saved tab snapshot against the live stash and returns matching confirmed (Tab, Affinity) pairs.
    /// When <paramref name="shapeOf"/> is provided, also supports Map/Unique special tabs via ResolvePhysicalTab;
    /// otherwise preserves exact DepositEngine affinity matching via AccountStash.Holds(tab, typeHash).
    /// </summary>
    internal static List<(int Tab, byte Affinity)>? MatchConfirmedTabs(
        AccountStash stash,
        IReadOnlyList<DepositEngine.Tab> snapshot,
        IReadOnlyList<(int Tab, byte Affinity)> order,
        Item item,
        Func<Item, PlayerInventories.Shape?>? shapeOf = null)
    {
        if (!IsPersonalStash(stash) || order.Count == 0) return null;
        foreach (var t in snapshot)
        {
            if (!IsEligibleTab(t.Index, stash.IsShownTab(t.Index), stash.IsPublic(t.Index), stash.TabType(t.Index), stash.NameOf(t.Index))
                || stash.TabType(t.Index) != t.Type
                || stash.NameOf(t.Index) != t.Name
                || stash.AffinitiesOfTab(t.Index) != t.RawMask)
                return null;
        }
        if (Program.Items.ByHash(item.TypeHash) is not { Supported: true } type || ItemDrops.IsRetired(type.Id))
            return null;
        var affinities = Program.Items.Stash.AffinitiesOf(item.TypeHash);
        List<(int Tab, byte Affinity)>? result = null;
        foreach (var pair in order)
        {
            if (!affinities.Contains(pair.Affinity) || !HasAffinity(stash.AffinitiesOfTab(pair.Tab), pair.Affinity))
                continue;
            bool holds = shapeOf is not null
                ? ResolvePhysicalTab(stash, pair.Tab, item, shapeOf) >= 0
                : stash.Holds(pair.Tab, item.TypeHash);
            if (!holds || result?.Exists(r => r.Tab == pair.Tab) == true) continue;
            (result ??= []).Add(pair);
        }
        return result;
    }

    /// <summary>
    /// Builds the ordered list of logical personal-stash candidate tabs for an item:
    /// 1. Confirmed player tab priority (valid for account + league, works without open stash window).
    /// 2. Personal matching affinity tab via AccountStash.FindAffinityTab (plus any secondary affinity tabs).
    /// 3. Eligible ordinary personal tabs (when allowNormalTabFallback is true; strictly excluding guild, trade, public/priced, hidden, folder, and special tabs).
    /// </summary>
    internal static List<int> EnumerateCandidateTabs(
        Player player,
        AccountStash stash,
        Item item,
        Func<Item, PlayerInventories.Shape?> shapeOf,
        DepositEngine? depositEngine,
        bool allowNormalTabFallback,
        ItemCatalog? catalog = null)
    {
        var result = new List<int>(4);
        if (!IsPersonalStash(stash)) return result;

        var items = catalog ?? Program.Items;
        if (items.Stash.IsQuestItem(item.TypeHash)) return result;
        var seen = new HashSet<int>();

        // 1. Confirmed player priority tabs for this account + league
        if (depositEngine?.GetConfirmedTabsForCombat(player, stash, item, shapeOf) is { Count: > 0 } confirmed)
        {
            foreach (var (tab, _) in confirmed)
                if (IsEligibleTab(stash, tab) && seen.Add(tab))
                    result.Add(tab);
        }

        // 2. Matching personal affinity tab (AccountStash.FindAffinityTab first, then any additional matching affinity tabs)
        if (stash.FindAffinityTab(item, shapeOf) is int primaryAffinity
            && IsEligibleTab(stash, primaryAffinity)
            && seen.Add(primaryAffinity))
        {
            result.Add(primaryAffinity);
        }

        uint itemAffinityMask = 0;
        foreach (int aff in items.Stash.AffinitiesOf(item.TypeHash))
            if (aff is > 0 and < 32 && !InstanceStash.IsLockerAffinity((byte)aff))
                itemAffinityMask |= 1u << aff;
        // BaseItemType affinities do not encode rarity; unique items also match the Unique affinity bit (4).
        if (item.Rarity == ItemRarity.Unique)
            itemAffinityMask |= 1u << StashRules.Unique;

        if (itemAffinityMask != 0)
        {
            for (int i = 0; i < stash.Count; i++)
            {
                if (seen.Contains(i) || !IsEligibleTab(stash, i)) continue;
                if ((stash.AffinitiesOfTab(i) & itemAffinityMask) == 0) continue;
                if (ResolvePhysicalTab(stash, i, item, shapeOf) < 0) continue;
                if (seen.Add(i)) result.Add(i);
            }
        }

        // 3. First eligible ordinary personal tab(s) when fallback to normal tabs is enabled
        if (allowNormalTabFallback)
        {
            for (int i = 0; i < stash.Count; i++)
            {
                if (seen.Contains(i) || !IsEligibleOrdinaryTab(stash, i)) continue;
                if (ResolvePhysicalTab(stash, i, item, shapeOf) < 0) continue;
                if (seen.Add(i)) result.Add(i);
            }
        }

        return result;
    }
}
