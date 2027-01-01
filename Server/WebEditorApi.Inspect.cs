using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    const string PrivateCookie = "bs_stash_session";

    InspectEngine.Session PrivateSession(StudioHttpContext ctx, InspectEngine inspector)
    {
        if (!IsLocalRequest(ctx) || !CheckAuthorization(ctx).Authorized) throw new StudioOperationError(403);
        string ip = ctx.Request.RemoteEndPoint!.Address.ToString();
        string? auth = GetSessionCookie(ctx);
        if (_access.ValidateSession(auth)) return new(ip + "/auth/" + auth, () => _access.ValidateSession(auth));
        var session = inspector.Local(ip, ctx.Request.Cookies[PrivateCookie]?.Value,
            () => !_access.Current.HasPassword || _access.Current.BypassPasswordOnLocalhost, out var issued);
        if (issued != null)
            ctx.Response.Headers.Add("Set-Cookie", $"{PrivateCookie}={issued}; Path=/api/; HttpOnly; SameSite=Strict; Max-Age=300");
        return session;
    }

    static void Exact(JsonElement e, params string[] names)
    {
        if (e.ValueKind != JsonValueKind.Object || e.EnumerateObject().Count() != names.Length ||
            names.Any(k => !e.TryGetProperty(k, out _))) throw new StudioOperationError(400);
    }

    static string TextField(JsonElement e, string name) => e.GetProperty(name).GetString() is { Length: > 0 } value
        ? value : throw new StudioOperationError(400);

    static int NumberParam(string? s, int min) => int.TryParse(s, out int n)
        ? n >= min && n <= int.MaxValue/12 ? n : throw new StudioOperationError(422)
        : throw new StudioOperationError(400);

    async Task<bool> TryHandlePrivateV14Async(StudioHttpContext ctx, string method, string path)
    {
        bool read = path is "/api/v14/inspect" or "/api/v14/inspect/targets" or "/api/v14/trade" or "/api/v14/rates"
            or "/api/v14/deposit" or "/api/v14/deposit/rules" or "/api/v14/deposit/commands";
        bool write = path is "/api/v14/rates/preview" or "/api/v14/rates/publish" or "/api/v14/deposit"
            or "/api/v14/deposit/request" or "/api/v14/deposit/confirm" or "/api/v14/deposit/rules"
            or "/api/v14/deposit/rules/delete" or "/api/v14/deposit/explain" or "/api/v14/deposit/unbind"
            or "/api/v14/deposit/commands";
        if (!read && !write) return false;
        ctx.Response.Headers["Cache-Control"] = "no-store";
        int status;
        object result;
        try
        {
            if (!IsLocalRequest(ctx)) throw new StudioOperationError(403);
            if (!(read && method == "GET" || write && method == "POST"))
            {
                ctx.Response.Headers["Allow"] = read ? (write ? "GET, POST" : "GET") : "POST";
                throw new StudioOperationError(405);
            }
            if (_v14Engine is not { IsDisposed: false, Inspect: { } inspector } v14) throw new StudioOperationError(503);
            var session = PrivateSession(ctx, inspector);
            var args = ctx.Request.QueryString;
            if (args.AllKeys.Any(k => k == null || args.GetValues(k)?.Length != 1)) throw new StudioOperationError(400);
            string q = args["q"]?.Trim() ?? "";
            if (q.Length > 80) throw new StudioOperationError(422);
            int page = NumberParam(args["page"] ?? "1", 1);
            bool en = args["lang"] == "en";
            JsonElement body = default;
            if (method == "POST")
            {
                if (args.Count != 0) throw new StudioOperationError(400);
                var (valid, large, bytes) = await ReadV14BodyBytesAsync(ctx).ConfigureAwait(false);
                if (large) throw new StudioOperationError(413);
                if (!valid || !V14JsonStrict.TryParseStrictObject(bytes, out body, out _)) throw new StudioOperationError(400);
            }
            result = path switch
            {
                "/api/v14/inspect/targets" => new { ok = true, rows = inspector.List(session, q)
                    .Select(x => new { x.Token, x.Target.Account, x.Target.League }) },
                "/api/v14/inspect" => InspectEngine.Read(inspector.Resolve(session, args["token"] ?? ""),
                    args["tab"] == null ? null : NumberParam(args["tab"], 0), page, q, en),
                "/api/v14/trade" => ReadTrade(v14, inspector.Resolve(session, args["token"] ?? ""), page, q, en),
                "/api/v14/rates" or "/api/v14/rates/preview" or "/api/v14/rates/publish" =>
                    HandleRates(v14, session, path, body, args["league"], q, page, args["gameLeague"]),
                _ => await HandleDepositAsync(v14, inspector, session, path, body).ConfigureAwait(false)
            };
            status = 200;
        }
        catch (Exception ex)
        {
            status = ex switch
            {
                StudioOperationError err => err.Status,
                InvalidOperationException or JsonException or FormatException or OverflowException or KeyNotFoundException => 400,
                _ => 500
            };
            string code = status switch
            {
                400 => "invalid", 403 => "forbidden", 404 => "missing", 405 => "method", 409 => "conflict",
                413 => "too_large", 422 => "range", 503 => "unavailable", _ => "io"
            };
            result = new { ok = false, code, error = code };
        }
        await WriteJsonAsync(ctx, status, result).ConfigureAwait(false);
        return true;
    }
}
