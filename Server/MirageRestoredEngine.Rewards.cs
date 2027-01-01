using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class MirageRestoredEngine
{
    internal const int CacheExtras = 64, EncounterExtras = 256;

    // R belongs to the attempt count here. The probability of each attempt
    // only includes that currency's own tuning. Preserve fractional attempts.
    internal static void RollCacheBonus(ItemCatalog items, MirageRestoredConfig cfg, byte level,
        Random rng, List<ItemDrops.Drop> drops, int count)
    {
        double expected = count * cfg.RewardMultiplier;
        int attempts = (int)expected;
        if (expected > attempts && rng.NextDouble() < expected - attempts) attempts++;
        for (int i = 0; i < attempts; i++)
            RollMirageBonusCurrencyDrops(items, cfg, level, rng, drops, isBossOrCache: true, scaleChance: false);
    }

    static bool Progression(ItemDrops.Drop d) =>
        d.Type.Id is BlackBaryaId or CoinRestoreId or CoinDesecrateId or CoinSkillGreenId or CoinPowerRedId or CoinKnowledgeBlueId
        || d.Type.Id.StartsWith("Metadata/Items/Currency/Astrolabe", StringComparison.Ordinal);

    // A single base roll per cache, explicit guarantees, keys and unique items
    // survive exhaustion. Count extras after all chest hooks (including independent
    // rolls). Merge compatible surplus currency only within ordinary stack limits.
    internal static void ApplyCacheBudget(MirageRunState run, List<ItemDrops.Drop> drops)
    {
        lock (run.Gate)
        {
            int remaining = Math.Min(CacheExtras, Math.Max(0, EncounterExtras - run.ExtraRewards));
            int ordinary = 0, write = 0;
            for (int read = 0; read < drops.Count; read++)
            {
                var d = drops[read];
                if (d.Type.Id == BlackBaryaId || d.Item.Rarity == ItemRarity.Unique || ItemDropPipeline.Guaranteed(d.Item)
                    || d.Type.Quest is not null || d.Type.QuestContract is not null)
                {
                    drops[write++] = d;
                    continue;
                }
                if (ordinary <= remaining)
                {
                    drops[write++] = d;
                    ordinary++;
                    continue;
                }
                if (d.Type.Class != "StackableCurrency" || d.Type.MaxStack <= 1 || Progression(d)) continue;
                int left = d.Item.StackSize;
                for (int i = 0; i < write && left != 0; i++)
                {
                    var prev = drops[i];
                    if (prev.Item.TypeHash != d.Item.TypeHash || ItemDropPipeline.Protected(prev)
                        || !PlayerInventories.CanStackTogether(prev.Item, d.Item)) continue;
                    int add = Math.Min(left, d.Type.MaxStack - prev.Item.StackSize);
                    if (add <= 0) continue;
                    drops[i] = prev with { Item = prev.Item with { StackSize = (ushort)(prev.Item.StackSize + add) } };
                    left -= add;
                }
            }
            if (write < drops.Count) drops.RemoveRange(write, drops.Count - write);
            run.ExtraRewards += Math.Max(0, ordinary - 1);
            SaveRun(run);
        }
    }
}
