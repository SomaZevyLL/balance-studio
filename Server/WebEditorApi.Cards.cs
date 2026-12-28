namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    const string V14CardsCatalogPath = "/api/v14/cards/catalog";

    internal static object BuildCardsMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        CardsEngine engine)
    {
        _ = ctx;
        return engine.BuildMeta(snapshot);
    }

    async Task<bool> TryHandleV14CardsAsync(StudioHttpContext ctx, string method, string path)
    {
        if (!string.Equals(path, V14CardsCatalogPath, StringComparison.Ordinal))
            return false;

        if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Response.Headers["Allow"] = "GET";
            await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method", Error = "Method not allowed." }).ConfigureAwait(false);
            return true;
        }

        var engine = _v14Engine?.Cards;
        if (engine is null || engine.IsDisposed)
        {
            await WriteJsonAsync(ctx, 503, new { Ok = false, Code = "unavailable", Error = "Divination card catalog is unavailable." }).ConfigureAwait(false);
            return true;
        }

        var (query, page, pageSize) = ParseV14Pagination(ctx);
        var (rows, total, clampedPage) = engine.QueryCatalog(query, page, pageSize);
        await WriteJsonAsync(ctx, 200, new
        {
            Ok = true,
            Rows = rows,
            Total = total,
            Page = clampedPage,
        }).ConfigureAwait(false);
        return true;
    }
}
