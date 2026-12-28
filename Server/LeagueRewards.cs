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

    // Shared local adapter for Shrines (optional module). Resolves fresh on each call
    // so module hot-reload never keeps a stale Type. mapGranted=false prevents recursion.
    static async Task<bool> InvokeGrantRandomShrineAsync(
        Player player,
        IReadOnlyList<ShrineCatalog.ShrineDefinition> pool,
        int durationSeconds,
        double now)
    {
        if (pool.Count == 0 || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return false;
        if (!ShrineMixEngine.TryResolveGrantMethod(out var grant, out var contextType)
            || grant is null || contextType is null)
            return false;
        var ctx = Activator.CreateInstance(contextType, player, now);
        if (grant.Invoke(null, [player, pool, Math.Max(1, durationSeconds), ctx]) is Task task)
            await task;
        return true;
    }

    // These two stats exist in Stats.dat, but 3.29 only consumes the boolean
    // random shrine stat and does not award Azurite for the vein chance stat.
    async Task OnShrineGranted(Player player, ushort buff, IReadOnlyList<(uint Key, int Value)> _, double seconds)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0 || seconds <= 0 || !Eligible(player)) return;
        bool leaguesActive = _state.Current.Leagues.AnyActive;
        var mix = Volatile.Read(ref _shrineMixEngine);
        bool mixActive = mix is { IsActive: true };
        if (!leaguesActive && !mixActive) return;

        var mods = Game.MapModsOf(player);
        int count = leaguesActive ? Math.Clamp(mods?.Get(Stat.MapShrinesHaveXAdditionalEffects) ?? 0, 0, 5) : 0;
        var source = ShrineCatalog.Standard.FirstOrDefault(s => s.BuffRow == buff);
        if (source is null || source.Lesser || source.PvPOnly) return;

        bool hasNativeExtra = (mods?.Get(Stat.MapShrinesGrantARandomAdditionalEffect) ?? 0) > 0;
        double now = Game.AreaTime(player);

        if (count > 0)
        {
            if (!ShouldTriggerShrineExtra(_shrineDedup.GetOrCreateValue(player), player.Instance, now, hasNativeExtra))
                return;

            var pool = ShrineCatalog.Standard.Where(s => s.BuffRow != buff && !s.Lesser && !s.PvPOnly)
                .DistinctBy(s => s.BuffRow).ToList();
            while (count-- > 0 && pool.Count > 0 && !player.Closed && !player.LeavingArea && player.PlayerLife > 0)
            {
                int index = Game.AreaRng(player).Next(pool.Count);
                var chosen = pool[index];
                pool.RemoveAt(index);
                if (!await InvokeGrantRandomShrineAsync(player, new[] { chosen }, Math.Max(1, source.Duration), now))
                    return;
            }
            return;
        }

        // V14-40 Shrine combinations branch (active only when v1.3 shrine_extra_effects is 0).
        if (!mixActive || mix is null) return;
        var pair = mix.FindPairByBuffRow(buff);
        if (pair is null || pair.Bonus.BuffRow == buff || pair.Bonus.Lesser || pair.Bonus.PvPOnly) return;
        if (!ShouldTriggerShrineExtra(_shrineDedup.GetOrCreateValue(player), player.Instance, now, hasNativeExtra))
            return;
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return;
        await InvokeGrantRandomShrineAsync(player, new[] { pair.Bonus }, Math.Clamp(pair.Seconds, ShrineMixConfig.MinSeconds, ShrineMixConfig.MaxSeconds), now);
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
