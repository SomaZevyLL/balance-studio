using GameServer.Core.Projectiles;
using ClientTables = GameServer.Core.ClientTables;
using Trigger = System.Func<string, int, int, int>;
using NodeStats = System.Collections.Generic.IReadOnlyList<(uint Key, int Value)>;

namespace BalanceStudio;

internal sealed partial class PolishCombat(string owner, Action<string> log) : IDisposable
{
    readonly object _gate = new();
    PolishConfig _last = PolishConfig.Default;
    bool _disposed;
    IDisposable? _channel, _retaliation, _sentinel;
    readonly SpreadFlag _ignites = new(() => MonsterIgnites.ProliferatedCopiesSpread, value => MonsterIgnites.ProliferatedCopiesSpread = value);
    readonly SpreadFlag _ailments = new(() => MonsterElementalAilments.ProliferatedCopiesSpread, value => MonsterElementalAilments.ProliferatedCopiesSpread = value);

    // The stock proliferation switches are booleans. Only undo a transition this instance made,
    // and never re-enable a switch another owner has subsequently turned off.
    sealed class SpreadFlag(Func<bool> read, Action<bool> write)
    {
        bool _changed;
        internal void Set(bool enabled)
        {
            if (enabled)
            {
                _changed = !read();
                if (_changed) write(true);
            }
            else
            {
                if (_changed && read()) write(false);
                _changed = false;
            }
        }
    }

    // The existing gem and character-tree editors write the inner layers. Their edits must also
    // replace the outer delegate, since both stock catalogs cache by hook identity/revision.
    internal static readonly PolishHook<Trigger, PolishConfig> Triggers = new(
        () => SkillCatalog.CooldownHook, hook => SkillCatalog.CooldownHook = hook,
        node => (id, level, ms) =>
        {
            int current = node.Previous?.Invoke(id, level, ms) ?? ms;
            return !GemBalanceHooks.ReadingBaseStats && node.Active is { } cfg ? TriggerMs(cfg, id, current) : current;
        });

    internal static readonly PolishHook<Func<PassiveTree.Node, NodeStats, NodeStats?>, PolishConfig> Passives = new(
        () => PassiveTree.StatsHook, hook => PassiveTree.StatsHook = hook,
        node => (passive, original) =>
        {
            var edit = node.Previous?.Invoke(passive, original);
            // A non-null result includes a deliberately zeroed node from the tree editor.
            if (edit is not null || node.Active is not { } cfg) return edit;
            return RestoreNode(cfg, passive.Id, original);
        });

    readonly PolishHook<Func<string, ProjectileProfile, Func<uint, int>, ProjectileProfile>, PolishConfig> _projectiles = new(
        () => GatewayProjectileSkillProfiles.ResolvedHook, hook => GatewayProjectileSkillProfiles.ResolvedHook = hook,
        node => (effect, profile, stat) =>
        {
            var current = node.Previous?.Invoke(effect, profile, stat) ?? profile;
            return node.Active is { } cfg ? ResolveProjectile(cfg, current) : current;
        });

    readonly PolishHook<Func<string, bool>, PolishConfig> _berek = new(
        () => MutatedUniqueCatalog.AllowRetiredHook, hook => MutatedUniqueCatalog.AllowRetiredHook = hook,
        node => id => node.Previous?.Invoke(id) == true || node.Active is not null && id == "MutatedUniqueRing20IgnitedEnemiesExplode");

    readonly PolishHook<Func<Player, byte[], byte[]>, byte[]> _orbs = new(
        () => Game.UsedCurrencyBitsHook, hook => Game.UsedCurrencyBitsHook = hook,
        node => (player, used) =>
        {
            var prior = node.Previous?.Invoke(player, used) ?? used;
            if (node.Active is not { } mask || prior.Length != mask.Length) return prior;
            var result = (byte[])prior.Clone();
            for (int i = 0; i < mask.Length; i++) result[i] |= mask[i];
            return result;
        });

    static byte[] OrbMask()
    {
        var mask = new byte[9];
        foreach (var row in ClientTables.TableOrEmpty("TieredMicrotransactionsVisuals"))
            if (row.IntOrNull("__col4") is int bit and >= 0 and < 66)
                mask[bit / 8] |= (byte)(1 << (bit % 8));
        return mask;
    }

    internal void Apply(PolishConfig cfg) => Sync(PolishConfig.Normalize(cfg), false);
    public void Dispose() => Sync(PolishConfig.Default, true);

    void Sync(PolishConfig cfg, bool dispose)
    {
        bool stats, orbs;
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = dispose;
            var old = _last;
            if (old == cfg) return;
            _last = cfg;
            bool restore = cfg.GolemBuffEffect != old.GolemBuffEffect || cfg.Trickster != old.Trickster;
            bool shots = cfg.Shotgunning != old.Shotgunning || cfg.FireballReturnExplosion != old.FireballReturnExplosion;
            orbs = cfg.UnlockCurrencyOrbEffects != old.UnlockCurrencyOrbEffects;
            if (old.TriggerActive || cfg.TriggerActive) Triggers.Set(cfg.TriggerActive ? cfg : null);
            if (restore) Passives.Set(cfg.GolemBuffEffect || cfg.Trickster ? cfg : null);
            if (shots) _projectiles.Set(cfg.Shotgunning || cfg.FireballReturnExplosion ? cfg : null);
            if (cfg.DoubleFoulbornBereksRespite != old.DoubleFoulbornBereksRespite)
                _berek.Set(cfg.DoubleFoulbornBereksRespite ? cfg : null);
            if (orbs) _orbs.Set(cfg.UnlockCurrencyOrbEffects ? OrbMask() : null);
            if (cfg.ChainIgnites != old.ChainIgnites) _ignites.Set(cfg.ChainIgnites);
            if (cfg.ChainElementalAilments != old.ChainElementalAilments) _ailments.Set(cfg.ChainElementalAilments);

            if (old.CooldownsEnabled != cfg.CooldownsEnabled || old.CwcMultiplier != cfg.CwcMultiplier)
            {
                _channel?.Dispose();
                _channel = cfg.CooldownsEnabled && cfg.CwcMultiplier != 1
                    ? GameHooks.SkillStats.Add(owner, (_, _, _, _, _, _, _, values) =>
                    {
                        if (!GemBalanceHooks.ReadingBaseStats && values.TryGetValue(Stat.CastWhileChannellingTimeMs, out int time) && time > 0)
                            values[Stat.CastWhileChannellingTimeMs] = ScaleMs(time, cfg.CwcMultiplier, 10);
                    }) : null;
            }
            if (old.CooldownsEnabled != cfg.CooldownsEnabled || old.RetaliationMultiplier != cfg.RetaliationMultiplier)
            {
                _retaliation?.Dispose();
                int more = cfg.CooldownsEnabled ? RecoveryPct(cfg.RetaliationMultiplier) : 0;
                _retaliation = more == 0 ? null : GameEvents.Stats.Add(owner,
                    sheet => sheet.Add(Stat.SupportExpertRetaliationCooldownSpeedPlusPctFinal, more));
            }
            if (old.SentinelOfRadiance != cfg.SentinelOfRadiance)
            {
                _sentinel?.Dispose();
                _sentinel = cfg.SentinelOfRadiance ? GameEvents.GemLevelStats.Add(owner, RestoreSentinel) : null;
            }
            stats = old.CooldownsActive || cfg.CooldownsActive || shots || restore || old.SentinelOfRadiance != cfg.SentinelOfRadiance;
        }

        if (stats) PlayerRuleRefresh.Online(static p => PlayerRuleRefresh.Stats(p), log);
        // SendUsedCurrencies skips empty accounts, which would leave the preview unlocked
        // on disable. Always send the merged stock bitset, preserving hideout unlocks.
        if (orbs) PlayerRuleRefresh.Online(static p => Game.CurrentGameWork
            ? Game.SendOwnWorldRecord(p, Game.PlayerUsedCurrencyUpdate(p.Id, Game.ComputePlayerRaw9(p)), null)
            : Task.CompletedTask, log);
    }
}
