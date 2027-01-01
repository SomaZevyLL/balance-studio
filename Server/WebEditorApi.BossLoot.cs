using System.Net;
using System.Text.Json;

namespace BalanceStudio;

public sealed partial class WebEditorServer
{
    static IEnumerable<object> BossCatalog(LootBalanceConfig loot, bool changedOnly)
    {
        if (changedOnly && loot.BossTables.Count == 0) yield break;
        foreach (var boss in BossLootCatalogBridge.Current.Bosses.Values)
        {
            BossTableRule? Rule(bool uber) => loot.BossTables.GetValueOrDefault(BossTableRule.Key(boss.BossKey, uber));
            bool modified = Rule(false) != null || Rule(true) != null;
            if (changedOnly && !modified) continue;
            object? Mode(bool uber)
            {
                var rule = Rule(uber);
                if (changedOnly && rule == null || boss.Pools(uber).Length == 0) return null;
                var current = rule ?? new();
                return new
                {
                    IsUber = uber, Modified = rule != null, Rule = current,
                    PityTargets = boss.Pools(uber).SelectMany(p => p.Rows).Select(r => r.ItemId).Distinct(),
                    Pools = boss.Pools(uber).Select(p => new
                    {
                        p.Group, p.Type,
                        Rows = p.Chances(current).Select(x => new
                        {
                            x.Row.ItemId, x.Row.RowKey, x.Row.ItemKind, x.Row.Name, x.Row.Weight,
                            Value = x.Row.Value(current, p.Weighted), BeforePct = x.Before, AfterPct = x.After
                        })
                    })
                };
            }
            yield return new { boss.BossKey, boss.DisplayName, boss.SupportsUber, Modified = modified,
                Normal = Mode(false), Uber = Mode(true) };
        }
    }

    Task WriteBossCatalog(StudioHttpContext ctx) =>
        WriteJsonAsync(ctx, 200, new { Ok = true, Bosses = BossCatalog(_state.Current.Loot, false) });

    sealed record BossRequest(string? BossKey, bool? IsUber, bool All, BossTableRule? Rule, BossPityKey? Key);

    static bool TryBossRule(BossRequest? req, out string key, out BossTableRule cleaned)
    {
        key = "";
        cleaned = new();
        if (req is not { All: false, BossKey: { } bossKey, IsUber: bool uber, Rule: { } rule }
            || !BossLootCatalogBridge.Current.Bosses.TryGetValue(bossKey, out var boss) || boss.Pools(uber).Length == 0)
            return false;
        key = BossTableRule.Key(boss.BossKey, uber);
        var rows = boss.Pools(uber).SelectMany(p => p.Rows.Select(r => (Row: r, p.Weighted))).ToDictionary(x => x.Row.RowKey);
        if (rule.PityMode is not ("guarantee" or "ramp")
            || (rule.PityEnabled || !string.IsNullOrEmpty(rule.PityTargetItem)) && !rows.Values.Any(x => x.Row.ItemId == rule.PityTargetItem))
            return false;
        Dictionary<string, double> weights = new();
        foreach (var (id, value) in rule.ItemWeightOverrides ?? new())
        {
            if (!rows.TryGetValue(id, out var entry) || !double.IsFinite(value) || value < 0 || value > (entry.Weighted ? 1e9 : 1))
                return false;
            if (entry.Row.Weight != value) weights[id] = value;
        }
        cleaned = rule with { ItemWeightOverrides = weights };
        return true;
    }
    async Task BossLootApi(StudioHttpContext ctx, string method, string path)
    {
        Task Bad() => WriteJsonAsync(ctx, 400, new { Ok = false, Code = "invalid_boss", Error = "Invalid boss loot request" });
        if (method == "GET" && path == "/api/loot/bosses/pity")
        {
            await WriteJsonAsync(ctx, 200, new { Ok = true, Counters = _lootHooks.BossLoot.Pity.Snapshot() });
            return;
        }
        if (method != "POST") { await Bad(); return; }
        BossRequest? req;
        try { req = await ReadJsonAsync<BossRequest>(ctx); }
        catch (JsonException) { await Bad(); return; }
        if (req == null) { await Bad(); return; }

        if (path == "/api/loot/bosses/pity/reset")
        {
            if (req.All == (req.Key != null) || req.Key != null && !_lootHooks.BossLoot.Pity.Snapshot().Any(x => x.Key == req.Key))
            { await Bad(); return; }
            _lootHooks.BossLoot.Pity.Reset(req.Key);
        }
        else if (path == "/api/loot/bosses/reset" && req.All && req.BossKey == null)
            _state.SetBossTable(null, null);
        else if (path == "/api/loot/bosses/reset" && !req.All && req.BossKey != null && req.IsUber is bool uber
            && BossLootCatalogBridge.Current.Bosses.TryGetValue(req.BossKey, out var boss) && boss.Pools(uber).Length > 0)
            _state.SetBossTable(BossTableRule.Key(boss.BossKey, uber), null);
        else if (path == "/api/loot/bosses/save" && TryBossRule(req, out string key, out var cleaned))
            _state.SetBossTable(key, cleaned);
        else { await Bad(); return; }
        await WriteJsonAsync(ctx, 200, new { Ok = true, Version = _state.Version, LootStamp = LootStamp(_state.Current.Loot) });
    }
}
