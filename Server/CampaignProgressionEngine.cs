using System.Globalization;
using System.Reflection;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace BalanceStudio;

/// <summary>
/// Module B (Campaign Acts 1-10, Kitava penalty, death penalty, bonus character & Atlas skill points)
/// and Module C (Paragon Super-Levels 101..120).
/// </summary>
public sealed partial class CampaignProgressionEngine : IDisposable
{
    const string PassiveBonusKey = "bs.passives.bonus.v1";
    const string RefundBonusKey = "bs.campaign.refund.v1";
    const string AtlasBonusKey = "bs.atlas.bonus.v1";
    const string ParagonStateKey = "bs.paragon.v1";

    public sealed record ParagonProgress(int Level, ulong Xp, ulong TotalXp);
    sealed record PassiveBonusState(int GrantedTotal);
    sealed record RefundBonusState(int GrantedNewChar, int GrantedFlat);
    sealed record AtlasBonusState(int GrantedBonus);

    readonly BalanceStudioState _state;
    internal QuestGemsAllClassesEngine QuestGems { get; }
    readonly SystemSettingsCoordinator _settingsCoordinator;
    readonly Action<string> _log;
    MethodInfo? _expectedAtlasPointsMethod;
    bool _atlasMethodLookedUp;
    readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, int> _startingRefunds = new();
    int _disposed;

    public CampaignProgressionEngine(
        BalanceStudioState state,
        SystemSettingsCoordinator settingsCoordinator,
        Action<string> log)
    {
        _state = state;
        QuestGems = new(log);
        _settingsCoordinator = settingsCoordinator;
        _log = log;
    }

    internal bool IsRegistered { get; private set; }

    readonly List<IDisposable> _subs = [];

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        IsRegistered = true;
        _ownerId = ownerId;
        _state.DifficultyChanged += SyncAll;
        _state.FastCampaignChanged += SyncFastCampaign;
        _state.V14Changed += SyncAll;
        _subs.Add(GameEvents.Experience.Add(ownerId, OnExperience));
        SyncFastCampaign();
        _subs.Add(GameEvents.Drops.Add(ownerId, OnDrops));
        _subs.Add(GameEvents.PlayerStatSources.Add(ownerId, new HookGuard("campaign.PlayerStatSources", _log).Stats(OnPlayerStatSources)));
        _subs.Add(GameEvents.DeathPenaltyPct.Add(ownerId, OnDeathPenaltyPct));
        _subs.Add(GameEvents.CharacterCreated.Add(ownerId, OnCharacterCreated));
        _subs.Add(GameEvents.PlayerEntered.Add(ownerId, OnPlayerEntered));
        _subs.Add(GameEvents.MapCompleted.Add(ownerId, OnMapCompleted));
        var objectiveGuard = new HookGuard("campaign.MapObjectiveCompleted", _log);
        _subs.Add(GameEvents.MapObjectiveCompleted.Add(ownerId, async (player, objective) =>
        {
            try { await OnMapObjectiveCompleted(player, objective); }
            catch (Exception ex) { objectiveGuard.Report(ex); }
        }));
        _subs.Add(GameEvents.Kill.Add(ownerId, new HookGuard("campaign.Kill", _log).Wrap<KillContext>(OnKill)));
        _subs.Add(GameEvents.CharacterAtRest.Add(ownerId, OnCharacterAtRest));
        _paragonTimer = new Timer(_ => FlushParagon(), null, 5000, 5000);
        SyncAll();
    }

    public void SyncAll()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        QuestGems.SetEnabled(_state.Current.Difficulty.Campaign is { Enabled: true, QuestGemsAllClasses: true });
        SyncCampaignSystemSettings(_state.Current, _settingsCoordinator);
    }

    internal static void SyncCampaignSystemSettings(
        BalanceSnapshot snapshot,
        SystemSettingsCoordinator settingsCoordinator,
        ProgressionSyncConfig? progressionOverride = null,
        bool omitProgression = false)
    {
        var cfg = snapshot.Difficulty.Campaign;
        var prog = omitProgression
            ? ProgressionSyncConfig.Default
            : progressionOverride ?? ProgressionSyncConfig.ReadFromV14(snapshot.EffectiveV14);

        var overrides = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var multipliers = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        if (cfg.Enabled)
        {
            if (Math.Abs(cfg.CampaignChestDensityMultiplier - 1.0) > 1e-6)
                multipliers["campaign_chest_density_multiplier"] = cfg.CampaignChestDensityMultiplier;
            if (cfg.DisableCampaignDoors)
                overrides["campaign_doors_enabled"] = 0.0;
            if (cfg.DisableDropLevelPenalty)
                overrides["drop_penalty_enabled"] = 0.0;
            if (cfg.CampaignCardChancePct is double cardPct)
                overrides["drop_campaign_card_chance_pct"] = cardPct;
            if (Math.Abs(cfg.CampaignMapDropMultiplier - 1.0) > 1e-6)
                multipliers["drop_campaign_map_chance_multiplier"] = cfg.CampaignMapDropMultiplier;
        }

        if (prog.Enabled)
        {
            if (prog.DropPenaltyLevelOffset is int offset)
                overrides["drop_penalty_level_offset"] = offset;
            if (prog.DropPenaltyPerLevelPct is double perLevelPct)
                overrides["drop_penalty_per_level_pct"] = perLevelPct;
            if (prog.DropPenaltyCharacterLevelCap is int levelCap)
                overrides["drop_penalty_character_level_cap"] = levelCap;
        }

        if (overrides.Count == 0 && multipliers.Count == 0)
            settingsCoordinator.ClearLayer("campaign");
        else
            settingsCoordinator.SetLayer("campaign", overrides, multipliers);
    }

    /// <summary>
    /// Refreshes stats, bonus passive points, and bonus Atlas points for all currently online players
    /// after admin saves or resets Difficulty & Campaign settings.
    /// </summary>
    public async Task RefreshOnlinePlayersAsync(bool progression = true)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        SourceRevisionClock.Bump();
        foreach (var player in Program.InGame.Keys.ToList())
        {
            if (player.Closed || player.LeavingArea || !player.Connection.PlayerSent)
                continue;
            try
            {
                // Balance Studio may be listed in only some of the running leagues.
                if (!GameEvents.Experience.Subscribers(player).Any(h => h.Owner == _ownerId)) continue;
                if (progression)
                    await SyncPlayerProgressionAsync(player, grantWaypoints: false);
                Game.InvalidatePlayerStatSources(player);
                await Game.SendPlayerStatSnapshot(player, () => Game.PlayerStatsOffFrames(player), null);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
            catch (Exception ex)
            {
                _log($"[campaign] refresh player failed: {ex.Message}");
            }
        }
    }

    // WorldAreas.Act alone also labels Labyrinth, Heist and test layouts as early acts.
    // The story uses part_act_zone IDs. Side areas use a different prefix.
    internal static bool IsActAreaId(string? id)
    {
        if (id is null) return false;
        if (id == "3_3_8_4" || id.StartsWith("1_SideArea", StringComparison.Ordinal)) return true;
        if (id.Length < 5 || id[1] != '_') return false;
        return id[0] == '1' && id[2] is >= '1' and <= '5' && id[3] == '_'
            || id[0] == '2' && id[2] is >= '6' and <= '9' && id[3] == '_'
            || id.StartsWith("2_10_", StringComparison.Ordinal);
    }

    internal static bool IsCampaignArea(Player player) =>
        IsActAreaId(player.Layout?.Id) && Game.MapRunOf(player) is null;

    void OnExperience(ExperienceGain gain)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var snapshot = _state.Current;
        var camp = snapshot.Difficulty.Campaign;
        var fast = snapshot.FastCampaign;
        double acts = camp.Enabled ? camp.ActsXpMultiplier : 1;
        int multiplier = fast.Enabled && fast.Experience > 1 && !OriginalFastCampaignActive
            && InFastCampaignArea(gain.Player) ? fast.Experience : 1;
        if (acts != 1 && !IsCampaignArea(gain.Player)) acts = 1;
        if (acts != 1 || multiplier != 1)
            gain.Experience = ScaleKillXp(gain.Experience, acts, multiplier);
    }

    void OnDrops(DropRoll roll)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.Difficulty.Campaign;
        if (!cfg.Enabled) return;
        if (!IsCampaignArea(roll.Player)) return;

        if (Math.Abs(cfg.ActsLootQuantityMultiplier - 1.0) > 1e-6)
            roll.Quantity *= cfg.ActsLootQuantityMultiplier;
        if (Math.Abs(cfg.ActsLootRarityMultiplier - 1.0) > 1e-6)
            roll.Rarity *= cfg.ActsLootRarityMultiplier;
    }

    Dictionary<uint, int> OnPlayerStatSources(Player player, Dictionary<uint, int> sources)
    {
        if (Volatile.Read(ref _disposed) != 0) return sources;
        var snapshot = _state.Current;
        var diff = snapshot.Difficulty;

        // 0) Fast Campaign movement speed must live in PlayerStatSources:
        //    PlayerStatStep.ClassAttributes overwrites Stat.MovementVelocityPlusPct from pools built off Sources.
        var fast = snapshot.FastCampaign;
        if (fast.Enabled && fast.Speed > 0 && !OriginalFastCampaignActive && InFastCampaignArea(player))
        {
            sources[Stat.BaseMovementVelocityPlusPct] = ActorScale.Saturate(
                (long)sources.GetValueOrDefault(Stat.BaseMovementVelocityPlusPct) + fast.Speed);
        }

        // Resolve save-backed progress before applying any changes to the caller's dictionary.
        var pg = diff.Paragon;
        int pLvl = pg.AnyActive ? Math.Min(LoadParagon(player).Level, Math.Max(0, pg.MaxLevel - 100)) : 0;

        // 1) Kitava resistance penalty compensation (visible in C character sheet)
        var camp = diff.Campaign;
        if (camp.Enabled && !string.Equals(camp.KitavaPenaltyMode, "vanilla", StringComparison.OrdinalIgnoreCase))
        {
            int penalty = Game.ResistancePenalty(player); // 0, -30, or -60
            if (penalty < 0)
            {
                int absPenalty = -penalty;
                int comp = camp.KitavaPenaltyMode.ToLowerInvariant() switch
                {
                    "half" => absPenalty / 2,
                    "none" => absPenalty,
                    "custom" => Math.Clamp(camp.KitavaCustomCompensationPct, 0, absPenalty),
                    _ => 0,
                };
                if (comp > 0)
                {
                    sources[Stat.BaseResistAllElementsPct] = sources.GetValueOrDefault(Stat.BaseResistAllElementsPct) + comp;
                    sources[Stat.BaseChaosDamageResistancePct] = sources.GetValueOrDefault(Stat.BaseChaosDamageResistancePct) + comp;
                }
            }
        }

        // 2) Paragon stat bonuses
        if (pLvl > 0)
        {
            if (pg.FlatLifePerLevel > 0)
                sources[Stat.BaseMaximumLife] = sources.GetValueOrDefault(Stat.BaseMaximumLife) + pLvl * pg.FlatLifePerLevel;
            if (pg.AllAttributesPerLevel > 0)
                sources[Stat.AdditionalAllAttributes] = sources.GetValueOrDefault(Stat.AdditionalAllAttributes) + pLvl * pg.AllAttributesPerLevel;
            if (pg.IiqPctPerLevel > 0)
                sources[Stat.ItemFoundQuantityPlusPct] = sources.GetValueOrDefault(Stat.ItemFoundQuantityPlusPct) + pLvl * pg.IiqPctPerLevel;
        }

        return sources;
    }

    Task<decimal> OnDeathPenaltyPct(Player player, decimal currentPercent)
    {
        if (Volatile.Read(ref _disposed) != 0) return Task.FromResult(currentPercent);
        var cfg = _state.Current.Difficulty.Campaign;
        if (!cfg.Enabled) return Task.FromResult(currentPercent);

        string? id = player.Layout?.Id;
        bool isMap = Game.MapRunOf(player) is not null || ServerLevels.IsMapArea(id ?? "");
        if (isMap && cfg.DeathPenaltyMapsPct is double mapPct)
            return Task.FromResult((decimal)Math.Clamp(mapPct, 0.0, 20.0));
        if (!isMap && IsActAreaId(id) && cfg.DeathPenaltyActsPct is double actPct)
            return Task.FromResult((decimal)Math.Clamp(actPct, 0.0, 20.0));

        return Task.FromResult(currentPercent);
    }

    Task OnCharacterCreated(CharacterCreatedContext ctx)
    {
        if (Volatile.Read(ref _disposed) != 0) return Task.CompletedTask;
        var cfg = _state.Current.Difficulty.Campaign;
        if (!cfg.Enabled) return Task.CompletedTask;

        if (cfg.NewCharacterBonusRefundPoints > 0)
            _startingRefunds[ctx.CharacterId] = cfg.NewCharacterBonusRefundPoints;

        if (cfg.NewCharacterStartingLevel > 1)
        {
            int cur = ctx.StartingLevel ?? 1;
            if (cfg.NewCharacterStartingLevel > cur)
                ctx.StartingLevel = Math.Clamp(cfg.NewCharacterStartingLevel, 1, 100);
        }

        return Task.CompletedTask;
    }

    async Task OnPlayerEntered(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        await RefreshFastCampaignAreaAsync(player);
        await SyncPlayerProgressionAsync(player, grantWaypoints: true);
    }

    async Task OnMapCompleted(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        await SyncAtlasBonusPointsAsync(player);
    }

    async Task OnMapObjectiveCompleted(Player player, string _)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        await SyncAtlasBonusPointsAsync(player);
    }

    async Task SyncPlayerProgressionAsync(Player player, bool grantWaypoints)
    {
        var diff = _state.Current.Difficulty;
        var camp = diff.Campaign;

        if (grantWaypoints && camp.Enabled && camp.AutoUnlockCampaignWaypoints)
        {
            try
            {
                var wpAreas = SkipCampaignService.ResolveAllCampaignWaypoints()
                    .Where(id => IsActAreaId(id) || id == WaypointCatalog.LabyrinthPlaza).ToList();
                if (wpAreas.Count > 0)
                    await Program.WorldOf(Program.PlayerOf(player)).GrantWaypointsAsync(wpAreas, "balance-studio campaign waypoints");
            }
            catch (Exception ex)
            {
                _log($"[campaign] waypoint grant failed: {ex.Message}");
            }
        }

        await SyncCharacterRefundPointsAsync(player, camp);
        await SyncCharacterPassivePointsAsync(player);
        await SyncAtlasBonusPointsAsync(player);
    }

    async Task SyncCharacterRefundPointsAsync(Player player, CampaignProgressionConfig camp)
    {
        var world = Program.WorldOf(Program.PlayerOf(player));
        var charData = world.CharacterData;
        var prev = LoadJson<RefundBonusState>(charData, RefundBonusKey) ?? new RefundBonusState(0, 0);

        // A settings refresh must not issue a creation reward to existing characters.
        int wantNewChar = prev.GrantedNewChar;
        if (player.Character.Id is Guid id && _startingRefunds.TryRemove(id, out int starting))
            wantNewChar = Math.Max(wantNewChar, starting);
        int wantFlat = camp.Enabled ? Math.Max(prev.GrantedFlat, camp.FlatBonusRefundPoints) : prev.GrantedFlat;

        int delta = (wantNewChar - prev.GrantedNewChar) + (wantFlat - prev.GrantedFlat);
        if (delta <= 0) return;

        ushort nextRefund = (ushort)Math.Clamp(world.RefundPoints + delta, 0, ushort.MaxValue);
        await world.SetRefundPointsAsync(nextRefund);
        SaveJson(charData, RefundBonusKey, new RefundBonusState(wantNewChar, wantFlat));
    }

    internal static int GrantedPassiveBonus(ISavedData data) =>
        Math.Max(0, LoadJson<PassiveBonusState>(data, PassiveBonusKey)?.GrantedTotal ?? 0);

    // ExtraPassivePoints also holds books and imports. Only withdraw our own contribution and leave
    // already-spent bonus points in place until the character unallocates them.
    internal static (ushort Extra, int Granted) AdjustPassiveBonus(int extra, int previous, int wanted, int needed)
    {
        int other = Math.Max(0, extra - previous);
        int target = Math.Clamp(Math.Max(other + wanted, Math.Min(extra, needed)), 0, ushort.MaxValue);
        return ((ushort)target, target - other);
    }

    public async Task SyncCharacterPassivePointsAsync(Player player)
    {
        string? charName = Program.CharacterName(player);
        if (string.IsNullOrWhiteSpace(charName)) return;

        var diff = _state.Current.Difficulty;
        var camp = diff.Campaign;
        var pg = diff.Paragon;

        var world = Program.WorldOf(Program.PlayerOf(player));
        var charData = world.CharacterData;
        int prevGranted = GrantedPassiveBonus(charData);

        int desiredBonus = 0;
        if (camp.Enabled)
        {
            desiredBonus += camp.FlatBonusPassives;
            if (camp.BonusPassivesPerQuest > 0)
            {
                int completedPassiveQuests = CountEarnedPassiveQuests(player);
                desiredBonus += completedPassiveQuests * camp.BonusPassivesPerQuest;
            }
        }

        if (pg.AnyActive && pg.PassivePointsPerLevel > 0)
        {
            var pState = LoadParagon(player);
            int activeParagonLevels = Math.Min(pState.Level, Math.Max(0, pg.MaxLevel - 100));
            desiredBonus += activeParagonLevels * pg.PassivePointsPerLevel;
        }

        if (desiredBonus == prevGranted) return;
        var character = player.Character;
        int required = 0;
        if (desiredBonus < prevGranted)
        {
            int pool = Progression.PassivePoints(player.Pools.Level)
                + QuestStaticRewards.Default.PassivePoints(character.QuestFlagsSnapshot())
                + Game.PassivesFor(player).PointsGranted(character.Passives) + Game.AscendancyOrdinaryPoints(player);
            required = Math.Max(0, character.Passives.Count + character.ClusterPassives.Count - pool);
        }
        var (nextExtra, granted) = AdjustPassiveBonus(character.ExtraPassivePoints, prevGranted, desiredBonus, required);
        if (nextExtra == character.ExtraPassivePoints && granted == prevGranted) return;
        CharacterSaves.SetExtraPassivePoints(charName, nextExtra);
        character.ExtraPassivePoints = nextExtra;
        SaveJson(charData, PassiveBonusKey, new PassiveBonusState(granted));
        await Game.SendPassives(player);
    }

    // Mirrors AdjustPassiveBonus: never withdraw already-allocated Atlas points, and persist the
    // actually retained bonus rather than the requested target so disabling and re-enabling cannot double-grant.
    internal static (ushort Points, int Granted) AdjustAtlasBonus(
        int currentPoints,
        int expectedBase,
        int prevGranted,
        int desiredBonus,
        int minAllocated)
    {
        int safePrev = Math.Max(0, prevGranted);
        int safeDesired = Math.Max(0, desiredBonus);
        int otherBase = Math.Max(Math.Max(0, expectedBase), Math.Max(0, currentPoints - safePrev));
        int wantedTotal = otherBase + safeDesired;
        int target = safeDesired >= safePrev
            ? Math.Max(currentPoints + (safeDesired - safePrev), wantedTotal)
            : Math.Max(wantedTotal, Math.Min(currentPoints, Math.Max(0, minAllocated)));
        target = Math.Clamp(target, 0, ushort.MaxValue);
        int actualGranted = Math.Max(0, target - otherBase);
        return ((ushort)target, actualGranted);
    }

    async Task SyncAtlasBonusPointsAsync(Player player)
    {
        var camp = _state.Current.Difficulty.Campaign;
        var modPlayer = Program.PlayerOf(player);
        var accountData = Program.WorldOf(modPlayer).AccountData;
        var prev = LoadJson<AtlasBonusState>(accountData, AtlasBonusKey);
        int prevGranted = prev?.GrantedBonus ?? 0;

        if (!camp.Enabled && prevGranted == 0)
            return;

        int expectedBase = ComputeExpectedAtlasPoints(player, accountData, prevGranted);
        int desiredBonus = 0;
        if (camp.Enabled)
        {
            desiredBonus = camp.FlatBonusAtlasPoints;
            if (camp.AtlasObjectiveBonusPct > 0 && expectedBase > 0)
                desiredBonus += (int)Math.Floor(expectedBase * (camp.AtlasObjectiveBonusPct / 100.0));
        }

        int currentPoints = player.Character.AtlasPassivePoints;
        int minAllocated = desiredBonus < prevGranted
            ? player.Character.AtlasPassives.Select(p => p.Count).DefaultIfEmpty().Max()
            : 0;
        var (targetPoints, actualGranted) = AdjustAtlasBonus(currentPoints, expectedBase, prevGranted, desiredBonus, minAllocated);

        if (targetPoints == currentPoints && actualGranted == prevGranted)
            return;

        player.Character.AtlasPassivePoints = targetPoints;
        Game.SaveAccountAtlasPassives(player, player.Character.AtlasPassives, player.Character.AtlasPassivePoints);
        SaveJson(accountData, AtlasBonusKey, new AtlasBonusState(actualGranted));
        await Game.SendAtlasSlots(player, "balance-studio atlas bonus");
    }

    int ComputeExpectedAtlasPoints(Player player, ISavedData accountData, int previousBonus)
    {
        try
        {
            if (!_atlasMethodLookedUp)
            {
                _atlasMethodLookedUp = true;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = asm.GetType("GameServer.Modules.Atlas.AtlasModule", throwOnError: false);
                    if (t is not null)
                    {
                        _expectedAtlasPointsMethod = t.GetMethod(
                            "ExpectedAtlasPassivePoints",
                            BindingFlags.Public | BindingFlags.Static,
                            binder: null,
                            types: [typeof(Player), typeof(ISavedData)],
                            modifiers: null);
                        if (_expectedAtlasPointsMethod is not null) break;
                    }
                }
            }

            if (_expectedAtlasPointsMethod?.Invoke(null, [player, accountData]) is int pts)
                return pts;
        }
        catch (Exception ex)
        {
            _log($"[campaign] AtlasModule.ExpectedAtlasPassivePoints lookup failed: {ex.Message}");
        }

        // Without the Atlas module the observed pool already includes our last grant.
        return Math.Max(0, player.Character.AtlasPassivePoints - previousBonus);
    }

    static int CountEarnedPassiveQuests(Player player)
    {
        if (QuestStaticRewards.Default is null) return 0;
        int count = 0;
        foreach (var r in QuestStaticRewards.Default.Rewards)
        {
            if (r.PassivePoints <= 0) continue;
            if (player.Character.QuestFlags.Contains(r.Flag) && !player.Character.UnearnedQuestFlags.Contains(r.Flag))
                count++;
        }
        return count;
    }

    // ---- Module C: Paragon Super-Levels 101..120 ------------------------------------------------

    // Connections change between areas. Keep only the character identity and immutable progress.
    readonly record struct ParagonKey(Guid? Id, string Name);
    readonly object _paragonLock = new();
    readonly Dictionary<ParagonKey, ParagonProgress> _paragon = [];
    readonly HashSet<ParagonKey> _dirtyParagon = [];
    Timer? _paragonTimer;

    static ParagonKey KeyOf(Player player) => new(player.Character.Id, Program.CharacterName(player));

    void OnKill(KillContext ctx)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        if (!ctx.PlayerKill) return;
        var player = ctx.Player;
        if (!player.EarnsProgress || player.Pools.Level < 100) return;

        var pg = _state.Current.Difficulty.Paragon;
        if (!pg.AnyActive) return;

        if (ctx.Monster.NoRewards || BossMods.NoRewards(ctx.Monster.Variety))
            return;

        int maxParagon = Math.Max(0, pg.MaxLevel - 100);
        if (maxParagon <= 0) return;

        var key = KeyOf(player);
        var initial = ReadParagon(player, key);
        if (initial.Level >= maxParagon) return;
        ulong gain = ComputeParagonKillXp(ctx.Monster);
        int level, gainedLevels;
        lock (_paragonLock)
        {
            if (_disposed != 0) return;
            var progress = _paragon.GetValueOrDefault(key, initial);
            if (progress.Level >= maxParagon) return;
            ulong xp = progress.Xp + Math.Min(gain, ulong.MaxValue - progress.Xp);
            ulong totalXp = progress.TotalXp + Math.Min(gain, ulong.MaxValue - progress.TotalXp);
            level = progress.Level;
            while (level < maxParagon)
            {
                ulong req = pg.XpRequiredForNextLevel(level);
                if (xp < req) break;
                xp -= req;
                level++;
            }
            gainedLevels = level - progress.Level;
            _paragon[key] = new(level, level >= maxParagon ? 0 : xp, totalXp);
            _dirtyParagon.Add(key);
        }

        if (gainedLevels > 0)
        {
            FlushParagon(key);
            int newParagon = level;
            int displayLevel = 100 + newParagon;
            int ptsDelta = gainedLevels * pg.PassivePointsPerLevel;
            bool announce = pg.AnnounceLevelUp;
            ctx.Later(async () =>
            {
                await SyncCharacterPassivePointsAsync(player);
                SourceRevisionClock.Bump();
                Game.InvalidatePlayerStatSources(player);
                await Game.SendPlayerStatSnapshot(player, () => Game.PlayerStatsOffFrames(player), null);
                if (announce)
                {
                    bool ru = InGameText.IsRu;
                    string ptsNote = ptsDelta > 0
                        ? InGameText.L(ru,
                            $" Получено +{ptsDelta} очко пассивного дерева.",
                            $" Earned +{ptsDelta} passive skill point(s).")
                        : "";
                    await Program.PlayerOf(player).Tell(InGameText.L(ru,
                        $"[Paragon] Уровень 100 (+{newParagon}) — Сверх-уровень {displayLevel}!{ptsNote}",
                        $"[Paragon] Level 100 (+{newParagon}) — Paragon Level {displayLevel}!{ptsNote}"));
                }
            });
        }
    }

    static ulong ComputeParagonKillXp(SpawnedMonster monster)
    {
        int lvl = Math.Clamp((int)monster.Level, 1, 100);
        // Smooth endgame monster XP curve (e.g. ~8k at lvl 68, ~28k at lvl 83, ~45k at lvl 85)
        double baseXp = 500.0 * Math.Pow(1.06, Math.Max(0, lvl - 1));
        double rarityMult = monster.Rarity switch
        {
            MonsterRarity.Magic => 2.2,
            MonsterRarity.Rare => 5.0,
            MonsterRarity.Unique => BossMods.Has(monster.Variety, BossMods.PinnacleAtlasBoss) ? 35.0 : 12.0,
            _ => 1.0,
        };
        return (ulong)Math.Max(1.0, Math.Round(baseXp * rarityMult));
    }

    public ParagonProgress LoadParagon(Player player) => ReadParagon(player, KeyOf(player));

    ParagonProgress ReadParagon(Player player, ParagonKey key)
    {
        lock (_paragonLock)
            if (_paragon.TryGetValue(key, out var cached)) return cached;

        // Never enter the save database with _paragonLock held. A kill can already own the DB lock.
        var loaded = LoadJson<ParagonProgress>(Program.WorldOf(player).CharacterData, ParagonStateKey) ?? new(0, 0, 0);
        lock (_paragonLock)
        {
            if (_paragon.TryGetValue(key, out var current)) return current;
            if (_disposed == 0 && !player.Closed) _paragon[key] = loaded;
            return loaded;
        }
    }

    internal void FlushParagon()
    {
        ParagonKey[] pending;
        lock (_paragonLock) pending = [.. _dirtyParagon];
        foreach (var key in pending) FlushParagon(key);
    }

    void FlushParagon(ParagonKey key)
    {
        lock (_paragonLock)
            if (!_dirtyParagon.Contains(key)) return;
        try
        {
            ParagonProgress? saved = null;
            // Select the latest version inside the core's atomic change. An older timer must
            // never overwrite a level-up, or clear the dirty bit of a kill during the write.
            CharacterSaves.ChangeModuleData(key.Name, ParagonStateKey, _ =>
            {
                lock (_paragonLock)
                {
                    if (!_dirtyParagon.Contains(key)) return null;
                    saved = _paragon[key];
                }
                return JsonSerializer.Serialize(saved);
            });
            lock (_paragonLock)
                if (saved != null && ReferenceEquals(saved, _paragon.GetValueOrDefault(key)))
                    _dirtyParagon.Remove(key);
        }
        catch (Exception ex) { _log($"[paragon] flush failed for {key.Name}: {ex.Message}"); }
    }

    Task OnCharacterAtRest(Player player)
    {
        var key = KeyOf(player);
        FlushParagon(key);
        lock (_paragonLock)
            if (!_dirtyParagon.Contains(key)) _paragon.Remove(key);
        return Task.CompletedTask;
    }

    public string BuildParagonChatMessage(Player player)
    {
        bool ru = InGameText.IsRu;
        var pg = _state.Current.Difficulty.Paragon;
        if (!pg.AnyActive)
            return InGameText.L(ru,
                "[Paragon] Сверх-уровни (101–120) сейчас отключены на сервере.",
                "[Paragon] Paragon super-levels (101–120) are currently disabled.");

        var p = LoadParagon(player);
        int maxParagon = Math.Max(0, pg.MaxLevel - 100);
        int effLevel = Math.Min(p.Level, maxParagon);
        int displayLevel = 100 + effLevel;

        int playerLevel = Program.PlayerOf(player).Level;
        if (playerLevel < 100)
        {
            return InGameText.L(ru,
                $"[Paragon] Ваш уровень: {playerLevel}/100. Набор сверх-уровней (до {pg.MaxLevel}) начнётся автоматически на 100-м уровне.",
                $"[Paragon] Your level: {playerLevel}/100. Paragon progression (up to {pg.MaxLevel}) starts automatically at level 100.");
        }

        string xpPart;
        if (effLevel >= maxParagon)
        {
            xpPart = $"MAX ({displayLevel}/{pg.MaxLevel})";
        }
        else
        {
            ulong req = pg.XpRequiredForNextLevel(effLevel);
            double pct = req > 0 ? Math.Min(100.0, p.Xp * 100.0 / req) : 100.0;
            xpPart = $"{FormatXp(p.Xp)} / {FormatXp(req)} XP ({pct.ToString("0.0", CultureInfo.InvariantCulture)}%)";
        }

        var bonuses = new List<string>();
        if (effLevel * pg.PassivePointsPerLevel > 0) bonuses.Add($"+{effLevel * pg.PassivePointsPerLevel} passives");
        if (effLevel * pg.FlatLifePerLevel > 0) bonuses.Add($"+{effLevel * pg.FlatLifePerLevel} Life");
        if (effLevel * pg.AllAttributesPerLevel > 0) bonuses.Add($"+{effLevel * pg.AllAttributesPerLevel} All Attr");
        if (effLevel * pg.IiqPctPerLevel > 0) bonuses.Add($"+{effLevel * pg.IiqPctPerLevel}% IIQ");
        string bonusText = bonuses.Count > 0
            ? InGameText.L(ru, $" | Бонусы: {string.Join(", ", bonuses)}", $" | Bonuses: {string.Join(", ", bonuses)}")
            : "";

        return InGameText.L(ru,
            $"[Paragon] Уровень 100 (+{effLevel}) = {displayLevel} / {pg.MaxLevel} · {xpPart}{bonusText}",
            $"[Paragon] Level 100 (+{effLevel}) = {displayLevel} / {pg.MaxLevel} · {xpPart}{bonusText}");
    }

    static string FormatXp(ulong xp) => xp switch
    {
        >= 1_000_000_000 => (xp / 1_000_000_000.0).ToString("0.00", CultureInfo.InvariantCulture) + "B",
        >= 1_000_000 => (xp / 1_000_000.0).ToString("0.00", CultureInfo.InvariantCulture) + "M",
        >= 1_000 => (xp / 1_000.0).ToString("0.0", CultureInfo.InvariantCulture) + "K",
        _ => xp.ToString(CultureInfo.InvariantCulture),
    };

    public static List<object> ListPassiveRewardQuests()
    {
        var list = new List<object>();
        if (QuestStaticRewards.Default is null) return list;
        foreach (var r in QuestStaticRewards.Default.Rewards
            .Where(x => x.PassivePoints > 0)
            .OrderBy(x => x.Flag, StringComparer.OrdinalIgnoreCase))
        {
            list.Add(new { r.Flag, r.PassivePoints });
        }
        return list;
    }

    static T? LoadJson<T>(ISavedData data, string key) where T : class
    {
        string? raw = data.Get(key);
        if (string.IsNullOrWhiteSpace(raw)) return null;
        try { return JsonSerializer.Deserialize<T>(raw); }
        catch { return null; }
    }

    static void SaveJson<T>(ISavedData data, string key, T value)
    {
        string json = JsonSerializer.Serialize(value);
        data.Change(key, _ => json);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        IsRegistered = false;
        _state.DifficultyChanged -= SyncAll;
        QuestGems.Dispose();
        _state.FastCampaignChanged -= SyncFastCampaign;
        _state.V14Changed -= SyncAll;
        foreach (var sub in _subs) { try { sub.Dispose(); } catch { } }
        _subs.Clear();
        _paragonTimer?.Dispose();
        FlushParagon();
        SourceRevisionClock.Bump();
        _startingRefunds.Clear();
        _settingsCoordinator.ClearLayer("campaign");
    }
}
