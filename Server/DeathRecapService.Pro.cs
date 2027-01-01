using GameServer.Core.World;

namespace BalanceStudio;

// Private history only. The public breakdown and timeline retain their packet semantics.
public readonly record struct DeathAmounts(long Physical, long Fire, long Cold, long Lightning, long Chaos)
{
    public long Total => Physical + Fire + Cold + Lightning + Chaos;

    public static DeathAmounts operator +(DeathAmounts a, DeathAmounts b) =>
        new(a.Physical + b.Physical, a.Fire + b.Fire, a.Cold + b.Cold, a.Lightning + b.Lightning, a.Chaos + b.Chaos);

    public DeathAmounts MitigatedBy(DeathAmounts taken) =>
        new(Math.Max(0, Physical - taken.Physical), Math.Max(0, Fire - taken.Fire), Math.Max(0, Cold - taken.Cold),
            Math.Max(0, Lightning - taken.Lightning), Math.Max(0, Chaos - taken.Chaos));
}

public sealed record DeathAttacker(string Source, int Hits, long Damage);
public sealed record DeathAilments(double Scorch, double Brittle, double Sap, bool Ignite, double IgniteMagnitude,
    bool Bleed, double BleedDps, int Poisons, double PoisonDps, int CorruptedBlood, double CorruptedBloodDps,
    bool Decay, bool Blind, int BlindPenalty, IReadOnlyList<string> Debuffs);
public sealed record DeathRecapPro(DeathAmounts Incoming, DeathAmounts Taken, DeathAmounts Mitigated,
    DeathAmounts Dot, long Unknown, IReadOnlyList<DeathAttacker> TopAttackers, double BurstSeconds, DeathAilments Ailments);

public sealed partial class DeathRecapService
{
    // Round cumulative shares instead of rounding each type independently. This preserves
    // the paid integer damage even for fractional packet weights and very small hits.
    internal static DeathAmounts AllocateTaken(DamagePacket? packet, long damage)
    {
        if (packet is null || damage <= 0) return default;
        double Weight(DamageType type)
        {
            double value = packet[type].Average;
            return double.IsFinite(value) && value > 0 ? value : 0;
        }
        double p = Weight(DamageType.Physical), f = p + Weight(DamageType.Fire),
            c = f + Weight(DamageType.Cold), l = c + Weight(DamageType.Lightning),
            total = l + Weight(DamageType.Chaos);
        if (total <= 0 || !double.IsFinite(total)) return default;
        long Share(double cumulative) => (long)Math.Round(damage * (cumulative / total));
        long phys = Share(p), fire = Share(f), cold = Share(c), light = Share(l);
        return new(phys, fire - phys, cold - fire, light - cold, damage - light);
    }

    internal readonly record struct LiveAilments(double Scorch, double Brittle, double Sap, double IgniteMagnitude,
        double BleedDps, double PoisonDps, int CorruptedBlood, double CorruptedBloodDps, bool Decay,
        bool Blind, int BlindPenalty, IReadOnlyList<Game.PlayerDebuff>? Debuffs)
    {
        static double Positive(double value) => double.IsFinite(value) && value > 0 ? value : 0;

        public static LiveAilments Capture(Player player, double now)
        {
            double Alternate(Game.AlternateKind kind) => Positive(player.RuleAilments.Magnitude((int)kind, now));
            var captured = new LiveAilments(
                Alternate(Game.AlternateKind.Scorch), Alternate(Game.AlternateKind.Brittle), Alternate(Game.AlternateKind.Sap),
                Positive(player.ElementalAilments.Magnitude(PlayerElementalAilments.Kind.Ignite, now)),
                Positive(player.IncomingAilments.BleedPerSecond(now)), Positive(player.IncomingAilments.PoisonPerSecond(now)),
                0, 0, false, false, 0, null);
            try
            {
                var blood = Game.PlayerCorruptedBloodInfo(player, now);
                var blind = Game.PlayerBlindInfo(player);
                return captured with
                {
                    CorruptedBlood = blood.Stacks, CorruptedBloodDps = Positive(blood.Dps),
                    Decay = Game.PlayerDecayInfo(player, now).Active,
                    Blind = blind.Until > now, BlindPenalty = blind.Less,
                    Debuffs = Game.ActivePlayerDebuffs(player, now)
                };
            }
            catch (TypeInitializationException) { return captured; } // Standalone host without Game.
        }

        public DeathAilments Describe(bool ignite, bool bleed, int poisons) =>
            new(Scorch, Brittle, Sap, ignite, IgniteMagnitude, bleed, BleedDps, poisons, PoisonDps, CorruptedBlood,
                CorruptedBloodDps, Decay, Blind, BlindPenalty,
                [.. (Debuffs ?? []).Select(d => RowEffect(d.Row)?.Name ?? $"#{d.Row}")
                    .Distinct(StringComparer.Ordinal).Take(PlayerDamageRing.MaxCapturedBuffs)]);
    }

    internal DeathRecapEntry? LastForOwner(Player player)
    {
        if (player.Character is not { } character || string.IsNullOrWhiteSpace(character.Account)
            || string.IsNullOrWhiteSpace(character.Name) || string.IsNullOrWhiteSpace(character.League)) return null;
        string account = character.Account.Trim(), name = ResolveCharacter(player), league = character.League.Trim();
        lock (_gate)
            return _entries.FirstOrDefault(e => string.Equals(e.Account, account, StringComparison.Ordinal)
                && string.Equals(e.Character, name, StringComparison.Ordinal)
                && string.Equals(e.League, league, StringComparison.Ordinal));
    }

    async Task TellRecap(Player player, string[] args)
    {
        if (!_config.Enabled || Volatile.Read(ref _disposed) != 0 || player.Closed
            || Program.ServerMods.IsLoaded("deathrecap")) return;
        bool ru = _config.ChatLanguage == "ru";
        var entry = LastForOwner(player);
        var recipient = Program.PlayerOf(player);
        if (entry is null)
        {
            await recipient.Tell(ru ? "Нет записей о смерти этого персонажа." : "No deaths recorded for this character.");
            return;
        }
        var pro = entry.Pro;
        string line = ru ? $"Урон за окно {entry.TotalDamageTaken}" : $"Window damage {entry.TotalDamageTaken}";
        if (pro is not null)
            line += ru ? $" · Удары {pro.Taken.Total} · DoT {pro.Dot.Total} · Интервал {pro.BurstSeconds:0.###} с"
                       : $" · Hits {pro.Taken.Total} · DoT {pro.Dot.Total} · Burst {pro.BurstSeconds:0.###}s";
        await recipient.Tell(line);
        if (pro?.TopAttackers is not { } sources) return;
        foreach (var attacker in sources.Take(4))
        {
            if (player.Closed || !_config.Enabled || Volatile.Read(ref _disposed) != 0
                || !ReferenceEquals(entry, LastForOwner(player))) return;
            string name = CleanSingleLineText(attacker.Source);
            if (name.Length > 96) name = name[..95] + "…";
            await recipient.Tell($"{name} ×{attacker.Hits} · {attacker.Damage}");
        }
    }
}
