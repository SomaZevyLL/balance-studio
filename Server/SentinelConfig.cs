using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SentinelConfig
{
    internal static readonly SentinelConfig Default = new();
    internal static bool External => FeatureConflict.Detected("sentinel");
    public bool Enabled { get; init; }
    public int Radius { get; init; } = 40;
    public int Targets { get; init; } = 8;
    public int Seconds { get; init; } = 20;
    public int DamagePct { get; init; }
    public int SpeedPct { get; init; }
    public double Quantity { get; init; } = 1;
    public double Experience { get; init; } = 1;

    internal static SentinelConfig Normalize(SentinelConfig? raw)
    {
        var c = raw ?? Default;
        static double Factor(double n) => double.IsFinite(n) ? Math.Clamp(n, 1, 3) : 1;
        return c with
        {
            Radius = Math.Clamp(c.Radius, 5, 80), Targets = Math.Clamp(c.Targets, 1, 24),
            Seconds = Math.Clamp(c.Seconds, 1, 60), DamagePct = Math.Clamp(c.DamagePct, 0, 100),
            SpeedPct = Math.Clamp(c.SpeedPct, 0, 50), Quantity = Factor(c.Quantity), Experience = Factor(c.Experience)
        };
    }
}

public sealed partial class BalanceStudioState
{
    internal static readonly string SentinelFilePath = Path.Combine("data", "mods", "balance-studio-sentinel.json");
    internal event Action? SentinelChanged;

    T LoadFeature<T>(string path, Func<T?, T> normalize) where T : class
    {
        try
        {
            string? json = File.Exists(path) ? File.ReadAllText(path) : null;
            return normalize(string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<T>(json, JsonOptions));
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _log($"Cannot load {Path.GetFileName(path)} ({ex.GetType().Name}).");
            return normalize(null);
        }
    }

    SentinelConfig LoadSentinel() => LoadFeature<SentinelConfig>(SentinelFilePath, SentinelConfig.Normalize);

    internal bool SetSentinel(SentinelConfig? value, long version) =>
        SaveFeature(SentinelFilePath, SentinelConfig.Normalize(value), version,
            static (s, c) => s with { Sentinel = c }, SentinelChanged);

    bool SaveFeature<T>(string path, T next, long version, Func<BalanceSnapshot, T, BalanceSnapshot> update, Action? notify) where T : class
    {
        lock (_saveLock)
        {
            if (version != _version) return false;
            SaveJson(path, next);
            Volatile.Write(ref _snapshot, update(_snapshot, next));
            Interlocked.Increment(ref _version);
        }
        if (_pending == null) notify?.Invoke();
        return true;
    }
}
