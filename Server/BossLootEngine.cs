using System.Reflection;
using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal sealed class BossLootEngine(BalanceStudioState state, Action<string> log, LootBalanceHooks loot) : IDisposable
{
    internal ModerationStore? Moderation { get; set; }
    readonly ConditionalWeakTable<InstanceState, HashSet<uint>> _kills = new();
    readonly Lazy<BossPityStore> _store = new(() => new(log));
    internal BossPityStore Pity => _store.Value;
    IDisposable? _subscription;
    int _disposed;

    internal void Register(string owner)
    {
        if (Materialize?.GetParameters().Length != 4 || Escort?.GetParameters().Length != 1)
            log("[boss] Incompatible native reward or escort API.");
        _subscription ??= GameEvents.Drops.Add(owner, OnDrops);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _subscription?.Dispose();
        if (_store.IsValueCreated) Pity.Dispose();
    }

    internal static string NormalizeBossId(string varietyId)
    {
        string id = varietyId;
        if (id == KingInMists.Boss3) id = id[..^1];
        if (id.StartsWith("Metadata/Monsters/AtlasMemory/", StringComparison.Ordinal))
            id = id.Replace("GAUNTLET_", "").Replace("GAUNTLET", "");
        return id;
    }

    /// <summary>
    /// Mirrors <c>KillRewards.IsUberBossDrop</c>: pinnacle arenas with WorldAreas level 84 require
    /// a matching <c>MapDevice.Run</c> with <c>Area.Level &gt;= 85</c>; other bosses use area level &gt;= 85 or <c>MapAtziri2</c>.
    /// </summary>
    internal static bool IsUberBossKill(BossEntry boss, MapDevice.Run? run, string areaId, int areaLevel)
    {
        if (boss.ShortId is "MavenBrainBoss" or "CleansingBoss" or "ConsumeBoss" or "TheElderUber")
            return run is { Area.Level: >= 85 } && run.Area.Id == areaId && boss.AreaId == areaId;
        return areaLevel >= 85 || areaId == "MapAtziri2";
    }

    /// <summary>
    /// Resolves the active <see cref="BossTableRule"/> for a boss kill: uses the dedicated Uber rule when the boss
    /// supports Uber and the kill is Uber, and explicitly falls back to the Normal boss rule if no Uber rule is configured.
    /// </summary>
    internal static bool TryResolveRule(
        IReadOnlyDictionary<string, BossTableRule> rules,
        BossEntry boss,
        bool isUber,
        out BossTableRule rule,
        out bool effectiveUber,
        out bool ruleUber)
    {
        effectiveUber = boss.SupportsUber && isUber;
        if (effectiveUber && rules.TryGetValue(BossTableRule.Key(boss.BossKey, true), out var uberRule))
        {
            rule = uberRule;
            ruleUber = true;
            return true;
        }
        if (rules.TryGetValue(BossTableRule.Key(boss.BossKey, false), out var normalRule))
        {
            rule = normalRule;
            ruleUber = false;
            return true;
        }
        rule = null!;
        ruleUber = false;
        return false;
    }

    internal void OnDrops(DropRoll roll)
    {
        if (_disposed != 0 || roll.Monster.Rarity != MonsterRarity.Unique) return;
        var snapshot = state.Current;
        var rules = snapshot.Loot.BossTables;
        // A donor variety can be absent from drop_bosses (notably Ridan). Keep the stock
        // catalog, its overrides and pity completely independent of this second index.
        var legacy = snapshot.EffectiveTargeted.BossesActive && !TargetedDropsConfig.External
            ? LegacyBossDrops.Match(roll) : null;
        if (rules.Count == 0 && legacy == null) return;
        string id = NormalizeBossId(roll.Monster.VarietyId);
        if (!BossLootCatalogBridge.Current.Bosses.TryGetValue(id, out var boss))
        {
            if (legacy != null) AttachLegacy(roll, legacy);
            return;
        }
        var player = roll.Player;
        var run = Game.MapRunOf(player);
        string area = player.Layout.Id;
        int areaLevel = LabyrinthDay.AreaLevel(area, player.Seed) is > 0 and var lab
            ? lab
            : run is { Area.Level: > 0 } && run.Area.Id == area
                ? run.Area.Level
                : roll.Monster.Level;
        bool isUber = IsUberBossKill(boss, run, area, areaLevel);
        if (!TryResolveRule(rules, boss, isUber, out var rule, out bool effectiveUber, out bool ruleUber))
        {
            if (legacy != null) AttachLegacy(roll, legacy);
            return;
        }
        SpawnedMonster? monster = null;
        player.Area?.Monsters.TryGetValue(roll.Monster.ObjectId, out monster);
        bool feared = area == "MavenHub" && MapBossFights.Current.InvitationOf(run?.ItemRow ?? 0)?.Id == "Void5"
            && (id == MapBossFights.WalkingSirus || boss.ShortId.StartsWith("BenevolenceBoss", StringComparison.Ordinal));
        Attach(roll, boss, effectiveUber, rule, monster, feared, ruleUber);
    }

    void AttachLegacy(DropRoll roll, LegacyBossRule[] rows)
    {
        bool attempted = false;
        roll.AddTransform((drops, rng) =>
        {
            if (attempted || _disposed != 0 || roll.Cancel || !(roll.Quantity > 0) || roll.Weights.Equipment <= 0) return;
            attempted = true;
            var current = state.Current;
            var config = current.EffectiveTargeted;
            if (!config.BossesActive || TargetedDropsConfig.External) return;
            var player = roll.Player;
            var context = roll.Context ?? DropContext.MonsterKill(MonsterRarity.Unique, true, roll.Monster.VarietyId,
                areaId: player.Layout.Id, leagueId: player.Character.League, hardMode: player.LeagueModule?.HardMode == true);
            var uniques = Game.UniquesFor(player);
            var items = Game.ItemsFor(player);
            foreach (var row in rows)
            {
                if (!config.BossChances.TryGetValue(row.Key, out double chance) || chance is not (> 0 and <= 100)
                    || !roll.AllowsBossReward(row.BaseTypeId) || roll.Weights.Item(row.BaseTypeId) <= 0
                    || uniques.Find(row.Unique) is not { } def || def.BaseTypeId != row.BaseTypeId
                    || UniqueCatalog.NameKey(def.Name) != UniqueCatalog.NameKey(row.Unique)
                    || !TargetedReward.Allowed(loot, current.Loot, player, def, context)) continue;
                // MirageRestored owns the later AddPlacing roll from Ridan's Restored Maraketh pool.
                if (row.VarietyId == MirageRestoredEngine.WildBossId && current.EffectiveMirageRestored.Enabled
                    && MirageRestoredEngine.AllRestoredMarakethUniqueNames.Contains(row.Unique)) continue;
                var existing = drops.FirstOrDefault(d => d.Item.Rarity == ItemRarity.Unique
                    && uniques.NameOf(d.Item) is string name && UniqueCatalog.NameKey(name) == UniqueCatalog.NameKey(row.Unique));
                if (existing != null)
                {
                    ItemDropPipeline.ProtectTargeted(existing.Item);
                    continue;
                }
                if (rng.NextDouble() * 100 >= chance) continue;
                byte level = (byte)Math.Clamp(roll.Monster.Level + ItemDrops.ItemLevelBonus(MonsterRarity.Unique), 1, 100);
                if (uniques.Create(def with { ItemLevel = level }, rng) is not { Rarity: ItemRarity.Unique } result
                    || items.ByHash(result.TypeHash) is not { Supported: true } type || type.Id != def.BaseTypeId) continue;
                var reward = result with { ItemLevel = level, Identified = false };
                ItemDropPipeline.ProtectTargeted(reward);
                drops.Add(new(reward, type));
            }
        });
    }

    // These methods belong to the loaded server version. Storage row types aren't script references.
    static readonly MethodInfo? Materialize = typeof(ItemDrops).GetMethod("MaterializeBossRow", BindingFlags.NonPublic | BindingFlags.Instance)!;
    static readonly MethodInfo? Escort = typeof(Game).Assembly.GetType("ElderFight")?.GetMethod("ShaperSurvived",
        BindingFlags.Static | BindingFlags.NonPublic);

    internal void Attach(DropRoll roll, BossEntry boss, bool uber, BossTableRule rule, SpawnedMonster? monster, bool feared, bool? poolUber = null)
    {
        bool useRuleUber = poolUber ?? uber;
        var pools = boss.Pools(useRuleUber);
        var player = roll.Player;
        var cats = ExcitingCatalogs.For(player);
        var rng = Game.AreaRng(player);
        int level = roll.Monster.Level;
        bool king = boss.ShortId == "VoodooKingBoss";
        bool claimed = false, uniqueGate = false;
        bool escort = boss.ShortId == "TheElder" && player.Layout.Id == "MapWorldsElderArena";
        bool AspectEligible() => boss.ShortId switch
        {
            "Atziri2" => player.Layout.Id == "MapAtziri2",
            "DemonBoss3Map" => player.Layout.Id == "MapWorldsVaalTemple",
            "VaalCityBoss" => level >= 80 && player.Layout.Id is "Delve_Main" or "DelveBossVaal",
            "VaalSaucerBoss" => level >= 80 && player.Layout.Id == boss.AreaId,
            _ => false
        };
        bool Allowed(BossRow row) => roll.Quantity > 0 && loot.AllowsBossRow(row)
            && (row.ItemKind != "unique" || uniqueGate && !(Moderation?.TryGetActiveShadowBan(player.Character?.Account, out var ban) == true && ban.SuppressUniqueDrops))
            && (!escort || row.ItemId != "Watcher's Eye" || monster != null && Escort?.Invoke(null, [monster]) is true)
            && (row.ItemKind == "unique" || roll.AllowsBossReward(row.ItemId));

        string? Id(ItemDrops.Drop d) => d.Item.Rarity == ItemRarity.Unique ? cats.Uniques.NameOf(d.Item) : d.Type.Id;

        ItemDrops.Drop? Create(BossPool pool, BossRow row)
        {
            int bonus = ItemDrops.ItemLevelBonus(MonsterRarity.Unique);
            byte ilvl = (byte)Math.Clamp(level + (pool.Group.EndsWith("_fragment", StringComparison.Ordinal) ? 0 : bonus), 1, 100);
            if (pool.Group == "vaal_aspect")
            {
                if (cats.Uniques.Create(row.ItemId, rng) is not { } piece ||
                    cats.Items.ByHash(piece.TypeHash) is not { Class: "UniqueFragment" } fragment) return null;
                return new(piece with { ItemLevel = ilvl, Identified = false }, fragment);
            }
            if (row.Native != null)
                return (ItemDrops.Drop?)Materialize?.Invoke(cats.Drops, [row.Native, ilvl, rng, uber]);
            if (row.ItemKind == "unique")
            {
                if (cats.Uniques.Find(row.ItemId) is not { } def) return null;
                if (uber && ForbiddenJewels.Is(row.ItemId)) def = def with { CreationVariant = "Uber" };
                ilvl = (byte)Math.Clamp(level + (king ? 0 : def.EncounterItemLevelBonus ?? bonus), 1, 100);
                var item = king ? cats.Uniques.Create(row.ItemId, rng) : cats.Uniques.Create(def with { ItemLevel = ilvl }, rng);
                if (item == null || cats.Items.ByHash(item.TypeHash) is not { } type) return null;
                return new(item with { Identified = false, ItemLevel = ilvl }, type);
            }
            if (cats.Items.Find(row.ItemId) is not { Supported: true } basic || basic.Components.Contains("UltimatumTrial")) return null;
            return new(ItemCatalog.Create(basic) with { ItemLevel = (byte)Math.Clamp(level, 1, 100) }, basic);
        }

        bool Give(List<ItemDrops.Drop> drops, BossPool pool, BossRow row, int index = -1)
        {
            if (!Allowed(row) || Create(pool, row) is not { } drop || !roll.AllowsBossReward(drop.Type.Id)) return false;
            if (state.ItemRulesRuntime?.Active.Anywhere == true)
                state.DropPipeline.Get(drop.Item, OriginalDrop.Monster).Enter(DropStage.Anywhere);
            if (index < 0) drops.Add(drop);
            else drops[index] = drop;
            if (king && row.ItemId == "The Light of Meaning"
                && Allowed(new("That Which Was Taken", "unique", "", 1))
                && Create(pool, new("That Which Was Taken", "unique", "", 1)) is { } paired)
            {
                if (state.ItemRulesRuntime?.Active.Anywhere == true)
                    state.DropPipeline.Get(paired.Item, OriginalDrop.Monster).Enter(DropStage.Anywhere);
                drops.Add(paired);
            }
            return true;
        }

        roll.AddTransform(drops =>
        {
            if (roll.Cancel && !king) return;
            var primary = pools.FirstOrDefault(p => p.Group.EndsWith("_unique", StringComparison.Ordinal));
            bool present = primary != null && drops.Any(d =>
            {
                string? id = Id(d);
                return primary.Rows.Any(x => x.ItemId == id);
            });
            // Only a native primary prize proves that the final Sirus phase paid out.
            claimed = boss.BossKey != MapBossFights.WalkingSirus || player.Layout.Id != "AtlasExilesBoss5" || present;
            if (!claimed) return;
            uniqueGate = !feared || present;
            HashSet<string>? repeated = null;
            foreach (var pool in pools)
            {
                if (!pool.Rows.Any(r => rule.ItemWeightOverrides.ContainsKey(r.RowKey))) continue;
                if (pool.Group == "vaal_aspect" && !AspectEligible()) continue;
                if (pool.Weighted || pool.Group == "optional_fragment")
                {
                    var eligible = pool.Rows.Where(r => Allowed(r) && (r.ItemKind != "currency" || pool != primary
                        || cats.Items.Find(r.ItemId) is { Supported: true } type && type.DropLevel <= level)).ToArray();
                    double total = pool.Weighted ? eligible.Sum(r => r.Value(rule, true)) : 1;
                    BossRow? Pick()
                    {
                        double pick = rng.NextDouble() * total;
                        foreach (var r in eligible)
                            if ((pick -= r.Value(rule, pool.Weighted)) < 0) return r;
                        return null;
                    }
                    bool found = false;
                    for (int i = drops.Count - 1; i >= 0; i--)
                    {
                        string? old = Id(drops[i]);
                        if (!eligible.Any(r => r.ItemId == old)) continue;
                        found = true;
                        var next = Pick();
                        if (next == null) drops.RemoveAt(i);
                        else if (!Give(drops, pool, next, i)) continue;
                        if (king && old == "The Light of Meaning")
                        {
                            int paired = drops.FindIndex(d => Id(d) == "That Which Was Taken");
                            if (paired >= 0) { drops.RemoveAt(paired); if (paired < i) i--; }
                        }
                        if (pool == primary || !pool.Weighted) break;
                    }
                    if (!pool.Weighted && !found && Pick() is { } extra) Give(drops, pool, extra);
                    continue;
                }
                foreach (var row in pool.Rows)
                {
                    if (!rule.ItemWeightOverrides.ContainsKey(row.RowKey) || !Allowed(row)) continue;
                    // Normal and Uber may both roll the same base. Reconcile their slots together.
                    if (row.RowKey != row.ItemId)
                    {
                        if (!(repeated ??= new()).Add(row.ItemId)) continue;
                        var copies = pools.SelectMany(p => p.Rows).Where(r => r.ItemId == row.ItemId).ToArray();
                        int remove = copies.Length;
                        for (int i = drops.Count - 1; i >= 0 && remove > 0; i--)
                            if (Id(drops[i]) == row.ItemId) { drops.RemoveAt(i); remove--; }
                        foreach (var copy in copies)
                            if (rng.NextDouble() < copy.Value(rule, false)) Give(drops, pool, copy);
                        continue;
                    }
                    double p = row.Value(rule, false);
                    double scale = pool.Group == "area_quantity" && !uber
                        ? Game.LootModifiersOf(player, monster, level, (roll.Monster.X, roll.Monster.Y)).AreaQuantityFactor : 1;
                    int slots = (int)Math.Ceiling(scale * row.Weight);
                    int want = (int)Math.Floor(p * scale + rng.NextDouble());
                    for (int i = drops.Count - 1; i >= 0 && slots > 0; i--)
                    {
                        if (Id(drops[i]) != row.ItemId) continue;
                        slots--;
                        if (want == 0) drops.RemoveAt(i);
                        else want--;
                    }
                    while (want-- > 0) Give(drops, pool, row);
                }
            }
        });

        if (!rule.PityEnabled || roll.Monster.ObjectId == 0 || monster?.CorpseLooted == true) return;
        var targetPool = pools.FirstOrDefault(p => p.Rows.Any(r => r.ItemId == rule.PityTargetItem));
        if (targetPool == null || targetPool.Group == "vaal_aspect" && !AspectEligible()) return;
        var target = targetPool.Rows.First(r => r.ItemId == rule.PityTargetItem);
        BossPityKey[]? party = null;
        List<ItemDrops.Drop>? placed = null;
        roll.AddPlacing(drops =>
        {
            if (!claimed || monster?.CorpseLooted == true || !Allowed(target) || _disposed != 0 || !Pity.Available) return;
            var seen = _kills.GetOrCreateValue(player.Instance);
            lock (seen) if (!seen.Add(roll.Monster.ObjectId)) return;
            party = player.Instance.PlayersSnapshot.Append(player).Where(p => !string.IsNullOrWhiteSpace(p.Character?.Account))
                .Select(p => new BossPityKey(p.Character!.Account!.Trim().ToLowerInvariant(), p.Character.League ?? "",
                    boss.BossKey, useRuleUber, target.ItemId)).Distinct().ToArray();
            if (party.Length == 0) return;
            placed = drops;
            if (drops.Any(d => Id(d) == target.ItemId)) return;
            int attempt = Pity.Highest(party) + 1;
            if (attempt >= rule.PityDryKillsThreshold || rule.PityMode == "ramp" && rng.NextDouble() < (double)attempt / rule.PityDryKillsThreshold)
                Give(drops, targetPool, target);
        });
        roll.OnAward(() =>
        {
            if (placed != null && party != null && _disposed == 0 && Allowed(target))
                Pity.Award(party, placed.Any(d => Id(d) == target.ItemId));
        });
    }
}
