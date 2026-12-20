using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record LabEnchantOrbConfig
{
    public const string TierEternal = "eternal";
    public const string TierMerciless = "merciless";
    public const string TierCruel = "cruel";
    public const string TierNormal = "normal";
    public const string TierAll = "all";

    public const double MinEquippedSkillBias = 1.0;
    public const double MaxEquippedSkillBias = 100.0;
    public const double MinChancePct = 0.0;
    public const double MaxChancePct = 100.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool Enabled { get; init; } = false;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool AllowHelmet { get; init; } = true;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool AllowGloves { get; init; } = true;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool AllowBoots { get; init; } = true;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool AllowBelt { get; init; } = true;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool AllowCorrupted { get; init; } = false;

    public string TierMode { get; init; } = TierEternal;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool PreventRepeatCurrentEnchant { get; init; } = true;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double EquippedSkillBiasMultiplier { get; init; } = 1.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool DropFromLabBosses { get; init; } = true;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double LabBossDropChancePct { get; init; } = 100.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool DropFromLabChests { get; init; } = true;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double LabChestDropChancePct { get; init; } = 20.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double GlobalDropChancePct { get; init; } = 0.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool AnnounceRollInChat { get; init; } = true;

    [JsonIgnore]
    public bool AnyActive => Enabled;

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && AllowHelmet
        && AllowGloves
        && AllowBoots
        && AllowBelt
        && !AllowCorrupted
        && string.Equals(TierMode, TierEternal, StringComparison.OrdinalIgnoreCase)
        && PreventRepeatCurrentEnchant
        && Math.Abs(EquippedSkillBiasMultiplier - 1.0) < 1e-6
        && DropFromLabBosses
        && Math.Abs(LabBossDropChancePct - 100.0) < 1e-6
        && DropFromLabChests
        && Math.Abs(LabChestDropChancePct - 20.0) < 1e-6
        && Math.Abs(GlobalDropChancePct) < 1e-6
        && AnnounceRollInChat;

    public static string NormalizeTierMode(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return TierEternal;
        return raw.Trim().ToLowerInvariant() switch
        {
            TierEternal => TierEternal,
            TierMerciless => TierMerciless,
            TierCruel => TierCruel,
            TierNormal => TierNormal,
            TierAll => TierAll,
            _ => TierEternal,
        };
    }

    public static LabEnchantOrbConfig Normalize(LabEnchantOrbConfig? cfg)
    {
        if (cfg is null) return new LabEnchantOrbConfig();

        double skillBias = double.IsFinite(cfg.EquippedSkillBiasMultiplier)
            ? Math.Round(Math.Clamp(cfg.EquippedSkillBiasMultiplier, MinEquippedSkillBias, MaxEquippedSkillBias), 4)
            : 1.0;
        double bossPct = double.IsFinite(cfg.LabBossDropChancePct)
            ? Math.Round(Math.Clamp(cfg.LabBossDropChancePct, MinChancePct, MaxChancePct), 4)
            : 100.0;
        double chestPct = double.IsFinite(cfg.LabChestDropChancePct)
            ? Math.Round(Math.Clamp(cfg.LabChestDropChancePct, MinChancePct, MaxChancePct), 4)
            : 20.0;
        double globalPct = double.IsFinite(cfg.GlobalDropChancePct)
            ? Math.Round(Math.Clamp(cfg.GlobalDropChancePct, MinChancePct, MaxChancePct), 4)
            : 0.0;

        return new LabEnchantOrbConfig
        {
            Enabled = cfg.Enabled,
            AllowHelmet = cfg.AllowHelmet,
            AllowGloves = cfg.AllowGloves,
            AllowBoots = cfg.AllowBoots,
            AllowBelt = cfg.AllowBelt,
            AllowCorrupted = cfg.AllowCorrupted,
            TierMode = NormalizeTierMode(cfg.TierMode),
            PreventRepeatCurrentEnchant = cfg.PreventRepeatCurrentEnchant,
            EquippedSkillBiasMultiplier = skillBias,
            DropFromLabBosses = cfg.DropFromLabBosses,
            LabBossDropChancePct = bossPct,
            DropFromLabChests = cfg.DropFromLabChests,
            LabChestDropChancePct = chestPct,
            GlobalDropChancePct = globalPct,
            AnnounceRollInChat = cfg.AnnounceRollInChat,
        };
    }
}
