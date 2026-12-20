using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    sealed record ChallengeGrantRequest(string? Account, string? ChallengeId, bool Completed, bool ResetClaimed = false);

    static readonly object[] ChallengeConditionCatalog =
    [
        new { Id = "reach_level", NameRu = "Достичь уровня (1–100)", NameEn = "Reach Level (1–100)", NeedsFilter = false, FilterHintRu = "", FilterHintEn = "" },
        new { Id = "reach_paragon", NameRu = "Достичь сверх-уровня Paragon (101–120)", NameEn = "Reach Paragon Level (101–120)", NeedsFilter = false, FilterHintRu = "", FilterHintEn = "" },
        new { Id = "kill_monsters", NameRu = "Убить N монстров (по типу)", NameEn = "Kill N Monsters (by category)", NeedsFilter = true, FilterKind = "kill_type", FilterHintRu = "any / rare / map_boss / pinnacle / uber / league_boss", FilterHintEn = "any / rare / map_boss / pinnacle / uber / league_boss" },
        new { Id = "kill_boss_id", NameRu = "Убить конкретного босса (по ID/имени)", NameEn = "Kill Specific Boss (ID/name substring)", NeedsFilter = true, FilterKind = "text", FilterHintRu = "Часть VarietyId или имени босса (напр. Shaper, Maven, Kitava)", FilterHintEn = "Substring of VarietyId or boss name (e.g. Shaper, Maven, Kitava)" },
        new { Id = "complete_maps", NameRu = "Завершить N карт (мин. тир 1–17)", NameEn = "Complete N Maps (optional min tier 1–17)", NeedsFilter = true, FilterKind = "tier", FilterHintRu = "Мин. тир карты (1–17, пусто = любой тир)", FilterHintEn = "Min map tier (1–17, empty = any tier)" },
        new { Id = "corrupt_items", NameRu = "Осквернить N предметов (Ваал / Алтарь)", NameEn = "Corrupt N Items (Vaal Orb / Altar)", NeedsFilter = false, FilterHintRu = "", FilterHintEn = "" },
        new { Id = "use_currency", NameRu = "Использовать валюту N раз", NameEn = "Use Currency N Times", NeedsFilter = true, FilterKind = "text", FilterHintRu = "Опционально: часть BaseTypeId или названия (напр. Chaos Orb)", FilterHintEn = "Optional: BaseTypeId or name substring (e.g. Chaos Orb)" },
        new { Id = "drop_uniques", NameRu = "Выбить N уникальных предметов", NameEn = "Drop N Unique Items", NeedsFilter = false, FilterHintRu = "", FilterHintEn = "" },
        new { Id = "delve_depth", NameRu = "Достичь глубины Спуска (Delve)", NameEn = "Reach Delve Depth", NeedsFilter = false, FilterHintRu = "", FilterHintEn = "" },
        new { Id = "playtime_hours", NameRu = "Провести N часов в игре", NameEn = "Play for N Hours", NeedsFilter = false, FilterHintRu = "", FilterHintEn = "" },
        new { Id = "quest_flag", NameRu = "Получить квестовый флаг", NameEn = "Obtain Quest Flag", NeedsFilter = true, FilterKind = "text", FilterHintRu = "ID квестового флага (напр. a10q3_kitava_killed)", FilterHintEn = "Quest flag ID (e.g. a10q3_kitava_killed)" },
        new { Id = "manual", NameRu = "Ручной зачёт админом (ивент / конкурс)", NameEn = "Manual Admin Grant (event / contest)", NeedsFilter = false, FilterHintRu = "", FilterHintEn = "" },
    ];

    static readonly object[] ChallengeKillFilterCatalog =
    [
        new { Id = "any", NameRu = "Любые монстры", NameEn = "Any Monsters" },
        new { Id = "rare", NameRu = "Редкие (Rare)", NameEn = "Rare Monsters" },
        new { Id = "map_boss", NameRu = "Боссы карт и актов", NameEn = "Map & Act Bosses" },
        new { Id = "pinnacle", NameRu = "Пиннакл-боссы", NameEn = "Pinnacle Bosses" },
        new { Id = "uber", NameRu = "Убер-боссы (85+)", NameEn = "Uber Bosses (85+)" },
        new { Id = "league_boss", NameRu = "Лиговые боссы", NameEn = "League Bosses" },
    ];

    static readonly object[] ChallengeDifficultyCatalog =
    [
        new { Id = "easy", NameRu = "Лёгкое", NameEn = "Easy", DefaultPoints = 1 },
        new { Id = "medium", NameRu = "Среднее", NameEn = "Medium", DefaultPoints = 2 },
        new { Id = "hard", NameRu = "Сложное", NameEn = "Hard", DefaultPoints = 4 },
        new { Id = "uber", NameRu = "Убер", NameEn = "Uber", DefaultPoints = 8 },
    ];

    async Task<bool> TryHandleChallengesApiAsync(HttpListenerContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/challenges/state")
        {
            await WriteJsonAsync(ctx, 200, BuildChallengesAdminStatePayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/challenges/save")
        {
            var req = await ReadJsonAsync<ChallengesConfig>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            _state.SetChallengesConfig(req);
            await WriteJsonAsync(ctx, 200, new { Ok = true, State = BuildChallengesAdminStatePayload() }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/challenges/reset")
        {
            _state.ResetAllChallenges();
            await WriteJsonAsync(ctx, 200, new { Ok = true, State = BuildChallengesAdminStatePayload() }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/challenges/starter-pack")
        {
            var starter = ChallengesConfig.BuildStarterPack(_cosmeticsDrops);
            await WriteJsonAsync(ctx, 200, new { Ok = true, Config = starter }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/challenges/rewards/search")
        {
            string type = (ctx.Request.QueryString["type"] ?? "currency").Trim().ToLowerInvariant();
            string q = (ctx.Request.QueryString["q"] ?? "").Trim();
            await WriteJsonAsync(ctx, 200, new { Items = SearchChallengeRewards(type, q) }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/challenges/account/grant")
        {
            var req = await ReadJsonAsync<ChallengeGrantRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Account) || string.IsNullOrWhiteSpace(req.ChallengeId))
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Account and ChallengeId are required" }).ConfigureAwait(false);
                return true;
            }
            bool ok = _challengesEngine.AdminSetChallengeState(req.Account, req.ChallengeId, req.Completed, req.ResetClaimed);
            if (!ok)
            {
                await WriteJsonAsync(ctx, 404, new { Error = "Challenge not found" }).ConfigureAwait(false);
                return true;
            }
            await WriteJsonAsync(ctx, 200, new { Ok = true, State = BuildChallengesAdminStatePayload() }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    object BuildChallengesAdminStatePayload()
    {
        var cfg = _state.Current.Challenges;
        var completionRates = _challengesEngine.ComputeCompletionPercentages(cfg);
        var summaries = _challengesEngine.BuildAccountSummaries(cfg);
        var rotations = cfg.Challenges
            .Select(c => c.Rotation)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(r => r.Equals(cfg.ActiveRotation, StringComparison.OrdinalIgnoreCase))
            .ThenBy(r => r, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var accountsOut = new List<object>(summaries.Count);
        foreach (var s in summaries)
        {
            var snap = _telemetryService.GetSnapshot(s.Account);
            var save = _challengesEngine.GetAccountSaveCopy(s.Account);
            var perChallenge = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            foreach (var ch in cfg.Challenges)
            {
                var (prog, done, claimed, atUtc, byChar) = _challengesEngine.GetChallengeProgressForAccount(ch, s.Account, snap, save);
                perChallenge[ch.Id] = new
                {
                    Progress = prog,
                    Completed = done,
                    Claimed = claimed,
                    CompletedAtUtc = atUtc,
                    CompletedByCharacter = byChar,
                };
            }

            accountsOut.Add(new
            {
                s.Account,
                s.LastCharacter,
                s.CompletedCount,
                s.TotalActiveChallenges,
                s.EarnedPoints,
                s.TotalActivePoints,
                s.UnclaimedRewardsCount,
                Telemetry = snap is null ? null : new
                {
                    snap.TotalKills,
                    snap.RareKills,
                    snap.MapBossKills,
                    snap.PinnacleKills,
                    snap.UberKills,
                    snap.LeagueBossKills,
                    snap.Deaths,
                    snap.MapsCompleted,
                    snap.MaxMapTierCompleted,
                    snap.CurrenciesUsed,
                    snap.CorruptedItems,
                    snap.UniqueDrops,
                    snap.MaxLevel,
                    snap.MaxParagonLevel,
                    snap.MaxDelveDepth,
                    snap.PlaytimeSeconds,
                    snap.LastSeenUtc,
                },
                Progress = perChallenge,
            });
        }

        return new
        {
            Config = cfg,
            RewardIcons = BuildRewardIconMap(cfg),
            ActiveCount = cfg.Enabled ? cfg.Challenges.Count(c => c.Status == "active") : 0,
            Rotations = rotations,
            CompletionRates = completionRates,
            Accounts = accountsOut,
            Catalogs = new
            {
                Conditions = ChallengeConditionCatalog,
                KillFilters = ChallengeKillFilterCatalog,
                Difficulties = ChallengeDifficultyCatalog,
            },
        };
    }

    /// <summary>"type|target" -> art path for every reward in the config (admin UI icons).</summary>
    Dictionary<string, string> BuildRewardIconMap(ChallengesConfig cfg)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in cfg.Challenges.SelectMany(c => c.Rewards).Concat(cfg.Milestones.SelectMany(m => m.Rewards)))
        {
            string key = $"{r.Type}|{r.Target}";
            if (map.ContainsKey(key)) continue;
            string art = RewardIconArt(r);
            if (art.Length > 0) map[key] = art;
        }
        return map;
    }

    object RewardWithIcon(ChallengeReward r) => new { r.Type, r.Target, r.Label, r.Amount, IconArt = RewardIconArt(r) };

    string RewardIconArt(ChallengeReward r)
    {
        switch ((r.Type ?? "").ToLowerInvariant())
        {
            case "currency":
            case "item":
            {
                string a = IconCatalog.ByBaseId(r.Target);
                return a.Length > 0 ? a : IconCatalog.ByBaseName(r.Label);
            }
            case "unique":
            {
                var d = _uniqueCatalog.ByKey(r.Target ?? "");
                return IconCatalog.ForUnique(d?.Name ?? r.Label, d?.BaseTypeId, d?.BaseName);
            }
            default:
                return "";
        }
    }

    List<object> SearchChallengeRewards(string type, string q)
    {
        var results = new List<object>();
        const int Limit = 40;

        if (type == "mtx")
        {
            var list = _cosmeticsDrops.Cosmetics
                .Where(c => !c.Name.Contains("Expired", StringComparison.OrdinalIgnoreCase)
                    && (string.IsNullOrEmpty(q)
                        || c.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || c.Kind.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || c.Hash.ToString().Contains(q, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(c => CosmeticsDropsEngine.IsPet(c))
                .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Take(Limit);

            foreach (var c in list)
            {
                results.Add(new
                {
                    Target = c.Hash.ToString(),
                    Label = c.Name,
                    Sub = $"{c.Kind}{(c.Value > 0 ? $" · {c.Value} pts" : "")}",
                    IsPet = CosmeticsDropsEngine.IsPet(c),
                });
            }
            return results;
        }

        if (type == "unique")
        {
            var list = _uniqueCatalog.All
                .Where(u => string.IsNullOrEmpty(q)
                    || u.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || u.BaseName.Contains(q, StringComparison.OrdinalIgnoreCase))
                .Take(Limit);

            foreach (var u in list)
            {
                results.Add(new
                {
                    Target = u.Key,
                    Label = u.Name,
                    Sub = $"{u.BaseName} ({u.Category})",
                    IconArt = IconCatalog.ForUnique(u.Name, u.BaseTypeId, u.BaseName),
                });
            }
            return results;
        }

        if (Program.Items is not null)
        {
            bool onlyCurrency = type == "currency";
            var list = Program.Items.All
                .Where(b => b.Supported
                    && !string.IsNullOrWhiteSpace(b.Name)
                    && (!onlyCurrency || b.Class.Contains("Currency", StringComparison.OrdinalIgnoreCase)
                        || b.Id.StartsWith("Metadata/Items/Currency/", StringComparison.OrdinalIgnoreCase)
                        || b.Id.StartsWith("Metadata/Items/DivinationCards/", StringComparison.OrdinalIgnoreCase)
                        || b.Id.StartsWith("Metadata/Items/Scarabs/", StringComparison.OrdinalIgnoreCase))
                    && (string.IsNullOrEmpty(q)
                        || b.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || b.Id.Contains(q, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(b => string.IsNullOrEmpty(q) ? 0 : (b.Name.StartsWith(q, StringComparison.OrdinalIgnoreCase) ? 0 : 1))
                .ThenBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
                .Take(Limit);

            foreach (var b in list)
            {
                results.Add(new
                {
                    Target = b.Id,
                    Label = b.Name,
                    Sub = $"{b.Class} (max stack {b.MaxStack})",
                    IconArt = IconCatalog.ByBaseId(b.Id),
                });
            }
        }

        return results;
    }

    // ---- Read-Only Guest Portal Endpoint (GET /api/portal/challenges) -------------------------

    object BuildPortalChallengesPayload(HttpListenerContext ctx)
    {
        var cfg = _state.Current.Challenges;
        if (!cfg.Enabled) return new { Enabled = false };
        string requestedAccount = (ctx.Request.QueryString["account"] ?? "").Trim();
        string requestedRotation = (ctx.Request.QueryString["rotation"] ?? "").Trim();

        var visibleChallenges = cfg.Challenges
            .Where(c => !string.Equals(c.Status, "hidden", StringComparison.OrdinalIgnoreCase))
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.TitleRu, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var rotations = visibleChallenges
            .Select(c => c.Rotation)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(r => r.Equals(cfg.ActiveRotation, StringComparison.OrdinalIgnoreCase))
            .ThenBy(r => r, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var accounts = _challengesEngine.ListKnownAccounts()
            .Where(a => !(_moderation?.IsAccountHiddenFromPortal(a) == true))
            .ToList();
        bool requestedHidden = !string.IsNullOrEmpty(requestedAccount)
            && _moderation?.IsAccountHiddenFromPortal(requestedAccount) == true;
        string selectedAccount = !string.IsNullOrEmpty(requestedAccount) && !requestedHidden
            ? accounts.FirstOrDefault(a => a.Equals(requestedAccount, StringComparison.OrdinalIgnoreCase)) ?? requestedAccount
            : (accounts.Count > 0 ? accounts[0] : "");

        var snap = !string.IsNullOrEmpty(selectedAccount) ? _telemetryService.GetSnapshot(selectedAccount) : null;
        var save = !string.IsNullOrEmpty(selectedAccount) ? _challengesEngine.GetAccountSaveCopy(selectedAccount) : null;
        var rates = _challengesEngine.ComputeCompletionPercentages(cfg, accounts);

        var activeChallenges = visibleChallenges.Where(c => c.Status == "active").ToList();
        int totalActive = activeChallenges.Count;
        int totalPoints = activeChallenges.Sum(c => c.Points);

        int playerDone = 0;
        int playerPoints = 0;
        int playerUnclaimed = 0;

        var challengesOut = new List<object>();
        foreach (var ch in visibleChallenges)
        {
            var (prog, done, claimed, atUtc, byChar) = _challengesEngine.GetChallengeProgressForAccount(ch, selectedAccount, snap, save);
            if (done)
            {
                if (ch.Status == "active")
                {
                    playerDone++;
                    playerPoints += ch.Points;
                }
                if (!claimed) playerUnclaimed++;
            }

            if (!string.IsNullOrEmpty(requestedRotation)
                && !ch.Rotation.Equals(requestedRotation, StringComparison.OrdinalIgnoreCase))
                continue;

            challengesOut.Add(new
            {
                ch.Id,
                ch.TitleRu,
                ch.TitleEn,
                ch.DescriptionRu,
                ch.DescriptionEn,
                ch.Difficulty,
                ch.Points,
                ch.Rotation,
                ch.Status,
                ch.ConditionType,
                ch.TargetValue,
                ch.OptionalFilter,
                Rewards = ch.Rewards.Select(RewardWithIcon).ToList(),
                CompletionPct = rates.GetValueOrDefault(ch.Id, 0.0),
                Progress = prog,
                Completed = done,
                Claimed = claimed,
                CompletedAtUtc = atUtc,
                CompletedByCharacter = byChar,
            });
        }

        var milestonesOut = new List<object>();
        foreach (var ms in cfg.Milestones.OrderBy(m => m.Threshold))
        {
            ChallengeProgressEntry? entry = null;
            if (save is not null) save.Milestones.TryGetValue(ms.Id, out entry);
            long cur = string.Equals(ms.Metric, "points", StringComparison.OrdinalIgnoreCase) ? playerPoints : playerDone;
            bool done = entry is { Completed: true } || cur >= ms.Threshold;
            bool claimed = entry is { Claimed: true };
            if (entry is { Completed: true, Claimed: false }) playerUnclaimed++;

            milestonesOut.Add(new
            {
                ms.Id,
                ms.TitleRu,
                ms.TitleEn,
                ms.Metric,
                ms.Threshold,
                Rewards = ms.Rewards.Select(RewardWithIcon).ToList(),
                Progress = Math.Min(cur, ms.Threshold),
                Completed = done,
                Claimed = claimed,
            });
        }

        return new
        {
            Enabled = cfg.Enabled,
            ActiveRotation = cfg.ActiveRotation,
            Rotations = rotations,
            Accounts = accounts,
            SelectedAccount = selectedAccount,
            TotalActive = totalActive,
            TotalPoints = totalPoints,
            PlayerSummary = string.IsNullOrEmpty(selectedAccount) ? null : new
            {
                Account = selectedAccount,
                LastCharacter = snap?.LastCharacter ?? "",
                Completed = playerDone,
                Points = playerPoints,
                Unclaimed = playerUnclaimed,
                TotalKills = snap?.TotalKills ?? 0,
                MapsCompleted = snap?.MapsCompleted ?? 0,
                MaxLevel = snap?.MaxLevel ?? 0,
                MaxParagonLevel = snap?.MaxParagonLevel ?? 0,
                MaxDelveDepth = snap?.MaxDelveDepth ?? 0,
                PlaytimeHours = (snap?.PlaytimeSeconds ?? 0) / 3600,
            },
            Challenges = challengesOut,
            Milestones = milestonesOut,
        };
    }

    static void AppendChallengesPatchNotes(List<string> lines, BalanceSnapshot snap, bool ru)
    {
        var cfg = snap.Challenges;
        if (!cfg.Enabled) return;
        var active = cfg.Challenges.Where(c => c.Status == "active").ToList();
        if (active.Count == 0 && cfg.Milestones.Count == 0) return;

        lines.Add("");
        lines.Add(ru ? "=== Достижения и награды ===" : "=== Challenges & Rewards ===");
        lines.Add(ru
            ? $"• Активных достижений: {active.Count} (всего очков: {active.Sum(c => c.Points)}), вех: {cfg.Milestones.Count}"
            : $"• Active challenges: {active.Count} (total points: {active.Sum(c => c.Points)}), milestones: {cfg.Milestones.Count}");
        lines.Add(ru
            ? "• Команды в игре: /challenges (прогресс) и /claim (забрать награды)"
            : "• In-game commands: /challenges (progress) and /claim (collect rewards)");
    }
}
