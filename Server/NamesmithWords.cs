using System.Text;
using System.Text.Json;

namespace BalanceStudio;

internal sealed class NamesmithWords
{
    sealed record Pattern(int Weight, string Text);
    sealed record Book(Pattern[] Patterns, Dictionary<string, string[]> Words);
    sealed record Language(Book Items, Book Monsters, Dictionary<string, string[]> Nouns, Dictionary<string, string[]> Epithets);
    sealed record DictionaryData(Dictionary<string, string[]> Classes, Dictionary<string, string[]> Themes, int ThemeChance,
        Language En, Language Ru);
    readonly DictionaryData data;

    internal NamesmithWords(string folder)
    {
        using var stream = File.OpenRead(Path.Combine(folder, "Data", "namesmith.json"));
        if (stream.Length is 0 or > 131072) throw new InvalidDataException();
        data = JsonSerializer.Deserialize<DictionaryData>(stream, JsonSerializerOptions.Web) ?? throw new InvalidDataException();
        foreach (var lang in new[] { data.En, data.Ru })
        {
            if (!lang.Nouns.ContainsKey("default")) throw new InvalidDataException();
            foreach (var book in new[] { lang.Items, lang.Monsters })
            {
                if (book.Patterns.Length is 0 or > 64 || book.Patterns.Any(p => p.Text.Length > 100 || p.Weight is < 1 or > 1000))
                    throw new InvalidDataException();
                foreach (var list in book.Words.Values.Concat(lang.Nouns.Values).Concat(lang.Epithets.Values))
                    if (list.Length == 0 || list.Any(w => !StudioPlainName.Valid(w))) throw new InvalidDataException();
            }
        }
    }

    static string? Match(Dictionary<string, string[]> keys, string type)
    {
        foreach (var (key, parts) in keys)
            if (parts.Any(p => type.Contains(p, StringComparison.OrdinalIgnoreCase))) return key;
        return null;
    }

    internal string? Item(string type, bool ru, Random random)
    {
        var lang = ru ? data.Ru : data.En;
        var key = Match(data.Classes, type.Replace(" ", "")) ?? "default";
        return Generate(lang.Items, random, lang.Nouns.GetValueOrDefault(key, lang.Nouns["default"]), null);
    }

    internal string? Monster(string variety, bool ru, Random random)
    {
        var lang = ru ? data.Ru : data.En;
        var key = Match(data.Themes, variety);
        return Generate(lang.Monsters, random, null, key == null ? null : lang.Epithets.GetValueOrDefault(key));
    }

    string? Generate(Book book, Random random, string[]? nouns, string[]? epithets)
    {
        string Pick(string[]? words) => words is { Length: > 0 } ? words[random.Next(words.Length)] : "";
        string Word(string key) => Pick(book.Words.GetValueOrDefault(key));
        string Expand(string token) => token switch
        {
            "noun" => Pick(nouns),
            "name" => Word("start") + (random.Next(100) < 35 ? Word("middle").ToLowerInvariant() : "") + Word("end").ToLowerInvariant(),
            "compound" => Word("front") + Word("back").ToLowerInvariant(),
            "epithet" when epithets != null && random.Next(100) < data.ThemeChance => Pick(epithets),
            _ => Word(token)
        };

        int total = book.Patterns.Sum(p => p.Weight);
        for (int attempt = 0; attempt < 8; ++attempt)
        {
            int pick = random.Next(total);
            var text = book.Patterns.First(p => (pick -= p.Weight) < 0).Text;
            var buffer = new StringBuilder(40);
            for (int i = 0; i < text.Length; ++i)
            {
                if (text[i] != '{') { buffer.Append(text[i]); continue; }
                int end = text.IndexOf('}', i + 1);
                if (end < 0) return null;
                var word = Expand(text[(i + 1)..end]);
                if (word.Length == 0) return null;
                buffer.Append(word);
                i = end;
            }
            if (buffer.Length <= 40 && StudioPlainName.Valid(buffer.ToString())) return buffer.ToString();
        }
        return null;
    }
}
