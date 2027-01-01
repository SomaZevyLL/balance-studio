using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    static object HandleRates(V14Engine v14, InspectEngine.Session session, string path, JsonElement body,
        string? league, string q, int page, string? gameLeague = null)
    {
        var rates = v14.Rates ?? throw new StudioOperationError(503);
        if (path == "/api/v14/rates") return rates.Read(league, q, page, gameLeague);
        if (path == "/api/v14/rates/publish")
        {
            Exact(body, "stamp", "token");
            return rates.Publish(session.Id, TextField(body, "stamp"), TextField(body, "token"));
        }
        if (body.TryGetProperty("restoreId", out _))
        {
            Exact(body, "stamp", "restoreId");
            return rates.Preview(session.Id, TextField(body, "stamp"), null, null, TextField(body, "restoreId"));
        }
        Exact(body, "stamp", "league", "edits");
        var edits = body.GetProperty("edits").EnumerateArray().Select(e =>
        {
            Exact(e, "baseId", "chaos", "volume");
            return new RatesEngine.Edit(TextField(e, "baseId"), e.GetProperty("chaos").GetDouble(), e.GetProperty("volume").GetDouble());
        }).ToArray();
        return rates.Preview(session.Id, TextField(body, "stamp"), TextField(body, "league"), edits, null);
    }
}
