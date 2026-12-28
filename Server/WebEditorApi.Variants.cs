namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal static (int Status, object Payload) HandleV14VariantsRead(
        StudioHttpContext ctx,
        VariantsEngine? engine,
        bool isPortal)
    {
        string kind = (ctx.Request.QueryString["kind"] ?? VariantsEngine.KindFoulborn).Trim().ToLowerInvariant();
        if (kind.Length == 0) kind = VariantsEngine.KindFoulborn;
        if (kind is not (VariantsEngine.KindFoulborn or VariantsEngine.KindVestigial))
        {
            return (400, new
            {
                Ok = false,
                Code = "invalid",
                Error = "Invalid 'kind' parameter. Expected 'foulborn' or 'vestigial'.",
            });
        }

        string rawQuery = (ctx.Request.QueryString["q"] ?? "").Trim();
        if (rawQuery.Length > V14MaxQueryLength)
            rawQuery = rawQuery[..V14MaxQueryLength];

        int page = 1;
        string? rawPage = ctx.Request.QueryString["page"];
        if (!string.IsNullOrWhiteSpace(rawPage))
        {
            if (!int.TryParse(rawPage.Trim(), out int parsedPage) || parsedPage < 1)
            {
                return (400, new
                {
                    Ok = false,
                    Code = "invalid",
                    Error = "Invalid 'page' parameter.",
                });
            }
            page = parsedPage;
        }

        bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);

        if (engine is null || engine.IsDisposed)
        {
            return (503, new
            {
                Ok = false,
                Code = "unavailable",
                Error = "Unique variants catalog is unavailable.",
            });
        }

        var result = engine.Query(kind, rawQuery, page, V14PageSize, ru, isPortal);
        if (!result.Available)
        {
            return (503, new
            {
                Ok = false,
                Code = "unavailable",
                Error = "Unique variants catalog is unavailable.",
            });
        }

        return (200, new
        {
            Ok = true,
            Kind = result.Kind,
            Rows = result.Rows,
            Total = result.Total,
            TotalRows = result.TotalRows,
            CatalogTotalNames = result.CatalogTotalNames,
            CatalogTotalRows = result.CatalogTotalRows,
            Page = result.Page,
        });
    }

    async Task WritePortalV14VariantsAsync(StudioHttpContext ctx)
    {
        var (status, payload) = HandleV14VariantsRead(ctx, _v14Engine?.Variants, isPortal: true);
        await WriteJsonAsync(ctx, status, payload).ConfigureAwait(false);
    }
}
