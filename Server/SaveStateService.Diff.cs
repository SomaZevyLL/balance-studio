using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using Placement = CharacterSaves.SavedPlacement;
using Tab = AccountStash.SavedTab;

namespace BalanceStudio;

internal sealed partial class SaveStateService
{
    internal sealed record Summary(int Level, uint Experience, string ClassId, string? Ascendancy,
        long Items, int Slots, long Currency, ulong Gold, int Tabs);

    static IEnumerable<Placement> Inventory(Member member) =>
        member.Save?.Inventories?.Values.SelectMany(row => row) ?? [];
    static IEnumerable<Placement> Contents(Slice state) =>
        state.Stash?.Tabs.SelectMany(tab => tab.Items) ?? [];

    static Summary Describe(Slice state, string kind)
    {
        var focus = state.Focus;
        var placements = (kind == "character" ? Inventory(focus) : Contents(state)).ToArray();
        return new(focus.Record.Level, focus.Save?.Experience ?? 0, focus.Record.Class.ToString(),
            focus.Save?.MainAscendancy?.Selection?.Id,
            placements.Sum(p => (long)p.Item.StackSize), placements.Length,
            placements.Where(p => Program.Items?.ByHash(p.Item.Type)?.Class == "StackableCurrency").Sum(p => (long)p.Item.StackSize),
            (kind == "character" ? focus.Save?.Gold : state.Stash?.Gold) ?? 0, state.Stash?.Tabs.Count ?? 0);
    }

    static bool Dead(Member m) => m.PendingDeath || m.Record.HardcoreDeath != null
        || !string.IsNullOrEmpty(m.Save?.ModuleData?.GetValueOrDefault(HardcoreDeathRules.PendingDeathKey));

    // An ID is local to its container and can be reissued. A transfer can also assign
    // a different ID. Compare full nested payload multisets AND each owning row/tab.
    static string[] Balance(Slice state) => state.Roster.SelectMany(Inventory).Concat(Contents(state))
        .Select(p => Hash(p.Item)).Order(StringComparer.Ordinal).ToArray();

    static bool Layout(List<Placement> now, List<Placement> then, int width, int height)
    {
        if (Hash(now) == Hash(then)) return true;
        var cells = new HashSet<(int, int)>();
        var items = now.ToDictionary(p => p.Id);
        if (now.Count != then.Count) return false;
        foreach (var p in then)
        {
            if (!items.Remove(p.Id, out var current) || Hash(p.Item) != Hash(current.Item)
                || Program.Items?.ByHash(p.Item.Type) is not { Supported: true, Width: > 0, Height: > 0 } type
                || p.X + type.Width > width || p.Y + type.Height > height) return false;
            for (int y = p.Y; y < p.Y + type.Height; ++y)
                for (int x = p.X; x < p.X + type.Width; ++x)
                    if (!cells.Add((x, y))) return false;
        }
        return true;
    }

    static bool SameInventory(CharacterSaves.Save now, CharacterSaves.Save then, bool allowLayout)
    {
        static bool Unique(CharacterSaves.Save save)
        {
            HashSet<uint> ids = [];
            return save.Inventories.Values.SelectMany(row => row).All(p => p.Item.StackSize != 0 && ids.Add(p.Id));
        }
        if (now.Inventories.Count != then.Inventories.Count || !Unique(now) || !Unique(then)) return false;
        var main = InstanceInventories.PlayerDefaults[PlayerInventories.MainInventory];
        foreach (var (row, items) in now.Inventories)
        {
            if (!then.Inventories.TryGetValue(row, out var saved)) return false;
            if (allowLayout && row == PlayerInventories.MainInventory)
            {
                if (!Layout(items, saved, main.Width, main.Height)) return false;
            }
            else if (Hash(items) != Hash(saved)) return false;
        }
        return true;
    }

    static bool SameTabs(AccountStash.Save now, AccountStash.Save then, bool allowLayout)
    {
        if (now.Tabs.Count != then.Tabs.Count || then.LastTab < 0 || then.LastTab >= then.Tabs.Count
            || Math.Max(now.NextItemId, then.NextItemId) >= AccountStash.GuildFirstItemId) return false;
        for (int i = 0; i < now.Tabs.Count; ++i)
        {
            Tab tab = now.Tabs[i], saved = then.Tabs[i];
            if (tab.Public || tab.Type == StashRules.Trade) return false;
            if (allowLayout && !tab.Hidden && tab.Type is 0 or 1 or 7)
            {
                var (width, height) = AccountStash.GridOf(tab.Type);
                if (!Layout(tab.Items, saved.Items, width, height)) return false;
            }
            else if (Hash(tab.Items) != Hash(saved.Items)) return false;
            var allowed = allowLayout ? tab with { Name = saved.Name, R = saved.R, G = saved.G, B = saved.B, Colour = saved.Colour } : tab;
            if (Hash(allowed with { Items = [] }) != Hash(saved with { Items = [] })) return false;
        }
        return true;
    }

    static (string[] Risks, string[] Changes) Compare(Slice now, Slice then, string kind)
    {
        HashSet<string> risks = [], changes = [];
        bool character = kind == "character";
        if (now.Roster.Any(Dead) || then.Roster.Any(Dead)) risks.Add("hc_resurrection_blocked");
        if (now.UnverifiedStash || then.UnverifiedStash || now.Roster.Any(m => m.UnsavedExperience) || then.Roster.Any(m => m.UnsavedExperience))
            risks.Add("anti_dupe_unverified");
        if (!now.Roster.Select(c => c.Record.Id).SequenceEqual(then.Roster.Select(c => c.Record.Id)))
        {
            changes.Add("roster");
            risks.Add("anti_dupe_unverified");
        }
        foreach (var member in now.Roster)
        {
            var prior = then.Roster.SingleOrDefault(c => c.Record.Id == member.Record.Id);
            if (prior == null) continue;
            if (member.Record != prior.Record)
            {
                changes.Add("metadata");
                if (member.Record != prior.Record with { LastPlayedUtc = member.Record.LastPlayedUtc })
                    risks.Add("auth_index_blocked");
            }
            if (member.Save?.Inventories == null || prior.Save?.Inventories == null)
            {
                risks.Add("anti_dupe_unverified");
                continue;
            }
            var a = member.Save;
            var b = prior.Save;
            bool target = character && member.Record.Id == now.Target.Id;
            if (Hash(a.Inventories) != Hash(b.Inventories)) changes.Add("inventory");
            if (!SameInventory(a, b, target)) risks.Add("anti_dupe_character");
            var adjusted = a with { SkillBar = b.SkillBar, SkillBarMask52 = b.SkillBarMask52, AttackInPlaceSlots = b.AttackInPlaceSlots };
            if (Hash(a) != Hash(adjusted)) changes.Add("controls");
            // Nothing else, including pending tutorial items, socketed gems, gold,
            // progression, unknown fields or module-owned storage may be rolled back.
            if (Hash(adjusted with { Inventories = b.Inventories }) != Hash(b))
            {
                changes.Add("progress");
                risks.Add("anti_dupe_unverified");
            }
        }
        if (now.Stash is not { } stash || then.Stash is not { } saved)
            risks.Add("anti_dupe_unverified");
        else
        {
            if (stash.NextItemId != saved.NextItemId) changes.Add("counter");
            if (stash.LastTab != saved.LastTab || Hash(stash.Tabs) != Hash(saved.Tabs)) changes.Add("tabs");
            if (now.UnverifiedStash || then.UnverifiedStash || !SameTabs(stash, saved, !character)) risks.Add("anti_dupe_stash");
            if (Hash(stash with { Tabs = saved.Tabs, NextItemId = saved.NextItemId, LastTab = saved.LastTab }) != Hash(saved))
            {
                changes.Add("stash");
                risks.Add("anti_dupe_unverified");
            }
        }
        if (!Balance(now).SequenceEqual(Balance(then)))
        {
            changes.Add("items");
            risks.Add("anti_dupe_external");
        }
        return (risks.ToArray(), changes.ToArray());
    }
}
