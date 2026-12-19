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
    internal string Goal => Stage switch
    {
        0 => "Найдите Охотницу и выберите Primalist. / Find the Huntress and choose Primalist.",
        4 => "Охота завершена. / The hunt is complete.",
        _ => (Stage == 3 ? "Король в тумане или / King in the Mists or " : "") +
            $"огоньки на выходе / wisps at exit {Wisps}/{Target}" +
            (Minimum > 1 ? $" · ур. зоны / area level {Minimum}+" : "")
    };
}

internal sealed class ForestJournal
{
    readonly object gate = new();
    readonly Dictionary<Guid, ForestProgress> records = [];
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    static string PathFor(Guid id) => Path.Combine("data", "mods", "balance-studio-affliction", $"{id:N}.json");

    internal ForestProgress Read(Guid id)
    {
        lock (gate)
        {
            if (records.TryGetValue(id, out var saved)) return saved;
            string path = PathFor(id);
            if (!File.Exists(path)) return new();
            var progress = JsonSerializer.Deserialize<ForestProgress>(File.ReadAllText(path), Json);
            if (progress == null || progress.Stage is < 1 or > 4 || progress.Wisps < 0 || progress.Wisps >= progress.Target)
                throw new InvalidDataException($"Invalid Affliction progress in {path}");
            return records[id] = progress;
        }
    }

    internal (ForestProgress Progress, bool Changed, bool Reward) Update(Guid id, bool selected, bool trials,
        int level = 0, int wisps = 0, bool king = false)
    {
        lock (gate)
        {
            var current = Read(id);
            var next = current.Advance(selected, trials, level, wisps, king);
            if (current == next) return (current, false, false);
            BalanceJsonFile.Write(PathFor(id), next, Json, Console.WriteLine);
            records[id] = next;
            return (next, true, next.Stage > current.Stage && current.Stage > 0);
        }
    }
}

internal sealed partial class AfflictionEngine
{
    internal const string HuntressId = "Metadata/NPC/League/Azmeri/Primalist";
    internal const string ForestEvents = "GameServer.Modules.Wildwood.WildwoodEvents";
    readonly ForestJournal journal = new();
    sealed class ForestVisit
    {
        public (int X, int Y)? Mentor;
        public int Dispersed;
    }
    sealed class Conversation
    {
        public volatile uint Id;
        public bool Spawning;
        public long ConfirmUntil;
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

    async Task<bool> HandleDescendancyChosen(Player player, byte[] bytes)
    {
        if (bytes.Length < InstanceWaypoints.DescendancyChosenLength) return false;
        if (!state.Current.Affliction.Active(External)) return false;
        byte row = PrimalistRow();
        if (bytes[2] != row || !IsInWildwoodForest(player)) return false;
        if (!Ready(player)) return true;

        if (!Game.CanSelectDescendancy(player, row, out string? reason))
        {
            Console.WriteLine($"[affliction] {player.Connection.Remote} 0x003a descendancy row {row} refused: {reason}");
            return true;
        }
        byte beforeRow = player.Character.DescendancyRow;
        try { Game.SelectDescendancy(player, row); }
        catch (Exception ex) when (ex is AscendancyRuleException or PassiveProgressConflictException)
        {
            Console.WriteLine($"[affliction] {player.Connection.Remote} descendancy row {row} refused: {ex.Message}");
            return true;
        }
        player.Character.OfferedDescendancyRow = 0;
        player.Character.OfferedDescendancyArea = 0;
        MarkDeferredTreeReload(player, beforeRow, "balance-studio: Wildwood Primalist chosen");
        await Progress(player);
        await Tell(player, "Восхождение Wildwood Primalist активировано! Продолжайте исследование леса — ветка пассивок и 8 очков появятся автоматически после выхода из леса / перехода в следующую область. / Wildwood Primalist activated! Keep exploring the forest — the passive branch and 8 points will appear automatically after exiting the forest or changing areas.");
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
            await Tell(player, "Обновляю дерево пассивок после выхода из леса... / Refreshing passive tree after exiting the forest...");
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

    static void ChooseRoom(dynamic plan)
    {
        byte[] rooms = plan.Rooms;
        if (rooms.Length == 4 && !rooms.Contains((byte)0))
            rooms[plan.Rng.Next(rooms.Length)] = 0; // AzmeriFeatureRooms: blue Primalist clearing
    }

    async Task Populate(dynamic clearing)
    {
        if (clearing.Handled || clearing.FeatureRoomRow != 0 || clearing.DustColor != 3) return;
        Player player = clearing.Player;
        (int X, int Y) center = clearing.Center;
        var visit = visits.GetOrCreateValue(player.Instance);
        var at = player.Layout.Near(center);
        if (!player.Layout.WalkableFor(at.X, at.Y, 0)) return;
        visit.Mentor = at;
        await SpawnMentor(player, visit);
        clearing.Handled = true;
        foreach (var peer in player.Instance.InGamePlayers())
            if (peer != player) await SpawnMentor(peer, visit);
    }

    async Task SpawnMentor(Player player, ForestVisit visit)
    {
        if (visit.Mentor is not { } at || visit.Dispersed != 0 || player.Closed || player.LeavingArea
            || Game.Npcs.Find(HuntressId) is not { Supported: true, Id: HuntressId } npc) return;
        var talk = conversations.GetOrCreateValue(player);
        lock (talk)
        {
            if (talk.Id != 0 || talk.Spawning) return;
            talk.Spawning = true;
        }
        try { talk.Id = await Game.SpawnNpc(player, npc, at.X, at.Y, 0f); }
        finally { lock (talk) talk.Spawning = false; }
    }

    async Task Entered(Player player)
    {
        if (state.Current.Affliction.Huntress && player.Instance != null && visits.TryGetValue(player.Instance, out var visit))
            await SpawnMentor(player, visit);
        if (player.Character.DescendancyRow == 3) await Progress(player);
    }

    async Task<bool> Talk(Player player, uint id, SpawnedNpc npc)
    {
        if (npc.Npc.Id != HuntressId || !conversations.TryGetValue(player, out var talk) || talk.Id != id) return false;
        if (!Ready(player) || state.Current.Affliction is not { Enabled: true, Huntress: true } || External) return true;
        player.TalkingTo = 0;
        player.InNpcTalk = false;
        byte row = PrimalistRow();
        if (player.Character.DescendancyRow != row) await OfferWildwood(player, fromCommand: false);
        else if (player.Character.DescendancyNodes.Count != 0)
            await Tell(player, "Для выхода снимите чармы и верните очки. / To leave, remove charms and refund passives.");
        else if (Environment.TickCount64 < talk.ConfirmUntil)
        {
            talk.ConfirmUntil = 0;
            await LeaveWildwood(player, fromCommand: false);
        }
        else
        {
            talk.ConfirmUntil = Environment.TickCount64 + 10000;
            await Tell(player, "Чтобы покинуть Primalist, поговорите со мной ещё раз за 10 с. / Talk again within 10s to leave Primalist.");
        }
        return true;
    }

    static bool Ready(Player p) => !p.Closed && !p.LeavingArea && p.PlayerLife > 0 && !Game.HardcoreProgressBlocked(p);
    static Task Tell(Player p, string text) =>
        Program.GameLogicOrNull is null ? Task.CompletedTask : Program.PlayerOf(p).Tell("[Affliction] " + text);
    static int AreaLevel(Player p) => Game.MapRunOf(p) is { Area.Level: > 0 } run
        ? run.Area.Level : ServerLevels.AreaLevel(p.Layout.Id);

    string TrialStatus(Player p, AfflictionConfig c)
    {
        if (p.Character.DescendancyRow != 3) return c.Huntress ? new ForestProgress().Goal
            : c.WildwoodCommand ? "/wildwood" : "Выбор выключен / Selection disabled";
        if (!c.ForestTrials || !c.EnableCharms) return "8 очков сразу · испытания выключены / 8 points · trials off";
        if (p.Character.Id is not Guid id) return "Нет ID персонажа / Missing character ID";
        var progress = journal.Read(id);
        if (progress.Stage == 0) return "8 очков сразу · испытания со следующего входа / 8 points · trials start on next entry";
        return $"8 очков / points · Охота / Hunt {progress.Stage}/4 · {progress.Goal}";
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
        bool selected = p.Character.DescendancyRow == 3;
        bool trials = c.ForestTrials && c.EnableCharms;
        if (!selected || !trials || p.Character.Id is not Guid id || !Ready(p)
            || !c.Active(External) || !GameEvents.AllowsLoot(p)) return;
        var result = journal.Update(id, selected, trials);
        bool started = result.Changed;
        if (king || wisps > 0) result = journal.Update(id, selected, trials, AreaLevel(p), wisps, king);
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
        await Tell(p, "Дар леса лежит у ваших ног. / A Wildwood charm lies at your feet.");
    }
}
