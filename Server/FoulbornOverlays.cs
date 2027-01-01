namespace BalanceStudio;

// ff78341afe exposes PairsOf by reference. An equal but different list still belongs to another owner.
internal sealed class FoulbornOverlays(string owner, UniqueCatalog catalog) : IDisposable
{
    sealed record Owned(IDisposable Token, IReadOnlyList<(string Original, string Foulborn)> Published, FoulbornEdit Edit);
    readonly Dictionary<string, Owned> _active = new(StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> Retired = new(StringComparer.Ordinal)
    {
        "MutatedUniqueRing20IgnitedEnemiesExplode", "MutatedUniqueGlovesDexInt7PoisonSpread"
    };
    internal static readonly bool Available = typeof(MutatedUniqueCatalog).GetMethod(nameof(MutatedUniqueCatalog.RegisterOverlay),
        [typeof(string), typeof(string), typeof(IEnumerable<(string, string)>), typeof(IEnumerable<UniqueCatalog.RollRange>)])
        ?.ReturnType == typeof(IDisposable);

    internal static (string Original, string Foulborn)[]? Stock(string name) =>
        GameDataCatalog.FoulbornMods.GetValueOrDefault(UniqueCatalog.NameKey(name));

    internal bool Conflict(string name)
    {
        string key = UniqueCatalog.NameKey(name);
        return !ReferenceEquals(MutatedUniqueCatalog.PairsOf(key), _active.TryGetValue(key, out var own) ? own.Published : Stock(key));
    }

    internal bool Lost => _active.Keys.Any(Conflict);

    internal static bool Allowed(ModCatalog.Mod mod) => mod.Id.StartsWith("MutatedUnique", StringComparison.Ordinal)
        && !Retired.Contains(mod.Id) && mod.Stats.Count != 0;

    internal IEnumerable<string> Originals(string name)
    {
        string key = UniqueCatalog.NameKey(name);
        return catalog.All.Where(d => string.Equals(UniqueCatalog.NameKey(d.Name), key, StringComparison.OrdinalIgnoreCase))
            .SelectMany(d => d.Mods.Concat((d.RollGroups ?? []).SelectMany(g => g.Options)))
            .Where(id => Program.Items.Mods.ById(id) != null).Distinct(StringComparer.Ordinal);
    }

    internal void Validate(FoulbornEdit[] edits, bool checkOwnership = true)
    {
        if (edits.Length != 0 && !Available) throw new InvalidDataException("foulborn_api");
        foreach (var edit in edits)
        {
            if (checkOwnership && Conflict(edit.Name)) throw new InvalidDataException("foulborn_owner");
            var valid = Originals(edit.Name).ToHashSet(StringComparer.Ordinal);
            foreach (var pair in edit.Pairs)
                if (!valid.Contains(pair.Original) || Program.Items.Mods.ById(pair.Replacement) is not { } replacement
                    || !Allowed(replacement) || replacement.Id != pair.Replacement)
                    throw new InvalidDataException("foulborn_pair");
            foreach (var range in edit.Ranges)
                if (!edit.Pairs.Any(p => p.Replacement == range.Mod) || Program.Items.Mods.ById(range.Mod) is not { } mod
                    || range.Stat >= mod.Stats.Count || checkOwnership && mod.RangeOverridden(range.Stat))
                    throw new InvalidDataException("foulborn_range");
        }
    }

    internal void Apply(FoulbornEdit[] edits)
    {
        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var edit in edits)
        {
            string key = UniqueCatalog.NameKey(edit.Name);
            if (!keep.Add(key) || Conflict(key)) throw new InvalidDataException("foulborn_owner");
            var prior = _active.GetValueOrDefault(key);
            if (prior != null && prior.Edit.Pairs.SequenceEqual(edit.Pairs) && prior.Edit.Ranges.SequenceEqual(edit.Ranges)) continue;
            var pairs = edit.Pairs.Select(p => (p.Original, Foulborn: p.Replacement)).ToArray();
            var token = MutatedUniqueCatalog.RegisterOverlay(owner, key, pairs, edit.Ranges);
            if (MutatedUniqueCatalog.PairsOf(key) is not { } current || !current.SequenceEqual(pairs))
            {
                token.Dispose();
                throw new InvalidDataException("foulborn_owner");
            }
            _active[key] = new(token, current, edit);
            prior?.Token.Dispose();
        }
        foreach (var removed in _active.Keys.Where(k => !keep.Contains(k)).ToArray())
            if (_active.Remove(removed, out var prior)) prior.Token.Dispose();
    }

    internal UniqueCatalog.RollRange[]? PublishedRanges(string name) =>
        _active.TryGetValue(UniqueCatalog.NameKey(name), out var own) && !Conflict(name) ? own.Edit.Ranges : null;

    public void Dispose()
    {
        foreach (var entry in _active.Values) entry.Token.Dispose();
        _active.Clear();
    }
}
