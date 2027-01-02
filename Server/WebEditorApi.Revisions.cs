using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    sealed record RevisionRestoreRequest(string? Id);
    sealed record RevisionCommitRequest(string? Section, string? Reason);

    static readonly Dictionary<string, (string Section, string Reason)> ConfigMutationRoutes = new(StringComparer.Ordinal)
    {
        ["/api/trees/breach/save"] = ("trees", "breach_save"),
        ["/api/trees/node/save"] = ("trees", "node_save"),
        ["/api/trees/node/reset"] = ("trees", "node_reset"),
        ["/api/trees/mastery/save"] = ("trees", "mastery_save"),
        ["/api/trees/mastery/reset"] = ("trees", "mastery_reset"),
        ["/api/trees/bulk"] = ("trees", "bulk"),
        ["/api/trees/import"] = ("trees", "import"),
        ["/api/trees/reset"] = ("trees", "reset"),
        ["/api/gem/save"] = ("gems", "save"),
        ["/api/gem/reset"] = ("gems", "reset"),
        ["/api/awakened/save"] = ("gems", "awakened_save"),
        ["/api/unique/save"] = ("uniques", "save"),
        ["/api/unique/reset"] = ("uniques", "reset"),
        ["/api/idols/config"] = ("idols", "save"),
        ["/api/idols/mod/save"] = ("idols", "mod_save"),
        ["/api/idols/mod/reset"] = ("idols", "mod_reset"),
        ["/api/idols/reset"] = ("idols", "reset"),
        ["/api/loot/bosses/save"] = ("loot", "boss_save"),
        ["/api/loot/bosses/reset"] = ("loot", "boss_reset"),
        ["/api/loot/save"] = ("loot", "save"),
        ["/api/loot/reset"] = ("loot", "reset"),
        ["/api/loot/item/save"] = ("loot", "item_save"),
        ["/api/loot/unique/save"] = ("loot", "unique_save"),
        ["/api/loot/unique/apply-global"] = ("loot", "unique_save"),
        ["/api/exciting/save"] = ("exciting", "save"),
        ["/api/exciting/reset"] = ("exciting", "reset"),
        ["/api/gamba/save"] = ("gamba", "save"),
        ["/api/gamba/price-level"] = ("gamba", "save"),
        ["/api/gamba/reset"] = ("gamba", "reset"),
        ["/api/gamba/item/save"] = ("gamba", "item_save"),
        ["/api/gamba/copy-from-loot"] = ("gamba", "copy_from_loot"),
        ["/api/faustus/save"] = ("gamba", "faustus_save"),
        ["/api/faustus/reset"] = ("gamba", "faustus_reset"),
        ["/api/cosmetics/save"] = ("cosmetics", "save"),
        ["/api/cosmetics/reset"] = ("cosmetics", "reset"),
        ["/api/crafting/save"] = ("crafting", "save"),
        ["/api/crafting/reset"] = ("crafting", "reset"),
        ["/api/crafting/lab-orb/config"] = ("laborb", "save"),
        ["/api/crafting/lab-orb/reset"] = ("laborb", "reset"),
        ["/api/leagues/save"] = ("leagues", "save"),
        ["/api/leagues/reset"] = ("leagues", "reset"),
        ["/api/difficulty/save"] = ("difficulty", "save"),
        ["/api/difficulty/reset"] = ("difficulty", "reset"),
        ["/api/affliction/save"] = ("affliction", "save"),
        ["/api/affliction/reset"] = ("affliction", "reset"),
        ["/api/restored/cadiro-fated/config"] = ("cadiro", "save"),
        ["/api/restored/cadiro-fated/reset"] = ("cadiro", "reset"),
        ["/api/restored/mirage/config"] = ("mirage", "save"),
        ["/api/restored/mirage/reset"] = ("mirage", "reset"),
        ["/api/fastcampaign/save"] = ("fastcampaign", "save"),
        ["/api/fastcampaign/reset"] = ("fastcampaign", "reset"),
        ["/api/skipcampaign/save"] = ("skipcampaign", "save"),
        ["/api/skipcampaign/reset"] = ("skipcampaign", "reset"),
        ["/api/qol/save"] = ("campaign", "save"),
        ["/api/qol/config"] = ("campaign", "save"),
        ["/api/qol/reset"] = ("campaign", "reset"),
        ["/api/chat/config"] = ("chathub", "save"),
        ["/api/chat/reset"] = ("chathub", "reset"),
        ["/api/drop-feed/config"] = ("dropfeed", "save"),
        ["/api/drop-feed/reset"] = ("dropfeed", "reset"),
        ["/api/death-recap/config"] = ("deathrecap", "save"),
        ["/api/tree-multipliers"] = ("treeMultipliers", "save"),
        ["/api/spectres"] = ("spectres", "save"),
        ["/api/polish"] = ("polish", "save"),
        ["/api/sandbox/tools/config"] = ("sandbox", "save"),
        ["/api/sandbox/withdraw/config"] = ("sandbox", "save"),
        ["/api/save-states/config"] = ("saveStates", "save"),
        ["/api/admin/automation"] = ("automation", "save"),
        ["/api/admin/item-rules"] = ("itemRules", "save"),
        ["/api/admin/sentinel"] = ("sentinel", "save"),
        ["/api/admin/outfits"] = ("outfits", "save"),
        ["/api/admin/namesmith"] = ("namesmith", "save"),
        ["/api/v14/deposit/commands"] = ("stashCommands", "save"),
        ["/api/admin/targeted-drops"] = ("targetedDrops", "save"),
        ["/api/death-recap/reset"] = ("deathrecap", "reset"),
        ["/api/challenges/save"] = ("challenges", "save"),
        ["/api/challenges/reset"] = ("challenges", "reset"),
        ["/api/ladder/save"] = ("ladder", "save"),
        ["/api/ladder/reset"] = ("ladder", "reset"),
        ["/api/access/save"] = ("access", "save"),
        ["/api/access/reset"] = ("access", "reset"),
        ["/api/profiles/apply"] = ("presets", "preset_apply"),
        ["/api/presets/apply"] = ("presets", "preset_apply"),
        ["/api/loot/fullstack/save"] = ("loot", "fullstack_save"),
        ["/api/loot/fullstack/reset"] = ("loot", "fullstack_reset"),
        ["/api/loot/anticlutter/save"] = ("loot", "anticlutter_save"),
        ["/api/loot/anticlutter/reset"] = ("loot", "anticlutter_reset"),
        ["/api/loot/smartid/save"] = ("loot", "smartid_save"),
        ["/api/loot/smartid/reset"] = ("loot", "smartid_reset"),
        ["/api/presets/import"] = ("presets", "preset_import"),
    };

    static bool TryGetRevisionMutationMeta(string method, string path, out (string Section, string Reason) meta)
    {
        if (string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
        {
            if (ConfigMutationRoutes.TryGetValue(path, out meta))
                return true;
            if (TryResolveV14MutationMeta(path, out meta))
                return true;
        }
        meta = default;
        return false;
    }

    async Task SyncBalanceAsync()
    {
        if (_uniqueHooks is { IsRegistered: false }) _uniqueHooks.SyncAll();
        if (_idolHooks is { IsRegistered: false }) _idolHooks.SyncRanges();
        if (_lootHooks is { IsRegistered: false }) _lootHooks.SyncSourceOverlays();
        if (_craftingEngine is { IsRegistered: false }) _craftingEngine.SyncAll();
        if (_leaguesEngine is { IsRegistered: false }) _leaguesEngine.SyncAll();
        if (_monsterDifficultyEngine is { IsRegistered: false }) _monsterDifficultyEngine.SyncAll();
        if (_campaignEngine is { IsRegistered: false })
        {
            _campaignEngine.SyncAll();
            _campaignEngine.SyncFastCampaign();
        }
        _v14Engine?.SyncFromState();
        _ladderService?.InvalidateCache();
        if (_campaignEngine is not null)
            await _campaignEngine.RefreshOnlinePlayersAsync(progression: true).ConfigureAwait(false);
    }

    async Task<bool> TryHandleRevisionsApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/revisions")
        {
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                MaxRevisions = RevisionHistoryService.MaxRevisions,
                Revisions = _revisions.ListSummaries(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/revisions/commit")
        {
            RevisionCommitRequest? req = null;
            try { req = await ReadJsonAsync<RevisionCommitRequest>(ctx).ConfigureAwait(false); }
            catch (System.Text.Json.JsonException) { }

            string section = string.IsNullOrWhiteSpace(req?.Section) ? "system" : req.Section.Trim();
            string reason = string.IsNullOrWhiteSpace(req?.Reason) ? "partial_batch_save" : req.Reason.Trim();
            RevisionSummary? committed = null;
            try
            {
                committed = _revisions.RecordSnapshot(section, reason, isSafety: false);
            }
            catch (Exception ex)
            {
                _log($"[revisions] explicit commit failed ({section}/{reason}): {ex.Message}");
                await WriteJsonAsync(ctx, 500, new { Ok = false, Error = "Failed to record revision snapshot." }).ConfigureAwait(false);
                return true;
            }
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Revision = committed,
                Revisions = _revisions.ListSummaries(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/revisions/restore")
        {
            ctx.Response.Headers["Cache-Control"] = "no-store";
            RevisionRestoreRequest? req;
            try { req = await ReadJsonAsync<RevisionRestoreRequest>(ctx).ConfigureAwait(false); }
            catch (System.Text.Json.JsonException) { req = null; }

            if (!_revisions.TryLoadRevision(req?.Id, out var target, out bool invalidId))
            {
                if (invalidId)
                {
                    await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid_revision_id", Error = "Invalid revision id." }).ConfigureAwait(false);
                    return true;
                }
                await WriteJsonAsync(ctx, 404, new { Ok = false, Code = "revision_not_found", Error = "Revision not found." }).ConfigureAwait(false);
                return true;
            }

            if (!IsLocalRequest(ctx) && (_revisions.ChangesSpectres(target!) || _revisions.ChangesTreeMultipliers(target!)))
            {
                await WriteJsonAsync(ctx, 403, new { Ok = false, Code = "local_only" });
                return true;
            }
            if (_revisions.ChangesSandbox(target!) && !SandboxLocal(ctx) || _revisions.ChangesSaveStates(target!) &&
                (_port != 7075 || !IsLocalRequest(ctx) || ctx.Request.Headers["X-BS-SaveStates"] != "1"))
            {
                await WriteJsonAsync(ctx, 403, new { Ok = false, Code = "forbidden" });
                return true;
            }
            if (_revisions.ChangesStashCommands(target!) && !HasStashOwner(ctx))
            {
                ctx.Response.Headers["Cache-Control"] = "no-store";
                await WriteJsonAsync(ctx, 403, new { Ok = false, Code = "stash_owner_required" });
                return true;
            }
            bool prevExternal = _access.Current.ListenExternal;
            bool prevPortalEnabled = _access.Current.PortalPortEnabled;
            int prevPortalPort = _access.Current.PortalPort;

            var safety = _revisions.RestoreWithSafety(target!);
            await SyncBalanceAsync().ConfigureAwait(false);

            var curAcc = _access.Current;
            bool rebindAdmin = prevExternal != curAcc.ListenExternal && IsAdminListening;
            bool rebindPortalOnly = !rebindAdmin && IsAdminListening
                && (prevPortalEnabled != curAcc.PortalPortEnabled || prevPortalPort != curAcc.PortalPort);
            if (rebindPortalOnly)
                ApplyListenerMode(curAcc.ListenExternal, curAcc.PortalPortEnabled, curAcc.PortalPort, keepAdmin: true);

            try
            {
                await WriteJsonAsync(ctx, 200, new
                {
                    Ok = true,
                    Version = _state.Version,
                    RestoredId = target!.Id,
                    SafetyRevision = safety,
                    Revisions = _revisions.ListSummaries(),
                    ListenerModeChanged = rebindAdmin || rebindPortalOnly,
                    AdminRebound = rebindAdmin,
                }).ConfigureAwait(false);
            }
            finally
            {
                if (rebindAdmin && IsAdminListening)
                {
                    var latest = _access.Current;
                    ApplyListenerMode(latest.ListenExternal, latest.PortalPortEnabled, latest.PortalPort, keepAdmin: false);
                }
            }
            return true;
        }

        return false;
    }
}
