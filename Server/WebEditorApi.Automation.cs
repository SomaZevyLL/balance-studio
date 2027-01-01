using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    static readonly string[] AutomationFields = JsonSerializer.SerializeToElement(AutomationConfig.Default,
        new JsonSerializerOptions(JsonSerializerDefaults.Web)).EnumerateObject().Select(p => p.Name).ToArray();

    object AutomationPayload()
    {
        var (snapshot, version) = _state.ReadVersioned();
        var conflicts = ModCompatibilityRegistry.GetLoadedModIds().Where(id =>
            id is "qol" or "qolhub" or "loottools" or "currencyloot" or "mapdrop" or "uniquetracker").ToArray();
        return new { Ok = true, Version = version, Config = snapshot.EffectiveAutomation, Conflicts = conflicts,
            NoAttrReqAvailable = false, DirectAutoGoldAvailable = false };
    }

    async Task<bool> TryHandleAutomationAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path != "/api/admin/automation") return false;
        ctx.Response.Headers["Cache-Control"] = "no-store";
        if (method == "GET")
        {
            await WriteJsonAsync(ctx, 200, AutomationPayload());
            return true;
        }
        if (method != "POST" || ctx.Request.Headers["X-BS-Automation"] != "1" ||
            ctx.Request.ContentLength64 is < 1 or > 8192)
        {
            await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "automation_input" });
            return true;
        }
        var data = await ReadJsonAsync<JsonElement>(ctx);
        if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty("version", out var stamp)
            || stamp.ValueKind != JsonValueKind.Number || !stamp.TryGetInt64(out long version)
            || !data.TryGetProperty("config", out var body) || body.ValueKind != JsonValueKind.Object
            || body.EnumerateObject().Count() != AutomationFields.Length || AutomationFields.Any(k => !body.TryGetProperty(k, out _))
            || body.Deserialize<AutomationConfig>(JsonOptions) is not { } cfg || AutomationConfig.Normalize(cfg) != cfg
            || (cfg.CurrencyBonus && cfg.CurrencyRate > 0 && (cfg.CurrencyId == ItemDrops.GoldId
                || Program.Items?.Find(cfg.CurrencyId) is not { Class: "StackableCurrency", Supported: true } item
                || item.Id != cfg.CurrencyId || ItemDrops.IsRetired(cfg.CurrencyId))))
        {
            await WriteJsonAsync(ctx, 422, new { Ok = false, Code = "automation_input" });
            return true;
        }
        if (_state.TrySetAutomationConfig(cfg, version) == null)
            await WriteJsonAsync(ctx, 409, new { Ok = false, Code = "conflict" });
        else
            await WriteJsonAsync(ctx, 200, AutomationPayload());
        return true;
    }
}
