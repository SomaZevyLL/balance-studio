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

    public GemCatalogBridge()
    {
        Build();
    }

    public IReadOnlyList<GemDescriptor> All => _all;
    public IReadOnlyList<GemDescriptor> Awakened => _awakened;
    public GemDescriptor? ByEffectId(string effectId) => _byEffectId.GetValueOrDefault(effectId);

    public static AwakenedHint? HintFor(string gemName) =>
        KnownAwakenedHints.TryGetValue(gemName, out var h) ? h : null;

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

            var tags = CollectTags(skills, variant.Effect, isSupport, isAwakened, isExceptional, isVaal, isTransfigured);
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

    static IReadOnlyList<string> CollectTags(SkillCatalog skills, int effectRow, bool isSupport, bool isAwakened,
        bool isExceptional, bool isVaal, bool isTransfigured)
    {
        var tags = new List<string>(8);
        if (isSupport) tags.Add("Support");
        if (isAwakened) tags.Add("Awakened");
        if (isExceptional) tags.Add("Exceptional");
        if (isVaal) tags.Add("Vaal");
        if (isTransfigured) tags.Add("Transfigured");
        if (skills.IsAttack(effectRow)) tags.Add("Attack");
        if (skills.IsMelee(effectRow)) tags.Add("Melee");
        if (skills.IsSpell(effectRow)) tags.Add("Spell");
        if (skills.IsProjectile(effectRow)) tags.Add("Projectile");
        if (skills.IsArea(effectRow)) tags.Add("AoE");
        if (skills.IsAura(effectRow)) tags.Add("Aura");
        if (skills.IsNova(effectRow)) tags.Add("Nova");
        if (skills.IsBrand(effectRow)) tags.Add("Brand");
        if (skills.IsInstant(effectRow)) tags.Add("Instant");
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
        return map;
    }

    public Dictionary<string, int> ReadModifiedStats(GemDescriptor desc, int level, GemOverride? ov, int quality = 0)
    {
        var raw = GemBalanceHooks.RunWithoutOverrides(() => Program.Skills.EffectStats(desc.EffectRow, level, quality));
        var dict = new Dictionary<uint, int>(raw.Count + 8);
        foreach (var (k, v) in raw) dict[k] = v;
        if (ov is not null && !ov.IsEmpty)
        {
            GemBalanceHooks.ApplyToEffectStats(desc, level, ov, dict);
            if (!desc.IsSupport) GemBalanceHooks.ApplyActiveQuality(desc.EffectRow, level, quality, ov, dict);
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
                if (ov.StatOverrides.Count > 0)
                {
                    foreach (var (sk, sv) in ov.StatOverrides)
                        parts.Add($"{sk}={sv}");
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
