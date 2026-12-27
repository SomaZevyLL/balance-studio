using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>
/// Optional, off-by-default server-side fix for LocalExile e7fd7541c's missing baseline +1/+2 higher-tier map drops
/// when 0 Atlas tier-upgrade nodes and 0 Voidstones are active.
///
/// Root cause in core LocalExile (e7fd7541c):
/// - <c>Modules/Core/Game/World/MapModApply.cs:527-544</c> passes <c>tierUpgradePermillage = mods.Get(MapTierBonusPermillage)</c>
///   and <c>voidstones = PopCount(SocketedVoidstoneMask)</c>.
/// - <c>src/GameServer.Gateway/Item/ItemDrops.cs:2387-2429</c> initializes <c>tier = baseTier</c>, only drops downward in
///   <c>useTierDistribution</c>, and gates all upward tier promotion behind <c>if (totalUpgrade > 0 &amp;&amp; mapTier > 0 &amp;&amp; tier &lt; maxTier)</c>.
/// - Consequently, with 0 Atlas tier-upgrade passives (or Legacy of Phrecia Idols replacing the Atlas tree) and 0 Voidstones,
///   <c>totalUpgrade == 0</c> and 0.00% of map drops can ever roll +1 (Magic/Rare) or +1/+2 (Unique/Map Boss).
///
/// When enabled, this hook attaches a lightweight transform via <c>GameEvents.Drops</c> on Atlas maps T1-T15 that gives
/// generic non-special <c>MapKey</c> drops landing at <c>mapTier</c> natural PoE higher-tier rolls strictly bounded by
/// monster rarity (<c>Normal: +0</c>, <c>Magic/Rare: 25% +1</c>, <c>Unique: 35% +1 / 15% +2</c>, clamped to T16).
/// Drops already promoted above <c>mapTier</c> by Voidstones or Atlas passives, downward-spread drops, T16/T17 Nightmare
/// maps, and special guardian/boss keys are left completely untouched.
/// </summary>
public sealed class NaturalMapTierDropsEngine : IDisposable
{
    public const double MagicRarePlusOneChance = 0.25;
    public const double UniquePlusTwoChance = 0.15;
    public const double UniquePlusOneChance = 0.35;

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    IDisposable? _dropsSub;
    int _disposed;

    public NaturalMapTierDropsEngine(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _log = log;
    }

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        _dropsSub = GameEvents.Drops.Add(ownerId, OnDrops);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _dropsSub?.Dispose();
        _dropsSub = null;
    }

    void OnDrops(DropRoll roll)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        if (!_state.Current.EffectiveConvenience.FixNaturalMapTierDrops) return;

        var rarity = roll.Monster.Rarity;
        if (rarity == MonsterRarity.Normal) return;

        var run = Game.MapRunOf(roll.Player);
        if (run is not { Atlas: true, Area.Tier: >= 1 and < 16 }) return;

        var mapMods = Game.MapModsOf(roll.Player);
        if (mapMods is not null && mapMods.Get(Stat.MapMonsterNoMapDrops) > 0) return;

        int mapTier = run.Area.Tier;
        var player = roll.Player;
        roll.AddTransform(list =>
        {
            if (Volatile.Read(ref _disposed) != 0 || list.Count == 0) return;
            if (!_state.Current.EffectiveConvenience.FixNaturalMapTierDrops) return;
            var atlas = Game.MapDevices?.Atlas;
            var catalog = Game.ItemsFor(player);
            if (atlas is null || catalog is null) return;
            ApplyNaturalTierPromotion(list, rarity, mapTier, atlas, catalog, Game.AreaRng(player));
        });
    }

    /// <summary>
    /// Computes the natural PoE higher-tier delta (+0, +1, or +2) for a dropped map that rolled at <paramref name="mapTier"/>,
    /// strictly respecting monster rarity caps and the T16 Atlas ceiling.
    /// </summary>
    public static int RollTargetTier(int mapTier, MonsterRarity rarity, Random rng)
    {
        if (mapTier is < 1 or >= 16) return mapTier;
        int maxTier = rarity switch
        {
            MonsterRarity.Unique => Math.Min(16, mapTier + 2),
            MonsterRarity.Magic or MonsterRarity.Rare => Math.Min(16, mapTier + 1),
            _ => mapTier,
        };
        if (maxTier <= mapTier) return mapTier;

        double r = rng.NextDouble();
        if (rarity == MonsterRarity.Unique)
        {
            if (r < UniquePlusTwoChance) return Math.Min(maxTier, mapTier + 2);
            if (r < UniquePlusTwoChance + UniquePlusOneChance) return Math.Min(maxTier, mapTier + 1);
            return mapTier;
        }

        return r < MagicRarePlusOneChance ? Math.Min(maxTier, mapTier + 1) : mapTier;
    }

    /// <summary>
    /// Upgrades eligible generic <c>MapKey</c> drops currently at <paramref name="mapTier"/> in-place.
    /// Returns the number of maps promoted to a higher tier.
    /// </summary>
    public static int ApplyNaturalTierPromotion(
        IList<ItemDrops.Drop> drops,
        MonsterRarity rarity,
        int mapTier,
        AtlasCatalog atlas,
        ItemCatalog catalog,
        Random rng)
    {
        if (drops.Count == 0 || rarity == MonsterRarity.Normal || mapTier is < 1 or >= 16)
            return 0;

        int promoted = 0;
        for (int i = 0; i < drops.Count; i++)
        {
            var d = drops[i];
            if (!string.Equals(d.Type.Class, "MapKey", StringComparison.Ordinal)) continue;
            if (d.Item.Rarity == ItemRarity.Unique) continue;
            if (atlas.IsSpecialKey(d.Type.Hash)) continue;
            if (atlas.TierOf(d.Type.Hash) is not int droppedTier || droppedTier != mapTier) continue;

            int nextTier = RollTargetTier(mapTier, rarity, rng);
            if (nextTier <= droppedTier) continue;
            if (atlas.KeyOfTier(nextTier) is not uint nextHash) continue;
            if (atlas.IsSpecialKey(nextHash)) continue;
            if (catalog.ByHash(nextHash) is not { Supported: true } nextType) continue;

            // Update TypeHash, Components, and VisualIdentity together so the tooltip,
            // icon (MapNumbers{nextTier}.dds), loot-filter BaseType, Map Stash Tab sorting,
            // and Map Device tier all match MapKeyTier{nextTier}. Preserve custom art on
            // unique maps whose VisualIdentity differs from the generic base.
            ushort nextVisual = d.Item.VisualIdentity == d.Type.VisualIdentity
                ? nextType.VisualIdentity
                : d.Item.VisualIdentity;

            drops[i] = d with
            {
                Type = nextType,
                Item = d.Item with
                {
                    TypeHash = nextType.Hash,
                    Components = nextType.Components,
                    VisualIdentity = nextVisual,
                },
            };
            promoted++;
        }

        return promoted;
    }
}
