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
    long Physical,
    long Fire,
    long Cold,
    long Lightning,
    long Chaos,
    long Total,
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
    long Damage,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? Mods,
    string? SkillNameRu = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<DeathEffect>? Effects = null);

public sealed record DeathTimelineEvent(
    double OffsetSeconds,
    string Kind,
    string Source,
    string SkillName,
    string AttackStyle,
    long Damage,
    long Physical,
    long Fire,
    long Cold,
    long Lightning,
    long Chaos,
    bool Crit,
    bool Blocked,
    int Ticks,
    uint LifeAfter,
    uint EsAfter,
    uint WardAfter,
    long? Incoming = null,
    long? Taken = null,
    bool PreTick = false,
    string? SkillNameRu = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int DotRunLength = 0,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? LastAttacker = null);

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
    int SpellBlock,
    uint? Life = null, uint? Es = null, uint? Mana = null, uint? MaxMana = null, uint? Ward = null,
    bool? LowLife = null, bool? LowMana = null, int? SpellSuppressionEffect = null,
    int? Fortification = null, int? Endurance = null, int? Frenzy = null, int? Power = null,
    int? ArmourPdrEstimate = null)
{
    public DeathResistance Fire => Resistance(FireRes, FireMaxRes);
    public DeathResistance Cold => Resistance(ColdRes, ColdMaxRes);
    public DeathResistance Lightning => Resistance(LightningRes, LightningMaxRes);
    public DeathResistance Chaos => Resistance(ChaosRes, ChaosMaxRes);

    static DeathResistance Resistance(int raw, int maximum)
    {
        int cap = Math.Clamp(maximum, DamageModel.ResistFloor, DamageModel.MaxResistCap);
        return new(DamageModel.Capped(raw, cap), cap, DamageModel.Overcap(raw, cap));
    }
}

public sealed record DeathResistance(int Effective, int Cap, int Overcap);
public sealed record DeathEffect(string Id, string Name, string Group);

public sealed record DeathModifiers(string? Sigil, string? EffectiveSigil, double? SigilEffect, double? Reward,
    double? MonsterHp, int? DamagePlusPct, int? AttackCastSpeedPct, uint? MonsterMaxLife);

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
    long TotalDamageTaken,
    DeathKillerInfo KillingBlow,
    DeathDamageBreakdown Breakdown,
    IReadOnlyList<string> ActiveDebuffs,
    DeathDefencesSnapshot Defences,
    IReadOnlyList<DeathTimelineEvent> Timeline,
    bool ShadowBanned = false,
    IReadOnlyList<DeathEffect>? Effects = null,
    IReadOnlyList<string>? MapMods = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public DeathRecapPro? Pro { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? Truncated { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? EvictedEvents { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public double? ObservedSeconds { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public double? DetailSeconds { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? IsMirage { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? WishId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public DeathModifiers? Modifiers { get; init; }
}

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
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? WindowSeconds,
    long TotalDamageTaken,
    object KillingBlow,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DeathDamageBreakdown? Breakdown,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DeathDefencesSnapshot? Defences,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<DeathTimelineEvent>? Timeline,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<DeathEffect>? Effects,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? MapMods)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? Truncated { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? EvictedEvents { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public double? ObservedSeconds { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public double? DetailSeconds { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? IsMirage { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? WishId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public DeathModifiers? Modifiers { get; init; }
}

public sealed record DeathRecapQueryResult<T>(
    long Version,
    bool Changed,
    IReadOnlyList<T> Entries,
    int TotalCount,
    IReadOnlyList<string> Leagues,
    int MatchCount = 0,
    string? NextCursor = null,
    bool CursorExpired = false);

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
public sealed partial class DeathRecapService : IDisposable
{
    public static readonly string DeathRecapFilePath = Path.Combine("data", "mods", "balance-studio-death-recap.json");

    public const string SelfDamageSourceLabel = "Self-damage / Reflect / Mechanics";
    internal const string UntrackedLabel = "Untracked lethal damage";
    public const double DotBucketSeconds = 0.5;

    internal const byte FlagSpell = 1 << 0;
    internal const byte FlagRanged = 1 << 1;
    internal const byte FlagSecondary = 1 << 2;
    internal const byte FlagReflected = 1 << 3;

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
        public long Sequence;
        public long DotBucket;
        public DamageSampleKind Kind;
        public long DotGroup;
        public DamageType DotType;
        public long InPhys;
        public long InFire;
        public long InCold;
        public long InLightning;
        public long InChaos;
        public long TakenPhys;
        public long TakenFire;
        public long TakenCold;
        public long TakenLightning;
        public long TakenChaos;
        public long TotalDamage;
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
        public uint MaxMana;
        public int SpellSuppressionEffect, Fortification, Endurance, Frenzy, Power;
        public bool LowLife;
    }

    internal sealed class PlayerDamageRing
    {
        public const int Capacity = 64;
        public const int MaxCapturedBuffs = 128;
        public const int BuffBitWords = 256; // Covers BuffDefinitions rows 0..16383 with zero allocations.

        public readonly Lock Gate = new();
        public readonly DamageSample[] Samples = new DamageSample[Capacity];
        public readonly DamageWindow Window = new();
        // The slot may be recycled by the ring. Validate its kind, type and bucket on every lookup.
        public readonly int[] DotSlots = new int[(int)DamageType.Chaos + 1];
        public readonly ulong[] BuffBits = new ulong[BuffBitWords];
        public readonly ulong[] CapturedBits = new ulong[BuffBitWords];
        public DefenceStruct AliveDefences;
        public double DefencesAt = double.NegativeInfinity;
        public uint AliveLife, AliveEs;
        public double DotFrameAt = double.NegativeInfinity;
        public long DotFrameDamage;
        public SpawnedMonster? RecentAttacker;
        public double AttackerAt = double.NegativeInfinity;

        public long Sequence;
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

        // Pre-ClearDeathDebuffs snapshot captured when life reaches 0 on hot path.
        public bool HasLethalSnapshot;
        public double LethalSnapshotAt;
        public int CapturedBuffCount;
        public bool CapturedIgnite;
        public bool CapturedIgniteReflected;
        public int CapturedChill;
        public bool CapturedFreeze;
        public int CapturedShock;
        public bool CapturedBleeding;
        public bool CapturedBleedReflected;
        public int CapturedPoisonStacks;
        public int CapturedReflectedPoisonStacks;
        public LiveAilments Ailments;
        public DefenceStruct LethalDefences;

        public void Reset()
        {
            lock (Gate)
            {
                for (int i = 0; i < Capacity; i++)
                    Samples[i] = default;
                Window.Reset();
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
                AliveDefences = default;
                AliveLife = AliveEs = 0;
                DotFrameDamage = 0;
                RecentAttacker = null;
                AttackerAt = DotFrameAt = DefencesAt = double.NegativeInfinity;
                HasLethalSnapshot = false;
                LethalSnapshotAt = double.NegativeInfinity;
                CapturedBuffCount = 0;
                CapturedIgnite = false;
                CapturedIgniteReflected = false;
                CapturedChill = 0;
                CapturedFreeze = false;
                CapturedShock = 0;
                CapturedBleeding = false;
                CapturedBleedReflected = false;
                CapturedPoisonStacks = 0;
                CapturedReflectedPoisonStacks = 0;
                Ailments = default;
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

    IDisposable? _incomingSub, _attackerSub, _depletedSub, _diedSub;
    IDisposable? _hitReceivedSub;
    IDisposable? _monsterHitSub;
    IDisposable? _selfHitSub;
    IDisposable? _dotSub;
    IDisposable? _deathSub;
    IDisposable? _areaTickSub;
    IDisposable? _enteredSub;
    IDisposable? _leavingSub;
    IDisposable? _recapCommand;
    string? _commandOwner;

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
    Func<string, bool>? _shadow;
    public Func<string, bool>? IsAccountShadowBanned
    {
        get => Volatile.Read(ref _shadow);
        set { if (!ReferenceEquals(Interlocked.Exchange(ref _shadow, value), value)) BumpVersion(); }
    }
    internal MirageRestoredEngine? Mirage { private get; set; }
    internal MonsterDifficultyEngine? Difficulty { private get; set; }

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
        _flushTimer = new Timer(_ =>
        {
            Interlocked.Exchange(ref _flushScheduled, 0);
            FlushIfDirty();
        }, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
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
            _incomingSub = GameEvents.IncomingDamage.Add(id, OnIncomingDamage);
            _attackerSub = GameEvents.MonsterHitPlayer.Add(id, OnMonsterHitPlayer);
            _depletedSub = GameEvents.PlayerHitEnergyShieldDepleted.Add(id, OnShieldDepleted);
            _diedSub = GameEvents.PlayerDied.Add(id, OnPlayerDied);
            _hitReceivedSub = GameEvents.HitReceived.Add(id, OnHitReceived);
            _monsterHitSub = GameEvents.MonsterHitTaken.Add(id, OnMonsterHitTaken);
            _selfHitSub = GameEvents.SelfHitTaken.Add(id, OnSelfHitTaken);
            _dotSub = GameEvents.PlayerDamageOverTime.Add(id, OnPlayerDamageOverTime);
            _deathSub = GameEvents.PlayerDeath.Add(id, OnPlayerDeath);
            _enteredSub = GameEvents.PlayerEntered.Add(id, OnPlayerEntered);
            _leavingSub = GameEvents.PlayerLeaving.Add(id, OnPlayerLeaving);
            _commandOwner = id;
        }
        SyncFromState();
    }

    public void SyncFromState()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.EffectiveDeathRecap;
        bool offerCommand = cfg.Enabled && !Program.ServerMods.IsLoaded("deathrecap");
        bool trimmed = false;
        lock (_gate)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            if (cfg.Enabled && _commandOwner is { } tickOwner)
                _areaTickSub ??= GameEvents.AreaTick.Add(tickOwner, GameEvents.Always(OnAreaTick));
            else
            {
                _areaTickSub?.Dispose();
                _areaTickSub = null;
            }
            if (offerCommand && _commandOwner is { } owner)
                _recapCommand ??= GameEvents.Command(owner, "recap", "/recap", TellRecap);
            else
            {
                _recapCommand?.Dispose();
                _recapCommand = null;
            }
            if (cfg.Enabled != _config.Enabled) _rings.Clear();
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
                Sequence = ++ring.Sequence,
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
                TotalDamage = Math.Max(0, hit.Damage),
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

            ring.Window.Hit(slot, hit.Taken);
            ring.Head = (ring.Head + 1) % PlayerDamageRing.Capacity;
            if (ring.Count < PlayerDamageRing.Capacity)
                ring.Count++;

            ring.RecentAttacker = attacker;
            ring.AttackerAt = now;
            if (lifeAfter == 0)
                CaptureLethalSnapshotLocked(player, ring, now);
            else
                RefreshAliveBuffsLocked(player, ring, now);
        }
    }

    /// <summary>
    /// Hot path: GameEvents.SelfHitTaken. Captures reflected damage, thorns, released impales,
    /// and player self-damage (Forbidden Rite, Boneshatter, Scold's Bridle, etc.) into the
    /// fixed ring buffer with zero allocations when disabled or after ring creation.
    /// </summary>
    internal void OnSelfHitTaken(SelfHitTaken hit)
    {
        if (Volatile.Read(ref _disposed) != 0 || !_config.Enabled) return;
        if (hit is null || hit.Player is null) return;

        var player = hit.Player;
        var ring = GetOrCreateRing(player);
        double now = double.IsFinite(hit.Now) ? hit.Now : SafeAreaTime(player);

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

        uint lifeAfter = player.PlayerLife;
        uint esAfter = player.EnergyShield.Current;
        uint wardAfter = player.Ward.Current;

        var source = hit.Source;
        uint sourceId = source?.ObjectId ?? 0;
        byte flags = hit.Reflected ? FlagReflected : (byte)0;

        lock (ring.Gate)
        {
            ref var slot = ref ring.Samples[ring.Head];
            slot = new DamageSample
            {
                Timestamp = now,
                Sequence = ++ring.Sequence,
                DotBucket = 0,
                Kind = DamageSampleKind.Self,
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
                TotalDamage = Math.Max(0, hit.Damage),
                Blocked = false,
                Crit = false,
                SkillId = 0,
                Effect = -1,
                AttackFlags = flags,
                AttackerId = sourceId,
                AttackerRarity = source is not null ? (byte)source.Rarity : (byte)0,
                AttackerLevel = source?.Level ?? (byte)0,
                Attacker = source,
                LifeAfter = lifeAfter,
                EsAfter = esAfter,
                WardAfter = wardAfter,
                DotTicks = 1,
            };

            ring.Window.Hit(slot, hit.Taken);
            ring.Head = (ring.Head + 1) % PlayerDamageRing.Capacity;
            if (ring.Count < PlayerDamageRing.Capacity)
                ring.Count++;

            if (source is not null)
            {
                ring.RecentAttacker = source;
                ring.AttackerAt = now;
            }
            if (lifeAfter == 0)
                CaptureLethalSnapshotLocked(player, ring, now);
            else
                RefreshAliveBuffsLocked(player, ring, now);
        }
    }

    /// <summary>
    /// Hot path: GameEvents.PlayerDamageOverTime. Coalesces rapid DoT ticks of the same DamageType
    /// into 500ms buckets, preserving pre-payment resources and the last live effects.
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
            int key = (int)type;
            int index = (uint)key < ring.DotSlots.Length ? ring.DotSlots[key] : -1;
            // A reused DoT slot must not become the very next row evicted on a full ring.
            if (index >= 0 && index != ring.Head && ring.Samples[index].Kind == DamageSampleKind.Dot
                && ring.Samples[index].DotType == type && ring.Samples[index].DotBucket == bucket)
            {
                ref var slot = ref ring.Samples[index];
                ring.Window.Dot(ts, slot.DotGroup, amount, type);
                if (ts >= slot.Timestamp)
                {
                    slot.Timestamp = ts;
                    slot.Sequence = ++ring.Sequence;
                    slot.LifeAfter = lifeAfter;
                    slot.EsAfter = esAfter;
                    slot.WardAfter = wardAfter;
                }
                slot.TotalDamage += amount;
                AddTypedDamage(ref slot, type, amount);
                slot.DotTicks++;
            }
            else
            {
                if ((uint)key < ring.DotSlots.Length) ring.DotSlots[key] = ring.Head;
                ref var slot = ref ring.Samples[ring.Head];
                slot = new DamageSample
                {
                    Timestamp = ts,
                    Sequence = ++ring.Sequence,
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
                slot.DotGroup = slot.Sequence;
                ring.Window.Dot(ts, slot.DotGroup, amount, type);
                AddTypedDamage(ref slot, type, amount);

                ring.Head = (ring.Head + 1) % PlayerDamageRing.Capacity;
                if (ring.Count < PlayerDamageRing.Capacity)
                    ring.Count++;
            }

            // The hook reports pre-payment components. A half-second bucket is not a lethal tick.
            if (ring.DotFrameAt != ts)
            {
                ring.DotFrameAt = ts;
                ring.DotFrameDamage = 0;
            }
            ring.DotFrameDamage += amount;
            if (lifeAfter > 0) RefreshAliveBuffsLocked(player, ring, ts);
            else CaptureLethalSnapshotLocked(player, ring, ts);
        }
    }

    static void AddTypedDamage(ref DamageSample slot, DamageType type, long amount)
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

    static void RefreshAliveBuffsLocked(Player player, PlayerDamageRing ring, double now, bool force = false)
    {
        if (player.PlayerLife == 0) return;
        ring.HasLethalSnapshot = false;
        ring.AliveLife = player.PlayerLife;
        ring.AliveEs = player.EnergyShield.Current;
        var area = player.Area;
        if (area is null) return;

        if (!ReferenceEquals(ring.BuffObserverArea, area) || ring.BuffObserver is null)
        {
            ring.BuffObserverArea = area;
            ring.BuffObserver = area.Buffs.ObserveRows(player.Id);
            ring.LastAliveBuffVersion = -1;
            ring.DefencesAt = double.NegativeInfinity;
        }

        long ver = ring.BuffObserver.Version;
        ring.LastAliveBuffAt = now;
        if (ver != ring.LastAliveBuffVersion)
        {
            ring.LastAliveBuffVersion = ver;
            Array.Clear(ring.BuffBits);
            area.Buffs.CopyActiveRowBits(player.Id, ring.BuffBits);
        }
        else if (!force && now - ring.DefencesAt is >= 0 and < 0.1) return;

        ring.DefencesAt = now;
        CaptureDefencesStruct(player, ref ring.AliveDefences);
        CaptureAilments(player, ring, now);
    }

    static void CaptureAilments(Player player, PlayerDamageRing ring, double now)
    {
        var elem = player.ElementalAilments.Snapshot(now);
        ring.CapturedIgnite = elem.Ignite;
        ring.CapturedIgniteReflected = elem.Ignite && player.ElementalAilments.Reflected(PlayerElementalAilments.Kind.Ignite, now);
        ring.CapturedChill = elem.Chill;
        ring.CapturedFreeze = elem.Freeze;
        ring.CapturedShock = elem.Shock;
        var inc = player.IncomingAilments.Snapshot(now);
        ring.CapturedBleeding = inc.Bleeding;
        ring.CapturedBleedReflected = inc.Bleeding && player.IncomingAilments.BleedingReflected(now);
        ring.CapturedPoisonStacks = inc.Poisons;
        ring.CapturedReflectedPoisonStacks = inc.Poisons > 0 ? player.IncomingAilments.ReflectedPoisonStacks(now) : 0;
        ring.Ailments = LiveAilments.Capture(player, now);
    }

    static void ReadStacks(Player player, out int fortification, out int endurance, out int frenzy, out int power)
    {
        fortification = endurance = frenzy = power = 0;
        try
        {
            if (Game.FortificationSessions.TryGetValue(player, out var fort)) fortification = fort.Value.Current;
            if (!Game.ChargeSessions.TryGetValue(player, out _)) return;
            endurance = Game.StandardChargeCount(player, ChargeType.Endurance);
            frenzy = Game.StandardChargeCount(player, ChargeType.Frenzy);
            power = Game.StandardChargeCount(player, ChargeType.Power);
        }
        catch (TypeInitializationException) { } // Standalone web host without a loaded Game module.
    }

    static int CountBits(ulong[] bits)
    {
        int count = 0;
        foreach (ulong word in bits) count += BitOperations.PopCount(word);
        return count;
    }

    static void CaptureLethalSnapshotLocked(Player player, PlayerDamageRing ring, double now)
    {
        ring.HasLethalSnapshot = true;
        ring.LethalSnapshotAt = now;
        Array.Clear(ring.CapturedBits);
        player.Area?.Buffs.CopyActiveRowBits(player.Id, ring.CapturedBits);
        // PlayerLife = 0 can retire combat even before MonsterHitTaken. Never replace a
        // live snapshot with the already cleared effects/charges from PlayerDied.
        bool cached = ReferenceEquals(player.Area, ring.BuffObserverArea)
            && now - ring.LastAliveBuffAt is >= 0 and <= 5;
        if (cached)
        {
            for (int i = 0; i < ring.CapturedBits.Length; i++)
                ring.CapturedBits[i] |= ring.BuffBits[i];
            ring.LethalDefences = ring.AliveDefences;
        }
        else
        {
            CaptureAilments(player, ring, now);
            CaptureDefencesStruct(player, ref ring.LethalDefences);
        }
        ring.CapturedBuffCount = CountBits(ring.CapturedBits);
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
        dst.MaxMana = pools.Mana;
        dst.SpellSuppressionEffect = pools.SpellSuppressionEffect;
        dst.LowLife = LowLife.Is(player.PlayerLife, dst.MaxLife, player.PetrifiedBlood.LowLifeThresholdPct);
        ReadStacks(player, out dst.Fortification, out dst.Endurance, out dst.Frenzy, out dst.Power);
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
                await sendTask;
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
        long total = Math.Max(0, entry.TotalDamageTaken);
        string source = ResolveChatSourceLabel(entry.KillingBlow, ru);
        string totalText = total.ToString(CultureInfo.InvariantCulture);
        string xpText = experienceLost.ToString(CultureInfo.InvariantCulture);

        string prefix = ru ? "Последний удар — " : "Last hit — ";
        string suffix = ru
            ? $" · Урон за окно {totalText} · Потеря опыта {xpText}"
            : $" · Window damage {totalText} · XP lost {xpText}";

        if (entry.EvictedEvents is > 0)
            suffix += ru ? $" · Скрыто строк {entry.EvictedEvents}" : $" · Omitted rows {entry.EvictedEvents}";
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

        if (kb.SourceKind == "untracked") return ru ? "Неотслеженный летальный урон" : UntrackedLabel;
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
        {
            if (ru && !string.IsNullOrWhiteSpace(kb.SkillNameRu)) return CleanSingleLineText(kb.SkillNameRu);
            if (!string.IsNullOrWhiteSpace(kb.SkillName)) return CleanSingleLineText(kb.SkillName);
            return ru ? "Самоурон / механики" : "Self-damage / Mechanics";
        }

        if (kb.SourceKind == "self" && string.Equals(kb.AttackStyle, "Reflect", StringComparison.OrdinalIgnoreCase))
            return (ru ? "Отражение: " : "Reflect: ") + clean;

        if (ru)
        {
            if (string.Equals(clean, "Reflected Ignite (Fire DoT)", StringComparison.OrdinalIgnoreCase)) return "Отражённый поджог (огонь)";
            if (string.Equals(clean, "Ignite (Fire DoT)", StringComparison.OrdinalIgnoreCase)) return "Поджог (огонь)";
            if (string.Equals(clean, "Righteous Fire (Fire DoT)", StringComparison.OrdinalIgnoreCase)) return "Праведный огонь";
            if (string.Equals(clean, "Burning Ground (Fire DoT)", StringComparison.OrdinalIgnoreCase)) return "Горящая земля";
            if (string.Equals(clean, "Fire DoT", StringComparison.OrdinalIgnoreCase)) return "Постепенный урон огнём";
            if (string.Equals(clean, "Reflected Bleed (Physical DoT)", StringComparison.OrdinalIgnoreCase)) return "Отражённое кровотечение";
            if (string.Equals(clean, "Bleed (Physical DoT)", StringComparison.OrdinalIgnoreCase)) return "Кровотечение";
            if (string.Equals(clean, "Corrupted Blood (Physical DoT)", StringComparison.OrdinalIgnoreCase)) return "Осквернённая кровь";
            if (string.Equals(clean, "Physical DoT", StringComparison.OrdinalIgnoreCase)) return "Постепенный физ. урон";
            if (clean.StartsWith("Reflected Poison (", StringComparison.OrdinalIgnoreCase) && clean.EndsWith("Chaos DoT)", StringComparison.OrdinalIgnoreCase))
                return "Отражённый яд (хаос)";
            if (clean.StartsWith("Poison (", StringComparison.OrdinalIgnoreCase) && clean.Contains("reflected", StringComparison.OrdinalIgnoreCase))
                return "Яд (отражённый, хаос)";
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

    // IncomingDamage is a modifier, never a paid hit. Only MonsterHitTaken writes a hit slot.
    internal int OnIncomingDamage(Player player, int damage)
    {
        if (_config.Enabled && Volatile.Read(ref _disposed) == 0 && player.PlayerLife > 0)
        {
            var ring = GetOrCreateRing(player);
            lock (ring.Gate) RefreshAliveBuffsLocked(player, ring, SafeAreaTime(player), force: true);
        }
        return damage;
    }

    void OnShieldDepleted(Player player, double now)
    {
        if (!_config.Enabled || Volatile.Read(ref _disposed) != 0 || player.PlayerLife == 0) return;
        var ring = GetOrCreateRing(player);
        lock (ring.Gate) RefreshAliveBuffsLocked(player, ring, now);
    }

    void OnMonsterHitPlayer(Player player, uint id, SpawnedMonster attacker, double now)
    {
        if (!_config.Enabled || Volatile.Read(ref _disposed) != 0) return;
        var ring = GetOrCreateRing(player);
        lock (ring.Gate)
        {
            ring.RecentAttacker = attacker;
            ring.AttackerAt = now;
        }
    }

    internal Task OnPlayerDied(Player player, uint experienceLost)
    {
        if (_config.Enabled && Volatile.Read(ref _disposed) == 0 && _rings.TryGetValue(player, out var ring))
            lock (ring.Gate)
                if (!ring.HasLethalSnapshot)
                    CaptureLethalSnapshotLocked(player, ring, Math.Max(SafeAreaTime(player), ring.LastAliveBuffAt));
        return Task.CompletedTask;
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
        bool ignite = false, igniteReflected = false, freeze = false, bleeding = false, bleedReflected = false;
        int chill = 0, shock = 0, poisonStacks = 0, reflectedPoisonStacks = 0;
        DefenceStruct defStruct = default;
        uint aliveLife = 0, aliveEs = 0;
        double aliveAt = double.NegativeInfinity, dotAt = double.NegativeInfinity;
        long dotDamage = 0;
        double deathTime = SafeAreaTime(player);
        WindowSum sums = default;
        LiveAilments ailments = default;
        DeathAttacker[] attackers = [];
        SpawnedMonster? recentAttacker = null;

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

                double at = Math.Max(SafeAreaTime(player), ring.LastAliveBuffAt);
                if (ReferenceEquals(player.Area, ring.BuffObserverArea))
                {
                    aliveAt = ring.LastAliveBuffAt;
                    aliveLife = ring.AliveLife;
                    aliveEs = ring.AliveEs;
                    dotAt = ring.DotFrameAt;
                    dotDamage = ring.DotFrameDamage;
                    if (at - ring.AttackerAt is >= 0 and <= 1) recentAttacker = ring.RecentAttacker;
                }
                if (!ring.HasLethalSnapshot && double.IsFinite(aliveAt))
                    CaptureLethalSnapshotLocked(player, ring, at);
                hasLethalSnap = ring.HasLethalSnapshot;
                lethalSnapAt = ring.LethalSnapshotAt;
                if (hasLethalSnap)
                {
                    if (ring.CapturedBuffCount > 0)
                    {
                        int k = 0;
                        buffRowsCopy = new int[ring.CapturedBuffCount];
                        for (int w = 0; w < ring.CapturedBits.Length; w++)
                            for (ulong word = ring.CapturedBits[w]; word != 0; word &= word - 1)
                                buffRowsCopy[k++] = (w << 6) | BitOperations.TrailingZeroCount(word);
                    }
                    ignite = ring.CapturedIgnite;
                    igniteReflected = ring.CapturedIgniteReflected;
                    chill = ring.CapturedChill;
                    freeze = ring.CapturedFreeze;
                    shock = ring.CapturedShock;
                    bleeding = ring.CapturedBleeding;
                    bleedReflected = ring.CapturedBleedReflected;
                    poisonStacks = ring.CapturedPoisonStacks;
                    reflectedPoisonStacks = ring.CapturedReflectedPoisonStacks;
                    ailments = ring.Ailments;
                    defStruct = ring.LethalDefences;
                }
                // A merged bucket keeps its slot but takes the time and order of its last tick.
                rawSamples.Sort(static (a, b) =>
                {
                    int time = a.Timestamp.CompareTo(b.Timestamp);
                    return time != 0 ? time : a.Sequence.CompareTo(b.Sequence);
                });
                deathTime = ResolveDeathTime(player, rawSamples, hasLethalSnap, lethalSnapAt);
                sums = ring.Window.Read(deathTime, cfg.WindowSeconds, rawSamples, out attackers);
                ring.Reset();
            }
        }

        if (!hasLethalSnap)
        {
            ailments = LiveAilments.Capture(player, deathTime);
            CaptureDefencesStruct(player, ref defStruct);
            var elem = player.ElementalAilments.Snapshot(deathTime);
            ignite = elem.Ignite;
            igniteReflected = elem.Ignite && player.ElementalAilments.Reflected(PlayerElementalAilments.Kind.Ignite, deathTime);
            chill = elem.Chill;
            freeze = elem.Freeze;
            shock = elem.Shock;
            var inc = player.IncomingAilments.Snapshot(deathTime);
            bleeding = inc.Bleeding;
            bleedReflected = inc.Bleeding && player.IncomingAilments.BleedingReflected(deathTime);
            poisonStacks = inc.Poisons;
            reflectedPoisonStacks = inc.Poisons > 0 ? player.IncomingAilments.ReflectedPoisonStacks(deathTime) : 0;

            if (player.Area is { } area)
            {
                var set = new HashSet<ushort>();
                area.Buffs.CopyActiveRows(player.Id, set);
                buffRowsCopy = [.. set.Select(static row => (int)row)];
            }
        }

        double windowSec = cfg.WindowSeconds;
        double cutoff = deathTime - windowSec;

        List<DamageSample> windowSamples = [];
        for (int i = 0; i < rawSamples.Count; i++)
        {
            if (rawSamples[i].Timestamp >= cutoff - 0.001 && rawSamples[i].Timestamp <= deathTime + 0.001)
                windowSamples.Add(rawSamples[i]);
        }

        var (effects, rawBuffIds) = ResolveEffects(buffRowsCopy, ignite, chill, freeze, shock, bleeding, poisonStacks);

        long sumPhys = sums.Physical, sumFire = sums.Fire, sumCold = sums.Cold, sumLight = sums.Lightning, sumChaos = sums.Chaos;
        long totalDmg = sums.Damage;
        var timeline = new List<DeathTimelineEvent>(windowSamples.Count + 1);

        for (int i = 0; i < windowSamples.Count; i++)
        {
            var s = windowSamples[i];
            long p = s.TakenPhys, f = s.TakenFire, c = s.TakenCold, l = s.TakenLightning, ch = s.TakenChaos;
            long eventDmg = s.TotalDamage;

            double offset = Math.Round(Math.Min(0.0, s.Timestamp - deathTime), 4);
            string kindStr = s.Kind switch
            {
                DamageSampleKind.Hit => "hit",
                DamageSampleKind.Dot => "dot",
                _ => "self",
            };

            string source = s.Kind switch
            {
                DamageSampleKind.Hit => ResolveMonsterName(s.Attacker),
                DamageSampleKind.Dot => ResolveDotSourceLabel(s.DotType, ignite, bleeding, poisonStacks, rawBuffIds,
                    igniteReflected, bleedReflected, reflectedPoisonStacks),
                DamageSampleKind.Self => s.Attacker is not null ? ResolveMonsterName(s.Attacker) : SelfDamageSourceLabel,
                _ => SelfDamageSourceLabel,
            };

            var skill = s.Kind switch
            {
                DamageSampleKind.Hit => ResolveSkill(s),
                DamageSampleKind.Self when (s.AttackFlags & FlagReflected) != 0 => new SkillLabel("Reflected Damage", "Отражённый урон"),
                DamageSampleKind.Self when s.Attacker is not null => new SkillLabel("Self-damage", "Самоурон"),
                _ => new SkillLabel("", null),
            };
            string style = s.Kind switch
            {
                DamageSampleKind.Hit => ResolveAttackStyle(s.AttackFlags),
                DamageSampleKind.Dot => "DoT",
                DamageSampleKind.Self => (s.AttackFlags & FlagReflected) != 0 ? "Reflect" : "Self",
                _ => "Self",
            };

            timeline.Add(new DeathTimelineEvent(
                OffsetSeconds: offset,
                Kind: kindStr,
                Source: source,
                SkillName: skill.En,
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
                WardAfter: s.WardAfter,
                Incoming: s.Kind is DamageSampleKind.Hit or DamageSampleKind.Self ? SumPacket(s.InPhys, s.InFire, s.InCold, s.InLightning, s.InChaos) : null,
                Taken: SumPacket(p, f, c, l, ch),
                PreTick: s.Kind == DamageSampleKind.Dot,
                SkillNameRu: skill.Ru));
        }

        DeathKillerInfo killingBlow;
        // HP is post-payment for hits, pre-payment for DoT. Never use the sum of
        // earlier bucket ticks to explain the final drop. Chaos can bypass ES.
        int lethal = windowSamples.FindLastIndex(static s => s.Kind is DamageSampleKind.Hit or DamageSampleKind.Self && s.LifeAfter == 0);
        if (lethal < 0)
            lethal = windowSamples.FindLastIndex(s => s.Kind == DamageSampleKind.Dot && s.Timestamp == dotAt
                && (s.LifeAfter == 0 || (aliveAt <= dotAt
                    && dotDamage >= ResourceLoss(s.LifeAfter, s.EsAfter, player.EnergyShield.Current))));
        bool hasRecentLethalSample = lethal >= 0 && deathTime - windowSamples[lethal].Timestamp <= 1;
        // The setter retains the value immediately before a 0 transition, even if
        // the first hit in the area bypassed every damage hook. Another 0 write can
        // overwrite PreviousLife, so fall back to the recent live sample.
        bool fresh = deathTime - aliveAt is >= 0 and <= 1;
        uint finalLife = player.PreviousLife > 0 ? player.PreviousLife : fresh ? aliveLife : 0;
        bool unexplained = !hasRecentLethalSample && player.PlayerLife == 0 && finalLife > 0;

        if (!hasRecentLethalSample && context.Cause != DeathCause.Unspecified)
        {
            var causeLabel = ResolveDeathCauseLabel(context.Cause);
            long causeLoss = player.PlayerLife == 0 && finalLife > 0
                ? ResourceLoss(finalLife, fresh ? aliveEs : 0, player.EnergyShield.Current)
                : 0;
            killingBlow = new DeathKillerInfo(
                SourceKind: "self",
                Name: SelfDamageSourceLabel,
                Rarity: "",
                Level: 0,
                SkillName: causeLabel.En,
                AttackStyle: "Mechanic",
                Crit: false,
                Blocked: false,
                Damage: causeLoss,
                Mods: [],
                SkillNameRu: causeLabel.Ru);

            timeline.Add(new DeathTimelineEvent(
                OffsetSeconds: 0.0,
                Kind: "self",
                Source: SelfDamageSourceLabel,
                SkillName: causeLabel.En,
                AttackStyle: "Mechanic",
                Damage: causeLoss,
                Physical: 0,
                Fire: 0,
                Cold: 0,
                Lightning: 0,
                Chaos: 0,
                Crit: false,
                Blocked: false,
                Ticks: 1,
                LifeAfter: 0,
                EsAfter: player.EnergyShield.Current,
                WardAfter: 0,
                SkillNameRu: causeLabel.Ru));
        }
        else if (unexplained)
        {
            (killingBlow, var missing) = MissingDamage(finalLife, fresh ? aliveEs : 0, player.EnergyShield.Current,
                recentAttacker is null ? null : ResolveMonsterName(recentAttacker));
            timeline.Add(missing);
        }
        else if (!hasRecentLethalSample)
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
            var last = windowSamples[lethal];
            var lastEvt = timeline[lethal];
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
                    Mods: ResolveMonsterMods(last.Attacker),
                    SkillNameRu: lastEvt.SkillNameRu,
                    Effects: KillerEffects(player.Area, last.Attacker));
            }
            else if (last.Kind == DamageSampleKind.Self)
            {
                killingBlow = new DeathKillerInfo(
                    SourceKind: "self",
                    Name: lastEvt.Source,
                    Rarity: last.Attacker is not null ? ResolveRarityName(last.AttackerRarity) : "",
                    Level: last.Attacker is not null ? last.AttackerLevel : 0,
                    SkillName: lastEvt.SkillName,
                    AttackStyle: lastEvt.AttackStyle,
                    Crit: false,
                    Blocked: false,
                    Damage: lastEvt.Damage,
                    Mods: last.Attacker is not null ? ResolveMonsterMods(last.Attacker) : [],
                    SkillNameRu: lastEvt.SkillNameRu,
                    Effects: last.Attacker is not null ? KillerEffects(player.Area, last.Attacker) : null);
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
            Physical: sumPhys,
            Fire: sumFire,
            Cold: sumCold,
            Lightning: sumLight,
            Chaos: sumChaos,
            Total: breakdownTotal,
            PhysicalPct: Pct(sumPhys),
            FirePct: Pct(sumFire),
            ColdPct: Pct(sumCold),
            LightningPct: Pct(sumLight),
            ChaosPct: Pct(sumChaos));

        // The DoT callback precedes payment. Read final resource balances at death.
        int physicalHit = hasRecentLethalSample && windowSamples[lethal].Kind is DamageSampleKind.Hit or DamageSampleKind.Self
            ? (int)Math.Min(int.MaxValue, windowSamples[lethal].InPhys) : 0;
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
            SpellBlock: defStruct.SpellBlock,
            Life: player.PlayerLife, Es: player.EnergyShield.Current, Ward: player.Ward.Current,
            Mana: player.PlayerMana, MaxMana: defStruct.MaxMana,
            LowLife: defStruct.LowLife, LowMana: defStruct.MaxMana > 0 && 2L * player.PlayerMana <= defStruct.MaxMana,
            SpellSuppressionEffect: defStruct.SpellSuppressionEffect, Fortification: defStruct.Fortification,
            Endurance: defStruct.Endurance, Frenzy: defStruct.Frenzy, Power: defStruct.Power,
            ArmourPdrEstimate: physicalHit > 0 ? DamageModel.ArmourReduction(defStruct.Armour, physicalHit) : null);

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

        int evicted = Math.Max(0, sums.Events - windowSamples.Count);
        if (timeline.Count > PlayerDamageRing.Capacity)
        {
            int omitted = timeline.Count - PlayerDamageRing.Capacity;
            timeline.RemoveRange(0, omitted);
            evicted += omitted;
        }
        var attacker = hasRecentLethalSample ? windowSamples[lethal].Attacker : recentAttacker;
        var contextAtDeath = CaptureContext(player, attacker);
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
            TotalDamageTaken: totalDmg,
            KillingBlow: killingBlow,
            Breakdown: breakdown,
            ActiveDebuffs: NegativeNames(effects),
            Defences: defences,
            Timeline: timeline,
            ShadowBanned: shadowBanned,
            Effects: effects,
            MapMods: ResolveMapMods(player))
        {
            Truncated = evicted != 0,
            EvictedEvents = evicted,
            ObservedSeconds = sums.Events == 0 ? 0 : Math.Round(Math.Clamp(deathTime - sums.First, 0, windowSec), 4),
            DetailSeconds = timeline.Count == 0 ? 0 : Math.Clamp(-timeline[0].OffsetSeconds, 0, windowSec),
            IsMirage = contextAtDeath.IsMirage,
            WishId = contextAtDeath.WishId,
            Modifiers = contextAtDeath.Modifiers,
            Pro = sums.ToPro(attackers, ailments, ignite, bleeding, poisonStacks),
        };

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

    (bool IsMirage, string? WishId, DeathModifiers? Modifiers) CaptureContext(Player player, SpawnedMonster? killer)
    {
        MirageRestoredEngine.MirageRunState? run = null;
        var instance = player.Instance;
        if (instance is not null) Mirage?.TryGetMirageRun(instance, out run);
        bool copy = run != null || MirageRestoredEngine.IsRecreatedMirageStats(instance?.KeptAreaStats)
            || instance?.ContentState.ContainsKey(MirageRestoredEngine.RealmKey) == true
            || Mirage?.IsRecreatedMirage(player) == true;
        double? hp = killer == null ? null : Difficulty?.AppliedLifeRatio(killer);
        int? damage = null, speed = null;
        if (killer != null && killer.TemporaryStats.TryGetValue(MonsterDifficultyEngine.TempStatsKey, out var applied))
        {
            damage = applied.GetValueOrDefault(Stat.DamagePlusPct);
            speed = applied.GetValueOrDefault(Stat.AttackAndCastSpeedPlusPct);
        }
        if (!copy && hp == null && damage == null) return (false, null, null);
        var cfg = _state.Current.EffectiveMirageRestored;
        double? sigil = run is null ? null : run.Wish?.ScalesWithEffect == true
            ? MirageRestoredEngine.ComputeSigilEffectMultiplier(cfg, run.ActiveSigil, run.Wish) : 1d;
        return (copy, run?.Wish?.Id, new DeathModifiers(run?.ActiveSigil.ToString(), run?.EffectiveSigil.ToString(),
            sigil, copy && cfg.Enabled ? cfg.RewardMultiplier : null, hp, damage, speed, killer?.MaxLife));
    }

    static long ResourceLoss(uint life, uint es, uint remainingEs) =>
        (long)life + Math.Max(0L, (long)es - remainingEs);

    // This is a resource delta, not a measured damage packet. Do not add it to
    // TotalDamageTaken or the typed breakdown, or attribute it to a nearby monster.
    static (DeathKillerInfo, DeathTimelineEvent) MissingDamage(uint life, uint es, uint remainingEs, string? attacker)
    {
        long loss = ResourceLoss(life, es, remainingEs);
        return (new("untracked", UntrackedLabel, "", 0, "", "", false, false, loss, []),
            new(0, "untracked", UntrackedLabel, "", "", loss, 0, 0, 0, 0, 0, false, false, 1,
                0, remainingEs, 0, LastAttacker: attacker));
    }

    // Project old cards without changing persisted events. Mark only uninterrupted,
    // small, stable series; keep every bucket for expansion and the final tick separate.
    internal static DeathRecapEntry ForDisplay(DeathRecapEntry entry)
    {
        var events = entry.Timeline;
        var killer = entry.KillingBlow;
        if (events.Count == 0) return entry;
        var last = events[^1];
        if (killer.SourceKind == "dot" && last is { Kind: "dot", PreTick: true, LifeAfter: > 0 }
            && last.OffsetSeconds >= -1)
        {
            long observed = 0;
            for (int i = events.Count - 1; i >= 0 && events[i].OffsetSeconds == last.OffsetSeconds; i--)
                if (events[i].Kind == "dot") observed += events[i].Damage;
            uint remainingEs = entry.Defences.Es ?? last.EsAfter;
            if (ResourceLoss(last.LifeAfter, last.EsAfter, remainingEs) > observed)
            {
                (killer, var missing) = MissingDamage(last.LifeAfter, last.EsAfter, remainingEs, null);
                events = [.. events, missing];
            }
        }
        DeathTimelineEvent[]? marked = null;
        for (int start = 0; start < events.Count - 1;)
        {
            var first = events[start];
            int end = start + 1;
            if (first.Kind == "dot" && first.PreTick && first.Damage <= Math.Max(1, first.LifeAfter / 10))
            {
                long tolerance = Math.Max(5, first.LifeAfter / 50);
                while (end < events.Count - 1 && events[end] is { Kind: "dot", PreTick: true } next
                    && next.Source == first.Source && next.OffsetSeconds - events[end - 1].OffsetSeconds <= 0.75
                    && next.Damage <= Math.Max(1, first.LifeAfter / 10)
                    && Math.Abs((long)next.LifeAfter - first.LifeAfter) <= tolerance
                    && Math.Abs((long)next.EsAfter - first.EsAfter) <= tolerance)
                    end++;
                if (end - start >= 3)
                {
                    marked ??= events.ToArray();
                    marked[start] = first with { DotRunLength = end - start };
                }
            }
            start = end;
        }
        return marked is null && ReferenceEquals(events, entry.Timeline) ? entry
            : entry with { KillingBlow = killer, Timeline = marked ?? events };
    }

    // A cursor always points into the already filtered, visible stream. An expired
    // cursor returns no rows and tells the client to reload the newest page.
    sealed class PageCursor(string? cursor, int limit)
    {
        readonly int _limit = Math.Clamp(limit, 1, 500);
        bool _waiting = !string.IsNullOrEmpty(cursor);
        string? _last;
        int _sent;
        public int Matches { get; private set; }
        public bool Expired => _waiting;
        public string? Next { get; private set; }

        public bool Take(string id)
        {
            Matches++;
            if (_waiting)
            {
                if (id == cursor) _waiting = false;
                return false;
            }
            if (_sent >= _limit) { Next = _last; return false; }
            _sent++;
            _last = id;
            return true;
        }
    }

    public DeathRecapQueryResult<DeathRecapEntry> QueryAdmin(
        long? sinceVersion = null,
        string? league = null,
        string? query = null,
        string? cursor = null,
        int limit = 500)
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
        var page = new PageCursor(cursor, limit);
        var filtered = new List<DeathRecapEntry>(Math.Clamp(limit, 0, snapshot.Count));
        var leagues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < snapshot.Count; i++)
        {
            var raw = snapshot[i];
            if (!string.IsNullOrWhiteSpace(raw.League))
                leagues.Add(raw.League);

            if (q.Length > 0) raw = ForDisplay(raw);
            if (!MatchesFilters(raw.League, raw.Character, raw.Account, raw.AreaName, raw.KillingBlow.Name, lg, "", q)
                || !page.Take(raw.Id)) continue;
            bool sb = IsEntryShadowBanned(raw);
            var item = sb == raw.ShadowBanned ? raw : raw with { ShadowBanned = sb };
            filtered.Add(q.Length > 0 ? item : ForDisplay(item));
        }

        return new DeathRecapQueryResult<DeathRecapEntry>(
            Version: version,
            Changed: true,
            Entries: filtered,
            TotalCount: snapshot.Count,
            Leagues: [.. leagues.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)],
            MatchCount: page.Matches, NextCursor: page.Next, CursorExpired: page.Expired);
    }

    public DeathRecapQueryResult<PublicDeathRecapEntry> QueryPortal(
        long? sinceVersion = null,
        string? league = null,
        string? character = null,
        string? query = null,
        string? cursor = null,
        int limit = 500)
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

        var page = new PageCursor(cursor, limit);
        var filtered = new List<PublicDeathRecapEntry>(Math.Clamp(limit, 0, snapshot.Count));
        var leagues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int visibleTotal = 0;

        for (int i = 0; i < snapshot.Count; i++)
        {
            var raw = snapshot[i];
            if (IsEntryShadowBanned(raw))
                continue;

            if (q.Length > 0) raw = ForDisplay(raw);
            visibleTotal++;
            if (!string.IsNullOrWhiteSpace(raw.League))
                leagues.Add(raw.League);

            string? publicAcc = cfg.MaskAccountNames ? null : raw.Account;
            string publicChar = cfg.MaskCharacterNames ? MaskIdentifier(raw.Character, "Exile") : raw.Character;

            if (!MatchesFilters(raw.League, publicChar, publicAcc ?? "", raw.AreaName, raw.KillingBlow.Name, lg, ch, q)
                || !page.Take(raw.Id)) continue;
            if (q.Length == 0) raw = ForDisplay(raw);

            bool combat = cfg.PortalDetail != "summary";
            bool full = cfg.PortalDetail == "full";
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
                WindowSeconds: combat ? raw.WindowSeconds : null,
                TotalDamageTaken: raw.TotalDamageTaken,
                KillingBlow: !combat ? new { raw.KillingBlow.Name }
                    : full ? raw.KillingBlow : raw.KillingBlow with { Mods = null, Effects = null },
                Breakdown: combat ? raw.Breakdown : null,
                Defences: combat ? raw.Defences : null,
                Timeline: combat ? raw.Timeline : null,
                Effects: combat ? raw.Effects : null,
                MapMods: full ? raw.MapMods : null)
            {
                Truncated = combat ? raw.Truncated : null,
                EvictedEvents = combat ? raw.EvictedEvents : null,
                ObservedSeconds = combat ? raw.ObservedSeconds : null,
                DetailSeconds = combat ? raw.DetailSeconds : null,
                IsMirage = raw.IsMirage,
                WishId = combat ? raw.WishId : null,
                Modifiers = combat ? raw.Modifiers : null,
            });
        }

        return new DeathRecapQueryResult<PublicDeathRecapEntry>(
            Version: version,
            Changed: true,
            Entries: filtered,
            TotalCount: visibleTotal,
            Leagues: [.. leagues.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)],
            MatchCount: page.Matches, NextCursor: page.Next, CursorExpired: page.Expired);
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
        if (_state.Current.EffectiveSandbox.PrivateAccount(account)) return true;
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
        // A delayed death notification can arrive several frames after the transition.
        // Ignore a previous life's clock stamp if every event is from a later time base.
        if (player.PlayerLife == 0 && player.LastLifeEndedAt is double ended && double.IsFinite(ended)
            && (samples.Count == 0 || samples[0].Timestamp <= ended + .001))
            return ended;
        double areaTime = SafeAreaTime(player);
        double best = hasLethalSnap && double.IsFinite(lethalSnapAt) ? lethalSnapAt : double.NegativeInfinity;
        if (samples.Count > 0 && double.IsFinite(samples[^1].Timestamp))
            best = Math.Max(best, samples[^1].Timestamp);
        if (double.IsFinite(areaTime))
            best = Math.Max(best, areaTime);
        return double.IsFinite(best) ? best : 0.0;
    }

    internal static (string En, string Ru) ResolveDeathCauseLabel(DeathCause cause) => cause switch
    {
        DeathCause.ExpiredOffering => ("Expired Death Offering", "Истёкшее Подношение смерти"),
        DeathCause.LinkedTargetDied => ("Linked Target Died", "Смерть связанной цели"),
        DeathCause.LifeLostOnKill => ("Life Lost on Kill", "Потеря здоровья при убийстве"),
        DeathCause.LifeLostOnCriticalStrike => ("Life Lost on Critical Strike", "Потеря здоровья при критическом ударе"),
        DeathCause.EssenceDrain => ("Essence Drain (Life Cost)", "Похищение сущности (цена здоровья)"),
        DeathCause.PetrifiedBlood => ("Petrified Blood", "Окаменевшая кровь"),
        DeathCause.DarkEffigy => ("Dark Effigy", "Тёмное изваяние"),
        DeathCause.DelveDarkness => ("Delve Darkness", "Тьма Спуска"),
        DeathCause.Drowned => ("Drowned (Fathomless Depths)", "Утопление (Бездонные глубины)"),
        DeathCause.ValdoTimer => ("Valdo's Map Lethal Timer", "Летальный таймер карты Вальдо"),
        DeathCause.ObaCorruption => ("Oba's Cursed Trove", "Проклятая сокровищница Обы"),
        _ => (cause.ToString(), cause.ToString()),
    };

    internal static string ResolveDotSourceLabel(
        DamageType type,
        bool ignite,
        bool bleeding,
        int poisonStacks,
        HashSet<string> rawBuffIds,
        bool igniteReflected = false,
        bool bleedReflected = false,
        int reflectedPoisonStacks = 0)
    {
        switch (type)
        {
            case DamageType.Fire:
                if (ignite) return igniteReflected ? "Reflected Ignite (Fire DoT)" : "Ignite (Fire DoT)";
                foreach (var id in rawBuffIds)
                {
                    if (id.Contains("righteous_fire", StringComparison.OrdinalIgnoreCase)) return "Righteous Fire (Fire DoT)";
                    if (id.Contains("burning", StringComparison.OrdinalIgnoreCase)) return "Burning Ground (Fire DoT)";
                }
                return "Fire DoT";
            case DamageType.Physical:
                if (bleeding) return bleedReflected ? "Reflected Bleed (Physical DoT)" : "Bleed (Physical DoT)";
                foreach (var id in rawBuffIds)
                {
                    if (id.Contains("corrupted_blood", StringComparison.OrdinalIgnoreCase)) return "Corrupted Blood (Physical DoT)";
                }
                return "Physical DoT";
            case DamageType.Chaos:
                if (poisonStacks > 0)
                {
                    if (reflectedPoisonStacks <= 0)
                        return poisonStacks > 1 ? $"Poison ({poisonStacks}x, Chaos DoT)" : "Poison (Chaos DoT)";
                    if (reflectedPoisonStacks >= poisonStacks)
                        return poisonStacks > 1 ? $"Reflected Poison ({poisonStacks}x, Chaos DoT)" : "Reflected Poison (Chaos DoT)";
                    return $"Poison ({poisonStacks}x, {reflectedPoisonStacks}x reflected, Chaos DoT)";
                }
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

    static long SumPacket(long p, long f, long c, long l, long ch) =>
        p + f + c + l + ch;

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
        string? mapName = CurrentMap(player)?.Area.Name;
        if (!string.IsNullOrWhiteSpace(mapName) && mapName != "0") return mapName.Trim();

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
        int mapLvl = CurrentMap(player)?.Area.Level ?? 0;
        if (mapLvl > 0) return mapLvl;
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
                            if (string.IsNullOrWhiteSpace(name) || name == "0") name = null;
                        }
                        if (string.IsNullOrWhiteSpace(name))
                            name = row.TextOrNull("Id");
                        if (!string.IsNullOrWhiteSpace(name))
                            map[row.Index] = CleanMonsterSkillName(FormatIdentifier(name));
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

    int _flushScheduled;
    void ScheduleFlush()
    {
        // Bound the delay from the first dirty event even during a long burst.
        if (Volatile.Read(ref _disposed) != 0 || Interlocked.Exchange(ref _flushScheduled, 1) != 0) return;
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
                BalanceJsonFile.Write(_historyFilePath, new PersistedDeathRecap(2, ver, copy), JsonOptions, _log);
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
                    _entries.AddLast(UpgradeHistory(e));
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
        Mirage = null;
        Difficulty = null;
        lock (_gate)
        {
            _incomingSub?.Dispose();
            _attackerSub?.Dispose();
            _depletedSub?.Dispose();
            _diedSub?.Dispose();
            _hitReceivedSub?.Dispose();
            _hitReceivedSub = null;
            _monsterHitSub?.Dispose();
            _monsterHitSub = null;
            _selfHitSub?.Dispose();
            _selfHitSub = null;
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
            _recapCommand?.Dispose();
            _recapCommand = null;
        }
        try { _flushTimer.Dispose(); } catch { }
        FlushIfDirty();
    }
}
