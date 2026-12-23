using System.Text.Json;
using System.Text.Json.Serialization;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed class ChallengeProgressEntry
{
    public long Progress { get; set; }
    public bool Completed { get; set; }
    public string CompletedAtUtc { get; set; } = "";
    public string CompletedByCharacter { get; set; } = "";
    public bool Claimed { get; set; }
    public bool MtxAutoGranted { get; set; }
}

public sealed class AccountChallengeSave
{
    public string Account { get; set; } = "";
    public Dictionary<string, ChallengeProgressEntry> Challenges { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, ChallengeProgressEntry> Milestones { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed record ChallengeAccountSummary(
    string Account,
    string LastCharacter,
    int CompletedCount,
    int TotalActiveChallenges,
    int EarnedPoints,
    int TotalActivePoints,
    int UnclaimedRewardsCount);

/// <summary>
/// Live Challenges & Milestones Engine with automatic progress evaluation,
/// instant chat notifications, MTX/Pet integration (via CosmeticsDropsEngine),
/// and safe /claim reward delivery using Saves.Atomically + TryReceive + 0x00bf.
/// Never touches core key "Game.Achievements".
/// </summary>
public sealed class ChallengesEngine : IDisposable
{
    public static readonly string ProgressFilePath = Path.Combine("data", "mods", "balance-studio-challenge-progress.json");

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    readonly BalanceStudioState _state;
    readonly PlayerTelemetryService _telemetry;
    readonly CosmeticsDropsEngine _cosmeticsDrops;
    readonly UniqueCatalogBridge _uniqueCatalog;
    readonly Action<string> _log;
    readonly object _lock = new();
    readonly Dictionary<string, AccountChallengeSave> _saves = new(StringComparer.OrdinalIgnoreCase);
    int _disposed;
    readonly HookGuard _guard;
    readonly object _writeGate = new();
    IDisposable? _atRest;
    Timer? _timer;
    long _revision, _savedRevision;
    int _flushing;
    internal bool Dirty => Volatile.Read(ref _revision) != Volatile.Read(ref _savedRevision);

    public ChallengesEngine(
        BalanceStudioState state,
        PlayerTelemetryService telemetry,
        CosmeticsDropsEngine cosmeticsDrops,
        UniqueCatalogBridge uniqueCatalog,
        Action<string> log)
    {
        _state = state;
        _telemetry = telemetry;
        _cosmeticsDrops = cosmeticsDrops;
        _uniqueCatalog = uniqueCatalog;
        _log = log;
        _guard = new HookGuard("challenges.TelemetryChanged", log);
        LoadFromDisk();
    }

    public void Register(string ownerId)
    {
        _telemetry.TelemetryChanged += OnTelemetryChanged;
        _atRest = GameEvents.CharacterAtRest.Add(ownerId, _ =>
        {
            FlushPending();
            return Task.CompletedTask;
        });
        _timer = new Timer(_ => FlushBackground(), null, 5000, 5000);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _telemetry.TelemetryChanged -= OnTelemetryChanged;
        _atRest?.Dispose();
        _timer?.Dispose();
        FlushPending();
    }

    // ---- Automatic Evaluation -----------------------------------------------------------------

    void OnTelemetryChanged(Player player, string account)
    {
        try { Evaluate(player, account); }
        catch (Exception ex) { _guard.Report(ex); }
    }

    void Evaluate(Player player, string account)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.Challenges;
        if (!cfg.Enabled || (cfg.Challenges.Count == 0 && cfg.Milestones.Count == 0)) return;
        if (!player.EarnsProgress) return;

        var snap = _telemetry.GetSnapshot(account);
        if (snap is null) return;

        List<(ChallengeDef Def, bool Pending, List<CosmeticEntry> AutoMtx)>? newlyCompletedChallenges = null;
        List<(ChallengeMilestoneDef Def, bool Pending, List<CosmeticEntry> AutoMtx)>? newlyCompletedMilestones = null;
        string charName = Program.PlayerOf(player).Character;
        lock (_lock)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            var save = GetOrCreateSaveLocked(account);

            foreach (var ch in cfg.Challenges)
            {
                if (!string.Equals(ch.Status, "active", StringComparison.OrdinalIgnoreCase)) continue;
                var entry = GetOrCreateEntryLocked(save.Challenges, ch.Id);
                if (entry.Completed) continue;
                long value = Math.Min(ComputeChallengeValue(ch, snap, player, entry), ch.TargetValue);
                if (value <= entry.Progress && value < ch.TargetValue) continue;
                entry.Progress = value;
                _revision++;
                if (value >= ch.TargetValue)
                {
                    entry.Completed = true;
                    entry.CompletedAtUtc = DateTimeOffset.UtcNow.ToString("O");
                    entry.CompletedByCharacter = charName;

                    var granted = CompleteRewardsLocked(account, entry, ch.Rewards, cfg.AutoGrantMtxOnComplete);
                    (newlyCompletedChallenges ??= []).Add((ch, !entry.Claimed, granted));
                }
            }

            // Evaluate milestones
            var (doneCount, earnedPts) = cfg.Milestones.Count == 0 ? (0, 0) : ComputeTotalsLocked(cfg, save);
            foreach (var ms in cfg.Milestones)
            {
                var entry = GetOrCreateEntryLocked(save.Milestones, ms.Id);
                if (entry.Completed) continue;
                long cur = Math.Min(string.Equals(ms.Metric, "points", StringComparison.OrdinalIgnoreCase)
                    ? earnedPts : doneCount, ms.Threshold);
                if (cur == entry.Progress && cur < ms.Threshold) continue;
                entry.Progress = cur;
                _revision++;
                if (cur >= ms.Threshold)
                {
                    entry.Completed = true;
                    entry.CompletedAtUtc = DateTimeOffset.UtcNow.ToString("O");
                    entry.CompletedByCharacter = charName;

                    var granted = CompleteRewardsLocked(account, entry, ms.Rewards, cfg.AutoGrantMtxOnComplete);
                    (newlyCompletedMilestones ??= []).Add((ms, !entry.Claimed, granted));
                }
            }
        }

        if (newlyCompletedChallenges != null || newlyCompletedMilestones != null)
            QueueNotifications(player, charName, cfg.AnnounceGlobally, newlyCompletedChallenges ?? [], newlyCompletedMilestones ?? []);
    }

    void QueueNotifications(Player player, string charName, bool announce,
        List<(ChallengeDef Def, bool Pending, List<CosmeticEntry> AutoMtx)> challenges,
        List<(ChallengeMilestoneDef Def, bool Pending, List<CosmeticEntry> AutoMtx)> milestones)
    {
        _ = Task.Run(() => NotifyCompletionAsync(player, charName, announce, challenges, milestones));
    }

    async Task NotifyCompletionAsync(
        Player player,
        string charName,
        bool announceGlobally,
        List<(ChallengeDef Def, bool Pending, List<CosmeticEntry> AutoMtx)> challenges,
        List<(ChallengeMilestoneDef Def, bool Pending, List<CosmeticEntry> AutoMtx)> milestones)
    {
        try
        {
            bool ru = InGameText.IsRu;
            foreach (var (ch, pending, autoMtx) in challenges)
            {
                await _cosmeticsDrops.NotifyCollectionAsync(player, autoMtx).ConfigureAwait(false);
                var grantedMtxNames = autoMtx.Select(e => e.Name).ToList();
                string chTitle = ru ? ch.TitleRu : (!string.IsNullOrWhiteSpace(ch.TitleEn) ? ch.TitleEn : ch.Id);
                string rewardHint = "";
                if (grantedMtxNames.Count > 0)
                    rewardHint += InGameText.L(ru,
                        $" MTX выдано на аккаунт: {string.Join(", ", grantedMtxNames)}.",
                        $" MTX granted to account: {string.Join(", ", grantedMtxNames)}.");
                if (pending)
                    rewardHint += InGameText.L(ru,
                        " Введите /claim чтобы забрать награду!",
                        " Type /claim to claim your reward!");

                if (!player.Closed)
                {
                    await Program.PlayerOf(player).Tell(InGameText.L(ru,
                        $"[Достижение] Выполнено: «{chTitle}» (+{ch.Points} очк.)!{rewardHint}",
                        $"[Challenge] Completed: \"{chTitle}\" (+{ch.Points} pts)!{rewardHint}")).ConfigureAwait(false);
                }

                if (announceGlobally)
                    await BroadcastExceptAsync(player, InGameText.L(ru,
                        $"[Достижение] {charName} выполнил(а) «{chTitle}» ({ch.Difficulty.ToUpperInvariant()}, +{ch.Points} очк.)!",
                        $"[Challenge] {charName} completed \"{chTitle}\" ({ch.Difficulty.ToUpperInvariant()}, +{ch.Points} pts)!")).ConfigureAwait(false);
            }

            foreach (var (ms, pending, autoMtx) in milestones)
            {
                await _cosmeticsDrops.NotifyCollectionAsync(player, autoMtx).ConfigureAwait(false);
                var grantedMtxNames = autoMtx.Select(e => e.Name).ToList();
                string msTitle = ru ? ms.TitleRu : (!string.IsNullOrWhiteSpace(ms.TitleEn) ? ms.TitleEn : ms.Id);
                string rewardHint = "";
                if (grantedMtxNames.Count > 0)
                    rewardHint += InGameText.L(ru,
                        $" MTX выдано: {string.Join(", ", grantedMtxNames)}.",
                        $" MTX granted: {string.Join(", ", grantedMtxNames)}.");
                if (pending)
                    rewardHint += InGameText.L(ru,
                        " Введите /claim чтобы забрать награду!",
                        " Type /claim to claim your reward!");

                if (!player.Closed)
                {
                    await Program.PlayerOf(player).Tell(InGameText.L(ru,
                        $"[Веха] Открыта веха «{msTitle}»!{rewardHint}",
                        $"[Milestone] Unlocked milestone \"{msTitle}\"!{rewardHint}")).ConfigureAwait(false);
                }

                if (announceGlobally)
                    await BroadcastExceptAsync(player, InGameText.L(ru,
                        $"[Веха] {charName} открыл(а) веху «{msTitle}»!",
                        $"[Milestone] {charName} unlocked milestone \"{msTitle}\"!")).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            _log($"[challenges] notify/auto-grant error: {ex.Message}");
        }
    }

    static async Task BroadcastExceptAsync(Player origin, string message)
    {
        foreach (var peer in Program.InGame.Keys.ToList())
        {
            if (ReferenceEquals(peer, origin) || peer.Closed || !peer.Connection.PlayerSent) continue;
            try { await Program.PlayerOf(peer).Tell(message).ConfigureAwait(false); }
            catch { }
        }
    }

    long ComputeChallengeValue(ChallengeDef ch, AccountTelemetrySnapshot? snap, Player? player, ChallengeProgressEntry? existing)
    {
        if (existing is { Completed: true }) return ch.TargetValue;
        if (snap is null && ch.ConditionType != "quest_flag") return existing?.Progress ?? 0;

        switch (ch.ConditionType.ToLowerInvariant())
        {
            case "reach_level":
                return snap?.MaxLevel ?? 0;
            case "reach_paragon":
                return snap?.MaxParagonLevel ?? 0;
            case "kill_monsters":
                if (snap is null) return 0;
                return (ch.OptionalFilter ?? "").Trim().ToLowerInvariant() switch
                {
                    "rare" => snap.RareKills,
                    "map_boss" => snap.MapBossKills,
                    "pinnacle" => snap.PinnacleKills,
                    "uber" => snap.UberKills,
                    "league_boss" => snap.LeagueBossKills,
                    _ => snap.TotalKills,
                };
            case "kill_boss_id":
            {
                if (snap is null || string.IsNullOrWhiteSpace(ch.OptionalFilter)) return 0;
                string needle = ch.OptionalFilter.Trim();
                long total = 0;
                foreach (var (k, v) in snap.BossKillsByKey)
                    if (k.Contains(needle, StringComparison.OrdinalIgnoreCase))
                        total += v;
                return total;
            }
            case "complete_maps":
            {
                if (snap is null) return 0;
                if (int.TryParse(ch.OptionalFilter, out int minTier) && minTier > 1)
                {
                    long total = 0;
                    foreach (var (t, cnt) in snap.MapsCompletedByTier)
                        if (t >= minTier) total += cnt;
                    return total;
                }
                return snap.MapsCompleted;
            }
            case "corrupt_items":
                return snap?.CorruptedItems ?? 0;
            case "use_currency":
            {
                if (snap is null) return 0;
                if (string.IsNullOrWhiteSpace(ch.OptionalFilter))
                    return snap.CurrenciesUsed;
                string needle = ch.OptionalFilter.Trim();
                long total = 0;
                foreach (var (cid, cnt) in snap.CurrenciesUsedById)
                {
                    if (cid.Contains(needle, StringComparison.OrdinalIgnoreCase))
                    {
                        total += cnt;
                        continue;
                    }
                    if (Program.Items?.ById(cid)?.Name is { } nm && nm.Contains(needle, StringComparison.OrdinalIgnoreCase))
                        total += cnt;
                }
                return total;
            }
            case "drop_uniques":
                return snap?.UniqueDrops ?? 0;
            case "delve_depth":
                return snap?.MaxDelveDepth ?? 0;
            case "playtime_hours":
                return (snap?.PlaytimeSeconds ?? 0) / 3600;
            case "quest_flag":
            {
                if (string.IsNullOrWhiteSpace(ch.OptionalFilter)) return 0;
                if (player is not null && Program.WorldOf(Program.PlayerOf(player)).HasQuestFlag(ch.OptionalFilter.Trim()))
                    return 1;
                return existing?.Progress ?? 0;
            }
            case "manual":
                return existing?.Progress ?? 0;
            default:
                return existing?.Progress ?? 0;
        }
    }

    // ---- Chat Commands (/challenges & /claim) -------------------------------------------------

    public string BuildChallengesChatSummary(Player player)
    {
        bool ru = InGameText.IsRu;
        var cfg = _state.Current.Challenges;
        if (!cfg.Enabled)
            return InGameText.L(ru,
                "[Достижения] Система достижений сейчас отключена на сервере.",
                "[Challenges] Challenges are currently disabled.");

        string account = PlayerTelemetryService.AccountOf(player);
        var snap = _telemetry.GetSnapshot(account);

        lock (_lock)
        {
            var save = GetOrCreateSaveLocked(account);
            var active = cfg.Challenges.Where(c => c.Status == "active").ToList();
            var (done, pts) = ComputeTotalsLocked(cfg, save);
            int totalPts = active.Sum(c => c.Points);

            int unclaimed = CountUnclaimedLocked(cfg, save);
            string claimPart = unclaimed > 0
                ? InGameText.L(ru,
                    $" Ожидает получения наград: {unclaimed} (введите /claim).",
                    $" Pending rewards to claim: {unclaimed} (type /claim).")
                : InGameText.L(ru,
                    " Все доступные награды получены.",
                    " All available rewards claimed.");

            var nextList = active
                .Where(c => !(save.Challenges.TryGetValue(c.Id, out var e) && e.Completed))
                .OrderBy(c => c.SortOrder)
                .Take(3)
                .Select(c =>
                {
                    save.Challenges.TryGetValue(c.Id, out var e);
                    long p = ComputeChallengeValue(c, snap, player, e);
                    string title = ru ? c.TitleRu : (!string.IsNullOrWhiteSpace(c.TitleEn) ? c.TitleEn : c.Id);
                    return $"{title} ({Math.Min(p, c.TargetValue)}/{c.TargetValue})";
                })
                .ToList();

            string nextPart = nextList.Count > 0
                ? InGameText.L(ru, $" Ближайшие: {string.Join("; ", nextList)}.", $" Next: {string.Join("; ", nextList)}.")
                : "";
            return InGameText.L(ru,
                $"[Достижения] Выполнено: {done}/{active.Count} · Очков: {pts}/{totalPts}.{claimPart}{nextPart}",
                $"[Challenges] Completed: {done}/{active.Count} · Points: {pts}/{totalPts}.{claimPart}{nextPart}");
        }
    }

    internal static string ReceiptKey(string rotation, bool milestone, string id) =>
        $"bs.challenge.{rotation.Length}.{rotation}.{(milestone ? "m" : "c")}.{id}".ToLowerInvariant();

    internal static void RecordReceipt(AccountStash ledger, string receipt, string character, string account, string? league)
    {
        if (!ledger.ChangeModuleData(receipt, old => old is null ? "1" : null))
            throw new InvalidOperationException("Challenge receipt unavailable.");
        Saves.FlushSession(character, account, league);
    }

    public async Task<string> ClaimRewardsAsync(Player player)
    {
        bool ru = InGameText.IsRu;
        var cfg = _state.Current.Challenges;
        if (!cfg.Enabled)
            return InGameText.L(ru,
                "[Достижения] Система достижений сейчас отключена.",
                "[Challenges] Challenges are currently disabled.");

        if (player.Closed || player.LeavingArea || !player.Connection.PlayerSent)
            return InGameText.L(ru,
                "[Достижения] Нельзя получить награды во время перехода между локациями. Повторите через секунду.",
                "[Challenges] Cannot claim rewards during area transition. Please try again in a second.");

        if (Game.HardcoreProgressBlocked(player) || !player.EarnsProgress)
            return InGameText.L(ru,
                "[Достижения] Персонаж в Hardcore погиб — получение наград недоступно.",
                "[Challenges] Hardcore character has fallen — claiming rewards is unavailable.");

        string account = PlayerTelemetryService.AccountOf(player);
        string charName = Program.PlayerOf(player).Character;

        // Gather unclaimed entries
        var pending = new List<(bool IsMilestone, string Id, string Title, List<ChallengeReward> Rewards, bool MtxAlreadyGranted)>();
        lock (_lock)
        {
            var save = GetOrCreateSaveLocked(account);
            foreach (var ch in cfg.Challenges)
            {
                if (!save.Challenges.TryGetValue(ch.Id, out var e) || !e.Completed || e.Claimed) continue;
                string title = ru ? ch.TitleRu : (!string.IsNullOrWhiteSpace(ch.TitleEn) ? ch.TitleEn : ch.Id);
                pending.Add((false, ch.Id, title, ch.Rewards, e.MtxAutoGranted));
            }
            foreach (var ms in cfg.Milestones)
            {
                if (!save.Milestones.TryGetValue(ms.Id, out var e) || !e.Completed || e.Claimed) continue;
                string title = ru ? ms.TitleRu : (!string.IsNullOrWhiteSpace(ms.TitleEn) ? ms.TitleEn : ms.Id);
                pending.Add((true, ms.Id, title, ms.Rewards, e.MtxAutoGranted));
            }
        }

        if (pending.Count == 0)
            return InGameText.L(ru,
                "[Достижения] Нет неполученных наград. Введите /challenges чтобы проверить прогресс.",
                "[Challenges] No unclaimed rewards. Type /challenges to check your progress.");

        object? db = typeof(Saves).GetProperty("Db")?.GetValue(null);
        if (_damaged || db?.GetType().GetProperty("InAtomic")?.GetValue(db) is not false)
            return InGameText.L(ru,
                "[Достижения] Выдача временно недоступна.",
                "[Challenges] Claim temporarily unavailable.");
        var catalog = Program.Items;
        var inv = PlayerInventories.For(charName, catalog);
        var rng = Game.AreaRng(player);

        int claimedEntries = 0;
        int skippedForSpace = 0;
        int failed = 0;
        var unlocked = new List<CosmeticEntry>();
        var stash = Game.PersonalStashOf(player);
        long totalGoldGranted = 0;
        var grantedSummary = new List<string>();
        var inventoryChanges = new List<PlayerInventories.Stacking>();

        foreach (var entry in pending)
        {
            // 1. Resolve physical items for this entry
            var itemsToDeliver = new List<(Item Item, string Label)>();
            var mtxToGrant = new List<ChallengeReward>();
            long entryGold = 0;
            bool resolveFailed = false;

            foreach (var r in entry.Rewards)
            {
                switch (r.Type)
                {
                    case "gold":
                        entryGold += Math.Max(0, r.Amount);
                        break;
                    case "mtx":
                        if (!entry.MtxAlreadyGranted)
                            mtxToGrant.Add(r);
                        break;
                    case "currency":
                    case "item":
                    {
                        var bt = ResolveBaseType(r.Target);
                        if (bt is null || !bt.Supported)
                        {
                            _log($"[challenges] could not resolve {r.Type} reward '{r.Target}' for {entry.Id}");
                            resolveFailed = true;
                            break;
                        }
                        int remaining = Math.Max(1, r.Amount);
                        int maxStack = Math.Max(1, (int)bt.MaxStack);
                        if (maxStack > 1)
                        {
                            // AddStacked handles stacking up to MaxStack and splitting across cells
                            while (remaining > 0)
                            {
                                ushort chunk = (ushort)Math.Min(remaining, ushort.MaxValue);
                                var stackItem = ItemCatalog.Create(bt, random: rng) with { StackSize = chunk };
                                itemsToDeliver.Add((stackItem, $"{chunk}× {bt.Name}"));
                                remaining -= chunk;
                            }
                        }
                        else
                        {
                            // No more than 60 non-stackable items can fit, even in an empty inventory.
                            if (remaining > 60) { resolveFailed = true; break; }
                            for (int i = 0; i < remaining; i++)
                                itemsToDeliver.Add((ItemCatalog.Create(bt, random: rng), bt.Name));
                        }
                        break;
                    }
                    case "unique":
                    {
                        var desc = ResolveUnique(r.Target);
                        if (desc is null)
                        {
                            _log($"[challenges] could not resolve unique reward '{r.Target}' for {entry.Id}");
                            resolveFailed = true;
                            break;
                        }
                        int count = Math.Clamp(r.Amount, 1, 20);
                        for (int i = 0; i < count; i++)
                        {
                            var uItem = _uniqueCatalog.CreateUniqueItem(desc, rng);
                            if (uItem is null) { resolveFailed = true; break; }
                            itemsToDeliver.Add((uItem, desc.Name));
                        }
                        break;
                    }
                }
            }

            if (resolveFailed) { failed++; continue; }

            // Serialise competing /claim requests before changing the inventory. TryReceive
            // plans the whole batch including occupied cells, offered items and full stacks.
            var batch = itemsToDeliver.Select(x => x.Item).ToArray();
            string receipt = ReceiptKey(cfg.ActiveRotation, entry.IsMilestone, entry.Id);
            ChallengeProgressEntry? committed = null;
            Saves.Atomically(() =>
            {
                lock (_lock)
                {
                    var save = GetOrCreateSaveLocked(account);
                    var dict = entry.IsMilestone ? save.Milestones : save.Challenges;
                    if (!dict.TryGetValue(entry.Id, out var prog) || !prog.Completed || prog.Claimed) return;
                    var ledger = AccountStash.For(account, catalog);
                    if (ledger.ModuleData(receipt) == "1")
                    {
                        committed = prog;
                        return;
                    }
                    if (player.Closed || player.LeavingArea || Game.HardcoreProgressBlocked(player)
                        || entryGold > uint.MaxValue - stash.Gold) { failed++; return; }
                    if (mtxToGrant.Count > 0 && !prog.MtxAutoGranted)
                    {
                        if (batch.Length > 0 && !inv.CanExchange(batch, Game.ShapeOf)) { skippedForSpace++; return; }
                        var granted = CompleteRewardsLocked(account, prog, entry.Rewards, true);
                        prog.Claimed = false;
                        if (!prog.MtxAutoGranted) { failed++; return; }
                        unlocked.AddRange(granted);
                    }
                    if (batch.Length > 0)
                    {
                        if (inv.TryReceive(batch, Game.ShapeOf) is not { } change)
                        {
                            skippedForSpace++;
                            if (prog.MtxAutoGranted) SaveToDiskLocked();
                            return;
                        }
                        inventoryChanges.Add(change);
                    }
                    if (entryGold > 0)
                    {
                        stash.AddGold(entryGold);
                        totalGoldGranted += entryGold;
                    }
                    RecordReceipt(ledger, receipt, charName, account, player.Character.League);
                    committed = prog;
                }
            });
            if (committed is null) continue;
            lock (_lock)
            {
                if (committed.Claimed) continue;
                committed.Claimed = true;
                if (!WriteRevision(_saves, ++_revision))
                {
                    committed.Claimed = false;
                    failed++;
                    continue;
                }
                claimedEntries++;
                grantedSummary.AddRange(itemsToDeliver.Select(x => x.Label));
            }
        }

        await _cosmeticsDrops.NotifyCollectionAsync(player, unlocked).ConfigureAwait(false);
        grantedSummary.AddRange(unlocked.Select(e => $"MTX: {e.Name}"));
        if (totalGoldGranted > 0) grantedSummary.Add($"{totalGoldGranted:N0} Gold");

        // Notifications never decide whether the reward is committed.
        if ((inventoryChanges.Count > 0 || totalGoldGranted > 0) && !player.Closed)
        {
            try
            {
                foreach (var change in inventoryChanges)
                {
                    await Program.Send(player,
                        InstanceItems.InventoryChange(
                            PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                            inv.NextRevision(PlayerInventories.MainInventory),
                            change.RemovedIds,
                            change.AddedItems),
                        "0x00bf challenge reward").ConfigureAwait(false);
                }
                if (totalGoldGranted > 0)
                    await Program.Send(player, InstanceEntities.Gold(stash.Gold), "balance-studio: challenge gold").ConfigureAwait(false);
                if (inventoryChanges.Count > 0)
                    await GameEvents.RunInventoryChanged(player, PlayerInventories.MainInventory).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
        }

        string pendingNote = skippedForSpace > 0
            ? InGameText.L(ru,
                $" Освободите место для {skippedForSpace} наград и повторите /claim.",
                $" Free inventory space for {skippedForSpace} reward(s) and retry /claim.")
            : "";
        if (failed > 0)
            pendingNote += InGameText.L(ru,
                $" Не выдано: {failed}. Проверьте лимит золота и настройки награды.",
                $" {failed} pending. Check the gold cap and reward settings.");
        if (claimedEntries == 0 && pendingNote.Length > 0)
            return InGameText.L(ru, "[Достижения]", "[Challenges]") + pendingNote;

        string itemsText = grantedSummary.Count > 0
            ? string.Join(", ", grantedSummary.Take(8)) + (grantedSummary.Count > 8 ? $" (+{grantedSummary.Count - 8})" : "")
            : InGameText.L(ru, "выполнено", "done");
        return InGameText.L(ru,
            $"[Достижения] Получено наград: {claimedEntries} ({itemsText}).{pendingNote}",
            $"[Challenges] Claimed {claimedEntries} reward(s) ({itemsText}).{pendingNote}");
    }

    List<CosmeticEntry> CompleteRewardsLocked(string account, ChallengeProgressEntry progress, List<ChallengeReward> rewards, bool auto)
    {
        if (rewards.Count == 0) progress.Claimed = true;
        if (!auto || progress.Claimed || progress.MtxAutoGranted) return [];
        var entries = new List<CosmeticEntry>();
        foreach (var reward in rewards.Where(r => r.Type == "mtx"))
        {
            if (ResolveMtx(reward) is not { } entry)
            {
                _log($"[challenges] unknown MTX '{reward.Target}', reward remains pending");
                return [];
            }
            entries.Add(entry);
        }
        if (entries.Count == 0 || !_cosmeticsDrops.GrantCollection(account, entries)) return [];
        progress.MtxAutoGranted = true;
        progress.Claimed = entries.Count == rewards.Count;
        return entries;
    }

    CosmeticEntry? ResolveMtx(ChallengeReward reward)
    {
        CosmeticEntry? entry = null;
        if (uint.TryParse(reward.Target, out uint hash))
            _cosmeticsDrops.ByHash.TryGetValue(hash, out entry);
        if (entry is null && !string.IsNullOrWhiteSpace(reward.Target))
        {
            int code = _cosmeticsDrops.FindByName(reward.Target);
            if (code > 0 && code < CosmeticsDropsEngine.HideoutCode && code <= _cosmeticsDrops.Cosmetics.Count)
                entry = _cosmeticsDrops.Cosmetics[code - 1];
        }
        if (entry is null && !string.IsNullOrWhiteSpace(reward.Label))
        {
            int code = _cosmeticsDrops.FindByName(reward.Label);
            if (code > 0 && code < CosmeticsDropsEngine.HideoutCode && code <= _cosmeticsDrops.Cosmetics.Count)
                entry = _cosmeticsDrops.Cosmetics[code - 1];
        }
        return entry;
    }

    static ItemCatalog.BaseType? ResolveBaseType(string target)
    {
        if (string.IsNullOrWhiteSpace(target) || Program.Items is null) return null;
        string q = target.Trim();
        return Program.Items.ById(q)
            ?? Program.Items.Find(q)
            ?? Program.Items.All.FirstOrDefault(b => b.Supported && b.Name.Equals(q, StringComparison.OrdinalIgnoreCase));
    }

    UniqueDescriptor? ResolveUnique(string target)
    {
        if (string.IsNullOrWhiteSpace(target)) return null;
        string q = target.Trim();
        if (_uniqueCatalog.ByKey(q) is { } byKey) return byKey;
        var (exact, matches) = _uniqueCatalog.SearchUniques(q);
        return exact ?? matches.FirstOrDefault();
    }

    // ---- Admin Manual Grant / Reset -----------------------------------------------------------

    public bool AdminSetChallengeState(string account, string challengeId, bool completed, bool resetClaimed = false)
    {
        if (string.IsNullOrWhiteSpace(account) || string.IsNullOrWhiteSpace(challengeId)) return false;
        var cfg = _state.Current.Challenges;
        var ch = cfg.Challenges.FirstOrDefault(c => c.Id.Equals(challengeId.Trim(), StringComparison.OrdinalIgnoreCase));
        if (ch is null) return false;

        string acc = account.Trim();
        List<CosmeticEntry> autoMtx = [];

        lock (_lock)
        {
            var save = GetOrCreateSaveLocked(acc);
            var entry = GetOrCreateEntryLocked(save.Challenges, ch.Id);

            if (completed)
            {
                entry.Progress = ch.TargetValue;
                entry.Completed = true;
                if (string.IsNullOrEmpty(entry.CompletedAtUtc))
                    entry.CompletedAtUtc = DateTimeOffset.UtcNow.ToString("O");
                if (string.IsNullOrEmpty(entry.CompletedByCharacter))
                    entry.CompletedByCharacter = "(admin)";
                if (resetClaimed)
                    entry.Claimed = false;
                autoMtx.AddRange(CompleteRewardsLocked(acc, entry, ch.Rewards, cfg.AutoGrantMtxOnComplete));
            }
            else
            {
                entry.Progress = 0;
                entry.Completed = false;
                entry.CompletedAtUtc = "";
                entry.CompletedByCharacter = "";
                entry.Claimed = false;
                entry.MtxAutoGranted = false;
            }

            // Re-evaluate milestones for this account
            var (doneCount, earnedPts) = cfg.Milestones.Count == 0 ? (0, 0) : ComputeTotalsLocked(cfg, save);
            foreach (var ms in cfg.Milestones)
            {
                var msEntry = GetOrCreateEntryLocked(save.Milestones, ms.Id);
                long cur = string.Equals(ms.Metric, "points", StringComparison.OrdinalIgnoreCase) ? earnedPts : doneCount;
                if (!msEntry.Completed && cur >= ms.Threshold)
                {
                    msEntry.Progress = ms.Threshold;
                    msEntry.Completed = true;
                    msEntry.CompletedAtUtc = DateTimeOffset.UtcNow.ToString("O");
                    msEntry.CompletedByCharacter = "(admin)";
                    autoMtx.AddRange(CompleteRewardsLocked(acc, msEntry, ms.Rewards, cfg.AutoGrantMtxOnComplete));
                }
                else if (!msEntry.Completed)
                {
                    msEntry.Progress = Math.Min(cur, ms.Threshold);
                }
            }

            SaveToDiskLocked();
        }

        if (autoMtx.Count > 0)
        {
            var onlinePlayer = Program.InGame.Keys.FirstOrDefault(p =>
                !p.Closed && PlayerTelemetryService.AccountOf(p).Equals(acc, StringComparison.OrdinalIgnoreCase));
            _ = _cosmeticsDrops.NotifyCollectionAsync(onlinePlayer, autoMtx);
        }

        return true;
    }

    // ---- Queries for Admin & Guest Portal APIs ------------------------------------------------

    public IReadOnlyList<string> ListKnownAccounts()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in _telemetry.ListAccounts()) set.Add(a);
        foreach (var a in _cosmeticsDrops.ListSavedAccounts()) set.Add(a);
        lock (_lock)
            foreach (var a in _saves.Keys) set.Add(a);
        return [.. set.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)];
    }

    public AccountChallengeSave GetAccountSaveCopy(string account)
    {
        if (string.IsNullOrWhiteSpace(account)) return new AccountChallengeSave();
        lock (_lock)
        {
            if (!_saves.TryGetValue(account.Trim(), out var s))
                return new AccountChallengeSave { Account = account.Trim() };
            return new AccountChallengeSave
            {
                Account = s.Account,
                Challenges = s.Challenges.ToDictionary(kv => kv.Key, kv => new ChallengeProgressEntry
                {
                    Progress = kv.Value.Progress,
                    Completed = kv.Value.Completed,
                    CompletedAtUtc = kv.Value.CompletedAtUtc,
                    CompletedByCharacter = kv.Value.CompletedByCharacter,
                    Claimed = kv.Value.Claimed,
                    MtxAutoGranted = kv.Value.MtxAutoGranted,
                }, StringComparer.OrdinalIgnoreCase),
                Milestones = s.Milestones.ToDictionary(kv => kv.Key, kv => new ChallengeProgressEntry
                {
                    Progress = kv.Value.Progress,
                    Completed = kv.Value.Completed,
                    CompletedAtUtc = kv.Value.CompletedAtUtc,
                    CompletedByCharacter = kv.Value.CompletedByCharacter,
                    Claimed = kv.Value.Claimed,
                    MtxAutoGranted = kv.Value.MtxAutoGranted,
                }, StringComparer.OrdinalIgnoreCase),
            };
        }
    }

    public (long Progress, bool Completed, bool Claimed, string CompletedAtUtc, string CompletedByCharacter) GetChallengeProgressForAccount(
        ChallengeDef ch,
        string? account,
        AccountTelemetrySnapshot? snap,
        AccountChallengeSave? save)
    {
        ChallengeProgressEntry? entry = null;
        if (save is not null) save.Challenges.TryGetValue(ch.Id, out entry);
        long progress = ch.Status == "active" ? Math.Max(entry?.Progress ?? 0, ComputeChallengeValue(ch, snap, null, entry)) : entry?.Progress ?? 0;
        if (entry is { Completed: true })
            return (ch.TargetValue, true, entry.Claimed, entry.CompletedAtUtc, entry.CompletedByCharacter);
        return (Math.Min(progress, ch.TargetValue), false, false, "", "");
    }

    public Dictionary<string, double> ComputeCompletionPercentages(ChallengesConfig cfg, IReadOnlyList<string>? visible = null)
    {
        var accounts = visible ?? ListKnownAccounts();
        int totalAccounts = accounts.Count;
        var result = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        if (totalAccounts == 0)
        {
            foreach (var c in cfg.Challenges) result[c.Id] = 0.0;
            return result;
        }

        lock (_lock)
        {
            foreach (var c in cfg.Challenges)
            {
                int done = 0;
                foreach (var acc in accounts)
                {
                    if (_saves.TryGetValue(acc, out var s)
                        && s.Challenges.TryGetValue(c.Id, out var e)
                        && e.Completed)
                    {
                        done++;
                    }
                }
                result[c.Id] = Math.Round(done * 100.0 / totalAccounts, 1);
            }
        }
        return result;
    }

    public List<ChallengeAccountSummary> BuildAccountSummaries(ChallengesConfig cfg)
    {
        var accounts = ListKnownAccounts();
        var active = cfg.Challenges.Where(c => c.Status == "active").ToList();
        int totalActive = active.Count;
        int totalPts = active.Sum(c => c.Points);
        var list = new List<ChallengeAccountSummary>(accounts.Count);

        foreach (var acc in accounts)
        {
            var snap = _telemetry.GetSnapshot(acc);
            lock (_lock)
            {
                _saves.TryGetValue(acc, out var save);
                var (done, pts) = save is not null ? ComputeTotalsLocked(cfg, save) : (0, 0);
                int unclaimed = save is not null ? CountUnclaimedLocked(cfg, save) : 0;
                list.Add(new ChallengeAccountSummary(
                    acc,
                    snap?.LastCharacter ?? "",
                    done,
                    totalActive,
                    pts,
                    totalPts,
                    unclaimed));
            }
        }

        return [.. list.OrderByDescending(x => x.EarnedPoints).ThenByDescending(x => x.CompletedCount).ThenBy(x => x.Account, StringComparer.OrdinalIgnoreCase)];
    }

    internal static (int CompletedCount, int EarnedPoints) ComputeTotalsLocked(ChallengesConfig cfg, AccountChallengeSave save)
    {
        int done = 0, pts = 0;
        foreach (var c in cfg.Challenges)
        {
            if (c.Status != "active") continue;
            if (save.Challenges.TryGetValue(c.Id, out var e) && e.Completed)
            {
                done++;
                pts += c.Points;
            }
        }
        return (done, pts);
    }

    static int CountUnclaimedLocked(ChallengesConfig cfg, AccountChallengeSave save)
    {
        int n = 0;
        foreach (var c in cfg.Challenges)
            if (save.Challenges.TryGetValue(c.Id, out var e) && e.Completed && !e.Claimed)
                n++;
        foreach (var m in cfg.Milestones)
            if (save.Milestones.TryGetValue(m.Id, out var e) && e.Completed && !e.Claimed)
                n++;
        return n;
    }

    AccountChallengeSave GetOrCreateSaveLocked(string account)
    {
        if (!_saves.TryGetValue(account, out var save))
        {
            save = new AccountChallengeSave { Account = account };
            _saves[account] = save;
        }
        return save;
    }

    static ChallengeProgressEntry GetOrCreateEntryLocked(Dictionary<string, ChallengeProgressEntry> dict, string id)
    {
        if (!dict.TryGetValue(id, out var entry))
        {
            entry = new ChallengeProgressEntry();
            dict[id] = entry;
        }
        return entry;
    }

    // ---- Persistence --------------------------------------------------------------------------

    bool _damaged;
    void LoadFromDisk()
    {
        try
        {
            var loaded = JsonSerializer.Deserialize<Dictionary<string, AccountChallengeSave>>(
                File.ReadAllText(ProgressFilePath), JsonOptions);
            if (loaded is null) throw new JsonException();
            lock (_lock)
            {
                foreach (var (k, v) in loaded)
                {
                    if (string.IsNullOrWhiteSpace(k) || v is null) continue;
                    v.Account = string.IsNullOrWhiteSpace(v.Account) ? k.Trim() : v.Account.Trim();
                    v.Challenges ??= new(StringComparer.OrdinalIgnoreCase);
                    v.Milestones ??= new(StringComparer.OrdinalIgnoreCase);
                    _saves[v.Account] = v;
                }
            }
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        catch (Exception ex)
        {
            _damaged = true;
            _log($"[challenges] failed to load {ProgressFilePath}: {ex.Message}");
        }
    }

    internal void FlushBackground()
    {
        if (!Dirty || Interlocked.Exchange(ref _flushing, 1) != 0) return;
        try
        {
            long revision;
            Dictionary<string, AccountChallengeSave> snapshot;
            lock (_lock)
            {
                if (!Dirty || _disposed != 0) return;
                revision = _revision;
                snapshot = _saves.Keys.ToDictionary(k => k, GetAccountSaveCopy, StringComparer.OrdinalIgnoreCase);
            }
            WriteRevision(snapshot, revision);
        }
        catch (Exception ex) { _guard.Report(ex); }
        finally { Volatile.Write(ref _flushing, 0); }
    }

    void FlushPending()
    {
        lock (_lock)
            if (Dirty) WriteRevision(_saves, _revision);
    }

    // Claim and admin edits are synchronous. An older timer snapshot must never undo them.
    void SaveToDiskLocked() => WriteRevision(_saves, ++_revision);

    bool WriteRevision(Dictionary<string, AccountChallengeSave> saves, long revision)
    {
        try
        {
            lock (_writeGate)
            {
                if (_damaged) return false;
                if (revision <= _savedRevision) return true;
                BalanceJsonFile.Write(ProgressFilePath, saves, JsonOptions, _log);
                Volatile.Write(ref _savedRevision, revision);
                return true;
            }
        }
        catch (Exception ex)
        {
            _log($"[challenges] failed to save {ProgressFilePath}: {ex.Message}");
            return false;
        }
    }
}
