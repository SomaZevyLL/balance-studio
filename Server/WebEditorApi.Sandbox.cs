using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    bool SandboxLocal(StudioHttpContext ctx) => _port == 7075 && IsLocalRequest(ctx)
        && ctx.Request.Headers["X-BS-Sandbox"] == "1";

    // Called only after CheckAuthorization on the main listener, under _mutationGate.
    async Task HandleSandboxAsync(StudioHttpContext ctx, string method, string path)
    {
        Task Error(string code = "invalid_request", int status = 400) =>
            WriteJsonAsync(ctx, status, new { Ok = false, Code = code, Error = code });
        Task Status()
        {
            var config = _state.Current.EffectiveSandbox;
            bool conflict = SandboxConfig.WithdrawConflict;
            string code = !config.Enabled ? "disabled" : conflict ? "conflict" : SandboxGuard.Status(config, _access);
            return WriteJsonAsync(ctx, 200, new { Ok = true, Config = config, Conflict = conflict, Code = code });
        }

        if (method == "GET" && path == "/api/sandbox/withdraw") { await Status(); return; }
        if (method != "POST" || ctx.Request.ContentLength64 is < 1 or > 4096
            || path != "/api/sandbox/withdraw/config") { await Error(); return; }
        var body = await ReadJsonAsync<JsonElement>(ctx);
        if (body.ValueKind != JsonValueKind.Object || body.EnumerateObject().Count() != 4
            || !body.TryGetProperty("enabled", out _) || !body.TryGetProperty("account", out _)
            || !body.TryGetProperty("league", out _) || !body.TryGetProperty("tabIds", out _))
        { await Error(); return; }
        var next = body.Deserialize<SandboxConfig>(JsonOptions)!;
        if (!next.Complete && (next.Enabled || next.Account != "" || next.League != "" || !next.TabIds.IsDefaultOrEmpty))
        { await Error(); return; }
        var (snapshot, version) = _state.ReadVersioned();
        next = SandboxConfig.Normalize(next);
        string code = !next.Enabled ? "disabled" : SandboxConfig.WithdrawConflict ? "conflict" : SandboxGuard.Status(next, _access);
        if (code is "ready" or "disabled" && !next.Matches(snapshot.EffectiveSandbox)
            && !_state.TrySetSandbox(next, version)) code = "conflict";
        bool success = code is "ready" or "disabled";
        _access.RecordLogRaw(next.Account, "", "sandbox.withdraw.config", success ? "admin" : "blocked", code);
        if (!success) { await Error(code, 409); return; }
        await Status();
    }
}
