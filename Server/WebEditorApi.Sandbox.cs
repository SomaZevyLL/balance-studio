using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    bool SandboxLocal(StudioHttpContext ctx) => _port == 7075 && IsLocalRequest(ctx)
        && ctx.Request.Headers["X-BS-Sandbox"] == "1";

    // Read and consume tickets only under _mutationGate. A new status refresh invalidates
    // a stale page. No ticket survives a reconnect, version change, or hot reload.
    sealed record SandboxTarget(string Character, int Level, Guid Id, WeakReference<Player> Connection);
    sealed record SandboxTicket(string Token, long Version, long Expires, SandboxTarget[] Targets);
    SandboxTicket? _sandboxTicket;

    static string SandboxStatus(SandboxConfig cfg, bool tools, AccessControl access) =>
        !(tools ? cfg.ToolsEnabled : cfg.Enabled) ? "disabled"
        : (tools ? SandboxConfig.ToolsConflict : SandboxConfig.WithdrawConflict) ? "conflict"
        : SandboxGuard.Status(cfg, access);

    Task SandboxInfo(StudioHttpContext ctx, bool tools)
    {
        var (snapshot, version) = _state.ReadVersioned();
        var cfg = snapshot.EffectiveSandbox;
        string code = SandboxStatus(cfg, tools, _access);
        var config = new { Enabled = tools ? cfg.ToolsEnabled : cfg.Enabled, cfg.AdminOnly, cfg.Account, cfg.League, cfg.TabIds };
        if (!tools)
            return WriteJsonAsync(ctx, 200, new { Ok = true, Config = config, cfg.ToolsEnabled,
                Conflict = SandboxConfig.WithdrawConflict, Code = code });

        _sandboxTicket = null;
        SandboxTarget[] targets = [];
        string[] ascendancies = [];
        PantheonCatalog.God[] gods = [];
        if (code == "ready")
        {
            targets = StashAdminService.GetOnlinePlayers()
                .Where(p => p.Connection.PlayerSent && SandboxGuard.AllowsTools(cfg, _access, p))
                .Select(p => new SandboxTarget(p.Character.Name!, p.Pools.Level, p.Character.Id!.Value, new(p)))
                .OrderBy(t => t.Character, StringComparer.Ordinal).ToArray();
            if (Game.Ascendancies is { Loaded: true } catalog)
                ascendancies = [.. catalog.Definitions.Where(d => d.Identity.Family == AscendancyFamily.Normal)
                    .Select(d => d.Name).Distinct().Order(StringComparer.Ordinal)];
            if (PantheonCatalog.Default is { } pantheon)
                gods = [.. pantheon.Gods.Where(SandboxQuickTools.ValidGod)];
            if (targets.Length != 0)
                _sandboxTicket = new(Guid.NewGuid().ToString("N"), version, Environment.TickCount64 + 120_000, targets);
        }
        return WriteJsonAsync(ctx, 200, new { Ok = true, Config = config, WithdrawEnabled = cfg.Enabled,
            Conflict = SandboxConfig.ToolsConflict, Code = code, Ascendancies = ascendancies,
            Targets = targets.Select(t => new { t.Character, t.Level }), Gods = gods.Select(g => new { g.Id, g.Name }),
            Token = _sandboxTicket?.Token ?? "" });
    }

    // Called only after CheckAuthorization on the main listener, under _mutationGate.
    async Task HandleSandboxAsync(StudioHttpContext ctx, string method, string path)
    {
        Task Error(string code = "invalid_request", int status = 400) =>
            WriteJsonAsync(ctx, status, new { Ok = false, Code = code, Error = code });
        const string withdraw = "/api/sandbox/withdraw", tools = "/api/sandbox/tools";
        if (method == "GET" && path is withdraw or tools) { await SandboxInfo(ctx, path == tools); return; }
        if (method != "POST" || ctx.Request.ContentLength64 is < 1 or > 4096) { await Error(); return; }
        var body = await ReadJsonAsync<JsonElement>(ctx);
        if (body.ValueKind != JsonValueKind.Object) { await Error(); return; }
        bool Fields(params string[] keys) => body.EnumerateObject().Count() == keys.Length
            && keys.All(key => body.TryGetProperty(key, out _));
        string? Text(string key) => body.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString() : null;
        var (snapshot, version) = _state.ReadVersioned();
        var cfg = snapshot.EffectiveSandbox;
        if (path is withdraw + "/config" or tools + "/config")
        {
            if (!Fields("enabled", "account", "league", "tabIds")) { await Error(); return; }
            var input = body.Deserialize<SandboxConfig>(JsonOptions)!;
            if (!input.Complete && (input.Enabled || input.Account != "" || input.League != "" || !input.TabIds.IsDefaultOrEmpty))
            { await Error(); return; }
            bool isTools = path == tools + "/config";
            var next = SandboxConfig.Normalize(input);
            bool locked = (isTools ? cfg.Enabled : cfg.ToolsEnabled) && !cfg.SameScope(next);
            next = isTools ? next with { Enabled = cfg.Enabled, ToolsEnabled = input.Enabled }
                : next with { ToolsEnabled = cfg.ToolsEnabled };
            string status = locked ? "scope_locked" : SandboxStatus(next, isTools, _access);
            if (status is "ready" or "disabled" && !next.Matches(cfg)
                && !_state.TrySetSandbox(next, version)) status = "conflict";
            bool success = status is "ready" or "disabled";
            _access.RecordLogRaw(next.Account, "", isTools ? "sandbox.tools.config" : "sandbox.withdraw.config",
                success ? "admin" : "blocked", status);
            if (!success) { await Error(status, 409); return; }
            await SandboxInfo(ctx, isTools);
            return;
        }

        string gate = SandboxStatus(cfg, true, _access);
        Task Refuse(string code, string op)
        {
            _access.RecordLogRaw(cfg.Account, "", "sandbox." + op, "blocked", code);
            return Error(code, code == "invalid_request" ? 400 : 409);
        }
        if (gate != "ready") { await Refuse(gate, "tools"); return; }
        if (path == tools + "/create") { await Refuse("creation_blocked", "create"); return; }
        if (path == tools + "/preview")
        {
            if (!Fields("prefix", "level", "ascendancy") || Text("prefix") is not string prefix
                || Text("ascendancy") is not string ascendancy
                || body.GetProperty("level") is not { ValueKind: JsonValueKind.Number } level || !level.TryGetInt32(out int target))
            { await Refuse("invalid_request", "preview"); return; }
            var points = snapshot.EffectiveTreeMultipliers;
            if ((_state.TreeEngine?.Applied ?? TreeMultipliersConfig.Default) != (points.Active ? points : TreeMultipliersConfig.Default)
                || TreeMultipliersEngine.External || _state.TreeEngine?.LevelConflict == true)
            { await Refuse("lockout", "preview"); return; }
            var plan = SandboxRoster.Preview(cfg, points, prefix, target, ascendancy);
            if (plan.Code != "ok") { await Refuse(plan.Code, "preview"); return; }
            _access.RecordLogRaw(cfg.Account, "", "sandbox.preview", "admin", "ok");
            await WriteJsonAsync(ctx, 200, new { Ok = true, Plan = plan });
            return;
        }
        if (path != tools + "/action" || !Fields("token", "action", "character", "value", "god")
            || Text("action") is not string action || Text("character") is not string character
            || Text("god") is not string god || Text("token") is not string token
            || body.GetProperty("value") is not { ValueKind: JsonValueKind.Number } value || !value.TryGetInt32(out int amount))
        { await Refuse("invalid_request", "tools"); return; }

        if (action is "rename" or "RenameCharacter") { await Refuse("rename_blocked", "rename"); return; }
        if (action is not ("level" or "gold" or "refund" or "pantheon" or "waypoints" or "refresh" or "save"))
        { await Refuse("invalid_request", "tools"); return; }
        if (_sandboxTicket is not { } ticket || ticket.Token != token || ticket.Version != version
            || Environment.TickCount64 >= ticket.Expires) { await Refuse("changed", action); return; }
        _sandboxTicket = null;
        var matches = ticket.Targets.Where(t => t.Character == character).ToArray();
        if (matches.Length != 1 || !matches[0].Connection.TryGetTarget(out var player)
            || player.Character.Id != matches[0].Id || player.Pools.Level != matches[0].Level)
        { await Refuse("changed", action); return; }
        bool Active() => Volatile.Read(ref _disposed) == 0 && _state.Version == ticket.Version
            && Environment.TickCount64 < ticket.Expires && CheckAuthorization(ctx).Authorized;
        string result = await new SandboxQuickTools(_state, _access, Active).Run(character, action, amount, god, player);
        if (result != "ok") { await Error(result, 409); return; }
        await SandboxInfo(ctx, true);
    }
}
