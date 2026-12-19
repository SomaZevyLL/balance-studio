using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record ChallengeReward
{
    /// <summary>"mtx" | "currency" | "unique" | "item" | "gold"</summary>
    public string Type { get; init; } = "currency";
    /// <summary>MTX hash (as uint string) or name, BaseTypeId or item name, Unique key or name, or empty for gold.</summary>
    public string Target { get; init; } = "";
    /// <summary>Human-readable label shown in UI and chat.</summary>
    public string Label { get; init; } = "";
    public int Amount { get; init; } = 1;
}

public sealed record ChallengeDef
{
    public string Id { get; init; } = "";
    public string TitleRu { get; init; } = "";
    public string TitleEn { get; init; } = "";
    public string DescriptionRu { get; init; } = "";
    public string DescriptionEn { get; init; } = "";
    /// <summary>"easy" | "medium" | "hard" | "uber"</summary>
    public string Difficulty { get; init; } = "easy";
    public int Points { get; init; } = 1;
    public string Rotation { get; init; } = "Постоянные";
    /// <summary>"active" | "hidden" | "archived"</summary>
    public string Status { get; init; } = "active";
    public int SortOrder { get; init; } = 0;
    /// <summary>
    /// reach_level | reach_paragon | kill_monsters | kill_boss_id | complete_maps |
    /// corrupt_items | use_currency | drop_uniques | delve_depth | playtime_hours | quest_flag | manual
    /// </summary>
    public string ConditionType { get; init; } = "reach_level";
    public long TargetValue { get; init; } = 1;
    public string OptionalFilter { get; init; } = "";
    public List<ChallengeReward> Rewards { get; init; } = [];
}

public sealed record ChallengeMilestoneDef
{
    public string Id { get; init; } = "";
    public string TitleRu { get; init; } = "";
    public string TitleEn { get; init; } = "";
    /// <summary>"completed" | "points"</summary>
    public string Metric { get; init; } = "completed";
    public int Threshold { get; init; } = 3;
    public List<ChallengeReward> Rewards { get; init; } = [];
}

public sealed record ChallengesConfig
{
    public static readonly HashSet<string> ValidDifficulties = new(StringComparer.OrdinalIgnoreCase)
    {
        "easy", "medium", "hard", "uber",
    };

    public static readonly HashSet<string> ValidStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "active", "hidden", "archived",
    };

    public static readonly HashSet<string> ValidConditionTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "reach_level",
        "reach_paragon",
        "kill_monsters",
        "kill_boss_id",
        "complete_maps",
        "corrupt_items",
        "use_currency",
        "drop_uniques",
        "delve_depth",
        "playtime_hours",
        "quest_flag",
        "manual",
    };

    public static readonly HashSet<string> ValidRewardTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "mtx", "currency", "unique", "item", "gold",
    };

    public static readonly HashSet<string> ValidKillFilters = new(StringComparer.OrdinalIgnoreCase)
    {
        "", "any", "rare", "map_boss", "pinnacle", "uber", "league_boss",
    };

    public static int DefaultPointsForDifficulty(string? difficulty) => (difficulty ?? "").ToLowerInvariant() switch
    {
        "medium" => 2,
        "hard" => 4,
        "uber" => 8,
        _ => 1,
    };

    public bool Enabled { get; init; } = false;
    public bool AnnounceGlobally { get; init; } = true;
    public bool AutoGrantMtxOnComplete { get; init; } = true;
    public string ActiveRotation { get; init; } = "";
    public List<ChallengeDef> Challenges { get; init; } = [];
    public List<ChallengeMilestoneDef> Milestones { get; init; } = [];

    [JsonIgnore]
    public bool AnyActive => Enabled && (Challenges.Count > 0 || Milestones.Count > 0);

    public static ChallengesConfig BuildStarterPack(CosmeticsDropsEngine? cosmetics = null)
    {
        // Pick real catalog pets/cosmetics if available, otherwise fall back to well-known names
        string pet1Target = "", pet1Label = "Случайный питомец / Pet";
        string pet2Target = "", pet2Label = "Редкий питомец / Rare Pet";
        string mtx3Target = "", mtx3Label = "Косметический эффект / MTX Effect";
        if (cosmetics is not null && cosmetics.Cosmetics.Count > 0)
        {
            var pets = cosmetics.Cosmetics
                .Where(c => CosmeticsDropsEngine.IsPet(c) && !c.Name.Contains("Expired", StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.Value)
                .ToList();
            if (pets.Count > 0)
            {
                var p1 = pets[Math.Min(pets.Count / 4, pets.Count - 1)];
                pet1Target = p1.Hash.ToString();
                pet1Label = p1.Name;
                var p2 = pets[Math.Min((pets.Count * 3) / 4, pets.Count - 1)];
                pet2Target = p2.Hash.ToString();
                pet2Label = p2.Name;
            }
            var portals = cosmetics.Cosmetics
                .Where(c => c.Kind.Contains("Portal", StringComparison.OrdinalIgnoreCase)
                    || c.Kind.Contains("Wing", StringComparison.OrdinalIgnoreCase)
                    || c.Kind.Contains("Back", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(c => c.Value)
                .ToList();
            if (portals.Count > 0)
            {
                var m = portals[0];
                mtx3Target = m.Hash.ToString();
                mtx3Label = m.Name;
            }
        }

        var challenges = new List<ChallengeDef>
        {
            new()
            {
                Id = "ch_first_steps",
                TitleRu = "Первые шаги в Рэкласте",
                TitleEn = "First Steps in Wraeclast",
                DescriptionRu = "Достигните 30-го уровня любым персонажем аккаунта.",
                DescriptionEn = "Reach character level 30 on any character.",
                Difficulty = "easy",
                Points = 1,
                Rotation = "Постоянные",
                Status = "active",
                SortOrder = 10,
                ConditionType = "reach_level",
                TargetValue = 30,
                Rewards =
                [
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyRerollRare", Label = "Chaos Orb", Amount = 10 },
                    new ChallengeReward { Type = "gold", Target = "", Label = "Gold", Amount = 25_000 },
                ],
            },
            new()
            {
                Id = "ch_campaign_complete",
                TitleRu = "Покоритель кампании",
                TitleEn = "Campaign Conqueror",
                DescriptionRu = "Достигните 70-го уровня и выйдите на карты Атласа.",
                DescriptionEn = "Reach level 70 and enter Atlas endgame.",
                Difficulty = "easy",
                Points = 1,
                Rotation = "Постоянные",
                Status = "active",
                SortOrder = 20,
                ConditionType = "reach_level",
                TargetValue = 70,
                Rewards =
                [
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyRerollRare", Label = "Chaos Orb", Amount = 25 },
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyUpgradeToRare", Label = "Orb of Alchemy", Amount = 30 },
                ],
            },
            new()
            {
                Id = "ch_slayer_1000",
                TitleRu = "Зачистка Рэкласта",
                TitleEn = "Wraeclast Sweeper",
                DescriptionRu = "Убейте 1 000 враждебных монстров.",
                DescriptionEn = "Slay 1,000 hostile monsters.",
                Difficulty = "easy",
                Points = 1,
                Rotation = "Постоянные",
                Status = "active",
                SortOrder = 30,
                ConditionType = "kill_monsters",
                TargetValue = 1000,
                OptionalFilter = "any",
                Rewards =
                [
                    new ChallengeReward { Type = "gold", Target = "", Label = "Gold", Amount = 50_000 },
                ],
            },
            new()
            {
                Id = "ch_rare_hunter",
                TitleRu = "Охотник за редкими",
                TitleEn = "Rare Hunter",
                DescriptionRu = "Убейте 250 редких (Rare) монстров.",
                DescriptionEn = "Slay 250 Rare monsters.",
                Difficulty = "medium",
                Points = 2,
                Rotation = "Постоянные",
                Status = "active",
                SortOrder = 40,
                ConditionType = "kill_monsters",
                TargetValue = 250,
                OptionalFilter = "rare",
                Rewards =
                [
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyModValues", Label = "Divine Orb", Amount = 1 },
                ],
            },
            new()
            {
                Id = "ch_atlas_mapper",
                TitleRu = "Картограф Атласа",
                TitleEn = "Atlas Cartographer",
                DescriptionRu = "Завершите 25 карт Атласа (любого тира).",
                DescriptionEn = "Complete 25 Atlas maps of any tier.",
                Difficulty = "medium",
                Points = 2,
                Rotation = "Ротация 1",
                Status = "active",
                SortOrder = 50,
                ConditionType = "complete_maps",
                TargetValue = 25,
                OptionalFilter = "1",
                Rewards =
                [
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyRerollRare", Label = "Chaos Orb", Amount = 40 },
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyCorrupt", Label = "Vaal Orb", Amount = 20 },
                ],
            },
            new()
            {
                Id = "ch_red_tier_master",
                TitleRu = "Хозяин красных карт",
                TitleEn = "Red Tier Master",
                DescriptionRu = "Завершите 30 красных карт (T11+).",
                DescriptionEn = "Complete 30 Red Tier maps (T11+).",
                Difficulty = "medium",
                Points = 2,
                Rotation = "Ротация 1",
                Status = "active",
                SortOrder = 60,
                ConditionType = "complete_maps",
                TargetValue = 30,
                OptionalFilter = "11",
                Rewards =
                [
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyModValues", Label = "Divine Orb", Amount = 2 },
                ],
            },
            new()
            {
                Id = "ch_vaal_gambler",
                TitleRu = "Безумие Ваал",
                TitleEn = "Vaal Temptation",
                DescriptionRu = "Оскверните 25 предметов Сферой Ваал или на Алтаре.",
                DescriptionEn = "Corrupt 25 items using Vaal Orbs or Corruption Altars.",
                Difficulty = "medium",
                Points = 2,
                Rotation = "Ротация 1",
                Status = "active",
                SortOrder = 70,
                ConditionType = "corrupt_items",
                TargetValue = 25,
                Rewards =
                [
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyCorrupt", Label = "Vaal Orb", Amount = 30 },
                    new ChallengeReward { Type = "gold", Target = "", Label = "Gold", Amount = 100_000 },
                ],
            },
            new()
            {
                Id = "ch_unique_collector",
                TitleRu = "Искатель реликвий",
                TitleEn = "Relic Seeker",
                DescriptionRu = "Выбейте 50 уникальных предметов с монстров или сундуков.",
                DescriptionEn = "Find 50 Unique item drops.",
                Difficulty = "hard",
                Points = 4,
                Rotation = "Постоянные",
                Status = "active",
                SortOrder = 80,
                ConditionType = "drop_uniques",
                TargetValue = 50,
                Rewards =
                [
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyModValues", Label = "Divine Orb", Amount = 3 },
                    new ChallengeReward { Type = "unique", Target = "Tabula Rasa", Label = "Tabula Rasa", Amount = 1 },
                ],
            },
            new()
            {
                Id = "ch_delve_diver",
                TitleRu = "Погружение во тьму",
                TitleEn = "Into the Abyss",
                DescriptionRu = "Достигните глубины 150 в шахте Спуска (Delve).",
                DescriptionEn = "Reach Delve depth 150 in the Azurite Mine.",
                Difficulty = "hard",
                Points = 4,
                Rotation = "Ротация 1",
                Status = "active",
                SortOrder = 90,
                ConditionType = "delve_depth",
                TargetValue = 150,
                Rewards =
                [
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyModValues", Label = "Divine Orb", Amount = 3 },
                    new ChallengeReward { Type = "gold", Target = "", Label = "Gold", Amount = 250_000 },
                ],
            },
            new()
            {
                Id = "ch_pinnacle_slayer",
                TitleRu = "Убийца Пиннакл-боссов",
                TitleEn = "Pinnacle Slayer",
                DescriptionRu = "Победите 5 Пиннакл-боссов Атласа (Шейпер, Элдер, Сирус, Мейвен, Пожиратель, Экзарх).",
                DescriptionEn = "Defeat 5 Pinnacle Atlas bosses.",
                Difficulty = "hard",
                Points = 4,
                Rotation = "Боссы",
                Status = "active",
                SortOrder = 100,
                ConditionType = "kill_monsters",
                TargetValue = 5,
                OptionalFilter = "pinnacle",
                Rewards =
                [
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyModValues", Label = "Divine Orb", Amount = 5 },
                ],
            },
            new()
            {
                Id = "ch_level_100",
                TitleRu = "Вершина мастерства",
                TitleEn = "Pinnacle of Mastery",
                DescriptionRu = "Достигните максимального 100-го уровня персонажем.",
                DescriptionEn = "Reach character level 100.",
                Difficulty = "uber",
                Points = 8,
                Rotation = "Постоянные",
                Status = "active",
                SortOrder = 110,
                ConditionType = "reach_level",
                TargetValue = 100,
                Rewards =
                [
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyModValues", Label = "Divine Orb", Amount = 10 },
                    new ChallengeReward { Type = "gold", Target = "", Label = "Gold", Amount = 500_000 },
                ],
            },
            new()
            {
                Id = "ch_uber_conqueror",
                TitleRu = "Повелитель Убер-боссов",
                TitleEn = "Uber Boss Vanquisher",
                DescriptionRu = "Победите 3 Убер-боссов (ур. зоны 85+).",
                DescriptionEn = "Defeat 3 Uber Pinnacle bosses (area level 85+).",
                Difficulty = "uber",
                Points = 8,
                Rotation = "Боссы",
                Status = "active",
                SortOrder = 120,
                ConditionType = "kill_monsters",
                TargetValue = 3,
                OptionalFilter = "uber",
                Rewards =
                [
                    new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyModValues", Label = "Divine Orb", Amount = 15 },
                ],
            },
        };

        var milestones = new List<ChallengeMilestoneDef>
        {
            new()
            {
                Id = "ms_3_done",
                TitleRu = "Веха I — 3 достижения",
                TitleEn = "Milestone I — 3 Challenges",
                Metric = "completed",
                Threshold = 3,
                Rewards = string.IsNullOrEmpty(pet1Target)
                    ? [new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyModValues", Label = "Divine Orb", Amount = 2 }]
                    : [new ChallengeReward { Type = "mtx", Target = pet1Target, Label = pet1Label, Amount = 1 }],
            },
            new()
            {
                Id = "ms_6_done",
                TitleRu = "Веха II — 6 достижений",
                TitleEn = "Milestone II — 6 Challenges",
                Metric = "completed",
                Threshold = 6,
                Rewards = string.IsNullOrEmpty(pet2Target)
                    ? [new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyModValues", Label = "Divine Orb", Amount = 5 }]
                    : [new ChallengeReward { Type = "mtx", Target = pet2Target, Label = pet2Label, Amount = 1 }],
            },
            new()
            {
                Id = "ms_25_pts",
                TitleRu = "Веха III — 25 очков достижений",
                TitleEn = "Milestone III — 25 Challenge Points",
                Metric = "points",
                Threshold = 25,
                Rewards = string.IsNullOrEmpty(mtx3Target)
                    ? [new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyModValues", Label = "Divine Orb", Amount = 10 }]
                    : [
                        new ChallengeReward { Type = "mtx", Target = mtx3Target, Label = mtx3Label, Amount = 1 },
                        new ChallengeReward { Type = "currency", Target = "Metadata/Items/Currency/CurrencyModValues", Label = "Divine Orb", Amount = 5 },
                    ],
            },
        };

        return new ChallengesConfig
        {
            Enabled = false,
            AnnounceGlobally = true,
            AutoGrantMtxOnComplete = true,
            ActiveRotation = "Ротация 1",
            Challenges = challenges,
            Milestones = milestones,
        };
    }
}
