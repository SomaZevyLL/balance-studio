using System.Text.Json.Serialization;

namespace BalanceStudio;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SaveStatesConfig
{
    public bool Enabled { get; init; }
    internal const int MaxPerAccount = 20;
    internal const int MaxFileBytes = 4 * 1024 * 1024;
    internal const string Donor = "statecontrol";
    internal static bool External => FeatureConflict.Detected(Donor);
    internal static readonly SaveStatesConfig Default = new();
    internal static SaveStatesConfig Normalize(SaveStatesConfig? value) => value ?? Default;
}

public sealed partial class BalanceStudioState
{
    internal static readonly string SaveStatesFilePath = Path.Combine("data", "mods", "balance-studio-save-states.json");
    internal event Action? SaveStatesChanged;

    SaveStatesConfig LoadSaveStates() => LoadFeature<SaveStatesConfig>(SaveStatesFilePath, SaveStatesConfig.Normalize);

    internal bool TrySetSaveStates(SaveStatesConfig? value, long version) =>
        SaveFeature(SaveStatesFilePath, SaveStatesConfig.Normalize(value), version,
            static (s, c) => s with { SaveStates = c }, SaveStatesChanged);
}
