using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal enum OriginalDrop { Ground, Monster, Strongbox, Chest }

[Flags]
internal enum DropStage { None = 0, Synthesis = 1, Exciting = 2, TierWindow = 4, Perfect = 8, Sockets = 16, FullStack = 32, IncreasedStack = 64, Anywhere = 128 }

// A receipt belongs to one drop, never to an item hash, type or player.
// All replacement records point at it. A chance miss also completes a stage.
internal sealed class ItemDropPipeline
{
    internal sealed class Receipt(OriginalDrop source)
    {
        public readonly OriginalDrop Source = source;
        int _done;
        public DropStage Completed => (DropStage)Volatile.Read(ref _done);
        public bool Enter(DropStage stage) => (Interlocked.Or(ref _done, (int)stage) & (int)stage) == 0;
    }

    readonly ConditionalWeakTable<Item, Receipt> _receipts = new();
    static readonly ConditionalWeakTable<Item, object> FixedRewards = new();
    static readonly object Fixed = new(), Progress = new(), Targeted = new();
    sealed record GoldLimit(int Units);
    static readonly ConditionalWeakTable<Item, GoldLimit> GoldLimits = new();
    public static void LimitGold(Item item, int units) => GoldLimits.AddOrUpdate(item, new(units));
    public static int GoldCeiling(Item item) => GoldLimits.TryGetValue(item, out var cap) ? cap.Units : ushort.MaxValue;

    public static OriginalDrop Chest(string kind, string id) =>
        LootBalanceHooks.ClassifyChest(kind, id) == "strongbox" ? OriginalDrop.Strongbox : OriginalDrop.Chest;

    // A reloaded half has lost its weak receipt. Do not reroll its issued fingerprint.
    // This marker never grants stats or exempts the item from loot restrictions.
    const DropStage Issued = DropStage.Synthesis | DropStage.Exciting | DropStage.TierWindow
        | DropStage.Perfect | DropStage.Sockets | DropStage.Anywhere;
    public Receipt Get(Item item, OriginalDrop source) =>
        _receipts.GetOrAdd(item, static (key, origin) =>
        {
            var receipt = new Receipt(origin);
            if (SymbioticPairs.Tagged(key)) receipt.Enter(Issued);
            return receipt;
        }, source);

    public bool Done(Item item, DropStage stage) =>
        _receipts.TryGetValue(item, out var receipt) ? (receipt.Completed & stage) == stage
            : (stage & Issued) == stage && SymbioticPairs.Tagged(item);

    internal Item Split(Item prior, Item next)
    {
        if (ReferenceEquals(prior, next)) return next;
        if (_receipts.TryGetValue(prior, out var receipt))
            Get(next, receipt.Source).Enter(receipt.Completed);
        CopyLimits(prior, next);
        return next;
    }

    public Item Transfer(Item prior, Item next)
    {
        if (ReferenceEquals(prior, next)) return next;
        if (_receipts.TryGetValue(prior, out var receipt)) _receipts.AddOrUpdate(next, receipt);
        CopyLimits(prior, next);
        return next;
    }

    static void CopyLimits(Item prior, Item next)
    {
        if (FixedRewards.TryGetValue(prior, out var tag)) FixedRewards.AddOrUpdate(next, tag);
        if (GoldLimits.TryGetValue(prior, out var limit)) GoldLimits.AddOrUpdate(next, limit);
    }

    public static void Protect(Item item) => FixedRewards.AddOrUpdate(item, Fixed);
    // Keep the original reward through Anywhere and record replacements. This is not a pity guarantee.
    public static void ProtectTargeted(Item item) => FixedRewards.TryAdd(item, Targeted);
    public static void ProtectProgress(Item item) => FixedRewards.TryAdd(item, Progress);
    internal static bool Reserved(Item item) => FixedRewards.TryGetValue(item, out _);
    public static bool Guaranteed(Item item) => FixedRewards.TryGetValue(item, out var tag) && ReferenceEquals(tag, Fixed);
    public static bool Protected(ItemDrops.Drop d) => d.Type.Id == MirageRestoredEngine.BlackBaryaId
        || d.Type.Quest is not null || d.Type.QuestContract is not null || FixedRewards.TryGetValue(d.Item, out _);
}
