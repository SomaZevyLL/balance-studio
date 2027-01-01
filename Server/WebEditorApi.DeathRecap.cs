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
            await WriteDeathsAsync(ctx, false).ConfigureAwait(false);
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

    readonly record struct DeathPageKey(bool Portal, long Version, bool Unchanged,
        DeathRecapConfig Policy, string League, string Character, string Search, string Cursor, int Limit);

    readonly Dictionary<DeathPageKey, CachedJson> _deathPages = new();
    long _pageVersion;
    int _pageBytes;

    Task WriteDeathsAsync(StudioHttpContext ctx, bool portal)
    {
        var qs = ctx.Request.QueryString;
        long.TryParse(qs["sinceVersion"], out long since);
        int limit = int.TryParse(qs["limit"], out int n) ? Math.Clamp(n, 1, 50) : 12;
        return DeathPage(portal, since, qs["league"] ?? "", portal ? qs["character"] ?? "" : "",
            qs["q"] ?? "", qs["cursor"] ?? "", limit).Send(ctx);
    }

    internal CachedJson DeathPage(bool portal, long since, string league, string character,
        string search, string cursor, int limit)
    {
        // No socket I/O or compression under this lock. Never share a page across
        // visibility policies, filters, cursors, versions or UI roles.
        lock (_deathPages)
        {
            for (int attempt = 0; ; attempt++)
            {
                long version = _deathRecap?.Version ?? 1;
                var cfg = _state.Current.EffectiveDeathRecap;
                var key = new DeathPageKey(portal, version, since > 0 && since == version, cfg,
                    league.Trim(), character.Trim(), search.Trim(), cursor.Trim(), Math.Clamp(limit, 1, 50));
                if (_pageVersion != version)
                {
                    _deathPages.Clear();
                    _pageVersion = version;
                    _pageBytes = 0;
                }
                if (_deathPages.TryGetValue(key, out var cached)) return cached;
                var result = SerializeDeathPage(key);
                if ((_deathRecap?.Version ?? 1) != version || cfg != _state.Current.EffectiveDeathRecap)
                {
                    if (attempt < 2) continue;
                    // A busy stream may advance while encoding. Never cache that snapshot.
                    return SerializeDeathPage(key with { Version = _deathRecap?.Version ?? 1,
                        Policy = _state.Current.EffectiveDeathRecap, Unchanged = false });
                }
                const int budget = 8 * 1024 * 1024;
                if (_deathPages.Count >= 24 || _pageBytes + result.Body.Length > budget)
                {
                    _deathPages.Clear();
                    _pageBytes = 0;
                }
                if (result.Body.Length <= budget)
                {
                    _deathPages[key] = result;
                    _pageBytes += result.Body.Length;
                }
                return result;
            }
        }
    }

    CachedJson SerializeDeathPage(DeathPageKey key)
    {
        var cfg = key.Policy;
        if (key.Portal && (!cfg.Enabled || !cfg.ShowOnPortal))
            return new(JsonSerializer.SerializeToUtf8Bytes(new
            {
                Ok = true, cfg.Enabled, cfg.ShowOnPortal, key.Version, Changed = true, TotalCount = 0,
                MatchCount = 0, Leagues = Array.Empty<string>(), Entries = Array.Empty<PublicDeathRecapEntry>(),
            }, JsonOptions));

        if (key.Unchanged)
            return new(JsonSerializer.SerializeToUtf8Bytes(new
            {
                Ok = true, cfg.Enabled, cfg.ShowOnPortal, key.Version, Changed = false, Entries = Array.Empty<object>(),
            }, JsonOptions));

        CachedJson Encode<T>(DeathRecapQueryResult<T> res) => new(JsonSerializer.SerializeToUtf8Bytes(new
        {
            Ok = true, cfg.Enabled, cfg.ShowOnPortal, res.Version, res.Changed, res.TotalCount,
            res.MatchCount, res.Leagues, res.Entries, res.NextCursor, res.CursorExpired, key.Limit,
        }, JsonOptions));

        return key.Portal
            ? Encode(_deathRecap?.QueryPortal(null, key.League, key.Character, key.Search, key.Cursor, key.Limit)
                ?? new DeathRecapQueryResult<PublicDeathRecapEntry>(key.Version, true, [], 0, []))
            : Encode(_deathRecap?.QueryAdmin(null, key.League, key.Search, key.Cursor, key.Limit)
                ?? new DeathRecapQueryResult<DeathRecapEntry>(key.Version, true, [], 0, []));
    }
}
