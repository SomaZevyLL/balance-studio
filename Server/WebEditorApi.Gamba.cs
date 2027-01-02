using System.Globalization;
using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    sealed record GamblePriceRequest(bool? PriceByCharacterLevel);

    async Task<bool> TryHandleGambaApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (path == "/api/gamba/price-level" && method is "GET" or "POST")
        {
            if (method == "POST")
            {
                var req = await ReadJsonAsync<GamblePriceRequest>(ctx);
                if (req?.PriceByCharacterLevel is not bool enabled)
                {
                    await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid_price_level" });
                    return true;
                }
                _state.UpdateGamba(cur => cur with { PriceByCharacterLevel = enabled });
            }
            await WriteJsonAsync(ctx, 200, new { Ok = true, _state.Current.Gamba.PriceByCharacterLevel, Version = _state.Version });
            return true;
        }

        if (method == "GET" && path == "/api/gamba/config")
        {
            var cfg = _state.Current.Gamba;
            await WriteJsonAsync(ctx, 200, new
            {
                Version = _state.Version,
                Config = cfg,
                StackedDeckInterceptSupported = true,
                ValdoInterceptSupported = true,
                DefaultChancePct = ChanceGambaConfig.ServerChancePct,
                DefaultValdoMapModsMin = ValdoGambaConfig.DefaultMapModsMin,
                DefaultValdoMapModsMax = ValdoGambaConfig.DefaultMapModsMax,
                DefaultValdoVoidChancePct = ValdoGambaConfig.DefaultVoidMapChancePct,
                PoolWeightCap = LootCatalogBridge.EffectiveUniquePoolWeightCapSafe(),
                AncientMinLevel = UniqueCatalog.AncientOrbMinimumItemLevel,
                Counts = new
                {
                    ChanceUniques = _gambaCatalog.ChanceUniques.Count,
                    ChanceBases = _gambaCatalog.ChanceBases.Count,
                    AncientUniques = _gambaCatalog.AncientUniques.Count,
                    AncientGroups = _gambaCatalog.AncientGroups.Count,
                    VoidbornUniques = _gambaCatalog.VoidbornUniques.Count,
                    StackedCards = _gambaCatalog.StackedCards.Count,
                    ValdoRewards = _gambaCatalog.ValdoRewards.Count,
                    ValdoOutcomes = _gambaCatalog.ValdoOutcomes.Count,
                    ValdoMapMods = _gambaCatalog.ValdoMapMods.Count,
                },
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/gamba/save")
        {
            var req = await ReadJsonAsync<GambaBalanceConfig>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            _state.UpdateGamba(cur => cur.WithForm(req));
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = _state.Current.Gamba,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/gamba/reset")
        {
            _state.ResetAllGamba();
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = _state.Current.Gamba,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/gamba/tier-preview")
        {
            static double ParseD(string? s, double def) =>
                double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && double.IsFinite(v) ? v : def;

            double chanceMax = ParseD(ctx.Request.QueryString["chance"], 0.02);
            double ancientMax = ParseD(ctx.Request.QueryString["ancient"], 0.02);
            double voidbornMax = ParseD(ctx.Request.QueryString["voidborn"], 0.05);
            double stackedMax = ParseD(ctx.Request.QueryString["stacked"], 100.0);
            double valdoMax = ParseD(ctx.Request.QueryString["valdo"], ValdoGambaConfig.DefaultRareThreshold);

            var chList = _gambaCatalog.ChanceUniques
                .Where(u => u.BaseWeight > 0 && u.BaseWeight <= chanceMax)
                .OrderBy(u => u.BaseWeight).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var ancList = _gambaCatalog.AncientUniques
                .Where(u => u.BaseWeight > 0 && u.BaseWeight <= ancientMax)
                .OrderBy(u => u.BaseWeight).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var vbList = _gambaCatalog.VoidbornUniques
                .Where(u => u.TotalBaseWeight > 0 && u.TotalBaseWeight <= voidbornMax)
                .OrderBy(u => u.TotalBaseWeight).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var sdList = _gambaCatalog.StackedCards
                .Where(c => c.BaseWeight > 0 && c.BaseWeight <= stackedMax)
                .OrderBy(c => c.BaseWeight).ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var vdList = _gambaCatalog.ValdoRewards
                .Where(r => r.TotalBaseWeight > 0 && r.TotalBaseWeight <= valdoMax)
                .OrderBy(r => r.TotalBaseWeight).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            await WriteJsonAsync(ctx, 200, new
            {
                Chance = new { Count = chList.Count, Samples = chList.Take(6).Select(x => x.Name).ToList() },
                Ancient = new { Count = ancList.Count, Samples = ancList.Take(6).Select(x => x.Name).ToList() },
                Voidborn = new { Count = vbList.Count, Samples = vbList.Take(6).Select(x => x.Name).ToList() },
                Stacked = new { Count = sdList.Count, Samples = sdList.Take(6).Select(x => x.Name).ToList() },
                Valdo = new { Count = vdList.Count, Samples = vdList.Take(6).Select(x => x.Name).ToList() },
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/gamba/catalog")
        {
            string sub = (ctx.Request.QueryString["sub"] ?? "chance").Trim().ToLowerInvariant();
            string q = (ctx.Request.QueryString["q"] ?? "").Trim();
            bool onlyMod = string.Equals(ctx.Request.QueryString["onlyMod"], "1", StringComparison.Ordinal)
                || string.Equals(ctx.Request.QueryString["onlyMod"], "true", StringComparison.OrdinalIgnoreCase);
            string sort = (ctx.Request.QueryString["sort"] ?? "rare").Trim().ToLowerInvariant();
            int limit = int.TryParse(ctx.Request.QueryString["limit"], out int parsed) ? Math.Clamp(parsed, 1, 300) : 120;

            var snap = _state.Current;
            var gamba = snap.Gamba;
            var loot = snap.Loot;

            if (sub is "chance" or "ancient")
            {
                bool isChance = sub == "chance";
                var source = isChance ? _gambaCatalog.ChanceUniques : _gambaCatalog.AncientUniques;
                var map = isChance ? gamba.Chance.UniqueWeights : gamba.Ancient.UniqueWeights;

                var filtered = source.Where(u =>
                {
                    bool mod = map.ContainsKey(u.NameKey);
                    if (onlyMod && !mod) return false;
                    if (q.Length > 0
                        && !u.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !u.BaseName.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !u.ItemClass.Contains(q, StringComparison.OrdinalIgnoreCase))
                        return false;
                    return true;
                });

                filtered = sort switch
                {
                    "common" => filtered.OrderByDescending(u => u.BaseWeight).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
                    "alpha" => filtered.OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
                    "modified" => filtered.OrderByDescending(u => map.ContainsKey(u.NameKey)).ThenBy(u => u.BaseWeight).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
                    _ => filtered.OrderBy(u => u.BaseWeight).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
                };

                var list = filtered.ToList();
                var items = list.Take(limit).Select(u =>
                {
                    bool hasOv = map.TryGetValue(u.NameKey, out double factor);
                    double eff = isChance
                        ? _gambaCatalog.EffectiveChanceWeight(u.Name, gamba.Chance, loot)
                        : _gambaCatalog.EffectiveAncientWeight(u.Name, gamba.Ancient, loot);
                    return new
                    {
                        Key = u.NameKey,
                        u.Name,
                        Sub = $"{u.BaseName} · {u.ItemClass} ({u.Width}×{u.Height}, ilvl {u.MinDropLevel}+)",
                        u.BaseWeight,
                        EffectiveWeight = Math.Round(eff, 6),
                        Modified = hasOv,
                        Factor = hasOv ? factor : 1.0,
                    };
                }).ToList();

                await WriteJsonAsync(ctx, 200, new { Sub = sub, Total = list.Count, Items = items }).ConfigureAwait(false);
                return true;
            }

            if (sub == "voidborn")
            {
                var map = gamba.Voidborn.UniqueWeights;
                var filtered = _gambaCatalog.VoidbornUniques.Where(u =>
                {
                    bool mod = map.ContainsKey(u.Name);
                    if (onlyMod && !mod) return false;
                    if (q.Length > 0 && !u.Name.Contains(q, StringComparison.OrdinalIgnoreCase))
                        return false;
                    return true;
                });

                filtered = sort switch
                {
                    "common" => filtered.OrderByDescending(u => u.TotalBaseWeight).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
                    "alpha" => filtered.OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
                    "modified" => filtered.OrderByDescending(u => map.ContainsKey(u.Name)).ThenBy(u => u.TotalBaseWeight).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
                    _ => filtered.OrderBy(u => u.TotalBaseWeight).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
                };

                var list = filtered.ToList();
                var items = list.Take(limit).Select(u =>
                {
                    bool hasOv = map.TryGetValue(u.Name, out double factor);
                    double eff = u.TotalBaseWeight * _gambaCatalog.EffectiveVoidbornMultiplier(u, gamba.Voidborn);
                    return new
                    {
                        Key = u.Name,
                        u.Name,
                        Sub = $"Foil variants: {u.Foils.Count}",
                        BaseWeight = u.TotalBaseWeight,
                        EffectiveWeight = Math.Round(eff, 6),
                        Modified = hasOv,
                        Factor = hasOv ? factor : 1.0,
                    };
                }).ToList();

                await WriteJsonAsync(ctx, 200, new { Sub = sub, Total = list.Count, Items = items }).ConfigureAwait(false);
                return true;
            }

            if (sub == "stacked")
            {
                var map = gamba.StackedDeck.CardWeights;
                var filtered = _gambaCatalog.StackedCards.Where(c =>
                {
                    if (c.BaseWeight <= 0) return false;
                    bool mod = map.ContainsKey(c.Id);
                    if (onlyMod && !mod) return false;
                    if (q.Length > 0
                        && !c.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !c.Id.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && (string.IsNullOrEmpty(c.DropSourceSummary) || !c.DropSourceSummary.Contains(q, StringComparison.OrdinalIgnoreCase)))
                        return false;
                    return true;
                });

                filtered = sort switch
                {
                    "common" => filtered.OrderByDescending(c => c.BaseWeight).ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase),
                    "alpha" => filtered.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase),
                    "modified" => filtered.OrderByDescending(c => map.ContainsKey(c.Id)).ThenBy(c => c.BaseWeight).ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase),
                    _ => filtered.OrderBy(c => c.BaseWeight).ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase),
                };

                var list = filtered.ToList();
                var items = list.Take(limit).Select(c =>
                {
                    bool hasOv = map.TryGetValue(c.Id, out double factor);
                    double eff = _gambaCatalog.EffectiveStackedCardWeight(c, gamba.StackedDeck, loot);
                    return new
                    {
                        Key = c.Id,
                        c.Name,
                        Sub = $"ilvl {c.DropLevel}+",
                        c.BaseWeight,
                        EffectiveWeight = eff,
                        c.DropScope,
                        c.DropSourceSummary,
                        Modified = hasOv,
                        Factor = hasOv ? factor : 1.0,
                    };
                }).ToList();

                await WriteJsonAsync(ctx, 200, new { Sub = sub, Total = list.Count, Items = items }).ConfigureAwait(false);
                return true;
            }

            if (sub == "valdo")
            {
                var map = gamba.Valdo.RewardWeights;
                var filtered = _gambaCatalog.ValdoRewards.Where(r =>
                {
                    bool mod = map.ContainsKey(r.Name);
                    if (onlyMod && !mod) return false;
                    if (q.Length > 0 && !r.Name.Contains(q, StringComparison.OrdinalIgnoreCase))
                        return false;
                    return true;
                });

                filtered = sort switch
                {
                    "common" => filtered.OrderByDescending(r => r.TotalBaseWeight).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase),
                    "alpha" => filtered.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase),
                    "modified" => filtered.OrderByDescending(r => map.ContainsKey(r.Name)).ThenBy(r => r.TotalBaseWeight).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase),
                    _ => filtered.OrderBy(r => r.TotalBaseWeight).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase),
                };

                var list = filtered.ToList();
                var items = list.Take(limit).Select(r =>
                {
                    bool hasOv = map.TryGetValue(r.Name, out double factor);
                    double eff = _gambaCatalog.EffectiveValdoRewardWeight(r, gamba.Valdo, loot);
                    return new
                    {
                        Key = r.Name,
                        r.Name,
                        Sub = $"Maps: {r.MapCount}",
                        BaseWeight = r.TotalBaseWeight,
                        EffectiveWeight = Math.Round(eff, 6),
                        Modified = hasOv,
                        Factor = hasOv ? factor : 1.0,
                    };
                }).ToList();

                await WriteJsonAsync(ctx, 200, new { Sub = sub, Total = list.Count, Items = items }).ConfigureAwait(false);
                return true;
            }

            if (sub == "valdo_mod")
            {
                var map = gamba.Valdo.MapModWeights;
                var filtered = _gambaCatalog.ValdoMapMods.Where(m =>
                {
                    bool mod = map.ContainsKey(m.ModId);
                    if (onlyMod && !mod) return false;
                    if (q.Length > 0
                        && !m.Label.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !m.ModId.Contains(q, StringComparison.OrdinalIgnoreCase))
                        return false;
                    return true;
                });

                filtered = sort switch
                {
                    "modified" => filtered.OrderByDescending(m => map.ContainsKey(m.ModId)).ThenBy(m => m.Label, StringComparer.OrdinalIgnoreCase),
                    _ => filtered.OrderBy(m => m.Label, StringComparer.OrdinalIgnoreCase),
                };

                var list = filtered.ToList();
                var items = list.Take(limit).Select(m =>
                {
                    bool hasOv = map.TryGetValue(m.ModId, out double factor);
                    int eff = _gambaCatalog.EffectiveValdoMapModWeight(m, gamba.Valdo);
                    return new
                    {
                        Key = m.ModId,
                        Name = m.Label,
                        Sub = m.ModId,
                        BaseWeight = (double)m.BaseWeight,
                        EffectiveWeight = (double)eff,
                        Modified = hasOv,
                        Factor = hasOv ? factor : 1.0,
                    };
                }).ToList();

                await WriteJsonAsync(ctx, 200, new { Sub = sub, Total = list.Count, Items = items }).ConfigureAwait(false);
                return true;
            }

            await WriteJsonAsync(ctx, 400, new { Error = "Unknown gamba subtab" }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/gamba/item/save")
        {
            var req = await ReadJsonAsync<GambaItemWeightRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Sub) || string.IsNullOrWhiteSpace(req.Key))
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }

            bool valid = req.Sub.ToLowerInvariant() switch
            {
                "chance" => _gambaCatalog.ChanceUniqueByKey(req.Key) is not null,
                "ancient" => _gambaCatalog.AncientUniqueByKey(req.Key) is not null,
                "voidborn" => _gambaCatalog.VoidbornByName(req.Key) is not null,
                "stacked" => _gambaCatalog.StackedCardById(req.Key) is not null,
                "valdo" => _gambaCatalog.ValdoRewardByName(req.Key) is not null,
                "valdo_mod" => _gambaCatalog.ValdoMapModById(req.Key) is not null,
                _ => false,
            };
            if (!valid || req.Factor is < 0 or > 1_000_000)
            {
                await WriteJsonAsync(ctx, 400, new { Code = "invalid_weight" }).ConfigureAwait(false);
                return true;
            }
            _state.SetGambaItemWeight(req.Sub, req.Key, req.Factor);
            var g = _state.Current.Gamba;
            double saved = 1.0;
            bool modified = false;
            switch (req.Sub.ToLowerInvariant())
            {
                case "chance":
                    modified = g.Chance.UniqueWeights.TryGetValue(UniqueCatalog.NameKey(req.Key), out saved);
                    break;
                case "ancient":
                    modified = g.Ancient.UniqueWeights.TryGetValue(UniqueCatalog.NameKey(req.Key), out saved);
                    break;
                case "voidborn":
                    modified = g.Voidborn.UniqueWeights.TryGetValue(req.Key.Trim(), out saved);
                    break;
                case "stacked":
                    modified = g.StackedDeck.CardWeights.TryGetValue(req.Key.Trim(), out saved);
                    break;
                case "valdo":
                    modified = g.Valdo.RewardWeights.TryGetValue(req.Key.Trim(), out saved);
                    break;
                case "valdo_mod":
                    modified = g.Valdo.MapModWeights.TryGetValue(req.Key.Trim(), out saved);
                    break;
            }

            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Key = req.Key,
                Factor = modified ? saved : 1.0,
                Modified = modified,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/gamba/copy-from-loot")
        {
            var req = await ReadJsonAsync<GambaCopyRequest>(ctx).ConfigureAwait(false);
            string sub = (req?.Sub ?? "").Trim().ToLowerInvariant();
            var snap = _state.Current;
            var loot = snap.Loot;
            int copied = 0;

            if (sub is "chance" or "ancient")
            {
                var nextMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                foreach (var u in _lootCatalog.Uniques)
                {
                    if (loot.UniqueWeights.TryGetValue(u.Key, out var uw) && uw.GlobalFactor is double gf && Math.Abs(gf - 1.0) > 1e-6)
                    {
                        string nk = UniqueCatalog.NameKey(u.Name);
                        bool valid = sub == "chance"
                            ? _gambaCatalog.ChanceUniqueByKey(nk) is not null
                            : _gambaCatalog.AncientUniqueByKey(nk) is not null;
                        if (valid)
                        {
                            nextMap[nk] = gf;
                            copied++;
                        }
                    }
                }
                _state.UpdateGamba(cur => sub == "chance"
                    ? cur with { Chance = cur.Chance with { UniqueWeights = nextMap } }
                    : cur with { Ancient = cur.Ancient with { UniqueWeights = nextMap } });
            }
            else if (sub == "voidborn")
            {
                var nextMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                var lootByName = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                foreach (var u in _lootCatalog.Uniques)
                {
                    if (loot.UniqueWeights.TryGetValue(u.Key, out var uw) && uw.GlobalFactor is double gf && Math.Abs(gf - 1.0) > 1e-6)
                        lootByName[UniqueCatalog.NameKey(u.Name)] = gf;
                }
                foreach (var vb in _gambaCatalog.VoidbornUniques)
                {
                    if (lootByName.TryGetValue(UniqueCatalog.NameKey(vb.Name), out double gf))
                    {
                        nextMap[vb.Name] = gf;
                        copied++;
                    }
                }
                _state.UpdateGamba(cur => cur with { Voidborn = cur.Voidborn with { UniqueWeights = nextMap } });
            }
            else if (sub == "stacked")
            {
                var nextMap = new Dictionary<string, double>(StringComparer.Ordinal);
                foreach (var c in _gambaCatalog.StackedCards)
                {
                    if (loot.ItemWeights.TryGetValue(c.Id, out double f) && Math.Abs(f - 1.0) > 1e-6)
                    {
                        nextMap[c.Id] = f;
                        copied++;
                    }
                }
                _state.UpdateGamba(cur => cur with { StackedDeck = cur.StackedDeck with { CardWeights = nextMap } });
            }
            else if (sub == "valdo")
            {
                var nextMap = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                var lootByName = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                foreach (var u in _lootCatalog.Uniques)
                {
                    if (loot.UniqueWeights.TryGetValue(u.Key, out var uw) && uw.GlobalFactor is double gf && Math.Abs(gf - 1.0) > 1e-6)
                        lootByName[UniqueCatalog.NameKey(u.Name)] = gf;
                }
                foreach (var r in _gambaCatalog.ValdoRewards)
                {
                    string baseName = GambaCatalogBridge.BaseValdoRewardName(r.Name);
                    if (lootByName.TryGetValue(UniqueCatalog.NameKey(baseName), out double gf))
                    {
                        nextMap[r.Name] = gf;
                        copied++;
                    }
                }
                _state.UpdateGamba(cur => cur with { Valdo = cur.Valdo with { RewardWeights = nextMap } });
            }
            else
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Unknown subtab" }).ConfigureAwait(false);
                return true;
            }

            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Copied = copied,
                Version = _state.Version,
                Config = _state.Current.Gamba,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/gamba/sim-options")
        {
            await WriteJsonAsync(ctx, 200, new
            {
                ChanceBases = _gambaCatalog.ChanceBases.Select(b => new
                {
                    b.BaseTypeId,
                    b.BaseName,
                    b.ItemClass,
                    b.UniqueNames,
                    b.StockTotalWeight,
                }).ToList(),
                AncientGroups = _gambaCatalog.AncientGroups.Select(g => new
                {
                    g.GroupKey,
                    g.ItemClass,
                    g.Width,
                    g.Height,
                    g.UniqueCount,
                }).ToList(),
                AncientNames = _gambaCatalog.AncientUniques
                    .OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(u => u.Name)
                    .ToList(),
                VoidbornNames = _gambaCatalog.VoidbornUniques
                    .OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(u => u.Name)
                    .ToList(),
                StackedCards = _gambaCatalog.StackedCards
                    .Where(c => c.BaseWeight > 0)
                    .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(c => new { c.Id, c.Name, c.BaseWeight })
                    .ToList(),
                ValdoNames = _gambaCatalog.ValdoRewards
                    .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(r => r.Name)
                    .ToList(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/gamba/simulate")
        {
            var req = await ReadJsonAsync<GambaSimulateRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Mode))
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid simulation request" }).ConfigureAwait(false);
                return true;
            }

            var snap = _state.Current;
            var activeGamba = snap.Gamba;
            // Allow simulating unsaved form edits passed in req.Config while preserving saved per-item maps if omitted
            var simGamba = req.Config is null ? activeGamba
                : BalanceStudioState.NormalizeGamba(activeGamba.WithForm(req.Config, preview: true));
            int rolls = req.Rolls is > 0 ? Math.Clamp(req.Rolls.Value, 100, 100_000) : 10_000;
            GambaSimResult result = req.Mode.Trim().ToLowerInvariant() switch
            {
                "chance" => _gambaCatalog.SimulateChance(simGamba, snap.Loot, req.BaseTypeId ?? "", req.TargetName, rolls),
                "ancient" => _gambaCatalog.SimulateAncient(simGamba, snap.Loot, req.ItemClass ?? "Belt", req.Width ?? 2, req.Height ?? 1, req.Ilvl ?? 84, req.TargetName, rolls, req.SourceName),
                "voidborn" => _gambaCatalog.SimulateVoidborn(simGamba, req.TargetName, rolls),
                "stacked" => _gambaCatalog.SimulateStackedDeck(simGamba, snap.Loot, req.TargetName, rolls),
                "valdo" => _gambaCatalog.SimulateValdo(simGamba, snap.Loot, req.TargetName, rolls),
                _ => new GambaSimResult(req.Mode, rolls, 0, 0, 0, null, 0, 0, 0, 0, [], [], "Unknown simulation mode"),
            };

            await WriteJsonAsync(ctx, 200, result).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    sealed record GambaItemWeightRequest(string Sub, string Key, double? Factor);
    sealed record GambaCopyRequest(string Sub);
    sealed record GambaSimulateRequest(
        string Mode,
        int? Rolls,
        string? BaseTypeId,
        string? ItemClass,
        int? Width,
        int? Height,
        int? Ilvl,
        string? TargetName,
        GambaBalanceConfig? Config,
        string? SourceName = null);
}
