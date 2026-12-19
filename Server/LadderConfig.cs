using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record SnapshotMilestoneDef
{
    public string Id { get; init; } = "";
    public int Hours { get; init; } = 24;
    public string LabelRu { get; init; } = "";
    public string LabelEn { get; init; } = "";
}

public sealed record LadderConfig
{
    public bool Enabled { get; init; } = true;
    public string LeagueStartUtc { get; init; } = "";
    public bool AutoSnapshotsEnabled { get; init; } = false;
    public List<SnapshotMilestoneDef> SnapshotMilestonesHours { get; init; } = DefaultMilestones();
    public List<string> HideAccounts { get; init; } = [];
    public int MaxManualSnapshots { get; init; } = 20;

    [JsonIgnore]
    public bool IsDefault => Enabled && !AutoSnapshotsEnabled && string.IsNullOrEmpty(LeagueStartUtc)
        && HideAccounts.Count == 0 && MaxManualSnapshots == 20
        && SnapshotMilestonesHours.SequenceEqual(DefaultMilestones());

    public static List<SnapshotMilestoneDef> DefaultMilestones() =>
    [
        new() { Id = "day_1",  Hours = 24,  LabelRu = "День 1",   LabelEn = "Day 1" },
        new() { Id = "day_2",  Hours = 48,  LabelRu = "День 2",   LabelEn = "Day 2" },
        new() { Id = "day_3",  Hours = 72,  LabelRu = "День 3",   LabelEn = "Day 3" },
        new() { Id = "day_5",  Hours = 120, LabelRu = "День 5",   LabelEn = "Day 5" },
        new() { Id = "week_1", Hours = 168, LabelRu = "Неделя 1", LabelEn = "Week 1" },
        new() { Id = "week_2", Hours = 336, LabelRu = "Неделя 2", LabelEn = "Week 2" },
        new() { Id = "week_3", Hours = 504, LabelRu = "Неделя 3", LabelEn = "Week 3" },
        new() { Id = "week_4", Hours = 672, LabelRu = "Неделя 4", LabelEn = "Week 4" },
    ];
}
