using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace BalanceStudio;

/// <summary>Bounded, text-only preview. No imports, file resolution, scripts or ground hooks.</summary>
internal sealed class ExternalFilterAnalysis
{
    internal const int MaxBytes = 262144, MaxBlocks = 1024;
    const int MaxLines = 8192, MaxSteps = 64, MaxMilliseconds = 250;

    internal sealed class Invalid(string code, int line) : Exception(code)
    {
        public int Line { get; } = line;
    }

    internal sealed record Step(int Line, string Action, bool Continue);
    internal sealed record Decision(bool Show, string Protection, IReadOnlyList<Step> Chain);
    sealed class Block(string action, int line)
    {
        public readonly List<Func<FilterDrop, bool>> Conditions = [];
        public Step Step = new(line, action, false);
    }

    readonly List<Block> blocks = [];
    public int Count => blocks.Count;
    public int UnsupportedLine { get; private set; }

    static void Guard(long start, int line)
    {
        if (Stopwatch.GetElapsedTime(start).TotalMilliseconds > MaxMilliseconds)
            throw new Invalid("filter_timeout", line);
    }

    internal static ExternalFilterAnalysis Parse(string? text)
    {
        long start = Stopwatch.GetTimestamp();
        if (text is null || text.Length > MaxBytes || Encoding.UTF8.GetByteCount(text) > MaxBytes)
            throw new Invalid("filter_size", 0);
        var filter = new ExternalFilterAnalysis();
        using var input = new StringReader(text.TrimStart('\uFEFF'));
        Block? current = null;
        int line = 0;
        while (input.ReadLine() is { } raw)
        {
            Guard(start, ++line);
            if (line > MaxLines || raw.Length > 4096) throw new Invalid("filter_limit", line);
            var parts = Tokens(raw, line);
            if (parts.Count == 0) continue;
            string field = parts[0];
            if (field is "Show" or "Hide" or "Minimal")
            {
                if (parts.Count != 1) throw new Invalid("filter_syntax", line);
                if (filter.Count >= MaxBlocks) throw new Invalid("filter_limit", line);
                filter.blocks.Add(current = new Block(field, line));
            }
            else if (current is null) throw new Invalid("filter_syntax", line);
            else if (field == "Continue")
            {
                if (parts.Count != 1 || current.Step.Continue) throw new Invalid("filter_syntax", line);
                current.Step = current.Step with { Continue = true };
            }
            else if (!Cosmetic(parts))
            {
                if (current.Conditions.Count >= 64) throw new Invalid("filter_limit", line);
                if (Condition(parts, start, line) is { } test) current.Conditions.Add(test);
                // A preceding unknown Show or import can change *later* rules too.
                // Preserve the trace for review, but veto all hiding in this document.
                else if (filter.UnsupportedLine == 0) filter.UnsupportedLine = line;
            }
        }
        if (filter.Count == 0) throw new Invalid("filter_syntax", line);
        Guard(start, line);
        return filter;
    }

    static List<string> Tokens(string raw, int line)
    {
        List<string> result = [];
        for (int i = 0; i < raw.Length;)
        {
            if (raw[i] == '#') break;
            if (raw[i] is ' ' or '\t') { i++; continue; }
            if (result.Count >= 128) throw new Invalid("filter_limit", line);
            int first = i;
            if (raw[i] == '"')
            {
                first = ++i;
                while (i < raw.Length && raw[i] != '"') i++;
                if (i == first || i == raw.Length || i + 1 < raw.Length && raw[i+1] is not (' ' or '\t' or '#'))
                    throw new Invalid("filter_syntax", line);
                result.Add(raw[first..i++]);
                if (result.Count == 1) throw new Invalid("filter_syntax", line);
            }
            else
            {
                while (i < raw.Length && raw[i] is not (' ' or '\t' or '#'))
                    if (raw[i++] == '"') throw new Invalid("filter_syntax", line);
                result.Add(raw[first..i]);
            }
        }
        return result;
    }

    static bool Cosmetic(List<string> p) => p[0] switch
    {
        "SetTextColor" or "SetBackgroundColor" or "SetBorderColor" =>
            p.Count is 4 or 5 && p.Skip(1).All(s => byte.TryParse(s, out _)),
        "SetFontSize" => p.Count == 2 && byte.TryParse(p[1], out byte size) && size is >= 18 and <= 45,
        "DisableDropSound" or "EnableDropSound" or "DisableDropSoundIfAlertSound" or "EnableDropSoundIfAlertSound" => p.Count == 1,
        "MinimapIcon" => p.Count == 2 && p[1] == "-1" || p.Count == 4 && p[1] is "0" or "1" or "2"
            && FilterStyle.Colors.Contains(p[2]) && FilterStyle.Shapes.Contains(p[3]),
        "PlayEffect" => p.Count == 2 && p[1] == "None" || (p.Count == 2 || p.Count == 3 && p[2] == "Temp")
            && FilterStyle.Colors.Contains(p[1]),
        "PlayAlertSound" or "PlayAlertSoundPositional" =>
            (p.Count == 2 || p.Count == 3 && ushort.TryParse(p[2], out ushort volume) && volume <= 300)
            && (p[1] == "None" || byte.TryParse(p[1], out byte sound) && sound is >= 1 and <= 16),
        _ => false
    };

    static int Rank(string rarity) => rarity switch
    {
        "Normal" => 0, "Magic" => 1, "Rare" => 2, "Unique" => 3, _ => -1
    };

    static Func<FilterDrop, bool>? Condition(List<string> p, long start, int line)
    {
        if (p.Count < 2 || p.Any(s => s.Any(c => c < ' ' || c > '~'))) return null;
        string key = p[0];
        bool comparison = p[1] is "=" or "==" or ">" or "<" or ">=" or "<=";
        int first = comparison ? 2 : 1;
        if (p.Count <= first) return null;
        string op = comparison ? p[1] : "=";
        if (key is "Class" or "BaseType")
        {
            if (op is not ("==" or "=")) return null;
            var names = p.Skip(first).ToArray();
            if (names.Any(name => !name.Any(char.IsAsciiLetter))) return null;
            IEnumerable<string>? catalog = key == "Class" ? LootFilterCatalog.ClassMap().Values : LootFilterCatalog.ValidBaseTypes();
            if (catalog is not null)
                foreach (string name in names)
                {
                    Guard(start, line);
                    if (!catalog.Any(value => op == "==" ? value.Equals(name, StringComparison.OrdinalIgnoreCase)
                        : value.Contains(name, StringComparison.OrdinalIgnoreCase))) return null;
                }
            return d =>
            {
                string value = key == "BaseType" ? d.BaseType : d.Class;
                foreach (string name in names)
                    if (op == "==" ? value.Equals(name, StringComparison.OrdinalIgnoreCase)
                        : value.Contains(name, StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            };
        }
        if (key == "Rarity" && op is "=" or "==")
        {
            var ranks = p.Skip(first).Select(Rank).ToArray();
            return ranks.Contains(-1) ? null : d => Array.IndexOf(ranks, Rank(d.Rarity)) >= 0;
        }
        if (p.Count != first + 1) return null;
        string valueText = p[first];
        if (key is "Corrupted" or "FracturedItem" or "SynthesisedItem")
        {
            if (comparison || !bool.TryParse(valueText, out bool flag)) return null;
            return d => flag == (key == "Corrupted" ? d.Corrupted : key == "FracturedItem" ? d.FracturedItem : d.SynthesisedItem);
        }
        Func<FilterDrop, int>? read = key switch
        {
            "Rarity" => d => Rank(d.Rarity),
            "ItemLevel" => d => d.ItemLevel, "AreaLevel" => d => d.AreaLevel,
            "DropLevel" => d => d.DropLevel, "StackSize" => d => d.StackSize,
            "Quality" => d => d.Quality, "MapTier" => d => d.MapTier,
            "Sockets" => d => d.Sockets, "LinkedSockets" => d => d.LinkedSockets,
            _ => null
        };
        if (read is null) return null;
        int expected;
        if (key == "Rarity") expected = Rank(valueText);
        else if (!int.TryParse(valueText, NumberStyles.None, CultureInfo.InvariantCulture, out expected)) return null;
        if (expected < 0) return null;
        return d => op switch
        {
            "<" => read(d) < expected, ">" => read(d) > expected,
            "<=" => read(d) <= expected, ">=" => read(d) >= expected,
            _ => read(d) == expected
        };
    }

    internal Decision Decide(FilterDrop drop, long start)
    {
        List<Step> chain = [];
        foreach (var block in blocks)
        {
            Guard(start, block.Step.Line);
            bool match = true;
            foreach (var test in block.Conditions)
                if (!test(drop)) { match = false; break; }
            if (!match) continue;
            if (chain.Count == MaxSteps) throw new Invalid("filter_limit", block.Step.Line);
            chain.Add(block.Step);
            if (!block.Step.Continue) break;
        }
        string protection = UnsupportedLine != 0 ? "unsupported"
            : string.IsNullOrWhiteSpace(drop.BaseType) || string.IsNullOrWhiteSpace(drop.Class) || Rank(drop.Rarity) < 0
                || drop.BaseType.Any(c => c > '~') || drop.Class.Any(c => c > '~') ? "ambiguous"
            : drop.Class.Contains("Quest", StringComparison.OrdinalIgnoreCase) ? "quest"
            : drop.Rarity == "Unique" ? "unique"
            : drop.LinkedSockets >= 6 ? "links"
            : chain.Count == 0 ? "default"
            : chain.Any(step => step.Action == "Minimal") ? "minimal"
            : chain[^1].Continue ? "ambiguous" : "";
        return new(protection != "" || chain[^1].Action != "Hide", protection, chain);
    }
}
