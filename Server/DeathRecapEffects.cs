using GameServer.Core;

namespace BalanceStudio;

public sealed partial class DeathRecapService
{
    // ClientTables is already loaded by Gateway. Build the indexes once, off the hit path.
    static readonly Lazy<EffectIndex> EffectsIndex = new(static () => new EffectIndex());

    sealed class EffectIndex
    {
        readonly Dictionary<int, DeathEffect?> _rows = [];
        readonly Dictionary<string, DeathEffect?> _legacy = new(StringComparer.OrdinalIgnoreCase);

        public EffectIndex()
        {
            if (ClientTables.TableOrNull("BuffDefinitions") is not { } table) return;
            foreach (var row in table)
            {
                string id = row.TextOrNull("Id") ?? "";
                if (id.Length == 0) continue;
                string name = row.TextOrNull("Name")?.Trim() ?? "";
                if (name is "" or "0") name = FormatBuffId(id);
                var group = Classify(id.ToLowerInvariant(), row.IntOrNull("BuffCategory"),
                    row.BoolOrNull("IsRecovery") == true, row.BoolOrNull("IsSkillBuff") == true);
                DeathEffect? effect = row.BoolOrNull("Invisible") == true ? null : new(id, name, group);
                _rows[row.Index] = effect;
                _legacy[id] = _legacy[FormatBuffId(id)] = effect;
            }
            foreach (var e in _rows.Values)
                if (e is not null) _legacy.TryAdd(e.Name, e);
        }

        public DeathEffect? Row(int index)
        {
            if (_rows.TryGetValue(index, out var effect)) return effect;
            if (index is < 0 or > ushort.MaxValue) return null;
            var overlay = BuffRows.Of((ushort)index);
            return overlay is null ? new($"buff_{index}", $"Buff #{index}", "other")
                : overlay.Invisible ? null : Legacy(overlay.Id);
        }

        public DeathEffect? Legacy(string label)
        {
            if (_legacy.TryGetValue(label, out var e)) return e;
            string id = label.Trim().ToLowerInvariant().Replace(": ", "_").Replace(' ', '_');
            string key = id.Split("_(", 2)[0];
            return new(id, label.Contains('_') ? FormatBuffId(label) : label, Classify(key, null, false, false));
        }

        static string Classify(string id, int? category, bool recovery, bool skill)
        {
            if (category == 7 || id.Contains("shrine", StringComparison.Ordinal)) return "aura";
            // sand_armour ("Stone") is Flesh and Stone's Sand Stance defensive buff, never a golem.
            if (id is "sand_armour" or "stone") return "defence";
            if (id is "flame" or "ice" or "lightning" or "chaos" or "carrion") return "golem";
            if (category is 5 or 14 || id.StartsWith("curse_", StringComparison.Ordinal)) return "curse";
            if (category == 2 || id is "ignite" or "chill" or "freeze" or "shock" or "bleeding" or "poison"
                or "cleansing_fire_snake_debuff" or "cleansing_fire_snake_secondary_debuff"
                or "searing_rune" or "cauterised_flesh" or "fire_exposure" or "cold_exposure" or "lightning_exposure"
                or "reduced_fire_resistance_from_skill" or "reduced_cold_resistance_from_skill"
                or "reduced_lightning_resistance_from_skill") return "debuff";
            if (category == 4 || id.StartsWith("flask_", StringComparison.Ordinal)
                || id.EndsWith("_flask", StringComparison.Ordinal) || recovery && id.Contains("flask")) return "flask";
            if (id.Contains("golem") || id is "ice_elemental_buff" or "fire_elemental_buff"
                or "lightning_elemental_buff" or "chaos_elemental_buff"
                || id.StartsWith("minion_", StringComparison.Ordinal)) return "golem";
            if (id.Contains("aegis") || id.Contains("molten_shell") || id.Contains("steelskin")
                || id.Contains("arcane_cloak") || id.Contains("immortal_call") || id.Contains("guard_skill")
                || id is "mortal_call" or "quick_guard" or "bone_armour" or "fortify" or "fortification" or "new_arctic_armour" or "proximity_shield_buff")
                return "defence";
            if (category is 3 or 6 || id is "intensity" or "inspiration_charge" or "spell_boost_charge"
                or "righteous_charge" or "power_charge" or "endurance_charge" or "frenzy_charge") return "charge";
            if (category is 1 or 12 or 13 or 15 or 16 || skill || id.StartsWith("player_aura_", StringComparison.Ordinal)
                || id.StartsWith("herald_", StringComparison.Ordinal) || id is "mana_infused_staff") return "aura";
            return "other";
        }
    }

    internal static DeathEffect? LegacyEffect(string label) => EffectsIndex.Value.Legacy(label);
    internal static DeathEffect? RowEffect(int row) => EffectsIndex.Value.Row(row);

    static DeathEffect RefreshGroup(DeathEffect effect)
    {
        var current = LegacyEffect(effect.Id);
        return current is null || current.Group == "other" || current.Group == effect.Group
            ? effect : effect with { Group = current.Group };
    }

    static bool Negative(DeathEffect e) => e.Group is "debuff" or "curse";
    static string[] NegativeNames(IEnumerable<DeathEffect> effects) =>
        [.. effects.Where(Negative).Select(e => e.Name)];

    internal static (List<DeathEffect> Effects, HashSet<string> Ids) ResolveEffects(
        IEnumerable<int> rows, bool ignite = false, int chill = 0, bool freeze = false,
        int shock = 0, bool bleeding = false, int poisonStacks = 0)
    {
        var priority = new List<DeathEffect>();
        var positive = new List<DeathEffect>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(DeathEffect? e)
        {
            if (e is null || !ids.Add(e.Id)) return;
            (Negative(e) ? priority : positive).Add(e);
        }
        if (ignite) Add(new("ignited", "Ignite", "debuff"));
        if (chill > 0) Add(new("chilled", $"Chill ({chill}%)", "debuff"));
        if (freeze) Add(new("frozen", "Freeze", "debuff"));
        if (shock > 0) Add(new("shocked", $"Shock ({shock}%)", "debuff"));
        if (bleeding) Add(new("bleeding", "Bleeding", "debuff"));
        if (poisonStacks > 0) Add(new("poison", poisonStacks > 1 ? $"Poison ({poisonStacks}x)" : "Poison", "debuff"));
        foreach (int row in rows) Add(RowEffect(row));
        priority.AddRange(positive.Take(Math.Max(0, PlayerDamageRing.MaxCapturedBuffs - priority.Count)));
        return (priority, ids);
    }

    static IReadOnlyList<DeathEffect> KillerEffects(GameArea? area, SpawnedMonster? monster)
    {
        if (area is null || monster is null) return [];
        var rows = new HashSet<ushort>();
        area.Buffs.CopyActiveRows(monster.ObjectId, rows);
        return ResolveEffects(rows.Select(static r => (int)r)).Effects;
    }

    static MapDevice.Run? CurrentMap(Player player)
    {
        if (player.Instance?.Map is not { } run || run.Area.Hash16 != player.Layout.Hash) return null;
        return run;
    }

    static IReadOnlyList<string> ResolveMapMods(Player player)
    {
        if (CurrentMap(player) is not { } run) return [];
        IReadOnlyDictionary<uint, int>? values;
        try { values = Game.MapModsOf(player)?.Stats; }
        catch (TypeInitializationException) { values = player.Instance?.KeptAreaStats; }
        if (values is not { Count: > 0 }) values = run.Mods.Stats;
        // KeptAreaStats also contains Atlas progression and loot counters. Use the map's
        // own keys with the current scaled values, plus zone-wide combat modifiers.
        var stats = ClientTables.TableOrNull("Stats");
        var result = new List<string>();
        static bool IsInternalMapStat(string id) =>
            id.Contains("hidden_monster_", StringComparison.OrdinalIgnoreCase)
            || id.Equals("map_monstrous_treasure_no_monsters", StringComparison.OrdinalIgnoreCase)
            || id.Equals("monstrous_treasure_no_monsters", StringComparison.OrdinalIgnoreCase)
            || id.Equals("player_lose_no_experience_on_death", StringComparison.OrdinalIgnoreCase)
            || id.Equals("map_player_lose_no_experience_on_death", StringComparison.OrdinalIgnoreCase)
            || id.StartsWith("map_extra_content_weighting", StringComparison.OrdinalIgnoreCase)
            || id.Equals("extra_content_weighting", StringComparison.OrdinalIgnoreCase);

        static string CleanMapModLine(string line) =>
            line.Replace("Projecitles", "Projectiles", StringComparison.OrdinalIgnoreCase)
                .Replace("Primordial Alter ", "Primordial Altar ", StringComparison.OrdinalIgnoreCase)
                .Replace("Player Has Level X ", "Players are cursed with ", StringComparison.OrdinalIgnoreCase);

        foreach (var (key, value) in values)
        {
            if (value == 0 || key == 0) continue;
            string? id = stats?.Row((int)key - 1)?.TextOrNull("Id");
            if (string.IsNullOrWhiteSpace(id) || IsInternalMapStat(id)) continue;
            if (key != Stat.MapAdditionalPlayerMaximumResistancesPct
                && !run.Mods.Stats.ContainsKey(key) && !id.StartsWith("map_monsters_", StringComparison.Ordinal)
                && !id.StartsWith("map_player", StringComparison.Ordinal)) continue;
            string label = id.StartsWith("map_", StringComparison.Ordinal) ? id[4..] : id;
            bool percent = label.Contains('%');
            label = label.Replace("+%", "").Replace("%", "");
            string line = CleanMapModLine($"{FormatIdentifier(label)} {value:+0;-0;0}{(percent ? "%" : "")}");
            if (key == Stat.MapAdditionalPlayerMaximumResistancesPct) result.Insert(0, line);
            else result.Add(line);
        }
        return result;
    }

    internal static IReadOnlyList<string>? CleanRecordedMapMods(IReadOnlyList<string>? mods)
    {
        if (mods is null) return null;
        var outList = new List<string>(mods.Count);
        for (int i = 0; i < mods.Count; i++)
        {
            string m = mods[i];
            if (string.IsNullOrWhiteSpace(m)) continue;
            if (m.StartsWith("Hidden Monster ", StringComparison.OrdinalIgnoreCase)
                || m.StartsWith("Monstrous Treasure No Monsters", StringComparison.OrdinalIgnoreCase)
                || m.StartsWith("Player Lose No Experience On Death", StringComparison.OrdinalIgnoreCase)
                || m.StartsWith("Extra Content Weighting", StringComparison.OrdinalIgnoreCase))
                continue;
            outList.Add(m
                .Replace("Projecitles", "Projectiles", StringComparison.OrdinalIgnoreCase)
                .Replace("Primordial Alter ", "Primordial Altar ", StringComparison.OrdinalIgnoreCase)
                .Replace("Player Has Level X ", "Players are cursed with ", StringComparison.OrdinalIgnoreCase));
        }
        return outList;
    }
}
