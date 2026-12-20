using System.Globalization;
using System.Net;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    sealed record CategoryMeta(string Key, string NameRu, string NameEn, string DescRu, string DescEn);

    static readonly CategoryMeta[] MonsterCategoriesMeta =
    [
        new("normal", "Обычные", "Normal", "Белые монстры в актах, на картах и в эндгейме", "White monsters across acts, maps, and endgame"),
        new("magic", "Магические", "Magic", "Синие группы монстров с модификаторами", "Blue magic monster packs"),
        new("rare", "Редкие", "Rare", "Жёлтые монстры с несколькими аффиксами", "Yellow rare monsters with multiple affixes"),
        new("map_boss", "Боссы карт", "Map Bosses", "Уникальные боссы карт и сюжетных актов", "Unique map bosses and campaign act/quest bosses"),
        new("pinnacle_boss", "Вершинные боссы", "Pinnacle Bosses", "Создатель, Древний, Сирус, Мейвен, Пожиратель и Экзарх", "Shaper, Elder, Sirus, Maven, Eater, Exarch, etc."),
        new("uber_boss", "Убер-боссы", "Uber Bosses", "Усиленные версии вершинных боссов (ур. 85+)", "Uber Pinnacle encounters (area level 85+)"),
        new("league_boss", "Лиговые боссы", "League Bosses", "Боссы Разлома, Легиона, Спуска, Ультиматума и других лиг", "Unique league bosses (Breach, Legion, Delve, Ultimatum, Sanctum, etc.)"),
    ];

    async Task<bool> TryHandleDifficultyApiAsync(HttpListenerContext ctx, string method, string path)
    {
        if (method == "GET" && path == "/api/difficulty/state")
        {
            await WriteJsonAsync(ctx, 200, BuildDifficultyStatePayload()).ConfigureAwait(false);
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
            if (scope != "campaign") _monsterDifficultyEngine.SyncAll();
            if (scope != "difficulty") _campaignEngine.SyncAll();
            await _campaignEngine.RefreshOnlinePlayersAsync(progression: scope != "difficulty").ConfigureAwait(false);
            await WriteJsonAsync(ctx, 200, new { Ok = true, State = BuildDifficultyStatePayload() }).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    object BuildDifficultyStatePayload()
    {
        var cfg = _state.Current.Difficulty;
        return new
        {
            Config = cfg,
            ActiveCount = CountActiveDifficultyRules(cfg),
            MonsterCount = CountActiveDifficultyRules(new() { Monsters = cfg.Monsters }),
            CampaignCount = CountActiveDifficultyRules(new() { Campaign = cfg.Campaign, Paragon = cfg.Paragon }),
            ScopedSave = true,
            Categories = MonsterCategoriesMeta,
            PassiveQuests = CampaignProgressionEngine.ListPassiveRewardQuests(),
            QuickPresets = BuildQuickDifficultyPresets(),
        };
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
            NameRu = "Испытание приватной лиги",
            NameEn = "Gauntlet / Private League",
            DescRu = "Классический Gauntlet: +40% ХП, +30% урона, +20% скорости, +30% стихийного урона, +2 снаряда на картах, -20% резистов игрока",
            DescEn = "Classic Gauntlet: +40% HP, +30% damage, +20% speed, +30% extra elemental damage, +2 map projectiles, -20% player resists",
            Config = new DifficultyCampaignConfig
            {
                Monsters = new MonsterDifficultyConfig
                {
                    Enabled = true,
                    GlobalHpMultiplier = 1.0,
                    GlobalDamageMultiplier = 1.0,
                    GlobalSpeedPct = 0,
                    PrivateLeague = new PrivateLeagueConfig
                    {
                        Enabled = true,
                        MonsterHpPlusPct = 40,
                        MonsterDamagePlusPct = 30,
                        MonsterSpeedPlusPct = 20,
                        PhysAsExtraFirePct = 30,
                        PhysAsExtraColdPct = 30,
                        PhysAsExtraLightningPct = 30,
                        MapExtraProjectiles = 2,
                        PlayerAllEleResPenaltyPct = 20,
                        ShowInMapOverlay = true,
                    },
                },
            },
        },
    ];

    static int CountActiveDifficultyRules(DifficultyCampaignConfig cfg)
    {
        int n = 0;
        var m = cfg.Monsters;
        if (m.Enabled)
        {
            if (Math.Abs(m.GlobalHpMultiplier - 1.0) > 1e-6) n++;
            if (Math.Abs(m.GlobalDamageMultiplier - 1.0) > 1e-6) n++;
            if (m.GlobalSpeedPct != 0) n++;
            if (m.Profiles is not null)
                n += m.Profiles.Values.Count(p => p is not null && !p.IsDefault);
            if (!m.Density.IsDefault)
            {
                if (m.Density.MapMagicExtraMods != 0) n++;
                if (m.Density.MapRareExtraMods != 0) n++;
                if (m.Density.MapPackSizePlusPct != 0) n++;
                if (m.Density.MapExtraNormalPacks != 0 || m.Density.MapExtraMagicPacks != 0 || m.Density.MapExtraRarePacks != 0) n++;
                if (Math.Abs(m.Density.PackDensityMultiplier - 1.0) > 1e-6) n++;
                if (Math.Abs(m.Density.PackSizeMultiplier - 1.0) > 1e-6) n++;
                if (m.Density.CampaignMagicPackChancePct is not null || m.Density.CampaignRarePackChancePct is not null) n++;
                if (m.Density.MapMagicPackChancePct is not null || m.Density.MapRarePackChancePct is not null) n++;
            }
            if (m.PrivateLeague.AnyActive)
            {
                var pl = m.PrivateLeague;
                if (pl.MonsterHpPlusPct != 0) n++;
                if (pl.MonsterDamagePlusPct != 0) n++;
                if (pl.MonsterSpeedPlusPct != 0) n++;
                if (pl.PhysAsExtraFirePct != 0 || pl.PhysAsExtraColdPct != 0 || pl.PhysAsExtraLightningPct != 0 || pl.PhysAsExtraChaosPct != 0) n++;
                if (pl.MonsterCritChancePct != 0 || pl.MonsterCritMultiPct != 0) n++;
                if (pl.MapExtraProjectiles != 0) n++;
                if (pl.PlayerAllEleResPenaltyPct != 0) n++;
                if (pl.PlayerChaosResPenaltyPct != 0) n++;
                if (pl.PlayerDamageTakenPlusPct != 0) n++;
                if (pl.PlayerRecoveryRateMinusPct != 0) n++;
            }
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
            if (c.NewCharacterStartingLevel > 1 || c.NewCharacterBonusRefundPoints > 0) n++;
            if (c.BonusPassivesPerQuest > 0 || c.FlatBonusPassives > 0 || c.FlatBonusRefundPoints > 0) n++;
            if (c.FlatBonusAtlasPoints > 0 || c.AtlasObjectiveBonusPct > 0) n++;
        }

        if (cfg.Paragon.AnyActive)
            n++;

        return n;
    }

    object BuildPortalDifficultyPayload()
    {
        var snap = _state.Current;
        var cfg = snap.Difficulty;
        int activeCount = CountActiveDifficultyRules(cfg);

        var profilesOut = new List<object>();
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
        }

        return new
        {
            HasChanges = cfg.AnyActive,
            ActiveCount = activeCount,
            MonsterCount = CountActiveDifficultyRules(new() { Monsters = cfg.Monsters }),
            CampaignCount = CountActiveDifficultyRules(new() { Campaign = cfg.Campaign, Paragon = cfg.Paragon }),
            FastCampaign = new { snap.FastCampaign.Enabled, snap.FastCampaign.Speed, snap.FastCampaign.Experience,
                OriginalActive = _campaignEngine?.OriginalFastCampaignActive == true },
            SkipCampaign = new { snap.SkipCampaign.Enabled, snap.SkipCampaign.TargetLevel },
            Convenience = new
            {
                snap.EffectiveConvenience.SuppressShroudWalker,
                snap.EffectiveConvenience.AutoOpenCampaignDoors,
                snap.EffectiveConvenience.AutoLevelGems,
            },
            Monsters = cfg.Monsters.AnyActive ? new
            {
                cfg.Monsters.Enabled,
                cfg.Monsters.GlobalHpMultiplier,
                cfg.Monsters.GlobalDamageMultiplier,
                cfg.Monsters.GlobalSpeedPct,
                Profiles = profilesOut,
                Density = !cfg.Monsters.Density.IsDefault ? cfg.Monsters.Density : null,
                PrivateLeague = cfg.Monsters.PrivateLeague.AnyActive ? cfg.Monsters.PrivateLeague : null,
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
        var qol = snap.EffectiveConvenience;
        if (qol.SuppressShroudWalker)
            lines.Add(ru ? "• Удобство: подавлен украденный Shroud Walker (Headhunter, /shroud_walker)"
                         : "• Convenience: stolen Shroud Walker suppressed (Headhunter, /shroud_walker)");
        if (qol.AutoOpenCampaignDoors)
            lines.Add(ru ? "• Удобство: автооткрытие обычных дверей кампании (~30 клеток, /auto_doors)"
                         : "• Convenience: auto-open ordinary campaign doors (~30 cells, /auto_doors)");
        if (qol.AutoLevelGems)
            lines.Add(ru ? "• Удобство: автоповышение готовых камней умений (заблокированные ПКМ по «+» пропускаются)"
                         : "• Convenience: auto-level ready skill gems (locked gems via right-click '+' are skipped)");
        if (!cfg.AnyActive) return;

        lines.Add("");
        lines.Add(ru ? "=== Сложность, Приватная лига, Кампания и Paragon ===" : "=== Difficulty, Private League, Campaign & Paragon ===");

        var m = cfg.Monsters;
        if (m.AnyActive)
        {
            if (Math.Abs(m.GlobalHpMultiplier - 1.0) > 1e-6 || Math.Abs(m.GlobalDamageMultiplier - 1.0) > 1e-6 || m.GlobalSpeedPct != 0)
            {
                lines.Add(ru
                    ? $"• Глобальная сложность: ХП ×{m.GlobalHpMultiplier.ToString("0.##", CultureInfo.InvariantCulture)}, Урон ×{m.GlobalDamageMultiplier.ToString("0.##", CultureInfo.InvariantCulture)}, Скорость {(m.GlobalSpeedPct >= 0 ? "+" : "")}{m.GlobalSpeedPct}%"
                    : $"• Global Difficulty: HP ×{m.GlobalHpMultiplier.ToString("0.##", CultureInfo.InvariantCulture)}, Damage ×{m.GlobalDamageMultiplier.ToString("0.##", CultureInfo.InvariantCulture)}, Speed {(m.GlobalSpeedPct >= 0 ? "+" : "")}{m.GlobalSpeedPct}%");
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

            if (m.PrivateLeague.AnyActive)
            {
                var pl = m.PrivateLeague;
                var plParts = new List<string>();
                if (pl.MonsterHpPlusPct > 0) plParts.Add($"+{pl.MonsterHpPlusPct}% HP");
                if (pl.MonsterDamagePlusPct > 0) plParts.Add($"+{pl.MonsterDamagePlusPct}% Dmg");
                if (pl.MonsterSpeedPlusPct > 0) plParts.Add($"+{pl.MonsterSpeedPlusPct}% Speed");
                if (pl.PhysAsExtraFirePct > 0) plParts.Add($"+{pl.PhysAsExtraFirePct}% Fire");
                if (pl.PhysAsExtraColdPct > 0) plParts.Add($"+{pl.PhysAsExtraColdPct}% Cold");
                if (pl.PhysAsExtraLightningPct > 0) plParts.Add($"+{pl.PhysAsExtraLightningPct}% Light");
                if (pl.PhysAsExtraChaosPct > 0) plParts.Add($"+{pl.PhysAsExtraChaosPct}% Chaos");
                if (pl.MapExtraProjectiles > 0) plParts.Add($"+{pl.MapExtraProjectiles} Proj (Maps)");
                if (pl.PlayerAllEleResPenaltyPct > 0) plParts.Add($"Player -{pl.PlayerAllEleResPenaltyPct}% EleRes");
                if (pl.PlayerChaosResPenaltyPct > 0) plParts.Add($"Player -{pl.PlayerChaosResPenaltyPct}% ChaosRes");
                if (pl.PlayerDamageTakenPlusPct > 0) plParts.Add($"Player +{pl.PlayerDamageTakenPlusPct}% DmgTaken");
                if (pl.PlayerRecoveryRateMinusPct > 0) plParts.Add($"Player -{pl.PlayerRecoveryRateMinusPct}% Recovery");
                lines.Add((ru ? "• Приватная лига: " : "• Private League: ") + string.Join(", ", plParts));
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
