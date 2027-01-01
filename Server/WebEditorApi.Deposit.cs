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
            return await deposit.Request(session, inspector.Resolve(session, TextField(body,"token")));
        }
        if (path == "/api/v14/deposit/confirm")
        {
            Exact(body, "code");
            return deposit.Confirm(session, TextField(body,"code"));
        }
        if (path == "/api/v14/deposit/unbind")
        {
            Exact(body, "binding");
            return deposit.Unbind(session, TextField(body, "binding"));
        }
        if (path == "/api/v14/deposit/rules")
        {
            if (body.ValueKind == JsonValueKind.Undefined) return deposit.ReadRules(session);
            Exact(body, "binding", "book");
            var book = body.GetProperty("book").Deserialize<StashAffinityStore.Book>(StashAffinityStore.Strict)
                ?? throw new StudioOperationError(400);
            return deposit.WriteRules(session, TextField(body, "binding"), book.Version, book);
        }
        if (path == "/api/v14/deposit/rules/delete")
        {
            Exact(body, "binding", "version");
            return deposit.WriteRules(session, TextField(body, "binding"), body.GetProperty("version").GetInt64(), null);
        }
        if (path == "/api/v14/deposit/explain")
        {
            Exact(body, "binding", "version", "id");
            return deposit.Explain(session, TextField(body, "binding"), body.GetProperty("version").GetInt64(),
                body.GetProperty("id").GetUInt32());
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
