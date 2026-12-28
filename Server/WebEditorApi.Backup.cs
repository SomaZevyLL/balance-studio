namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    const string V14BackupsBasePath = "/api/v14/backups";
    const string V14BackupsRunPath = "/api/v14/backups/run";

    static readonly HashSet<string> V14BackupRunKeys = new(StringComparer.Ordinal) { "confirm" };

    async Task<bool> TryHandleV14BackupAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path != V14BackupsBasePath
            && !path.StartsWith(V14BackupsBasePath + "/", StringComparison.Ordinal))
        {
            return false;
        }

        if (!IsLocalRequest(ctx))
        {
            await WriteJsonAsync(ctx, 403, new
            {
                Ok = false,
                Code = "local_only",
                Error = "Database backups are restricted to the local server operator.",
            }).ConfigureAwait(false);
            return true;
        }

        var engine = _v14Engine?.Backup;
        if (engine is null || engine.IsDisposed)
        {
            await WriteJsonAsync(ctx, 503, new
            {
                Ok = false,
                Code = "unavailable",
                Error = "Database backup service is unavailable.",
            }).ConfigureAwait(false);
            return true;
        }

        if (path == V14BackupsBasePath)
        {
            if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.Headers["Allow"] = "GET";
                await WriteJsonAsync(ctx, 405, new
                {
                    Ok = false,
                    Code = "method",
                    Error = "Method not allowed.",
                }).ConfigureAwait(false);
                return true;
            }

            var status = engine.GetStatus();
            await WriteJsonAsync(ctx, 200, status).ConfigureAwait(false);
            return true;
        }

        if (path == V14BackupsRunPath)
        {
            if (!string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.Headers["Allow"] = "POST";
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

            if (!V14JsonStrict.CheckAllowedKeys(root, V14BackupRunKeys, out string? unknownKey))
            {
                await WriteJsonAsync(ctx, 400, new
                {
                    Ok = false,
                    Code = "invalid",
                    Error = $"Unexpected property '{unknownKey}'.",
                }).ConfigureAwait(false);
                return true;
            }

            if (!root.TryGetProperty("confirm", out var confirmEl)
                || !V14JsonStrict.TryGetStrictBool(confirmEl, out bool confirmed)
                || !confirmed)
            {
                await WriteJsonAsync(ctx, 400, new
                {
                    Ok = false,
                    Code = "invalid",
                    Error = "Explicit confirmation ({ confirm: true }) is required.",
                }).ConfigureAwait(false);
                return true;
            }

            var outcome = engine.TryStartBackup(scheduled: false);
            if (outcome.Ok && !string.IsNullOrEmpty(outcome.Id))
            {
                await WriteJsonAsync(ctx, 202, new
                {
                    Ok = true,
                    Id = outcome.Id,
                }).ConfigureAwait(false);
                return true;
            }

            await WriteJsonAsync(ctx, outcome.Status, new
            {
                Ok = false,
                Code = outcome.Code ?? "unavailable",
                Error = outcome.Error ?? "Backup could not be started.",
            }).ConfigureAwait(false);
            return true;
        }

        // Never serve backup files or unknown sub-routes over Web.
        await WriteJsonAsync(ctx, 404, new
        {
            Ok = false,
            Code = "missing",
            Error = "Endpoint not found.",
        }).ConfigureAwait(false);
        return true;
    }
}
