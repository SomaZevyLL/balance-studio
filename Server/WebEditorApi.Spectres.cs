using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal SpectreLibraryService? Spectres { get; set; }

    async Task HandleSpectresAsync(StudioHttpContext ctx, string method)
    {
        Task Error(string code, int status = 400) => WriteJsonAsync(ctx, status, new { Ok = false, Code = code });
        if (!IsLocalRequest(ctx)) { await Error("local_only", 403); return; }

        var query = ctx.Request.QueryString;
        string? account = query["account"], league = query["league"], character = query["character"];
        string action = "list", id = "";
        if (method == "POST")
        {
            if (ctx.Request.Headers["X-BS-Spectres"] != "1" || ctx.Request.ContentLength64 is < 1 or > 4096)
            { await Error("invalid"); return; }
            var body = await ReadJsonAsync<JsonElement>(ctx);
            string? Field(string key) => body.ValueKind == JsonValueKind.Object && body.TryGetProperty(key, out var v)
                && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            action = Field("action") ?? "";
            account = Field("account");
            character = Field("character");
            league = Field("league");
            id = Field("id") ?? "";
            if (action == "config")
            {
                if (!body.TryGetProperty("version", out var version) || version.ValueKind != JsonValueKind.Number
                    || !version.TryGetInt64(out long stamp) || !body.TryGetProperty("config", out var raw)
                    || raw.ValueKind != JsonValueKind.Object || raw.EnumerateObject().Count() != 2
                    || !raw.TryGetProperty("enabled", out var enabled) || enabled.ValueKind is not (JsonValueKind.True or JsonValueKind.False)
                    || !raw.TryGetProperty("quota", out var quota) || quota.ValueKind != JsonValueKind.Number
                    || !quota.TryGetInt32(out int limit) || limit is < 1 or > 256)
                { await Error("invalid"); return; }
                if (!_state.TrySetSpectres(new() { Enabled = enabled.GetBoolean(), Quota = limit }, stamp))
                { await Error("conflict", 409); return; }
                account = league = character = null;
            }
            else if (action is not ("import" or "favorite" or "remove" or "place")
                || action != "import" && string.IsNullOrWhiteSpace(id) || character == null)
            { await Error("invalid"); return; }
        }
        else if (method != "GET") { await Error("invalid", 405); return; }

        SpectreResult? result = null;
        if (character != null || league != null || account != null)
        {
            if (string.IsNullOrWhiteSpace(account) || string.IsNullOrWhiteSpace(league) || string.IsNullOrWhiteSpace(character))
            { await Error("invalid"); return; }
            if (Spectres?.Active != true) { await Error("disabled", 409); return; }
            var player = SpectreLibraryService.Online(account, league, character);
            if (player == null) { await Error("offline", 409); return; }
            result = await Spectres.Request(player, action, id);
            if (result.Code != "ok") { await Error(result.Code, 409); return; }
        }

        var (snapshot, versionNow) = _state.ReadVersioned();
        var players = StashAdminService.GetOnlinePlayers()
            .Select(p => new { Account = p.Character?.Account, League = p.Character?.League, Character = Program.CharacterName(p) })
            .Where(p => !string.IsNullOrWhiteSpace(p.Account) && !string.IsNullOrWhiteSpace(p.League)
                && !string.IsNullOrWhiteSpace(p.Character)).Distinct().OrderBy(p => p.Character).ToArray();
        await WriteJsonAsync(ctx, 200, new
        {
            Ok = true, Code = "ok", Config = snapshot.EffectiveSpectres, Version = versionNow,
            Active = Spectres?.Active == true, External = SpectreLibraryService.External, Players = players,
            Entries = result?.Entries ?? [], Laid = result?.Laid ?? 0, Spectres = result?.Spectres ?? []
        });
    }
}
