using System.Net;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandleDeathRecapApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path == "/api/death-recap/config")
        {
            if (method == "GET")
            {
                await WriteJsonAsync(ctx, 200, BuildDeathRecapConfigPayload()).ConfigureAwait(false);
                return true;
            }
            if (method != "POST")
            {
                ctx.Response.Headers["Allow"] = "GET, POST";
                await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method", Error = "Method not allowed" }).ConfigureAwait(false);
                return true;
            }

            DeathRecapConfig? req;
            try
            {
                req = await ReadJsonAsync<DeathRecapConfig>(ctx).ConfigureAwait(false);
            }
            catch (JsonException)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Invalid JSON payload" }).ConfigureAwait(false);
                return true;
            }
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            if (req.PortalDetail?.Trim().ToLowerInvariant() is not ("combat" or "summary" or "full"))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Invalid portalDetail" }).ConfigureAwait(false);
                return true;
            }
            if (!DeathRecapConfig.IsValidChatLanguage(req.ChatLanguage))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "chatLanguage must be 'ru' or 'en'" }).ConfigureAwait(false);
                return true;
            }

            if (_deathRecap is not null)
                _deathRecap.ApplyConfig(req);
            else
                _state.SetDeathRecapConfig(req);

            await WriteJsonAsync(ctx, 200, BuildDeathRecapConfigPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/death-recap/reset")
        {
            if (_deathRecap is not null)
                _deathRecap.ResetConfig();
            else
                _state.ResetDeathRecapConfig();

            await WriteJsonAsync(ctx, 200, BuildDeathRecapConfigPayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/death-recap/entries")
        {
            var qs = ctx.Request.QueryString;
            long? sinceVersion = long.TryParse(qs["sinceVersion"], out long sv) && sv > 0 ? sv : null;
            string? league = qs["league"];
            string? q = qs["q"];

            var cfg = _state.Current.EffectiveDeathRecap;
            var res = _deathRecap?.QueryAdmin(sinceVersion, league, q)
                ?? new DeathRecapQueryResult<DeathRecapEntry>(1, true, [], 0, []);

            if (!res.Changed)
            {
                await WriteJsonAsync(ctx, 200, new
                {
                    Ok = true,
                    Enabled = cfg.Enabled,
                    Version = res.Version,
                    Changed = false,
                    TotalCount = res.TotalCount,
                    Entries = Array.Empty<DeathRecapEntry>(),
                }).ConfigureAwait(false);
                return true;
            }

            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Enabled = cfg.Enabled,
                Version = res.Version,
                Changed = true,
                TotalCount = res.TotalCount,
                Leagues = res.Leagues,
                Entries = res.Entries,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/death-recap/clear")
        {
            long nextVersion = _deathRecap?.Clear() ?? 1;
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = nextVersion,
            }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    object BuildDeathRecapConfigPayload()
    {
        var cfg = _state.Current.EffectiveDeathRecap;
        var stats = _deathRecap?.GetStats(publicOnly: false)
            ?? new DeathRecapStats(0, 1, 0, new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));

        return new
        {
            Ok = true,
            Version = _state.Version,
            RecapVersion = stats.Version,
            Config = cfg,
            Stats = stats,
            ConfigFilePath = BalanceStudioState.DeathRecapConfigFilePath,
            HistoryFilePath = _deathRecap?.HistoryFilePath ?? DeathRecapService.DeathRecapFilePath,
        };
    }

    object BuildPortalDeathsPayload(StudioHttpContext ctx)
    {
        var cfg = _state.Current.EffectiveDeathRecap;
        long curVersion = _deathRecap?.Version ?? 1;
        if (!cfg.Enabled || !cfg.ShowOnPortal)
        {
            return new
            {
                Ok = true,
                Enabled = cfg.Enabled,
                ShowOnPortal = cfg.ShowOnPortal,
                Version = curVersion,
                Changed = true,
                TotalCount = 0,
                Leagues = Array.Empty<string>(),
                Entries = Array.Empty<PublicDeathRecapEntry>(),
            };
        }

        var qs = ctx.Request.QueryString;
        long? sinceVersion = long.TryParse(qs["sinceVersion"], out long sv) && sv > 0 ? sv : null;
        string? league = qs["league"];
        string? character = qs["character"];
        string? q = qs["q"];

        var res = _deathRecap?.QueryPortal(sinceVersion, league, character, q)
            ?? new DeathRecapQueryResult<PublicDeathRecapEntry>(curVersion, true, [], 0, []);

        if (!res.Changed)
        {
            return new
            {
                Ok = true,
                Enabled = true,
                ShowOnPortal = true,
                Version = res.Version,
                Changed = false,
                Entries = Array.Empty<PublicDeathRecapEntry>(),
            };
        }

        return new
        {
            Ok = true,
            Enabled = true,
            ShowOnPortal = true,
            Version = res.Version,
            Changed = true,
            TotalCount = res.TotalCount,
            Leagues = res.Leagues,
            Entries = res.Entries,
        };
    }
}
