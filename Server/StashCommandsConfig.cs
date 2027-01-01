using System.Text.Json.Serialization;

namespace BalanceStudio;

[Flags]
internal enum StashAction
{
    None = 0, Deposit = 1, Sort = 2, Identify = 4, Maps = 8, Portal = 16, Shift = 32,
    All = Deposit | Sort | Identify | Maps | Portal | Shift
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record StashCommandsConfig
{
    internal static readonly StashCommandsConfig Default = new();
    public bool Enabled { get; init; }
    public bool EnableDeposit { get; init; }
    public bool EnableSort { get; init; }
    public bool EnableIdentify { get; init; }
    public bool EnableMapUpgrade { get; init; }
    public bool EnablePortal { get; init; }
    public bool EnableShiftCurrencyTab { get; init; }
    public bool IncludeBackpackRow84 { get; init; }
    public bool FreeIdentify { get; init; }
    public bool FreePortal { get; init; }

    [JsonIgnore] internal StashAction Requested => !Enabled ? StashAction.None :
        (EnableDeposit ? StashAction.Deposit : 0) | (EnableSort ? StashAction.Sort : 0) |
        (EnableIdentify ? StashAction.Identify : 0) | (EnableMapUpgrade ? StashAction.Maps : 0) |
        (EnablePortal ? StashAction.Portal : 0) | (EnableShiftCurrencyTab ? StashAction.Shift : 0);

    internal static readonly (string Id, StashAction Blocks)[] Donors =
    [
        ("stashaffinities", StashAction.Deposit),
        ("deposit", StashAction.Deposit),
        ("stashqol", StashAction.Deposit | StashAction.Sort | StashAction.Maps),
        ("qol", StashAction.All)
    ];
}

public sealed partial class BalanceStudioState
{
    internal static readonly string StashCommandsFilePath = Path.Combine("data", "mods", "balance-studio-stash-commands.json");
    internal event Action? StashCommandsChanged;
    StashCommandsConfig LoadStashCommands() =>
        LoadFeature<StashCommandsConfig>(StashCommandsFilePath, static c => c ?? StashCommandsConfig.Default);

    // Private edits have their own concurrency token. The public portal version must stay unchanged.
    internal bool SetStashCommands(StashCommandsConfig value, long version)
    {
        lock (_saveLock)
        {
            if (version != _snapshot.StashCommandsVersion) return false;
            var next = _snapshot with { StashCommands = value, StashCommandsVersion = checked(version + 1) };
            SaveJson(StashCommandsFilePath, value);
            Volatile.Write(ref _snapshot, next);
        }
        if (_pending == null) StashCommandsChanged?.Invoke();
        return true;
    }
}
