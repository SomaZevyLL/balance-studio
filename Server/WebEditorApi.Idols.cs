using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandleIdolsApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/idols/catalog")
        {
            var snap = _state.Current;
            var cfg = snap.Idols;
            await WriteJsonAsync(ctx, 200, BuildIdolCatalogPayload(snap, cfg)).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/idols/config")
        {
            var req = await ReadJsonAsync<IdolConfigSaveRequest>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            var cur = _state.Current.Idols;
            var merged = cur with
            {
                Enabled = req.Enabled ?? cur.Enabled,
                EnableAtlasTree = req.EnableAtlasTree ?? cur.EnableAtlasTree,
                DropRate = req.DropRate ?? cur.DropRate,
                UniqueDropChance = req.UniqueDropChance ?? cur.UniqueDropChance,
                FaustusGambleEnabled = req.FaustusGambleEnabled ?? cur.FaustusGambleEnabled,
                MinDropAreaLevel = req.MinDropAreaLevel ?? cur.MinDropAreaLevel,
                DropOnlyInNightmareMaps = req.DropOnlyInNightmareMaps ?? cur.DropOnlyInNightmareMaps,
                EnableUniqueIdols = req.EnableUniqueIdols ?? cur.EnableUniqueIdols,
                GlobalRollScalePct = req.GlobalRollScalePct ?? cur.GlobalRollScalePct,
                MapScaling = req.MapScaling ?? cur.MapScaling,
            };
            _state.SetIdolConfig(merged, keepMods: true);
            _idolHooks.SyncRanges();
            var snap = _state.Current;
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = snap.Idols,
                Catalog = BuildIdolCatalogPayload(snap, snap.Idols),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/idols/mod/save")
        {
            var req = await ReadJsonAsync<IdolModSaveRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.ModId) || _idolCatalog.ById(req.ModId) is not { } entry)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid idol mod id" }).ConfigureAwait(false);
                return true;
            }
            _state.SetIdolModOverride(entry.ModId, req.Override);
            _idolHooks.SyncRanges();
            var snap = _state.Current;
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Mod = BuildIdolModPayload(entry, snap.Idols),
                ModifiedModCount = snap.Idols.ModsById.Count,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/idols/mod/reset")
        {
            var req = await ReadJsonAsync<IdolModResetRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.ModId) || _idolCatalog.ById(req.ModId) is not { } entry)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid idol mod id" }).ConfigureAwait(false);
                return true;
            }
            _state.SetIdolModOverride(entry.ModId, null);
            _idolHooks.SyncRanges();
            var snap = _state.Current;
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Mod = BuildIdolModPayload(entry, snap.Idols),
                ModifiedModCount = snap.Idols.ModsById.Count,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/idols/reset")
        {
            _state.ResetAllIdols();
            _idolHooks.SyncRanges();
            var snap = _state.Current;
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Catalog = BuildIdolCatalogPayload(snap, snap.Idols),
            }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    object BuildIdolModPayload(IdolModEntry entry, IdolBalanceConfig cfg)
    {
        bool hasOv = cfg.ModsById.TryGetValue(entry.ModId, out var ov);
        var customMap = (ov?.Ranges ?? []).ToDictionary(r => r.Stat);
        var statsOut = new List<object>(entry.Stats.Count);
        for (int i = 0; i < entry.Stats.Count; i++)
        {
            var st = entry.Stats[i];
            var (effMin, effMax) = IdolCatalogBridge.ComputeEffectiveRange(entry, i, cfg);
            bool isCustom = customMap.TryGetValue(i, out var cr);
            statsOut.Add(new
            {
                st.StatIndex,
                st.StatId,
                LabelRu = IdolCatalogBridge.FormatStatLabel(st.StatId, ru: true),
                LabelEn = IdolCatalogBridge.FormatStatLabel(st.StatId, ru: false),
                st.DefaultMin,
                st.DefaultMax,
                st.IsBinary,
                EffectiveMin = effMin,
                EffectiveMax = effMax,
                CustomMin = isCustom ? (int?)cr!.Min : null,
                CustomMax = isCustom ? (int?)cr!.Max : null,
            });
        }
        return new
        {
            entry.ModId,
            entry.ModName,
            entry.GenerationType,
            entry.Level,
            entry.Side,
            entry.SizeTags,
            entry.DefaultDescription,
            EffectiveDescription = _idolCatalog.FormatEffectiveDescription(entry, cfg),
            Disabled = ov?.Disabled ?? false,
            HasCustomRanges = customMap.Count > 0,
            Modified = hasOv && !ov!.IsEmpty,
            Stats = statsOut,
        };
    }

    object BuildIdolCatalogPayload(BalanceSnapshot snap, IdolBalanceConfig cfg)
    {
        var mods = _idolCatalog.Mods.Select(m => BuildIdolModPayload(m, cfg)).ToList();
        var uniqueIdols = _idolCatalog.UniqueIdols.Select(u =>
        {
            var linesRu = IdolCatalogBridge.FormatUniqueLines(u, ru: true);
            var linesEn = IdolCatalogBridge.FormatUniqueLines(u, ru: false);
            string preview = linesEn.Count > 0 ? string.Join(" · ", linesEn.Take(2)) : u.BaseName;
            return new
            {
                IconArt = IconCatalog.ForUnique(u.Name, u.BaseTypeId, u.BaseName),
                u.Key,
                u.Name,
                u.BaseName,
                Modified = snap.UniquesByKey.ContainsKey(u.Key),
                Preview = preview,
                LinesRu = linesRu,
                LinesEn = linesEn,
            };
        }).ToList();

        return new
        {
            Version = _state.Version,
            Config = cfg,
            FragmentOverlaps = _idolSystem?.FragmentDiagnostics() ?? [],
            Bases = _idolCatalog.Bases,
            Mods = mods,
            UniqueIdols = uniqueIdols,
            ModifiedModCount = cfg.ModsById.Count,
            NightmareMaps = new[] { "Sanctuary", "Citadel", "Fortress", "Abomination", "Ziggurat" },
        };
    }

    sealed record IdolConfigSaveRequest(
        bool? Enabled,
        bool? EnableAtlasTree,
        double? DropRate,
        double? UniqueDropChance,
        bool? FaustusGambleEnabled,
        int? MinDropAreaLevel,
        bool? DropOnlyInNightmareMaps,
        bool? EnableUniqueIdols,
        double? GlobalRollScalePct,
        IdolMapScalingConfig? MapScaling);
    sealed record IdolModSaveRequest(string ModId, IdolModOverride? Override);
    sealed record IdolModResetRequest(string ModId);
}
