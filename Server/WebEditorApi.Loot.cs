using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    readonly SemaphoreSlim _simulationGate = new(1, 1);

    sealed record LootBatch(LootBalanceConfig? Config, LootItemWeightRequest[]? Items,
        LootUniqueWeightRequest[]? Uniques, BossRequest[]? Bosses, string? LootStamp, string? CommitId);
    sealed record LootReceipt(string Stamp, string Id);
    volatile LootReceipt? _lastLootReceipt;

    // A QoL edit lives in this same file but is owned by another form. It neither
    // invalidates an open Loot draft nor gets replaced when this form is saved.
    static string LootStamp(LootBalanceConfig cfg)
    {
        var data = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new
        {
            cfg.Global, cfg.Categories, cfg.IndependentMultipliers, cfg.MonsterProfiles,
            cfg.RareAffixScaling, cfg.Chests, cfg.TierBoosts, cfg.TierPicks, cfg.ItemWeights, cfg.UniqueWeights, cfg.BossTables,
        }, JsonOptions);
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(data));
    }

    static bool ValidLootFactor(double? number) => number is null or >= 0 and <= 1_000_000;

    string? MergeLootBatch(LootBatch batch, LootBalanceConfig current, out LootBalanceConfig merged)
    {
        merged = current;
        if (batch is not { Config.Global.InRange: true, CommitId.Length: > 0 and <= 64,
                Items: not null, Uniques: not null, Bosses: not null }) return "range";
        if (batch.LootStamp != LootStamp(current)) return "conflict";
        var items = new Dictionary<string, double>(current.ItemWeights, StringComparer.Ordinal);
        var uniques = new Dictionary<string, UniqueSourceWeights>(current.UniqueWeights, StringComparer.OrdinalIgnoreCase);
        var bosses = new Dictionary<string, BossTableRule>(current.BossTables);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var edit in batch.Items)
        {
            if (edit == null || string.IsNullOrWhiteSpace(edit.Id) || !ValidLootFactor(edit.Factor)
                || _lootCatalog.ItemById(edit.Id) is not { } entry || !seen.Add(entry.Id)) return "invalid_weight";
            if (edit.Factor is double factor) items[entry.Id] = factor;
            else items.Remove(entry.Id);
        }
        seen.Clear();
        foreach (var edit in batch.Uniques)
        {
            if (edit == null || string.IsNullOrWhiteSpace(edit.Key) || _lootCatalog.UniqueByKey(edit.Key) is not { } entry
                || !seen.Add(entry.Key)) return "invalid_weight";
            if (edit.Weights is not { } w) { uniques.Remove(entry.Key); continue; }
            if (w.MonsterRarity is not ("any" or "rare_up" or "unique_boss" or "boss")
                || !ValidLootFactor(w.GlobalFactor) || !ValidLootFactor(w.MonsterKillFactor)
                || !ValidLootFactor(w.StrongboxFactor) || !ValidLootFactor(w.ContainerFactor)) return "invalid_weight";
            uniques[entry.Key] = w;
        }
        seen.Clear();
        foreach (var edit in batch.Bosses)
        {
            if (!TryBossRule(edit, out var key, out var rule) || !seen.Add(key)
                || rule.PityDryKillsThreshold is < 1 or > 500) return "invalid_boss";
            bosses[key] = rule;
        }
        merged = batch.Config with
        {
            ItemWeights = items, UniqueWeights = uniques, BossTables = bosses,
            FullStackDrops = current.FullStackDrops, AntiClutter = current.AntiClutter, SmartIdentify = current.SmartIdentify,
        };
        return null;
    }

    async Task SimulateLootAsync(StudioHttpContext ctx)
    {
        LootSimulationRequest? request;
        try { request = await ReadJsonAsync<LootSimulationRequest>(ctx).ConfigureAwait(false); }
        catch (System.Text.Json.JsonException) { request = null; }
        if (request is not { Valid: true })
        {
            await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid_simulation", Error = "Invalid simulation parameters." }).ConfigureAwait(false);
            return;
        }
        if (!await _simulationGate.WaitAsync(0).ConfigureAwait(false))
        {
            await WriteJsonAsync(ctx, 200, new { Ok = false, Code = "simulation_busy" }).ConfigureAwait(false);
            return;
        }
        object result;
        try
        {
            long generation = ModHost.ReloadGeneration;
            var current = _state.Current;
            long version = _state.Version;
            var simulation = new LootSimulation(_lootHooks, _lootCatalog, _catalog, _idolSystem, _synthEngine);
            result = simulation.Run(request, current, version);
            if (!ReferenceEquals(current, _state.Current) || version != _state.Version || generation != ModHost.ReloadGeneration)
                result = new { Ok = false, Code = "simulation_changed" };
        }
        finally { _simulationGate.Release(); }
        await WriteJsonAsync(ctx, 200, result).ConfigureAwait(false);
    }

    async Task<bool> TryHandleLootApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "POST" && path == "/api/loot/simulate")
        {
            await SimulateLootAsync(ctx).ConfigureAwait(false);
            return true;
        }
        if (method == "GET" && path == "/api/loot/config")
        {
            var cfg = _state.Current.Loot;
            string stamp = LootStamp(cfg);
            var receipt = _lastLootReceipt;
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                LootStamp = stamp, CommitId = receipt?.Stamp == stamp ? receipt.Id : null,
                ProfileKeys = LootBalanceConfig.ProfileKeys,
                GlobalLimits = GlobalLootMultipliers.Limits,
                ProcessScope = ProcessSettingsScope.Labels(),
                Config = cfg,
                Counts = new
                {
                    Currency = _lootCatalog.Items.Count(i => i.Category == "currency"),
                    Card = _lootCatalog.Items.Count(i => i.Category == "card"),
                    Scarab = _lootCatalog.Items.Count(i => i.Category == "scarab"),
                    Unique = _lootCatalog.Uniques.Count,
                },
                BaseWeights = new
                {
                    Currency = SystemSettings.Default.DropWeightCurrency,
                    Gems = SystemSettings.Default.DropWeightGems,
                    Flasks = SystemSettings.Default.DropWeightFlasks,
                    Equipment = SystemSettings.Default.DropWeightEquipment,
                },
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/loot/save")
        {
            bool grouped = ctx.Request.Headers["X-BS-Loot-Batch"] == "1";
            var batch = grouped ? await ReadJsonAsync<LootBatch>(ctx).ConfigureAwait(false) : null;
            var req = grouped ? batch?.Config : await ReadJsonAsync<LootBalanceConfig>(ctx).ConfigureAwait(false);
            if (req is null || req.Global is not { InRange: true })
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "range" }).ConfigureAwait(false);
                return true;
            }
            string? error = null;
            LootBalanceConfig applied;
            long version;
            string stamp;
            lock (_state.SaveLock)
            {
                var current = _state.Current.Loot;
                if (batch is not null)
                {
                    error = MergeLootBatch(batch, current, out var merged);
                    if (error == null) _state.SetLootConfig(merged);
                }
                else
                    _state.SetLootConfig(req with
                    {
                        FullStackDrops = current.FullStackDrops, AntiClutter = current.AntiClutter,
                        SmartIdentify = current.SmartIdentify,
                    }, keepIndividualWeights: true);
                applied = _state.Current.Loot;
                version = _state.Version;
                stamp = LootStamp(applied);
                if (error == null) _lastLootReceipt = batch is null ? null : new(stamp, batch.CommitId!);
            }
            if (error != null)
            {
                await WriteJsonAsync(ctx, error == "conflict" ? 409 : 400, new { Ok = false, Code = error }).ConfigureAwait(false);
                return true;
            }
            _uniqueHooks.SyncAll();
            _lootHooks.SyncSourceOverlays();
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = version, Config = applied, LootStamp = stamp, CommitId = batch?.CommitId,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/loot/reset")
        {
            _state.ResetAllLoot();
            _uniqueHooks.SyncAll();
            _lootHooks.SyncSourceOverlays();
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                Config = _state.Current.Loot, LootStamp = LootStamp(_state.Current.Loot),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/loot/fullstack/save")
        {
            FullStackDropsConfig? req;
            try { req = await ReadJsonAsync<FullStackDropsConfig>(ctx).ConfigureAwait(false); }
            catch (System.Text.Json.JsonException) { req = null; }
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid_payload", Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            var invalid = new List<string>();
            if (req.Overrides is not null)
            {
                foreach (var (rawKey, rawVal) in req.Overrides)
                {
                    if (string.IsNullOrWhiteSpace(rawKey)) continue;
                    string key = rawKey.Trim();
                    int limit = string.Equals(key, "Gold", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(key, ItemDrops.GoldId, StringComparison.OrdinalIgnoreCase)
                        ? FullStackDropsConfig.MaxGoldStack
                        : FullStackDropsConfig.MaxItemStack;
                    if (!FullStackDropsConfig.TryParseOverride(rawVal, out _, limit))
                        invalid.Add(key);
                }
            }
            if (invalid.Count > 0)
            {
                await WriteJsonAsync(ctx, 400, new
                {
                    Ok = false,
                    Code = "invalid_fullstack_override",
                    InvalidOverrides = invalid,
                    Error = "Invalid override rule syntax: " + string.Join(", ", invalid),
                }).ConfigureAwait(false);
                return true;
            }
            _state.SetFullStackDropsConfig(req);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                FullStackDrops = _state.Current.Loot.FullStackDrops,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/loot/fullstack/reset")
        {
            _state.SetFullStackDropsConfig(new FullStackDropsConfig());
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                FullStackDrops = _state.Current.Loot.FullStackDrops,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/loot/anticlutter/dry-run")
        {
            await WriteJsonAsync(ctx, 200, new { Ok = true, Rows = _state.FilterJournal() }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/loot/anticlutter/save")
        {
            LootAntiClutterConfig? req;
            try { req = await ReadJsonAsync<LootAntiClutterConfig>(ctx).ConfigureAwait(false); }
            catch (System.Text.Json.JsonException) { req = null; }
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid_payload", Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            _state.SetLootAntiClutterConfig(req);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                AntiClutter = _state.Current.Loot.AntiClutter,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/loot/anticlutter/reset")
        {
            _state.SetLootAntiClutterConfig(new LootAntiClutterConfig());
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                AntiClutter = _state.Current.Loot.AntiClutter,
            }).ConfigureAwait(false);
            return true;
        }

        // Private simulation. This handler runs only after the editor's access checks.
        if (method == "POST" && path == "/api/loot/smartid/simulate")
        {
            SmartIdentifySimulationRequest? request;
            try { request = await ReadJsonAsync<SmartIdentifySimulationRequest>(ctx); }
            catch (System.Text.Json.JsonException) { request = null; }
            if (request is not { Valid: true })
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid_simulation" });
                return true;
            }
            if (!_simulationGate.Wait(0))
            {
                await WriteJsonAsync(ctx, 429, new { Ok = false, Code = "simulation_busy" });
                return true;
            }
            object result;
            try
            {
                long generation = ModHost.ReloadGeneration;
                var snap = _state.Current;
                var simulation = SmartIdentifySimulation.Run(request, snap.Loot.SmartIdentify);
                if (generation != ModHost.ReloadGeneration || !ReferenceEquals(snap, _state.Current))
                    result = new { Ok = false, Code = "simulation_changed" };
                else if (simulation is null) result = new { Ok = false, Code = "invalid_simulation" };
                else result = simulation;
            }
            finally { _simulationGate.Release(); }
            await WriteJsonAsync(ctx, 200, result);
            return true;
        }

        if (method == "POST" && path == "/api/loot/smartid/save")
        {
            SmartIdentifyConfig? req;
            try { req = await ReadJsonAsync<SmartIdentifyConfig>(ctx).ConfigureAwait(false); }
            catch (System.Text.Json.JsonException) { req = null; }
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid_payload", Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            _state.SetSmartIdentifyConfig(req);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                SmartIdentify = _state.Current.Loot.SmartIdentify,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/loot/smartid/reset")
        {
            _state.SetSmartIdentifyConfig(new SmartIdentifyConfig());
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                SmartIdentify = _state.Current.Loot.SmartIdentify,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/loot/tier-preview")
        {
            static double ParseD(string? s, double def) =>
                double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v) && double.IsFinite(v) ? v : def;

            double currMax = ParseD(ctx.Request.QueryString["curr"], 5.0);
            double cardMax = ParseD(ctx.Request.QueryString["card"], 100.0);
            double scarabMax = ParseD(ctx.Request.QueryString["scarab"], 100.0);
            double uniqMax = ParseD(ctx.Request.QueryString["uniq"], 0.02);

            object SummarizeItems(string category, double maxW)
            {
                var matches = _lootCatalog.Items
                    .Where(i => i.Category == category && i.BaseWeight > 0 && i.BaseWeight <= maxW)
                    .OrderBy(i => i.BaseWeight)
                    .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                return new
                {
                    Count = matches.Count,
                    Samples = matches.Take(6).Select(m => m.Name).ToList(),
                };
            }

            var uniqMatches = _lootCatalog.Uniques
                .Where(u => u.BaseWeight > 0 && u.BaseWeight <= uniqMax && !u.EncounterOnly)
                .OrderBy(u => u.BaseWeight)
                .ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            await WriteJsonAsync(ctx, 200, new
            {
                Currency = SummarizeItems("currency", currMax),
                Card = SummarizeItems("card", cardMax),
                Scarab = SummarizeItems("scarab", scarabMax),
                Unique = new
                {
                    Count = uniqMatches.Count,
                    Samples = uniqMatches.Take(6).Select(u => u.Name).ToList(),
                },
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/loot/catalog")
        {
            string cat = (ctx.Request.QueryString["cat"] ?? "currency").Trim().ToLowerInvariant();
            string q = (ctx.Request.QueryString["q"] ?? "").Trim().ToLowerInvariant();
            bool onlyMod = string.Equals(ctx.Request.QueryString["onlyMod"], "1", StringComparison.Ordinal)
                || string.Equals(ctx.Request.QueryString["onlyMod"], "true", StringComparison.OrdinalIgnoreCase);
            bool onlyDroppable = !string.Equals(ctx.Request.QueryString["onlyDroppable"], "0", StringComparison.Ordinal)
                && !string.Equals(ctx.Request.QueryString["onlyDroppable"], "false", StringComparison.OrdinalIgnoreCase);
            string sort = (ctx.Request.QueryString["sort"] ?? "rare").Trim().ToLowerInvariant();
            int limit = int.TryParse(ctx.Request.QueryString["limit"], out int parsed) ? Math.Clamp(parsed, 1, 300) : 120;

            int areaLevel = int.TryParse(ctx.Request.QueryString["areaLevel"], out int al) ? Math.Clamp(al, 1, 100) : 83;

            var cfg = _state.Current.Loot;
            var chances = _lootCatalog.ComputeChances(cfg, areaLevel);
            if (cat == "unique")
            {
                var filtered = _lootCatalog.Uniques.Where(u =>
                {
                    bool mod = cfg.UniqueWeights.ContainsKey(u.Key);
                    if (onlyMod && !mod) return false;
                    if (onlyDroppable && chances.Uniques.GetValueOrDefault(u.Key)?.InPool != true) return false;
                    if (q.Length > 0 && !u.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !u.BaseName.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !u.BaseTypeId.Contains(q, StringComparison.OrdinalIgnoreCase))
                        return false;
                    return true;
                });

                filtered = sort switch
                {
                    "common" => filtered.OrderByDescending(u => u.BaseWeight).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
                    "alpha" => filtered.OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
                    "modified" => filtered.OrderByDescending(u => cfg.UniqueWeights.ContainsKey(u.Key)).ThenBy(u => u.BaseWeight <= 0 ? double.MaxValue : u.BaseWeight).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
                    _ => filtered.OrderBy(u => u.BaseWeight <= 0 ? double.MaxValue : u.BaseWeight).ThenBy(u => u.Name, StringComparer.OrdinalIgnoreCase),
                };

                var list = filtered.ToList();
                var items = list.Take(limit).Select(u =>
                {
                    cfg.UniqueWeights.TryGetValue(u.Key, out var w);
                    chances.Uniques.TryGetValue(u.Key, out var ch);
                    return new
                    {
                        u.Key,
                        u.Name,
                        u.BaseName,
                        u.BaseTypeId,
                        u.ItemClass,
                        u.BaseWeight,
                        u.EncounterOnly,
                        BossSources = u.EncounterOnly ? BossLootCatalogBridge.Current.Sources(u.Name) : null,
                        Modified = w is not null && !w.IsEmpty,
                        Weights = w ?? new UniqueSourceWeights(),
                        Chance = ch,
                    };
                }).ToList();

                await WriteJsonAsync(ctx, 200, new { Category = "unique", AreaLevel = areaLevel, Total = list.Count, Items = items, chances.Summary }).ConfigureAwait(false);
                return true;
            }
            else
            {
                var filtered = _lootCatalog.Items.Where(i =>
                {
                    if (i.Category != cat) return false;
                    bool mod = cfg.ItemWeights.ContainsKey(i.Id);
                    if (onlyMod && !mod) return false;
                    if (onlyDroppable && chances.Items.GetValueOrDefault(i.Id)?.InPool != true) return false;
                    if (q.Length > 0 && !i.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && !i.Id.Contains(q, StringComparison.OrdinalIgnoreCase)
                        && (string.IsNullOrEmpty(i.DropSourceSummary) || !i.DropSourceSummary.Contains(q, StringComparison.OrdinalIgnoreCase)))
                        return false;
                    return true;
                });

                filtered = sort switch
                {
                    "common" => filtered.OrderByDescending(i => i.BaseWeight).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase),
                    "alpha" => filtered.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase),
                    "modified" => filtered.OrderByDescending(i => cfg.ItemWeights.ContainsKey(i.Id)).ThenBy(i => i.BaseWeight <= 0 ? double.MaxValue : i.BaseWeight).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase),
                    _ => filtered.OrderBy(i => i.BaseWeight <= 0 ? double.MaxValue : i.BaseWeight).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase),
                };

                var list = filtered.ToList();
                var items = list.Take(limit).Select(i =>
                {
                    bool hasOv = cfg.ItemWeights.TryGetValue(i.Id, out double factor);
                    chances.Items.TryGetValue(i.Id, out var ch);
                    return new
                    {
                        i.Id,
                        i.Name,
                        i.Category,
                        i.BaseWeight,
                        i.DropLevel,
                        i.DropScope,
                        i.DropSourceSummary,
                        Modified = hasOv,
                        Factor = hasOv ? factor : 1.0,
                        Chance = ch,
                    };
                }).ToList();

                await WriteJsonAsync(ctx, 200, new { Category = cat, AreaLevel = areaLevel, Total = list.Count, Items = items, chances.Summary }).ConfigureAwait(false);
                return true;
            }
        }

        if (method == "POST" && path == "/api/loot/item/save")
        {
            var req = await ReadJsonAsync<LootItemWeightRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Id) || _lootCatalog.ItemById(req.Id) is not { } entry)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid item id" }).ConfigureAwait(false);
                return true;
            }
            _state.SetLootItemWeight(entry.Id, req.Factor);
            var cfg = _state.Current.Loot;
            bool hasOv = cfg.ItemWeights.TryGetValue(entry.Id, out double f);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                LootStamp = LootStamp(cfg),
                Id = entry.Id,
                Factor = hasOv ? f : 1.0,
                Modified = hasOv,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/loot/unique/save")
        {
            var req = await ReadJsonAsync<LootUniqueWeightRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Key) || _lootCatalog.UniqueByKey(req.Key) is not { } entry)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid unique key" }).ConfigureAwait(false);
                return true;
            }
            _state.SetLootUniqueWeight(entry.Key, req.Weights);
            _uniqueHooks.SyncOne(entry.Key);
            _lootHooks.SyncSourceOverlays();
            var cfg = _state.Current.Loot;
            cfg.UniqueWeights.TryGetValue(entry.Key, out var saved);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                LootStamp = LootStamp(cfg),
                Key = entry.Key,
                Modified = saved is not null && !saved.IsEmpty,
                Weights = saved ?? new UniqueSourceWeights(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/loot/unique/apply-global")
        {
            var req = await ReadJsonAsync<LootUniqueApplyGlobalRequest>(ctx).ConfigureAwait(false);
            if (req is null || string.IsNullOrWhiteSpace(req.Key) || _lootCatalog.UniqueByKey(req.Key) is not { } entry)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid unique key" }).ConfigureAwait(false);
                return true;
            }
            double? factor = req.Factor;
            if (req.Tier is not null && !LootCatalogBridge.TryTierFactor(entry.BaseWeight, req.Tier, out factor))
            {
                await WriteJsonAsync(ctx, 400, new { Code = "invalid_weight" }).ConfigureAwait(false);
                return true;
            }
            // Setting GlobalFactor and clearing per-source overrides makes Global apply uniformly everywhere!
            var unified = (factor is null || Math.Abs(factor.Value - 1.0) < 1e-6)
                ? null
                : new UniqueSourceWeights
                {
                    GlobalFactor = factor,
                    MonsterKillFactor = null,
                    MonsterRarity = "any",
                    StrongboxFactor = null,
                    ContainerFactor = null,
                };
            _state.SetLootUniqueWeight(entry.Key, unified, req.SyncCards ? _lootCatalog.TargetCards(entry.Key) : null);
            _uniqueHooks.SyncOne(entry.Key);
            _lootHooks.SyncSourceOverlays();
            var cfg = _state.Current.Loot;
            cfg.UniqueWeights.TryGetValue(entry.Key, out var saved);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                LootStamp = LootStamp(cfg),
                Key = entry.Key,
                Modified = saved is not null && !saved.IsEmpty,
                Weights = saved ?? new UniqueSourceWeights(),
                Drop = _lootCatalog.DropDetail(entry, cfg),
            }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    sealed record LootItemWeightRequest(string Id, double? Factor);
    sealed record LootUniqueWeightRequest(string Key, UniqueSourceWeights? Weights);
    sealed record LootUniqueApplyGlobalRequest(string Key, double? Factor, string? Tier = null, bool SyncCards = false);
}
