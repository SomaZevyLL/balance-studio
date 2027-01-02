using GameServer.Core.Projectiles;
using NodeStats = System.Collections.Generic.IReadOnlyList<(uint Key, int Value)>;

namespace BalanceStudio;

internal sealed partial class PolishCombat
{
    static int ScaleMs(int ms, double factor, int minimum) =>
        (int)Math.Clamp(Math.Round(ms * factor), minimum, int.MaxValue);

    // SkillCatalog itself enforces a 1 ms minimum on effects with a native cooldown.
    static int TriggerMs(PolishConfig cfg, string id, int ms)
    {
        double factor = id switch
        {
            "SupportCastOnCritTriggered" or "SupportCastOnCritTriggeredPlus" => cfg.CastOnCriticalStrike,
            "SupportCastOnMeleeKillTriggered" => cfg.CastOnMeleeKill,
            "SupportCastWhenDamageTaken" => cfg.CastWhenDamageTaken,
            "SupportCastWhenStunned" => cfg.CastWhenStunned,
            "SupportCastOnWardBreak" => cfg.CastOnWardBreak,
            "SupportSpellslinger" => cfg.Spellslinger,
            "SupportMarkOnHit" => cfg.MarkOnHit,
            "SupportManaforgedArrows" => cfg.ManaforgedArrows,
            "SupportIntuitiveLink" => cfg.IntuitiveLink,
            "SupportAutoexertion" => cfg.Autoexertion,
            "ChannelledSnipeSupport" => cfg.Snipe,
            "SupportCastOnLifeSpent" or "SupportCastOnManaSpent" or "SupportCastWhileChannelingBladeFlurryOrChargedDash"
                or "SupportTriggerBowSkillOnBowAttack" or "SupportTriggerElementalSpellOnBlock" or "SupportTriggerFireSpellOnHit"
                or "SupportTriggerSpellFromHelmet" or "SupportTriggerSpellOnAttack" or "SupportTriggerSpellOnBowAttack"
                or "SupportTriggerSpellOnBowAttackFreezeHit" or "SupportTriggerSpellOnKill" or "SupportTriggerSpellOnSkillUse"
                or "SupportTriggerSpellOnUnarmedMeleeCriticalHit" or "SupportUniqueBowMinionSpellsCastOnKill"
                or "SupportUniqueCastCurseOnCurse" or "SupportUniqueCosprisMaliceColdSpellsCastOnMeleeCriticalStrike"
                or "SupportUniqueMjolnerLightningSpellsCastOnHit" or "SupportUniqueTriggerWarcryFromEnduranceChargeLost"
                or "SupportUniqueVirulenceSpellsCastOnBlock" or "UniqueWeaponTrigger" => cfg.ItemTriggers,
            _ => 1,
        };
        return factor == 1 || ms <= 0 ? ms : ScaleMs(ms, factor, 0);
    }

    // The player's final retaliation stat is a rate, not a duration. Bound the reciprocal at zero.
    internal static int RecoveryPct(double multiplier) =>
        multiplier <= .0001 ? 1_000_000 : (int)Math.Round(100 / multiplier - 100);

    static ProjectileProfile ResolveProjectile(PolishConfig cfg, ProjectileProfile current)
    {
        if (cfg.FireballReturnExplosion && current.EndArea?.Stage == "fireball-explosion")
            current = current with { EndAreaOnReturnTurnaround = true };
        return cfg.Shotgunning ? SeparateHits(current, 0) : current;
    }

    static ProjectileProfile SeparateHits(ProjectileProfile profile, int depth)
    {
        const ProjectileHitScope perMissile = ProjectileHitScope.Projectile;
        static ProjectileAreaRecipe? Area(ProjectileAreaRecipe? a) =>
            a is { Scope: ProjectileHitScope.Emission } ? a with { Scope = perMissile } : a;

        var emission = profile.EndEmission;
        if (emission is not null && depth < 4)
            emission = emission with { Child = SeparateHits(emission.Child, depth + 1) };
        return profile with
        {
            HitRule = profile.HitRule with { Scope = perMissile },
            ReturnHitRule = profile.ReturnHitRule is { } back ? back with { Scope = perMissile } : null,
            LaunchArea = Area(profile.LaunchArea), ContactArea = Area(profile.ContactArea), EndArea = Area(profile.EndArea),
            EndEmission = emission,
        };
    }

    static void RestoreSentinel(string effect, int _, Dictionary<uint, int> stats)
    {
        if (effect != "SummonSentinelOfRadiance" || GemBalanceHooks.ReadingBaseStats) return;
        const uint radius = Stat.RadiantSentinelMinionBurningEffectRadius;
        const uint burn = Stat.RadiantSentinelMinionFirePctOfLifeToDealNearbyPerMinute;
        if (!stats.TryGetValue(radius, out int r) || r == 40) stats[radius] = 45;
        if (!stats.TryGetValue(burn, out int b) || b == 1200) stats[burn] = 1800;
    }

    // Match the 3.29 source stat before applying a delta. Do not replace alternate HardMode vectors
    // or drop unrelated stats the server has added to the node.
    static NodeStats? RestoreNode(PolishConfig cfg, string id, NodeStats original)
    {
        switch (id)
        {
            case "AscendancyElementalist9" when cfg.GolemBuffEffect && original.Contains((Stat.BaseNumberOfGolemsAllowed, 2)):
                return Append(Stat.GolemBuffEffectPlusPct, 100);
            case "AscendancyTrickster4" when cfg.Trickster && original.Contains((Stat.TricksterDamagePlusPctFinalPerDifferentMastery, 2)):
                return original.Select(s => s.Key == Stat.TricksterDamagePlusPctFinalPerDifferentMastery ? (s.Key, 3) : s).ToArray();
            case "AscendancyTrickster8" when cfg.Trickster && original.Contains((Stat.EvasionRatingPlusPer1HelmetEnergyShield, 4)):
                return original.Select(s => s.Key switch
                {
                    Stat.EvasionRatingPlusPer1HelmetEnergyShield => (s.Key, 5),
                    Stat.MaximumEnergyShieldPlusPerXBodyArmourEvasionRating when s.Value == 8 => (s.Key, 6),
                    _ => s,
                }).ToArray();
            case "AscendancySpecialEldritch6" when cfg.Trickster && original.Contains((Stat.EnergyShieldLeechFromAnyDamagePermyriad, 200)):
                return Append(Stat.AttackAndCastSpeedPlusPctWhileLeechingEnergyShield, 20);
            case "AscendancyTrickster12" when cfg.Trickster && original.Contains((Stat.ActionSpeedIsAtLeast90Pct, 1)):
                return Append(Stat.ActionSpeedPlusPctMinimumValueFromRakiatasLeadership, 8);
            default: return null;
        }

        NodeStats? Append(uint key, int value) => original.Any(s => s.Key == key) ? null : [.. original, (key, value)];
    }
}
