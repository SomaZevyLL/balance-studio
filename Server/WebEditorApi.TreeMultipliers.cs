using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task HandleTreeMultipliersAsync(StudioHttpContext ctx, string method)
    {
        Task Error(int status, string code) => WriteJsonAsync(ctx, status, new { Ok = false, Code = code });
        if (!IsLocalRequest(ctx)) { await Error(403, "local_only"); return; }
        var (snapshot, version) = _state.ReadVersioned();
        var config = snapshot.EffectiveTreeMultipliers;
        var report = _state.LastTreeCheck;
        if (method == "POST")
        {
            if (ctx.Request.Headers["X-BS-Tree"] != "1" || ctx.Request.ContentLength64 is < 1 or > 4096)
            { await Error(400, "invalid"); return; }
            var body = await ReadJsonAsync<JsonElement>(ctx);
            if (body.ValueKind != JsonValueKind.Object || !body.TryGetProperty("action", out var action)
                || action.ValueKind != JsonValueKind.String || action.GetString() is not ("check" or "save")
                || !body.TryGetProperty("version", out var stamp) || stamp.ValueKind != JsonValueKind.Number
                || !stamp.TryGetInt64(out long expected) || !body.TryGetProperty("config", out var raw)
                || raw.ValueKind != JsonValueKind.Object || raw.EnumerateObject().Count() != 6
                || !raw.TryGetProperty("enabled", out var enabled) || enabled.ValueKind is not (JsonValueKind.True or JsonValueKind.False)
                || !new[] { "level", "books", "ascendancy", "wildwood", "atlas" }.All(name =>
                    raw.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.Number && field.TryGetInt32(out _))
                || raw.Deserialize<TreeMultipliersConfig>(JsonOptions) is not { } requested
                || TreeMultipliersConfig.Normalize(requested) != requested)
            { await Error(400, "invalid"); return; }
            if (expected != version) { await Error(409, "conflict"); return; }

            if (action.GetString() == "check")
            {
                config = requested;
                report = _state.CheckTrees(requested, snapshot.Difficulty);
            }
            else
            {
                if (!_state.TrySetTreeMultipliers(requested, expected)) { await Error(409, "conflict"); return; }
                (snapshot, version) = _state.ReadVersioned();
                config = snapshot.EffectiveTreeMultipliers;
                report = new([]);
            }
        }
        else if (method != "GET") { await Error(405, "invalid"); return; }

        var campaign = snapshot.Difficulty.Campaign;
        var engine = _state.TreeEngine;
        await WriteJsonAsync(ctx, 200, new
        {
            Ok = true, Code = "ok", Config = config, Version = version, Active = engine?.Active == true,
            AtlasAvailable = TreeMultipliersEngine.AtlasLoaded, LevelConflict = engine?.LevelConflict == true,
            External = TreeMultipliersEngine.External,
            CampaignBonus = campaign.Enabled && (campaign.AtlasObjectiveBonusPct > 0 || campaign.FlatBonusAtlasPoints > 0),
            report.Issues
        });
    }
}
