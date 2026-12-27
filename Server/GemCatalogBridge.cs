using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record GemDescriptor(
    string EffectId,
    int EffectRow,
    string Name,
    string BaseItemId,
    int VariantIndex,
    string Colour,
    string Category,
    bool IsSupport,
    bool IsAwakened,
    bool IsExceptional,
    bool IsTransfigured,
    bool IsVaal,
    int MaxLevel,
    int DropLevel,
    IReadOnlyList<string> Tags,
    ItemCatalog.BaseType BaseType,
    ItemCatalog.GemType GemType,
    ItemCatalog.GemVariant Variant);

public sealed record AwakenedHint(string Ru, string En);

public sealed record GemQualityStat(uint StatKey, string StatId, int Permille);

public sealed record GemParametersSnapshot(
    int Level,
    int? CostMultiplier,
    int ManaFlat,
    int ManaPercent,
    int LifeFlat,
    int LifePercent,
    int EsCost,
    int RageCost,
    int ReservationManaFlat,
    double ReservationManaPct,
    int ReservationLifeFlat,
    double ReservationLifePct,
    int CooldownMs,
    int CooldownUses,
    int CastTimeMs,
    double? SpellCritPct,
    double? AttackCritPct,
    double? DamageEffectivenessPct,
    double? BaseMultiplierPct,
    int? AttackSpeedMultiplierPct,
    bool CooldownHookAvailable);

public sealed class GemCatalogBridge
{
    static readonly Dictionary<string, AwakenedHint> KnownAwakenedHints = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Awakened Hextouch Support"] = new(
            "Частично: бонус +1 к лимиту проклятий на 5-м ур. пока не читается из статов саппорта (Curses.cs читает лимит только из статов игрока).",
            "Partial: +1 curse limit at level 5 is not yet read from support gem stats (Curses.cs reads playerStats only)."),
        ["Awakened Elemental Damage with Attacks Support"] = new(
            "Частично: иммунитет к отражению стихийного урона на 5-м ур. не задействован (механика рефлекта ударов игрока отсутствует на сервере).",
            "Partial: elemental reflect immunity at level 5 has no effect (player-hit reflect is not implemented on the server)."),
        ["Awakened Spell Cascade Support"] = new(
            "5-областной крест работает; задержка между областями (support_spell_cascade_area_delay_+%) пока не моделируется.",
            "5-area cross pattern works; per-area delay (support_spell_cascade_area_delay_+%) is not modeled yet."),
        ["Awakened Minion Damage Support"] = new(
            "Базовый множитель и +1 ур. работают; отдельные специфические условные механики миньонов могут быть неполными.",
            "Core damage scaling and +1 gem level work; some specialised minion conditional mechanics remain partial."),
    };

    readonly List<GemDescriptor> _all = [];
    readonly Dictionary<string, GemDescriptor> _byEffectId = new(StringComparer.OrdinalIgnoreCase);
    readonly List<GemDescriptor> _awakened = [];
    readonly Dictionary<int, GemQualityStat[]> _qualityStats = new();
    readonly Dictionary<int, (int Level, int CostMultiplier)[]> _costMultipliersByEffect = new();
    readonly Dictionary<int, int> _secondaryByPrimaryRow = new();
    readonly Dictionary<string, string> _primaryBySecondaryEffectId = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, string> _secondaryEffectIdByPrimary = new(StringComparer.OrdinalIgnoreCase);

    public GemCatalogBridge()
    {
        Build();
        LoadAuxiliaryTables();
    }

    public IReadOnlyList<GemDescriptor> All => _all;
    public IReadOnlyList<GemDescriptor> Awakened => _awakened;
    public GemDescriptor? ByEffectId(string effectId) => _byEffectId.GetValueOrDefault(effectId);

    public int? SecondaryEffectRow(int primaryEffectRow) =>
        _secondaryByPrimaryRow.TryGetValue(primaryEffectRow, out int sec) ? sec : null;

    public string? SecondaryEffectId(string primaryEffectId) =>
        _secondaryEffectIdByPrimary.TryGetValue(primaryEffectId, out var sec) ? sec : null;

    public string? PrimaryEffectIdForSecondary(string secondaryEffectId) =>
        _primaryBySecondaryEffectId.TryGetValue(secondaryEffectId, out var pri) ? pri : null;

    public IReadOnlyList<GemQualityStat> QualityStatsFor(int effectRow)
    {
        var primary = _qualityStats.TryGetValue(effectRow, out var list) ? list : [];
        if (_secondaryByPrimaryRow.TryGetValue(effectRow, out int secRow)
            && _qualityStats.TryGetValue(secRow, out var secList) && secList.Length > 0)
        {
            if (primary.Length == 0) return secList;
            var merged = new List<GemQualityStat>(primary.Length + secList.Length);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var q in primary)
                if (seen.Add(q.StatId)) merged.Add(q);
            foreach (var q in secList)
                if (seen.Add(q.StatId)) merged.Add(q);
            return merged;
        }
        return primary;
    }

    public IReadOnlyList<GemQualityStat> DirectQualityStatsFor(int effectRow) =>
        _qualityStats.TryGetValue(effectRow, out var list) ? list : [];

    public int? SupportCostMultiplier(int effectRow, int level)
    {
        if (!_costMultipliersByEffect.TryGetValue(effectRow, out var rows) || rows.Length == 0) return null;
        int bestIdx = 0;
        int bestDiff = Math.Abs(rows[0].Level - level);
        for (int i = 1; i < rows.Length; i++)
        {
            if (rows[i].Level == level) return rows[i].CostMultiplier;
            int diff = Math.Abs(rows[i].Level - level);
            if (diff < bestDiff) { bestDiff = diff; bestIdx = i; }
        }
        return rows[bestIdx].CostMultiplier;
    }

    public GemParametersSnapshot ReadParameters(GemDescriptor desc, int level)
    {
        var skills = Program.Skills;
        var (manaFlat, manaPct, lifeFlat, lifePct) = skills.BaseResourceCosts(desc.EffectRow, level);
        int rageCost = skills.BaseRageCost(desc.EffectRow, level);
        var baseRaw = ReadBaseStats(desc.EffectRow, level, 0);
        int esCost = baseRaw.GetValueOrDefault("base_es_cost");
        if (esCost <= 0) esCost = baseRaw.GetValueOrDefault("es_cost");

        var res = skills.Reservation(desc.EffectRow, level);
        int resManaFlat = res?.ManaFlat ?? 0;
        double resManaPct = res is not null && res.Value.ManaPercent > 0 ? Math.Round(res.Value.ManaPercent / 100.0, 2) : 0;
        int resLifeFlat = res?.LifeFlat ?? 0;
        double resLifePct = res is not null && res.Value.LifePercent > 0 ? Math.Round(res.Value.LifePercent / 100.0, 2) : 0;

        int cooldownMs = GemBalanceHooks.RunWithoutOverrides(() => skills.CooldownMs(desc.EffectRow, level));
        int cooldownUses = skills.CooldownUses(desc.EffectRow, level);
        int? secRow = SecondaryEffectRow(desc.EffectRow);
        if (cooldownMs <= 0 && secRow is int sr)
        {
            cooldownMs = GemBalanceHooks.RunWithoutOverrides(() => skills.CooldownMs(sr, level));
            if (cooldownUses <= 0) cooldownUses = skills.CooldownUses(sr, level);
        }
        int castTimeMs = skills.CastTimeMs(desc.EffectRow);
        double? spellCrit = skills.SpellCritChance(desc.EffectRow, level) is int sc && sc > 0 ? Math.Round(sc / 100.0, 2) : null;
        double? attackCrit = skills.AttackCritChance(desc.EffectRow, level) is int ac && ac > 0 ? Math.Round(ac / 100.0, 2) : null;

        double? dmgEff = null;
        double? baseMult = null;
        if (!desc.IsSupport)
        {
            var (bm, added) = skills.DamageCoefficients(desc.EffectRow, level);
            int rawEff = skills.DamageEffectiveness(desc.EffectRow, level);
            if (rawEff > 0) dmgEff = Math.Round(rawEff / 100.0, 1);
            else if (added > 0 && added != 10000) dmgEff = Math.Round(added / 100.0, 1);
            if (bm > 0 && (skills.IsAttack(desc.EffectRow) || bm != 10000))
                baseMult = Math.Round(bm / 100.0, 1);
        }

        int? atkSpdMult = null;
        int rawAtkSpd = skills.AttackSpeedMultiplier(desc.EffectRow, level);
        if (!desc.IsSupport && skills.IsAttack(desc.EffectRow))
            atkSpdMult = 100 + rawAtkSpd;

        int? costMult = desc.IsSupport
            ? SupportCostMultiplier(desc.EffectRow, level) ?? (secRow is int srCm ? SupportCostMultiplier(srCm, level) : null)
            : null;

        return new GemParametersSnapshot(
            level,
            costMult,
            manaFlat,
            manaPct,
            lifeFlat,
            lifePct,
            esCost,
            rageCost,
            resManaFlat,
            resManaPct,
            resLifeFlat,
            resLifePct,
            cooldownMs,
            cooldownUses,
            castTimeMs,
            spellCrit,
            attackCrit,
            dmgEff,
            baseMult,
            atkSpdMult,
            GemBalanceHooks.IsCooldownHookAvailable);
    }

    public static AwakenedHint? HintFor(string gemName) =>
        KnownAwakenedHints.TryGetValue(gemName, out var h) ? h : null;

    void LoadAuxiliaryTables()
    {
        var statNames = Program.Stats?.Names;
        if (ClientTables.TableOrNull("GrantedEffectQualityStats") is { } qualTable && statNames is not null)
        {
            foreach (var r in qualTable)
            {
                int effectRow = r.IntOrNull("GrantedEffectsKey") ?? -1;
                if (effectRow < 0 || _qualityStats.ContainsKey(effectRow)) continue;
                int[] keys = r.Ints("StatsKeys");
                int[] vals = r.Ints("StatsValuesPermille");
                int len = Math.Min(keys.Length, vals.Length);
                if (len <= 0) continue;
                var list = new List<GemQualityStat>(len);
                for (int i = 0; i < len; i++)
                {
                    int statRow = keys[i];
                    if (statRow < 0 || statRow >= statNames.Count) continue;
                    string statId = statNames[statRow];
                    if (string.IsNullOrEmpty(statId)) continue;
                    list.Add(new((uint)statRow + 1, statId, vals[i]));
                }
                if (list.Count > 0) _qualityStats[effectRow] = [.. list];
            }
        }

        if (ClientTables.TableOrNull("GrantedEffectsPerLevel") is { } geplTable)
        {
            var grouped = new Dictionary<int, List<(int Level, int CostMultiplier)>>();
            foreach (var r in geplTable)
            {
                int effectRow = r.IntOrNull("GrantedEffect") ?? -1;
                if (effectRow < 0) continue;
                int level = r.IntOrNull("Level") ?? 1;
                int costMult = r.IntOrNull("CostMultiplier") ?? 100;
                if (!grouped.TryGetValue(effectRow, out var list))
                    grouped[effectRow] = list = [];
                list.Add((level, costMult));
            }
            foreach (var (effectRow, list) in grouped)
                _costMultipliersByEffect[effectRow] = [.. list];
        }

        // Link dual-effect support gems (e.g. SupportCastOnCriticalStrike -> SupportCastOnCritTriggered,
        // SupportCastWhileChannelling -> SupportCastWhileChannellingTriggered, SupportHextouch -> SupportCurseOnHitCurse)
        // so cooldowns, quality stats, support damage, and hooks apply seamlessly to both halves.
        var skills = Program.Skills;
        if (skills is not null && ClientTables.TableOrNull("GemEffects") is { } gemEffects)
        {
            foreach (var r in gemEffects)
            {
                int primaryRow = r.IntOrNull("GrantedEffect") ?? -1;
                int secondaryRow = r.IntOrNull("GrantedEffect2") ?? -1;
                if (primaryRow < 0 || secondaryRow < 0 || primaryRow == secondaryRow) continue;
                string? priId = skills.EffectId(primaryRow);
                string? secId = skills.EffectId(secondaryRow);
                if (string.IsNullOrWhiteSpace(priId) || string.IsNullOrWhiteSpace(secId)) continue;
                if (!_byEffectId.TryGetValue(priId, out var priDesc) || !priDesc.IsSupport) continue;
                // Skip if secondary is itself a standalone editable gem in the catalog
                if (_byEffectId.ContainsKey(secId)) continue;
                _secondaryByPrimaryRow.TryAdd(primaryRow, secondaryRow);
                _secondaryEffectIdByPrimary.TryAdd(priId, secId);
                _primaryBySecondaryEffectId.TryAdd(secId, priId);
            }
        }
    }

    void Build()
    {
        var items = Program.Items;
        var skills = Program.Skills;
        if (items is null || skills is null) return;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddPair(ItemCatalog.BaseType type, ItemCatalog.GemVariant variant)
        {
            if (variant.Effect < 0) return;
            var gem = items.Gem(type);
            if (gem is null) return;
            string? effectId = skills.EffectId(variant.Effect);
            if (string.IsNullOrWhiteSpace(effectId)) return;
            if (type.Id.Contains("Royale", StringComparison.OrdinalIgnoreCase)
                || effectId.Contains("Royale", StringComparison.OrdinalIgnoreCase)
                || variant.Name.Contains("Royale", StringComparison.OrdinalIgnoreCase))
                return;
            if (!seen.Add(effectId)) return;

            bool isSupport = gem.IsSupport;
            bool isAwakened = gem.IsAwakened;
            bool isExceptional = gem.IsExceptional;
            bool isTransfigured = variant.Index > 0 && !gem.IsVaal;
            bool isVaal = gem.IsVaal;

            string category = isAwakened ? "awakened"
                : isExceptional ? "exceptional"
                : isTransfigured ? "transfigured"
                : isSupport ? "support"
                : "normal";

            string colour = gem.Colour switch
            {
                1 => "str",
                2 => "dex",
                3 => "int",
                _ => "white",
            };

            var tags = CollectTags(skills, variant.Effect, type.Row, variant.Index, isSupport, isAwakened, isExceptional, isVaal, isTransfigured);
            var desc = new GemDescriptor(
                effectId,
                variant.Effect,
                variant.Name,
                type.Id,
                variant.Index,
                colour,
                category,
                isSupport,
                isAwakened,
                isExceptional,
                isTransfigured,
                isVaal,
                Math.Max(1, gem.MaxLevel),
                type.DropLevel,
                tags,
                type,
                gem,
                variant);

            _all.Add(desc);
            _byEffectId[effectId] = desc;
            if (isAwakened) _awakened.Add(desc);
        }

        foreach (bool support in new[] { false, true })
            for (int colour = 1; colour <= 4; colour++)
                foreach (var (t, v) in items.FullShopGems(colour, support, ordinaryOnly: true))
                    AddPair(t, v);

        foreach (var (t, v) in items.ExceptionalShopGems())
            AddPair(t, v);

        foreach (var (t, v) in items.AwakenedShopGems())
            AddPair(t, v);

        _all.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        _awakened.Sort((a, b) =>
        {
            int cmp = a.IsExceptional.CompareTo(b.IsExceptional);
            return cmp != 0 ? cmp : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        });
    }

    static IReadOnlyList<string> CollectTags(SkillCatalog skills, int effectRow, int gemRow, int variantIndex,
        bool isSupport, bool isAwakened, bool isExceptional, bool isVaal, bool isTransfigured)
    {
        var tags = new List<string>(14);
        if (isSupport) tags.Add("Support");
        if (isAwakened) tags.Add("Awakened");
        if (isExceptional) tags.Add("Exceptional");
        if (isVaal) tags.Add("Vaal");
        if (isTransfigured) tags.Add("Transfigured");
        if (skills.IsAttack(effectRow) || skills.GemHasTag(gemRow, variantIndex, "attack")) tags.Add("Attack");
        if (skills.IsMelee(effectRow) || skills.GemHasTag(gemRow, variantIndex, "melee")) tags.Add("Melee");
        if (skills.IsSpell(effectRow) || skills.GemHasTag(gemRow, variantIndex, "spell")) tags.Add("Spell");
        if (skills.IsProjectile(effectRow) || skills.GemHasTag(gemRow, variantIndex, "projectile")) tags.Add("Projectile");
        if (skills.IsArea(effectRow) || skills.GemHasTag(gemRow, variantIndex, "aoe")) tags.Add("AoE");
        if (skills.IsAura(effectRow) || skills.GemHasTag(gemRow, variantIndex, "aura")) tags.Add("Aura");
        if (skills.GemHasTag(gemRow, variantIndex, "herald")
            || (skills.EffectId(effectRow) is { } heraldId && heraldId.StartsWith("Herald", StringComparison.Ordinal)))
            tags.Add("Herald");
        if (skills.GemHasTag(gemRow, variantIndex, "golem")
            || (skills.EffectId(effectRow) is { } golemId
                && golemId.StartsWith("Summon", StringComparison.Ordinal)
                && golemId.Contains("Golem", StringComparison.Ordinal)))
            tags.Add("Golem");
        if (skills.IsNova(effectRow) || skills.GemHasTag(gemRow, variantIndex, "nova")) tags.Add("Nova");
        if (skills.IsBrand(effectRow) || skills.GemHasTag(gemRow, variantIndex, "brand")) tags.Add("Brand");
        if (skills.IsInstant(effectRow)) tags.Add("Instant");
        if (skills.HasType(effectRow, "Minion") || skills.GemHasTag(gemRow, variantIndex, "minion")) tags.Add("Minion");
        if (skills.HasType(effectRow, "Totem") || skills.HasType(effectRow, "SummonsTotem") || skills.GemHasTag(gemRow, variantIndex, "totem")) tags.Add("Totem");
        if (skills.HasType(effectRow, "Trap") || skills.HasType(effectRow, "Trapped") || skills.GemHasTag(gemRow, variantIndex, "trap")) tags.Add("Trap");
        if (skills.HasType(effectRow, "Mine") || skills.HasType(effectRow, "RemoteMined") || skills.GemHasTag(gemRow, variantIndex, "mine")) tags.Add("Mine");
        if (skills.HasType(effectRow, "AppliesCurse") || skills.HasType(effectRow, "Hex") || skills.HasType(effectRow, "Mark")
            || skills.GemHasTag(gemRow, variantIndex, "curse") || skills.GemHasTag(gemRow, variantIndex, "hex") || skills.GemHasTag(gemRow, variantIndex, "mark"))
            tags.Add("Curse");
        if (skills.IsWarcry(effectRow) || skills.GemHasTag(gemRow, variantIndex, "warcry")) tags.Add("Warcry");
        if (skills.IsChannelled(effectRow) || skills.GemHasTag(gemRow, variantIndex, "channelling")) tags.Add("Channel");
        if (skills.IsTravel(effectRow) || skills.GemHasTag(gemRow, variantIndex, "travel")) tags.Add("Travel");
        if (skills.IsGuard(effectRow) || skills.GemHasTag(gemRow, variantIndex, "guard")) tags.Add("Guard");
        if (skills.IsStrike(effectRow) || skills.GemHasTag(gemRow, variantIndex, "strike")) tags.Add("Strike");
        if (skills.HasType(effectRow, "Slam") || skills.GemHasTag(gemRow, variantIndex, "slam")) tags.Add("Slam");
        if (skills.HasType(effectRow, "Fire") || skills.GemHasTag(gemRow, variantIndex, "fire")) tags.Add("Fire");
        if (skills.HasType(effectRow, "Cold") || skills.GemHasTag(gemRow, variantIndex, "cold")) tags.Add("Cold");
        if (skills.HasType(effectRow, "Lightning") || skills.GemHasTag(gemRow, variantIndex, "lightning")) tags.Add("Lightning");
        if (skills.HasType(effectRow, "Chaos") || skills.GemHasTag(gemRow, variantIndex, "chaos")) tags.Add("Chaos");
        if (skills.HasType(effectRow, "Physical") || skills.GemHasTag(gemRow, variantIndex, "physical")) tags.Add("Physical");
        return tags;
    }

    public Item CreateGemItem(GemDescriptor desc, int level = 1, int quality = 0)
    {
        int clampedLevel = Math.Clamp(level, 1, Math.Max(1, desc.MaxLevel));
        int exp = desc.GemType.ExperienceFor(clampedLevel);
        byte qual = (byte)Math.Clamp(quality, 0, 23);
        return ItemCatalog.Create(desc.BaseType) with
        {
            GemVariant = Math.Max(0, desc.VariantIndex),
            GemExperience = exp,
            Quality = qual,
        };
    }

    public List<GemDescriptor> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return [];
        string q = query.Trim();
        var exact = _all.Where(g => g.Name.Equals(q, StringComparison.OrdinalIgnoreCase)
            || g.EffectId.Equals(q, StringComparison.OrdinalIgnoreCase)).ToList();
        if (exact.Count > 0) return exact;
        return _all.Where(g => g.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
            || g.EffectId.Contains(q, StringComparison.OrdinalIgnoreCase)).Take(12).ToList();
    }

    public Dictionary<string, int> ReadBaseStats(int effectRow, int level, int quality = 0)
    {
        var raw = GemBalanceHooks.RunWithoutOverrides(() => Program.Skills.EffectStats(effectRow, level, quality));
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (key, val) in raw)
        {
            string name = Program.Stats.Name(key);
            if (string.IsNullOrEmpty(name)) name = $"#{key}";
            map[name] = val;
        }
        if (_secondaryByPrimaryRow.TryGetValue(effectRow, out int secRow))
        {
            var secRaw = GemBalanceHooks.RunWithoutOverrides(() => Program.Skills.EffectStats(secRow, level, quality));
            foreach (var (key, val) in secRaw)
            {
                string name = Program.Stats.Name(key);
                if (string.IsNullOrEmpty(name)) name = $"#{key}";
                map.TryAdd(name, val);
            }
        }
        return map;
    }

    public Dictionary<string, int> ReadModifiedStats(GemDescriptor desc, int level, GemOverride? ov, int quality = 0)
    {
        var raw = GemBalanceHooks.RunWithoutOverrides(() => Program.Skills.EffectStats(desc.EffectRow, level, quality));
        var dict = new Dictionary<uint, int>(raw.Count + 8);
        foreach (var (k, v) in raw) dict[k] = v;
        if (_secondaryByPrimaryRow.TryGetValue(desc.EffectRow, out int secRow))
        {
            var secRaw = GemBalanceHooks.RunWithoutOverrides(() => Program.Skills.EffectStats(secRow, level, quality));
            foreach (var (k, v) in secRaw) dict.TryAdd(k, v);
        }
        if (ov is not null && !ov.IsEmpty)
        {
            Dictionary<uint, int>? stockBase = null;
            if (ov.StatOverrides is { Count: > 0 } || ov.RemovedStats is { Count: > 0 })
            {
                if (quality == 0)
                {
                    stockBase = new Dictionary<uint, int>(dict);
                }
                else
                {
                    var zeroRaw = GemBalanceHooks.RunWithoutOverrides(() => Program.Skills.EffectStats(desc.EffectRow, level, 0));
                    stockBase = new Dictionary<uint, int>(zeroRaw.Count + 4);
                    foreach (var (k, v) in zeroRaw) stockBase[k] = v;
                    if (_secondaryByPrimaryRow.TryGetValue(desc.EffectRow, out int secRow0))
                    {
                        var secZero = GemBalanceHooks.RunWithoutOverrides(() => Program.Skills.EffectStats(secRow0, level, 0));
                        foreach (var (k, v) in secZero) stockBase.TryAdd(k, v);
                    }
                }
            }
            GemBalanceHooks.ApplyToEffectStats(desc, level, ov, dict, desc.EffectRow, stockBase);
            if (!desc.IsSupport) GemBalanceHooks.ApplyActiveQuality(desc.EffectRow, level, quality, ov, dict);
            int effectiveQuality = desc.IsSupport ? quality : Math.Clamp(quality + ov.BonusQuality, 0, 200);
            if (effectiveQuality > 0 && GemBalanceHooks.HasQualityChanges(ov))
                GemBalanceHooks.ApplyQualityChanges(desc.EffectRow, level, QualityStatsFor(desc.EffectRow), effectiveQuality, ov, dict);
        }

        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (key, val) in dict)
        {
            string name = Program.Stats.Name(key);
            if (string.IsNullOrEmpty(name)) name = $"#{key}";
            map[name] = val;
        }
        return map;
    }

    public string BuildPatchNotes(BalanceSnapshot snap, bool ru)
    {
        var lines = new List<string>();
        lines.Add(ru ? "=== Balance Studio: Патчноут ===" : "=== Balance Studio: Patch Notes ===");
        if (snap.GemsByEffectId.Count == 0)
        {
            lines.Add(ru ? "Нет изменённых гемов." : "No modified gems.");
        }
        else
        {
            foreach (var (effectId, ov) in snap.GemsByEffectId.OrderBy(kv => _byEffectId.GetValueOrDefault(kv.Key)?.Name ?? kv.Key))
            {
                string name = _byEffectId.GetValueOrDefault(effectId)?.Name ?? effectId;
                var parts = new List<string>();
                if (Math.Abs(ov.DamagePct) > 1e-6) parts.Add(ru ? $"Урон {FmtPct(ov.DamagePct)}" : $"Damage {FmtPct(ov.DamagePct)}");
                if (Math.Abs(ov.DamagePerLevelPct) > 1e-6) parts.Add(ru ? $"Урон/ур {FmtPct(ov.DamagePerLevelPct)}" : $"Dmg/lvl {FmtPct(ov.DamagePerLevelPct)}");
                if (Math.Abs(ov.SpeedPct) > 1e-6) parts.Add(ru ? $"Скорость {FmtPct(ov.SpeedPct)}" : $"Speed {FmtPct(ov.SpeedPct)}");
                if (ov.FlatRadius != 0) parts.Add(ru ? $"Радиус {FmtSigned(ov.FlatRadius)}" : $"Radius {FmtSigned(ov.FlatRadius)}");
                if (Math.Abs(ov.AoePct) > 1e-6) parts.Add(ru ? $"AoE {FmtPct(ov.AoePct)}" : $"AoE {FmtPct(ov.AoePct)}");
                if (Math.Abs(ov.EffectStrengthPct) > 1e-6) parts.Add(ru ? $"Сила эффекта {FmtPct(ov.EffectStrengthPct)}" : $"Effect {FmtPct(ov.EffectStrengthPct)}");
                if (ov.BonusLevel != 0) parts.Add(ru ? $"Уровень {FmtSigned(ov.BonusLevel)}" : $"Level {FmtSigned(ov.BonusLevel)}");
                if (ov.BonusQuality != 0) parts.Add(ru ? $"Качество {FmtSigned(ov.BonusQuality)}%" : $"Quality {FmtSigned(ov.BonusQuality)}%");
                if (Math.Abs(ov.QualityEffectPct) > 1e-6) parts.Add(ru ? $"Эффект качества {FmtPct(ov.QualityEffectPct)}" : $"Quality effect {FmtPct(ov.QualityEffectPct)}");
                if (ov.CostMultiplierPct is int cm) parts.Add(ru ? $"Множитель маны {cm}%" : $"Cost multiplier {cm}%");
                if (Math.Abs(ov.ManaCostPct) > 1e-6) parts.Add(ru ? $"Затраты маны {FmtPct(ov.ManaCostPct)}" : $"Mana cost {FmtPct(ov.ManaCostPct)}");
                if (ov.CooldownMs is int cd) parts.Add(ru ? $"Кулдаун {cd} мс" : $"Cooldown {cd} ms");
                if (Math.Abs(ov.CooldownSpeedPct) > 1e-6) parts.Add(ru ? $"Перезарядка {FmtPct(ov.CooldownSpeedPct)}" : $"Cooldown recovery {FmtPct(ov.CooldownSpeedPct)}");
                if (ov.CastTimeMs is int ct) parts.Add(ru ? $"Время каста {ct} мс" : $"Cast time {ct} ms");
                if (Math.Abs(ov.BaseCritBonusPct) > 1e-6) parts.Add(ru ? $"Баз. крит {FmtPct(ov.BaseCritBonusPct)}" : $"Base crit {FmtPct(ov.BaseCritBonusPct)}");
                if (ov.StatOverrides.Count > 0)
                {
                    foreach (var (sk, sv) in ov.StatOverrides)
                        parts.Add($"{StatTextCatalog.Label(sk, ru)}: {StatTextCatalog.FormatValue(sk, sv, ru)}");
                }
                if (ov.RemovedStats is { Count: > 0 })
                {
                    foreach (string rk in ov.RemovedStats)
                        parts.Add(ru ? $"Удалено: {StatTextCatalog.Label(rk, true)}" : $"Removed: {StatTextCatalog.Label(rk, false)}");
                }
                if (ov.RemovedQualityStats is { Count: > 0 })
                {
                    foreach (string rq in ov.RemovedQualityStats)
                        parts.Add(ru ? $"Удалено качество: {StatTextCatalog.Label(rq, true)}" : $"Removed quality: {StatTextCatalog.Label(rq, false)}");
                }
                if (ov.QualityOverrides is { Count: > 0 })
                {
                    foreach (var (qk, qPermille) in ov.QualityOverrides)
                    {
                        double per1 = qPermille / 1000.0;
                        parts.Add(ru
                            ? $"Качество ({StatTextCatalog.Label(qk, true)}): {StatTextCatalog.FormatDoubleValue(qk, per1, true)}/1%"
                            : $"Quality ({StatTextCatalog.Label(qk, false)}): {StatTextCatalog.FormatDoubleValue(qk, per1, false)}/1%");
                    }
                }
                if (parts.Count > 0)
                    lines.Add($"• {name}: {string.Join(", ", parts)}");
            }
        }
        return string.Join(Environment.NewLine, lines);
    }

    static string FmtPct(double v) => v >= 0 ? $"+{v:0.##}%" : $"{v:0.##}%";
    static string FmtSigned(int v) => v >= 0 ? $"+{v}" : $"{v}";
}
