using System.Globalization;
using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    sealed record CategoryMeta(string Key, string NameRu, string NameEn, string DescRu, string DescEn);
    sealed record AreaLevelPresetMeta(string Id, int MinLevel, int MaxLevel, string NameRu, string NameEn);

    static readonly CategoryMeta[] MonsterCategoriesMeta =
    [
        new("normal", "Обычные", "Normal", "Белые монстры в актах, на картах и в эндгейме", "White monsters across acts, maps, and endgame"),
        new("magic", "Магические", "Magic", "Синие группы монстров с модификаторами", "Blue magic monster packs"),
        new("rare", "Редкие", "Rare", "Жёлтые монстры с несколькими аффиксами", "Yellow rare monsters with multiple affixes"),
        new("map_boss", "Боссы карт", "Map Bosses", "Уникальные боссы карт и сюжетных актов", "Unique map bosses and campaign act/quest bosses"),
        new("pinnacle_boss", "Вершинные боссы", "Pinnacle Bosses", "Создатель, Древний, Сирус, Мейвен, Пожиратель и Экзарх", "Shaper, Elder, Sirus, Maven, Eater, Exarch, etc."),
        new("uber_boss", "Убер-боссы", "Uber Bosses", "Усиленные версии вершинных боссов (ур. 85+ и Убер-Атзири)", "Uber Pinnacle encounters (Lv 85+ & Uber Atziri)"),
        new("league_boss", "Лиговые боссы", "League Bosses", "Боссы Разлома, Легиона, Спуска, Ультиматума и других лиг", "Unique league bosses (Breach, Legion, Delve, Ultimatum, Sanctum, etc.)"),
    ];

    static readonly AreaLevelPresetMeta[] AreaLevelPresetsMeta =
    [
        new("acts_1_5", 1, 45, "Акты 1–5", "Acts 1–5"),
        new("acts_6_10", 46, 67, "Акты 6–10", "Acts 6–10"),
        new("white_maps", 68, 72, "Белые карты (T1–T5)", "White Maps (T1–T5)"),
        new("yellow_maps", 73, 77, "Жёлтые карты (T6–T10)", "Yellow Maps (T6–T10)"),
        new("red_maps", 78, 100, "Красные карты и выше (T11+)", "Red maps and above (T11+)"),
        new("endgame_t17", 84, 100, "Эндгейм / T17+ и Уберы", "Endgame / T17+ & Ubers"),
    ];

    async Task<bool> TryHandleDifficultyApiAsync(StudioHttpContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/difficulty/quest-gems")
        {
            var config = _state.Current.Difficulty;
            await WriteJsonAsync(ctx, 200, new { Status = QuestStatus(config), Requested = config.Campaign.QuestGemsAllClasses });
            return true;
        }
        if (method == "GET" && path == "/api/difficulty/state")
        {
            await WriteJsonAsync(ctx, 200, BuildDifficultyStatePayload()).ConfigureAwait(false);
            return true;
        }

        if (method == "GET" && path == "/api/difficulty/bosses/search")
        {
            string q = ctx.Request.QueryString["q"] ?? "";
            string cat = ctx.Request.QueryString["category"] ?? "all";
            int limit = int.TryParse(ctx.Request.QueryString["limit"], out int parsed) ? parsed : 80;
            var catalog = DifficultyBossCatalog.Shared;
            var matches = catalog.Search(q, cat, limit);
            await WriteJsonAsync(ctx, 200, new
            {
                Ok = true,
                Total = catalog.All.Count,
                Bosses = matches.Select(b => new
                {
                    b.Key,
                    b.Category,
                    b.NameRu,
                    b.NameEn,
                    b.SubtitleRu,
                    b.SubtitleEn,
                    b.IsUber,
                    b.IsMultiPhase,
                    PhaseCount = b.VarietyIds.Length,
                }).ToArray(),
            }).ConfigureAwait(false);
            return true;
        }

        if (method == "POST" && path is "/api/difficulty/save" or "/api/difficulty/reset")
        {
            string scope = ctx.Request.QueryString["scope"] ?? "all";
            var req = path.EndsWith("/reset", StringComparison.Ordinal)
                ? new DifficultyCampaignConfig()
                : await ReadJsonAsync<DifficultyCampaignConfig>(ctx).ConfigureAwait(false);
            if (req is null || scope is not ("all" or "difficulty" or "campaign"))
            {
                await WriteJsonAsync(ctx, 400, new { Error = "Invalid difficulty section" }).ConfigureAwait(false);
                return true;
            }

            _state.SetDifficultyConfig(req, scope);
            if (scope != "campaign") _monsterDifficultyEngine?.SyncAll();
            if (scope != "difficulty") _campaignEngine?.SyncAll();
            if (_campaignEngine is not null)
                await _campaignEngine.RefreshOnlinePlayersAsync(progression: scope != "difficulty");
            await WriteJsonAsync(ctx, 200, new { Ok = true, State = BuildDifficultyStatePayload() }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    object BuildDifficultyStatePayload()
    {
        var snap = _state.Current;
        var cfg = snap.Difficulty;
        var idolScaling = snap.Idols.MapScaling;
        bool idolScalingActive = snap.Idols.Enabled && idolScaling.Enabled;
        var bossCatalog = DifficultyBossCatalog.Shared;
        var configuredBossMeta = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        if (cfg.Monsters.BossOverrides is { Count: > 0 })
        {
            foreach (var key in cfg.Monsters.BossOverrides.Keys)
            {
                var entry = bossCatalog.ByKey(key)
                    ?? (key.StartsWith("mv:", StringComparison.OrdinalIgnoreCase)
                        ? bossCatalog.Resolve(key[3..], false)
                        : bossCatalog.Resolve(key, false));
                if (entry is not null)
                {
                    configuredBossMeta[key] = new
                    {
                        entry.Key,
                        entry.Category,
                        entry.NameRu,
                        entry.NameEn,
                        entry.SubtitleRu,
                        entry.SubtitleEn,
                        entry.IsUber,
                        entry.IsMultiPhase,
                        PhaseCount = entry.VarietyIds.Length,
                    };
                }
                else
                {
                    string fallback = FormatFallbackBossName(key);
                    configuredBossMeta[key] = new
                    {
                        Key = key,
                        Category = "map",
                        NameRu = fallback,
                        NameEn = fallback,
                        SubtitleRu = "",
                        SubtitleEn = "",
                        IsUber = false,
                        IsMultiPhase = false,
                        PhaseCount = 1,
                    };
                }
            }
        }

        return new
        {
            Ok = true,
            Config = cfg,
            CombatSample = _monsterDifficultyEngine?.LatestSample,
            ActiveCount = CountActiveDifficultyRules(cfg),
            MonsterCount = CountActiveDifficultyRules(new() { Monsters = cfg.Monsters }),
            CampaignCount = CountActiveDifficultyRules(new() { Campaign = cfg.Campaign, Paragon = cfg.Paragon }),
            ScopedSave = true,
            QuestGemsStatus = QuestStatus(cfg),
            QuestGemsRequested = cfg.Campaign.QuestGemsAllClasses,
            QuestGemsActive = QuestStatus(cfg) == "active",
            ProcessScope = ProcessSettingsScope.Labels(),
            Categories = MonsterCategoriesMeta,
            AreaLevelPresets = AreaLevelPresetsMeta,
            BossCategories = DifficultyBossCatalog.Categories,
            BossCatalogTotal = bossCatalog.All.Count,
            ConfiguredBossesMeta = configuredBossMeta,
            LeagueMechanicsMeta = DifficultyLeagueDetector.Mechanics.Select(m => new
            {
                m.Key,
                m.Group,
                m.NameRu,
                m.NameEn,
                m.DescRu,
                m.DescEn,
            }).ToArray(),
            PassiveQuests = CampaignProgressionEngine.ListPassiveRewardQuests(),
            QuickPresets = BuildQuickDifficultyPresets(),
            IdolMapScaling = new
            {
                Enabled = idolScalingActive,
                idolScaling.Mode,
                idolScaling.BaseLifePct,
                idolScaling.PerUnitLifePct,
                idolScaling.BaseDamagePct,
                idolScaling.PerUnitDamagePct,
                idolScaling.Exponent,
            },
        };
    }

    static string FormatFallbackBossName(string key)
    {
        string s = key.StartsWith("mv:", StringComparison.OrdinalIgnoreCase) ? key[3..] : key;
        int slash = s.LastIndexOf('/');
        if (slash >= 0 && slash + 1 < s.Length) s = s[(slash + 1)..];
        return s.Replace('_', ' ').Trim();
    }

    static object[] BuildQuickDifficultyPresets() =>
    [
        new
        {
            Id = "comfort",
            NameRu = "Облегчённый режим",
            NameEn = "Comfort / Chill",
            DescRu = "У всех монстров 75% базового здоровья и урона",
            DescEn = "All monsters have 75% of their base life and damage",
            Config = new DifficultyCampaignConfig
            {
                Monsters = new MonsterDifficultyConfig
                {
                    Enabled = true,
                    GlobalHpMultiplier = 0.75,
                    GlobalDamageMultiplier = 0.75,
                    GlobalSpeedPct = 0,
                },
            },
        },
        new
        {
            Id = "hardcore15",
            NameRu = "Хардкор ×1,5",
            NameEn = "Hardcore ×1.5",
            DescRu = "×1.5 ХП и ×1.35 урона всем монстрам, +15% скорости, +1 доп. мод на редких, усиленные боссы",
            DescEn = "×1.5 HP & ×1.35 damage globally, +15% speed, +1 rare mod on maps, tougher bosses",
            Config = new DifficultyCampaignConfig
            {
                Monsters = new MonsterDifficultyConfig
                {
                    Enabled = true,
                    GlobalHpMultiplier = 1.5,
                    GlobalDamageMultiplier = 1.35,
                    GlobalSpeedPct = 15,
                    Profiles = new Dictionary<string, MonsterCategoryProfile>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["map_boss"] = new() { HpPct = 150, DamagePct = 120, AllEleResPct = 10 },
                        ["pinnacle_boss"] = new() { HpPct = 150, DamagePct = 125, AllEleResPct = 10 },
                        ["uber_boss"] = new() { HpPct = 150, DamagePct = 125, AllEleResPct = 10 },
                    },
                    Density = new MonsterDensityConfig
                    {
                        MapRareExtraMods = 1,
                        PackDensityMultiplier = 1.25,
                    },
                },
            },
        },
        new
        {
            Id = "gauntlet",
            NameRu = "Испытание (Gauntlet)",
            NameEn = "Gauntlet Challenge",
            DescRu = "Классический Gauntlet: ×1.4 ХП, ×1.3 урона, +20% скорости, +30% стихийного урона, +2 снаряда на картах, -20% резистов игрока",
            DescEn = "Classic Gauntlet: ×1.4 HP, ×1.3 damage, +20% speed, +30% extra elemental damage, +2 map projectiles, -20% player resists",
            Config = new DifficultyCampaignConfig
            {
                Monsters = new MonsterDifficultyConfig
                {
                    Enabled = true,
                    GlobalHpMultiplier = 1.4,
                    GlobalDamageMultiplier = 1.3,
                    GlobalSpeedPct = 20,
                    PhysAsExtraFirePct = 30,
                    PhysAsExtraColdPct = 30,
                    PhysAsExtraLightningPct = 30,
                    MapExtraProjectiles = 2,
                    PlayerPenalties = new PlayerPenaltyConfig
                    {
                        AllEleResPenaltyPct = 20,
                    },
                    ShowInMapOverlay = true,
                },
            },
        },
        new
        {
            Id = "atlas_tiers",
            NameRu = "Прогрессия тиров (T1–T17+)",
            NameEn = "Atlas Tier Progression (T1–T17+)",
            DescRu = "Плавный рост сложности по тирам карт: Жёлтые +15% ХП, Красные +25% ХП, T17+ и Уберы (84–100) +35% ХП",
            DescEn = "Smooth tier scaling across maps: Yellow +15% HP, Red +25% HP, T17+ & Ubers (84–100) +35% HP",
            Config = new DifficultyCampaignConfig
            {
                Monsters = new MonsterDifficultyConfig
                {
                    Enabled = true,
                    AreaLevelRules =
                    [
                        new AreaLevelDifficultyRule { Id = "white_maps", Label = "T1–T5", MinLevel = 68, MaxLevel = 72, HpPct = 100, DamagePct = 100 },
                        new AreaLevelDifficultyRule { Id = "yellow_maps", Label = "T6–T10", MinLevel = 73, MaxLevel = 77, HpPct = 115, DamagePct = 110 },
                        new AreaLevelDifficultyRule { Id = "red_maps", Label = "T11+", MinLevel = 78, MaxLevel = 100, HpPct = 125, DamagePct = 120 },
                        new AreaLevelDifficultyRule { Id = "endgame_t17", Label = "T17+ / 84–100", MinLevel = 84, MaxLevel = 100, HpPct = 135, DamagePct = 125 },
                    ],
                    ShowInMapOverlay = true,
                },
            },
        },
    ];

    internal static int CountActiveDifficultyRules(DifficultyCampaignConfig cfg)
    {
        int n = 0;
        var m = cfg.Monsters;
        if (m.Enabled)
        {
            if (Math.Abs(m.GlobalHpMultiplier - 1.0) > 1e-6) n++;
            if (m.LimitHp) n++;
            if (m.MaxDpsMultiplier > 0) n++;
            if (Math.Abs(m.GlobalDamageMultiplier - 1.0) > 1e-6) n++;
            if (m.GlobalSpeedPct != 0) n++;
            if (m.GlobalCritChancePct != 0 || m.GlobalCritMultiPct != 0) n++;
            if (m.PhysAsExtraFirePct != 0 || m.PhysAsExtraColdPct != 0 || m.PhysAsExtraLightningPct != 0 || m.PhysAsExtraChaosPct != 0) n++;
            if (m.MapExtraProjectiles != 0) n++;

            if (m.PlayerPenalties is { IsDefault: false } pp)
            {
                if (pp.AllEleResPenaltyPct != 0) n++;
                if (pp.ChaosResPenaltyPct != 0) n++;
                if (pp.DamageTakenPlusPct != 0) n++;
                if (pp.RecoveryRateMinusPct != 0) n++;
            }

            if (m.Profiles is not null)
                n += m.Profiles.Values.Count(p => p is not null && !p.IsDefault);

            if (m.Density is { IsDefault: false } d)
            {
                if (d.MapMagicExtraMods != 0) n++;
                if (d.MapRareExtraMods != 0) n++;
                if (d.MapPackSizePlusPct != 0) n++;
                if (d.MapExtraNormalPacks != 0 || d.MapExtraMagicPacks != 0 || d.MapExtraRarePacks != 0) n++;
                if (Math.Abs(d.PackDensityMultiplier - 1.0) > 1e-6) n++;
                if (Math.Abs(d.PackSizeMultiplier - 1.0) > 1e-6) n++;
                if (d.CampaignMagicPackChancePct is not null || d.CampaignRarePackChancePct is not null) n++;
                if (d.MapMagicPackChancePct is not null || d.MapRarePackChancePct is not null) n++;
            }

            if (m.AreaLevelRules is not null)
                n += m.AreaLevelRules.Count(r => r is not null && !r.IsDefault);

            if (m.BossOverrides is not null)
                n += m.BossOverrides.Values.Count(b => b is not null && !b.IsDefault);

            if (m.LeagueMechanics is not null)
                n += m.LeagueMechanics.Values.Count(l => l is not null && !l.IsDefault);
        }

        var c = cfg.Campaign;
        if (c.Enabled)
        {
            if (Math.Abs(c.ActsXpMultiplier - 1.0) > 1e-6) n++;
            if (Math.Abs(c.ActsLootQuantityMultiplier - 1.0) > 1e-6 || Math.Abs(c.ActsLootRarityMultiplier - 1.0) > 1e-6) n++;
            if (!string.Equals(c.KitavaPenaltyMode, "vanilla", StringComparison.OrdinalIgnoreCase)) n++;
            if (c.DeathPenaltyActsPct is not null || c.DeathPenaltyMapsPct is not null) n++;
            if (Math.Abs(c.CampaignChestDensityMultiplier - 1.0) > 1e-6 || c.DisableCampaignDoors || c.DisableDropLevelPenalty || c.CampaignCardChancePct is not null || Math.Abs(c.CampaignMapDropMultiplier - 1.0) > 1e-6) n++;
            if (c.AutoUnlockCampaignWaypoints) n++;
            if (c.QuestGemsAllClasses) n++;
            if (c.NewCharacterStartingLevel > 1 || c.NewCharacterBonusRefundPoints > 0) n++;
            if (c.BonusPassivesPerQuest > 0 || c.FlatBonusPassives > 0 || c.FlatBonusRefundPoints > 0) n++;
            if (c.FlatBonusAtlasPoints > 0 || c.AtlasObjectiveBonusPct > 0) n++;
        }

        if (cfg.Paragon.AnyActive)
            n++;

        return n;
    }

    string QuestStatus(DifficultyCampaignConfig cfg)
    {
        if (!cfg.Campaign.Enabled || !cfg.Campaign.QuestGemsAllClasses) return "disabled";
        string? status = _campaignEngine?.QuestGems.Status;
        return status is null or "disabled" ? "requested" : status;
    }

    object BuildPortalDifficultyPayload()
    {
        var snap = _state.Current;
        var cfg = snap.Difficulty;
        var questStatus = QuestStatus(cfg);
        var effective = cfg with { Campaign = cfg.Campaign with { QuestGemsAllClasses = questStatus == "active" } };
        int activeCount = CountActiveDifficultyRules(effective);

        var profilesOut = new List<object>();
        var levelRulesOut = new List<object>();
        var bossOverridesOut = new List<object>();
        var leagueOverridesOut = new List<object>();

        if (cfg.Monsters.Enabled)
        {
            foreach (var meta in MonsterCategoriesMeta)
            {
                var p = cfg.Monsters.ProfileFor(meta.Key);
                if (p.IsDefault) continue;
                profilesOut.Add(new
                {
                    meta.Key,
                    meta.NameRu,
                    meta.NameEn,
                    p.HpPct,
                    p.DamagePct,
                    p.AttackCastSpeedPct,
                    p.MoveSpeedPct,
                    p.AllEleResPct,
                    p.ChaosResPct,
                    p.CritChancePct,
                    p.CritMultiPct,
                });
            }

            if (cfg.Monsters.AreaLevelRules is { Count: > 0 })
            {
                foreach (var r in cfg.Monsters.AreaLevelRules)
                {
                    if (r is null || r.IsDefault) continue;
                    levelRulesOut.Add(new
                    {
                        r.Id,
                        r.Label,
                        r.MinLevel,
                        r.MaxLevel,
                        r.HpPct,
                        r.DamagePct,
                        r.SpeedPct,
                        r.AllEleResPct,
                        r.ChaosResPct,
                        r.CritChancePct,
                        r.CritMultiPct,
                    });
                }
            }

            if (cfg.Monsters.BossOverrides is { Count: > 0 })
            {
                var bossCat = DifficultyBossCatalog.Shared;
                foreach (var (key, b) in cfg.Monsters.BossOverrides.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase))
                {
                    if (b is null || b.IsDefault) continue;
                    var meta = bossCat.ByKey(key);
                    string fallback = FormatFallbackBossName(key);
                    bossOverridesOut.Add(new
                    {
                        Key = key,
                        NameRu = meta?.NameRu ?? fallback,
                        NameEn = meta?.NameEn ?? fallback,
                        Category = meta?.Category ?? "map",
                        IsUber = meta?.IsUber ?? false,
                        b.Mode,
                        b.HpPct,
                        b.DamagePct,
                        b.AttackCastSpeedPct,
                        b.MoveSpeedPct,
                        b.AllEleResPct,
                        b.ChaosResPct,
                        b.CritChancePct,
                        b.CritMultiPct,
                        b.PhysAsExtraFirePct,
                        b.PhysAsExtraColdPct,
                        b.PhysAsExtraLightningPct,
                        b.PhysAsExtraChaosPct,
                    });
                }
            }

            if (cfg.Monsters.LeagueMechanics is { Count: > 0 })
            {
                foreach (var meta in DifficultyLeagueDetector.Mechanics)
                {
                    if (!cfg.Monsters.LeagueMechanics.TryGetValue(meta.Key, out var lp) || lp is null || lp.IsDefault) continue;
                    leagueOverridesOut.Add(new
                    {
                        meta.Key,
                        meta.NameRu,
                        meta.NameEn,
                        lp.HpPct,
                        lp.DamagePct,
                        lp.SpeedPct,
                        lp.AllEleResPct,
                        lp.ChaosResPct,
                        lp.CritChancePct,
                        lp.CritMultiPct,
                    });
                }
            }
        }

        return new
        {
            HasChanges = effective.AnyActive,
            ActiveCount = activeCount,
            MonsterCount = CountActiveDifficultyRules(new() { Monsters = cfg.Monsters }),
            CampaignCount = CountActiveDifficultyRules(new() { Campaign = effective.Campaign, Paragon = cfg.Paragon }),
            QuestGemsStatus = questStatus,
            QuestGemsRequested = cfg.Campaign.QuestGemsAllClasses,
            QuestGemsActive = questStatus == "active",
            ProcessScope = ProcessSettingsScope.Labels(),
            FastCampaign = new { snap.FastCampaign.Enabled, snap.FastCampaign.Speed, snap.FastCampaign.Experience,
                OriginalActive = _campaignEngine?.OriginalFastCampaignActive == true },
            SkipCampaign = new { snap.SkipCampaign.Enabled, snap.SkipCampaign.TargetLevel, snap.SkipCampaign.RequireLeagueCompletion, snap.SkipCampaign.CompletionMinLevel, snap.SkipCampaign.PerCharacterRewards },
            Convenience = new
            {
                snap.EffectiveConvenience.SuppressShroudWalker,
                snap.EffectiveConvenience.AutoOpenCampaignDoors,
                snap.EffectiveConvenience.UnlockThirdRingSlot,
                snap.EffectiveConvenience.UniversalMapKillCounter,
                AllowKillCounterCommand = snap.EffectiveConvenience.UniversalMapKillCounter && snap.EffectiveConvenience.AllowKillCounterCommand,
                snap.EffectiveConvenience.AutoLevelGems,
                snap.EffectiveConvenience.FixAct4GrandArena,
                snap.EffectiveConvenience.FixAct4AscentPortal,
                snap.EffectiveConvenience.FixNaturalMapTierDrops,
            },
            Monsters = cfg.Monsters.AnyActive ? new
            {
                cfg.Monsters.Enabled,
                cfg.Monsters.GlobalHpMultiplier,
                cfg.Monsters.GlobalDamageMultiplier,
                cfg.Monsters.GlobalSpeedPct,
                cfg.Monsters.GlobalCritChancePct,
                cfg.Monsters.GlobalCritMultiPct,
                cfg.Monsters.PhysAsExtraFirePct,
                cfg.Monsters.PhysAsExtraColdPct,
                cfg.Monsters.PhysAsExtraLightningPct,
                cfg.Monsters.PhysAsExtraChaosPct,
                cfg.Monsters.MapExtraProjectiles,
                cfg.Monsters.ShowInMapOverlay,
                PlayerPenalties = !cfg.Monsters.PlayerPenalties.IsDefault ? cfg.Monsters.PlayerPenalties : null,
                Profiles = profilesOut,
                Density = !cfg.Monsters.Density.IsDefault ? cfg.Monsters.Density : null,
                AreaLevelRules = levelRulesOut,
                BossOverrides = bossOverridesOut,
                LeagueMechanics = leagueOverridesOut,
            } : null,
            Campaign = cfg.Campaign.AnyActive ? new
            {
                cfg.Campaign.Enabled,
                cfg.Campaign.ActsXpMultiplier,
                cfg.Campaign.ActsLootQuantityMultiplier,
                cfg.Campaign.ActsLootRarityMultiplier,
                cfg.Campaign.KitavaPenaltyMode,
                cfg.Campaign.KitavaCustomCompensationPct,
                cfg.Campaign.DeathPenaltyActsPct,
                cfg.Campaign.DeathPenaltyMapsPct,
                cfg.Campaign.CampaignChestDensityMultiplier,
                cfg.Campaign.DisableCampaignDoors,
                cfg.Campaign.DisableDropLevelPenalty,
                cfg.Campaign.CampaignCardChancePct,
                cfg.Campaign.CampaignMapDropMultiplier,
                cfg.Campaign.AutoUnlockCampaignWaypoints,
                QuestGemsAllClasses = questStatus == "active",
                cfg.Campaign.NewCharacterStartingLevel,
                cfg.Campaign.NewCharacterBonusRefundPoints,
                cfg.Campaign.BonusPassivesPerQuest,
                cfg.Campaign.FlatBonusPassives,
                cfg.Campaign.FlatBonusRefundPoints,
                cfg.Campaign.FlatBonusAtlasPoints,
                cfg.Campaign.AtlasObjectiveBonusPct,
            } : null,
            Paragon = cfg.Paragon.AnyActive ? new
            {
                cfg.Paragon.Enabled,
                cfg.Paragon.MaxLevel,
                cfg.Paragon.BaseXpFor101,
                cfg.Paragon.XpGrowthFactor,
                cfg.Paragon.PassivePointsPerLevel,
                cfg.Paragon.FlatLifePerLevel,
                cfg.Paragon.AllAttributesPerLevel,
                cfg.Paragon.IiqPctPerLevel,
            } : null,
        };
    }

    void AppendDifficultyPatchNotes(List<string> lines, BalanceSnapshot snap, bool ru)
    {
        var cfg = snap.Difficulty;
        if (snap.FastCampaign is { Enabled: true } fast && !_campaignEngine.OriginalFastCampaignActive)
            lines.Add(ru ? $"• Ускоренная кампания — опыт за убийство ×{fast.Experience}, скорость +{fast.Speed}%"
                         : $"• Fast Campaign — kill XP ×{fast.Experience}, movement speed +{fast.Speed}%");
        if (snap.SkipCampaign is { Enabled: true } skip)
            lines.Add(ru ? $"• Пропуск кампании — /skipcampaign, уровень {skip.TargetLevel}"
                         : $"• Skip Campaign — /skipcampaign, level {skip.TargetLevel}");
        if (snap.SkipCampaign is { Enabled: true, RequireLeagueCompletion: true } gate)
            lines.Add(ru ? $"• Допуск в лиге — живой герой уровня {gate.CompletionMinLevel}+, Karui Shores или карты"
                         : $"• League eligibility — living hero at level {gate.CompletionMinLevel}+, Karui Shores or maps");
        var qol = snap.EffectiveConvenience;
        if (qol.UnlockThirdRingSlot)
            lines.Add(ru ? "• Третий слот кольца включён. Вернуть кольцо можно командой /bs_unequip_ring3."
                         : "• Third ring slot enabled. Use /bs_unequip_ring3 to recover your ring.");
        if (qol.UniversalMapKillCounter)
            lines.Add((ru ? "• Счётчик убийств на картах" : "• Map kill counter")
                + (qol.AllowKillCounterCommand ? " · /killcounter on|off" : ""));
        if (qol.SuppressShroudWalker)
            lines.Add(ru ? "• Удобство: подавлен украденный Shroud Walker (Headhunter, /shroud_walker)"
                         : "• Convenience: stolen Shroud Walker suppressed (Headhunter, /shroud_walker)");
        if (qol.AutoOpenCampaignDoors)
            lines.Add(ru ? "• Удобство: автооткрытие обычных дверей кампании (~30 клеток, /auto_doors)"
                         : "• Convenience: auto-open ordinary campaign doors (~30 cells, /auto_doors)");
        if (qol.AutoLevelGems)
            lines.Add(ru ? "• Удобство: автоповышение готовых камней умений (заблокированные ПКМ по «+» пропускаются)"
                         : "• Convenience: auto-level ready skill gems (locked gems via right-click '+' are skipped)");
        if (qol.FixAct4GrandArena)
            lines.Add(ru ? "• Кампания (Акт 4): фикс софтлока The Grand Arena — двери арен и вход к Daresso кликабельны"
                         : "• Campaign (Act 4): The Grand Arena softlock fix — arena doors and Daresso entrance are clickable");
        if (qol.FixAct4AscentPortal)
            lines.Add(ru ? "• Кампания (Акт 4): фикс софтлока The Ascent — Oriath Portal в Акт 5 появляется сразу после рычага Resonator"
                         : "• Campaign (Act 4): The Ascent softlock fix — Oriath Portal to Act 5 appears immediately after pulling the Resonator lever");
        if (qol.FixNaturalMapTierDrops)
            lines.Add(ru ? "• Атлас: восстановлен базовый дроп карт тиром выше (+1 с магич./редк., +1/+2 с боссов) на T1–T15 при 0 нодов Атласа и 0 Voidstones"
                         : "• Atlas: restored natural higher-tier map drops (+1 from Magic/Rare, +1/+2 from Unique/Boss) on T1–T15 maps with 0 Atlas tier nodes and 0 Voidstones");
        if (!cfg.AnyActive) return;

        lines.Add("");
        lines.Add(ru ? "=== Сложность, Кампания и Paragon ===" : "=== Difficulty, Campaign & Paragon ===");

        var m = cfg.Monsters;
        if (m.AnyActive)
        {
            if (Math.Abs(m.GlobalHpMultiplier - 1.0) > 1e-6 || Math.Abs(m.GlobalDamageMultiplier - 1.0) > 1e-6 || m.GlobalSpeedPct != 0 || m.GlobalCritChancePct != 0 || m.GlobalCritMultiPct != 0)
            {
                var gParts = new List<string>();
                if (Math.Abs(m.GlobalHpMultiplier - 1.0) > 1e-6) gParts.Add($"{(ru ? "ХП" : "HP")} ×{m.GlobalHpMultiplier.ToString("0.##", CultureInfo.InvariantCulture)}");
                if (Math.Abs(m.GlobalDamageMultiplier - 1.0) > 1e-6) gParts.Add($"{(ru ? "Урон" : "Damage")} ×{m.GlobalDamageMultiplier.ToString("0.##", CultureInfo.InvariantCulture)}");
                if (m.GlobalSpeedPct != 0) gParts.Add($"{(ru ? "Скорость" : "Speed")} {(m.GlobalSpeedPct > 0 ? "+" : "")}{m.GlobalSpeedPct}%");
                if (m.GlobalCritChancePct != 0) gParts.Add($"{(ru ? "Шанс крита" : "Crit Chance")} +{m.GlobalCritChancePct}%");
                if (m.GlobalCritMultiPct != 0) gParts.Add($"{(ru ? "Множ. крита" : "Crit Multi")} +{m.GlobalCritMultiPct}%");
                lines.Add((ru ? "• Глобальная сложность: " : "• Global Difficulty: ") + string.Join(", ", gParts));
            }

            if (m.PhysAsExtraFirePct > 0 || m.PhysAsExtraColdPct > 0 || m.PhysAsExtraLightningPct > 0 || m.PhysAsExtraChaosPct > 0 || m.MapExtraProjectiles > 0)
            {
                var eParts = new List<string>();
                if (m.PhysAsExtraFirePct > 0) eParts.Add(ru ? $"+{m.PhysAsExtraFirePct}% Огонь" : $"+{m.PhysAsExtraFirePct}% Fire");
                if (m.PhysAsExtraColdPct > 0) eParts.Add(ru ? $"+{m.PhysAsExtraColdPct}% Холод" : $"+{m.PhysAsExtraColdPct}% Cold");
                if (m.PhysAsExtraLightningPct > 0) eParts.Add(ru ? $"+{m.PhysAsExtraLightningPct}% Молния" : $"+{m.PhysAsExtraLightningPct}% Lightning");
                if (m.PhysAsExtraChaosPct > 0) eParts.Add(ru ? $"+{m.PhysAsExtraChaosPct}% Хаос" : $"+{m.PhysAsExtraChaosPct}% Chaos");
                if (m.MapExtraProjectiles > 0) eParts.Add(ru ? $"+{m.MapExtraProjectiles} снар. (карты)" : $"+{m.MapExtraProjectiles} proj (maps)");
                lines.Add((ru ? "• Доп. свойства монстров: " : "• Extra Monster Modifiers: ") + string.Join(", ", eParts));
            }

            if (m.PlayerPenalties is { IsDefault: false } pp)
            {
                var pParts = new List<string>();
                if (pp.AllEleResPenaltyPct > 0) pParts.Add(ru ? $"-{pp.AllEleResPenaltyPct}% стих. рез." : $"-{pp.AllEleResPenaltyPct}% Ele Res");
                if (pp.ChaosResPenaltyPct > 0) pParts.Add(ru ? $"-{pp.ChaosResPenaltyPct}% хаос рез." : $"-{pp.ChaosResPenaltyPct}% Chaos Res");
                if (pp.DamageTakenPlusPct > 0) pParts.Add(ru ? $"+{pp.DamageTakenPlusPct}% получаемого урона" : $"+{pp.DamageTakenPlusPct}% Damage Taken");
                if (pp.RecoveryRateMinusPct > 0) pParts.Add(ru ? $"-{pp.RecoveryRateMinusPct}% восстановления" : $"-{pp.RecoveryRateMinusPct}% Recovery Rate");
                lines.Add((ru ? "• Усложнения игроков: " : "• Player Penalties: ") + string.Join(", ", pParts));
            }

            foreach (var meta in MonsterCategoriesMeta)
            {
                var p = m.ProfileFor(meta.Key);
                if (p.IsDefault) continue;
                var parts = new List<string>();
                if (Math.Abs(p.HpPct - 100.0) > 1e-6) parts.Add($"HP {p.HpPct:0.#}%");
                if (Math.Abs(p.DamagePct - 100.0) > 1e-6) parts.Add(ru ? $"Урон {p.DamagePct:0.#}%" : $"Dmg {p.DamagePct:0.#}%");
                if (p.AttackCastSpeedPct != 0) parts.Add($"Atk/Cast {(p.AttackCastSpeedPct > 0 ? "+" : "")}{p.AttackCastSpeedPct}%");
                if (p.MoveSpeedPct != 0) parts.Add($"MS {(p.MoveSpeedPct > 0 ? "+" : "")}{p.MoveSpeedPct}%");
                if (p.AllEleResPct != 0) parts.Add($"EleRes {(p.AllEleResPct > 0 ? "+" : "")}{p.AllEleResPct}%");
                if (p.ChaosResPct != 0) parts.Add($"ChaosRes {(p.ChaosResPct > 0 ? "+" : "")}{p.ChaosResPct}%");
                if (p.CritChancePct != 0) parts.Add($"Crit +{p.CritChancePct}%");
                if (p.CritMultiPct != 0) parts.Add($"CritMulti +{p.CritMultiPct}%");
                lines.Add($"• {(ru ? meta.NameRu : meta.NameEn)}: {string.Join(", ", parts)}");
            }
        }

        var c = cfg.Campaign;
        if (c.AnyActive)
        {
            var cParts = new List<string>();
            if (Math.Abs(c.ActsXpMultiplier - 1.0) > 1e-6) cParts.Add($"Acts XP ×{c.ActsXpMultiplier:0.##}");
            if (Math.Abs(c.ActsLootQuantityMultiplier - 1.0) > 1e-6) cParts.Add($"Acts IIQ ×{c.ActsLootQuantityMultiplier:0.##}");
            if (Math.Abs(c.ActsLootRarityMultiplier - 1.0) > 1e-6) cParts.Add($"Acts IIR ×{c.ActsLootRarityMultiplier:0.##}");
            if (!string.Equals(c.KitavaPenaltyMode, "vanilla", StringComparison.OrdinalIgnoreCase)) cParts.Add($"Kitava: {c.KitavaPenaltyMode}");
            if (c.DeathPenaltyActsPct is double da) cParts.Add($"Death XP (Acts): {da:0.#}%");
            if (c.DeathPenaltyMapsPct is double dm) cParts.Add($"Death XP (Maps): {dm:0.#}%");
            if (c.QuestGemsAllClasses) cParts.Add((ru ? "Квестовые камни всех классов · " : "Quest gems for all classes · ")
                + QuestGemsAllClassesEngine.Describe(QuestStatus(cfg), ru) + " · " + ProcessSettingsScope.Text(ru));
            if (c.AutoUnlockCampaignWaypoints) cParts.Add(ru ? "Все вейпоинты актов открыты" : "All campaign waypoints unlocked");
            if (c.BonusPassivesPerQuest > 0) cParts.Add(ru ? $"+{c.BonusPassivesPerQuest} пасс. за квест актов" : $"+{c.BonusPassivesPerQuest} passives/quest");
            if (c.FlatBonusPassives > 0) cParts.Add(ru ? $"+{c.FlatBonusPassives} плоских пассивок" : $"+{c.FlatBonusPassives} flat passives");
            if (c.FlatBonusAtlasPoints > 0) cParts.Add(ru ? $"+{c.FlatBonusAtlasPoints} очков Атласа" : $"+{c.FlatBonusAtlasPoints} Atlas points");
            if (c.AtlasObjectiveBonusPct > 0) cParts.Add(ru ? $"+{c.AtlasObjectiveBonusPct}% очков Атласа за цели" : $"+{c.AtlasObjectiveBonusPct}% Atlas objective points");
            if (cParts.Count > 0)
                lines.Add((ru ? "• Кампания и очки: " : "• Campaign & Points: ") + string.Join(", ", cParts));
        }

        var pg = cfg.Paragon;
        if (pg.AnyActive)
        {
            lines.Add(ru
                ? $"• Сверх-уровни Paragon: до {pg.MaxLevel} (+{pg.PassivePointsPerLevel} пасс./ур., команда /paragon)"
                : $"• Paragon Super-Levels: up to {pg.MaxLevel} (+{pg.PassivePointsPerLevel} passive/lvl, /paragon command)");
        }
    }
}
