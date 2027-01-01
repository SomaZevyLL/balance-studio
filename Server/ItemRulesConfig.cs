using System.Text.Json;

namespace BalanceStudio;

public sealed record ClassAffixes(string ItemClass, int Prefix = 0, int Suffix = 0);
public sealed record JewelCap(string Key, int Limit);
public sealed record AttributeRates(double Life = 1, double Damage = 1, double Accuracy = 1,
    double Evasion = 1, double Mana = 1, double Shield = 1)
{
    internal static readonly AttributeRates Stock = new();
    internal bool Valid() => new[] { Life, Damage, Accuracy, Evasion, Mana, Shield }.All(x => double.IsFinite(x) && x is >= 0 and <= 10);
}

public sealed record StandingBonus(string Stat, int Value = 0, int ClassRow = -1, string Ascendancy = "",
    string Attribute = "", int Every = 1);
public sealed record FoulbornPair(string Original, string Replacement);
public sealed record FoulbornEdit(string Name, FoulbornPair[] Pairs, UniqueCatalog.RollRange[] Ranges);

public sealed record ItemRulesConfig
{
    public static readonly ItemRulesConfig Default = new();
    public bool AffixesEnabled { get; init; }
    public ClassAffixes[] Classes { get; init; } = [];
    public bool JewelsEnabled { get; init; }
    public JewelCap[] Jewels { get; init; } = [];
    public bool AttributesEnabled { get; init; }
    public AttributeRates Rates { get; init; } = AttributeRates.Stock;
    public bool BaseStatsEnabled { get; init; }
    public StandingBonus[] Bonuses { get; init; } = [];
    public bool AnywhereEnabled { get; init; }
    public double Chance { get; init; }
    public double[] Tiers { get; init; } = [1, 1, 1, 1, 1, 1];
    public string[] Exceptions { get; init; } = [];
    public bool FoulbornEnabled { get; init; }
    public FoulbornEdit[] Edits { get; init; } = [];

    internal bool Affixes => AffixesEnabled && Classes.Any(x => x.Prefix != 0 || x.Suffix != 0);
    internal bool Caps => JewelsEnabled && Jewels.Length > 0;
    internal bool Attributes => AttributesEnabled && Rates != AttributeRates.Stock;
    internal bool Standing => BaseStatsEnabled && Bonuses.Any(b => b.Value != 0);
    internal bool Anywhere => AnywhereEnabled && Chance > 0 && Tiers.Any(x => x > 0);
    internal bool Foulborn => FoulbornEnabled && Edits.Length != 0;
    internal int ActiveCount => (Affixes ? 1 : 0) + (Caps ? 1 : 0) + (Attributes ? 1 : 0) +
        (Standing ? 1 : 0) + (Anywhere ? 1 : 0) + (Foulborn ? 1 : 0);

    // Reject a partial global edit as a whole. Dropping a malformed row would also release its previous limit.
    internal static ItemRulesConfig Normalize(ItemRulesConfig? source)
    {
        if (source is null) return Default;
        var c = source with
        {
            Classes = [.. source.Classes ?? []], Jewels = [.. source.Jewels ?? []],
            Bonuses = [.. source.Bonuses ?? []], Rates = source.Rates ?? AttributeRates.Stock,
            Tiers = source.Tiers == null ? [1, 1, 1, 1, 1, 1] : [.. source.Tiers],
            Exceptions = [.. source.Exceptions ?? []], Edits = [.. source.Edits ?? []]
        };
        static bool Bad(string? text) => string.IsNullOrWhiteSpace(text) || text.Length > 160 || text.Trim() != text || text.Any(char.IsControl);
        static bool Duplicate(IEnumerable<string> keys) => keys.GroupBy(k => k, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1);
        if (c.Classes.Length > 256 || c.Classes.Any(x => x == null || Bad(x.ItemClass) || x.Prefix is < -6 or > 6 || x.Suffix is < -6 or > 6)
            || Duplicate(c.Classes.Select(x => x.ItemClass))) throw new InvalidDataException("affix_input");
        if (c.Jewels.Length > 256 || c.Jewels.Any(x => x == null || Bad(x.Key) || x.Limit is < 0 or > 100)
            || Duplicate(c.Jewels.Select(x => x.Key))) throw new InvalidDataException("jewel_input");
        if (!c.Rates.Valid()) throw new InvalidDataException("attribute_input");
        if (c.Bonuses.Length > 128 || c.Bonuses.Any(x => x == null || !StandingBonuses.Valid(x)))
            throw new InvalidDataException("bonus_input");
        if (c.Tiers.Length != 6 || c.Tiers.Any(x => !double.IsFinite(x) || x is < 0 or > 1000)
            || !double.IsFinite(c.Chance) || c.Chance is < 0 or > 100 || c.Exceptions.Length > 256
            || c.Exceptions.Any(Bad) || Duplicate(c.Exceptions.Select(UniqueCatalog.NameKey))) throw new InvalidDataException("pool_input");
        if (c.Edits.Length > 128 || c.Edits.Any(e => e == null || Bad(e.Name) || e.Pairs is not { Length: > 0 and <= 32 }
            || e.Pairs.Any(p => p == null || Bad(p.Original) || Bad(p.Replacement) || p.Original == p.Replacement)
            || e.Ranges is not { Length: <= 128 } || e.Ranges.Any(r => r == null || Bad(r.Mod) || r.Implicit
                || r.Min > r.Max || r.Min < -1000000 || r.Max > 1000000 || r.Stat < 0)
            || Duplicate(e.Pairs.Select(p => p.Original + "\0" + p.Replacement))
            || Duplicate(e.Ranges.Select(r => r.Mod + "\0" + r.Stat)))
            || Duplicate(c.Edits.Select(e => UniqueCatalog.NameKey(e.Name)))) throw new InvalidDataException("foulborn_input");
        return c with { Edits = [.. c.Edits.Select(e => e with { Pairs = [.. e.Pairs], Ranges = [.. e.Ranges] })] };
    }
}

public sealed partial class BalanceStudioState
{
    public static readonly string ItemRulesFilePath = Path.Combine("data", "mods", "balance-studio-item-rules.json");
    internal ItemRulesEngine? ItemRulesRuntime { get; set; }

    ItemRulesConfig LoadItemRules()
    {
        if (!File.Exists(ItemRulesFilePath)) return ItemRulesConfig.Default;
        try
        {
            string text = File.ReadAllText(ItemRulesFilePath);
            return string.IsNullOrWhiteSpace(text) ? ItemRulesConfig.Default
                : ItemRulesConfig.Normalize(JsonSerializer.Deserialize<ItemRulesConfig>(text, JsonOptions));
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _log($"Cannot load item rules ({ex.GetType().Name}).");
            return ItemRulesConfig.Default;
        }
    }

    internal void WithItemRules(ItemRulesConfig next, Action save)
    {
        if (ItemRulesRuntime is { } engine) engine.Change(next, save);
        else save();
    }

    internal bool SetItemRules(ItemRulesConfig? config, long? version = null)
    {
        var next = ItemRulesConfig.Normalize(config);
        lock (_saveLock)
        {
            if (version.HasValue && version != _version) return false;
            WithItemRules(next, () =>
            {
                SaveJson(ItemRulesFilePath, next);
                Volatile.Write(ref _snapshot, _snapshot with { ItemRules = next });
                Interlocked.Increment(ref _version);
            });
        }
        return true;
    }
}
