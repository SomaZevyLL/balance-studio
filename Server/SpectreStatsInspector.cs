using GameServer.Core;
using GameServer.Core.World;

namespace BalanceStudio;

public sealed record SpectreResistances(int? Fire, int? Cold, int? Lightning, int? Chaos);
public sealed record SpectreAbility(string Name, double? Dps, double? CriticalChance);

public sealed record SpectreDetail(string Variety, string Name, int Level, uint? Hp, double? Es,
    SpectreResistances Resistances, double? Dps, string[] Modifiers, SpectreAbility[] Abilities,
    int? BaseAccuracy = null, int? BaseEvasion = null)
{
    public bool Estimated => true;
}

// This is the entire public contract. Never serialize a SpectreDetail or a book entry here.
internal sealed record PublicSpectre(string Name, uint? Hp, double? Es, SpectreResistances Resistances, double? Dps)
{
    public bool Estimated => true;
}

internal static class SpectreStatsInspector
{
    internal static PublicSpectre[] Project(SpectreDetail[]? active, string snapshot, string buildSnapshot,
        bool publiclyVisible, bool includeShadowBanned)
    {
        if (!publiclyVisible || includeShadowBanned || snapshot != "live" || buildSnapshot != "live" || active is null)
            return [];
        return active.Select(s => new PublicSpectre(DisplayName(s.Name, s.Variety), s.Hp, s.Es, s.Resistances, s.Dps)).ToArray();
    }

    static string DisplayName(string? name, string variety)
    {
        string clean = name?.Trim() ?? "";
        return clean is "" or "0" || clean.Equals(variety, StringComparison.OrdinalIgnoreCase)
            || clean.StartsWith("Metadata", StringComparison.OrdinalIgnoreCase) || clean.Contains('/') || clean.Contains('\\')
            ? "" : clean;
    }

    // Run only in the character's area frame. HTTP requests are dispatched by SpectreLibraryService.
    internal static SpectreDetail[] Inspect(Player player, StatDescriptionFormatter? formatter = null)
    {
        var area = player.Area;
        if (player.Closed || player.LeavingArea || (area.Driven && !area.Owned) || !player.Summons.Restored)
            return [];

        var result = new List<SpectreDetail>();
        double now = Game.AreaTime(player);
        foreach (var (id, fighter) in player.Summons.Fighters)
        {
            var monster = fighter.Monster;
            if (fighter.Definition.Kind != "Spectre" || player.Summons.Definitions.GetValueOrDefault(id)?.Family != "Spectre"
                || monster.Dead || monster.Life == 0 || !ReferenceEquals(area.Monsters.GetValueOrDefault(id), monster)
                || monster.Variety is not { } variety)
                continue;

            string name = DisplayName(variety.Name, variety.Id);
            byte level = monster.Level;
            try
            {
                var catalog = Game.Monsters;
                var mods = Game.GolemModifiers(player, fighter, fighter.Player, now);
                var pools = Game.GolemPools.Calculate(catalog, variety, level, fighter, fighter.Player, mods.Effects);
                // The core substitutes 100 when base life is missing. Do not publish that placeholder.
                bool knownPools = !pools.Fatal && (fighter.BaseLifeOverride.HasValue || catalog.BaseLife(variety, level).HasValue);
                int? Resistance(DamageType type)
                {
                    if (!catalog.BaseResistance(variety, level, type).HasValue) return null;
                    var actual = Game.MonsterHitResistance(monster, type, default, now);
                    return Math.Min(actual.Value, actual.Maximum);
                }
                var res = new SpectreResistances(Resistance(DamageType.Fire), Resistance(DamageType.Cold),
                    Resistance(DamageType.Lightning), Resistance(DamageType.Chaos));
                SpectreAbility[] skills;
                try { skills = Abilities(player, fighter, variety, level, mods, now); }
                catch (Exception) { skills = []; } // Incomplete skill data does not invalidate pools and resistances.
                result.Add(new(variety.Id, name, level, knownPools ? pools.MaximumLife : null,
                    knownPools && double.IsFinite(pools.MaximumEnergyShield) ? pools.MaximumEnergyShield : null,
                    res, skills.Max(s => s.Dps), FormatModifiers(mods, formatter), skills,
                    catalog.BaseAccuracy(variety, level), catalog.BaseEvasion(variety, level)));
            }
            catch (Exception)
            {
                // A missing catalog row must not make the other active spectres disappear.
                result.Add(new(variety.Id, name, level, null, null, new(null, null, null, null), null, [], []));
            }
        }
        return result.ToArray();
    }

    static string[] FormatModifiers(MonsterModSet mods, StatDescriptionFormatter? formatter)
    {
        if (formatter is null) return [];
        var descriptions = new List<string>();
        foreach (var (key, value) in mods.Effects.Stats)
        {
            if (value == 0 || Program.Stats?.Name(key) is not { Length: > 0 } stat) continue;
            try
            {
                if (formatter.FormatSingleStat(stat, value) is { Length: > 0 } text)
                    descriptions.Add(text);
            }
            catch (FormatException) { } // Skip an unsupported description.
        }
        return descriptions.Distinct(StringComparer.Ordinal).ToArray();
    }

    static SpectreAbility[] Abilities(Player player, GolemState.Golem fighter, MonsterCatalog.Variety variety,
        byte level, MonsterModSet mods, double now)
    {
        var abilities = Game.GolemAbilities(player, variety, level, fighter, fighter.Player, at: now);
        var result = new List<SpectreAbility>(abilities.Count);
        foreach (var ability in abilities)
        {
            var attack = ability.Attack;
            int chance = Game.GolemCriticalChance(ability, mods);
            var effects = mods.Effects;
            double bonus = variety.Row is 10220 or 10221 or 10222 ? .5 : .3;
            bonus += effects[Stat.BaseCriticalStrikeMultiplierPlus] / 100d;
            if (Program.Stats?.Key("critical_strike_multiplier_+") is uint multiplier)
                bonus += effects[multiplier] / 100d;
            if (!attack.Secondary)
                bonus += attack.Spell
                    ? (effects[Stat.BaseSpellCriticalStrikeMultiplierPlus] + (double)effects[Stat.SpellCriticalStrikeMultiplierPlus]) / 100
                    : effects[Stat.AttackCriticalStrikeMultiplierPlus] / 100d;
            if (effects[Stat.CriticalStrikeMultiplierIs300] != 0) bonus = 2;
            if (Game.CriticalHitsDealNoExtraDamage(effects.Stats, ability.Stats)) bonus = 0;
            double? dps = EstimateDps(attack.Damage.AverageTotal, attack.Seconds, ability.Cooldown, chance, bonus);
            string? name = null;
            if (ability.Effect >= 0 && ClientTables.TableOrNull("GrantedEffects")?.Row(ability.Effect)?.IntOrNull("ActiveSkill") is int skill)
                name = ClientTables.TableOrNull("ActiveSkills")?.Row(skill)?.TextOrNull("DisplayedName");
            result.Add(new(string.IsNullOrWhiteSpace(name) || name == "0" ? ability.Id : name,
                dps, attack.Damage.IsZero ? null : chance / 100d));
        }
        return result.ToArray();
    }

    // Sustained single-hit estimate before target mitigation. Mutually exclusive attacks cannot be summed.
    // No inferred hits for DoT, support skills, extra projectiles or AI movement.
    internal static double? EstimateDps(double averageHit, double seconds, double cooldown,
        int criticalBasisPoints, double criticalBonus)
    {
        if (!(averageHit > 0) || !(seconds > 0) || !(cooldown >= 0) || criticalBasisPoints is < 0 or > 10_000)
            return null;
        double value = averageHit * (1 + criticalBasisPoints / 10_000d * criticalBonus) / Math.Max(seconds, cooldown);
        if (!double.IsFinite(value) || value <= 0) return null;
        return value < .01 ? value : Math.Round(value, 2);
    }
}
