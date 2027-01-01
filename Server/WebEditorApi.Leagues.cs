using System.Globalization;
using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    sealed record MapStatSearchItem(uint StatId, string StatKey);
    static List<MapStatSearchItem>? _cachedMapStats;
    static readonly object MapStatsCacheLock = new();

    static List<MapStatSearchItem> GetSearchableMapStats()
    {
        if (_cachedMapStats is { } cached) return cached;
        lock (MapStatsCacheLock)
        {
            if (_cachedMapStats is not null) return _cachedMapStats;
            var list = new List<MapStatSearchItem>(2048);
            var names = Program.Stats.Names;
            for (int i = 0; i < names.Count; i++)
            {
                string key = names[i];
                if (string.IsNullOrEmpty(key)) continue;
                if (key.StartsWith("map_", StringComparison.OrdinalIgnoreCase)
                    || key.Contains("_map_", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("ritual_", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("blight_", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("harvest_", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("delirium_", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("expedition_", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("legion_", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("abyss_", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("breach_", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("ultimatum_", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("heist_", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("deepwater_", StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(new MapStatSearchItem((uint)(i + 1), key));
                }
            }
            _cachedMapStats = list;
            return list;
        }
    }

    async Task<bool> TryHandleLeaguesApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/leagues/state")
        {
            await WriteJsonAsync(ctx, 200, BuildLeaguesStatePayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/leagues/save")
        {
            var req = await ReadJsonAsync<LeagueMechanicsConfig>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            if (_v14Engine?.Tempest is { } activeTempest && activeTempest.ConflictsWith(req, out uint conflictStat))
            {
                await WriteJsonAsync(ctx, 409, new
                {
                    Ok = false,
                    Code = "conflict",
                    Error = $"CustomMapStats stat #{conflictStat} conflicts with active Tempest settings.",
                }).ConfigureAwait(false);
                return true;
            }
            _state.SetLeaguesConfig(req);
            if (!_leaguesEngine.IsRegistered) _leaguesEngine.SyncAll();
            await WriteJsonAsync(ctx, 200, new { Ok = true, State = BuildLeaguesStatePayload() }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/leagues/reset")
        {
            _state.ResetAllLeagues();
            if (!_leaguesEngine.IsRegistered) _leaguesEngine.SyncAll();
            await WriteJsonAsync(ctx, 200, new { Ok = true, State = BuildLeaguesStatePayload() }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/leagues/stats/search")
        {
            string q = (ctx.Request.QueryString["q"] ?? "").Trim();
            int limit = int.TryParse(ctx.Request.QueryString["limit"], out int lim) ? Math.Clamp(lim, 1, 200) : 60;
            var all = GetSearchableMapStats();
            IEnumerable<MapStatSearchItem> matched = all;
            if (q.Length > 0)
            {
                if (uint.TryParse(q, out uint numId))
                {
                    matched = all.Where(s => s.StatId == numId || s.StatKey.Contains(q, StringComparison.OrdinalIgnoreCase));
                }
                else
                {
                    var tokens = q.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    matched = all.Where(s => tokens.All(tok => s.StatKey.Contains(tok, StringComparison.OrdinalIgnoreCase)));
                }
            }
            var items = matched.Take(limit).Select(s => new { s.StatId, s.StatKey }).ToList();
            await WriteJsonAsync(ctx, 200, new { Total = all.Count, Items = items }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    object BuildLeaguesStatePayload()
    {
        var cfg = _state.Current.Leagues;
        return new
        {
            Config = cfg,
            ActiveCount = CountActiveLeagueChanges(cfg),
            ActiveGroupsCount = CountActiveLeagueGroups(cfg),
            Groups = LeagueStatCatalog.Groups.Select(g => new
            {
                g.Id,
                g.Subtab,
                g.NameRu,
                g.NameEn,
                g.DescRu,
                g.DescEn,
            }),
            Params = LeagueStatCatalog.Params.Select(p => new
            {
                p.Key,
                p.GroupId,
                p.NameRu,
                p.NameEn,
                p.HintRu,
                p.HintEn,
                Mechanism = p.Mechanism.ToString(),
                p.StatId,
                StatName = p.StatId != 0 ? Program.Stats.Name(p.StatId) : null,
                p.SettingKey,
                p.ControlType,
                p.DefaultValue,
                p.Min,
                p.Max,
                p.Step,
                p.Unit,
                p.BaseRu,
                p.BaseEn,
                p.Subgroup,
            }),
            WombgiftCatalog = WombgiftDropConfig.Catalog.Select(w => new
            {
                w.Key,
                w.BaseItemId,
                w.NameRu,
                w.NameEn,
                w.VanillaWeight,
                w.DropLevel,
            }),
        };
    }

    static int CountActiveLeagueChanges(LeagueMechanicsConfig cfg)
    {
        if (!cfg.Enabled) return 0;
        int n = 0;
        if (cfg.Values is not null)
        {
            foreach (var (k, v) in cfg.Values)
                if (LeagueStatCatalog.ByKey.TryGetValue(k, out var desc) && !LeagueStatCatalog.IsDefault(desc, v))
                    n++;
        }
        if (cfg.CustomMapStats is not null)
            n += cfg.CustomMapStats.Count(x => x.StatId != 0 && x.Value != 0);
        if (cfg.Wombgifts is not null)
            n += cfg.Wombgifts.ActiveChangeCount;
        return n;
    }

    static int CountActiveLeagueGroups(LeagueMechanicsConfig cfg)
    {
        if (!cfg.Enabled) return 0;
        var groups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (cfg.Values is not null)
        {
            foreach (var (k, v) in cfg.Values)
                if (LeagueStatCatalog.ByKey.TryGetValue(k, out var desc) && !LeagueStatCatalog.IsDefault(desc, v))
                    groups.Add(desc.GroupId);
        }
        if (cfg.Wombgifts is { IsDefault: false })
            groups.Add("breach");
        if (cfg.CustomMapStats is { Count: > 0 } && cfg.CustomMapStats.Any(x => x.StatId != 0 && x.Value != 0))
            groups.Add("custom_map_stats");
        return groups.Count;
    }

    static string FormatLeagueValue(LeagueParamDescriptor p, double val, bool ru)
    {
        if (p.ControlType == "toggle")
            return val >= 0.5 ? (ru ? "ВКЛ" : "ON") : (ru ? "ВЫКЛ" : "OFF");

        if (p.Key.Equals("harb_full", StringComparison.OrdinalIgnoreCase))
        {
            int rank = Math.Clamp((int)Math.Round(val), 0, 3);
            int pct = Math.Min(75, 25 * rank);
            return $"{pct}% ({(ru ? "ранг" : "rank")} {rank})";
        }

        string num = Math.Abs(val - Math.Round(val)) < 1e-6
            ? ((long)Math.Round(val)).ToString(CultureInfo.InvariantCulture)
            : val.ToString("0.##", CultureInfo.InvariantCulture);

        if (p.Unit == "×")
            return $"×{num}";
        if (p.Unit == "s")
            return ru ? $"{num} с" : $"{num} s";
        if (p.Unit == "%")
            return (val > 0 && p.DefaultValue == 0 ? "+" : "") + num + "%";
        return (val > 0 && p.DefaultValue == 0 ? "+" : "") + num;
    }

    object BuildPortalLeaguesPayload()
    {
        var cfg = _state.Current.Leagues;
        if (!cfg.AnyActive)
        {
            return new
            {
                Enabled = false,
                HasChanges = false,
                ApplyToNonAtlasMaps = false,
                ActiveGroupsCount = 0,
                ActiveParamsCount = 0,
                Groups = Array.Empty<object>(),
                CustomMapStats = Array.Empty<object>(),
            };
        }

        var groupsOut = new List<object>();
        int totalParams = 0;

        foreach (var grp in LeagueStatCatalog.Groups)
        {
            var items = new List<object>();
            foreach (var p in LeagueStatCatalog.Params)
            {
                if (!string.Equals(p.GroupId, grp.Id, StringComparison.OrdinalIgnoreCase)) continue;
                double val = cfg.GetValue(p.Key, p.DefaultValue);
                if (LeagueStatCatalog.IsDefault(p, val)) continue;
                totalParams++;
                items.Add(new
                {
                    p.Key,
                    p.NameRu,
                    p.NameEn,
                    p.ControlType,
                    p.Unit,
                    Value = val,
                    DefaultValue = p.DefaultValue,
                    FormattedRu = FormatLeagueValue(p, val, true),
                    FormattedEn = FormatLeagueValue(p, val, false),
                    Mechanism = p.Mechanism.ToString(),
                    p.Subgroup,
                });
            }

            if (string.Equals(grp.Id, "breach", StringComparison.OrdinalIgnoreCase) && cfg.Wombgifts is { IsDefault: false } wg)
            {
                if (wg.ReplaceAncient)
                {
                    totalParams++;
                    items.Add(new
                    {
                        Key = "breach_wombgift_replace_ancient", NameRu = "Wombgift · замена гарантированного Ancient",
                        NameEn = "Wombgift · replace guaranteed Ancient", ControlType = "toggle", Unit = "",
                        Value = 1.0, DefaultValue = 0.0, FormattedRu = "ВКЛ", FormattedEn = "ON", Mechanism = "WombgiftEngine"
                    });
                }
                if (wg.IgnoreDropLevel)
                {
                    totalParams++;
                    items.Add(new
                    {
                        Key = "breach_wombgift_ignore_level",
                        NameRu = "Wombgift · игнорировать уровень при замене",
                        NameEn = "Wombgift · ignore level for replacements",
                        ControlType = "toggle",
                        Unit = "",
                        Value = 1.0,
                        DefaultValue = 0.0,
                        FormattedRu = "ВКЛ",
                        FormattedEn = "ON",
                        Mechanism = "WombgiftEngine",
                    });
                }
                foreach (var w in WombgiftDropConfig.Catalog)
                {
                    double weight = wg.GetWeight(w.Key);
                    if (Math.Abs(weight - w.VanillaWeight) > 1e-6)
                    {
                        totalParams++;
                        string wNum = weight.ToString("0.##", CultureInfo.InvariantCulture);
                        items.Add(new
                        {
                            Key = $"breach_wombgift_weight_{w.Key}",
                            NameRu = $"Вес {w.NameRu}",
                            NameEn = $"{w.NameEn} weight",
                            ControlType = "number",
                            Unit = "",
                            Value = weight,
                            DefaultValue = w.VanillaWeight,
                            FormattedRu = weight <= 0 ? "0 (ВЫКЛ)" : wNum,
                            FormattedEn = weight <= 0 ? "0 (OFF)" : wNum,
                            Mechanism = "WombgiftEngine",
                        });
                    }
                    double mult = wg.GetMultiplier(w.Key);
                    if (Math.Abs(mult - 1.0) > 1e-6)
                    {
                        totalParams++;
                        string mNum = mult.ToString("0.##", CultureInfo.InvariantCulture);
                        items.Add(new
                        {
                            Key = $"breach_wombgift_mult_{w.Key}",
                            NameRu = $"Множитель {w.NameRu}",
                            NameEn = $"{w.NameEn} multiplier",
                            ControlType = "number",
                            Unit = "×",
                            Value = mult,
                            DefaultValue = 1.0,
                            FormattedRu = mult <= 0 ? "×0 (ВЫКЛ)" : $"×{mNum}",
                            FormattedEn = mult <= 0 ? "×0 (OFF)" : $"×{mNum}",
                            Mechanism = "WombgiftEngine",
                        });
                    }
                }
            }

            if (items.Count > 0)
            {
                groupsOut.Add(new
                {
                    grp.Id,
                    grp.Subtab,
                    grp.NameRu,
                    grp.NameEn,
                    grp.DescRu,
                    grp.DescEn,
                    Items = items,
                });
            }
        }

        var customOut = (cfg.CustomMapStats ?? [])
            .Where(x => x.StatId != 0 && x.Value != 0)
            .Select(x => new
            {
                x.StatId,
                StatKey = string.IsNullOrWhiteSpace(x.StatKey) ? Program.Stats.Name(x.StatId) : x.StatKey,
                x.Value,
                x.Comment,
            })
            .ToList();
        totalParams += customOut.Count;

        return new
        {
            Enabled = cfg.Enabled,
            HasChanges = totalParams > 0,
            cfg.ApplyToNonAtlasMaps,
            ActiveGroupsCount = groupsOut.Count + (customOut.Count > 0 ? 1 : 0),
            ActiveParamsCount = totalParams,
            Groups = groupsOut,
            CustomMapStats = customOut,
        };
    }

    static void AppendLeaguesPatchNotes(List<string> lines, BalanceSnapshot snap, bool ru)
    {
        var cfg = snap.Leagues;
        if (!cfg.AnyActive) return;

        var sectionLines = new List<string>();
        foreach (var grp in LeagueStatCatalog.Groups)
        {
            var items = new List<string>();
            foreach (var p in LeagueStatCatalog.Params)
            {
                if (!string.Equals(p.GroupId, grp.Id, StringComparison.OrdinalIgnoreCase)) continue;
                double val = cfg.GetValue(p.Key, p.DefaultValue);
                if (LeagueStatCatalog.IsDefault(p, val)) continue;
                string label = ru ? p.NameRu : p.NameEn;
                items.Add($"{label}: {FormatLeagueValue(p, val, ru)}");
            }
            if (string.Equals(grp.Id, "breach", StringComparison.OrdinalIgnoreCase) && cfg.Wombgifts is { IsDefault: false } wg)
            {
                if (wg.ReplaceAncient) items.Add(ru ? "Wombgift · замена Ancient разрешена" : "Wombgift · Ancient replacement enabled");
                if (wg.IgnoreDropLevel)
                    items.Add(ru ? "Wombgift · игнорировать уровень при замене: ВКЛ" : "Wombgift · ignore level for replacements: ON");
                foreach (var w in WombgiftDropConfig.Catalog)
                {
                    double weight = wg.GetWeight(w.Key);
                    if (Math.Abs(weight - w.VanillaWeight) > 1e-6)
                    {
                        string wTxt = weight <= 0 ? (ru ? "0 (ВЫКЛ)" : "0 (OFF)") : weight.ToString("0.##", CultureInfo.InvariantCulture);
                        items.Add(ru ? $"Вес {w.NameRu}: {wTxt}" : $"{w.NameEn} weight: {wTxt}");
                    }
                    double mult = wg.GetMultiplier(w.Key);
                    if (Math.Abs(mult - 1.0) > 1e-6)
                    {
                        string mTxt = mult <= 0 ? (ru ? "×0 (ВЫКЛ)" : "×0 (OFF)") : $"×{mult.ToString("0.##", CultureInfo.InvariantCulture)}";
                        items.Add(ru ? $"Множитель {w.NameRu}: {mTxt}" : $"{w.NameEn} multiplier: {mTxt}");
                    }
                }
            }
            if (items.Count > 0)
                sectionLines.Add($"- {(ru ? grp.NameRu : grp.NameEn)}: {string.Join("; ", items)}");
        }

        var custom = (cfg.CustomMapStats ?? []).Where(x => x.StatId != 0 && x.Value != 0).ToList();
        if (custom.Count > 0)
        {
            var cItems = custom.Select(x =>
            {
                string key = string.IsNullOrWhiteSpace(x.StatKey) ? Program.Stats.Name(x.StatId) : x.StatKey;
                string note = string.IsNullOrWhiteSpace(x.Comment) ? "" : $" ({x.Comment})";
                return $"{key} {(x.Value > 0 ? "+" : "")}{x.Value}{note}";
            });
            sectionLines.Add($"- {(ru ? "Доп. статы карт" : "Custom Map Stats")}: {string.Join("; ", cItems)}");
        }

        if (sectionLines.Count == 0) return;
        lines.Add("");
        lines.Add(ru ? "=== Лиговые механики ===" : "=== League Mechanics ===");
        if (cfg.ApplyToNonAtlasMaps)
            lines.Add(ru ? "• Применяется также к не-Атласным картам." : "• Also applies to non-Atlas maps.");
        lines.AddRange(sectionLines);
    }
}
