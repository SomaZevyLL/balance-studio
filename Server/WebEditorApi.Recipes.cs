using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    const string V14RecipesPreviewPath = "/api/v14/recipes/preview";

    static readonly HashSet<string> V14RecipesPreviewRootKeys = new(StringComparer.Ordinal)
    {
        "config",
        "offered",
    };

    static readonly HashSet<string> V14RecipesOfferedItemKeys = new(StringComparer.Ordinal)
    {
        "base",
        "count",
    };

    internal static object BuildRecipesMetaFromContext(
        StudioHttpContext? ctx,
        BalanceSnapshot snapshot,
        RecipesEngine engine)
    {
        bool ru = !string.Equals(ctx?.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
        return engine.BuildMeta(snapshot, ru);
    }

    async Task<bool> TryHandleV14RecipesAsync(StudioHttpContext ctx, string method, string path)
    {
        if (!string.Equals(path, V14RecipesPreviewPath, StringComparison.Ordinal))
            return false;

        if (!string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Response.Headers["Allow"] = "POST";
            await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method", Error = "Method not allowed." }).ConfigureAwait(false);
            return true;
        }

        var engine = _v14Engine?.Recipes;
        if (engine is null || engine.IsDisposed)
        {
            await WriteJsonAsync(ctx, 503, new { Ok = false, Code = "unavailable", Error = "Vendor recipes preview is unavailable." }).ConfigureAwait(false);
            return true;
        }

        var (bodyOk, tooLarge, rawBytes) = await ReadV14BodyBytesAsync(ctx).ConfigureAwait(false);
        if (tooLarge)
        {
            await WriteJsonAsync(ctx, 413, new { Ok = false, Code = "too_large", Error = "Request body exceeds 64 KiB limit." }).ConfigureAwait(false);
            return true;
        }

        string parseErr = "";
        if (!bodyOk || !V14JsonStrict.TryParseStrictObject(rawBytes, out var root, out parseErr))
        {
            await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = string.IsNullOrEmpty(parseErr) ? "Invalid JSON payload." : parseErr }).ConfigureAwait(false);
            return true;
        }

        if (!V14JsonStrict.CheckAllowedKeys(root, V14RecipesPreviewRootKeys, out string? unknownRoot))
        {
            await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = $"Unexpected property '{unknownRoot}'." }).ConfigureAwait(false);
            return true;
        }

        if (!root.TryGetProperty("config", out var cfgEl) || cfgEl.ValueKind != JsonValueKind.Object)
        {
            await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Missing or invalid 'config' object." }).ConfigureAwait(false);
            return true;
        }

        if (!root.TryGetProperty("offered", out var offeredEl) || offeredEl.ValueKind != JsonValueKind.Array)
        {
            await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Missing or invalid 'offered' array." }).ConfigureAwait(false);
            return true;
        }

        var offered = new List<RecipeIngredientConfig>();
        foreach (var el in offeredEl.EnumerateArray())
        {
            if (offered.Count >= 64)
            {
                await WriteJsonAsync(ctx, 422, new { Ok = false, Code = "range", Error = "At most 64 offered stacks are allowed in preview." }).ConfigureAwait(false);
                return true;
            }
            if (el.ValueKind != JsonValueKind.Object || !V14JsonStrict.CheckAllowedKeys(el, V14RecipesOfferedItemKeys, out string? unknownItem))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Invalid entry in 'offered'." }).ConfigureAwait(false);
                return true;
            }
            if (!el.TryGetProperty("base", out var bEl) || !V14JsonStrict.TryGetStrictString(bEl, out string baseId))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Each offered stack requires string 'base'." }).ConfigureAwait(false);
                return true;
            }
            if (!el.TryGetProperty("count", out var cEl) || !V14JsonStrict.TryGetStrictInt32(cEl, out int count))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Each offered stack requires integer 'count'." }).ConfigureAwait(false);
                return true;
            }
            offered.Add(new RecipeIngredientConfig(baseId, count));
        }

        var outcome = engine.Preview(cfgEl, offered);
        if (!outcome.Ok)
        {
            await WriteJsonAsync(ctx, outcome.Status, new
            {
                Ok = false,
                Code = outcome.Code ?? "invalid",
                Error = outcome.Error ?? "Preview failed.",
            }).ConfigureAwait(false);
            return true;
        }

        await WriteJsonAsync(ctx, 200, new
        {
            Ok = true,
            Used = outcome.Used,
            Rewards = outcome.Rewards,
            Left = outcome.Left,
        }).ConfigureAwait(false);
        return true;
    }
}
