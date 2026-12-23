using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

// These are hunt milestones. DescendancyCatalog.BonusPointsHook is global by row,
// so reducing it for a new character could invalidate another character's save.
internal sealed record ForestProgress(int Stage = 0, int Wisps = 0)
{
    internal ForestProgress Advance(bool selected, bool trials, int level, int wisps, bool king)
    {
        if (!selected || !trials || Stage == 4) return this;
        if (Stage == 0) return new(1);
        if (king && Stage == 3) return new(4);
        if (wisps <= 0 || level < Minimum) return this;
        int total = Wisps + wisps;
        return total >= Target ? new(Stage + 1) : this with { Wisps = total };
    }

    internal int Minimum => Stage switch { 2 => 78, 3 => 83, _ => 1 };
    internal int Target => Stage == 2 ? 300 : 100;
    internal string Goal => GoalFor(AfflictionEngine.PrimalistRowId);

    internal string GoalFor(byte row)
    {
        bool ru = InGameText.IsRu;
        return Stage switch
        {
            0 => row switch
            {
                AfflictionEngine.WardenRowId => InGameText.L(ru,
                    "Найдите Хранителя Своей Чащи и выберите Warden of the Maji.",
                    "Find the Warden of Eaves and choose Warden of the Maji."),
                AfflictionEngine.WarlockRowId => InGameText.L(ru,
                    "Найдите Нарушителя Клятв и выберите Warlock of the Mists.",
                    "Find the Breaker of Oaths and choose Warlock of the Mists."),
                _ => InGameText.L(ru,
                    "Найдите Охотницу и выберите Primalist.",
                    "Find the Huntress and choose Primalist."),
            },
            4 => InGameText.L(ru, "Охота завершена.", "The hunt is complete."),
            _ => InGameText.L(ru,
                (Stage == 3 ? "Король в тумане или " : "") + $"огоньки на выходе {Wisps}/{Target}" + (Minimum > 1 ? $" · ур. зоны {Minimum}+" : ""),
                (Stage == 3 ? "King in the Mists or " : "") + $"wisps at exit {Wisps}/{Target}" + (Minimum > 1 ? $" · area level {Minimum}+" : "")),
        };
    }
}

internal sealed class ForestJournal
{
    readonly object gate = new();
    readonly Dictionary<(Guid Id, byte Row), ForestProgress> records = [];
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    static string PathFor(Guid id, byte row) => row switch
    {
        AfflictionEngine.WardenRowId => Path.Combine("data", "mods", "balance-studio-affliction", $"{id:N}-warden.json"),
        AfflictionEngine.WarlockRowId => Path.Combine("data", "mods", "balance-studio-affliction", $"{id:N}-warlock.json"),
        _ => Path.Combine("data", "mods", "balance-studio-affliction", $"{id:N}.json"),
    };

    internal ForestProgress Read(Guid id) => Read(id, AfflictionEngine.PrimalistRowId);

    internal ForestProgress Read(Guid id, byte row)
    {
        byte normalizedRow = DescendancyCatalog.IsWildwood(row) ? row : AfflictionEngine.PrimalistRowId;
        lock (gate)
        {
            var key = (id, normalizedRow);
            if (records.TryGetValue(key, out var saved)) return saved;
            string path = PathFor(id, normalizedRow);
            if (!File.Exists(path)) return new();
            var progress = JsonSerializer.Deserialize<ForestProgress>(File.ReadAllText(path), Json);
            if (progress == null || progress.Stage is < 1 or > 4 || progress.Wisps < 0 || progress.Wisps >= progress.Target)
                throw new InvalidDataException($"Invalid Affliction progress in {path}");
            return records[key] = progress;
        }
    }

    internal (ForestProgress Progress, bool Changed, bool Reward) Update(Guid id, bool selected, bool trials,
        int level = 0, int wisps = 0, bool king = false) =>
        Update(id, AfflictionEngine.PrimalistRowId, selected, trials, level, wisps, king);

    internal (ForestProgress Progress, bool Changed, bool Reward) Update(Guid id, byte row, bool selected, bool trials,
        int level = 0, int wisps = 0, bool king = false)
    {
        byte normalizedRow = DescendancyCatalog.IsWildwood(row) ? row : AfflictionEngine.PrimalistRowId;
        lock (gate)
        {
            var current = Read(id, normalizedRow);
            var next = current.Advance(selected, trials, level, wisps, king);
            if (current == next) return (current, false, false);
            BalanceJsonFile.Write(PathFor(id, normalizedRow), next, Json, Console.WriteLine);
            records[(id, normalizedRow)] = next;
            return (next, true, next.Stage > current.Stage && current.Stage > 0);
        }
    }

    internal List<byte> IncompleteEnabledRows(Guid id, AfflictionConfig c)
    {
        var incomplete = new List<byte>(3);
        if (c.EnablePrimalist && Read(id, AfflictionEngine.PrimalistRowId).Stage < 4) incomplete.Add(AfflictionEngine.PrimalistRowId);
        if (c.EnableWarden && Read(id, AfflictionEngine.WardenRowId).Stage < 4) incomplete.Add(AfflictionEngine.WardenRowId);
        if (c.EnableWarlock && Read(id, AfflictionEngine.WarlockRowId).Stage < 4) incomplete.Add(AfflictionEngine.WarlockRowId);
        return incomplete;
    }
}

internal sealed partial class AfflictionEngine
{
    internal const string HuntressId = "Metadata/NPC/League/Azmeri/Primalist";
    internal const string ForestEvents = "GameServer.Modules.Wildwood.WildwoodEvents";
    readonly ForestJournal journal = new();
    readonly ConcurrentDictionary<string, Guid> characterIds = new(StringComparer.OrdinalIgnoreCase);

    sealed class ForestVisit
    {
        public readonly Dictionary<byte, (int X, int Y)> Mentors = [];
        public int Dispersed;
    }
    sealed class Conversation
    {
        public readonly Dictionary<byte, uint> MentorIds = [];
        public readonly HashSet<byte> SpawningRows = [];
        public readonly Dictionary<byte, long> ConfirmUntilByRow = [];
        public byte? ClientDescendancyRow;
        public string? PendingReloadReason;
        public double OutsideSeconds;
        public bool Reloading;
    }
    readonly ConditionalWeakTable<InstanceState, ForestVisit> visits = new();
    readonly ConditionalWeakTable<Player, Conversation> conversations = new();

    void ModulesReloaded(IReadOnlyList<string> ids)
    {
        if (!ids.Contains("Wildwood", StringComparer.OrdinalIgnoreCase)) return;
        lock (handles) installed = null;
        Sync();
    }

    // Wildwood is optional and lives in its own reloadable assembly. Only bind its
    // public GameEvent fields. Action<object>/Func<object,Task> are contravariant.
    void BindForest(AfflictionConfig c)
    {
        if (c.Huntress) handles.Add(GameEvents.NpcTalk.Add(owner, Talk));
        if (c.Huntress || c.WildwoodCommand)
        {
            handles.Add(GameEvents.Packet(InstanceWaypoints.DescendancyChosenId).Add(owner, HandleDescendancyChosen));
            handles.Add(GameEvents.AreaTick.Add(owner, p => HasAzmeriWoodsArea(p) ? TickDeferredReload : null));
        }
        handles.Add(GameEvents.AreaHeader.Add(owner, SafeArrival));
        handles.Add(GameEvents.PlayerEntered.Add(owner, Entered));
        if (c.ForestTrials && c.EnableCharms)
            handles.Add(GameEvents.MonsterKilled.Add(owner, k => k.Monster.VarietyId == KingInMists.Boss3
                ? Progress(k.Player, king: true) : Task.CompletedTask));

        var api = AppDomain.CurrentDomain.GetAssemblies().Reverse()
            .Select(a => a.GetType(ForestEvents)).FirstOrDefault(t => t != null);
        if (api is null) return;
        dynamic Hook(string name) => api.GetField(name)!.GetValue(null)!;
        if (c.ForestOverride)
            handles.Add(Hook("RollOverride").Add(owner, (Action<object>)OverrideRoll));
        if (c.Huntress)
        {
            handles.Add(Hook("RoomSelection").Add(owner, (Action<object>)ChooseRoom));
            handles.Add(Hook("ClearingPopulated").Add(owner, (Func<object, Task>)Populate));
        }
        if (c.Huntress || c.WildwoodCommand || (c.EnableCharms && (c.ForestTrials || c.ForestCharmChancePct > 0)))
            handles.Add(Hook("WispsDispersed").Add(owner, (Func<Player, int, int, int, Task>)Dispersed));
    }

    internal static bool HasAzmeriWoodsArea(Player player)
    {
        if (player.Layout.Level is not { } level) return false;
        foreach (dynamic record in ((dynamic)level).Records)
        {
            if ((string?)record.FeatureRow == "AzmeriWoods") return true;
        }
        return false;
    }

    internal static bool InAzmeriWoods(Player player, int x, int y)
    {
        if (player.Layout.Level is not { } level || !player.Layout.InFeatureArea(x, y)) return false;
        // The script host does not reference GameServer.Data (DoodadRecord).
        const int cells = 23;
        foreach (dynamic record in ((dynamic)level).Records)
        {
            if ((string?)record.FeatureRow != "AzmeriWoods") continue;
            if (x >= record.X * cells && x < (record.X + record.W) * cells
                && y >= record.Y * cells && y < (record.Y + record.H) * cells)
                return true;
        }
        return false;
    }

    internal static bool IsInWildwoodForest(Player player)
    {
        var pos = player.Walk.Position(Game.AreaTime(player));
        return InAzmeriWoods(player, pos.X, pos.Y);
    }

    // AscendancyReload carries the exact cell, but Wildwood.Leaving removes the player
    // from Inside and can seal the portal. Use normal arrival before ArrivalLayout runs.
    static AreaHeader? SafeArrival(Player player)
    {
        if (player.ArriveAt is { } at && InAzmeriWoods(player, at.X, at.Y))
            player.ArriveAt = null;
        return null;
    }

    internal async Task<bool> HandleDescendancyChosen(Player player, byte[] bytes)
    {
        if (bytes.Length < InstanceWaypoints.DescendancyChosenLength) return false;
        var c = state.Current.Affliction;
        if (!c.Active(External)) return false;
        byte row = bytes[2];
        if (!DescendancyCatalog.IsWildwood(row) || !c.IsClassEnabled(row) || !IsInWildwoodForest(player)) return false;
        if (!Ready(player)) return true;

        byte beforeRow = player.Character.DescendancyRow;
        if (beforeRow == PrimalistRowId && row != PrimalistRowId && HasEquippedCharms(player))
        {
            await Tell(player, InGameText.L(
                "Сначала снимите надетые чармы из гнёзд Primalist.",
                "Unequip all socketed Primalist charms first."));
            return true;
        }
        if (ClassInfo(row) is not { } info) return false;
        if (!Game.CanSelectDescendancy(player, row, out string? reason))
        {
            Console.WriteLine($"[affliction] {player.Connection.Remote} 0x003a descendancy row {row} refused: {reason}");
            return true;
        }
        if (ActiveWildwoodClassFlagCount(player) != 1 || !player.Character.HasQuestFlag(info.Flags[0]))
        {
            await Game.SetQuestFlags(player, OtherWildwoodFlags(row), on: false);
            await Game.SetQuestFlags(player, info.Flags, on: true);
        }
        try { Game.SelectDescendancy(player, row); }
        catch (Exception ex) when (ex is AscendancyRuleException or PassiveProgressConflictException)
        {
            Console.WriteLine($"[affliction] {player.Connection.Remote} descendancy row {row} refused: {ex.Message}");
            return true;
        }
        player.Character.OfferedDescendancyRow = 0;
        player.Character.OfferedDescendancyArea = 0;
        MarkDeferredTreeReload(player, beforeRow, $"balance-studio: {info.NameEn} chosen");
        await Progress(player);
        await Tell(player, InGameText.L(
            $"Восхождение {info.NameRu} активировано! Продолжайте исследование леса — ветка пассивок и 8 очков появятся автоматически после выхода из леса / перехода в следующую область.",
            $"{info.NameEn} activated! Keep exploring the forest — the passive branch and 8 points will appear automatically after exiting the forest or changing areas."));
        return true;
    }

    void MarkDeferredTreeReload(Player player, byte beforeRow, string reason)
    {
        var talk = conversations.GetOrCreateValue(player);
        lock (talk)
        {
            talk.ClientDescendancyRow ??= beforeRow;
            if (player.Character.DescendancyRow == talk.ClientDescendancyRow)
            {
                talk.PendingReloadReason = null;
                talk.OutsideSeconds = 0;
            }
            else
            {
                talk.PendingReloadReason = reason;
                talk.OutsideSeconds = 0;
            }
        }
    }

    Task TickDeferredReload(Player player, double seconds)
    {
        if (!conversations.TryGetValue(player, out var talk)) return Task.CompletedTask;
        bool readyToFlush = false;
        lock (talk)
        {
            if (talk.PendingReloadReason is null || talk.Reloading) return Task.CompletedTask;
            if (IsInWildwoodForest(player))
            {
                talk.OutsideSeconds = 0;
                return Task.CompletedTask;
            }
            talk.OutsideSeconds += seconds;
            readyToFlush = talk.OutsideSeconds >= 1.0;
        }
        return readyToFlush ? FlushDeferredReloadAsync(player) : Task.CompletedTask;
    }

    async Task FlushDeferredReloadAsync(Player player)
    {
        if (!Ready(player) || IsInWildwoodForest(player)) return;
        if (!conversations.TryGetValue(player, out var talk)) return;
        string? reason;
        lock (talk)
        {
            if (talk.Reloading || talk.PendingReloadReason is null) return;
            if (talk.ClientDescendancyRow == player.Character.DescendancyRow)
            {
                talk.PendingReloadReason = null;
                talk.OutsideSeconds = 0;
                return;
            }
            reason = talk.PendingReloadReason;
            talk.Reloading = true;
        }
        try
        {
            await Tell(player, InGameText.L(
                "Обновляю дерево пассивок после выхода из леса...",
                "Refreshing passive tree after exiting the forest..."));
            if (!Ready(player) || IsInWildwoodForest(player)) return;
            await Game.ChangeArea(player, Game.AscendancyReload(player), reason);
        }
        finally
        {
            lock (talk)
            {
                talk.Reloading = false;
                if (player.LeavingArea || player.PendingTransfer is not null)
                {
                    talk.PendingReloadReason = null;
                    talk.OutsideSeconds = 0;
                }
            }
        }
    }

    void OverrideRoll(dynamic roll)
    {
        var c = state.Current.Affliction;
        if (!c.Enabled || !c.ForestOverride || roll.ForceSpawn != null || roll.OverrideChancePct != null) return;
        if (!roll.IsMap)
        {
            if (!c.ForestCampaign) return;
            AreaStatsRequest request = roll.Request;
            if (AreaTransitionCatalog.IdOf(request.Area) is not { } id || !Game.IsCampaignCombatArea(id)) return;
        }
        roll.Eligible = roll.AreaLevel >= c.ForestMinLevel;
        if (roll.Eligible) roll.OverrideChancePct = c.ForestChancePct;
    }

    internal static byte? SelectMentorRoom(byte[] rooms, Random rng, AfflictionConfig c, IReadOnlyCollection<byte>? incompleteRows = null)
    {
        if (rooms.Length != 4 || !c.Enabled || !c.Huntress) return null;
        Span<(byte Room, byte ClassRow, int Weight)> eligible = stackalloc (byte, byte, int)[3];
        int count = 0;
        if (c.EnablePrimalist && c.RoomWeightPrimalist > 0)
            eligible[count++] = (0, PrimalistRowId, c.RoomWeightPrimalist);
        if (c.EnableWarlock && c.RoomWeightWarlock > 0)
            eligible[count++] = (1, WarlockRowId, c.RoomWeightWarlock);
        if (c.EnableWarden && c.RoomWeightWarden > 0)
            eligible[count++] = (2, WardenRowId, c.RoomWeightWarden);
        if (count == 0) return null;

        for (int i = 0; i < rooms.Length; i++)
        {
            for (int e = 0; e < count; e++)
                if (rooms[i] == eligible[e].Room)
                    return eligible[e].Room;
        }

        int priorityWeight = 0;
        if (incompleteRows is { Count: > 0 })
        {
            for (int e = 0; e < count; e++)
                if (incompleteRows.Contains(eligible[e].ClassRow))
                    priorityWeight += eligible[e].Weight;
        }

        int totalWeight = priorityWeight;
        bool usePriority = priorityWeight > 0;
        if (!usePriority)
        {
            for (int e = 0; e < count; e++)
                totalWeight += eligible[e].Weight;
        }
        if (totalWeight <= 0) return null;

        int roll = rng.Next(totalWeight);
        byte chosen = eligible[0].Room;
        for (int e = 0; e < count; e++)
        {
            if (usePriority && !incompleteRows!.Contains(eligible[e].ClassRow)) continue;
            if (roll < eligible[e].Weight)
            {
                chosen = eligible[e].Room;
                break;
            }
            roll -= eligible[e].Weight;
        }

        rooms[rng.Next(rooms.Length)] = chosen;
        return chosen;
    }

    void ChooseRoom(dynamic plan)
    {
        var c = state.Current.Affliction;
        if (!c.Enabled || !c.Huntress) return;
        byte[] rooms = plan.Rooms;
        Random rng = plan.Rng;
        IReadOnlyCollection<byte>? incomplete = null;
        if (c.EnabledClassCount >= 2 && plan.Request is AreaStatsRequest req && !string.IsNullOrEmpty(req.Character)
            && characterIds.TryGetValue(req.Character, out Guid charId))
        {
            incomplete = journal.IncompleteEnabledRows(charId, c);
        }
        SelectMentorRoom(rooms, rng, c, incomplete);
    }

    async Task Populate(dynamic clearing)
    {
        if (clearing.Handled) return;
        byte roomRow = clearing.FeatureRoomRow;
        int dustColor = clearing.DustColor;
        var info = ClassInfoByRoom(roomRow, dustColor);
        var c = state.Current.Affliction;
        if (info is null || !c.Active(External) || !c.Huntress || !c.IsClassEnabled(info.Row)) return;
        Player player = clearing.Player;
        (int X, int Y) center = clearing.Center;
        var visit = visits.GetOrCreateValue(player.Instance);
        var at = player.Layout.Near(center);
        if (!player.Layout.WalkableFor(at.X, at.Y, 0)) return;
        lock (visit.Mentors) visit.Mentors[info.Row] = at;
        await SpawnMentor(player, visit, info.Row);
        clearing.Handled = true;
        foreach (var peer in player.Instance.InGamePlayers())
            if (peer != player) await SpawnMentor(peer, visit, info.Row);
    }

    async Task SpawnMentor(Player player, ForestVisit visit, byte row)
    {
        if (visit.Dispersed != 0 || player.Closed || player.LeavingArea) return;
        if (ClassInfo(row) is not { } info || !state.Current.Affliction.IsClassEnabled(row)) return;
        (int X, int Y) at;
        lock (visit.Mentors)
        {
            if (!visit.Mentors.TryGetValue(row, out at)) return;
        }
        if (Game.Npcs.Find(info.NpcId) is not { Supported: true } npc
            || !string.Equals(npc.Id, info.NpcId, StringComparison.Ordinal)) return;
        var talk = conversations.GetOrCreateValue(player);
        lock (talk)
        {
            if (talk.MentorIds.ContainsKey(row) || !talk.SpawningRows.Add(row)) return;
        }
        try
        {
            uint spawnedId = await Game.SpawnNpc(player, npc, at.X, at.Y, 0f);
            lock (talk) talk.MentorIds[row] = spawnedId;
        }
        finally { lock (talk) talk.SpawningRows.Remove(row); }
    }

    async Task Entered(Player player)
    {
        if (player.Character.Id is Guid id && !string.IsNullOrEmpty(player.Character.Name))
            characterIds[player.Character.Name] = id;
        var c = state.Current.Affliction;
        if (c.Huntress && player.Instance != null && visits.TryGetValue(player.Instance, out var visit))
        {
            byte[] rows;
            lock (visit.Mentors) rows = [.. visit.Mentors.Keys];
            for (int i = 0; i < rows.Length; i++)
                await SpawnMentor(player, visit, rows[i]);
        }
        if (DescendancyCatalog.IsWildwood(player.Character.DescendancyRow) && c.IsClassEnabled(player.Character.DescendancyRow))
            await Progress(player);
    }

    async Task<bool> Talk(Player player, uint id, SpawnedNpc npc)
    {
        if (ClassInfoByNpc(npc.Npc.Id) is not { } info) return false;
        if (!conversations.TryGetValue(player, out var talk)) return false;
        bool matched;
        lock (talk) matched = talk.MentorIds.TryGetValue(info.Row, out uint expectedId) && expectedId == id;
        if (!matched) return false;

        var c = state.Current.Affliction;
        if (!Ready(player) || !c.Active(External) || !c.Huntress || !c.IsClassEnabled(info.Row)) return true;
        player.TalkingTo = 0;
        player.InNpcTalk = false;
        byte row = ResolveWildwoodRow(info.Row);
        if (player.Character.DescendancyRow != row)
        {
            await OfferWildwood(player, row, fromCommand: false);
            return true;
        }
        if (player.Character.DescendancyNodes.Count != 0)
        {
            string msg = row == PrimalistRowId
                ? InGameText.L(
                    "Для выхода снимите чармы и верните очки.",
                    "To leave, remove charms and refund passives.")
                : InGameText.L(
                    $"Для выхода верните вложенные очки {info.NameRu}.",
                    $"To leave, refund your allocated {info.NameEn} passives.");
            await Tell(player, msg);
            return true;
        }
        if (row == PrimalistRowId && HasEquippedCharms(player))
        {
            await Tell(player, InGameText.L(
                "Для выхода снимите чармы из гнёзд Primalist.",
                "To leave, unequip all socketed Primalist charms."));
            return true;
        }
        bool confirmed;
        lock (talk)
        {
            confirmed = talk.ConfirmUntilByRow.TryGetValue(row, out long until) && Environment.TickCount64 < until;
            if (confirmed) talk.ConfirmUntilByRow.Remove(row);
            else talk.ConfirmUntilByRow[row] = Environment.TickCount64 + 10000;
        }
        if (confirmed)
            await LeaveWildwood(player, expectedRow: row, fromCommand: false);
        else
            await Tell(player, InGameText.L(
                $"Чтобы покинуть {info.NameRu}, поговорите со мной ещё раз за 10 с.",
                $"Talk again within 10s to leave {info.NameEn}."));
        return true;
    }

    static bool Ready(Player p) => !p.Closed && !p.LeavingArea && p.PlayerLife > 0 && !Game.HardcoreProgressBlocked(p);
    static Task Tell(Player p, string text) =>
        Program.GameLogicOrNull is null ? Task.CompletedTask : Program.PlayerOf(p).Tell("[Affliction] " + text);
    static int AreaLevel(Player p) => Game.MapRunOf(p) is { Area.Level: > 0 } run
        ? run.Area.Level : ServerLevels.AreaLevel(p.Layout.Id);

    string TrialStatus(Player p, AfflictionConfig c)
    {
        bool ru = InGameText.IsRu;
        byte row = p.Character.DescendancyRow;
        if (!DescendancyCatalog.IsWildwood(row))
        {
            if (c.Huntress)
            {
                if (TrySoleEnabledClassRow(c, out byte soleRow)) return new ForestProgress().GoalFor(soleRow);
                return c.EnabledClassCount > 0
                    ? InGameText.L(ru,
                        "Найдите наставника в лесу и выберите ветку Wildwood.",
                        "Find a Wildwood mentor in the forest to choose a class.")
                    : InGameText.L(ru, "Все ветки Wildwood выключены", "All Wildwood classes disabled");
            }
            return c.WildwoodCommand ? FormatWildwoodCommandUsage(c) : InGameText.L(ru, "Выбор выключен", "Selection disabled");
        }
        string classLabel = (ru ? ClassInfo(row)?.NameRu : ClassInfo(row)?.NameEn) ?? "Wildwood";
        if (!c.ForestTrials || !c.EnableCharms)
            return InGameText.L(ru, $"{classLabel} · 8 очков сразу · испытания выключены", $"{classLabel} · 8 points · trials off");
        if (p.Character.Id is not Guid id)
            return InGameText.L(ru, $"{classLabel} · Нет ID персонажа", $"{classLabel} · Missing character ID");
        var progress = journal.Read(id, row);
        if (progress.Stage == 0)
            return InGameText.L(ru, $"{classLabel} · 8 очков сразу · испытания со следующего входа", $"{classLabel} · 8 points · trials start on next entry");
        return InGameText.L(ru,
            $"{classLabel} · 8 очков · Охота {progress.Stage}/4 · {progress.GoalFor(row)}",
            $"{classLabel} · 8 points · Hunt {progress.Stage}/4 · {progress.GoalFor(row)}");
    }

    async Task Dispersed(Player p, int wild, int vivid, int primal)
    {
        var visit = visits.GetOrCreateValue(p.Instance);
        bool first = Interlocked.Exchange(ref visit.Dispersed, 1) == 0;
        var c = state.Current.Affliction;
        if (!c.Active(External)) return;
        int total = wild + vivid + primal;
        if (first && total > 0 && Ready(p) && GameEvents.AllowsLoot(p) && c.EnableCharms)
        {
            await Progress(p, total);
            // Reward unspent wisps without taking any of the map's empowerment budget.
            if (total >= 100 && Ready(p) && Random.Shared.Next(100) < c.ForestCharmChancePct)
                await DropCharm(p, c);
        }
        await FlushDeferredReloadAsync(p);
        foreach (var peer in p.Instance.InGamePlayers())
            if (peer != p) await FlushDeferredReloadAsync(peer);
    }

    async Task Progress(Player p, int wisps = 0, bool king = false)
    {
        var c = state.Current.Affliction;
        byte row = p.Character.DescendancyRow;
        bool selected = DescendancyCatalog.IsWildwood(row) && c.IsClassEnabled(row);
        bool trials = c.ForestTrials && c.EnableCharms;
        if (!selected || !trials || p.Character.Id is not Guid id || !Ready(p)
            || !c.Active(External) || !GameEvents.AllowsLoot(p)) return;
        if (!string.IsNullOrEmpty(p.Character.Name))
            characterIds[p.Character.Name] = id;
        var result = journal.Update(id, row, selected, trials);
        bool started = result.Changed;
        if (king || wisps > 0) result = journal.Update(id, row, selected, trials, AreaLevel(p), wisps, king);
        if (!result.Changed && !started) return;
        if (result.Reward) await DropCharm(p, c);
        await Tell(p, TrialStatus(p, c));
    }

    static async Task DropCharm(Player p, AfflictionConfig c)
    {
        string key = CharmBases[Random.Shared.Next(CharmBases.Length)];
        if (Game.ItemsFor(p).Find(key) is not { Supported: true, Class: CharmClass } type) return;
        var item = ItemCatalog.Create(type) with { ItemLevel = (byte)Math.Clamp(AreaLevel(p), 1, 100) };
        var here = Program.PlayerOf(p).Position;
        var at = p.Layout.Near(here);
        if (!p.Layout.WalkableFor(at.X, at.Y, 0)) at = here;
        var ground = new WorldItemObject(at.X, at.Y, MagicCharm(item, Game.RollsFor(p), Random.Shared, c.CharmTwoModifiers));
        uint id = p.Instance.Ground.Add(ground, p, shared: false);
        await Game.SendGroundItem(p, id, ground, "Affliction: Wildwood charm", justDropped: true);
        await Tell(p, InGameText.L("Дар леса лежит у ваших ног.", "A Wildwood charm lies at your feet."));
    }
}
