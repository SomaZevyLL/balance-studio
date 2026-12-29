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

    static readonly HashSet<string> ValidFormulaRoles = new(StringComparer.Ordinal)
    {
        "all",
        "editable",
        "calc",
        "diagnostic",
    };

    static bool IsValidFormulaIdParam(string id)
    {
        if (id.Length == 0 || id.Length > 128) return false;
        foreach (char ch in id)
        {
            if (ch < 0x21 || ch > 0x7E) return false;
        }
        return true;
    }

    internal static (int Status, object Payload) HandleFormulaLabRead(
        StudioHttpContext ctx,
        BalanceSnapshot snapshot,
        FormulaLabEngine engine)
    {
        _ = snapshot;
        bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);

        // Optional single-formula read-only detail lookup (?id=<formulaId>) strictly on admin :7075.
        string? rawId = ctx.Request.QueryString["id"];
        if (!string.IsNullOrWhiteSpace(rawId))
        {
            string cleanId = rawId.Trim();
            if (!IsValidFormulaIdParam(cleanId))
                return (400, new { Ok = false, Code = "invalid", Error = "Invalid 'id' parameter." });

            var detail = engine.GetCatalogDetail(cleanId, ru);
            if (!detail.Available)
            {
                return (503, new
                {
                    Ok = false,
                    Code = "unavailable",
                    Error = "Formula catalog is unavailable.",
                });
            }
            if (!detail.Found || detail.Row is null)
            {
                return (404, new
                {
                    Ok = false,
                    Code = "missing",
                    Error = "Formula not found.",
                });
            }
            return (200, new
            {
                Ok = true,
                Version = detail.QuantitiesVersion,
                Row = detail.Row,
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
                return (400, new { Ok = false, Code = "invalid", Error = "Invalid 'page' parameter." });
            page = parsedPage;
        }

        string group = (ctx.Request.QueryString["group"] ?? "all").Trim().ToLowerInvariant();
        if (group.Length == 0) group = "all";
        if (!ValidFormulaGroups.Contains(group))
            return (400, new { Ok = false, Code = "invalid", Error = "Invalid 'group' parameter." });

        string role = (ctx.Request.QueryString["role"] ?? "all").Trim().ToLowerInvariant();
        if (role.Length == 0) role = "all";
        if (!ValidFormulaRoles.Contains(role))
            return (400, new { Ok = false, Code = "invalid", Error = "Invalid 'role' parameter." });

        bool editableOnly = false;
        string? rawEditable = ctx.Request.QueryString["editable"];
        if (!string.IsNullOrWhiteSpace(rawEditable))
        {
            string trimmed = rawEditable.Trim();
            if (trimmed == "1") editableOnly = true;
            else if (trimmed == "0") editableOnly = false;
            else return (400, new { Ok = false, Code = "invalid", Error = "Invalid 'editable' parameter." });
        }

        var result = engine.QueryCatalog(rawQuery, page, group, editableOnly, ru, role: role);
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
            PageSize = FormulaLabEngine.PageSize,
            Total = result.Total,
            TotalCatalog = result.TotalCatalog,
            Version = result.QuantitiesVersion,
            Counts = result.Counts,
            Rows = result.Rows,
        });
    }
}
