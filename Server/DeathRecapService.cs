using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace BalanceStudio;

public enum DamageSampleKind : byte
{
    Hit = 0,
    Dot = 1,
    Self = 2,
}

public sealed record DeathDamageBreakdown(
    int Physical,
    int Fire,
    int Cold,
    int Lightning,
    int Chaos,
    int Total,
    double PhysicalPct,
    double FirePct,
    double ColdPct,
    double LightningPct,
    double ChaosPct);

public sealed record DeathKillerInfo(
    string SourceKind,
    string Name,
    string Rarity,
    int Level,
    string SkillName,
    string AttackStyle,
    bool Crit,
    bool Blocked,
    int Damage,
    IReadOnlyList<string> Mods);

public sealed record DeathTimelineEvent(
    double OffsetSeconds,
    string Kind,
    string Source,
    string SkillName,
    string AttackStyle,
    int Damage,
    int Physical,
    int Fire,
    int Cold,
    int Lightning,
    int Chaos,
    bool Crit,
    bool Blocked,
    int Ticks,
    uint LifeAfter,
    uint EsAfter,
    uint WardAfter);

public sealed record DeathDefencesSnapshot(
    uint MaxLife,
    uint MaxEs,
    uint MaxWard,
    int Armour,
    int Evasion,
    int FireRes,
    int ColdRes,
    int LightningRes,
    int ChaosRes,
    int FireMaxRes,
    int ColdMaxRes,
    int LightningMaxRes,
    int ChaosMaxRes,
    int SpellSuppression,
    int AttackBlock,
    int SpellBlock);

public sealed record DeathRecapEntry(
    string Id,
    string TimestampUtc,
    string Account,
    string Character,
    string ClassName,
    int CharacterLevel,
    string League,
    bool Hardcore,
    string AreaName,
    int AreaLevel,
    double WindowSeconds,
    int TotalDamageTaken,
    DeathKillerInfo KillingBlow,
    DeathDamageBreakdown Breakdown,
    IReadOnlyList<string> ActiveDebuffs,
    DeathDefencesSnapshot Defences,
    IReadOnlyList<DeathTimelineEvent> Timeline,
    bool ShadowBanned = false);

public sealed record PublicDeathRecapEntry(
    string Id,
    string TimestampUtc,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Account,
    string Character,
    string ClassName,
    int CharacterLevel,
    string League,
    bool Hardcore,
    string AreaName,
    int AreaLevel,
    double WindowSeconds,
    int TotalDamageTaken,
    DeathKillerInfo KillingBlow,
    DeathDamageBreakdown Breakdown,
    IReadOnlyList<string> ActiveDebuffs,
    DeathDefencesSnapshot Defences,
    IReadOnlyList<DeathTimelineEvent> Timeline);

public sealed record DeathRecapQueryResult<T>(
    long Version,
    bool Changed,
    IReadOnlyList<T> Entries,
    int TotalCount,
    IReadOnlyList<string> Leagues);

public sealed record DeathRecapStats(
    int TotalEntries,
    long Version,
    int HardcoreDeaths,
    Dictionary<string, int> ByLeague);

/// <summary>
/// Tracks recent incoming hits and DoT ticks per player in a fixed zero-allocation ring buffer,
/// snapshots active buffs/ailments/defences at lethal life before ClearDeathDebuffs runs,
/// resolves strings strictly on the cold PlayerDeath path, and persists a versioned log for
/// both admin (7075) and guest portal (7076).
/// </summary>
public sealed class DeathRecapService : IDisposable
{
    public static readonly string DeathRecapFilePath = Path.Combine("data", "mods", "balance-studio-death-recap.json");

    public const string SelfDamageSourceLabel = "Self-damage / Reflect / Mechanics";
    public const double DotBucketSeconds = 0.25;

    internal const byte FlagSpell = 1 << 0;
    internal const byte FlagRanged = 1 << 1;
    internal const byte FlagSecondary = 1 << 2;

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    internal struct DamageSample
    {
        public double Timestamp;
        public long DotBucket;
        public DamageSampleKind Kind;
        public DamageType DotType;
        public int InPhys;
        public int InFire;
        public int InCold;
        public int InLightning;
        public int InChaos;
        public int TakenPhys;
        public int TakenFire;
        public int TakenCold;
        public int TakenLightning;
        public int TakenChaos;
        public int TotalDamage;
        public bool Blocked;
        public bool Crit;
        public ushort SkillId;
        public int Effect;
        public byte AttackFlags;
        public uint AttackerId;
        public byte AttackerRarity;
        public byte AttackerLevel;
        public SpawnedMonster? Attacker;
        public uint LifeAfter;
        public uint EsAfter;
        public uint WardAfter;
        public int DotTicks;
    }

    internal struct DefenceStruct
    {
        public uint MaxLife;
        public uint MaxEs;
        public uint MaxWard;
        public int Armour;
        public int Evasion;
        public int FireRes;
        public int ColdRes;
        public int LightningRes;
        public int ChaosRes;
        public int FireMaxRes;
        public int ColdMaxRes;
        public int LightningMaxRes;
        public int ChaosMaxRes;
        public int SpellSuppression;
        public int AttackBlock;
        public int SpellBlock;
        public int Level;
    }

    internal sealed class PlayerDamageRing
    {
        public const int Capacity = 64;
        public const int MaxCapturedBuffs = 32;
        public const int BuffBitWords = 256; // Covers BuffDefinitions rows 0..16383 with zero allocations.

        public readonly Lock Gate = new();
        public readonly DamageSample[] Samples = new DamageSample[Capacity];
        public readonly ulong[] BuffBits = new ulong[BuffBitWords];
        public readonly int[] CapturedBuffRows = new int[MaxCapturedBuffs];
        public readonly int[] LastAliveBuffRows = new int[MaxCapturedBuffs];

        public int Head;
        public int Count;

        // Pending attack metadata slot captured on HitReceived and consumed by MonsterHitTaken.
        public bool HasLastAttack;
        public uint LastAttackMonsterId;
        public SpawnedMonster? LastAttackMonster;
        public ushort LastAttackSkillId;
        public int LastAttackEffect;
        public byte LastAttackFlags;

        // Rolling last-alive buff snapshot (captures buffs before PlayerLife=0 -> RetireOwnedCombat -> ClearAll).
        public AreaBuffs.RowChanges? BuffObserver;
        public GameArea? BuffObserverArea;
        public long LastAliveBuffVersion = -1;
        public double LastAliveBuffAt = double.NegativeInfinity;
        public int LastAliveBuffCount;

        // Pre-ClearDeathDebuffs snapshot captured when life reaches 0 on hot path.
        public bool HasLethalSnapshot;
        public double LethalSnapshotAt;
        public int CapturedBuffCount;
        public bool CapturedIgnite;
        public int CapturedChill;
        public bool CapturedFreeze;
        public int CapturedShock;
        public bool CapturedBleeding;
        public int CapturedPoisonStacks;
        public DefenceStruct LethalDefences;

        public void Reset()
        {
            lock (Gate)
            {
                for (int i = 0; i < Capacity; i++)
                    Samples[i] = default;
                Head = 0;
                Count = 0;
                HasLastAttack = false;
                LastAttackMonsterId = 0;
                LastAttackMonster = null;
                LastAttackSkillId = 0;
                LastAttackEffect = -1;
                LastAttackFlags = 0;
                BuffObserver = null;
                BuffObserverArea = null;
                LastAliveBuffVersion = -1;
                LastAliveBuffAt = double.NegativeInfinity;
                LastAliveBuffCount = 0;
                HasLethalSnapshot = false;
                LethalSnapshotAt = double.NegativeInfinity;
                CapturedBuffCount = 0;
                CapturedIgnite = false;
                CapturedChill = 0;
                CapturedFreeze = false;
                CapturedShock = 0;
                CapturedBleeding = false;
                CapturedPoisonStacks = 0;
                LethalDefences = default;
            }
        }
    }

    sealed record PersistedDeathRecap(int SchemaVersion, long Version, List<DeathRecapEntry>? Entries);

    sealed class ChatDeliveryGuard
    {
        public readonly Lock Gate = new();
        public int LastDeathCount;
        public long LastDeathCountAtMs;
        public long WindowStartMs;
        public int WindowSentCount;
    }

    public const int MaxChatSummaryLength = 160;
    const long DuplicateDeathGuardWindowMs = 500;
    const long ChatBurstWindowMs = 1000;
    const int ChatBurstMaxMessages = 10;

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly string _historyFilePath;

    readonly Lock _gate = new();
    readonly Lock _saveLock = new();
    readonly Lock _cacheLock = new();
    readonly LinkedList<DeathRecapEntry> _entries = new();
    readonly ConditionalWeakTable<Player, PlayerDamageRing> _rings = new();
    readonly ConditionalWeakTable<Player, ChatDeliveryGuard> _chatGuards = new();
    readonly Timer _flushTimer;

    volatile DeathRecapConfig _config;
    Dictionary<string, string>? _worldAreaNames;
    Dictionary<int, string>? _grantedEffectNames;
    Dictionary<int, string>? _characterClassNames;

    IDisposable? _hitReceivedSub;
    IDisposable? _monsterHitSub;
    IDisposable? _dotSub;
    IDisposable? _deathSub;
    IDisposable? _areaTickSub;
    IDisposable? _enteredSub;
    IDisposable? _leavingSub;

    long _version = 1;
    long _sequence;
    volatile bool _dirty;
    bool _registered;
    int _disposed;

    /// <summary>
    /// Optional predicate indicating whether an account is currently shadow-banned.
    /// Shadow-banned deaths remain visible to admins (tagged shadowBanned=true) and are
    /// dynamically omitted from public portal responses (including historical deaths).
    /// </summary>
    public Func<string, bool>? IsAccountShadowBanned { get; set; }

    /// <summary>
    /// Optional internal test hook overriding <see cref="IPlayer.Tell"/> delivery for private chat summaries.
    /// Production always uses <c>context.ModPlayer.Tell(text)</c> strictly to the dying player.
    /// </summary>
    internal Func<PlayerDiedContext, string, Task>? ChatTellOverride { get; set; }

    public DeathRecapService(
        BalanceStudioState state,
        Action<string> log,
        string? historyFilePath = null)
    {
        _state = state;
        _log = log;
        _historyFilePath = string.IsNullOrWhiteSpace(historyFilePath) ? DeathRecapFilePath : historyFilePath;
        _config = state.Current.EffectiveDeathRecap;
        _flushTimer = new Timer(_ => FlushIfDirty(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        LoadHistoryFromDisk();
        _state.DeathRecapChanged += SyncFromState;
    }

    public long Version => Interlocked.Read(ref _version);

    public string HistoryFilePath => _historyFilePath;

    public void Register(string ownerId)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _disposed) != 0 || _registered) return;
            string id = string.IsNullOrWhiteSpace(ownerId) ? "balance-studio-death-recap" : ownerId;
            _registered = true;
            _hitReceivedSub = GameEvents.HitReceived.Add(id, OnHitReceived);
            _monsterHitSub = GameEvents.MonsterHitTaken.Add(id, OnMonsterHitTaken);
            _dotSub = GameEvents.PlayerDamageOverTime.Add(id, OnPlayerDamageOverTime);
            _deathSub = GameEvents.PlayerDeath.Add(id, OnPlayerDeath);
            _areaTickSub = GameEvents.AreaTick.Add(id, GameEvents.Always(OnAreaTick));
            _enteredSub = GameEvents.PlayerEntered.Add(id, OnPlayerEntered);
            _leavingSub = GameEvents.PlayerLeaving.Add(id, OnPlayerLeaving);
        }
        SyncFromState();
    }

    public void SyncFromState()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.EffectiveDeathRecap;
        bool trimmed = false;
        lock (_gate)
        {
            _config = cfg;
            Interlocked.Increment(ref _version);
            int limit = cfg.MaxHistoryEntries;
            while (_entries.Count > limit)
            {
                _entries.RemoveLast();
                trimmed = true;
            }
            if (trimmed)
            {
                _dirty = true;
            }
        }
        if (trimmed)
            ScheduleFlush();
    }

    public DeathRecapConfig ApplyConfig(DeathRecapConfig? config) => _state.SetDeathRecapConfig(config);

    public void ResetConfig() => _state.ResetDeathRecapConfig();

    public void BumpVersion() => Interlocked.Increment(ref _version);

    PlayerDamageRing GetOrCreateRing(Player player)
    {
        if (_rings.TryGetValue(player, out var existing))
            return existing;
        return _rings.GetValue(player, static _ => new PlayerDamageRing());
    }

    internal PlayerDamageRing? TryGetRing(Player player) =>
        _rings.TryGetValue(player, out var ring) ? ring : null;

    /// <summary>
    /// Hot path: GameEvents.HitReceived. Zero allocations when disabled, and zero allocations
    /// per hit once PlayerDamageRing exists.
    /// </summary>
    internal void OnHitReceived(Player player, SpawnedMonster monster, MonsterAttack attack, bool blocked)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_config.Enabled) return;
        if (player is null || monster is null || attack is null) return;

        var ring = GetOrCreateRing(player);
        byte flags = 0;
        if (attack.Spell) flags |= FlagSpell;
        if (attack.Ranged) flags |= FlagRanged;
        if (attack.Secondary) flags |= FlagSecondary;

        lock (ring.Gate)
        {
            ring.HasLastAttack = true;
            ring.LastAttackMonsterId = monster.ObjectId;
            ring.LastAttackMonster = monster;
            ring.LastAttackSkillId = attack.SkillId;
            ring.LastAttackEffect = attack.Effect ?? -1;
            ring.LastAttackFlags = flags;
        }
    }

    /// <summary>
    /// Hot path: GameEvents.MonsterHitTaken. Links with HitReceived slot, detects crits via
    /// player.LastCritTakenAt == hit.Now, writes value-type DamageSample into DamageSample[64],
    /// and captures active Area.Buffs + ailments + defences immediately if PlayerLife == 0.
    /// </summary>
    internal void OnMonsterHitTaken(MonsterHitTaken hit)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_config.Enabled) return;
        if (hit is null || hit.Player is null) return;

        var player = hit.Player;
        var ring = GetOrCreateRing(player);

        double now = double.IsFinite(hit.Now) ? hit.Now : SafeAreaTime(player);
        bool crit = double.IsFinite(hit.Now) && player.LastCritTakenAt == hit.Now;

        int inPhys = PacketInt(hit.Incoming, DamageType.Physical);
        int inFire = PacketInt(hit.Incoming, DamageType.Fire);
        int inCold = PacketInt(hit.Incoming, DamageType.Cold);
        int inLight = PacketInt(hit.Incoming, DamageType.Lightning);
        int inChaos = PacketInt(hit.Incoming, DamageType.Chaos);

        int tkPhys = PacketInt(hit.Taken, DamageType.Physical);
        int tkFire = PacketInt(hit.Taken, DamageType.Fire);
        int tkCold = PacketInt(hit.Taken, DamageType.Cold);
        int tkLight = PacketInt(hit.Taken, DamageType.Lightning);
        int tkChaos = PacketInt(hit.Taken, DamageType.Chaos);

        int totalDamage = hit.Damage;
        if (totalDamage <= 0 && !hit.Blocked)
            totalDamage = tkPhys + tkFire + tkCold + tkLight + tkChaos;

        uint lifeAfter = player.PlayerLife;
        uint esAfter = player.EnergyShield.Current;
        uint wardAfter = player.Ward.Current;

        var attacker = hit.Attacker;
        uint attackerId = hit.AttackerId != 0 ? hit.AttackerId : (attacker?.ObjectId ?? 0);

        lock (ring.Gate)
        {
            ushort skillId = 0;
            int effect = -1;
            byte flags = 0;
            if (ring.HasLastAttack && (ring.LastAttackMonsterId == attackerId
                || (attacker is not null && ReferenceEquals(ring.LastAttackMonster, attacker))))
            {
                skillId = ring.LastAttackSkillId;
                effect = ring.LastAttackEffect;
                flags = ring.LastAttackFlags;
                ring.HasLastAttack = false;
                ring.LastAttackMonster = null;
            }
            else if (attacker?.Attack is { } fallbackAtk)
            {
                skillId = fallbackAtk.SkillId;
                effect = fallbackAtk.Effect ?? -1;
                if (fallbackAtk.Spell) flags |= FlagSpell;
                if (fallbackAtk.Ranged) flags |= FlagRanged;
                if (fallbackAtk.Secondary) flags |= FlagSecondary;
            }

            ref var slot = ref ring.Samples[ring.Head];
            slot = new DamageSample
            {
                Timestamp = now,
                DotBucket = 0,
                Kind = DamageSampleKind.Hit,
                DotType = DamageType.Physical,
                InPhys = inPhys,
                InFire = inFire,
                InCold = inCold,
                InLightning = inLight,
                InChaos = inChaos,
                TakenPhys = tkPhys,
                TakenFire = tkFire,
                TakenCold = tkCold,
                TakenLightning = tkLight,
                TakenChaos = tkChaos,
                TotalDamage = Math.Max(0, totalDamage),
                Blocked = hit.Blocked,
                Crit = crit,
                SkillId = skillId,
                Effect = effect,
                AttackFlags = flags,
                AttackerId = attackerId,
                AttackerRarity = attacker is not null ? (byte)attacker.Rarity : (byte)0,
                AttackerLevel = attacker?.Level ?? (byte)0,
                Attacker = attacker,
                LifeAfter = lifeAfter,
                EsAfter = esAfter,
                WardAfter = wardAfter,
                DotTicks = 1,
            };

            ring.Head = (ring.Head + 1) % PlayerDamageRing.Capacity;
            if (ring.Count < PlayerDamageRing.Capacity)
                ring.Count++;

            if (lifeAfter == 0)
                CaptureLethalSnapshotLocked(player, ring, now);
            else
                RefreshAliveBuffsLocked(player, ring, now);
        }
    }

    /// <summary>
    /// Hot path: GameEvents.PlayerDamageOverTime. Coalesces rapid DoT ticks of the same DamageType
    /// into 250ms buckets so sustained Ignite/Bleed/Poison ticks never evict lethal hit bursts
    /// from the 64-slot ring buffer. Captures pre-ClearDeathDebuffs snapshot on lethal ticks.
    /// </summary>
    internal void OnPlayerDamageOverTime(Player player, DamageType type, int amount, double now)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_config.Enabled) return;
        if (player is null || amount <= 0) return;

        var ring = GetOrCreateRing(player);
        double ts = double.IsFinite(now) ? now : SafeAreaTime(player);
        long bucket = (long)Math.Floor(ts / DotBucketSeconds);
        uint lifeAfter = player.PlayerLife;
        uint esAfter = player.EnergyShield.Current;
        uint wardAfter = player.Ward.Current;

        lock (ring.Gate)
        {
            // Search up to the last 5 samples for an active matching (Dot, type, 250ms bucket) slot
            // so interleaved multi-element DoTs still coalesce cleanly without allocating.
            int scan = Math.Min(ring.Count, 5);
            int matchedIdx = -1;
            for (int offset = 1; offset <= scan; offset++)
            {
                int idx = (ring.Head - offset + PlayerDamageRing.Capacity) % PlayerDamageRing.Capacity;
                ref readonly var existing = ref ring.Samples[idx];
                if (existing.Kind == DamageSampleKind.Dot
                    && existing.DotType == type
                    && existing.DotBucket == bucket)
                {
                    matchedIdx = idx;
                    break;
                }
            }

            if (matchedIdx >= 0)
            {
                ref var slot = ref ring.Samples[matchedIdx];
                if (ts > slot.Timestamp) slot.Timestamp = ts;
                slot.TotalDamage += amount;
                AddTypedDamage(ref slot, type, amount);
                slot.DotTicks++;
                slot.LifeAfter = lifeAfter;
                slot.EsAfter = esAfter;
                slot.WardAfter = wardAfter;
            }
            else
            {
                ref var slot = ref ring.Samples[ring.Head];
                slot = new DamageSample
                {
                    Timestamp = ts,
                    DotBucket = bucket,
                    Kind = DamageSampleKind.Dot,
                    DotType = type,
                    TotalDamage = amount,
                    Effect = -1,
                    LifeAfter = lifeAfter,
                    EsAfter = esAfter,
                    WardAfter = wardAfter,
                    DotTicks = 1,
                };
                AddTypedDamage(ref slot, type, amount);

                ring.Head = (ring.Head + 1) % PlayerDamageRing.Capacity;
                if (ring.Count < PlayerDamageRing.Capacity)
                    ring.Count++;
            }

            // GameEvents.PlayerDamageOverTime can fire immediately before PlayerLife is decremented
            // in IncomingDamage.cs, or with PlayerLife already at 0. Capture the zero-alloc snapshot
            // whenever life is 0 or the tick is large enough to drop current life to 0.
            if (lifeAfter == 0 || (long)amount >= (long)lifeAfter)
                CaptureLethalSnapshotLocked(player, ring, ts);
            else
                RefreshAliveBuffsLocked(player, ring, ts);
        }
    }

    static void AddTypedDamage(ref DamageSample slot, DamageType type, int amount)
    {
        switch (type)
        {
            case DamageType.Physical:
                slot.InPhys += amount;
                slot.TakenPhys += amount;
                break;
            case DamageType.Fire:
                slot.InFire += amount;
                slot.TakenFire += amount;
                break;
            case DamageType.Cold:
                slot.InCold += amount;
                slot.TakenCold += amount;
                break;
            case DamageType.Lightning:
                slot.InLightning += amount;
                slot.TakenLightning += amount;
                break;
            case DamageType.Chaos:
                slot.InChaos += amount;
                slot.TakenChaos += amount;
                break;
        }
    }

    static void RefreshAliveBuffsLocked(Player player, PlayerDamageRing ring, double now)
    {
        var area = player.Area;
        if (area is null) return;

        if (!ReferenceEquals(ring.BuffObserverArea, area) || ring.BuffObserver is null)
        {
            ring.BuffObserverArea = area;
            ring.BuffObserver = area.Buffs.ObserveRows(player.Id);
            ring.LastAliveBuffVersion = -1;
        }

        long ver = ring.BuffObserver.Version;
        if (ver == ring.LastAliveBuffVersion)
        {
            ring.LastAliveBuffAt = now;
            return;
        }

        ring.LastAliveBuffVersion = ver;
        ring.LastAliveBuffAt = now;
        ring.LastAliveBuffCount = CopyBuffRowsZeroAlloc(area, player.Id, ring.BuffBits, ring.LastAliveBuffRows);
    }

    static int CopyBuffRowsZeroAlloc(GameArea area, uint entityId, ulong[] bits, int[] destination)
    {
        Array.Clear(bits);
        area.Buffs.CopyActiveRowBits(entityId, bits);
        int count = 0;
        for (int w = 0; w < bits.Length && count < destination.Length; w++)
        {
            ulong word = bits[w];
            while (word != 0 && count < destination.Length)
            {
                int bit = BitOperations.TrailingZeroCount(word);
                destination[count++] = (w << 6) | bit;
                word &= word - 1;
            }
        }
        return count;
    }

    static void CaptureLethalSnapshotLocked(Player player, PlayerDamageRing ring, double now)
    {
        ring.HasLethalSnapshot = true;
        ring.LethalSnapshotAt = now;
        ring.CapturedBuffCount = 0;

        int count = 0;
        var area = player.Area;
        if (area is not null)
            count = CopyBuffRowsZeroAlloc(area, player.Id, ring.BuffBits, ring.CapturedBuffRows);

        // Merge recent pre-death buffs cached while alive (Player.PlayerLife=0 runs RetireOwnedCombat
        // which calls Area.Buffs.ClearAll before MonsterHitTaken fires).
        if (ring.LastAliveBuffCount > 0 && (now - ring.LastAliveBuffAt) <= 5.0)
        {
            for (int i = 0; i < ring.LastAliveBuffCount && count < ring.CapturedBuffRows.Length; i++)
            {
                int row = ring.LastAliveBuffRows[i];
                bool exists = false;
                for (int j = 0; j < count; j++)
                {
                    if (ring.CapturedBuffRows[j] == row) { exists = true; break; }
                }
                if (!exists)
                    ring.CapturedBuffRows[count++] = row;
            }
        }
        ring.CapturedBuffCount = count;

        var elem = player.ElementalAilments.Snapshot(now);
        ring.CapturedIgnite = elem.Ignite;
        ring.CapturedChill = elem.Chill;
        ring.CapturedFreeze = elem.Freeze;
        ring.CapturedShock = elem.Shock;

        var inc = player.IncomingAilments.Snapshot(now);
        ring.CapturedBleeding = inc.Bleeding;
        ring.CapturedPoisonStacks = inc.Poisons;

        CaptureDefencesStruct(player, ref ring.LethalDefences);
    }

    static void CaptureDefencesStruct(Player player, ref DefenceStruct dst)
    {
        var pools = player.Pools;
        dst.MaxLife = player.PlayerMaxLife;
        dst.MaxEs = player.EnergyShield.Maximum;
        dst.MaxWard = player.Ward.Maximum;
        dst.Armour = pools.Armour;
        dst.Evasion = pools.Evasion;
        dst.FireRes = pools.FireResistance;
        dst.ColdRes = pools.ColdResistance;
        dst.LightningRes = pools.LightningResistance;
        dst.ChaosRes = pools.ChaosResistance;
        dst.FireMaxRes = pools.FireMaxResistance;
        dst.ColdMaxRes = pools.ColdMaxResistance;
        dst.LightningMaxRes = pools.LightningMaxResistance;
        dst.ChaosMaxRes = pools.ChaosMaxResistance;
        dst.SpellSuppression = pools.SpellSuppressionChance;
        dst.AttackBlock = pools.BlockChance;
        dst.SpellBlock = pools.SpellBlockChance;
        dst.Level = pools.Level;
    }

    /// <summary>
    /// Cold path: GameEvents.PlayerDeath. Returns Task.CompletedTask with zero allocations when disabled.
    /// Resolves monster names/mods, skill names, active debuff labels, DoT correlation, damage breakdown,
    /// appends the finalized DeathRecapEntry to the versioned log, and optionally sends a private one-line
    /// chat summary strictly to the dying player (never global chat).
    /// </summary>
    internal Task OnPlayerDeath(PlayerDiedContext context)
    {
        var cfg = _config;
        if (Volatile.Read(ref _disposed) != 0 || !cfg.Enabled)
            return Task.CompletedTask;
        if (context is null || context.Player is null)
            return Task.CompletedTask;

        DeathRecapEntry? entry;
        try
        {
            entry = RecordPlayerDeath(context, cfg);
        }
        catch (Exception ex)
        {
            _log($"[death-recap] record error: {ex.Message}");
            return Task.CompletedTask;
        }

        if (entry is null || !cfg.ChatEnabled || context.Player.Closed)
            return Task.CompletedTask;

        return SendPersonalChatSummaryAsync(context, entry, cfg);
    }

    async Task SendPersonalChatSummaryAsync(PlayerDiedContext context, DeathRecapEntry entry, DeathRecapConfig cfg)
    {
        if (Volatile.Read(ref _disposed) != 0 || context.Player is null || context.Player.Closed)
            return;

        if (!TryAcquireChatDeliverySlot(context.Player, context.DeathCount))
            return;

        string line = FormatPersonalChatSummary(entry, context.ExperienceLost, cfg.ChatLanguage);
        if (string.IsNullOrWhiteSpace(line))
            return;

        try
        {
            var customTell = ChatTellOverride;
            Task sendTask = customTell is not null
                ? customTell(context, line)
                : context.ModPlayer.Tell(line);
            if (sendTask is not null)
                await sendTask.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log($"[death-recap] private chat summary error: {ex.Message}");
        }
    }

    bool TryAcquireChatDeliverySlot(Player player, int deathCount)
    {
        var guard = _chatGuards.GetOrCreateValue(player);
        long now = Environment.TickCount64;
        lock (guard.Gate)
        {
            if (deathCount > 0 && guard.LastDeathCount == deathCount
                && now >= guard.LastDeathCountAtMs
                && (now - guard.LastDeathCountAtMs) < DuplicateDeathGuardWindowMs)
            {
                return false;
            }
            if (guard.WindowStartMs == 0 || now < guard.WindowStartMs || (now - guard.WindowStartMs) >= ChatBurstWindowMs)
            {
                guard.WindowStartMs = now;
                guard.WindowSentCount = 0;
            }
            if (guard.WindowSentCount >= ChatBurstMaxMessages)
                return false;

            guard.LastDeathCount = deathCount;
            guard.LastDeathCountAtMs = now;
            guard.WindowSentCount++;
            return true;
        }
    }

    public static string FormatPersonalChatSummary(DeathRecapEntry? entry, uint experienceLost, string? chatLanguage)
    {
        if (entry is null) return "";
        bool ru = !string.Equals(chatLanguage?.Trim(), "en", StringComparison.OrdinalIgnoreCase);
        int total = Math.Max(0, entry.TotalDamageTaken);
        string source = ResolveChatSourceLabel(entry.KillingBlow, ru);
        string totalText = total.ToString(CultureInfo.InvariantCulture);
        string xpText = experienceLost.ToString(CultureInfo.InvariantCulture);

        string prefix = ru ? "Последний удар — " : "Last hit — ";
        string suffix = ru
            ? $" · Урон за окно {totalText} · Потеря опыта {xpText}"
            : $" · Window damage {totalText} · XP lost {xpText}";

        int maxSourceLen = MaxChatSummaryLength - prefix.Length - suffix.Length;
        if (maxSourceLen <= 0)
        {
            string fallback = prefix + (ru ? "Неизвестно" : "Unknown") + suffix;
            return fallback.Length <= MaxChatSummaryLength ? fallback : fallback[..MaxChatSummaryLength];
        }

        if (source.Length > maxSourceLen)
        {
            source = maxSourceLen > 1
                ? source[..(maxSourceLen - 1)].TrimEnd() + "…"
                : source[..1];
        }

        return prefix + source + suffix;
    }

    static string ResolveChatSourceLabel(DeathKillerInfo? kb, bool ru)
    {
        string fallback = ru ? "Неизвестно" : "Unknown";
        if (kb is null || string.IsNullOrWhiteSpace(kb.Name))
            return fallback;

        string clean = CleanSingleLineText(kb.Name);
        if (clean.Length == 0
            || string.Equals(clean, "Unknown", StringComparison.OrdinalIgnoreCase)
            || string.Equals(clean, "Неизвестно", StringComparison.OrdinalIgnoreCase))
        {
            return fallback;
        }

        if (string.Equals(clean, "Unknown Monster", StringComparison.OrdinalIgnoreCase))
            return ru ? "Неизвестный монстр" : "Unknown monster";

        if (string.Equals(clean, SelfDamageSourceLabel, StringComparison.OrdinalIgnoreCase))
            return ru ? "Самоурон / механики" : "Self-damage / Mechanics";

        if (ru)
        {
            if (string.Equals(clean, "Ignite (Fire DoT)", StringComparison.OrdinalIgnoreCase)) return "Поджог (огонь)";
            if (string.Equals(clean, "Righteous Fire (Fire DoT)", StringComparison.OrdinalIgnoreCase)) return "Праведный огонь";
            if (string.Equals(clean, "Burning Ground (Fire DoT)", StringComparison.OrdinalIgnoreCase)) return "Горящая земля";
            if (string.Equals(clean, "Fire DoT", StringComparison.OrdinalIgnoreCase)) return "Постепенный урон огнём";
            if (string.Equals(clean, "Bleed (Physical DoT)", StringComparison.OrdinalIgnoreCase)) return "Кровотечение";
            if (string.Equals(clean, "Corrupted Blood (Physical DoT)", StringComparison.OrdinalIgnoreCase)) return "Осквернённая кровь";
            if (string.Equals(clean, "Physical DoT", StringComparison.OrdinalIgnoreCase)) return "Постепенный физ. урон";
            if (string.Equals(clean, "Poison (Chaos DoT)", StringComparison.OrdinalIgnoreCase)) return "Яд (хаос)";
            if (clean.StartsWith("Poison (", StringComparison.OrdinalIgnoreCase) && clean.EndsWith("Chaos DoT)", StringComparison.OrdinalIgnoreCase))
                return "Яд (хаос)";
            if (string.Equals(clean, "Chaos Ground (Chaos DoT)", StringComparison.OrdinalIgnoreCase)) return "Земля хаоса";
            if (string.Equals(clean, "Chaos DoT", StringComparison.OrdinalIgnoreCase)) return "Постепенный урон хаосом";
            if (string.Equals(clean, "Cold DoT", StringComparison.OrdinalIgnoreCase)) return "Постепенный урон холодом";
            if (string.Equals(clean, "Lightning DoT", StringComparison.OrdinalIgnoreCase)) return "Постепенный урон молнией";
            if (string.Equals(clean, "Damage over Time", StringComparison.OrdinalIgnoreCase)) return "Постепенный урон";
        }

        return clean;
    }

    static string CleanSingleLineText(string raw)
    {
        var sb = new StringBuilder(Math.Min(raw.Length, MaxChatSummaryLength));
        bool prevSpace = false;
        foreach (char ch in raw.Trim())
        {
            if (char.IsControl(ch) || char.IsWhiteSpace(ch))
            {
                if (!prevSpace && sb.Length > 0)
                {
                    sb.Append(' ');
                    prevSpace = true;
                }
                continue;
            }
            sb.Append(ch);
            prevSpace = false;
        }
        return sb.ToString().Trim();
    }

    internal Task OnAreaTick(Player player, double _)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_config.Enabled || player is null || player.PlayerLife == 0)
            return Task.CompletedTask;
        var ring = GetOrCreateRing(player);
        lock (ring.Gate)
            RefreshAliveBuffsLocked(player, ring, SafeAreaTime(player));
        return Task.CompletedTask;
    }

    internal Task OnPlayerEntered(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_config.Enabled || player is null)
            return Task.CompletedTask;
        if (_rings.TryGetValue(player, out var ring))
            ring.Reset();
        return Task.CompletedTask;
    }

    internal Task OnPlayerLeaving(Player player, string _)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_config.Enabled || player is null)
            return Task.CompletedTask;
        if (_rings.TryGetValue(player, out var ring))
            ring.Reset();
        return Task.CompletedTask;
    }

    DeathRecapEntry? RecordPlayerDeath(PlayerDiedContext context, DeathRecapConfig cfg)
    {
        if (Volatile.Read(ref _disposed) != 0 || !cfg.Enabled || context.Player is null)
            return null;

        var player = context.Player;
        var ring = _rings.TryGetValue(player, out var existingRing) ? existingRing : null;

        List<DamageSample> rawSamples = [];
        bool hasLethalSnap = false;
        double lethalSnapAt = double.NegativeInfinity;
        int[] buffRowsCopy = [];
        bool ignite = false, freeze = false, bleeding = false;
        int chill = 0, shock = 0, poisonStacks = 0;
        DefenceStruct defStruct = default;

        if (ring is not null)
        {
            lock (ring.Gate)
            {
                int count = ring.Count;
                if (count > 0)
                {
                    rawSamples.Capacity = count;
                    int start = (ring.Head - count + PlayerDamageRing.Capacity) % PlayerDamageRing.Capacity;
                    for (int i = 0; i < count; i++)
                    {
                        int idx = (start + i) % PlayerDamageRing.Capacity;
                        rawSamples.Add(ring.Samples[idx]);
                    }
                }

                hasLethalSnap = ring.HasLethalSnapshot;
                lethalSnapAt = ring.LethalSnapshotAt;
                if (hasLethalSnap)
                {
                    if (ring.CapturedBuffCount > 0)
                    {
                        buffRowsCopy = new int[ring.CapturedBuffCount];
                        Array.Copy(ring.CapturedBuffRows, buffRowsCopy, ring.CapturedBuffCount);
                    }
                    ignite = ring.CapturedIgnite;
                    chill = ring.CapturedChill;
                    freeze = ring.CapturedFreeze;
                    shock = ring.CapturedShock;
                    bleeding = ring.CapturedBleeding;
                    poisonStacks = ring.CapturedPoisonStacks;
                    defStruct = ring.LethalDefences;
                }
            }
            ring.Reset();
        }

        double deathTime = ResolveDeathTime(player, rawSamples, hasLethalSnap, lethalSnapAt);

        if (!hasLethalSnap)
        {
            CaptureDefencesStruct(player, ref defStruct);
            var elem = player.ElementalAilments.Snapshot(deathTime);
            ignite = elem.Ignite;
            chill = elem.Chill;
            freeze = elem.Freeze;
            shock = elem.Shock;
            var inc = player.IncomingAilments.Snapshot(deathTime);
            bleeding = inc.Bleeding;
            poisonStacks = inc.Poisons;

            if (player.Area is { } area)
            {
                var set = new HashSet<ushort>();
                area.Buffs.CopyActiveRows(player.Id, set);
                if (set.Count > 0)
                {
                    buffRowsCopy = new int[Math.Min(set.Count, PlayerDamageRing.MaxCapturedBuffs)];
                    int k = 0;
                    foreach (ushort r in set)
                    {
                        if (k >= buffRowsCopy.Length) break;
                        buffRowsCopy[k++] = r;
                    }
                }
            }
        }

        double windowSec = cfg.WindowSeconds;
        double cutoff = deathTime - windowSec;

        List<DamageSample> windowSamples = [];
        for (int i = 0; i < rawSamples.Count; i++)
        {
            if (rawSamples[i].Timestamp >= cutoff - 0.001 && rawSamples[i].Timestamp <= deathTime + 0.5)
                windowSamples.Add(rawSamples[i]);
        }

        var (debuffs, rawBuffIds) = ResolveActiveDebuffs(buffRowsCopy, ignite, chill, freeze, shock, bleeding, poisonStacks);

        long sumPhys = 0, sumFire = 0, sumCold = 0, sumLight = 0, sumChaos = 0;
        long totalDmg = 0;
        var timeline = new List<DeathTimelineEvent>(windowSamples.Count + 1);

        for (int i = 0; i < windowSamples.Count; i++)
        {
            var s = windowSamples[i];
            int p = s.TakenPhys, f = s.TakenFire, c = s.TakenCold, l = s.TakenLightning, ch = s.TakenChaos;
            int typedSum = p + f + c + l + ch;
            if (typedSum == 0)
            {
                int inSum = s.InPhys + s.InFire + s.InCold + s.InLightning + s.InChaos;
                if (inSum > 0)
                {
                    p = s.InPhys;
                    f = s.InFire;
                    c = s.InCold;
                    l = s.InLightning;
                    ch = s.InChaos;
                    typedSum = inSum;
                }
            }

            sumPhys += p;
            sumFire += f;
            sumCold += c;
            sumLight += l;
            sumChaos += ch;
            int eventDmg = s.TotalDamage > 0 ? s.TotalDamage : typedSum;
            totalDmg += eventDmg;

            double offset = Math.Round(Math.Min(0.0, s.Timestamp - deathTime), 2);
            string kindStr = s.Kind switch
            {
                DamageSampleKind.Hit => "hit",
                DamageSampleKind.Dot => "dot",
                _ => "self",
            };

            string source = s.Kind switch
            {
                DamageSampleKind.Hit => ResolveMonsterName(s.Attacker),
                DamageSampleKind.Dot => ResolveDotSourceLabel(s.DotType, ignite, bleeding, poisonStacks, rawBuffIds),
                _ => SelfDamageSourceLabel,
            };

            string skillName = s.Kind == DamageSampleKind.Hit ? ResolveSkillName(s.Effect, s.SkillId, s.AttackFlags) : "";
            string style = s.Kind switch
            {
                DamageSampleKind.Hit => ResolveAttackStyle(s.AttackFlags),
                DamageSampleKind.Dot => "DoT",
                _ => "Self",
            };

            timeline.Add(new DeathTimelineEvent(
                OffsetSeconds: offset,
                Kind: kindStr,
                Source: source,
                SkillName: skillName,
                AttackStyle: style,
                Damage: eventDmg,
                Physical: p,
                Fire: f,
                Cold: c,
                Lightning: l,
                Chaos: ch,
                Crit: s.Crit,
                Blocked: s.Blocked,
                Ticks: Math.Max(1, s.DotTicks),
                LifeAfter: s.LifeAfter,
                EsAfter: s.EsAfter,
                WardAfter: s.WardAfter));
        }

        DeathKillerInfo killingBlow;
        bool hasRecentLethalSample = windowSamples.Count > 0
            && (hasLethalSnap || (deathTime - windowSamples[^1].Timestamp) <= 1.0);

        if (!hasRecentLethalSample)
        {
            killingBlow = new DeathKillerInfo(
                SourceKind: "self",
                Name: SelfDamageSourceLabel,
                Rarity: "",
                Level: 0,
                SkillName: "",
                AttackStyle: "Self",
                Crit: false,
                Blocked: false,
                Damage: 0,
                Mods: []);

            timeline.Add(new DeathTimelineEvent(
                OffsetSeconds: 0.0,
                Kind: "self",
                Source: SelfDamageSourceLabel,
                SkillName: "",
                AttackStyle: "Self",
                Damage: 0,
                Physical: 0,
                Fire: 0,
                Cold: 0,
                Lightning: 0,
                Chaos: 0,
                Crit: false,
                Blocked: false,
                Ticks: 1,
                LifeAfter: 0,
                EsAfter: 0,
                WardAfter: 0));
        }
        else
        {
            var last = windowSamples[^1];
            var lastEvt = timeline[^1];
            if (last.Kind == DamageSampleKind.Hit)
            {
                killingBlow = new DeathKillerInfo(
                    SourceKind: "monster",
                    Name: lastEvt.Source,
                    Rarity: ResolveRarityName(last.AttackerRarity),
                    Level: last.AttackerLevel,
                    SkillName: lastEvt.SkillName,
                    AttackStyle: lastEvt.AttackStyle,
                    Crit: last.Crit,
                    Blocked: last.Blocked,
                    Damage: lastEvt.Damage,
                    Mods: ResolveMonsterMods(last.Attacker));
            }
            else
            {
                killingBlow = new DeathKillerInfo(
                    SourceKind: "dot",
                    Name: lastEvt.Source,
                    Rarity: "",
                    Level: 0,
                    SkillName: "",
                    AttackStyle: "DoT",
                    Crit: false,
                    Blocked: false,
                    Damage: lastEvt.Damage,
                    Mods: []);
            }
        }

        long breakdownTotal = sumPhys + sumFire + sumCold + sumLight + sumChaos;
        double Pct(long part) => breakdownTotal > 0 ? Math.Round(part * 100.0 / breakdownTotal, 1) : 0.0;

        var breakdown = new DeathDamageBreakdown(
            Physical: (int)Math.Min(int.MaxValue, sumPhys),
            Fire: (int)Math.Min(int.MaxValue, sumFire),
            Cold: (int)Math.Min(int.MaxValue, sumCold),
            Lightning: (int)Math.Min(int.MaxValue, sumLight),
            Chaos: (int)Math.Min(int.MaxValue, sumChaos),
            Total: (int)Math.Min(int.MaxValue, breakdownTotal > 0 ? breakdownTotal : totalDmg),
            PhysicalPct: Pct(sumPhys),
            FirePct: Pct(sumFire),
            ColdPct: Pct(sumCold),
            LightningPct: Pct(sumLight),
            ChaosPct: Pct(sumChaos));

        var defences = new DeathDefencesSnapshot(
            MaxLife: defStruct.MaxLife,
            MaxEs: defStruct.MaxEs,
            MaxWard: defStruct.MaxWard,
            Armour: defStruct.Armour,
            Evasion: defStruct.Evasion,
            FireRes: defStruct.FireRes,
            ColdRes: defStruct.ColdRes,
            LightningRes: defStruct.LightningRes,
            ChaosRes: defStruct.ChaosRes,
            FireMaxRes: defStruct.FireMaxRes,
            ColdMaxRes: defStruct.ColdMaxRes,
            LightningMaxRes: defStruct.LightningMaxRes,
            ChaosMaxRes: defStruct.ChaosMaxRes,
            SpellSuppression: defStruct.SpellSuppression,
            AttackBlock: defStruct.AttackBlock,
            SpellBlock: defStruct.SpellBlock);

        string account = ResolveAccount(player);
        string character = ResolveCharacter(player);
        string className = ResolveClassName(player);
        int charLevel = Math.Max(1, defStruct.Level);
        string league = ResolveLeague(player);
        string areaName = ResolveAreaName(player);
        int areaLevel = ResolveAreaLevel(player);
        bool shadowBanned = CheckShadowBanned(account);

        var nowUtc = DateTimeOffset.UtcNow;
        long seq = Interlocked.Increment(ref _sequence);
        string id = $"dr_{nowUtc.UtcTicks}_{seq}";

        var entry = new DeathRecapEntry(
            Id: id,
            TimestampUtc: nowUtc.ToString("O"),
            Account: account,
            Character: character,
            ClassName: className,
            CharacterLevel: charLevel,
            League: league,
            Hardcore: context.Hardcore,
            AreaName: areaName,
            AreaLevel: areaLevel,
            WindowSeconds: windowSec,
            TotalDamageTaken: (int)Math.Min(int.MaxValue, totalDmg),
            KillingBlow: killingBlow,
            Breakdown: breakdown,
            ActiveDebuffs: debuffs,
            Defences: defences,
            Timeline: timeline,
            ShadowBanned: shadowBanned);

        lock (_gate)
        {
            if (Volatile.Read(ref _disposed) != 0)
                return null;
            _entries.AddFirst(entry);
            int limit = cfg.MaxHistoryEntries;
            while (_entries.Count > limit)
                _entries.RemoveLast();
            Interlocked.Increment(ref _version);
            _dirty = true;
        }
        ScheduleFlush();
        return entry;
    }

    public DeathRecapQueryResult<DeathRecapEntry> QueryAdmin(
        long? sinceVersion = null,
        string? league = null,
        string? query = null)
    {
        long version = Interlocked.Read(ref _version);
        if (sinceVersion.HasValue && sinceVersion.Value == version)
        {
            return new DeathRecapQueryResult<DeathRecapEntry>(
                Version: version,
                Changed: false,
                Entries: [],
                TotalCount: GetStoredCount(),
                Leagues: GetKnownLeagues(includeShadowBanned: true));
        }

        List<DeathRecapEntry> snapshot;
        lock (_gate)
        {
            version = Interlocked.Read(ref _version);
            snapshot = [.. _entries];
        }

        string lg = (league ?? "").Trim();
        string q = (query ?? "").Trim();
        var filtered = new List<DeathRecapEntry>(snapshot.Count);
        var leagues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < snapshot.Count; i++)
        {
            var raw = snapshot[i];
            if (!string.IsNullOrWhiteSpace(raw.League))
                leagues.Add(raw.League);

            bool sb = IsEntryShadowBanned(raw);
            var item = sb == raw.ShadowBanned ? raw : raw with { ShadowBanned = sb };

            if (!MatchesFilters(item.League, item.Character, item.Account, item.AreaName, item.KillingBlow.Name, lg, "", q))
                continue;
            filtered.Add(item);
        }

        return new DeathRecapQueryResult<DeathRecapEntry>(
            Version: version,
            Changed: true,
            Entries: filtered,
            TotalCount: snapshot.Count,
            Leagues: [.. leagues.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)]);
    }

    public DeathRecapQueryResult<PublicDeathRecapEntry> QueryPortal(
        long? sinceVersion = null,
        string? league = null,
        string? character = null,
        string? query = null)
    {
        long version = Interlocked.Read(ref _version);
        if (sinceVersion.HasValue && sinceVersion.Value == version)
        {
            return new DeathRecapQueryResult<PublicDeathRecapEntry>(
                Version: version,
                Changed: false,
                Entries: [],
                TotalCount: 0,
                Leagues: []);
        }

        DeathRecapConfig cfg;
        List<DeathRecapEntry> snapshot;
        lock (_gate)
        {
            cfg = _config;
            version = Interlocked.Read(ref _version);
            snapshot = [.. _entries];
        }

        string lg = (league ?? "").Trim();
        string ch = (character ?? "").Trim();
        string q = (query ?? "").Trim();

        var filtered = new List<PublicDeathRecapEntry>(snapshot.Count);
        var leagues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int visibleTotal = 0;

        for (int i = 0; i < snapshot.Count; i++)
        {
            var raw = snapshot[i];
            if (IsEntryShadowBanned(raw))
                continue;

            visibleTotal++;
            if (!string.IsNullOrWhiteSpace(raw.League))
                leagues.Add(raw.League);

            string? publicAcc = cfg.MaskAccountNames ? null : raw.Account;
            string publicChar = cfg.MaskCharacterNames ? MaskIdentifier(raw.Character, "Exile") : raw.Character;

            if (!MatchesFilters(raw.League, publicChar, publicAcc ?? "", raw.AreaName, raw.KillingBlow.Name, lg, ch, q))
                continue;

            filtered.Add(new PublicDeathRecapEntry(
                Id: raw.Id,
                TimestampUtc: raw.TimestampUtc,
                Account: publicAcc,
                Character: publicChar,
                ClassName: raw.ClassName,
                CharacterLevel: raw.CharacterLevel,
                League: raw.League,
                Hardcore: raw.Hardcore,
                AreaName: raw.AreaName,
                AreaLevel: raw.AreaLevel,
                WindowSeconds: raw.WindowSeconds,
                TotalDamageTaken: raw.TotalDamageTaken,
                KillingBlow: raw.KillingBlow,
                Breakdown: raw.Breakdown,
                ActiveDebuffs: raw.ActiveDebuffs,
                Defences: raw.Defences,
                Timeline: raw.Timeline));
        }

        return new DeathRecapQueryResult<PublicDeathRecapEntry>(
            Version: version,
            Changed: true,
            Entries: filtered,
            TotalCount: visibleTotal,
            Leagues: [.. leagues.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)]);
    }

    public DeathRecapStats GetStats(bool publicOnly = false)
    {
        var byLeague = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int total = 0;
        int hc = 0;
        lock (_gate)
        {
            foreach (var e in _entries)
            {
                if (publicOnly && IsEntryShadowBanned(e)) continue;
                total++;
                if (e.Hardcore) hc++;
                string lg = string.IsNullOrWhiteSpace(e.League) ? "Standard" : e.League;
                byLeague[lg] = byLeague.GetValueOrDefault(lg) + 1;
            }
        }
        return new DeathRecapStats(total, Interlocked.Read(ref _version), hc, byLeague);
    }

    public long Clear()
    {
        long nextVersion;
        lock (_gate)
        {
            _entries.Clear();
            nextVersion = Interlocked.Increment(ref _version);
            _dirty = true;
        }
        FlushIfDirty();
        return nextVersion;
    }

    internal static string MaskIdentifier(string raw, string prefix)
    {
        string input = string.IsNullOrWhiteSpace(raw) ? "unknown" : raw.Trim();
        uint hash = 2166136261u;
        for (int i = 0; i < input.Length; i++)
        {
            hash ^= char.ToLowerInvariant(input[i]);
            hash *= 16777619u;
        }
        ushort tag = (ushort)((hash ^ (hash >> 16)) & 0xFFFF);
        return $"{prefix} #{tag:X4}";
    }

    bool CheckShadowBanned(string account)
    {
        if (string.IsNullOrWhiteSpace(account)) return false;
        var check = IsAccountShadowBanned;
        if (check is null) return false;
        try { return check(account); }
        catch { return true; }
    }

    bool IsEntryShadowBanned(DeathRecapEntry entry) =>
        entry.ShadowBanned || CheckShadowBanned(entry.Account);

    static bool MatchesFilters(
        string entryLeague,
        string character,
        string account,
        string areaName,
        string killerName,
        string filterLeague,
        string filterCharacter,
        string filterQuery)
    {
        if (filterLeague.Length > 0
            && !string.Equals(filterLeague, "all", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(entryLeague, filterLeague, StringComparison.OrdinalIgnoreCase))
            return false;

        if (filterCharacter.Length > 0
            && !character.Contains(filterCharacter, StringComparison.OrdinalIgnoreCase))
            return false;

        if (filterQuery.Length > 0)
        {
            bool hit = character.Contains(filterQuery, StringComparison.OrdinalIgnoreCase)
                || areaName.Contains(filterQuery, StringComparison.OrdinalIgnoreCase)
                || killerName.Contains(filterQuery, StringComparison.OrdinalIgnoreCase)
                || (account.Length > 0 && account.Contains(filterQuery, StringComparison.OrdinalIgnoreCase));
            if (!hit) return false;
        }

        return true;
    }

    int GetStoredCount()
    {
        lock (_gate) return _entries.Count;
    }

    IReadOnlyList<string> GetKnownLeagues(bool includeShadowBanned)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        lock (_gate)
        {
            foreach (var e in _entries)
            {
                if (!includeShadowBanned && IsEntryShadowBanned(e)) continue;
                if (!string.IsNullOrWhiteSpace(e.League)) set.Add(e.League);
            }
        }
        return [.. set.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)];
    }

    static int PacketInt(DamagePacket? packet, DamageType type)
    {
        if (packet is null) return 0;
        var range = packet[type];
        double avg = range.Average;
        if (!double.IsFinite(avg) || avg <= 0) return 0;
        return avg >= int.MaxValue ? int.MaxValue : (int)Math.Round(avg);
    }

    static double SafeAreaTime(Player player)
    {
        try
        {
            if (player.Area is { } area && double.IsFinite(area.Time))
                return area.Time;
        }
        catch { }
        try { return player.Clock.Elapsed.TotalSeconds; }
        catch { return 0.0; }
    }

    static double ResolveDeathTime(Player player, List<DamageSample> samples, bool hasLethalSnap, double lethalSnapAt)
    {
        double areaTime = SafeAreaTime(player);
        double best = hasLethalSnap && double.IsFinite(lethalSnapAt) ? lethalSnapAt : double.NegativeInfinity;
        if (samples.Count > 0 && double.IsFinite(samples[^1].Timestamp))
            best = Math.Max(best, samples[^1].Timestamp);
        if (double.IsFinite(areaTime))
            best = Math.Max(best, areaTime);
        return double.IsFinite(best) ? best : 0.0;
    }

    static (List<string> Display, HashSet<string> RawIds) ResolveActiveDebuffs(
        int[] buffRows,
        bool ignite,
        int chill,
        bool freeze,
        int shock,
        bool bleeding,
        int poisonStacks)
    {
        var list = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rawIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddLabel(string label)
        {
            if (!string.IsNullOrWhiteSpace(label) && seen.Add(label))
                list.Add(label);
        }

        if (ignite) AddLabel("Ignite");
        if (chill > 0) AddLabel($"Chill ({chill}%)");
        if (freeze) AddLabel("Freeze");
        if (shock > 0) AddLabel($"Shock ({shock}%)");
        if (bleeding) AddLabel("Bleeding");
        if (poisonStacks > 0) AddLabel(poisonStacks > 1 ? $"Poison ({poisonStacks}x)" : "Poison");

        for (int i = 0; i < buffRows.Length; i++)
        {
            int rowIdx = buffRows[i];
            if (rowIdx < 0 || rowIdx > ushort.MaxValue) continue;
            var info = BuffRows.Of((ushort)rowIdx);
            if (info is not null)
            {
                if (info.Invisible) continue;
                if (!string.IsNullOrWhiteSpace(info.Id))
                {
                    rawIds.Add(info.Id);
                    AddLabel(FormatBuffId(info.Id));
                }
            }
            else
            {
                AddLabel($"Buff #{rowIdx}");
            }
        }

        return (list, rawIds);
    }

    static string ResolveDotSourceLabel(
        DamageType type,
        bool ignite,
        bool bleeding,
        int poisonStacks,
        HashSet<string> rawBuffIds)
    {
        switch (type)
        {
            case DamageType.Fire:
                if (ignite) return "Ignite (Fire DoT)";
                foreach (var id in rawBuffIds)
                {
                    if (id.Contains("righteous_fire", StringComparison.OrdinalIgnoreCase)) return "Righteous Fire (Fire DoT)";
                    if (id.Contains("burning", StringComparison.OrdinalIgnoreCase)) return "Burning Ground (Fire DoT)";
                }
                return "Fire DoT";
            case DamageType.Physical:
                if (bleeding) return "Bleed (Physical DoT)";
                foreach (var id in rawBuffIds)
                {
                    if (id.Contains("corrupted_blood", StringComparison.OrdinalIgnoreCase)) return "Corrupted Blood (Physical DoT)";
                }
                return "Physical DoT";
            case DamageType.Chaos:
                if (poisonStacks > 0) return poisonStacks > 1 ? $"Poison ({poisonStacks}x, Chaos DoT)" : "Poison (Chaos DoT)";
                foreach (var id in rawBuffIds)
                {
                    if (id.Contains("caustic", StringComparison.OrdinalIgnoreCase)
                        || id.Contains("desecrated", StringComparison.OrdinalIgnoreCase))
                        return "Chaos Ground (Chaos DoT)";
                }
                return "Chaos DoT";
            case DamageType.Cold:
                return "Cold DoT";
            case DamageType.Lightning:
                return "Lightning DoT";
            default:
                return "Damage over Time";
        }
    }

    static string ResolveMonsterName(SpawnedMonster? monster)
    {
        if (monster is null) return "Unknown Monster";
        string? variety = monster.Variety?.Name?.Trim();
        if (!string.IsNullOrEmpty(variety)) return variety;
        string? label = monster.Label?.Trim();
        if (!string.IsNullOrEmpty(label)) return label;
        return "Unknown Monster";
    }

    static string ResolveRarityName(byte rarity) => ((MonsterRarity)rarity) switch
    {
        MonsterRarity.Normal => "Normal",
        MonsterRarity.Magic => "Magic",
        MonsterRarity.Rare => "Rare",
        MonsterRarity.Unique => "Unique",
        _ => "Normal",
    };

    static string ResolveAttackStyle(byte flags)
    {
        if ((flags & FlagSecondary) != 0) return "Secondary";
        if ((flags & FlagSpell) != 0) return "Spell";
        if ((flags & FlagRanged) != 0) return "Ranged";
        return "Melee";
    }

    string ResolveSkillName(int effectRow, ushort skillId, byte flags)
    {
        if (effectRow >= 0)
        {
            var map = EnsureGrantedEffectNames();
            if (map.TryGetValue(effectRow, out var name) && !string.IsNullOrWhiteSpace(name))
                return name;
        }
        if (skillId > 0)
            return $"Skill #{skillId}";
        return ResolveAttackStyle(flags) switch
        {
            "Spell" => "Monster Spell",
            "Ranged" => "Ranged Attack",
            "Secondary" => "Secondary Hit",
            _ => "Melee Attack",
        };
    }

    static IReadOnlyList<string> ResolveMonsterMods(SpawnedMonster? monster)
    {
        if (monster is null) return [];
        var mods = monster.Mods;
        if (mods is null || mods.Mods.Count == 0) return [];

        ModCatalog? catalog = null;
        try { catalog = Program.Items?.Mods; }
        catch { }

        var list = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in mods.Affixes)
        {
            if (list.Count >= 12) break;
            var def = catalog?.ByHash(m.Hash);
            string label = !string.IsNullOrWhiteSpace(def?.Name)
                ? def!.Name.Trim()
                : !string.IsNullOrWhiteSpace(def?.Id)
                    ? FormatIdentifier(def!.Id)
                    : $"Mod 0x{m.Hash:X4}";
            if (seen.Add(label))
                list.Add(label);
        }
        return list;
    }

    static string FormatBuffId(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string trimmed = raw.Trim();
        if (trimmed.StartsWith("curse_", StringComparison.OrdinalIgnoreCase))
            return "Curse: " + FormatIdentifier(trimmed[6..]);
        return FormatIdentifier(trimmed);
    }

    static string FormatIdentifier(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var sb = new StringBuilder(raw.Length + 8);
        bool capNext = true;
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (c == '_' || c == '-' || c == '/')
            {
                if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' ');
                capNext = true;
                continue;
            }
            if (char.IsUpper(c) && sb.Length > 0 && sb[^1] != ' ' && !char.IsUpper(sb[^1]))
                sb.Append(' ');
            sb.Append(capNext ? char.ToUpperInvariant(c) : c);
            capNext = false;
        }
        return sb.ToString().Trim();
    }

    static string ResolveAccount(Player player)
    {
        string? acc = player.Character?.Account?.Trim();
        if (!string.IsNullOrEmpty(acc)) return acc;
        return ResolveCharacter(player);
    }

    static string ResolveCharacter(Player player)
    {
        try
        {
            string name = Program.CharacterName(player);
            if (!string.IsNullOrWhiteSpace(name)) return name.Trim();
        }
        catch { }
        string? fallback = player.Character?.Name?.Trim();
        return !string.IsNullOrEmpty(fallback) ? fallback : "Exile";
    }

    string ResolveClassName(Player player)
    {
        string? ascId = player.Character?.MainAscendancy?.Selection?.Id?.Trim();
        if (!string.IsNullOrEmpty(ascId))
            return FormatIdentifier(ascId);

        int classRow = player.Character?.ClassRow ?? -1;
        if (classRow >= 0)
        {
            var map = EnsureCharacterClassNames();
            if (map.TryGetValue(classRow, out var cls) && !string.IsNullOrWhiteSpace(cls))
                return cls;
        }
        return "Exile";
    }

    static string ResolveLeague(Player player)
    {
        string? lg = player.Character?.League?.Trim();
        return !string.IsNullOrEmpty(lg) ? lg : "Standard";
    }

    string ResolveAreaName(Player player)
    {
        try
        {
            string? mapName = Game.MapRunOf(player)?.Area.Name;
            if (!string.IsNullOrWhiteSpace(mapName) && mapName != "0")
                return mapName.Trim();
        }
        catch { }

        string? layoutId = player.Layout?.Id?.Trim();
        if (string.IsNullOrWhiteSpace(layoutId) || layoutId == "0")
            return "Wraeclast";

        var map = EnsureWorldAreaNames();
        return map.TryGetValue(layoutId, out var friendly) && !string.IsNullOrWhiteSpace(friendly)
            ? friendly
            : layoutId;
    }

    static int ResolveAreaLevel(Player player)
    {
        try
        {
            int mapLvl = Game.MapRunOf(player)?.Area.Level ?? 0;
            if (mapLvl > 0) return mapLvl;
        }
        catch { }
        string? layoutId = player.Layout?.Id;
        if (!string.IsNullOrWhiteSpace(layoutId))
        {
            int lvl = ServerLevels.AreaLevel(layoutId);
            if (lvl > 0) return lvl;
        }
        return Math.Max(1, player.Pools.Level);
    }

    Dictionary<string, string> EnsureWorldAreaNames()
    {
        if (_worldAreaNames is { } cached) return cached;
        lock (_cacheLock)
        {
            if (_worldAreaNames is not null) return _worldAreaNames;
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (ClientTables.Has("WorldAreas"))
                {
                    foreach (var row in ClientTables.Table("WorldAreas"))
                    {
                        string id = row.TextOrNull("Id") ?? "";
                        string name = row.TextOrNull("Name") ?? "";
                        if (id.Length > 0 && name.Length > 0 && name != "0")
                            map.TryAdd(id, name);
                    }
                }
            }
            catch { }
            _worldAreaNames = map;
            return map;
        }
    }

    Dictionary<int, string> EnsureGrantedEffectNames()
    {
        if (_grantedEffectNames is { } cached) return cached;
        lock (_cacheLock)
        {
            if (_grantedEffectNames is not null) return _grantedEffectNames;
            var map = new Dictionary<int, string>();
            try
            {
                var effects = ClientTables.TableOrNull("GrantedEffects");
                var activeSkills = ClientTables.TableOrNull("ActiveSkills");
                if (effects is not null)
                {
                    foreach (var row in effects)
                    {
                        string? name = null;
                        if (activeSkills is not null && row.IntOrNull("ActiveSkill") is int skillRow)
                        {
                            var sr = activeSkills.Row(skillRow);
                            name = sr?.TextOrNull("DisplayedName");
                            if (string.IsNullOrWhiteSpace(name))
                                name = sr?.TextOrNull("Id");
                        }
                        if (string.IsNullOrWhiteSpace(name))
                            name = row.TextOrNull("Id");
                        if (!string.IsNullOrWhiteSpace(name))
                            map[row.Index] = FormatIdentifier(name);
                    }
                }
            }
            catch { }
            _grantedEffectNames = map;
            return map;
        }
    }

    Dictionary<int, string> EnsureCharacterClassNames()
    {
        if (_characterClassNames is { } cached) return cached;
        lock (_cacheLock)
        {
            if (_characterClassNames is not null) return _characterClassNames;
            var map = new Dictionary<int, string>();
            try
            {
                if (ClientTables.Has("Characters"))
                {
                    foreach (var row in ClientTables.Table("Characters"))
                    {
                        string name = row.TextOrNull("Name") ?? "";
                        if (!string.IsNullOrWhiteSpace(name))
                            map[row.Index] = name.Trim();
                    }
                }
            }
            catch { }
            _characterClassNames = map;
            return map;
        }
    }

    void ScheduleFlush()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        try { _flushTimer.Change(TimeSpan.FromMilliseconds(1200), Timeout.InfiniteTimeSpan); }
        catch (ObjectDisposedException) { }
    }

    bool _damaged;
    int _retries;
    internal bool Unsaved => _dirty || _damaged;

    public void FlushIfDirty()
    {
        lock (_saveLock)
        {
            if (!_dirty || _damaged) return;
            List<DeathRecapEntry> copy;
            long ver;
            lock (_gate)
            {
                if (!_dirty) return;
                copy = [.. _entries];
                ver = Interlocked.Read(ref _version);
                _dirty = false;
            }
            try
            {
                BalanceJsonFile.Write(_historyFilePath, new PersistedDeathRecap(1, ver, copy), JsonOptions, _log);
                _retries = 0;
            }
            catch (Exception ex)
            {
                _dirty = true;
                if (++_retries <= 3) ScheduleFlush();
                _log($"[death-recap] failed to persist {_historyFilePath}: {ex.Message}");
            }
        }
    }

    void LoadHistoryFromDisk()
    {
        try
        {
            string json = File.ReadAllText(_historyFilePath);
            if (string.IsNullOrWhiteSpace(json)) throw new JsonException();
            var persisted = JsonSerializer.Deserialize<PersistedDeathRecap>(json, JsonOptions);
            if (persisted?.Entries is not { } loaded) throw new JsonException();

            int limit = _state.Current.EffectiveDeathRecap.MaxHistoryEntries;
            lock (_gate)
            {
                _entries.Clear();
                for (int i = 0; i < loaded.Count && _entries.Count < limit; i++)
                {
                    var e = loaded[i];
                    if (e is null || string.IsNullOrWhiteSpace(e.Id) || e.KillingBlow is null || e.Breakdown is null)
                        continue;
                    _entries.AddLast(e);
                }
                if (persisted.Version > _version)
                    Interlocked.Exchange(ref _version, persisted.Version);
            }
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _damaged = true;
            _log($"[death-recap] failed to load {_historyFilePath}: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        _state.DeathRecapChanged -= SyncFromState;
        lock (_gate)
        {
            _hitReceivedSub?.Dispose();
            _hitReceivedSub = null;
            _monsterHitSub?.Dispose();
            _monsterHitSub = null;
            _dotSub?.Dispose();
            _dotSub = null;
            _deathSub?.Dispose();
            _deathSub = null;
            _areaTickSub?.Dispose();
            _areaTickSub = null;
            _enteredSub?.Dispose();
            _enteredSub = null;
            _leavingSub?.Dispose();
            _leavingSub = null;
        }
        try { _flushTimer.Dispose(); } catch { }
        FlushIfDirty();
    }
}
