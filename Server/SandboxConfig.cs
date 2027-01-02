using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace BalanceStudio;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SandboxConfig
{
    public bool Enabled { get; init; }
    public bool ToolsEnabled { get; init; }
    public bool AdminOnly => true;
    public string Account { get; init; } = "";
    public string League { get; init; } = "";
    public ImmutableArray<int> TabIds { get; init; } = [];

    internal static readonly SandboxConfig Default = new();
    internal static bool ToolsConflict => FeatureConflict.Detected("statecontrol") || FeatureConflict.Detected("overlay");
    // Disabling actions must not republish the configured test identity.
    internal bool PrivateAccount(string? name) => Account.Length != 0 && Account.Equals(name, StringComparison.OrdinalIgnoreCase);
    internal static bool WithdrawConflict => FeatureConflict.Detected("qolcheats");

    internal bool Complete => ValidName(Account) && ValidName(League)
        && !League.Equals("Standard", StringComparison.OrdinalIgnoreCase)
        && !League.Equals("Void", StringComparison.OrdinalIgnoreCase)
        && !TabIds.IsDefaultOrEmpty && TabIds.Length <= 64
        && TabIds.All(i => i is >= 0 and <= ushort.MaxValue) && TabIds.Distinct().Count() == TabIds.Length;

    static bool ValidName(string? s) => s is { Length: > 0 and <= 128 } && s == s.Trim() && !s.Any(char.IsControl);

    internal static SandboxConfig Normalize(SandboxConfig? value) =>
        value is { Complete: true } ? value with { TabIds = value.TabIds.Sort() } : Default;

    internal bool SameScope(SandboxConfig other) =>
        Account == other.Account && League == other.League && TabIds.SequenceEqual(other.TabIds);

    internal bool Matches(SandboxConfig other) => this == (other with { TabIds = TabIds })
        && TabIds.SequenceEqual(other.TabIds);
}

public sealed partial class BalanceStudioState
{
    internal static readonly string SandboxFilePath = Path.Combine("data", "mods", "balance-studio-sandbox.json");
    SandboxConfig LoadSandbox() => LoadFeature<SandboxConfig>(SandboxFilePath, SandboxConfig.Normalize);

    internal bool TrySetSandbox(SandboxConfig value, long version) =>
        SaveFeature(SandboxFilePath, SandboxConfig.Normalize(value), version,
            static (s, c) => s with { Sandbox = c }, null);
}
