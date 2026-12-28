namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static (int Status, object Payload) HandleV14SeedsRead(
        StudioHttpContext ctx,
        SeedsEngine? engine,
        bool isPortal)
    {
        int version = SeedsEngine.DefaultVersion;
        string? rawV = ctx.Request.QueryString["v"];
        if (!string.IsNullOrWhiteSpace(rawV))
        {
            if (!int.TryParse(rawV.Trim(), out int parsedV))
                return (400, new { Ok = false, Code = "invalid", Error = "Invalid 'v' parameter." });
            if (parsedV < SeedsEngine.MinVersion || parsedV > SeedsEngine.MaxVersion)
                return (422, new { Ok = false, Code = "range", Error = $"Version must be between {SeedsEngine.MinVersion} and {SeedsEngine.MaxVersion}." });
            version = parsedV;
        }

        int seed = SeedsEngine.DefaultSeed;
        string? rawSeed = ctx.Request.QueryString["seed"];
        if (!string.IsNullOrWhiteSpace(rawSeed))
        {
            if (!int.TryParse(rawSeed.Trim(), out int parsedSeed))
                return (400, new { Ok = false, Code = "invalid", Error = "Invalid 'seed' parameter." });
            if (parsedSeed < SeedsEngine.MinSeed || parsedSeed > SeedsEngine.MaxSeed)
                return (422, new { Ok = false, Code = "range", Error = $"Seed must be between {SeedsEngine.MinSeed} and {SeedsEngine.MaxSeed}." });
            seed = parsedSeed;
        }

        string? rawNode = ctx.Request.QueryString["node"];
        if (string.IsNullOrWhiteSpace(rawNode))
            return (400, new { Ok = false, Code = "invalid", Error = "Query parameter 'node' is required." });

        if (!int.TryParse(rawNode.Trim(), out int parsedNode))
            return (400, new { Ok = false, Code = "invalid", Error = "Invalid 'node' parameter." });
        if (parsedNode < SeedsEngine.MinNode || parsedNode > SeedsEngine.MaxNode)
            return (422, new { Ok = false, Code = "range", Error = $"Node must be between {SeedsEngine.MinNode} and {SeedsEngine.MaxNode}." });

        bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);

        if (engine is null || engine.IsDisposed)
        {
            return (503, new
            {
                Ok = false,
                Code = "unavailable",
                Error = "Abyss jewel calculator is unavailable.",
            });
        }

        string sessionKey = BuildSeedsSessionKey(ctx, isPortal);
        var outcome = engine.Calculate(version, seed, (ushort)parsedNode, ru, sessionKey);
        if (!outcome.Ok)
        {
            if (outcome.Status == 429)
                ctx.Response.Headers["Retry-After"] = "1";
            return (outcome.Status, new
            {
                Ok = false,
                Code = outcome.ErrorCode ?? "invalid",
                Error = outcome.ErrorMessage ?? "Request failed.",
            });
        }

        return (200, new
        {
            Ok = true,
            Version = outcome.Version,
            JewelName = outcome.JewelName,
            Seed = outcome.Seed,
            Node = outcome.Node,
            NodeName = outcome.NodeName,
            PathDependent = outcome.PathDependent,
            Conditional = true,
            Note = outcome.Note,
            Rows = outcome.Rows,
            Total = outcome.Rows.Length,
            Page = 1,
        });
    }

    static string BuildSeedsSessionKey(StudioHttpContext ctx, bool isPortal)
    {
        string prefix = isPortal ? "portal:" : "admin:";
        string? cookie = GetSessionCookie(ctx);
        if (!string.IsNullOrWhiteSpace(cookie))
            return prefix + "s:" + cookie;
        string? ip = ctx.Request.RemoteEndPoint?.Address?.ToString();
        return prefix + "ip:" + (string.IsNullOrWhiteSpace(ip) ? "local" : ip);
    }

    async Task WritePortalV14SeedsAsync(StudioHttpContext ctx)
    {
        var (status, payload) = HandleV14SeedsRead(ctx, _v14Engine?.Seeds, isPortal: true);
        await WriteJsonAsync(ctx, status, payload).ConfigureAwait(false);
    }
}
