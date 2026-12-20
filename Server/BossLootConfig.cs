using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record BossTableRule
{
    public Dictionary<string, double> ItemWeightOverrides { get; init; } = new();
    public bool PityEnabled { get; init; }
    public string PityTargetItem { get; init; } = "";
    public int PityDryKillsThreshold { get; init; } = 10;
    public string PityMode { get; init; } = "guarantee";

    [JsonIgnore]
    public bool IsEmpty => !PityEnabled && ItemWeightOverrides.Count == 0;

    internal static string Key(string boss, bool uber) => boss + (uber ? "|uber" : "|normal");

    internal static Dictionary<string, BossTableRule> Normalize(Dictionary<string, BossTableRule>? tables)
    {
        Dictionary<string, BossTableRule> result = new();
        if (tables is null) return result;
        foreach (var (key, value) in tables)
        {
            if (value == null || !key.StartsWith("Metadata/", StringComparison.Ordinal)
                || !(key.EndsWith("|normal", StringComparison.Ordinal) || key.EndsWith("|uber", StringComparison.Ordinal))) continue;
            var target = value.PityTargetItem?.Trim() ?? "";
            var rule = value with
            {
                PityTargetItem = target,
                PityEnabled = value.PityEnabled && target.Length > 0,
                PityMode = value.PityMode == "ramp" ? "ramp" : "guarantee",
                PityDryKillsThreshold = Math.Clamp(value.PityDryKillsThreshold, 1, 500),
                ItemWeightOverrides = (value.ItemWeightOverrides ?? new())
                    .Where(x => !string.IsNullOrWhiteSpace(x.Key) && double.IsFinite(x.Value))
                    .ToDictionary(x => x.Key, x => Math.Clamp(x.Value, 0, 1e9))
            };
            if (!rule.IsEmpty) result[key] = rule;
        }
        return result;
    }
}
