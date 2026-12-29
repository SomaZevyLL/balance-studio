namespace BalanceStudio;

public sealed partial class DeathRecapService
{
    internal readonly record struct SkillLabel(string En, string? Ru);
    sealed record BossKit(int Start, int[] Rows);

    // AtlasBosses.EffectsFor order. Wire ids overlap between monster varieties.
    static readonly BossKit Exarch = new(0x4070, [422, 8250, 8251, 10553, 12177, 12182, 12183, 4563, 7396, 7372, 7397]);
    static readonly BossKit Eater = new(0x4060, [420, 10554, 10555, 7381, 8269, 10259, 10262, 8257, 7383, 7392, 12193, 7400, 7402, 10260, 10263, 10264]);
    static readonly BossKit Maven = new(0x4080, [11748, 11739, 11740, 11741, 11725, 11749, 11750, 11751, 11761]);
    static readonly BossKit Brain = new(0x4090, [11723, 11724, 11726, 11727, 11728, 11730, 11731, 11732, 11752]);
    static readonly BossKit Shaper = new(0x4000, [481, 6093, 6106, 6089, 6092, 6091, 6090, 6111, 3429, 6112, 6113, 6114, 3429]);
    static readonly BossKit Elder = new(0x4010, [406, 9058, 9061, 9062, 9066, 9351, 9330]);
    static readonly BossKit Hunger = new(0x4040, [420, 8252, 7373, 7374, 4564, 4353, 7386, 7388, 7393]);
    static readonly BossKit Star = new(0x4050, [420, 8248, 8249, 10549, 7364, 7365, 12185, 7379, 12186]);
    static readonly BossKit Sirus = new(0x4200, [7008, 7012, 10948, 10949, 6809, 8098, 7019, 7020, 7021, 7022, 7023, 7024, 7025, 7026, 7027, 7028, 7029, 7030, 7031, 9851, 10147, 8100, 10950, 10951, 10952, 10953, 10973, 9690, 10141, 10945, 8099, 10991, 8101, 10974, 7013, 7014]);

    static readonly BossKit ShaperWithElder = new(0x4000, [481, 6093, 6106, 6091, 6090, 6111]);
    static readonly Dictionary<int, SkillLabel> KnownSkills = new()
    {
        [422] = new("Fire Strike", "Огненный удар"),
        [8250] = new("Bug Barrage", "Шквал насекомых"),
        [8251] = new("Murder Lantern", "Смертоносный фонарь"),
        [10553] = new("Exarch Dash Slash", "Рывок Экзарха"),
        [12177] = new("Fire Wall", "Огненная стена"),
        [12182] = new("Summon Flame Wall", "Призыв стены пламени"),
        [12183] = new("Push Flame Wall", "Движущаяся стена пламени"),
        [4563] = new("Bug Mortar", "Огненная мортира"),
        [7396] = new("Lantern Explosion", "Взрыв фонаря"),
        [7372] = new("Exarch Cleave Slash", "Рассекающий удар Экзарха"),
        [7397] = new("Empowered Lantern Explosion", "Усиленный взрыв фонаря"),
        [420] = new("Melee Attack", "Удар в ближнем бою"),
        [10554] = new("Eater Dash", "Рывок Пожирателя"),
        [10555] = new("Dash Slam Windup", "Замах в рывке"),
        [7381] = new("Disintegration Beam", "Луч распада"),
        [8269] = new("Omega Tentacles", "Щупальца Омеги"),
        [10259] = new("Tentacle Cross", "Крест щупалец"),
        [10262] = new("Tentacle Arc", "Дуга щупалец"),
        [8257] = new("Stagger", "Ошеломление"),
        [7383] = new("Dash Slam", "Удар в рывке"),
        [7392] = new("Eater Slam", "Удар Пожирателя"),
        [12193] = new("Doom Laser", "Гибельный луч"),
        [7400] = new("Tentacle Slam", "Удар щупальцем"),
        [7402] = new("Annihilation", "Уничтожение"),
        [10260] = new("Alternate Tentacle Cross", "Повторный крест щупалец"),
        [10263] = new("Alternate Tentacle Arc", "Повторная дуга щупалец"),
        [10264] = new("Empowered Tentacles", "Усиленные щупальца"),
        [11748] = new("Maven Projectile", "Снаряд Мейвен"),
        [11739] = new("Laser Barrage", "Шквал лучей"),
        [11740] = new("Cannon Cast", "Залп пушки"),
        [11741] = new("Circle Slam Windup", "Замах по кругу"),
        [11725] = new("Circle Slam", "Круговой удар"),
        [11749] = new("Cold Cannon", "Ледяная пушка"),
        [11750] = new("Fireball", "Огненный шар"),
        [11751] = new("Fireball Impact", "Взрыв огненного шара"),
        [11761] = new("Volatile Collapse", "Схлопывание сфер"),
        [11723] = new("Charging Beam", "Заряд луча"),
        [11724] = new("Ion Cannon", "Ионная пушка"),
        [11726] = new("Beam Blast", "Взрыв луча"),
        [11727] = new("Blast Windup", "Подготовка взрыва"),
        [11728] = new("Barrage Windup", "Подготовка залпа"),
        [11730] = new("Projectile Blast", "Взрыв снаряда"),
        [11731] = new("Large Barrage", "Большой залп"),
        [11732] = new("Small Barrage", "Малый залп"),
        [11752] = new("Slowing Projectile", "Замедляющий снаряд"),
        [481] = new("Shaper Strike", "Удар Создателя"),
        [6093] = new("Celestial Beam", "Небесный луч"),
        [6106] = new("Accelerating Projectiles", "Ускоряющиеся снаряды"),
        [6089] = new("Retreat", "Отступление"),
        [6092] = new("Banishment", "Изгнание"),
        [6091] = new("Flicker Slam", "Удар из телепорта"),
        [6090] = new("Portal", "Портал"),
        [6111] = new("Bullet Hell", "Шквал снарядов"),
        [3429] = new("Vortex", "Вихрь"),
        [6112] = new("Empowered Barrage I", "Усиленный залп I"),
        [6113] = new("Empowered Barrage II", "Усиленный залп II"),
        [6114] = new("Empowered Barrage III", "Усиленный залп III"),
        [406] = new("Elder Strike", "Удар Древнего"),
        [9058] = new("Siphon", "Вытягивание"),
        [9061] = new("Empowered Siphon", "Усиленное вытягивание"),
        [9062] = new("Slamming Tentacles", "Удары щупалец"),
        [9066] = new("Expanding Nova", "Расширяющаяся волна"),
        [9351] = new("Doom Projectile", "Гибельный снаряд"),
        [9330] = new("Projectile Spell", "Залп чар"),
        [8252] = new("Slam Windup", "Замах"),
        [7373] = new("Hunger Slam", "Удар Голода"),
        [7374] = new("Vomit Channel", "Поток желчи"),
        [4564] = new("Vomit Mortar", "Обстрел желчью"),
        [4353] = new("Drill Charge", "Бурящий рывок"),
        [7386] = new("Stomp", "Топот"),
        [7388] = new("Body Slam", "Удар корпусом"),
        [7393] = new("Sludge Eruption", "Извержение слизи"),
        [8248] = new("Summon Caster", "Призыв мага"),
        [8249] = new("Summon Fighter", "Призыв бойца"),
        [10549] = new("Fire Leap", "Огненный прыжок"),
        [7364] = new("Fire Leap Impact", "Удар в прыжке"),
        [7365] = new("Cold Cascade", "Ледяной каскад"),
        [12185] = new("Comet Barrage", "Шквал комет"),
        [7379] = new("Comet Impact", "Падение кометы"),
        [12186] = new("Laser Spears", "Копья света"),
        [7008] = new("Beam Blast", "Взрыв луча"),
        [7012] = new("Final Beam", "Финальный луч"),
        [10948] = new("Corridor Blast", "Взрыв в коридоре"),
        [10949] = new("Maze Blast", "Взрыв в лабиринте"),
        [6809] = new("Teleport", "Телепорт"),
        [8098] = new("Multiple Beams", "Несколько лучей"),
        [7019] = new("Physical Beam 1", "Физический луч 1"),
        [7020] = new("Physical Beam 2", "Физический луч 2"),
        [7021] = new("Physical Beam 3", "Физический луч 3"),
        [7022] = new("Cold Beam 1", "Ледяной луч 1"),
        [7023] = new("Cold Beam 2", "Ледяной луч 2"),
        [7024] = new("Cold Beam 3", "Ледяной луч 3"),
        [7025] = new("Fire Beam 1", "Огненный луч 1"),
        [7026] = new("Fire Beam 2", "Огненный луч 2"),
        [7027] = new("Fire Beam 3", "Огненный луч 3"),
        [7028] = new("Lightning Beam 1", "Грозовой луч 1"),
        [7029] = new("Lightning Beam 2", "Грозовой луч 2"),
        [7030] = new("Lightning Beam 3", "Грозовой луч 3"),
        [7031] = new("Clone Beam", "Луч клона"),
        [9851] = new("Summon Clones", "Призыв клонов"),
        [10147] = new("Create Clones", "Создание клонов"),
        [8100] = new("Clone Beam Cast", "Заряд луча клона"),
        [10950] = new("Maze Blast II", "Взрыв в лабиринте II"),
        [10951] = new("Maze Blast III", "Взрыв в лабиринте III"),
        [10952] = new("Maze Blast IV", "Взрыв в лабиринте IV"),
        [10953] = new("Maze Blast V", "Взрыв в лабиринте V"),
        [10973] = new("Beam Bomb", "Лучевая бомба"),
        [9690] = new("Obliteration", "Уничтожение"),
        [10141] = new("Meteor Arena", "Метеоритная арена"),
        [10945] = new("Meteor Ground", "След метеорита"),
        [8099] = new("Multiple Beams II", "Несколько лучей II"),
        [10991] = new("Teleport to Centre", "Телепорт в центр"),
        [8101] = new("Empowered Clone Beam", "Усиленный луч клона"),
        [10974] = new("Empowered Beam Bomb", "Усиленная лучевая бомба"),
        [7013] = new("Empowered Beam", "Усиленный луч"),
        [7014] = new("Empowered Final Beam", "Усиленный финальный луч"),
    };

    internal static SkillLabel? BossSkill(string? variety, int id)
    {
        var kit = variety switch
        {
            "Metadata/Monsters/AtlasInvaders/CleansingMonsters/CleansingBoss" or
            "Metadata/Monsters/AtlasInvaders/CleansingMonsters/CleansingBossGauntlet" or "The Searing Exarch" => Exarch,
            "Metadata/Monsters/AtlasInvaders/ConsumeMonsters/ConsumeBoss" or
            "Metadata/Monsters/AtlasInvaders/ConsumeMonsters/ConsumeBossGauntlet" or "The Eater of Worlds" => Eater,
            "Metadata/Monsters/MavenBoss/TheMaven" or "Metadata/Monsters/MavenBoss/TheMavenEnraged_" or
            "Metadata/Monsters/MavenBoss/TheMavenEnragedGauntlet" or "The Maven" => Maven,
            "Metadata/Monsters/MavenBoss/MavenBrainBoss" or "Metadata/Monsters/MavenBoss/MavenBrainBossGauntlet_" or
            "Nucleus of the Maven" => Brain,
            "Metadata/Monsters/AtlasBosses/TheShaperBoss" or "The Shaper" => Shaper,
            "Metadata/Monsters/AtlasBosses/TheShaperBossUberElder" => ShaperWithElder,
            "Metadata/Monsters/AtlasBosses/TheElder/TheElder" or "Metadata/Monsters/AtlasBosses/TheElder/TheElderUber" or "The Elder" => Elder,
            "Metadata/Monsters/AtlasExiles/AtlasExile5" or "Metadata/Monsters/AtlasExiles/AtlasExile5Gauntlet" or
            "Metadata/Monsters/AtlasExiles/AtlasExile5Throne" or "Sirus, Awakener of Worlds" => Sirus,
            "Metadata/Monsters/AtlasInvaders/DoomMonsters/DoomBoss_" or "The Infinite Hunger" => Hunger,
            "Metadata/Monsters/AtlasInvaders/BlackStarMonsters/BlackStarBoss" or "The Black Star" => Star,
            _ => null,
        };
        if (kit is null) return null;
        int index = id - (kit == Sirus && id < 0x4200 ? 0x4000 : kit.Start);
        return (uint)index < kit.Rows.Length ? KnownSkills[kit.Rows[index]] : null;
    }

    static readonly SkillLabel DefaultAttack = new("Default Attack", "Обычная атака");

    static bool IsElder(string? variety) => variety is "The Elder"
        or "Metadata/Monsters/AtlasBosses/TheElder/TheElder" or "Metadata/Monsters/AtlasBosses/TheElder/TheElderUber";

    SkillLabel? Granted(int row, string? variety)
    {
        if (row < 0 || !EnsureGrantedEffectNames().TryGetValue(row, out var name)) return null;
        // GrantedEffects 406 is the common Melee action. Only the Elder calls it Elder Strike.
        if (row == 406 && !IsElder(variety)) return DefaultAttack;
        return KnownSkills.TryGetValue(row, out var translated) ? translated : new(name, null);
    }

    SkillLabel ResolveSkill(in DamageSample sample)
    {
        var actor = sample.Attacker;
        string? variety = actor?.Variety?.Id ?? actor?.Label;
        if (Granted(sample.Effect, variety) is { } direct) return direct;
        if (BossSkill(variety, sample.SkillId) is { } boss) return boss;
        if (actor is not null)
            foreach (var (effect, id) in actor.SkillIds)
                if (id == sample.SkillId && Granted(effect, variety) is { } owned) return owned;
        if (sample.SkillId > 0) return new($"Skill #{sample.SkillId}", $"Умение №{sample.SkillId}");
        return ResolveAttackStyle(sample.AttackFlags) switch
        {
            "Spell" => new("Monster Spell", "Чары монстра"),
            "Ranged" => new("Ranged Attack", "Дальняя атака"),
            "Secondary" => new("Secondary Hit", "Вторичный удар"),
            _ => new("Melee Attack", "Удар в ближнем бою"),
        };
    }

    internal static string CleanMonsterSkillName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return raw;
        string s = raw.Trim();
        // Strip internal PoE monster skill prefixes (MPS, GS, GSS, EGS, GA, etc.) when followed by a word.
        foreach (string prefix in new[] { "MPS", "EGS", "GSS", "GS", "GA", "GAS", "EAS", "EAP", "MPW", "GEA" })
        {
            if (s.Length > prefix.Length + 2 && s.StartsWith(prefix, StringComparison.Ordinal) && char.IsUpper(s[prefix.Length]))
            {
                s = s[prefix.Length..].TrimStart();
                break;
            }
        }
        s = s.Replace("Tantacle", "Tentacle", StringComparison.OrdinalIgnoreCase)
            .Replace("Projecitles", "Projectiles", StringComparison.OrdinalIgnoreCase);
        return s;
    }

    static SkillLabel? LegacySkill(string source, string? name)
    {
        if (name == "Elder Strike" && !IsElder(source)) return DefaultAttack;
        if (name?.StartsWith("Skill #", StringComparison.Ordinal) == true && int.TryParse(name.AsSpan(7), out int id))
            return BossSkill(source, id);
        if (!string.IsNullOrWhiteSpace(name))
        {
            string cleaned = CleanMonsterSkillName(name);
            if (!string.Equals(cleaned, name, StringComparison.Ordinal))
                return new(cleaned, null);
        }
        return null;
    }

    internal static DeathRecapEntry UpgradeHistory(DeathRecapEntry e)
    {
        var effects = e.Effects?.Select(RefreshGroup).ToArray()
            ?? (e.ActiveDebuffs ?? []).Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(LegacyEffect).OfType<DeathEffect>().ToArray();
        var timeline = (e.Timeline ?? []).OrderBy(v => v.OffsetSeconds).Select(v =>
        {
            var skill = LegacySkill(v.Source, v.SkillName);
            string nextName = skill?.En ?? CleanMonsterSkillName(v.SkillName);
            string? nextRu = skill?.Ru ?? (v.SkillNameRu == v.SkillName ? nextName : v.SkillNameRu);
            if (nextName == v.SkillName && nextRu == v.SkillNameRu && (v.Kind != "dot" || v.PreTick)) return v;
            return v with { SkillName = nextName, SkillNameRu = nextRu, PreTick = v.Kind == "dot" };
        }).ToArray();
        var killer = e.KillingBlow;
        if (killer.Effects is not null)
            killer = killer with { Effects = killer.Effects.Select(RefreshGroup).ToArray() };
        if (LegacySkill(killer.Name, killer.SkillName) is { } label)
            killer = killer with { SkillName = label.En, SkillNameRu = label.Ru ?? killer.SkillNameRu };
        else if (!string.IsNullOrEmpty(killer.SkillName))
        {
            string cleaned = CleanMonsterSkillName(killer.SkillName);
            if (cleaned != killer.SkillName)
                killer = killer with { SkillName = cleaned, SkillNameRu = killer.SkillNameRu == killer.SkillName ? cleaned : killer.SkillNameRu };
        }
        if (e.Effects is null && timeline.LastOrDefault() is { Kind: "dot" } dot && killer.SourceKind == "monster"
            && timeline.LastOrDefault(v => v.Kind == "hit") is { } hit && dot.OffsetSeconds > hit.OffsetSeconds)
            killer = new("dot", dot.Source, "", 0, "", "DoT", false, false, dot.Damage, []);
        var cleanedMods = CleanRecordedMapMods(e.MapMods);
        return e with { Effects = effects, ActiveDebuffs = NegativeNames(effects), Timeline = timeline, KillingBlow = killer, MapMods = cleanedMods };
    }
}
