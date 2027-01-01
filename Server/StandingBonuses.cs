using System.Runtime.CompilerServices;
using GameServer.Core;

namespace BalanceStudio;

// A subscription owns one immutable generation. Predicates from older generations cannot reactivate.
internal sealed class StandingBonuses : IDisposable
{
    internal static readonly IReadOnlyDictionary<string, uint> Stats = new Dictionary<string, uint>(StringComparer.Ordinal)
    {
        ["life"] = Stat.BaseMaximumLife, ["mana"] = Stat.BaseMaximumMana, ["shield"] = Stat.BaseMaximumEnergyShield,
        ["armour"] = Stat.BasePhysicalDamageReductionRating, ["evasion"] = Stat.BaseEvasionRating,
        ["fire"] = Stat.BaseFireDamageResistancePct, ["cold"] = Stat.BaseColdDamageResistancePct,
        ["lightning"] = Stat.BaseLightningDamageResistancePct, ["chaos"] = Stat.BaseChaosDamageResistancePct,
        ["str"] = Stat.BaseStrength, ["dex"] = Stat.BaseDexterity, ["int"] = Stat.BaseIntelligence
    };

    // A threshold cannot grant any input attribute, even indirectly through a second row.
    internal static bool Valid(StandingBonus b) => b.Stat != null && Stats.ContainsKey(b.Stat)
        && b.ClassRow is >= -1 and <= 6 && b.Value is >= -10000 and <= 10000
        && b.Ascendancy is { Length: <= 96 } && b.Ascendancy.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or ' ')
        && b.Every is >= 1 and <= 10000 && b.Attribute is "" or "str" or "dex" or "int"
        && (b.Attribute == "" || b.Stat is not ("str" or "dex" or "int"));

    internal readonly record struct Inputs(int Class, string? Ascendancy, int Strength, int Dexterity, int Intelligence);
    sealed class State
    {
        internal Inputs Inputs;
        internal object? Token;
    }

    readonly ConditionalWeakTable<Player, State> _players = new();
    readonly StandingBonus[] _rules;
    readonly IDisposable _tick;
    int _disposed;

    internal StandingBonuses(string owner, StandingBonus[] rules)
    {
        _rules = rules;
        _tick = GameEvents.AreaTick.Add(owner, GameEvents.Always(Tick));
    }

    internal static (uint Key, int Value)[] Calculate(StandingBonus[] rows, Inputs inputs)
    {
        var sum = new Dictionary<uint, long>();
        foreach (var row in rows)
        {
            if ((row.ClassRow >= 0 && inputs.Class != row.ClassRow)
                || (row.Ascendancy.Length > 0 && !row.Ascendancy.Equals(inputs.Ascendancy, StringComparison.OrdinalIgnoreCase))) continue;
            int scale = row.Attribute switch
            {
                "str" => Math.Max(0, inputs.Strength) / row.Every,
                "dex" => Math.Max(0, inputs.Dexterity) / row.Every,
                "int" => Math.Max(0, inputs.Intelligence) / row.Every,
                _ => 1
            };
            uint key = Stats[row.Stat];
            sum[key] = sum.GetValueOrDefault(key) + (long)scale * row.Value;
        }
        return [.. sum.Where(x => x.Value != 0).Select(x => (x.Key, (int)Math.Clamp(x.Value, -1000000, 1000000)))];
    }

    internal Task Tick(Player player, double elapsed)
    {
        if (Volatile.Read(ref _disposed) != 0 || player.Closed || player.LeavingArea) return Task.CompletedTask;
        var pools = player.Pools;
        var input = new Inputs(player.Character.ClassRow, player.Character.MainAscendancy.Selection?.Id,
            pools.Strength, pools.Dexterity, pools.Intelligence);
        var state = _players.GetOrCreateValue(player);
        if (state.Token == null || state.Inputs != input) Refresh(player, state, input);
        return Task.CompletedTask;
    }

    void Refresh(Player player, State state, Inputs input)
    {
        var grants = Calculate(_rules, input);
        bool first = state.Token == null;
        var token = new object();
        state.Inputs = input;
        Volatile.Write(ref state.Token, token);
        if (!first || grants.Length != 0)
            Game.GainStandingStats(player, grants, () => Volatile.Read(ref _disposed) == 0
                && ReferenceEquals(Volatile.Read(ref state.Token), token) && !player.Closed);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0) _tick.Dispose();
    }
}
