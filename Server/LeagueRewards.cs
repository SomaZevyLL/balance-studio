using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class LeagueMechanicsEngine
{
    internal sealed class ShrineDedup
    {
        public InstanceState? Instance;
        public double LastAt = double.NegativeInfinity;
        public bool ExpectSecondary;
    }

    readonly ConditionalWeakTable<Player, ShrineDedup> _shrineDedup = new();

    /// <summary>
    /// When MapShrinesGrantARandomAdditionalEffect is active, ShrineManager calls Grant(..., mapGranted: true)
    /// twice back-to-back for the same shrine click, firing ShrineBuffGranted twice. Skip the immediate
    /// secondary callback so shrine_extra_effects grants N extra effects instead of 2*N.
    /// </summary>
    internal static bool ShouldTriggerShrineExtra(ShrineDedup guard, InstanceState? instance, double now, bool hasNativeExtra)
    {
        lock (guard)
        {
            if (guard.ExpectSecondary && ReferenceEquals(guard.Instance, instance)
                && now >= guard.LastAt && now - guard.LastAt < 0.25)
            {
                guard.ExpectSecondary = false;
                return false;
            }
            guard.Instance = instance;
            guard.LastAt = now;
            guard.ExpectSecondary = hasNativeExtra;
            return true;
        }
    }

    // These two stats exist in Stats.dat, but 3.29 only consumes the boolean
    // random shrine stat and does not award Azurite for the vein chance stat.
    async Task OnShrineGranted(Player player, ushort buff, IReadOnlyList<(uint Key, int Value)> _, double seconds)
    {
        if (!_state.Current.Leagues.AnyActive || player.Closed || seconds <= 0 || !Eligible(player)) return;
        var mods = Game.MapModsOf(player);
        int count = Math.Clamp(mods?.Get(Stat.MapShrinesHaveXAdditionalEffects) ?? 0, 0, 5);
        if (count == 0) return;
        var source = ShrineCatalog.Standard.FirstOrDefault(s => s.BuffRow == buff);
        if (source is null || source.Lesser || source.PvPOnly) return;

        bool hasNativeExtra = (mods?.Get(Stat.MapShrinesGrantARandomAdditionalEffect) ?? 0) > 0;
        double now = Game.AreaTime(player);
        if (!ShouldTriggerShrineExtra(_shrineDedup.GetOrCreateValue(player), player.Instance, now, hasNativeExtra))
            return;

        // Shrines is an optional module. Use its public grant path (mapGranted=false
        // for random grants, so it cannot recursively trigger this subscriber).
        const string ns = "GameServer.Modules.Shrines.";
        var manager = AppDomain.CurrentDomain.GetAssemblies().Reverse()
            .Select(a => a.GetType(ns + "ShrineManager")).FirstOrDefault(type => type is not null);
        if (manager?.Assembly.GetType(ns + "ShrineContext") is not { } context
            || manager.GetMethod("GrantRandomShrine", [typeof(Player), typeof(IReadOnlyList<ShrineCatalog.ShrineDefinition>),
                typeof(int), context]) is not { } grant) return;
        var ctx = Activator.CreateInstance(context, player, now);
        var pool = ShrineCatalog.Standard.Where(s => s.BuffRow != buff && !s.Lesser && !s.PvPOnly)
            .DistinctBy(s => s.BuffRow).ToList();
        while (count-- > 0 && pool.Count > 0 && !player.Closed && !player.LeavingArea)
        {
            int index = Game.AreaRng(player).Next(pool.Count);
            var chosen = pool[index];
            pool.RemoveAt(index);
            if (grant.Invoke(null, [player, new[] { chosen }, Math.Max(1, source.Duration), ctx]) is Task task)
                await task;
        }
    }

    static readonly string[] Deposits = ["delve.sulphite.mined.0", "delve.sulphite.mined.1", "delve.sulphite.mined.2"];
    readonly ConditionalWeakTable<InstanceState, ConditionalWeakTable<AccountStash, Veins>> _veins = new();

    static int Mined(InstanceState instance)
    {
        int mask = 0;
        for (int n = 0; n < Deposits.Length; n++)
            if (instance.HasState(Deposits[n])) mask |= 1 << n;
        return mask;
    }

    internal sealed class Veins(int mask, int balance)
    {
        int _mask = mask;
        int _balance = balance;
        public int Check(int now, int amount)
        {
            int gain = (now & ~_mask) != 0 ? Math.Max(0, amount - _balance) : 0;
            _mask |= now;
            _balance = amount;
            return gain;
        }
    }

    internal static string? AddAzurite(string? text, int gain, out uint total)
    {
        total = 0;
        if (gain <= 0) return null;
        var obj = text is null ? new JsonObject() : JsonNode.Parse(text) as JsonObject;
        if (obj is null) return null;
        string key = obj.Select(k => k.Key).FirstOrDefault(k => k.Equals("Azurite", StringComparison.OrdinalIgnoreCase)) ?? "Azurite";
        if (obj[key] is not null && (obj[key] is not JsonValue value || !value.TryGetValue<uint>(out _))) return null;
        uint prior = obj[key]?.GetValue<uint>() ?? 0;
        total = (uint)Math.Min((long)prior + gain, uint.MaxValue);
        if (total == prior) return null;
        obj[key] = total;
        return obj.ToJsonString();
    }

    // There is no direct mining event. Require both a newly mined deposit on this
    // instance and an actual account credit. Never award on a pure balance change,
    // ore substitution, a full tank, an old deposit or a second character on the account.
    Func<Player, double, Task>? WatchSulphite(Player player)
    {
        if (!_state.Current.Leagues.AnyActive || !Eligible(player) || player.Instance is not { } area
            || Game.MapModsOf(player) is not { } mods) return null;
        int chance = Math.Clamp(mods.Get(Stat.MapSulphiteVeinsAlsoGrantSameAmountOfAzuriteChancePct), 0, 100);
        if (chance == 0 || Mined(area) == 7) return null;
        var stash = Game.PersonalStashOf(player);
        int Balance() => ushort.TryParse(stash.ModuleData("delve.sulphite"), out ushort v) ? v : 0;
        var tracker = _veins.GetOrCreateValue(area).GetValue(stash, _ => new Veins(Mined(area), Balance()));
        // A returning player may have earned Sulphite elsewhere while the map was empty.
        lock (tracker) tracker.Check(Mined(area), Balance());
        bool done = false;
        return async (p, now) =>
        {
            if (done || p.Closed || p.LeavingArea || p.Instance != area || Volatile.Read(ref _disposed) != 0) return;
            int mined = Mined(area);
            done = mined == 7;
            int gain;
            lock (tracker) gain = tracker.Check(mined, Balance());
            if (gain <= 0 || !_state.Current.Leagues.AnyActive || Game.AreaRng(p).Next(100) >= chance) return;
            uint total = 0;
            try
            {
                if (stash.ChangeModuleData("delve", text => AddAzurite(text, gain, out total)))
                    await Program.PlayerOf(p).Send(InstanceDelve.AzuriteChanged(total), "Balance Studio: vein Azurite");
            }
            catch (JsonException e) { _log($"[leagues] Could not read Delve progress: {e.Message}"); }
        };
    }
}
