using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandleGemsApiAsync(HttpListenerContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/gems")
        {
            var snap = _state.Current;
            var list = _catalog.All.Select(g => new
            {
                IconArt = IconCatalog.ForGem(g.Name, g.BaseItemId),
                g.EffectId,
                g.Name,
                g.Colour,
                g.Category,
                g.IsSupport,
                g.IsAwakened,
                g.IsExceptional,
                g.IsTransfigured,
                g.IsVaal,
                g.MaxLevel,
                g.DropLevel,
                g.Tags,
                Modified = snap.GemsByEffectId.ContainsKey(g.EffectId),
            }).ToList();

            await WriteJsonAsync(ctx, 200, new
            {
                Version = _state.Version,
                ModifiedCount = snap.GemsByEffectId.Count,
                UniqueModifiedCount = snap.UniquesByKey.Count,
                AwakenedDropsEnabled = snap.AwakenedDropsEnabled,
                Gems = list,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/gem")
        {
            string? id = ctx.Request.QueryString["id"];
            var desc = !string.IsNullOrWhiteSpace(id) ? _catalog.ByEffectId(id) : null;
            if (desc is null)
            {
                await WriteJsonAsync(ctx, 404, new { Error = "Gem not found" }).ConfigureAwait(false);
                return true;
            }

            var snap = _state.Current;
            var ov = snap.GemsByEffectId.TryGetValue(desc.EffectId, out var existing) ? existing : new GemOverride();
            int inspectLevel = desc.MaxLevel >= 20 ? 20 : desc.MaxLevel;
            var baseStats = _catalog.ReadBaseStats(desc.EffectRow, inspectLevel);
            var preview = BuildPreview(desc, ov);

            await WriteJsonAsync(ctx, 200, new
            {
                Gem = new
                {
                    desc.EffectId,
                    desc.Name,
                    desc.BaseItemId,
                    desc.Colour,
                    desc.Category,
                    desc.IsSupport,
                    desc.IsAwakened,
                    desc.IsExceptional,
                    desc.MaxLevel,
                    desc.Tags,
                },
                InspectLevel = inspectLevel,
                Override = ov,
                BaseStats = baseStats,
                Preview = preview,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/gem/preview")
        {
            var req = await ReadJsonAsync<GemSaveRequest>(ctx).ConfigureAwait(false);
            var desc = req is not null && !string.IsNullOrWhiteSpace(req.EffectId)
                ? _catalog.ByEffectId(req.EffectId)
                : null;
            if (desc is null)
            {
                await WriteJsonAsync(ctx, 404, new { Error = "Gem not found" }).ConfigureAwait(false);
                return true;
            }
            if (await RejectUnknownStatAsync(ctx, req!.Override)) return true;
            var preview = BuildPreview(desc, BalanceStudioState.Normalize(req.Override ?? new GemOverride()));
            await WriteJsonAsync(ctx, 200, new { Preview = preview }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/gem/save")
        {
            var req = await ReadJsonAsync<GemSaveRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.EffectId) || _catalog.ByEffectId(req.EffectId) is not { } desc)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid gem id" }).ConfigureAwait(false);
                return true;
            }
            if (await RejectUnknownStatAsync(ctx, req.Override)) return true;
            _state.SetGemOverride(desc.EffectId, req.Override);
            var snap = _state.Current;
            var saved = snap.GemsByEffectId.TryGetValue(desc.EffectId, out var cur) ? cur : new GemOverride();
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                ModifiedCount = snap.GemsByEffectId.Count,
                Modified = snap.GemsByEffectId.ContainsKey(desc.EffectId),
                Override = saved,
                Preview = BuildPreview(desc, saved),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/gem/reset")
        {
            var req = await ReadJsonAsync<GemResetRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.EffectId))
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid gem id" }).ConfigureAwait(false);
                return true;
            }
            _state.SetGemOverride(req.EffectId, null);
            var desc = _catalog.ByEffectId(req.EffectId);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                ModifiedCount = _state.Current.GemsByEffectId.Count,
                Preview = desc is not null ? BuildPreview(desc, new GemOverride()) : [],
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/patchnotes")
        {
            bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
            await WritePatchNotesAsync(ctx, ru).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/changes")
        {
            bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
            await WriteAdminChangesAsync(ctx, ru).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/awakened")
        {
            var snap = _state.Current;
            var cfg = snap.Awakened;
            var gems = _catalog.Awakened.Select(g =>
            {
                var entry = cfg.ForGem(g.Name);
                var hint = GemCatalogBridge.HintFor(g.Name);
                return new
                {
                    IconArt = IconCatalog.ForGem(g.Name, g.BaseItemId),
                    g.Name,
                    g.EffectId,
                    g.Colour,
                    g.IsExceptional,
                    g.MaxLevel,
                    entry.Enabled,
                    entry.Weight,
                    HintRu = hint?.Ru,
                    HintEn = hint?.En,
                };
            }).ToList();

            await WriteJsonAsync(ctx, 200, new
            {
                AwakenedDropsEnabled = snap.AwakenedDropsEnabled,
                Config = cfg,
                Gems = gems,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/awakened/save")
        {
            await SaveAwakenedAsync(ctx, _state).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    internal static async Task SaveAwakenedAsync(HttpListenerContext ctx, BalanceStudioState state)
    {
        AwakenedDropConfig? cfg;
        try { cfg = await ReadJsonAsync<AwakenedDropConfig>(ctx).ConfigureAwait(false); }
        catch (System.Text.Json.JsonException) { cfg = null; }
        if (cfg is null)
        {
            await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
            return;
        }
        var saved = state.SetAwakenedConfig(cfg);
        await WriteJsonAsync(ctx, 200, new { Ok = true, Config = saved }).ConfigureAwait(false);
    }

    async Task<bool> RejectUnknownStatAsync(HttpListenerContext ctx, GemOverride? value)
    {
        if (value?.StatOverrides is null) return false;
        foreach (string name in value.StatOverrides.Keys)
        {
            if (GemBalanceHooks.ResolveStatKey(name) is uint key && key > 0 && key <= Program.Stats.Names.Count) continue;
            await WriteJsonAsync(ctx, 400, new { Code = "unknown_stat", Stat = name }).ConfigureAwait(false);
            return true;
        }
        return false;
    }

    List<object> BuildPreview(GemDescriptor desc, GemOverride ov)
    {
        int[] levels = desc.MaxLevel <= 6 ? [1, desc.MaxLevel, desc.MaxLevel + 1, 10] : [1, 20, 21, 30];
        var result = new List<object>(levels.Length);
        foreach (int lvl in levels)
        {
            var before = _catalog.ReadBaseStats(desc.EffectRow, lvl);
            var after = _catalog.ReadModifiedStats(desc, lvl, ov);
            var changed = new List<object>();
            var allKeys = before.Keys.Union(after.Keys, StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal);
            foreach (string k in allKeys)
            {
                bool hasBefore = before.TryGetValue(k, out int bv);
                bool hasAfter = after.TryGetValue(k, out int av);
                if (!hasBefore || !hasAfter || bv != av)
                    changed.Add(new { Stat = k, Before = hasBefore ? (int?)bv : null, After = hasAfter ? (int?)av : null });
            }
            result.Add(new
            {
                Level = lvl,
                Changed = changed,
                BeforeCount = before.Count,
                AfterCount = after.Count,
            });
        }
        return result;
    }

    sealed record GemSaveRequest(string EffectId, GemOverride? Override);
    sealed record GemResetRequest(string EffectId);
}
