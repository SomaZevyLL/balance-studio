using System.Text.RegularExpressions;

namespace BalanceStudio;

internal sealed class CoreStatusService(string root, IEnumerable<string> uniqueNames, Func<long>? clock = null)
{
    internal record Note(string Status, string Excerpt, string Source, int Line, string Section);
    internal record Card(string Category, string Name, string Status, Note[] Notes, int Total);
    internal record Report(string Term, string Verdict, Note[] Warnings, string? Warning);
    internal record Entry(string Text, string Key, Note Note, bool Confirmed);
    internal record Snapshot(DateTime? UpdatedUtc, int Files, Card[] Cards,
        Dictionary<string, List<Entry>> Index)
    {
        public object Overview => new
        {
            UpdatedUtc, Files, Cards,
            Categories = Cards.GroupBy(c => c.Category).Select(g => new
            {
                Category = g.Key, Works = g.Count(c => c.Status == "works"),
                Partial = g.Count(c => c.Status == "partial"), Missing = g.Count(c => c.Status == "missing")
            })
        };
    }

    readonly HashSet<string> uniques = uniqueNames.Select(Key).ToHashSet();
    readonly object gate = new();
    (string Path, DateTime Time, long Length)[] stamps = [];
    Snapshot? cached;

    IEnumerable<string> Paths()
    {
        foreach (var part in new[] { "status", "roadmap" })
        {
            var dir = Path.Combine(root, part);
            if (Directory.Exists(dir))
                foreach (var file in Directory.GetFiles(dir, "*.md").Order(StringComparer.Ordinal))
                    yield return file;
        }
        var loot = Path.Combine(root, "docs", "game", "loot-parity-checklist.md");
        if (File.Exists(loot)) yield return loot;
    }

    long nextScan;
    public Snapshot Read()
    {
        lock (gate)
        {
            try
            {
                long now = clock?.Invoke() ?? Environment.TickCount64;
                if (cached != null && now < nextScan) return cached;
                var current = Paths().Select(path => new FileInfo(path))
                    .Select(f => (Path: f.FullName, Time: f.LastWriteTimeUtc, f.Length)).ToArray();
                nextScan = now + 6000;
                if (cached != null && stamps.SequenceEqual(current)) return cached;
                var index = new Dictionary<string, List<Entry>>();
                var groups = new Dictionary<(string Category, string Name), List<Note>>();
                foreach (var file in current)
                {
                    var source = Path.GetRelativePath(root, file.Path).Replace('\\', '/');
                    foreach (var entry in Parse(source, File.ReadLines(file.Path)))
                    {
                        foreach (var word in entry.Key.Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct())
                        {
                            if (!index.TryGetValue(word, out var list)) index[word] = list = [];
                            list.Add(entry);
                        }
                        foreach (var key in Topics(entry).Distinct())
                        {
                            if (!groups.TryGetValue(key, out var notes)) groups[key] = notes = [];
                            notes.Add(entry.Note);
                        }
                    }
                }
                var cards = groups.Select(g => new Card(g.Key.Category, g.Key.Name, Combine(g.Value),
                    g.Value.OrderBy(n => Rank(n.Status)).Take(8).ToArray(), g.Value.Count))
                    .OrderBy(c => c.Category).ThenBy(c => int.TryParse(c.Name, out var act) ? act : 0)
                    .ThenBy(c => c.Name).ToArray();
                stamps = current;
                return cached = new(current.Max(f => (DateTime?)f.Time), current.Length, cards, index);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                nextScan = 0;
                // Retry on the next request if a checkout was replacing files.
                return cached ?? new(null, 0, [], new());
            }
        }
    }

    static int Rank(string status) => status == "missing" ? 0 : status == "partial" ? 1 : 2;
    static string Combine(IEnumerable<Note> notes) =>
        notes.Select(n => n.Status).Distinct().Take(2).ToArray() is [var only] ? only : "partial";
    static string Key(string text) => Regex.Replace(text.ToLowerInvariant().Replace('’', '\''), @"[^\p{L}\p{N}']+", " ").Trim();
    static string Excerpt(string text, int position = 0)
    {
        int start = Math.Max(0, position - 100), end = Math.Min(text.Length, start + 380);
        return (start > 0 ? "…" : "") + text[start..end] + (end < text.Length ? "…" : "");
    }

    static IEnumerable<Entry> Parse(string source, IEnumerable<string> lines)
    {
        bool roadmap = source.StartsWith("roadmap/"), loot = source.StartsWith("docs/");
        string section = "", status = "", paragraph = "";
        int line = 0, start = 0;
        Entry Make(string text, string state, int number)
        {
            // Index visible text only. A Markdown link target is not evidence for a skill.
            text = Regex.Replace(text, @"\[([^\]]+)\]\([^)]+\)", "$1")
                .Replace("**", "").Replace("\u0060", "");
            return new(text, " " + Key(text) + " ", new(state, Excerpt(text), source, number, section),
                !roadmap && !loot && state != "missing");
        }
        foreach (var raw in lines.Append(""))
        {
            line++;
            var text = raw.Trim();
            if (paragraph.Length > 0)
            {
                if (text.Length > 0 && char.IsWhiteSpace(raw[0]) && !text.StartsWith("- ") && !text.StartsWith("* "))
                {
                    paragraph += " " + text;
                    continue;
                }
                yield return Make(paragraph, status, start);
                paragraph = "";
            }
            if (text.StartsWith("#"))
            {
                section = text.TrimStart('#', ' ');
                if (roadmap && text.StartsWith("### ") && status != "")
                    yield return Make(section, status, line);
                if (text.StartsWith("## "))
                    status = section.ToLowerInvariant() switch
                    {
                        var s when s.StartsWith("works") || s == "what is already done" => "works",
                        var s when s.StartsWith("partly") => "partial",
                        var s when s.StartsWith("not working") || s == "what is not done" => "missing",
                        _ => roadmap ? "partial" : ""
                    };
                continue;
            }
            if (loot && text.StartsWith('|'))
            {
                var cells = Regex.Split(text.Trim('|'), @"(?<!\\)\|")
                    .Select(cell => cell.Trim().Replace(@"\|", "|")).ToArray();
                if (cells.Length == 4 && int.TryParse(cells[2], out _))
                {
                    var availability = cells[3].StartsWith("not built") ? "missing"
                        : cells[3].StartsWith("built") ? "works" : "partial";
                    yield return Make($"{cells[0]} — loot: {cells[3]}. {cells[1]}", availability, line);
                    continue;
                }
                if (cells.Length < 9 || cells[6] == "Status" || cells[0].StartsWith('-')) continue;
                var state = cells[6] switch { "covered" => "works", "missing" => "missing", _ => "partial" };
                yield return Make($"{cells[0]} — loot: {cells[6]}. {cells[2]}. {cells[3]}. {cells[8]}", state, line);
            }
            else if (status != "" && (text.StartsWith("- ") || text.StartsWith("* ")))
            {
                start = line;
                paragraph = text[2..].Replace("**", "");
            }
            else if (roadmap && status != "" && text.Length > 0 && !text.StartsWith('`'))
                yield return Make(text, status, line);
        }
    }

    static readonly string[] Bosses = ["Shaper", "Elder", "Uber Elder", "Maven", "Exarch", "Eater", "Black Star",
        "Infinite Hunger", "Sirus", "Atziri", "Cortex", "Catarina"];
    static readonly string[] Leagues = ["Legion", "Blight", "Ritual", "Expedition", "Breach", "Abyss", "Delirium",
        "Ultimatum", "Harvest", "Delve", "Heist", "Incursion", "Sanctum", "Bestiary", "Betrayal", "Settlers",
        "Affliction", "Deepwater", "Essence", "Harbinger", "Beyond", "Torment", "Anarchy", "Mercenary"];
    // Section-wide summaries mix different features. Keep independently documented
    // mechanics and loot sources filterable without inferring the status of an entire league.
    static readonly (string Category, string Prefix, string Name)[] Features =
    [
        ("combat", "Passive Skill Tree", "passiveTree"),
        ("combat", "Passive masteries", "masteries"),
        ("combat", "Ordinary ascendancy selection", "ascendancy"),
        ("combat", "Projectile spawn height", "projectileHeight"),
        ("items", "Cluster jewels", "clusters"),
        ("items", "Timeless jewel items", "timeless"),
        ("items", "Radius unique jewels", "radius"),
        ("items", "Most uniques and special mods", "uniqueMechanics"),
        ("atlas", "Atlas passives", "atlasPassives"),
        ("atlas", "Map device portal labels", "portalLabels"),
        ("labyrinth", "Labyrinth boot enchants", "labEnchants"),
        ("labyrinth", "Surviving Cruel Labyrinth essences", "labEssences")
    ];

    static IEnumerable<(string, string)> Topics(Entry entry)
    {
        var n = entry.Note;
        string file = Path.GetFileNameWithoutExtension(n.Source);
        var lead = entry.Key[..Math.Min(entry.Key.Length, 165)] + " ";
        if (n.Source.StartsWith("status/"))
        {
            foreach (var feature in Features)
                if (entry.Text.StartsWith(feature.Prefix, StringComparison.OrdinalIgnoreCase))
                    yield return (feature.Category, feature.Name);
        }
        if (n.Source.StartsWith("docs/") && entry.Text.IndexOf(" — loot:", StringComparison.Ordinal) is > 0 and < 60)
        {
            var area = entry.Text.Split(" — loot:", 2)[0];
            var groupName = n.Section switch
            {
                "League content" => "leagues",
                "Maps and Atlas" => "atlas",
                _ => "items"
            };
            if (n.Section is "League content" or "Maps and Atlas" or "Core pipeline" or "Chests and containers"
                && n.Status != "partial")
                yield return (groupName, "loot:" + area);
        }
        if (file == "quests" || lead.StartsWith(" act ") || lead.StartsWith(" acts "))
        {
            foreach (Match m in Regex.Matches(lead, @"\b(?:act ?|a)(10|[1-9])(?:q\d+|\b)"))
                yield return ("campaign", m.Groups[1].Value);
            var group = Regex.Match(entry.Text, @"\bActs (\d+)([–-]\d+|(?:,? (?:and )?\d+)+)", RegexOptions.IgnoreCase);
            if (group.Success)
            {
                var acts = Regex.Matches(group.Value, @"\d+").Select(x => int.TryParse(x.Value, out var a) ? a : 0).ToArray();
                for (int i = 1; i <= 10; i++)
                    if (acts.Contains(i) || (group.Value.IndexOfAny(['–','-']) >= 0 && i >= acts[0] && i <= acts[^1]))
                        yield return ("campaign", i.ToString());
            }
        }
        if (lead.Contains(" labyrinth") || lead.Contains(" izaro ") || n.Section == "The Labyrinth") yield return ("labyrinth", "Labyrinth");
        if (lead.Contains(" atlas ") || n.Section.StartsWith("Maps and") || lead.StartsWith(" map device ")) yield return ("atlas", "Atlas");
        foreach (var boss in Bosses)
            if (lead.Contains(" " + boss.ToLowerInvariant() + " ")) yield return ("bosses", boss);
        foreach (var league in Leagues)
            if (lead.Contains(" " + league.ToLowerInvariant() + " ")) yield return ("leagues", league);
        if (file is "skills-and-combat" or "progression" or "gems" or "monsters") yield return ("combat", file);
        if (file is "items-and-crafting" or "unique-jewels" || n.Section == "Core pipeline") yield return ("items", file);
    }

    public Report Check(Snapshot snapshot, string term)
    {
        var key = Key(term);
        if (key.Length == 0) return new(term, "unknown", [], null);
        bool unique = uniques.Contains(key);
        var words = key.Split(' ');
        var phrase = " " + key + " ";
        var possessive = " " + key + "'s ";
        var candidates = snapshot.Index.GetValueOrDefault(words[0]) ?? [];
        // Single-word names can occur only in the possessive form.
        var extra = words.Length == 1 ? snapshot.Index.GetValueOrDefault(key + "'s") : null;
        var matches = candidates.Union(extra ?? [])
            .Where(e => e.Key.Contains(phrase, StringComparison.Ordinal) ||
                        e.Key.Contains(possessive, StringComparison.Ordinal)).ToArray();
        bool unverified = unique && !matches.Any(e => e.Confirmed);
        // Evaluate explicit exceptions for this term independently of the enclosing feature.
        bool Broken(Entry entry) => entry.Key.Contains(phrase + "does not work ", StringComparison.Ordinal);
        var state = matches.Any(Broken) ? "missing" : Combine(matches.Select(e => e.Note));
        var notes = matches.OrderBy(e => Broken(e) ? -1 : Rank(e.Note.Status))
            .ThenBy(e => e.Note.Source.StartsWith("status/") ? 0 : 1)
            .Take(6).Select(e => e.Note with
        {
            Status = Broken(e) ? "missing" : e.Note.Status,
            Excerpt = Excerpt(e.Text, e.Text.IndexOf(term, StringComparison.OrdinalIgnoreCase))
        }).ToArray();
        var verdict = unverified ? "unverified_unique" : notes.Length == 0 ? "unknown" :
            state == "missing" ? "broken" : state;
        return new(term, verdict, notes, unverified ?
            "Unique mechanics unverified. About 85–90% of uniques may only apply base stats." : null);
    }
}
