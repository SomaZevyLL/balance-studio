using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    /// <summary>
    /// Admin-only chat-command console API. Registered ONLY on the primary admin listener (behind CheckAuthorization),
    /// never on the Guest Portal listener.
    /// </summary>
    async Task<bool> TryHandleConsoleApiAsync(HttpListenerContext ctx, string method, string path)
    {
        if (!path.StartsWith("/api/console/", StringComparison.Ordinal)) return false;

        if (method == "GET" && path == "/api/console/meta")
        {
            string? player = ctx.Request.QueryString["player"];
            await WriteJsonAsync(ctx, 200, _console.GetMeta(player)).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/console/complete")
        {
            string kind = ctx.Request.QueryString["kind"] ?? "";
            string q = ctx.Request.QueryString["q"] ?? "";
            int limit = int.TryParse(ctx.Request.QueryString["limit"], out int l) ? l : 25;
            await WriteJsonAsync(ctx, 200, _console.Complete(kind, q, limit)
                .Select(c => new { value = c.Value, detail = c.Detail })).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/console/execute")
        {
            var req = await ReadJsonAsync<ConsoleExecuteRequest>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { ok = false, error = "Invalid JSON payload." }).ConfigureAwait(false);
                return true;
            }
            var res = await _console.ExecuteAsync(req).ConfigureAwait(false);
            await WriteJsonAsync(ctx, 200, res).ConfigureAwait(false);
            return true;
        }

        return false;
    }
}
