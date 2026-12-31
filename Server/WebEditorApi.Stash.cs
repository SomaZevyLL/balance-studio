using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    /// <summary>
    /// Admin-only Stash Tabs management API.
    /// Registered ONLY on the primary admin listener (port 7075, behind CheckAuthorization).
    /// NEVER exposed on the isolated read-only Guest Portal listener (port 7076).
    /// </summary>
    async Task<bool> TryHandleStashAdminApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/access/stash/meta")
        {
            await WriteJsonAsync(ctx, 200, _stashAdmin.GetMeta());
            return true;
        }

        if (method == "GET" && path == "/api/access/stash/list")
        {
            string account = (ctx.Request.QueryString["account"] ?? "").Trim();
            string? stashKey = ctx.Request.QueryString["stashKey"] ?? ctx.Request.QueryString["league"];
            if (string.IsNullOrWhiteSpace(account))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Query parameter 'account' is required." });
                return true;
            }
            await WriteJsonAsync(ctx, 200, _stashAdmin.GetStashTabs(account, stashKey));
            return true;
        }

        if (method == "POST" && path is "/api/access/stash/organise" or "/api/access/stash/undo" or "/api/access/stash/remove-tab")
        {
            StashEditRequest? req;
            try { req = await ReadJsonAsync<StashEditRequest>(ctx); }
            catch (System.Text.Json.JsonException) { req = null; }
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid_payload" });
                return true;
            }
            string remote = ctx.Request.RemoteEndPoint?.Address?.ToString() ?? "web";
            var result = path switch
            {
                "/api/access/stash/organise" => await _stashAdmin.OrganiseStashAsync(req, "web-admin", remote),
                "/api/access/stash/remove-tab" => await _stashAdmin.RemoveTabAsync(req, "web-admin", remote),
                _ => await _stashAdmin.UndoStashAsync(req, "web-admin", remote),
            };
            await WriteJsonAsync(ctx, result.Ok ? 200 : result.Code == "stash_changed" ? 409 : 400, result);
            return true;
        }

        if (method == "POST" && path == "/api/access/stash/grant")
        {
            StashGrantRequest? req;
            try { req = await ReadJsonAsync<StashGrantRequest>(ctx); }
            catch (System.Text.Json.JsonException) { req = null; }
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid_payload" });
                return true;
            }

            string remote = ctx.Request.RemoteEndPoint?.Address?.ToString() ?? "web";
            var result = await _stashAdmin.GrantAsync(req, "web-admin", remote);
            await WriteJsonAsync(ctx, result.Ok ? 200 : 400, result);
            return true;
        }

        return false;
    }
}
