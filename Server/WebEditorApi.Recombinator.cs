namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    const string V14RecombinatorCatalogPath = "/api/v14/recombinator/catalog";

    internal static (int Status, object Payload) HandleV14RecombinatorCompare(
        StudioHttpContext ctx,
        RecombinatorPreview? engine)
    {
        bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
        if (engine is null || engine.IsDisposed)
        {
            return (503, new
            {
                Ok = false,
                Code = "unavailable",
                Error = ru ? "Расчёт недоступен" : "Calculation unavailable",
            });
        }

        if (ctx.Request.QueryString["mode"] is { } mode)
        {
            if (mode != "3.18")
                return (422, new { Ok = false, Code = "mode", Error = ru ? "Неизвестный режим." : "Unknown mode." });
            return engine.Compare318(ctx.Request.QueryString["pair"], ctx.Request.QueryString["rev"], ru);
        }
        var outcome = engine.Compare(
            ctx.Request.QueryString["pair"],
            ctx.Request.QueryString["a"],
            ctx.Request.QueryString["b"],
            ctx.Request.QueryString["rev"],
            ru);

        if (!outcome.Ok)
        {
            return (outcome.Status, new
            {
                Ok = false,
                Code = outcome.Code ?? "invalid",
                Error = outcome.Error ?? (ru ? "Ошибка расчёта." : "Calculation error."),
            });
        }

        return (200, new
        {
            Ok = true,
            Revision = outcome.Revision,
            Pair = new
            {
                Compatible = outcome.Compatible,
                Base0 = outcome.Base0Name,
                Base1 = outcome.Base1Name,
                Ilvl0 = outcome.Ilvl0,
                Ilvl1 = outcome.Ilvl1,
            },
            Rows = outcome.Rows,
            Delta = outcome.Delta,
            Total = 2,
            Page = 1,
        });
    }

    async Task<bool> TryHandleV14RecombinatorAsync(StudioHttpContext ctx, string method, string path)
    {
        if (!string.Equals(path, V14RecombinatorCatalogPath, StringComparison.Ordinal))
            return false;

        if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Response.Headers["Allow"] = "GET";
            await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method", Error = "Method not allowed for read-only section." }).ConfigureAwait(false);
            return true;
        }

        bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
        var engine = _v14Engine?.Recombinator;
        if (engine is null || engine.IsDisposed)
        {
            await WriteJsonAsync(ctx, 503, new
            {
                Ok = false,
                Code = "unavailable",
                Error = ru ? "Расчёт недоступен" : "Calculation unavailable",
            }).ConfigureAwait(false);
            return true;
        }

        var (status, payload) = engine.GetCatalog(ru, ctx.Request.QueryString["mode"] == "3.18");
        await WriteJsonAsync(ctx, status, payload).ConfigureAwait(false);
        return true;
    }
}
