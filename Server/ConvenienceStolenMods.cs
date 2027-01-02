using System.Collections;
using System.Reflection;

namespace BalanceStudio;

public sealed partial class ConvenienceService
{
    // The stock 3.29 catalog calls Echoist "Echoing" (SkillRepeat) and Trickster "Fleeing".
    sealed record StolenRule(string Name, string Id, Func<ConvenienceConfig, bool> Enabled,
        Func<ConvenienceConfig, bool, ConvenienceConfig> Edit, string? StockAlias = null);

    static readonly StolenRule[] HhMods =
    [
        new("ShroudWalker", "MonsterModShroudWalker", c => c.SuppressShroudWalker, (c, v) => c with { SuppressShroudWalker = v }),
        new("IcePrison", "MonsterModIcePrison", c => c.SuppressIcePrison, (c, v) => c with { SuppressIcePrison = v }),
        new("TemporalBubble", "MonsterModTemporalAura", c => c.SuppressTemporalBubble, (c, v) => c with { SuppressTemporalBubble = v }),
        new("Echoist", "MonsterModEchoist", c => c.SuppressEchoist, (c, v) => c with { SuppressEchoist = v }, "MonsterModSkillRepeat"),
        new("ManaSiphoner", "MonsterModManaSiphonAura", c => c.SuppressManaSiphoner, (c, v) => c with { SuppressManaSiphoner = v }),
        new("MagmaBarrier", "MonsterModMagmaBarrier", c => c.SuppressMagmaBarrier, (c, v) => c with { SuppressMagmaBarrier = v }),
        new("Trickster", "MonsterModTrickster", c => c.SuppressTrickster, (c, v) => c with { SuppressTrickster = v }, "MonsterModFleeing"),
    ];

    internal static ConvenienceConfig? EditFilter(ConvenienceConfig cfg, string[] args)
    {
        if (args.Length != 2 || !ParseToggleArgs([args[1]], out bool? enable) || enable is null) return null;
        bool all = args[0].Equals("all", StringComparison.OrdinalIgnoreCase);
        foreach (var rule in HhMods)
        {
            if (!all && !rule.Name.Equals(args[0], StringComparison.OrdinalIgnoreCase)) continue;
            cfg = rule.Edit(cfg, enable.Value);
            if (!all) return cfg;
        }
        return all ? cfg : null;
    }

    static class StolenAccess
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        internal static readonly FieldInfo? Stacks = typeof(StolenMods).GetField("_stacks", Private);
        internal static readonly FieldInfo? Gate = typeof(StolenMods).GetField("_lock", Private);
        internal static readonly FieldInfo? Changed = typeof(StolenMods).GetField("_changed", Private);
        internal static readonly Action<Player>? ClearBarrier = typeof(Game)
            .GetMethod("ClearStolenMagmaBarrier", BindingFlags.Static | BindingFlags.NonPublic, [typeof(Player)])
            ?.CreateDelegate<Action<Player>>();
    }

    // StolenMods exposes Steal and Step but no removal. Take the very same System.Threading.Lock
    // (a Monitor on a boxed object would not synchronize with the C# 13 lock in StolenMods).
    internal static bool RemoveBlocked(StolenMods stolen, ModCatalog catalog, ConvenienceConfig cfg)
    {
        if (!cfg.AnyHhFilter || stolen.Count == 0
            || StolenAccess.Gate?.GetValue(stolen) is not System.Threading.Lock gate
            || StolenAccess.Stacks?.GetValue(stolen) is not IDictionary stacks
            || StolenAccess.Changed?.FieldType != typeof(bool)) return false;
        Span<ushort> hashes = stackalloc ushort[HhMods.Length];
        int count = 0;
        foreach (var rule in HhMods)
        {
            if (!rule.Enabled(cfg)) continue;
            var mod = catalog.ById(rule.Id) ?? (rule.StockAlias is null ? null : catalog.ById(rule.StockAlias));
            if (mod is not null) hashes[count++] = mod.Hash;
        }
        lock (gate)
        {
            int before = stacks.Count;
            foreach (ushort hash in hashes[..count]) stacks.Remove(hash);
            if (stacks.Count == before) return false;
            StolenAccess.Changed.SetValue(stolen, true);
        }
        return true;
    }

    internal void FilterStolen(Player player, ConvenienceConfig cfg)
    {
        if (!cfg.AnyHhFilter || player.Closed) return;
        if (player.StolenMods.Count != 0 && RemoveBlocked(player.StolenMods, Game.ItemsFor(player).Mods, cfg))
        {
            player.MarkStatsDirty(StatInput.Items);
            Game.InvalidatePlayerStatSources(player);
        }

        // The belt module tracks a few mechanics separately from the shared HH/Inspired Learning stacks.
        if (!(cfg.SuppressShroudWalker || cfg.SuppressTemporalBubble || cfg.SuppressManaSiphoner || cfg.SuppressMagmaBarrier)) return;
        var adapter = GetShroudAdapter();
        if (!adapter.Available) return;
        if (cfg.SuppressShroudWalker)
            TryClearShroudWalkerState(adapter.SpecialsTable!, adapter.TryGetValueMethod!, adapter.ShroudWalkerUntilField!, player);
        if (cfg.SuppressTemporalBubble && adapter.TemporalUntil is { } temporal)
            TryClearShroudWalkerState(adapter.SpecialsTable!, adapter.TryGetValueMethod!, temporal, player);
        if (cfg.SuppressManaSiphoner && adapter.ManaSiphonUntil is { } mana)
            TryClearShroudWalkerState(adapter.SpecialsTable!, adapter.TryGetValueMethod!, mana, player);
        if (cfg.SuppressMagmaBarrier && adapter.MagmaBarrierUntil is { } magma
            && TryClearShroudWalkerState(adapter.SpecialsTable!, adapter.TryGetValueMethod!, magma, player))
            StolenAccess.ClearBarrier?.Invoke(player);
    }
}
