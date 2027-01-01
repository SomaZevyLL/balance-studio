using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using static BalanceStudio.InGameText;

namespace BalanceStudio;

internal sealed class SentinelEngine : IDisposable
{
    internal const string StatsKey = "bs.sentinel";
    readonly BalanceStudioState state;
    readonly string owner;
    readonly object gate = new();
    readonly Dictionary<GameArea, Group> groups = new();
    readonly List<IDisposable> active = [];
    IDisposable? command;
    bool disposed;

    sealed class Mark(SpawnedMonster monster, long version)
    {
        public readonly SpawnedMonster Monster = monster;
        public double? KilledAt;
        public bool Drops, Experience;
        public void Release() => Monster.RemoveTemporaryStatsIfVersion(StatsKey, version);
    }

    sealed record Group(Player Owner, SentinelConfig Config, double Until, Dictionary<uint, Mark> Marks);
    internal SentinelEngine(BalanceStudioState state, string owner)
    {
        this.state = state;
        this.owner = owner;
        state.SentinelChanged += Sync;
        Sync();
    }

    void Sync()
    {
        lock (gate)
        {
            if (disposed) return;
            Clear();
            if (state.Current.EffectiveSentinel.Enabled)
                command ??= GameEvents.Command(owner, "bs_sentinel", "/bs_sentinel", Run);
            else { command?.Dispose(); command = null; }
        }
    }

    internal static bool Empowerable(SpawnedMonster monster)
    {
        if (!monster.Hostile || monster.Dead || monster.Life == 0 || monster.NoRewards || monster.Invulnerable
            || monster.WorldHidden || monster.NonTargetable || monster.MeleeUntargetable || monster.ProjectileUntargetable
            || monster.Asleep || monster.Scripted || monster.OwnerId != null || monster.SummonerId != null
            || monster.BossBarShown || monster.Rarity is not (MonsterRarity.Normal or MonsterRarity.Magic or MonsterRarity.Rare)
            || monster.Variety is not { BossHealthBar: false } v || string.IsNullOrWhiteSpace(v.Id)
            || monster.TemporaryStats.ContainsKey(StatsKey)) return false;
        return !v.Id.Contains("Boss", StringComparison.OrdinalIgnoreCase) && !v.Id.Contains("Quest", StringComparison.OrdinalIgnoreCase)
            && !v.Id.Contains("Story", StringComparison.OrdinalIgnoreCase) && !BossMods.IsActBoss(v) && !BossMods.IsQuestBoss(v)
            && !BossMods.Has(v, BossMods.PinnacleAtlasBoss) && !BossKits.IsAtlasGuardianOrConqueror(v)
            && !Game.MonsterGivesNoRewards(monster);
    }

    static bool Eligible(Player player, SpawnedMonster monster)
    {
        if (!Empowerable(monster) || !monster.CanFight(player) || AtlasKeystoneMechanics.IsMapBoss(player, monster)) return false;
        string id = monster.Variety!.Id;
        return Game.QuestFlagsOnKill(player, id).Count == 0 && Game.QuestDropsOnKill(player, id).Count == 0
            && Game.QuestsOf(player).LevelAfterKill(player.Layout.Id, id) is not > 0;
    }

    Task Run(Player player, string[] args)
    {
        if (!Game.CurrentGameWork || !player.Connection.PlayerSent || player.RageRetired
            || !AutoFlaskEngine.InCombatArea(player)) return Task.CompletedTask;
        if (args.Length != 0) return Program.PlayerOf(player).Tell("/bs_sentinel");
        if (SentinelConfig.External) return Program.PlayerOf(player).Tell(L("Загружен внешний sentinel.", "External sentinel is loaded."));
        int count = Empower(player);
        return Program.PlayerOf(player).Tell(count switch
        {
            < 0 => L("В области уже есть усиленная группа.", "An empowered group is already active in this area."),
            0 => L("В радиусе нет подходящих монстров.", "No eligible monsters in range."),
            _ => L($"Усилено монстров · {count}", $"Monsters empowered · {count}")
        });
    }

    internal int Empower(Player player)
    {
        var cfg = state.Current.EffectiveSentinel;
        if (!cfg.Enabled || SentinelConfig.External) return 0;
        var area = player.Area;
        double now = area.Time;
        var at = player.Walk.Position(now);
        lock (gate)
        {
            if (disposed || !ReferenceEquals(state.Current.EffectiveSentinel, cfg)) return 0;
            if (groups.ContainsKey(area)) return -1;
            var candidates = new List<(double Distance, uint Id, SpawnedMonster Monster)>();
            foreach (var (id, monster) in area.MonstersNear(at, cfg.Radius, now))
            {
                if (id == 0 || id != monster.ObjectId) continue;
                var pos = monster.Walk.Position(now);
                double x = (double)pos.X - at.X, y = (double)pos.Y - at.Y, d = x * x + y * y;
                if (d <= cfg.Radius * cfg.Radius && Eligible(player, monster)) candidates.Add((d, id, monster));
            }
            if (candidates.Count == 0) return 0;
            candidates.Sort(static (a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Id.CompareTo(b.Id));
            var stats = new Dictionary<uint, int>();
            if (cfg.DamagePct > 0) stats.Add(Stat.DamagePlusPct, cfg.DamagePct);
            if (cfg.SpeedPct > 0) stats.Add(Stat.AttackAndCastSpeedPlusPct, cfg.SpeedPct);
            var snapshot = SpawnedMonster.SnapshotTemporaryStats(stats);
            var group = new Group(player, cfg, now + cfg.Seconds, []);
            groups.Add(area, group);
            try
            {
                foreach (var (_, id, monster) in candidates.Take(cfg.Targets))
                    group.Marks.Add(id, new(monster, monster.SetTemporaryStatsVersioned(StatsKey, snapshot)));
                if (active.Count == 0)
                {
                    active.Add(GameEvents.PlayerLeaving.Add(owner, (p, _) => Leave(p)));
                    active.Add(GameEvents.Drops.Add(owner, OnDrops));
                    active.Add(GameEvents.Experience.Add(owner, OnExperience));
                    active.Add(GameEvents.Kill.Add(owner, OnKill));
                    active.Add(GameEvents.AreaTick.Add(owner, GameEvents.Always(Tick)));
                }
                return group.Marks.Count;
            }
            catch { Remove(area); throw; }
        }
    }

    Mark? Find(GameArea area, uint id, out Group? group)
    {
        if (!groups.TryGetValue(area, out group) || disposed || SentinelConfig.External
            || !group.Marks.TryGetValue(id, out var mark) || (mark.KilledAt == null && area.Time >= group.Until)
            || area.Monsters.TryGetValue(id, out var current) && !ReferenceEquals(current, mark.Monster)) return null;
        return mark;
    }

    internal void OnDrops(DropRoll roll)
    {
        lock (gate)
        {
            if (Find(roll.Player.Area, roll.Monster.ObjectId, out var group) is not { Drops: false } mark) return;
            mark.Drops = true;
            roll.Quantity *= group!.Config.Quantity;
        }
    }

    internal void OnExperience(ExperienceGain gain)
    {
        lock (gate)
        {
            if (Find(gain.Player.Area, gain.Monster.ObjectId, out var group) is not { } mark) return;
            // The core computes character and gem XP separately, also for nearby party members.
            mark.Experience = true;
            gain.Experience = (uint)Math.Min(uint.MaxValue, Math.Floor(gain.Experience * group!.Config.Experience));
        }
    }

    internal void OnKill(KillContext kill)
    {
        var area = kill.Player.Area;
        lock (gate)
        {
            if (Find(area, kill.Monster.ObjectId, out _) is not { KilledAt: null } mark
                || !ReferenceEquals(mark.Monster, kill.Monster)) return;
            // ff78341afe calls Kill before XP and DropLoot. Release the stat layer now,
            // retire the payout record on the next frame after both streams, or when a stream was skipped.
            mark.KilledAt = area.Time;
            mark.Release();
        }
    }

    Task Tick(Player player, double seconds)
    {
        Sweep(player.Area, player.Area.Time);
        return Task.CompletedTask;
    }

    internal void Sweep(GameArea area, double now)
    {
        lock (gate)
        {
            if (!groups.TryGetValue(area, out var group)) return;
            if (SentinelConfig.External || group.Owner.Closed || group.Owner.LeavingArea || !ReferenceEquals(group.Owner.Area, area))
            {
                Remove(area);
                return;
            }
            foreach (var (id, mark) in group.Marks)
            {
                if (mark.KilledAt is double death)
                {
                    if (now < death + 2 && !(mark.Experience && mark.Drops)) continue;
                }
                else if (now < group.Until && ReferenceEquals(area.Monsters.GetValueOrDefault(id), mark.Monster)) continue;
                mark.Release();
                group.Marks.Remove(id);
            }
            if (group.Marks.Count == 0) Remove(area);
        }
    }

    internal Task Leave(Player player)
    {
        lock (gate)
            foreach (var (area, group) in groups)
                if (ReferenceEquals(group.Owner, player)) Remove(area);
        return Task.CompletedTask;
    }

    void Remove(GameArea area)
    {
        if (!groups.Remove(area, out var group)) return;
        foreach (var mark in group.Marks.Values) mark.Release();
        if (groups.Count != 0) return;
        foreach (var handle in active) handle.Dispose();
        active.Clear();
    }

    void Clear()
    {
        foreach (var area in groups.Keys) Remove(area);
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            state.SentinelChanged -= Sync;
            command?.Dispose();
            command = null;
            Clear();
        }
    }
}
