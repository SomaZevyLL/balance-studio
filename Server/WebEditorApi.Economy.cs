namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static object BuildEconomyMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        EconomyEngine engine)
    {
        _ = ctx;
        return engine.BuildAdminMeta(snapshot);
    }

    async Task WritePortalV14EconomyAsync(StudioHttpContext ctx)
    {
        var engine = _v14Engine?.Economy;
        if (engine is null || engine.IsDisposed)
        {
            await WriteJsonAsync(ctx, 404, new { Ok = false, Code = "missing", Error = "Economy summary is not published." }).ConfigureAwait(false);
            return;
        }

        var (query, page, pageSize) = ParseV14Pagination(ctx);
        var (available, rows, total, clampedPage) = engine.QueryPortalEconomy(IsPlayerPublicationEnabled(), query, page, pageSize);
        if (!available)
        {
            await WriteJsonAsync(ctx, 404, new { Ok = false, Code = "missing", Error = "Economy summary is not published." }).ConfigureAwait(false);
            return;
        }

        await WriteJsonAsync(ctx, 200, new
        {
            Ok = true,
            Rows = rows,
            Total = total,
            Page = clampedPage,
        }).ConfigureAwait(false);
    }
}
