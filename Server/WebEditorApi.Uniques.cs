using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandleUniquesApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/uniques")
        {
            var snap = _state.Current;
            var resolvedOverrides = _uniqueCatalog.ResolveOverrideMap(snap.UniquesByKey);
            var list = _uniqueCatalog.All.Select(u => new
            {
                IconArt = IconCatalog.ForUnique(u.Name, u.BaseTypeId, u.BaseName),
                u.Key,
                u.Name,
                u.BaseName,
                u.ItemClass,
                u.Category,
                BossSources = u.StockDefinition.EncounterOnly ? BossLootCatalogBridge.Current.Sources(u.Name) : null,
                u.DefaultRequiredLevel,
                Modified = resolvedOverrides.ContainsKey(u.Key),
            }).ToList();

            await WriteJsonAsync(ctx, 200, new
            {
                Version = _state.Version,
                ModifiedCount = snap.GemsByEffectId.Count,
                UniqueModifiedCount = resolvedOverrides.Count,
                Uniques = list,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/unique")
        {
            string? key = ctx.Request.QueryString["key"];
            var desc = !string.IsNullOrWhiteSpace(key) ? _uniqueCatalog.ByKey(key) : null;
            if (desc is null)
            {
                await WriteJsonAsync(ctx, 404, new { Error = "Unique not found" }).ConfigureAwait(false);
                return true;
            }

            var snap = _state.Current;
            await WriteJsonAsync(ctx, 200, BuildUniqueDetailPayload(desc, snap)).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/unique/save")
        {
            var req = await ReadJsonAsync<UniqueSaveRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Key) || _uniqueCatalog.ByKey(req.Key) is not { } desc)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid unique key" }).ConfigureAwait(false);
                return true;
            }

            _state.SetUniqueOverride(desc.Key, req.Override, _uniqueCatalog.LegacyAliasKeys(desc.Key));
            _uniqueHooks.SyncOne(desc.Key);

            var snap = _state.Current;
            var resolved = _uniqueCatalog.ResolveOverrideMap(snap.UniquesByKey);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                ModifiedCount = snap.GemsByEffectId.Count,
                UniqueModifiedCount = resolved.Count,
                Modified = resolved.ContainsKey(desc.Key),
                Detail = BuildUniqueDetailPayload(desc, snap),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/unique/reset")
        {
            var req = await ReadJsonAsync<UniqueResetRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Key) || _uniqueCatalog.ByKey(req.Key) is not { } desc)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid unique key" }).ConfigureAwait(false);
                return true;
            }

            _state.SetUniqueOverride(desc.Key, null, _uniqueCatalog.LegacyAliasKeys(desc.Key));
            _uniqueHooks.SyncOne(desc.Key);

            var snap = _state.Current;
            var resolved = _uniqueCatalog.ResolveOverrideMap(snap.UniquesByKey);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                ModifiedCount = snap.GemsByEffectId.Count,
                UniqueModifiedCount = resolved.Count,
                Modified = resolved.ContainsKey(desc.Key),
                Detail = BuildUniqueDetailPayload(desc, snap),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/mods/search")
        {
            string q = ctx.Request.QueryString["q"] ?? "";
            string cat = ctx.Request.QueryString["cat"] ?? "all";
            int limit = int.TryParse(ctx.Request.QueryString["limit"], out int parsedLimit)
                ? Math.Clamp(parsedLimit, 1, 150)
                : 60;
            var mods = _uniqueCatalog.SearchMods(q, cat, limit).Select(m => new
            {
                m.ModId,
                m.ModName,
                m.Category,
                m.Level,
                m.Description,
                m.RangeText,
                m.Stats,
                m.GrantedSkillWarning,
            }).ToList();

            await WriteJsonAsync(ctx, 200, new { Mods = mods }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/mod/format")
        {
            var req = await ReadJsonAsync<ModFormatRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.ModId))
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid mod id" }).ConfigureAwait(false);
                return true;
            }
            string text = _uniqueCatalog.FormatModWithRanges(req.ModId, req.Ranges);
            await WriteJsonAsync(ctx, 200, new { Description = text }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    object BuildUniqueDetailPayload(UniqueDescriptor desc, BalanceSnapshot snap)
    {
        bool hasOverride = _uniqueCatalog.TryGetOverride(snap.UniquesByKey, desc.Key, out var foundOv, out _);
        var ov = hasOverride ? foundOv : new UniqueOverride();

        var disImp = new HashSet<int>(ov.DisabledImplicits ?? []);
        var disExp = new HashSet<int>(ov.DisabledExplicits ?? []);
        var impRanges = (ov.ImplicitRanges ?? []).ToDictionary(r => (r.ModIndex, r.Stat));
        var expRanges = (ov.ExplicitRanges ?? []).ToDictionary(r => (r.ModIndex, r.Stat));

        object MapNativeLine(UniqueModLine line, HashSet<int> disabledSet, Dictionary<(int ModIndex, int Stat), UniqueModRangeOverride> rangeDict)
        {
            var customList = new List<UniqueStatRange>(line.Stats.Count);
            var statsOut = new List<object>(line.Stats.Count);
            foreach (var s in line.Stats)
            {
                bool hasOv = rangeDict.TryGetValue((line.Index, s.StatIndex), out var r);
                int curMin = hasOv ? r!.Min : s.DefaultMin;
                int curMax = hasOv ? r!.Max : s.DefaultMax;
                bool lowerIsBetter = UniqueBalancePresets.IsLowerIsBetter(s.StatId);
                bool hasLabel = UniqueBalancePresets.TryDescribeStat(s.StatId, out var statLabel);
                string direction = UniqueBalancePresets.StatChangeDirection(s.DefaultMin, s.DefaultMax, curMin, curMax, lowerIsBetter);
                customList.Add(new UniqueStatRange(s.StatIndex, curMin, curMax));

                statsOut.Add(new
                {
                    s.StatIndex,
                    s.StatId,
                    s.DefaultMin,
                    s.DefaultMax,
                    OrigMin = s.DefaultMin,
                    OrigMax = s.DefaultMax,
                    Min = curMin,
                    Max = curMax,
                    LowerIsBetter = lowerIsBetter,
                    Direction = direction,
                    LabelRu = hasLabel ? statLabel.Ru : null,
                    LabelEn = hasLabel ? statLabel.En : null,
                });
            }
            string currentDesc = _uniqueCatalog.FormatModWithRanges(line.ModId, customList);
            return new
            {
                line.Index,
                line.ModId,
                line.ModName,
                DefaultDescription = line.Description,
                OrigDescription = line.Description,
                Description = currentDesc,
                Disabled = disabledSet.Contains(line.Index),
                Stats = statsOut,
                line.GrantedSkillWarning,
            };
        }

        object MapAddedLine(UniqueAddedMod added)
        {
            var modEntry = _uniqueCatalog.ModById(added.ModId);
            var rawMod = Program.Items.Mods.ById(added.ModId);
            var rangeMap = (added.Ranges ?? []).ToDictionary(r => r.Stat);
            var statsOut = new List<object>();
            var customList = new List<UniqueStatRange>();
            int statCount = rawMod?.Stats.Count ?? 0;
            for (int s = 0; s < statCount; s++)
            {
                var (defMin, defMax) = rawMod!.RangeAt(s);
                bool hasOv = rangeMap.TryGetValue(s, out var r);
                int curMin = hasOv ? r!.Min : defMin;
                int curMax = hasOv ? r!.Max : defMax;
                customList.Add(new UniqueStatRange(s, curMin, curMax));
                string statId = rawMod.Stats[s].Name;
                if (string.IsNullOrEmpty(statId)) statId = $"#{rawMod.Stats[s].Id}";
                bool lowerIsBetter = UniqueBalancePresets.IsLowerIsBetter(statId);
                bool hasLabel = UniqueBalancePresets.TryDescribeStat(statId, out var statLabel);
                statsOut.Add(new
                {
                    StatIndex = s,
                    StatId = statId,
                    DefaultMin = defMin,
                    DefaultMax = defMax,
                    OrigMin = defMin,
                    OrigMax = defMax,
                    Min = curMin,
                    Max = curMax,
                    LowerIsBetter = lowerIsBetter,
                    LabelRu = hasLabel ? statLabel.Ru : null,
                    LabelEn = hasLabel ? statLabel.En : null,
                });
            }
            return new
            {
                added.ModId,
                ModName = modEntry?.ModName ?? rawMod?.Name ?? "",
                Category = modEntry?.Category ?? "normal",
                Description = _uniqueCatalog.FormatModWithRanges(added.ModId, customList),
                Stats = statsOut,
                GrantedSkillWarning = modEntry?.GrantedSkillWarning ?? UniqueCatalogBridge.BuildGrantedSkillNotice(rawMod),
            };
        }

        return new
        {
            Drop = _lootCatalog.UniqueByKey(desc.Key) is { } entry ? _lootCatalog.DropDetail(entry, snap.Loot) : null,
            Unique = new
            {
                desc.Key,
                desc.Name,
                desc.BaseTypeId,
                desc.BaseName,
                desc.ItemClass,
                desc.Category,
                BossSources = desc.StockDefinition.EncounterOnly ? BossLootCatalogBridge.Current.Sources(desc.Name) : null,
                desc.DefaultRequiredLevel,
                OrigRequiredLevel = desc.DefaultRequiredLevel,
                Modified = hasOverride,
            },
            OrigRequiredLevel = desc.DefaultRequiredLevel,
            RequiredLevel = ov.RequiredLevel,
            Implicits = desc.StockImplicits.Select(l => MapNativeLine(l, disImp, impRanges)).ToList(),
            Explicits = desc.StockExplicits.Select(l => MapNativeLine(l, disExp, expRanges)).ToList(),
            AddedImplicits = (ov.AddedImplicits ?? []).Select(MapAddedLine).ToList(),
            AddedExplicits = (ov.AddedExplicits ?? []).Select(MapAddedLine).ToList(),
        };
    }

    sealed record UniqueSaveRequest(string Key, UniqueOverride? Override);
    sealed record UniqueResetRequest(string Key);
    sealed record ModFormatRequest(string ModId, List<UniqueStatRange>? Ranges);
}
