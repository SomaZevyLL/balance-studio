using System.Reflection;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace BalanceStudio;

public sealed partial class LootBalanceHooks
{
    IDisposable? _limits;
    internal void RegisterLimits(string owner)
    {
        if (_disposed != 0) return;
        if (_limits is not null) { _subs.Remove(_limits); _limits.Dispose(); }
        _limits = GameEvents.Drops.Add(owner, FinalizeKill);
        _subs.Add(_limits);
    }

    // v0.11.0 computes these ratios inside RollKillLoot. Reuse that calculation for party/map bonuses.
    delegate DropCategoryMultipliers Categories(MapMods? mods, in LootModifiers loot);
    static readonly Categories? NativeCategories = typeof(Game).GetMethod("CategoryMultipliersFor",
        BindingFlags.Static | BindingFlags.NonPublic)?.CreateDelegate<Categories>();

    internal readonly record struct KillPlan(double Quantity, long Upper, double Expected, bool Limited);

    // This core uses DropDataProvider.Default for league drop pools. Recompute the
    // non-loop reserve once per publication, never enumerate overlay rows on each kill.
    sealed record SideReserve(long Revision, int Count, int Boss);
    static SideReserve? _reserve;
    static int ExtraSlots(bool boss)
    {
        var provider = DropDataProvider.Default;
        long revision = provider.Revision;
        var cache = Volatile.Read(ref _reserve);
        if (cache is null || cache.Revision != revision)
        {
            int normal = 1; // Divine Vessel
            int bossOnly = 0;
            // CurrencySourceRow lives in Storage (outside the mod SDK). Read the
            // published snapshot only, once per new revision.
            var current = provider.Current;
            object? sources = current.GetType().GetProperty("CurrencySources")?.GetValue(current);
            if (sources?.GetType().GetProperty("Values")?.GetValue(sources) is System.Collections.IEnumerable rows)
            {
                foreach (object src in rows)
                {
                    var type = src.GetType();
                    if (string.Equals(type.GetProperty("SourceKind")?.GetValue(src) as string, "core", StringComparison.OrdinalIgnoreCase)
                        && string.Equals(type.GetProperty("SourceId")?.GetValue(src) as string, "GlobalRare", StringComparison.OrdinalIgnoreCase))
                        normal++;
                }
            }
            foreach (var row in provider.Overlays.Snapshot)
            {
                var e = row.Entry;
                if (!(e.Chance > 0) || (e.Sources & DropSourceMask.MonsterKill) == 0) continue;
                if (e.Category == DropPoolCategory.Boss) bossOnly++;
                if (e.Category is DropPoolCategory.General or DropPoolCategory.Unique) normal++;
            }
            cache = new(revision, normal, bossOnly);
            Volatile.Write(ref _reserve, cache);
        }
        return cache.Count + (boss ? cache.Boss : 0);
    }

    // The ordinary inner loop rolls floor(quantity) or ceil(quantity) for each outer roll.
    // Reserve the high end of the native 0.85–1.15 jitter, both currency rounding steps,
    // cards (including pack cards) and scarabs. Boss tables never enter this budget.
    internal static KillPlan Budget(MonsterRarity rarity, double quantity, int limit, DropWeights weights,
        DropCategoryMultipliers cat, bool map, double scarabs = 1, bool cardPack = false, double penalty = 1, bool boss = true)
    {
        if (limit < 1 || !double.IsFinite(quantity) || quantity <= 0) return new(0, 0, 0, quantity != 0);
        double innate = ItemDrops.InnateQuantity(rarity);
        double mean = Math.Max(0, SystemSettings.Default.DropNormalChancePct) / 100d * innate;
        if (!double.IsFinite(mean) || mean > int.MaxValue / 2d) return new(0, 0, 0, true);
        long count = rarity == MonsterRarity.Normal ? 1 : Math.Max(1, (long)Math.Ceiling(mean * 1.15));
        double party = cat.PartyCurrencyRatio > 0 ? cat.PartyCurrencyRatio : 1;
        int reserve = ExtraSlots(boss);
        // Keep at least one ordinary batch possible when independent currency
        // alone would exceed the envelope even at fractional quantity.
        long maxBatch = Math.Max(1L, (limit - reserve - 3L) / count);
        double factor = cat.CurrencyMore * Math.Max(1, party);
        bool trimCurrency = factor > 0 && factor * weights.CurrencyMore > maxBatch;
        if (trimCurrency) weights.CurrencyMore = Math.Max(0, Math.BitDecrement(maxBatch / factor));
        double currency = Math.Clamp(cat.CurrencyMore * weights.CurrencyMore, 0, 1000);
        double gross = Math.Clamp(currency * party, 0, 1000);
        if (!double.IsFinite(currency) || !double.IsFinite(gross)) return new(0, 0, 0, true);
        double ordinary = Math.Max(0, currency - 1);
        long perRoll = 1 + (long)Math.Ceiling(ordinary) + (long)Math.Ceiling(Math.Max(0, gross - 1 - ordinary));
        double share = innate * ItemDrops.NoRarityDropShare(rarity);
        double scarab = !map ? 0 : Math.Clamp(SystemSettings.Default.Get("drop_scarab_chance_pct"), 0, 100)
            / 100d * share * (cat.ScarabQuantityRatio > 0 ? cat.ScarabQuantityRatio : 1) * Math.Max(0, scarabs) * cat.ScarabMore * weights.Scarabs;
        double cards = (map ? Math.Clamp(SystemSettings.Default.Get("drop_card_chance_pct"), 0, 100)
            : SystemSettings.Default.DropCampaignCardChancePct) / 100d * share * Math.Max(0, penalty)
            / Math.Max(1, cat.PartyQuantityFactor) * (map ? cat.CardMore : 1) * weights.Cards;
        double regional = cardPack && map ? cards * ItemDrops.PackCardScale.Value : 0;
        if (map) cards *= cat.CardIncreased;
        if (!double.IsFinite(scarab + cards + regional)) return new(0, 0, 0, true);
        static long Side(double n) => (long)Math.Ceiling(Math.Clamp(n, 0, 101));
        long Need(double q)
        {
            if (q <= 0) return 0;
            if (q > limit) return (long)limit + 1;
            return reserve + count * perRoll * (long)Math.Ceiling(q) + Side(q * scarab) + Side(q * cards) + Side(q * regional);
        }
        double expected = quantity * (mean * Math.Max(1, gross) + scarab + cards + regional);
        if (!double.IsFinite(expected)) expected = double.MaxValue;
        if (Need(quantity) <= limit) return new(quantity, Need(quantity), expected, trimCurrency);
        double lo = 0, hi = Math.Min(quantity, limit);
        for (int i = 0; i < 40; i++)
        {
            double mid = (lo + hi) / 2;
            if (Need(mid) <= limit) lo = mid;
            else hi = mid;
        }
        return new(lo, Need(lo), expected, true);
    }

    static double SynthesisQuantity(SpawnedMonster? monster, MapMods? mods)
    {
        if (mods is null || monster?.Variety is not { } v ||
            !Game.MonsterModRolls.HasVarietyTag(v.Row, "synthesised_monster")) return 1;
        uint key = monster.Rarity switch
        {
            MonsterRarity.Rare or MonsterRarity.Unique => Stat.MapSynthesisedRareMonsterDroppedItemQuantityPlusPct,
            MonsterRarity.Magic => Stat.MapSynthesisedMagicMonsterDroppedItemQuantityPlusPct,
            _ => Stat.MapSynthesisedMonsterDroppedItemQuantityPlusPct
        };
        return Math.Max(0, 1 + mods.Get(key) / 10000d);
    }

    internal void FinalizeKill(DropRoll roll)
    {
        var snap = _state.Current;
        if (_disposed != 0 || roll.Cancel || snap.Loot.IsEmpty) return;
        ApplyKillBudget(roll, snap);
    }

    void ApplyKillBudget(DropRoll roll, BalanceSnapshot snap)
    {
        var cfg = snap.Loot.Global;
        double q = double.IsFinite(roll.Quantity) ? Math.Max(0, roll.Quantity) : 0;
        roll.Quantity = 0; // fail closed for the unbounded ordinary loop
        var p = roll.Player;
        var m = roll.Monster.ObjectId == 0 ? null : p.Area.Monsters.GetValueOrDefault(roll.Monster.ObjectId);
        var mods = Game.MapModsOf(p);
        var rules = Program.LeagueFor(p).Rules;
        var loot = Game.LootModifiersOf(p, m, killAt: (roll.Monster.X, roll.Monster.Y));
        var cat = NativeCategories?.Invoke(mods, in loot) ?? DropCategoryMultipliers.Neutral;
        double iirFactor = Math.Max(0, 100d + loot.EffectivePlayerIirPct) / 100d * loot.AreaRarityFactor
            * Math.Clamp(loot.MonsterIirFactor, 0, 3);
        roll.Rarity = double.IsFinite(roll.Rarity) && double.IsFinite(iirFactor)
            ? Math.Clamp(roll.Rarity, 0, (int.MaxValue / 100d) / Math.Max(1, iirFactor)) : 0;
        double scale = rules.ItemDropMultiplier * loot.MonsterQuantityWithPartyFactor * SynthesisQuantity(m, mods);
        var plan = Budget(roll.Monster.Rarity, scale * q, cfg.MaxRandomDropsPerKill, roll.Weights,
            cat, Game.MapRunOf(p)?.Area.Tier > 0, Game.MapScarabQuantity(mods), m?.DropsAreaCard == true, boss: roll.Context?.IsBoss ?? true);
        double capped = !plan.Limited ? q : scale > 0 && plan.Quantity > 0 ? Math.BitDecrement(plan.Quantity / scale) : 0;
        roll.Quantity = double.IsFinite(capped) ? Math.Clamp(capped, 0, cfg.MaxRandomDropsPerKill * 1e6) : 0;

        // Gold in KillRewards reads modded.Quantity again. Compensate exactly, retaining non-global factors.
        double goldQ = cfg.GoldUsesGlobalQuantity ? q : cfg.Quantity > 0 ? q / cfg.Quantity : 1;
        if (cfg.Quantity == 0 && !cfg.GoldUsesGlobalQuantity && snap.Difficulty.Campaign is { Enabled: true } acts
            && CampaignProgressionEngine.IsCampaignArea(p)) goldQ *= acts.ActsLootQuantityMultiplier;
        if (!double.IsFinite(roll.Gold) || !double.IsFinite(goldQ) || cfg.MaxGoldPerKill == 0) roll.Gold = 0;
        else if (roll.Quantity > 0) roll.Gold *= goldQ / roll.Quantity;
        else if (goldQ > 0 && roll.Gold > 0)
            IndependentGold(roll, m, loot, mods, rules.GoldMultiplier * roll.Gold * goldQ);
        roll.AddPlacing(list => LimitGold(list, cfg.MaxGoldPerKill, _state.DropPipeline));
    }

    // For Q=0 division is impossible. Use the native Gold roll with the same player, area, map and rarity inputs.
    static void IndependentGold(DropRoll roll, SpawnedMonster? m, LootModifiers loot, MapMods? mods, double gold)
    {
        var stats = Game.PlayerStatValues(roll.Player);
        double rarity = Math.Max(0, 100d + loot.EffectivePlayerIirPct) / 100d * loot.AreaRarityFactor
            * Math.Clamp(loot.MonsterIirFactor, 0, 3) * Math.Max(0, roll.Rarity);
        int iir = (int)Math.Clamp(Math.Round((rarity - 1) * 100), -100, int.MaxValue);
        double stat = Math.Max(0, 1 + (stats.GetValueOrDefault(Stat.ItemFoundGoldPlusPct)
            + (double)stats.GetValueOrDefault(Stat.KilledMonsterDroppedGoldPlusPct)
            + (mods?.Get(Stat.MapGoldFoundPlusPct) ?? 0) + (mods?.Quality ?? 0) * 2) / 100)
            * Math.Max(0, 1 + (m?.Effects[Stat.MonsterDroppedGoldPlusPct] ?? 0) / 100d);
        double quantity = loot.PlayerQuantityFactor * loot.AreaQuantityFactor * loot.SafePartyCurrencyFactor
            * Math.Clamp(loot.MonsterIiqFactor, 0, 4);
        roll.Gold = 0;
        roll.AddTransform((list, rng) =>
        {
            if (!roll.Cancel && Game.DropsFor(roll.Player).Gold(roll.Monster.Level, roll.Monster.Rarity, rng,
                gold * SystemSettings.Default.GoldDropMultiplier * stat, iir, quantity) is { } coins) list.Add(coins);
        });
    }

    internal static void LimitGold(List<ItemDrops.Drop> list, int maximum, ItemDropPipeline? pipeline = null)
    {
        long left = Math.Max(0, maximum);
        int write = 0;
        for (int i = 0; i < list.Count; ++i)
        {
            var d = list[i];
            if (FullStackDropsEngine.IsGold(d.Type))
            {
                int keep = (int)Math.Min(left, d.Item.StackSize);
                if (keep == 0) continue;
                // Duplicate entries can share one Item. Assign a separate ceiling to each stack.
                var stack = d.Item with { StackSize = (ushort)keep };
                d = d with { Item = pipeline?.Split(d.Item, stack) ?? stack };
                left -= keep;
            }
            list[write++] = d;
        }
        if (write < list.Count) list.RemoveRange(write, list.Count - write);
        foreach (var d in list)
        {
            if (!FullStackDropsEngine.IsGold(d.Type)) continue;
            int extra = (int)Math.Min(left, Math.Max(0, d.Type.MaxStack - d.Item.StackSize));
            ItemDropPipeline.LimitGold(d.Item, d.Item.StackSize + extra);
            left -= extra;
        }
    }
}
