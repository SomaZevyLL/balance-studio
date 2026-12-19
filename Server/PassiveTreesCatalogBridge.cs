using System.Text.Json;
using GameServer.Core;

namespace BalanceStudio;

internal sealed class PassiveTreesCatalogBridge
{
    internal sealed record Stat(string StatId, uint Key, int Value, string Text);
    internal sealed record SearchHit(string StatId, uint Key, string Text);
    internal sealed record Branch(int Key, string Id, string Name);
    internal sealed record Group(int GroupId, double X, double Y, int[] Orbits);
    internal sealed record Effect(uint Hash, int Row, string Id, int[] GroupIds, Stat[] VanillaStats);
    internal sealed record Node(int GraphId, string Id, string Name, string Kind, double X, double Y,
        int GroupId, int Orbit, int OrbitIndex, bool IsJustIcon, bool IsProxy, bool IsExpansion, bool IsAtlasWormhole,
        int? AscendancyKey, string? AscendancyName, int? DescendancyKey, string? DescendancyName,
        int? MasteryGroup, int? AtlasGroup, Stat[] VanillaStats);

    internal sealed class Graph
    {
        public required Dictionary<int, Node> ById { get; init; }
        public required Dictionary<uint, Effect> ByHash { get; init; }
        public required int[][] Edges { get; init; }
        public required byte[] Json { get; init; }
    }

    static readonly Lazy<PassiveTreesCatalogBridge> Instance = new(() => new());
    internal static PassiveTreesCatalogBridge Shared => Instance.Value;
    readonly Lazy<Graph> _character;
    readonly Lazy<Graph> _atlas;
    internal Graph Character => _character.Value;
    internal Graph Atlas => _atlas.Value;
    readonly Dictionary<string, uint> _keys;
    readonly string[] _ids;
    readonly StatDescriptionFormatter _formatter;
    readonly Lazy<Dictionary<string, string[]>> _templates;

    PassiveTreesCatalogBridge()
    {
        _ids = ClientTables.Table("Stats").Select(row => row.Text("Id")!).ToArray();
        _keys = _ids.Select((id, index) => (id, key: (uint)index + 1))
            .ToDictionary(s => s.id, s => s.key, StringComparer.Ordinal);
        var descriptions = StatDescriptions.Load();
        _formatter = new(descriptions);
        _templates = new(() => descriptions.All
            .SelectMany(d => d.Stats.SelectMany(id => d.Variants.Select(v => (id, v.Text))))
            .GroupBy(v => v.id, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(v => v.Text).Distinct().ToArray(), StringComparer.Ordinal));
        _character = new(() => Build(0, "normal", "character"));
        _atlas = new(() => Build(2, "atlas", "atlas"));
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

    Stat[] ReadStats(ClientRow row, int slots)
    {
        var indices = row.Ints("Stats");
        var result = new Stat[Math.Min(indices.Length, slots)];
        for (int i = 0; i < result.Length; i++)
        {
            string id = _ids[indices[i]];
            int value = row.Int($"Stat{i + 1}Value");
            result[i] = new(id, (uint)indices[i] + 1, value, _formatter.FormatSingleStat(id, value) ?? $"{id} {value}");
        }
        return result;
    }

    static readonly int[] OrbitRadii = [0, 82, 162, 335, 493, 662, 846];
    static readonly int[] Orbit16 = [0, 30, 45, 60, 90, 120, 135, 150, 180, 210, 225, 240, 270, 300, 315, 330];
    static readonly int[] Orbit40 = [0, 10, 20, 30, 40, 45, 50, 60, 70, 80, 90, 100, 110, 120, 130, 135, 140, 150, 160, 170,
        180, 190, 200, 210, 220, 225, 230, 240, 250, 260, 270, 280, 290, 300, 310, 315, 320, 330, 340, 350];

    static Dictionary<int, Branch> Branches(string table) => ClientTables.Table(table).ToDictionary(r => r.Index,
        r => new Branch(r.Index, r.Text("Id")!, table == "AtlasPassiveSkillTreeGroupType" ? r.Text("Id")! : r.Text("Name")!));

    Graph Build(int index, string graphName, string tree)
    {
        bool atlas = index == 2;
        var graph = ClientTables.Table("passive_graphs")[index];
        if (graph.Text("graph") != graphName) throw new InvalidDataException("Неверный граф / Unexpected graph");
        int[] orbits = graph.Ints("orbits");
        var asc = Branches("Ascendancy");
        var desc = Branches("Descendancy");
        var atlasGroups = Branches("AtlasPassiveSkillTreeGroupType");
        var skills = ClientTables.Table("PassiveSkills").ToDictionary(r => r.Int("PassiveSkillGraphId"));
        var members = ClientTables.Table("passive_graph_group_nodes").By("grp");
        var nodes = new Dictionary<int, Node>();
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
                if (!atlas && row.Bool("IsAnointmentOnly")) continue;
                double angle = Math.PI / 180 * (orbits[orbit] switch
                {
                    16 => Orbit16[slot], 40 => Orbit40[slot], _ => 360.0 * slot / orbits[orbit]
                });
                double x = gx + Math.Sin(angle) * OrbitRadii[orbit], y = gy - Math.Cos(angle) * OrbitRadii[orbit];
                if (!double.IsFinite(x) || !double.IsFinite(y)) throw new InvalidDataException("Ошибка координат / Invalid coordinates");
                int? a = row.IntOrNull("AscendancyKey"), d = row.IntOrNull("DescendancyKey");
                if (d is not > 0) d = null;
                int? mastery = row.IntOrNull("MasteryGroup");
                string kind = row.Bool("IsAscendancyStartingNode") ? "ascendancyStart"
                    : row.Ints("Characters").Length > 0 || atlas && id == AtlasPassives.StartGraphId ? "classStart"
                    : d.HasValue ? "descendancy" : a.HasValue ? "ascendancy"
                    : mastery.HasValue ? "mastery" : row.Bool("IsJewelSocket") ? "jewel"
                    : row.Bool("IsKeystone") ? "keystone" : row.Bool("IsNotable") ? "notable" : "normal";
                nodes.Add(id, new(id, row.Text("Id")!, row.Text("Name") ?? "", kind, x, y, group.Index, orbit, slot,
                    row.Bool("IsJustIcon"), row.Bool("IsProxyPassive"), row.Bool("IsExpansion"), row.Bool("IsAtlasWormhole"),
                    a, a.HasValue ? asc[a.Value].Name : null, d, d.HasValue ? desc[d.Value].Name : null,
                    mastery, row.IntOrNull("AtlasGroup"), ReadStats(row, 5)));
                occupied.Add(orbit);
            }
            if (occupied.Count > 0) groups.Add(new(group.Index, gx, gy, [.. occupied]));
        }

        var links = new SortedSet<(int, int)>();
        foreach (var row in ClientTables.Table("passive_graph_nodes").By("graph")[index])
        {
            int id = row.Int("id");
            if (!nodes.ContainsKey(id)) continue;
            foreach (int other in row.Ints("adjacent"))
                if (other != id && nodes.ContainsKey(other)) links.Add((Math.Min(id, other), Math.Max(id, other)));
        }
        int[][] edges = links.Select(pair => new[] { pair.Item1, pair.Item2 }).ToArray();
        var masteryGroups = nodes.Values.Select(n => n.MasteryGroup).OfType<int>().ToHashSet();
        var membership = ClientTables.Table("PassiveSkillMasteryGroups").Where(g => masteryGroups.Contains(g.Index))
            .SelectMany(g => g.Ints("MasteryEffects").Select(row => (row, group: g.Index))).ToLookup(p => p.row, p => p.group);
        var effects = ClientTables.Table("PassiveSkillMasteryEffects").Where(r => membership.Contains(r.Index))
            .Select(r => new Effect((ushort)r.Int("HASH16"), r.Index, r.Text("Id")!, membership[r.Index].Distinct().ToArray(), ReadStats(r, 3)))
            .ToDictionary(e => e.Hash);
        Branch[] Used(Dictionary<int, Branch> source, Func<Node, int?> key) =>
            nodes.Values.Select(key).OfType<int>().Distinct().Order().Select(k => source[k]).ToArray();

        var json = JsonSerializer.SerializeToUtf8Bytes(new
        {
            ok = true, tree, roots = graph.Ints("roots").Where(nodes.ContainsKey), orbits, orbitRadii = OrbitRadii,
            nodes = nodes.Values, edges, groups, ascendancies = Used(asc, n => n.AscendancyKey),
            descendancies = Used(desc, n => n.DescendancyKey), atlasGroups = Used(atlasGroups, n => n.AtlasGroup),
            masteryEffects = effects.Values,
            labels = new
            {
                normal = new { ru = "Обычный", en = "Normal" }, notable = new { ru = "Значимый", en = "Notable" },
                keystone = new { ru = "Ключевой", en = "Keystone" }, mastery = new { ru = "Мастерство", en = "Mastery" },
                jewel = new { ru = "Гнездо самоцвета", en = "Jewel socket" },
                classStart = new { ru = "Начало дерева", en = "Tree start" },
                ascendancyStart = new { ru = "Начало Восхождения", en = "Ascendancy start" },
                ascendancy = new { ru = "Восхождение", en = "Ascendancy" },
                descendancy = new { ru = "Второе Восхождение", en = "Descendancy" }
            }
        }, JsonSerializerOptions.Web);
        return new() { ById = nodes, ByHash = effects, Edges = edges, Json = json };
    }
}
