using System.Buffers;
using System.Collections.Immutable;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    const string V14ApiPrefix = "/api/v14/";
    const int V14MaxBodyBytes = 64 * 1024;
    const int V14MaxQueryLength = 80;
    const int V14PageSize = 12;

    static readonly HashSet<string> V14PostEnvelopeKeys = new(StringComparer.Ordinal) { "version", "config" };

    internal static bool TryExtractV14Slug(string path, out string slug)
    {
        slug = "";
        if (!path.StartsWith(V14ApiPrefix, StringComparison.Ordinal))
            return false;
        string rest = path[V14ApiPrefix.Length..];
        if (rest.Length == 0 || rest.Contains('/', StringComparison.Ordinal))
            return false;
        slug = rest;
        return true;
    }

    internal static bool TryResolveV14MutationMeta(string path, out (string Section, string Reason) meta)
    {
        meta = default;
        if (!TryExtractV14Slug(path, out string slug) || !V14Config.IsValidSlug(slug))
            return false;
        var desc = V14Registry.Shared.Find(slug);
        if (desc is null || !desc.AllowsBalanceRevision)
            return false;
        meta = (desc.ParentTab, "v14_" + desc.Slug);
        return true;
    }

    internal static (string Query, int Page, int PageSize) ParseV14Pagination(StudioHttpContext ctx)
    {
        string q = (ctx.Request.QueryString["q"] ?? "").Trim();
        if (q.Length > V14MaxQueryLength)
            q = q[..V14MaxQueryLength];
        int page = 1;
        if (int.TryParse(ctx.Request.QueryString["page"], out int parsedPage) && parsedPage > 0)
            page = parsedPage;
        return (q, page, V14PageSize);
    }

    async Task<bool> TryHandleV14AdminApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path is "/api/portal/v14/rules" or "/api/portal/v14/variants" or "/api/portal/v14/seeds" or "/api/portal/v14/economy")
        {
            ctx.Response.Headers["Allow"] = "GET";
            await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method", Error = "Method not allowed." }).ConfigureAwait(false);
            return true;
        }

        if (path == "/api/v14" || !path.StartsWith(V14ApiPrefix, StringComparison.Ordinal))
        {
            if (path == "/api/v14")
            {
                await WriteJsonAsync(ctx, 404, new { Ok = false, Code = "missing", Error = "Section not found." }).ConfigureAwait(false);
                return true;
            }
            return false;
        }

        if (path is "/api/v14/mercenaries" or "/api/v14/recombinator" or "/api/v14/recombinator/catalog")
            ctx.Response.Headers["Cache-Control"] = "no-store";
        if (await TryHandlePrivateV14Async(ctx, method, path).ConfigureAwait(false)) return true;
        if (await TryHandleV14ModulesAsync(ctx, method, path).ConfigureAwait(false))
            return true;

        if (await TryHandleV14BackupAsync(ctx, method, path).ConfigureAwait(false))
            return true;

        if (await TryHandleV14ScheduleAsync(ctx, method, path).ConfigureAwait(false))
            return true;

        if (await TryHandleV14RecipesAsync(ctx, method, path).ConfigureAwait(false))
            return true;

        if (await TryHandleV14RecombinatorAsync(ctx, method, path).ConfigureAwait(false))
            return true;

        if (await TryHandleV14CardsAsync(ctx, method, path).ConfigureAwait(false))
            return true;

        if (!TryExtractV14Slug(path, out string slug) || !V14Config.IsValidSlug(slug))
        {
            await WriteJsonAsync(ctx, 404, new { Ok = false, Code = "missing", Error = "Section not found." }).ConfigureAwait(false);
            return true;
        }

        var registry = _v14Engine?.Registry ?? V14Registry.Shared;
        var desc = registry.Find(slug);
        if (desc is null)
        {
            await WriteJsonAsync(ctx, 404, new { Ok = false, Code = "missing", Error = "Section not found." }).ConfigureAwait(false);
            return true;
        }

        if (desc.Kind == V14SheetKind.R)
        {
            if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.Headers["Allow"] = "GET";
                await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method", Error = "Method not allowed for read-only section." }).ConfigureAwait(false);
                return true;
            }
            if (desc.HandleReadAsync is null)
            {
                await WriteJsonAsync(ctx, 503, new { Ok = false, Code = "unavailable", Error = "Read handler is unavailable." }).ConfigureAwait(false);
                return true;
            }
            try
            {
                var (rStatus, rPayload) = await desc.HandleReadAsync(ctx, _state.Current).ConfigureAwait(false);
                await WriteJsonAsync(ctx, rStatus, rPayload).ConfigureAwait(false);
            }
            catch (ArgumentException ex)
            {
                await WriteJsonAsync(ctx, 422, new { Ok = false, Code = "range", Error = ex.Message }).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                await WriteJsonAsync(ctx, 409, new { Ok = false, Code = "conflict", Error = ex.Message }).ConfigureAwait(false);
            }
            return true;
        }

        if (desc.Kind == V14SheetKind.O)
        {
            if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
            {
                if (desc.HandleReadAsync is null)
                {
                    ctx.Response.Headers["Allow"] = "POST";
                    await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method", Error = "Method not allowed." }).ConfigureAwait(false);
                    return true;
                }
                var (oGetStatus, oGetPayload) = await desc.HandleReadAsync(ctx, _state.Current).ConfigureAwait(false);
                await WriteJsonAsync(ctx, oGetStatus, oGetPayload).ConfigureAwait(false);
                return true;
            }
            if (!string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.Headers["Allow"] = desc.HandleReadAsync is not null ? "GET, POST" : "POST";
                await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method", Error = "Method not allowed." }).ConfigureAwait(false);
                return true;
            }
            if (desc.HandleOperationAsync is null)
            {
                await WriteJsonAsync(ctx, 503, new { Ok = false, Code = "unavailable", Error = "Operation handler is unavailable." }).ConfigureAwait(false);
                return true;
            }
            var (oBodyOk, oTooLarge, oBytes) = await ReadV14BodyBytesAsync(ctx).ConfigureAwait(false);
            if (oTooLarge)
            {
                await WriteJsonAsync(ctx, 413, new { Ok = false, Code = "too_large", Error = "Request body exceeds 64 KiB limit." }).ConfigureAwait(false);
                return true;
            }
            string oErr = string.Empty;
            if (!oBodyOk || !V14JsonStrict.TryParseStrictObject(oBytes, out var oRoot, out oErr))
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = string.IsNullOrEmpty(oErr) ? "Invalid JSON payload." : oErr }).ConfigureAwait(false);
                return true;
            }
            var (oPostStatus, oPostPayload) = await desc.HandleOperationAsync(ctx, _state.Current, oRoot).ConfigureAwait(false);
            await WriteJsonAsync(ctx, oPostStatus, oPostPayload).ConfigureAwait(false);
            return true;
        }

        // Kind == V14SheetKind.F
        if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
        {
            var (snap, ver) = _state.ReadVersioned();
            var cfg = registry.GetEffectiveConfig(desc, snap.EffectiveV14);
            object? meta = desc.BuildMetaForContext is not null
                ? desc.BuildMetaForContext(ctx, snap)
                : desc.BuildMeta?.Invoke(snap);
            await WriteJsonAsync(ctx, 200, new { Ok = true, Version = ver, Config = cfg, Meta = meta }).ConfigureAwait(false);
            return true;
        }

        if (!string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Response.Headers["Allow"] = "GET, POST";
            await WriteJsonAsync(ctx, 405, new { Ok = false, Code = "method", Error = "Method not allowed." }).ConfigureAwait(false);
            return true;
        }

        var (bodyOk, tooLarge, rawBytes) = await ReadV14BodyBytesAsync(ctx).ConfigureAwait(false);
        if (tooLarge)
        {
            await WriteJsonAsync(ctx, 413, new { Ok = false, Code = "too_large", Error = "Request body exceeds 64 KiB limit." }).ConfigureAwait(false);
            return true;
        }
        string parseErr = string.Empty;
        if (!bodyOk || !V14JsonStrict.TryParseStrictObject(rawBytes, out var envelope, out parseErr))
        {
            await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = string.IsNullOrEmpty(parseErr) ? "Invalid JSON payload." : parseErr }).ConfigureAwait(false);
            return true;
        }
        if (!V14JsonStrict.CheckAllowedKeys(envelope, V14PostEnvelopeKeys, out string? unknownKey))
        {
            await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = $"Unexpected property '{unknownKey}'." }).ConfigureAwait(false);
            return true;
        }
        if (!envelope.TryGetProperty("version", out var versionEl) || !V14JsonStrict.TryGetStrictInt64(versionEl, out long expectedVersion) || expectedVersion < 0)
        {
            await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Missing or invalid 'version'." }).ConfigureAwait(false);
            return true;
        }
        if (!envelope.TryGetProperty("config", out var configEl) || configEl.ValueKind != JsonValueKind.Object)
        {
            await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid", Error = "Missing or invalid 'config' object." }).ConfigureAwait(false);
            return true;
        }

        V14ApplyOutcome outcome;
        if (_v14Engine is not null)
        {
            outcome = _v14Engine.ApplySectionUpdate(desc, expectedVersion, configEl, ctx);
        }
        else
        {
            // Isolated test server fallback when WebEditorServer is constructed without V14Engine.
            using var transient = new V14Engine(_state, "balance-studio", _log, registry);
            outcome = transient.ApplySectionUpdate(desc, expectedVersion, configEl, ctx);
        }

        if (outcome.Ok)
        {
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = outcome.Version,
                Config = outcome.Config,
                Meta = outcome.Meta,
            }).ConfigureAwait(false);
            return true;
        }

        if (outcome.Status == 409)
        {
            await WriteJsonAsync(ctx, 409, new
            {
                Ok = false,
                Code = outcome.Code ?? "conflict",
                Error = outcome.Error ?? "Version conflict.",
                Version = outcome.Version,
            }).ConfigureAwait(false);
            return true;
        }

        await WriteJsonAsync(ctx, outcome.Status, new
        {
            Ok = false,
            Code = outcome.Code ?? "invalid",
            Error = outcome.Error ?? "Request failed.",
        }).ConfigureAwait(false);
        return true;
    }

    internal object BuildPortalV14RulesPayload(StudioHttpContext ctx)
    {
        bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
        var document = OnlineNotes(ru);
        var (query, requestedPage, pageSize) = ParseV14Pagination(ctx);
        bool allowPlayerPub = IsPlayerPublicationEnabled();

        ImmutableArray<V14PublicRule> allRules = _v14Engine is not null
            ? _v14Engine.GetPublicRules(allowPlayerPub)
            : V14Registry.Shared.BuildPublicRules(_state.Current.EffectiveV14, allowPlayerPub);

        var mirageCfg = _state.Current.EffectiveMirageRestored;
        var combinedRules = new List<V14PublicRule>(allRules.Length + (mirageCfg.Enabled ? 3 : 0));
        combinedRules.AddRange(allRules);
        if (mirageCfg.Enabled)
        {
            int activePoolSize = MirageRestoredEngine.GetActiveWishCatalog(mirageCfg).Count;
            string specialsRu = mirageCfg.EnableSpecialEncounters ? "Nameless Seer / Reflecting Mist: да" : "Nameless Seer / Reflecting Mist: нет";
            string specialsEn = mirageCfg.EnableSpecialEncounters ? "Nameless Seer / Reflecting Mist: on" : "Nameless Seer / Reflecting Mist: off";
            string spawnValRu = mirageCfg.GuaranteeOnMaps
                ? $"100% на картах ур. {mirageCfg.MinAreaLevel}+ · желаний: {mirageCfg.WishChoicesCount} (пул {activePoolSize}, сигилы +{mirageCfg.SigilWeightBonusPct:0.#}%) · цепей: {mirageCfg.AstralChainCount} · Зарох: {mirageCfg.ZarokhAnomaliesCount} ({mirageCfg.ZarokhCacheChancePct:0.#}%) · Ridan: {mirageCfg.RidanBossChancePct:0.#}% · {specialsRu}"
                : $"{mirageCfg.BaseChancePct:0.#}% на картах ур. {mirageCfg.MinAreaLevel}+ · желаний: {mirageCfg.WishChoicesCount} (пул {activePoolSize}, сигилы +{mirageCfg.SigilWeightBonusPct:0.#}%) · цепей: {mirageCfg.AstralChainCount} · Зарох: {mirageCfg.ZarokhAnomaliesCount} ({mirageCfg.ZarokhCacheChancePct:0.#}%) · Ridan: {mirageCfg.RidanBossChancePct:0.#}% · {specialsRu}";
            string spawnValEn = mirageCfg.GuaranteeOnMaps
                ? $"100% in level {mirageCfg.MinAreaLevel}+ maps · wishes: {mirageCfg.WishChoicesCount} (pool {activePoolSize}, sigils +{mirageCfg.SigilWeightBonusPct:0.#}%) · chains: {mirageCfg.AstralChainCount} · Zarokh: {mirageCfg.ZarokhAnomaliesCount} ({mirageCfg.ZarokhCacheChancePct:0.#}%) · Ridan: {mirageCfg.RidanBossChancePct:0.#}% · {specialsEn}"
                : $"{mirageCfg.BaseChancePct:0.#}% in level {mirageCfg.MinAreaLevel}+ maps · wishes: {mirageCfg.WishChoicesCount} (pool {activePoolSize}, sigils +{mirageCfg.SigilWeightBonusPct:0.#}%) · chains: {mirageCfg.AstralChainCount} · Zarokh: {mirageCfg.ZarokhAnomaliesCount} ({mirageCfg.ZarokhCacheChancePct:0.#}%) · Ridan: {mirageCfg.RidanBossChancePct:0.#}% · {specialsEn}";
            combinedRules.Add(new V14PublicRule(
                "mirage",
                "Восстановленный Мираж (Faridun)",
                "Restored Mirage (Faridun)",
                spawnValRu,
                spawnValEn));

            string baryaValRu = $"The Black Barya (Saresh, /saresh): {mirageCfg.BlackBaryaDropChancePct:0.#}% · награды ×{mirageCfg.RewardMultiplier:0.##} · уники Afarud/Maraketh ×{mirageCfg.AfarudUniqueDropMultiplier:0.##}";
            string baryaValEn = $"The Black Barya (Saresh, /saresh): {mirageCfg.BlackBaryaDropChancePct:0.#}% · rewards ×{mirageCfg.RewardMultiplier:0.##} · Afarud/Maraketh uniques ×{mirageCfg.AfarudUniqueDropMultiplier:0.##}";
            combinedRules.Add(new V14PublicRule(
                "mirage",
                "Мираж · Награды и ключ Saresh",
                "Mirage · Rewards & Saresh Key",
                baryaValRu,
                baryaValEn));

            if (mirageCfg.EnableWishCoins)
            {
                combinedRules.Add(new V14PublicRule(
                    "mirage",
                    "Мираж · 5 монет желаний (CurrencyWish*)",
                    "Mirage · 5 Wish Coins (CurrencyWish*)",
                    $"Активны (×{mirageCfg.WishCoinsDropMultiplier:0.##}, камни ур. {mirageCfg.MinGemLevelForWishCoin}+)",
                    $"Active (×{mirageCfg.WishCoinsDropMultiplier:0.##}, skill gems lvl {mirageCfg.MinGemLevelForWishCoin}+)"));
            }
        }

        if (combinedRules.Count == 0)
        {
            return new
            {
                Ok = true,
                document.SnapshotId, document.Revision, document.BuiltAt, Market = MarketStatus(),
                Rows = Array.Empty<object>(),
                Page = 1,
                Total = 0,
            };
        }

        var matched = new List<(string Slug, string Title, string Value)>(combinedRules.Count);
        foreach (var r in combinedRules)
        {
            string title = ru ? r.TitleRu : r.TitleEn;
            string value = ru ? r.ValueRu : r.ValueEn;
            if (!ru && (V14JsonStrict.HasCyrillic(title) || V14JsonStrict.HasCyrillic(value)))
                continue;
            if (query.Length > 0
                && !title.Contains(query, StringComparison.OrdinalIgnoreCase)
                && !value.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            matched.Add((r.Slug, title, value));
        }

        matched.Sort((a, b) =>
        {
            int cmp = StringComparer.Ordinal.Compare(a.Slug, b.Slug);
            return cmp != 0 ? cmp : StringComparer.Ordinal.Compare(a.Title, b.Title);
        });

        int total = matched.Count;
        int totalPages = Math.Max(1, (total + pageSize - 1) / pageSize);
        int page = Math.Clamp(requestedPage, 1, totalPages);
        int skip = (page - 1) * pageSize;
        var rows = matched
            .Skip(skip)
            .Take(pageSize)
            .Select(r => new { Slug = r.Slug, Title = r.Title, Value = r.Value })
            .ToArray();

        return new
        {
            Ok = true,
            document.SnapshotId, document.Revision, document.BuiltAt, Market = MarketStatus(),
            Rows = rows,
            Page = page,
            Total = total,
        };
    }

    static async Task<(bool Ok, bool TooLarge, byte[] Bytes)> ReadV14BodyBytesAsync(StudioHttpContext ctx)
    {
        if (ctx.Request.ContentLength64 > V14MaxBodyBytes)
            return (false, true, []);

        using var ms = new MemoryStream();
        byte[] buffer = ArrayPool<byte>.Shared.Rent(8192);
        try
        {
            int read;
            while ((read = await ctx.Request.InputStream.ReadAsync(buffer.AsMemory(), RequestToken.Value).ConfigureAwait(false)) > 0)
            {
                if (ms.Length + read > V14MaxBodyBytes)
                    return (false, true, []);
                ms.Write(buffer, 0, read);
            }
            return (true, false, ms.ToArray());
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }
}
