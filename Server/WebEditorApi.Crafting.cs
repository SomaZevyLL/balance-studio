using System.Net;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record CraftingSimulateRequest
{
    public string Mode { get; init; } = "vaal"; // "vaal" | "double_corrupt" | "synthesis" | "craft_roll"
    public string ItemCategory { get; init; } = "crimson_jewel";
    public string Influence { get; init; } = "none"; // "none" | "shaper" | "elder" | "crusader" | "redeemer" | "hunter" | "warlord"
    public int ItemLevel { get; init; } = 84;
    public int Count { get; init; } = 500;
    public CraftingPoolsConfig? DraftConfig { get; init; }
}

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandleCraftingApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/crafting/state")
        {
            await WriteJsonAsync(ctx, 200, BuildCraftingStatePayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/crafting/save")
        {
            var req = await ReadJsonAsync<CraftingPoolsConfig>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            _state.SetCraftingConfig(req);
            _craftingEngine.SyncAll();
            await WriteJsonAsync(ctx, 200, BuildCraftingStatePayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/crafting/reset")
        {
            _state.ResetAllCrafting();
            _craftingEngine.SyncAll();
            await WriteJsonAsync(ctx, 200, BuildCraftingStatePayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/crafting/mods/search")
        {
            string source = ctx.Request.QueryString["source"] ?? "all";
            string q = ctx.Request.QueryString["q"] ?? "";
            string tag = ctx.Request.QueryString["tag"] ?? "";
            int page = int.TryParse(ctx.Request.QueryString["page"], out int p) ? p : 1;
            int pageSize = int.TryParse(ctx.Request.QueryString["pageSize"], out int ps) ? ps : 40;

            var (items, total) = _modBridge.SearchMods(source, q, tag, page, pageSize);
            await WriteJsonAsync(ctx, 200, new
            {
                Total = total,
                Page = Math.Max(1, page),
                PageSize = Math.Clamp(pageSize, 10, 100),
                Items = items.Select(MapModEntry),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/crafting/charms/quick")
        {
            var charms = _modBridge.GetQuickStatAfflictionCharms(12);
            await WriteJsonAsync(ctx, 200, new
            {
                Items = charms.Select(MapModEntry),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path == "/api/crafting/simulate")
        {
            var req = await ReadJsonAsync<CraftingSimulateRequest>(ctx).ConfigureAwait(false);
            if (req is null)
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid payload" }).ConfigureAwait(false);
                return true;
            }
            var sim = RunCraftingSimulation(req);
            await WriteJsonAsync(ctx, 200, sim).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    object BuildCraftingStatePayload()
    {
        var cfg = _state.Current.Crafting;

        object EnrichOverride(PoolModOverride ov)
        {
            var entry = _modBridge.EntryById(ov.ModId);
            return new
            {
                ov.ModId,
                ov.Weight,
                ov.Ranges,
                Description = _modBridge.FormatWithRanges(ov.ModId, ov.Ranges),
                DefaultDescription = entry?.Description ?? ov.ModId,
                Level = entry?.Level ?? 1,
                Domain = entry?.Domain ?? 0,
                GenerationType = entry?.GenerationType ?? 0,
                VerifyInCombat = entry?.VerifyInCombat ?? false,
                Stats = entry?.Stats ?? [],
            };
        }

        object EnrichInjected(InjectedModRule r)
        {
            var entry = _modBridge.EntryById(r.ModId);
            return new
            {
                r.ModId,
                r.TargetCategories,
                r.Weight,
                r.MinItemLevel,
                r.Ranges,
                r.Enabled,
                Description = _modBridge.FormatWithRanges(r.ModId, r.Ranges),
                DefaultDescription = entry?.Description ?? r.ModId,
                Level = entry?.Level ?? 1,
                Domain = entry?.Domain ?? 0,
                GenerationType = entry?.GenerationType ?? 0,
                SourceKind = entry?.SourceKind ?? "other",
                VerifyInCombat = entry?.VerifyInCombat ?? false,
                Stats = entry?.Stats ?? [],
            };
        }

        object EnrichPoolRule(CraftPoolRule r)
        {
            var entry = _modBridge.EntryById(r.ModId);
            return new
            {
                r.ModId,
                r.RemoveFromPool,
                r.WeightMultiplier,
                r.ExtraTagWeights,
                r.LevelOverride,
                r.DomainOverride,
                r.Ranges,
                Description = _modBridge.FormatWithRanges(r.ModId, r.Ranges),
                DefaultDescription = entry?.Description ?? r.ModId,
                Level = entry?.Level ?? 1,
                Domain = entry?.Domain ?? 0,
                GenerationType = entry?.GenerationType ?? 0,
                SourceKind = entry?.SourceKind ?? "other",
                VerifyInCombat = entry?.VerifyInCombat ?? false,
                Stats = entry?.Stats ?? [],
            };
        }

        return new
        {
            Config = cfg,
            Summary = new
            {
                TotalMods = _modBridge.TotalModsCount,
                SynthesisMods = _modBridge.SynthesisModsCount,
                VaalMods = _modBridge.VaalModsCount,
                CharmMods = _modBridge.CharmModsCount,
                BenchMods = _modBridge.BenchModsCount,
                BenchUnlockFlags = Program.Bench?.UnlockFlags.Count() ?? 0,
            },
            TargetCategories = ModCatalogBridge.TargetCategories,
            VaalOverridesEnriched = cfg.Vaal.PoolOverrides.Select(EnrichOverride).ToList(),
            VaalInjectedEnriched = cfg.Vaal.InjectedMods.Select(EnrichInjected).ToList(),
            SynthOverridesEnriched = cfg.Synthesis.PoolOverrides.Select(EnrichOverride).ToList(),
            SynthInjectedEnriched = cfg.Synthesis.InjectedMods.Select(EnrichInjected).ToList(),
            PoolsRulesEnriched = cfg.Pools.Rules.Select(EnrichPoolRule).ToList(),
            BenchOverridesEnriched = cfg.Bench.ModOverrides.Select(EnrichOverride).ToList(),
            ClassicHarvestMeta = ClassicHarvestEngine.BuildUiMetadata(),
        };
    }

    static object MapModEntry(CatalogModEntry m) => new
    {
        m.ModId,
        m.Hash,
        m.Name,
        m.Description,
        m.Level,
        m.MaxLevel,
        m.Domain,
        m.GenerationType,
        m.SourceKind,
        m.VerifyInCombat,
        Stats = m.Stats,
        SpawnWeights = m.SpawnWeights.Where(w => w.Weight > 0).Take(10).Select(w => new { w.Tag, w.Weight }),
    };

    object RunCraftingSimulation(CraftingSimulateRequest req)
    {
        string mode = (req.Mode ?? "vaal").Trim().ToLowerInvariant();
        int count = Math.Clamp(req.Count, 10, 5000);
        int ilvl = Math.Clamp(req.ItemLevel, 1, 100);
        if (mode is not ("vaal" or "double_corrupt" or "craft_roll" or "synthesis"))
            return new { Ok = false, Code = "invalid_simulation" };
        var cfg = req.DraftConfig is null ? _state.Current.Crafting : BalanceStudioState.NormalizeCrafting(req.DraftConfig);

        var items = Program.Items;
        var rolls = Program.Rolls;
        var sampleBase = ModCatalogBridge.FindSampleBaseType(items, req.ItemCategory);
        if (sampleBase is null)
        {
            return new { Ok = false, Error = $"No base item found for category '{req.ItemCategory}'." };
        }

        var rng = new Random();
        var outcomes = new Dictionary<string, int>(StringComparer.Ordinal);
        var modHits = new Dictionary<string, (int Hits, bool Injected, string Description, bool VerifyInCombat)>(StringComparer.OrdinalIgnoreCase);

        void CountOutcome(string key) => outcomes[key] = outcomes.GetValueOrDefault(key) + 1;
        void CountMod(ModCatalog.Mod mod, bool injected, IReadOnlyList<UniqueStatRange>? ranges)
        {
            if (modHits.TryGetValue(mod.Id, out var cur))
            {
                modHits[mod.Id] = (cur.Hits + 1, cur.Injected || injected, cur.Description, cur.VerifyInCombat);
            }
            else
            {
                var entry = _modBridge.EntryById(mod.Id);
                string desc = _modBridge.FormatWithRanges(mod.Id, ranges);
                modHits[mod.Id] = (1, injected, desc, entry?.VerifyInCombat ?? false);
            }
        }

        int totalPoolSize = 0;
        int injectedPoolSize = 0;

        if (mode == "vaal")
        {
            bool isJewel = sampleBase.Class is "Jewel" or "AbyssJewel";
            var pool = _vaalEngine.BuildCombinedPool(rolls, sampleBase, ilvl, null, cfg.Vaal);
            totalPoolSize = pool.Count;
            injectedPoolSize = pool.Count(p => p.Injected);

            for (int i = 0; i < count; i++)
            {
                if (isJewel)
                {
                    var w = cfg.Vaal.Jewels;
                    int o = VaalCorruptionEngine.PickWeightedIndex([w.NoChange, w.Implicit, w.BrickRare, w.VaalUnique], rng);
                    switch (o)
                    {
                        case 0: CountOutcome("no_change"); break;
                        case 1:
                            if (VaalCorruptionEngine.PickFromPool(pool, null, null, rng) is { } p)
                            {
                                CountOutcome("implicit");
                                CountMod(p.Mod, p.Injected, p.CustomRanges);
                            }
                            else CountOutcome("no_change");
                            break;
                        case 2: CountOutcome("brick_rare"); break;
                        default: CountOutcome("vaal_unique"); break;
                    }
                }
                else
                {
                    var w = cfg.Vaal.Equipment;
                    int o = VaalCorruptionEngine.PickWeightedIndex([w.NoChange, w.WhiteSockets, w.Implicit, w.BrickRare], rng);
                    switch (o)
                    {
                        case 0: CountOutcome("no_change"); break;
                        case 1: CountOutcome("white_sockets"); break;
                        case 2:
                            if (VaalCorruptionEngine.PickFromPool(pool, null, null, rng) is { } p)
                            {
                                CountOutcome("implicit");
                                CountMod(p.Mod, p.Injected, p.CustomRanges);
                            }
                            else CountOutcome("no_change");
                            break;
                        default: CountOutcome("brick_rare"); break;
                    }
                }
            }
        }
        else if (mode == "double_corrupt")
        {
            var pool = _vaalEngine.BuildCombinedPool(rolls, sampleBase, ilvl, null, cfg.Vaal);
            totalPoolSize = pool.Count;
            injectedPoolSize = pool.Count(p => p.Injected);
            var w = cfg.Vaal.DoubleCorrupt;

            for (int i = 0; i < count; i++)
            {
                int o = VaalCorruptionEngine.PickWeightedIndex([w.TwoImplicits, w.AllWhiteSockets, w.InfluencedRare, w.Destroy], rng);
                switch (o)
                {
                    case 0:
                        var usedH = new HashSet<ushort>();
                        var usedF = new HashSet<int>();
                        for (int k = 0; k < 2; k++)
                        {
                            if (VaalCorruptionEngine.PickFromPool(pool, usedH, usedF, rng) is { } p)
                            {
                                CountMod(p.Mod, p.Injected, p.CustomRanges);
                                usedH.Add(p.Mod.Hash);
                                foreach (int fam in p.Mod.Families) usedF.Add(fam);
                            }
                        }
                        CountOutcome(usedH.Count switch { 2 => "two_implicits", 1 => "implicit", _ => "no_change" });
                        break;
                    case 1: CountOutcome("all_white_sockets"); break;
                    case 2: CountOutcome("influenced_rare"); break;
                    default: CountOutcome("destroy"); break;
                }
            }
        }
        else if (mode == "craft_roll")
        {
            var influence = ParseInfluence(req.Influence);
            var itemTags = rolls.TagsWith(sampleBase, influence);
            var simPool = _modBridge.PreviewAffixes(cfg.Pools, sampleBase.ModDomain, ilvl, itemTags).ToList();
            totalPoolSize = simPool.Count;
            injectedPoolSize = simPool.Count(x => x.Modified);
            long totalWeight = simPool.Sum(x => (long)x.Weight);

            if (totalWeight == 0) outcomes["empty_pool"] = count;
            else
            {
                for (int i = 0; i < count; i++)
                {
                    long pick = rng.NextInt64(totalWeight);
                    var chosen = simPool[^1];
                    foreach (var cand in simPool)
                    {
                        if (pick < cand.Weight) { chosen = cand; break; }
                        pick -= cand.Weight;
                    }
                    string side = chosen.Mod.GenerationType == ItemRolls.Prefix ? "craft_prefix" : "craft_suffix";
                    CountOutcome(side);
                    CountMod(chosen.Mod, chosen.Modified, chosen.Ranges);
                }
            }
        }
        else // synthesis
        {
            var pool = _synthEngine.BuildSynthesisPool(sampleBase, ilvl, cfg.Synthesis);
            totalPoolSize = pool.Count;
            injectedPoolSize = pool.Count(p => p.Injected);

            for (int i = 0; i < count; i++)
            {
                int impCount = _synthEngine.RollImplicitCount(cfg.Synthesis, rng);
                var picked = SynthesisEngine.PickSynthesisImplicits(pool, impCount, rng);
                CountOutcome($"synth_{picked.Count}");
                foreach (var p in picked)
                    CountMod(p.Mod, p.Injected, p.CustomRanges);
            }
        }

        int totalModRolls = modHits.Values.Sum(x => x.Hits);
        var topMods = modHits
            .OrderByDescending(kv => kv.Value.Hits)
            .Take(50)
            .Select(kv => new
            {
                ModId = kv.Key,
                kv.Value.Description,
                kv.Value.Hits,
                PctOfRuns = Math.Round(100.0 * kv.Value.Hits / count, 2),
                PctOfRolls = totalModRolls > 0 ? Math.Round(100.0 * kv.Value.Hits / totalModRolls, 2) : 0.0,
                kv.Value.Injected,
                kv.Value.VerifyInCombat,
            })
            .ToList();

        var outcomeList = outcomes
            .OrderByDescending(kv => kv.Value)
            .Select(kv => new
            {
                Key = kv.Key,
                Hits = kv.Value,
                Pct = Math.Round(100.0 * kv.Value / count, 2),
            })
            .ToList();

        return new
        {
            Ok = true,
            Mode = mode,
            PreviewOnly = mode == "synthesis" ? !cfg.Synthesis.Enabled : mode != "craft_roll" && !cfg.Vaal.Enabled,
            BaseName = sampleBase.Name,
            BaseClass = sampleBase.Class,
            ItemLevel = ilvl,
            Count = count,
            TotalPoolSize = totalPoolSize,
            InjectedPoolSize = injectedPoolSize,
            Outcomes = outcomeList,
            TopMods = topMods,
        };
    }

    public static void AppendCraftingPatchNotes(List<string> lines, BalanceSnapshot snap, bool ru)
    {
        var cfg = snap.Crafting;
        if (cfg is null || !cfg.AnyActive) return;

        lines.Add("");
        lines.Add(ru ? "=== Крафт и пулы (Корапты и Синтез) ===" : "=== Crafting & Pools (Vaal Corruption & Synthesis) ===");

        if (cfg.Vaal.Enabled)
        {
            var v = cfg.Vaal;
            lines.Add(ru
                ? $"• Кастомные Корапты (Ваал / Двойной корапт): ВКЛ (правок нативного пула: {v.PoolOverrides.Count}, инжекций модов: {v.InjectedMods.Count(x => x.Enabled)})"
                : $"• Custom Vaal & Double Corruptions: ON (native pool overrides: {v.PoolOverrides.Count}, injected mods: {v.InjectedMods.Count(x => x.Enabled)})");
            if (!v.Equipment.IsDefault)
                lines.Add(ru
                    ? $"  – Экипировка (веса): Ничего {v.Equipment.NoChange} / Белые сокеты {v.Equipment.WhiteSockets} / Имплисит {v.Equipment.Implicit} / Брик {v.Equipment.BrickRare}"
                    : $"  – Equipment (weights): Nothing {v.Equipment.NoChange} / White Sockets {v.Equipment.WhiteSockets} / Implicit {v.Equipment.Implicit} / Brick {v.Equipment.BrickRare}");
            if (!v.Jewels.IsDefault)
                lines.Add(ru
                    ? $"  – Самоцветы (веса): Ничего {v.Jewels.NoChange} / Имплисит {v.Jewels.Implicit} / Брик {v.Jewels.BrickRare} / Ваал-уник {v.Jewels.VaalUnique}"
                    : $"  – Jewels (weights): Nothing {v.Jewels.NoChange} / Implicit {v.Jewels.Implicit} / Brick {v.Jewels.BrickRare} / Vaal Unique {v.Jewels.VaalUnique}");
            if (!v.Gems.IsDefault)
            {
                if (v.Gems.HasAnyGuarantee)
                {
                    var gParts = new List<string>(3);
                    if (v.Gems.GuaranteeLevelPlusOne) gParts.Add(ru ? "+1 уровень" : "+1 level");
                    if (v.Gems.GuaranteeQuality23) gParts.Add(ru ? "23% качества" : "23% quality");
                    if (v.Gems.GuaranteeVaalGem) gParts.Add(ru ? "Vaal-версия" : "Vaal variant");
                    lines.Add(ru
                        ? $"  – Камни (гарантии): {string.Join(" + ", gParts)}"
                        : $"  – Gems (guaranteed): {string.Join(" + ", gParts)}");
                }
                else
                {
                    lines.Add(ru
                        ? $"  – Камни (веса): Ничего {v.Gems.NoChange} / ±Ур {v.Gems.LevelChange} (+1: {v.Gems.LevelUpChancePct}%) / ±Кач {v.Gems.QualityChange} (+: {v.Gems.QualityUpChancePct}%) / Ваал {v.Gems.VaalGem}"
                        : $"  – Gems (weights): Nothing {v.Gems.NoChange} / ±Lvl {v.Gems.LevelChange} (+1: {v.Gems.LevelUpChancePct}%) / ±Qual {v.Gems.QualityChange} (+: {v.Gems.QualityUpChancePct}%) / Vaal {v.Gems.VaalGem}");
                }
            }
            if (!v.DoubleCorrupt.IsDefault)
                lines.Add(ru
                    ? $"  – Двойной корапт (веса): 2 имплисита {v.DoubleCorrupt.TwoImplicits} / Все белые {v.DoubleCorrupt.AllWhiteSockets} / Рарка с влиянием {v.DoubleCorrupt.InfluencedRare} / Уничтожение {v.DoubleCorrupt.Destroy}"
                    : $"  – Double Corrupt (weights): 2 Implicits {v.DoubleCorrupt.TwoImplicits} / All White {v.DoubleCorrupt.AllWhiteSockets} / Influenced Rare {v.DoubleCorrupt.InfluencedRare} / Destroy {v.DoubleCorrupt.Destroy}");
        }

        if (cfg.Synthesis.Enabled)
        {
            var s = cfg.Synthesis;
            lines.Add(ru
                ? $"• Возвращение Синтеза (1–3 имплисита): ВКЛ (зоны {s.MinAreaLevel}+, веса 1/2/3: {s.Weight1Implicit}/{s.Weight2Implicits}/{s.Weight3Implicits}, боссы Синтеза: {s.Sources.SynthesisBossPct}%, боссы карт: {s.Sources.MapBossPct}%, правок пула: {s.PoolOverrides.Count}, инжекций: {s.InjectedMods.Count(x => x.Enabled)})"
                : $"• Synthesis Return (1–3 Implicits): ON (area lvl {s.MinAreaLevel}+, 1/2/3 weights: {s.Weight1Implicit}/{s.Weight2Implicits}/{s.Weight3Implicits}, Synthesis bosses: {s.Sources.SynthesisBossPct}%, map bosses: {s.Sources.MapBossPct}%, pool overrides: {s.PoolOverrides.Count}, injected: {s.InjectedMods.Count(x => x.Enabled)})");
        }

        if (cfg.Pools.Enabled)
        {
            var p = cfg.Pools;
            var mults = new List<string>();
            if (Math.Abs(p.InfluenceWeightMultiplier - 1.0) >= 1e-6) mults.Add(ru ? $"Влияния ×{p.InfluenceWeightMultiplier:0.##}" : $"Influences ×{p.InfluenceWeightMultiplier:0.##}");
            if (Math.Abs(p.DelveWeightMultiplier - 1.0) >= 1e-6) mults.Add(ru ? $"Делв/Ископаемые ×{p.DelveWeightMultiplier:0.##}" : $"Delve/Fossils ×{p.DelveWeightMultiplier:0.##}");
            if (Math.Abs(p.HighTierWeightMultiplier - 1.0) >= 1e-6) mults.Add(ru ? $"Топ-тиры (ilvl {p.HighTierMinLevel}+) ×{p.HighTierWeightMultiplier:0.##}" : $"High tiers (ilvl {p.HighTierMinLevel}+) ×{p.HighTierWeightMultiplier:0.##}");
            lines.Add(ru
                ? $"• Пулы крафта (Влияния / Эссенции / Ископаемые / Аффиксы): ВКЛ ({(mults.Count > 0 ? string.Join(", ", mults) + ", " : "")}индивидуальных правил: {p.Rules.Count})"
                : $"• Crafting Pools (Influences / Essences / Fossils / Affixes): ON ({(mults.Count > 0 ? string.Join(", ", mults) + ", " : "")}per-mod rules: {p.Rules.Count})");
        }

        if (cfg.Bench.Enabled)
        {
            var b = cfg.Bench;
            var parts = new List<string>();
            if (b.UnlockAllRecipes) parts.Add(ru ? "все рецепты открыты" : "all recipes unlocked");
            if (Math.Abs(b.RollMultiplier - 1.0) >= 1e-6) parts.Add(ru ? $"множитель роллов ×{b.RollMultiplier:0.##}" : $"roll multiplier ×{b.RollMultiplier:0.##}");
            if (b.ModOverrides.Count > 0) parts.Add(ru ? $"правок рецептов: {b.ModOverrides.Count}" : $"recipe overrides: {b.ModOverrides.Count}");
            lines.Add(ru
                ? $"• Станок крафта (Bench): ВКЛ ({(parts.Count > 0 ? string.Join(", ", parts) : "активен")})"
                : $"• Crafting Bench: ON ({(parts.Count > 0 ? string.Join(", ", parts) : "active")})");
        }

        if (cfg.ClassicHarvest.Enabled)
        {
            var ch = cfg.ClassicHarvest;
            var fams = new List<string>(4);
            if (ch.EnableAugment) fams.Add("Augment");
            if (ch.EnableRemove) fams.Add("Remove");
            if (ch.EnableRemoveAdd) fams.Add("Remove-Add");
            if (ch.EnableKeepPrefixesSuffixes) fams.Add("Keep Pre/Suf");
            fams.AddRange(ch.RecipePrices().Select(p => $"{p.Command} {p.Amount}"));
            string famText = fams.Count > 0 ? string.Join(", ", fams) : (ru ? "нет" : "none");
            string infText = ch.AllowInfluencedItems ? (ru ? "влияния: да" : "influenced: allowed") : (ru ? "влияния: нет" : "influenced: blocked");
            string metaText = ch.RespectMetamods ? (ru ? "метамоды защищены" : "metamods protected")
                : (ru ? "защита метамодов в новых рецептах" : "metamods protected in new recipes");
            metaText += ch.LiteralElemental ? (ru ? " · только elemental" : " · literal elemental") : " · elemental + fire/cold/lightning";
            lines.Add(ru
                ? $"• Классический крафт Жатвы: ВКЛ (семейства: {famText}, цена ×{ch.CostMultiplier:0.##}, {infText}, {metaText})"
                : $"• Classic Harvest Crafting: ON (families: {famText}, cost ×{ch.CostMultiplier:0.##}, {infText}, {metaText})");
        }
    }

    static ItemInfluence ParseInfluence(string? name) => (name ?? "none").Trim().ToLowerInvariant() switch
    {
        "shaper" => ItemInfluence.Shaper,
        "elder" => ItemInfluence.Elder,
        "crusader" => ItemInfluence.Crusader,
        "redeemer" => ItemInfluence.Redeemer,
        "hunter" => ItemInfluence.Hunter,
        "warlord" => ItemInfluence.Warlord,
        _ => ItemInfluence.None,
    };

    /// <summary>
    /// Strictly read-only public summary of ACTIVE Crafting & Pools changes for Guest Portal (/api/portal/crafting).
    /// </summary>
    object BuildPortalCraftingPayload()
    {
        var cfg = _state.Current.Crafting;
        var itemsCatalog = Program.Items;

        object? vaalOut = null;
        if (cfg.Vaal.Enabled)
        {
            var v = cfg.Vaal;
            var injected = v.InjectedMods.Where(x => x.Enabled && x.Weight > 0).Select(r =>
            {
                var entry = _modBridge.EntryById(r.ModId);
                return new
                {
                    r.ModId,
                    Description = _modBridge.FormatWithRanges(r.ModId, r.Ranges),
                    r.TargetCategories,
                    r.Weight,
                    r.MinItemLevel,
                    SourceKind = entry?.SourceKind ?? "other",
                    VerifyInCombat = entry?.VerifyInCombat ?? false,
                };
            }).ToList();

            var overrides = v.PoolOverrides.Select(ov =>
            {
                var entry = _modBridge.EntryById(ov.ModId);
                return new
                {
                    ov.ModId,
                    Before = entry?.Description ?? ov.ModId,
                    After = _modBridge.FormatWithRanges(ov.ModId, ov.Ranges),
                    ov.Weight,
                    Removed = ov.Weight == 0,
                };
            }).ToList();

            vaalOut = new
            {
                v.ApplyToCorruptedDrops,
                Equipment = v.Equipment,
                EquipmentChanged = !v.Equipment.IsDefault,
                Jewels = v.Jewels,
                JewelsChanged = !v.Jewels.IsDefault,
                Gems = v.Gems,
                GemsChanged = !v.Gems.IsDefault,
                DoubleCorrupt = v.DoubleCorrupt,
                DoubleCorruptChanged = !v.DoubleCorrupt.IsDefault,
                Injected = injected,
                Overrides = overrides,
            };
        }

        object? synthOut = null;
        if (cfg.Synthesis.Enabled)
        {
            var s = cfg.Synthesis;
            string rerollName = itemsCatalog?.Find(s.RerollCurrencyId)?.Name ?? s.RerollCurrencyId;
            var injected = s.InjectedMods.Where(x => x.Enabled && x.Weight > 0).Select(r =>
            {
                var entry = _modBridge.EntryById(r.ModId);
                return new
                {
                    r.ModId,
                    Description = _modBridge.FormatWithRanges(r.ModId, r.Ranges),
                    r.TargetCategories,
                    r.Weight,
                    r.MinItemLevel,
                    VerifyInCombat = entry?.VerifyInCombat ?? false,
                };
            }).ToList();

            var overrides = s.PoolOverrides.Select(ov =>
            {
                var entry = _modBridge.EntryById(ov.ModId);
                return new
                {
                    ov.ModId,
                    Before = entry?.Description ?? ov.ModId,
                    After = _modBridge.FormatWithRanges(ov.ModId, ov.Ranges),
                    ov.Weight,
                    Removed = ov.Weight == 0,
                };
            }).ToList();

            synthOut = new
            {
                s.MinAreaLevel,
                s.Sources,
                s.AllowOnUniques,
                s.UniqueChancePct,
                s.Weight1Implicit,
                s.Weight2Implicits,
                s.Weight3Implicits,
                s.KeepRegularAffixes,
                s.AllowSynthRerollCommand,
                RerollCurrencyName = rerollName,
                s.RerollCurrencyCost,
                Injected = injected,
                Overrides = overrides,
            };
        }

        object? poolsOut = null;
        if (cfg.Pools.Enabled)
        {
            var p = cfg.Pools;
            var rules = p.Rules.Select(r =>
            {
                var entry = _modBridge.EntryById(r.ModId);
                return new
                {
                    r.ModId,
                    Before = entry?.Description ?? r.ModId,
                    After = _modBridge.FormatWithRanges(r.ModId, r.Ranges),
                    r.RemoveFromPool,
                    r.WeightMultiplier,
                    r.ExtraTagWeights,
                    r.LevelOverride,
                    SourceKind = entry?.SourceKind ?? "other",
                };
            }).ToList();

            poolsOut = new
            {
                p.InfluenceWeightMultiplier,
                p.DelveWeightMultiplier,
                p.HighTierWeightMultiplier,
                p.HighTierMinLevel,
                Rules = rules,
            };
        }

        object? benchOut = null;
        if (cfg.Bench.Enabled)
        {
            var b = cfg.Bench;
            var overrides = b.ModOverrides.Select(ov =>
            {
                var entry = _modBridge.EntryById(ov.ModId);
                return new
                {
                    ov.ModId,
                    Before = entry?.Description ?? ov.ModId,
                    After = _modBridge.FormatWithRanges(ov.ModId, ov.Ranges),
                };
            }).ToList();

            benchOut = new
            {
                b.UnlockAllRecipes,
                b.RollMultiplier,
                TotalBenchRecipes = Program.Bench?.All.Count ?? 0,
                Overrides = overrides,
            };
        }

        object? classicHarvestOut = null;
        if (cfg.ClassicHarvest.Enabled)
        {
            var ch = cfg.ClassicHarvest;
            classicHarvestOut = new
            {
                ch.EnableAugment,
                ch.EnableRemove,
                ch.EnableRemoveAdd,
                ch.EnableKeepPrefixesSuffixes,
                ch.AllowInfluencedItems,
                ch.CostMultiplier,
                ch.RespectMetamods,
                ch.LiteralElemental,
                Recipes = ch.RecipePrices().Select(p => new
                {
                    p.Command, Lifeforce = ClassicHarvestEngine.ScaleCost(p.Amount, ch.CostMultiplier),
                }).ToArray(),
            };
        }

        return new
        {
            HasChanges = cfg.AnyActive,
            TargetCategories = ModCatalogBridge.TargetCategories,
            Vaal = vaalOut,
            Synthesis = synthOut,
            Pools = poolsOut,
            Bench = benchOut,
            ClassicHarvest = classicHarvestOut,
        };
    }
}
