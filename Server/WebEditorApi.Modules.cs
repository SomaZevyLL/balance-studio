using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    const string V14ModulesBasePath = "/api/v14/modules";
    const string V14ModulesPreviewPath = "/api/v14/modules/preview";
    const string V14ModulesApplyPath = "/api/v14/modules/apply";

    static readonly HashSet<string> V14ModulesPreviewKeys = new(StringComparer.Ordinal) { "id", "stamp", "changes" };
    static readonly HashSet<string> V14ModulesApplyKeys = new(StringComparer.Ordinal) { "id", "stamp", "token" };

    internal static (int Status, object Payload) HandleModulesGetForDescriptor(
        StudioHttpContext ctx,
        ModulesEngine engine)
    {
        string? rawId = ctx.Request.QueryString["id"];
        var outcome = string.IsNullOrWhiteSpace(rawId)
            ? engine.GetAllSummaries()
            : engine.GetModule(rawId.Trim());

        if (outcome.Ok && outcome.Payload is not null)
            return (outcome.Status, outcome.Payload);

        return (outcome.Status, new
        {
            Ok = false,
            Code = outcome.Code ?? "invalid",
            Error = outcome.Error ?? "Request failed.",
        });
    }

    async Task<bool> TryHandleV14ModulesAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path != V14ModulesBasePath
            && !path.StartsWith(V14ModulesBasePath + "/", StringComparison.Ordinal))
        {
            return false;
        }

        var engine = _v14Engine?.Modules;
        if (engine is null || engine.IsDisposed)
        {
            await WriteJsonAsync(ctx, 503, new
            {
                Ok = false,
                Code = "unavailable",
                Error = "Module overrides service is unavailable.",
            }).ConfigureAwait(false);
            return true;
        }

        if (path == V14ModulesBasePath)
        {
            if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.Headers["Allow"] = "GET";
                await WriteJsonAsync(ctx, 405, new
                {
                    Ok = false,
                    Code = "method",
                    Error = "Use /api/v14/modules/preview and /api/v14/modules/apply to modify module settings.",
                }).ConfigureAwait(false);
                return true;
            }

            var (status, payload) = HandleModulesGetForDescriptor(ctx, engine);
            await WriteJsonAsync(ctx, status, payload).ConfigureAwait(false);
            return true;
        }

        if (path == V14ModulesPreviewPath)
        {
            if (!string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.Headers["Allow"] = "POST";
                await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method", Error = "Method not allowed." }).ConfigureAwait(false);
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
            if (!V14JsonStrict.CheckAllowedKeys(root, V14ModulesPreviewKeys, out string? unknownKey))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = $"Unexpected property '{unknownKey}'." }).ConfigureAwait(false);
                return true;
            }
            if (!root.TryGetProperty("id", out var idEl) || !V14JsonStrict.TryGetStrictString(idEl, out string modId))
            {
                await WriteJsonAsync(ctx, 422, new { Ok = false, Code = "invalid", Error = "Missing or invalid 'id'." }).ConfigureAwait(false);
                return true;
            }
            if (!root.TryGetProperty("stamp", out var stampEl) || !V14JsonStrict.TryGetStrictString(stampEl, out string stamp))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Missing or invalid 'stamp'." }).ConfigureAwait(false);
                return true;
            }
            if (!root.TryGetProperty("changes", out var changesEl) || changesEl.ValueKind != JsonValueKind.Object)
            {
                await WriteJsonAsync(ctx, 422, new { Ok = false, Code = "invalid", Error = "Missing or invalid 'changes' object." }).ConfigureAwait(false);
                return true;
            }

            string sessionKey = ComputeAdminSessionBindingKey(ctx);
            var preview = engine.Preview(modId.Trim(), stamp.Trim(), changesEl, sessionKey);
            if (preview.Ok)
            {
                await WriteJsonAsync(ctx, 200, new
                {
                    Ok = true,
                    Id = modId.Trim(),
                    Stamp = preview.Stamp,
                    External = preview.External,
                    Writable = preview.Writable,
                    Diff = preview.Diff,
                    Token = preview.Token,
                    FlatJson = preview.FlatJson,
                }).ConfigureAwait(false);
                return true;
            }

            if (preview.Status == 409)
            {
                await WriteJsonAsync(ctx, 409, new
                {
                    Ok = false,
                    Code = preview.Code ?? "conflict",
                    Error = preview.Error ?? "Conflict.",
                    Stamp = preview.Stamp,
                    External = preview.External,
                }).ConfigureAwait(false);
                return true;
            }

            await WriteJsonAsync(ctx, preview.Status, new
            {
                Ok = false,
                Code = preview.Code ?? "invalid",
                Error = preview.Error ?? "Preview failed.",
            }).ConfigureAwait(false);
            return true;
        }

        if (path == V14ModulesApplyPath)
        {
            if (!string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.Headers["Allow"] = "POST";
                await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method", Error = "Method not allowed." }).ConfigureAwait(false);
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
            if (!V14JsonStrict.CheckAllowedKeys(root, V14ModulesApplyKeys, out string? unknownKey))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = $"Unexpected property '{unknownKey}'." }).ConfigureAwait(false);
                return true;
            }
            if (!root.TryGetProperty("id", out var idEl) || !V14JsonStrict.TryGetStrictString(idEl, out string modId))
            {
                await WriteJsonAsync(ctx, 422, new { Ok = false, Code = "invalid", Error = "Missing or invalid 'id'." }).ConfigureAwait(false);
                return true;
            }
            if (!root.TryGetProperty("stamp", out var stampEl) || !V14JsonStrict.TryGetStrictString(stampEl, out string stamp))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Missing or invalid 'stamp'." }).ConfigureAwait(false);
                return true;
            }
            if (!root.TryGetProperty("token", out var tokenEl) || !V14JsonStrict.TryGetStrictString(tokenEl, out string token))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Missing or invalid 'token'." }).ConfigureAwait(false);
                return true;
            }

            string sessionKey = ComputeAdminSessionBindingKey(ctx);
            string actor = ComputeAdminActorLabel(ctx);
            var applied = engine.Apply(modId.Trim(), stamp.Trim(), token.Trim(), sessionKey, actor);
            if (applied.Ok)
            {
                await WriteJsonAsync(ctx, 202, new
                {
                    Ok = true,
                    Id = modId.Trim(),
                    Status = applied.StatusText ?? "pending",
                    Stamp = applied.Stamp,
                }).ConfigureAwait(false);
                return true;
            }

            if (applied.Status == 409)
            {
                await WriteJsonAsync(ctx, 409, new
                {
                    Ok = false,
                    Code = applied.Code ?? "conflict",
                    Error = applied.Error ?? "Conflict.",
                    Stamp = applied.Stamp,
                }).ConfigureAwait(false);
                return true;
            }

            await WriteJsonAsync(ctx, applied.Status, new
            {
                Ok = false,
                Code = applied.Code ?? "invalid",
                Error = applied.Error ?? "Apply failed.",
            }).ConfigureAwait(false);
            return true;
        }

        await WriteJsonAsync(ctx, 404, new { Ok = false, Code = "missing", Error = "Section not found." }).ConfigureAwait(false);
        return true;
    }

    static string ComputeAdminSessionBindingKey(StudioHttpContext ctx)
    {
        string? cookie = GetSessionCookie(ctx);
        if (!string.IsNullOrWhiteSpace(cookie))
            return "cookie:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(cookie)));
        if (IsLocalRequest(ctx))
            return "local";
        string ip = ctx.Request.RemoteEndPoint?.Address?.ToString() ?? "unknown";
        return "ip:" + ip;
    }

    static string ComputeAdminActorLabel(StudioHttpContext ctx)
    {
        string? cookie = GetSessionCookie(ctx);
        if (!string.IsNullOrWhiteSpace(cookie))
        {
            string shortHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(cookie)))[..8].ToLowerInvariant();
            return "web:session-" + shortHash;
        }
        return IsLocalRequest(ctx) ? "web:local" : "web:remote";
    }
}
