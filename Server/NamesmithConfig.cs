using System.Text.Json.Serialization;

namespace BalanceStudio;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record NamesmithConfig
{
    internal static readonly NamesmithConfig Default = new();
    internal const string Donor = "namesmith";
    internal static bool External => FeatureConflict.Detected(Donor);
    public bool AllowItemRename { get; init; }
    public bool NameRareItems { get; init; }
    public int ItemChancePct { get; init; }
    public bool NameRareMonsters { get; init; }
    public int MonsterChancePct { get; init; }
    [JsonIgnore] internal bool Enabled => AllowItemRename || NameRareItems || NameRareMonsters;

    internal static NamesmithConfig Normalize(NamesmithConfig? raw)
    {
        var c = raw ?? Default;
        return c with { ItemChancePct = Math.Clamp(c.ItemChancePct, 0, 100), MonsterChancePct = Math.Clamp(c.MonsterChancePct, 0, 100) };
    }
}

public sealed partial class BalanceStudioState
{
    internal static readonly string NamesmithFilePath = Path.Combine("data", "mods", "balance-studio-namesmith.json");
    internal event Action? NamesmithChanged;
    NamesmithConfig LoadNamesmith() => LoadFeature<NamesmithConfig>(NamesmithFilePath, NamesmithConfig.Normalize);
    internal bool SetNamesmith(NamesmithConfig? value, long version) =>
        SaveFeature(NamesmithFilePath, NamesmithConfig.Normalize(value), version,
            static (s, c) => s with { Namesmith = c }, NamesmithChanged);
}
