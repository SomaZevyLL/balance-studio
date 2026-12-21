using System.Text.Json;
using GameServer.Core;

namespace BalanceStudio;

internal sealed class PassiveTreesCatalogBridge
{
    internal sealed record Stat(string StatId, uint Key, int Value, string Text)
    {
        public bool IsBooleanEnabler => BreachTreeConfig.Boolean(Key);
        public bool IsLockoutStat => BreachTreeConfig.Lockout(Value);
    }
    internal sealed record BreachBranch(int Index, string Id, string Name, int VanillaCap, int NodeCount);
    internal sealed record ScaffoldNode(int GraphId, string Id, string Name, string Kind, double X, double Y,
        int BreachBranch, Stat[] VanillaStats);
    internal sealed record SearchHit(string StatId, uint Key, string Text);
    internal sealed record Branch(int Key, string Id, string Name);
    internal sealed record Group(int GroupId, double X, double Y, int[] Orbits);
    internal sealed record Effect(uint Hash, int Row, string Id, int[] GroupIds, Stat[] VanillaStats);
    internal sealed record Node(int GraphId, string Id, string Name, string Kind, double X, double Y,
        int GroupId, int Orbit, int OrbitIndex, bool IsJustIcon, bool IsProxy, bool IsExpansion, bool IsAtlasWormhole,
        int? AscendancyKey, string? AscendancyName, int? DescendancyKey, string? DescendancyName,
        int? MasteryGroup, int? AtlasGroup, Stat[] VanillaStats, int? BreachBranch = null);

    internal sealed class Graph
    {
        public required Dictionary<int, Node> ById { get; init; }
        public required Dictionary<uint, Effect> ByHash { get; init; }
        public required int RawEdgeCount { get; init; }
        public required int[][] Gates { get; init; }
        public required int[][] Edges { get; init; }
        public BreachBranch[] Branches { get; init; } = [];
        public required byte[] Json { get; init; }
    }

    static readonly Lazy<PassiveTreesCatalogBridge> Instance = new(() => new());
    internal static PassiveTreesCatalogBridge Shared => Instance.Value;
    readonly Lazy<Graph> _character;
    readonly Lazy<Graph> _atlas;
    readonly Lazy<Graph> _breach;
    internal Graph Breach => _breach.Value;
    internal Graph For(string tree) => tree switch { "breach" => Breach, "atlas" => Atlas, _ => Character };
    internal string[] Enablers { get; }
    internal bool Protected(PassiveStatEntry s) => BreachTreeConfig.Boolean(_keys[s.StatId]) || BreachTreeConfig.Lockout(s.Value);
    internal Graph Character => _character.Value;
    internal Graph Atlas => _atlas.Value;
    readonly Dictionary<string, uint> _keys;
    readonly string[] _ids;
    readonly ILookup<string, StatDescriptions.Description> _descriptions;
    readonly Lazy<Dictionary<string, string[]>> _templates;

    PassiveTreesCatalogBridge()
    {
        _ids = ClientTables.Table("Stats").Select(row => row.Text("Id")!).ToArray();
        _keys = _ids.Select((id, index) => (id, key: (uint)index + 1))
            .ToDictionary(s => s.id, s => s.key, StringComparer.Ordinal);
        Enablers = _keys.Where(p => BreachTreeConfig.Boolean(p.Value)).Select(p => p.Key).ToArray();
        string[] sources = ["atlas_stat_descriptions", "passive_skill_stat_descriptions",
            "passive_skill_aura_stat_descriptions", "stat_descriptions"];
        var descriptions = StatDescriptions.Parse(sources.SelectMany(name => ClientTables.TableOrEmpty(name))
            .SelectMany(row => row.Text("block")!.Split('\n').Select(line => line.TrimEnd('\r'))));
        _descriptions = descriptions.All.OrderByDescending(d => d.Stats.Count)
            .SelectMany(d => d.Stats.Select(id => (id, d))).ToLookup(p => p.id, p => p.d, StringComparer.Ordinal);
        _templates = new(() => descriptions.All
            .SelectMany(d => d.Stats.SelectMany(id => d.Variants.Select(v => (id, v.Text))))
            .GroupBy(v => v.id, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(v => v.Text).Distinct().ToArray(), StringComparer.Ordinal));
        _character = new(() => Build(0, "normal", "character"));
        _atlas = new(() => Build(2, "atlas", "atlas"));
        _breach = new(() => Build(ClientTables.Table("passive_graphs").Single(r => r.Text("graph") == "brequel").Index,
            "brequel", "breach"));
    }

    internal bool ValidStat(PassiveStatEntry? stat) => stat?.StatId is { Length: > 0 } id && _keys.ContainsKey(id);

    internal (uint Key, int Value)[] Resolve(PassiveNodeOverride edit) =>
        edit.Zeroed ? [] : edit.Stats.Select(s => (_keys[s.StatId], s.Value)).ToArray();

    internal SearchHit[] SearchStats(string? query, int limit)
    {
        string q = query?.Trim() ?? "";
        var templates = _templates.Value;
        bool Match(string s) => s.Contains(q, StringComparison.OrdinalIgnoreCase);
        IEnumerable<SearchHit> Hits()
        {
            if (_keys.TryGetValue(q, out var exact))
                yield return new(q, exact, templates.GetValueOrDefault(q)?.FirstOrDefault() ?? q);
            foreach (var (id, key) in _keys)
            {
                if (q == id) continue;
                var variants = templates.GetValueOrDefault(id);
                if (Match(id)) yield return new(id, key, variants?.FirstOrDefault() ?? id);
                else if (variants?.FirstOrDefault(Match) is { } text) yield return new(id, key, text);
            }
        }
        return Hits().Take(Math.Clamp(limit, 1, 200)).ToArray();
    }

    static string Fallback(string id, int value)
    {
        string signed = value >= 0 ? "+" + value : value.ToString();
        string percent = $"{Math.Abs((long)value)}% {(value < 0 ? "reduced" : "increased")}";
        switch (id)
        {
            case "map_harvest_boss_encounter_chance_+%": return $"{percent} chance to encounter a Harvest Boss in Maps";
            case "map_+%_increased_scarab_drops": return $"{percent} Scarab drops in Maps";
            case "map_mod_effect_+%_for_non_unique_maps": return $"{percent} effect of modifiers on non-Unique Maps";
            case "map_item_drop_quantity_+%": return $"{percent} quantity of Items found in Maps";
            case "base_strength": return $"{signed} to Strength";
            case "base_dexterity": return $"{signed} to Dexterity";
            case "base_intelligence": return $"{signed} to Intelligence";
            case "base_dexterity_and_intelligence": return $"{signed} to Dexterity and Intelligence";
            case "base_strength_and_dexterity": return $"{signed} to Strength and Dexterity";
            case "base_strength_and_intelligence": return $"{signed} to Strength and Intelligence";
        }
        string label = id.Replace("+%", "").Replace("%", "").Replace("_", " ").Replace("  ", " ").Trim();
        if (label.Length == 0) return signed;
        if (id.EndsWith("_scarab_more_likely_%", StringComparison.Ordinal) && id.StartsWith("map_", StringComparison.Ordinal))
        {
            string type = id[4..^"_scarab_more_likely_%".Length].Replace('_', ' ');
            return $"Scarabs found in Maps are {Math.Abs((long)value)}% {(value < 0 ? "less" : "more")} likely to be {type} Scarabs";
        }
        return $"{char.ToUpperInvariant(label[0])}{label[1..]} · {(id.Contains("+%") ? signed : value.ToString())}{(id.Contains('%') ? "%" : "")}";
    }

    // Keep every slot and key intact for editing, including slots sharing one description.
    internal Stat[] FormatStats(IReadOnlyList<PassiveStatEntry> entries)
    {
        var result = new Stat[entries.Count];
        var slots = entries.Select((s, i) => (s.StatId, i)).ToLookup(p => p.StatId, p => p.i);
        for (int i = 0; i < entries.Count; i++)
        {
            if (result[i] != null) continue;
            var (id, value) = entries[i];
            foreach (var desc in _descriptions[id])
            {
                int[] indices = desc.Stats.Select(key => key == id ? i : slots[key].FirstOrDefault(j => result[j] == null, -1)).ToArray();
                // Missing flags in compound templates (e.g. always_freeze) have value zero.
                // Prefer a complete template over one requiring absent stats.
                if (indices.Contains(-1) && _descriptions[id].Any(d => d.Stats.All(slots.Contains))) continue;
                var values = new Dictionary<string, (int, int)>();
                foreach (int j in indices.Where(j => j >= 0)) values[entries[j].StatId] = (entries[j].Value, entries[j].Value);
                string? text = StatDescriptionFormatter.RenderDescription(desc, values, strict: true);
                if (string.IsNullOrWhiteSpace(text)) continue;
                foreach (int j in indices)
                {
                    if (j < 0) continue;
                    var entry = entries[j];
                    result[j] = new(entry.StatId, _keys[entry.StatId], entry.Value, text);
                }
                break;
            }
            result[i] ??= new(id, _keys[id], value, Fallback(id, value));
        }
        return result;
    }

    Stat[] ReadStats(ClientRow row, int slots) => FormatStats(row.Ints("Stats").Take(slots)
        .Select((index, i) => new PassiveStatEntry(_ids[index], row.Int($"Stat{i + 1}Value"))).ToArray());

    static bool Connectable(Node n) => !n.IsProxy && !n.IsJustIcon && !n.IsExpansion && n.MasteryGroup == null;

    static readonly int[] OrbitRadii = [0, 82, 162, 335, 493, 662, 846];
    static readonly int[] Orbit16 = [0, 30, 45, 60, 90, 120, 135, 150, 180, 210, 225, 240, 270, 300, 315, 330];
    static readonly int[] Orbit40 = [0, 10, 20, 30, 40, 45, 50, 60, 70, 80, 90, 100, 110, 120, 130, 135, 140, 150, 160, 170,
        180, 190, 200, 210, 220, 225, 230, 240, 250, 260, 270, 280, 290, 300, 310, 315, 320, 330, 340, 350];

    internal static string BranchName(string? name, string id)
    {
        if (!string.IsNullOrWhiteSpace(name)) return name.Trim();
        return System.Text.RegularExpressions.Regex.Replace(id.Replace('_', ' '), "(?<=[a-z])(?=[A-Z])", " ").Trim();
    }

    static Dictionary<int, Branch> Branches(string table) => ClientTables.Table(table).ToDictionary(r => r.Index, r =>
    {
        string id = r.Text("Id")!;
        return new Branch(r.Index, id, table == "AtlasPassiveSkillTreeGroupType" ? id : BranchName(r.Text("Name"), id));
    });

    Graph Build(int index, string graphName, string tree)
    {
        bool atlas = index == 2, breach = tree == "breach";
        var graph = ClientTables.Table("passive_graphs")[index];
        if (graph.Text("graph") != graphName) throw new InvalidDataException("Неверный граф / Unexpected graph");
        int[] orbits = graph.Ints("orbits");
        var asc = Branches("Ascendancy");
        var desc = Branches("Descendancy");
        var atlasGroups = Branches("AtlasPassiveSkillTreeGroupType");
        var classes = ClientTables.Table("Characters");
        var skills = ClientTables.Table("PassiveSkills").ToDictionary(r => r.Int("PassiveSkillGraphId"));
        var members = ClientTables.Table("passive_graph_group_nodes").By("grp");
        var nodes = new Dictionary<int, Node>();
        var scaffold = new Dictionary<int, ScaffoldNode>();
        var groups = new List<Group>();
        foreach (var group in ClientTables.Table("passive_graph_groups").By("graph")[index])
        {
            double gx = group.Real("x"), gy = group.Real("y");
            var occupied = new SortedSet<int>();
            foreach (var member in members[group.Index])
            {
                int id = member.Int("id"), orbit = member.Int("orbit"), slot = member.Int("orbitIndex");
                if (id is <= 0 or > ushort.MaxValue || orbit < 0 || orbit >= orbits.Length ||
                    orbit >= OrbitRadii.Length || slot < 0 || slot >= orbits[orbit]) continue;
                var row = skills[id];
                double angle = Math.PI / 180 * (orbits[orbit] switch
                {
                    16 => Orbit16[slot], 40 => Orbit40[slot], _ => 360.0 * slot / orbits[orbit]
                });
                double x = gx + Math.Sin(angle) * OrbitRadii[orbit], y = gy - Math.Cos(angle) * OrbitRadii[orbit];
                if (!double.IsFinite(x) || !double.IsFinite(y)) throw new InvalidDataException("Ошибка координат / Invalid coordinates");
                if (breach && (row.IntOrNull("BrequelSubTree") == null || row.Bool("IsBrequelStartingNode")
                    || row.Bool("IsBrequelWomb") || row.Bool("IsMultipleChoiceOption")))
                {
                    if (row.IntOrNull("BrequelSubTree") is int sub)
                    {
                        bool isStart = row.Bool("IsBrequelStartingNode");
                        bool isWomb = row.Bool("IsBrequelWomb");
                        string skind = isStart ? "breachStart" : isWomb ? "breachWomb" : "breachOption";
                        scaffold[id] = new(id, row.Text("Id")!, row.Text("Name") ?? "", skind, x, y, sub,
                            isStart || isWomb ? [] : ReadStats(row, 5));
                    }
                    continue;
                }
                if (!atlas && !breach && row.Bool("IsAnointmentOnly")) continue;
                int? a = row.IntOrNull("AscendancyKey"), d = row.IntOrNull("DescendancyKey");
                if (d is not > 0) d = null;
                int? mastery = row.IntOrNull("MasteryGroup");
                string kind = row.Bool("IsAscendancyStartingNode") ? "ascendancyStart"
                    : row.Ints("Characters").Length > 0 || atlas && id == AtlasPassives.StartGraphId ? "classStart"
                    : mastery.HasValue ? "mastery" : row.Bool("IsJewelSocket") ? "jewel"
                    : row.Bool("IsKeystone") ? "keystone" : row.Bool("IsNotable") ? "notable" : "normal";
                string name = row.Ints("Characters") is [int classId, ..] ? classes[classId].Text("Name")! :
                    kind == "classStart" && atlas ? "Atlas" : row.Text("Name") ?? "";
                nodes.Add(id, new(id, row.Text("Id")!, name, kind, x, y, group.Index, orbit, slot,
                    row.Bool("IsJustIcon"), row.Bool("IsProxyPassive"), row.Bool("IsExpansion"), row.Bool("IsAtlasWormhole"),
                    a, a.HasValue ? asc[a.Value].Name : null, d, d.HasValue ? desc[d.Value].Name : null,
                    mastery, row.IntOrNull("AtlasGroup"), ReadStats(row, 5), breach ? row.Int("BrequelSubTree") : null));
                occupied.Add(orbit);
            }
            if (occupied.Count > 0) groups.Add(new(group.Index, gx, gy, [.. occupied]));
        }

        // Atlas group metadata belongs to the decorative center of each cluster.
        if (atlas)
            foreach (var cluster in nodes.Values.GroupBy(n => n.GroupId))
                if (cluster.FirstOrDefault(n => n.AtlasGroup.HasValue)?.AtlasGroup is int key)
                    foreach (var n in cluster.Where(n => !n.AtlasGroup.HasValue))
                        nodes[n.GraphId] = n with { AtlasGroup = key };

        var links = new SortedSet<(int, int)>();
        var scaffoldLinks = new SortedSet<(int, int)>();
        foreach (var row in ClientTables.Table("passive_graph_nodes").By("graph")[index])
        {
            int id = row.Int("id");
            bool inMain = nodes.ContainsKey(id), inScaffold = scaffold.ContainsKey(id);
            if (!inMain && !inScaffold) continue;
            foreach (int other in row.Ints("adjacent"))
            {
                if (other == id) continue;
                bool otherMain = nodes.ContainsKey(other), otherScaffold = scaffold.ContainsKey(other);
                if (inMain && otherMain) links.Add((Math.Min(id, other), Math.Max(id, other)));
                else if (breach && (inMain || inScaffold) && (otherMain || otherScaffold))
                    scaffoldLinks.Add((Math.Min(id, other), Math.Max(id, other)));
            }
        }
        // client.db swaps BrequelSubTree on start nodes 42956 (Misc womb) and 47967 (Uniques womb).
        // Align each root node with the branch of its directly connected womb socket.
        if (breach)
            foreach (var (from, to) in scaffoldLinks)
                if (scaffold.TryGetValue(from, out var sa) && scaffold.TryGetValue(to, out var sb))
                {
                    if (sa.Kind == "breachStart" && sb.Kind == "breachWomb")
                        scaffold[from] = sa with { BreachBranch = sb.BreachBranch };
                    else if (sb.Kind == "breachStart" && sa.Kind == "breachWomb")
                        scaffold[to] = sb with { BreachBranch = sa.BreachBranch };
                }
        var edges = new List<int[]>();
        var gates = new List<int[]>();
        foreach (var (from, to) in links)
        {
            var a = nodes[from];
            var b = nodes[to];
            if (!Connectable(a) || !Connectable(b) || a.AscendancyKey != b.AscendancyKey ||
                a.DescendancyKey != b.DescendancyKey) continue;
            (a.IsAtlasWormhole && b.IsAtlasWormhole ? gates : edges).Add([from, to]);
        }
        var breachScaffoldEdges = scaffoldLinks.Select(p => new[] { p.Item1, p.Item2 }).ToArray();
        var masteryGroups = nodes.Values.Select(n => n.MasteryGroup).OfType<int>().ToHashSet();
        var membership = ClientTables.Table("PassiveSkillMasteryGroups").Where(g => masteryGroups.Contains(g.Index))
            .SelectMany(g => g.Ints("MasteryEffects").Select(row => (row, group: g.Index))).ToLookup(p => p.row, p => p.group);
        var effects = ClientTables.Table("PassiveSkillMasteryEffects").Where(r => membership.Contains(r.Index))
            .Select(r => new Effect((ushort)r.Int("HASH16"), r.Index, r.Text("Id")!, membership[r.Index].Distinct().ToArray(), ReadStats(r, 3)))
            .ToDictionary(e => e.Hash);
        Branch[] Used(Dictionary<int, Branch> source, Func<Node, int?> key) =>
            nodes.Values.Select(key).OfType<int>().Distinct().Order().Select(k => source[k]).ToArray();

        BreachBranch[] breachBranches = breach ? ClientTables.Table("BrequelPassiveSubTrees").OrderBy(r => r.Index)
            .Select(r => new BreachBranch(r.Index, r.Text("Id")!, ClientTables.Table("BrequelFruitRewardTypes")[r.Index].Text("Name")!,
                BreachTreeConfig.VanillaCaps[r.Index], nodes.Values.Count(n => n.BreachBranch == r.Index))).ToArray() : [];
        var json = JsonSerializer.SerializeToUtf8Bytes(new
        {
            ok = true, tree, breachBranches, roots = graph.Ints("roots").Where(nodes.ContainsKey), orbits, orbitRadii = OrbitRadii,
            nodes = nodes.Values, edges, gates, groups, ascendancies = Used(asc, n => n.AscendancyKey),
            breachScaffoldNodes = breach ? scaffold.Values.ToArray() : [],
            breachScaffoldEdges = breach ? breachScaffoldEdges : [],
            descendancies = Used(desc, n => n.DescendancyKey), atlasGroups = Used(atlasGroups, n => n.AtlasGroup),
            masteryEffects = effects.Values,
            labels = new
            {
                normal = new { ru = "Обычный", en = "Normal" }, notable = new { ru = "Значимый", en = "Notable" },
                keystone = new { ru = "Ключевой", en = "Keystone" }, mastery = new { ru = "Мастерство", en = "Mastery" },
                jewel = new { ru = "Гнездо самоцвета", en = "Jewel socket" },
                classStart = new { ru = "Начало дерева", en = "Tree start" },
                ascendancyStart = new { ru = "Начало Восхождения", en = "Ascendancy start" },
                breachStart = new { ru = "Корень ветки", en = "Branch root" },
                breachWomb = new { ru = "Сокет ветки (Womb)", en = "Branch womb socket" },
                breachOption = new { ru = "Вариант выбора", en = "Choice option" },
                ascendancy = new { ru = "Восхождение", en = "Ascendancy" },
                descendancy = new { ru = "Второе Восхождение", en = "Descendancy" }
            }
        }, JsonSerializerOptions.Web);
        return new() { Branches = breachBranches, ById = nodes, ByHash = effects, RawEdgeCount = links.Count, Gates = [.. gates], Edges = [.. edges], Json = json };
    }
}
