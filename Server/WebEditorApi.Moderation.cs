using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    sealed record ModerationKickRequest(string? Account, string? Character, string? Reason, bool Logout = false);
    sealed record ModerationBanRequest(string? Account, string? Ip, string? Reason, int? DurationMinutes);
    sealed record ModerationUnbanRequest(string? Id, string? Account, string? Ip);
    sealed record ModerationMuteRequest(string? Account, string? Mode, string? Reason, int? DurationMinutes);
    sealed record ModerationAccountOnlyRequest(string? Account);
    sealed record ModerationShadowBanRequest(
        string? Account,
        double? DropQuantityMult,
        double? DropRarityMult,
        double? GoldMult,
        double? XpMult,
        bool? SuppressUniqueDrops,
        bool? HideFromPublicPortal,
        string? Reason,
        int? DurationMinutes);
    sealed record ModerationBuffSaveRequest(
        string? Account,
        List<AccountStatMod>? StatMods,
        double? XpMult,
        double? DropQuantityMult,
        double? DropRarityMult,
        string? Note);
    sealed record ModerationDeleteCharacterRequest(string? Account, string? Character, string? ConfirmName);

    /// <summary>
    /// Admin-only moderation endpoints (strictly dispatched on port 7075 after CheckAuthorization,
    /// never exposed on the guest portal port 7076, never recorded in RevisionHistoryService or PatchNotes).
    /// </summary>
    async Task<bool> TryHandleModerationApiAsync(HttpListenerContext ctx, string method, string path)
    {
        if (!path.StartsWith("/api/moderation/", StringComparison.Ordinal))
            return false;

        if (_moderation is null)
        {
            await WriteJsonAsync(ctx, 503, new { Ok = false, Error = "Moderation service is unavailable." }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/moderation/overview")
        {
            await WriteJsonAsync(ctx, 200, _moderation.GetOverviewPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/moderation/kick")
        {
            var req = await ReadJsonAsync<ModerationKickRequest>(ctx).ConfigureAwait(false);
            if (req is null || (string.IsNullOrWhiteSpace(req.Account) && string.IsNullOrWhiteSpace(req.Character)))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Account or character is required." }).ConfigureAwait(false);
                return true;
            }
            var res = await _moderation.KickAsync(req.Account, req.Character, req.Reason, req.Logout).ConfigureAwait(false);
            await WriteJsonAsync(ctx, res.Ok ? 200 : 400, new
            {
                res.Ok,
                res.KickedCount,
                res.KickedCharacters,
                res.LogoutRequested,
                res.Error,
                Overview = _moderation.GetOverviewPayload(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/moderation/ban")
        {
            var req = await ReadJsonAsync<ModerationBanRequest>(ctx).ConfigureAwait(false);
            if (req is null || (string.IsNullOrWhiteSpace(req.Account) && string.IsNullOrWhiteSpace(req.Ip)))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Account or IP is required." }).ConfigureAwait(false);
                return true;
            }
            if (!string.IsNullOrWhiteSpace(req.Ip) && ModerationStore.NormalizeIp(req.Ip).Length == 0)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid IP address." }).ConfigureAwait(false);
                return true;
            }
            var (ban, kickedCount) = await _moderation.BanAsync(req.Account, req.Ip, req.Reason, req.DurationMinutes, "admin").ConfigureAwait(false);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Ban = ban,
                KickedCount = kickedCount,
                Overview = _moderation.GetOverviewPayload(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/moderation/unban")
        {
            var req = await ReadJsonAsync<ModerationUnbanRequest>(ctx).ConfigureAwait(false);
            if (req is null || (string.IsNullOrWhiteSpace(req.Id) && string.IsNullOrWhiteSpace(req.Account) && string.IsNullOrWhiteSpace(req.Ip)))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Ban id, account, or IP is required." }).ConfigureAwait(false);
                return true;
            }
            int removed = _moderation.Unban(req.Id, req.Account, req.Ip);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Removed = removed,
                Overview = _moderation.GetOverviewPayload(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/moderation/mute")
        {
            var req = await ReadJsonAsync<ModerationMuteRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Account))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Account is required." }).ConfigureAwait(false);
                return true;
            }
            var mute = _moderation.Mute(req.Account, req.Mode, req.Reason, req.DurationMinutes);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Mute = mute,
                Overview = _moderation.GetOverviewPayload(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/moderation/unmute")
        {
            var req = await ReadJsonAsync<ModerationAccountOnlyRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Account))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Account is required." }).ConfigureAwait(false);
                return true;
            }
            bool removed = _moderation.Unmute(req.Account);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Removed = removed,
                Overview = _moderation.GetOverviewPayload(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/moderation/shadow-ban")
        {
            var req = await ReadJsonAsync<ModerationShadowBanRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Account))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Account is required." }).ConfigureAwait(false);
                return true;
            }
            var shadow = _moderation.ShadowBan(
                req.Account,
                req.DropQuantityMult,
                req.DropRarityMult,
                req.GoldMult,
                req.XpMult,
                req.SuppressUniqueDrops,
                req.HideFromPublicPortal,
                req.Reason,
                req.DurationMinutes);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                ShadowBan = shadow,
                Overview = _moderation.GetOverviewPayload(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/moderation/shadow-unban")
        {
            var req = await ReadJsonAsync<ModerationAccountOnlyRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Account))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Account is required." }).ConfigureAwait(false);
                return true;
            }
            bool removed = _moderation.ShadowUnban(req.Account);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Removed = removed,
                Overview = _moderation.GetOverviewPayload(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/moderation/buffs/save")
        {
            var req = await ReadJsonAsync<ModerationBuffSaveRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Account))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Account is required." }).ConfigureAwait(false);
                return true;
            }
            var (buff, refreshedOnline) = await _moderation.SaveAccountBuffsAsync(
                req.Account,
                req.StatMods,
                req.XpMult,
                req.DropQuantityMult,
                req.DropRarityMult,
                req.Note).ConfigureAwait(false);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Buff = buff,
                RefreshedOnline = refreshedOnline,
                Overview = _moderation.GetOverviewPayload(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/moderation/buffs/clear")
        {
            var req = await ReadJsonAsync<ModerationAccountOnlyRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Account))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Account is required." }).ConfigureAwait(false);
                return true;
            }
            var (removed, refreshedOnline) = await _moderation.ClearAccountBuffsAsync(req.Account).ConfigureAwait(false);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Removed = removed,
                RefreshedOnline = refreshedOnline,
                Overview = _moderation.GetOverviewPayload(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/moderation/character/delete")
        {
            var req = await ReadJsonAsync<ModerationDeleteCharacterRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Character))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Character name is required." }).ConfigureAwait(false);
                return true;
            }
            var res = await _moderation.DeleteCharacterAsync(req.Account, req.Character, req.ConfirmName).ConfigureAwait(false);
            await WriteJsonAsync(ctx, res.Ok ? 200 : 400, new
            {
                res.Ok,
                res.Account,
                res.Character,
                res.WasOnline,
                res.BackupPath,
                res.LegacyMoved,
                res.Error,
                Overview = _moderation.GetOverviewPayload(),
            }).ConfigureAwait(false);
            return true;
        }

        return false;
    }
}
