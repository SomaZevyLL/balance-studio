using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed class AwakenedDropHooks : IDisposable
{
    const string MavenBossAreaId = "MavenBoss";
    const string MavenHubAreaId = "MavenHub";
    internal const string MavenBrainVariety = "Metadata/Monsters/MavenBoss/MavenBrainBoss";

    readonly BalanceStudioState _state;
    readonly GemCatalogBridge _catalog;
    readonly Action<string> _log;
    IDisposable? _dropSub;
    int _disposed;

    public AwakenedDropHooks(BalanceStudioState state, GemCatalogBridge catalog, Action<string> log)
    {
        _state = state;
        _catalog = catalog;
        _log = log;
    }

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        Interlocked.Exchange(ref _dropSub, GameEvents.Drops.Add(ownerId, OnDrops))?.Dispose();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        try { Interlocked.Exchange(ref _dropSub, null)?.Dispose(); } catch { }
    }

    void OnDrops(DropRoll roll)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var snap = _state.Current;
        if (!snap.AwakenedDropsEnabled) return;
        if (_catalog.Awakened.Count == 0) return;

        var cfg = snap.Awakened;
        var player = roll.Player;
        string areaId = player.Layout.Id;
        var rng = Game.AreaRng(player);

        // 1) The Maven (MavenBoss -> MavenBrainBoss final phase kill)
        if (areaId == MavenBossAreaId && roll.Monster.VarietyId == MavenBrainVariety)
        {
            bool uber = IsUberMaven(player);
            double ordinaryChance = uber ? cfg.UberMavenChancePct : cfg.NormalMavenChancePct;
            TryDropFromPool(roll, cfg, exceptional: false, ordinaryChance, rng, uber ? "Uber Maven" : "Maven");

            double exceptionalChance = uber
                ? cfg.ExceptionalUberMavenChancePct
                : (cfg.ExceptionalAllowNormalMaven ? cfg.ExceptionalNormalMavenChancePct : 0.0);
            if (exceptionalChance > 0)
                TryDropFromPool(roll, cfg, exceptional: true, exceptionalChance, rng, uber ? "Uber Maven (Exceptional)" : "Maven (Exceptional)");
            return;
        }

        // 2) Maven's Invitations (MavenHub -> last living unique boss kill)
        if (areaId == MavenHubAreaId && roll.Monster.Rarity == MonsterRarity.Unique)
        {
            if (HasOtherLivingUniqueBoss(player, roll.Monster.ObjectId)) return;

            var run = Game.MapRunOf(player);
            var inv = run is not null ? MapBossFights.Current.InvitationOf(run.ItemRow) : null;
            if (inv is null) return;

            if (inv.IsVoid)
            {
                // Endgame invitations: The Formed, The Twisted, The Forgotten, The Hidden, The Feared, The Elderslayers
                TryDropFromPool(roll, cfg, exceptional: false, cfg.EndgameInvitationChancePct, rng, $"Maven Invitation ({inv.Id})");
            }
            else if (inv.Id.Equals("Atlas5", StringComparison.OrdinalIgnoreCase))
            {
                // 10-boss Atlas invitation only (excludes story Atlas1..4)
                TryDropFromPool(roll, cfg, exceptional: false, cfg.Atlas10BossChancePct, rng, "Maven 10-Boss Invitation (Atlas5)");
            }
            return;
        }

        // 3) Optional: Regular Atlas map bosses (disabled by default)
        if (cfg.RegularAtlasBossesEnabled
            && cfg.RegularAtlasBossChancePct > 0
            && roll.Monster.Rarity == MonsterRarity.Unique
            && AtlasKeystoneMechanics.IsMapBoss(player, roll.Monster)
            && areaId != MavenBossAreaId
            && areaId != MavenHubAreaId)
        {
            TryDropFromPool(roll, cfg, exceptional: false, cfg.RegularAtlasBossChancePct, rng, $"Atlas Boss ({areaId})");
        }
    }

    void TryDropFromPool(DropRoll roll, AwakenedDropConfig cfg, bool exceptional, double chancePct, Random rng, string source)
    {
        if (Pick(_catalog.Awakened, cfg, exceptional, chancePct, rng) is not { } chosen) return;
        roll.Made.Add(_catalog.CreateGemItem(chosen, level: 1, quality: 0));
        _log($"dropped {chosen.Name} from {source}");
    }

    internal static GemDescriptor? Pick(IReadOnlyList<GemDescriptor> pool, AwakenedDropConfig cfg, bool exceptional, double chancePct, Random rng)
    {
        if (!cfg.DropsEnabled || chancePct <= 0 || rng.NextDouble() * 100.0 >= chancePct) return null;
        var candidates = new List<(GemDescriptor Gem, double Weight)>();
        double totalWeight = 0;
        foreach (var gem in pool)
        {
            if (gem.IsExceptional != exceptional) continue;
            var entry = cfg.ForGem(gem.Name);
            if (!entry.Enabled || entry.Weight <= 0) continue;
            candidates.Add((gem, entry.Weight));
            totalWeight += entry.Weight;
        }

        if (candidates.Count == 0 || totalWeight <= 0) return null;

        double pick = rng.NextDouble() * totalWeight;
        GemDescriptor chosen = candidates[^1].Gem;
        double acc = 0;
        foreach (var (gem, weight) in candidates)
        {
            acc += weight;
            if (pick <= acc) { chosen = gem; break; }
        }

        return chosen;
    }

    static bool IsUberMaven(Player player)
    {
        var run = Game.MapRunOf(player);
        if (run is { Area.Level: >= 85 }) return true;
        if (run is { ItemRow: >= 4179 and <= 4185 }) return true;
        if (run?.Mods.Get(Stat.MapMonsterDamageTakenPlusPctFinalFromAtlasKeystone) < 0) return true;
        if (player.Instance.AreaStats(() => Game.AreaLeagueStats(player)).GetValueOrDefault(Stat.AtlasKeystoneUberMaven) > 0)
            return true;
        return false;
    }

    static bool HasOtherLivingUniqueBoss(Player player, uint dyingObjectId)
    {
        foreach (var kv in player.Area.Monsters)
        {
            var m = kv.Value;
            if (!m.Hostile || m.Dead || m.Life <= 0) continue;
            if (dyingObjectId != 0 && kv.Key == dyingObjectId) continue;
            if (m.Rarity == MonsterRarity.Unique) return true;
        }
        return false;
    }
}
