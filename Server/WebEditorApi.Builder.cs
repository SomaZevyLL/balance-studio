using System.Net;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    internal ItemBuilder Builder { get; set; } = null!;
    sealed record BuilderRequest(Guid Id, string? Label, Design? Item, string? Character, string? Account, Guid PreviewId = default);

    internal static async Task BuilderApi(StudioHttpContext ctx, ItemBuilder builder, LadderService? ladder)
    {
        var req = ctx.Request;
        var q = req.QueryString;
        var path = req.Url!.AbsolutePath;
        if (path == "/api/builder/give" && !IsLocalRequest(ctx))
        {
            await WriteJsonAsync(ctx, 403, new { Ok = false, Code = "local_only" });
            return;
        }
        bool needsTargets = path is "/api/builder/catalog" or "/api/builder/refresh" or "/api/builder/give";
        var online = (needsTargets ? ConsoleCommandService.OnlinePlayers() : []).Select(p => (p.Name, p.Account)).ToArray();
        var targets = online.Concat(needsTargets ? ladder?.BuilderTargets() ?? [] : []).Distinct().Where(t => t.Account.Length > 0)
            .Select(t => new { t.Name, t.Account, Online = online.Contains(t) }).ToArray();
        try
        {
            if (req.HttpMethod == "GET" && path == "/api/builder/catalog")
                await WriteJsonAsync(ctx, 200, new { Ok = true, Catalog = builder.Catalog(), targets });
            else if (req.HttpMethod == "GET" && path == "/api/builder/refresh")
                await WriteJsonAsync(ctx, 200, new { Ok = true, Catalog = new { Library = builder.Read().Items }, targets });
            else if (req.HttpMethod == "GET" && path == "/api/builder/options")
                await WriteJsonAsync(ctx, 200, builder.Options(q["base"] ?? "", (q["states"] ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries),
                    q["unique"], int.TryParse(q["seed"], out int seed) ? seed : 1, q["foulborn"] == "1"));
            else if (req.HttpMethod == "POST" && req.ContentLength64 is > 0 and <= 65536
                && req.ContentType?.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) == true
                && await ReadJsonAsync<BuilderRequest>(ctx) is { } body)
            {
                if (path == "/api/builder/preview" && body.Item != null)
                    await WriteJsonAsync(ctx, 200, builder.Preview(body.Item));
                else if (path == "/api/builder/save" && body.Item != null && body.Label?.Length is not > 120)
                {
                    builder.VerifyPreview(body.PreviewId, body.Item, consume: false);
                    await WriteJsonAsync(ctx, 200, new { Library = builder.Edit(body.Id, body.Label, body.Item) });
                }
                else if (path == "/api/builder/delete" && body.Id != Guid.Empty)
                    await WriteJsonAsync(ctx, 200, new { Library = builder.Edit(body.Id, null, null) });
                else if (path == "/api/builder/give" && body.Item != null &&
                    targets.FirstOrDefault(t => t.Name == body.Character && t.Account == body.Account) is { } target)
                    await WriteJsonAsync(ctx, 200, new { Status = await builder.Give(target.Account, target.Name, body.Item, body.PreviewId) });
                else throw new InvalidDataException();
            }
            else throw new InvalidDataException();
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or ArgumentException)
        {
            await WriteJsonAsync(ctx, 400, new { Ok = false, Code = ex.Message is "preview_required" or "affix_limit" or "foulborn_pair" ? ex.Message : "invalid_design" });
        }
    }
}
