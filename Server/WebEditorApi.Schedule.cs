using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    const string V14SchedulePath = "/api/v14/schedule";

    static readonly HashSet<string> V14SchedulePostKeys = new(StringComparer.Ordinal) { "config", "version" };

    async Task<bool> TryHandleV14ScheduleAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path != V14SchedulePath
            && !path.StartsWith(V14SchedulePath + "/", StringComparison.Ordinal))
        {
            return false;
        }

        if (!IsLocalRequest(ctx))
        {
            await WriteJsonAsync(ctx, 403, new
            {
                Ok = false,
                Code = "local_only",
                Error = "Backup schedule is restricted to the local server operator.",
            }).ConfigureAwait(false);
            return true;
        }

        if (path != V14SchedulePath)
        {
            await WriteJsonAsync(ctx, 404, new
            {
                Ok = false,
                Code = "missing",
                Error = "Endpoint not found.",
            }).ConfigureAwait(false);
            return true;
        }

        var engine = _v14Engine?.Schedule;
        if (engine is null || engine.IsDisposed)
        {
            await WriteJsonAsync(ctx, 503, new
            {
                Ok = false,
                Code = "unavailable",
                Error = "Backup schedule service is unavailable.",
            }).ConfigureAwait(false);
            return true;
        }

        if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
        {
            await WriteJsonAsync(ctx, 200, engine.GetStatus()).ConfigureAwait(false);
            return true;
        }

        if (!string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Response.Headers["Allow"] = "GET, POST";
            await WriteJsonAsync(ctx, 405, new
            {
                Ok = false,
                Code = "method",
                Error = "Method not allowed.",
            }).ConfigureAwait(false);
            return true;
        }

        var (bodyOk, tooLarge, rawBytes) = await ReadV14BodyBytesAsync(ctx).ConfigureAwait(false);
        if (tooLarge)
        {
            await WriteJsonAsync(ctx, 413, new
            {
                Ok = false,
                Code = "too_large",
                Error = "Request body exceeds 64 KiB limit.",
            }).ConfigureAwait(false);
            return true;
        }

        string parseErr = "";
        if (!bodyOk || !V14JsonStrict.TryParseStrictObject(rawBytes, out var root, out parseErr))
        {
            await WriteJsonAsync(ctx, 400, new
            {
                Ok = false,
                Code = "invalid",
                Error = string.IsNullOrEmpty(parseErr) ? "Invalid JSON payload." : parseErr,
            }).ConfigureAwait(false);
            return true;
        }

        if (!V14JsonStrict.CheckAllowedKeys(root, V14SchedulePostKeys, out string? unknownKey))
        {
            await WriteJsonAsync(ctx, 400, new
            {
                Ok = false,
                Code = "invalid",
                Error = $"Unexpected property '{unknownKey}'.",
            }).ConfigureAwait(false);
            return true;
        }

        if (!root.TryGetProperty("version", out var versionEl)
            || !V14JsonStrict.TryGetStrictInt64(versionEl, out long expectedVersion)
            || expectedVersion < 0)
        {
            await WriteJsonAsync(ctx, 400, new
            {
                Ok = false,
                Code = "invalid",
                Error = "Missing or invalid 'version'.",
            }).ConfigureAwait(false);
            return true;
        }

        if (!root.TryGetProperty("config", out var configEl) || configEl.ValueKind != JsonValueKind.Object)
        {
            await WriteJsonAsync(ctx, 400, new
            {
                Ok = false,
                Code = "invalid",
                Error = "Missing or invalid 'config' object.",
            }).ConfigureAwait(false);
            return true;
        }

        if (!ScheduleConfig.TryValidateStrict(configEl, out var normalized, out int errStatus, out string errCode, out string errMsg))
        {
            await WriteJsonAsync(ctx, errStatus, new
            {
                Ok = false,
                Code = errCode,
                Error = errMsg,
            }).ConfigureAwait(false);
            return true;
        }

        var outcome = engine.UpdateConfig(expectedVersion, normalized);
        if (outcome.Ok && outcome.Payload is not null)
        {
            await WriteJsonAsync(ctx, 200, outcome.Payload).ConfigureAwait(false);
            return true;
        }

        if (outcome.Status == 409)
        {
            await WriteJsonAsync(ctx, 409, new
            {
                Ok = false,
                Code = outcome.Code ?? "conflict",
                Error = outcome.Error ?? "Version conflict.",
                Version = outcome.CurrentVersion,
            }).ConfigureAwait(false);
            return true;
        }

        await WriteJsonAsync(ctx, outcome.Status, new
        {
            Ok = false,
            Code = outcome.Code ?? "io",
            Error = outcome.Error ?? "Could not save schedule.",
        }).ConfigureAwait(false);
        return true;
    }
}
