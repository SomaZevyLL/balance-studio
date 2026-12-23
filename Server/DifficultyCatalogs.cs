using System.Text.Json;
using GameServer.Core;
using GameServer.Core.World;

namespace BalanceStudio;

public sealed record BossCatalogEntry(
    string Key,
    string Category,
    string NameRu,
    string NameEn,
    string SubtitleRu,
    string SubtitleEn,
    bool IsUber,
    bool IsMultiPhase,
    string[] VarietyIds,
    string[] AreaIds);

public sealed record BossCategoryMeta(string Key, string NameRu, string NameEn);

public sealed record LeagueMechanicMeta(
    string Key,
    int BitIndex,
    string Group,
    string NameRu,
    string NameEn,
    string DescRu,
    string DescEn,
    bool UsesContentState,
    bool UsesDynamicCheck);

/// <summary>
/// Server-side catalog of real LocalExile bosses (5 categories: pinnacle, guardian, league, act, map)
/// with full multi-phase VarietyId grouping and Normal vs Uber Pinnacle separation.
/// </summary>
public sealed class DifficultyBossCatalog
{
    public static readonly BossCategoryMeta[] Categories =
    [
        new("pinnacle", "Вершинные и Уберы", "Pinnacle & Uber"),
        new("guardian", "Хранители и Завоеватели", "Guardians & Conquerors"),
        new("league", "Лиговые боссы", "League Bosses"),
        new("act", "Боссы актов", "Act Bosses"),
        new("map", "Боссы карт", "Map Bosses"),
    ];

    static readonly object InitLock = new();
    static DifficultyBossCatalog? _shared;
    public static DifficultyBossCatalog Shared
    {
        get
        {
            if (_shared is { } existing) return existing;
            lock (InitLock) return _shared ??= Build();
        }
    }

    public IReadOnlyList<BossCatalogEntry> All { get; }
    readonly Dictionary<string, BossCatalogEntry> _byKey;
    readonly Dictionary<string, (BossCatalogEntry? Normal, BossCatalogEntry? Uber)> _byVariety;

    DifficultyBossCatalog(
        List<BossCatalogEntry> all,
        Dictionary<string, BossCatalogEntry> byKey,
        Dictionary<string, (BossCatalogEntry? Normal, BossCatalogEntry? Uber)> byVariety)
    {
        All = all;
        _byKey = byKey;
        _byVariety = byVariety;
    }

    public BossCatalogEntry? ByKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && _byKey.TryGetValue(key.Trim(), out var entry) ? entry : null;

    /// <summary>
    /// Resolves a spawned monster variety to its canonical BossCatalogEntry, respecting Normal vs Uber encounter mode.
    /// </summary>
    public BossCatalogEntry? Resolve(string? varietyId, bool isUberArea)
    {
        if (string.IsNullOrWhiteSpace(varietyId)) return null;
        if (!_byVariety.TryGetValue(varietyId, out var pair)) return null;
        if (isUberArea && pair.Uber is not null) return pair.Uber;
        return pair.Normal ?? pair.Uber;
    }

    public IReadOnlyList<BossCatalogEntry> Search(string? query, string? category, int limit = 80)
    {
        string q = (query ?? "").Trim();
        string cat = (category ?? "").Trim().ToLowerInvariant();
        bool filterCat = cat.Length > 0 && cat != "all";
        limit = Math.Clamp(limit, 1, 300);

        var scored = new List<(int Score, BossCatalogEntry Entry)>();
        for (int i = 0; i < All.Count; i++)
        {
            var e = All[i];
            if (filterCat && !string.Equals(e.Category, cat, StringComparison.OrdinalIgnoreCase))
                continue;
            if (q.Length == 0)
            {
                scored.Add((0, e));
                continue;
            }

            int score = ScoreMatch(e, q);
            if (score > 0) scored.Add((score, e));
        }

        if (q.Length > 0)
            scored.Sort((a, b) =>
            {
                int cmp = b.Score.CompareTo(a.Score);
                if (cmp != 0) return cmp;
                return CategoryOrder(a.Entry.Category).CompareTo(CategoryOrder(b.Entry.Category));
            });

        return scored.Take(limit).Select(x => x.Entry).ToList();
    }

    static int CategoryOrder(string cat) => cat switch
    {
        "pinnacle" => 0,
        "guardian" => 1,
        "league" => 2,
        "act" => 3,
        _ => 4,
    };

    static int ScoreMatch(BossCatalogEntry e, string q)
    {
        if (e.NameEn.Equals(q, StringComparison.OrdinalIgnoreCase) || e.NameRu.Equals(q, StringComparison.OrdinalIgnoreCase))
            return 1000;
        if (e.NameEn.StartsWith(q, StringComparison.OrdinalIgnoreCase) || e.NameRu.StartsWith(q, StringComparison.OrdinalIgnoreCase))
            return 500;
        if (e.NameEn.Contains(q, StringComparison.OrdinalIgnoreCase) || e.NameRu.Contains(q, StringComparison.OrdinalIgnoreCase))
            return 250;
        if (e.SubtitleEn.Contains(q, StringComparison.OrdinalIgnoreCase) || e.SubtitleRu.Contains(q, StringComparison.OrdinalIgnoreCase))
            return 120;
        if (e.Key.Contains(q, StringComparison.OrdinalIgnoreCase))
            return 80;
        for (int i = 0; i < e.VarietyIds.Length; i++)
            if (e.VarietyIds[i].Contains(q, StringComparison.OrdinalIgnoreCase))
                return 40;
        return 0;
    }

    static DifficultyBossCatalog Build()
    {
        var all = new List<BossCatalogEntry>(512);
        var byKey = new Dictionary<string, BossCatalogEntry>(StringComparer.OrdinalIgnoreCase);
        var byVariety = new Dictionary<string, (BossCatalogEntry? Normal, BossCatalogEntry? Uber)>(StringComparer.OrdinalIgnoreCase);
        var claimedVarieties = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Register(BossCatalogEntry entry)
        {
            if (byKey.ContainsKey(entry.Key)) return;
            all.Add(entry);
            byKey[entry.Key] = entry;
            foreach (string vid in entry.VarietyIds)
            {
                if (string.IsNullOrWhiteSpace(vid)) continue;
                claimedVarieties.Add(vid);
                var prev = byVariety.GetValueOrDefault(vid);
                if (entry.IsUber)
                    byVariety[vid] = (prev.Normal, prev.Uber ?? entry);
                else
                    byVariety[vid] = (prev.Normal ?? entry, prev.Uber);
            }
        }

        // ---- 1. Curated Pinnacle & Uber Bosses (Normal + Uber separated cleanly) ----
        BossCatalogEntry Pin(string key, string ru, string en, string subRu, string subEn, bool uber, bool multi, string[] vids, string[] areas) =>
            new(key, "pinnacle", ru, en, subRu, subEn, uber, multi, vids, areas);

        string[] shaperVids =
        [
            "Metadata/Monsters/AtlasBosses/TheShaperBoss",
            "Metadata/Monsters/AtlasBosses/TheShaperBossGauntlet",
            "Metadata/Monsters/AtlasBosses/TheShaperBossBeamOnly",
            "Metadata/Monsters/AtlasBosses/TheShaperBossProjectilesOnly",
            "Metadata/Monsters/AtlasBosses/TheShaperBossMeleeOnly",
        ];
        Register(Pin("pinnacle:shaper", "Создатель", "The Shaper", "Обитель Создателя · 3 фазы + клоны", "The Shaper's Realm · 3 phases + clones", false, true, shaperVids, ["MapWorldsShapersRealm", "MapAtlasShapersRealm"]));
        Register(Pin("pinnacle:shaper_uber", "Убер-Создатель", "Uber Shaper", "Обитель Создателя (ур. 85) · все фазы и клоны", "The Shaper's Realm (Lv 85) · all phases & clones", true, true, shaperVids, ["MapWorldsShapersRealm"]));

        string[] elderVids =
        [
            "Metadata/Monsters/AtlasBosses/TheElder/TheElder",
            "Metadata/Monsters/AtlasBosses/TheElder/TheElderGauntlet",
        ];
        Register(Pin("pinnacle:elder", "Древний", "The Elder", "Отсутствие ценности и смысла · все фазы", "Absence of Value and Meaning · all phases", false, true, elderVids, ["MapWorldsElderArena"]));

        string[] uberElderVids =
        [
            "Metadata/Monsters/AtlasBosses/TheElder/TheElderUber",
            "Metadata/Monsters/AtlasBosses/TheShaperBossUberElder",
            "Metadata/Monsters/AtlasBosses/TheElder/TheElderUberGauntlet",
        ];
        Register(Pin("pinnacle:uber_elder", "Убер-Древний", "Uber Elder", "Древний + Создатель (ур. 84) · обе цели", "Elder + Shaper (Lv 84) · both bosses", false, true, uberElderVids, ["MapWorldsElderArenaUber"]));
        Register(Pin("pinnacle:uber_uber_elder", "Убер Убер-Древний", "Uber Uber Elder", "Древний + Создатель (ур. 85) · обе цели", "Elder + Shaper (Lv 85) · both bosses", true, true, uberElderVids, ["MapWorldsElderArenaUber"]));

        string[] sirusVids =
        [
            "Metadata/Monsters/AtlasExiles/AtlasExile5",
            "Metadata/Monsters/AtlasExiles/AtlasExile5Throne",
            "Metadata/Monsters/AtlasExiles/AtlasExile5Apparition",
            "Metadata/Monsters/AtlasExiles/AtlasExile5ApparitionDetached",
            "Metadata/Monsters/AtlasExiles/AtlasExile5Gauntlet",
        ];
        Register(Pin("pinnacle:sirus", "Сирус, Пробудитель миров", "Sirus, Awakener of Worlds", "Око Бури · Трон + Тело + Проекция", "Eye of the Storm · Throne + Body + Apparition", false, true, sirusVids, ["AtlasExilesBoss5"]));
        Register(Pin("pinnacle:sirus_uber", "Убер-Сирус", "Uber Sirus", "Око Бури (ур. 85) · все фазы и проекция", "Eye of the Storm (Lv 85) · all phases & apparition", true, true, sirusVids, ["AtlasExilesBoss5"]));

        string[] mavenVids =
        [
            "Metadata/Monsters/MavenBoss/MavenBrainBoss",
            "Metadata/Monsters/MavenBoss/TheMaven",
            "Metadata/Monsters/MavenBoss/TheMavenEnraged_",
            "Metadata/Monsters/MavenBoss/MavenBrainBossGauntlet_",
            "Metadata/Monsters/MavenBoss/TheMavenEnragedGauntlet",
        ];
        Register(Pin("pinnacle:maven", "Мейвен", "The Maven", "Отсутствие милосердия · Тело Мейвен + Ядро", "Absence of Mercy and Empathy · Maven + Nucleus", false, true, mavenVids, ["MavenBoss"]));
        Register(Pin("pinnacle:maven_uber", "Убер-Мейвен", "Uber Maven", "Отсутствие милосердия (ур. 85) · Тело + Ядро", "Absence of Mercy and Empathy (Lv 85) · Maven + Nucleus", true, true, mavenVids, ["MavenBoss"]));

        string[] eaterVids =
        [
            "Metadata/Monsters/AtlasInvaders/ConsumeMonsters/ConsumeBoss",
            "Metadata/Monsters/AtlasInvaders/ConsumeMonsters/ConsumeBossGauntlet",
        ];
        Register(Pin("pinnacle:eater", "Пожиратель миров", "The Eater of Worlds", "Отсутствие симметрии · все фазы", "Absence of Symmetry and Harmony · all phases", false, true, eaterVids, ["MapWorldsPrimordialBoss4"]));
        Register(Pin("pinnacle:eater_uber", "Убер-Пожиратель миров", "Uber Eater of Worlds", "Отсутствие симметрии (ур. 85) · все фазы", "Absence of Symmetry and Harmony (Lv 85) · all phases", true, true, eaterVids, ["MapWorldsPrimordialBoss4"]));

        string[] exarchVids =
        [
            "Metadata/Monsters/AtlasInvaders/CleansingMonsters/CleansingBoss",
            "Metadata/Monsters/AtlasInvaders/CleansingMonsters/CleansingBossGauntlet",
        ];
        Register(Pin("pinnacle:exarch", "Пламенный экзарх", "The Searing Exarch", "Отсутствие терпения · все фазы", "Absence of Patience and Wisdom · all phases", false, true, exarchVids, ["MapWorldsPrimordialBoss3"]));
        Register(Pin("pinnacle:exarch_uber", "Убер-Пламенный экзарх", "Uber Searing Exarch", "Отсутствие терпения (ур. 85) · все фазы", "Absence of Patience and Wisdom (Lv 85) · all phases", true, true, exarchVids, ["MapWorldsPrimordialBoss3"]));

        string[] venariusVids = ["Metadata/Monsters/LeagueSynthesis/SynthesisVenariusBoss"];
        Register(Pin("pinnacle:venarius", "Венарий (Кора)", "Venarius (Cortex)", "Кора Синтеза · все фазы", "Cortex · all phases", false, true, venariusVids, ["Synthesis_MapBoss"]));
        Register(Pin("pinnacle:venarius_uber", "Убер-Венарий (Убер-Кора)", "Uber Venarius (Uber Cortex)", "Кора (ур. 85) · все фазы", "Cortex (Lv 85) · all phases", true, true, venariusVids, ["Synthesis_MapBoss"]));

        Register(Pin("pinnacle:incarnation_neglect", "Воплощение Забвения", "Incarnation of Neglect", "Память Атласа · обычная версия", "Originator Memory · Normal", false, true,
            ["Metadata/Monsters/AtlasMemory/IgnoranceBoss/IgnoranceBoss", "Metadata/Monsters/AtlasMemory/IgnoranceBoss/IgnoranceBossGAUNTLET_"], ["MapWorldsMemoryBoss2"]));
        Register(Pin("pinnacle:incarnation_neglect_uber", "Убер-Воплощение Забвения", "Uber Incarnation of Neglect", "Память Атласа (ур. 85) · убер-версия", "Originator Memory (Lv 85) · Uber", true, true,
            ["Metadata/Monsters/AtlasMemory/IgnoranceBoss/IgnoranceBossUBER", "Metadata/Monsters/AtlasMemory/IgnoranceBoss/IgnoranceBossUBERGAUNTLET"], ["MapWorldsMemoryBoss2_Uber"]));

        Register(Pin("pinnacle:incarnation_fear", "Воплощение Страха", "Incarnation of Fear", "Память Атласа · обычная версия", "Originator Memory · Normal", false, false,
            ["Metadata/Monsters/AtlasMemory/AngerBoss", "Metadata/Monsters/AtlasMemory/AngerBossGAUNTLET"], ["MapWorldsMemoryBoss1"]));
        Register(Pin("pinnacle:incarnation_fear_uber", "Убер-Воплощение Страха", "Uber Incarnation of Fear", "Память Атласа (ур. 85) · убер-версия", "Originator Memory (Lv 85) · Uber", true, false,
            ["Metadata/Monsters/AtlasMemory/AngerBossUBER", "Metadata/Monsters/AtlasMemory/AngerBossUBERGAUNTLET_"], ["MapWorldsMemoryBoss1_Uber"]));

        Register(Pin("pinnacle:incarnation_dread", "Воплощение Ужаса", "Incarnation of Dread", "Память Атласа · обычная версия", "Originator Memory · Normal", false, true,
            ["Metadata/Monsters/AtlasMemory/BenevolenceBoss", "Metadata/Monsters/AtlasMemory/BenevolenceBossGAUNTLET"], ["MapWorldsMemoryBoss3"]));
        Register(Pin("pinnacle:incarnation_dread_uber", "Убер-Воплощение Ужаса", "Uber Incarnation of Dread", "Память Атласа (ур. 85) · босс и носители фаз", "Originator Memory (Lv 85) · boss & phase bearers", true, true,
            ["Metadata/Monsters/AtlasMemory/BenevolenceBossUBER", "Metadata/Monsters/AtlasMemory/BenevolenceBossGAUNTLETUBER", "Metadata/Monsters/AtlasMemory/IgnoranceBoss/BenevolenceBossBlue", "Metadata/Monsters/AtlasMemory/AngerBoss/BenevolenceBossRed"], ["MapWorldsMemoryBoss3_Uber"]));

        Register(Pin("pinnacle:atziri", "Атзири, Королева ваал", "Atziri, Queen of the Vaal", "Вершина жертвоприношений (ур. 70)", "The Apex of Sacrifice (Lv 70)", false, true,
            ["Metadata/Monsters/Atziri/Atziri", "Metadata/Monsters/Atziri/AtziriMirror"], ["MapAtziri1"]));
        Register(Pin("pinnacle:atziri_uber", "Убер-Атзири", "Uber Atziri", "Заманивающая бездна (ур. 80)", "The Alluring Abyss (Lv 80)", true, true,
            ["Metadata/Monsters/Atziri/Atziri2", "Metadata/Monsters/Atziri/AtziriMirror2"], ["MapAtziri2"]));

        Register(Pin("pinnacle:infinite_hunger", "Бесконечный голод", "The Infinite Hunger", "Зловонная пучина · все фазы", "Seething Chyme · all phases", false, true,
            ["Metadata/Monsters/AtlasInvaders/DoomMonsters/DoomBoss_"], ["MapWorldsPrimordialBoss1"]));
        Register(Pin("pinnacle:black_star", "Чёрная звезда", "The Black Star", "Полярное приглашение · босс и клоны", "Polaric Void · boss & clones", false, true,
            ["Metadata/Monsters/AtlasInvaders/BlackStarMonsters/BlackStarBoss", "Metadata/Monsters/AtlasInvaders/BlackStarMonsters/BlackStarBossCasterClone", "Metadata/Monsters/AtlasInvaders/BlackStarMonsters/BlackStarBossMeleeClone"], ["MapWorldsPrimordialBoss2"]));

        // ---- 2. Curated Guardians, Conquerors & Synthesis Guardians ----
        BossCatalogEntry Guard(string key, string ru, string en, string subRu, string subEn, bool multi, string[] vids, string[] areas) =>
            new(key, "guardian", ru, en, subRu, subEn, false, multi, vids, areas);

        Register(Guard("guardian:minotaur", "Хранитель Минотавра", "Guardian of the Minotaur", "Хранитель Создателя · Лабиринт Минотавра", "Shaper Guardian · Maze of the Minotaur", false, ["Metadata/Monsters/AtlasBosses/MinotaurBoss"], ["MapWorldsMinotaur"]));
        Register(Guard("guardian:hydra", "Хранитель Гидры", "Guardian of the Hydra", "Хранитель Создателя · Логово Гидры", "Shaper Guardian · Lair of the Hydra", false, ["Metadata/Monsters/AtlasBosses/HydraBoss"], ["MapWorldsHydra"]));
        Register(Guard("guardian:chimera", "Хранитель Химеры", "Guardian of the Chimera", "Хранитель Создателя · Яма Химеры", "Shaper Guardian · Pit of the Chimera", true, ["Metadata/Monsters/AtlasBosses/ChimeraBoss"], ["MapWorldsChimera"]));
        Register(Guard("guardian:phoenix", "Хранитель Феникса", "Guardian of the Phoenix", "Хранитель Создателя · Кузница Феникса", "Shaper Guardian · Forge of the Phoenix", false, ["Metadata/Monsters/AtlasBosses/PhoenixBoss"], ["MapWorldsPhoenix"]));

        Register(Guard("guardian:enslaver", "Поработитель", "The Enslaver", "Хранитель Древнего · 3 фазы арены", "Elder Guardian · 3 arena phases", true, ["Metadata/Monsters/AtlasBosses/TheElder/ElderGuardian1"], []));
        Register(Guard("guardian:eradicator", "Искоренитель", "The Eradicator", "Хранитель Древнего · 3 фазы арены", "Elder Guardian · 3 arena phases", true, ["Metadata/Monsters/AtlasBosses/TheElder/ElderGuardian2"], []));
        Register(Guard("guardian:constrictor", "Душитель", "The Constrictor", "Хранитель Древнего · 3 фазы арены", "Elder Guardian · 3 arena phases", true, ["Metadata/Monsters/AtlasBosses/TheElder/ElderGuardian3"], []));
        Register(Guard("guardian:purifier", "Очиститель", "The Purifier", "Хранитель Древнего · 3 фазы арены", "Elder Guardian · 3 arena phases", true, ["Metadata/Monsters/AtlasBosses/TheElder/ElderGuardian4_"], []));

        Register(Guard("guardian:baran", "Баран, Крестоносец", "Baran, The Crusader", "Завоеватель Атласа · Цитадель и Приглашение", "Atlas Conqueror · Citadel & Invitation", true,
            ["Metadata/Monsters/AtlasExiles/AtlasExile1", "Metadata/Monsters/AtlasExiles/AtlasExile1Apparition", "Metadata/Monsters/AtlasExiles/AtlasExile1ApparitionUber"], ["AtlasExilesBoss1", "AtlasExilesBoss1Uber"]));
        Register(Guard("guardian:veritania", "Веритания, Искупительница", "Veritania, The Redeemer", "Завоеватель Атласа · Цитадель и Приглашение", "Atlas Conqueror · Citadel & Invitation", true,
            ["Metadata/Monsters/AtlasExiles/AtlasExile2_", "Metadata/Monsters/AtlasExiles/AtlasExile2Apparition", "Metadata/Monsters/AtlasExiles/AtlasExile2ApparitionUber"], ["AtlasExilesBoss2", "AtlasExilesBoss2Uber"]));
        Register(Guard("guardian:al_hezmin", "Аль-Хезмин, Охотник", "Al-Hezmin, The Hunter", "Завоеватель Атласа · Цитадель и Приглашение", "Atlas Conqueror · Citadel & Invitation", true,
            ["Metadata/Monsters/AtlasExiles/AtlasExile3", "Metadata/Monsters/AtlasExiles/AtlasExile3Apparition", "Metadata/Monsters/AtlasExiles/AtlasExile3ApparitionUber"], ["AtlasExilesBoss3", "AtlasExilesBoss3Uber"]));
        Register(Guard("guardian:drox", "Дрокс, Военачальник", "Drox, The Warlord", "Завоеватель Атласа · Цитадель и Приглашение", "Atlas Conqueror · Citadel & Invitation", true,
            ["Metadata/Monsters/AtlasExiles/AtlasExile4", "Metadata/Monsters/AtlasExiles/AtlasExile4Apparition", "Metadata/Monsters/AtlasExiles/AtlasExile4ApparitionUber"], ["AtlasExilesBoss4", "AtlasExilesBoss4Uber"]));

        Register(Guard("guardian:synth_altered", "Хранитель Синтеза · Изменённый", "Altered Distant Memory Guardian", "Далёкое воспоминание Синтеза", "Synthesis Distant Memory", true, ["Metadata/Monsters/LeagueSynthesis/SynthesisSoulstealerGuardian1"], ["Synthesis_MapGuardian1"]));
        Register(Guard("guardian:synth_augmented", "Хранитель Синтеза · Усиленный", "Augmented Distant Memory Guardian", "Далёкое воспоминание Синтеза", "Synthesis Distant Memory", true, ["Metadata/Monsters/LeagueSynthesis/SynthesisSoulstealerGuardian2"], ["Synthesis_MapGuardian2"]));
        Register(Guard("guardian:synth_twisted", "Хранитель Синтеза · Искажённый", "Twisted Distant Memory Guardian", "Далёкое воспоминание Синтеза", "Synthesis Distant Memory", true, ["Metadata/Monsters/LeagueSynthesis/SynthesisSoulstealerGuardian3"], ["Synthesis_MapGuardian3"]));
        Register(Guard("guardian:synth_rewritten", "Хранитель Синтеза · Переписанный", "Rewritten Distant Memory Guardian", "Далёкое воспоминание Синтеза", "Synthesis Distant Memory", true, ["Metadata/Monsters/LeagueSynthesis/SynthesisSoulstealerGuardian4__"], ["Synthesis_MapGuardian4"]));

        Register(Guard("guardian:frag_neglect", "Осколок Забвения", "Fragment of Neglect", "Мини-босс нитей памяти", "Memory Thread Miniboss", true, ["Metadata/Monsters/AtlasMemory/FragmentOfIgnorance/FragmentOfIgnorance__", "Metadata/Monsters/AtlasMemory/FragmentOfIgnorance/FragmentOfIgnorance__STANDALONE"], ["MapWorldsCourtyardOfWasting"]));
        Register(Guard("guardian:frag_fear", "Осколок Страха", "Fragment of Fear", "Мини-босс нитей памяти", "Memory Thread Miniboss", true, ["Metadata/Monsters/AtlasMemory/FragmentOfAnger", "Metadata/Monsters/AtlasMemory/FragmentOfAngerSTANDALONE"], ["MapWorldsChambersOfImpurity"]));
        Register(Guard("guardian:frag_dread", "Осколок Ужаса", "Fragment of Dread", "Мини-босс нитей памяти", "Memory Thread Miniboss", true, ["Metadata/Monsters/AtlasMemory/FragmentOfBenevolence", "Metadata/Monsters/AtlasMemory/FragmentOfBenevolenceSTANDALONE_"], ["MapWorldsTheatreOfLies"]));

        // ---- 3. Curated League Bosses ----
        BossCatalogEntry League(string key, string ru, string en, string subRu, string subEn, bool multi, string[] vids, string[] areas) =>
            new(key, "league", ru, en, subRu, subEn, false, multi, vids, areas);

        Register(League("league:catarina", "Катарина, Повелительница нежити", "Catarina, Master of Undeath", "Предательство (Синдикат) · обе фазы арены", "Betrayal Mastermind · both arena phases", true,
            ["Metadata/Monsters/LeagueBetrayal/BetrayalCatarina1", "Metadata/Monsters/LeagueBetrayal/BetrayalCatarina2"], ["BetrayalMastermindFight"]));
        Register(League("league:king_in_mists", "Король в туманах", "The King in the Mists", "Диколесье · гуманоидная и древесная фазы", "Crux of Nothingness · humanoid & treant phases", true,
            ["Metadata/Monsters/LeagueAzmeri/VoodooKingBoss/VoodooKingBoss", "Metadata/Monsters/LeagueAzmeri/VoodooKingBoss/VoodooKingBoss2", "Metadata/Monsters/LeagueAzmeri/VoodooKingBoss/VoodooKingBoss3"], ["AzmeriLeagueBoss"]));
        Register(League("league:lycia", "Лиция, Вестница Бича", "Lycia, Herald of the Scourge", "Святилище (Sanctum) · 1-я и истинная 2-я фаза", "Sanctum · Floor 4 & Beyond true form", true,
            ["Metadata/Monsters/LeagueSanctum/Boss/LyciaBoss", "Metadata/Monsters/LeagueSanctum/Boss/Lycia2Boss"], ["SanctumLycia2"]));
        Register(League("league:trialmaster", "Мастер испытаний", "The Trialmaster", "Ультиматум · все фазы", "Ultimatum · all phases", true,
            ["Metadata/Monsters/LeagueUltimatum/TrialMaster/TrialMasterBoss", "Metadata/Monsters/LeagueUltimatum/TrialMaster/TrialMasterBossStandalone"], ["MapWorldsUltimatumBossArena", "UltimatumArenaEndgame"]));
        Register(League("league:oshabi", "Ошаби, Аватара рощи", "Oshabi, Avatar of the Grove", "Жатва · 4 стадии рощи", "Harvest · 4 grove stages", true,
            ["Metadata/Monsters/LeagueHarvest/Oshabi/OshabiBoss"], ["HarvestLeagueBoss"]));
        Register(League("league:aul", "Аул, Кристальный король", "Aul, the Crystal King", "Спуск (Delve) · Прото-ваал босс", "Delve · Primeval Ruins boss", false,
            ["Metadata/Monsters/LeagueDelve/ProtoVaalCityBoss"], ["DelveBossProtoVaal"]));
        Register(League("league:kurgal", "Кургал, Чёрнокровный", "Kurgal, the Blackblooded", "Спуск (Delve) · Лич Бездны", "Delve · Abyssal City boss", false,
            ["Metadata/Monsters/ReligiousTemplar/AbyssLichBoss3"], ["DelveBossLich"]));
        Register(League("league:ahuatotli", "Ахуатотли, Слепец", "Ahuatotli, the Blind", "Спуск (Delve) · Город ваал", "Delve · Vaal Outpost boss", false,
            ["Metadata/Monsters/LeagueDelve/VaalCityBoss"], ["DelveBossVaal"]));
        Register(League("league:olroth", "Олрот, Источник Падения", "Olroth, Origin of the Fall", "Экспедиция · фазы бессмертия", "Expedition · Knights of the Sun boss", true,
            ["Metadata/Monsters/LeagueExpedition/Olroth/Olroth"], ["ExpeditionArenaOlroth"]));
        Register(League("league:uhtred", "Утред, Желанный", "Uhtred, Covetous Traitor", "Экспедиция · зеркальные фазы", "Expedition · Order of the Chalice boss", true,
            ["Metadata/Monsters/LeagueExpedition/ApparitionBoss/ApparitionExpedition"], ["ExpeditionArenaUhtred"]));
        Register(League("league:vorana", "Ворана, Чёрная Коса", "Vorana, Last to Fall", "Экспедиция · Чёрная Коса", "Expedition · Black Scythe boss", false,
            ["Metadata/Monsters/LeagueExpedition/ReaperBoss/ReaperBoss_"], []));
        Register(League("league:medved", "Медвед, Разрушитель друидов", "Medved, Feller of Heroes", "Экспедиция · Друиды Разбитого круга", "Expedition · Druids of the Broken Circle boss", true,
            ["Metadata/Monsters/LeagueExpedition/Medved/MedvedBoss"], []));
        Register(League("league:vruun", "Вруун, Маршал Ксешта", "Vruun, Marshal of Xesht", "Разлом 3.29 · полевой босс Разлома", "Breach 3.29 · Wild Breach boss", false,
            ["Metadata/Monsters/Breach/WildBreachBoss"], []));
        Register(League("league:breach_tul", "То, что было Тулом", "It That Was Tul", "Улей Разлома (Hive Colony)", "Breach Hive Colony · Dual Boss", false,
            ["Metadata/Monsters/BreachBossFallenKnight/FallenKnight"], ["ChayulaLeagueTowerBoss"]));
        Register(League("league:breach_esh", "То, что было Эш", "It That Was Esh", "Улей Разлома (Hive Colony)", "Breach Hive Colony · Dual Boss", false,
            ["Metadata/Monsters/BreachBossHandMage/HandMage"], ["ChayulaLeagueTowerBoss"]));
        Register(League("league:ulaman", "Уламан, Владыка колодца", "Ulaman, Sovereign of the Well", "Бездна · Глубины Бездны", "Abyssal Depths · Lich", false,
            ["Metadata/Monsters/ReligiousTemplar/AbyssLichBoss1"], ["AbyssLeagueBoss"]));
        Register(League("league:amanamu", "Аманаму, Хозяин ямы", "Amanamu, Liege of the Lightless", "Бездна · Глубины Бездны", "Abyssal Depths · Lich", false,
            ["Metadata/Monsters/ReligiousTemplar/AbyssLichBoss2"], ["AbyssLeagueBoss2"]));
        Register(League("league:zorath", "Зорат, Собранная мерзость", "Zorath, Vile Assembled", "Бездна · Босс Глубин", "Abyss · Pinnacle Lich", false,
            ["Metadata/Monsters/AbyssTwoLeague/AbyssPinnacleBoss"], ["AbyssLeagueBoss3"]));
        Register(League("league:aukuna", "Аукуна, Чёрная Секира", "Aukuna, the Black Sekhema", "Легион · верховая и пешая фазы", "Legion Maraketh General · mounted & dismounted", true,
            ["Metadata/Monsters/LegionLeague/LegionMarakethGeneral", "Metadata/Monsters/LegionLeague/LegionMarakethGeneralDismounted"], []));
        Register(League("league:hyrri", "Хайрри Нгамаку", "Hyrri Ngamaku", "Легион · Генерал каруи", "Legion Karui General", true,
            ["Metadata/Monsters/LegionLeague/LegionKaruiGeneralFish", "Metadata/Monsters/LegionLeague/LegionKaruiGeneral"], []));
        Register(League("league:lioneye", "Генерал Марцей Львиный Глаз", "General Marceus Lioneye", "Легион · Генерал Вечных", "Legion Eternal Empire General", false,
            ["Metadata/Monsters/LegionLeague/LegionEternalEmpireGeneral"], []));
        Register(League("league:vox", "Кардинал Санктус Вокс", "Cardinal Sanctus Vox", "Легион · Генерал жрецов", "Legion Templar General", false,
            ["Metadata/Monsters/LegionLeague/LegionTemplarGeneral"], []));
        Register(League("league:napuatzi", "Гадюка Напуатзи", "Viper Napuatzi", "Легион · Генерал ваал", "Legion Vaal General", false,
            ["Metadata/Monsters/LegionLeague/LegionVaalGeneral"], []));
        Register(League("league:kosis", "Косис, Откровение", "Kosis, The Revelation", "Делириум · Зеркало и Симулякр", "Delirium · Mirror & Simulacrum", false,
            ["Metadata/Monsters/LeagueAffliction/AfflictionDemonBossFinal", "Metadata/Monsters/LeagueAffliction/AfflictionDemonBossFinalWild"], []));
        Register(League("league:omniphobia", "Омнифобия, Страх перед страхом", "Omniphobia, Fear Manifest", "Делириум · Зеркало и Симулякр", "Delirium · Mirror & Simulacrum", false,
            ["Metadata/Monsters/LeagueAffliction/AfflictionDemonBossPhysical", "Metadata/Monsters/LeagueAffliction/AfflictionDemonBossPhysicalWild"], []));
        Register(League("league:farrul", "Фаррул, Первая с равнин", "Farrul, First of the Plains", "Бестиарий · Зверь-дух", "Bestiary Spirit Beast", false,
            ["Metadata/Monsters/LeagueBestiary/TigerBestiarySpiritBoss", "Metadata/Monsters/LeagueBestiary/TigerBestiarySpiritBossMenagerie"], ["BestiaryLeague_TigerBoss"]));
        Register(League("league:craiceann", "Крейсен, Первый из глубин", "Craiceann, First of the Deep", "Бестиарий · Зверь-дух", "Bestiary Spirit Beast", true,
            ["Metadata/Monsters/LeagueBestiary/NessaCrabBestiarySpiritBoss", "Metadata/Monsters/LeagueBestiary/NessaCrabBestiarySpiritBossMenagerie"], ["BestiaryLeague_CrabBoss"]));
        Register(League("league:fenumus", "Фенум, Первый в ночи", "Fenumus, First of the Night", "Бестиарий · Зверь-дух", "Bestiary Spirit Beast", true,
            ["Metadata/Monsters/LeagueBestiary/SpiderPlatedBestiarySpiritBoss", "Metadata/Monsters/LeagueBestiary/SpiderPlatedBestiarySpiritBossMine", "Metadata/Monsters/LeagueBestiary/SpiderPlatedBestiarySpiritBossMenagerie"], ["BestiaryLeague_ScorpBoss"]));
        Register(League("league:saqawal", "Сакавал, Первый в небесах", "Saqawal, First of the Sky", "Бестиарий · Зверь-дух", "Bestiary Spirit Beast", false,
            ["Metadata/Monsters/LeagueBestiary/MarakethBirdSpiritBoss", "Metadata/Monsters/LeagueBestiary/MarakethBirdSpiritBossMenagerie"], ["BestiaryLeague_BirdBoss"]));
        Register(League("league:black_knight", "Чёрный рыцарь", "The Black Knight", "Поселенцы Калгуура · Звёздный кратер", "Settlers · Starfall Crater", false,
            ["Metadata/Monsters/LeagueKalguur/VerisiumGuardBoss/VerisiumGuardBoss"], ["SettlersBossFallenStar"]));
        Register(League("league:valerius", "Адмирал Валерий", "Admiral Valerius", "Поселенцы Калгуура · Пиратская бухта", "Settlers · Pirate Cove", false,
            ["Metadata/Monsters/LeagueKalguur/DarnawPirateRaider/PirateCoveBoss"], ["SettlersBossPirateCove"]));
        Register(League("league:sasan", "Сасан, Повелитель разбойников", "Sasan, the Bandit Lord", "Поселенцы Калгуура · Засада", "Settlers · Bandit Ambush", false,
            ["Metadata/Monsters/LeagueKalguur/BanditArcher/BanditArcherBoss"], ["SettlersBossAlleyway"]));
        Register(League("league:omnitect", "Ваал-всезодчий", "The Vaal Omnitect", "Вмешательство · Храм Ацоатль", "Incursion · Temple of Atzoatl", false,
            ["Metadata/Monsters/LeagueIncursion/VaalSaucerBoss"], ["Incursion_Temple1"]));
        Register(League("league:heist_twins", "Близнецы (Вик и Винни Вокс)", "The Twins (Vic & Vinny Vox)", "Кража · двойной босс", "Heist · Dual Boss Contract", true,
            ["Metadata/Monsters/LeagueHeist/Boss/VicVox", "Metadata/Monsters/LeagueHeist/Boss/VinnyVox"], ["HeistBoss_Twins"]));
        Register(League("league:heist_unbreakable", "Несокрушимый", "The Unbreakable", "Кража · контракт босса", "Heist · Boss Contract", false,
            ["Metadata/Monsters/LeagueHeist/Boss/UnbreakableMk1"], ["HeistBoss_TheUnbreakable"]));
        Register(League("league:heist_nashta", "Нашта, Узурпатор", "Nashta, The Usurper", "Кража · контракт босса", "Heist · Boss Contract", false,
            ["Metadata/Monsters/LeagueHeist/Boss/Danai"], ["HeistBoss_Nashta"]));
        Register(League("league:heist_darnaw", "Адмирал Дарнау", "Admiral Darnaw", "Кража · контракт босса", "Heist · Boss Contract", false,
            ["Metadata/Monsters/LeagueHeist/Boss/AdmiralDarnaw"], ["HeistBoss_AdmiralDarnaw"]));
        Register(League("league:izaro", "Изаро (Лабиринт)", "Izaro (The Labyrinth)", "Все 3 испытания и варианты оружия", "All 3 Aspirant Trials & weapon loadouts", true,
            ["Metadata/Monsters/Labyrinth/LabyrinthBossMaul", "Metadata/Monsters/Labyrinth/LabyrinthBossOneHandAndShield", "Metadata/Monsters/Labyrinth/LabyrinthBossDualWield"], []));

        // ---- 4. Curated Multi-Phase & Key Act Bosses ----
        BossCatalogEntry ActBoss(string key, string ru, string en, string subRu, string subEn, bool multi, string[] vids, string[] areas) =>
            new(key, "act", ru, en, subRu, subEn, false, multi, vids, areas);

        Register(ActBoss("act:hillock", "Хиллок", "Hillock", "Акт 1 · Сумрачное взморье (обычный и убер)", "Act 1 · The Twilight Strand (Normal & Uber)", false,
            ["Metadata/Monsters/ZombieBoss/ZombieBossHillockNormal", "Metadata/Monsters/ZombieBoss/ZombieBossHillockSpecialEvent_"], ["1_1_1"]));
        Register(ActBoss("act:brutus", "Брут, Тюремщик", "Brutus, Lord Incarcerator", "Акт 1 · Верхняя тюрьма", "Act 1 · The Upper Prison", false,
            ["Metadata/Monsters/Brute/Brute"], ["1_1_7_2"]));
        Register(ActBoss("act:merveil", "Мервейл (Акт 1)", "Merveil (Act 1)", "Акт 1 · Пещера злобы · обе формы", "Act 1 · Cavern of Anger · both forms", true,
            ["Metadata/Monsters/seawitchillusion/BossMerveil", "Metadata/Monsters/Seawitch/BossMerveil2"], ["1_1_11_2"]));
        Register(ActBoss("act:vaal_oversoul", "Ваал-сверхдуша", "The Vaal Oversoul", "Акт 2 · Древняя пирамида", "Act 2 · The Ancient Pyramid", false,
            ["Metadata/Monsters/IncaShadowBoss/BossIncaShadow"], ["1_2_14_3"]));
        Register(ActBoss("act:piety_a3", "Веры (Акт 3, Храм Лунарис)", "Piety (Act 3, Lunaris Temple)", "Акт 3 · Храм Лунарис, ур. 2", "Act 3 · Lunaris Temple Level 2", true,
            ["Metadata/Monsters/Axis/PietyBoss"], ["1_3_14_2"]));
        Register(ActBoss("act:dominus", "Доминус (Акт 3)", "Dominus (Act 3)", "Акт 3 · Верхний перст Господень · обе формы", "Act 3 · Upper Sceptre of God · both forms", true,
            ["Metadata/Monsters/Pope/Pope", "Metadata/Monsters/Dominusdemon/Dominusdemon"], ["1_3_18_2"]));
        Register(ActBoss("act:kaom", "Король Каом (Акт 4)", "King Kaom (Act 4)", "Акт 4 · Крепость Каома", "Act 4 · Kaom's Stronghold", false,
            ["Metadata/Monsters/Kaom/KaomBoss"], ["1_4_4_3"]));
        Register(ActBoss("act:daresso", "Дарессо, Король мечей (Акт 4)", "Daresso, King of Swords (Act 4)", "Акт 4 · Великая арена", "Act 4 · The Grand Arena", true,
            ["Metadata/Monsters/Daresso/DaressoBoss"], ["1_4_5_2"]));
        Register(ActBoss("act:malachai_a4", "Малахай (Акт 4)", "Malachai (Act 4)", "Акт 4 · Жатва · обе фазы", "Act 4 · The Harvest · both phases", true,
            ["Metadata/Monsters/Malachai/MalachaiBoss", "Metadata/Monsters/Malachai/MalachaiBoss2"], ["1_4_6_3"]));
        Register(ActBoss("act:innocence_a5", "Невинность / Аварий (Акт 5)", "Innocence / High Templar Avarius (Act 5)", "Акт 5 · Зал Невинности · обе формы", "Act 5 · Chamber of Innocence · both forms", true,
            ["Metadata/Monsters/AvariusCasticus/AvariusCasticus", "Metadata/Monsters/AvariusCasticus/AvariusCasticusDivine"], ["1_5_5"]));
        Register(ActBoss("act:kitava_a5", "Китава, Ненасытный (Акт 5)", "Kitava, the Insatiable (Act 5)", "Акт 5 · Крыша собора · все 3 фазы + Сердце", "Act 5 · Cathedral Rooftop · all 3 forms + Heart", true,
            ["Metadata/Monsters/KitavaBoss/Kitava1", "Metadata/Monsters/KitavaBoss/Kitava2", "Metadata/Monsters/KitavaBoss/Kitava3", "Metadata/Monsters/KitavaBoss/KitavaHeart"], ["1_5_8"]));
        Register(ActBoss("act:shavronne_brutus", "Шавронн и Брут (Акт 6)", "Shavronne & Brutus (Act 6)", "Акт 6 · Башня Шавронн · обе цели", "Act 6 · Shavronne's Tower · both bosses", true,
            ["Metadata/Monsters/Brute/BruteTower", "Metadata/Monsters/Shavronne/ShavronneTower"], ["2_6_7_2"]));
        Register(ActBoss("act:abberath", "Абберат (Акт 6)", "Abberath (Act 6)", "Акт 6 · Долина огня · обе арены", "Act 6 · Valley of the Fire Drinker · both arenas", true,
            ["Metadata/Monsters/Abberath/Abberath", "Metadata/Monsters/Abberath/Abberath2"], ["2_6_8"]));
        Register(ActBoss("act:brine_king", "Морской царь (Акт 6)", "The Brine King (Act 6)", "Акт 6 · Риф Морского царя · все фазы", "Act 6 · The Brine King's Reef · all phases", true,
            ["Metadata/Monsters/BrineKing/BrineKing"], ["2_6_15"]));
        Register(ActBoss("act:arakaali", "Аракаали (Акт 7)", "Arakaali (Act 7)", "Акт 7 · Храм распада · обе фазы", "Act 7 · Temple of Decay · both phases", true,
            ["Metadata/Monsters/VaalSpiderGod/Arakaali"], ["2_7_12_2"]));
        Register(ActBoss("act:solaris_lunaris", "Солярис и Лунарис (Акт 8)", "Solaris & Lunaris (Act 8)", "Акт 8 · Мост гавани · обе богини", "Act 8 · Harbour Bridge · both gods", true,
            ["Metadata/Monsters/LunarisSolaris/Solaris", "Metadata/Monsters/LunarisSolaris/Lunaris"], ["2_8_13"]));
        Register(ActBoss("act:shakari", "Шакари (Акт 9)", "Shakari (Act 9)", "Акт 9 · Оазис · обе фазы", "Act 9 · The Oasis · both phases", true,
            ["Metadata/Monsters/Shakari/Shakari", "Metadata/Monsters/Shakari/Shakari2"], ["2_9_4"]));
        Register(ActBoss("act:depraved_trinity_a9", "Порочная троица (Акт 9)", "The Depraved Trinity (Act 9)", "Акт 9 · Гниющее нутро · 3 души + Троица", "Act 9 · The Rotting Core · 3 souls + Trinity", true,
            ["Metadata/Monsters/UnholyTrio/UnholyTrio", "Metadata/Monsters/Doedre/DoedreSoul", "Metadata/Monsters/Maligaro/MaligaroSoul", "Metadata/Monsters/Shavronne/ShavronneSoul"], ["2_9_10_2"]));
        Register(ActBoss("act:kitava_a10", "Китава, Ненасытный (Акт 10)", "Kitava, the Insatiable (Act 10)", "Акт 10 · Кормящий канал · Тело + Сердце", "Act 10 · Feeding Trough · Body + Heart", true,
            ["Metadata/Monsters/KitavaBoss/KitavaFinal", "Metadata/Monsters/KitavaBoss/KitavaFinalHeart"], ["2_10_6"]));

        // ---- 5. Curated Multi-Phase & T17 Map Bosses ----
        BossCatalogEntry MapBoss(string key, string ru, string en, string subRu, string subEn, bool multi, string[] vids, string[] areas) =>
            new(key, "map", ru, en, subRu, subEn, false, multi, vids, areas);

        Register(MapBoss("map:t17_abomination", "Порочная троица (T17 Мерзость)", "The Depraved Trinity (T17 Abomination)", "Карта T17 · все 4 фазы", "T17 Nightmare Map · all 4 phases", true,
            ["Metadata/Monsters/UnholyTrio/UnholyTrioMapUber", "Metadata/Monsters/Maligaro/MaligaroBoss2MapUber", "Metadata/Monsters/Shavronne/ShavronneTowerMapUber_", "Metadata/Monsters/Doedre/DoedreSewersMapUber"], ["MapWorldsAbomination"]));
        Register(MapBoss("map:t17_ziggurat", "Катарина (T17 Зиккурат)", "Catarina (T17 Ziggurat)", "Карта T17 Зиккурат", "T17 Nightmare Map · Ziggurat", false,
            ["Metadata/Monsters/LeagueBetrayal/BetrayalCatarinaMapBoss"], ["MapWorldsZiggurat"]));
        Register(MapBoss("map:t17_sanctuary", "Лиция (T17 Святилище)", "Lycia (T17 Sanctuary)", "Карта T17 Святилище", "T17 Nightmare Map · Sanctuary", false,
            ["Metadata/Monsters/LeagueSanctum/Boss/Lycia2BossMap"], ["MapWorldsSanctuary"]));
        Register(MapBoss("map:t17_citadel", "Утред (T17 Цитадель)", "Uhtred (T17 Citadel)", "Карта T17 Цитадель", "T17 Nightmare Map · Citadel", false,
            ["Metadata/Monsters/LeagueExpedition/ApparitionBoss/ApparitionExpeditionMap"], ["MapWorldsCitadel"]));
        Register(MapBoss("map:t17_fortress", "Несокрушимый (T17 Крепость)", "The Unbreakable (T17 Fortress)", "Карта T17 Крепость", "T17 Nightmare Map · Fortress", false,
            ["Metadata/Monsters/LeagueHeist/Boss/UnbreakableMk1Map"], ["MapWorldsFortress"]));
        Register(MapBoss("map:core_malachai", "Малахай (Карта Ядро)", "Malachai (Core Map)", "Карта Core · обе фазы", "Core Map · both phases", true,
            ["Metadata/Monsters/Malachai/MalachaiMapBoss", "Metadata/Monsters/Malachai/MalachaiMapBoss2"], ["MapWorldsCore"]));
        Register(MapBoss("map:port_horror", "Распадающийся ужас (Карта Порт)", "Unravelling Horror (Port Map)", "Карта Port · все 5 оболочек", "Port Map · all 5 shells", true,
            ["Metadata/Monsters/MassSkeleton/MassSkeletonMapBoss", "Metadata/Monsters/MassSkeleton/MassSkeletonMapBoss2", "Metadata/Monsters/MassSkeleton/MassSkeletonMapBoss3", "Metadata/Monsters/MassSkeleton/MassSkeletonMapBoss4", "Metadata/Monsters/MassSkeleton/MassSkeletonMapBoss5"], ["MapWorldsPort"]));
        Register(MapBoss("map:maelstrom_merveil", "Мервейл (Водоворот Хаоса)", "Merveil (Maelstrom of Chaos)", "Уникальная карта · обе формы", "Unique Map · both forms", true,
            ["Metadata/Monsters/seawitchillusion/MapBossMerveilMaelstrom", "Metadata/Monsters/Seawitch/MapBossMerveilMaelstrom"], ["MapWorldsAtollUnique"]));

        // ---- 6. Auto-harvest remaining Act 1–10 and Atlas/Unique Map bosses from ClientTables ----
        try
        {
            if (ClientTables.Has("WorldAreas") && ClientTables.Has("MonsterVarieties"))
            {
                var varieties = ClientTables.Table("MonsterVarieties");
                int vCount = varieties.Count;
                var vIds = new string[vCount];
                var vNames = new string[vCount];
                for (int i = 0; i < vCount; i++)
                {
                    vIds[i] = varieties[i].TextOrNull("Id") ?? "";
                    vNames[i] = varieties[i].TextOrNull("Name") ?? "";
                }

                // Group dynamically discovered bosses by VarietyId so each boss appears once with its area names.
                var dynAct = new Dictionary<string, (string Name, int Act, List<string> Areas, List<string> AreaIds)>(StringComparer.OrdinalIgnoreCase);
                var dynMap = new Dictionary<string, (string Name, bool UniqueMap, List<string> Areas, List<string> AreaIds)>(StringComparer.OrdinalIgnoreCase);

                foreach (var row in ClientTables.Table("WorldAreas"))
                {
                    string areaId = row.TextOrNull("Id") ?? "";
                    if (areaId.Length == 0) continue;
                    var bossKeys = row.Ints("Bosses_MonsterVarietiesKeys");
                    if (bossKeys.Length == 0) continue;

                    string areaName = row.TextOrNull("Name") ?? areaId;
                    int act = row.Int("Act");
                    bool isMap = row.Bool("IsMapArea");
                    bool isUniqueMap = row.Bool("IsUniqueMapArea");
                    bool isVaal = row.Bool("IsVaalArea");
                    bool isLab = row.Bool("IsLabyrinthArea") || row.Bool("IsLabyrinthBossArea");

                    bool isRealAct = !isMap && !isUniqueMap && !isVaal && !isLab
                        && act is >= 1 and <= 10
                        && (areaId.StartsWith("1_", StringComparison.Ordinal) || areaId.StartsWith("2_", StringComparison.Ordinal))
                        && !areaId.Contains("SideArea", StringComparison.OrdinalIgnoreCase);

                    bool isRealMap = (isMap || isUniqueMap) && !isVaal && !isLab
                        && areaId.StartsWith("MapWorlds", StringComparison.Ordinal);

                    if (!isRealAct && !isRealMap) continue;

                    foreach (int k in bossKeys)
                    {
                        if ((uint)k >= (uint)vCount) continue;
                        string vid = vIds[k];
                        string vName = vNames[k].Trim();
                        if (vid.Length == 0 || vName.Length == 0 || claimedVarieties.Contains(vid)) continue;
                        if (vName.StartsWith("[DNT", StringComparison.OrdinalIgnoreCase)) continue;

                        if (isRealAct)
                        {
                            if (!dynAct.TryGetValue(vid, out var info))
                                dynAct[vid] = info = (vName, act, [], []);
                            if (!info.Areas.Any(a => a.Equals(areaName, StringComparison.OrdinalIgnoreCase))) info.Areas.Add(areaName);
                            if (!info.AreaIds.Any(a => a.Equals(areaId, StringComparison.OrdinalIgnoreCase))) info.AreaIds.Add(areaId);
                        }
                        else if (isRealMap)
                        {
                            if (!dynMap.TryGetValue(vid, out var info))
                                dynMap[vid] = info = (vName, isUniqueMap, [], []);
                            if (!info.Areas.Any(a => a.Equals(areaName, StringComparison.OrdinalIgnoreCase))) info.Areas.Add(areaName);
                            if (!info.AreaIds.Any(a => a.Equals(areaId, StringComparison.OrdinalIgnoreCase))) info.AreaIds.Add(areaId);
                        }
                    }
                }

                foreach (var (vid, info) in dynAct.OrderBy(p => p.Value.Act).ThenBy(p => p.Value.Name, StringComparer.OrdinalIgnoreCase))
                {
                    string areasLabel = string.Join(", ", info.Areas.Take(2));
                    Register(new BossCatalogEntry(
                        Key: "mv:" + vid,
                        Category: "act",
                        NameRu: info.Name,
                        NameEn: info.Name,
                        SubtitleRu: $"Акт {info.Act} · {areasLabel}",
                        SubtitleEn: $"Act {info.Act} · {areasLabel}",
                        IsUber: false,
                        IsMultiPhase: false,
                        VarietyIds: [vid],
                        AreaIds: [.. info.AreaIds]));
                }

                foreach (var (vid, info) in dynMap.OrderBy(p => p.Value.Name, StringComparer.OrdinalIgnoreCase))
                {
                    string areasLabel = string.Join(", ", info.Areas.Take(2));
                    Register(new BossCatalogEntry(
                        Key: "mv:" + vid,
                        Category: "map",
                        NameRu: info.Name,
                        NameEn: info.Name,
                        SubtitleRu: info.UniqueMap ? $"Уник. карта · {areasLabel}" : $"Карта · {areasLabel}",
                        SubtitleEn: info.UniqueMap ? $"Unique Map · {areasLabel}" : $"Map · {areasLabel}",
                        IsUber: false,
                        IsMultiPhase: false,
                        VarietyIds: [vid],
                        AreaIds: [.. info.AreaIds]));
                }
            }
        }
        catch
        {
            // Isolated test environments without ClientTables still keep all curated Pinnacle/Guardian/League/Act/Map bosses.
        }

        return new DifficultyBossCatalog(all, byKey, byVariety);
    }
}

/// <summary>
/// Runtime league-mechanic detector containing ONLY mechanics whose detection is 100% verified
/// against LocalExile e7fd7541c core code and client.db with explicit false-positive exclusions.
/// Ritual (revived wave monsters) and Shrines (standard / Evolution shrine) are intentionally excluded.
/// </summary>
public static class DifficultyLeagueDetector
{
    public const ushort BuffBismuthEmpowered = 2528;
    const int RedBeastIcon = 36;
    const int YellowBeastIcon = 35;

    public static readonly LeagueMechanicMeta[] Mechanics =
    [
        new("breach", 0, "map", "Разлом (Breach / Hive)", "Breach / Hive", "Монстры нестабильных разломов, ульев и крепостей Разлома", "Unstable Breach, Hive & Fortress monsters", false, false),
        new("legion", 1, "map", "Легион (Legion)", "Legion", "Монолиты Легиона и Царство вечного конфликта", "Legion monoliths & Domain of Timeless Conflict", false, false),
        new("delirium", 2, "map", "Делириум и Симулякр", "Delirium & Simulacrum", "Монстры Делириума, волны Симулякра, Делириум-карты и враги в тумане зеркала", "Delirium-spawned mobs, Simulacrum, Delirious maps & fog-touched monsters", true, true),
        new("harvest", 3, "map", "Жатва (Harvest)", "Harvest", "Монстры Священной рощи и Ошаби", "Sacred Grove plot monsters & Oshabi", false, false),
        new("expedition", 4, "map", "Экспедиция (Expedition)", "Expedition", "Рунические и выкопанные монстры на картах и в Журналах экспедиции", "Excavated & Runic monsters on maps and in Logbooks", true, false),
        new("essence", 5, "map", "Сущности (Essence)", "Essence", "Заточенные монстры Сущностей, их миньоны и босс Crystal Resonance", "Imprisoned Essence rares, released minis & Crystal Resonance boss", true, false),
        new("blight", 6, "map", "Скверна (Blight)", "Blight", "Монстры линий Скверны и Заражённые карты", "Blight lane monsters & Blighted / Ravaged maps", false, false),
        new("abyss", 7, "map", "Бездна (Abyss)", "Abyss", "Трещины Бездны, Шпили и Глубины Бездны", "Abyss cracks, Stygian Spires & Abyssal Depths", false, false),
        new("ultimatum", 8, "map", "Ультиматум (Ultimatum)", "Ultimatum", "Волны Ультиматума, Начертанные Ультиматумы и Мастер испытаний", "Ultimatum trial waves, Inscribed Ultimatums & Trialmaster", true, false),
        new("strongbox", 9, "map", "Ларцы (Strongboxes)", "Strongboxes (Ambush)", "Охранники ларцов, волны засады и ожившее оружие ларцов", "Strongbox guard waves & animated weapons", true, false),
        new("rogue_exile", 10, "map", "Бродячие изгнанники", "Rogue Exiles (Anarchy)", "Дикие и ларцовые бродячие изгнанники (включая гигантов и Фаридун)", "Wild & strongbox Rogue Exiles (incl. Giants & Faridun)", false, false),
        new("beyond", 11, "map", "Потусторонние (Beyond)", "Beyond", "Демоны Потустороннего мира (без ложных срабатываний на обычных картах)", "Beyond demons (excluding normal map & Crimson Iron lookalikes)", false, false),
        new("harbinger", 12, "map", "Предвестники (Harbinger)", "Harbinger", "Предвестники, их призванные паки, обелиски и Плацдарм", "Harbingers, summoned waves, obelisks & Beachhead", true, false),
        new("torment", 13, "map", "Мучительные духи и одержимые", "Tormented Spirits & Possessed", "Мучительные духи, затронутые и одержимые ими монстры", "Tormented Spirits plus Touched and Possessed monsters", true, true),
        new("bestiary", 14, "map", "Бестиарий (Bestiary)", "Bestiary (Einhar)", "Красные и жёлтые звери Эйнара, их миньоны, Зверинец и боссы-духи", "Red & Yellow Beasts, beast wave minions, Menagerie & Spirit Beasts", true, false),
        new("incursion", 15, "map", "Вмешательство (Incursion)", "Incursion (Alva)", "Комнаты Альвы в прошлом и Храм Ацоатль", "Alva past rooms & Temple of Atzoatl", false, false),
        new("betrayal", 16, "map", "Предательство (Betrayal)", "Betrayal (Syndicate)", "Члены Бессмертного Синдиката, охрана, убежища и Катарина", "Immortal Syndicate members, guards, Safehouses & Catarina", false, false),
        new("settlers", 17, "map", "Поселенцы — руды и боссы", "Settlers Ores & Bosses", "Охрана рудных жил (Багровое железо, Орихалк, Янтарь, Веризий), Висмут-бафф и боссы", "Crimson Iron, Orichalcum, Amber, Verisium guards, Bismuth buff & bosses", false, true),
        new("wildwood", 18, "map", "Диколесье и огоньки", "Wildwood & Wisps", "Монстры Виридианского леса, Король в туманах и усиленные огоньками враги", "Viridian Wildwood monsters, King in the Mists & Wisp-empowered mobs", false, true),
        new("delve", 19, "endgame", "Спуск (Delve)", "Delve (Azurite Mine)", "Все монстры Азуритовой шахты и охрана сульфита на картах", "All Azurite Mine monsters & map Sulphite guards", false, false),
        new("heist", 20, "endgame", "Кража (Heist)", "Heist", "Все контракты, чертежи, боссы Кражи и охрана тайников контрабандиста", "Contracts, Blueprints, Heist bosses & Smuggler's Cache guards", true, false),
        new("sanctum", 21, "endgame", "Святилище (Sanctum)", "Forbidden Sanctum", "Все этажи, мини-боссы и Лиция в Запретном святилище", "All Forbidden Sanctum floors, minibosses & Lycia", false, false),
        new("deepwater", 22, "endgame", "Глубоководье (3.29)", "Deepwater (3.29)", "Все враги встреч и плаваний Глубоководья", "All Deepwater encounter & voyage enemies", false, false),
        new("mercenary", 23, "endgame", "Наёмники (Mercenaries)", "Mercenaries", "Враждебные наёмники (союзные спутники игрока не затрагиваются)", "Hostile Mercenaries (player companions excluded)", false, false),
        new("synthesis", 24, "endgame", "Синтез (Synthesis)", "Synthesis", "Далёкие воспоминания и Кора (Венарий)", "Distant Memories & Cortex (Venarius)", false, false),
        new("vaal_side", 25, "endgame", "Побочные зоны Ваал", "Vaal Side Areas", "Все монстры побочных зон Ваал", "All Vaal Side Area monsters", false, false),
    ];

    public static readonly Dictionary<string, LeagueMechanicMeta> ByKey =
        Mechanics.ToDictionary(m => m.Key, StringComparer.OrdinalIgnoreCase);

    public static readonly HashSet<string> ValidKeys =
        new(Mechanics.Select(m => m.Key), StringComparer.OrdinalIgnoreCase);

    // Exact 18 Verisium Crucible varieties from MapOreTables.cs (excludes T17 SkeletonMeleeAtlasUber)
    static readonly HashSet<string> SettlersVerisiumVarieties = new(StringComparer.OrdinalIgnoreCase)
    {
        "Metadata/Monsters/LeagueCrucible/Fire/CityStalker",
        "Metadata/Monsters/LeagueCrucible/Fire/Grappler",
        "Metadata/Monsters/LeagueCrucible/Cold/FlameBearer",
        "Metadata/Monsters/LeagueCrucible/Cold/WickerMan",
        "Metadata/Monsters/LeagueCrucible/Lightning/SeaWitch",
        "Metadata/Monsters/LeagueCrucible/Lightning/WaterElemental",
        "Metadata/Monsters/LeagueCrucible/Physical/Devourer",
        "Metadata/Monsters/LeagueCrucible/Chaos/LargeSkeleton",
        "Metadata/Monsters/LeagueCrucible/Fire/ClockworkGolem",
        "Metadata/Monsters/LeagueCrucible/Fire/FourLeggedDemon",
        "Metadata/Monsters/LeagueCrucible/Cold/KaruiElder",
        "Metadata/Monsters/LeagueCrucible/Lightning/Vendigo_",
        "Metadata/Monsters/LeagueCrucible/Physical/BasiliskSnake",
        "Metadata/Monsters/LeagueCrucible/Chaos/SkeletonBeast",
        "Metadata/Monsters/LeagueCrucible/Cold/PhoenixBoss_",
        "Metadata/Monsters/LeagueCrucible/Lightning/SaplingBoss",
        "Metadata/Monsters/LeagueCrucible/Chaos/BoneGolemBoss",
        "Metadata/Monsters/LeagueCrucible/Physical/SinsSpiderBoss",
    };

    static readonly HashSet<string> FaridunLegionVarieties = new(StringComparer.OrdinalIgnoreCase)
    {
        "Metadata/Monsters/FaridunLeague/FaridunFleshHulkLegion_",
        "Metadata/Monsters/FaridunLeague/FaridunFleshWormLegion",
        "Metadata/Monsters/FaridunLeague/FaridunHumanDaggersLegion",
        "Metadata/Monsters/FaridunLeague/FaridunHumanShieldLegion",
        "Metadata/Monsters/FaridunLeague/FaridunWildBossLegion",
        "Metadata/Monsters/FaridunLeague/FaridunZombieLegion",
    };

    static readonly HashSet<string> FaridunHarvestVarieties = new(StringComparer.OrdinalIgnoreCase)
    {
        "Metadata/Monsters/FaridunLeague/FaridunBeetle/FaridunBeetleHarvestBlue",
        "Metadata/Monsters/FaridunLeague/FaridunPest/FaridunPestHarvestGreen_",
        "Metadata/Monsters/FaridunLeague/FaridunWorm/FaridunWormHarvestRed",
    };

    static readonly HashSet<string> DelveMapSulphiteVarieties = new(StringComparer.OrdinalIgnoreCase)
    {
        "Metadata/Monsters/Spiders/DelveSpiderPacks",
        "Metadata/Monsters/Spiders/DelveSpiderPacksMedium",
        "Metadata/Monsters/RockGolem/RockGolemDelveSulphite",
    };

    static readonly HashSet<string> HeistPatrolVarieties = new(StringComparer.OrdinalIgnoreCase)
    {
        "Metadata/Monsters/LeagueHeist/Thug/ThugMelee1",
        "Metadata/Monsters/LeagueHeist/Thug/ThugMelee2",
        "Metadata/Monsters/LeagueHeist/Thug/ThugMelee3",
        "Metadata/Monsters/LeagueHeist/Thug/ThugMelee4",
        "Metadata/Monsters/LeagueHeist/Thug/ThugRanged1_",
        "Metadata/Monsters/LeagueHeist/Thug/ThugTorch1",
        "Metadata/Monsters/LeagueHeist/Thug/ThugTrapper1",
    };

    static readonly HashSet<string> SimulacrumAreaIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "AfflictionTown4", "AfflictionTown6", "AfflictionTown7", "AfflictionTown8", "AfflictionTown10",
    };

    static readonly HashSet<string> SynthesisAreaIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "Synthesis_MapBoss", "Synthesis_MapGuardian1", "Synthesis_MapGuardian2", "Synthesis_MapGuardian3", "Synthesis_MapGuardian4",
    };

    static readonly HashSet<string> DeepwaterAreaIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "DeepwaterEncounter", "DeepwaterEncounterVoyage",
    };

    public static ulong ActiveMaskOf(MonsterDifficultyConfig cfg)
    {
        if (cfg.LeagueMechanics is null || cfg.LeagueMechanics.Count == 0) return 0;
        ulong mask = 0;
        foreach (var (key, prof) in cfg.LeagueMechanics)
        {
            if (prof is null || prof.IsDefault) continue;
            if (ByKey.TryGetValue(key, out var meta))
                mask |= 1UL << meta.BitIndex;
        }
        return mask;
    }

    public static bool NeedsDynamicCheck(ulong activeMask)
    {
        for (int i = 0; i < Mechanics.Length; i++)
            if (Mechanics[i].UsesDynamicCheck && (activeMask & (1UL << Mechanics[i].BitIndex)) != 0)
                return true;
        return false;
    }

    /// <summary>
    /// Per-GameArea cache of ContentState-derived IDs and static area flags.
    /// Zero allocations when relevant ContentState string references have not changed.
    /// </summary>
    public sealed class AreaLeagueCache
    {
        public string AreaId { get; }
        public ushort AreaHash { get; }
        public bool IsVaalSide { get; }
        public bool IsDeliriousMapStatic { get; }
        public bool IsBlightedMapStatic { get; }
        public bool IsIncursionArea { get; }
        public bool IsBetrayalArea { get; }
        public bool IsDelveArea { get; }
        public bool IsHeistArea { get; }
        public bool IsSanctumArea { get; }
        public bool IsDeepwaterArea { get; }
        public bool IsSynthesisArea { get; }
        public bool IsExpeditionArea { get; }
        public bool IsUltimatumArea { get; }
        public bool IsAbyssArea { get; }
        public bool IsLegionArea { get; }
        public bool IsBreachArea { get; }
        public bool IsHarvestArea { get; }
        public bool IsSimulacrumArea { get; }
        public bool IsBestiaryArea { get; }
        public bool IsSettlersBossArea { get; }
        public bool IsWildwoodBossArea { get; }
        public bool IsHarbingerBeachheadArea { get; }

        public (int X0, int Y0, int X1, int Y1)[] IncursionFeatureBoxes { get; }
        public (int X0, int Y0, int X1, int Y1)[] BetrayalFeatureBoxes { get; }
        public (int X0, int Y0, int X1, int Y1)[] WildwoodFeatureBoxes { get; }

        // Reference-tracked ContentState caches
        string? _rawStrongbox, _rawEssence, _rawHarbinger, _rawBestiary, _rawExpedition, _rawUltimatum, _rawHeistCache, _rawTorment, _rawDelirium;
        public HashSet<uint>? StrongboxGuards { get; private set; }
        public HashSet<uint>? EssenceIds { get; private set; }
        public HashSet<uint>? HarbingerMinions { get; private set; }
        public HashSet<uint>? BestiaryBeasts { get; private set; }
        public HashSet<uint>? ExpeditionBodies { get; private set; }
        public HashSet<uint>? UltimatumMembers { get; private set; }
        public HashSet<int>? HeistGuardPacks { get; private set; }
        public HashSet<uint>? TormentMarked { get; private set; }
        public bool DeliriousMapFromState { get; private set; }
        public int ContextVersion { get; private set; }

        public AreaLeagueCache(string areaId, ushort areaHash, InstanceState? instance, AreaLayout? layout)
        {
            AreaId = areaId ?? "";
            AreaHash = areaHash;
            IsVaalSide = areaHash != 0 && AreaTransitionCatalog.IsVaalSideArea(areaHash);
            var kept = instance?.KeptAreaStats;
            IsDeliriousMapStatic = kept is not null && kept.GetValueOrDefault(Stat.MapEndgameFogDepth) > 0;
            IsBlightedMapStatic = kept is not null && (kept.GetValueOrDefault(Stat.IsBlightedMap) > 0 || kept.GetValueOrDefault(Stat.IsUberBlightedMap) > 0);
            IsIncursionArea = AreaId.StartsWith("Incursion_Temple", StringComparison.OrdinalIgnoreCase);
            IsBetrayalArea = AreaId.StartsWith("BetrayalSafeHouse", StringComparison.OrdinalIgnoreCase)
                || AreaId.Equals("BetrayalMastermindFight", StringComparison.OrdinalIgnoreCase);
            IsDelveArea = AreaId.Equals("Delve_Main", StringComparison.OrdinalIgnoreCase)
                || AreaId.Equals("Delve_Hub", StringComparison.OrdinalIgnoreCase);
            IsHeistArea = AreaId.StartsWith("Heist", StringComparison.OrdinalIgnoreCase);
            IsSanctumArea = AreaId.StartsWith("Sanctum", StringComparison.OrdinalIgnoreCase);
            IsDeepwaterArea = DeepwaterAreaIds.Contains(AreaId);
            IsSynthesisArea = SynthesisAreaIds.Contains(AreaId);
            IsExpeditionArea = AreaId.StartsWith("Expedition", StringComparison.OrdinalIgnoreCase);
            IsUltimatumArea = AreaId.StartsWith("Ultimatum", StringComparison.OrdinalIgnoreCase)
                || AreaId.Equals("MapWorldsUltimatumBossArena", StringComparison.OrdinalIgnoreCase);
            IsAbyssArea = AreaId.StartsWith("AbyssLeague", StringComparison.OrdinalIgnoreCase);
            IsLegionArea = AreaId.StartsWith("LegionLeague", StringComparison.OrdinalIgnoreCase);
            IsBreachArea = AreaId.StartsWith("ChayulaLeague", StringComparison.OrdinalIgnoreCase);
            IsHarvestArea = AreaId.StartsWith("HarvestLeague", StringComparison.OrdinalIgnoreCase);
            IsSimulacrumArea = SimulacrumAreaIds.Contains(AreaId);
            IsBestiaryArea = AreaId.Equals("Menagerie_Hub", StringComparison.OrdinalIgnoreCase)
                || AreaId.StartsWith("BestiaryLeague_", StringComparison.OrdinalIgnoreCase);
            IsSettlersBossArea = AreaId.StartsWith("SettlersBoss", StringComparison.OrdinalIgnoreCase);
            IsWildwoodBossArea = AreaId.Equals("AzmeriLeagueBoss", StringComparison.OrdinalIgnoreCase);
            IsHarbingerBeachheadArea = AreaId.StartsWith("MapWorldsHarbinger", StringComparison.OrdinalIgnoreCase);

            var incBoxes = new List<(int, int, int, int)>();
            var betBoxes = new List<(int, int, int, int)>();
            var wwBoxes = new List<(int, int, int, int)>();
            try
            {
                if (layout?.Level is { } lvl && ClientTables.Has("WorldAreas"))
                {
                    var recsProp = lvl.GetType().GetProperty("Records");
                    if (recsProp?.GetValue(lvl) is System.Collections.IEnumerable recs)
                    {
                        var waTable = ClientTables.Table("WorldAreas");
                        foreach (var r in recs)
                        {
                            if (r is null) continue;
                            var rt = r.GetType();
                            if (rt.GetProperty("FeatureWorldArea")?.GetValue(r) is not int fwa || fwa < 0 || fwa >= waTable.Count)
                                continue;
                            int rx = rt.GetProperty("X")?.GetValue(r) is int x ? x : 0;
                            int ry = rt.GetProperty("Y")?.GetValue(r) is int y ? y : 0;
                            int rw = rt.GetProperty("W")?.GetValue(r) is int w ? w : 0;
                            int rh = rt.GetProperty("H")?.GetValue(r) is int h ? h : 0;
                            string fId = waTable[fwa].TextOrNull("Id") ?? "";
                            var box = (rx * 23, ry * 23, (rx + rw) * 23, (ry + rh) * 23);
                            if (fId.StartsWith("Incursion_Room", StringComparison.OrdinalIgnoreCase)) incBoxes.Add(box);
                            else if (fId.StartsWith("BetrayalLaboratory", StringComparison.OrdinalIgnoreCase)) betBoxes.Add(box);
                            else if (fId.Equals("AzmeriLeagueArea", StringComparison.OrdinalIgnoreCase)) wwBoxes.Add(box);
                        }
                    }
                }
            }
            catch
            {
                // Ignore if ClientTables or Level records are unavailable in isolated tests.
            }
            IncursionFeatureBoxes = [.. incBoxes];
            BetrayalFeatureBoxes = [.. betBoxes];
            WildwoodFeatureBoxes = [.. wwBoxes];
        }

        /// <summary>
        /// Refreshes cached ContentState ID sets only for active mechanics whose raw JSON reference changed.
        /// Returns true if any cached set changed.
        /// </summary>
        public bool RefreshContentState(InstanceState? instance, ulong activeMask)
        {
            if (instance is null || activeMask == 0) return false;
            var cs = instance.ContentState;
            if (cs.IsEmpty) return false;
            bool changed = false;

            if ((activeMask & (1UL << 9)) != 0 && cs.TryGetValue("Ambush/boxes", out var rawSb) && !ReferenceEquals(rawSb, _rawStrongbox))
            {
                _rawStrongbox = rawSb;
                StrongboxGuards = ParseUintArraysFromObjects(rawSb, "Guards", "WeylamGuards");
                changed = true;
            }
            if ((activeMask & (1UL << 5)) != 0 && cs.TryGetValue("Essence/monoliths", out var rawEss) && !ReferenceEquals(rawEss, _rawEssence))
            {
                _rawEssence = rawEss;
                EssenceIds = ParseEssenceIds(rawEss);
                changed = true;
            }
            if ((activeMask & (1UL << 12)) != 0 && cs.TryGetValue("Harbinger/encounters", out var rawHarb) && !ReferenceEquals(rawHarb, _rawHarbinger))
            {
                _rawHarbinger = rawHarb;
                HarbingerMinions = ParseHarbingerIds(rawHarb);
                changed = true;
            }
            if ((activeMask & (1UL << 14)) != 0 && cs.TryGetValue("Bestiary/Mission", out var rawBest) && !ReferenceEquals(rawBest, _rawBestiary))
            {
                _rawBestiary = rawBest;
                BestiaryBeasts = ParseNestedIdArray(rawBest, "Beasts", "Id");
                changed = true;
            }
            if ((activeMask & (1UL << 4)) != 0 && cs.TryGetValue("Expedition.encounter.v1", out var rawExp) && !ReferenceEquals(rawExp, _rawExpedition))
            {
                _rawExpedition = rawExp;
                ExpeditionBodies = ParseNestedIdArray(rawExp, "Bodies", "Id");
                changed = true;
            }
            if ((activeMask & (1UL << 8)) != 0 && cs.TryGetValue("Ultimatum/Trial", out var rawUlt) && !ReferenceEquals(rawUlt, _rawUltimatum))
            {
                _rawUltimatum = rawUlt;
                UltimatumMembers = ParseTopLevelUintArray(rawUlt, "Members");
                changed = true;
            }
            if ((activeMask & (1UL << 20)) != 0 && cs.TryGetValue("HeistCache.Boxes", out var rawHc) && !ReferenceEquals(rawHc, _rawHeistCache))
            {
                _rawHeistCache = rawHc;
                HeistGuardPacks = ParseIntFieldFromArray(rawHc, "GuardPack");
                changed = true;
            }
            if ((activeMask & (1UL << 13)) != 0 && cs.TryGetValue("Torment/marks", out var rawTor) && !ReferenceEquals(rawTor, _rawTorment))
            {
                _rawTorment = rawTor;
                TormentMarked = ParseObjectUintKeys(rawTor);
                changed = true;
            }
            if ((activeMask & (1UL << 2)) != 0 && cs.TryGetValue("Delirium.Mirror", out var rawDel) && !ReferenceEquals(rawDel, _rawDelirium))
            {
                _rawDelirium = rawDel;
                DeliriousMapFromState = ParseDeliriousMapFlag(rawDel);
                changed = true;
            }

            if (changed) ContextVersion++;
            return changed;
        }

        public static bool InAnyBox(SpawnedMonster m, double areaTime, (int X0, int Y0, int X1, int Y1)[] boxes)
        {
            if (boxes.Length == 0) return false;
            var (x, y) = m.Walk.Position(areaTime);
            for (int i = 0; i < boxes.Length; i++)
            {
                var b = boxes[i];
                if (x >= b.X0 && x <= b.X1 && y >= b.Y0 && y <= b.Y1) return true;
            }
            return false;
        }
    }

    public static ulong EvaluateMask(
        GameArea area,
        InstanceState? instance,
        AreaLeagueCache cache,
        uint monsterId,
        SpawnedMonster m,
        ulong activeConfigMask)
    {
        if (activeConfigMask == 0) return 0;
        string vid = m.Variety?.Id ?? "";
        ulong matched = 0;

        // 0: Breach
        if ((activeConfigMask & (1UL << 0)) != 0 && IsBreach(vid, cache))
            matched |= 1UL << 0;

        // 1: Legion
        if ((activeConfigMask & (1UL << 1)) != 0 && IsLegion(vid, cache))
            matched |= 1UL << 1;

        // 2: Delirium
        if ((activeConfigMask & (1UL << 2)) != 0 && IsDelirium(vid, m, cache))
            matched |= 1UL << 2;

        // 3: Harvest
        if ((activeConfigMask & (1UL << 3)) != 0 && IsHarvest(vid, cache))
            matched |= 1UL << 3;

        // 4: Expedition
        if ((activeConfigMask & (1UL << 4)) != 0 && IsExpedition(vid, monsterId, cache))
            matched |= 1UL << 4;

        // 5: Essence
        if ((activeConfigMask & (1UL << 5)) != 0 && IsEssence(monsterId, m, cache))
            matched |= 1UL << 5;

        // 6: Blight
        if ((activeConfigMask & (1UL << 6)) != 0 && IsBlight(vid, cache))
            matched |= 1UL << 6;

        // 7: Abyss
        if ((activeConfigMask & (1UL << 7)) != 0 && IsAbyss(vid, cache))
            matched |= 1UL << 7;

        // 8: Ultimatum
        if ((activeConfigMask & (1UL << 8)) != 0 && IsUltimatum(vid, monsterId, cache))
            matched |= 1UL << 8;

        // 9: Strongbox
        if ((activeConfigMask & (1UL << 9)) != 0 && IsStrongbox(monsterId, m, cache))
            matched |= 1UL << 9;

        // 10: Rogue Exile
        if ((activeConfigMask & (1UL << 10)) != 0 && IsRogueExile(vid, m))
            matched |= 1UL << 10;

        // 11: Beyond
        if ((activeConfigMask & (1UL << 11)) != 0 && IsBeyond(vid))
            matched |= 1UL << 11;

        // 12: Harbinger
        if ((activeConfigMask & (1UL << 12)) != 0 && IsHarbinger(vid, monsterId, cache))
            matched |= 1UL << 12;

        // 13: Torment
        if ((activeConfigMask & (1UL << 13)) != 0 && IsTorment(vid, monsterId, m, cache))
            matched |= 1UL << 13;

        // 14: Bestiary
        if ((activeConfigMask & (1UL << 14)) != 0 && IsBestiary(vid, monsterId, instance, cache))
            matched |= 1UL << 14;

        // 15: Incursion
        if ((activeConfigMask & (1UL << 15)) != 0 && IsIncursion(vid, m, area.Time, cache))
            matched |= 1UL << 15;

        // 16: Betrayal
        if ((activeConfigMask & (1UL << 16)) != 0 && IsBetrayal(vid, m, area.Time, cache))
            matched |= 1UL << 16;

        // 17: Settlers
        if ((activeConfigMask & (1UL << 17)) != 0 && IsSettlers(vid, area, monsterId, cache))
            matched |= 1UL << 17;

        // 18: Wildwood
        if ((activeConfigMask & (1UL << 18)) != 0 && IsWildwood(vid, monsterId, m, area.Time, instance, cache))
            matched |= 1UL << 18;

        // 19: Delve
        if ((activeConfigMask & (1UL << 19)) != 0 && IsDelve(vid, cache))
            matched |= 1UL << 19;

        // 20: Heist
        if ((activeConfigMask & (1UL << 20)) != 0 && IsHeist(vid, m, cache))
            matched |= 1UL << 20;

        // 21: Sanctum
        if ((activeConfigMask & (1UL << 21)) != 0 && IsSanctum(vid, cache))
            matched |= 1UL << 21;

        // 22: Deepwater
        if ((activeConfigMask & (1UL << 22)) != 0 && IsDeepwater(cache))
            matched |= 1UL << 22;

        // 23: Mercenary
        if ((activeConfigMask & (1UL << 23)) != 0 && IsMercenary(vid, m))
            matched |= 1UL << 23;

        // 24: Synthesis
        if ((activeConfigMask & (1UL << 24)) != 0 && IsSynthesis(vid, cache))
            matched |= 1UL << 24;

        // 25: Vaal Side Area
        if ((activeConfigMask & (1UL << 25)) != 0 && cache.IsVaalSide)
            matched |= 1UL << 25;

        return matched;
    }

    static bool IsBreach(string vid, AreaLeagueCache cache) =>
        cache.IsBreachArea
        || vid.StartsWith("Metadata/Monsters/Breach/", StringComparison.OrdinalIgnoreCase)
        || vid.StartsWith("Metadata/Monsters/BreachBossFallenKnight/", StringComparison.OrdinalIgnoreCase)
        || vid.StartsWith("Metadata/Monsters/BreachBossHandMage/", StringComparison.OrdinalIgnoreCase)
        || vid.StartsWith("Metadata/Monsters/BreachBosses/", StringComparison.OrdinalIgnoreCase);

    static bool IsLegion(string vid, AreaLeagueCache cache) =>
        cache.IsLegionArea
        || vid.StartsWith("Metadata/Monsters/LegionLeague/", StringComparison.OrdinalIgnoreCase)
        || FaridunLegionVarieties.Contains(vid);

    static bool IsDelirium(string vid, SpawnedMonster m, AreaLeagueCache cache)
    {
        if (cache.IsSimulacrumArea || cache.IsDeliriousMapStatic || cache.DeliriousMapFromState)
            return true;
        if (vid.StartsWith("Metadata/Monsters/LeagueAffliction/", StringComparison.OrdinalIgnoreCase)
            || vid.StartsWith("Metadata/Monsters/Daemon/Affliction", StringComparison.OrdinalIgnoreCase))
            return true;
        if (m.Mods.Effects[Stat.MonsterIsInAfflictionFog] > 0)
            return true;
        foreach (var kv in m.TemporaryStats)
            if (kv.Key.StartsWith("delirium-mirror-fog-", StringComparison.Ordinal))
                return true;
        return false;
    }

    static bool IsHarvest(string vid, AreaLeagueCache cache)
    {
        if (cache.IsHarvestArea) return true;
        if (FaridunHarvestVarieties.Contains(vid)) return true;
        if (!vid.StartsWith("Metadata/Monsters/LeagueHarvest/", StringComparison.OrdinalIgnoreCase)) return false;
        // Mandatory exclusions: 3 T17 map bosses (*MapBoss) and 18 Bestiary Einhar Memory minions (*MemoryLine)
        return !vid.EndsWith("MapBoss", StringComparison.OrdinalIgnoreCase)
            && !vid.EndsWith("MemoryLine", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsExpedition(string vid, uint id, AreaLeagueCache cache)
    {
        if (cache.IsExpeditionArea) return true;
        if (cache.ExpeditionBodies is { Count: > 0 } bodies && bodies.Contains(id)) return true;
        if (vid.StartsWith("Metadata/Monsters/LeagueExpedition/", StringComparison.OrdinalIgnoreCase))
        {
            // Mandatory exclusions: 13 normal/T17 map lookalikes (*Standalone*, ApparitionExpeditionMap)
            return !vid.Contains("Standalone", StringComparison.OrdinalIgnoreCase)
                && !vid.EndsWith("ApparitionExpeditionMap", StringComparison.OrdinalIgnoreCase);
        }
        return vid.EndsWith("Expedition", StringComparison.OrdinalIgnoreCase)
            || vid.EndsWith("Expedition_", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsEssence(uint id, SpawnedMonster m, AreaLeagueCache cache)
    {
        if (cache.EssenceIds is { Count: > 0 } ids && ids.Contains(id)) return true;
        if (HasAppliedSource(m, "Essence.CrystalResonance")) return true;
        return HasModContaining(m, "Essence");
    }

    static bool IsBlight(string vid, AreaLeagueCache cache) =>
        cache.IsBlightedMapStatic
        || vid.StartsWith("Metadata/Monsters/LeagueBlight/", StringComparison.OrdinalIgnoreCase)
        || (vid.StartsWith("Metadata/Monsters/FaridunLeague/", StringComparison.OrdinalIgnoreCase)
            && vid.Contains("Blight", StringComparison.OrdinalIgnoreCase));

    static bool IsAbyss(string vid, AreaLeagueCache cache) =>
        cache.IsAbyssArea
        || vid.StartsWith("Metadata/Monsters/AbyssTwoLeague/", StringComparison.OrdinalIgnoreCase)
        || vid.Equals("Metadata/Monsters/Totems/AbyssCrystalPillarMapStandalone", StringComparison.OrdinalIgnoreCase)
        || vid.Equals("Metadata/Monsters/ReligiousTemplar/AbyssLichBoss1", StringComparison.OrdinalIgnoreCase)
        || vid.Equals("Metadata/Monsters/ReligiousTemplar/AbyssLichBoss2", StringComparison.OrdinalIgnoreCase)
        || vid.StartsWith("Metadata/Monsters/AbyssLichBoss/", StringComparison.OrdinalIgnoreCase);

    static bool IsUltimatum(string vid, uint id, AreaLeagueCache cache)
    {
        if (cache.IsUltimatumArea) return true;
        if (cache.UltimatumMembers is { Count: > 0 } members && members.Contains(id)) return true;
        if (vid.Equals("Metadata/Monsters/FaridunLeague/FaridunZombie/FaridunZombieUltimatum", StringComparison.OrdinalIgnoreCase))
            return true;
        // Exclude T17 GuardGoliathAtlasUber / GuardSpearWeakAtlasUber
        return vid.StartsWith("Metadata/Monsters/LeagueUltimatum/", StringComparison.OrdinalIgnoreCase)
            && !vid.EndsWith("AtlasUber", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsStrongbox(uint id, SpawnedMonster m, AreaLeagueCache cache) =>
        m.AnimatedStrongboxWeapon is not null
        || (cache.StrongboxGuards is { Count: > 0 } guards && guards.Contains(id));

    static bool IsRogueExile(string vid, SpawnedMonster m)
    {
        if (m.IsWildRogueExile) return true;
        if (!vid.StartsWith("Metadata/Monsters/Exiles/", StringComparison.OrdinalIgnoreCase)) return false;
        // Mandatory exclusions: 12 MapBoss / Kitava varieties under Exiles/
        return !vid.EndsWith("MapBoss", StringComparison.OrdinalIgnoreCase)
            && !vid.EndsWith("Kitava", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsBeyond(string vid) =>
        vid.StartsWith("Metadata/Monsters/LeagueHellscape/", StringComparison.OrdinalIgnoreCase)
        && !vid.EndsWith("CrimsonIron", StringComparison.OrdinalIgnoreCase)
        && !vid.Contains("Standalone", StringComparison.OrdinalIgnoreCase);

    static bool IsHarbinger(string vid, uint id, AreaLeagueCache cache)
    {
        if (cache.IsHarbingerBeachheadArea) return true;
        if (cache.HarbingerMinions is { Count: > 0 } mins && mins.Contains(id)) return true;
        return vid.StartsWith("Metadata/Monsters/Avatar/Avatar", StringComparison.OrdinalIgnoreCase)
            || vid.Contains("HarbingerTotemScarab", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsTorment(string vid, uint id, SpawnedMonster m, AreaLeagueCache cache)
    {
        if (vid.StartsWith("Metadata/Monsters/Spirit/Tormented", StringComparison.OrdinalIgnoreCase))
            return true;
        if (cache.TormentMarked is { Count: > 0 } marks && marks.Contains(id))
            return true;
        return HasModContaining(m, "TormentTouchedEffect") || HasModContaining(m, "TormentPossessedEffect");
    }

    static bool IsBestiary(string vid, uint id, InstanceState? instance, AreaLeagueCache cache)
    {
        if (cache.IsBestiaryArea) return true;
        if (cache.BestiaryBeasts is { Count: > 0 } beasts && beasts.Contains(id)) return true;
        if (vid.StartsWith("Metadata/Monsters/LeagueBestiary/", StringComparison.OrdinalIgnoreCase)
            || vid.Equals("Metadata/Monsters/LeagueAzmeri/GullGoliathBestiary_", StringComparison.OrdinalIgnoreCase)
            || (vid.StartsWith("Metadata/Monsters/LeagueHarvest/", StringComparison.OrdinalIgnoreCase)
                && vid.EndsWith("MemoryLine", StringComparison.OrdinalIgnoreCase)))
            return true;
        if (instance is not null && instance.World.MonsterOrigins.TryGetValue(id, out var origin) && origin.Object.Stats is { Count: > 0 } stats)
        {
            for (int i = 0; i < stats.Count; i++)
                if (stats[i].Key == Stat.MonsterMinimapIcon && stats[i].Value is RedBeastIcon or YellowBeastIcon)
                    return true;
        }
        return false;
    }

    static bool IsIncursion(string vid, SpawnedMonster m, double areaTime, AreaLeagueCache cache) =>
        cache.IsIncursionArea
        || AreaLeagueCache.InAnyBox(m, areaTime, cache.IncursionFeatureBoxes)
        || vid.StartsWith("Metadata/Monsters/VaalArchitect/", StringComparison.OrdinalIgnoreCase)
        || vid.StartsWith("Metadata/Monsters/LeagueIncursion/", StringComparison.OrdinalIgnoreCase)
        || vid.Equals("Metadata/Monsters/VaalWraith/VaalWraithChampionTreasurer", StringComparison.OrdinalIgnoreCase)
        || vid.Equals("Metadata/Monsters/Atziri/AtziriIncursion", StringComparison.OrdinalIgnoreCase);

    static bool IsBetrayal(string vid, SpawnedMonster m, double areaTime, AreaLeagueCache cache)
    {
        if (cache.IsBetrayalArea || AreaLeagueCache.InAnyBox(m, areaTime, cache.BetrayalFeatureBoxes))
            return true;
        if (vid.Equals("Metadata/Monsters/Totems/BetrayalHealingTotem", StringComparison.OrdinalIgnoreCase)
            || vid.Equals("Metadata/Monsters/Statue/PetrificationStatue", StringComparison.OrdinalIgnoreCase))
            return true;
        // Exclude T17 Ziggurat boss BetrayalCatarinaMapBoss
        return vid.StartsWith("Metadata/Monsters/LeagueBetrayal/", StringComparison.OrdinalIgnoreCase)
            && !vid.EndsWith("MapBoss", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsSettlers(string vid, GameArea area, uint id, AreaLeagueCache cache)
    {
        if (cache.IsSettlersBossArea) return true;
        if (area.Buffs.HasRow(id, BuffBismuthEmpowered)) return true;
        if (vid.StartsWith("Metadata/Monsters/LeagueKalguur/", StringComparison.OrdinalIgnoreCase)) return true;
        if (vid.EndsWith("CrimsonIron", StringComparison.OrdinalIgnoreCase)) return true;
        if (SettlersVerisiumVarieties.Contains(vid)) return true;
        if (vid.StartsWith("Metadata/Monsters/InvisibleFire/BismuthMineralTornado", StringComparison.OrdinalIgnoreCase)) return true;
        return vid.StartsWith("Metadata/Monsters/FaridunLeague/", StringComparison.OrdinalIgnoreCase)
            && vid.Contains("Settlers", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsWildwood(string vid, uint id, SpawnedMonster m, double areaTime, InstanceState? instance, AreaLeagueCache cache)
    {
        if (cache.IsWildwoodBossArea || AreaLeagueCache.InAnyBox(m, areaTime, cache.WildwoodFeatureBoxes))
            return true;
        if (m.Mods.Effects[Stat.NumberOfWispTypesOnMonster] > 0)
            return true;
        if (HasAppliedSource(m, "WildwoodWisps") || HasAppliedSource(m, "ViridianWildwood") || HasAppliedSource(m, "ThoroughExploration"))
            return true;
        if (HasModContaining(m, "AzmeriDust"))
            return true;
        if (instance is not null && instance.World.MonsterOrigins.TryGetValue(id, out var origin) && origin.Object.Stats is { Count: > 0 } stats)
        {
            for (int i = 0; i < stats.Count; i++)
                if (stats[i].Key == Stat.CannotHaveAzmeriDust && stats[i].Value != 0)
                    return true;
        }
        // Exclude Ritual (*Standalone*), T17 (*AtlasUber), and Bestiary (GullGoliathBestiary_)
        return vid.StartsWith("Metadata/Monsters/LeagueAzmeri/", StringComparison.OrdinalIgnoreCase)
            && !vid.Contains("Standalone", StringComparison.OrdinalIgnoreCase)
            && !vid.EndsWith("AtlasUber", StringComparison.OrdinalIgnoreCase)
            && !vid.Contains("Bestiary", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsDelve(string vid, AreaLeagueCache cache) =>
        cache.IsDelveArea || DelveMapSulphiteVarieties.Contains(vid);

    static bool IsHeist(string vid, SpawnedMonster m, AreaLeagueCache cache) =>
        cache.IsHeistArea
        || (cache.HeistGuardPacks is { Count: > 0 } packs && packs.Contains(m.PackId))
        || HeistPatrolVarieties.Contains(vid);

    static bool IsSanctum(string vid, AreaLeagueCache cache)
    {
        if (cache.IsSanctumArea) return true;
        if (!vid.StartsWith("Metadata/Monsters/LeagueSanctum/", StringComparison.OrdinalIgnoreCase)) return false;
        return !vid.EndsWith("Map", StringComparison.OrdinalIgnoreCase)
            && !vid.EndsWith("AtlasUber", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsDeepwater(AreaLeagueCache cache) => cache.IsDeepwaterArea;

    static bool IsMercenary(string vid, SpawnedMonster m) =>
        !m.IsAlliedCompanion
        && vid.StartsWith("Metadata/Monsters/Mercenaries/", StringComparison.OrdinalIgnoreCase);

    static bool IsSynthesis(string vid, AreaLeagueCache cache) =>
        cache.IsSynthesisArea
        || vid.StartsWith("Metadata/Monsters/LeagueSynthesis/", StringComparison.OrdinalIgnoreCase);

    static bool HasAppliedSource(SpawnedMonster m, string keyword)
    {
        var srcs = m.Mods.AppliedSources;
        for (int i = 0; i < srcs.Count; i++)
            if (srcs[i].Contains(keyword, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    static bool HasModContaining(SpawnedMonster m, string keyword)
    {
        if (m.Mods.Mods.Count == 0) return false;
        var modCatalog = Program.Items?.Mods;
        if (modCatalog is null) return false;
        for (int i = 0; i < m.Mods.Mods.Count; i++)
        {
            if (modCatalog.ByHash(m.Mods.Mods[i].Hash) is { } info
                && info.Id.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    // ---- Defensive ContentState JSON Parsers (case-insensitive, fail-safe) ----

    static bool TryGetPropCI(JsonElement obj, string name, out JsonElement val)
    {
        if (obj.ValueKind == JsonValueKind.Object)
        {
            if (obj.TryGetProperty(name, out val)) return true;
            foreach (var p in obj.EnumerateObject())
                if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) { val = p.Value; return true; }
        }
        val = default;
        return false;
    }

    static void CollectUintArray(JsonElement el, HashSet<uint> dst)
    {
        if (el.ValueKind != JsonValueKind.Array) return;
        foreach (var item in el.EnumerateArray())
            if (item.ValueKind == JsonValueKind.Number && item.TryGetUInt32(out uint v) && v != 0)
                dst.Add(v);
    }

    static HashSet<uint>? ParseUintArraysFromObjects(string raw, string propA, string propB)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
            var set = new HashSet<uint>();
            foreach (var obj in doc.RootElement.EnumerateArray())
            {
                if (TryGetPropCI(obj, propA, out var a)) CollectUintArray(a, set);
                if (TryGetPropCI(obj, propB, out var b)) CollectUintArray(b, set);
            }
            return set.Count > 0 ? set : null;
        }
        catch { return null; }
    }

    static HashSet<uint>? ParseEssenceIds(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
            var set = new HashSet<uint>();
            foreach (var mono in doc.RootElement.EnumerateArray())
            {
                if (TryGetPropCI(mono, "Monster", out var m) && m.ValueKind == JsonValueKind.Number && m.TryGetUInt32(out uint mv) && mv != 0) set.Add(mv);
                if (TryGetPropCI(mono, "Preview", out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetUInt32(out uint pv) && pv != 0) set.Add(pv);
                if (TryGetPropCI(mono, "Minis", out var minis) && minis.ValueKind == JsonValueKind.Array)
                {
                    foreach (var mini in minis.EnumerateArray())
                    {
                        if (TryGetPropCI(mini, "Monster", out var mm) && mm.ValueKind == JsonValueKind.Number && mm.TryGetUInt32(out uint mmv) && mmv != 0) set.Add(mmv);
                        if (TryGetPropCI(mini, "Preview", out var mp) && mp.ValueKind == JsonValueKind.Number && mp.TryGetUInt32(out uint mpv) && mpv != 0) set.Add(mpv);
                    }
                }
            }
            return set.Count > 0 ? set : null;
        }
        catch { return null; }
    }

    static HashSet<uint>? ParseHarbingerIds(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
            var set = new HashSet<uint>();
            foreach (var enc in doc.RootElement.EnumerateArray())
            {
                if (TryGetPropCI(enc, "Monster", out var m) && m.ValueKind == JsonValueKind.Number && m.TryGetUInt32(out uint mv) && mv != 0) set.Add(mv);
                if (TryGetPropCI(enc, "Helpers", out var h)) CollectUintArray(h, set);
                if (TryGetPropCI(enc, "Minions", out var mins)) CollectUintArray(mins, set);
                if (TryGetPropCI(enc, "Obelisks", out var obs)) CollectUintArray(obs, set);
            }
            return set.Count > 0 ? set : null;
        }
        catch { return null; }
    }

    static HashSet<uint>? ParseNestedIdArray(string raw, string listProp, string idProp)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (!TryGetPropCI(doc.RootElement, listProp, out var arr) || arr.ValueKind != JsonValueKind.Array) return null;
            var set = new HashSet<uint>();
            foreach (var item in arr.EnumerateArray())
                if (TryGetPropCI(item, idProp, out var idEl) && idEl.ValueKind == JsonValueKind.Number && idEl.TryGetUInt32(out uint v) && v != 0)
                    set.Add(v);
            return set.Count > 0 ? set : null;
        }
        catch { return null; }
    }

    static HashSet<uint>? ParseTopLevelUintArray(string raw, string prop)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (!TryGetPropCI(doc.RootElement, prop, out var arr)) return null;
            var set = new HashSet<uint>();
            CollectUintArray(arr, set);
            return set.Count > 0 ? set : null;
        }
        catch { return null; }
    }

    static HashSet<int>? ParseIntFieldFromArray(string raw, string prop)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
            var set = new HashSet<int>();
            foreach (var item in doc.RootElement.EnumerateArray())
                if (TryGetPropCI(item, prop, out var el) && el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out int v) && v != 0)
                    set.Add(v);
            return set.Count > 0 ? set : null;
        }
        catch { return null; }
    }

    static HashSet<uint>? ParseObjectUintKeys(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            var set = new HashSet<uint>();
            foreach (var p in doc.RootElement.EnumerateObject())
                if (uint.TryParse(p.Name, out uint v) && v != 0) set.Add(v);
            return set.Count > 0 ? set : null;
        }
        catch { return null; }
    }

    static bool ParseDeliriousMapFlag(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            return TryGetPropCI(doc.RootElement, "IsDeliriousMap", out var flag) && flag.ValueKind == JsonValueKind.True;
        }
        catch { return false; }
    }
}
