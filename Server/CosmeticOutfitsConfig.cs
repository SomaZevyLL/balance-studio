using System.Text.Json.Serialization;

namespace BalanceStudio;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CosmeticOutfitsConfig
{
    internal static readonly CosmeticOutfitsConfig Default = new();
    internal const string Donor = "transmog-outfits";
    internal static bool External => FeatureConflict.Detected(Donor);
    public bool Enabled { get; init; }
    public int MaxOutfitsPerAccount { get; init; } = 50;

    internal static CosmeticOutfitsConfig Normalize(CosmeticOutfitsConfig? raw)
    {
        var c = raw ?? Default;
        return c with { MaxOutfitsPerAccount = Math.Clamp(c.MaxOutfitsPerAccount, 1, 100) };
    }
}

public sealed partial class BalanceStudioState
{
    internal static readonly string OutfitsFilePath = Path.Combine("data", "mods", "balance-studio-outfits.json");
    internal event Action? OutfitsChanged;
    CosmeticOutfitsConfig LoadOutfits() => LoadFeature<CosmeticOutfitsConfig>(OutfitsFilePath, CosmeticOutfitsConfig.Normalize);
    internal bool SetOutfits(CosmeticOutfitsConfig? value, long version) =>
        SaveFeature(OutfitsFilePath, CosmeticOutfitsConfig.Normalize(value), version,
            static (s, c) => s with { Outfits = c }, OutfitsChanged);
}
