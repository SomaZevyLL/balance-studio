using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    readonly SaveStateService _saveStates;

    // Only dispatched by the authenticated loopback listener, under _mutationGate.
    async Task HandleSaveStatesAsync(StudioHttpContext ctx, string method, string path)
    {
        Task Error(string code = "invalid_request", int status = 400) =>
            WriteJsonAsync(ctx, status, new { Ok = false, Code = code, Error = code });
        Task Status() => WriteJsonAsync(ctx, 200, new
        {
            Ok = true, _state.Current.EffectiveSaveStates.Enabled, Conflict = SaveStatesConfig.External,
        });
        if (method == "GET" && path == "/api/save-states") { await Status(); return; }
        if (method != "POST" || ctx.Request.ContentLength64 is < 1 or > 4096
            || !path.StartsWith("/api/save-states/", StringComparison.Ordinal)) { await Error(); return; }
        var body = await ReadJsonAsync<JsonElement>(ctx);
        if (body.ValueKind != JsonValueKind.Object) { await Error(); return; }
        string action = path["/api/save-states/".Length..];
        if (action == "config")
        {
            if (body.EnumerateObject().Count() != 1 || !body.TryGetProperty("enabled", out var value)
                || value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) { await Error(); return; }
            bool enabled = value.GetBoolean();
            var (snapshot, version) = _state.ReadVersioned();
            if (enabled && SaveStatesConfig.External || enabled != snapshot.EffectiveSaveStates.Enabled
                && !_state.TrySetSaveStates(new() { Enabled = enabled }, version))
            { await Error("conflict", 409); return; }
            await Status();
            return;
        }
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in body.EnumerateObject())
        {
            if (property.Name is not ("account" or "league" or "character" or "kind" or "name" or "token")
                || property.Value.ValueKind != JsonValueKind.String || !fields.TryAdd(property.Name, property.Value.GetString()!))
            { await Error(); return; }
        }
        string Field(string name) => fields.GetValueOrDefault(name, "");
        var result = _saveStates.Run(action, new(Field("account"), Field("league"), Field("character"),
            Field("kind"), Field("name"), Field("token")));
        if (result.Code is { } code) { await Error(code, code is "invalid_name" or "invalid_request" ? 400 : 409); return; }
        await WriteJsonAsync(ctx, 200, result);
    }
}
