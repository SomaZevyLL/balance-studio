using System.Data.Common;
using System.Reflection;
using GameServer.Core.Accounts;
using GameServer.Core.World;

namespace BalanceStudio;

public sealed record LadderCharacterRow(
    int Rank,
    string Name,
    string Account,
    string League,
    string ClassName,
    int ClassId,
    string AscendancyName,
    int Level,
    int ParagonLevel,
    int EffectiveLevel,
    ulong Experience,
    bool IsOnline,
    bool Dead,
    bool Hardcore,
    string AreaId,
    string CreatedUtc,
    string LastPlayedUtc,
    uint? LiveMaxLife,
    uint? LiveMaxEnergyShield,
    uint? LiveMaxMana,
    string MainSkill,
    long TotalKills,
    long BossKills,
    long PinnacleKills,
    long UberKills,
    long Deaths,
    long MapsCompleted,
    int MaxMapTier,
    int DelveDepth,
    long PlaytimeSeconds,
    int ChallengesCompleted,
    int ChallengesPoints,
    int SnapshotCount,
    List<string> SnapshotLabels,
    string MainSkillIcon = "");

/// <summary>
/// Server-wide Ladder service (online + offline characters via Saves.Db reflection)
/// with automatic Time Machine milestone snapshots on CharacterAtRest and a 15-minute timer.
/// </summary>
public sealed class LadderService : IDisposable
{
    readonly BalanceStudioState _state;
    readonly CampaignProgressionEngine _campaignEngine;
    readonly PlayerTelemetryService _telemetry;
    readonly ChallengesEngine _challenges;
    readonly BuildSnapshotService _snapshots;
    readonly Action<string> _log;
    readonly object _autoSnapLock = new();
    readonly object _rowsLock = new();
    readonly HashSet<string> _resting = new(StringComparer.OrdinalIgnoreCase);
    bool _restWorker;
    List<LadderCharacterRow>? _cachedRows;
    long _expiresAt;
    const int CacheMilliseconds = 45_000;

    Timer? _milestoneTimer;
    readonly ManualResetEventSlim _snapshotIdle = new(initialState: true);
    int _activeSnapshotOps;
    int _disposed;
    int _milestoneCheckRunning;

    public LadderService(
        BalanceStudioState state,
        CampaignProgressionEngine campaignEngine,
        PlayerTelemetryService telemetry,
        ChallengesEngine challenges,
        BuildSnapshotService snapshots,
        Action<string> log)
    {
        _state = state;
        _campaignEngine = campaignEngine;
        _telemetry = telemetry;
        _challenges = challenges;
        _snapshots = snapshots;
        _log = log;
        _state.LadderChanged += InvalidateCache;
        _state.DifficultyChanged += InvalidateCache;
    }

    public BuildSnapshotService Snapshots => _snapshots;

    /// <summary>
    /// Optional moderation predicate returning true when an account is shadow-banned and must be
    /// hidden from public guest-portal ladder views and snapshots (while remaining visible on admin 7075).
    /// </summary>
    public Func<string, bool>? IsAccountShadowBanned { get; set; }

    internal void ForgetCharacter(string name)
    {
        _snapshots.Forget(name);
        InvalidateCache();
    }

    public void InvalidateCache()
    {
        lock (_rowsLock)
        {
            _cachedRows = null;
            _expiresAt = 0;
        }
    }

    bool IsShadowHidden(string? account)
    {
        if (string.IsNullOrWhiteSpace(account)) return false;
        if (_state.Current.EffectiveSandbox.PrivateAccount(account)) return true;
        var check = IsAccountShadowBanned;
        if (check is null) return false;
        try { return check(account.Trim()); }
        catch { return false; }
    }

    IDisposable? _atRestSub;

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        Interlocked.Exchange(ref _atRestSub, GameEvents.CharacterAtRest.Add(ownerId, OnCharacterAtRest))?.Dispose();
        _milestoneTimer = new Timer(_ => RunPeriodicMilestoneCheck(), null, TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(15));
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        try { Interlocked.Exchange(ref _atRestSub, null)?.Dispose(); } catch { }
        _state.LadderChanged -= InvalidateCache;
        _state.DifficultyChanged -= InvalidateCache;
        try { _milestoneTimer?.Dispose(); } catch { }
        _milestoneTimer = null;
        lock (_resting) _resting.Clear();
        bool drained = false;
        try
        {
            drained = _snapshotIdle.Wait(TimeSpan.FromSeconds(3));
            if (!drained) _log("[ladder] shutdown timed out waiting for active snapshot operation.");
        }
        catch { }
        if (drained)
        {
            try { _snapshotIdle.Dispose(); } catch { }
        }
    }

    bool TryBeginSnapshotOp()
    {
        if (Volatile.Read(ref _disposed) != 0) return false;
        if (Interlocked.Increment(ref _activeSnapshotOps) == 1)
            _snapshotIdle.Reset();
        if (Volatile.Read(ref _disposed) != 0)
        {
            EndSnapshotOp();
            return false;
        }
        return true;
    }

    void EndSnapshotOp()
    {
        if (Interlocked.Decrement(ref _activeSnapshotOps) == 0)
        {
            try { _snapshotIdle.Set(); } catch (ObjectDisposedException) { }
        }
    }

    internal static int ResolveEffectiveParagon(int storedParagon, ParagonConfig? paragonCfg)
    {
        if (paragonCfg is null || !paragonCfg.AnyActive) return 0;
        int maxParagon = Math.Max(0, paragonCfg.MaxLevel - 100);
        return Math.Clamp(storedParagon, 0, maxParagon);
    }

    // ---- Database Reflection Read (no compile-time Microsoft.Data.Sqlite ref) -----------------

    sealed record DbCharRow(
        string Name,
        string Account,
        string League,
        CharacterClass Class,
        int Level,
        ulong Experience,
        string AreaId,
        string CreatedUtc,
        string LastPlayedUtc,
        bool Dead,
        bool PermanentlyDead,
        string Ascendancy,
        int ParagonLevel,
        long PlayedSeconds);

    static void QuerySavesDb(string sql, (string Name, object Value)[] parameters, Action<DbDataReader> onRow)
    {
        if (!Saves.IsOpen) return;
        object? db = typeof(Saves).GetProperty("Db", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
        if (db is null) return;

        var dbType = db.GetType();
        var readMethod = dbType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(m => m.Name == "Read" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1);
        var cmdMethod = dbType.GetMethod("Command", BindingFlags.Public | BindingFlags.Instance,
            [typeof(string), typeof((string, object)[])]);
        if (readMethod is null || cmdMethod is null) return;

        Func<int> work = () =>
        {
            using var cmd = (DbCommand?)cmdMethod.Invoke(db, [sql, parameters]);
            if (cmd is null) return 0;
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) onRow(reader);
            return 0;
        };

        readMethod.MakeGenericMethod(typeof(int)).Invoke(db, [work]);
    }

    internal IEnumerable<(string Name, string Account)> BuilderTargets()
    {
        var targets = new List<(string, string)>();
        if (!Saves.IsOpen) return targets;
        try
        {
            QuerySavesDb("SELECT trim(ac.name), trim(a.name) FROM account_characters ac " +
                "JOIN accounts a ON a.id = ac.account_id WHERE trim(ac.name) <> '' AND trim(a.name) <> '' AND " + HumanAccounts(),
                [], r => targets.Add((r.GetString(0), r.GetString(1))));
        }
        catch (Exception ex) { _log($"[ladder] builder targets: {ex.Message}"); }
        return targets;
    }

    static string HumanAccounts()
    {
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        QuerySavesDb("PRAGMA table_info(accounts)", [], r => columns.Add(r.GetString(1)));
        return AccessControl.HumanAccountFilter(columns);
    }

    List<DbCharRow> ReadCharactersFromDb(HashSet<string>? names = null)
    {
        var list = new List<DbCharRow>();
        if (!Saves.IsOpen) return list;

        const string sql =
            "SELECT ac.name, coalesce(a.name, ''), ac.league, ac.class, ac.level, " +
            "coalesce(cs.experience, 0), coalesce(ac.area_id, ''), coalesce(ac.created_utc, ''), " +
            "coalesce(ac.last_played_utc, ''), ac.hardcore_death_utc IS NOT NULL, " +
            "coalesce(ac.hardcore_death_permanent, 0), ca.ascendancy, cmd.value, cmd_played.value " +
            "FROM account_characters ac " +
            "LEFT JOIN accounts a ON a.id = ac.account_id " +
            "LEFT JOIN character_saves cs ON cs.name = ac.name AND cs.deleted_utc IS NULL " +
            "LEFT JOIN character_ascendancies ca ON ca.save = cs.id " +
            "LEFT JOIN character_module_data cmd ON cmd.save = cs.id AND cmd.key = 'bs.paragon.v1' " +
            "LEFT JOIN character_module_data cmd_played ON cmd_played.save = cs.id AND cmd_played.key = 'commands.played-seconds'";

        try
        {
            var parameters = names?.Select((name, i) => (Name: $"$name{i}", Value: (object)name)).ToArray() ?? [];
            string where = " WHERE " + HumanAccounts();
            if (names is not null) where += " AND ac.name IN (" + string.Join(",", parameters.Select(p => p.Name)) + ")";
            QuerySavesDb(sql + where, parameters, r =>
            {
                string name = r.IsDBNull(0) ? "" : r.GetString(0).Trim();
                if (name.Length == 0) return;

                string account = r.IsDBNull(1) ? "" : r.GetString(1).Trim();
                string league = r.IsDBNull(2) ? "Standard" : r.GetString(2).Trim();
                var cls = (CharacterClass)Math.Clamp(r.IsDBNull(3) ? 0 : r.GetInt64(3), 0, 6);
                int level = (int)Math.Clamp(r.IsDBNull(4) ? 1 : r.GetInt64(4), 1, 100);
                ulong xp = (ulong)Math.Max(0L, r.IsDBNull(5) ? 0L : r.GetInt64(5));
                string areaId = r.IsDBNull(6) ? "" : r.GetString(6);
                string createdUtc = r.IsDBNull(7) ? "" : r.GetString(7);
                string lastPlayedUtc = r.IsDBNull(8) ? "" : r.GetString(8);
                bool dead = !r.IsDBNull(9) && r.GetInt64(9) != 0;
                bool permDead = !r.IsDBNull(10) && r.GetInt64(10) != 0;
                string asc = r.IsDBNull(11) ? "" : r.GetString(11).Trim();
                int paragon = r.IsDBNull(12) ? 0 : BuildSnapshotService.ParseParagonLevel(r.GetString(12));
                long playedSeconds = r.IsDBNull(13) ? 0 : PlayerTelemetryService.ParsePlayedSeconds(r.GetString(13));
                try
                {
                    if (Saves.TryGetCachedCharacter(name, out var cached)
                        && cached?.ModuleData?.TryGetValue("commands.played-seconds", out string? memPlayed) == true)
                        playedSeconds = PlayerTelemetryService.ParsePlayedSeconds(memPlayed);
                }
                catch { }

                if (xp > 0)
                {
                    int xpLvl = Progression.LevelFor((uint)Math.Min(xp, uint.MaxValue), CharacterStats.LevelStarts);
                    if (xpLvl > level) level = xpLvl;
                }

                list.Add(new DbCharRow(name, account, league, cls, level, xp, areaId, createdUtc, lastPlayedUtc, dead, permDead, asc, paragon, playedSeconds));
            });
        }
        catch (Exception ex)
        {
            _log($"[ladder] failed to query characters from Saves.Db: {ex.Message}");
        }

        return list;
    }

    // ---- Effective League Start & Merged Ladder Roster ----------------------------------------

    public DateTimeOffset GetEffectiveLeagueStartUtc(IReadOnlyList<LadderCharacterRow>? preloaded = null)
    {
        var cfg = _state.Current.Ladder;
        if (!string.IsNullOrWhiteSpace(cfg.LeagueStartUtc)
            && DateTimeOffset.TryParse(cfg.LeagueStartUtc, out var parsed))
        {
            return parsed.ToUniversalTime();
        }

        var rows = preloaded ?? BuildAllRows(includeHidden: true);
        DateTimeOffset? earliest = null;
        foreach (var r in rows)
        {
            if (DateTimeOffset.TryParse(r.CreatedUtc, out var dt))
            {
                var utc = dt.ToUniversalTime();
                if (earliest is null || utc < earliest.Value)
                    earliest = utc;
            }
        }
        return earliest ?? DateTimeOffset.UtcNow;
    }

    public List<LadderCharacterRow> BuildAllRows(bool includeHidden = false, bool includeShadowBanned = false)
    {
        List<LadderCharacterRow> cached;
        lock (_rowsLock)
        {
            if (_cachedRows is null || Environment.TickCount64 >= _expiresAt)
            {
                _cachedRows = ReadRoster();
                _expiresAt = Environment.TickCount64 + CacheMilliseconds;
            }
            cached = _cachedRows;
        }

        // Visibility and snapshot labels can change immediately, even during the cache TTL.
        var hidden = new HashSet<string>(_state.Current.Ladder.HideAccounts ?? [], StringComparer.OrdinalIgnoreCase);
        var rows = new List<LadderCharacterRow>(cached.Count);
        foreach (var row in cached)
        {
            if (!includeHidden && hidden.Contains(row.Account)) continue;
            if (!includeShadowBanned && IsShadowHidden(row.Account)) continue;
            var snapshots = _snapshots.ListSnapshotsForCharacter(row.Name);
            rows.Add(row with { SnapshotCount = snapshots.Count, SnapshotLabels = snapshots.Select(s => s.Label).ToList() });
        }
        return rows;
    }

    List<LadderCharacterRow> ReadRoster(HashSet<string>? names = null)
    {
        var dbRows = ReadCharactersFromDb(names);
        var onlinePlayers = StashAdminService.GetOnlinePlayers();
        var onlineByChar = new Dictionary<string, Player>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in onlinePlayers)
        {
            string cname = Program.CharacterName(p);
            if (!string.IsNullOrWhiteSpace(cname))
                onlineByChar[cname] = p;
        }

        // Pre-fetch account challenge summaries (challenges are account-wide in PoE); combat/playtime stats stay strictly per-character.
        var challengesByAcc = new Dictionary<string, ChallengeAccountSummary>(StringComparer.OrdinalIgnoreCase);
        var chCfg = _state.Current.Challenges;
        if (chCfg.Enabled)
            foreach (var sum in _challenges.BuildAccountSummaries(chCfg))
                challengesByAcc[sum.Account] = sum;

        var paragonCfg = _state.Current.Difficulty.Paragon;
        var rows = new List<LadderCharacterRow>(dbRows.Count);
        foreach (var db in dbRows)
        {
            bool isOnline = onlineByChar.TryGetValue(db.Name, out var live);
            int level = db.Level;
            int rawParagon = db.ParagonLevel;
            ulong xp = db.Experience;
            string areaId = db.AreaId;
            string asc = db.Ascendancy;
            uint? liveLife = null;
            uint? liveEs = null;
            uint? liveMana = null;
            bool dead = db.Dead;

            if (live is not null)
            {
                try
                {
                    int liveLvl = Program.PlayerOf(live).Level;
                    if (liveLvl > level) level = liveLvl;
                    int livePg = _campaignEngine.LoadParagon(live).Level;
                    if (livePg > rawParagon) rawParagon = livePg;
                    if (live.Layout?.Id is { Length: > 0 } lid) areaId = lid;
                    liveLife = live.PlayerMaxLife;
                    liveEs = live.Pools.EnergyShield;
                    liveMana = live.Pools.Mana;
                    if (live.Character.HardcoreDeathRecorded) dead = true;
                }
                catch { }
            }

            int paragon = ResolveEffectiveParagon(rawParagon, paragonCfg);

            bool hardcore = db.League.Contains("Hardcore", StringComparison.OrdinalIgnoreCase)
                || db.League.Contains("HC", StringComparison.OrdinalIgnoreCase);

            var charStats = _telemetry.Snapshot(db.Account, db.Name);
            challengesByAcc.TryGetValue(db.Account, out var chSum);

            long uberKills = charStats?.KillTypes.GetValueOrDefault("uber") ?? 0;
            long pinnacleKills = (charStats?.KillTypes.GetValueOrDefault("pinnacle") ?? 0) + uberKills;
            long bossKills = (charStats?.KillTypes.GetValueOrDefault("map_boss") ?? 0)
                + pinnacleKills
                + (charStats?.KillTypes.GetValueOrDefault("league_boss") ?? 0);
            long totalKills = charStats?.Kills ?? 0;
            long deaths = charStats?.Deaths ?? 0;
            long mapsCompleted = charStats?.Maps.Values.Sum() ?? 0;
            int maxMapTier = charStats?.MaxMapTier ?? 0;
            int delveDepth = charStats?.MaxDelveDepth ?? 0;
            long playtimeSeconds = _telemetry.GetEffectivePlayedSeconds(db.Account, db.Name, db.PlayedSeconds, isOnline);

            string mainSkill = _snapshots.TryGetCachedMainSkill(db.Name, db.Account) ?? "";

            rows.Add(new LadderCharacterRow(
                Rank: 0,
                Name: db.Name,
                Account: db.Account,
                League: db.League,
                ClassName: db.Class.ToString(),
                ClassId: (int)db.Class,
                AscendancyName: asc,
                Level: level,
                ParagonLevel: paragon,
                EffectiveLevel: level + paragon,
                Experience: xp,
                IsOnline: isOnline,
                Dead: dead,
                Hardcore: hardcore,
                AreaId: areaId,
                CreatedUtc: db.CreatedUtc,
                LastPlayedUtc: isOnline ? DateTimeOffset.UtcNow.ToString("O") : db.LastPlayedUtc,
                LiveMaxLife: liveLife,
                LiveMaxEnergyShield: liveEs,
                LiveMaxMana: liveMana,
                MainSkill: mainSkill,
                TotalKills: totalKills,
                BossKills: bossKills,
                PinnacleKills: pinnacleKills,
                UberKills: uberKills,
                Deaths: deaths,
                MapsCompleted: mapsCompleted,
                MaxMapTier: maxMapTier,
                DelveDepth: delveDepth,
                PlaytimeSeconds: playtimeSeconds,
                ChallengesCompleted: chSum?.CompletedCount ?? 0,
                ChallengesPoints: chSum?.EarnedPoints ?? 0,
                SnapshotCount: 0,
                SnapshotLabels: [],
                MainSkillIcon: IconCatalog.ForGem(mainSkill)));
        }

        return rows;
    }

    public object BuildLadderQueryResult(string? league, string? sort, string? dir, string? classFilter, string? query)
    {
        var cfg = _state.Current.Ladder;
        if (!cfg.Enabled) return new { Enabled = false, Characters = Array.Empty<LadderCharacterRow>() };
        var all = BuildAllRows(includeHidden: false);

        var leagues = all.Select(r => r.League)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(l => l, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var classes = all
            .SelectMany(r => string.IsNullOrWhiteSpace(r.AscendancyName) ? [r.ClassName] : new[] { r.ClassName, r.AscendancyName })
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
            .ToList();

        IEnumerable<LadderCharacterRow> filtered = all;
        if (!string.IsNullOrWhiteSpace(league))
        {
            string lg = league.Trim();
            filtered = filtered.Where(r => r.League.Equals(lg, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(classFilter))
        {
            string cf = classFilter.Trim();
            filtered = filtered.Where(r =>
                r.ClassName.Equals(cf, StringComparison.OrdinalIgnoreCase)
                || r.AscendancyName.Equals(cf, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            string q = query.Trim();
            filtered = filtered.Where(r =>
                r.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                || r.Account.Contains(q, StringComparison.OrdinalIgnoreCase)
                || r.MainSkill.Contains(q, StringComparison.OrdinalIgnoreCase)
                || r.ClassName.Contains(q, StringComparison.OrdinalIgnoreCase)
                || r.AscendancyName.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        string sortKey = (sort ?? "xp").Trim().ToLowerInvariant();
        bool asc = string.Equals(dir, "asc", StringComparison.OrdinalIgnoreCase);

        IOrderedEnumerable<LadderCharacterRow> sorted = sortKey switch
        {
            "kills" => asc ? filtered.OrderBy(r => r.TotalKills) : filtered.OrderByDescending(r => r.TotalKills),
            "bosses" => asc ? filtered.OrderBy(r => r.BossKills) : filtered.OrderByDescending(r => r.BossKills),
            "deaths" => asc ? filtered.OrderBy(r => r.Deaths) : filtered.OrderByDescending(r => r.Deaths),
            "playtime" => asc ? filtered.OrderBy(r => r.PlaytimeSeconds) : filtered.OrderByDescending(r => r.PlaytimeSeconds),
            "challenges" => asc
                ? filtered.OrderBy(r => r.ChallengesCompleted).ThenBy(r => r.ChallengesPoints)
                : filtered.OrderByDescending(r => r.ChallengesCompleted).ThenByDescending(r => r.ChallengesPoints),
            "delve" => asc ? filtered.OrderBy(r => r.DelveDepth) : filtered.OrderByDescending(r => r.DelveDepth),
            "maps" => asc ? filtered.OrderBy(r => r.MapsCompleted) : filtered.OrderByDescending(r => r.MapsCompleted),
            _ => asc
                ? filtered.OrderBy(r => r.EffectiveLevel).ThenBy(r => r.Experience)
                : filtered.OrderByDescending(r => r.EffectiveLevel).ThenByDescending(r => r.Experience),
        };

        var ranked = sorted
            .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .Select((r, idx) => r with { Rank = idx + 1 })
            .ToList();

        // Honest per-character server summary totals (never duplicated across alts on the same account).
        long serverTotalKills = all.Sum(r => r.TotalKills);
        long serverTotalDeaths = all.Sum(r => r.Deaths);
        long serverTotalPlaytimeSec = all.Sum(r => r.PlaytimeSeconds);
        long serverTotalSnapshots = all.Sum(r => r.SnapshotCount);

        return new
        {
            Enabled = cfg.Enabled,
            LeagueStartUtc = GetEffectiveLeagueStartUtc(all).ToString("O"),
            Leagues = leagues,
            Classes = classes,
            Summary = new
            {
                TotalCharacters = all.Count,
                FilteredCharacters = ranked.Count,
                OnlineCount = all.Count(r => r.IsOnline),
                TotalKills = serverTotalKills,
                TotalDeaths = serverTotalDeaths,
                TotalPlaytimeHours = serverTotalPlaytimeSec / 3600,
                TotalSnapshotsCount = serverTotalSnapshots,
                SnapshotGroupsCount = _snapshots.TotalSnapshotGroupsCount,
            },
            Characters = ranked,
        };
    }

    public (BuildSnapshot? Build, List<CharacterSnapshotChoice> AvailableSnapshots) GetCharacterBuild(string charName, string? snapshotId, bool includeShadowBanned = false)
    {
        if (string.IsNullOrWhiteSpace(charName))
            return (null, []);

        if (!_state.Current.Ladder.Enabled) return (null, []);
        string cleanName = charName.Trim();
        var row = BuildAllRows(includeHidden: false, includeShadowBanned: includeShadowBanned).FirstOrDefault(r =>
            r.Name.Equals(cleanName, StringComparison.OrdinalIgnoreCase));
        if (row is null) return (null, []);

        var available = _snapshots.ListSnapshotsForCharacter(row.Name);
        bool wantLive = string.IsNullOrWhiteSpace(snapshotId) || snapshotId.Equals("live", StringComparison.OrdinalIgnoreCase);
        var build = wantLive
            ? _snapshots.GetLiveBuildCached(ToMetaInput(row))
            : _snapshots.LoadCharacterSnapshot(row.Name, snapshotId!.Trim());
        // A name can be re-used by another account. Do not expose its previous owner.
        return build is not null && row.Account.Equals(build.Account, StringComparison.OrdinalIgnoreCase)
            ? (build, available) : (null, []);
    }

    public (int TotalCharacters, int OnlineCount) GetPortalQuickCounts()
    {
        if (!_state.Current.Ladder.Enabled) return (0, 0);
        var all = BuildAllRows(includeHidden: false);
        return (all.Count, all.Count(r => r.IsOnline));
    }

    public List<string> ListAllAccountsForAdmin()
    {
        var all = BuildAllRows(includeHidden: true, includeShadowBanned: true);
        return all.Select(r => r.Account)
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(a => a, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    // ---- Manual & Automatic Time Machine Snapshots --------------------------------------------

    public (string GroupId, int SavedCount) CaptureManualSnapshotNow(string label, string? leagueFilter)
    {
        string cleanLabel = string.IsNullOrWhiteSpace(label)
            ? $"Снапшот {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm} UTC"
            : label.Trim();
        if (cleanLabel.Length > 64) cleanLabel = cleanLabel[..64];

        string groupId = $"manual_{Guid.NewGuid():N}";
        if (!TryBeginSnapshotOp())
            return (groupId, 0);
        try
        {
            var metas = SnapshotRows(null).Select(ToMetaInput).ToList();

            return _snapshots.SaveGroupSnapshots(
                groupId: groupId,
                labelRu: cleanLabel,
                labelEn: cleanLabel,
                kind: "manual",
                milestoneHours: null,
                leagueFilter: leagueFilter?.Trim() ?? "",
                characters: metas,
                maxManualSnapshots: _state.Current.Ladder.MaxManualSnapshots);
        }
        finally
        {
            EndSnapshotOp();
        }
    }

    // Snapshots persist current metadata, even when the portal is still serving a cached roster.
    List<LadderCharacterRow> SnapshotRows(HashSet<string>? names)
    {
        var rows = ReadRoster(names);
        var hidden = new HashSet<string>(_state.Current.Ladder.HideAccounts ?? [], StringComparer.OrdinalIgnoreCase);
        rows.RemoveAll(row => hidden.Contains(row.Account) || IsShadowHidden(row.Account));
        return rows;
    }

    internal Task OnCharacterAtRest(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0) return Task.CompletedTask;
        var cfg = _state.Current.Ladder;
        if (!cfg.Enabled || !cfg.AutoSnapshotsEnabled || !player.EarnsProgress) return Task.CompletedTask;

        string charName = Program.CharacterName(player);
        if (string.IsNullOrWhiteSpace(charName)) return Task.CompletedTask;

        lock (_resting)
        {
            if (Volatile.Read(ref _disposed) != 0) return Task.CompletedTask;
            _resting.Add(charName);
            if (!_restWorker)
            {
                _restWorker = true;
                _ = DrainRestingAsync();
            }
        }
        return Task.CompletedTask;
    }

    async Task DrainRestingAsync()
    {
        while (true)
        {
            await Task.Delay(750).ConfigureAwait(false);
            HashSet<string> batch;
            lock (_resting)
            {
                if (_resting.Count == 0 || Volatile.Read(ref _disposed) != 0)
                {
                    _restWorker = false;
                    return;
                }
                batch = new(_resting, _resting.Comparer);
                _resting.Clear();
            }
            CheckMilestones(batch);
        }
    }

    void RunPeriodicMilestoneCheck()
    {
        if (Interlocked.Exchange(ref _milestoneCheckRunning, 1) != 0) return;
        try { CheckMilestones(null); }
        finally { Interlocked.Exchange(ref _milestoneCheckRunning, 0); }
    }

    void CheckMilestones(HashSet<string>? resting)
    {
        if (!TryBeginSnapshotOp()) return;
        try
        {
            var cfg = _state.Current.Ladder;
            if (!cfg.Enabled || !cfg.AutoSnapshotsEnabled || cfg.SnapshotMilestonesHours.Count == 0) return;

            lock (_autoSnapLock)
            {
                if (Volatile.Read(ref _disposed) != 0) return;
                var all = resting is null ? SnapshotRows(null) : null;
                var leagueStart = GetEffectiveLeagueStartUtc(all ?? BuildAllRows());
                double elapsedHours = (DateTimeOffset.UtcNow - leagueStart).TotalHours;
                if (!cfg.SnapshotMilestonesHours.Any(m => elapsedHours >= m.Hours)) return;
                all ??= SnapshotRows(resting);

                foreach (var ms in cfg.SnapshotMilestonesHours)
                {
                    if (elapsedHours < ms.Hours) continue;
                    string safeMilestoneId = BuildSnapshotService.SanitizeSegment(ms.Id);
                    var missing = new List<CharacterMetaInput>();
                    foreach (var row in all)
                    {
                        if (_snapshots.HasCharacterSnapshot(safeMilestoneId, row.Name)) continue;
                        if (resting is null && DateTimeOffset.TryParse(row.LastPlayedUtc, out var played) && played.ToUniversalTime() < leagueStart)
                            continue;
                        missing.Add(ToMetaInput(row));
                    }
                    if (missing.Count > 0)
                    {
                        var (_, saved) = _snapshots.SaveGroupSnapshots(
                            groupId: safeMilestoneId,
                            labelRu: ms.LabelRu,
                            labelEn: ms.LabelEn,
                            kind: "auto",
                            milestoneHours: ms.Hours,
                            leagueFilter: "",
                            characters: missing,
                            maxManualSnapshots: cfg.MaxManualSnapshots);
                        if (saved > 0)
                            _log($"[ladder] auto-snapshot '{safeMilestoneId}' ({ms.LabelEn}) captured {saved} character(s).");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _log($"[ladder] milestone check error: {ex.Message}");
        }
        finally
        {
            EndSnapshotOp();
        }
    }

    internal static CharacterMetaInput ToMetaInput(LadderCharacterRow r) => new(
        Name: r.Name,
        Account: r.Account,
        League: r.League,
        Class: (CharacterClass)Math.Clamp(r.ClassId, 0, 6),
        AscendancyName: r.AscendancyName,
        Level: r.Level,
        ParagonLevel: r.ParagonLevel,
        Experience: r.Experience,
        IsOnline: r.IsOnline,
        Dead: r.Dead,
        Hardcore: r.Hardcore,
        AreaId: r.AreaId,
        LastPlayedUtc: r.LastPlayedUtc,
        LiveMaxLife: r.LiveMaxLife,
        LiveMaxEnergyShield: r.LiveMaxEnergyShield,
        LiveMaxMana: r.LiveMaxMana,
        Telemetry: new SnapshotTelemetry(
            TotalKills: r.TotalKills,
            BossKills: r.BossKills,
            PinnacleKills: r.PinnacleKills,
            UberKills: r.UberKills,
            Deaths: r.Deaths,
            MapsCompleted: r.MapsCompleted,
            MaxMapTier: r.MaxMapTier,
            DelveDepth: r.DelveDepth,
            PlaytimeSeconds: r.PlaytimeSeconds,
            ChallengesCompleted: r.ChallengesCompleted,
            ChallengesPoints: r.ChallengesPoints));
}
