using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record SmartIdentifyWeights
{
    public const int MinWeight = 0;
    public const int MaxWeight = 100;

    public int Life { get; init; } = 10;
    public int EnergyShield { get; init; } = 4;
    public int Defences { get; init; } = 3;
    public int ElementalRes { get; init; } = 8;
    public int ChaosRes { get; init; } = 7;
    public int SpellSuppression { get; init; } = 8;
    public int Attributes { get; init; } = 3;
    public int MovementSpeed { get; init; } = 12;
    public int WeaponDps { get; init; } = 8;
    public int SpellDamage { get; init; } = 6;
    public int AttackCastSpeed { get; init; } = 8;
    public int Crit { get; init; } = 6;
    public int GemLevels { get; init; } = 25;
    public int Rarity { get; init; } = 2;

    public static SmartIdentifyWeights Normalize(SmartIdentifyWeights? w)
    {
        if (w is null) return new SmartIdentifyWeights();
        return new SmartIdentifyWeights
        {
            Life = Math.Clamp(w.Life, MinWeight, MaxWeight),
            EnergyShield = Math.Clamp(w.EnergyShield, MinWeight, MaxWeight),
            Defences = Math.Clamp(w.Defences, MinWeight, MaxWeight),
            ElementalRes = Math.Clamp(w.ElementalRes, MinWeight, MaxWeight),
            ChaosRes = Math.Clamp(w.ChaosRes, MinWeight, MaxWeight),
            SpellSuppression = Math.Clamp(w.SpellSuppression, MinWeight, MaxWeight),
            Attributes = Math.Clamp(w.Attributes, MinWeight, MaxWeight),
            MovementSpeed = Math.Clamp(w.MovementSpeed, MinWeight, MaxWeight),
            WeaponDps = Math.Clamp(w.WeaponDps, MinWeight, MaxWeight),
            SpellDamage = Math.Clamp(w.SpellDamage, MinWeight, MaxWeight),
            AttackCastSpeed = Math.Clamp(w.AttackCastSpeed, MinWeight, MaxWeight),
            Crit = Math.Clamp(w.Crit, MinWeight, MaxWeight),
            GemLevels = Math.Clamp(w.GemLevels, MinWeight, MaxWeight),
            Rarity = Math.Clamp(w.Rarity, MinWeight, MaxWeight),
        };
    }

    public static SmartIdentifyWeights PresetBalanced() => new();

    public static SmartIdentifyWeights PresetLifeAttack() => new()
    {
        Life = 12,
        EnergyShield = 0,
        Defences = 4,
        ElementalRes = 8,
        ChaosRes = 6,
        SpellSuppression = 10,
        Attributes = 4,
        MovementSpeed = 12,
        WeaponDps = 18,
        SpellDamage = 0,
        AttackCastSpeed = 12,
        Crit = 10,
        GemLevels = 6,
        Rarity = 1,
    };

    public static SmartIdentifyWeights PresetLifeCaster() => new()
    {
        Life = 12,
        EnergyShield = 2,
        Defences = 3,
        ElementalRes = 8,
        ChaosRes = 6,
        SpellSuppression = 10,
        Attributes = 3,
        MovementSpeed = 12,
        WeaponDps = 0,
        SpellDamage = 16,
        AttackCastSpeed = 12,
        Crit = 9,
        GemLevels = 30,
        Rarity = 1,
    };

    public static SmartIdentifyWeights PresetEnergyShield() => new()
    {
        Life = 0,
        EnergyShield = 18,
        Defences = 1,
        ElementalRes = 8,
        ChaosRes = 10,
        SpellSuppression = 4,
        Attributes = 4,
        MovementSpeed = 12,
        WeaponDps = 0,
        SpellDamage = 14,
        AttackCastSpeed = 10,
        Crit = 8,
        GemLevels = 28,
        Rarity = 1,
    };
}

public sealed record SmartIdentifyConfig
{
    public const int MinAreaLevelLimit = 0;
    public const int MaxAreaLevelLimit = 100;
    public const int DefaultMinAreaLevel = 1;

    public const int MinUpgradePctLimit = 0;
    public const int MaxUpgradePctLimit = 100;
    public const int DefaultMinUpgradePct = 5;

    public bool Enabled { get; init; } = false;
    public bool IdentifyRare { get; init; } = true;
    public bool IdentifyMagic { get; init; } = false;
    public bool IdentifyUnique { get; init; }
    public bool EnableScoreCommand { get; init; }
    public int MinAreaLevel { get; init; } = DefaultMinAreaLevel;
    public int MinUpgradePct { get; init; } = DefaultMinUpgradePct;
    public bool IdentifyIfSlotEmpty { get; init; } = true;
    public bool CompareUniqueEquipped { get; init; } = false;
    public SmartIdentifyWeights Weights { get; init; } = new();

    [JsonIgnore]
    public bool IsEmpty => !Enabled;

    [JsonIgnore]
    public int ActiveCount => Enabled ? 1 + (IdentifyUnique ? 1 : 0) + (EnableScoreCommand ? 1 : 0) : 0;

    public static SmartIdentifyConfig Normalize(SmartIdentifyConfig? cfg)
    {
        if (cfg is null) return new SmartIdentifyConfig();
        return new SmartIdentifyConfig
        {
            Enabled = cfg.Enabled,
            IdentifyRare = cfg.IdentifyRare,
            IdentifyMagic = cfg.IdentifyMagic,
            IdentifyUnique = cfg.IdentifyUnique,
            EnableScoreCommand = cfg.EnableScoreCommand,
            MinAreaLevel = Math.Clamp(cfg.MinAreaLevel, MinAreaLevelLimit, MaxAreaLevelLimit),
            MinUpgradePct = Math.Clamp(cfg.MinUpgradePct, MinUpgradePctLimit, MaxUpgradePctLimit),
            IdentifyIfSlotEmpty = cfg.IdentifyIfSlotEmpty,
            CompareUniqueEquipped = cfg.CompareUniqueEquipped,
            Weights = SmartIdentifyWeights.Normalize(cfg.Weights),
        };
    }
}
