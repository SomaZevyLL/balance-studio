using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    /// <summary>
    /// Admin-only Stash Tabs management API.
    /// Registered ONLY on the primary admin listener (port 7075, behind CheckAuthorization).
    /// NEVER exposed on the isolated read-only Guest Portal listener (port 7076).
    /// </summary>
    async Task<bool> TryHandleStashAdminApiAsync(HttpListenerContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/access/stash/meta")
        {
            await WriteJsonAsync(ctx, 200, _stashAdmin.GetMeta()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/access/stash/list")
        {
            string account = (ctx.Request.QueryString["account"] ?? "").Trim();
            string? stashKey = ctx.Request.QueryString["stashKey"] ?? ctx.Request.QueryString["league"];
            if (string.IsNullOrWhiteSpace(account))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Query parameter 'account' is required." }).ConfigureAwait(false);
                return true;
            }
            await WriteJsonAsync(ctx, 200, _stashAdmin.GetStashTabs(account, stashKey)).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/access/stash/grant")
        {
            var req = await ReadJsonAsync<StashGrantRequest>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Error = "Invalid JSON payload." }).ConfigureAwait(false);
                return true;
            }

            string remote = ctx.Request.RemoteEndPoint?.Address?.ToString() ?? "web";
            var result = await _stashAdmin.GrantTabsAsync(req, "web-admin", remote).ConfigureAwait(false);
            bool ok = result.GetType().GetProperty("Ok")?.GetValue(result) is true;
            await WriteJsonAsync(ctx, ok ? 200 : 400, result).ConfigureAwait(false);
            return true;
        }

        return false;
    }
}
