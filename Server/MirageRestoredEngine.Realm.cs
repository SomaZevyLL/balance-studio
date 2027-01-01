using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class MirageRestoredEngine
{
    internal const string RealmKey = "bs.mirage.realm.v1";
    const int RealmVersion = 1;
    static readonly JsonSerializerOptions RealmJson = new() { IncludeFields = true };

    // Only instance-local ids and gameplay data survive a mod reload. No Player,
    // delegates, client packets, prepared Items or references to the old assembly.
    sealed record RealmSnapshot(int Version, string? WishId, MirageDjinnSigil ActiveSigil,
        MirageDjinnSigil EffectiveSigil, byte AreaLevel, bool Populated, ushort ReturnAreaHash,
        ulong ReturnInstanceNumber, int ReturnX, int ReturnY,
        (uint Id, int X, int Y) Portal, (uint Id, int X, int Y, bool Used, bool Enhanced) Fountain,
        (uint Id, int X, int Y, bool Activated, bool Audio) Zarokh,
        int TotalChains, int BrokenChains, bool CompletionRewarded, bool BossKeyRolledOnBoss,
        (uint Id, bool Spawned, bool Empowered, bool Slain) Ridan, uint TerrorId, uint[] Titans,
        (bool Spawned, bool Claimed, string Path, int X, int Y, int Seed) Seer,
        (bool Spawned, bool Spent, uint Id, int X, int Y) Mist,
        MirageChainNode[] Chains, MirageCacheNode[] Caches, MirageZarokhAnomaly[] Anomalies,
        OasisPatch[] Oases, uint[] AnomalyIds, uint[] RebornIds, uint[] VolatileIds,
        int ExtraRewards);

    internal static bool ReserveBossRoll(InstanceState instance, uint objectId) =>
        objectId == 0 || instance.SetState($"bs.mirage.barya.{objectId}");

    // Per-kill additions use separate instance keys to avoid serializing all chains on each kill.
    const string RebornKey = "bs.mirage.reborn.";
    const string VolatileKey = "bs.mirage.volatile.";
    internal static void RememberSpawn(MirageRunState run, uint id, bool reborn)
    {
        if (id == 0) return;
        lock (run.Gate)
        {
            if (!(reborn ? run.RebornMonsterIds : run.VolatileMonsterIds).Add(id)) return;
            if (run.Owner != null && run.Owner.TryGetTarget(out var instance))
                instance.ContentState[(reborn ? RebornKey : VolatileKey) + id] = "1";
        }
    }

    internal static void SaveRun(MirageRunState r)
    {
        if (r.Owner is null || !r.Owner.TryGetTarget(out var instance)) return;
        lock (r.Gate)
        {
            var snapshot = new RealmSnapshot(RealmVersion, r.Wish?.Id, r.ActiveSigil, r.EffectiveSigil,
                r.AreaLevel, r.Populated, r.ReturnAreaHash, r.ReturnInstanceNumber, r.ReturnX, r.ReturnY,
                (r.ReturnPortalObjectId, r.ReturnPortalX, r.ReturnPortalY),
                (r.FountainObjectId, r.FountainX, r.FountainY, r.FountainUsed, r.EnhancedGoldFountain),
                (r.ZarokhObjectId, r.ZarokhX, r.ZarokhY, r.ZarokhActivated, r.ZarokhAudioPlayed),
                r.TotalChains, r.BrokenChains, r.CompletionRewarded, r.BossKeyRolledOnBoss,
                (r.RidanMonsterId, r.RidanSpawned, r.RidanEmpoweredByWish, r.RidanSlain),
                r.TerrorId, [.. r.TitanIds],
                (r.SeerSpawned, r.SeerClaimed, r.SeerNpcPath, r.SeerX, r.SeerY, r.SeerOfferSeed),
                (r.ReflectingMistSpawned, r.ReflectingMistSpent, r.ReflectingMistObjectId, r.ReflectingMistX, r.ReflectingMistY),
                [.. r.ChainsById.Values], [.. r.CachesById.Values], [.. r.Anomalies], [.. r.OasisPatches],
                [.. r.AnomalyMonsterIds], [.. r.RebornMonsterIds], [.. r.VolatileMonsterIds], r.ExtraRewards);
            instance.ContentState[RealmKey] = JsonSerializer.Serialize(snapshot, RealmJson);
        }
    }

    MirageRunState? RestoreRun(InstanceState instance)
    {
        if (!instance.ContentState.TryGetValue(RealmKey, out var text)) return null;
        try
        {
            var s = JsonSerializer.Deserialize<RealmSnapshot>(text, RealmJson);
            if (s is not { Version: RealmVersion }) return null;
            var r = new MirageRunState
            {
                SourceInstance = instance.Holds, Owner = new(instance), Wish = WishCatalog.FirstOrDefault(w => w.Id == s.WishId),
                ActiveSigil = s.ActiveSigil, EffectiveSigil = s.EffectiveSigil, AreaLevel = s.AreaLevel,
                Populated = s.Populated, ReturnAreaHash = s.ReturnAreaHash, ReturnInstanceNumber = s.ReturnInstanceNumber,
                ReturnX = s.ReturnX, ReturnY = s.ReturnY, TotalChains = s.TotalChains, BrokenChains = s.BrokenChains,
                CompletionRewarded = s.CompletionRewarded || instance.ContentState.GetValueOrDefault(ContentKeyRealmDone) == "1",
                BossKeyRolledOnBoss = s.BossKeyRolledOnBoss, TerrorId = s.TerrorId, TerrorBossSpawned = s.TerrorId != 0,
                ExtraRewards = s.ExtraRewards
            };
            (r.ReturnPortalObjectId, r.ReturnPortalX, r.ReturnPortalY) = s.Portal;
            (r.FountainObjectId, r.FountainX, r.FountainY, r.FountainUsed, r.EnhancedGoldFountain) = s.Fountain;
            (r.ZarokhObjectId, r.ZarokhX, r.ZarokhY, r.ZarokhActivated, r.ZarokhAudioPlayed) = s.Zarokh;
            (r.RidanMonsterId, r.RidanSpawned, r.RidanEmpoweredByWish, r.RidanSlain) = s.Ridan;
            (r.SeerSpawned, r.SeerClaimed, r.SeerNpcPath, r.SeerX, r.SeerY, r.SeerOfferSeed) = s.Seer;
            (r.ReflectingMistSpawned, r.ReflectingMistSpent, r.ReflectingMistObjectId, r.ReflectingMistX, r.ReflectingMistY) = s.Mist;
            r.SeerClaimed |= instance.HasState(ContentKeyRealmSeer);
            r.ReflectingMistSpent |= instance.HasState(ContentKeyRealmMist);
            if (r.SeerClaimed) instance.SetState(ContentKeyRealmSeer);
            if (r.ReflectingMistSpent) instance.SetState(ContentKeyRealmMist);
            foreach (var chain in s.Chains)
            {
                r.ChainsById[chain.ChainObjectId] = chain;
                foreach (var anchor in chain.Anchors)
                {
                    anchor.Chain = chain;
                    r.AnchorsById[anchor.AnchorObjectId] = anchor;
                    if (anchor.WardenMonsterId != 0) r.AnchorsByWardenId[anchor.WardenMonsterId] = anchor;
                }
            }
            foreach (var cache in s.Caches) r.CachesById[cache.ObjectId] = cache;
            foreach (var zone in s.Anomalies) { r.Anomalies.Add(zone); r.AnomaliesById[zone.ObjectId] = zone; }
            r.OasisPatches.AddRange(s.Oases);
            r.TitanIds.UnionWith(s.Titans);
            r.AnomalyMonsterIds.UnionWith(s.AnomalyIds);
            r.RebornMonsterIds.UnionWith(s.RebornIds);
            r.VolatileMonsterIds.UnionWith(s.VolatileIds);
            foreach (var key in instance.ContentState.Keys)
            {
                if (key.StartsWith(RebornKey, StringComparison.Ordinal) && uint.TryParse(key.AsSpan(RebornKey.Length), out var revived))
                    r.RebornMonsterIds.Add(revived);
                if (key.StartsWith(VolatileKey, StringComparison.Ordinal) && uint.TryParse(key.AsSpan(VolatileKey.Length), out var golden))
                    r.VolatileMonsterIds.Add(golden);
            }
            return r;
        }
        catch (JsonException ex)
        {
            _log($"[mirage] invalid realm snapshot: {ex.Message}");
            return null;
        }
    }

    // May be called before PlayerEntered on a hot reload.
    internal bool TryBindSavedRun(InstanceState instance, out MirageRunState run)
    {
        if (_mirageRuns.TryGetValue(instance, out run!)) return true;
        if (!instance.ContentState.ContainsKey(RealmKey)) return false;
        lock (instance.ContentState)
        {
            if (_mirageRuns.TryGetValue(instance, out run!)) return true;
            if (RestoreRun(instance) is not { } restored) return false;
            _mirageRuns.Add(instance, run = restored);
            return true;
        }
    }

    public readonly record struct OasisPatch(int X, int Y, bool Placed, double Until);

    internal static bool NeedsOasisFallback(MirageRunState run, int x, int y, double now)
    {
        bool missing = false;
        lock (run.Gate)
        {
            foreach (var zone in run.OasisPatches)
            {
                double dx = x - zone.X, dy = y - zone.Y;
                if (now >= zone.Until || dx * dx + dy * dy > OasisGroundRadius * OasisGroundRadius) continue;
                if (zone.Placed) return false; // overlapping native ground takes precedence
                missing = true;
            }
        }
        return missing;
    }
}
