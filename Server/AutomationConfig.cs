using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record AutomationConfig
{
    public static AutomationConfig Default { get; } = new();
    public const string DefaultCurrency = "Metadata/Items/Currency/CurrencyRerollRare";

    public bool AutoFlask { get; init; }
    public int LifePercent { get; init; } = 50;
    public int ManaPercent { get; init; } = 30;
    public bool Utility { get; init; }
    public bool Quicksilver { get; init; }
    public bool NoLevelReq { get; init; }
    public bool NoAttrReq { get; init; }
    public bool UniqueTracker { get; init; }
    public bool PickupValue { get; init; }
    public bool CurrencyBonus { get; init; }
    public double CurrencyRate { get; init; }
    public string CurrencyId { get; init; } = DefaultCurrency;
    public bool CampaignMaps { get; init; }
    public double MapChance { get; init; }
    public bool Magnet { get; init; }
    public bool Merge { get; init; }
    public int Radius { get; init; } = 32;
    public int Batch { get; init; } = 32;
    public bool DirectAutoGold { get; init; }
    public bool English { get; init; }

    [JsonIgnore] public int ActiveCount =>
        (AutoFlask ? 1 : 0) + (NoLevelReq ? 1 : 0) + (UniqueTracker ? 1 : 0) + (PickupValue ? 1 : 0)
        + (CurrencyBonus && CurrencyRate > 0 ? 1 : 0) + (CampaignMaps && MapChance > 0 ? 1 : 0)
        + (Magnet ? 1 : 0) + (Merge ? 1 : 0);

    public static AutomationConfig Normalize(AutomationConfig? config)
    {
        if (config is not { } c) return Default;
        bool valid = c.CurrencyId is { Length: > 0 and <= 200 } && c.CurrencyId.StartsWith("Metadata/Items/", StringComparison.Ordinal)
            && c.CurrencyId.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '/' or '-' or '_');
        return c with
        {
            LifePercent = Math.Clamp(c.LifePercent, 0, 100),
            ManaPercent = Math.Clamp(c.ManaPercent, 0, 100),
            Radius = Math.Clamp(c.Radius, 1, 80),
            Batch = Math.Clamp(c.Batch, 1, 64),
            CurrencyId = valid ? c.CurrencyId! : DefaultCurrency,
            CurrencyBonus = valid && c.CurrencyBonus,
            CurrencyRate = double.IsFinite(c.CurrencyRate) ? Math.Clamp(c.CurrencyRate, 0, 10) : 0,
            MapChance = double.IsFinite(c.MapChance) ? Math.Clamp(c.MapChance, 0, 100) : 0,
            // The virtual attributes are also consulted for socketed gems. AddGold clamps
            // and updates memory before persistence. Neither contract can isolate the requested change.
            NoAttrReq = false,
            DirectAutoGold = false
        };
    }
}

public sealed partial class BalanceStudioState
{
    public static readonly string AutomationFilePath = Path.Combine("data", "mods", "balance-studio-automation.json");
    internal event Action? AutomationChanged;

    AutomationConfig LoadAutomation()
    {
        if (!File.Exists(AutomationFilePath)) return AutomationConfig.Default;
        try
        {
            var json = File.ReadAllText(AutomationFilePath);
            return string.IsNullOrWhiteSpace(json) ? AutomationConfig.Default
                : AutomationConfig.Normalize(JsonSerializer.Deserialize<AutomationConfig>(json, JsonOptions));
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            _log($"Cannot load automation settings ({ex.GetType().Name}).");
            return AutomationConfig.Default;
        }
    }

    public AutomationConfig SetAutomationConfig(AutomationConfig? config) => TrySetAutomationConfig(config, null)!;

    internal AutomationConfig? TrySetAutomationConfig(AutomationConfig? config, long? version)
    {
        var next = AutomationConfig.Normalize(config);
        lock (_saveLock)
        {
            if (version.HasValue && version != _version) return null;
            SaveJson(AutomationFilePath, next);
            Volatile.Write(ref _snapshot, _snapshot with { Automation = next });
            Interlocked.Increment(ref _version);
        }
        AutomationChanged?.Invoke();
        return next;
    }
}
