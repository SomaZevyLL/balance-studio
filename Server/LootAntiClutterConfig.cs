using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record LootAntiClutterConfig
{
    public const int MinMergeFactor = 2;
    public const int MaxMergeFactor = 20;
    public const int DefaultMergeFactor = 5;

    public const int MinStrictness = 0;
    public const int MaxStrictness = 6;
    public const int DefaultStrictness = 2;

    public const int MinAreaLevelLimit = 0;
    public const int MaxAreaLevelLimit = 100;
    public const int DefaultMergeMinAreaLevel = 1;
    public const int DefaultDeleteMinAreaLevel = 68;

    public const int MinGroundViewCells = 20;
    public const int MaxGroundViewCells = 300;

    // Block 1: merge small currency & scrolls into fewer, larger stacks (EV = 1.0).
    public bool MergeSmallCurrency { get; init; } = false;
    public int MergeFactor { get; init; } = DefaultMergeFactor;
    public bool MergeScrolls { get; init; } = true;
    public bool MergeBasicCurrency { get; init; } = true;
    public int MinAreaLevel { get; init; } = DefaultMergeMinAreaLevel;

    // Block 2: delete ground drops hidden by the active Loot Filter Studio configuration.
    public bool DeleteFilterHidden { get; init; } = false;
    public bool DryRun { get; init; }
    public int FilterStrictness { get; init; } = DefaultStrictness;
    public bool UseBalanceFilterWeights { get; init; } = true;
    public int DeleteMinAreaLevel { get; init; } = DefaultDeleteMinAreaLevel;

    // Block 3: optional ground item label visibility radius in cells (0 = vanilla default, 20..300 via Game.GroundItemViewCellsHook).
    public int GroundItemViewCells { get; init; } = 0;

    [JsonIgnore]
    public bool IsEmpty => !MergeSmallCurrency && !DeleteFilterHidden && !DryRun && GroundItemViewCells == 0;

    [JsonIgnore]
    public int ActiveCount => (MergeSmallCurrency ? 1 : 0) + (DeleteFilterHidden || DryRun ? 1 : 0) + (GroundItemViewCells > 0 ? 1 : 0);

    public static LootAntiClutterConfig Normalize(LootAntiClutterConfig? cfg)
    {
        if (cfg is null) return new LootAntiClutterConfig();
        int viewCells = cfg.GroundItemViewCells <= 0
            ? 0
            : Math.Clamp(cfg.GroundItemViewCells, MinGroundViewCells, MaxGroundViewCells);
        return new LootAntiClutterConfig
        {
            MergeSmallCurrency = cfg.MergeSmallCurrency,
            MergeFactor = Math.Clamp(cfg.MergeFactor, MinMergeFactor, MaxMergeFactor),
            MergeScrolls = cfg.MergeScrolls,
            MergeBasicCurrency = cfg.MergeBasicCurrency,
            MinAreaLevel = Math.Clamp(cfg.MinAreaLevel, MinAreaLevelLimit, MaxAreaLevelLimit),
            DeleteFilterHidden = cfg.DeleteFilterHidden && !cfg.DryRun,
            DryRun = cfg.DryRun,
            FilterStrictness = Math.Clamp(cfg.FilterStrictness, MinStrictness, MaxStrictness),
            UseBalanceFilterWeights = cfg.UseBalanceFilterWeights,
            DeleteMinAreaLevel = Math.Clamp(cfg.DeleteMinAreaLevel, MinAreaLevelLimit, MaxAreaLevelLimit),
            GroundItemViewCells = viewCells,
        };
    }
}
