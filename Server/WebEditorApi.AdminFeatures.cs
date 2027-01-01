using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    // Only dispatched after CheckAuthorization on the admin listener. No public projection.
    async Task<bool> TryHandleAdminFeaturesAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/admin/compatibility")
        {
            ctx.Response.Headers["Cache-Control"] = "no-store";
            var read = ModCompatibilityRegistry.ReadLoaded(() => Volatile.Read(ref _disposed) != 0 || _shutdown.IsCancellationRequested);
            var subsystems = StudioSubsystemState.FromSnapshot(StashSummary(ctx)) with { Automation = null };
            await WriteJsonAsync(ctx, 200, ModCompatibilityRegistry.Evaluate(read.Ids, subsystems) with
            {
                LastSuccessUtc = read.SuccessUtc, ReadFailed = read.Failed
            });
        }
        else if (path == "/api/admin/outfits")
        {
            ctx.Response.Headers["Cache-Control"] = "no-store";
            if (!IsLocalRequest(ctx)) await WriteJsonAsync(ctx, 403, new { Ok = false, Code = "forbidden" });
            else await AdminFeature(ctx, method, CosmeticOutfitsConfig.External, s => s.EffectiveOutfits, _state.SetOutfits);
        }
        else if (path == "/api/admin/namesmith")
            await AdminFeature(ctx, method, NamesmithConfig.External, s => s.EffectiveNamesmith, _state.SetNamesmith);
        else if (path == "/api/admin/sentinel")
            await AdminFeature(ctx, method, SentinelConfig.External, s => s.EffectiveSentinel, _state.SetSentinel);
        else return false;
        return true;
    }

    async Task AdminFeature<T>(StudioHttpContext ctx, string method, bool conflict,
        Func<BalanceSnapshot, T> read, Func<T, long, bool> save) where T : class
    {
        ctx.Response.Headers["Cache-Control"] = "no-store";
        if (method is not ("GET" or "POST"))
        {
            ctx.Response.Headers["Allow"] = "GET, POST";
            await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method" });
            return;
        }
        if (method == "POST")
        {
            if (ctx.Request.Headers["X-BS-Feature"] != "1" || ctx.Request.ContentLength64 is < 1 or > 8192)
                throw new JsonException();
            var data = await ReadJsonAsync<JsonElement>(ctx);
            if (data.ValueKind != JsonValueKind.Object || data.EnumerateObject().Count() != 2
                || !data.TryGetProperty("version", out var stamp) || stamp.ValueKind != JsonValueKind.Number
                || !stamp.TryGetInt64(out long version) || !data.TryGetProperty("config", out var body)
                || body.ValueKind != JsonValueKind.Object
                || body.EnumerateObject().Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != body.EnumerateObject().Count()
                || body.Deserialize<T>(JsonOptions) is not { } next) throw new JsonException();
            if (!save(next, version))
            {
                await WriteJsonAsync(ctx, 409, new { Ok = false, Code = "stale" });
                return;
            }
        }
        var (snapshot, revision) = _state.ReadVersioned();
        await WriteJsonAsync(ctx, 200, new { Ok = true, Version = revision, Config = read(snapshot), External = conflict });
    }
}
