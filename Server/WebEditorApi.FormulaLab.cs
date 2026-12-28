namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    static readonly HashSet<string> ValidFormulaGroups = new(StringComparer.Ordinal)
    {
        "all",
        "combat",
        "league",
        "other",
    };

    internal static (int Status, object Payload) HandleFormulaLabRead(
        StudioHttpContext ctx,
        BalanceSnapshot snapshot,
        FormulaLabEngine engine)
    {
        _ = snapshot;
        string rawQuery = (ctx.Request.QueryString["q"] ?? "").Trim();
        if (rawQuery.Length > V14MaxQueryLength)
            rawQuery = rawQuery[..V14MaxQueryLength];

        int page = 1;
        string? rawPage = ctx.Request.QueryString["page"];
        if (!string.IsNullOrWhiteSpace(rawPage))
        {
            if (!int.TryParse(rawPage.Trim(), out int parsedPage) || parsedPage < 1)
                return (400, new { Ok = false, Code = "invalid", Error = "Invalid 'page' parameter." });
            page = parsedPage;
        }

        string group = (ctx.Request.QueryString["group"] ?? "all").Trim().ToLowerInvariant();
        if (group.Length == 0) group = "all";
        if (!ValidFormulaGroups.Contains(group))
            return (400, new { Ok = false, Code = "invalid", Error = "Invalid 'group' parameter." });

        bool editableOnly = false;
        string? rawEditable = ctx.Request.QueryString["editable"];
        if (!string.IsNullOrWhiteSpace(rawEditable))
        {
            string trimmed = rawEditable.Trim();
            if (trimmed == "1") editableOnly = true;
            else if (trimmed == "0") editableOnly = false;
            else return (400, new { Ok = false, Code = "invalid", Error = "Invalid 'editable' parameter." });
        }

        bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);

        var result = engine.QueryCatalog(rawQuery, page, group, editableOnly, ru);
        if (!result.Available)
        {
            return (503, new
            {
                Ok = false,
                Code = "unavailable",
                Error = "Formula catalog is unavailable.",
            });
        }

        return (200, new
        {
            Ok = true,
            Page = result.Page,
            Total = result.Total,
            TotalCatalog = result.TotalCatalog,
            Version = result.QuantitiesVersion,
            Rows = result.Rows,
        });
    }
}
