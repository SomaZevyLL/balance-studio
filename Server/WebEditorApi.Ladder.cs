using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    sealed record LadderSnapshotNowRequest(string? Label, string? League);
    sealed record LadderSnapshotDeleteRequest(string? Id);

    async Task<bool> TryHandleLadderApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/character-stats")
        {
            await WriteStatsAsync(ctx, _telemetryService, BuildStats).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/ladder/state")
        {
            await WriteJsonAsync(ctx, 200, BuildLadderAdminStatePayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/ladder/character")
        {
            var (status, payload) = await BuildPortalLadderCharacterPayload(ctx, includeShadowBanned: true);
            await WriteJsonAsync(ctx, status, payload).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/ladder/pob")
        {
            var (status, payload) = BuildPortalLadderPobPayload(ctx, includeShadowBanned: true);
            await WriteJsonAsync(ctx, status, payload).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/ladder/save")
        {
            var req = await ReadJsonAsync<LadderConfig>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            _state.SetLadderConfig(req);
            await WriteJsonAsync(ctx, 200, new { Ok = true, State = BuildLadderAdminStatePayload() }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/ladder/reset")
        {
            _state.ResetAllLadder();
            await WriteJsonAsync(ctx, 200, new { Ok = true, State = BuildLadderAdminStatePayload() }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/ladder/snapshot-now")
        {
            var req = await ReadJsonAsync<LadderSnapshotNowRequest>(ctx).ConfigureAwait(false);
            var (groupId, savedCount) = _ladderService.CaptureManualSnapshotNow(req?.Label ?? "", req?.League);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                GroupId = groupId,
                SavedCount = savedCount,
                State = BuildLadderAdminStatePayload(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/ladder/snapshot/delete")
        {
            var req = await ReadJsonAsync<LadderSnapshotDeleteRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Id))
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Snapshot Id is required" }).ConfigureAwait(false);
                return true;
            }
            bool ok = _ladderService.Snapshots.DeleteGroup(req.Id);
            await WriteJsonAsync(ctx, ok ? 200 : 404, new
            {
                Ok = ok,
                State = BuildLadderAdminStatePayload(),
            }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    object BuildLadderAdminStatePayload()
    {
        var cfg = _state.Current.Ladder;
        var allRows = _ladderService.BuildAllRows(includeHidden: false, includeShadowBanned: true);
        var effectiveStart = _ladderService.GetEffectiveLeagueStartUtc(allRows);
        var topPreview = allRows
            .OrderByDescending(r => r.EffectiveLevel)
            .ThenByDescending(r => r.Experience)
            .Take(10)
            .Select((r, idx) => new
            {
                Rank = idx + 1,
                r.Name,
                r.Account,
                r.League,
                r.ClassName,
                r.AscendancyName,
                r.Level,
                r.ParagonLevel,
                r.IsOnline,
                r.MainSkill,
                MainSkillIcon = IconCatalog.ForGem(r.MainSkill),
                r.TotalKills,
                r.Deaths,
                r.PlaytimeSeconds,
                r.SnapshotCount,
            })
            .ToList();

        var leagues = allRows
            .Select(r => r.League)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(l => l, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new
        {
            Config = cfg,
            EffectiveLeagueStartUtc = effectiveStart.ToString("O"),
            TotalCharacters = allRows.Count,
            OnlineCount = allRows.Count(r => r.IsOnline),
            Leagues = leagues,
            Accounts = _ladderService.ListAllAccountsForAdmin(),
            SnapshotGroups = _ladderService.Snapshots.GetGroupsSummary(),
            TopPreview = topPreview,
        };
    }

    // ---- Public Read-Only Guest Portal Ladder Endpoints (GET only) ----------------------------

    object BuildPortalLadderPayload(StudioHttpContext ctx)
    {
        var qs = ctx.Request.QueryString;
        return _ladderService.BuildLadderQueryResult(
            league: qs["league"],
            sort: qs["sort"],
            dir: qs["dir"],
            classFilter: qs["class"],
            query: qs["q"]);
    }

    internal static async Task WriteStatsAsync(StudioHttpContext ctx, PlayerTelemetryService telemetry,
        Func<string, string, object?> build)
    {
        var characters = telemetry.Characters();
        var name = ctx.Request.QueryString["name"];
        var account = ctx.Request.QueryString["account"];
        var selected = characters.FirstOrDefault(c => name is null ||
            (c.Name.Equals(name, StringComparison.OrdinalIgnoreCase) &&
            (account is null || c.Account.Equals(account, StringComparison.OrdinalIgnoreCase))));
        var stats = selected.Name is null ? null : build(selected.Account, selected.Name);
        await WriteJsonAsync(ctx, 200, new
        {
            Characters = characters.Select(c => new { c.Name, c.Account }),
            Stats = stats
        }).ConfigureAwait(false);
    }

    static readonly string[] KnownStatCurrencies =
    [
        "Mirror of Kalandra", "Divine Orb", "Exalted Orb", "Chaos Orb",
        "Orb of Annulment", "Ancient Orb", "Harbinger's Orb", "Veiled Orb",
        "Orb of Alchemy", "Vaal Orb", "Regal Orb", "Orb of Scouring",
        "Orb of Regret", "Blessed Orb", "Gemcutter's Prism", "Chromatic Orb",
        "Orb of Fusing", "Jeweller's Orb", "Orb of Alteration", "Orb of Augmentation",
        "Orb of Transmutation", "Orb of Chance", "Scroll of Wisdom", "Portal Scroll",
        "Armourer's Scrap", "Blacksmith's Whetstone", "Glassblower's Bauble", "Cartographer's Chisel",
    ];

    object? BuildStats(string account, string name)
    {
        var raw = _telemetryService.Snapshot(account, name);
        long playedSec = _telemetryService.GetEffectivePlayedSeconds(
            account, name, PlayerTelemetryService.TryReadCorePlayedSeconds(name), raw?.Online == true);
        if (raw is null && playedSec <= 0) return null;

        var record = raw ?? new StudioCharacterStats { Name = name };
        record.Seconds = playedSec;
        record.DeathAreas = _telemetryService.SanitizeDeathAreas(record.DeathAreas);
        record.DeathKinds = PlayerTelemetryService.NormalizeDeathKinds(record.DeathKinds);

        var currencyArt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var currencyIcons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var curr in record.Currency.Keys.Concat(record.Crafts.Keys).Concat(KnownStatCurrencies))
        {
            if (string.IsNullOrWhiteSpace(curr) || currencyArt.ContainsKey(curr)) continue;
            string art = IconCatalog.ByBaseName(curr);
            if (string.IsNullOrEmpty(art)) continue;
            currencyArt[curr] = art;
            if (IconCatalog.CachedIcon(art) is { } uri)
                currencyIcons[curr] = uri;
        }
        string rarestIcon = "", rarestArt = "";
        if (!string.IsNullOrWhiteSpace(record.Rarest))
        {
            rarestArt = IconCatalog.ForUnique(record.Rarest);
            if (!string.IsNullOrEmpty(rarestArt) && IconCatalog.CachedIcon(rarestArt) is { } rareUri)
                rarestIcon = rareUri;
        }

        var save = _challengesEngine.GetAccountSaveCopy(account);
        var challenges = _state.Current.Challenges;
        var completed = challenges.Challenges
            .Where(c => c.Status == "active" && save.Challenges.TryGetValue(c.Id, out var entry)
                && entry.Completed && name.Equals(entry.CompletedByCharacter, StringComparison.OrdinalIgnoreCase))
            .Select(c => new { c.TitleRu, c.TitleEn }).ToArray();
        bool enabled = _cosmeticsDrops.Cfg.Enabled;
        var mtx = enabled ? _cosmeticsDrops.GetAccountStats(account) : default;
        return new
        {
            Record = record,
            CurrencyArt = currencyArt,
            RarestArt = rarestArt,
            CurrencyIcons = currencyIcons,
            RarestIcon = rarestIcon,
            ChallengesEnabled = challenges.Enabled,
            Completed = completed,
            MtxEnabled = enabled,
            Owned = mtx.OwnedCosmetics,
            Total = mtx.TotalCosmetics
        };
    }

    async Task<(int Status, object Payload)> BuildPortalLadderCharacterPayload(StudioHttpContext ctx, bool includeShadowBanned = false)
    {
        if (!IsPlayerPublicationEnabled())
            return (200, new { Enabled = false, Found = false });

        string name = (ctx.Request.QueryString["name"] ?? "").Trim();
        string snapshot = (ctx.Request.QueryString["snapshot"] ?? "live").Trim();
        if (name.Length == 0)
            return (400, new { Error = "Query parameter 'name' is required" });

        var (build, available) = _ladderService.GetCharacterBuild(name, snapshot, includeShadowBanned: includeShadowBanned);
        if (build is null || (!includeShadowBanned && !IsAccountPubliclyVisible(build.Account)))
            return (404, new { Enabled = true, Found = false, Error = "Character or snapshot not found" });

        PublicSpectre[] spectres = [];
        if (!includeShadowBanned && Spectres?.Active == true && snapshot == "live" && build.SnapshotId == "live"
            && (ctx.Request.QueryString["snapshot"] is null or "live")
            && ctx.Request.QueryString.AllKeys.All(key => key is "name" or "snapshot")
            && SpectreLibraryService.Online(build.Account, build.League, build.Name) is { } player)
        {
            // Read the live fighters on the game thread. The admin book never crosses this boundary.
            var active = await Spectres.Request(player, "inspect");
            // Publication, moderation and even character ownership can change while waiting for the area.
            var (current, _) = _ladderService.GetCharacterBuild(name, snapshot, includeShadowBanned: false);
            if (current is null || current.Account != build.Account || current.League != build.League
                || current.Name != build.Name || !IsAccountPubliclyVisible(current.Account))
                return (404, new { Enabled = true, Found = false, Error = "Character or snapshot not found" });
            bool visible = active.Code == "ok" && Spectres.Active && ReferenceEquals(player,
                SpectreLibraryService.Online(current.Account, current.League, current.Name));
            spectres = SpectreStatsInspector.Project(active.Spectres, snapshot, current.SnapshotId, visible, includeShadowBanned);
        }

        int effectiveParagon = LadderService.ResolveEffectiveParagon(build.ParagonLevel, _state.Current.Difficulty.Paragon);
        var normalizedBuild = effectiveParagon == build.ParagonLevel
            ? build
            : build with { ParagonLevel = effectiveParagon };

        return (200, new
        {
            Enabled = true,
            Found = true,
            RequestedSnapshot = snapshot,
            Stats = BuildStats(normalizedBuild.Account, normalizedBuild.Name),
            Build = EnrichBuildIcons(normalizedBuild),
            MainSkillIcon = IconCatalog.ForGem(normalizedBuild.MainSkill),
            AvailableSnapshots = available,
            Spectres = spectres,
        });
    }

    /// <summary>Fills IconArt for snapshots captured before icons existed (resolved by name at serve time).</summary>
    static BuildSnapshot EnrichBuildIcons(BuildSnapshot b)
    {
        static SnapshotGem G(SnapshotGem g) => g.IconArt.Length > 0 ? g : g with { IconArt = IconCatalog.ForGem(g.Name) };
        return b with
        {
            Equipment = b.Equipment.Select(BuildSnapshotService.SafeItemName).Select(i => (i.IconArt.Length > 0 ? i : i with
            {
                IconArt = string.Equals(i.Rarity, "Unique", StringComparison.OrdinalIgnoreCase)
                    ? IconCatalog.ForUnique(i.Name, null, i.BaseName)
                    : IconCatalog.ByBaseName(i.BaseName),
            }) with { Gems = i.Gems.Select(G).ToList() }).ToList(),
            SkillGroups = b.SkillGroups.Select(s => s with { Gems = s.Gems.Select(G).ToList() }).ToList(),
        };
    }

    (int Status, object Payload) BuildPortalLadderPobPayload(StudioHttpContext ctx, bool includeShadowBanned = false)
    {
        if (!IsPlayerPublicationEnabled())
            return (403, new { Error = "Ladder is currently disabled" });

        string name = (ctx.Request.QueryString["name"] ?? "").Trim();
        string snapshot = (ctx.Request.QueryString["snapshot"] ?? "live").Trim();
        if (name.Length == 0)
            return (400, new { Error = "Query parameter 'name' is required" });

        var (build, _) = _ladderService.GetCharacterBuild(name, snapshot, includeShadowBanned: includeShadowBanned);
        if (build is null || (!includeShadowBanned && !IsAccountPubliclyVisible(build.Account)))
            return (404, new { Error = "Character or snapshot not found" });

        int effectiveParagon = LadderService.ResolveEffectiveParagon(build.ParagonLevel, _state.Current.Difficulty.Paragon);
        var exportBuild = effectiveParagon == build.ParagonLevel
            ? build
            : build with { ParagonLevel = effectiveParagon };

        var (code, xmlBytes) = PobExportService.GenerateCode(exportBuild);
        return (200, new
        {
            Code = code,
            Character = exportBuild.Name,
            SnapshotLabel = exportBuild.SnapshotLabel,
            ByteLength = xmlBytes,
        });
    }
}
