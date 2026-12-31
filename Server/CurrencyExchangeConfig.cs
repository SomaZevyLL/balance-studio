using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record CurrencyExchangeConfig
{
    public const double MinGoldFeeMultiplier = 0.0;
    public const double MaxGoldFeeMultiplier = 10.0;
    public const int MinOrderSlots = 0;
    public const int MaxOrderSlots = 20;
    public const int VanillaOrderSlots = 10;
    public const double MinSpreadScale = 0.0;
    public const double MaxSpreadScale = 5.0;
    public const double MinVolumeShare = 0.1;
    public const double MaxVolumeShare = 10.0;
    public const double VanillaVolumeShare = 0.1;
    public const int MinOrdersPerDay = 0;
    public const int MaxOrdersPerDay = 500;
    public const int MinQuantityPerOrderLimit = 0;
    public const int MaxQuantityPerOrderLimit = 50_000;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool Enabled { get; init; } = false;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool StrictAllowlist { get; init; } = true;

    public List<string> AllowedItemIds { get; init; } = [];

    public List<string> AllowedPayItemIds { get; init; } = [];

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double GoldFeeMultiplier { get; init; } = 1.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int OrderSlots { get; init; } = 0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double SpreadScale { get; init; } = 1.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double VolumeShare { get; init; } = 1.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double PatientRange { get; init; } = 1;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double PatientSpeed { get; init; } = 1;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int CatchUpHours { get; init; } = 168;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double MaxRateAgeDays { get; init; } = 7;

    bool CustomTiming => PatientRange != 1 || PatientSpeed != 1 || CatchUpHours != 168 || MaxRateAgeDays != 7;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int MaxOrdersPerDayPerAccount { get; init; } = 0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int MaxQuantityPerOrder { get; init; } = 0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool NotifyReasonInChat { get; init; } = true;

    [JsonIgnore]
    public bool AnyActive => Enabled;

    [JsonIgnore]
    public bool HasCustomExchangeOptions =>
        Enabled && (
            Math.Abs(GoldFeeMultiplier - 1.0) > 1e-6
            || OrderSlots > 0
            || Math.Abs(SpreadScale - 1.0) > 1e-6
            || Math.Abs(VolumeShare - 1.0) > 1e-6 || CustomTiming);

    [JsonIgnore]
    public bool HasCustomGoldFee => Enabled && Math.Abs(GoldFeeMultiplier - 1.0) > 1e-6;

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && StrictAllowlist
        && (AllowedItemIds is null || AllowedItemIds.Count == 0)
        && (AllowedPayItemIds is null || AllowedPayItemIds.Count == 0)
        && Math.Abs(GoldFeeMultiplier - 1.0) < 1e-6
        && OrderSlots == 0
        && Math.Abs(SpreadScale - 1.0) < 1e-6
        && Math.Abs(VolumeShare - 1.0) < 1e-6
        && !CustomTiming
        && MaxOrdersPerDayPerAccount == 0
        && MaxQuantityPerOrder == 0
        && NotifyReasonInChat;

    public static CurrencyExchangeConfig Normalize(CurrencyExchangeConfig? cfg)
    {
        if (cfg is null) return new CurrencyExchangeConfig();

        double goldFee = double.IsFinite(cfg.GoldFeeMultiplier)
            ? Math.Round(Math.Clamp(cfg.GoldFeeMultiplier, MinGoldFeeMultiplier, MaxGoldFeeMultiplier), 4)
            : 1.0;
        int slots = Math.Clamp(cfg.OrderSlots, MinOrderSlots, MaxOrderSlots);
        double spread = double.IsFinite(cfg.SpreadScale)
            ? Math.Round(Math.Clamp(cfg.SpreadScale, MinSpreadScale, MaxSpreadScale), 4)
            : 1.0;
        double volume = double.IsFinite(cfg.VolumeShare)
            ? Math.Round(Math.Clamp(cfg.VolumeShare, MinVolumeShare, MaxVolumeShare), 4)
            : 1.0;
        int maxPerDay = Math.Clamp(cfg.MaxOrdersPerDayPerAccount, MinOrdersPerDay, MaxOrdersPerDay);
        int maxQty = Math.Clamp(cfg.MaxQuantityPerOrder, MinQuantityPerOrderLimit, MaxQuantityPerOrderLimit);

        return new CurrencyExchangeConfig
        {
            Enabled = cfg.Enabled,
            StrictAllowlist = cfg.StrictAllowlist,
            AllowedItemIds = NormalizeIdList(cfg.AllowedItemIds),
            AllowedPayItemIds = NormalizeIdList(cfg.AllowedPayItemIds),
            GoldFeeMultiplier = goldFee,
            OrderSlots = slots,
            SpreadScale = spread,
            VolumeShare = volume,
            PatientRange = double.IsFinite(cfg.PatientRange) ? Math.Clamp(cfg.PatientRange, 0, 1) : 1,
            PatientSpeed = double.IsFinite(cfg.PatientSpeed) ? Math.Clamp(cfg.PatientSpeed, 0.01, 100) : 1,
            CatchUpHours = Math.Clamp(cfg.CatchUpHours, 0, 8760),
            MaxRateAgeDays = double.IsFinite(cfg.MaxRateAgeDays) ? Math.Clamp(cfg.MaxRateAgeDays, 0, 365) : 7,
            MaxOrdersPerDayPerAccount = maxPerDay,
            MaxQuantityPerOrder = maxQty,
            NotifyReasonInChat = cfg.NotifyReasonInChat,
        };
    }

    static List<string> NormalizeIdList(List<string>? raw)
    {
        if (raw is null || raw.Count == 0) return [];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var clean = new List<string>(raw.Count);
        foreach (string? entry in raw)
        {
            if (string.IsNullOrWhiteSpace(entry)) continue;
            string trimmed = entry.Trim();
            if (trimmed.Length > 200) continue;
            if (seen.Add(trimmed))
                clean.Add(trimmed);
        }
        return clean;
    }
}
