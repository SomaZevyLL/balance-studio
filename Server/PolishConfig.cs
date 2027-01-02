using System.Text.Json.Serialization;

namespace BalanceStudio;

// Private rules shared by the loot, Settlers, combat and cosmetics editors.
public sealed record PolishConfig
{
    public static PolishConfig Default { get; } = new();

    public bool RarityEnabled { get; init; }
    public double CurrencyEffect { get; init; }
    public double DivinationCardsEffect { get; init; }
    public double UniquesEffect { get; init; }
    public int UniqueModifierBiasPct { get; init; }
    public int BaseDefenceBiasPct { get; init; }
    public int Voices1 { get; init; }
    public int Voices3 { get; init; }
    public int Voices5 { get; init; }
    public int Voices7 { get; init; }

    public bool ShippingEnabled { get; init; }
    public double ShippingCurrency { get; init; } = 1;
    public double ShippingTattoos { get; init; } = 1;
    public double ShippingEquipment { get; init; } = 1;
    public double ShippingUniques { get; init; } = 1;

    public bool CooldownsEnabled { get; init; }
    public double CastOnCriticalStrike { get; init; } = 1;
    public double CastOnMeleeKill { get; init; } = 1;
    public double CastWhenDamageTaken { get; init; } = 1;
    public double CastWhenStunned { get; init; } = 1;
    public double CastOnWardBreak { get; init; } = 1;
    public double Spellslinger { get; init; } = 1;
    public double MarkOnHit { get; init; } = 1;
    public double ManaforgedArrows { get; init; } = 1;
    public double IntuitiveLink { get; init; } = 1;
    public double Autoexertion { get; init; } = 1;
    public double Snipe { get; init; } = 1;
    public double ItemTriggers { get; init; } = 1;
    public double CwcMultiplier { get; init; } = 1;
    public double RetaliationMultiplier { get; init; } = 1;

    public bool ChainIgnites { get; init; }
    public bool ChainElementalAilments { get; init; }
    public bool Shotgunning { get; init; }
    public bool FireballReturnExplosion { get; init; }
    public bool SentinelOfRadiance { get; init; }
    public bool GolemBuffEffect { get; init; }
    public bool Trickster { get; init; }
    public bool DoubleFoulbornBereksRespite { get; init; }
    public bool UnlockCurrencyOrbEffects { get; init; }

    [JsonIgnore] public bool RarityActive => RarityEnabled && (CurrencyEffect != 0 || DivinationCardsEffect != 0 || UniquesEffect != 0);
    [JsonIgnore] public bool ShippingActive => ShippingEnabled &&
        (ShippingCurrency != 1 || ShippingTattoos != 1 || ShippingEquipment != 1 || ShippingUniques != 1);
    [JsonIgnore] public bool VoicesActive => Voices1 + Voices3 + Voices5 + Voices7 > 0;
    [JsonIgnore] public bool RollBiasActive => UniqueModifierBiasPct != 0 || BaseDefenceBiasPct != 0;
    [JsonIgnore] public bool TriggerActive => CooldownsEnabled &&
        (CastOnCriticalStrike != 1 || CastOnMeleeKill != 1 || CastWhenDamageTaken != 1 || CastWhenStunned != 1
        || CastOnWardBreak != 1 || Spellslinger != 1 || MarkOnHit != 1 || ManaforgedArrows != 1
        || IntuitiveLink != 1 || Autoexertion != 1 || Snipe != 1 || ItemTriggers != 1);
    [JsonIgnore] public bool CooldownsActive => TriggerActive || CooldownsEnabled && (CwcMultiplier != 1 || RetaliationMultiplier != 1);
    [JsonIgnore] public bool CombatActive => CooldownsActive || ChainIgnites || ChainElementalAilments
        || Shotgunning || FireballReturnExplosion || SentinelOfRadiance || GolemBuffEffect || Trickster
        || DoubleFoulbornBereksRespite || UnlockCurrencyOrbEffects;
    [JsonIgnore] public bool LootActive => RarityActive || RollBiasActive || VoicesActive || ShippingActive;
    [JsonIgnore] public bool AnyActive => CombatActive || LootActive;
    [JsonIgnore] public int ActiveCount =>
        (RarityActive ? 1 : 0) + (ShippingActive ? 1 : 0) + (VoicesActive ? 1 : 0)
        + (UniqueModifierBiasPct != 0 ? 1 : 0) + (BaseDefenceBiasPct != 0 ? 1 : 0)
        + (CooldownsActive ? 1 : 0) + (ChainIgnites ? 1 : 0) + (ChainElementalAilments ? 1 : 0)
        + (Shotgunning ? 1 : 0) + (FireballReturnExplosion ? 1 : 0) + (SentinelOfRadiance ? 1 : 0)
        + (GolemBuffEffect ? 1 : 0) + (Trickster ? 1 : 0) + (DoubleFoulbornBereksRespite ? 1 : 0)
        + (UnlockCurrencyOrbEffects ? 1 : 0);

    public static PolishConfig Normalize(PolishConfig? c)
    {
        if (c is null) return Default;
        static double Limit(double value, double neutral, double max) =>
            double.IsFinite(value) ? Math.Clamp(value, 0, max) : neutral;
        return c with
        {
            CurrencyEffect = Limit(c.CurrencyEffect, 0, 5),
            DivinationCardsEffect = Limit(c.DivinationCardsEffect, 0, 5),
            UniquesEffect = Limit(c.UniquesEffect, 0, 5),
            UniqueModifierBiasPct = Math.Clamp(c.UniqueModifierBiasPct, -100, 100),
            BaseDefenceBiasPct = Math.Clamp(c.BaseDefenceBiasPct, -100, 100),
            Voices1 = Math.Clamp(c.Voices1, 0, 1_000_000),
            Voices3 = Math.Clamp(c.Voices3, 0, 1_000_000),
            Voices5 = Math.Clamp(c.Voices5, 0, 1_000_000),
            Voices7 = Math.Clamp(c.Voices7, 0, 1_000_000),
            ShippingCurrency = Limit(c.ShippingCurrency, 1, 10),
            ShippingTattoos = Limit(c.ShippingTattoos, 1, 10),
            ShippingEquipment = Limit(c.ShippingEquipment, 1, 10),
            ShippingUniques = Limit(c.ShippingUniques, 1, 10),
            CastOnCriticalStrike = Limit(c.CastOnCriticalStrike, 1, 5),
            CastOnMeleeKill = Limit(c.CastOnMeleeKill, 1, 5),
            CastWhenDamageTaken = Limit(c.CastWhenDamageTaken, 1, 5),
            CastWhenStunned = Limit(c.CastWhenStunned, 1, 5),
            CastOnWardBreak = Limit(c.CastOnWardBreak, 1, 5),
            Spellslinger = Limit(c.Spellslinger, 1, 5),
            MarkOnHit = Limit(c.MarkOnHit, 1, 5),
            ManaforgedArrows = Limit(c.ManaforgedArrows, 1, 5),
            IntuitiveLink = Limit(c.IntuitiveLink, 1, 5),
            Autoexertion = Limit(c.Autoexertion, 1, 5),
            Snipe = Limit(c.Snipe, 1, 5),
            ItemTriggers = Limit(c.ItemTriggers, 1, 5),
            CwcMultiplier = Limit(c.CwcMultiplier, 1, 5),
            RetaliationMultiplier = Limit(c.RetaliationMultiplier, 1, 5),
        };
    }
}

public sealed partial class BalanceStudioState
{
    internal static readonly string PolishFilePath = Path.Combine("data", "mods", "balance-studio-polish.json");
    internal event Action? PolishChanged;
    PolishConfig LoadPolish() => LoadFeature<PolishConfig>(PolishFilePath, PolishConfig.Normalize);
    internal bool SetPolish(PolishConfig? value, long version) =>
        SaveFeature(PolishFilePath, PolishConfig.Normalize(value), version, static (snap, cfg) => snap with { Polish = cfg }, PolishChanged);
}
