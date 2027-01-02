using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    bool HasStashOwner(StudioHttpContext ctx)
    {
        if (!IsLocalRequest(ctx) || _v14Engine is not { IsDisposed: false, Inspect: { } inspector, Deposit: { } deposit }
            || (ctx.Request.Cookies[PrivateCookie] == null && !_access.ValidateSession(GetSessionCookie(ctx)))) return false;
        try
        {
            _ = deposit.OwnerToken(PrivateSession(ctx, inspector));
            return true;
        }
        catch (StudioOperationError) { return false; }
    }

    BalanceSnapshot StashSummary(StudioHttpContext ctx)
    {
        var snapshot = _state.Current;
        if (!IsLocalRequest(ctx)) snapshot = snapshot with { Spectres = null, TreeMultipliers = null, SaveStates = null, Sandbox = null };
        return (!snapshot.StashAffinitiesActive && snapshot.EffectiveStashCommands.Requested == StashAction.None)
            || HasStashOwner(ctx) ? snapshot : snapshot with { StashAffinitiesActive = false, StashCommands = null };
    }

    async Task<object> HandleDepositAsync(V14Engine v14, InspectEngine inspector, InspectEngine.Session session,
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
        if (path == "/api/v14/deposit/commands")
        {
            var binding = deposit.OwnerToken(session);
            if (body.ValueKind != JsonValueKind.Undefined)
            {
                Exact(body, "binding", "version", "config");
                var input = body.GetProperty("config");
                Exact(input, "enabled", "enableDeposit", "enableSort", "enableIdentify", "enableMapUpgrade",
                    "enablePortal", "enableShiftCurrencyTab", "includeBackpackRow84", "freeIdentify", "freePortal");
                var next = input.Deserialize<StashCommandsConfig>(StashAffinityStore.Strict) ?? throw new StudioOperationError(400);
                if (binding != TextField(body, "binding") || binding != deposit.OwnerToken(session)) throw new StudioOperationError(403);
                if (!_state.SetStashCommands(next, body.GetProperty("version").GetInt64())) throw new StudioOperationError(409);
            }
            var snapshot = _state.Current;
            long version = snapshot.StashCommandsVersion;
            var config = snapshot.EffectiveStashCommands;
            var conflicts = StashCommandsConfig.Donors.Where(d => FeatureConflict.Detected(d.Id)).Select(d => d.Id).ToArray();
            if (binding != deposit.OwnerToken(session) || version != _state.Current.StashCommandsVersion) throw new StudioOperationError(409);
            return new { ok = true, version, config, binding, conflicts, paidPortalAvailable = false };
        }
        if (path == "/api/v14/deposit/rules")
        {
            if (body.ValueKind == JsonValueKind.Undefined) return await deposit.ReadRules(session);
            Exact(body, "binding", "book");
            var book = body.GetProperty("book").Deserialize<StashAffinityStore.Book>(StashAffinityStore.Strict)
                ?? throw new StudioOperationError(400);
            return await deposit.WriteRules(session, TextField(body, "binding"), book.Version, book);
        }
        if (path == "/api/v14/deposit/rules/delete")
        {
            Exact(body, "binding", "version");
            return await deposit.WriteRules(session, TextField(body, "binding"), body.GetProperty("version").GetInt64(), null);
        }
        if (path == "/api/v14/deposit/explain")
        {
            Exact(body, "binding", "version", "id");
            return await deposit.Explain(session, TextField(body, "binding"), body.GetProperty("version").GetInt64(),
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
