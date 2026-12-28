using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    static async Task<object> HandleDepositAsync(V14Engine v14, InspectEngine inspector, InspectEngine.Session session,
        string path, JsonElement body)
    {
        var deposit = v14.Deposit ?? throw new StudioOperationError(503);
        if (path == "/api/v14/deposit/request")
        {
            Exact(body, "token");
            return await deposit.Request(session, inspector.Resolve(session, TextField(body,"token"))).ConfigureAwait(false);
        }
        if (path == "/api/v14/deposit/confirm")
        {
            Exact(body, "code");
            return deposit.Confirm(session, TextField(body,"code"));
        }
        if (body.ValueKind == JsonValueKind.Undefined) return deposit.ReadOrSet(session);
        Exact(body, "version", "enabled", "priorities");
        var rows = body.GetProperty("priorities").EnumerateArray().Select(r =>
        {
            Exact(r, "affinity", "tabs");
            return new DepositEngine.Priority(r.GetProperty("affinity").GetInt32(),
                r.GetProperty("tabs").EnumerateArray().Select(x => x.GetString() ?? throw new StudioOperationError(400)).ToArray());
        }).ToArray();
        return deposit.ReadOrSet(session, TextField(body,"version"), body.GetProperty("enabled").GetBoolean(), rows);
    }
}
