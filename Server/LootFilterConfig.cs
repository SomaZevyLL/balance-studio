namespace BalanceStudio;

internal sealed record FilterStyle(int[] Text, int[] Border, int[] Background, int Font,
    string Beam = "", bool Temp = false, string Icon = "", int Size = 1, string Shape = "Diamond",
    int Sound = 0, int Volume = 150, string Custom = "", bool DisableDropSound = false)
{
    internal static readonly string[] Colors = "Red Green Blue Brown White Yellow Cyan Grey Orange Pink Purple".Split();
    internal static readonly string[] Shapes = "Circle Diamond Hexagon Square Star Triangle Cross Moon Raindrop Kite Pentagon UpsideDownHouse".Split();
    internal static readonly string[] Themes = ["NeverSink Default", "Velvet (Dark)", "Azurite", "Crimson", "Minimalist", "High Contrast"];

    internal static FilterStyle[] Palette(int theme) =>
        Enumerable.Range(0, 12).Select(i => LootFilterStyles.ResolveStyle(theme, "currency", i)).ToArray();
}

internal record FilterCondition(string Field, string Op, string Value);
internal record FilterRule(string Name, bool Enabled, bool Show, int Tier, FilterCondition[] Conditions, FilterStyle? Style = null);
internal sealed record LootFilterConfig
{
    public int Strictness { get; init; } = 1;
    public int Theme { get; init; }
    public Dictionary<string,int> Overrides { get; init; } = [];
    public Dictionary<int,FilterStyle> Styles { get; init; } = [];
    public bool Balance { get; init; } = true;
    public bool Temporary { get; init; }
    public Dictionary<string,bool> Visibility { get; init; } = [];
    public Dictionary<string,FilterStyle> Looks { get; init; } = [];
    public Dictionary<string,string[]> ExtraBases { get; init; } = [];
    public FilterRule[] Rules { get; init; } = [];
}
internal record FilterRequest(LootFilterConfig? Config = null, FilterDrop[]? Items = null,
    string Input = "", string[]? Groups = null, int Tier = 16, string Mode = "map");
internal record FilterRow(string Id, string Name, string Base, string Group, double? Weight, int Auto,
    bool Changed = false, bool Unique = false, string Priority = "", int Quality = 0, int? StockTier = null, string ItemClass = "", int Level = 1, double? StockWeight = null)
{
    internal const int Off = 11;
    public int BaseTier => StockTier ?? Auto;
    // Drop tiers and the stock filter's historical style slots are separate.
    public int EffectiveTier => Changed ? Auto : BaseTier;
    public bool TierShifted => BaseTier != EffectiveTier;
}
internal record FilterDrop(
    string BaseType, string Class, string Rarity, int ItemLevel, int AreaLevel, int DropLevel,
    int Sockets, int LinkedSockets, int Quality, bool Corrupted, bool FracturedItem, bool SynthesisedItem,
    int StackSize, int MapTier,
    int GemLevel = 0, bool Mirrored = false, bool HasInfluence = false, int MemoryStrands = 0,
    bool Foulborn = false, bool Replica = false, bool BlightedMap = false, bool UberBlightedMap = false,
    bool TransfiguredGem = false, string SocketGroup = "", int Width = 1, int Height = 1);
