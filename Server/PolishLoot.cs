using GameServer.Core.Protocol.Instance;
using ValueRoll = System.Func<ModCatalog.Mod, GameServer.Core.Protocol.Instance.ModSection, int,
    (int Min, int Max), System.Random, int>;

namespace BalanceStudio;

/// <summary>One slot shared with the original IIR settings, regardless of the order in which panels are saved.</summary>
internal sealed class StudioTierPicks
{
    sealed record Settings(IirTierPicksConfig? Legacy, PolishConfig? Rarity);
    readonly object _gate = new();
    Settings _settings = new(null, null);
    bool _legacyClosed;
    readonly PolishHook<Func<ItemDrops.TieredPick, double, double>, Settings> _slot = new(
        static () => ItemDrops.TierPicksHook, static hook => ItemDrops.TierPicksHook = hook,
        static node => (pick, rarity) =>
        {
            double prior = node.Previous?.Invoke(pick, rarity) ?? 1;
            if (node.Active is not { } c || !double.IsFinite(rarity)) return prior;
            double effect = c.Rarity is not { } cfg ? 0 : pick switch
            {
                ItemDrops.TieredPick.Currency => cfg.CurrencyEffect,
                ItemDrops.TieredPick.Card => cfg.DivinationCardsEffect,
                ItemDrops.TieredPick.Unique => cfg.UniquesEffect,
                _ => 0,
            };
            // A nonzero 3.30 coefficient replaces the older boost for that category only.
            double picks = effect > 0 ? Math.Max(0.1, 1 + (rarity - 1) * effect)
                : LootBalanceHooks.ComputeTierPicksFor(c.Legacy, pick, rarity);
            return prior * picks;
        });

    void Sync() => _slot.Set(_settings.Legacy is null && _settings.Rarity is null ? null : _settings);

    internal void SetLegacy(IirTierPicksConfig? legacy, bool close = false)
    {
        lock (_gate)
        {
            if (_legacyClosed) return;
            _legacyClosed = close;
            _settings = _settings with { Legacy = legacy is { IsDefault: false } ? legacy : null };
            Sync();
        }
    }

    internal void SetRarity(PolishConfig? cfg)
    {
        lock (_gate)
        {
            _settings = _settings with { Rarity = cfg is { RarityActive: true } ? cfg : null };
            Sync();
        }
    }
}

internal sealed partial class PolishLoot(string owner, Action<string> log, LootBalanceHooks? lootHooks = null) : IDisposable
{
    readonly StudioTierPicks _tiers = lootHooks?.TierPicks ?? new();
    readonly object _gate = new();
    bool _disposed;
    readonly PolishHook<ValueRoll, PolishConfig> _values = new(
        static () => UniqueCatalog.ValueRollHook, static hook => UniqueCatalog.ValueRollHook = hook,
        static node => (mod, section, index, range, random) =>
        {
            int? prior = node.Previous?.Invoke(mod, section, index, range, random);
            if (node.Active is not { } cfg || section != ModSection.Explicit || IsChoice(mod, index))
                return prior ?? Even(range, random);
            return Bias(range, cfg.UniqueModifierBiasPct, HigherIsBetter(mod.Stats[index]), random, prior);
        });
    readonly PolishHook<Func<Random, int>, PolishConfig> _defences = new(
        static () => ItemCatalog.DefenceRollHook, static hook => ItemCatalog.DefenceRollHook = hook,
        static node => random =>
        {
            int? prior = node.Previous?.Invoke(random);
            return node.Active is { } cfg
                ? Bias((0, Item.MaximumDefenceBaseRoll), cfg.BaseDefenceBiasPct, true, random, prior)
                : prior ?? random.Next(Item.MaximumDefenceBaseRoll + 1);
        });
    readonly PolishHook<Func<string, string, int, int>, PolishConfig> _voices = new(
        static () => UniqueCatalog.RollWeightHook, static hook => UniqueCatalog.RollWeightHook = hook,
        static node => (unique, option, weight) =>
        {
            int prior = node.Previous?.Invoke(unique, option, weight) ?? weight;
            if (unique != "Voices" || node.Active is not { } cfg) return prior;
            return option switch
            {
                "ExpansionJewelEmptyPassiveUnique__1" => cfg.Voices1,
                "ExpansionJewelEmptyPassiveUnique__2" => cfg.Voices3,
                "ExpansionJewelEmptyPassiveUnique_3_" => cfg.Voices5,
                "ExpansionJewelEmptyPassiveUnique__4" => cfg.Voices7,
                _ => prior,
            };
        });

    internal void Apply(PolishConfig cfg)
    {
        lock (_gate)
        {
            if (_disposed) return;
            _tiers.SetRarity(cfg);
            _values.Set(cfg.UniqueModifierBiasPct == 0 ? null : cfg);
            _defences.Set(cfg.BaseDefenceBiasPct == 0 ? null : cfg);
            _voices.Set(cfg.VoicesActive ? cfg : null);
            SetShipping(cfg.ShippingActive ? cfg : null);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            SetShipping(null);
            _voices.Set(null);
            _defences.Set(null);
            _values.Set(null);
            _tiers.SetRarity(null);
        }
    }

    internal static bool IsChoice(ModCatalog.Mod mod, int index) =>
        StatBounds.IsProtectedStat(mod, index) || mod.Stats[index].Id is
            Stat.ItemIsHaunted or Stat.MaximumNumberOfXMinionTypeDoubled or Stat.FishingHookType or Stat.FishingLureType;

    // ModCatalog has already joined Mods.StatsKey1..8 to Stats. Ignore conflicting signs and zero-only affixes.
    static class Directions
    {
        internal static readonly IReadOnlyDictionary<uint, int> Signs = Build();

        static Dictionary<uint, int> Build()
        {
            var signs = new Dictionary<uint, int>();
            foreach (var mod in Program.Items.Mods.All)
            {
                if (mod.GenerationType is not (1 or 2)) continue;
                foreach (var stat in mod.Stats)
                {
                    int sign = Math.Sign((long)stat.Min + stat.Max);
                    if (sign == 0) continue;
                    if (!signs.TryAdd(stat.Id, sign) && signs[stat.Id] != sign) signs[stat.Id] = 0;
                }
            }
            return signs;
        }
    }

    internal static bool HigherIsBetter(ModCatalog.ModStat stat)
    {
        int sign = Directions.Signs.GetValueOrDefault(stat.Id);
        if (sign != 0) return sign > 0;
        string name = stat.Name;
        return !ExcitingEngine.LessIsBetter(name) && !name.EndsWith("_-2%_per_1", StringComparison.Ordinal)
            && name is not ("additional_rage_loss_per_minute" or "chance_to_curse_self_with_punishment_on_kill_%"
                or "local_tincture_toxicity_rate_+%" or "map_player_base_chaos_damage_taken_per_minute"
                or "vaal_skill_soul_gain_preventation_duration_+%" or "reflect_damage_taken_and_minion_reflect_damage_taken_+%");
    }

    static int Even((int Min, int Max) range, Random random) => range.Max == int.MaxValue
        ? (int)random.NextInt64(range.Min, (long)range.Max + 1) : random.Next(range.Min, range.Max + 1);

    internal static int Bias((int Min, int Max) range, int percent, bool higher, Random random, int? prior = null)
    {
        if (percent == 0) return prior ?? Even(range, random);
        if (percent >= 100) return higher ? range.Max : range.Min;
        if (percent <= -100) return higher ? range.Min : range.Max;
        long count = (long)range.Max - range.Min + 1;
        // A preceding hook has already sampled the range. Transform its percentile without a second draw.
        double t = prior is int value ? (Math.Clamp(value, range.Min, range.Max) - (long)range.Min + 0.5) / count
            : random.NextDouble();
        if (!higher && prior.HasValue) t = 1 - t;
        double b = percent / 100.0;
        double place = b > 0 ? 1 - Math.Pow(1 - t, 1 / (1 - b)) : Math.Pow(t, 1 / (1 + b));
        long offset = Math.Clamp((long)(count * place), 0, count - 1);
        return (int)(higher ? range.Min + offset : range.Max - offset);
    }
}
