using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record TargetedDropsConfig
{
    internal static readonly TargetedDropsConfig Default = new();
    internal static bool External => Program.ServerMods.IsLoaded("legacydrops");

    public bool BlightEnabled { get; init; }
    public Dictionary<string, double> BlightMultipliers { get; init; } = new(StringComparer.Ordinal);
    public bool RottingEnabled { get; init; }
    public double RottingChancePct { get; init; }
    public bool BossesEnabled { get; init; }
    public Dictionary<string, double> BossChances { get; init; } = new(StringComparer.Ordinal);
    public bool ShippingEnabled { get; init; }
    public double AllianceChancePct { get; init; }
    public double TaleChancePct { get; init; }
    public double MasterworkChancePct { get; init; }

    [JsonIgnore] public bool BlightActive => BlightEnabled && BlightMultipliers.Count != 0;
    [JsonIgnore] public bool RottingActive => RottingEnabled && RottingChancePct > 0;
    // Normalization keeps only positive chances and known, supported pairs.
    [JsonIgnore] public bool BossesActive => BossesEnabled && BossChances.Count != 0;
    [JsonIgnore] public bool ShippingActive => ShippingEnabled
        && (AllianceChancePct > 0 || TaleChancePct > 0 || MasterworkChancePct > 0);

    internal int ActiveCount => (BlightActive ? BlightMultipliers.Count : 0) + (RottingActive ? 1 : 0)
        + (BossesActive ? BossChances.Count : 0) + (ShippingEnabled ?
            (AllianceChancePct > 0 ? 1 : 0) + (TaleChancePct > 0 ? 1 : 0) + (MasterworkChancePct > 0 ? 1 : 0) : 0);

    internal static TargetedDropsConfig Normalize(TargetedDropsConfig? source)
    {
        if (source == null) return Default;
        static double Number(double value, double max = 100) =>
            double.IsFinite(value) && value >= 0 && value <= max ? value : throw new InvalidDataException("invalid");
        var blight = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var (key, value) in source.BlightMultipliers ?? [])
        {
            if (!BlightDrops.Known(key)) throw new InvalidDataException("invalid");
            blight.Add(key, Math.Round(Number(value, 20), 3, MidpointRounding.AwayFromZero));
        }
        var bosses = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var (key, value) in source.BossChances ?? [])
        {
            if (!LegacyBossDrops.Allowed(key)) throw new InvalidDataException("invalid");
            if (Number(value) > 0) bosses.Add(key, value);
        }
        return source with
        {
            BlightMultipliers = blight, BossChances = bosses,
            RottingChancePct = Number(source.RottingChancePct),
            AllianceChancePct = Number(source.AllianceChancePct), TaleChancePct = Number(source.TaleChancePct),
            MasterworkChancePct = Number(source.MasterworkChancePct)
        };
    }
}

public sealed partial class BalanceStudioState
{
    internal static readonly string TargetedFilePath = Path.Combine("data", "mods", "balance-studio-targeted-drops.json");

    TargetedDropsConfig LoadTargeted()
    {
        if (!File.Exists(TargetedFilePath)) return TargetedDropsConfig.Default;
        try
        {
            string json = File.ReadAllText(TargetedFilePath);
            return string.IsNullOrWhiteSpace(json) ? TargetedDropsConfig.Default
                : TargetedDropsConfig.Normalize(JsonSerializer.Deserialize<TargetedDropsConfig>(json, JsonOptions));
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _log($"Cannot load targeted drops ({ex.GetType().Name}).");
            return TargetedDropsConfig.Default;
        }
    }

    internal bool SetTargeted(TargetedDropsConfig? value, long? version = null)
    {
        var next = TargetedDropsConfig.Normalize(value);
        lock (_saveLock)
        {
            if (version.HasValue && version != _version) return false;
            SaveJson(TargetedFilePath, next);
            Volatile.Write(ref _snapshot, _snapshot with { Targeted = next });
            Interlocked.Increment(ref _version);
        }
        return true;
    }
}
