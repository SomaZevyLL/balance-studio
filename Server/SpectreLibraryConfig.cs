using System.Text.Json;

namespace BalanceStudio;

public sealed record SpectreLibraryConfig
{
    public bool Enabled { get; init; }
    public int Quota { get; init; } = 64;
    internal static readonly SpectreLibraryConfig Default = new();

    internal static SpectreLibraryConfig Normalize(SpectreLibraryConfig? value) =>
        value is null ? Default : value with { Quota = Math.Clamp(value.Quota, 1, 256) };
}

public sealed partial class BalanceStudioState
{
    public static readonly string SpectresFilePath = Path.Combine("data", "mods", "balance-studio-spectres.json");
    internal event Action? SpectresChanged;

    SpectreLibraryConfig LoadSpectres()
    {
        try
        {
            if (File.Exists(SpectresFilePath))
                return SpectreLibraryConfig.Normalize(JsonSerializer.Deserialize<SpectreLibraryConfig>(
                    File.ReadAllText(SpectresFilePath), JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"Cannot read spectre settings ({ex.GetType().Name}).");
        }
        return SpectreLibraryConfig.Default;
    }

    internal bool TrySetSpectres(SpectreLibraryConfig config, long version)
    {
        var next = SpectreLibraryConfig.Normalize(config);
        lock (_saveLock)
        {
            if (_version != version) return false;
            SaveJson(SpectresFilePath, next);
            Volatile.Write(ref _snapshot, _snapshot with { Spectres = next });
            Interlocked.Increment(ref _version);
        }
        SpectresChanged?.Invoke();
        return true;
    }
}
