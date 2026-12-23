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
                Ok = true,
                Version = _state.Version,
                ModifiedCount = snap.GemsByEffectId.Count,
                UniqueModifiedCount = snap.UniquesByKey.Count,
                AwakenedDropsEnabled = snap.AwakenedDropsEnabled,
                Gems = list,
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/gems/stats/search")
        {
            string q = ctx.Request.QueryString["q"] ?? "";
            bool ru = !string.Equals(ctx.Request.QueryString["lang"], "en", StringComparison.OrdinalIgnoreCase);
            int limit = int.TryParse(ctx.Request.QueryString["limit"], out int parsed) ? Math.Clamp(parsed, 1, 80) : 30;
            var hits = StatTextCatalog.SearchGemStats(q, ru, limit);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Query = q,
                Stats = hits.Select(h => new
                {
                    h.Key,
                    h.LabelRu,
                    h.LabelEn,
                    Label = ru ? h.LabelRu : h.LabelEn,
                    h.DescriptionEn,
                    h.IsGemStat,
                    h.UnitHint,
                }).ToList(),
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
            var parameters = _catalog.ReadParameters(desc, inspectLevel);
            var qualityStats = BuildQualityStatsPayload(desc);
            var statItems = BuildStatItemsPayload(desc, baseStats, ov);
            var notes = BuildGemNotes(desc);
            var preview = BuildPreview(desc, ov);

            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Gem = new
                {
                    IconArt = IconCatalog.ForGem(desc.Name, desc.BaseItemId),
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
                Parameters = parameters,
                QualityStats = qualityStats,
                BaseStats = baseStats,
                StatItems = statItems,
                Notes = notes,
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
            var norm = BalanceStudioState.Normalize(req.Override ?? new GemOverride());
            var preview = BuildPreview(desc, norm);
            int inspectLevel = desc.MaxLevel >= 20 ? 20 : desc.MaxLevel;
            var baseStats = _catalog.ReadBaseStats(desc.EffectRow, inspectLevel);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Preview = preview,
                StatItems = BuildStatItemsPayload(desc, baseStats, norm),
            }).ConfigureAwait(false);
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
            int inspectLevel = desc.MaxLevel >= 20 ? 20 : desc.MaxLevel;
            var baseStats = _catalog.ReadBaseStats(desc.EffectRow, inspectLevel);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Version = _state.Version,
                ModifiedCount = snap.GemsByEffectId.Count,
                Modified = snap.GemsByEffectId.ContainsKey(desc.EffectId),
                Override = saved,
                StatItems = BuildStatItemsPayload(desc, baseStats, saved),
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

    List<object> BuildQualityStatsPayload(GemDescriptor desc)
    {
        var qStats = _catalog.QualityStatsFor(desc.EffectRow);
        var list = new List<object>(qStats.Count);
        foreach (var q in qStats)
        {
            double at1 = Math.Round(q.Permille / 1000.0, 3);
            int at20 = q.Permille * 20 / 1000;
            list.Add(new
            {
                Key = q.StatId,
                LabelRu = StatTextCatalog.Label(q.StatId, ru: true),
                LabelEn = StatTextCatalog.Label(q.StatId, ru: false),
                q.Permille,
                At1 = at1,
                At20 = at20,
                Value20Ru = StatTextCatalog.FormatValue(q.StatId, at20, ru: true),
                Value20En = StatTextCatalog.FormatValue(q.StatId, at20, ru: false),
                Line20Ru = StatTextCatalog.FormatStatLine(q.StatId, at20, ru: true),
                Line20En = StatTextCatalog.FormatStatLine(q.StatId, at20, ru: false),
            });
        }
        return list;
    }

    static List<object> BuildStatItemsPayload(GemDescriptor desc, Dictionary<string, int> baseStats, GemOverride ov)
    {
        var keys = baseStats.Keys.Union(ov.StatOverrides.Keys, StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal);
        var list = new List<object>();
        foreach (string k in keys)
        {
            bool hasBase = baseStats.TryGetValue(k, out int bv);
            bool hasOv = ov.StatOverrides.TryGetValue(k, out int ovVal);
            bool isSupportDamage = desc.IsSupport && IsKeySupportModifier(k);
            var caveat = StatTextCatalog.StatCaveat(desc.EffectId, k);
            list.Add(new
            {
                Key = k,
                LabelRu = StatTextCatalog.Label(k, ru: true),
                LabelEn = StatTextCatalog.Label(k, ru: false),
                BaseValue = hasBase ? (int?)bv : null,
                BaseFormattedRu = hasBase ? StatTextCatalog.FormatValue(k, bv, ru: true) : "—",
                BaseFormattedEn = hasBase ? StatTextCatalog.FormatValue(k, bv, ru: false) : "—",
                OverrideValue = hasOv ? (int?)ovVal : null,
                IsSupportHighlight = isSupportDamage,
                CaveatRu = caveat?.Ru,
                CaveatEn = caveat?.En,
            });
        }
        return list;
    }

    static bool IsKeySupportModifier(string statId) =>
        statId.EndsWith("_damage_+%_final", StringComparison.Ordinal)
        || statId is "cast_on_damage_taken_threshold"
            or "cast_when_damage_taken_trigger_threshold_+%"
            or "cast_linked_spells_on_attack_crit_%"
            or "cast_on_stunned_%"
            or "cast_on_death_%"
            or "trigger_on_ward_break_%_chance"
            or "base_cooldown_speed_+%"
            or "base_mana_cost_-%";

    static List<object> BuildGemNotes(GemDescriptor desc)
    {
        var list = new List<object>();
        if (desc.EffectId.Equals("SupportCastWhenDamageTaken", StringComparison.OrdinalIgnoreCase))
        {
            list.Add(new
            {
                Tone = "info",
                Ru = "CWDT в ядре: порог урона, множитель урона, базовый кулдаун, скорость перезарядки (base_cooldown_speed_+%), множитель маны и снижение манакоста (base_mana_cost_-%) применяются в бою. Ограничение уровня поддерживаемых камней ядро берёт напрямую из PlayerLevelReq (стат max_skill_level_requirement_to_support информационный).",
                En = "CWDT in core: damage threshold, more/less damage, base cooldown, cooldown recovery (base_cooldown_speed_+%), cost multiplier, and reduced mana cost (base_mana_cost_-%) all apply in combat. Max supported gem level is checked directly via PlayerLevelReq (max_skill_level_requirement_to_support is informational)."
            });
        }
        else if (desc.EffectId.Equals("SupportCastOnCriticalStrike", StringComparison.OrdinalIgnoreCase))
        {
            list.Add(new
            {
                Tone = "info",
                Ru = "CoC в ядре: базовый кулдаун (150 мс), скорость перезарядки (base_cooldown_speed_+%, округление вверх к тику 33 мс), множитель маны, снижение манакоста (base_mana_cost_-%) и множитель урона чар применяются в бою.",
                En = "CoC in core: base cooldown (150 ms), cooldown recovery (base_cooldown_speed_+%, rounded up to 33 ms server ticks), cost multiplier, reduced mana cost (base_mana_cost_-%) and triggered spell damage all apply in combat."
            });
        }
        return list;
    }

    List<object> BuildPreview(GemDescriptor desc, GemOverride ov)
    {
        int[] levels = desc.MaxLevel <= 6 ? [1, desc.MaxLevel, desc.MaxLevel + 1, 10] : [1, 20, 21, 30];
        var result = new List<object>(levels.Length);
        foreach (int lvl in levels)
        {
            var before = _catalog.ReadBaseStats(desc.EffectRow, lvl, quality: 0);
            var after = _catalog.ReadModifiedStats(desc, lvl, ov, quality: 0);
            var changed = new List<object>();

            // Virtual preview rows for non-EffectStats overrides (CostMultiplier, CooldownMs, QualityEffectPct at 20% Q)
            if (desc.IsSupport && ov.CostMultiplierPct is int cm)
            {
                int? stockCm = _catalog.SupportCostMultiplier(desc.EffectRow, lvl);
                if (stockCm is int baseCm && baseCm != cm)
                {
                    changed.Add(new
                    {
                        Stat = "cost_multiplier",
                        LabelRu = "Множитель маны поддержки",
                        LabelEn = "Support cost multiplier",
                        Before = (int?)baseCm,
                        After = (int?)cm,
                        BeforeTextRu = $"{baseCm}%",
                        BeforeTextEn = $"{baseCm}%",
                        AfterTextRu = $"{cm}%",
                        AfterTextEn = $"{cm}%",
                        Kind = cm < baseCm ? "buff" : "nerf",
                    });
                }
            }

            if (ov.CooldownMs is int cd)
            {
                int stockCd = GemBalanceHooks.RunWithoutOverrides(() => Program.Skills.CooldownMs(desc.EffectRow, lvl));
                if (stockCd <= 0 && _catalog.SecondaryEffectRow(desc.EffectRow) is int secRow)
                    stockCd = GemBalanceHooks.RunWithoutOverrides(() => Program.Skills.CooldownMs(secRow, lvl));
                if (stockCd > 0 && stockCd != cd)
                {
                    changed.Add(new
                    {
                        Stat = "cooldown_ms",
                        LabelRu = "Базовый кулдаун",
                        LabelEn = "Base cooldown",
                        Before = (int?)stockCd,
                        After = (int?)cd,
                        BeforeTextRu = $"{stockCd} мс",
                        BeforeTextEn = $"{stockCd} ms",
                        AfterTextRu = $"{cd} мс",
                        AfterTextEn = $"{cd} ms",
                        Kind = cd < stockCd ? "buff" : "nerf",
                    });
                }
            }

            if (Math.Abs(ov.QualityEffectPct) > 1e-6)
            {
                var qStats = _catalog.QualityStatsFor(desc.EffectRow);
                double factor = Math.Max(0.0, (100.0 + ov.QualityEffectPct) / 100.0);
                foreach (var q in qStats)
                {
                    int b20 = q.Permille * 20 / 1000;
                    int a20 = (int)Math.Truncate(q.Permille * 20.0 * factor / 1000.0);
                    if (b20 != a20)
                    {
                        changed.Add(new
                        {
                            Stat = q.StatId + "#q20",
                            LabelRu = StatTextCatalog.Label(q.StatId, true) + " (кач. 20%)",
                            LabelEn = StatTextCatalog.Label(q.StatId, false) + " (20% qual)",
                            Before = (int?)b20,
                            After = (int?)a20,
                            BeforeTextRu = StatTextCatalog.FormatValue(q.StatId, b20, true),
                            BeforeTextEn = StatTextCatalog.FormatValue(q.StatId, b20, false),
                            AfterTextRu = StatTextCatalog.FormatValue(q.StatId, a20, true),
                            AfterTextEn = StatTextCatalog.FormatValue(q.StatId, a20, false),
                            Kind = StatTextCatalog.ClassifyStatDelta(q.StatId, b20, a20),
                        });
                    }
                }
            }

            var allKeys = before.Keys.Union(after.Keys, StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal);
            foreach (string k in allKeys)
            {
                bool hasBefore = before.TryGetValue(k, out int bv);
                bool hasAfter = after.TryGetValue(k, out int av);
                if (!hasBefore || !hasAfter || bv != av)
                {
                    changed.Add(new
                    {
                        Stat = k,
                        LabelRu = StatTextCatalog.Label(k, true),
                        LabelEn = StatTextCatalog.Label(k, false),
                        Before = hasBefore ? (int?)bv : null,
                        After = hasAfter ? (int?)av : null,
                        BeforeTextRu = hasBefore ? StatTextCatalog.FormatValue(k, bv, true) : "—",
                        BeforeTextEn = hasBefore ? StatTextCatalog.FormatValue(k, bv, false) : "—",
                        AfterTextRu = hasAfter ? StatTextCatalog.FormatValue(k, av, true) : "—",
                        AfterTextEn = hasAfter ? StatTextCatalog.FormatValue(k, av, false) : "—",
                        Kind = StatTextCatalog.ClassifyStatDelta(k, hasBefore ? bv : null, hasAfter ? av : null),
                    });
                }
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
