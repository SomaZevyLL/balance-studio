using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal enum OriginalDrop { Ground, Monster, Strongbox, Chest }

[Flags]
internal enum DropStage { None = 0, Synthesis = 1, Exciting = 2, TierWindow = 4, Perfect = 8, Sockets = 16 }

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
    static readonly object Fixed = new(), Progress = new();

    public static OriginalDrop Chest(string kind, string id) =>
        LootBalanceHooks.ClassifyChest(kind, id) == "strongbox" ? OriginalDrop.Strongbox : OriginalDrop.Chest;

    public Receipt Get(Item item, OriginalDrop source) =>
        _receipts.GetOrAdd(item, static (_, origin) => new Receipt(origin), source);

    public bool Done(Item item, DropStage stage) =>
        _receipts.TryGetValue(item, out var receipt) && (receipt.Completed & stage) == stage;

    public Item Transfer(Item prior, Item next)
    {
        if (ReferenceEquals(prior, next)) return next;
        if (_receipts.TryGetValue(prior, out var receipt)) _receipts.AddOrUpdate(next, receipt);
        if (FixedRewards.TryGetValue(prior, out var tag)) FixedRewards.AddOrUpdate(next, tag);
        return next;
    }

    public static void Protect(Item item) => FixedRewards.AddOrUpdate(item, Fixed);
    public static void ProtectProgress(Item item) => FixedRewards.TryAdd(item, Progress);
    public static bool Guaranteed(Item item) => FixedRewards.TryGetValue(item, out var tag) && ReferenceEquals(tag, Fixed);
    public static bool Protected(ItemDrops.Drop d) => d.Type.Id == MirageRestoredEngine.BlackBaryaId
        || d.Type.Quest is not null || d.Type.QuestContract is not null || FixedRewards.TryGetValue(d.Item, out _);
}
