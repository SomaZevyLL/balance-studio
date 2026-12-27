using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    async Task<bool> TryHandleGemsApiAsync(StudioHttpContext ctx, string method, string path)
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
            var qualityStats = BuildQualityStatsPayload(desc, ov);
            var statItems = BuildStatItemsPayload(desc, baseStats, ov);
            var notes = BuildGemNotes(desc, ov, _catalog);
            var preview = BuildPreview(desc, ov);
            bool supportsEffectStrength = GemBalanceHooks.SupportsEffectStrength(desc, baseStats);
            bool hasGemXpQualityLimit = GemBalanceHooks.HasGemXpQualityLimit(desc, _catalog);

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
                    SupportsEffectStrength = supportsEffectStrength,
                    HasGemXpQualityLimit = hasGemXpQualityLimit,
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
                QualityStats = BuildQualityStatsPayload(desc, norm),
                StatItems = BuildStatItemsPayload(desc, baseStats, norm),
                Notes = BuildGemNotes(desc, norm, _catalog),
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
                QualityStats = BuildQualityStatsPayload(desc, saved),
                StatItems = BuildStatItemsPayload(desc, baseStats, saved),
                Notes = BuildGemNotes(desc, saved, _catalog),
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
                Ok = true,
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

    internal static async Task SaveAwakenedAsync(StudioHttpContext ctx, BalanceStudioState state)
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

    async Task<bool> RejectUnknownStatAsync(StudioHttpContext ctx, GemOverride? value)
    {
        if (value is null) return false;
        IEnumerable<string> allKeys = Enumerable.Empty<string>();
        if (value.StatOverrides is { Count: > 0 }) allKeys = allKeys.Concat(value.StatOverrides.Keys);
        if (value.RemovedStats is { Count: > 0 }) allKeys = allKeys.Concat(value.RemovedStats);
        if (value.QualityOverrides is { Count: > 0 }) allKeys = allKeys.Concat(value.QualityOverrides.Keys);
        if (value.RemovedQualityStats is { Count: > 0 }) allKeys = allKeys.Concat(value.RemovedQualityStats);
        foreach (string name in allKeys)
        {
            if (string.IsNullOrWhiteSpace(name)) continue;
            if (GemBalanceHooks.ResolveStatKey(name) is uint key && key > 0 && key <= Program.Stats.Names.Count) continue;
            await WriteJsonAsync(ctx, 400, new { Code = "unknown_stat", Stat = name }).ConfigureAwait(false);
            return true;
        }
        return false;
    }

    List<object> BuildQualityStatsPayload(GemDescriptor desc, GemOverride? ov = null)
    {
        var qStats = _catalog.QualityStatsFor(desc.EffectRow);
        var removedSet = ov?.RemovedQualityStats is { Count: > 0 }
            ? new HashSet<string>(ov.RemovedQualityStats, StringComparer.Ordinal)
            : null;
        var overrides = ov?.QualityOverrides;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var list = new List<object>(qStats.Count + (overrides?.Count ?? 0));

        foreach (var q in qStats)
        {
            seen.Add(q.StatId);
            double at1 = Math.Round(q.Permille / 1000.0, 3);
            int at20 = q.Permille * 20 / 1000;
            bool isRemoved = removedSet is not null && removedSet.Contains(q.StatId);
            int? overridePermille = !isRemoved && overrides is not null && overrides.TryGetValue(q.StatId, out int cp) ? cp : null;
            var meta = StatTextCatalog.ValueFormatMeta(q.StatId);
            var caveat = StatTextCatalog.StatCaveat(desc.EffectId, q.StatId);
            list.Add(new
            {
                Key = q.StatId,
                LabelRu = StatTextCatalog.Label(q.StatId, ru: true),
                LabelEn = StatTextCatalog.Label(q.StatId, ru: false),
                q.Permille,
                OverridePermille = overridePermille,
                IsNative = true,
                IsRemoved = isRemoved,
                At1 = at1,
                At20 = at20,
                Value1Ru = StatTextCatalog.FormatDoubleValue(q.StatId, at1, ru: true),
                Value1En = StatTextCatalog.FormatDoubleValue(q.StatId, at1, ru: false),
                Value20Ru = StatTextCatalog.FormatValue(q.StatId, at20, ru: true),
                Value20En = StatTextCatalog.FormatValue(q.StatId, at20, ru: false),
                Line20Ru = StatTextCatalog.FormatStatLine(q.StatId, at20, ru: true),
                Line20En = StatTextCatalog.FormatStatLine(q.StatId, at20, ru: false),
                CaveatRu = caveat?.Ru,
                CaveatEn = caveat?.En,
                Fmt = new { meta.Percent, meta.Divisor, meta.UnitRu, meta.UnitEn, meta.Signed },
            });
        }

        if (overrides is { Count: > 0 })
        {
            foreach (var (rawKey, cp) in overrides.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            {
                string key = GemBalanceHooks.ResolveStatKey(rawKey) is uint resolvedKey
                    ? Program.Stats.Name(resolvedKey) ?? rawKey
                    : rawKey;
                if (!seen.Add(key)) continue;
                double at1 = Math.Round(cp / 1000.0, 3);
                int at20 = cp * 20 / 1000;
                var meta = StatTextCatalog.ValueFormatMeta(key);
                var caveat = StatTextCatalog.StatCaveat(desc.EffectId, key);
                list.Add(new
                {
                    Key = key,
                    LabelRu = StatTextCatalog.Label(key, ru: true),
                    LabelEn = StatTextCatalog.Label(key, ru: false),
                    Permille = 0,
                    OverridePermille = (int?)cp,
                    IsNative = false,
                    IsRemoved = false,
                    At1 = at1,
                    At20 = at20,
                    Value1Ru = StatTextCatalog.FormatDoubleValue(key, at1, ru: true),
                    Value1En = StatTextCatalog.FormatDoubleValue(key, at1, ru: false),
                    Value20Ru = StatTextCatalog.FormatValue(key, at20, ru: true),
                    Value20En = StatTextCatalog.FormatValue(key, at20, ru: false),
                    Line20Ru = StatTextCatalog.FormatStatLine(key, at20, ru: true),
                    Line20En = StatTextCatalog.FormatStatLine(key, at20, ru: false),
                    CaveatRu = caveat?.Ru,
                    CaveatEn = caveat?.En,
                    Fmt = new { meta.Percent, meta.Divisor, meta.UnitRu, meta.UnitEn, meta.Signed },
                });
            }
        }
        return list;
    }

    static List<object> BuildStatItemsPayload(GemDescriptor desc, Dictionary<string, int> baseStats, GemOverride ov)
    {
        var removedSet = ov.RemovedStats is { Count: > 0 }
            ? new HashSet<string>(ov.RemovedStats, StringComparer.Ordinal)
            : null;
        var keys = baseStats.Keys
            .Union(ov.StatOverrides.Keys, StringComparer.Ordinal)
            .Union(ov.RemovedStats ?? [], StringComparer.Ordinal)
            .OrderBy(k => k, StringComparer.Ordinal);
        var list = new List<object>();
        foreach (string k in keys)
        {
            bool hasBase = baseStats.TryGetValue(k, out int bv);
            bool hasOv = ov.StatOverrides.TryGetValue(k, out int ovVal);
            bool isRemoved = !hasOv && removedSet is not null && removedSet.Contains(k);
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
                IsRemoved = isRemoved,
                IsProtected = StatTextCatalog.IsProtectedSystemStat(k),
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

    internal static List<GemEditorNote> BuildGemNotes(GemDescriptor desc, GemOverride? ov = null, GemCatalogBridge? catalog = null)
    {
        var list = new List<GemEditorNote>();
        if (desc.EffectId.Equals("SupportCastWhenDamageTaken", StringComparison.OrdinalIgnoreCase))
        {
            list.Add(new GemEditorNote(
                "info",
                "CWDT в ядре: порог урона, множитель урона, базовый кулдаун, скорость перезарядки (base_cooldown_speed_+%), множитель маны и снижение манакоста (base_mana_cost_-%) применяются в бою. Ограничение уровня поддерживаемых камней ядро берёт напрямую из PlayerLevelReq.",
                "CWDT in core: damage threshold, more/less damage, base cooldown, cooldown recovery (base_cooldown_speed_+%), cost multiplier, and reduced mana cost (base_mana_cost_-%) all apply in combat. Max supported gem level is checked directly via PlayerLevelReq."));
        }
        else if (desc.EffectId.Equals("SupportCastOnCriticalStrike", StringComparison.OrdinalIgnoreCase))
        {
            list.Add(new GemEditorNote(
                "info",
                "CoC в ядре: базовый кулдаун (150 мс), скорость перезарядки (base_cooldown_speed_+%, округление вверх к тику 33 мс), множитель маны, снижение манакоста (base_mana_cost_-%) и множитель урона чар применяются в бою.",
                "CoC in core: base cooldown (150 ms), cooldown recovery (base_cooldown_speed_+%, rounded up to 33 ms server ticks), cost multiplier, reduced mana cost (base_mana_cost_-%) and triggered spell damage all apply in combat."));
        }

        if (ov?.StatOverrides is { Count: > 0 } statOv)
        {
            if (statOv.ContainsKey("local_support_gem_max_skill_level_requirement_to_support"))
            {
                list.Add(new GemEditorNote(
                    "warn",
                    "Ограничение ядра: правка local_support_gem_max_skill_level_requirement_to_support не поднимает фактический лимит уровня поддерживаемых умений CWDT — ядро сравнивает требования по уровню напрямую из базовых таблиц игры без публичного хука.",
                    "Core limit: overriding local_support_gem_max_skill_level_requirement_to_support does not raise CWDT's supported skill level cap — the core compares level requirements directly from game tables without a public hook."));
            }

            if (!desc.IsSupport && !desc.Tags.Contains("Instant"))
            {
                bool hasZeroCast = (statOv.TryGetValue("base_spell_cast_time_ms", out int castMs) && castMs <= 0)
                    || (statOv.TryGetValue("base_spell_cast_time_ms_override", out int castOvMs) && castOvMs <= 0)
                    || (statOv.TryGetValue("base_skill_is_instant", out int bi) && bi != 0)
                    || (statOv.TryGetValue("skill_is_instant", out int si) && si != 0);
                if (hasZeroCast)
                {
                    list.Add(new GemEditorNote(
                        "warn",
                        "Ограничение ядра: не-мгновенное заклинание нельзя сделать мгновенным (0 мс) без правки ядра — при значении <= 0 ядро откатывается к базовым таблицам игры, а признак мгновенности зашит в типе умения. Используйте поле «Время каста (мс)» (от 50 мс) или «Скорость».",
                        "Core limit: a non-instant spell cannot be made instant (0 ms) without core changes — on <= 0 the core falls back to game tables, and instant cast eligibility is fixed in skill types. Use Cast Time (ms) (min 50 ms) or Speed instead."));
                }
            }
        }

        if (GemBalanceHooks.HasGemXpQualityLimit(desc, catalog))
        {
            list.Add(new GemEditorNote(
                "warn",
                "Ограничение ядра (Empower / Enlighten / Enhance): бонус опыта от качества (local_gem_experience_gain_+%) читается ядром напрямую из базовых таблиц игры без публичного хука. «Масштаб эффекта качества» и правка этого стата не ускоряют прокачку камня (добавленные вами другие статы качества работают штатно).",
                "Core limit (Empower / Enlighten / Enhance): quality gem XP bonus (local_gem_experience_gain_+%) is read by the core directly from game tables without a public hook. Quality Effect Scale and editing this stat do not change gem XP gain (other custom added quality stats still apply normally)."));
        }

        return list;
    }

    public sealed record GemEditorNote(string Tone, string Ru, string En);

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

            if (GemBalanceHooks.HasQualityChanges(ov))
            {
                var qStats = _catalog.QualityStatsFor(desc.EffectRow);
                double factor = Math.Max(0.0, (100.0 + ov.QualityEffectPct) / 100.0);
                var removedQ = ov.RemovedQualityStats is { Count: > 0 }
                    ? new HashSet<string>(ov.RemovedQualityStats, StringComparer.Ordinal)
                    : null;
                var handledQ = new HashSet<string>(StringComparer.Ordinal);

                foreach (var q in qStats)
                {
                    handledQ.Add(q.StatId);
                    int b20 = q.Permille * 20 / 1000;
                    bool isRemoved = removedQ is not null && removedQ.Contains(q.StatId);
                    if (isRemoved)
                    {
                        changed.Add(new
                        {
                            Stat = q.StatId + "#q20",
                            LabelRu = StatTextCatalog.Label(q.StatId, true) + " (кач. 20%)",
                            LabelEn = StatTextCatalog.Label(q.StatId, false) + " (20% qual)",
                            Before = (int?)b20,
                            After = (int?)null,
                            BeforeTextRu = StatTextCatalog.FormatValue(q.StatId, b20, true),
                            BeforeTextEn = StatTextCatalog.FormatValue(q.StatId, b20, false),
                            AfterTextRu = "Удалено",
                            AfterTextEn = "Removed",
                            Kind = StatTextCatalog.ClassifyStatDelta(q.StatId, b20, 0),
                        });
                        continue;
                    }
                    int effPermille = ov.QualityOverrides is not null && ov.QualityOverrides.TryGetValue(q.StatId, out int cp)
                        ? cp : q.Permille;
                    int a20 = (int)Math.Truncate(effPermille * 20.0 * factor / 1000.0);
                    if (b20 != a20 || effPermille != q.Permille)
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

                if (ov.QualityOverrides is { Count: > 0 })
                {
                    foreach (var (rawKey, cp) in ov.QualityOverrides.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                    {
                        string statKey = GemBalanceHooks.ResolveStatKey(rawKey) is uint rk
                            ? Program.Stats.Name(rk) ?? rawKey
                            : rawKey;
                        if (handledQ.Contains(statKey)) continue;
                        int a20 = (int)Math.Truncate(cp * 20.0 * factor / 1000.0);
                        double per1 = Math.Round(cp * factor / 1000.0, 3);
                        changed.Add(new
                        {
                            Stat = statKey + "#q20",
                            LabelRu = StatTextCatalog.Label(statKey, true) + " (кач. 20%)",
                            LabelEn = StatTextCatalog.Label(statKey, false) + " (20% qual)",
                            Before = (int?)null,
                            After = (int?)a20,
                            BeforeTextRu = "—",
                            BeforeTextEn = "—",
                            AfterTextRu = a20 != 0 ? StatTextCatalog.FormatValue(statKey, a20, true) : $"{StatTextCatalog.FormatDoubleValue(statKey, per1, true)}/1%",
                            AfterTextEn = a20 != 0 ? StatTextCatalog.FormatValue(statKey, a20, false) : $"{StatTextCatalog.FormatDoubleValue(statKey, per1, false)}/1%",
                            Kind = StatTextCatalog.ClassifyStatDelta(statKey, null, a20 != 0 ? a20 : cp),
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
                    bool removed = hasBefore && !hasAfter;
                    changed.Add(new
                    {
                        Stat = k,
                        LabelRu = StatTextCatalog.Label(k, true),
                        LabelEn = StatTextCatalog.Label(k, false),
                        Before = hasBefore ? (int?)bv : null,
                        After = hasAfter ? (int?)av : null,
                        BeforeTextRu = hasBefore ? StatTextCatalog.FormatValue(k, bv, true) : "—",
                        BeforeTextEn = hasBefore ? StatTextCatalog.FormatValue(k, bv, false) : "—",
                        AfterTextRu = removed ? "Удалено" : (hasAfter ? StatTextCatalog.FormatValue(k, av, true) : "—"),
                        AfterTextEn = removed ? "Removed" : (hasAfter ? StatTextCatalog.FormatValue(k, av, false) : "—"),
                        Kind = StatTextCatalog.ClassifyStatDelta(k, hasBefore ? bv : null, removed ? 0 : (hasAfter ? av : null)),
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
