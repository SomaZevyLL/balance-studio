namespace BalanceStudio;

internal sealed record FilterStyle(int[] Text, int[] Border, int[] Background, int Font,
    string Beam = "", bool Temp = false, string Icon = "", int Size = 1, string Shape = "Diamond",
    int Sound = 0, int Volume = 150, string Custom = "")
{
    internal static readonly string[] Colors = "Red Green Blue Brown White Yellow Cyan Grey Orange Pink Purple".Split();
    internal static readonly string[] Shapes = "Circle Diamond Hexagon Square Star Triangle Cross Moon Raindrop Kite Pentagon UpsideDownHouse".Split();
    internal static readonly string[] Themes = ["Classic PoE","Azurite","Crimson","Neon","Minimalist","High Contrast"];
    static readonly string[] Palettes = [
        "ffffff ffad55 ffd576 eab967 cdc09d b9ad94 a49f94 cab995 bcaf97 aaa594 989489 838383",
        "47fffa 46baff 99daff 97aaff acc1ce 708797",
        "ffe090 ff6161 ff9999 d69aff d9bcba 977677",
        "f96fff 58ffad 00ffff effe78 c1caff 817ea3",
        "ffffff dedede bfbfbf aaaaaa 999999 666666",
        "ffff00 00ffff ffffff ff99cc 99ff99 bbbbbb"];

    internal static FilterStyle[] Palette(int theme) => Enumerable.Range(0,12).Select(i =>
    {
        var palette=Palettes[theme].Split();
        var hex=palette[theme==0 ? i : Math.Min(i,5)];
        int[] rgb = [.. Enumerable.Range(0,3).Select(j => Convert.ToInt32(hex.Substring(j*2,2),16)),255];
        string color = new[]{"Red","Cyan","Pink","Purple","White","Yellow"}[theme];
        if (theme==0 && i==0) return new FilterStyle([166,20,21,255],[219,49,42,255],rgb,45,"Red",false,"Red",0,"Star",1);
        if (theme==0 && i<3) color=i==1?"Orange":"Yellow";
        return new FilterStyle(i < 2 ? [10,10,15,255] : rgb, rgb, i < 2 ? rgb : [12,13,20,235],
            new[]{45,41,37,33,29,26,23,28,26,24,22,20}[i], i < 3 ? color : "", i == 2, i < 3 ? color : "", Math.Min(i,2),
            i == 0 ? "Star" : "Diamond", i < 2 && theme != 4 ? theme*2+i+1 : 0);
    }).ToArray();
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
internal record FilterDrop(string BaseType, string Class, string Rarity, int ItemLevel, int AreaLevel, int DropLevel,
    int Sockets, int LinkedSockets, int Quality, bool Corrupted, bool FracturedItem, bool SynthesisedItem, int StackSize, int MapTier);
