using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record TreeMultipliersConfig
{
    public bool Enabled { get; init; }
    public int Level { get; init; } = 1;
    public int Books { get; init; } = 1;
    public int Ascendancy { get; init; } = 1;
    public int Wildwood { get; init; } = 1;
    public int Atlas { get; init; } = 1;

    public static readonly TreeMultipliersConfig Default = new();
    [JsonIgnore] public bool Active => Enabled && (Level != 1 || Books != 1 || Ascendancy != 1 || Wildwood != 1 || Atlas != 1);

    public static TreeMultipliersConfig Normalize(TreeMultipliersConfig? value) => value == null ? Default : value with
    {
        Level = Math.Clamp(value.Level, 1, 100),
        Books = Math.Clamp(value.Books, 0, 10_000),
        Ascendancy = Math.Clamp(value.Ascendancy, 0, 1000),
        Wildwood = Math.Clamp(value.Wildwood, 0, 10_000),
        Atlas = Math.Clamp(value.Atlas, 0, 10_000)
    };
}

internal sealed class TreeLockoutException(TreePreflight report) : Exception("lockout")
{
    internal TreePreflight Report => report;
}

public sealed partial class BalanceStudioState
{
    public static readonly string TreeMultipliersFilePath = Path.Combine("data", "mods", "balance-studio-tree-multipliers.json");
    internal event Action? TreeMultipliersChanged;
    internal Func<TreeMultipliersConfig, TreeMultipliersConfig, DifficultyCampaignConfig, TreePreflight>? TreeCheck;
    internal TreeMultipliersEngine? TreeEngine;
    internal TreePreflight LastTreeCheck { get; private set; } = new([]);

    internal TreePreflight CheckTrees(TreeMultipliersConfig next, DifficultyCampaignConfig difficulty)
    {
        var current = TreeEngine?.Applied ?? Current.EffectiveTreeMultipliers;
        if (!current.Active && !next.Active && Current.EffectiveTreeMultipliers == next) return new([]);
        var result = TreeCheck?.Invoke(current, next, difficulty) ?? new TreePreflight([new("", "", "incomplete")]);
        var issues = result.Issues.ToList();
        if (next.Active && TreeMultipliersEngine.External) issues.Add(new("", "", "external"));
        if (next.Active && next.Atlas != 1 && !TreeMultipliersEngine.AtlasLoaded)
            issues.Add(new("", "", "atlas_unavailable"));
        return new(issues.ToArray());
    }

    internal bool CheckTreeLifecycle(TreeMultipliersConfig next)
    {
        LastTreeCheck = CheckTrees(next, Current.Difficulty);
        if (!LastTreeCheck.Allowed) _log($"[trees] Unsafe point transition ({LastTreeCheck.Issues.Length} issues).");
        return LastTreeCheck.Allowed;
    }

    internal void RequireTreeBudget(TreeMultipliersConfig next, DifficultyCampaignConfig difficulty)
    {
        var report = CheckTrees(next, difficulty);
        if (!report.Allowed) throw new TreeLockoutException(report);
    }

    TreeMultipliersConfig LoadTreeMultipliers()
    {
        try
        {
            if (File.Exists(TreeMultipliersFilePath))
                return TreeMultipliersConfig.Normalize(JsonSerializer.Deserialize<TreeMultipliersConfig>(
                    File.ReadAllText(TreeMultipliersFilePath), JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"Cannot read tree multipliers ({ex.GetType().Name}).");
        }
        return TreeMultipliersConfig.Default;
    }

    internal bool TrySetTreeMultipliers(TreeMultipliersConfig config, long? version = null)
    {
        var next = TreeMultipliersConfig.Normalize(config);
        lock (_saveLock)
        {
            if (version.HasValue && version != _version) return false;
            // Presets stage every section first. Validate the final combined budget once in ApplyBatch.
            if (_pending == null) RequireTreeBudget(next, Current.Difficulty);
            var previous = Current;
            SaveJson(TreeMultipliersFilePath, next);
            Volatile.Write(ref _snapshot, previous with { TreeMultipliers = next });
            if (_pending == null)
            {
                TreeMultipliersChanged?.Invoke();
                // A module can disappear or an external owner can take the level setting
                // between the first scan and hook installation. Do not acknowledge a stale plan.
                if (TreeEngine is { } engine && engine.Applied != (next.Active ? next : TreeMultipliersConfig.Default))
                {
                    Volatile.Write(ref _snapshot, previous);
                    SaveJson(TreeMultipliersFilePath, previous.EffectiveTreeMultipliers);
                    var failure = LastTreeCheck;
                    if (failure.Allowed)
                        failure = new([new("", "", engine.LevelConflict ? "level_conflict" :
                            TreeMultipliersEngine.External ? "external" : "incomplete")]);
                    throw new TreeLockoutException(failure);
                }
            }
            Interlocked.Increment(ref _version);
        }
        return true;
    }
}
