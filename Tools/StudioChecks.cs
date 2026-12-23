using System.Net.Http;
using System.Text.Json;
using GameServer.Core.Chat;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

// Compiled only by verify-mod.ps1, in a child process in an empty TEMP directory.
internal static class StudioChecks
{
    static int _count;
    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        _count++;
    }

    static void Statistics(Action<string> log)
    {
        Check(PlayerTelemetryService.Taken(10, 3) == 7 && PlayerTelemetryService.Taken(10, 10) == 0
            && PlayerTelemetryService.Taken(1, 0) == 1, "Partial stack pickup");
        var sample = new StudioCharacterStats();
        sample.Kill("magic");
        sample.Kill("map_boss");
        sample.Die("Beach", "hit");
        sample.Kill("rare");
        Check(sample is { Streak: 1, BestStreak: 2, Kills: 3, Deaths: 1 }
            && sample.KillTypes["map_boss"] == 1 && sample.DeathAreas["Beach"] == 1, "Death resets streak");
        sample.Drop("unknown", 0);
        sample.Drop("rare", 0.003);
        sample.Drop("uncommon", 0.02);
        sample.Drop("common", 5001);
        Check(sample.Rarest == "rare" && sample.Uniques["T0"] == 1 && sample.Uniques["T1"] == 1 && sample.Uniques["?"] == 1, "Stock weight tiers");

        using (var service = new PlayerTelemetryService(null!, log))
        {
            var start = DateTimeOffset.UtcNow.AddMinutes(-2);
            service.Session("one", "Hero", start, true);
            service.Session("ONE", "hero", start.AddSeconds(3), true);
            service.Session("one", "Hero", start.AddSeconds(15), false);
            service.Session("one", "Hero", start.AddSeconds(20), true);
            service.Session("one", "Hero", start.AddSeconds(25), false);
            service.Pickup("two", "Hero", "Chaos Orb", 7);
            Parallel.For(0, 500, i =>
            {
                service.Pickup("one", "Hero", "Chaos Orb", 2);
                if (i % 100 == 0) service.FlushIfDirty();
            });
            var snapshot = service.Snapshot("one", "Hero")!;
            snapshot.Currency.Clear();
            Check(snapshot.Seconds == 20 && snapshot.Sessions == 2 && snapshot.RecentSessions.SequenceEqual(new long[] {5,15}),
                "Session transitions and total");
        }
        using var json = JsonDocument.Parse(File.ReadAllText(PlayerTelemetryService.StatsPath));
        var row = json.RootElement.EnumerateObject().First().Value;
        Check(row.GetProperty("streak").GetInt64() == 0 && !row.GetProperty("online").GetBoolean(), "Explicit zero/false");
        using var restored = new PlayerTelemetryService(null!, log);
        Check(restored.Snapshot("ONE", "Hero") is { Online: false, Streak: 0, Seconds: 20 } hero
            && hero.Currency["Chaos Orb"] == 1000 && restored.Snapshot("two","Hero")!.Currency["Chaos Orb"] == 7
            && restored.Snapshot("one","Other") == null, "Concurrent pickups, restart and isolation");
        var uniqueDrop = new Item(1, [], 0);
        Check(restored.TryMarkUniqueDropCounted(uniqueDrop) && !restored.TryMarkUniqueDropCounted(uniqueDrop),
            "Unique drop telemetry deduplicates PrepareGroundItem + Ground.Add");
        if (Environment.GetEnvironmentVariable("BS_CHECK_HTTP") == "1")
            CheckStatsHttp(restored).GetAwaiter().GetResult();
        const string invalid = """{"one\nHero":{"name":"Hero"},"two":null}""";
        File.WriteAllText(PlayerTelemetryService.StatsPath, invalid);
        File.WriteAllText(PlayerTelemetryService.TelemetryFilePath, "{");
        using var damaged = new PlayerTelemetryService(null!, _ => {});
        Check(damaged.Characters().Length == 0, "No partial statistics on corrupt load");
        damaged.Pickup("one", "Hero", "Chaos Orb", 1);
        damaged.FlushIfDirty();
        Check(File.ReadAllText(PlayerTelemetryService.StatsPath) == invalid &&
            File.ReadAllText(PlayerTelemetryService.TelemetryFilePath) == "{", "Preserve corrupt files");
    }

    static async Task CheckStatsHttp(PlayerTelemetryService service)
    {
        using var listener = new System.Net.HttpListener();
        string url = $"http://localhost:{Random.Shared.Next(30000, 48000)}/";
        listener.Prefixes.Add(url);
        listener.Start();
        using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { UseProxy = false })
            { Timeout = TimeSpan.FromSeconds(5) };
        var request = http.GetStringAsync(url + "api/character-stats?name=Hero&account=two");
        var ctx = await listener.GetContextAsync().WaitAsync(http.Timeout);
        await WebEditorServer.WriteStatsAsync(ctx, service, service.Snapshot);
        var result = JsonSerializer.Deserialize<JsonElement>(await request);
        var stats = result.GetProperty("stats");
        Check(result.GetProperty("characters").GetArrayLength() == 2
            && stats.GetProperty("currency").GetProperty("Chaos Orb").GetInt64() == 7
            && !stats.GetProperty("online").GetBoolean() && stats.GetProperty("kills").GetInt64() == 0,
            "Character statistics HTTP selection and defaults");
    }

    static void AccessAndConsole()
    {
        var access = new AccessControl(_ => { });
        Check(AccessControl.ExtractCommandName(" /  BS_Fast on") == "bs_fast"
            && AccessControl.ExtractCommandName("status") == "", "Chat and web parse the same command name");
        access.Update(c => c with { CommandFirewallEnabled = true, FirewallMode = "whitelist", WhitelistCommands = ["/played", "PLAYED"] });
        Check(access.Current.WhitelistCommands.Count == 1 && access.EvaluateCommand(null!, "/demo").Allowed, "Empty admins safety");
        access.Update(c => c with { AdminAccounts = [" Alpha ", "Alpha"] });
        Check(access.IsAdminAccount("alpha") && access.EvaluateCommand(null!, "/played").Allowed
            && !access.EvaluateCommand(null!, "/demo").Allowed, "Admin and whitelist");
        access.Update(c => c with { FirewallMode = "blacklist", BlacklistCommands = ["bs_"] });
        Check(!access.EvaluateCommand(null!, "/bs_fast status").Allowed && access.EvaluateCommand(null!, "/pet").Allowed, "Command prefix");
        string token = access.CreateSession();
        Check(access.ValidateSession(token), "Web session");
        access.RevokeSession(token);
        Check(!access.ValidateSession(token), "Logout");
        Check(StashAdminService.ResolveStashTarget("Test", "Test (Hardcore)") == ("Test (Hardcore)", "Hardcore")
            && StashAdminService.ResolveStashTarget("Test", "Standard") == ("Test", "Standard"), "Stash target isolation");
        var c = ConsoleCommandService.BuildInfo("demo", "/demo [on | off] (some text)", []);
        Check(c.Subcommands.SequenceEqual(new[] { "on", "off" }) && c.Description == "some text", "Console arguments and help");
        var console = new ConsoleCommandService(access, _ => { });
        Check(console.ExecuteAsync(new() { Command = "/" }).GetAwaiter().GetResult().Code == "console_invalid",
            "Empty console command rejected before player lookup");
        Check(AccessConfig.DefaultWhitelist.Contains("wildwood", StringComparer.OrdinalIgnoreCase),
            "Default whitelist includes /wildwood");
    }

    static void Monsters(BalanceStudioState state)
    {
        var m = new SpawnedMonster("dummy", new GameServer.Core.World.PlayerWalk(10, 10, 2), 1, 1, 101)
            { ObjectId = 19, Hostile = true, Life = 42 };
        var original = new MonsterDifficultyEngine.MonsterAppliedState();
        MonsterDifficultyEngine.ScaleLife(m, original, 0.11);
        MonsterDifficultyEngine.ScaleLife(m, original, 1);
        Check(m.Life == 42 && m.MaxLife == 101, "Rounded monster HP is reversible");
        m.MaxLife = 1_000_000_000;
        m.Life = 100_000_000;
        MonsterDifficultyEngine.ScaleLife(m, original, 20);
        Check(m.MaxLife == int.MaxValue, "Large monster HP capped");
        MonsterDifficultyEngine.ScaleLife(m, original, 1);
        Check(m.MaxLife == 1_000_000_000 && m.Life == 100_000_000, "Capped HP restored");
        m.MaxLife = 100;
        m.Life = 75;
        var area = new GameArea(321);
        area.Monsters.Add(m.ObjectId, m);
        using var settings = new SystemSettingsCoordinator(_ => { });
        // Game's shield service needs the complete live skill and monster catalogs.
        // Verify it is notified exactly once per HP change without loading user data.
        var shields = new List<uint>();
        using var engine = new MonsterDifficultyEngine(state, settings, _ => { }, (a, id, monster) => shields.Add(monster.MaxLife));
        engine.Attach(area, null, null, false);
        engine.Attach(area, null, null, false);
        var active = new MonsterDifficultyConfig { Enabled = true, GlobalHpMultiplier = 2,
            GlobalSpeedPct = 10, PrivateLeague = new() { Enabled = true, MonsterDamagePlusPct = 30, MonsterSpeedPlusPct = 15 } };
        state.SetDifficultyConfig(new() { Monsters = active }, "difficulty");
        area.Systems.Run(area);
        Check(m.MaxLife == 200 && m.Life == 150 && area.Systems.All.Count == 1, "One area handler, scaled monster life");
        Check(m.Effects.MovementPct == 25 && m.Effects[Stat.AttackAndCastSpeedPlusPct] == 25
            && m.Effects[Stat.DamagePlusPct] == 30, "Monster stats read by game");
        m.Life = 60;
        state.SetDifficultyConfig(new(), "difficulty");
        area.Systems.Run(area);
        Check(m.MaxLife == 100 && m.Life == 30 && m.Effects.MovementPct == 0
            && !m.TemporaryStats.ContainsKey(MonsterDifficultyEngine.TempStatsKey), "Turning difficulty off preserves damage");
        state.SetDifficultyConfig(new() { Monsters = active }, "difficulty");
        area.Step(2, .03);
        engine.Dispose();
        area.Step(3, .06);
        Check(m.MaxLife == 100 && m.Life == 30 && m.Effects.MovementPct == 0 && area.Systems.All.Count == 0,
            "Hot unload reverts monsters and removes area handler");
        Check(shields.SequenceEqual(new uint[] { 200, 100, 200, 100 }), "One shield sync per health change");
        state.SetDifficultyConfig(new(), "difficulty");
    }

    static void Settings()
    {
        var original = SystemSettings.Default.Values;
        double xp = GameServer.Core.World.Progression.ExperienceMultiplier;
        int origPassives = GameServer.Core.World.Progression.PassivePointsPerLevel;
        int origMaxLvl = GameServer.Core.World.Progression.MaxLevel;
        const string lo = "delve_reward_min_items", hi = "delve_reward_max_items", density = "monster_pack_density_multiplier";
        try
        {
            var data = new Dictionary<string, double>
            {
                [lo] = 15, [hi] = 20, [density] = 2, ["experience_multiplier"] = 3,
                ["passive_points_per_level"] = 1, ["max_level"] = 100,
            };
            SystemSettings.Default.Replace(data);
            GameServer.Core.World.Progression.ExperienceMultiplier = 7;
            GameServer.Core.World.Progression.PassivePointsPerLevel = 1;
            GameServer.Core.World.Progression.MaxLevel = 100;
            using var c = new SystemSettingsCoordinator(_ => { });
            c.SetLayer("difficulty", multipliers: new Dictionary<string, double> { [density] = 2 });
            c.SetLayer("leagues", new Dictionary<string, double>
                {
                    [lo] = 40, ["passive_points_per_level"] = 2, ["max_level"] = 90,
                },
                new Dictionary<string, double> { [density] = 1.25, ["experience_multiplier"] = 2 });
            Check(SystemSettings.Default.Get(hi) == 40 && SystemSettings.Default.Get(density) == 5
                && GameServer.Core.World.Progression.ExperienceMultiplier == 6
                && GameServer.Core.World.Progression.PassivePointsPerLevel == 2
                && GameServer.Core.World.Progression.MaxLevel == 90, "Layered density, experience, passive points and max level");
            c.SetLayer("leagues", new Dictionary<string, double> { [hi] = 10 });
            Check(SystemSettings.Default.Get(lo) == 10 && SystemSettings.Default.Get(hi) == 10
                && GameServer.Core.World.Progression.ExperienceMultiplier == 7
                && GameServer.Core.World.Progression.PassivePointsPerLevel == 1
                && GameServer.Core.World.Progression.MaxLevel == 100, "Independent lower Delve cap and Progression restores");
            c.ClearLayer("leagues");
            Check(SystemSettings.Default.Get(lo) == 15 && SystemSettings.Default.Get(hi) == 20
                && SystemSettings.Default.Get(density) == 4, "Temporary bound restored, difficulty retained");
            c.ClearLayer("difficulty");
            data[density] = 3;
            SystemSettings.Default.Replace(data);
            c.SetLayer("difficulty", multipliers: new Dictionary<string, double> { [density] = 2 });
            Check(SystemSettings.Default.Get(density) == 6, "Re-enabling uses the current server baseline");
            c.ClearLayer("difficulty");
            Check(SystemSettings.Default.Get(density) == 3, "Server baseline retained");
        }
        finally
        {
            SystemSettings.Default.Replace(original);
            GameServer.Core.World.Progression.ExperienceMultiplier = xp;
            GameServer.Core.World.Progression.PassivePointsPerLevel = origPassives;
            GameServer.Core.World.Progression.MaxLevel = origMaxLvl;
        }
    }

    static void Leagues()
    {
        foreach (var p in LeagueStatCatalog.Params)
        {
            var steps = (p.DefaultValue - p.Min) / p.Step;
            if (p.DefaultValue < p.Min || p.DefaultValue > p.Max || Math.Abs(steps - Math.Round(steps)) > 1e-6)
                throw new InvalidOperationException($"Invalid league default {p.Key}");
        }
        Check(LeagueStatCatalog.Params.Count == LeagueStatCatalog.ByKey.Count, "League default steps and unique keys");
        foreach (var param in LeagueStatCatalog.Params.Where(p => LeagueMechanicsEngine.IsCount(p.StatId)))
        {
            var bonus = new LeagueMechanicsConfig { Enabled = true, Values = new() { [param.Key] = 2 } };
            var counts = new Dictionary<uint, int>();
            LeagueMechanicsEngine.ApplyMapStats(bonus, counts);
            Check(counts.Count == 0, param.Key + " cannot start a missing encounter");
            counts[param.StatId] = 1;
            LeagueMechanicsEngine.ApplyMapStats(bonus with { Enabled = false }, counts);
            LeagueMechanicsEngine.ApplyMapStats(bonus with { Values = new() { [param.Key] = 0 } }, counts);
            Check(counts[param.StatId] == 1, param.Key + " neutral");
            LeagueMechanicsEngine.ApplyMapStats(bonus, counts);
            Check(counts[param.StatId] == 3, param.Key + " adds to an explicit stat");
        }
        Dictionary<uint, int> stats = new() { [Stat.MapRitualTributePlusPct] = 10 };
        LeagueMechanicsEngine.ApplyMapStats(new()
        {
            Enabled = true,
            Values = new() { ["ritual_tribute_map"] = 20, ["ritual_tribute_player"] = 50, ["shrine_extra_effects"] = 3 },
            CustomMapStats = [new() { StatId = Stat.MapRitualTributePlusPct, Value = 4 }],
        }, stats);
        Check(stats[Stat.MapRitualTributePlusPct] == 84 && stats[Stat.MapShrinesHaveXAdditionalEffects] == 3,
            "Map, character, Atlas and custom contributions stack");
        var forest = new LeagueMechanicsConfig
        {
            Enabled = true,
            Values = new() { ["wildwood_force"] = 1, ["wildwood_min_light"] = 15, ["wildwood_max_light"] = 25,
                ["wildwood_wild"] = 10, ["wildwood_vivid"] = 20, ["wildwood_primal"] = 30,
                ["faridun_ritual"] = 40, ["faridun_legion"] = 1 }
        };
        stats.Clear();
        LeagueMechanicsEngine.ApplyMapStats(forest, stats);
        Check(stats.Count == 5 && stats[Stat.MapAzmeriLeague] == 1 && stats[Stat.MapAzmeriFogMinRadiusPlusPct] == 15
            && stats[Stat.MapAzmeriFogMaxRadiusPlusPct] == 25 && stats[Stat.MapRitualFaridunPctChanceFaridunReward] == 40
            && stats[Stat.MapLegionFaridunReplaceMarakethFaction] == 1, "Wildwood and Faridun use Core map stats only");
        var sheet = new StatSheet(null!);
        LeagueMechanicsEngine.ApplyPlayerStats(forest, sheet);
        Check(sheet.Added.Count == 3 && sheet.Added[Stat.AzmeriVoodooShamanWispsFoundPlusPct] == 10
            && sheet.Added[Stat.AzmeriWardenWispsFoundPlusPct] == 20 && sheet.Added[Stat.AzmeriPrimalistWispsFoundPlusPct] == 30,
            "Wisp colours route to the matching character stats");
        var disabled = new StatSheet(null!);
        LeagueMechanicsEngine.ApplyPlayerStats(forest with { Enabled = false }, disabled);
        Check(disabled.Added.Count == 0, "No wisps bonus when disabled");
        var veins = new LeagueMechanicsEngine.Veins(0, 100);
        Check(veins.Check(0, 120) == 0 && veins.Check(1, 150) == 30 && veins.Check(1, 150) == 0
            && veins.Check(3, 150) == 0 && veins.Check(7, 154) == 4, "Only new credited deposits, once per account");
        const string initial = """{"Azurite":20,"Flares":5,"Upgrades":[1,2],"extra":true}""";
        string? updated = LeagueMechanicsEngine.AddAzurite(initial, 30, out uint sum);
        using var json = JsonDocument.Parse(updated!);
        Check(sum == 50 && json.RootElement.GetProperty("Upgrades")[1].GetInt32() == 2
            && json.RootElement.GetProperty("extra").GetBoolean(), "Preserving Delve equipment and other keys");
        Check(LeagueMechanicsEngine.AddAzurite("""{"azurite":4294967294}""", 30, out uint high) is not null
            && high == uint.MaxValue && LeagueMechanicsEngine.AddAzurite(initial, 0, out _) is null, "Azurite bound and zero");
    }

    static void Crafting()
    {
        var stock = new ModCatalog.Mod(1, "test", 1, "test", 1, ItemRolls.Prefix, 80, [])
        {
            SpawnWeights = [("ring", 10), ("default", 6)], GenerationWeights = [("ring", 50)]
        };
        HashSet<string> tags = ["ring", "default"];
        var cfg = new CraftPoolsConfig { Enabled = true, HighTierWeightMultiplier = 2, InfluenceWeightMultiplier = 3 };
        var rule = new CraftPoolRule { WeightMultiplier = 4, LevelOverride = 55, DomainOverride = 10 };
        ModCatalog.Mod Change(CraftPoolRule r) => ModCatalogBridge.ApplyPoolRule(stock, cfg, r, "influence");
        Check(Change(rule).WeightFor(tags) == 120 && Change(rule).Level == 55 && Change(rule).Domain == 10,
            "Craft multipliers, level, domain, generation tags");
        Check(Change(rule with { ExtraTagWeights = [new("ring", 0)] }).WeightFor(tags) == 0
            && Change(rule with { ExtraTagWeights = [new("ring", 8)] }).WeightFor(tags) == 4,
            "Extra tag weights override scaled weights, including zero");
        Check(Change(rule with { RemoveFromPool = true }).WeightFor(tags) == 0
            && ModCatalogBridge.ApplyPoolRule(stock, new(), rule, "influence").WeightFor(tags) == 5
            && stock.WeightFor(tags) == 5, "Removed, inactive and stock pool isolation");
        var rates = new SynthesisSourceChances { UniqueMobPct = 0, MapBossPct = 15, SynthesisBossPct = 93 };
        Check(SynthesisEngine.MonsterChance(MonsterRarity.Unique, false, "Other", "Synthesis", rates) == 0
            && SynthesisEngine.MonsterChance(MonsterRarity.Unique, true, "Other", "Synthesis", rates) == 93
            && SynthesisEngine.MonsterChance(MonsterRarity.Unique, true, "Other", "Map", rates) == 15, "Synthesis boss scope");
        var inv = new PlayerInventories();
        var cursor = inv.Add(PlayerInventories.Cursor, 0, 0, new Item(1, [], 0) { Synthesised = true });
        var changed = cursor.Item with { Quality = 20 };
        inv.Add(PlayerInventories.MainInventory, 0, 0, new Item(2, [], 0) { StackSize = 6 });
        Check(SynthesisEngine.TryReroll(inv, cursor, changed, 2, 7).Updated is null
            && inv.Items(PlayerInventories.Cursor)[0] == cursor && inv.Count(PlayerInventories.MainInventory, 2) == 6, "Failed payment is isolated");
        Check(SynthesisEngine.TryReroll(inv, cursor, changed, 2, 4).Updated?.Item == changed
            && inv.Count(PlayerInventories.MainInventory, 2) == 2, "Reroll and payment");
        Check(SynthesisEngine.TryReroll(inv, cursor, cursor.Item, 2, 2).Payment is null
            && inv.Count(PlayerInventories.MainInventory, 2) == 2, "Stale cursor not charged");
        var options = new SynthesisPoolCandidate[] { new(stock, 1, null, false), new(stock, 2, null, true) };
        Check(SynthesisEngine.PickSynthesisImplicits(options, 3, new(1)).Count == 1,
            "Synthesis reports the actual count of compatible implicits");
        var stat = new ModCatalog.ModStat(1, -3, -1);
        var baseMod = stock with { Stats = [stat] };
        Check(ModCatalogBridge.ComputeEffectiveBenchRange(baseMod, 0, new() { Enabled = true, RollMultiplier = 2 }) == (-6, -2),
            "Negative bench ranges");
        Check(ModCatalogBridge.CreateSafeItemMod(baseMod, ModSection.Implicit, new(1),
            [new(0, int.MinValue, int.MaxValue)]) is not null, "Full stat range roll");

        // Vaal gem corruption defaults, backward compatibility and normalization.
        var defaultGems = new VaalGemWeights();
        var defaultCrafting = new CraftingPoolsConfig();
        Check(defaultGems.IsDefault && !defaultGems.HasAnyGuarantee
            && defaultCrafting.IsDefault && !defaultCrafting.AnyActive,
            "Vaal gem corruption defaults are neutral");
        var webOpts = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var fromEmpty = JsonSerializer.Deserialize<VaalGemWeights>("{}", webOpts)!;
        Check(fromEmpty.IsDefault && !fromEmpty.HasAnyGuarantee,
            "Empty VaalGemWeights JSON preserves neutral defaults");
        const string legacyGemsJson = """
            {"noChange":0,"levelChange":100,"qualityChange":0,"vaalGem":0,"levelUpChancePct":100,"qualityUpChancePct":50}
            """;
        var fromLegacy = JsonSerializer.Deserialize<VaalGemWeights>(legacyGemsJson, webOpts)!;
        Check(!fromLegacy.IsDefault && !fromLegacy.HasAnyGuarantee
            && !fromLegacy.GuaranteeLevelPlusOne && !fromLegacy.GuaranteeQuality23 && !fromLegacy.GuaranteeVaalGem
            && Math.Abs(fromLegacy.LevelChange - 100.0) < 1e-6 && Math.Abs(fromLegacy.LevelUpChancePct - 100.0) < 1e-6,
            "Legacy VaalGemWeights JSON without guarantee flags deserializes cleanly");
        var legacyVaalCfg = JsonSerializer.Deserialize<VaalCorruptionConfig>("""{"enabled":true,"gems":{"levelChange":80,"noChange":20}}""", webOpts)!;
        Check(legacyVaalCfg.Enabled && !legacyVaalCfg.Gems.HasAnyGuarantee && !legacyVaalCfg.Gems.IsDefault,
            "Legacy VaalCorruptionConfig JSON preserves weights with guarantees off");
        var guaranteedAll = BalanceStudioState.NormalizeCrafting(new CraftingPoolsConfig
        {
            Vaal = new VaalCorruptionConfig
            {
                Enabled = true,
                Gems = new VaalGemWeights
                {
                    NoChange = 0, LevelChange = 0, QualityChange = 0, VaalGem = 0,
                    GuaranteeLevelPlusOne = true, GuaranteeQuality23 = true, GuaranteeVaalGem = true,
                }
            }
        });
        Check(guaranteedAll.Vaal.Gems is { HasAnyGuarantee: true, IsDefault: false, GuaranteeLevelPlusOne: true, GuaranteeQuality23: true, GuaranteeVaalGem: true },
            "NormalizeCrafting preserves all Vaal gem guarantee flags even with zero weights");
        string serializedGems = JsonSerializer.Serialize(guaranteedAll.Vaal.Gems, webOpts);
        Check(serializedGems.Contains("\"guaranteeLevelPlusOne\":true", StringComparison.Ordinal)
            && serializedGems.Contains("\"guaranteeQuality23\":true", StringComparison.Ordinal)
            && serializedGems.Contains("\"guaranteeVaalGem\":true", StringComparison.Ordinal)
            && !serializedGems.Contains("isDefault", StringComparison.OrdinalIgnoreCase)
            && !serializedGems.Contains("hasAnyGuarantee", StringComparison.OrdinalIgnoreCase),
            "Serialized VaalGemWeights exposes guarantee flags and hides computed properties");
    }

    static void Gamba(BalanceStudioState state)
    {
        var chance = new ChanceGambaConfig();
        Check(Math.Abs(chance.BaseUniqueChancePct - OrbOfChanceUnique.ActiveBaseUniqueChance * 100) < 1e-7, "Live Orb of Chance baseline");
        Check(Math.Abs((chance with { BaseUniqueChancePct = 10 }).Probability(0.203, 0.406) - 0.05) < 1e-9
            && chance.Probability(0, 1) == 0, "Chance pool weight cap and empty base");
        state.SetGambaItemWeight("chance", "Example", 0);
        state.SetGambaItemWeight("stacked", "Card", 7);
        state.UpdateGamba(g => g.WithForm(new() { Chance = new() { BaseUniqueChancePct = 2 } }));
        var g = state.Current.Gamba;
        Check(g.Chance.UniqueWeights["Example"] == 0 && g.StackedDeck.CardWeights["Card"] == 7
            && Math.Abs(g.Chance.BaseUniqueChancePct - 2) < 1e-9, "Form preserves separately saved weights");
        var preview = g.WithForm(new() { Chance = new() { UniqueWeights = new() { ["Example"] = 3 } } }, true);
        Check(preview.Chance.UniqueWeights["Example"] == 3 && g.Chance.UniqueWeights["Example"] == 0, "Simulation weight patch isolated");

        // Q1-3: vendor gold gamble pricing by current character level
        Check(!new GambaBalanceConfig().PriceByCharacterLevel
            && !JsonSerializer.Deserialize<GambaBalanceConfig>("{}")!.PriceByCharacterLevel
            && new GambaBalanceConfig().IsEmpty
            && !new GambaBalanceConfig().AnyActive,
            "Vendor gamble pricing defaults to vanilla off");
        Check(GambaHooks.CoreOfferCount == 49, "All 49 core gamble offers are registered");

        var accessDefaults = new AccessConfig();
        var baseSnap = state.Current;
        int countOff = RevisionHistoryService.CountActiveEdits(baseSnap with { Gamba = g with { PriceByCharacterLevel = false } }, accessDefaults);
        int countOn = RevisionHistoryService.CountActiveEdits(baseSnap with { Gamba = g with { PriceByCharacterLevel = true } }, accessDefaults);
        Check(countOn == countOff + 1, "RevisionHistoryService counts vendor gamble pricing toggle");

        const string owner = "gamba-price-check";
        var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
            new HashSet<string> { owner });
        var layout = new AreaLayout(1, "Test", 50, 50, 1, 1, (_, _) => true, []);
        var player = new Player(layout, 1, 1) { Instance = new(), LeagueModule = league };
        static ItemCatalog.BaseType StubBase(int row, string id, string name) =>
            new(row, id, name, (uint)row, 1, 1, 0, [], 0);
        var coreSamples = new (ItemCatalog.BaseType Base, string Tab, GambaHooks.CoreGamblePriceGroup Group)[]
        {
            (StubBase(1, "Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordGamble", "Random Two Hand Sword"), "Weapons", GambaHooks.CoreGamblePriceGroup.Heavy),
            (StubBase(2, "Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSwordGamble", "Random One Hand Sword"), "Weapons", GambaHooks.CoreGamblePriceGroup.Light),
            (StubBase(3, "Metadata/Items/Quivers/QuiverGamble", "Random Quiver"), "Off hand", GambaHooks.CoreGamblePriceGroup.Quiver),
            (StubBase(4, "Metadata/Items/Belts/BeltGamble", "Random Belt"), "Jewellery", GambaHooks.CoreGamblePriceGroup.Belt),
            (StubBase(5, "Metadata/Items/Rings/RingGamble", "Random Ring"), "Jewellery", GambaHooks.CoreGamblePriceGroup.Ring),
            (StubBase(6, "Metadata/Items/Amulets/AmuletGamble", "Random Amulet"), "Jewellery", GambaHooks.CoreGamblePriceGroup.Amulet),
        };
        var customIdBase = StubBase(99, "Metadata/Items/Custom/CustomGamble", "Custom Offer");
        var ringBase = coreSamples[4].Base;
        GambleWindow BuildWindow(int charLevel, int priceLevel)
        {
            var win = new GambleWindow(player, "Metadata/NPC/Act1/Faustus", charLevel, priceLevel);
            foreach (var sample in coreSamples)
                win.Offers.Add(new(sample.Base, GambaHooks.GamblePrice(sample.Group, win.PriceLevel), _ => null, sample.Tab));
            win.Offers.Add(new(customIdBase, 5000, _ => null, "Jewellery"));
            win.Offers.Add(new(ringBase, GambaHooks.GamblePrice(GambaHooks.CoreGamblePriceGroup.Ring, win.PriceLevel), _ => null, "Idols"));
            win.Offers.Add(new(ringBase, 1234, _ => null, "Jewellery"));
            return win;
        }
        void AssertCustomUntouched(GambleWindow win, int floorLevel)
        {
            Check(win.Offers[6].Gold == 5000, "Custom offer id untouched");
            Check(win.Offers[7].Gold == GambaHooks.GamblePrice(GambaHooks.CoreGamblePriceGroup.Ring, floorLevel), "Core id in custom tab untouched");
            Check(win.Offers[8].Gold == 1234, "Core offer with custom price untouched");
        }

        using var hooks = new GambaHooks(state, null!, null!, _ => { });
        try
        {
            hooks.Register(owner);

            // Default false: low-level alt still sees vanilla league floor price.
            state.UpdateGamba(cur => cur with { PriceByCharacterLevel = false });
            Check(!hooks.BuildChatSummary().Contains("VendorPrice=CharLevel", StringComparison.Ordinal), "Chat summary omits disabled price toggle");
            var winOff = BuildWindow(charLevel: 10, priceLevel: 68);
            GameEvents.RunGambles(winOff);
            for (int i = 0; i < coreSamples.Length; i++)
                Check(winOff.Offers[i].Gold == GambaHooks.GamblePrice(coreSamples[i].Group, 68),
                    $"Disabled toggle preserves vanilla price for {coreSamples[i].Group}");
            AssertCustomUntouched(winOff, 68);

            // Enabled true: persistence round-trip, chat summary, low-level alt repriced below vanilla floor.
            state.UpdateGamba(cur => cur with { PriceByCharacterLevel = true });
            Check(new BalanceStudioState(_ => { }).Current.Gamba.PriceByCharacterLevel, "PriceByCharacterLevel=true survives reload");
            Check(hooks.BuildChatSummary().Contains("VendorPrice=CharLevel", StringComparison.Ordinal), "Chat summary reports enabled price toggle");
            var winLow = BuildWindow(charLevel: 10, priceLevel: 68);
            GameEvents.RunGambles(winLow);
            for (int i = 0; i < coreSamples.Length; i++)
            {
                uint expected = GambaHooks.GamblePrice(coreSamples[i].Group, 10);
                uint floor = GambaHooks.GamblePrice(coreSamples[i].Group, 68);
                Check(winLow.Offers[i].Gold == expected && expected < floor,
                    $"Enabled toggle reprices {coreSamples[i].Group} to character level 10 ({expected} < {floor})");
            }
            AssertCustomUntouched(winLow, 68);

            // Character already at or above league floor (and clamped sub-4 case) keeps intact pricing.
            foreach (var (cl, pl) in new[] { (68, 68), (80, 68), (1, 4) })
            {
                var winSafe = BuildWindow(cl, pl);
                GameEvents.RunGambles(winSafe);
                int effectiveFloor = Math.Max(cl, pl);
                for (int i = 0; i < coreSamples.Length; i++)
                    Check(winSafe.Offers[i].Gold == GambaHooks.GamblePrice(coreSamples[i].Group, effectiveFloor),
                        $"Price intact at charLevel={cl}, priceLevel={pl} for {coreSamples[i].Group}");
                AssertCustomUntouched(winSafe, effectiveFloor);
            }

            // Dispose unsubscribes from GameEvents.Gambles immediately.
            hooks.Dispose();
            var winAfterDispose = BuildWindow(charLevel: 10, priceLevel: 68);
            GameEvents.RunGambles(winAfterDispose);
            for (int i = 0; i < coreSamples.Length; i++)
                Check(winAfterDispose.Offers[i].Gold == GambaHooks.GamblePrice(coreSamples[i].Group, 68),
                    $"Disposed hook no longer reprices {coreSamples[i].Group}");

            state.UpdateGamba(cur => cur with { PriceByCharacterLevel = false });
            Check(!new BalanceStudioState(_ => { }).Current.Gamba.PriceByCharacterLevel, "PriceByCharacterLevel=false survives reload");
        }
        finally
        {
            hooks.Dispose();
            GameEventOwners.Release(owner, GameEventOwners.ModuleRank);
            state.UpdateGamba(cur => cur with { PriceByCharacterLevel = false });
        }
    }

    static void GemsAndUniques(BalanceStudioState state)
    {
        using var hooks = new GemBalanceHooks(state, new GemCatalogBridge());
        hooks.Register("verify-gems");
        var original = GameEvents.GemLevelStats.Revision;
        Check(IdolSystemService.DropLevel(82, MonsterRarity.Magic) == 83
            && IdolSystemService.DropLevel(82, MonsterRarity.Rare) == 84
            && IdolSystemService.DropLevel(99, MonsterRarity.Unique) == 100, "Idol item level by rarity");
        var idols = new IdolBalanceConfig { Enabled = true, DropRate = 100 };
        Check(IdolSystemService.RollCount(idols, MonsterRarity.Unique, 1, new Random(11)) == 5
            && IdolSystemService.RollCount(idols with { Enabled = false }, MonsterRarity.Unique, 1, new Random(11)) == 0
            && IdolSystemService.RollCount(idols, MonsterRarity.Unique, 0, new Random(11)) == 0, "Idol cap, off and zero quantity");
        state.SetGemOverride("Example", new() { DamagePct = 10, DamagePerLevelPct = 2 });
        var values = new Dictionary<uint, int>();
        GameEvents.RunGemLevelStats("Example", 6, values);
        Check(GameEvents.GemLevelStats.Revision > original && values.GetValueOrDefault(Stat.ActiveSkillDamagePlusPctFinal) == 20,
            "Gem edit invalidates live skills and applies scaling");
        state.SetGemOverride("Example", new() { DamagePct = 7 });
        values.Clear();
        GameEvents.RunGemLevelStats("Example", 6, values);
        Check(values.GetValueOrDefault(Stat.ActiveSkillDamagePlusPctFinal) == 7, "Replacing gem does not stack hooks");
        state.ResetAllGems();
        values.Clear();
        GameEvents.RunGemLevelStats("Example", 6, values);
        Check(values.Count == 0, "Gem reset removes effects");
        values[1] = 100;
        values[2] = 12;
        values[3] = 11;
        GemBalanceHooks.ApplyStatDelta([(1, 90), (2, 6), (3, 11)], [(1, 95), (2, 20)], values, new() { ["#2"] = 12 });
        Check(values[1] == 105 && values[2] == 12 && values[3] == 0, "Quality delta respects exact overrides and disappearing stats");
        Check(UniqueBalanceHooks.RequirementRoll(1, 22) == ("LevelRequirementOverrideUnique__1", 22)
            && UniqueBalanceHooks.RequirementRoll(5, 2) == ("LevelRequirementOverrideUnique__5", 2), "Hidden level rolls");
        state.SetGemOverride("Example", new() { StatOverrides = new() { [$"#{Stat.BaseCooldownCount}"] = 0 } });
        values.Clear();
        values[Stat.BaseCooldownCount] = 1;
        GameEvents.RunGemLevelStats("Example", 20, values);
        Check(values.GetValueOrDefault(Stat.SkillIgnoresCooldown) == 1
            && values.GetValueOrDefault(Stat.VirtualSkillIgnoresCooldown) == 1
            && values.GetValueOrDefault(Stat.VirtualTotalCooldownCount) == 0, "Zero base_cooldown_count sets SkillIgnoresCooldown");
        state.SetGemOverride("Example", new() { StatOverrides = new() { [$"#{Stat.BaseCooldownCount}"] = 4 } });
        values.Clear();
        values[Stat.BaseCooldownCount] = 1;
        GameEvents.RunGemLevelStats("Example", 20, values);
        Check(values.GetValueOrDefault(Stat.BaseAddedCooldownCount) == 3, "Positive base_cooldown_count adds cooldown charges");
        state.ResetAllGems();
        Check(!UniqueBalancePresets.IsLowerIsBetter("local_armour_and_energy_shield_+%")
            && !UniqueBalancePresets.IsLowerIsBetter("base_maximum_life")
            && UniqueBalancePresets.IsLowerIsBetter("local_charges_used_+%")
            && UniqueBalancePresets.IsLowerIsBetter("lose_x_mana_when_you_use_skill")
            && UniqueBalancePresets.IsLowerIsBetter("local_chaos_damage_taken_per_minute_during_flask_effect")
            && !UniqueBalancePresets.IsLowerIsBetter("enemy_damage_taken_+%"),
            "IsLowerIsBetter distinguishes drawback stats from normal/enemy stats");
        Check(UniqueBalancePresets.StatChangeDirection(180, 220, 245, 295, false) == "buff"
            && UniqueBalancePresets.StatChangeDirection(180, 220, 150, 190, false) == "nerf"
            && UniqueBalancePresets.StatChangeDirection(180, 220, 180, 220, false) == "unchanged"
            && UniqueBalancePresets.StatChangeDirection(50, 100, 40, 120, false) == "neutral"
            && UniqueBalancePresets.StatChangeDirection(-50, -30, -20, -10, false) == "buff"
            && UniqueBalancePresets.StatChangeDirection(-50, -30, -70, -50, false) == "nerf"
            && UniqueBalancePresets.StatChangeDirection(40, 60, 20, 30, true) == "buff"
            && UniqueBalancePresets.StatChangeDirection(40, 60, 50, 70, true) == "nerf",
            "StatChangeDirection handles buffs, nerfs, negative softening, and LowerIsBetter");
    }

    static void WaveOne(string repo)
    {
        const string owner = "wave-one-check", account = "WaveTester";
        var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
            new HashSet<string> { owner });
        var layout = new AreaLayout(1, "Test", 50, 50, 1, 1, (_, _) => true, []);
        Player Peer(string ip, string name)
        {
            var p = new Player(layout, 1, 1) { Instance = new(), LeagueModule = league };
            p.Character.Account = name;
            typeof(Connection).GetProperty("Session", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .SetValue(p.Connection, new Session(ip, null!, null!));
            return p;
        }

        var local = Peer("127.0.0.1:18200", account);
        var guest = Peer("192.168.1.5:32220", "Guest");
        var admin = Peer("192.168.1.6:32220", "Boss");
        var access = new AccessControl(Console.WriteLine);
        string[] commands = ["bs_gem", "bs_unique", "bs_idol", "bs_idol_rescale", "bs_exciting", "bs_fast", "bs_fast_xp", "bs_fast_speed"];
        access.Update(_ => new AccessConfig());
        foreach (var cmd in commands)
            Check(access.CanRunBalanceStudioCommand(local, cmd) && access.EvaluateCommand(local, "/" + cmd).Allowed
                && !access.CanRunBalanceStudioCommand(guest, cmd) && !access.EvaluateCommand(guest, "/" + cmd).Allowed,
                "Local-only default access for " + cmd);
        Check(access.CanRunBalanceStudioCommand(Peer("[::ffff:127.0.0.1]:18200", account), "bs_fast", true)
            && access.CanRunBalanceStudioCommand(Peer("[::1]:18200", account), "bs_unique")
            && !access.CanRunBalanceStudioCommand(Peer("", account), "bs_unique")
            && access.EvaluateCommand(guest, "/bs_claim").Allowed, "Loopback, unknown peer and public command");
        access.Update(c => c with { AdminAccounts = ["boss"] });
        Check(commands.All(cmd => access.CanRunBalanceStudioCommand(admin, cmd)
            && !access.CanRunBalanceStudioCommand(local, cmd) && !access.CanRunBalanceStudioCommand(guest, cmd)),
            "Explicit admins take precedence with firewall off");
        access.Update(c => c with { CommandFirewallEnabled = true, AdminAccounts = [], AllowLockoutWithEmptyAdmins = true });
        Check(!access.CanRunBalanceStudioCommand(local, "bs_gem"), "Explicit lockout respected");

        var player = new Player(layout, 2, 2) { Instance = new(), LeagueModule = league };
        Program.DriveByServer(player, "wave", new ServerDriven(EarnsProgress: true));
        player.Character.Account = account;
        player.Character.Name = "WaveHero";
        var state = new BalanceStudioState(Console.WriteLine);
        state.SetCosmeticsConfig(new() { Pets = new() { Enabled = false } });
        using var cosmetics = new CosmeticsDropsEngine(state, Path.Combine(repo, "Mods/Binaries/balance-studio"), Console.WriteLine);
        using var pets = new PetAutoLootEngine(state, cosmetics, null!, Console.WriteLine);
        pets.TickAsync(player, .033).GetAwaiter().GetResult();
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) pets.TickAsync(player, .033).GetAwaiter().GetResult();
        Check(GC.GetAllocatedBytesForCurrentThread() == start && pets.TryGetOnlinePlayer(account) is null,
            "Disabled pet ticks allocate nothing and do not track online players");
        int code = cosmetics.PickFrom(player, null, true, new Random(42), petsOnly: true);
        Check(code > 0 && CosmeticsDropsEngine.IsPet(cosmetics.Cosmetics[code - 1]), "Indexed pet pool");
        var pet = cosmetics.Cosmetics[code - 1];
        Check(cosmetics.CountOwnedPets(account) == 0 && cosmetics.SaveOf(player).OwnedPetCount == 0
            && cosmetics.AdminGrantCosmetic(account, pet.Hash) && cosmetics.CountOwnedPets(player) == 1
            && cosmetics.AdminGrantCosmetic(account, pet.Hash) && cosmetics.CountOwnedPets(player) == 1
            && cosmetics.AdminRevokeCosmetic(account, pet.Hash) && cosmetics.CountOwnedPets(player) == 0,
            "Pet count cache tracks grants, duplicates and revocation");
        var sourcePet = cosmetics.Pets.First(p => cosmetics.SourceOf(p) is not null && cosmetics.Droppable(p));
        string source = cosmetics.SourceOf(sourcePet)!;
        int fromSource = cosmetics.PickFrom(player, source, false, new Random(7), priced: true, petsOnly: true);
        Check(fromSource > 0 && cosmetics.SourceOf(cosmetics.Cosmetics[fromSource - 1]) == source
            && CosmeticsDropsEngine.IsPet(cosmetics.Cosmetics[fromSource - 1]), "Pet pool honors resolved source");
        state.SetCosmeticsConfig(state.Current.Cosmetics with { Drops = cosmetics.Cfg with { AlwaysOwnedKinds = ["Pet"] } });
        Check(cosmetics.PickFrom(player, null, false, new Random(7), petsOnly: true) == 0, "Drop pools follow config reloads");

        var ground = player.Instance.Ground;
        var drop = new WorldItemObject(1, 2, new Item(1, [], 0));
        uint id = ground.Add(drop, player, shared: false);
        var held = GroundAllocation.For(player, 60000, 17);
        ground.Allocate(id, held);
        try { PetAutoLootEngine.TakeAndSave(player, id, drop, () => throw new IOException("save failed")); }
        catch (IOException) { }
        Check(ReferenceEquals(ground.Get(id), drop) && ground.Origin(id) == (player, false)
            && ground.AllocationOf(id) == held, "Failed pickup preserves id, origin and allocation");
        Check(PetAutoLootEngine.TakeAndSave(player, id, drop, () => new(1, 0, 0, drop.Item)) != null
            && ground.Get(id) is null, "Committed pickup leaves no ground copy");

        state.SetChallengesConfig(new() { Enabled = true, AnnounceGlobally = false,
            Challenges = [new() { Id = "kills", ConditionType = "kill_monsters", TargetValue = 2 }] });
        var errors = new List<string>();
        using var telemetry = new PlayerTelemetryService(null!, errors.Add);
        using var challenges = new ChallengesEngine(state, telemetry, cosmetics, null!, errors.Add);
        try
        {
            telemetry.Register(owner);
            challenges.Register(owner);
            var monster = new SpawnedMonster("dummy", new GameServer.Core.World.PlayerWalk(10, 10, 2), 1, 1, 101) { Hostile = true };
            var kill = new KillContext(player, monster, "dummy", (1, 1));
            void Kill() => GameEvents.RunKill(kill).GetAwaiter().GetResult();
            string path = ChallengesEngine.ProgressFilePath;
            var before = File.GetLastWriteTimeUtc(path);
            Kill();
            Check(challenges.Dirty && File.GetLastWriteTimeUtc(path) == before, "Kill only marks progress dirty: " + string.Join(", ", errors));
            Kill();
            challenges.FlushBackground();
            Check(!challenges.Dirty && challenges.GetAccountSaveCopy(account).Challenges["kills"] is { Completed: true, Progress: 2 },
                "Background flush persists completion");
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-1));
            var saved = File.GetLastWriteTimeUtc(path);
            Kill();
            challenges.FlushBackground();
            Check(!challenges.Dirty && File.GetLastWriteTimeUtc(path) == saved && telemetry.GetSnapshot(account)?.TotalKills == 3,
                "Post-target kills never dirty or rewrite progress");

            int continued = 0, logs = 0;
            var guard = new HookGuard("test", _ => logs++);
            using var broken = GameEvents.Kill.Add(owner, guard.Wrap<KillContext>(_ => throw new InvalidOperationException()));
            using var tail = GameEvents.Kill.Add(owner, _ => continued++);
            Kill();
            Kill();
            Check(continued == 2 && logs == 1, "Kill continues after error and throttles logging");
            using var stats = GameEvents.PlayerStatSources.Add(owner, new HookGuard("test", _ => logs++)
                .Stats((_, _) => throw new InvalidOperationException()));
            using var after = GameEvents.PlayerStatSources.Add(owner, (_, input) => { input[2] = 42; return input; });
            var values = GameEvents.WithPlayerStatSources(player, new() { [1] = 21 });
            Check(values[1] == 21 && values[2] == 42 && logs == 2, "Stat sources survive a failed hook");

            state.SetChallengesConfig(new() { Enabled = true, AnnounceGlobally = false,
                Challenges = [new() { Id = "long", ConditionType = "kill_monsters", TargetValue = 100 }] });
            Kill();
            Check(challenges.Dirty, "New objective has pending progress");
            GameEvents.RunCharacterAtRest(player).GetAwaiter().GetResult();
            long SavedProgress() => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(path))
                .GetProperty(account).GetProperty("challenges").GetProperty("long").GetProperty("progress").GetInt64();
            Check(!challenges.Dirty && SavedProgress() == 6, "Disconnect flushes pending progress");
            Kill();
            challenges.Dispose();
            Check(!challenges.Dirty && SavedProgress() == 7, "Unload flushes pending progress");
        }
        finally { GameEventOwners.Release(owner, GameEventOwners.ModuleRank); }
    }

    static void WaveTwo()
    {
        const string owner = "wave-two-check", name = "WaveTwoHero", account = "WaveTwoAcc";
        var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
            new HashSet<string> { owner });
        var layout = new AreaLayout(1, "1_1_2", 50, 50, 1, 1, (_, _) => true, []);
        var player = new Player(layout, 2, 2) { Instance = new(), LeagueModule = league };
        Program.DriveByServer(player, "wave2", new ServerDriven(EarnsProgress: true));
        player.Character.Account = account;
        player.Character.Name = name;
        player.Character.Id = Guid.NewGuid();
        CharacterSaves.Write(name, new CharacterSaves.Save([]));
        var state = new BalanceStudioState(Console.WriteLine);
        var unique = new UniqueCatalogBridge(StatDescriptionFormatter.Load());
        var loot = new LootCatalogBridge(unique);
        using var settings = new SystemSettingsCoordinator(Console.WriteLine);
        using var campaign = new CampaignProgressionEngine(state, settings, Console.WriteLine);
        using var skip = new SkipCampaignService(state, unique, campaign, Console.WriteLine);
        state.SetSkipCampaignConfig(new() { Enabled = true });
        Game.Ascendancies = new();
        byte cls = (byte)Program.Skills.ClassFor(player.Character.ClassRow).IntegerId;
        var choice = Game.Ascendancies.Choices(cls).First(c => c.Identity.Family == AscendancyFamily.Normal);
        byte[] packet = [0, 0x39, (byte)choice.TableRow];
        player.Character.QuestFlags.UnionWith(SkipCampaignService.ResolveBaseCampaignQuestFlags());
        skip.Register(owner);
        var intercept = GameEvents.Packet(InstanceWaypoints.AscendancyChosenId).For(league).Single();
        Check(SkipCampaignService.HasAllCoreStoryFlags(Program.WorldOf(player))
            && !intercept(player, packet).GetAwaiter().GetResult(), "Story completion alone cannot intercept 0x0039");
        CharacterSaves.ChangeModuleData(name, SkipCampaignService.FinalizedCharacterDataKey, _ => "1");
        Check(!intercept(player, packet).GetAwaiter().GetResult(), "A previous skip cannot authorize a new packet");
        var id = player.Character.Id.Value;
        var until = DateTimeOffset.UtcNow.AddMinutes(1);
        Check(!skip.ArmSelector(player, Guid.NewGuid(), until) && !skip.ArmSelector(player, id, until.AddMinutes(-2)),
            "Wrong GUID and expired selector fail closed");
        Check(skip.ArmSelector(player, id, until) && skip.TakeSelection(player, packet) == choice
            && !intercept(player, packet).GetAwaiter().GetResult(), "Only one reply to a skip selector");
        skip.ArmSelector(player, id, until);
        skip.HandleCommandAsync(player, ["ascend", "cancel"]).GetAwaiter().GetResult();
        Check(!intercept(player, packet).GetAwaiter().GetResult(), "Explicit cancellation restores the core handler");
        Check(skip.ArmSelector(player, id, until) && skip.TakeSelection(player, [0, 0x39, 255]) is null
            && skip.TakeSelection(player, packet) is null, "Invalid selection cancels the selector");

        var idols = new IdolCatalogBridge(unique.Formatter, unique);
        using var hooks = new IdolBalanceHooks(state, idols, Console.WriteLine);
        using var rescue = new IdolSystemService(state, idols, unique, hooks, Console.WriteLine);
        var idolBase = Program.Items.Find("Metadata/Items/Relics/AtlasRelic1x1")!;
        var disabled = new IdolBalanceConfig { Enabled = true };
        foreach (var mod in idols.Mods) disabled.ModsById[mod.ModId] = new() { Disabled = true };
        var rng = new Random(17);
        var prefix = idols.Mods.First(m => m.GenerationType == 1);
        var affix = Program.Items.Mods.ById(prefix.ModId)!.Roll(ModSection.Explicit, rng);
        var idol = ItemCatalog.Create(idolBase) with { Rarity = ItemRarity.Magic, ItemLevel = 83, Mods = [affix] };
        Check(hooks.FilterDisabledMods(idol, rng, disabled).Mods.Single() == affix, "Exhausted idol pool preserves the exact roll");
        const byte legacy = IdolSystemService.LegacyLeceRow, atlas = IdolSystemService.IdolRow, main = PlayerInventories.MainInventory;
        var full = new PlayerInventories();
        var stranded = full.Add(legacy, 0, 0, idol);
        foreach (byte row in new[] { atlas, main })
            while (full.FreeCell(row, 1, 1, Game.ShapeOf) is { } cell) full.Add(row, cell.X, cell.Y, idol);
        Check(rescue.RescueOne(player, full, stranded) is null && full.Items(legacy).Single() == stranded,
            "Full destinations leave the legacy item untouched");
        var inv = Game.ItemsOf(player);
        var source = inv.Add(legacy, 0, 0, idol);
        int writes = 0;
        bool failed = false;
        Saves.FailWrite = who => who == name && ++writes == 2;
        try { rescue.RescueOne(player, inv, source); }
        catch (IOException) { failed = true; }
        finally { Saves.FailWrite = null; }
        inv = Game.ItemsOf(player);
        Check(failed && inv.Items(legacy).Single().Id == source.Id && inv.Items(atlas).Count == 0,
            "A failed destination write rolls back the source removal in SQLite");
        var original = inv.Items(legacy).Single();
        Check(rescue.RescueOne(player, inv, original)?.Row == atlas && rescue.RescueOne(player, inv, original) is null
            && inv.Items(legacy).Count == 0 && inv.Items(atlas).Count == 1, "Rescue succeeds once after rollback");

        var ring = Program.Items.All.First(b => b.Name == "Shadowed Ring" && ItemCrafter.Craftable(Program.Items, b));
        var ticket = new Delivery(Guid.NewGuid(), account, name, new(ring.Id, "rare", 84, 0, "", [], []), Processing: true);
        const string queue = "data/mods/balance-studio-items.json";
        string recovery = JsonSerializer.Serialize(new Library([], [ticket]));
        File.WriteAllText(queue, recovery);
        var builder = new ItemBuilder(unique, Console.WriteLine);
        Check(!builder.Read().Pending.Single().Processing, "Legacy processing flag no longer blocks claim");
        string Claim() => builder.Claim(player).GetAwaiter().GetResult();
        failed = false;
        writes = 0;
        Saves.FailWrite = who => who == name && ++writes == 2;
        try { Claim(); }
        catch (IOException) { failed = true; }
        finally { Saves.FailWrite = null; }
        Check(failed && builder.Read().Pending.Single().Id == ticket.Id && Game.ItemsOf(player).Items(main).Count == 0,
            "Receipt failure rolls back inventory and retains pending ticket");
        Saves.PinSession(name, account, "Standard");
        Check(Claim() == "delivered" && builder.Read().Pending.Count == 0 && Game.ItemsOf(player).Items(main).Count == 1,
            "Pinned session recovers the interrupted claim");
        // Discard the in-memory session without an exit flush and replay the pre-cleanup JSON.
        PlayerInventories.Forget(name);
        Saves.Open(Path.GetFullPath("data/qol-ladder-checks.db"));
        Check(Game.ItemsOf(player).Items(main).Count == 1, "Inventory was durable before queue cleanup");
        File.WriteAllText(queue, recovery);
        Check(Claim() == "delivered" && Claim() == "empty" && Game.ItemsOf(player).Items(main).Count == 1,
            "Replaying stale JSON after restart cannot duplicate the item");

        try
        {
            using var drops = new LootBalanceHooks(state, loot, unique, Console.WriteLine);
            state.SetDifficultyConfig(new() { Campaign = new() { Enabled = true, ActsLootQuantityMultiplier = 10 } });
            state.SetLootConfig(new() { Chests = new() { ChestMultiplier = 20 } });
            campaign.Register(owner);
            drops.Register(owner);
            int Open(int count)
            {
                var items = Enumerable.Range(0, count).Select(_ => new ItemDrops.Drop(idol, idolBase)).ToList();
                GameEvents.RunChestDrops(player, "chest", "Betrayal", items);
                return items.Count;
            }
            Check(Open(1) == 20 && Open(32) == 32 + LootBalanceHooks.MaxChestExtras, "Combined chest multiplier and event budget");
            state.SetDifficultyConfig(new() { Campaign = new() { Enabled = true, ActsLootQuantityMultiplier = 2 } });
            state.SetLootConfig(new() { Chests = new() { ChestMultiplier = 3 } });
            Check(Open(3) == 18, "Moderate chest settings still multiply");
            WaveTwoTwwt(state, owner, unique, loot);
        }
        finally { GameEventOwners.Release(owner, GameEventOwners.ModuleRank); }
    }

    sealed class ExileLog : GameServer.Modding.IModuleContext
    {
        public int Attempts;
        public void Log(string message)
        {
            // Place logs after each SpawnMonster call. The isolated player has no live area frame.
            if (message.Contains(": Rogue Exile ") && message.Contains(", wild")) Attempts++;
        }
        public GameServer.Modding.ModManifest Manifest => throw new NotSupportedException();
        public GameServer.Modding.IModuleLifetime Lifetime => throw new NotSupportedException();
        public string Folder => throw new NotSupportedException();
        public T Settings<T>() => throw new NotSupportedException();
        public void SaveSettings<T>(T settings) => throw new NotSupportedException();
        public void ProvideLeagueRules(Func<GameServer.Modding.LeagueRules> rules) => throw new NotSupportedException();
    }

    static void LeagueSpawns(string root)
    {
        const string hero = "StudioAtlasCheck";
        var devices = Game.MapDevices = MapDevice.Load("data", row => Program.Items.Row(row)?.Hash, Program.Items);
        var atlas = devices.Atlas!;
        CharacterSaves.Write(hero, new CharacterSaves.Save([]));
        atlas.Select(hero, atlas.Find("MapWorldsCrystalOre")!);
        var key = Program.Items.All.First(b => b.Hash == atlas.KeyOfTier(16));
        var opening = devices.Check([new MapDevice.Slot(key.Hash, MapDevice.MapKeyClass, key.Name, key.Row, [], 0)],
            hero, Program.Items.Mods, out string why) ?? throw new InvalidOperationException(why);
        var area = opening.Area;
        Check(area is { Id: "MapWorldsCrystalOre", Level: 83 } && LeagueMechanicsEngine.Eligible(new(hero, area, opening.Mods), area.Hash16, devices),
            $"Actual T16 Atlas key opens eligible Crystal Ore ({area})");
        var tree = new AtlasPassives();
        var twice = tree.Find(60117)!;
        var breach = tree.Nodes.Where(n => n.Stats.Any(s => s.Key == Stat.MapChanceForAreaPctToContainBreach && s.Value > 0)).ToArray();
        var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Allflame", "Allflame", false, false), new HashSet<string>());
        const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        typeof(MapStrongboxes).GetMethod("LoadGameData", hidden)!.Invoke(null, null);
        Type Content(string folder, string dll, string name) => System.Reflection.Assembly.LoadFrom(
            Path.Combine(root, "Modules/Core/Content", folder, "bin", dll + ".dll")).GetType("GameServer.Modules." + folder + "." + name, true)!;
        var unstable = Content("Breach", "breach", "BreachEncounter").GetMethod("UnstableBreaches")!;
        var pits = Content("Abyss", "abyss", "AbyssEncounter").GetMethod("PitCount", [typeof(IReadOnlyDictionary<uint, int>), typeof(bool), typeof(Random)])!;
        var ore = Content("Settlers", "settlers", "MapOres.MapOreEncounter").GetMethod("DesiredDepositCount", hidden)!;
        var rngType = LeagueMechanicsEngine.Terrain.Info.Assembly.GetType("GameServer.Data.Terrain.Generation.LevelRandom")!;
        object Rng() => Activator.CreateInstance(rngType, 42u, false)!;
        var cfg = new LeagueMechanicsConfig { Enabled = true, Values = new() { ["sb_extra"] = 20, ["breach_extra"] = 10 } };
        Player Spawn(MapDevice.MapArea a, AtlasPassives.Node[] nodes, MapMods mods, LeagueMechanicsConfig config)
        {
            var run = new MapDevice.Run(hero, a, mods) { Atlas = a.UsesAtlas };
            var player = new Player(new AreaLayout(a.Hash16, a.Id, 800, 800, 1, 1, (_, _) => true, []), 1, 42)
                { Instance = new(), LeagueModule = league };
            player.Instance.OpenedWith(run);
            player.Instance.AreaStats(() =>
            {
                var stats = Game.ComposeMapAreaStats(mods, a.Tier, AtlasStats.Compose(nodes), nodes.Select(AtlasStats.Family).ToHashSet(), 0);
                LeagueMechanicsEngine.ApplyArea(config, new(hero, "Allflame", a.Hash16, run), stats, devices);
                return stats;
            });
            return player;
        }
        int Exiles(Player player)
        {
            var log = new ExileLog();
            var place = Content("Anarchy", "anarchy", "AnarchyModule").GetMethod("Place", hidden)!;
            ((Task)place.Invoke(null, [log, new AreaPopulated(player, 83, 42, [])])!).GetAwaiter().GetResult();
            return log.Attempts;
        }
        var both = Spawn(area, [twice, .. breach], opening.Mods, cfg);
        var kept = both.Instance.KeptAreaStats!;
        var info = LeagueMechanicsEngine.Terrain.Load(area, false, kept);
        var boxes = MapStrongboxes.Count(both, 83);
        Check(kept.GetValueOrDefault(Stat.MapNumExtraStrongboxes) == 21 && boxes.Count >= 21, $"Twice Tempted +20 {boxes}");
        Check(kept.GetValueOrDefault(Stat.MapOnlyBreachHives) == 0 && LeagueMechanicsEngine.Terrain.Guaranteed(info, LeagueChances.Breach)
            && kept.GetValueOrDefault(Stat.MapContainsAdditionalUnstableBreaches) == 10
            && (int)unstable.Invoke(null, [info, Rng()])! == 11, $"Guaranteed Breach +10, Atlas adds {kept.GetValueOrDefault(Stat.MapChanceForAreaPctToContainBreach)}");
        var empty = Spawn(area, [], opening.Mods, cfg).Instance.KeptAreaStats!;
        var hives = Spawn(area, [.. breach, tree.Nodes.Single(n => n.Name == "Dimensional Foothold")], opening.Mods, cfg);
        Check(hives.Instance.KeptAreaStats!.GetValueOrDefault(Stat.MapContainsAdditionalUnstableBreaches) == 0,
            "Dimensional Foothold preserves Hive encounters");
        var low = Spawn(area, [breach[0]], opening.Mods, cfg);
        Check(low.Instance.KeptAreaStats!.GetValueOrDefault(Stat.MapContainsAdditionalUnstableBreaches) == 0,
            "Partial Breach chance cannot create an unstable encounter");
        Check(empty.GetValueOrDefault(Stat.MapNumExtraStrongboxes) == 0 && empty.GetValueOrDefault(Stat.MapContainsAdditionalUnstableBreaches) == 0,
            "No forced Ambush or Breach");
        var boss = GameServer.Core.ClientTables.Table("WorldAreas").First(r => r.Text("Name") == "Seething Chyme");
        var arena = new MapDevice.MapArea((ushort)boss.Int("HASH16"), boss.Text("Id")!, "Seething Chyme", 16);
        var excluded = Spawn(arena, [twice, .. breach], opening.Mods, cfg).Instance.KeptAreaStats!;
        Check(excluded.GetValueOrDefault(Stat.MapNumExtraStrongboxes) == 1 && excluded.GetValueOrDefault(Stat.MapContainsAdditionalUnstableBreaches) == 0,
            "Seething Chyme receives no studio counts");
        foreach (var p in LeagueStatCatalog.Params.Where(p => LeagueMechanicsEngine.IsCount(p.StatId)))
        {
            var mods = opening.Mods.WithFragmentStat(p.StatId, 1);
            var player = Spawn(area, [], mods, cfg with { Values = new() { [p.Key] = 2 } });
            var stats = player.Instance.KeptAreaStats!;
            var terrain = LeagueMechanicsEngine.Terrain.Load(area, false, stats);
            int count = p.StatId switch
            {
                Stat.MapNumExtraStrongboxes => MapStrongboxes.Count(player, 83).Count,
                Stat.MapNumExtraShrines => (int)LeagueMechanicsEngine.Terrain.Features.GetMethod("LeagueCount")!.Invoke(null, [terrain, Rng(), LeagueChances.Shrine])!,
                Stat.MapSpawnExtraTormentSpirits => (int)typeof(MapTorment).GetMethod("Count", hidden)!.Invoke(null, [player, (byte)83])!,
                Stat.MapSpawnExtraExiles => Exiles(player),
                Stat.MapExtraMonoliths => MapEssences.Count(player),
                Stat.MapNumExtraHarbingers => MapHarbinger.Count(player, 83).Normal,
                Stat.MapContainsAdditionalUnstableBreaches => (int)unstable.Invoke(null, [terrain, Rng()])!,
                Stat.MapNumExtraAbysses => (int)pits.Invoke(null, [stats, false, null])!,
                Stat.MapContainsXAdditionalVillageOres => (int)ore.Invoke(null, [new AreaPopulated(player, 83, 42, []), stats,
                    ore.GetParameters()[2].ParameterType.GetMethod("From")!.Invoke(null, [stats]), true])!,
                _ => throw new InvalidOperationException(p.Key)
            };
            Check(stats.GetValueOrDefault(p.StatId) == 3 && count >= 3, $"{p.Key} fragment + Studio -> {count}");
            var chance = GameServer.Core.ClientTables.Table("CoreLeagues").First(r => r.Index == (p.StatId switch
            {
                Stat.MapNumExtraStrongboxes => LeagueChances.Ambush,
                Stat.MapNumExtraShrines => LeagueChances.Shrine,
                Stat.MapSpawnExtraTormentSpirits => LeagueChances.Torment,
                Stat.MapSpawnExtraExiles => LeagueChances.Anarchy,
                Stat.MapExtraMonoliths => LeagueChances.Essence,
                Stat.MapNumExtraHarbingers => LeagueChances.Harbinger,
                Stat.MapContainsAdditionalUnstableBreaches => LeagueChances.Breach,
                Stat.MapNumExtraAbysses => LeagueChances.Abyss,
                Stat.MapContainsXAdditionalVillageOres => LeagueChances.Settlers,
                _ => throw new InvalidOperationException(p.Key)
            }));
            var guaranteed = opening.Mods.WithFragmentStat((uint)chance.Int("LeagueChanceStat") + 1, 100);
            var bonus = cfg with { Values = new() { [p.Key] = 2 } };
            Check(Spawn(area, [], guaranteed, bonus).Instance.KeptAreaStats!.GetValueOrDefault(p.StatId) == 2, p.Key + " guaranteed chance");
            Check(Spawn(area, [], opening.Mods, bonus).Instance.KeptAreaStats!.GetValueOrDefault(p.StatId) == 0, p.Key + " random only");
        }
        Console.WriteLine($"[OK] Crystal Ore T16: {boxes}, 11 unstable breaches, nine league counters and Seething Chyme");
    }

    static void WaveThree()
    {
        const string owner = "wave-three-check", name = "WaveThreeHero", account = "WaveThreeAcc", key = "bs.paragon.v1";
        var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
            new HashSet<string> { owner });
        var layout = new AreaLayout(1, "1_1_2", 50, 50, 1, 1, (_, _) => true, []);
        var player = new Player(layout, 2, 2) { Instance = new(), LeagueModule = league };
        Program.DriveByServer(player, "wave3", new ServerDriven(EarnsProgress: true));
        player.Character.Account = account;
        player.Character.Name = name;
        player.Character.Id = Guid.NewGuid();
        player.Pools = player.Pools with { Level = 100 };
        CharacterSaves.Write(name, new CharacterSaves.Save([]));
        var state = new BalanceStudioState(Console.WriteLine);
        state.SetDifficultyConfig(new() { Paragon = new() { Enabled = true, BaseXpFor101 = 1_000_000,
            XpGrowthFactor = 1, FlatLifePerLevel = 7, AnnounceLevelUp = false } });
        using var settings = new SystemSettingsCoordinator(Console.WriteLine);
        using var campaign = new CampaignProgressionEngine(state, settings, Console.WriteLine);
        var monster = new SpawnedMonster("dummy", new GameServer.Core.World.PlayerWalk(10, 10, 2), 1, 1, 101) { Hostile = true };
        var kill = new KillContext(player, monster, "dummy", (1, 1));
        CampaignProgressionEngine.ParagonProgress Saved() =>
            JsonSerializer.Deserialize<CampaignProgressionEngine.ParagonProgress>(CharacterSaves.ModuleData(name, key)!)!;
        int Life() => GameEvents.WithPlayerStatSources(player, []).GetValueOrDefault(Stat.BaseMaximumLife);
        try
        {
            campaign.Register(owner);
            var onKill = GameEvents.Kill.Subscribers(player).Single(x => x.Owner == owner).Run;
            var seed = new CampaignProgressionEngine.ParagonProgress(1, 994_000, 1_994_000);
            CharacterSaves.ChangeModuleData(name, key, _ => JsonSerializer.Serialize(seed));
            var cached = campaign.LoadParagon(player);
            Check(cached == seed && Life() == 7 && ReferenceEquals(cached, campaign.LoadParagon(player)), "Parsed Paragon cache");
            int writes = 0;
            Saves.FailWrite = who => { if (who == name) writes++; return false; };
            for (int i = 0; i < 10; i++) onKill(kill);
            Check(writes == 0 && Saved() == seed && campaign.LoadParagon(player).Xp == 999_000, "Kills only dirty Paragon XP");
            campaign.FlushParagon();
            campaign.FlushParagon();
            Check(writes == 1 && Saved().Xp == 999_000, "One background write per dirty batch");
            onKill(kill);
            var pending = campaign.LoadParagon(player);
            GameEvents.RunCharacterAtRest(player).GetAwaiter().GetResult();
            Check(Saved().Xp == 999_500 && writes == 2 && !ReferenceEquals(pending, campaign.LoadParagon(player)),
                "Rest flushes XP and evicts the parsed state");
            onKill(kill);
            Check(Saved() is { Level: 2, Xp: 0, TotalXp: 2_000_000 } && Life() == 14
                && kill.Afterwards.Count == 1, "Level saved before deferred passive grant and stats refreshed");
            onKill(kill);
            Saves.FailWrite = who => who == name;
            campaign.FlushParagon();
            Check(Saved().Xp == 0 && campaign.LoadParagon(player).Xp == 500, "Failed Paragon save keeps pending progress");
            Saves.FailWrite = null;
            campaign.Dispose();
            Check(Saved() is { Level: 2, Xp: 500, TotalXp: 2_000_500 }, "Unload flushes XP");

            var errors = new System.Collections.Concurrent.ConcurrentQueue<string>();
            using var telemetry = new PlayerTelemetryService(campaign, errors.Enqueue);
            telemetry.Register(owner);
            var record = GameEvents.Kill.Subscribers(player).Last(x => x.Owner == owner).Run;
            var boss = new KillContext(player, new SpawnedMonster("boss", monster.Walk, 1, 1, 101)
                { Hostile = true, Rarity = MonsterRarity.Unique }, "LeagueBreachBoss", (1, 1));
            Parallel.For(0, 400, i =>
            {
                record(boss);
                if (i % 40 == 0) telemetry.FlushIfDirty();
            });
            telemetry.FlushIfDirty();
            using var json = JsonDocument.Parse(File.ReadAllText(PlayerTelemetryService.TelemetryFilePath));
            var row = json.RootElement.GetProperty(account);
            var iso = row.GetProperty("lastSeenUtc").GetString();
            Check(errors.IsEmpty && row.GetProperty("totalKills").GetInt64() == 400
                && row.GetProperty("bossKillsByKey").GetProperty("LeagueBreachBoss").GetInt64() == 400,
                "Concurrent kills and telemetry flush preserve both counters");
            using var restored = new PlayerTelemetryService(campaign, errors.Enqueue);
            Check(DateTimeOffset.TryParseExact(iso, "O", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out _) && restored.GetSnapshot(account)?.LastSeenUtc == iso
                && telemetry.GetSnapshot(account)?.LastSeenUtc == iso && !row.TryGetProperty("seenAt", out _),
                "ISO round-trip in telemetry file and DTO");
            var snapshot = restored.GetSnapshot(account)!;
            var legacy = snapshot with { SeenAt = null, LastSeenUtc = "2025-01-02T03:04:05Z" };
            Check(legacy.LastSeenUtc == "2025-01-02T03:04:05Z" && snapshot.LastSeenUtc == iso
                && (legacy with { SeenAt = DateTimeOffset.UnixEpoch }).LastSeenUtc == DateTimeOffset.UnixEpoch.ToString("O"),
                "Telemetry keeps the original timestamp text until a new observation overrides it");
            // Live Game/ClientTables verification for Kitava compensation and map death penalty.
            using var liveCampaign = new CampaignProgressionEngine(state, settings, Console.WriteLine);
            const string liveOwner = "wave-three-campaign";
            var liveLeague = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
                new HashSet<string> { liveOwner });
            try
            {
                liveCampaign.Register(liveOwner);
                var hero = new Player(layout, 2, 2) { Instance = new(), LeagueModule = liveLeague };
                int combatCount = 0;
                foreach (var areaRow in GameServer.Core.ClientTables.Table("WorldAreas"))
                {
                    string id = areaRow.Text("Id") ?? "";
                    int act = areaRow.IntOrNull("Act") ?? 0;
                    bool expected = act is >= 1 and <= 10
                        && id.StartsWith($"{(act <= 5 ? 1 : 2)}_{act}_", StringComparison.Ordinal)
                        && !areaRow.Bool("IsTown") && !areaRow.Bool("IsHideout") && !areaRow.Bool("IsMapArea")
                        && !areaRow.Bool("IsUniqueMapArea") && !areaRow.Bool("IsLabyrinthArea")
                        && !areaRow.Bool("IsLabyrinthBossArea") && !areaRow.Bool("IsLabyrinthAirlock") && !areaRow.Bool("IsVaalArea");
                    Check(CampaignProgressionEngine.IsFastCampaignActCombatArea(id) == expected, $"WorldAreas: {id}");
                    if (expected) combatCount++;
                }
                Check(combatCount == 145, $"Fast Campaign combat areas: {combatCount}");

                var runner = new Player(layout, 2, 2) { Instance = new(), LeagueModule = liveLeague };
                void Visit(string id, int speed)
                {
                    runner.Use(layout with { Id = id });
                    long revision = SourceRevisionClock.Value;
                    liveCampaign.RefreshFastCampaignAreaAsync(runner).GetAwaiter().GetResult();
                    Check(SourceRevisionClock.Value == revision, "Area changes must not invalidate other players");
                    var stats = Game.CharacterStatSources(runner, level: 1).Stats;
                    Check(stats.GetValueOrDefault(Stat.BaseMovementVelocityPlusPct) == speed, $"Live speed in {id}");
                }
                liveCampaign.UpdateFastCampaignAsync(_ => new(true, 5, 50)).GetAwaiter().GetResult();
                Visit("1_1_1", 50);
                Visit("1_1_town", 0);
                liveCampaign.UpdateFastCampaignAsync(f => f with { Speed = 60 }).GetAwaiter().GetResult();
                Visit("1_1_town", 0);
                Visit("2_10_6", 60);
                liveCampaign.UpdateFastCampaignAsync(f => f with { Speed = 70 }).GetAwaiter().GetResult();
                Visit("2_10_6", 70);
                Visit("Hideout4_3", 0);
                Visit("2_11_endgame_town", 0);
                Visit("MapWorldsBeach", 0);
                Visit("1_5_8", 70);
                liveCampaign.UpdateFastCampaignAsync(_ => new()).GetAwaiter().GetResult();
                Visit("1_5_8", 0);
                hero.Character.QuestFlags.Add("a5q6-CompletedBoss");
                var mapHero = new Player(new AreaLayout(2, "MapWorldsBeach", 50, 50, 1, 1, (_, _) => true, []), 2, 2)
                    { Instance = new(), LeagueModule = liveLeague };
                state.SetDifficultyConfig(new()
                {
                    Campaign = new() { Enabled = true, KitavaPenaltyMode = "none", DeathPenaltyActsPct = 2, DeathPenaltyMapsPct = 4 },
                }, "campaign");
                var kitSources = GameEvents.WithPlayerStatSources(hero, []);
                decimal mapPct = 10m;
                foreach (var h in GameEvents.DeathPenaltyPct.For(mapHero))
                    mapPct = h(mapHero, mapPct).GetAwaiter().GetResult();
                Check(kitSources.GetValueOrDefault(Stat.BaseResistAllElementsPct) == 30
                    && kitSources.GetValueOrDefault(Stat.BaseChaosDamageResistancePct) == 30
                    && (!ServerLevels.IsMapArea("MapWorldsBeach") || mapPct == 4m),
                    $"Live Kitava compensation and map death penalty (ele={kitSources.GetValueOrDefault(Stat.BaseResistAllElementsPct)}, chaos={kitSources.GetValueOrDefault(Stat.BaseChaosDamageResistancePct)}, mapPct={mapPct})");
                state.SetDifficultyConfig(new(), "campaign");
                Check(GameEvents.WithPlayerStatSources(hero, []).GetValueOrDefault(Stat.BaseResistAllElementsPct) == 0,
                    "Disabling campaign removes live Kitava compensation");
            }
            finally
            {
                GameEventOwners.Release(liveOwner, GameEventOwners.ModuleRank);
            }
        }
        finally
        {
            Saves.FailWrite = null;
            GameEventOwners.Release(owner, GameEventOwners.ModuleRank);
        }

        var unique = new UniqueCatalogBridge(StatDescriptionFormatter.Load());
        var catalog = new IdolCatalogBridge(unique.Formatter, unique);
        using var hooks = new IdolBalanceHooks(state, catalog, Console.WriteLine);
        var entry = catalog.Mods.First(m => m.GenerationType == 1 && m.Stats.Count == 1
            && m.Stats[0].DefaultMax - m.Stats[0].DefaultMin >= 2);
        var st = entry.Stats[0];
        int span = st.DefaultMax - st.DefaultMin;
        var item = ItemCatalog.Create(Program.Items.Find("Metadata/Items/Relics/AtlasRelic1x1")!) with
        {
            Rarity = ItemRarity.Magic, ContentData = new Dictionary<string,string> { ["other"] = "keep" },
            Mods = [new ItemMod(ModSection.Explicit, entry.Hash, [st.DefaultMin + 1])]
        };
        var cfg = new IdolBalanceConfig { Enabled = true };
        int min = st.DefaultMax + 10;
        cfg.ModsById[entry.ModId] = new() { Ranges = [new(0, min, min + 2 * span)] };
        var once = hooks.RescaleItemMods(item, cfg);
        Check(once.Mods.Single().Values.Single() == min + 2 && ReferenceEquals(once, hooks.RescaleItemMods(once, cfg)),
            "Idol rescale is a no-op on repeat");
        var loaded = CharacterSaves.FromSaved(CharacterSaves.ToSaved(once), Program.Items);
        Check(loaded.ContentData?["other"] == "keep" && ReferenceEquals(loaded, hooks.RescaleItemMods(loaded, cfg)),
            "Idol range and unrelated metadata survive vanilla saves");
        cfg.ModsById[entry.ModId] = new() { Ranges = [new(0, min, min + 3 * span)] };
        Check(hooks.RescaleItemMods(loaded, cfg).Mods.Single().Values.Single() == min + 3,
            "Changed idol config maps from the previous effective range");
    }

    static void WaveTwoTwwt(BalanceStudioState state, string owner, UniqueCatalogBridge unique, LootCatalogBridge loot)
    {
        string key = UniqueCatalogBridge.MakeKey(AfflictionEngine.TwwtName, AfflictionEngine.TwwtBase);
        using var overlays = new UniqueBalanceHooks(state, unique, loot, Console.WriteLine);
        overlays.Register(owner);
        using var affliction = new AfflictionEngine(state, owner, overlays);
        var on = new AfflictionConfig(true, TwwtDropWeight: 0.25, TwwtMinAreaLevel: 88, EnableCharms: false, ExcludeInertModifiers: false);
        UniqueCatalog.Definition Jewel() => unique.Catalog.All.Single(d => d.Name == AfflictionEngine.TwwtName);
        void Edit()
        {
            state.SetUniqueOverride(key, new() { RequiredLevel = 39 });
            state.SetLootUniqueWeight(key, new() { GlobalFactor = 2 });
            overlays.SyncAll();
        }
        state.UpdateAffliction(on);
        affliction.Apply(false);
        Edit();
        var first = Jewel();
        Check(AfflictionEngine.RollJewel(unique.Catalog, 87, new Random(1)) is null
            && AfflictionEngine.RollJewel(unique.Catalog, 88, new Random(1)) is { Rarity: ItemRarity.Unique }
            && AfflictionEngine.RollCharm(Program.Items, Program.Rolls, 83, new(), new Random(1)) is { Rarity: ItemRarity.Magic },
            "Boss jewel respects catalog floor and restored items can be created");
        Check(first.EncounterOnly && first.JewelLimit == 1 && first.MinDropLevel == 88
            && first.Ranges!.Any(r => r.Min == 39 && r.Max == 39)
            && unique.Catalog.OverlayWeight(first.Name, false) == 0
            && unique.Catalog.OverlayWeight(first.Name, true) == 0, "TWWT combines edited ranges, eligibility and weights");
        state.UpdateAffliction(new());
        affliction.Apply(false);
        Check(Jewel().Ranges!.Any(r => r.Min == 39), "Disabling Affliction retains unique edits");
        Edit();
        state.UpdateAffliction(on);
        affliction.Apply(false);
        Check(JsonSerializer.Serialize(first) == JsonSerializer.Serialize(Jewel())
            && unique.Catalog.OverlayWeight(first.Name, false) == 0, "TWWT publication is independent of sync order");
        state.UpdateAffliction(on with { TwwtMinAreaLevel = 91, TwwtDropWeight = .75 });
        affliction.Apply(false);
        overlays.SyncOne(key);
        Check(Jewel().MinDropLevel == 91 && Jewel().Ranges!.Any(r => r.Min == 39)
            && unique.Catalog.OverlayWeight(first.Name, false) == 0, "TWWT survives single-key refresh");
        affliction.Apply(true);
        Check(Jewel().MinDropLevel != 91 && Jewel().Ranges!.Any(r => r.Min == 39), "External Affliction suspends only its contribution");
        affliction.Apply(false);
        Check(Jewel().MinDropLevel == 91 && Jewel().Ranges!.Any(r => r.Min == 39), "TWWT resumes after external unload");
    }

    static void Challenges()
    {
        var cfg = BalanceStudioState.NormalizeChallenges(new()
        {
            Challenges = [
                new() { Id = "running", Status = "active", Points = 3, Rewards = [new() { Type = "unique", Target = "key", Amount = 50 }] },
                new() { Id = "past", Status = "archived", Points = 7 },
                new() { Id = "invisible", Status = "hidden", Points = 11 }
            ]
        });
        var save = new AccountChallengeSave();
        foreach (var c in cfg.Challenges) save.Challenges[c.Id] = new ChallengeProgressEntry { Completed = true };
        Check(ChallengesEngine.ComputeTotalsLocked(cfg, save) == (1, 3), "Archived and hidden objectives do not inflate active progress");
        Check(cfg.Challenges[0].Rewards.Single().Amount == 20, "Unique reward limit matches delivery");
        Check(BalanceStudioState.NormalizeLadder(new() { SnapshotMilestonesHours = [] }).SnapshotMilestonesHours.Count == 0,
            "An intentionally empty schedule stays empty");
        var inventory = new PlayerInventories();
        var item = new Item(1, [], 0) { StackSize = 1 };
        Check(inventory.TryReceive([item, item], _ => new(12, 5, "")) == null
            && inventory.Items(PlayerInventories.MainInventory).Count == 0, "No partial delivery on inventory overflow");
        Check(inventory.TryReceive([item, item], _ => new(1, 1, ""))?.Added.Count == 2, "Successful reward batch");
    }

    static void CoreStatus()
    {
        long now = 0;
        var service = new CoreStatusService("Agents", ["Ice Crown", "Blank Ring"], () => now);
        Check(service.Read().Files == 0, "Missing documents");
        Directory.CreateDirectory("Agents/status");
        Directory.CreateDirectory("Agents/roadmap");
        Directory.CreateDirectory("Agents/docs/game");
        const string file = "Agents/status/quests.md";
        File.WriteAllText(file, "## Works (verified)\n- Acts 1–10\n  [Ice Crown](../docs/ghost-example.md) grants Frost Bolt and Pilot’s Guard\n- Dark Bargain (Summon Skeletons does not work yet)\n- Passive masteries work\n## Partly working\n- Labyrinth\n## Not working yet\n- Storm Call\n- !!!");
        File.WriteAllText("Agents/roadmap/gems.md", "## Plan\n- Blank Ring and Extra Support");
        File.WriteAllText("Agents/docs/game/loot-parity-checklist.md", "## League content\n| Legion | x | y \\| other | z | a | b | missing | - | - |");
        now += 6100;
        var view = service.Read();
        Check(service.Check(view, "Summon Skeletons").Warnings.First().Status == "missing", "Exception evidence matches verdict");
        Check(ReferenceEquals(view, service.Read()) && view.Files == 3, "Cache reuse");
        Check(view.Cards.Any(c => c.Name == "masteries" && c.Status == "works") &&
            view.Cards.Any(c => c.Name == "loot:Legion" && c.Status == "missing"), "Independent readiness filters");
        Check(view.Cards.Count(c => c.Category == "campaign") == 10 &&
            view.Cards.Any(c => c.Name == "Legion" && c.Status == "missing"), "Acts and loot rows");
        foreach (var (term, expected) in new[] { ("ice crown", "works"), ("Frost Bolt", "works"), ("Pilot", "works"),
            ("Summon Skeletons", "broken"), ("storm call", "broken"), ("Labyrinth", "partial"), ("Blank Ring", "unverified_unique"),
            ("Extra Support", "partial"), ("ghost example", "unknown"), ("Frost B", "unknown"), ("!!!", "unknown") })
            Check(service.Check(view, term).Verdict == expected, "Verdict for " + term);
        File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-5));
        Check(ReferenceEquals(view, service.Read()), "Metadata TTL");
        now += 6100;
        Check(!ReferenceEquals(view, service.Read()), "Timestamp invalidation");
        File.Delete(file);
        now += 6100;
        Check(service.Read().Files == 2, "Document removed");
    }

    static void ModCompatibility()
    {
        var entries = ModCompatibilityRegistry.Entries;
        Check(entries.Count >= 24, $"Expected at least 24 mod compatibility entries (got {entries.Count})");
        Check(entries.Select(e => e.ModId).Distinct(StringComparer.OrdinalIgnoreCase).Count() == entries.Count,
            "Mod compatibility modIds must be unique (case-insensitive)");

        var validSev = new HashSet<string>(StringComparer.Ordinal) { ModCompatibilityRegistry.Conflict, ModCompatibilityRegistry.Partial, ModCompatibilityRegistry.Info };
        var validCats = new HashSet<string>(StringComparer.Ordinal) { "loot", "items", "cosmetics", "economy", "qol", "campaign", "crafting", "other" };
        bool HasCyrillic(string s) => s.Any(ch => ch is >= '\u0400' and <= '\u04FF');
        string[] forbidden = ["ROADMAP", "PRIVATE_NOTES", "Discord", "Q1-", "Q2-", "S2-", "S3-", "OOS-"];

        foreach (var e in entries)
        {
            Check(!string.IsNullOrWhiteSpace(e.ModId), "Mod compatibility modId cannot be empty");
            Check(validCats.Contains(e.Category), $"Invalid category '{e.Category}' for {e.ModId}");
            Check(validSev.Contains(e.ActiveSeverity) && validSev.Contains(e.InactiveSeverity),
                $"Invalid severity for {e.ModId}");
            foreach (var txt in new[] { e.ActiveRu, e.ActiveEn, e.InactiveRu, e.InactiveEn })
            {
                Check(!string.IsNullOrWhiteSpace(txt), $"Empty compatibility text for {e.ModId}");
                foreach (var bad in forbidden)
                    Check(!txt.Contains(bad, StringComparison.OrdinalIgnoreCase), $"Forbidden token '{bad}' in {e.ModId}");
            }
            Check(!HasCyrillic(e.ActiveEn) && !HasCyrillic(e.InactiveEn), $"EN text contains Cyrillic for {e.ModId}");
            Check(HasCyrillic(e.ActiveRu) && HasCyrillic(e.InactiveRu), $"RU text missing Cyrillic for {e.ModId}");
        }

        var requiredIds = new[]
        {
            "vaalforged-drop", "excitingitems", "qol", "le-trade-bridge", "liveeconomy",
            "cosmeticdrops", "hightieraffixes", "toptieronly", "fullstackdrops", "qolhub",
            "autoidentify", "idols", "afflictionrelics", "fastcampaign", "vaalgemmax",
            "lootweights", "itemquantity", "itemrarity",
        };
        var byId = entries.ToDictionary(e => e.ModId, StringComparer.OrdinalIgnoreCase);
        foreach (var id in requiredIds)
            Check(byId.ContainsKey(id), $"Missing required compatibility entry: {id}");

        // Neutral defaults: zero false conflicts or partial overlaps when subsystems are off.
        var allOff = new StudioSubsystemState(false, false, false, false, false, false, false, false, false, false, false);
        var sampleLoaded = new[]
        {
            "vaalforged-drop", "excitingitems", "cosmeticdrops", "le-trade-bridge",
            "qol", "hightieraffixes", "toptieronly", "fullstackdrops", "qolhub", "autoidentify",
        };
        var neutralReport = ModCompatibilityRegistry.Evaluate(sampleLoaded, allOff);
        Check(neutralReport.ConflictCount == 0 && neutralReport.PartialCount == 0 && neutralReport.InfoCount == sampleLoaded.Length,
            "Neutral defaults must report only info when subsystems are off");
        Check(neutralReport.Detected.All(f => f.Severity == ModCompatibilityRegistry.Info && !f.SubsystemActive && !f.PeerConflict),
            "Every loaded mod stays info under neutral defaults");

        // All subsystems active, but no conflicting mods loaded -> counts stay 0.
        var allOn = new StudioSubsystemState(true, true, true, true, true, true, true, true, true, true, true);
        var noneLoaded = ModCompatibilityRegistry.Evaluate(["balance-studio", "BALANCE-STUDIO"], allOn);
        Check(noneLoaded.Detected.Length == 0 && noneLoaded.ConflictCount == 0 && noneLoaded.PartialCount == 0 && noneLoaded.InfoCount == 0,
            "Self mod id and unloaded entries must not inflate detected counts");

        // All subsystems active with full sample loaded.
        var fullLoaded = new[]
        {
            "vaalforged-drop", "excitingitems", "cosmeticdrops", "le-trade-bridge",
            "qol", "hightieraffixes", "toptieronly", "fullstackdrops", "qolhub",
            "autoidentify", "idols", "afflictionrelics", "fastcampaign", "vaalgemmax",
            "lootweights", "itemquantity", "itemrarity",
        };
        var activeReport = ModCompatibilityRegistry.Evaluate(fullLoaded, allOn);
        var activeMap = activeReport.Detected.ToDictionary(f => f.ModId, StringComparer.OrdinalIgnoreCase);
        Check(activeMap["vaalforged-drop"].Severity == ModCompatibilityRegistry.Conflict && activeMap["vaalforged-drop"].SubsystemActive, "vaalforged-drop conflict");
        Check(activeMap["cosmeticdrops"].Severity == ModCompatibilityRegistry.Conflict && activeMap["cosmeticdrops"].SubsystemActive, "cosmeticdrops conflict");
        Check(activeMap["idols"].Severity == ModCompatibilityRegistry.Conflict && activeMap["idols"].SubsystemActive, "idols conflict");
        Check(activeMap["lootweights"].Severity == ModCompatibilityRegistry.Conflict && activeMap["lootweights"].SubsystemActive, "lootweights conflict");
        Check(activeMap["excitingitems"].Severity == ModCompatibilityRegistry.Partial
            && activeMap["excitingitems"].MessageEn.Contains("Do not disable", StringComparison.OrdinalIgnoreCase)
            && activeMap["excitingitems"].MessageRu.Contains("Не отключайте", StringComparison.OrdinalIgnoreCase), "excitingitems partial warning");
        Check(activeMap["le-trade-bridge"].Severity == ModCompatibilityRegistry.Partial
            && activeMap["le-trade-bridge"].MessageEn.Contains("currency-exchange-rates.json", StringComparison.Ordinal), "le-trade-bridge partial warning");
        Check(activeMap["hightieraffixes"].Severity == ModCompatibilityRegistry.Partial, "hightieraffixes partial");
        Check(activeMap["toptieronly"].Severity == ModCompatibilityRegistry.Partial, "toptieronly partial");
        Check(activeMap["qol"].Severity == ModCompatibilityRegistry.Partial, "qol partial");
        Check(activeMap["afflictionrelics"].Severity == ModCompatibilityRegistry.Partial, "afflictionrelics partial");
        Check(activeMap["fastcampaign"].Severity == ModCompatibilityRegistry.Partial, "fastcampaign partial");
        Check(activeMap["vaalgemmax"].Severity == ModCompatibilityRegistry.Partial, "vaalgemmax partial");
        Check(activeMap["itemquantity"].Severity == ModCompatibilityRegistry.Partial, "itemquantity partial");
        Check(activeMap["itemrarity"].Severity == ModCompatibilityRegistry.Partial, "itemrarity partial");
        Check(activeMap["fullstackdrops"].Severity == ModCompatibilityRegistry.Conflict && activeMap["fullstackdrops"].SubsystemActive, "fullstackdrops conflict with active FullStackDrops");
        Check(activeMap["qolhub"].Severity == ModCompatibilityRegistry.Info, "qolhub info");
        Check(activeMap["autoidentify"].Severity == ModCompatibilityRegistry.Info, "autoidentify info");
        Check(activeReport.ConflictCount == 5 && activeReport.PartialCount == 10 && activeReport.InfoCount == 2,
            $"Unexpected active counts: {activeReport.ConflictCount}/{activeReport.PartialCount}/{activeReport.InfoCount}");
        Check(activeReport.Detected[0].Severity == ModCompatibilityRegistry.Conflict
            && activeReport.Detected[^1].Severity == ModCompatibilityRegistry.Info, "Detected entries sorted by severity");

        // Targeted single-subsystem checks.
        var lootOnly = ModCompatibilityRegistry.Evaluate(sampleLoaded, allOff with { LootWeights = true });
        var lootMap = lootOnly.Detected.ToDictionary(f => f.ModId, StringComparer.OrdinalIgnoreCase);
        Check(lootMap["vaalforged-drop"].Severity == ModCompatibilityRegistry.Conflict
            && lootMap["le-trade-bridge"].Severity == ModCompatibilityRegistry.Partial
            && lootMap["cosmeticdrops"].Severity == ModCompatibilityRegistry.Info
            && lootMap["excitingitems"].Severity == ModCompatibilityRegistry.Info
            && lootMap["hightieraffixes"].Severity == ModCompatibilityRegistry.Info
            && lootMap["qol"].Severity == ModCompatibilityRegistry.Info
            && lootMap["fullstackdrops"].Severity == ModCompatibilityRegistry.Info, "LootWeights isolation");

        var fsOnly = ModCompatibilityRegistry.Evaluate(sampleLoaded, allOff with { FullStackDrops = true });
        var fsMap = fsOnly.Detected.ToDictionary(f => f.ModId, StringComparer.OrdinalIgnoreCase);
        Check(fsMap["fullstackdrops"].Severity == ModCompatibilityRegistry.Conflict
            && fsMap["fullstackdrops"].SubsystemActive
            && fsMap["vaalforged-drop"].Severity == ModCompatibilityRegistry.Info, "FullStackDrops isolation switches fullstackdrops to conflict");

        var wrOnly = ModCompatibilityRegistry.Evaluate(sampleLoaded, allOff with { Exciting = true, WellRolled = true });
        var wrMap = wrOnly.Detected.ToDictionary(f => f.ModId, StringComparer.OrdinalIgnoreCase);
        Check(wrMap["hightieraffixes"].Severity == ModCompatibilityRegistry.Partial
            && wrMap["toptieronly"].Severity == ModCompatibilityRegistry.Partial
            && wrMap["excitingitems"].Severity == ModCompatibilityRegistry.Partial
            && wrMap["vaalforged-drop"].Severity == ModCompatibilityRegistry.Info, "WellRolled isolation");

        // Peer co-load detection without active Balance Studio subsystems.
        var peerReport = ModCompatibilityRegistry.Evaluate(["le-trade-bridge", "liveeconomy"], allOff);
        Check(peerReport.PartialCount == 2 && peerReport.Detected.All(f => f.PeerConflict && !f.SubsystemActive),
            "Peer co-load detection for le-trade-bridge + liveeconomy");
    }

    static async Task CheckDocuments(string root)
    {
        var service = new CoreStatusService(Path.Combine(root, "Agents"), ["Mageblood", "Paradoxica", "The Brine Crown"]);
        var view = service.Read();
        if (view.Files == 0) return;
        string[] terms = ["mAgEbLoOd", "Paradoxica", "The Brine Crown", "Summon Skeletons", "Spark", "Spectral Throw",
            "Elementalist", "Juggernaut", "Phrecia", "\u041c\u0430\u0433", "!!!"];
        var reports = terms.Select(t => service.Check(view, t)).ToArray();
        Check(view.Cards.DistinctBy(c => (c.Category,c.Name)).Count() == view.Cards.Length, "Duplicate cards");
        Console.WriteLine($"[docs] {view.Files} files, {view.Cards.Length} cards. " +
            string.Join(", ", reports.Select(r => r.Term + "=" + r.Verdict)));
        Fixture("overview.json", view.Overview);
        Fixture("build.json", new { view.UpdatedUtc, Results = reports });
        if (Environment.GetEnvironmentVariable("BS_CHECK_HTTP") != "1") return;
        using var listener = new System.Net.HttpListener();
        var url = $"http://localhost:{Random.Shared.Next(30000, 48000)}/api/core-status/";
        listener.Prefixes.Add(url);
        listener.Start();
        using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { UseProxy = false })
            { Timeout = TimeSpan.FromSeconds(5) };
        foreach (var body in new[] { JsonSerializer.Serialize(terms), string.Join("\n", terms), "", "[]", "{}", "[42]" })
        {
            var task = http.PostAsync(url + "check-build", new System.Net.Http.StringContent(body));
            var ctx = await listener.GetContextAsync().WaitAsync(http.Timeout);
            Check(await WebEditorServer.TryHandleCoreStatusAsync(ctx, "POST", ctx.Request.Url!.AbsolutePath, service), "Build route");
            using var response = await task;
            bool valid = body.Length > 10;
            Check((int)response.StatusCode == (valid ? 200 : 400), "Build request validation");
            if (!valid) continue;
            var rows = JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync()).GetProperty("results");
            Check(rows.EnumerateArray().Select(r => r.GetProperty("verdict").GetString()).SequenceEqual(reports.Select(r => r.Verdict)), "Build results");
        }

        // Verify GET /api/core-status/mods and reject POST on the read-only route.
        var baseSnap = new BalanceStudioState(_ => { }).Current;
        var activeSnap = baseSnap with
        {
            Loot = new LootBalanceConfig { Global = new() { Quantity = 2.0 } },
            Cosmetics = new CosmeticsPetsConfig { Drops = new() { Enabled = true } },
        };
        string[] loaded = ["vaalforged-drop", "cosmeticdrops", "fullstackdrops"];

        var getTask = http.GetAsync(url + "mods");
        var getCtx = await listener.GetContextAsync().WaitAsync(http.Timeout);
        Check(await WebEditorServer.TryHandleCoreStatusAsync(getCtx, "GET", getCtx.Request.Url!.AbsolutePath, service, () => activeSnap, () => loaded), "Mods GET route");
        using var getResp = await getTask;
        Check((int)getResp.StatusCode == 200, "Mods GET returns 200");
        using var modsDoc = JsonDocument.Parse(await getResp.Content.ReadAsStringAsync());
        var rootEl = modsDoc.RootElement;
        Check(rootEl.GetProperty("conflictCount").GetInt32() == 2
            && rootEl.GetProperty("partialCount").GetInt32() == 0
            && rootEl.GetProperty("infoCount").GetInt32() == 1
            && rootEl.GetProperty("detected").GetArrayLength() == 3
            && rootEl.GetProperty("registry").GetArrayLength() == ModCompatibilityRegistry.Entries.Count, "Mods GET payload");

        var postTask = http.PostAsync(url + "mods", new System.Net.Http.StringContent("{}"));
        var postCtx = await listener.GetContextAsync().WaitAsync(http.Timeout);
        Check(!await WebEditorServer.TryHandleCoreStatusAsync(postCtx, "POST", postCtx.Request.Url!.AbsolutePath, service, () => activeSnap, () => loaded), "Mods POST rejected");
        postCtx.Response.StatusCode = 403;
        postCtx.Response.Close();
        using var postResp = await postTask;
        Check((int)postResp.StatusCode == 403, "Mods POST status");
    }

    static readonly string? fixtures = Environment.GetEnvironmentVariable("BS_WEB_FIXTURES") == "1"
        ? Directory.CreateTempSubdirectory("bs-web-").FullName : null;

    static void Fixture(string name, object value)
    {
        if (fixtures != null) File.WriteAllText(Path.Combine(fixtures, name), value as string ??
            JsonSerializer.Serialize(value, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }

    public static int Main(string[] args)
    {
        try
        {
            var cwd = new DirectoryInfo(Environment.CurrentDirectory);
            if (!string.Equals(cwd.Parent?.FullName, Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())), StringComparison.OrdinalIgnoreCase)
                || !cwd.Name.StartsWith("balance-studio-verify-", StringComparison.Ordinal)
                || !Guid.TryParseExact(cwd.Name["balance-studio-verify-".Length..], "N", out _)) throw new InvalidOperationException("Unsafe verification folder.");
            string sandboxMods = Path.GetFullPath(Path.Combine("data", "mods"));
            if (!sandboxMods.StartsWith(cwd.FullName + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || Directory.Exists("data") && new DirectoryInfo("data").LinkTarget != null
                || Directory.Exists(sandboxMods) && new DirectoryInfo(sandboxMods).LinkTarget != null)
                throw new InvalidOperationException("Unsafe test data directory");
            Console.WriteLine($"[sandbox] Test config directory {sandboxMods}");
            if (args is [_, "--forest"])
            {
                Environment.SetEnvironmentVariable("Game_SQL_DIR", Path.Combine(args[0], "sql"));
                GameServer.Core.ClientTables.LoadAll();
                Program.Stats = new();
                GameTables.Isolated(() => GameData.Open("data/world.db"));
                WorldLoader.Load();
                System.Reflection.Assembly.LoadFrom(Path.Combine(args[0], "Modules/Core/Content/Wildwood/bin/wildwood.dll"));
                var devices = MapDevice.Load("data", row => (uint)(row + 1));
                int ordinary = 0, excluded = 0;
                foreach (var row in GameServer.Core.ClientTables.Table("WorldAreas"))
                {
                    string id = row.Text("Id") ?? "";
                    var area = new MapDevice.MapArea((ushort)row.Int("HASH16"), id, row.Text("Name") ?? "", 16)
                    { IsMapArea = row.Bool("IsMapArea"), IsUniqueMapArea = row.Bool("IsUniqueMapArea") };
                    var map = new MapDevice.Run("test", area, MapMods.None);
                    bool allowed = LeagueMechanicsEngine.Eligible(map, area.Hash16, devices);
                    if (id == "MapWorldsBeach")
                    {
                        Check(allowed, "Beach is eligible");
                        ordinary++;
                        foreach (uint boss in new[] { Stat.MapContainsCitadel, Stat.MapElderBossVariation })
                            Check(!LeagueMechanicsEngine.Eligible(map with { Mods = new MapMods(new Dictionary<uint,int> { [boss] = 1 }) }, area.Hash16, devices), "Occupied Beach");
                    }
                    if (!area.IsMapArea || area.IsUniqueMapArea || id.Contains("Invitation") || id.Contains("PrimordialBoss")
                        || id is "MapWorldsChimera" or "MapWorldsPhoenix" or "MapWorldsMinotaur" or "MapWorldsHydra"
                        || id.Contains("Maven") || id.Contains("ShapersRealm") || id.Contains("ElderArena") || id.Contains("AtlasExilesBoss"))
                    {
                        Check(!allowed, "Excluded WorldAreas row " + id);
                        if (area.Name == "Seething Chyme") excluded++;
                    }
                }
                Check(ordinary > 0 && excluded > 0, "Beach and Seething Chyme present");
                NativeForest(new BalanceStudioState(Console.WriteLine)).GetAwaiter().GetResult();
                WildwoodBurrowIntegration(new BalanceStudioState(Console.WriteLine)).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count} native Wildwood checks passed.");
                int beforeWave = _count;
                WaveOne(args[0]);
                Console.WriteLine($"[OK] {_count - beforeWave} Wave 1 checks passed.");
                beforeWave = _count;
                WaveTwo();
                Console.WriteLine($"[OK] {_count - beforeWave} Wave 2 checks passed (plus ladder cache in SQLite suite).");
                beforeWave = _count;
                LeagueSpawns(args[0]);
                WaveThree();
                Console.WriteLine($"[OK] {_count - beforeWave} Wave 3 checks passed (plus Fast Campaign in XP suite).");
                beforeWave = _count;
                UniqueDropChecks(args[0], new UniqueCatalogBridge(StatDescriptionFormatter.Load()));
                Console.WriteLine($"[OK] {_count - beforeWave} unique drop checks passed.");
                beforeWave = _count;
                DivinationCardsChecks(args[0], new UniqueCatalogBridge(StatDescriptionFormatter.Load()));
                Console.WriteLine($"[OK] {_count - beforeWave} divination card checks passed.");
                beforeWave = _count;
                RewardReceiptChecks().GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} challenge receipt checks passed.");
                beforeWave = _count;
                AutoLevelGemsChecks(args[0]).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} AutoLevelGems checks passed.");
                beforeWave = _count;
                ChatHubChecks(args[0]).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} ChatHub checks passed.");
                beforeWave = _count;
                DropFeedChecks(args[0]).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} DropFeed checks passed.");
                beforeWave = _count;
                DeathRecapChecks(args[0]).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} DeathRecap checks passed.");
                beforeWave = _count;
                ModerationChecks(args[0]).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} Moderation checks passed.");
                beforeWave = _count;
                CurrencyExchangeChecks(args[0]).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} CurrencyExchange checks passed.");
                BreachTreeChecks(args[0]);
                beforeWave = _count;
                WildwoodAllClassesChecks(args[0]).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} WildwoodAllClasses checks passed.");
                beforeWave = _count;
                LabEnchantOrbChecks(args[0]).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} LabEnchantOrb checks passed.");
                beforeWave = _count;
                CadiroFatedChecks(args[0]).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} CadiroFated checks passed.");
                beforeWave = _count;
                Act4SoftlockFixesChecks(args[0]);
                Console.WriteLine($"[OK] {_count - beforeWave} Act4SoftlockFixes checks passed.");
                beforeWave = _count;
                Wave2GemsAndPatchNotesChecks(args[0]).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} Wave2GemsAndPatchNotes checks passed.");
                beforeWave = _count;
                Wave3LootAndAutoLevelChecks(args[0]).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} Wave3LootAndAutoLevel checks passed.");
                beforeWave = _count;
                DifficultyOverhaulChecks(args[0]);
                Console.WriteLine($"[OK] {_count - beforeWave} DifficultyOverhaul checks passed.");
                beforeWave = _count;
                AtlasTreePipelineChecks(args[0]);
                Console.WriteLine($"[OK] {_count - beforeWave} AtlasTreePipeline checks passed.");
                beforeWave = _count;
                HideoutsSyncChecks(args[0]).GetAwaiter().GetResult();
                Console.WriteLine($"[OK] {_count - beforeWave} HideoutsSync checks passed.");
                return 0;
            }
            if (Directory.Exists("data")) throw new InvalidOperationException("Unsafe verification folder.");
            var logs = new List<string>();
            var state = new BalanceStudioState(logs.Add);
            Check(!state.Current.AwakenedDropsEnabled && !JsonSerializer.Deserialize<AwakenedDropConfig>("{}")!.DropsEnabled
                && !state.Current.Idols.Enabled && state.Current.Idols.IsEmpty && !state.Current.SkipCampaign.Enabled
                && state.Current.SkipCampaign.IsDefault && !state.Current.Gamba.PriceByCharacterLevel && state.Current.Gamba.IsEmpty
                && !state.Current.Gamba.AnyActive && !state.Current.Ladder.AutoSnapshotsEnabled
                && state.Current.Ladder.Enabled && new AccessConfig() is { PortalPortEnabled: true, PortalPort: 7076, ListenExternal: false },
                "Clean install keeps only read-only ladder and local portal enabled among these switches");
            Fixture("defaults.json", state.Current);
            Notes(state.Current, Path.Combine(args[0], "Mods/Binaries/balance-studio/Web"));
            CoreStatus();
            ModCompatibility();
            FilterChecks(Path.Combine(args[0],"Mods/Binaries/balance-studio/Web")).GetAwaiter().GetResult();
            GuestCollection(Path.Combine(args[0], "Mods/Binaries/balance-studio"), state);
            if (fixtures != null) Console.WriteLine("[fixtures] " + fixtures);
            CheckDocuments(args[0]).GetAwaiter().GetResult();
            GemsAndUniques(state);
            Gamba(state);
            Crafting();
            Leagues();
            Settings();
            AccessAndConsole();
            Monsters(state);
            Campaign(state);
            Statistics(logs.Add);
            if (Environment.GetEnvironmentVariable("BS_CHECK_HTTP") == "1")
                CheckAfflictionHttp(state).GetAwaiter().GetResult();
            CheckAwakened(state).GetAwaiter().GetResult();
            System.Reflection.Assembly.LoadFrom(Path.Combine(args[0], "Modules/Core/Content/Wildwood/bin/wildwood.dll"));
            Affliction(state);
            ForestTrials();
            Loot(state);
            FullStackDropsChecks(args[0], state, logs.Add);
            LootAntiClutterChecks(args[0], state, logs.Add);
            Presets();
            Challenges();
            PetTiers();
            var after = new BalanceStudioState(logs.Add).Current;
            Check(after.Affliction == state.Current.Affliction && !after.Affliction.EnableCharms
                && !after.Affliction.CharmTwoModifiers && !after.Affliction.ExcludeInertModifiers
                && after.Affliction.TwwtDropChance == 0, "Affliction false/zero restart");
            Check(after.FastCampaign == state.Current.FastCampaign, "Fast Campaign JSON roundtrip");
            Check(!after.SkipCampaign.Enabled && after.SkipCampaign.StartingGold == 0
                && after.SkipCampaign.RefundPoints == 0 && after.SkipCampaign.AscendancyPoints == 0, "False/zero roundtrip");
            Check(!after.AwakenedDropsEnabled, "Awakened master switch false restart");
            Check(!after.Awakened.ForGem("Example").Enabled && after.Awakened.ForGem("Example").Weight == 0, "Disabled gem roundtrip");
            Check(after.Loot.ItemWeights["test"] == 0 && after.Loot.Global.Quantity == 0, "Blocked drops roundtrip");
            Check(after.Difficulty.Monsters.GlobalHpMultiplier == 2 && after.Difficulty.Campaign.ActsXpMultiplier == 3
                && !after.Difficulty.Paragon.AnnounceLevelUp, "Scoped edits survived restart");
            Check(logs.Count == 0, string.Join(Environment.NewLine, logs));
            BuilderChecks(args[0]).GetAwaiter().GetResult();
            PassiveTreesChecks().GetAwaiter().GetResult();
            Console.WriteLine($"[OK] {_count} isolated C# checks passed.");
            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine("[FAIL] " + e);
            return 1;
        }
    }

    static void PetTiers()
    {
        double start = PetAutoLootEngine.LootSpeed(37, 4.5, 0);
        double mid = PetAutoLootEngine.LootSpeed(37, 4.5, 0.09);
        double top = PetAutoLootEngine.LootSpeed(37, 4.5, 0.18);
        Check(start == 37 && start < mid && mid < top && top < 92.5
            && PetAutoLootEngine.LootSpeed(37, 3, 1) < top, "Tier speed ramps without a launch spike");
        Check(PetAutoLootEngine.LootSpeed(70, 4.5 * 1.35, 1) == 92.5
            && PetAutoLootEngine.LootSpeed(110, 15, 1) == 110, "Cap bonuses without slowing a fast owner");
        var left = new SpawnedPet(new GameServer.Core.World.WalkEstimator(10, 10, 37), 1);
        var right = new SpawnedPet(new GameServer.Core.World.WalkEstimator(10, 20, 37), -1);
        left.Walk.Order(47, 10, 0);
        right.Walk.Order(47, 20, 0);
        var here = left.Walk.Position(0.1);
        left.Walk.SetSpeed(mid, 0.1);
        Check(left.Walk.Position(0.1) == here && left.Walk.ArrivesAt < right.Walk.ArrivesAt
            && PetAutoLootEngine.InspectOrder(left, 0.1, 0, 47, 10) == PetAutoLootEngine.OrderState.Walking,
            "Native path remains continuous and the two slots move independently");
        Check(PetAutoLootEngine.InspectOrder(left, 0.9, 0, 47, 10) == PetAutoLootEngine.OrderState.Reached
            && PetAutoLootEngine.InspectOrder(right, 1.1, 0, 52, 20) == PetAutoLootEngine.OrderState.Interrupted,
            "Arrival and short paths are distinct");
        left.Target = (47, 10);
        Check(PetAutoLootEngine.InspectOrder(left, 1, 0, 47, 10) == PetAutoLootEngine.OrderState.Interrupted
            && !PetAutoLootEngine.NeedsReturn(left, 1, (150, 10)) && !PetAutoLootEngine.NeedsReturn(right, 1, (10, 20))
            && PetAutoLootEngine.NeedsReturn(right, 1, (130, 20)), "Follow and local gates take priority over loot orders");
        Check(PetAutoLootEngine.NeedsReturn(right, 0.2, (10, 20))
            && !PetAutoLootEngine.NeedsReturn(right, 0.2, (60, 20)), "Cancel a vanished target only when the route diverges");
        var solo = new SpawnedPet(new GameServer.Core.World.WalkEstimator(10, 20, 60, blockers: static () => [],
            limit: GameServer.Core.World.ClientPathfinder.SearchLimit.Expansions1000), 1);
        solo.Walk.Order(75, 20, 0);
        int lastX = 10;
        for (int frame = 1; frame <= 30; frame++)
        {
            double now = frame / 30d;
            double speed = PetAutoLootEngine.LootSpeed(60, 3, now);
            solo.Walk.SetSpeed(37 * (1 + Math.Round((speed / 37 - 1) * 100) / 100), now);
            int x = solo.Walk.Position(now).X;
            Check(x >= lastX && x - lastX <= 4, "Single pet T3 moves continuously at 30 Hz");
            lastX = x;
        }
        Check(lastX == 75 && solo.Walk.ArrivesAt < 1, "A solo pet reaches a full tier 3 range in under one second at owner speed 60");
        HashSet<uint> claimed = [1];
        Dictionary<uint, double> retry = new() { [2] = 1 };
        Check(!PetAutoLootEngine.CanDispatch(1, claimed, retry) && !PetAutoLootEngine.CanDispatch(2, claimed, retry)
            && PetAutoLootEngine.CanDispatch(3, claimed, retry), "Second pet skips claimed and cooling-down drops");

        var def = new PetAutoLootConfig { Enabled = true };
        Check(PetAutoLootEngine.UsesInstantPickup(def, def.Tiers[4], null)
            && !PetAutoLootEngine.UsesInstantPickup(def, def.Tiers[3], null)
            && PetAutoLootEngine.UsesInstantPickup(def with { PickupMode = "instant" }, def.Tiers[1], false)
            && !PetAutoLootEngine.UsesInstantPickup(def with { AllowPlayerInstantToggle = true }, def.Tiers[4], false),
            "Instant mode and tier preferences bypass loot walks");
        Check(PetAutoLootEngine.ComputePetTierForValue(0, def) == 1
            && PetAutoLootEngine.ComputePetTierForValue(159, def) == 1
            && PetAutoLootEngine.ComputePetTierForValue(160, def) == 2
            && PetAutoLootEngine.ComputePetTierForValue(279, def) == 2
            && PetAutoLootEngine.ComputePetTierForValue(280, def) == 3
            && PetAutoLootEngine.ComputePetTierForValue(449, def) == 3
            && PetAutoLootEngine.ComputePetTierForValue(450, def) == 4,
            "Pet tier thresholds 1..4 by price");

        var customTiers = PetAutoLootConfig.DefaultTiers().ToList();
        customTiers[4] = customTiers[4] with { MinPetValue = 600 };
        var customCfg = def with { Tiers = customTiers };
        Check(PetAutoLootEngine.ComputePetTierForValue(500, customCfg) == 3
            && PetAutoLootEngine.ComputePetTierForValue(600, customCfg) == 4,
            "Pet tier respects custom threshold");

        var petEntry = new CosmeticEntry { Name = "Breachlord Pet", Kind = "Pet", Value = 320 };
        string unlockSuffix = PetAutoLootEngine.BuildPetUnlockChatSuffix(petEntry, def, 4, "Breach");
        Check(unlockSuffix.Contains("Тир 3", StringComparison.Ordinal)
            && unlockSuffix.Contains("Редкий", StringComparison.Ordinal)
            && unlockSuffix.Contains("320", StringComparison.Ordinal)
            && unlockSuffix.Contains("Петов: 4", StringComparison.Ordinal),
            "Pet unlock chat suffix includes tier, rarity, price, and count");

        var profByValue = new EffectivePetProfile(
            1, 3, def.Tiers[3],
            [new WornPetInfo(18, 123, "Breachlord Pet", 320, "breach", "Breach", 3)],
            320, 2, 65, 3.0, false, true, true, [], ["breach"],
            TierReasonKind: "value", TierMinPetValue: 280, TierMinOwnedPets: 8);
        var ownedSample = new List<(string Name, int Value, int Tier, string? SourceLabel, bool Equipped)>
        {
            ("Uber Dragon", 500, 4, "Uber", false),
            ("Breachlord Pet", 320, 3, "Breach", true),
            ("Starter Cat", 50, 1, null, false),
        };
        string statusText = PetAutoLootEngine.BuildPetStatusText(profByValue, def, ownedSample);
        Check(statusText.Contains("[T3] Breachlord Pet", StringComparison.Ordinal)
            && statusText.Contains("Итог: Тир 3 (Редкий)", StringComparison.Ordinal)
            && statusText.Contains("по цене пета (320 ≥ 280)", StringComparison.Ordinal)
            && statusText.Contains("[T4] Uber Dragon", StringComparison.Ordinal),
            "Pet status output shows personal tier, effective tier reason, and best pets");

        string listT4 = PetAutoLootEngine.BuildPetListText(ownedSample, 4, allUnlockedByDropsOff: false);
        Check(listT4.Contains("[T4] Uber Dragon", StringComparison.Ordinal)
            && !listT4.Contains("Starter Cat", StringComparison.Ordinal),
            "/pet list 4 filters strictly to Tier 4 pets");
    }

    static void Campaign(BalanceStudioState state)
    {
        Check(new[] { "1_1_1", "1_5_1", "2_6_1", "2_10_1", "1_SideArea7_3", "3_3_8_4" }
            .All(CampaignProgressionEngine.IsActAreaId), "Story and act side areas");
        Check(!new string?[] { null, "", "2_11_endgame_town", "MapWorldsBeach", "Delve_Main", "MapSideArea1_2",
            "1_Labyrinth_AirlockClean", "HeistHub", "Programming_Lite" }.Any(CampaignProgressionEngine.IsActAreaId),
            "No campaign penalties, loot or act XP in other content");
        Check(SkipCampaignService.RetainExtraPoints(27, 0, 23, 5) == 5, "Preserve campaign and Paragon points");
        Check(SkipCampaignService.RetainExtraPoints(9, 6, 18, 0) == 6, "Preserve allocated tree");
        Check(SkipCampaignService.RetainExtraPoints(8, 0, 2, 0) == 6, "Limit imported-point replacement");
        Check(CampaignProgressionEngine.AdjustPassiveBonus(7, 5, 0, 6) == (6, 4), "Defer withdrawal of spent points");
        Check(CampaignProgressionEngine.AdjustPassiveBonus(6, 4, 0, 0) == (2, 0), "Preserve unrelated passive points");
        Check(CampaignProgressionEngine.AdjustPassiveBonus(65534, 0, 10, 0) == (65535, 1), "Track only granted points");
        Check(state.Current.FastCampaign == new FastCampaignConfig(false, 5, 50), "Fast defaults");
        Check(new FastCampaignConfig(true, 0, 301).Normalized() == new FastCampaignConfig(true, 1, 300), "Fast bounds");
        Check(CampaignProgressionEngine.ScaleKillXp(uint.MaxValue, 2, 100) == uint.MaxValue, "XP overflow");
        Check(CampaignProgressionEngine.ScaleKillXp(10, 2.5, 5) == 125, "XP stacking");
        const string owner = "studio-check";
        var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
            new HashSet<string> { owner });
        var origSys = SystemSettings.Default.Values;
        try
        {
            SystemSettings.Default.Replace(new Dictionary<string, double>(origSys, StringComparer.OrdinalIgnoreCase)
            {
                ["campaign_doors_enabled"] = 1.0,
                ["drop_penalty_enabled"] = 1.0,
                ["campaign_chest_density_multiplier"] = 1.0,
            });
            using var settings = new SystemSettingsCoordinator(_ => { });
            using var campaign = new CampaignProgressionEngine(state, settings, _ => { });
            campaign.Register(owner);
            Player MakePlayer(string area = "1_1_2") =>
                new(new AreaLayout(1, area, 50, 50, 1, 1, (_, _) => true, []), 2, 2) { LeagueModule = league };
            int Speed(string area = "1_1_2")
            {
                var p = MakePlayer(area);
                var sources = GameEvents.WithPlayerStatSources(p, []);
                int raw = sources.GetValueOrDefault(Stat.BaseMovementVelocityPlusPct);
                int effective = Game.PassiveBonus(sources, default, default).MovementVelocityPct;
                Check(raw == effective, $"Movement velocity flows from PlayerStatSources into PassiveBonus ({raw} vs {effective})");
                return effective;
            }
            uint Xp(string area = "1_1_2")
            {
                var p = MakePlayer(area);
                var gain = new ExperienceGain(p, new MonsterInfo("", "", 1, MonsterRarity.Normal, 0, 0), 10);
                foreach (var handler in GameEvents.Experience.For(p)) handler(gain);
                return gain.Experience;
            }
            decimal DeathPenalty(string area = "1_1_2")
            {
                var p = MakePlayer(area);
                decimal pct = 10m;
                foreach (var handler in GameEvents.DeathPenaltyPct.For(p))
                    pct = handler(p, pct).GetAwaiter().GetResult();
                return pct;
            }
            Check(Speed() == 0 && !GameEvents.Stats.Any && Xp() == 10, "Disabled hooks (not on dead GameEvents.Stats)");
            long rev0 = SourceRevisionClock.Value;
            state.UpdateFastCampaign(f => f with { Enabled = true });
            campaign.SyncFastCampaign();
            campaign.SyncFastCampaign();
            Check(SourceRevisionClock.Value > rev0 && !GameEvents.Stats.Any && Speed() == 50 && Xp() == 50,
                "Speed added once via PlayerStatSources with SourceRevisionClock bump");
            Check(!CampaignProgressionEngine.IsFastCampaignActCombatArea(null), "No layout");
            foreach (string id in new[] { "1_1_1", "1_2_14_3", "1_3_18_2", "1_4_5_2", "1_5_8", "2_6_15",
                "2_7_5_map", "2_8_7_1_", "2_9_10_2", "2_10_5", "2_10_6" })
                Check(Speed(id) == 50 && Xp(id) == 50, $"Fast Campaign enabled in {id}");
            foreach (string id in Enumerable.Range(1, 10).Select(a => $"{(a <= 5 ? 1 : 2)}_{a}_town").Concat(new[]
                { "G1", "1_1_unknown", "1_1_999", "Hideout4_3", "GuildHideout__", "2_11_town", "2_11_endgame_town",
                  "2_11_lab", "MapWorldsBeach", "MapWorldsStrandUnique", "MapWorldsShapersRealm", "Menagerie_Hub",
                  "KalguuranSettlersLeague", "HeistHub", "Delve_Hub", "SanctumFoyer_Fellshrine", "1_Labyrinth_AirlockClean",
                  "1_Labyrinth_boss_1", "1_SideArea1_1", "3_3_8_4" }))
                Check(Speed(id) == 0 && Xp(id) == 10, $"Fast Campaign excluded in {id}");
            state.SetDifficultyConfig(new()
            {
                Campaign = new()
                {
                    Enabled = true,
                    ActsXpMultiplier = 3,
                    ActsLootQuantityMultiplier = 2,
                    ActsLootRarityMultiplier = 1.5,
                    KitavaPenaltyMode = "none",
                    DeathPenaltyActsPct = 2,
                    DeathPenaltyMapsPct = 4,
                    DisableCampaignDoors = true,
                    DisableDropLevelPenalty = true,
                    CampaignChestDensityMultiplier = 2.5,
                }
            }, "campaign");
            campaign.SyncAll();
            Check(Xp("1_SideArea1_1") == 30 && Speed("1_SideArea1_1") == 0, "Independent general campaign XP");
            Check(Xp() == 150 && Xp("MapWorldsBeach") == 10, "Campaign XP bonuses stack only in acts");
            Check(!SystemSettings.Default.CampaignDoorsEnabled
                && !SystemSettings.Default.DropPenaltyEnabled
                && Math.Abs(SystemSettings.Default.Get("campaign_chest_density_multiplier") - 2.5) < 1e-6,
                "Campaign general settings push doors, drop penalty, and chest density to SystemSettings");
            Check(DeathPenalty("1_1_2") == 2m
                && (!ServerLevels.IsMapArea("MapWorldsBeach") || DeathPenalty("MapWorldsBeach") == 4m),
                $"Campaign death penalty overrides apply separately for acts and maps (acts={DeathPenalty("1_1_2")}, mapFlag={ServerLevels.IsMapArea("MapWorldsBeach")}, maps={DeathPenalty("MapWorldsBeach")})");
            var actDrops = new DropRoll(MakePlayer("1_1_2"), new MonsterInfo("", "", 1, MonsterRarity.Normal, 0, 0));
            var mapDrops = new DropRoll(MakePlayer("MapWorldsBeach"), new MonsterInfo("", "", 1, MonsterRarity.Normal, 0, 0));
            foreach (var h in GameEvents.Drops.All) { h(actDrops); h(mapDrops); }
            Check(Math.Abs(actDrops.Quantity - 2.0) < 1e-6 && Math.Abs(actDrops.Rarity - 1.5) < 1e-6
                && Math.Abs(mapDrops.Quantity - 1.0) < 1e-6 && Math.Abs(mapDrops.Rarity - 1.0) < 1e-6,
                "Campaign IIQ/IIR apply only in acts");
            var kitavaHero = MakePlayer("2_6_1");
            kitavaHero.Character.QuestFlags.Add("a5q6-CompletedBoss");
            // Game..cctor initializes projectile definitions and requires WorldLoader (--forest mode);
            // Kitava resistance compensation is exercised in WaveThree() where ClientTables/Game are live.
            long revRefresh = SourceRevisionClock.Value;
            campaign.RefreshOnlinePlayersAsync(progression: false).GetAwaiter().GetResult();
            Check(SourceRevisionClock.Value > revRefresh, "RefreshOnlinePlayersAsync bumps SourceRevisionClock");

            state.SetDifficultyConfig(new(), "campaign");
            campaign.SyncAll();
            Check(SystemSettings.Default.CampaignDoorsEnabled
                && SystemSettings.Default.DropPenaltyEnabled
                && Math.Abs(SystemSettings.Default.Get("campaign_chest_density_multiplier") - 1.0) < 1e-6
                && DeathPenalty("1_1_2") == 10m,
                "Disabling campaign restores doors, drop penalty, chest density, and death penalty");
            state.UpdateFastCampaign(f => f with { Speed = 0 });
            campaign.SyncFastCampaign();
            Check(Speed() == 0 && !GameEvents.Stats.Any && Xp() == 50, "Remove speed while keeping XP");
            long revMax = SourceRevisionClock.Value;
            state.UpdateFastCampaign(f => f with { Speed = 300, Experience = 100 });
            campaign.SyncFastCampaign();
            Check(SourceRevisionClock.Value > revMax && Speed() == 300 && Xp() == 1000, "Maximum speed and XP");
            state.UpdateFastCampaign(f => f with { Enabled = false });
            campaign.SyncFastCampaign();
            Check(Speed() == 0 && !GameEvents.Stats.Any && Xp() == 10, "Disable active speed and XP");
        }
        finally
        {
            GameEventOwners.Release(owner, GameEventOwners.ModuleRank);
            SystemSettings.Default.Replace(origSys);
        }
        state.UpdateFastCampaign(f => f with { Speed = 0 });
        state.SetDifficultyConfig(new() { Campaign = new() { Enabled = true, ActsXpMultiplier = 3 },
            Paragon = new() { AnnounceLevelUp = false } }, "campaign");
        state.SetDifficultyConfig(new() { Monsters = new() { Enabled = true, GlobalHpMultiplier = 2 } }, "difficulty");
        Check(state.Current.Difficulty.Campaign.ActsXpMultiplier == 3, "Difficulty did not replace campaign");
        state.SetDifficultyConfig(state.Current.Difficulty with { Monsters = new() }, "campaign");
        Check(state.Current.Difficulty.Monsters.GlobalHpMultiplier == 2, "Campaign did not replace monsters");
        state.SetSkipCampaignConfig(new() { Enabled = false, StartingGold = 0, RefundPoints = 0, AscendancyPoints = 0 });
    }

    static void FullStackDropsChecks(string repoRoot, BalanceStudioState state, Action<string> log)
    {
        static ItemCatalog.BaseType Base(string id, string name, string cls, ushort maxStack = 1, QuestItemFlags? quest = null) =>
            new(1, id, name, (uint)Math.Abs(id.GetHashCode()), 1, 1, 0, [], 0, Class: cls, MaxStack: maxStack)
            {
                Quest = quest,
            };

        var wisdom = Base("Metadata/Items/Currency/CurrencyIdentification", "Scroll of Wisdom", "StackableCurrency", 40);
        var divine = Base("Metadata/Items/Currency/CurrencyModValues", "Divine Orb", "StackableCurrency", 10);
        var essence = Base("Metadata/Items/Currency/CurrencyEssenceGreed1", "Screaming Essence of Greed", "StackableCurrency", 9);
        var fossil = Base("Metadata/Items/Currency/CurrencyDelveCraftingCold", "Frigid Fossil", "StackableCurrency", 20);
        var resonator = Base("Metadata/Items/Delve/DelveStackableSocketableCurrencyReroll1", "Primitive Chaotic Resonator", "DelveStackableSocketableCurrency", 10);
        var omen = Base("Metadata/Items/Currency/RitualOmenRefresh", "Omen of Refreshment", "StackableCurrency", 10);
        var divCard = Base("Metadata/Items/DivinationCards/DivinationCardTheDoctor", "The Doctor", "DivinationCard", 8);
        var scarab = Base("Metadata/Items/Scarabs/ScarabAmbush1", "Ambush Scarab", "MapFragment", 20);
        var deliriumOrb = Base("Metadata/Items/Currency/CurrencyAfflictionOrbScarabs", "Skittering Delirium Orb", "StackableCurrency", 10);
        var simSplinter = Base("Metadata/Items/Currency/CurrencyAfflictionShard", "Simulacrum Splinter", "StackableCurrency", 300);
        var breachSplinter = Base("Metadata/Items/Currency/CurrencyBreachChaosShard", "Splinter of Chayula", "StackableCurrency", 100);
        var legionSplinter = Base("Metadata/Items/Currency/CurrencyLegionMarakethShard", "Timeless Maraketh Splinter", "StackableCurrency", 100);
        var shaperFrag = Base("Metadata/Items/MapFragments/CurrencyShaperFragment1", "Fragment of the Phoenix", "MapFragment", 10);
        var vaalFrag = Base("Metadata/Items/MapFragments/CurrencyVaalFragment1_1", "Sacrifice at Midnight", "MapFragment", 10);
        var elderFrag = Base("Metadata/Items/MapFragments/CurrencyElderFragment1", "Fragment of Enslavement", "MapFragment", 10);
        var sirusCrest = Base("Metadata/Items/MapFragments/CurrencySirusFragment1", "Al-Hezmin's Crest", "MapFragment", 10);
        var gold = Base(ItemDrops.GoldId, "Gold", ItemDrops.GoldClass, 50000);
        var lifeFlask = Base("Metadata/Items/Flasks/FlaskLife1", "Small Life Flask", "LifeFlask", 1);
        var utilFlask = Base("Metadata/Items/Flasks/FlaskUtility1", "Quicksilver Flask", "UtilityFlask", 1);
        var questItem = Base("Metadata/Items/QuestItems/Act1/MedicineChest", "Medicine Chest", "QuestItem", 10, new QuestItemFlags(null, null, null, null, null, null, null, null));
        var rareSword = Base("Metadata/Items/Weapons/OneHandWeapons/OneHandSwords/OneHandSword1", "Rusted Sword", "One Hand Sword", 1);
        var nonStackFrag = Base("Metadata/Items/MapFragments/CurrencyMavenKey", "The Maven's Writ", "MapFragment", 1);
        var vaultKey = Base("Metadata/Items/MapFragments/VoidbornVaultKey", "Voidborn Reliquary Key", "VaultKey", 1);

        // 1. Neutral start + backward compatibility with old JSON configs.
        var emptyCfg = new FullStackDropsConfig();
        var oldJsonLoot = BalanceStudioState.NormalizeLoot(
            JsonSerializer.Deserialize<LootBalanceConfig>("""{"global":{"quantity":2}}""",
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }));
        var emptyJsonLoot = BalanceStudioState.NormalizeLoot(
            JsonSerializer.Deserialize<LootBalanceConfig>("{}",
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }));
        Check(emptyCfg.IsEmpty && new LootBalanceConfig().IsEmpty
            && oldJsonLoot.FullStackDrops.IsEmpty && emptyJsonLoot.FullStackDrops.IsEmpty,
            "FullStackDrops neutral start and legacy JSON compatibility");

        var neutralSnap = new BalanceSnapshot(
            new Dictionary<string, GemOverride>(), new AwakenedDropConfig(),
            new Dictionary<string, UniqueOverride>(), new IdolBalanceConfig(),
            new LootBalanceConfig(), new ExcitingBalanceConfig(), new GambaBalanceConfig(),
            new CosmeticsPetsConfig(), new CraftingPoolsConfig(), new LeagueMechanicsConfig(),
            new DifficultyCampaignConfig(), new ChallengesConfig(), new LadderConfig(),
            new SkipCampaignConfig(), new FastCampaignConfig(), new AfflictionConfig());
        Check(RevisionHistoryService.CountActiveEdits(neutralSnap) == 0,
            "Neutral snapshot reports 0 active edits");
        Check(FullStackDropsEngine.ComputeStack(wisdom, 2, emptyCfg, new Random(1)) == 2
            && FullStackDropsEngine.ComputeStack(gold, 123, emptyCfg, new Random(1)) == 123
            && FullStackDropsEngine.ComputeAzurite(40, emptyCfg.Azurite, new Random(1)) == 40,
            "Disabled FullStackDrops is strictly a no-op");
        Check(!StudioSubsystemState.FromSnapshot(neutralSnap).FullStackDrops,
            "StudioSubsystemState.FullStackDrops is false under neutral defaults");

        // 2. Group classification accuracy.
        Check(FullStackDropsEngine.ClassifyItemGroup(wisdom) == FullStackDropsConfig.GroupCurrency
            && FullStackDropsEngine.ClassifyItemGroup(essence) == FullStackDropsConfig.GroupCurrency
            && FullStackDropsEngine.ClassifyItemGroup(fossil) == FullStackDropsConfig.GroupCurrency
            && FullStackDropsEngine.ClassifyItemGroup(resonator) == FullStackDropsConfig.GroupCurrency
            && FullStackDropsEngine.ClassifyItemGroup(omen) == FullStackDropsConfig.GroupCurrency
            && FullStackDropsEngine.ClassifyItemGroup(divCard) == FullStackDropsConfig.GroupDivCards
            && FullStackDropsEngine.ClassifyItemGroup(scarab) == FullStackDropsConfig.GroupFragments
            && FullStackDropsEngine.ClassifyItemGroup(deliriumOrb) == FullStackDropsConfig.GroupFragments
            && FullStackDropsEngine.ClassifyItemGroup(simSplinter) == FullStackDropsConfig.GroupFragments
            && FullStackDropsEngine.ClassifyItemGroup(breachSplinter) == FullStackDropsConfig.GroupFragments
            && FullStackDropsEngine.ClassifyItemGroup(legionSplinter) == FullStackDropsConfig.GroupFragments
            && FullStackDropsEngine.ClassifyItemGroup(shaperFrag) == FullStackDropsConfig.GroupMapFragments
            && FullStackDropsEngine.ClassifyItemGroup(vaalFrag) == FullStackDropsConfig.GroupMapFragments
            && FullStackDropsEngine.ClassifyItemGroup(elderFrag) == FullStackDropsConfig.GroupMapFragments
            && FullStackDropsEngine.ClassifyItemGroup(sirusCrest) == FullStackDropsConfig.GroupMapFragments
            && FullStackDropsEngine.ClassifyItemGroup(gold) == FullStackDropsConfig.GroupGold,
            "All 5 item-based FullStackDrops groups classify accurately");

        // 3. Excluded items: flasks, quest items, non-stackables.
        var allFullCfg = new FullStackDropsConfig
        {
            Enabled = true,
            Currency = new() { ChancePct = 100, Mode = FullStackDropsConfig.ModeFull },
            DivCards = new() { ChancePct = 100, Mode = FullStackDropsConfig.ModeFull },
            Fragments = new() { ChancePct = 100, Mode = FullStackDropsConfig.ModeFull },
            MapFragments = new() { ChancePct = 100, Mode = FullStackDropsConfig.ModeFull },
            Gold = new() { ChancePct = 100, Mode = FullStackDropsConfig.ModeFixed, FixedCount = 5000 },
            Azurite = new() { ChancePct = 100, Mode = FullStackDropsConfig.ModeFixed, FixedCount = 500 },
        };
        var disabledWithRules = allFullCfg with { Enabled = false };
        var legacyActiveLoot = BalanceStudioState.ParseLootJson(
            """{"fullStackDrops":{"currency":{"chancePct":100,"mode":"full"}}}""");
        var explicitOffLoot = BalanceStudioState.ParseLootJson(
            """{"fullStackDrops":{"enabled":false,"currency":{"chancePct":100,"mode":"full"}}}""");
        var disabledSnap = neutralSnap with { Loot = new LootBalanceConfig { FullStackDrops = disabledWithRules } };
        Check(disabledWithRules.HasAnyActiveRules && disabledWithRules.IsEmpty
            && disabledWithRules.ActiveRuleCount == 0
            && FullStackDropsEngine.ComputeStack(wisdom, 1, disabledWithRules, new Random(1)) == 1
            && !StudioSubsystemState.FromSnapshot(disabledSnap).FullStackDrops
            && RevisionHistoryService.CountActiveEdits(disabledSnap) == 0
            && legacyActiveLoot.FullStackDrops.Enabled && !legacyActiveLoot.FullStackDrops.IsEmpty
            && !explicitOffLoot.FullStackDrops.Enabled && explicitOffLoot.FullStackDrops.IsEmpty
            && explicitOffLoot.FullStackDrops.Currency.ChancePct == 100,
            "FullStackDrops master toggle suppresses rules while off and migrates legacy active JSON");
        var rng = new Random(42);
        Check(FullStackDropsEngine.ClassifyItemGroup(lifeFlask) is null
            && FullStackDropsEngine.ClassifyItemGroup(utilFlask) is null
            && FullStackDropsEngine.ClassifyItemGroup(questItem) is null
            && FullStackDropsEngine.ClassifyItemGroup(rareSword) is null
            && FullStackDropsEngine.ClassifyItemGroup(nonStackFrag) is null
            && FullStackDropsEngine.ClassifyItemGroup(vaultKey) is null
            && FullStackDropsEngine.ComputeStack(lifeFlask, 1, allFullCfg, rng) == 1
            && FullStackDropsEngine.ComputeStack(questItem, 1, allFullCfg, rng) == 1
            && FullStackDropsEngine.ComputeStack(rareSword, 1, allFullCfg, rng) == 1
            && FullStackDropsEngine.ComputeStack(nonStackFrag, 1, allFullCfg, rng) == 1
            && FullStackDropsEngine.ComputeStack(vaultKey, 1, allFullCfg, rng) == 1,
            "Flasks, quest items, and non-stackable items are never modified");

        // 4. All 6 groups and 3 modes (full, fixed, random — including random with chancePct=0).
        Check(FullStackDropsEngine.ComputeStack(wisdom, 1, allFullCfg, rng) == 40
            && FullStackDropsEngine.ComputeStack(divine, 1, allFullCfg, rng) == 10
            && FullStackDropsEngine.ComputeStack(divCard, 1, allFullCfg, rng) == 8
            && FullStackDropsEngine.ComputeStack(scarab, 1, allFullCfg, rng) == 20
            && FullStackDropsEngine.ComputeStack(deliriumOrb, 1, allFullCfg, rng) == 10
            && FullStackDropsEngine.ComputeStack(shaperFrag, 1, allFullCfg, rng) == 10
            && FullStackDropsEngine.ComputeStack(gold, 50, allFullCfg, rng) == 5000
            && FullStackDropsEngine.ComputeAzurite(40, allFullCfg.Azurite, rng) == 500,
            "All 6 groups apply full/fixed rules correctly");

        var fixedCfg = new FullStackDropsConfig
        {
            Enabled = true,
            Currency = new() { ChancePct = 100, Mode = FullStackDropsConfig.ModeFixed, FixedCount = 5 },
            DivCards = new() { ChancePct = 100, Mode = FullStackDropsConfig.ModeFixed, FixedCount = 50 },
        };
        Check(FullStackDropsEngine.ComputeStack(divine, 8, fixedCfg, rng) == 8
            && FullStackDropsEngine.ComputeStack(divine, 2, fixedCfg, rng) == 5
            && FullStackDropsEngine.ComputeStack(divCard, 1, fixedCfg, rng) == 8,
            "Non-gold stacks never shrink and clamp to real MaxStack");

        var randomEveryCfg = new FullStackDropsConfig
        {
            Enabled = true,
            Currency = new() { ChancePct = 0, Mode = FullStackDropsConfig.ModeRandom, MinCount = 3, MaxCount = 7 },
            Gold = new() { ChancePct = 0, Mode = FullStackDropsConfig.ModeRandom, MinCount = 200, MaxCount = 350 },
            Azurite = new() { ChancePct = 0, Mode = FullStackDropsConfig.ModeRandom, MinCount = 150, MaxCount = 250 },
        };
        var randRng = new Random(123);
        var curVals = Enumerable.Range(0, 40).Select(_ => (int)FullStackDropsEngine.ComputeStack(wisdom, 1, randomEveryCfg, randRng)).ToArray();
        var goldVals = Enumerable.Range(0, 40).Select(_ => (int)FullStackDropsEngine.ComputeStack(gold, 500, randomEveryCfg, randRng)).ToArray();
        var azVals = Enumerable.Range(0, 40).Select(_ => (int)FullStackDropsEngine.ComputeAzurite(10, randomEveryCfg.Azurite, randRng)).ToArray();
        Check(curVals.All(v => v is >= 3 and <= 7) && curVals.Distinct().Count() > 1
            && goldVals.All(v => v is >= 200 and <= 350) && goldVals.Distinct().Count() > 1
            && azVals.All(v => v is >= 150 and <= 250) && azVals.Distinct().Count() > 1,
            "Group random mode runs on every drop even when chancePct is 0 (and can override gold downward)");

        // 5. Gold hard clamp at 65535 (unnormalized + normalized, fixed + random).
        var rawOverGoldFixed = new FullStackDropsConfig
        {
            Enabled = true,
            Gold = new() { ChancePct = 100, Mode = FullStackDropsConfig.ModeFixed, FixedCount = 100000 },
        };
        var rawOverGoldRandom = new FullStackDropsConfig
        {
            Enabled = true,
            Gold = new() { Mode = FullStackDropsConfig.ModeRandom, MinCount = 100000, MaxCount = 150000 },
        };
        var normOverGoldFixed = FullStackDropsConfig.Normalize(rawOverGoldFixed);
        var normOverGoldRandom = FullStackDropsConfig.Normalize(rawOverGoldRandom);
        Check(FullStackDropsEngine.ComputeStack(gold, 10, rawOverGoldFixed, rng) == 65535
            && FullStackDropsEngine.ComputeStack(gold, 10, rawOverGoldRandom, rng) == 65535
            && normOverGoldFixed.Gold.FixedCount == 65535
            && normOverGoldRandom.Gold.MinCount == 65535 && normOverGoldRandom.Gold.MaxCount == 65535,
            "Gold is strictly clamped to 65535 in both fixed and random modes");

        // 6. Per-item overrides parsing, priority, and 0 exclusion.
        Check(FullStackDropsConfig.TryParseOverride("50", out var p1) && p1.ChancePct == 50 && p1.Mode == "full"
            && FullStackDropsConfig.TryParseOverride("100 full", out var p2) && p2.ChancePct == 100 && p2.Mode == "full"
            && FullStackDropsConfig.TryParseOverride("100 fixed 10", out var p3) && p3.ChancePct == 100 && p3.Mode == "fixed" && p3.FixedCount == 10
            && FullStackDropsConfig.TryParseOverride("30 random 5–15", out var p4) && p4.ChancePct == 30 && p4.Mode == "random" && p4.MinCount == 5 && p4.MaxCount == 15
            && FullStackDropsConfig.TryParseOverride("100 random 15-5", out var p5) && p5.MinCount == 5 && p5.MaxCount == 15
            && FullStackDropsConfig.TryParseOverride("0", out var p6) && p6.Disabled
            && !FullStackDropsConfig.TryParseOverride("bad rule", out _)
            && !FullStackDropsConfig.TryParseOverride("150 full", out _)
            && !FullStackDropsConfig.TryParseOverride("50 fixed 0", out _),
            "Per-item override parser accepts valid forms and rejects invalid rules");

        var ovCfg = FullStackDropsConfig.Normalize(allFullCfg with
        {
            Overrides = new(StringComparer.OrdinalIgnoreCase)
            {
                ["Scroll of Wisdom"] = "0",
                ["Divine Orb"] = "100 fixed 4",
                ["Ambush Scarab"] = "100 random 7-7",
                ["Gold"] = "100 fixed 100000",
                ["Invalid"] = "oops",
            },
        });
        Check(!ovCfg.Overrides.ContainsKey("Invalid") && ovCfg.Overrides["Scroll of Wisdom"] == "0"
            && FullStackDropsEngine.ComputeStack(wisdom, 1, ovCfg, rng) == 1
            && FullStackDropsEngine.ComputeStack(divine, 1, ovCfg, rng) == 4
            && FullStackDropsEngine.ComputeStack(scarab, 1, ovCfg, rng) == 7
            && FullStackDropsEngine.ComputeStack(gold, 50, ovCfg, rng) == 65535
            && FullStackDropsEngine.ComputeStack(divCard, 1, ovCfg, rng) == 8,
            "Per-item overrides take priority over groups including 0 exclusion and gold cap");

        // 7. Actual core hook subscription, zero overlap with LootBalanceHooks, and clean Dispose().
        const string testOwner = "bs-test-fullstack";
        int dropsBefore = GameEvents.Drops.All.Count();
        int chestBefore = GameEvents.ChestDrops.All.Count();
        int prepBefore = GameEvents.GroundItemPreparing.All.Count();
        int tickBefore = GameEvents.AreaTick.All.Count();
        using (var engine = new FullStackDropsEngine(state, log))
        {
            engine.Register(testOwner);
            Check(GameEvents.Drops.All.Count() == dropsBefore
                && GameEvents.ChestDrops.All.Count() == chestBefore
                && GameEvents.GroundItemPreparing.All.Count() == prepBefore + 1
                && GameEvents.AreaTick.All.Count() == tickBefore + 1,
                "FullStackDropsEngine subscribes strictly to GroundItemPreparing + scoped AreaTick");
        }
        Check(GameEvents.GroundItemPreparing.All.Count() == prepBefore
            && GameEvents.AreaTick.All.Count() == tickBefore,
            "FullStackDropsEngine.Dispose cleanly unsubscribes all hooks");

        // Verify all 4 drop source families route through InstanceGround.Add -> GameEvents.PrepareGroundItem.
        string[] requiredPaths =
        [
            "src/GameServer.Gateway/Saves/InstanceStore.cs",
            "Modules/Core/Game/Combat/Combat.cs",
            "Modules/Core/Game/World/CampaignChests.cs",
            "Modules/Core/Game/World/MapStrongboxes.cs",
            "Modules/Core/Game/World/VaalSideAreas.cs",
            "Modules/Core/Content/Blight/BlightChests.cs",
            "Modules/Core/Content/Delve/DelveTrips.cs",
        ];
        foreach (string rel in requiredPaths)
        {
            string full = Path.Combine(repoRoot, rel);
            if (!File.Exists(full)) continue;
            string body = File.ReadAllText(full);
            string needle = rel.EndsWith("InstanceStore.cs", StringComparison.Ordinal)
                ? "GameEvents.PrepareGroundItem"
                : "Ground.Add(";
            Check(body.Contains(needle, StringComparison.Ordinal),
                $"Core drop source {rel} must route through {needle}");
        }

        // 8. CountActiveEdits, PatchNotes (RU/EN), and ModCompatibilityRegistry.
        var activeSnap = neutralSnap with { Loot = new LootBalanceConfig { FullStackDrops = ovCfg } };
        Check(StudioSubsystemState.FromSnapshot(activeSnap).FullStackDrops,
            "StudioSubsystemState.FullStackDrops becomes true when configured");
        Check(RevisionHistoryService.CountActiveEdits(activeSnap) == ovCfg.ActiveRuleCount,
            $"CountActiveEdits tracks FullStackDrops rules (expected {ovCfg.ActiveRuleCount}, got {RevisionHistoryService.CountActiveEdits(activeSnap)})");

        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var neutralNotesRu = new PatchNotes(true, "Test", 1, webRoot);
        var neutralNotesEn = new PatchNotes(false, "Test", 1, webRoot);
        neutralNotesRu.Build(neutralSnap, new AccessConfig());
        neutralNotesEn.Build(neutralSnap, new AccessConfig());
        var disabledNotesRu = new PatchNotes(true, "Test", 1, webRoot);
        var disabledNotesEn = new PatchNotes(false, "Test", 1, webRoot);
        disabledNotesRu.Build(disabledSnap, new AccessConfig());
        disabledNotesEn.Build(disabledSnap, new AccessConfig());
        Check(neutralNotesRu.Sections.Count == 0 && neutralNotesEn.Sections.Count == 0
            && disabledNotesRu.Sections.Count == 0 && disabledNotesEn.Sections.Count == 0,
            "PatchNotes stay empty when FullStackDrops is vanilla or disabled with saved rules");

        var activeNotesRu = new PatchNotes(true, "Test", 2, webRoot);
        var activeNotesEn = new PatchNotes(false, "Test", 2, webRoot);
        activeNotesRu.Build(activeSnap, new AccessConfig());
        activeNotesEn.Build(activeSnap, new AccessConfig());
        var ruLootSec = activeNotesRu.Sections.FirstOrDefault(s => s.Id == "loot");
        var enLootSec = activeNotesEn.Sections.FirstOrDefault(s => s.Id == "loot");
        Check(ruLootSec is not null && ruLootSec.Entries.Count > 0
            && enLootSec is not null && enLootSec.Entries.Count > 0
            && enLootSec.Entries.All(e => !(e.Label + e.Entity).Any(ch => ch is >= '\u0400' and <= '\u04FF'))
            && ruLootSec.Entries.Any(e => (e.Entity + " " + e.Label).Contains("Полные стаки", StringComparison.OrdinalIgnoreCase))
            && enLootSec.Entries.Any(e => (e.Entity + " " + e.Label).Contains("Full Stack Drops", StringComparison.OrdinalIgnoreCase)),
            "PatchNotes emit localized RU/EN entries for active FullStackDrops");

        var compatOff = ModCompatibilityRegistry.Evaluate(["fullstackdrops"], StudioSubsystemState.FromSnapshot(neutralSnap));
        var compatOn = ModCompatibilityRegistry.Evaluate(["fullstackdrops"], StudioSubsystemState.FromSnapshot(activeSnap));
        Check(compatOff.Detected.Single().Severity == ModCompatibilityRegistry.Info
            && compatOn.Detected.Single().Severity == ModCompatibilityRegistry.Conflict,
            "ModCompatibilityRegistry switches fullstackdrops from info to conflict");

        // Persistence roundtrip via BalanceStudioState (preserving existing test loot state).
        var savedLoot = state.Current.Loot;
        try
        {
            state.SetFullStackDropsConfig(ovCfg);
            var reloaded = new BalanceStudioState(_ => { });
            Check(reloaded.Current.Loot.FullStackDrops.Enabled && !reloaded.Current.Loot.FullStackDrops.IsEmpty
                && reloaded.Current.Loot.FullStackDrops.Overrides["Scroll of Wisdom"] == "0"
                && reloaded.Current.Loot.FullStackDrops.Gold.FixedCount == 5000,
                "FullStackDrops persists and reloads via balance-studio-loot.json");
            state.SetFullStackDropsConfig(ovCfg with { Enabled = false });
            var reloadedOff = new BalanceStudioState(_ => { });
            Check(!reloadedOff.Current.Loot.FullStackDrops.Enabled && reloadedOff.Current.Loot.FullStackDrops.IsEmpty
                && reloadedOff.Current.Loot.FullStackDrops.Gold.FixedCount == 5000,
                "Disabling FullStackDrops preserves saved rules while remaining inactive after reload");
            state.ResetAllLoot();
            Check(state.Current.Loot.FullStackDrops.IsEmpty && !state.Current.Loot.FullStackDrops.Enabled, "ResetAllLoot restores neutral FullStackDrops");
        }
        finally
        {
            state.SetLootConfig(savedLoot);
        }
    }

    static void LootAntiClutterChecks(string repoRoot, BalanceStudioState state, Action<string> log)
    {
        static ItemCatalog.BaseType Base(string id, string name, string cls, ushort maxStack = 1, QuestItemFlags? quest = null, ItemCatalog.QuestContractData? questContract = null) =>
            new(1, id, name, (uint)Math.Abs(id.GetHashCode()), 1, 1, 0, [], 0, Class: cls, MaxStack: maxStack)
            {
                Quest = quest,
                QuestContract = questContract,
            };
        static Item MakeItem(ItemCatalog.BaseType t, ushort stack = 1, ItemRarity rarity = ItemRarity.Normal,
            byte fractured = 0, bool mirrored = false, bool synthesised = false, byte[]? links = null,
            byte quality = 0, int gemXp = 0, int gemVariant = 0, bool corrupted = false, byte itemLevel = 83) =>
            new(t.Hash, [], 0)
            {
                StackSize = stack,
                Rarity = rarity,
                FracturedCount = fractured,
                Mirrored = mirrored,
                Synthesised = synthesised,
                Links = links,
                Quality = quality,
                GemExperience = gemXp,
                GemVariant = gemVariant,
                Corrupted = corrupted,
                ItemLevel = itemLevel,
            };

        var wisdom = Base("Metadata/Items/Currency/CurrencyIdentification", "Scroll of Wisdom", "StackableCurrency", 40);
        var portal = Base("Metadata/Items/Currency/CurrencyPortal", "Portal Scroll", "StackableCurrency", 40);
        var transmute = Base("Metadata/Items/Currency/CurrencyUpgradeToMagic", "Orb of Transmutation", "StackableCurrency", 40);
        var alt = Base("Metadata/Items/Currency/CurrencyRerollMagic", "Orb of Alteration", "StackableCurrency", 20);
        var chaos = Base("Metadata/Items/Currency/CurrencyRerollRare", "Chaos Orb", "StackableCurrency", 20);
        var exalted = Base("Metadata/Items/Currency/CurrencyAddModToRare", "Exalted Orb", "StackableCurrency", 20);
        var divine = Base("Metadata/Items/Currency/CurrencyModValues", "Divine Orb", "StackableCurrency", 20);
        var annul = Base("Metadata/Items/Currency/CurrencyRemoveMod", "Orb of Annulment", "StackableCurrency", 20);
        var regal = Base("Metadata/Items/Currency/CurrencyUpgradeMagicToRare", "Regal Orb", "StackableCurrency", 20);
        var vaal = Base("Metadata/Items/Currency/CurrencyCorrupt", "Vaal Orb", "StackableCurrency", 20);
        var mirror = Base("Metadata/Items/Currency/CurrencyDuplicate", "Mirror of Kalandra", "StackableCurrency", 10);
        var hLock = Base("Metadata/Items/Currency/CurrencyHinekorasLock", "Hinekora's Lock", "StackableCurrency", 10);
        var fractOrb = Base("Metadata/Items/Currency/CurrencyFractureRare", "Fracturing Orb", "StackableCurrency", 20);
        var sacred = Base("Metadata/Items/Currency/CurrencyRerollDefences", "Sacred Orb", "StackableCurrency", 10);
        var chaosShard = Base("Metadata/Items/Currency/CurrencyRerollRareShard", "Chaos Shard", "StackableCurrency", 20);
        var exaltedShard = Base("Metadata/Items/Currency/CurrencyAddModToRareShard", "Exalted Shard", "StackableCurrency", 20);
        var mirrorShard = Base("Metadata/Items/Currency/CurrencyDuplicateShard", "Mirror Shard", "StackableCurrency", 20);
        var fractShard = Base("Metadata/Items/Currency/CurrencyFractureRareShard", "Fracturing Shard", "StackableCurrency", 20);

        var plateVest = Base("Metadata/Items/Armours/BodyArmours/BodyStr1", "Plate Vest", "Body Armour");
        var gold = Base(ItemDrops.GoldId, "Gold", ItemDrops.GoldClass, 50000);
        var questItem = Base("Metadata/Items/QuestItems/Act1/MedicineChest", "Medicine Chest", "QuestItem", quest: new QuestItemFlags(null, null, null, null, null, null, null, null));
        var labKey = Base("Metadata/Items/Labyrinth/BronzeKey", "Treasure Key", "LabyrinthItem");
        var offering = Base("Metadata/Items/MapFragments/CurrencyOfferingToTheGoddess", "Offering to the Goddess", "MapFragment");
        var questContract = Base("Metadata/Items/Heist/HeistContractQuest1", "Contract: The Rescue", "HeistContract",
            questContract: new ItemCatalog.QuestContractData(68, 1, 1, 1, []));
        var basicGem = Base("Metadata/Items/Gems/SkillGemFireball", "Fireball", "Active Skill Gem");
        var awakenedGem = Base("Metadata/Items/Gems/SupportGemAwakenedAddedChaosDamage", "Awakened Added Chaos Damage Support", "Support Skill Gem");

        // 1. Neutral start, legacy JSON backward compatibility, and zero active edits.
        var emptyAc = new LootAntiClutterConfig();
        var oldJsonLoot = BalanceStudioState.NormalizeLoot(
            JsonSerializer.Deserialize<LootBalanceConfig>("""{"global":{"quantity":1},"categories":{"currency":1}}""",
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }));
        var emptyAcJson = BalanceStudioState.NormalizeLoot(
            JsonSerializer.Deserialize<LootBalanceConfig>("""{"antiClutter":{}}""",
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }));
        Check(emptyAc.IsEmpty && !emptyAc.MergeSmallCurrency && !emptyAc.DeleteFilterHidden
            && emptyAc.MergeFactor == 5 && emptyAc.MergeScrolls && emptyAc.MergeBasicCurrency && emptyAc.MinAreaLevel == 1
            && emptyAc.FilterStrictness == 2 && emptyAc.UseBalanceFilterWeights && emptyAc.DeleteMinAreaLevel == 68
            && new LootBalanceConfig().IsEmpty
            && oldJsonLoot.IsEmpty && oldJsonLoot.AntiClutter.IsEmpty
            && emptyAcJson.IsEmpty && emptyAcJson.AntiClutter.IsEmpty && emptyAcJson.AntiClutter.MergeFactor == 5
            && emptyAcJson.AntiClutter.DeleteMinAreaLevel == 68,
            "LootAntiClutter neutral start and legacy JSON backward compatibility");

        var neutralSnap = new BalanceSnapshot(
            new Dictionary<string, GemOverride>(), new AwakenedDropConfig(),
            new Dictionary<string, UniqueOverride>(), new IdolBalanceConfig(),
            new LootBalanceConfig(), new ExcitingBalanceConfig(), new GambaBalanceConfig(),
            new CosmeticsPetsConfig(), new CraftingPoolsConfig(), new LeagueMechanicsConfig(),
            new DifficultyCampaignConfig(), new ChallengesConfig(), new LadderConfig(),
            new SkipCampaignConfig(), new FastCampaignConfig(), new AfflictionConfig());
        Check(RevisionHistoryService.CountActiveEdits(neutralSnap) == 0
            && !StudioSubsystemState.FromSnapshot(neutralSnap).AntiClutterMerge,
            "Neutral snapshot reports 0 edits and inactive AntiClutterMerge");

        // 2. Boundary normalization.
        var clampedLow = LootAntiClutterConfig.Normalize(new LootAntiClutterConfig
        {
            MergeSmallCurrency = true,
            MergeFactor = -5,
            MinAreaLevel = -10,
            DeleteFilterHidden = true,
            FilterStrictness = -2,
            DeleteMinAreaLevel = -1,
        });
        var clampedHigh = LootAntiClutterConfig.Normalize(new LootAntiClutterConfig
        {
            MergeSmallCurrency = true,
            MergeFactor = 999,
            MinAreaLevel = 250,
            DeleteFilterHidden = true,
            FilterStrictness = 99,
            DeleteMinAreaLevel = 500,
        });
        Check(clampedLow.MergeFactor == 2 && clampedLow.MinAreaLevel == 0
            && clampedLow.FilterStrictness == 0 && clampedLow.DeleteMinAreaLevel == 0
            && clampedHigh.MergeFactor == 20 && clampedHigh.MinAreaLevel == 100
            && clampedHigh.FilterStrictness == 6 && clampedHigh.DeleteMinAreaLevel == 100,
            "LootAntiClutter clamps MergeFactor (2..20), FilterStrictness (0..6), and area levels (0..100)");

        // 3. Currency whitelists: high-value currency excluded, real IDs verified when client.db is loaded.
        var mergeOn = new LootAntiClutterConfig { MergeSmallCurrency = true, MergeFactor = 5, MinAreaLevel = 1 };
        Check(LootAntiClutterEngine.IsEligibleForMerge(wisdom, mergeOn)
            && LootAntiClutterEngine.IsEligibleForMerge(portal, mergeOn)
            && LootAntiClutterEngine.IsEligibleForMerge(transmute, mergeOn)
            && LootAntiClutterEngine.IsEligibleForMerge(alt, mergeOn)
            && !LootAntiClutterEngine.IsEligibleForMerge(wisdom, mergeOn with { MergeScrolls = false })
            && !LootAntiClutterEngine.IsEligibleForMerge(transmute, mergeOn with { MergeBasicCurrency = false })
            && !LootAntiClutterEngine.IsEligibleForMerge(wisdom, emptyAc)
            && !LootAntiClutterEngine.IsEligibleForMerge(gold, mergeOn)
            && !LootAntiClutterEngine.IsEligibleForMerge(questItem, mergeOn),
            "Merge eligibility respects toggles and excludes gold/quest/disabled states");

        ItemCatalog.BaseType[] highValue =
        [
            chaos, exalted, divine, annul, regal, vaal, mirror, hLock, fractOrb, sacred,
            chaosShard, exaltedShard, mirrorShard, fractShard,
        ];
        Check(highValue.All(hv => !LootAntiClutterEngine.IsEligibleForMerge(hv, mergeOn)),
            "High-value currency and shards are never eligible for merging");

        if (GameServer.Core.ClientTables.TableOrNull("BaseItemTypes") is { } baseTable)
        {
            var realIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < baseTable.Count; i++)
                if (baseTable[i].TextOrNull("Id") is string bid) realIds.Add(bid);
            Check(LootAntiClutterEngine.ScrollIds.All(realIds.Contains)
                && LootAntiClutterEngine.BasicCurrencyIds.All(realIds.Contains),
                "All LootAntiClutter currency whitelist IDs exist in client.db BaseItemTypes");
        }

        // 4. Deterministic EV = 1.0 accumulator, MaxStack clamp, remainder preservation, and FullStackDrops coexistence.
        var areaState = new LootAntiClutterEngine.AreaMergeState();
        int emittedPiles = 0;
        long emittedTotal = 0;
        for (int i = 0; i < 1000; i++)
        {
            var (sup, emit) = areaState.Apply(wisdom.Hash, 1, 5, wisdom.MaxStack);
            if (!sup) { emittedPiles++; emittedTotal += emit; }
        }
        Check(emittedPiles == 200 && emittedTotal == 1000 && areaState.PendingOf(wisdom.Hash) == 0,
            $"Deterministic merge preserves exact EV=1.0 on 1000 drops (piles={emittedPiles}, total={emittedTotal})");

        var mixed = new LootAntiClutterEngine.AreaMergeState();
        var r1 = mixed.Apply(alt.Hash, 1, 5, alt.MaxStack);
        var r2 = mixed.Apply(alt.Hash, 3, 5, alt.MaxStack);
        var r3 = mixed.Apply(alt.Hash, 2, 5, alt.MaxStack);
        Check(r1.Suppress && r2.Suppress && !r3.Suppress && r3.EmitStack == 6 && mixed.PendingOf(alt.Hash) == 0,
            "Mixed stack sizes accumulate accurately and emit combined pile");

        var clampState = new LootAntiClutterEngine.AreaMergeState();
        var k1 = clampState.Apply(wisdom.Hash, 19, 20, 40); // pending 19
        var kp1 = clampState.PendingOf(wisdom.Hash);
        var k2 = clampState.Apply(wisdom.Hash, 25, 20, 40); // total 44 -> emit 40, pending 4
        var kp2 = clampState.PendingOf(wisdom.Hash);
        var k3 = clampState.Apply(wisdom.Hash, 16, 20, 40); // total 20 -> emit 20, pending 0
        var kp3 = clampState.PendingOf(wisdom.Hash);
        var overState = new LootAntiClutterEngine.AreaMergeState();
        var o1 = overState.Apply(wisdom.Hash, 100, 5, 40);  // total 100 -> emit 40, pending 60
        var op1 = overState.PendingOf(wisdom.Hash);
        Check(k1.Suppress && kp1 == 19 && !k2.Suppress && k2.EmitStack == 40 && kp2 == 4
            && !k3.Suppress && k3.EmitStack == 20 && kp3 == 0
            && !o1.Suppress && o1.EmitStack == 40 && op1 == 60,
            $"Accumulator clamps emitted stacks to MaxStack without losing remainder (k1={k1}/{kp1}, k2={k2}/{kp2}, k3={k3}/{kp3}, o1={o1}/{op1})");

        var fsCurrOn = new FullStackDropsConfig { Enabled = true, Currency = new() { ChancePct = 100, Mode = FullStackDropsConfig.ModeFull } };
        var fsWisdomZero = new FullStackDropsConfig
        {
            Enabled = true,
            Currency = new() { ChancePct = 100, Mode = FullStackDropsConfig.ModeFull },
            Overrides = new(StringComparer.OrdinalIgnoreCase) { ["Scroll of Wisdom"] = "0" },
        };
        var fsPortalFixed = new FullStackDropsConfig
        {
            Enabled = true,
            Overrides = new(StringComparer.OrdinalIgnoreCase) { ["Portal Scroll"] = "100 fixed 10" },
        };
        Check(!LootAntiClutterEngine.HasActiveFullStackRule(wisdom, new FullStackDropsConfig())
            && !LootAntiClutterEngine.HasActiveFullStackRule(wisdom, fsCurrOn with { Enabled = false })
            && LootAntiClutterEngine.HasActiveFullStackRule(wisdom, fsCurrOn)
            && !LootAntiClutterEngine.HasActiveFullStackRule(wisdom, fsWisdomZero)
            && LootAntiClutterEngine.HasActiveFullStackRule(portal, fsCurrOn)
            && LootAntiClutterEngine.HasActiveFullStackRule(portal, fsPortalFixed)
            && !LootAntiClutterEngine.HasActiveFullStackRule(wisdom, fsPortalFixed),
            "FullStackDrops rules take priority over anti-clutter merging unless disabled or explicitly excluded with 0");

        // 5. Filter-hidden drop deletion, strictness levels, S2-2 balance weights, and hard safety guards.
        var validSet = new HashSet<string>(StringComparer.Ordinal)
        {
            "Plate Vest", "Chaos Orb", "Divine Orb", "Orb of Alteration", "Scroll of Wisdom",
            "Treasure Key", "Offering to the Goddess", "Contract: The Rescue", "Fireball",
            "Awakened Added Chaos Damage Support", "Gold", "Medicine Chest",
        };
        var baseLootRows = new List<FilterRow>
        {
            LootFilterCatalog.Weighted(chaos.Id, chaos.Name, chaos.Name, "currency", 42.0, new LootBalanceConfig()),
            LootFilterCatalog.Weighted(divine.Id, divine.Name, divine.Name, "currency", 0.85, new LootBalanceConfig()),
            LootFilterCatalog.Weighted(alt.Id, alt.Name, alt.Name, "currency", 320.0, new LootBalanceConfig()),
            LootFilterCatalog.Weighted(wisdom.Id, wisdom.Name, wisdom.Name, "currency", 950.0, new LootBalanceConfig()),
        };

        var delS4 = new LootAntiClutterConfig { DeleteFilterHidden = true, FilterStrictness = 4, DeleteMinAreaLevel = 68 };
        var engineS4 = LootAntiClutterEngine.BuildFilterEngine(delS4, baseLootRows, validBaseTypes: validSet);
        var whiteTrash = MakeItem(plateVest, rarity: ItemRarity.Normal);
        var chaosDrop = MakeItem(chaos, stack: 1);
        var divineDrop = MakeItem(divine, stack: 1);
        var wisdomDrop = MakeItem(wisdom, stack: 1);
        Check(LootAntiClutterEngine.ShouldDeleteByFilter(engineS4, whiteTrash, plateVest, 75, false, delS4)
            && LootAntiClutterEngine.ShouldDeleteByFilter(engineS4, wisdomDrop, wisdom, 75, false, delS4)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS4, chaosDrop, chaos, 75, false, delS4)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS4, divineDrop, divine, 75, false, delS4)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS4, whiteTrash, plateVest, 67, false, delS4)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS4, whiteTrash, plateVest, 75, false, emptyAc),
            "DeleteFilterHidden removes Hide items at S4+, keeps Show items, and honors DeleteMinAreaLevel=68");

        var delS6 = new LootAntiClutterConfig { DeleteFilterHidden = true, FilterStrictness = 6, DeleteMinAreaLevel = 68 };
        var engineS6 = LootAntiClutterEngine.BuildFilterEngine(delS6, baseLootRows, validBaseTypes: validSet);
        Check(LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, whiteTrash, plateVest, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, whiteTrash, plateVest, 83, playerDropped: true, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(questItem), questItem, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(gold, stack: 100), gold, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(labKey), labKey, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(offering), offering, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(questContract), questContract, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(plateVest, links: [6]), plateVest, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(plateVest, rarity: ItemRarity.Unique), plateVest, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(plateVest, fractured: 1), plateVest, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(plateVest, mirrored: true), plateVest, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(plateVest, synthesised: true), plateVest, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(basicGem, quality: 10), basicGem, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(basicGem, gemXp: 10000), basicGem, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(basicGem, corrupted: true), basicGem, 83, false, delS6)
            && !LootAntiClutterEngine.ShouldDeleteByFilter(engineS6, MakeItem(awakenedGem), awakenedGem, 83, false, delS6),
            "Hard safety guards prevent deleting player-dropped, quest, gold, keys, contracts, 6L, unique, fractured, mirrored, synthesised, or quality/leveled/special gems even at S6");

        // Custom Show rule overrides S6 hiding.
        var customShowCfg = new LootFilterConfig
        {
            Rules = [new FilterRule("KeepPlate", true, true, 0, [new FilterCondition("BaseType", "==", "Plate Vest")])],
        };
        var engineCustomShow = LootAntiClutterEngine.BuildFilterEngine(delS6, baseLootRows, customShowCfg, validSet);
        Check(!LootAntiClutterEngine.ShouldDeleteByFilter(engineCustomShow, whiteTrash, plateVest, 83, false, delS6),
            "Custom Show rule prevents deletion even at S6");

        // UseBalanceFilterWeights protects tier-promoted items (lower drop weight -> rarer/higher-priority tier) from deletion.
        var promotedLoot = new LootBalanceConfig
        {
            ItemWeights = new(StringComparer.Ordinal) { [alt.Id] = 0.0001 },
        };
        var promotedRows = new List<FilterRow>
        {
            LootFilterCatalog.Weighted(alt.Id, alt.Name, alt.Name, "currency", 320.0, promotedLoot),
        };
        var delS3Bal = new LootAntiClutterConfig { DeleteFilterHidden = true, FilterStrictness = 3, UseBalanceFilterWeights = true, DeleteMinAreaLevel = 68 };
        var delS3Stock = delS3Bal with { UseBalanceFilterWeights = false };
        var engineBal = LootAntiClutterEngine.BuildFilterEngine(delS3Bal, promotedRows, validBaseTypes: validSet);
        var engineStock = LootAntiClutterEngine.BuildFilterEngine(delS3Stock, promotedRows, validBaseTypes: validSet);
        var altDrop = MakeItem(alt, stack: 1);
        Check(!LootAntiClutterEngine.ShouldDeleteByFilter(engineBal, altDrop, alt, 83, false, delS3Bal)
            && LootAntiClutterEngine.ShouldDeleteByFilter(engineStock, altDrop, alt, 83, false, delS3Stock),
            "UseBalanceFilterWeights keeps tier-promoted Orb of Alteration visible while stock weights delete it at S3");

        // 6. Hook subscription & idempotent Dispose() (no Program.Items dependency).
        const string testOwner = "bs-test-anticlutter";
        int prepBefore = GameEvents.GroundItemPreparing.All.Count();
        int claimBefore = GameEvents.GroundItemClaiming.All.Count();
        var acEngine = new LootAntiClutterEngine(state, null!, null!, null!, null!, log);
        acEngine.Register(testOwner);
        Check(GameEvents.GroundItemPreparing.All.Count() == prepBefore + 1
            && GameEvents.GroundItemClaiming.All.Count() == claimBefore + 1,
            "LootAntiClutterEngine registers GroundItemPreparing and GroundItemClaiming hooks");
        acEngine.Dispose();
        acEngine.Dispose(); // idempotent
        Check(GameEvents.GroundItemPreparing.All.Count() == prepBefore
            && GameEvents.GroundItemClaiming.All.Count() == claimBefore,
            "LootAntiClutterEngine.Dispose cleanly and idempotently unsubscribes all hooks");

        // 7. CountActiveEdits, PatchNotes (RU/EN), ModCompatibilityRegistry, and disk round-trip.
        var activeAc = new LootAntiClutterConfig
        {
            MergeSmallCurrency = true,
            MergeFactor = 6,
            MinAreaLevel = 68,
            DeleteFilterHidden = true,
            FilterStrictness = 4,
            UseBalanceFilterWeights = true,
            DeleteMinAreaLevel = 68,
        };
        var activeSnap = neutralSnap with { Loot = new LootBalanceConfig { AntiClutter = activeAc } };
        Check(RevisionHistoryService.CountActiveEdits(activeSnap) == 2,
            $"CountActiveEdits tracks active AntiClutter toggles (got {RevisionHistoryService.CountActiveEdits(activeSnap)})");
        Check(StudioSubsystemState.FromSnapshot(activeSnap).AntiClutterMerge,
            "StudioSubsystemState.AntiClutterMerge is true when MergeSmallCurrency is enabled");

        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var neutralNotesRu = new PatchNotes(true, "Test", 1, webRoot);
        var neutralNotesEn = new PatchNotes(false, "Test", 1, webRoot);
        neutralNotesRu.Build(neutralSnap, new AccessConfig());
        neutralNotesEn.Build(neutralSnap, new AccessConfig());
        Check(neutralNotesRu.Sections.Count == 0 && neutralNotesEn.Sections.Count == 0,
            "PatchNotes stay empty when LootAntiClutter is disabled");

        var activeNotesRu = new PatchNotes(true, "Test", 2, webRoot);
        var activeNotesEn = new PatchNotes(false, "Test", 2, webRoot);
        activeNotesRu.Build(activeSnap, new AccessConfig());
        activeNotesEn.Build(activeSnap, new AccessConfig());
        var ruLootSec = activeNotesRu.Sections.FirstOrDefault(s => s.Id == "loot");
        var enLootSec = activeNotesEn.Sections.FirstOrDefault(s => s.Id == "loot");
        Check(ruLootSec is not null && ruLootSec.Entries.Count == 2
            && enLootSec is not null && enLootSec.Entries.Count == 2
            && enLootSec.Entries.All(e => !(e.Label + e.Entity + e.After).Any(ch => ch is >= '\u0400' and <= '\u04FF'))
            && ruLootSec.Entries.Any(e => e.Entity.Contains("Очистка и слияние лута", StringComparison.OrdinalIgnoreCase))
            && enLootSec.Entries.Any(e => e.Entity.Contains("Loot Cleanup & Merging", StringComparison.OrdinalIgnoreCase)),
            "PatchNotes emit localized RU/EN Loot Cleanup & Merging entries with zero Cyrillic in EN");

        var compatOff = ModCompatibilityRegistry.Evaluate(["fullstackdrops"], StudioSubsystemState.FromSnapshot(neutralSnap));
        var compatDelOnly = ModCompatibilityRegistry.Evaluate(["fullstackdrops"], StudioSubsystemState.FromSnapshot(
            neutralSnap with { Loot = new LootBalanceConfig { AntiClutter = new LootAntiClutterConfig { DeleteFilterHidden = true } } }));
        var compatMerge = ModCompatibilityRegistry.Evaluate(["fullstackdrops"], StudioSubsystemState.FromSnapshot(activeSnap));
        Check(compatOff.Detected.Single().Severity == ModCompatibilityRegistry.Info
            && compatDelOnly.Detected.Single().Severity == ModCompatibilityRegistry.Info
            && compatMerge.Detected.Single().Severity == ModCompatibilityRegistry.Conflict,
            "ModCompatibilityRegistry escalates fullstackdrops only when AntiClutter merging is enabled");

        var savedLoot = state.Current.Loot;
        try
        {
            state.SetLootAntiClutterConfig(activeAc);
            var reloaded = new BalanceStudioState(_ => { });
            Check(reloaded.Current.Loot.AntiClutter == activeAc,
                "LootAntiClutter persists and reloads cleanly via balance-studio-loot.json");
            state.ResetAllLoot();
            Check(state.Current.Loot.AntiClutter.IsEmpty, "ResetAllLoot restores neutral LootAntiClutter");
        }
        finally
        {
            state.SetLootConfig(savedLoot);
        }
    }

    static void Loot(BalanceStudioState state)
    {
        var saved = new LootBalanceConfig();
        var draft = BalanceStudioState.NormalizeLoot(saved with
        {
            TierBoosts = new() { RareUniques = new(0.02, 3) },
            UniqueWeights = new() { ["A"] = new() { GlobalFactor = 5, MonsterKillFactor = 0, MonsterRarity = "boss" } }
        });
        Check(LootPreviewCatalog.SameWeights(saved, new()) && !LootPreviewCatalog.SameWeights(saved, draft)
            && !LootPreviewCatalog.SameWeights(saved, draft with { TierBoosts = saved.TierBoosts })
            && !LootPreviewCatalog.SameWeights(saved, draft with { UniqueWeights = new() }), "Draft catalog separation");
        Check(saved.UniqueWeights.Count == 0 && UniqueBalanceHooks.GlobalWeight("A", 0.01, saved) is null
            && Math.Abs(UniqueBalanceHooks.GlobalWeight("A", 0.01, draft)!.Value - 0.15) < 1e-9
            && UniqueBalanceHooks.GlobalWeight("A", 0, draft) is null, "Global and tier unique factors");
        Check(new LootSimulationRequest { UniqueDrafts = draft.UniqueWeights }.Valid
            && !LootSimulationRequest.ValidUnique(new() { ContainerFactor = -1 })
            && !LootSimulationRequest.ValidUnique(new() { StrongboxFactor = 1000001 })
            && !LootSimulationRequest.ValidUnique(new() { MonsterRarity = "bad" })
            && !LootSimulationRequest.ValidUnique(null), "Source-specific weight input");
        var pool = LootCatalogBridge.CurrencyPool(new System.Collections.Hashtable
        {
            ["mirror"] = new { Weight = 0.001, Enabled = true, DropLevel = 35 },
            ["disabled"] = new { Weight = 1d, Enabled = false, DropLevel = 1 },
            ["invalid"] = new { Weight = 1d, Enabled = true, DropLevel = 1 },
        }, key => key != "invalid");
        Check(pool.Count == 1 && pool["mirror"] == (0.001, 35), "Published weights replace all fallback rows");
        Check(LootCatalogBridge.CurrencyPool(null, _ => true).Count == ItemDrops.Currency.Length, "Empty table uses the game fallback");
        Check(new LootSimulationRequest().Valid && !new LootSimulationRequest { Rolls = 1001 }.Valid
            && !new LootSimulationRequest { MapTier = 18 }.Valid && !new LootSimulationRequest { Source = "unknown" }.Valid,
            "Loot request validation");
        var source = LootSimulation.Profile("essence", 4);
        var sc = new ExcitingScalingConfig { MonsterMultipliers = new() { ["rare"] = 2, ["essence"] = 3 }, RareAffixBonusPct = 25 };
        Check(source.Exciting(sc) == 12, "Stacked smart chances");
        sc.MonsterMultipliers["essence"] = 0;
        Check(source.Exciting(sc) == 0, "Zero smart multiplier");
        using var hooks = new LootBalanceHooks(state, null!, null!, _ => { });
        var cfg = new LootBalanceConfig
        {
            Global = new() { Quantity = 2 },
            MonsterProfiles = new() { ["rare"] = new() { Quantity = 3 }, ["essence"] = new() { Rarity = 2 } },
            RareAffixScaling = new() { Enabled = true, MinAffixes = 2, IiqPerAffix = .25, DangerousMods = new() { ["haste"] = 2 } },
            ItemWeights = new() { ["test"] = 0 },
        };
        var weights = new DropWeights();
        var rates = hooks.Apply(cfg, source, weights, LootBalanceHooks.MatchDanger(cfg.RareAffixScaling, "MonsterHaste", ""));
        Check(rates.Quantity == 18 && rates.Rarity == 4 && weights.Item("test") == 1, "Off keeps the stock item slot until delivery");
        var w = new UniqueSourceWeights { StrongboxFactor = 0, MonsterKillFactor = 0, MonsterRarity = "boss" };
        Check(LootBalanceHooks.Blocked(w, DropContext.Strongbox()) && !LootBalanceHooks.Blocked(w, DropContext.Container())
            && !LootBalanceHooks.Blocked(w, DropContext.MonsterKill(MonsterRarity.Unique))
            && LootBalanceHooks.Blocked(w, DropContext.MonsterKill(MonsterRarity.Unique, true)), "Source-specific zero");
        state.SetLootItemWeight("test", 0);
        state.SetLootConfig(new() { Global = new() { Quantity = 0 } }, keepIndividualWeights: true);
        Check(state.Current.Loot.ItemWeights["test"] == 0, "Preserve per-item edits");
    }

    // Optional loopback smoke test for machines that permit HttpListener in the isolated verification process.
    static async Task CheckAfflictionHttp(BalanceStudioState state)
    {
        using var listener = new System.Net.HttpListener();
        string url = $"http://localhost:{Random.Shared.Next(30000, 48000)}/api/affliction/";
        listener.Prefixes.Add(url);
        listener.Start();
        using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { UseProxy = false })
            { Timeout = TimeSpan.FromSeconds(5) };
        async Task<JsonElement> Request(string path, string? body, int expected, bool external = false)
        {
            var request = body is null ? http.GetAsync(url + path) :
                http.PostAsync(url + path, new System.Net.Http.StringContent(body, System.Text.Encoding.UTF8, "application/json"));
            var ctx = await listener.GetContextAsync().WaitAsync(http.Timeout);
            Check(await WebEditorServer.TryHandleAfflictionApiAsync(ctx, ctx.Request.HttpMethod,
                ctx.Request.Url!.AbsolutePath, state, external), "Affliction API route");
            using var response = await request;
            Check((int)response.StatusCode == expected, "Affliction HTTP " + path);
            return JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
        }
        var saved = await Request("save", """{"enabled":true,"enableTWWT":false,"twwtDropChance":0,"huntress":false,"wildwoodCommand":true,"forestTrials":false,"forestOverride":false,"forestCampaign":true,"forestMinLevel":75,"forestChancePct":0,"forestCharmChancePct":100,"globalCharms":false,"enablePrimalist":true,"enableWarden":true,"enableWarlock":true,"allowFreeClassSwitch":true,"fixOathOfTheMajiBootsSpeed":true,"roomWeightPrimalist":120,"roomWeightWarden":150,"roomWeightWarlock":80}""", 200, true);
        Check(saved.GetProperty("ok").GetBoolean() && saved.GetProperty("originalActive").GetBoolean()
            && saved.GetProperty("classes").GetArrayLength() == 3
            && saved.GetProperty("grantedSkills").GetArrayLength() == 6
            && saved.GetProperty("unusedNodes").GetArrayLength() == 2, "HTTP conflict and Wildwood metadata");
        Check(new BalanceStudioState(Console.WriteLine).Current.Affliction is
            { Huntress: false, WildwoodCommand: true, ForestTrials: false, ForestOverride: false,
              ForestCampaign: true, ForestMinLevel: 75, ForestChancePct: 0, ForestCharmChancePct: 100, GlobalCharms: false,
              EnablePrimalist: true, EnableWarden: true, EnableWarlock: true, AllowFreeClassSwitch: true,
              FixOathOfTheMajiBootsSpeed: true, RoomWeightPrimalist: 120, RoomWeightWarden: 150, RoomWeightWarlock: 80 }, "Forest HTTP round trip");
        foreach (string invalid in new[] { """{"forestMinLevel":0}""", """{"forestChancePct":101}""", """{"forestCharmChancePct":-1}""", """{"roomWeightWarden":-1}""", """{"roomWeightWarlock":1001}""" })
            await Request("save", invalid, 400);
        await Request("save", """{"charmDropRate":2}""", 400);
        await Request("save", "{", 400);
        var config = (await Request("config", null, 200)).GetProperty("config");
        Check(config.GetProperty("enabled").GetBoolean() && !config.GetProperty("enableTWWT").GetBoolean()
            && config.GetProperty("twwtDropChance").GetDouble() == 0, "HTTP invalid save preserves config");
        await Request("reset", "{}", 200);
        Check(state.Current.Affliction == new AfflictionConfig()
            && new BalanceStudioState(Console.WriteLine).Current.Affliction == new AfflictionConfig(), "HTTP reset on disk");
    }

    static async Task CheckAwakened(BalanceStudioState state)
    {
        const string legacy = "data/mods/balance-studio.json";
        const string choices = """{"awakenedDropsEnabled":false,"unknown":1}""";
        File.WriteAllText(legacy, """{"awakenedDropsEnabled":true}""");
        Check(new BalanceStudioState(_ => {}).Current.AwakenedDropsEnabled, "Explicit legacy opt-in");
        File.WriteAllText(legacy, choices);
        File.WriteAllText(BalanceStudioState.AwakenedFilePath, """{"normalMavenChancePct":0}""");
        var migrated = new BalanceStudioState(_ => {}).Current.Awakened;
        Check(!migrated.DropsEnabled && migrated.NormalMavenChancePct == 0, "Legacy false with pre-switch config");
        state.SetAwakenedConfig(migrated with { DropsEnabled = true });
        Check(new BalanceStudioState(_ => {}).Current.AwakenedDropsEnabled && File.ReadAllText(legacy) == choices,
            "Web choice supersedes legacy without touching Waypoint");
        var gem = new GemDescriptor("a", 0, "A", "", 0, "", "", true, true, false, false, false, 5, 1, [], default!, default!, default!);
        GemDescriptor[] pool = [gem, gem with { Name = "B" }];
        string?[] Roll(AwakenedDropConfig cfg)
        {
            var rng = new Random(71);
            return Enumerable.Range(0, 64).Select(_ => AwakenedDropHooks.Pick(pool, cfg, false, 100, rng)?.Name).ToArray();
        }
        var active = new AwakenedDropConfig { DropsEnabled = true };
        var enabled = Roll(active);
        Check(enabled.Distinct().Count() == 2 && enabled.SequenceEqual(Roll(active)), "Seeded Awakened pool");
        Check(Roll(new() { DropsEnabled = false }).All(x => x == null) &&
            Roll(active with { Gems = new() { ["B"] = new(true, 0) } }).All(x => x == "A"), "Disabled and zero weights");
        Parallel.For(0, 10, i => {
            if (state.SetAwakenedConfig(new() { NormalMavenChancePct = i }).NormalMavenChancePct != i)
                throw new InvalidOperationException("Concurrent save returned a different revision");
        });
        state.SetAwakenedConfig(new() { DropsEnabled = false, Gems = new() { ["Example"] = new(false, 0) } });
        if (Environment.GetEnvironmentVariable("BS_CHECK_HTTP") != "1") return;
        using var listener = new System.Net.HttpListener();
        var url = $"http://localhost:{Random.Shared.Next(30000, 48000)}/api/awakened/";
        listener.Prefixes.Add(url);
        listener.Start();
        using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { UseProxy = false })
            { Timeout = TimeSpan.FromSeconds(5) };
        foreach (var body in new[] { """{"dropsEnabled":true}""", """{"dropsEnabled":false,"gems":{"Example":{"enabled":false,"weight":0}}}""", "{", "null" })
        {
            var task = http.PostAsync(url + "save", new System.Net.Http.StringContent(body));
            var ctx = await listener.GetContextAsync().WaitAsync(http.Timeout);
            await WebEditorServer.SaveAwakenedAsync(ctx, state);
            using var response = await task;
            bool valid = body.EndsWith('}');
            Check((int)response.StatusCode == (valid ? 200 : 400), "Awakened save HTTP");
            if (valid) Check(JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync())
                .GetProperty("config").GetProperty("dropsEnabled").GetBoolean() == body.Contains("true"), "Awakened response");
        }
        Check(!state.Current.AwakenedDropsEnabled, "Invalid save preserves disabled state");
    }

    static void ForestTrials()
    {
        var id = Guid.NewGuid();
        var log = new ForestJournal();
        Check(!log.Update(id, false, true, 83, 999).Changed && !log.Update(id, true, false).Changed,
            "No credit for an offer or when trials are off");
        Check(log.Update(id, true, true).Progress.Stage == 1 && !log.Update(id, true, true).Changed, "Choose once");
        Check(!log.Update(id, true, true, 68, 40).Reward, "Partial wisps");
        log = new ForestJournal();
        Check(log.Read(id) == new ForestProgress(1, 40) && log.Read(Guid.NewGuid()).Stage == 0, "Per-character restart");
        Check(!log.Update(id, true, false, 83, 500).Changed && log.Read(id).Wisps == 40, "Instant mode preserves trials");
        Check(log.Update(id, true, true, 68, 60).Reward && log.Read(id).Stage == 2, "First charm");
        Check(!log.Update(id, true, true, 77, 500).Changed && !log.Update(id, true, true, king: true).Changed, "No stage skip");
        Check(log.Update(id, true, true, 78, 999).Reward && log.Read(id) == new ForestProgress(3), "Second charm only");
        Check(!log.Update(id, true, true, 82, 100).Changed && log.Read(id).Advance(true, true, 83, 0, true).Stage == 4,
            "King grants final trial only");
        Check(log.Update(id, true, true, 83, 100).Reward && new ForestJournal().Read(id).Stage == 4
            && !log.Update(id, true, true, king: true).Changed && !log.Update(id, true, true, 83, 100).Reward,
            "T16 fallback and no duplicate rewards");
        Check(DescendancyCatalog.BonusPoints(3) == 8, "Never lower the shared Wildwood budget");
    }

    static async Task NativeForest(BalanceStudioState state)
    {
        // BuilderChecks left isolated core tables and a disposable character in this TEMP directory.
        Saves.Open(Path.GetFullPath("data/qol-ladder-checks.db"));
        const string owner = "studio-checks.mentor";
        Game.LoadSettingsData();
        Game.LoadCampaignCombatAreas();
        Game.Descendancies = new();
        StationaryCollision.LoadStationaryCollisionData();
        Program.SetGameLogic(new GameServer.Modules.Game.GameLogic());
        var npc = Game.Npcs.Find(AfflictionEngine.HuntressId);
        Check(npc is { Row: 622, Supported: true }, "Primal Huntress supported by NpcCatalog");
        var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
            new HashSet<string> { owner });
        var api = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(AfflictionEngine.ForestEvents)).First(t => t != null)!;
        dynamic Context(string name, params object?[] args) => Activator.CreateInstance(api.GetNestedType(name)!, args)!;
        Delegate Subscriber(string name)
        {
            dynamic hook = api.GetField(name)!.GetValue(null)!;
            return ((IEnumerable<Delegate>)hook.For(league)).Single();
        }
        state.UpdateAffliction(new(true, EnableTWWT: false, ExcludeInertModifiers: false, ForestCharmChancePct: 0));
        using var engine = new AfflictionEngine(state, owner);
        engine.Apply(false);
        var roll = Context("RollContext", null, 68, true, 8, false);
        Subscriber("RollOverride").DynamicInvoke((object)roll);
        Check(roll.Eligible && roll.OverrideChancePct == 25 && roll.ForceSpawn == null, "Early map eligibility");
        var blocked = Context("RollContext", null, 75, true, 8, false);
        blocked.ForceSpawn = false;
        Subscriber("RollOverride").DynamicInvoke((object)blocked);
        Check(!blocked.Eligible && blocked.OverrideChancePct == null, "Other forced rolls retain priority");
        var coast = new AreaStatsRequest("FreshAlt", "Standard", AreaTransitionCatalog.HashOf("1_1_2")!.Value, null);
        var campaign = Context("RollContext", coast, 2, false, 8, false);
        Subscriber("RollOverride").DynamicInvoke((object)campaign);
        Check(!campaign.Eligible, "Campaign requires an explicit opt-in");
        var maps = state.Current.Affliction;
        state.UpdateAffliction(maps with { ForestCampaign = true, ForestMinLevel = 2 });
        engine.Apply(false);
        Subscriber("RollOverride").DynamicInvoke((object)campaign);
        Check(campaign.Eligible && campaign.OverrideChancePct == 25, "Coast can roll a campaign forest");
        state.UpdateAffliction(maps);
        engine.Apply(false);
        byte[] rooms = [4, 6, 9, 10];
        var plan = Context("RoomSelectionContext", null, 68, new Random(1), rooms, false);
        Subscriber("RoomSelection").DynamicInvoke((object)plan);
        Subscriber("RoomSelection").DynamicInvoke((object)plan);
        Check(rooms.Count(r => r == 0) == 1, "Only one blue mentor clearing");
        const string beach = "MapWorldsBeach";
        uint seed = ServerLevels.PlayableSeed(beach, 4747, 68, null, 0, [(17645, [.. rooms, 0])]);
        var level = ServerLevels.For(beach, seed, 68)!;
        var records = (IEnumerable<dynamic>)((dynamic)level).Records;
        var woods = records.Single(r => r.FeatureRow == "AzmeriWoods");
        var room = ((IEnumerable<dynamic>)woods.Rooms).Single(r =>
            ((string?)r.Room.Path)?.EndsWith("clearing_npc_primalist_01.arm", StringComparison.OrdinalIgnoreCase) == true);
        (int X, int Y) center = (room.X * 23 + room.Width * 23 / 2, room.Y * 23 + room.Height * 23 / 2);
        bool Walkable(int x, int y) => x >= 0 && y >= 0 && x < level.Width && y < level.Height && level.Walk[y * level.Width + x] > 0;
        var layout = new AreaLayout(AreaTransitionCatalog.HashOf(beach)!.Value, beach, level.Width, level.Height, 100, 100, Walkable, []) { Level = level };
        var player = new Player(layout, 1, seed) { Instance = new(), PlayerLife = 100, LeagueModule = league };
        Program.DriveByServer(player, "forest-check");
        player.Character.Name = "FreshAlt";
        var clearing = Context("ClearingContext", player, (byte)0, (string)room.Room.Path, 3, center, 68, new Random(2));
        await (Task)Subscriber("ClearingPopulated").DynamicInvoke((object)clearing)!;
        await (Task)Subscriber("ClearingPopulated").DynamicInvoke((object)clearing)!;
        var spawned = player.Npcs.Single();
        Check(!await GameEvents.AnyNpcTalk(player, spawned.Key + 1, spawned.Value), "Unrelated NPC is untouched");
        Check(Walkable(spawned.Value.X, spawned.Value.Y), "Walkable NPC on a generated Beach map");
        Check(clearing.Handled && spawned.Value.Npc.Id == AfflictionEngine.HuntressId, "Real Huntress at clearing");
        Check(await GameEvents.AnyNpcTalk(player, spawned.Key, spawned.Value)
            && player.Character.OfferedDescendancyRow == 3 && Game.CanSelectDescendancy(player, 3, out _)
            && !Game.CanSelectDescendancy(player, 2, out _), "Click opens native Primalist selector without command");
        var id = Guid.NewGuid();
        player.Character.Id = id;
        Game.SelectDescendancy(player, 3);
        player.ArriveAt = (spawned.Value.X, spawned.Value.Y);
        GameEvents.RunAreaHeader(player);
        Check(player.ArriveAt == null, "Reload cannot strand a character in the sealed Wildwood");
        player.ArriveAt = (1, 1);
        GameEvents.RunAreaHeader(player);
        Check(player.ArriveAt == (1, 1), "Normal portal arrival unchanged");
        var saved = CharacterSaves.Load("FreshAlt");
        Check(saved?.Descendancy == 3 && AfflictionEngine.PrimalistFlags.All(flag => saved.QuestFlags!.Contains(flag)),
            "Native selection persists the row and all unlock flags");
        Check(GameEvents.PlayerEntered.For(player).Count() == 2, "One forest and one entrance handler after reconfiguration");
        await GameEvents.RunPlayerEntered(player);
        var exit = (Func<Player, int, int, int, Task>)Subscriber("WispsDispersed");
        await exit(player, 30, 50, 20);
        await exit(player, 30, 50, 20);
        var ground = player.Instance.Ground.All().Single();
        Check(new ForestJournal().Read(id).Stage == 2 && Game.IsCharm(ground.Item.Item)
            && ground.Item.Item.Rarity == ItemRarity.Magic && !player.Instance.Ground.Origin(ground.Id).Shared,
            "One personal magic charm per completed trial, including a duplicate exit callback");

        var highMap = new Player(layout with { Id = "MapWorldsVaalTemple" }, 2, 2)
            { Instance = new(), PlayerLife = 100, LeagueModule = league };
        Program.DriveByServer(highMap, "forest-endgame");
        highMap.Character.Id = id;
        highMap.Character.DescendancyRow = 3;
        await exit(highMap, 100, 100, 100);
        Check(new ForestJournal().Read(id).Stage == 3 && highMap.Instance.Ground.All().Count == 1, "Endgame trial");
        var kill = new MonsterKill(highMap, new MonsterInfo(KingInMists.Boss3, "King", 83, MonsterRarity.Unique, 10, 10));
        state.UpdateAffliction(maps with { ForestTrials = false, WildwoodCommand = true });
        engine.Apply(false);
        Check(!GameEvents.MonsterKilled.For(highMap).Any() && new ForestJournal().Read(id).Stage == 3
            && DescendancyCatalog.BonusPoints(3) == 8, "Instant mode suspends King progress and keeps points");
        state.UpdateAffliction(maps);
        engine.Apply(false);
        await GameEvents.RunMonsterKilled(kill);
        await GameEvents.RunMonsterKilled(kill);
        Check(new ForestJournal().Read(id).Stage == 4 && highMap.Instance.Ground.All().Count == 2,
            "Only one final charm on King phase three");
        Check(new BalanceStudioState(Console.WriteLine).Current.Affliction == maps, "Restore forest settings");
        Check(AfflictionEngine.Chances(maps with { GlobalCharms = false }, MonsterRarity.Rare, false, 83).Charm == 0,
            "Forest rewards and global charm pool can be enabled separately");
    }

    static async Task WildwoodBurrowIntegration(BalanceStudioState state)
    {
        Game.Monsters ??= new();
        Game.LoadWornGrantedSkillsData();
        var wildwoodAsm = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "wildwood");
        var tablesType = wildwoodAsm.GetType("GameServer.Modules.Wildwood.WildwoodTables")!;
        tablesType.GetMethod("LoadGameData")!.Invoke(null, null);

        var settingsType = wildwoodAsm.GetType("GameServer.Modules.Wildwood.WildwoodSettings")!;
        var defaultSettings = settingsType.GetField("Default")!.GetValue(null)!;
        var funcSettingsType = typeof(Func<>).MakeGenericType(settingsType);
        var settingsGetter = System.Linq.Expressions.Expression.Lambda(
            funcSettingsType,
            System.Linq.Expressions.Expression.Constant(defaultSettings, settingsType)).Compile();

        var phenomenaType = wildwoodAsm.GetType("GameServer.Modules.Wildwood.WildwoodPhenomena")!;
        var encounterType = wildwoodAsm.GetType("GameServer.Modules.Wildwood.WildwoodEncounter")!;
        var phenomena = Activator.CreateInstance(phenomenaType)!;
        var encounter = Activator.CreateInstance(encounterType, phenomena, settingsGetter)!;

        const string wildwoodOwner = "studio-checks.burrow-wildwood";
        const string afflictionOwner = "studio-checks.burrow-affliction";

        var populatedM = encounterType.GetMethod("Populated")!;
        var enteredM = encounterType.GetMethod("Entered")!;
        var advanceM = encounterType.GetMethod("Advance")!;
        var onUseM = encounterType.GetMethod("OnUse")!;
        var leavingM = encounterType.GetMethod("Leaving")!;
        var isInsideM = encounterType.GetMethod("IsInsideWildwood")!;
        var readWispsM = encounterType.GetMethod("ReadWisps")!;
        var liveOfM = encounterType.GetMethod("LiveOf", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var clearM = encounterType.GetMethod("Clear")!;

        var wildwoodHandles = new List<IDisposable>
        {
            GameEvents.AreaPopulated.Add(wildwoodOwner, a => (Task)populatedM.Invoke(encounter, [a])!),
            GameEvents.PlayerEntered.Add(wildwoodOwner, p => (Task)enteredM.Invoke(encounter, [p])!),
            GameEvents.AreaTick.Add(wildwoodOwner, GameEvents.Always((p, s) => (Task)advanceM.Invoke(encounter, [p, s])!)),
            GameEvents.ObjectUse.Add(wildwoodOwner, (p, u, r) => (Task<bool>)onUseM.Invoke(encounter, [p, u, r])!),
            GameEvents.PlayerLeaving.Add(wildwoodOwner, (p, _) => (Task)leavingM.Invoke(encounter, [p])!),
        };

        var prevAffliction = state.Current.Affliction;
        state.UpdateAffliction(new(true, EnableTWWT: false, ExcludeInertModifiers: false, Huntress: true, ForestOverride: true));
        using var affliction = new AfflictionEngine(state, afflictionOwner);

        try
        {
            affliction.Apply(false);
            var entranceFix = affliction.EntranceFix ?? throw new InvalidOperationException("Missing Wildwood entrance hooks");

            var league = new LeagueRuntime(
                new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
                new HashSet<string> { wildwoodOwner, afflictionOwner });

            var api = wildwoodAsm.GetType(AfflictionEngine.ForestEvents)!;
            dynamic roomHook = api.GetField("RoomSelection")!.GetValue(null)!;
            var roomSub = ((IEnumerable<Delegate>)roomHook.For(league)).Single();
            byte[] rooms = [4, 6, 9, 10];
            var plan = Activator.CreateInstance(api.GetNestedType("RoomSelectionContext")!, null, 83, new Random(1), rooms, false)!;
            roomSub.DynamicInvoke(plan);
            Check(rooms.Contains((byte)0), "RoomSelection injects Primalist clearing");

            const string siege = "MapWorldsSiege";
            uint seed = ServerLevels.PlayableSeed(siege, 1461692047, 83, null, 0, [(17645, [.. rooms, 0])]);
            var level = ServerLevels.For(siege, seed, 83)!;
            bool Walkable(int x, int y) => x >= 0 && y >= 0 && x < level.Width && y < level.Height && level.Walk[y * level.Width + x] > 0;

            (int X, int Y) spawn = level.Start is { } st ? (st.X, st.Y) : (-1, -1);
            if (!Walkable(spawn.X, spawn.Y))
            {
                for (int y = 0; y < level.Height && spawn.X < 0; y += 4)
                    for (int x = 0; x < level.Width; x += 4)
                        if (Walkable(x, y) && !level.FeatureAreas.Any(f => x >= f.X0 && x < f.X1 && y >= f.Y0 && y < f.Y1))
                        {
                            spawn = (x, y);
                            break;
                        }
            }
            Check(Walkable(spawn.X, spawn.Y), "Siege map has walkable arrival cell");

            var layout = new AreaLayout(AreaTransitionCatalog.HashOf(siege)!.Value, siege, level.Width, level.Height, spawn.X, spawn.Y, Walkable, [])
            {
                Level = level,
            };
            var burrowCharId = Guid.NewGuid();
            CharacterSaves.Write("BurrowTester", new CharacterSaves.Save([]));
            var player = new Player(layout, 1, seed)
            {
                Instance = new(),
                PlayerLife = 100,
                LeagueModule = league,
            };
            Program.DriveByServer(player, "wildwood-burrow-check");
            player.Character.Name = "BurrowTester";
            player.Character.Id = burrowCharId;
            player.Character.WornCosmetics = [];
            player.Connection.WorldOutput.Begin(1);
            var prevArea = GameArea.Own(player.Area);
            var prevLogic = Program.GameLogicOrNull;
            Program.SetGameLogic(null!);

            try
            {
            await GameEvents.RunAreaPopulated(new AreaPopulated(player, 83, AreaPopulation.PopulationSeed(layout.Hash, seed), []));
            await GameEvents.RunPlayerEntered(player);

            var objectsField = typeof(AreaObjectRecords).GetField("objects",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var recorded = (System.Collections.IDictionary)objectsField.GetValue(player.Area.Objects)!;

            int CountMessage(uint entityId, ushort msgId)
            {
                if (!recorded.Contains(entityId)) return 0;
                int hits = 0;
                foreach (var rec in (System.Collections.IEnumerable)recorded[entityId]!)
                {
                    var bytes = ((AreaDelta.Record)rec).Bytes;
                    if (bytes.Length >= 2 && System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(bytes) == msgId)
                        hits++;
                }
                return hits;
            }

            uint entranceTypeHash = InstanceEntities.ObjectTypeHash("Metadata/Terrain/Leagues/Azmeri/WoodsEntrance");
            uint transitionTypeHash = WildwoodEntranceFix.TransitionTypeHash;
            var creates = player.Area.Objects.SnapshotCreates();

            var burrowEntrance = creates.Single(c => c.TypeHash == entranceTypeHash);
            var burrowTransition = creates.Single(c => c.TypeHash == transitionTypeHash);

            int burrowX = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(burrowTransition.Blob.AsSpan(2, 4));
            int burrowY = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(burrowTransition.Blob.AsSpan(6, 4));
            Check(Walkable(burrowX, burrowY) && !layout.InFeatureArea(burrowX, burrowY),
                "Twisted Burrow placed on walkable main-map cell outside AzmeriWoods");
            bool coreWokeBurrow = (burrowTransition.Blob[0] & 0x02) != 0;
            int burrowWakesBefore = CountMessage(burrowTransition.Id, InstanceProtocol.EnterWakeZoneId);
            Check(coreWokeBurrow
                    ? burrowWakesBefore <= 1 && !entranceFix.StateFor(player).Woken.Contains(burrowTransition.Id)
                    : burrowWakesBefore == 1,
                "WildwoodEntranceFix wakes unwoken BurrowTransitionId once or stays no-op when core wakes it");

            var cached = entranceFix.StateFor(player);
            int scans = cached.Scans;
            for (int i = 0; i < 60; i++) await entranceFix.WakePendingTransitionsAsync(player);
            Check(ReferenceEquals(cached, entranceFix.StateFor(player)) && cached.Scans == scans && scans == 1
                && CountMessage(burrowTransition.Id, InstanceProtocol.EnterWakeZoneId) == burrowWakesBefore,
                "Repeated WakePendingTransitionsAsync does not double-wake");

            uint syntheticUnwokenId = player.TakeObjectId();
            var unwokenBlob = new AreaTransitionObject(burrowX, burrowY, layout.Hash, Type: WildwoodEntranceFix.TransitionType)
            {
                Kind = 2,
                TransitionState = 2,
            }.Blob();
            unwokenBlob[0] = (byte)(unwokenBlob[0] & ~0x02);
            player.Area.Objects.RecordSharedCreate(syntheticUnwokenId,
                InstanceEntities.CreateObject(syntheticUnwokenId, transitionTypeHash, unwokenBlob),
                "synthetic unwoken transition");
            await entranceFix.WakePendingTransitionsAsync(player);
            await entranceFix.WakePendingTransitionsAsync(player);
            Check(cached.Scans == scans + 1 && CountMessage(syntheticUnwokenId, InstanceProtocol.EnterWakeZoneId) == 1,
                "Unwoken create (flags & 0x02 == 0) is woken once with 0x01a9");

            uint syntheticAwakeId = player.TakeObjectId();
            var awakeBlob = new AreaTransitionObject(burrowX, burrowY, layout.Hash, Type: WildwoodEntranceFix.TransitionType)
            {
                Kind = 2,
                TransitionState = 2,
            }.Blob();
            awakeBlob[0] |= 0x02;
            player.Area.Objects.RecordSharedCreate(syntheticAwakeId,
                InstanceEntities.CreateObject(syntheticAwakeId, transitionTypeHash, awakeBlob),
                "synthetic already-awake transition");
            await entranceFix.WakePendingTransitionsAsync(player);
            Check(cached.Scans == scans + 2 && CountMessage(syntheticAwakeId, InstanceProtocol.EnterWakeZoneId) == 0,
                "Already-awake create (flags & 0x02) is skipped with zero 0x01a9");

            player.Walk.Teleport(burrowX, burrowY, Game.AreaTime(player));
            var tickWork = GameEvents.AreaTickWork(player);
            await GameEvents.RunAreaTick(tickWork, player, 0.05);

            Check(CountMessage(burrowEntrance.Id, InstanceEntities.ComponentUpdateId) >= 1,
                "BurrowEntranceId receives StateMachine open=1 (0x02bc) on approach");
            Check(CountMessage(burrowEntrance.Id, InstanceEntities.BlockageUpdateId) >= 1,
                "BurrowEntranceId receives TriggerableBlockage unblock (0x01c6) on approach");
            Check(CountMessage(burrowTransition.Id, InstanceEntities.ComponentUpdateId) >= 1,
                "BurrowTransitionId receives Transitionable=2 (0x02bc) on approach");

            bool usedBurrow = await GameEvents.AnyObjectUse(player,
                new InstanceTransfer.UseSkillOnObject(burrowTransition.Id, 0x0266, 1, 0x0408),
                Game.AreaTime(player));
            GameArea.Own(player.Area);
            Check(usedBurrow && (bool)isInsideM.Invoke(encounter, [player])!,
                "Interacting with Twisted Burrow enters Viridian Wildwood");

            var insidePos = player.Walk.Position(Game.AreaTime(player));
            Check(layout.InFeatureArea(insidePos.X, insidePos.Y) && Walkable(insidePos.X, insidePos.Y),
                "Player teleported to walkable landing cell inside AzmeriWoods");

            await GameEvents.RunAreaTick(tickWork, player, 0.05);
            GameArea.Own(player.Area);
            await entranceFix.WakePendingTransitionsAsync(player);
            var exitTransitions = player.Area.Objects.SnapshotCreates()
                .Where(c => c.TypeHash == transitionTypeHash
                    && c.Id != burrowTransition.Id
                    && c.Id != syntheticUnwokenId
                    && c.Id != syntheticAwakeId)
                .ToList();
            bool coreWokeExit = exitTransitions.Count == 1 && (exitTransitions[0].Blob[0] & 0x02) != 0;
            int exitWakes = exitTransitions.Count == 1
                ? CountMessage(exitTransitions[0].Id, InstanceProtocol.EnterWakeZoneId)
                : -1;
            Check(exitTransitions.Count == 1
                && (coreWokeExit
                    ? exitWakes <= 1 && !entranceFix.StateFor(player).Woken.Contains(exitTransitions[0].Id)
                    : exitWakes == 1),
                "Return ExitTransitionId inside Wildwood is awake (or woken once by WildwoodEntranceFix)");

            var huntress = player.Npcs.Single(kv => kv.Value.Npc.Id == AfflictionEngine.HuntressId);
            Check(layout.InFeatureArea(huntress.Value.X, huntress.Value.Y) && Walkable(huntress.Value.X, huntress.Value.Y),
                "Primal Huntress spawned on walkable cell inside AzmeriWoods");
            Check(await GameEvents.AnyNpcTalk(player, huntress.Key, huntress.Value)
                && player.Character.OfferedDescendancyRow == 3,
                "Primal Huntress is clickable and offers Primalist ascendancy");

            // Confirm Wildwood Primalist via 0x003a while inside AzmeriWoods: must NOT reload or kick out!
            bool confirmTaken = await GameEvents.AnyPacket(player, InstanceWaypoints.DescendancyChosenId, [0x00, (byte)InstanceWaypoints.DescendancyChosenId, 3]);
            Check(confirmTaken && player.Character.DescendancyRow == 3
                && CharacterSaves.Load("BurrowTester")?.Descendancy == 3
                && player.Character.OfferedDescendancyRow == 0
                && new ForestJournal().Read(burrowCharId).Stage == 1
                && !player.LeavingArea && player.PendingTransfer is null
                && (bool)isInsideM.Invoke(encounter, [player])!,
                "Confirming Wildwood Primalist inside AzmeriWoods saves class, credits stage 1, and keeps player inside the forest");

            // Collect a wisp pickup while still inside AzmeriWoods to prove the run continues undisturbed.
            var live = liveOfM.Invoke(encounter, [player])!;
            var pickupsDict = (System.Collections.IEnumerable)live.GetType().GetField("Pickups")!.GetValue(live)!;
            (int X, int Y)? wispCell = null;
            foreach (var kv in pickupsDict)
            {
                dynamic pickup = kv.GetType().GetProperty("Value")!.GetValue(kv)!;
                if ((int)pickup.Kind == 0) { wispCell = ((int)pickup.X, (int)pickup.Y); break; }
            }
            Check(wispCell is not null, "Wildwood interior spawned wisp pickups");
            player.Walk.Teleport(wispCell!.Value.X, wispCell.Value.Y, Game.AreaTime(player));
            await GameEvents.RunAreaTick(tickWork, player, 0.05);
            var wispsInside = ((int Wild, int Vivid, int Primal))readWispsM.Invoke(encounter, [player])!;
            Check(wispsInside.Wild + wispsInside.Vivid + wispsInside.Primal > 0
                && (bool)isInsideM.Invoke(encounter, [player])!,
                "Player continues collecting wisps inside AzmeriWoods after confirming Primalist");

            // Exit through ExitTransitionId: wisps disperse into MapWisps and deferred soft reload triggers on the map.
            player.Walk.Teleport(insidePos.X, insidePos.Y, Game.AreaTime(player));
            bool usedExit = await GameEvents.AnyObjectUse(player,
                new InstanceTransfer.UseSkillOnObject(exitTransitions[0].Id, 0x0266, 1, 0x0408),
                Game.AreaTime(player));
            var dispersed = MapWisps.DispersedFor(player.Instance);
            Check(usedExit && !(bool)isInsideM.Invoke(encounter, [player])!
                && dispersed is not null && dispersed[0] + dispersed[1] + dispersed[2] > 0
                && player.LeavingArea && player.PendingTransfer is { } pt
                && pt.Area == layout.Hash && pt.Instance == player.InstanceNumber
                && pt.ArriveAt is { } arrive && !layout.InFeatureArea(arrive.X, arrive.Y),
                "Exiting AzmeriWoods disperses wisps to MapWisps and triggers deferred passive-tree reload on the main map");
            player.Closed = true;

            // Scenario 2: double-talking to Huntress inside AzmeriWoods to leave Primalist also defers reload until exit.
            clearM.Invoke(encounter, null);
            CharacterSaves.Write("BurrowLeaver", new CharacterSaves.Save([])
            {
                Descendancy = 3,
                QuestFlags = [.. AfflictionEngine.PrimalistFlags],
            });
            var leaver = new Player(layout, 2, seed)
            {
                Instance = new(),
                PlayerLife = 100,
                LeagueModule = league,
            };
            Program.DriveByServer(leaver, "wildwood-burrow-leave-check");
            leaver.Character.Name = "BurrowLeaver";
            leaver.Character.Id = Guid.NewGuid();
            leaver.Character.WornCosmetics = [];
            leaver.Character.DescendancyRow = 3;
            foreach (var f in AfflictionEngine.PrimalistFlags) leaver.Character.QuestFlags.Add(f);
            leaver.Connection.WorldOutput.Begin(1);
            GameArea.Own(leaver.Area);

            await GameEvents.RunAreaPopulated(new AreaPopulated(leaver, 83, AreaPopulation.PopulationSeed(layout.Hash, seed), []));
            await GameEvents.RunPlayerEntered(leaver);
            var leaverCreates = leaver.Area.Objects.SnapshotCreates();
            var leaverBurrow = leaverCreates.Single(c => c.TypeHash == transitionTypeHash);
            int lbX = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(leaverBurrow.Blob.AsSpan(2, 4));
            int lbY = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(leaverBurrow.Blob.AsSpan(6, 4));
            leaver.Walk.Teleport(lbX, lbY, Game.AreaTime(leaver));
            var leaverTick = GameEvents.AreaTickWork(leaver);
            await GameEvents.RunAreaTick(leaverTick, leaver, 0.05);
            Check(await GameEvents.AnyObjectUse(leaver,
                new InstanceTransfer.UseSkillOnObject(leaverBurrow.Id, 0x0266, 1, 0x0408),
                Game.AreaTime(leaver)) && (bool)isInsideM.Invoke(encounter, [leaver])!,
                "Second test player enters Viridian Wildwood");
            GameArea.Own(leaver.Area);
            var leaverLanding = leaver.Walk.Position(Game.AreaTime(leaver));
            await GameEvents.RunAreaTick(leaverTick, leaver, 0.05);
            GameArea.Own(leaver.Area);
            var leaverExit = leaver.Area.Objects.SnapshotCreates()
                .Single(c => c.TypeHash == transitionTypeHash && c.Id != leaverBurrow.Id);
            var leaverHuntress = leaver.Npcs.Single(kv => kv.Value.Npc.Id == AfflictionEngine.HuntressId);

            Check(await GameEvents.AnyNpcTalk(leaver, leaverHuntress.Key, leaverHuntress.Value)
                && leaver.Character.DescendancyRow == 3 && !leaver.LeavingArea,
                "First talk prompts confirmation without leaving Primalist or reloading");
            Check(await GameEvents.AnyNpcTalk(leaver, leaverHuntress.Key, leaverHuntress.Value)
                && leaver.Character.DescendancyRow == 0
                && CharacterSaves.Load("BurrowLeaver")?.Descendancy == 0
                && !leaver.LeavingArea && leaver.PendingTransfer is null
                && (bool)isInsideM.Invoke(encounter, [leaver])!,
                "Second talk leaves Primalist inside AzmeriWoods without interrupting the forest run");
            leaver.Walk.Teleport(leaverLanding.X, leaverLanding.Y, Game.AreaTime(leaver));
            Check(await GameEvents.AnyObjectUse(leaver,
                new InstanceTransfer.UseSkillOnObject(leaverExit.Id, 0x0266, 1, 0x0408),
                Game.AreaTime(leaver))
                && !(bool)isInsideM.Invoke(encounter, [leaver])!
                && leaver.LeavingArea && leaver.PendingTransfer is { } pt2
                && pt2.ArriveAt is { } a2 && !layout.InFeatureArea(a2.X, a2.Y),
                "Exiting AzmeriWoods after leaving Primalist triggers deferred passive-tree reload on the main map");
            leaver.Closed = true;

            // Scenario 3: /wildwood and /wildwood remove outside vs inside AzmeriWoods.
            state.UpdateAffliction(state.Current.Affliction with { WildwoodCommand = true });
            affliction.Apply(false);
            CharacterSaves.Write("OutsideCmd", new CharacterSaves.Save([]));
            var outside = new Player(layout, 3, seed)
            {
                Instance = new(),
                PlayerLife = 100,
                LeagueModule = league,
            };
            Program.DriveByServer(outside, "wildwood-cmd-outside");
            outside.Character.Name = "OutsideCmd";
            outside.Character.Id = Guid.NewGuid();
            outside.Walk.Teleport(spawn.X, spawn.Y, Game.AreaTime(outside));
            await affliction.Wildwood(outside, []);
            Check(outside.Character.OfferedDescendancyRow == 3
                && !await GameEvents.AnyPacket(outside, InstanceWaypoints.DescendancyChosenId, [0x00, (byte)InstanceWaypoints.DescendancyChosenId, 3]),
                "/wildwood outside AzmeriWoods lets core 0x003a handle immediate reload");
            CharacterSaves.SetDescendancy("OutsideCmd", 3);
            outside.Character.DescendancyRow = 3;
            foreach (var f in AfflictionEngine.PrimalistFlags) outside.Character.QuestFlags.Add(f);
            await affliction.Wildwood(outside, ["remove"]);
            Check(outside.Character.DescendancyRow == 0
                && CharacterSaves.Load("OutsideCmd")?.Descendancy == 0
                && outside.LeavingArea && outside.PendingTransfer is not null,
                "/wildwood remove outside AzmeriWoods triggers immediate area reload");
            outside.Closed = true;

            CharacterSaves.Write("InsideCmd", new CharacterSaves.Save([])
            {
                Descendancy = 3,
                QuestFlags = [.. AfflictionEngine.PrimalistFlags],
            });
            var insideCmd = new Player(layout, 4, seed)
            {
                Instance = new(),
                PlayerLife = 100,
                LeagueModule = league,
            };
            Program.DriveByServer(insideCmd, "wildwood-cmd-inside");
            insideCmd.Character.Name = "InsideCmd";
            insideCmd.Character.Id = Guid.NewGuid();
            insideCmd.Character.DescendancyRow = 3;
            foreach (var f in AfflictionEngine.PrimalistFlags) insideCmd.Character.QuestFlags.Add(f);
            insideCmd.Walk.Teleport(insidePos.X, insidePos.Y, Game.AreaTime(insideCmd));
            await affliction.Wildwood(insideCmd, ["remove"]);
            Check(insideCmd.Character.DescendancyRow == 0
                && CharacterSaves.Load("InsideCmd")?.Descendancy == 0
                && !insideCmd.LeavingArea && insideCmd.PendingTransfer is null,
                "/wildwood remove inside AzmeriWoods defers area reload");
            insideCmd.Closed = true;
            }
            finally
            {
                if (prevLogic is not null) Program.SetGameLogic(prevLogic);
                GameArea.Own(prevArea);
            }
        }
        finally
        {
            clearM.Invoke(encounter, null);
            foreach (var h in wildwoodHandles) h.Dispose();
            state.UpdateAffliction(prevAffliction);
            GameEventOwners.Release(wildwoodOwner, GameEventOwners.ModuleRank);
            GameEventOwners.Release(afflictionOwner, GameEventOwners.ModRank);
        }
    }

    static void Affliction(BalanceStudioState state)
    {
        Check(DescendancyCatalog.UnlockFlag(3) == AfflictionEngine.PrimalistFlags[0]
            && DescendancyCatalog.WildwoodPoints == 8 && AfflictionEngine.PrimalistFlags.Distinct().Count() == 5,
            "Primalist uses native Wildwood unlock and points");
        Check(!AfflictionEngine.ConflictingOffer(3, 0, 0, false) && !AfflictionEngine.ConflictingOffer(3, 0, 3, false)
            && AfflictionEngine.ConflictingOffer(3, 1, 0, false) && AfflictionEngine.ConflictingOffer(3, 2, 0, false)
            && AfflictionEngine.ConflictingOffer(3, 0, 4, false) && AfflictionEngine.ConflictingOffer(3, 0, 0, true),
            "Never overwrite Warden, Warlock or another pending selector");
        ItemCatalog.BaseType jewelBase = new(0, AfflictionEngine.TwwtBase, "Jewel", 1, 1, 1, 0, [], 0);
        ItemDrops.Drop Unique(uint id) => new(new Item(id, [], 0) { Rarity = ItemRarity.Unique }, jewelBase);
        string? Name(Item i) => i.TypeHash switch { 1 => "The Light of Meaning", 2 => AfflictionEngine.TwwtName, _ => null };
        List<ItemDrops.Drop> king = [Unique(1), Unique(2), Unique(3), Unique(2)];
        var original = king[1];
        AfflictionEngine.KeepKingReward(king, Name);
        Check(king.Count == 3 && ReferenceEquals(original, king[1]) && king[2].Item.TypeHash == 3,
            "The native King pair wins over an additional TWWT roll");
        List<ItemDrops.Drop> other = [Unique(3), Unique(2), Unique(2)];
        AfflictionEngine.KeepKingReward(other, Name);
        Check(other.Count == 3, "Unrelated rewards are preserved");
        var off = state.Current.Affliction;
        var on = off with { Enabled = true };
        Check(!off.Enabled && on.InRange && !on.Active(true) && on.Active(false), "Affliction activation");
        var idolsDefault = new IdolBalanceConfig { Enabled = true };
        double idolTotal = 0, charmTotal = 0, jewelTotal = 0;
        foreach (var (r, count) in new[] { (MonsterRarity.Normal, 738), (MonsterRarity.Magic, 200),
            (MonsterRarity.Rare, 60), (MonsterRarity.Unique, 2) })
        {
            var (charm, jewel) = AfflictionEngine.Chances(on, r, true, 83);
            double expected = IdolSystemService.ExpectedCount(idolsDefault, r, 1);
            Check(expected == IdolSystemService.ExpectedCount(idolsDefault, r, 1000)
                && AfflictionEngine.Chances(off, r, true, 83) == (0d, 0d), "Quantity independence and disabled drops");
            Check((r != MonsterRarity.Normal || expected == 0) && (r == MonsterRarity.Unique || jewel == 0)
                && (r is MonsterRarity.Rare or MonsterRarity.Unique || charm == 0), "Restored rarity gates");
            idolTotal += count * expected;
            charmTotal += count * charm;
            jewelTotal += count * jewel;
        }
        Check(idolTotal is >= 1 and <= 3 && charmTotal < .1 && (charmTotal + on.ForestCharmChancePct / 100d) is >= .3 and <= 1
            && jewelTotal is >= .02 and <= .06, "Restored drops per 1000 kills");
        Check(AfflictionEngine.Chances(on, MonsterRarity.Unique, false, 83) == (0d, 0d)
            && AfflictionEngine.Chances(on, MonsterRarity.Unique, true, 79).Jewel == 0, "Boss and level gates");
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        T RoundTrip<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, json), json)!;
        Check(RoundTrip(off) == off && RoundTrip(new IdolBalanceConfig()).IsEmpty
            && RoundTrip(JsonSerializer.Deserialize<AfflictionConfig>("""{"enabled":true,"twwtDropChance":0.0002,"charmDropRate":0.002}""", json)!)
                is { Enabled: true, TwwtDropChance: .0002, CharmDropRate: .002 }
            && RoundTrip(JsonSerializer.Deserialize<IdolBalanceConfig>("""{"dropRate":1,"uniqueDropChance":0.02}""", json)!)
                is { DropRate: 1, UniqueDropChance: .02 }, "Restored defaults and legacy JSON");
        var pool = on with { EnableCharms = false, CharmTwoModifiers = false, ExcludeInertModifiers = false, TwwtDropChance = 0 };
        Check(AfflictionEngine.Chances(pool, MonsterRarity.Unique, true, 83) == (0d, 0d) && !pool.Filter, "Zero chance");
        var req = new LootSimulationRequest { AfflictionDraft = on };
        var saved = new AwakenedDropConfig { DropsEnabled = true };
        Check(req.ResolveAwakened(saved) == saved &&
            !(req with { AwakenedDraft = new() { DropsEnabled = false } }).ResolveAwakened(saved).DropsEnabled &&
            saved.DropsEnabled, "Simulated switch respects draft without publishing it");
        Check(req.Valid && req.ResolveAffliction(off, false) == on && req.ResolveAffliction(off, true) == off
            && new LootSimulationRequest().ResolveAffliction(on, false) == on, "Simulation draft and conflict");
        Check(!new LootSimulationRequest { AfflictionDraft = on with { CharmDropRate = -1 } }.Valid
            && !(on with { TwwtDropWeight = double.NaN }).InRange, "Invalid Affliction rates");
        int changes = 0;
        state.AfflictionChanged += () => changes++;
        state.UpdateAffliction(on);
        state.UpdateAffliction(new());
        Check(changes == 2 && state.Current.Affliction == off, "Affliction reset and refresh");
        const string owner = "studio-checks.affliction";
        using (var engine = new AfflictionEngine(state, owner))
        {
            int Drops() => DropPoolOverlays.Default.Snapshot.Count(row => row.Owner == owner);
            engine.Apply(false);
            Check(engine.EntranceFix is null && GameEventOwners.Count(owner) == 0, "No forest hooks on a clean start");
            state.UpdateAffliction(on with { EnableTWWT = false, ExcludeInertModifiers = false });
            engine.Apply(false);
            engine.Apply(false);
            Check(Drops() == 0 && GameEventOwners.Count(owner) == 14, "One kill hook without global pool entries");
            engine.Apply(true);
            Check(Drops() == 0 && GameEventOwners.Count(owner) == 0, "Conflict unregisters overlays, hooks and commands");
            engine.Apply(false);
            Check(Drops() == 0 && GameEventOwners.Count(owner) == 14, "Resume after external unload");
        }
        Check(!DropPoolOverlays.Default.Snapshot.Any(row => row.Owner == owner) && GameEventOwners.Count(owner) == 0, "Affliction disposal");
        GameEventOwners.Release(owner, GameEventOwners.ModuleRank);
        state.UpdateAffliction(pool);
    }

    static void Notes(BalanceSnapshot defaults, string webRoot)
    {
        var notes = new PatchNotes(true, "Test <script>", 7, webRoot);
        notes.Build(defaults, new());
        Check(notes.Sections.Count == 0 && notes.Text.Contains(notes.Empty), "Default notes are empty");
        var accessDefaults = new AccessConfig();
        int EditorCount(BalanceSnapshot snapshot) =>
            JsonSerializer.SerializeToElement(notes.BuildAdminChanges(snapshot, accessDefaults)).GetProperty("TotalCount").GetInt32();
        Check(EditorCount(defaults) == 0 && RevisionHistoryService.CountActiveEdits(defaults, accessDefaults) == 0,
            "Clean install has zero editor and history changes");
        var dormant = defaults with { Idols = new() { DropRate = 1 }, Affliction = new(CharmDropRate: .002) };
        var dormantNotes = new PatchNotes(true, "Disabled", 1, webRoot);
        dormantNotes.Build(dormant, accessDefaults);
        Check(dormantNotes.Sections.Count == 0 && RevisionHistoryService.CountActiveEdits(dormant, accessDefaults) == 0,
            "Disabled restored settings stay neutral");
        foreach (var (section, snapshot) in new[]
        {
            ("awakened", defaults with { Awakened = new() { DropsEnabled = true } }),
            ("idols", defaults with { Idols = new() { Enabled = true } }),
            ("campaign", defaults with { SkipCampaign = new() { Enabled = true } }),
            ("players", defaults with { Ladder = new() { AutoSnapshotsEnabled = true } }),
            ("gamba", defaults with { Gamba = new() { PriceByCharacterLevel = true } })
        })
        {
            Check(EditorCount(snapshot) == 1 && RevisionHistoryService.CountActiveEdits(snapshot, accessDefaults) == 1
                && notes.Sections.Single().Id == section && notes.Sections.Single().Entries.Count == 1,
                $"Single opt-in counted once in editor, history and patch notes: {section}");
        }
        var gambaOnSnap = defaults with { Gamba = new() { PriceByCharacterLevel = true } };
        var notesRu = new PatchNotes(true, "Test", 8, webRoot);
        notesRu.Build(gambaOnSnap, accessDefaults);
        Check(notesRu.Text.Contains("Цена гамбы по уровню текущего персонажа", StringComparison.Ordinal)
            && notesRu.Text.Contains("Выкл.", StringComparison.Ordinal)
            && notesRu.Text.Contains("Вкл.", StringComparison.Ordinal),
            "RU patch notes render PriceByCharacterLevel toggle");
        var notesEn = new PatchNotes(false, "Test", 8, webRoot);
        notesEn.Build(gambaOnSnap, accessDefaults);
        Check(notesEn.Text.Contains("Gamble price by current character level", StringComparison.Ordinal)
            && notesEn.Text.Contains("Off", StringComparison.Ordinal)
            && notesEn.Text.Contains("On", StringComparison.Ordinal),
            "EN patch notes render PriceByCharacterLevel toggle");
        var gambaOffSnap = defaults with { Gamba = new() { PriceByCharacterLevel = false } };
        notesEn.Build(gambaOffSnap, accessDefaults);
        Check(EditorCount(gambaOffSnap) == 0 && RevisionHistoryService.CountActiveEdits(gambaOffSnap, accessDefaults) == 0
            && notesEn.Sections.Count == 0,
            "Turning PriceByCharacterLevel back off clears count and patch notes");

        // Vaal gem corruption edit counts, compatibility flag, and RU/EN patch notes.
        var vaalOffGuar = defaults with
        {
            Crafting = new()
            {
                Vaal = new()
                {
                    Enabled = false,
                    Gems = new() { GuaranteeLevelPlusOne = true },
                }
            }
        };
        Check(RevisionHistoryService.CountActiveEdits(vaalOffGuar, accessDefaults) == 0
            && !StudioSubsystemState.FromSnapshot(vaalOffGuar).VaalGems,
            "Disabled Vaal section keeps active edit count 0 and vaalGems compatibility flag false");
        var vaalOnDefaultGems = defaults with { Crafting = new() { Vaal = new() { Enabled = true } } };
        Check(RevisionHistoryService.CountActiveEdits(vaalOnDefaultGems, accessDefaults) == 1
            && !StudioSubsystemState.FromSnapshot(vaalOnDefaultGems).VaalGems,
            "Enabled Vaal with stock gem settings does not trigger vaalGems overlap");
        foreach (var singleGuar in new VaalGemWeights[]
        {
            new() { GuaranteeLevelPlusOne = true },
            new() { GuaranteeQuality23 = true },
            new() { GuaranteeVaalGem = true },
        })
        {
            var snapOne = defaults with { Crafting = new() { Vaal = new() { Enabled = true, Gems = singleGuar } } };
            var subs = StudioSubsystemState.FromSnapshot(snapOne);
            var compat = ModCompatibilityRegistry.Evaluate(["vaalgemmax"], subs);
            Check(RevisionHistoryService.CountActiveEdits(snapOne, accessDefaults) == 1
                && subs.VaalGems
                && compat.Detected.Single().Severity == ModCompatibilityRegistry.Partial,
                "Single Vaal gem guarantee activates count, vaalGems subsystem and compatibility warning");
        }
        var vaalOneRu = new PatchNotes(true, "Test", 9, webRoot);
        var vaalOneSnap = defaults with { Crafting = new() { Vaal = new() { Enabled = true, Gems = new() { GuaranteeLevelPlusOne = true } } } };
        vaalOneRu.Build(vaalOneSnap, accessDefaults);
        var vaalOneEn = new PatchNotes(false, "Test", 9, webRoot);
        vaalOneEn.Build(vaalOneSnap, accessDefaults);
        var linesOneRu = new List<string>();
        WebEditorServer.AppendCraftingPatchNotes(linesOneRu, vaalOneSnap, true);
        var linesOneEn = new List<string>();
        WebEditorServer.AppendCraftingPatchNotes(linesOneEn, vaalOneSnap, false);
        Check(vaalOneRu.Text.Contains("Гарантированный +1 к уровню", StringComparison.Ordinal)
            && vaalOneEn.Text.Contains("Guaranteed +1 level", StringComparison.Ordinal)
            && linesOneRu.Any(l => l.Contains("+1 уровень", StringComparison.Ordinal))
            && linesOneEn.Any(l => l.Contains("+1 level", StringComparison.Ordinal)),
            "RU/EN patch notes render single Vaal gem guarantee");
        var vaalAllSnap = defaults with
        {
            Crafting = new()
            {
                Vaal = new()
                {
                    Enabled = true,
                    Gems = new() { GuaranteeLevelPlusOne = true, GuaranteeQuality23 = true, GuaranteeVaalGem = true },
                }
            }
        };
        var vaalAllRu = new PatchNotes(true, "Test", 10, webRoot);
        vaalAllRu.Build(vaalAllSnap, accessDefaults);
        var vaalAllEn = new PatchNotes(false, "Test", 10, webRoot);
        vaalAllEn.Build(vaalAllSnap, accessDefaults);
        var linesAllRu = new List<string>();
        WebEditorServer.AppendCraftingPatchNotes(linesAllRu, vaalAllSnap, true);
        var linesAllEn = new List<string>();
        WebEditorServer.AppendCraftingPatchNotes(linesAllEn, vaalAllSnap, false);
        var linesDefault = new List<string>();
        WebEditorServer.AppendCraftingPatchNotes(linesDefault, defaults, true);
        Check(vaalAllRu.Text.Contains("Гарантированный +1 к уровню", StringComparison.Ordinal)
            && vaalAllRu.Text.Contains("Гарантированные 23% качества", StringComparison.Ordinal)
            && vaalAllRu.Text.Contains("Гарантированная Vaal-версия", StringComparison.Ordinal)
            && vaalAllEn.Text.Contains("Guaranteed +1 level", StringComparison.Ordinal)
            && vaalAllEn.Text.Contains("Guaranteed 23% quality", StringComparison.Ordinal)
            && vaalAllEn.Text.Contains("Guaranteed Vaal variant", StringComparison.Ordinal)
            && linesAllRu.Any(l => l.Contains("+1 уровень + 23% качества + Vaal-версия", StringComparison.Ordinal))
            && linesAllEn.Any(l => l.Contains("+1 level + 23% quality + Vaal variant", StringComparison.Ordinal))
            && linesDefault.Count == 0,
            "RU/EN patch notes render combined Vaal gem guarantees and stay empty on defaults");
        var vaalResetSnap = defaults with { Crafting = new() };
        vaalAllEn.Build(vaalResetSnap, accessDefaults);
        Check(EditorCount(vaalResetSnap) == 0 && RevisionHistoryService.CountActiveEdits(vaalResetSnap, accessDefaults) == 0
            && vaalAllEn.Sections.Count == 0,
            "Resetting Vaal gem guarantees back to defaults clears counts and patch notes");
        var changed = defaults with
        {
            GemsByEffectId = new Dictionary<string, GemOverride> { ["Gem"] = new() { DamagePct = 15, SpeedPct = -3 } },
            Awakened = new() { DropsEnabled = true },
            FastCampaign = new(true, 10, 50),
            Affliction = new(true, TwwtDropChance: 0),
            Loot = new() { Global = new() { Quantity = 2 } },
            Ladder = new() { Enabled = false, HideAccounts = ["hidden_player"] }
        };
        var access = new AccessConfig { CommandFirewallEnabled = true, AdminAccounts = ["private_admin"],
            PasswordHash = "private_hash", FirewallMode = "blacklist" };
        notes.Build(changed, access);
        Check(notes.Sections.Select(g => g.Id).SequenceEqual(["gems", "awakened", "affliction", "loot", "fastcampaign", "players"]), "Public sections");
        var entries = notes.Sections.SelectMany(g => g.Entries).ToList();
        Check(entries.Any(e => e is { Before: "0%", After: "+15%", Kind: "buff" })
            && entries.Any(e => e is { After: "-3%", Kind: "nerf" })
            && entries.Any(e => e is { Before: "2%", After: "0%" })
            && entries.Select(e => e.Kind).Distinct().Count() == 4, "Typed changes including zero");
        Check(notes.Markdown.Contains("## Ускоренная кампания") && notes.Text.Contains("×5 → ×10")
            && notes.Text.Contains("/bs_stats") && !notes.Text.Contains("private_") && !notes.Text.Contains("hidden_player"), "Markdown and plain export");
        Check(notes.Sections.Single(g => g.Id == "awakened").Entries.Single().Kind == "new", "Single master change");
        Fixture("ru.json", notes);
        var html = notes.Html();
        Fixture("notes.html", html);
        Check(html.Contains("<style>") && html.Contains("◆") && html.Contains("&lt;script&gt;")
            && !html.Contains("http") && IconCatalog.CachedIcon("../bad") == null, "Safe standalone HTML and icon fallback");
        var en = new PatchNotes(false, "Test", 7, webRoot);
        en.Build(changed, access);
        Check(notes.Text.Contains("Охотница") && en.Text.Contains("Primal Huntress")
            && notes.Text.Contains("8 очков сразу") && en.Text.Contains("8 points immediately")
            && en.Text.Contains("68+ · 25%") && notes.Text.Contains("100+ огоньков"), "Native forest RU/EN notes");
        Fixture("en.json", en);
        Check(en.Markdown.Contains("## Fast Campaign") && en.Text.Contains("Off → On"), "English notes");
        var item = new PatchNotes(true, "Gold", 9, webRoot);
        item.Build(defaults with {
            UniquesByKey = new Dictionary<string, UniqueOverride> { ["Goldrim"] = new() {
                AddedExplicits = [new("StrengthUniqueBelt2", [new(0, 40, 50)])] } },
            Loot = new() { UniqueWeights = new() { ["Goldrim"] = new() { GlobalFactor = 10 } } },
            SkipCampaign = new() { StartingGold = 2000000 }
        }, new());
        Check(item.Sections.Single(x => x.Id == "uniques").Entries.Count == 2 &&
            item.Text.Split("Goldrim").Length == 2 && item.Text.Contains("+(40–50) к силе") &&
            item.Text.Contains("1 000 000") && item.Markdown.Contains("+900%") &&
            !item.Html().Contains("StrengthUniqueBelt2"), "Grouped modifier, weight and gold");
        var rules = new PatchNotes(false, "Rules", 10, webRoot);
        rules.Build(defaults with {
            Crafting = new() { Pools = new() { Rules = [new() { ModId = "StrengthUniqueBelt2",
                WeightMultiplier = 3, Ranges = [new(0, 40, 50)] }] } },
            GemsByEffectId = new Dictionary<string, GemOverride> { ["Spark"] = new() { BonusQuality = 10 } },
            Awakened = new() { Gems = new() { ["Spark"] = new(false, 2) } },
            Leagues = new() { CustomMapStats = [new() { StatKey = "damage_+%", Value = 21 }] }
        }, new());
        Check(rules.Text.Contains("+(40–50) to Strength") && rules.Text.Split("Spark").Length == 2 &&
            rules.Text.Contains("+10%") && !rules.Text.Contains("StrengthUnique") && !rules.Text.Contains("Stat Id") &&
            !rules.Text.Contains("Ranges") && !rules.Text.Contains("damage_"), "Craft, map and gem grouping");
        var other = new PatchNotes(true, "Test", 8, webRoot);
        other.Build(defaults with
        {
            Exciting = new() { WellRolled = new() { Enabled = true } },
            Gamba = new() { Chance = new() { BaseUniqueChancePct = 2 } },
            Leagues = new() { Enabled = true },
            SkipCampaign = new() { StartingGold = 0 },
            Challenges = new() { Enabled = !defaults.Challenges.Enabled },
            Idols = new() { Enabled = true },
            UniquesByKey = new Dictionary<string, UniqueOverride> { ["Unknown"] = new() { RequiredLevel = 20 } },
            Crafting = new() { Bench = new() { UnlockAllRecipes = true } },
            Cosmetics = new() { Drops = new() { Enabled = !defaults.Cosmetics.Drops.Enabled } },
            Difficulty = new()
            {
                Monsters = new() { Profiles = new() { ["rare"] = new() { HpPct = 110 } } },
                Campaign = new() { ActsXpMultiplier = 2 }
            }
        }, new());
        Check(other.Sections.Select(g => g.Id).SequenceEqual(["uniques", "idols", "exciting", "gamba", "crafting", "leagues", "difficulty", "campaign", "cosmetics", "challenges"])
            && other.Sections.Single(g => g.Id == "difficulty").Entries.Single() is { Before: "100%", After: "110%", Kind: "nerf" },
            "Stock profiles and other public sections");
        var extreme = new PatchNotes(true, "Extreme", 11, webRoot);
        var exCfg = defaults with { Loot = new() { Global = new() { Quantity = 1_000_000 } } };
        extreme.Build(exCfg, new());
        Check(extreme.Text.Contains("×1 000 000") && !extreme.Text.Contains("99 999 900%"), "Extreme multiplier suppresses noisy +99 999 900%");
        var adminChangesJson = JsonSerializer.SerializeToElement(extreme.BuildAdminChanges(exCfg, new()));
        Check(adminChangesJson.GetProperty("TotalCount").GetInt32() >= 1
            && adminChangesJson.GetProperty("TabCounts").GetProperty("loot").GetInt32() >= 1, "Admin changes groups loot overrides");

        var regCfg = defaults with
        {
            Gamba = new()
            {
                Ancient = new() { UniqueWeights = new() { ["Goldrim"] = 5 } },
                Voidborn = new() { UniqueWeights = new() { ["Headhunter"] = 2 } }
            },
            Crafting = new()
            {
                Bench = new() { UnlockAllRecipes = true },
                Synthesis = new() { Enabled = true },
                Vaal = new() { Enabled = true }
            },
            Idols = new() { Enabled = true, UniqueDropChance = 0.05 },
            Challenges = new()
            {
                Challenges = [new() { Id = "c1", TitleRu = "Первое убийство", TitleEn = "First Kill", Status = "active", Points = 5,
                    ConditionType = "kill_monsters", TargetValue = 1,
                    Rewards = [new() { Type = "item", Target = "Metadata/Items/Currency/CurrencyRerollRare", Amount = 1 }] }],
                Milestones = [new() { Threshold = 5, TitleRu = "Веха 1", TitleEn = "Tier 1", Rewards = [new() { Type = "cosmetic", Target = "123", Amount = 1 }] }]
            }
        };
        var regNotes = new PatchNotes(true, "Reg", 12, webRoot);
        regNotes.Build(regCfg, new AccessConfig
        {
            CommandFirewallEnabled = true,
            FirewallMode = "blacklist",
            AdminAccounts = ["Admin"],
            BlacklistCommands = ["pet", "wildwood"]
        });
        Check(!regNotes.Text.Contains("Metadata/Items/") && !regNotes.Text.Contains("{")
            && regNotes.Text.Contains("/pet") && regNotes.Text.Contains("/wildwood") && !regNotes.Text.Contains("/petloot")
            && regNotes.Text.Contains("5%"), "PatchNotes readable challenges, commands, and UniqueDropChance %");
        var regAdmin = JsonSerializer.SerializeToElement(regNotes.BuildAdminChanges(regCfg, new()));
        var regItems = regAdmin.GetProperty("Groups").EnumerateArray()
            .SelectMany(g => g.GetProperty("Items").EnumerateArray()).ToList();
        Check(regItems.Any(i => i.GetProperty("Tab").GetString() == "gamba" && i.GetProperty("Subtab").GetString() == "ancient")
            && regItems.Any(i => i.GetProperty("Tab").GetString() == "gamba" && i.GetProperty("Subtab").GetString() == "voidborn")
            && regItems.Any(i => i.GetProperty("Tab").GetString() == "crafting" && i.GetProperty("Subtab").GetString() == "bench")
            && regItems.Any(i => i.GetProperty("Tab").GetString() == "crafting" && i.GetProperty("Subtab").GetString() == "synthesis")
            && regItems.Any(i => i.GetProperty("Tab").GetString() == "crafting" && i.GetProperty("Subtab").GetString() == "vaal"),
            "Admin changes routes gamba ancient/voidborn and crafting subtabs");
        if (Environment.GetEnvironmentVariable("BS_CHECK_HTTP") == "1") NotesHttp(en).GetAwaiter().GetResult();
    }

    static void Measure(string name, byte[] bytes)
    {
        using var buffer = new MemoryStream();
        using (var gzip = new System.IO.Compression.GZipStream(buffer, System.IO.Compression.CompressionLevel.Fastest, true))
            gzip.Write(bytes);
        Console.WriteLine($"[UI-2] {name}: {bytes.Length} bytes, gzip {buffer.Length}");
    }

    static async Task NotesHttp(PatchNotes notes)
    {
        using var listener = new System.Net.HttpListener();
        string url = $"http://localhost:{Random.Shared.Next(30000, 48000)}/api/portal/patchnotes/";
        listener.Prefixes.Add(url);
        listener.Start();
        using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { UseProxy = false })
            { Timeout = TimeSpan.FromSeconds(5) };
        int loads = 0;
        var ready = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<(int, byte[]?)> Load(string art) { Interlocked.Increment(ref loads); await ready.Task; return (404, null); }
        var flights = Enumerable.Range(0, 12).Select(_ => IconCatalog.Coalesce("fixture", Load)).ToArray();
        ready.SetResult(true);
        await Task.WhenAll(flights);
        Check(loads == 1, "Single flight for concurrent misses");
        await IconCatalog.Coalesce("fixture", Load);
        Check(loads == 2, "Flight cleanup after miss");
        foreach (var (type, size, encoding, compressed) in new[] {
            ("application/json", 4096, "br, gzip", true), ("image/png", 4096, "gzip", false),
            ("text/plain", 1023, "gzip", false), ("application/json", 4096, "gzip;q=0", false) })
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.Add("Accept-Encoding", encoding);
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new { large = new string('a', size - 12) });
            var pending = http.SendAsync(req);
            var ctx = await listener.GetContextAsync().WaitAsync(http.Timeout);
            await WebEditorServer.WriteResponseAsync(ctx, 200, type, bytes);
            using var result = await pending;
            Check(result.Content.Headers.ContentEncoding.Contains("gzip") == compressed
                && (!compressed || result.Headers.Vary.Contains("Accept-Encoding"))
                && result.Headers.CacheControl?.NoStore == true, "Encoding and private cache headers");
            using var input = await result.Content.ReadAsStreamAsync();
            using Stream decoded = compressed ? new System.IO.Compression.GZipStream(input, System.IO.Compression.CompressionMode.Decompress) : input;
            using var output = new MemoryStream();
            await decoded.CopyToAsync(output);
            Check(bytes.SequenceEqual(output.ToArray()), "Transport byte roundtrip");
        }
        foreach (string format in new[] { "json", "html", "md", "copy" })
        {
            var pending = http.GetAsync(url + "?format=" + format);
            var ctx = await listener.GetContextAsync().WaitAsync(http.Timeout);
            await WebEditorServer.SendNotesAsync(ctx, notes);
            using var response = await pending;
            string content = await response.Content.ReadAsStringAsync();
            if (format == "copy")
            {
                var copy = JsonSerializer.Deserialize<JsonElement>(content);
                Check(copy.GetProperty("text").GetString() == notes.Text && copy.GetProperty("markdown").GetString() == notes.Markdown,
                    "On-demand copy formats");
                continue;
            }
            Check(response.IsSuccessStatusCode && (format == "json"
                ? !content.Contains("data:image") && !content.Contains("\"icons\"") && !content.Contains("\"text\"")
                  && !content.Contains("\"markdown\"") && content.Contains("\"sections\"")
                : response.Content.Headers.ContentDisposition?.FileName?.Contains("patchnotes." + format) == true
                  && content == (format == "md" ? notes.Markdown : notes.Html())), "Patch export HTTP " + format);
        }
    }

    static (List<string> Names, int Directives, int EmptyDirectives) ParseEmittedBaseTypes(string text)
    {
        var names = new List<string>();
        int directives = 0, empty = 0;
        foreach (var raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                if (quoted && line[i] == '\\') { i++; continue; }
                if (line[i] == '"') quoted = !quoted;
                if (!quoted && line[i] == '#') { line = line[..i].TrimEnd(); break; }
            }
            Check(!quoted, "Unclosed quote in generated filter line: " + line);
            if (!line.StartsWith("BaseType", StringComparison.Ordinal) || line.Length == 8 || !char.IsWhiteSpace(line[8]))
                continue;
            directives++;
            string rest = line[8..].Trim();
            foreach (string op in new[] { "==", "=", "!=" })
            {
                if (rest.StartsWith(op, StringComparison.Ordinal) && (rest.Length == op.Length || char.IsWhiteSpace(rest[op.Length])))
                {
                    rest = rest[op.Length..].Trim();
                    break;
                }
            }
            int before = names.Count;
            int pos = 0;
            while (pos < rest.Length)
            {
                while (pos < rest.Length && char.IsWhiteSpace(rest[pos])) pos++;
                if (pos >= rest.Length) break;
                if (rest[pos] == '"')
                {
                    pos++;
                    var sb = new System.Text.StringBuilder();
                    bool closed = false;
                    while (pos < rest.Length)
                    {
                        char ch = rest[pos++];
                        if (ch == '\\')
                        {
                            Check(pos < rest.Length, "Dangling escape in BaseType directive: " + line);
                            sb.Append(rest[pos++]);
                        }
                        else if (ch == '"')
                        {
                            closed = true;
                            break;
                        }
                        else sb.Append(ch);
                    }
                    Check(closed, "Unterminated BaseType token: " + line);
                    string val = sb.ToString();
                    Check(!string.IsNullOrWhiteSpace(val), "Empty quoted BaseType token: " + line);
                    names.Add(val);
                }
                else
                {
                    int start = pos;
                    while (pos < rest.Length && !char.IsWhiteSpace(rest[pos])) pos++;
                    string val = rest[start..pos];
                    Check(!string.IsNullOrWhiteSpace(val), "Empty unquoted BaseType token: " + line);
                    names.Add(val);
                }
            }
            if (names.Count == before) empty++;
        }
        return (names, directives, empty);
    }

    static void CheckLootFilterBaseTypes(string root, UniqueCatalogBridge unique)
    {
        var table = GameServer.Core.ClientTables.Table("BaseItemTypes");
        var names = new Dictionary<string, string>();
        for (int i = 0; i < table.Count; i++)
            if (table[i].TextOrNull("Id") is string key && table[i].TextOrNull("Name") is string name)
                names[key] = name;
        Check(BuiltInLeagueProfiles.All.Select(p => p.Id).Distinct().Count() == 5, "League profile IDs");
        foreach (var profile in BuiltInLeagueProfiles.All)
        {
            var snap = profile.Build();
            bool stock = profile.Id == "vanilla";
            Check((RevisionHistoryService.CountActiveEdits(snap) == 0) == stock, profile.Id + " edits");
            var expected = new Dictionary<string, double>
            {
                ["Divine Orb"] = profile.Divine, ["Fracturing Orb"] = profile.Fracture,
                ["Sacred Orb"] = profile.Fracture, ["Mirror of Kalandra"] = profile.Mirror,
                ["Hinekora's Lock"] = profile.Mirror,
            };
            Check(snap.Loot.ItemWeights.Count == expected.Values.Count(v => v > 1)
                && snap.Loot.ItemWeights.All(kv => names.TryGetValue(kv.Key, out var n)
                    && expected.TryGetValue(n, out var factor) && factor == kv.Value), profile.Id + " currency IDs");
            Check(snap.Loot.UniqueWeights.Count == 0 && snap.Loot.TierBoosts.RareUniques.Multiplier == profile.Rare
                && !snap.Gamba.Chance.UseLootWeights && !snap.Gamba.Ancient.UseLootWeights
                && snap.Gamba.Chance.UniqueWeights.Count + snap.Gamba.Ancient.UniqueWeights.Count + snap.Gamba.Voidborn.UniqueWeights.Count == 0
                && snap.Gamba.Chance.BaseUniqueChancePct == profile.Chance
                && snap.Gamba.Chance.RareUniques.Multiplier == profile.Gamble
                && snap.Gamba.Ancient.RareUniques.Multiplier == profile.Gamble, profile.Id + " independent weights");
            Check(snap.Loot.Global.Quantity == profile.IIQ && snap.Loot.Global.Rarity == profile.IIR
                && snap.Loot.Global.Gold == profile.Gold && snap.Loot.Chests.ChestMultiplier == profile.Chest
                && snap.Exciting.WellRolled.RerollCount == profile.Rolls
                && snap.Affliction.InRange && snap.FastCampaign.InRange
                && (stock || (snap.Affliction.ForestChancePct == profile.Forest && snap.Leagues.Values.Count == 3
                    && snap.Leagues.Values.Values.All(v => v == profile.Wisps)
                    && snap.FastCampaign.Experience == profile.Xp && snap.FastCampaign.Speed == profile.Speed
                    && snap.Difficulty.Monsters.GlobalHpMultiplier == 1 + profile.Hp / 100d
                    && snap.Difficulty.Monsters.GlobalDamageMultiplier == 1 + profile.Damage / 100d)), profile.Id + " normalized metrics");
            Check(snap.Gamba.Voidborn.Enabled == (profile.Id is "turbo" or "sandbox")
                && snap.Gamba.Voidborn.RareUniques.Multiplier == profile.Gamble
                && (snap.Loot.MonsterProfiles.GetValueOrDefault("uber_boss")?.Quantity ?? 1) == profile.Uber
                && (profile.Id != "sandbox" || (snap.Crafting.Pools is { Enabled: true, HighTierWeightMultiplier: 10 }
                    && snap.Crafting.Synthesis is { Enabled: true, Weight1Implicit: 10, Weight2Implicits: 30, Weight3Implicits: 60 })),
                profile.Id + " Voidborn, uber and crafting");
            foreach (bool ru in new[] { true, false })
            {
                var notes = new PatchNotes(ru, "Test", 1, Path.Combine(root, "Mods/Binaries/balance-studio/Web"));
                notes.Build(snap, new AccessConfig());
                Check((notes.Sections.Count == 0) == stock && (stock || notes.Text.Contains("Gold") || ru)
                    && (stock || notes.Text.Any(c => c is >= 'А' and <= 'я') == ru), profile.Id + " localized notes " + ru);
            }
        }
        Console.WriteLine("[OK] League profiles, real currency IDs and localized notes.");
        var valid = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < table.Count; i++)
        {
            string? name = table[i].TextOrNull("Name");
            if (LootFilterCatalog.IsUsableBaseName(name)) valid.Add(name!);
        }
        Check(valid.Count > 3000, $"Expected loaded BaseItemTypes table with >3000 names (got {valid.Count})");
        var cachedA = LootFilterCatalog.ValidBaseTypes();
        var cachedB = LootFilterCatalog.ValidBaseTypes();
        Check(cachedA is not null && ReferenceEquals(cachedA, cachedB) && cachedA.Count == valid.Count,
            "LootFilterCatalog.ValidBaseTypes caches BaseItemTypes per loaded table");

        var state = new BalanceStudioState(_ => { });
        var origAff = state.Current.Affliction;
        var origAwk = state.Current.Awakened;
        var origCos = state.Current.Cosmetics;
        var origLoot = state.Current.Loot;
        var gems = new GemCatalogBridge();
        var loot = new LootCatalogBridge(unique);
        using var mtx = new CosmeticsDropsEngine(state, Path.Combine(root, "Mods/Binaries/balance-studio"), _ => { });
        try
        {
            var neutral = state.Current with { Loot = new(), Awakened = new(), Affliction = new(), Cosmetics = new(),
                GemsByEffectId = new Dictionary<string,GemOverride>(),
                UniquesByKey = new Dictionary<string,UniqueOverride>() };
            var vanilla = LootFilterCatalog.Build(neutral, loot, gems, mtx);
            var stats = neutral with
            {
                GemsByEffectId = new Dictionary<string,GemOverride> { [gems.All.First().EffectId] = new() { DamagePct = 40 } },
                UniquesByKey = new Dictionary<string,UniqueOverride> { [loot.Uniques.First().Key] = new() { RequiredLevel = 38 } },
                Loot = new() { Global = new() { Quantity = 3, Rarity = 9 } }
            };
            Check(vanilla.SequenceEqual(LootFilterCatalog.Build(stats, loot, gems, mtx)), "Stats, gems, IIQ and IIR leave every row intact");
            string Generate(List<FilterRow> source, bool balance)
            {
                var cfg = new LootFilterConfig { Balance = balance };
                return new LootFilterEngine(cfg, LootFilterCatalog.Prepare(source, cfg)).Generate();
            }
            string vanillaText = Generate(vanilla, false);
            var legacy = LootFilterCatalog.Prepare(vanilla, new()).Select(r => !r.Unique ? r : r with
            {
                Auto = r.Weight switch { <= 0 => 3, <= .1 => 0, <= 1 => 1, <= 10 => 2, <= 100 => 3, _ => 4 }
            });
            Check(new LootFilterEngine(new(), legacy).Generate() == vanillaText, "Preserve legacy stock style slots byte for byte");
            Check(Generate(vanilla, true) == vanillaText && JsonSerializer.Deserialize<LootFilterConfig>("{}")!.Balance,
                "Legacy defaults and identical neutral generation");
            var belt = loot.Uniques.Where(u => u.BaseName == "Heavy Belt").ToArray();
            Check(belt.Length > 1, "Shared Heavy Belt fixture");
            var edited = belt.First(u => u.BaseWeight > 0 && LootCatalogBridge.TierOf(u.BaseWeight) != "T0");
            var overrides = belt.ToDictionary(u => u.Key, _ => new UniqueSourceWeights { GlobalFactor = 0d });
            var factors = new[] { "currency", "scarab", "card" }.Select(category =>
                loot.Items.First(i => i.Category == category && i.BaseWeight > 0 && valid.Contains(i.Name)))
                .ToDictionary(i => i.Id, _ => 0d);
            var custom = neutral with { Loot = new() { UniqueWeights = overrides, ItemWeights = factors } };
            var disabled = LootFilterCatalog.Build(custom, loot, gems, mtx);
            Check(Generate(disabled, false) == vanillaText, "Disabling custom weights restores the exact stock filter");
            var firstRule = new LootFilterConfig { Rules = [new("Keep", true, true, 0, [new("BaseType", "==", "Heavy Belt")])] };
            var customMatch = JsonSerializer.SerializeToElement(new LootFilterEngine(firstRule, LootFilterCatalog.Prepare(disabled, firstRule))
                .Evaluate(new FilterDrop("Heavy Belt","Belts","Unique",83,83,1,0,0,0,false,false,false,1,0)));
            Check(customMatch.GetProperty("Name").GetString() == "Keep", "Explicit rules still run before disabled automatic bases");
            void CheckBelt(List<FilterRow> raw, int expected)
            {
                var prepared = LootFilterCatalog.Prepare(raw, new());
                var engine = new LootFilterEngine(new(), prepared);
                var match = JsonSerializer.SerializeToElement(engine.Evaluate(
                    new FilterDrop("Heavy Belt","Belts","Unique",83,83,1,0,0,0,false,false,false,1,0)));
                Check(match.GetProperty("Tier").GetInt32() == expected && match.GetProperty("Show").GetBoolean() == (expected != 11),
                    "Shared base preview " + expected);
                foreach (var text in new[]{engine.Generate(), new LootFilterEngine(new(), prepared, ["unique"]).Generate(true)})
                {
                    AuditGenerated("belts", 1, true, text);
                    var block = text.Split("\n# ").Single(b => b.Contains("Rarity == Unique") && b.Contains("\"Heavy Belt\""));
                    Check(block.StartsWith("unique:" + expected + " ") && block.Contains(expected == 11 ? "\nHide\n" : "\nShow\n"),
                        "Shared base tier in full and priority filter " + expected);
                }
            }

            var invalid = new List<string>();
            int checkedOccurrences = 0;
            var distinctEmitted = new HashSet<string>(StringComparer.Ordinal);
            int emptyDirectives = 0;

            void AuditGenerated(string mode, int strictness, bool balance, string text)
            {
                LootFilterEngine.Validate(text);
                var (emitted, directives, empty) = ParseEmittedBaseTypes(text);
                Check(directives > 0, $"Expected BaseType directives in {mode} (S{strictness}, balance={balance})");
                emptyDirectives += empty;
                checkedOccurrences += emitted.Count;
                foreach (var baseName in emitted)
                {
                    distinctEmitted.Add(baseName);
                    if (!valid.Contains(baseName))
                        invalid.Add($"{mode}/S{strictness}/bal={balance}: {baseName}");
                }
            }

            CheckBelt(disabled, 11);
            Check(LootCatalogBridge.TryTierFactor(edited.BaseWeight, "T0", out var boost), "Shared base tier factor");
            overrides[edited.Key] = new() { GlobalFactor = boost };
            CheckBelt(LootFilterCatalog.Build(custom, loot, gems, mtx), 0);
            var sibling = belt.First(u => u.Key != edited.Key && u.BaseWeight > 0);
            Check(LootCatalogBridge.TryTierFactor(sibling.BaseWeight, "T5", out var common), "Common sibling factor");
            overrides[sibling.Key] = new() { GlobalFactor = common };
            CheckBelt(LootFilterCatalog.Build(custom, loot, gems, mtx), 0);
            overrides[sibling.Key] = new() { GlobalFactor = 0 };
            overrides.Remove(edited.Key);
            CheckBelt(LootFilterCatalog.Build(custom, loot, gems, mtx), LootCatalogBridge.TierIndex(edited.BaseWeight)!.Value);

            foreach (string mode in new[] { "stock", "all-features" })
            {
                if (mode == "all-features")
                {
                    state.UpdateAffliction(new AfflictionConfig { Enabled = true, EnableTWWT = true, EnableCharms = true });
                    state.SetAwakenedConfig(new AwakenedDropConfig { DropsEnabled = true });
                    state.SetCosmeticsConfig(new CosmeticsPetsConfig { Drops = new CosmeticDropsConfig { Enabled = true } });
                    var sampleCurrency = loot.Items.First(i => i.Category == "currency" && i.BaseWeight > 0);
                    var sampleUnique = loot.Uniques.First(u => u.BaseWeight > 0);
                    state.SetLootConfig(new LootBalanceConfig
                    {
                        ItemWeights = new() { [sampleCurrency.Id] = 0.0001 },
                        UniqueWeights = new() { [sampleUnique.Key] = new() { GlobalFactor = 0.001 } }
                    });
                }
                var raw = LootFilterCatalog.Build(state.Current, loot, gems, mtx);
                if (mode == "all-features")
                    Check(raw.Any(r => r.Group == "mtx"), "Cosmetic rows stay present in catalog when drops are enabled");

                foreach (bool balance in new[] { true, false })
                {
                    foreach (int strictness in Enumerable.Range(0, 7))
                    {
                        var cfg = new LootFilterConfig { Strictness = strictness, Balance = balance };
                        var rows = LootFilterCatalog.Prepare(raw, cfg);
                        string generated = new LootFilterEngine(cfg, rows).Generate();
                        AuditGenerated(mode, strictness, balance, generated);
                    }
                }
                if (mode == "all-features")
                {
                    var patchCfg = new LootFilterConfig { Strictness = 2, Balance = true };
                    var patchRows = LootFilterCatalog.Prepare(raw, patchCfg);
                    string patchText = new LootFilterEngine(patchCfg, patchRows,
                        ["unique", "currency", "affliction", "awakened", "gem", "mtx"]).Generate(true);
                    AuditGenerated("patch", 2, true, patchText);
                    Check(patchText.Contains("# MTX / account unlock / ", StringComparison.Ordinal),
                        "Priority patch keeps MTX entries as comments only");
                }
            }

            Check(checkedOccurrences > 0 && distinctEmitted.Count > 1000,
                $"Expected >1000 distinct emitted BaseTypes (got {distinctEmitted.Count} across {checkedOccurrences} occurrences)");
            Check(emptyDirectives == 0, $"Found {emptyDirectives} empty BaseType directives");
            Check(invalid.Count == 0, "Invalid BaseTypes emitted: " + string.Join("; ", invalid.Take(10)));

            // Sanitizer checks against real client.db BaseItemTypes.
            const string fakeOrb = "Nonexistent Fake Orb 329";
            const string fakeQuoted = "Fake \"Quoted\" Base";
            const string fakeRuleBase = "Deleted Legacy Base";
            var dirtyCfg = new LootFilterConfig
            {
                Strictness = 1,
                ExtraBases = new() { ["currency"] = [fakeOrb, "", "   ", fakeQuoted, "Chaos Orb"] },
                Rules =
                [
                    new("BadCustomRule", true, true, 0, [new("BaseType", "==", fakeRuleBase)]),
                    new("MixedBadCustomRule", true, false, 0, [new("BaseType", "==", "Chaos Orb"), new("BaseType", "==", fakeOrb)]),
                    new("GoodCustomRule", true, true, 0, [new("BaseType", "==", "Divine Orb")])
                ]
            };
            var stockRaw = LootFilterCatalog.Build(state.Current, loot, gems, mtx);
            var dirtyRows = LootFilterCatalog.Prepare(stockRaw, dirtyCfg);
            string sanitized = new LootFilterEngine(dirtyCfg, dirtyRows).Generate();
            LootFilterEngine.Validate(sanitized);
            var (sanitizedNames, _, sanitizedEmpty) = ParseEmittedBaseTypes(sanitized);
            Check(sanitizedEmpty == 0, "Sanitizer produces zero empty BaseType directives");
            Check(sanitizedNames.All(valid.Contains), "Sanitizer drops all unknown BaseTypes from ExtraBases and custom rules");
            Check(sanitizedNames.Contains("Chaos Orb") && sanitizedNames.Contains("Divine Orb"),
                "Sanitizer keeps valid BaseTypes beside rejected entries");
            Check(!sanitized.Contains(fakeOrb, StringComparison.Ordinal)
                && !sanitized.Contains(fakeRuleBase, StringComparison.Ordinal)
                && !sanitized.Contains("BadCustomRule", StringComparison.Ordinal)
                && !sanitized.Contains("MixedBadCustomRule", StringComparison.Ordinal)
                && sanitized.Contains("GoodCustomRule", StringComparison.Ordinal),
                "Sanitizer skips invalid custom rules completely instead of broadening them");

            // All-invalid group chunk produces no empty Show/Hide or BaseType block and patches safely.
            FilterRow[] onlyInvalid =
            [
                new("bad1", fakeOrb, fakeOrb, "currency", 1, 0, true, false, "currency"),
                new("bad2", fakeRuleBase, fakeRuleBase, "currency", 1, 1, true, false, "currency")
            ];
            string emptyPatch = new LootFilterEngine(new(), onlyInvalid, ["currency"]).Generate(true);
            var (emptyPatchNames, emptyPatchDirs, emptyPatchEmpty) = ParseEmittedBaseTypes(emptyPatch);
            Check(emptyPatchNames.Count == 0 && emptyPatchDirs == 0 && emptyPatchEmpty == 0
                && !emptyPatch.Contains("\nShow\n", StringComparison.Ordinal) && !emptyPatch.Contains("\nHide\n", StringComparison.Ordinal),
                "All-invalid priority group emits no broken Show/Hide or BaseType blocks");
            const string body = "# Original\r\nShow\r\n    Class \"Currency\"\r\n    DisableDropSound\r\n";
            Check(LootFilterEngine.Patch(body, emptyPatch) == emptyPatch + body,
                "Empty sanitized priority block patches third-party filter intact");

            // Mixed direct catalog chunk retains valid member and drops invalid member.
            FilterRow[] mixedChunk =
            [
                new("bad", fakeOrb, fakeOrb, "currency", 1, 0, true, false, "currency"),
                new("good", "Exalted Orb", "Exalted Orb", "currency", 1, 0, true, false, "currency")
            ];
            string mixedText = new LootFilterEngine(new(), mixedChunk, ["currency"]).Generate(true);
            LootFilterEngine.Validate(mixedText);
            var (mixedNames, mixedDirs, mixedEmpty) = ParseEmittedBaseTypes(mixedText);
            Check(mixedDirs == 1 && mixedEmpty == 0 && mixedNames.SequenceEqual(["Exalted Orb"]),
                "Mixed direct catalog chunk drops invalid base while keeping valid sibling");

            // Synthetic check ensures nonexistent ExtraBase falls through Evaluate to Default.
            var evalResult = JsonSerializer.SerializeToElement(
                new LootFilterEngine(dirtyCfg, dirtyRows).Evaluate(
                    new FilterDrop(fakeOrb, "Stackable Currency", "Normal", 83, 83, 1, 0, 0, 0, false, false, false, 1, 0)));
            Check(evalResult.GetProperty("Reason").GetString() == "default",
                "Evaluate ignores sanitized nonexistent BaseType entries");
            Console.WriteLine($"[OK] Loot filter BaseType audit: {distinctEmitted.Count} distinct / {checkedOccurrences} occurrences against {valid.Count} client.db BaseItemTypes (0 invalid, 0 empty).");
        }
        finally
        {
            state.UpdateAffliction(origAff);
            state.SetAwakenedConfig(origAwk);
            state.SetCosmeticsConfig(origCos);
            state.SetLootConfig(origLoot);
        }
    }

    static async Task FilterChecks(string web)
    {
        var html=File.ReadAllText(Path.Combine(web,"index.html"));
        Check(html.Split("data-page=\"").Length - 1 == 15 && html.Contains("tabBtnTrees") && html.Contains("conSubBtnBuilder") && html.Contains("panelLootFilter")
            && !html.Contains("tabBtnPatchnotes") && !html.Contains("panelPatchnotes"),"15 admin pages with nested loot filter");
        foreach (var category in new[] { "unique", "currency", "card", "scarab" })
        {
            FilterRow Weighted(double factor) => LootFilterCatalog.Weighted("id", "Item", "Item", category, category=="unique" ? .42 : 50,
                new() { UniqueWeights = new() { ["id"] = new() { GlobalFactor = factor } }, ItemWeights = new() { ["id"] = factor } });
            var stock = Weighted(1);
            var up = Weighted(.0001);
            var down = Weighted(1000);
            var off = Weighted(0);
            Check(!stock.TierShifted && up.TierShifted && up.BaseTier == stock.Auto && up.EffectiveTier == 0
                && down.TierShifted && down.EffectiveTier > stock.Auto && down.Auto <= 6 && off.TierShifted && off.Auto == 11,
                "Bidirectional and disabled filter tiers for " + category);
            if (category=="unique") Check(stock.Auto == 5 && down.Auto == 6, "Unique tiers match drop card");
        }
        // Real-scale currency weights: Mirror (0.001x8) and Lock (0.005x8) stay in S Tier (T0),
        // Fracturing Orb (0.06x4) crosses 0.1 into A Tier (T1), Divine Orb (0.85x2.5) stays in A Tier (T1).
        var liveCurrencyCfg = new LootBalanceConfig
        {
            ItemWeights = new()
            {
                ["mirror"] = 8,
                ["lock"] = 8,
                ["fracture"] = 4,
                ["divine"] = 2.5,
            }
        };
        var liveMirror = LootFilterCatalog.Weighted("mirror", "Mirror of Kalandra", "Mirror of Kalandra", "currency", 0.001, liveCurrencyCfg);
        var liveLock = LootFilterCatalog.Weighted("lock", "Hinekora's Lock", "Hinekora's Lock", "currency", 0.005, liveCurrencyCfg);
        var liveFracture = LootFilterCatalog.Weighted("fracture", "Fracturing Orb", "Fracturing Orb", "currency", 0.06, liveCurrencyCfg);
        var liveDivine = LootFilterCatalog.Weighted("divine", "Divine Orb", "Divine Orb", "currency", 0.85, liveCurrencyCfg);
        Check(liveMirror.EffectiveTier == 0 && !liveMirror.TierShifted, "Mirror x8 stays in S Tier (T0)");
        Check(liveLock.EffectiveTier == 0 && !liveLock.TierShifted, "Hinekora's Lock x8 stays in S Tier (T0)");
        Check(liveFracture.EffectiveTier == 1 && liveFracture.TierShifted, "Fracturing Orb x4 shifts T0 -> T1");
        Check(liveDivine.EffectiveTier == 1 && !liveDivine.TierShifted, "Divine Orb x2.5 stays in A Tier (T1)");
        var liveMirror200 = LootFilterCatalog.Weighted("mirror", "Mirror of Kalandra", "Mirror of Kalandra", "currency", 0.001,
            new() { ItemWeights = new() { ["mirror"] = 200 } });
        Check(liveMirror200.EffectiveTier == 1 && liveMirror200.TierShifted, "Mirror x200 crosses 0.1 and shifts T0 -> T1");
        // Empty tiers must never emit empty Show/Hide blocks in generated .filter output.
        var noSFilter = new LootFilterEngine(new(), [new("div", "Divine Orb", "Divine Orb", "currency", 0.85, 1)]).Generate();
        Check(!noSFilter.Contains("# currency:0") && !noSFilter.Contains("BaseType == \n"), "No empty blocks emitted for empty S Tier");
        var boosted = new LootBalanceConfig { UniqueWeights = new() { ["id"] = new() { GlobalFactor = .1, MonsterKillFactor = 0 } },
            TierBoosts = new() { RareUniques = new(1, .1) } };
        var weightedUnique = LootFilterCatalog.Weighted("id", "Item", "Item", "unique", .42, boosted);
        Check(weightedUnique.Auto == LootCatalogBridge.TierIndex(.42 * .1 * .1), "Unique card and filter share global and tier boost factors");
        var cfg=new LootBalanceConfig {ItemWeights=new(){["orb"]=.0001},UniqueWeights=new(){["belt"]=new(){GlobalFactor=.001}}};
        FilterRow Orb(LootBalanceConfig c)=>LootFilterCatalog.Weighted("orb","Chaos Orb","Chaos Orb","currency",500,c);
        FilterRow Belt(LootBalanceConfig c)=>LootFilterCatalog.Weighted("belt","Example","Heavy Belt","unique",10,c);
        Check(LootFilterCatalog.BaseWeight(75,83)==1 && LootFilterCatalog.BaseWeight(60,83)==.20,"T16 base bands");
        Check(Orb(cfg).Auto<Orb(new()).Auto && Orb(cfg).Weight==.05,"Currency adjustment");
        Check(Belt(cfg).Auto<Belt(new()).Auto && Belt(cfg).Weight==.01,"Unique adjustment");
        List<FilterRow> Rows()=>[Orb(cfg),Belt(cfg),new("scroll","Scroll of Wisdom","Scroll of Wisdom","currency",900,4),
            ..new[]{"Mirror of Kalandra","Divine Orb","Orb of Transmutation","Chromatic Orb","Orb of Augmentation","Orb of Alchemy","Orb of Alteration","Portal Scroll"}
                .Select(x=>new FilterRow(x,x,x,"currency",1,2)),new("ring","Iron Ring","Iron Ring","base",1,4)];
        var drop=new FilterDrop("Chaos Orb","Stackable Currency","Normal",83,83,1,0,0,0,false,false,false,1,0);
        Task<List<FilterDrop>> Sample(FilterRequest _) => Task.FromResult<List<FilterDrop>>([drop,drop with {BaseType="Scroll of Wisdom"}]);
        foreach (var theme in Enumerable.Range(0,6))
            foreach (var level in Enumerable.Range(0,7))
            {
                string result=new LootFilterEngine(new(){Theme=theme,Strictness=level},Rows()).Generate();
                LootFilterEngine.Validate(result);
                Check(result.Contains("BaseType == \"Chaos Orb\"") && result.Contains(FilterStyle.Themes[theme]),"Theme and strictness");
            }
        FilterRule hide=new("First",true,false,2,[new("Class","==","Stackable Currency"),new("AreaLevel",">=","80")]);
        var show=hide with {Name="Second",Show=true};
        JsonElement Match(params FilterRule[] rules)=>JsonSerializer.SerializeToElement(new LootFilterEngine(new(){Rules=rules},Rows()).Evaluate(drop));
        var hit=Match(hide,show);
        Check(!hit.GetProperty("Show").GetBoolean() && hit.GetProperty("Name").GetString()=="First","First hide wins");
        Check(Match(hide with {Enabled=false},show).GetProperty("Name").GetString()=="Second","Disabled rule skipped");
        string block=new LootFilterEngine(new(),Rows(),["currency"]).Generate(true);
        string input="# Original\r\nShow\r\n    Class \"Currency\"\r\n    DisableDropSound\r\n";
        string patched=LootFilterEngine.Patch(input,block);
        Check(patched==block+input && LootFilterEngine.Patch(patched,block)==patched,"Patch preserves body");
        string next=new LootFilterEngine(new(),Rows(),["unique"]).Generate(true);
        Check(LootFilterEngine.Patch(patched,next)==next+input,"Replace priority block");
        foreach (var bad in new[]{"Show\nHide","Show\n SetFontSize 46","Show\n SetTextColor 256 0 0","Hide\n BaseType \"oops","Show\n ItemLevel >> 3"})
        {
            try { LootFilterEngine.Validate(bad); Check(false,"Malformed filter"); }
            catch(InvalidDataException){Check(true,"Rejected");}
        }
        var personal=new LootFilterConfig {Temporary=true,Overrides={["orb"]=1},Visibility={["currency:1"]=false}};
        var personalText=new LootFilterEngine(personal,Rows()).Generate();
        Check(personalText.Contains("currency:1 (manual)\nHide") && personalText.Contains(" Temp"),"Personal settings");
        Check(LootFilterCatalog.Prepare(Rows(),new(){Balance=false}).All(r=>!r.Changed),"Ignore balance");
        using var listener=new System.Net.HttpListener();
        int port=Random.Shared.Next(32000,47000);
        string url=$"http://localhost:{port}/";
        listener.Prefixes.Add(url);
        listener.Start();
        using var http=new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler{UseProxy=false}){Timeout=TimeSpan.FromSeconds(8)};
        foreach(var op in new[]{"save","reset","install","generate","simulate","patch"})
        {
            var task=http.PostAsync(url+"api/filter/"+op,new System.Net.Http.StringContent("{}",System.Text.Encoding.UTF8,"application/json"));
            var ctx=await listener.GetContextAsync().WaitAsync(http.Timeout);
            await WebEditorServer.ServeFilter(ctx,Rows,Sample);
            using var res=await task;
            string body=await res.Content.ReadAsStringAsync();
            Check(op switch {
                "generate"=>res.IsSuccessStatusCode && body.Contains("Chaos Orb"),
                "simulate"=>res.IsSuccessStatusCode && body.Contains("\"show\":false"),
                "patch"=>res.IsSuccessStatusCode && body.Contains("Priority Block"),
                _=>(int)res.StatusCode==403
            },"Guest /"+op);
        }
        if(Environment.GetEnvironmentVariable("BS_FILTER_BROWSER")=="1")
            await BrowserCheck(web,port,Rows(),Sample);
    }

    static async Task BrowserCheck(string web,int port,List<FilterRow> initial,Func<FilterRequest,Task<List<FilterDrop>>> sample)
    {
        using var server=new System.Net.HttpListener();
        foreach(int p in new[]{port+1,port+2})server.Prefixes.Add($"http://localhost:{p}/");
        server.Start();
        using var process=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("node"){
            ArgumentList={Path.Combine(web,"../Tools/verify-filter-browser.js"),(port+1).ToString()},UseShellExecute=false
        })!;
        var current = initial;
        var exit=process.WaitForExitAsync();
        while(!exit.IsCompleted)
        {
            var pending=server.GetContextAsync();
            if(await Task.WhenAny(pending,exit)==exit)break;
            var ctx=await pending;
            bool guest=ctx.Request.Url!.Port==port+2;
            string path=ctx.Request.Url.AbsolutePath;
            if (path == "/fixture/weights")
            {
                current = ctx.Request.QueryString["mode"] == "off"
                    ? initial.Select(r => r.Id == "orb" ? r with { Weight = 0, Auto = FilterRow.Off } : r).ToList()
                    : initial;
                ctx.Response.Close();
                continue;
            }
            if(path.StartsWith("/api/filter/"))
            {
                await WebEditorServer.ServeFilter(ctx,()=>current,sample);
                continue;
            }
            string content=path=="/api/portal/summary"?"{\"portal\":{}}":"{}";
            ctx.Response.ContentType="application/json";
            if(path=="/")path=guest?"/portal.html":"/index.html";
            if(System.Text.RegularExpressions.Regex.IsMatch(path,@"^/(js/)?[\w-]+\.(html|css|js)$") && File.Exists(Path.Combine(web,path[1..])))
            {
                content=File.ReadAllText(Path.Combine(web,path[1..]));
                ctx.Response.ContentType=Path.GetExtension(path) switch {".html"=>"text/html",".css"=>"text/css",_=>"text/javascript"}+"; charset=utf-8";
                // Keep unrelated startup requests off the isolated fixture.
                content=content.Replace("initApp();</script>","checkAuthStatus=async()=>({authorized:true});loadGems=loadPresetsForScope=()=>{};initApp();</script>")
                    .Replace("let activeTab = 'patchnotes'","let activeTab = 'filter'");
            }
            ctx.Response.Close(System.Text.Encoding.UTF8.GetBytes(content),false);
        }
        Check(process.ExitCode==0,"Chrome filter checks");
    }

    static void GuestCollection(string mod, BalanceStudioState state)
    {
        string portal = File.ReadAllText(Path.Combine(mod, "Web/js/portal.js"));
        string tabs = portal[portal.IndexOf("function portalTabs(", StringComparison.Ordinal)..portal.IndexOf("function renderTabs(", StringComparison.Ordinal)];
        Check(tabs.Split("['").Length - 1 == 9 && tabs.Contains("['trees',") && tabs.Contains("['labyrinth',") && tabs.Contains("['filter',") && tabs.Contains("['cosmetics', d.tabCosmetics]") && tabs.Contains("['dropfeed', d.tabDropFeed]") && tabs.Contains("['deaths', d.tabDeaths]") &&
            portal.Contains("let activeTab = 'patchnotes'") && portal.Contains("portalTabs(lang).map") &&
            portal.Contains("event.code !== 'KeyK'"), "Guest navigation and Ctrl+K");
        string server = File.ReadAllText(Path.Combine(mod, "Server/WebEditorServer.cs"));
        string guest = server[server.IndexOf("async Task HandlePortalOnlyRequestAsync(", StringComparison.Ordinal)..server.IndexOf("async Task HandleRequestAsync(", StringComparison.Ordinal)];
        int guard = guest.IndexOf("!string.Equals(method, \"GET\"", StringComparison.Ordinal);
        Check(guard >= 0 && guest.IndexOf("/api/portal/cosmetics/accounts", StringComparison.Ordinal) > guard &&
            guest.IndexOf("/api/portal/cosmetics/tracker", StringComparison.Ordinal) > guard &&
            !guest.Contains("/api/cosmetics/") && !guest.Contains("TryHandleCosmeticsApiAsync") &&
            !guest.Contains("/action") && !guest.Contains("/save") && !guest.Contains("/reset"), "Guest MTX GET only");

        // Exercise legacy saves in the isolated verification directory.
        Directory.CreateDirectory("fixture/studio/Data");
        File.Copy(Path.Combine(mod, "Data/cosmetics.json"), "fixture/studio/Data/cosmetics.json");
        using var engine = new CosmeticsDropsEngine(state, "fixture/studio", _ => { });
        string legacy = "data/mods/cosmeticdrops/saves";
        Directory.CreateDirectory(legacy);
        File.WriteAllText(Path.Combine(legacy, "Guest.json"), """{"cosmetics":[123],"hideouts":[5]}""");
        var saved = engine.ReadPortalCollection("Guest");
        Check(saved.Cosmetics.Contains(123) && saved.Hideouts.Contains(5) &&
            !File.Exists("data/mods/balance-studio-cosmetics/saves/Guest.json"), "Guest read does not migrate saves");
        engine.ReadPortalCollection("Absent");
        Check(!engine.ListSavedAccounts().Contains("Absent"), "No phantom guest accounts");
    }

    static async Task PassiveTreesHttp(HttpClient http, WebEditorServer editor, BalanceStudioState state)
    {
        using var engine = new PassiveTreesEngine(state, Console.WriteLine);
        async Task<JsonElement> Request(string route, object? body = null, int port = 7075, int status = 200)
        {
            string url = $"http://127.0.0.2:{port}/api/trees/{route}";
            using var response = body is null ? await http.GetAsync(url) : await http.PostAsync(url,
                new StringContent(JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json"));
            string text = await response.Content.ReadAsStringAsync();
            Check((int)response.StatusCode == status, $"{route} HTTP {response.StatusCode}: {text[..Math.Min(200, text.Length)]}");
            var json = JsonSerializer.Deserialize<JsonElement>(text);
            Check(json.GetProperty("ok").GetBoolean() == (status == 200), "Tree endpoint status " + route);
            return json;
        }
        var character = await Request("graph?tree=character");
        var atlas = await Request("graph?tree=atlas");
        foreach (var graph in new[] { character, atlas })
        {
            var guest = await Request("graph?tree=" + graph.GetProperty("tree").GetString(), port: 7076);
            Check(guest.GetProperty("nodes").GetArrayLength() == graph.GetProperty("nodes").GetArrayLength() &&
                graph.GetProperty("edges").GetArrayLength() > 900, "Public graph on both ports");
        }
        Check((await Request("stats/search?q=base_maximum_life&limit=1")).GetProperty("stats")[0]
            .GetProperty("statId").GetString() == "base_maximum_life", "Admin stat search");
        await Request("stats/search?q=life", port: 7076, status: 403);
        await Request("graph?tree=phrecia", status: 400);
        await Request("graph?tree=brequel", status: 400);
        await Request("config");
        var node = character.GetProperty("nodes").EnumerateArray().First(n => n.GetProperty("vanillaStats").GetArrayLength() > 0);
        int graphId = node.GetProperty("graphId").GetInt32();
        var target = new { tree = "character", graphId };
        var save = new { target.tree, graphId, stats = new[] { new { statId = "base_maximum_life", value = 42 } } };
        long version = state.Version;
        foreach (string path in new[] { "node/save", "node/reset", "mastery/save", "mastery/reset", "reset" })
            await Request(path, save, 7076, 403);
        var failure = await Request("node/save?lang=en", new { target.tree, graphId, stats = new[] { new { statId = "unknown_stat_xyz", value = 1 } } }, status: 400);
        Check(failure.GetProperty("code").GetString() == "unknown_stat" &&
            !failure.GetProperty("error").GetString()!.Any(c => c is >= '\u0400' and <= '\u04ff'), "Unknown stat rejected in English");
        await Request("node/save", new { target.tree, graphId, stats = Array.Empty<object>() }, status: 400);
        await Request("node/save", new { target.tree, graphId = -1, zeroed = true }, status: 400);
        await Request("node/save", new { target.tree, graphId, zeroed = true,
            stats = new[] { new { statId = "BASE_MAXIMUM_LIFE", value = 42 } } }, status: 400);
        Check(state.Version == version, "Invalid or guest mutations do not save");
        await Request("node/save", save);
        var config = await Request("config", port: 7076);
        Check(config.GetProperty("config").GetProperty("characterNodes").GetProperty(graphId.ToString()).GetProperty("stats")[0]
            .GetProperty("value").GetInt32() == 42 && JsonElement.DeepEquals(node.GetProperty("vanillaStats"),
                config.GetProperty("vanilla").GetProperty("characterNodes").GetProperty(graphId.ToString())), "Current and original stats");
        Check(editor.Revisions.ListSummaries().First() is { Section: "trees", Reason: "node_save" }, "Automatic tree revision");
        JsonElement Summary() => JsonSerializer.SerializeToElement(editor.BuildPortalSummary(null), JsonSerializerOptions.Web);
        Check(Summary().GetProperty("trees").GetProperty("characterNodes").GetInt32() == 1, "Active portal summary");
        await Request("node/reset", target);
        Check(state.Current.EffectiveTrees.IsEmpty && !Summary().TryGetProperty("trees", out _), "No empty portal section");
        uint hash = character.GetProperty("masteryEffects")[0].GetProperty("hash").GetUInt32();
        await Request("mastery/save", new { hash, zeroed = true });
        Check(state.Current.EffectiveTrees.MasteryEffects[hash].Zeroed, "Mastery HTTP zero");
        await Request("mastery/reset", new { hash });
        Check(state.Current.EffectiveTrees.IsEmpty, "Mastery HTTP reset");
        await Request("node/save", new { tree = "atlas", graphId = atlas.GetProperty("nodes")[0].GetProperty("graphId").GetInt32(), zeroed = true });
        await Request("mastery/save", new { hash, save.stats });
        await Request("reset", new { tree = "character" });
        Check(state.Current.EffectiveTrees is { Count: 1, AtlasNodes.Count: 1 }, "Character reset includes mastery only");
        await Request("reset", new { tree = "all" });
        Check(state.Current.EffectiveTrees.IsEmpty, "All trees reset");
        var catalog = PassiveTreesCatalogBridge.Shared;
        var sample = catalog.Character.ById.Values.First(n => n.Kind == "normal" && !n.IsExpansion && !n.IsProxy &&
            !n.IsJustIcon && n.VanillaStats is [{ Value: > 0 }]);
        var map = catalog.Atlas.ById.Values.First(n => n.Kind == "normal" && !n.IsJustIcon);
        var mastery = catalog.Character.ById.Values.First(n => n.MasteryGroup is int g && catalog.Character.ByHash[hash].GroupIds.Contains(g));
        int neighbor = catalog.Character.Edges.First(e => e.Contains(sample.GraphId)).Single(id => id != sample.GraphId);
        CharacterSaves.Write("PlayedHero", new CharacterSaves.Save([], Passives: [(ushort)sample.GraphId, (ushort)neighbor, (ushort)mastery.GraphId],
            MasteryEffects: new() { [(ushort)mastery.GraphId] = (ushort)hash }, AtlasPassivePresets: [[], [(ushort)map.GraphId]]));
        foreach (int port in new[] { 7075, 7076 })
        {
            var rows = (await Request("characters", port: port)).GetProperty("characters").EnumerateArray();
            Check(rows.Any(r => r.GetProperty("name").GetString() == "PlayedHero" && r.EnumerateObject().Count() == 6), "Public character fields");
            var overlay = await Request("character-overlay?account=DualAcc&name=PlayedHero", port: port);
            Check(overlay.GetProperty("characterNodes").GetArrayLength() == 3 &&
                overlay.GetProperty("masteryEffects")[0].GetUInt32() == hash &&
                overlay.GetProperty("atlasNodes")[0].GetInt32() == map.GraphId, "Saved build and active Atlas preset");
            await Request("character-overlay?account=Other&name=PlayedHero", port: port, status: 404);
        }
        var bulk = new { preview = true, tree = "character", kind = "normal", query = "#" + sample.GraphId,
            operation = "multiply", value = 2m, rounding = "nearest", statId = sample.VanillaStats[0].StatId, previewToken = "" };
        await Request("bulk", bulk, 7076, 403);
        await Request("import", bulk, 7076, 403);
        await Request("bulk", bulk with { preview = false }, status: 409);
        async Task<JsonElement> Apply(string route, object request)
        {
            long beforeVersion = state.Version;
            var top = editor.Revisions.ListSummaries().First().Id;
            var dry = await Request(route, request);
            Check(state.Version == beforeVersion && editor.Revisions.ListSummaries().First().Id == top &&
                dry.GetProperty("affectedCount").GetInt32() > 0 && dry.GetProperty("examples").GetArrayLength() > 0,
                "Preview does not write or record history");
            var body = JsonSerializer.SerializeToNode(request)!;
            body["preview"] = false;
            body["previewToken"] = dry.GetProperty("previewToken").GetString();
            var response = await Request(route, body);
            var history = editor.Revisions.ListSummaries();
            Check(state.Version == beforeVersion + 1 && history.First().Reason == route && history.Skip(1).First().Id == top &&
                JsonElement.DeepEquals(response.GetProperty("config"), dry.GetProperty("config")), "Exactly one revision per apply");
            return response;
        }
        var token = (await Request("bulk", bulk)).GetProperty("previewToken").GetString()!;
        await Request("bulk", bulk with { preview = false, value = 3, previewToken = token }, status: 409);
        await Request("bulk", bulk with { value = decimal.MaxValue }, status: 400);
        var atlasTarget = catalog.Atlas.ById.Values.First(n => n.Kind == "notable" && n.AtlasGroup.HasValue && n.VanillaStats.Length > 0);
        var filtered = await Request("bulk", new { preview = true, tree = "atlas", kind = "notable",
            atlasGroup = atlasTarget.AtlasGroup, operation = "zero" });
        Check(filtered.GetProperty("affectedCount").GetInt32() == catalog.Atlas.ById.Values.Count(n =>
            n.Kind == "notable" && n.AtlasGroup == atlasTarget.AtlasGroup && n.VanillaStats.Length > 0 && !n.IsJustIcon && !n.IsProxy),
            "Atlas center category inherited by local passives");
        var scaled = await Apply("bulk", bulk);
        await Request("bulk", bulk with { preview = false, previewToken = token }, status: 409);
        Check(scaled.GetProperty("affectedCount").GetInt32() == 1 &&
            state.Current.EffectiveTrees.CharacterNodes[sample.GraphId].Stats[0].Value == sample.VanillaStats[0].Value * 2, "Bulk scale");
        await Apply("bulk", new { bulk.preview, bulk.tree, bulk.query, operation = "addStat", addStatId = "base_maximum_life", value = 15 });
        Check(state.Current.EffectiveTrees.CharacterNodes[sample.GraphId].Stats.Last().Value == 15, "Bulk stat addition");
        await Apply("bulk", bulk with { operation = "add", value = -1 });
        await Apply("bulk", bulk with { operation = "zero" });
        Check(state.Current.EffectiveTrees.CharacterNodes[sample.GraphId].Zeroed, "Bulk zero");
        await Apply("bulk", bulk with { operation = "reset" });
        Check(state.Current.EffectiveTrees.IsEmpty, "Bulk reset");
        await Request("import", new { preview = true, mode = "replace", config = new { } }, status: 400);
        await Request("import", new { preview = true, mode = "merge", config = new { unknown = 1 } }, status: 400);
        var patch = new PassiveTreesConfig { MasteryEffects = new() { [hash] = new() { Zeroed = true } } };
        var import = new { preview = true, mode = "replace", config = patch };
        await Apply("import", import);
        var overlayAfter = await Request("character-overlay?account=DualAcc&name=PlayedHero", port: 7076);
        Check(overlayAfter.GetProperty("modifiedOverlapCount").GetInt32() == 1, "Mastery overlap");
        await Apply("import", new { preview = true, mode = "merge", config = scaled.GetProperty("config") });
        Check(state.Current.EffectiveTrees.Count == 2, "Merge keeps existing effects");
        await Apply("import", import);
        Check(state.Current.EffectiveTrees.Count == 1, "Replace removes omitted edits");
        await Request("import", import with { config = new PassiveTreesConfig
            { CharacterNodes = new() { [sample.GraphId] = new() { Stats = [new("invalid_stat_id", 5)] } } } }, status: 400);
        await Request("reset", new { tree = "all" });
        foreach (int port in new[] { 7075, 7076 })
        {
            Check((await Request("graph?tree=breach", port: port)).GetProperty("nodes").GetArrayLength() == 98 &&
                (await Request("config", port: port)).GetProperty("breach").GetProperty("breachBranches").GetArrayLength() == 4,
                "Public Breach graph/config");
        }
        var breach = new { tree = "breach", graphId = catalog.Breach.ById.Keys.First(), zeroed = true };
        var settings = new { globalNodePowerMultiplier = 2, branchPointCaps = new Dictionary<int, int> { [1] = 11 } };
        foreach (var route in new[] { "node/save", "node/reset", "reset", "bulk", "import", "breach/save" })
            await Request(route, breach, 7076, 403);
        await Request("breach/save", settings);
        Check(editor.Revisions.ListSummaries().First().Reason == "breach_save" &&
            Summary().GetProperty("trees").GetProperty("breach").GetInt32() == 2, "Breach revision and summary");
        await Request("node/save", breach);
        Check(state.Current.EffectiveBreachTree.NodeOverrides[breach.graphId].Zeroed, "Breach node save");
        await Request("node/reset", breach);
        Check(state.Current.EffectiveBreachTree.NodeOverrides.Count == 0, "Breach node reset");
        await Apply("bulk", new { preview = true, tree = "breach", operation = "multiply", value = 2 });
        var activeBreach = state.Current.EffectiveBreachTree;
        foreach (var (key, value) in activeBreach.NodeOverrides)
            foreach (var stat in catalog.Breach.ById[key].VanillaStats.Where(s => s.IsBooleanEnabler || s.IsLockoutStat))
                Check(value.Stats.Contains(new(stat.StatId, stat.Value)), "Protected Breach bulk stats");
        await Request("reset", breach);
        Check(state.Current.EffectiveTrees.IsEmpty, "Reset Breach");
        await Apply("import", new { preview = true, mode = "replace", config = new { breach = activeBreach } });
        Check(state.Current.EffectiveBreachTree.Count == activeBreach.Count, "Breach import");
        await Request("reset", new { tree = "all" });
        Check(state.Current.EffectiveTrees.IsEmpty, "All includes Breach");
        Console.WriteLine("[OK] Breach HTTP graph, config, revisions, node, bulk, import, reset and 403.");
        Console.WriteLine("[OK] Passive trees HTTP 7075/7076, revisions, validation and guest restrictions.");
    }

    static void BreachTreeChecks(string root)
    {
        int start = _count;
        var vanilla = BuiltInLeagueProfiles.Find("vanilla")!.Build();
        var state = new BalanceStudioState(Console.WriteLine);
        var history = new RevisionHistoryService(state, new AccessControl(Console.WriteLine), Console.WriteLine, "breach-history");
        state.ApplyProfile(vanilla, history);
        foreach (var json in new[] { "null", "{}", """{"breach":null}""",
            """{"breach":{"branchPointCaps":null,"nodeOverrides":null,"rewardTuning":null}}""" })
        {
            var cfg = BalanceStudioState.NormalizeTrees(JsonSerializer.Deserialize<PassiveTreesConfig>(json, JsonSerializerOptions.Web));
            Check(cfg.Breach.IsEmpty && cfg.IsEmpty && !cfg.Breach.RewardTuning.Enabled, "Breach legacy and null");
        }
        var clamped = BalanceStudioState.NormalizeTrees(JsonSerializer.Deserialize<PassiveTreesConfig>(
            """{"breach":{"branchPointCaps":{"0":80,"1":-4,"9":7},"globalNodePowerMultiplier":20,"rewardTuning":{"rareMinAffixes":2,"rareMaxAffixTier":30,"extraDivineRerolls":40,"rareToUniqueUpgradeChancePct":999,"foulbornChanceOverridePct":-2}}}""",
            JsonSerializerOptions.Web)).Breach;
        Check(clamped.BranchPointCaps.Count == 2 && clamped.BranchPointCaps[0] == 39 && clamped.BranchPointCaps[1] == 0 &&
            clamped.GlobalNodePowerMultiplier == 10 && clamped.RewardTuning is { RareMinAffixes: 4, RareMaxAffixTier: 10,
                ExtraDivineRerolls: 10, RareToUniqueUpgradeChancePct: 100, FoulbornChanceOverridePct: -1 }, "Breach clamps");
        var notes = new PatchNotes(false, "Test", 1, "");
        notes.Build(vanilla, new());
        Check(vanilla.EffectiveBreachTree.IsEmpty && notes.Sections.Count == 0 && RevisionHistoryService.CountActiveEdits(vanilla) == 0,
            "Breach neutral profile");
        var graph = PassiveTreesCatalogBridge.Shared.Breach;
        Check(graph.ById.Count == 98 && graph.Branches.Select(b => b.NodeCount).SequenceEqual([39,11,40,8]) &&
            graph.Edges.All(e => graph.ById[e[0]].BreachBranch == graph.ById[e[1]].BreachBranch) &&
            graph.Branches.Select(b => graph.Edges.Count(e => graph.ById[e[0]].BreachBranch == b.Index)).SequenceEqual([37,10,38,7]),
            "Breach graph and edges");
        var api = System.Reflection.Assembly.LoadFrom(Path.Combine(root, "Modules/Core/Content/Breach/bin/breach.dll"))
            .GetType("GameServer.Modules.Breach.BreachGenesisTree")!;
        api.GetMethod("LoadGameData")!.Invoke(null, null);
        object Node(int id) => api.GetMethod("FindNode")!.Invoke(null, [(ushort)id])!;
        foreach (var n in graph.ById.Values)
        {
            var node = Node(n.GraphId);
            var values = (IReadOnlyList<(uint, int)>)node.GetType().GetProperty("Stats")!.GetValue(node)!;
            Check(double.IsFinite(n.X) && double.IsFinite(n.Y) && values.SequenceEqual(n.VanillaStats.Select(s => (s.Key, s.Value))) &&
                n.VanillaStats.All(s => !s.Text.Contains('_') && GameServer.Core.ClientTables.Table("Stats")[(int)s.Key - 1].Text("Id") == s.StatId),
                $"Breach position, description and index + 1 #{n.GraphId}");
        }
        const string owner = "breach-check";
        var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false), new HashSet<string> { owner });
        var player = new Player(new AreaLayout(1, "1_1_2", 50, 50, 1, 1, (_, _) => true, []), 2, 2)
            { Instance = new(), LeagueModule = league, ModuleWindow = "breach-tree" };
        var baseType = Program.Items.All.First(b => b.Name == "Iron Ring" && ItemCrafter.Craftable(Program.Items, b));
        var rare = ItemCatalog.Create(baseType) with { ItemLevel = 84, Rarity = ItemRarity.Rare, Identified = true };
        var points = api.GetProperty("PointsHook")!;
        var nodes = api.GetProperty("NodeStatsHook")!;
        Func<int, int, int, (int, int)> previous = (_, earned, cap) => (earned, cap);
        points.SetValue(null, previous);
        using var tiers = new AffixTierWindowEngine(state, Console.WriteLine);
        using var engine = new BreachTreeEngine(state, owner, tiers, Console.WriteLine);
        tiers.Register(owner);
        engine.Bind(api);
        Func<int, int, int, (int, int)> Points() => (Func<int, int, int, (int, int)>)points.GetValue(null)!;
        var sample = graph.ById.Values.First(n => n.VanillaStats is [{ Value: > 1 }]);
        var probe = Node(sample.GraphId);
        IReadOnlyList<(uint, int)>? Stats() => (IReadOnlyList<(uint, int)>?)((Delegate)nodes.GetValue(null)!).DynamicInvoke(probe);
        Check(Stats() == null && Points()(0, 3, 16) == (3, 16) && ReferenceEquals(engine.Prepare(player, rare), rare), "Neutral hooks");
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) engine.Prepare(player, rare);
        Check(GC.GetAllocatedBytesForCurrentThread() == allocated, "Breach disabled zero allocations");
        void Save(BreachTreeConfig c) => state.SetPassiveTreesConfig(new() { Breach = c });
        var config = new BreachTreeConfig { BranchPointCaps = graph.Branches.ToDictionary(b => b.Index, b => b.NodeCount),
            GlobalNodePowerMultiplier = 2, RewardTuning = new() { Enabled = true, RareMinAffixes = 6, RareMaxAffixTier = 1, ExtraDivineRerolls = 2 } };
        Save(config);
        foreach (var branch in graph.Branches)
        {
            int cap = branch.VanillaCap, max = branch.NodeCount;
            Check(Points()(branch.Index, cap, cap) == (max, max) && Points()(branch.Index, 0, cap) == (max - cap, max),
                "Breach cap independent of earned");
        }
        Check(RevisionHistoryService.CountActiveEdits(state.Current) == 6 && StudioSubsystemState.FromSnapshot(state.Current).BreachTree,
            "Breach count and compatibility");
        foreach (bool ru in new[] { false, true })
        {
            var patch = new PatchNotes(ru, "Test", 1, "");
            patch.Build(state.Current, new());
            Check(patch.Text.Contains("Foulborn") && patch.Text.Contains("Grasping Coffer") &&
                patch.Text.Any(c => c is >= 'А' and <= 'я') == ru, "Breach localized notes");
        }
        var presets = new PresetManager(state, null!, null!, null!, null!, null!, null!, null!, Console.WriteLine);
        var exported = presets.SaveFromCurrent("trees", "Breach test");
        Check(WebEditorServer.CheckImport("trees", exported.Data)?.Trees?.Breach.Count == 6, "Breach tree preset");
        var revision = history.RecordSnapshot("trees", "breach_save");
        state.ApplyProfile(vanilla, history);
        Check(Stats() == null && Points()(0, 1, 16) == (1, 16), "Vanilla removes Breach effects");
        Check(history.TryLoadRevision(revision.Id, out var saved, out _), "Breach revision");
        history.RestoreFilesToDisk(saved!);
        Check(Stats()![0].Item2 == sample.VanillaStats[0].Value * 2 && Points()(0, 16, 16) == (39, 39), "Breach rollback");
        engine.Bind(null);
        Check(ReferenceEquals(previous, points.GetValue(null)) && nodes.GetValue(null) == null, "Breach unload");
        engine.Bind(api);
        uint[] flags = [22036,22033,22052,21979,21978,21984,21990,21986,22221];
        foreach (double factor in new[] { 2.0, .5 })
        {
            Save(config with { GlobalNodePowerMultiplier = factor });
            var vector = flags.Select(k => (k, 1)).Append((21992u, -100)).ToArray();
            Check(engine.Resolve(0, vector)!.SequenceEqual(vector) && engine.Resolve(0, [(21992u, 50)])![0].Value == factor * 50,
                "Nine Boolean stats, lockout and positive mutation");
        }
        Save(config with { BranchPointCaps = new() { [0] = 2 }, NodeOverrides = new()
            { [sample.GraphId] = new() { Stats = [new(sample.VanillaStats[0].StatId, 37)] } } });
        Check(Points()(0, 1, 16) == (1, 2) && Points()(0, 16, 16) == (2, 2) && Stats()![0].Item2 == 37, "Lower cap and override");
        Save(config with { NodeOverrides = new() { [sample.GraphId] = new() { Zeroed = true } } });
        Check(Stats()!.Count == 0, "Breach zeroed");
        player.ModuleWindow = null;
        Check(ReferenceEquals(engine.Prepare(player, rare), rare), "Outside Breach");
        allocated = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) engine.Prepare(player, rare);
        Check(GC.GetAllocatedBytesForCurrentThread() == allocated, "Outside Breach zero allocations");
        player.ModuleWindow = "breach-tree";
        state.SetExcitingConfig(new() { AffixTierWindow = new() { Enabled = true, MinTier = 3, MaxTier = 5 } });
        var originalSettings = SystemSettings.Default.Values;
        Item reward;
        try
        {
            SystemSettings.Default.Replace(new Dictionary<string, double>(originalSettings)
                { ["rare_max_prefixes"] = 3, ["rare_max_suffixes"] = 3 });
            reward = GameEvents.PrepareGroundItem(player, rare);
        }
        finally { SystemSettings.Default.Replace(originalSettings); }
        var pool = Program.Rolls.Pool(baseType, reward);
        Check(reward.Mods.Count(m => m.Section == ModSection.Explicit) == 6 &&
            reward.Mods.Where(m => m.Section == ModSection.Explicit).All(m =>
                AffixTierWindowEngine.TierOfMod(pool, Program.Items.Mods.ByHash(m.Hash)!) == 1), "Tree tier window once, six affixes");
        var rng = new Random(123);
        var uniques = Game.UniquesFor(player);
        var previousDrops = Game.Drops;
        try
        {
            Game.Drops = new(Program.Items, Program.Rolls, uniques: uniques);
            Save(new() { RewardTuning = new() { Enabled = true, RareToUniqueUpgradeChancePct = 100 } });
            var upgraded = engine.Prepare(player, rare);
            Check(upgraded.Rarity == ItemRarity.Unique && upgraded.TypeHash == rare.TypeHash && upgraded.ItemLevel == rare.ItemLevel,
                "Breach eligible same-base unique");
        }
        finally { Game.Drops = previousDrops; }
        var eligible = uniques.All.Where(d => GameDataCatalog.FoulbornMods.ContainsKey(UniqueCatalog.NameKey(d.Name)))
            .Select(d => uniques.Create(d, rng)).OfType<Item>().First(i => !i.Corrupted && !i.Foulborn &&
                MutatedUniqueCatalog.FoulbornSlots(i, uniques.NameOf(i)!, Program.Items.Mods).Count > 0 &&
                AffixTierWindowEngine.IsEligibleBase(Program.Items.ByHash(i.TypeHash)!, i));
        Save(new() { RewardTuning = new() { Enabled = true, FoulbornChanceOverridePct = 100 } });
        var mutated = engine.Prepare(player, eligible);
        Save(new() { RewardTuning = new() { Enabled = true, FoulbornChanceOverridePct = 0 } });
        var restored = engine.Prepare(player, mutated);
        Check(mutated.Foulborn && !restored.Foulborn && restored.Mods.Select(m => m.Hash).SequenceEqual(eligible.Mods.Select(m => m.Hash)),
            "Foulborn 100 and 0 recover original modifiers");
        engine.Dispose();
        engine.Dispose();
        Check(ReferenceEquals(points.GetValue(null), previous) && nodes.GetValue(null) == null, "Breach hook disposal");
        points.SetValue(null, null);
        state.ApplyProfile(vanilla, history);
        Console.WriteLine($"[OK] {_count - start} BreachTreeChecks, 98 nodes, 92 edges, 0 raw IDs, 0 disabled bytes.");
    }

    static async Task PassiveTreesChecks()
    {
        int start = _count;
        var vanilla = BuiltInLeagueProfiles.Find("vanilla")!.Build();
        var legacy = vanilla with { Trees = null };
        Check(legacy.EffectiveTrees.IsEmpty && vanilla.Trees is { IsEmpty: true } &&
            RevisionHistoryService.CountActiveEdits(legacy) == 0 && !StudioSubsystemState.FromSnapshot(legacy).PassiveTrees,
            "Neutral trees on legacy snapshots and Vanilla");
        Check(JsonSerializer.Deserialize<PresetPayload>("{}")!.Trees is null, "Legacy presets omit trees");
        var notes = new PatchNotes(false, "Test", 1, "");
        notes.Build(legacy, new());
        Check(notes.Sections.Count == 0, "No neutral tree notes");
        Directory.CreateDirectory("data/mods");
        foreach (string json in new[] { "", "null", "{}", """{"characterNodes":null,"masteryEffects":null,"atlasNodes":null}""",
            """{"characterNodes":{"1":null,"2":{"stats":null},"3":{}}}""" })
        {
            File.WriteAllText(BalanceStudioState.TreesFilePath, json);
            Check(new BalanceStudioState(Console.WriteLine).Current.Trees is { IsEmpty: true }, "Empty or null trees");
        }

        var catalog = PassiveTreesCatalogBridge.Shared;
        var character = catalog.Character;
        var atlas = catalog.Atlas;
        var legacyFormatter = StatDescriptionFormatter.Load();
        Check(character.ById.Values.Any(n => n.AscendancyKey.HasValue && n.Kind == "notable") &&
            character.ById.Values.Any(n => n.DescendancyKey.HasValue), "Branch keys independent of node kind");
        Check(PassiveTreesCatalogBridge.BranchName(" ", "KingInTheMists") == "King In The Mists" &&
            PassiveTreesCatalogBridge.BranchName(null, "Wildwood_Primalist") == "Wildwood Primalist", "Branch name fallback");
        using (var document = JsonDocument.Parse(character.Json))
        {
            foreach (var (field, count) in new[] { ("ascendancies", 21), ("descendancies", 16) })
            {
                var branches = document.RootElement.GetProperty(field).EnumerateArray()
                    .ToDictionary(b => b.GetProperty("key").GetInt32(), b => b.GetProperty("name").GetString());
                Check(branches.Count == count && branches.Values.All(name => !string.IsNullOrWhiteSpace(name)) &&
                    character.ById.Values.All(n =>
                    {
                        var key = field == "ascendancies" ? n.AscendancyKey : n.DescendancyKey;
                        return key == null || branches[key.Value] == (field == "ascendancies" ? n.AscendancyName : n.DescendancyName);
                    }), field + " have complete, consistent names");
            }
        }
        string Describe(string statId, int value) => catalog.FormatStats([new(statId, value)]).Single().Text;
        Check(Describe("base_maximum_life", 42) == "+42 to maximum Life" &&
            Describe("base_chance_to_freeze_%", 75) == "75% chance to Freeze" &&
            Describe("base_chance_to_freeze_%", 100) == "Always Freeze" &&
            Describe("base_life_regeneration_rate_per_minute", 90).Contains("1.5 Life per second") &&
            Describe("map_breach_splinters_drop_as_stones_permyriad", 125).Contains("1.25%"), "Signs, ranges and scaled values");
        var pair = catalog.FormatStats([new("local_display_socketed_gems_maximum_added_fire_damage", 16),
            new("local_display_socketed_gems_minimum_added_fire_damage", 7)]);
        Check(pair.All(s => s.Text.Contains("7 to 16 Added Fire Damage")), "Compound description in reverse slot order");
        var heart = atlas.ById.Values.Single(n => n.Name == "Heart of the Grove");
        Check(heart.VanillaStats[0].Text.Contains("60%") && heart.VanillaStats[0].Text.Contains("Harvest Boss")
            && heart.VanillaStats[1].Text.Contains("10%") && heart.VanillaStats[1].Text.Contains("Crop"), "Harvest descriptions");
        var passives = new PassiveTree();
        var maps = new AtlasPassives();
        Check(character.ById.Count > 2500 && atlas.ById.Count > 900 && character.ByHash.Count > 0 &&
            atlas.ByHash.Count == 0, "Separate real trees");
        foreach (string kind in new[] { "normal", "notable", "keystone", "mastery", "jewel", "classStart", "ascendancyStart" })
            Check(character.ById.Values.Any(n => n.Kind == kind), "Character kind " + kind);
        foreach (var graph in new[] { character, atlas })
        {
            using var doc = JsonDocument.Parse(graph.Json);
            var tree = doc.RootElement.GetProperty("tree").GetString();
            Console.WriteLine($"[trees] {tree}: {graph.ById.Count} nodes, {graph.Edges.Length} edges, {graph.ByHash.Count} effects, {graph.Json.Length} bytes");
            Check(graph.Edges.All(e => e[0] < e[1] && graph.ById.ContainsKey(e[0]) && graph.ById.ContainsKey(e[1])) &&
                graph.Edges.Select(e => (e[0], e[1])).Distinct().Count() == graph.Edges.Length, "Unique undirected edges");
            var slots = graph.ById.Values.SelectMany(n => n.VanillaStats).Concat(graph.ByHash.Values.SelectMany(e => e.VanillaStats)).ToArray();
            int raw = slots.Count(s => legacyFormatter.FormatSingleStat(s.StatId, s.Value) == null);
            int now = slots.Count(s => s.Text.Contains('_'));
            Console.WriteLine($"[trees] {tree} raw IDs {raw} -> {now} / {slots.Length}, links {graph.RawEdgeCount} -> {graph.Edges.Length}, gates {graph.Gates.Length}");
            Check(now == 0, "No raw stat labels");
            foreach (var edge in graph.Edges)
            {
                var a = graph.ById[edge[0]];
                var b = graph.ById[edge[1]];
                Check(a.AscendancyKey == b.AscendancyKey && a.DescendancyKey == b.DescendancyKey &&
                    !(a.IsAtlasWormhole && b.IsAtlasWormhole) && new[] { a, b }.All(n => n.MasteryGroup == null &&
                    !n.IsExpansion && !n.IsJustIcon && !n.IsProxy), "Only local regular edges");
            }
            foreach (var node in graph.ById.Values)
            {
                ushort id = checked((ushort)node.GraphId);
                Check(double.IsFinite(node.X) && double.IsFinite(node.Y), "Finite coordinates");
                var stats = graph == character ? passives.Find(id)!.BaseStats : maps.Find(id)!.BaseStats;
                Check(stats.SequenceEqual(node.VanillaStats.Select(s => (s.Key, s.Value))), $"Key = index + 1 on {tree} {id}");
                if (graph == character)
                    Check(passives.Position(id) == (node.X, node.Y) && !passives.Find(id)!.IsAnointmentOnly, $"Tree position {id}");
            }
        }
        Check(atlas.Edges.All(edge => maps.Links[(ushort)edge[0]].Contains((ushort)edge[1])) &&
            atlas.RawEdgeCount * 2 == maps.Links.Values.Sum(neighbours => neighbours.Count) &&
            atlas.Gates.Length == 3 && atlas.Gates.All(e => e.All(id => atlas.ById[id].IsAtlasWormhole)), "Atlas links match the core");
        foreach (var e in character.ByHash.Values)
        {
            var effect = passives.FindEffect((int)e.Hash)!;
            Check(effect.Row == e.Row && effect.Hash == e.Hash && effect.BaseStats.SequenceEqual(e.VanillaStats.Select(s => (s.Key, s.Value))),
                "Mastery effect keys and slots");
        }
        Check(catalog.SearchStats("to maximum Life", 200).Any(s => s.StatId == "base_maximum_life") &&
            catalog.SearchStats("base_maximum_life", 1).Single().StatId == "base_maximum_life", "Stat template and exact id search");

        var state = new BalanceStudioState(Console.WriteLine);
        var history = new RevisionHistoryService(state, new AccessControl(Console.WriteLine), Console.WriteLine, "tree-history");
        state.ApplyProfile(vanilla, history);
        var nodes = new[] { "normal", "notable", "keystone", "ascendancy", "descendancy" }
            .Select(kind => passives.Find((ushort)character.ById.Values.First(n => n.VanillaStats.Length != 0 && (kind switch
            {
                "ascendancy" => n.AscendancyKey.HasValue,
                "descendancy" => n.DescendancyKey.HasValue,
                _ => n.Kind == kind && n.AscendancyKey == null && n.DescendancyKey == null
            })).GraphId)!).ToArray();
        var untouched = passives.Find((ushort)character.ById.Values.Last(n => n.Kind == "normal").GraphId)!;
        var map = maps.Find((ushort)atlas.ById.Values.First(n => n.VanillaStats.Length != 0).GraphId)!;
        var mastery = passives.FindEffect((int)character.ByHash.Values.First(e => e.VanillaStats.Length != 0).Hash)!;
        var edit = new PassiveNodeOverride { Stats = [new("base_maximum_life", 123), new("base_maximum_mana", -7)] };
        var empty = new PassiveNodeOverride { Zeroed = true };
        PassiveTreesConfig Config(PassiveNodeOverride value) => new()
        {
            CharacterNodes = nodes.ToDictionary(n => (int)n.GraphId, _ => value),
            MasteryEffects = new() { [mastery.Hash] = value }, AtlasNodes = new() { [map.GraphId] = value }
        };
        var expected = catalog.Resolve(edit);
        var old = PassiveTree.StatsHook;
        var oldM = PassiveTree.MasteryStatsHook;
        var oldA = AtlasPassives.StatsHook;
        try
        {
            PassiveTree.StatsHook = null;
            PassiveTree.MasteryStatsHook = null;
            AtlasPassives.StatsHook = null;
            using (var neutral = new PassiveTreesEngine(state, Console.WriteLine))
            {
                var charHook = PassiveTree.StatsHook!;
                var masteryHook = PassiveTree.MasteryStatsHook!;
                var atlasHook = AtlasPassives.StatsHook!;
                bool Transparent() => charHook(nodes[0], nodes[0].BaseStats) is null &&
                    masteryHook(mastery, mastery.BaseStats) is null && atlasHook(map, map.BaseStats) is null;
                Check(Transparent(), "Neutral hooks return null without predecessors");
                long bytes = GC.GetAllocatedBytesForCurrentThread();
                bool transparent = true;
                for (int i = 0; i < 4096; i++) transparent &= Transparent();
                Check(transparent && GC.GetAllocatedBytesForCurrentThread() == bytes, "Neutral hooks allocate nothing");
            }
            Check(PassiveTree.StatsHook is null && PassiveTree.MasteryStatsHook is null && AtlasPassives.StatsHook is null,
                "Dispose restores null predecessors");
            int calls = 0;
            (uint, int)[] previous = [(9u, 88)];
            PassiveTree.StatsHook = (_, _) => { calls++; return previous; };
            PassiveTree.MasteryStatsHook = (_, _) => previous;
            AtlasPassives.StatsHook = (_, _) => previous;
            var prev = PassiveTree.StatsHook;
            var prevM = PassiveTree.MasteryStatsHook;
            var prevA = AtlasPassives.StatsHook;
            using var engine = new PassiveTreesEngine(state, Console.WriteLine);
            Check(nodes.All(n => ReferenceEquals(n.Stats, previous)) && ReferenceEquals(mastery.Stats, previous) &&
                ReferenceEquals(map.Stats, previous), "Neutral hooks preserve predecessors");
            state.SetPassiveTreesConfig(Config(edit));
            Check(nodes.All(n => n.Stats.SequenceEqual(expected)) && mastery.Stats.SequenceEqual(expected) &&
                map.Stats.SequenceEqual(expected), "Full replacement including ascendancies, mastery and atlas");
            var h = PassiveTree.StatsHook;
            var m = PassiveTree.MasteryStatsHook;
            var a = AtlasPassives.StatsHook;
            long hr = PassiveTree.StatsHookRevision, mr = PassiveTree.MasteryStatsHookRevision, ar = AtlasPassives.StatsHookRevision;
            engine.ApplyConfig();
            Check(!ReferenceEquals(h, PassiveTree.StatsHook) && !ReferenceEquals(m, PassiveTree.MasteryStatsHook) &&
                !ReferenceEquals(a, AtlasPassives.StatsHook) && PassiveTree.StatsHookRevision == hr + 1 &&
                PassiveTree.MasteryStatsHookRevision == mr + 1 && AtlasPassives.StatsHookRevision == ar + 1,
                "Reapply creates new delegates and bumps all revisions");
            calls = 0;
            Check(ReferenceEquals(untouched.Stats, previous) && calls == 1, "Untouched node delegates once");
            var active = state.Current;
            Check(RevisionHistoryService.CountActiveEdits(active) == nodes.Length + 2 &&
                StudioSubsystemState.FromSnapshot(active).PassiveTrees, "Active tree edit count");
            foreach (bool ru in new[] { false, true })
            {
                var patch = new PatchNotes(ru, "Test", 1, "");
                patch.Build(active, new());
                var treeEntries = patch.Sections.Single(s => s.Id == "trees").Entries;
                int distinctEntities = treeEntries.Select(e => (e.Entity, e.SubMeta)).Distinct().Count();
                Check(distinctEntities == nodes.Length + 2 && treeEntries.Count >= nodes.Length + 2 &&
                    patch.Text.Contains(ru ? "Максимум здоровья" : "Maximum life") &&
                    patch.Text.Contains("+123") &&
                    patch.Text.Contains(ru ? "Мастерство" : "Mastery") &&
                    patch.Text.Any(c => c is >= '\u0400' and <= '\u04ff') == ru, "Localized passive diff");
            }
            bool rejected = false;
            try { state.SetPassiveTreesConfig(Config(new() { Stats = [new("invalid_tree_stat", 1)] })); }
            catch (ArgumentException) { rejected = true; }
            Check(rejected && ReferenceEquals(state.Current, active), "State rejects unknown stats atomically");
            var saved = history.RecordSnapshot("trees", "save");
            var loaded = new BalanceStudioState(Console.WriteLine).Current.EffectiveTrees;
            Check(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(active.Trees), JsonSerializer.SerializeToElement(loaded)),
                "Tree config round trip");
            var presets = new PresetManager(state, null!, null!, null!, null!, null!, null!, null!, Console.WriteLine);
            var exported = presets.SaveFromCurrent("trees", "Tree test");
            Check(WebEditorServer.CheckImport("trees", exported.Data)?.Trees?.Count == loaded.Count, "Tree preset export/import");
            await presets.ApplyPayloadAsync("all", new());
            Check(state.Current.EffectiveTrees.Count == loaded.Count, "Legacy preset leaves tree changes intact");
            state.SetPassiveTreesConfig(Config(empty));
            state.ReloadAllFromDisk();
            Check(nodes.All(n => n.Stats.Count == 0) && mastery.Stats.Count == 0 && map.Stats.Count == 0 &&
                state.Current.EffectiveTrees.Count == loaded.Count, "Explicit zero survives reload and invalidates caches");
            state.ApplyProfile(vanilla, history);
            Check(state.Current.EffectiveTrees.IsEmpty && RevisionHistoryService.CountActiveEdits(state.Current) == 0 &&
                ReferenceEquals(map.Stats, previous) && ReferenceEquals(mastery.Stats, previous) &&
                ReferenceEquals(nodes[0].Stats, previous), "Vanilla resets trees without stale wrappers");
            Check(history.TryLoadRevision(saved.Id, out var revision, out _), "Tree revision available");
            history.RestoreFilesToDisk(revision!);
            Check(nodes[0].Stats.SequenceEqual(expected) && mastery.Stats.SequenceEqual(expected) && map.Stats.SequenceEqual(expected),
                "Restoring a revision rebinds hooks");
            engine.Dispose();
            engine.Dispose();
            Check(ReferenceEquals(PassiveTree.StatsHook, prev) && ReferenceEquals(PassiveTree.MasteryStatsHook, prevM)
                && ReferenceEquals(AtlasPassives.StatsHook, prevA), "Dispose restores all original references");

            using var nested = new PassiveTreesEngine(state, Console.WriteLine);
            var inner = PassiveTree.StatsHook!;
            PassiveTree.StatsHook = (node, stats) => inner(node, stats);
            var outer = PassiveTree.StatsHook;
            nested.Dispose();
            Check(ReferenceEquals(outer, PassiveTree.StatsHook) && ReferenceEquals(inner(nodes[0], nodes[0].BaseStats), previous),
                "Dispose preserves newer hook and makes captured hook transparent");
        }
        finally
        {
            PassiveTree.StatsHook = old;
            PassiveTree.MasteryStatsHook = oldM;
            AtlasPassives.StatsHook = oldA;
        }
        Console.WriteLine($"[OK] {_count - start} PassiveTreesChecks passed.");
    }

    static async Task BuilderChecks(string root)
    {
        Directory.CreateDirectory("data");
        foreach (var file in new[] { "game-files.zip", "world.db", "client.db" })
            File.Copy(Path.Combine(root, "data", file), Path.Combine("data", file));
        Environment.SetEnvironmentVariable("Game_SQL_DIR", Path.Combine(root, "sql"));
        for (int tier = 1; tier <= 4; tier++)
        {
            var g = LabyrinthMap.Get(20802, tier);
            Check(g.Rooms.Count(r => r.Izaro > 0) == 3, "Izaro arenas");
            foreach (var route in new[] { g.Shortest, g.Shrines, g.Keys })
            {
                Check(route.Length > 0 && route[0] == 0 && g.Rooms[route[^1]].Izaro == 3, "Labyrinth path");
                for (int i = 1; i < route.Length; i++)
                {
                    var a = g.Rooms[route[i-1]];
                    Check(a.Links.Contains(route[i]), "Connected rooms");
                    if (g.Edges.Any(e => e.From == a.Index && e.To == route[i] && e.Kind == "gold"))
                        Check(route.Take(i).Any(j => g.Rooms[j].Slot == a.Slot && g.Rooms[j].Has("GoldKey")), "Key before door");
                }
            }
            Check(g.Rooms.Where(r => r.Has("Hidden")).All(r => g.Shrines.Contains(r.Index)), "All shrines");
            Check(g.Rooms.Where(r => r.Has("Argus") || r.Has("SilverKey") || r.Has("GoldKey")).All(r => g.Keys.Contains(r.Index)), "All keys");
        }
        GameServer.Core.ClientTables.LoadAll();
        // Earlier synthetic checks may have initialized the stat table without client.db.
        Program.Stats = new();
        GameTables.Isolated(() => GameData.Open("data/world.db"));
        WorldLoader.Load();
        var unique = new UniqueCatalogBridge(StatDescriptionFormatter.Load());
        var builder = new ItemBuilder(unique, Console.WriteLine);
        var ring = Program.Items.All.First(b => b.Name == "Shadowed Ring" && ItemCrafter.Craftable(Program.Items, b));
        var lifeMod = Program.Rolls.Pool(ring, 100).Select(p => p.Mod)
            .First(m => m.Stats.Count == 1 && m.Stats[0].Name == "base_maximum_life" && m.RangeAt(0) is { Min: <= 100, Max: >= 100 });
        var optionsJson = JsonSerializer.SerializeToElement(builder.Options(ring.Id, [], null, 1), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var lifeOpt = optionsJson.GetProperty("options").EnumerateArray().First(o => o.GetProperty("id").GetString() == lifeMod.Id);
        Check(lifeOpt.GetProperty("text").GetString()!.Contains("to maximum Life", StringComparison.Ordinal)
            && lifeOpt.GetProperty("stats")[0].GetProperty("name").GetString() == "base_maximum_life", "Readable stat descriptions");
        var previewJson = JsonSerializer.SerializeToElement(builder.Preview(new Design(ring.Id, "rare", 82, 0, "", [], [new(lifeMod.Id, "explicit", [100])])), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Check(previewJson.GetProperty("lines").EnumerateArray().Any(l => l.GetProperty("text").GetString() == "+100 to maximum Life"), "Exact roll tooltip");
        var design = new Design(ring.Id, "rare", 84, 0, "", ["shaper"], []);
        var entry = builder.Edit(Guid.Empty, "Ring", design).Single();
        var targets = new[] { new { Name = "PlayedHero", Account = "DualAcc", Online = false } };
        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Measure("builder catalog", JsonSerializer.SerializeToUtf8Bytes(new { Catalog = builder.Catalog(), targets }, jsonOptions));
        Measure("builder refresh", JsonSerializer.SerializeToUtf8Bytes(new { Catalog = new { Library = builder.Read().Items }, targets }, jsonOptions));
        var saved = new ItemBuilder(unique, Console.WriteLine).Read().Items.Single();
        Check(builder.Build(saved.Item) is { ItemLevel: 84, Rarity: ItemRarity.Rare, Influences: ItemInfluence.Shaper }, "Native item");
        Check(builder.Edit(entry.Id, null, null).Length == 0, "Delete blueprint");
        var changed = builder.Edit(Guid.Empty, "First", design).Single();
        Check(builder.Edit(changed.Id, "Updated", design with { Quality = 0, ItemLevel = 88 }).Single().Item.ItemLevel == 88, "Update blueprint");

        // Regression: Well-Rolled preserves fractured explicit mods even when implicit mods precede them
        var fracRng = new Random(7);
        var fracBase = Program.Rolls.Roll(ItemCatalog.Create(ring, random: fracRng) with { ItemLevel = 83, Rarity = ItemRarity.Rare }, ItemRarity.Rare, fracRng);
        var fracItem = fracBase with { FracturedCount = 1 };
        var firstExp = fracItem.Mods.First(m => m.Section == ModSection.Explicit);
        var excEngine = new ExcitingEngine();
        var (wrOut, _, _) = excEngine.ProcessItem(
            new ExcitingCatalogs(Program.Items, Program.Rolls, new UniqueCatalog(Program.Items, implicitRolls: Program.Rolls), new ItemDrops(Program.Items, Program.Rolls)),
            fracItem, new() { WellRolled = new() { Enabled = true } }, 1.0, fracRng, new ForcedExciting(null!, WellRolled: true));
        Check(wrOut.Mods.Any(m => m.Section == ModSection.Explicit && m.Hash == firstExp.Hash),
            "Well-Rolled preserves fractured explicit mod when implicits precede it");
        Check(builder.Edit(Guid.Empty, "Copy", design).Length == 2, "Duplicate blueprint");
        foreach (var row in builder.Read().Items) builder.Edit(row.Id, null, null);
        Check(await builder.Give("TestAccount", "Offline", design) == "queued" &&
            builder.Read().Pending.Single() is { Processing:false, Character:"Offline" }, "Offline queue");
        var armour = Program.Items.All.First(b => b.Components.Contains("Quality") && ItemCrafter.Craftable(Program.Items,b)
            && CurrencyEffects.SocketCapacity(ItemCatalog.Create(b), b) == 6);
        var socketed = builder.Build(design with { Base = armour.Id, Sockets = "RGBW A R", Quality = 30 });
        Check(socketed.Sockets.Count == 6 && socketed.Sockets[4].Colour == SocketColour.Abyss &&
            socketed.Links is [4,1,1], "Sockets and link groups");
        await ToolHttp(root, unique, builder);
        await CheckWeakUniquesPreset(root, unique);
        await QolChecks(root, unique);
        await CheckWeakGemsPreset(root, unique);
        CheckLootFilterBaseTypes(root, unique);
        await CheckVaalGemCorruption();
        AffixTierWindowChecks(root);
        ConvenienceChecks(root);
        SmartIdentifyChecks(root);
        ClassicHarvestChecks(root);
        GameData.Close();
    }

    static void DivinationCardsChecks(string root, UniqueCatalogBridge unique)
    {
        const string owner = "studio-checks.divcards";
        var previous = (Game.Uniques, Game.Drops);
        var state = new BalanceStudioState(Console.WriteLine);
        var oldLoot = state.Current.Loot;
        var oldGamba = state.Current.Gamba;
        try
        {
            Game.Uniques = unique.Catalog;
            Game.Drops = new(Program.Items, Program.Rolls, uniques: unique.Catalog);
            var loot = new LootCatalogBridge(unique);
            var gambaCatalog = new GambaCatalogBridge(loot);

            // 1) Neutral start
            var neutral = new BalanceSnapshot(new Dictionary<string, GemOverride>(), new(),
                new Dictionary<string, UniqueOverride>(), new(), new(), new(), new(), new(),
                new(), new(), new(), new(), new(), new(), new(), new());
            Check(RevisionHistoryService.CountActiveEdits(neutral) == 0 && neutral.Loot.IsEmpty && neutral.Gamba.IsEmpty,
                "DivCards neutral start has 0 active edits");

            // 2) Full valid card catalog (456 = 470 BaseItemTypes - 14 disabled CurrencyItems)
            var cards = loot.Items.Where(i => i.Category == "card").ToList();
            Check(cards.Count == 456, $"Expected 456 valid divination cards, got {cards.Count}");
            Check(cards.All(c => c.BaseWeight > 0), "All 456 valid divination cards must have positive BaseWeight");
            foreach (string disabledName in new[] { "The Cartographer", "Magnum Opus", "Soul Quenched", "The Bargain" })
                Check(cards.All(c => c.Name != disabledName), $"Disabled card excluded: {disabledName}");

            // Key chase cards must all exist with positive unrounded BaseWeight
            string[] chaseNames =
            [
                "The Apothecary", "House of Mirrors", "The Doctor", "The Demon", "The Fiend",
                "Seven Years Bad Luck", "Unrequited Love", "The Price of Devotion", "The Insane Cat",
                "The Sephirot", "Divine Beauty", "The Fortunate", "Brother's Gift"
            ];
            foreach (string cname in chaseNames)
            {
                var found = cards.SingleOrDefault(c => c.Name == cname);
                Check(found is not null && found.BaseWeight > 0, $"Chase card present with positive BaseWeight: {cname}");
            }

            var apo = cards.Single(c => c.Name == "The Apothecary");
            var hom = cards.Single(c => c.Name == "House of Mirrors");
            var doc = cards.Single(c => c.Name == "The Doctor");
            var insane = cards.Single(c => c.Name == "The Insane Cat");
            Check(Math.Abs(apo.BaseWeight - 5.27944e-6) < 1e-10, $"The Apothecary exact weight preserved ({apo.BaseWeight})");
            Check(apo.DropScope == "map"
                && apo.DropSourceSummary is not null
                && apo.DropSourceSummary.Contains("Crimson Temple", StringComparison.OrdinalIgnoreCase)
                && apo.DropSourceSummary.Contains("Cage", StringComparison.OrdinalIgnoreCase),
                $"The Apothecary source badge ({apo.DropScope}: {apo.DropSourceSummary})");

            // 3) Level filter: area level 83 shows all 456; level 75 includes Apothecary (75) and excludes House of Mirrors (80)
            var ch83 = loot.ComputeChances(new(), 83);
            Check(ch83.Summary.Pools["divination"].Count == 456, $"Level 83 divination pool count == 456 (got {ch83.Summary.Pools["divination"].Count})");
            foreach (var c in new[] { apo, hom, doc, insane })
            {
                var info = ch83.Items[c.Id];
                Check(info.InPool && info.BaseChancePct > 0 && info.BaseOneInN > 0,
                    $"Level 83 pool includes {c.Name} with valid chance");
            }
            var ch75 = loot.ComputeChances(new(), 75);
            Check(ch75.Items[apo.Id].InPool && !ch75.Items[hom.Id].InPool,
                "Level 75 includes The Apothecary (75) and excludes House of Mirrors (80)");

            // 4) Stacked Deck catalog completeness
            Check(gambaCatalog.StackedCards.Count == 456 && gambaCatalog.StackedCards.All(c => c.BaseWeight > 0),
                $"Stacked Deck catalog has all 456 valid cards with positive BaseWeight (got {gambaCatalog.StackedCards.Count})");
            Check(gambaCatalog.StackedCardById(apo.Id) is not null
                && gambaCatalog.StackedCardById(hom.Id) is not null
                && gambaCatalog.StackedCardById(doc.Id) is not null,
                "Stacked Deck catalog contains The Apothecary, House of Mirrors, The Doctor");

            // 5) Runtime map drop pool (ItemDrops.Card + LootBalanceHooks)
            using var lootHooks = new LootBalanceHooks(state, loot, unique, Console.WriteLine);
            var source = new LootBalanceHooks.Source(MonsterRarity.Normal);
            var boostCfg = new LootBalanceConfig { ItemWeights = new() { [apo.Id] = 500_000 } };
            var boostW = new DropWeights();
            lootHooks.Apply(boostCfg, source, boostW);
            var stockDrops = new ItemDrops(Program.Items, Program.Rolls, uniques: unique.Catalog);
            int apoStockHits = 0, apoBoostHits = 0;
            var rngStock = new Random(12345);
            var rngBoost = new Random(12345);
            for (int i = 0; i < 500; i++)
            {
                if (stockDrops.Card(rngStock, 83, "MapWorldsCrimsonTemple", 16, null, null)?.Type.Id == apo.Id) apoStockHits++;
                if (stockDrops.Card(rngBoost, 83, "MapWorldsCrimsonTemple", 16, boostW, null)?.Type.Id == apo.Id) apoBoostHits++;
            }
            Check(apoBoostHits > 100 && apoBoostHits > apoStockHits,
                $"Boosting The Apothecary 500000x raises Crimson Temple drops ({apoStockHits} -> {apoBoostHits} in 500)");

            var lowW = new DropWeights();
            lootHooks.Apply(new LootBalanceConfig { ItemWeights = new() { [apo.Id] = 0.01 } }, source, lowW);
            Check(Math.Abs(lowW.Item(apo.Id) - 0.01) < 1e-9, "Lowering The Apothecary applies 0.01 factor");

            var zeroCfg = new LootBalanceConfig { ItemWeights = new() { [apo.Id] = 0 } };
            Check(lootHooks.IsItemBlocked(zeroCfg, apo.Id), "Zero weight marks The Apothecary as blocked");
            var apoBt = Program.Items.Find(apo.Id)!;
            var filteredList = new List<ItemDrops.Drop> { new(ItemCatalog.Create(apoBt), apoBt) };
            lootHooks.FilterBlocked(filteredList, zeroCfg, DropContext.MonsterKill(MonsterRarity.Normal),
                new ExcitingCatalogs(Program.Items, Program.Rolls, unique.Catalog, stockDrops), new Random(7));
            Check(filteredList.Count == 0, "Zero weight filters The Apothecary out of drop list");

            var tierW = new DropWeights();
            lootHooks.Apply(new LootBalanceConfig { TierBoosts = new() { RareCards = new(0.00005, 50) } }, source, tierW);
            Check(Math.Abs(tierW.Item(apo.Id) - 50) < 1e-9, "TierBoosts.RareCards applies to ultra-rare chase cards like The Apothecary");

            // 6) Stacked Deck runtime (GambaHooks.PickStackedCardId) & 10,000-roll simulator
            using var gambaHooks = new GambaHooks(state, gambaCatalog, null!, Console.WriteLine);
            var gBoost = new GambaBalanceConfig
            {
                StackedDeck = new() { Enabled = true, UseLootWeights = false, CardWeights = new() { [apo.Id] = 500_000 } }
            };
            var simBoost = gambaCatalog.SimulateStackedDeck(gBoost, new(), apo.Id, 10_000);
            Check(simBoost.PoolSize == 456 && simBoost.TargetHits > 500,
                $"Stacked Deck custom 10k sim boost: pool={simBoost.PoolSize}, hits={simBoost.TargetHits}");
            state.UpdateGamba(_ => gBoost);
            var rngDraw = new Random(999);
            int drawBoost = Enumerable.Range(0, 500).Count(_ => gambaHooks.PickStackedCardId(state.Current, rngDraw) == apo.Id);
            Check(drawBoost > 50, $"Stacked Deck custom runtime draw hits boosted Apothecary ({drawBoost}/500)");

            var gLow = new GambaBalanceConfig
            {
                StackedDeck = new() { Enabled = true, UseLootWeights = false, CardWeights = new() { [apo.Id] = 0.01 } }
            };
            Check(Math.Abs(gambaCatalog.EffectiveStackedCardWeight(apo, gLow.StackedDeck, new()) - apo.BaseWeight * 0.01) < 1e-12,
                "Stacked Deck lower factor scales exact Apothecary weight");

            var gZero = new GambaBalanceConfig
            {
                StackedDeck = new() { Enabled = true, UseLootWeights = false, CardWeights = new() { [apo.Id] = 0 } }
            };
            var simZero = gambaCatalog.SimulateStackedDeck(gZero, new(), apo.Id, 10_000);
            Check(simZero.PoolSize == 455 && simZero.TargetHits == 0,
                $"Stacked Deck custom zero excludes Apothecary (pool={simZero.PoolSize}, hits={simZero.TargetHits})");
            state.UpdateGamba(_ => gZero);
            var rngZero = new Random(999);
            int drawZero = Enumerable.Range(0, 500).Count(_ => gambaHooks.PickStackedCardId(state.Current, rngZero) == apo.Id);
            Check(drawZero == 0, "Stacked Deck custom runtime draw never picks disabled Apothecary");

            // Synced with Loot weights mode
            var gSync = new GambaBalanceConfig { StackedDeck = new() { Enabled = true, UseLootWeights = true } };
            var simSyncBoost = gambaCatalog.SimulateStackedDeck(gSync, boostCfg, apo.Id, 10_000);
            Check(simSyncBoost.PoolSize == 456 && simSyncBoost.TargetHits > 500,
                $"Stacked Deck synced 10k sim boost: pool={simSyncBoost.PoolSize}, hits={simSyncBoost.TargetHits}");
            state.SetLootConfig(boostCfg);
            state.UpdateGamba(_ => gSync);
            var rngSync = new Random(777);
            int drawSync = Enumerable.Range(0, 500).Count(_ => gambaHooks.PickStackedCardId(state.Current, rngSync) == apo.Id);
            Check(drawSync > 50, $"Stacked Deck synced runtime draw hits Apothecary ({drawSync}/500)");
            var simSyncZero = gambaCatalog.SimulateStackedDeck(gSync, zeroCfg, apo.Id, 10_000);
            Check(simSyncZero.PoolSize == 455 && simSyncZero.TargetHits == 0,
                $"Stacked Deck synced zero excludes Apothecary (pool={simSyncZero.PoolSize}, hits={simSyncZero.TargetHits})");

            // 7) S2-1 non-regression (160 unique->card links)
            var links = loot.Uniques.SelectMany(u => loot.TargetCards(u.Key).Select(c => (u.Name, Card: c.Name))).ToArray();
            Check(links.Length == 160
                && links.Any(x => x.Name == "Mageblood" && x.Card == "The Apothecary")
                && links.Any(x => x.Name == "Headhunter" && x.Card == "The Doctor"),
                $"S2-1 target card links preserved (got {links.Length})");

            // 8) S2-2 non-regression (Loot Filter Studio shifts The Apothecary)
            var gems = new GemCatalogBridge();
            using var mtx = new CosmeticsDropsEngine(state, Path.Combine(root, "Mods/Binaries/balance-studio"), Console.WriteLine);
            var filterStock = LootFilterCatalog.Build(neutral, loot, gems, mtx).Single(r => r.Id == apo.Id);
            Check(filterStock.StockTier == 0 && filterStock.Auto == 0 && !filterStock.Changed,
                "S2-2 stock Apothecary filter row is T0 unchanged");
            var filterOff = LootFilterCatalog.Build(neutral with { Loot = zeroCfg }, loot, gems, mtx).Single(r => r.Id == apo.Id);
            Check(filterOff.Auto == FilterRow.Off && filterOff.Changed,
                "S2-2 zero weight shifts Apothecary to Off (11)");
            var filterShiftCfg = new LootBalanceConfig { ItemWeights = new() { [apo.Id] = 100_000 } };
            var filterShift = LootFilterCatalog.Build(neutral with { Loot = filterShiftCfg }, loot, gems, mtx).Single(r => r.Id == apo.Id);
            Check(filterShift.Auto > 0 && filterShift.Changed,
                $"S2-2 boosted Apothecary shifts filter tier ({filterShift.StockTier} -> {filterShift.Auto})");
            var filterIgnored = LootFilterCatalog.Prepare([filterShift], new() { Balance = false }).Single(r => r.Id == apo.Id);
            Check(filterIgnored.Auto == 0 && !filterIgnored.Changed,
                "S2-2 Balance=false restores stock Apothecary tier");

            // 9) HTTP API checks
            state.SetLootConfig(new());
            state.UpdateGamba(_ => new());
            if (Environment.GetEnvironmentVariable("BS_CHECK_HTTP") == "1")
                DivinationCardsHttp(root, state, unique, loot, lootHooks, gambaCatalog).GetAwaiter().GetResult();
        }
        finally
        {
            GameEventOwners.Release(owner, GameEventOwners.ModuleRank);
            (Game.Uniques, Game.Drops) = previous;
            state.SetLootConfig(oldLoot);
            state.UpdateGamba(_ => oldGamba);
        }
    }

    static async Task DivinationCardsHttp(string root, BalanceStudioState state, UniqueCatalogBridge unique,
        LootCatalogBridge loot, LootBalanceHooks hooks, GambaCatalogBridge gambaCatalog)
    {
        int port = Random.Shared.Next(32000, 47000);
        string prefix = $"http://localhost:{port}/";
        string mod = Path.Combine(root, "Mods/Binaries/balance-studio");
        using var overlays = new UniqueBalanceHooks(state, unique, loot, Console.WriteLine);
        using var cosmetics = new CosmeticsDropsEngine(state, mod, Console.WriteLine);
        var ctor = typeof(WebEditorServer).GetConstructors().Single();
        object? Argument(System.Reflection.ParameterInfo p) => p.Name switch
        {
            "port" => port, "modFolder" => mod, "state" => state, "catalog" => new GemCatalogBridge(),
            "access" => new AccessControl(Console.WriteLine), "log" => (Action<string>)Console.WriteLine,
            "uniqueCatalog" => unique, "uniqueHooks" => overlays, "lootCatalog" => loot,
            "lootHooks" => hooks, "gambaCatalog" => gambaCatalog, "cosmeticsDrops" => cosmetics, _ => null
        };
        using var editor = (WebEditorServer)ctor.Invoke(ctor.GetParameters().Select(Argument).ToArray());
        using var server = new System.Net.HttpListener();
        server.Prefixes.Add(prefix);
        server.Start();
        using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { UseProxy = false });
        async Task<JsonElement> Get(string path)
        {
            var task = http.GetAsync(prefix + "api/" + path);
            var ctx = await server.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(5));
            await editor.CheckRequest(ctx, false);
            using var res = await task;
            var text = await res.Content.ReadAsStringAsync();
            Check(res.IsSuccessStatusCode, $"{path} HTTP {res.StatusCode}: {text}");
            return JsonSerializer.Deserialize<JsonElement>(text);
        }

        var lootAll = await Get("loot/catalog?cat=card&onlyDroppable=1&areaLevel=83&limit=10");
        Check(lootAll.GetProperty("total").GetInt32() == 456, "HTTP /api/loot/catalog level 83 returns 456 cards");

        var lootApo = await Get("loot/catalog?cat=card&q=Apo&onlyDroppable=1&areaLevel=83");
        var apoRow = lootApo.GetProperty("items").EnumerateArray().Single(x => x.GetProperty("name").GetString() == "The Apothecary");
        Check(apoRow.GetProperty("baseWeight").GetDouble() > 0
            && apoRow.GetProperty("chance").GetProperty("inPool").GetBoolean()
            && apoRow.GetProperty("dropScope").GetString() == "map",
            "HTTP /api/loot/catalog finds The Apothecary at level 83 with map scope");

        var gambaAll = await Get("gamba/catalog?sub=stacked&limit=10");
        Check(gambaAll.GetProperty("total").GetInt32() == 456, "HTTP /api/gamba/catalog stacked returns 456 cards");

        var gambaApo = await Get("gamba/catalog?sub=stacked&q=Apo");
        var gApoRow = gambaApo.GetProperty("items").EnumerateArray().Single(x => x.GetProperty("name").GetString() == "The Apothecary");
        Check(gApoRow.GetProperty("baseWeight").GetDouble() > 0 && gApoRow.GetProperty("effectiveWeight").GetDouble() > 0,
            "HTTP /api/gamba/catalog stacked finds The Apothecary with unrounded weights");

        var simOpts = await Get("gamba/sim-options");
        var simCards = simOpts.GetProperty("stackedCards");
        Check(simCards.GetArrayLength() == 456
            && simCards.EnumerateArray().Any(x => x.GetProperty("name").GetString() == "The Apothecary"),
            "HTTP /api/gamba/sim-options exposes all 456 stacked cards including The Apothecary");
    }

    static void BossLootChecks(BalanceStudioState state, UniqueCatalogBridge unique, LootCatalogBridge loot, BalanceSnapshot neutral, string web)
    {
        var catalog = BossLootCatalogBridge.Current;
        var bosses = catalog.Bosses.Values.ToArray();
        Console.WriteLine($"[BossLoot] registry={bosses.Length}, tables={bosses.Count(b => b.Normal.Length + b.Uber.Length > 0)}, normal={bosses.Sum(b => b.Normal.Length)}, uber={bosses.Sum(b => b.Uber.Length)}");
        foreach (string id in new[] { "TheShaperBoss", "TheElder", "TheElderUber", "AtlasExile5", "MavenBrainBoss", "CleansingBoss",
            "ConsumeBoss", "SynthesisVenariusBoss", "SynthesisVenariusBossStandalone", "Atziri", "Atziri2", "VoodooKingBoss", "AngerBoss", "BenevolenceBoss" })
        {
            var b = bosses.Single(x => x.ShortId == id);
            Check((id == "Atziri2" || b.Normal.Length > 0) && (id is "TheElder" or "VoodooKingBoss" or "AngerBoss" or "BenevolenceBoss" || b.SupportsUber), "Pools " + id);
        }
        foreach (var pool in bosses.SelectMany(b => b.Normal.Concat(b.Uber)).Where(p => p.Weighted))
            Check(Math.Abs(pool.Chances(new()).Sum(x => x.Before) - 100) < 1e-6, "Normalized pool " + pool.Group);
        Check(catalog.Sources("Dying Sun")!.Any(x => !x.IsUber && x.BossName == "The Shaper"), "Reverse index");
        foreach (var json in new[] { "null", "{}", """{"BossTables":null}""", """{"BossTables":{"x":null}}""" })
            Check(BalanceStudioState.NormalizeLoot(JsonSerializer.Deserialize<LootBalanceConfig>(json)).IsEmpty, "Legacy loot JSON");
        Check(BuiltInLeagueProfiles.Find("vanilla")!.Build().Loot.IsEmpty && RevisionHistoryService.CountActiveEdits(neutral) == 0, "Neutral boss rules");
        var boss = bosses.Single(b => b.ShortId == "TheShaperBoss");
        string key = BossTableRule.Key(boss.BossKey, false);
        var poolRows = boss.Normal.Single(p => p.Group == "guaranteed_unique").Rows;
        const string target = "Dying Sun";
        var rule = new BossTableRule { ItemWeightOverrides = poolRows.ToDictionary(x => x.ItemId, x => x.ItemId == target ? 100d : 0),
            PityEnabled = true, PityTargetItem = target, PityDryKillsThreshold = 2 };
        var snap = neutral with { Loot = new() { BossTables = new() { [key] = rule } } };
        Check(RevisionHistoryService.CountActiveEdits(snap) == 1 && StudioSubsystemState.FromSnapshot(snap).BossLootTables, "Active boss edit");
        foreach (bool ru in new[] { true, false })
        {
            var notes = new PatchNotes(ru, "Test", 1, web);
            notes.Build(neutral, new());
            Check(notes.Sections.Count == 0, "No boss notes by default");
            notes.Build(snap, new());
            Check(notes.Text.Contains(target) && notes.Text.Contains(ru ? "Гарантия" : "Guarantee")
                && (ru || !notes.Text.Any(c => c is >= 'А' and <= 'я')), "Localized boss notes");
        }
        var instance = new InstanceState();
        Player Peer(uint id)
        {
            var p = new Player(new AreaLayout(1, "MapAtlasShapersRealm", 50, 50, 1, 1, (_, _) => true, []), id, 2)
                { Instance = instance, LeagueModule = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false), new HashSet<string>()) };
            p.Character.Account = "Boss" + id;
            p.Character.League = "Standard";
            instance.AddPlayer(p);
            return p;
        }
        var player = Peer(1);
        Peer(2);
        DropRoll Roll(uint id) => new(player, new MonsterInfo(boss.BossKey, "Shaper", 83, MonsterRarity.Unique, 1, 1) { ObjectId = id });
        using var hooks = new LootBalanceHooks(state, loot, unique, Console.WriteLine);
        var engine = hooks.BossLoot;
        using var exciting = new ExcitingHooks(state, Console.WriteLine);
        using var synthesis = new SynthesisEngine(state, null!, Console.WriteLine);
        using var affixes = new AffixTierWindowEngine(state, Console.WriteLine);
        var empty = Roll(1);
        void Neutral()
        {
            exciting.OnDrops(empty);
            synthesis.OnDrops(empty);
            affixes.OnDrops(empty);
        }
        for (int i = 0; i < 1000; i++) Neutral();
        long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) Neutral();
        long bytes = GC.GetAllocatedBytesForCurrentThread() - bytesBefore;
        Check(bytes == 0, $"Neutral Exciting, Synthesis and AffixTierWindow allocated {bytes} bytes");
        engine.OnDrops(empty);
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) engine.OnDrops(empty);
        Check(GC.GetAllocatedBytesForCurrentThread() == start, "Neutral boss hook allocated");
        var blocked = loot.Uniques.First(x => x.Name == target);
        state.SetLootConfig(snap.Loot with { UniqueWeights = new() { [blocked.Key] = new() { GlobalFactor = 0 } } });
        var original = unique.Catalog.Create("Shaper's Touch", new Random(1))!;
        for (int i = 0; i < 40; i++)
        {
            var roll = Roll(2);
            engine.OnDrops(roll);
            List<ItemDrops.Drop> list = [new(original, Program.Items.ByHash(original.TypeHash)!)];
            roll.ApplyTransforms(list);
            hooks.FilterBlocked(list, state.Current.Loot, DropContext.MonsterKill(MonsterRarity.Unique, true), ExcitingCatalogs.For(player), new Random(7));
            Check(list.All(d => unique.Catalog.NameOf(d.Item) != target), "Explicit zero blocks forced unique");
        }
        state.SetLootConfig(snap.Loot);
        var bonus = boss.Normal.Single(p => p.Group == "independent").Rows.First(x => x.ItemKind == "currency");
        List<ItemDrops.Drop> independent = [];
        foreach (double chance in new[] { 1d, 1d, 0d })
        {
            state.SetBossTable(key, new() { ItemWeightOverrides = new() { [bonus.ItemId] = chance } });
            var roll = Roll(10);
            engine.OnDrops(roll);
            roll.ApplyTransforms(independent);
            Check(independent.Count == chance, "Independent roll reconciles existing drops");
        }
        var atziri = bosses.Single(b => b.ShortId == "Atziri");
        var optional = atziri.Normal.Single(p => p.Group == "optional_fragment");
        var fragments = new BossTableRule { ItemWeightOverrides = optional.Rows.ToDictionary(x => x.RowKey, x => 1d) };
        var fragmentRoll = Roll(11);
        engine.Attach(fragmentRoll, atziri, false, fragments, null, false);
        fragmentRoll.ApplyTransforms(independent);
        Check(independent.Count == 1 && independent[0].Type.Id == optional.Rows[0].ItemId
            && optional.Chances(fragments).Sum(x => x.After) == 100, "Optional fragments share one roll");
        var pityRule = rule with { ItemWeightOverrides = new() };
        state.SetBossTable(key, pityRule);
        long version = state.Version;
        List<ItemDrops.Drop> Kill(uint id, bool preview = false, bool corpse = false)
        {
            var roll = Roll(id);
            if (corpse) engine.Attach(roll, boss, false, pityRule, new SpawnedMonster("dummy", new GameServer.Core.World.PlayerWalk(10, 10, 2), 1, 1, 101) { CorpseLooted = true }, false);
            else engine.OnDrops(roll);
            List<ItemDrops.Drop> drops = [];
            roll.ApplyTransforms(drops);
            if (!preview) { roll.ApplyPlacing(drops); roll.Award(); roll.Award(); }
            return drops;
        }
        Check(Kill(3, preview: true).Count == 0 && engine.Pity.Snapshot().Length == 0, "Preview no side effects");
        Kill(3);
        Kill(3);
        Kill(4, corpse: true);
        Check(engine.Pity.Snapshot() is [{ DryKills: 1 }, { DryKills: 1 }], "Duplicate and corpse guards");
        Peer(3);
        Check(Kill(5, preview: true).Count == 0 && engine.Pity.Snapshot().Length == 2, "Preview at threshold");
        var sanctions = new ModerationStore(Console.WriteLine, "data/mods/pity-check.json");
        engine.Moderation = sanctions;
        sanctions.UpsertShadowBan("Boss1", 1, 1, 1, 1, true, false, "test", null);
        Check(Kill(55).Count == 0 && engine.Pity.Snapshot() is [{ DryKills: 1 }, { DryKills: 1 }],
            "Suppressed pity preserves the party streak");
        sanctions.RemoveShadowBan("Boss1");
        var award = Kill(5);
        Check(award.Count == 1 && unique.Catalog.NameOf(award[0].Item) == target
            && engine.Pity.Snapshot().Length == 0 && Kill(5).Count == 0, "One party pity and reset");
        Kill(6);
        var natural = Roll(7);
        engine.OnDrops(natural);
        natural.ApplyTransforms(award);
        natural.ApplyPlacing(award);
        natural.Award();
        Check(award.Count == 1 && engine.Pity.Snapshot().Length == 0, "Natural target resets the whole party");
        Kill(8);
        engine.Dispose();
        engine.Dispose();
        using var reload = new BossPityStore(Console.WriteLine);
        Check(reload.Snapshot().Length == 3 && state.Version == version, "Separate pity persistence, no edits");
        reload.Reset(null);
        foreach (var invalid in new[] { "   ", "null" })
        {
            File.WriteAllText(BossPityStore.FilePath, invalid);
            using var damaged = new BossPityStore(_ => { });
            damaged.Award([new("acc", "Standard", "boss", false, "item")], false);
            Check(!damaged.Available && damaged.Snapshot().Length == 0 && File.ReadAllText(BossPityStore.FilePath) == invalid,
                "Pity protects empty and null history");
        }
        File.WriteAllText(BossPityStore.FilePath, "[]");
        state.ResetAllLoot();
        Console.WriteLine("[OK] BossLootChecks, 0 B neutral, reroll, guards, persistence.");
    }

    static async Task BossLootHttp(HttpClient http, WebEditorServer editor, BalanceStudioState state)
    {
        async Task<JsonElement> Request(string path, object? body = null, int port = 7075, int status = 200)
        {
            string url = $"http://127.0.0.2:{port}/api/loot/bosses/{path}";
            using var response = body == null ? await http.GetAsync(url) : await http.PostAsync(url,
                new StringContent(JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json"));
            string text = await response.Content.ReadAsStringAsync();
            Check((int)response.StatusCode == status, $"Boss {path} HTTP {response.StatusCode} {text[..Math.Min(120, text.Length)]}");
            if (status != 200) return default;
            var json = JsonSerializer.Deserialize<JsonElement>(text);
            Check(json.GetProperty("ok").GetBoolean(), "Boss API " + path);
            return json;
        }
        var data = await Request("catalog");
        var shaper = data.GetProperty("bosses").EnumerateArray().Single(b => b.GetProperty("bossKey").GetString()!.EndsWith("/TheShaperBoss", StringComparison.Ordinal));
        var item = new { bossKey = shaper.GetProperty("bossKey").GetString(), isUber = false };
        var save = new { item.bossKey, item.isUber, rule = new BossTableRule { PityEnabled = true, PityTargetItem = "Dying Sun", PityDryKillsThreshold = 700, ItemWeightOverrides = new() { ["Voidwalker"] = 0 } } };
        await Request("save", save with { rule = save.rule with { PityTargetItem = "unknown" } }, status:400);
        await Request("save", save);
        var revision = editor.Revisions.ListSummaries().First();
        Check(revision.Reason == "boss_save" && state.Current.Loot.BossTables.Single().Value.PityDryKillsThreshold == 500, "Boss revision and clamp");
        Check((await Request("catalog", port:7076)).GetRawText().Contains("\"modified\":true") &&
            JsonSerializer.Serialize(editor.BuildPortalSummary(null)).Contains("Dying Sun"), "Public boss changes");
        var summary = await http.GetStringAsync("http://127.0.0.2:7076/api/portal/summary?fixture=actual");
        Check(summary.Contains("Dying Sun") && !summary.Contains("dryKills"), "Public summary has no counters");
        await Request("pity");
        await Request("pity/reset", new { all = true });
        Check(editor.Revisions.ListSummaries().First().Id == revision.Id, "No pity revisions");
        await Request("pity", port:7076, status:403);
        foreach (string route in new[] { "save", "reset", "pity/reset" }) await Request(route, save, 7076, 403);
        await Request("reset", item);
        Check(state.Current.Loot.BossTables.Count == 0, "Boss reset");
        using var restored = await http.PostAsync("http://127.0.0.2:7075/api/revisions/restore",
            new StringContent(JsonSerializer.Serialize(new { id = revision.Id }), System.Text.Encoding.UTF8, "application/json"));
        Check(restored.IsSuccessStatusCode && state.Current.Loot.BossTables.Count == 1, "Boss rollback");
        await Request("reset", new { all = true });
        Console.WriteLine("[OK] Boss loot HTTP 7075/7076, private counters and rollback.");
    }

    static void UniqueDropChecks(string root, UniqueCatalogBridge unique)
    {
        const string owner = "studio-checks.tiers";
        var previous = (Game.Uniques, Game.Drops);
        Game.Uniques = unique.Catalog;
        Game.Drops = new(Program.Items, Program.Rolls, uniques: unique.Catalog);
        var loot = new LootCatalogBridge(unique);
        var links = loot.Uniques.SelectMany(u => loot.TargetCards(u.Key).Select(c => (u.Name, Card: c.Name, c.Id))).ToArray();
        Console.WriteLine($"[tiers] {links.Length} targeted cards for {links.Select(x => x.Name).Distinct().Count()} uniques");
        Check(links.Any(x => x.Name == "Mageblood" && x.Card == "The Apothecary")
            && links.Any(x => x.Name == "Mageblood" && x.Card == "The Eye of Terror")
            && links.Any(x => x.Name == "Headhunter" && x.Card == "The Doctor")
            && links.All(x => x.Card is not ("The Mayor" or "The Wretched" or "The Gambler" or "The Void" or "The Valkyrie" or "Jack in the Box"))
            && links.DistinctBy(x => x.Id).Count() == links.Length, "Only unambiguous card rewards");

        var state = new BalanceStudioState(Console.WriteLine);
        var old = state.Current.Loot;
        var mage = loot.Uniques.Single(u => u.Name == "Mageblood");
        var cards = loot.TargetCards(mage.Key);
        var neutral = new BalanceSnapshot(new Dictionary<string, GemOverride>(), new(),
            new Dictionary<string, UniqueOverride>(), new(), new(), new(), new(), new(),
            new(), new(), new(), new(), new(), new(), new(), new());
        string web = Path.Combine(root, "Mods/Binaries/balance-studio/Web");
        void Apply(string tier, bool sync)
        {
            Check(LootCatalogBridge.TryTierFactor(mage.BaseWeight, tier, out var factor), "Valid drop tier " + tier);
            state.SetLootUniqueWeight(mage.Key, new() { GlobalFactor = factor }, sync ? cards : null);
        }
        try
        {
            state.ResetAllLoot();
            BossLootChecks(state, unique, loot, neutral, web);
            Check(RevisionHistoryService.CountActiveEdits(neutral) == 0 && state.Current.Loot.IsEmpty
                && !LootCatalogBridge.TryTierFactor(0, "T1", out _) && !LootCatalogBridge.TryTierFactor(1, "T7", out _),
                "Stock and unavailable tiers");
            Apply("off", false);
            Check(state.Current.Loot.ItemWeights.Count == 0, "Card sync requires opt-in");
            foreach (var tier in LootCatalogBridge.DropTiers)
            {
                Apply(tier.Id, true);
                var cfg = state.Current.Loot;
                double f = cfg.UniqueWeights.GetValueOrDefault(mage.Key)?.GlobalFactor ?? 1;
                var view = JsonSerializer.SerializeToElement(loot.DropDetail(mage, cfg));
                Check(view.GetProperty("Tier").GetString() == tier.Id
                    && Math.Abs(view.GetProperty("EffectiveWeight").GetDouble() - tier.Weight) < 1e-8
                    && cards.All(c => cfg.ItemWeights.GetValueOrDefault(c.Id, 1) == f), "Shared tier " + tier.Id);
            }
            Apply("off", true);
            var saved = new BalanceStudioState(Console.WriteLine).Current.Loot;
            var snap = neutral with { Loot = saved };
            Check(saved.UniqueWeights[mage.Key].GlobalFactor == 0 && cards.All(c => saved.ItemWeights[c.Id] == 0)
                && RevisionHistoryService.CountActiveEdits(snap) == 1 + cards.Count
                && StudioSubsystemState.FromSnapshot(snap).LootWeights, "Zero survives JSON and counts each edit");
            foreach (bool ru in new[] { true, false })
            {
                var notes = new PatchNotes(ru, "Test", 1, web);
                notes.Build(neutral, new());
                Check(notes.Sections.Count == 0, "Neutral patch notes");
                notes.Build(snap, new(), uniques: unique, loot: loot);
                var entries = notes.Sections.SelectMany(s => s.Entries).ToList();
                Check(entries.Count(e => e.After == (ru ? "Выкл" : "Off")) == cards.Count
                    && entries.Single(e => e.Entity == mage.Name).After == (ru ? "Выкл (→ редкий)" : "Off (→ rare)"),
                    "Localized off labels");
            }
            var ten = loot.Uniques.Where(u => u.BaseWeight > 0 && !u.EncounterOnly).Take(10).ToArray();
            var disabled = new LootBalanceConfig { UniqueWeights = ten.Skip(1).ToDictionary(u => u.Key, u => new UniqueSourceWeights { GlobalFactor = 0 }) };
            double total = ten.Sum(u => u.BaseWeight);
            double after = ten.Sum(u => UniqueBalanceHooks.GlobalWeight(u.Key, u.BaseWeight, disabled) ?? u.BaseWeight);
            Check(ten.Length == 10 && ten[0].BaseWeight / total == ten[0].BaseWeight / after, "Nine disabled slots retain their exact mass");
            var before = loot.ComputeChances(new(), 100);
            var chances = loot.ComputeChances(saved, 100);
            Check(before.Summary.Pools["uniques"] == chances.Summary.Pools["uniques"]
                && before.Summary.Pools["divination"] == chances.Summary.Pools["divination"]
                && chances.Uniques[mage.Key].EffectiveMult == 0, "Dead slots in both displayed pools");

            using var hooks = new LootBalanceHooks(state, loot, unique, Console.WriteLine);
            var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
                new HashSet<string> { owner });
            var player = new Player(new AreaLayout(1, "1_1_2", 50, 50, 1, 1, (_, _) => true, []), 2, 2)
                { Instance = new(), LeagueModule = league };
            hooks.Register(owner);
            var original = unique.Catalog.Create("Mageblood", new Random(42))! with { ItemLevel = 83 };
            var floor = player.Instance.Ground;
            var rare = floor.Get(floor.Add(new(1, 1, original), player))!.Item;
            Check(rare is { Rarity: ItemRarity.Rare, ItemLevel: 83 } && rare.TypeHash == original.TypeHash
                && rare.Mods.Any(m => m.Section == ModSection.Explicit), "Fresh rare on the same base at the original level");
            var card = Program.Items.Find(cards[0].Id)!;
            var ground = new WorldItemObject(1, 1, ItemCatalog.Create(card));
            Check(floor.Add(ground, player) == 0 && floor.Add(ground with { PlayerDropped = true }, player) != 0
                && floor.Get(floor.Add(new(1, 1, original) { PlayerDropped = true }, player))!.Item == original,
                "Scripted ground cards consumed, player drops exempt");
            foreach (var context in new[] { DropContext.Strongbox(), DropContext.Container(), DropContext.MonsterKill(MonsterRarity.Unique, true) })
            {
                List<ItemDrops.Drop> list = [new(original, Program.Items.ByHash(original.TypeHash)!), new(ground.Item, card)];
                hooks.FilterBlocked(list, saved, context, ExcitingCatalogs.For(player), new Random(7));
                Check(list is [{ Item.Rarity: ItemRarity.Rare }], "Boss and container delivery");
            }
            Apply("orig", true);
            Check(state.Current.Loot.IsEmpty && ReferenceEquals(hooks.OnGroundItemPreparing(player, original), original), "Original restores stock");
            state.SetLootUniqueWeight(mage.Key, new() { StrongboxFactor = 0 });
            List<ItemDrops.Drop> sourceDrops = [new(original, Program.Items.ByHash(original.TypeHash)!)];
            GameEvents.RunChestDrops(player, "chest", "", sourceDrops);
            Check(sourceDrops.Single().Item == original, "Strongbox override leaves ordinary chests intact");
            GameEvents.RunChestDrops(player, "corrupted strongbox", "", sourceDrops);
            Check(sourceDrops.Single().Item.Rarity == ItemRarity.Rare, "Strongbox-specific zero converts the unique");
            Apply("orig", false);
            if (Environment.GetEnvironmentVariable("BS_CHECK_HTTP") == "1")
                DropTierHttp(root, state, unique, loot, hooks, mage).GetAwaiter().GetResult();
        }
        finally
        {
            GameEventOwners.Release(owner, GameEventOwners.ModuleRank);
            (Game.Uniques, Game.Drops) = previous;
            state.SetLootConfig(old);
        }
    }

    static async Task DropTierHttp(string root, BalanceStudioState state, UniqueCatalogBridge unique,
        LootCatalogBridge loot, LootBalanceHooks hooks, LootUniqueEntry mage)
    {
        int port = Random.Shared.Next(32000, 47000);
        string prefix = $"http://localhost:{port}/";
        string mod = Path.Combine(root, "Mods/Binaries/balance-studio");
        using var overlays = new UniqueBalanceHooks(state, unique, loot, Console.WriteLine);
        overlays.Register("studio-checks.tiers");
        using var cosmetics = new CosmeticsDropsEngine(state, mod, Console.WriteLine);
        var ctor = typeof(WebEditorServer).GetConstructors().Single();
        object? Argument(System.Reflection.ParameterInfo p) => p.Name switch
        {
            "port" => port, "modFolder" => mod, "state" => state, "catalog" => new GemCatalogBridge(),
            "access" => new AccessControl(Console.WriteLine), "log" => (Action<string>)Console.WriteLine,
            "uniqueCatalog" => unique, "uniqueHooks" => overlays, "lootCatalog" => loot,
            "lootHooks" => hooks, "cosmeticsDrops" => cosmetics, _ => null
        };
        using var editor = (WebEditorServer)ctor.Invoke(ctor.GetParameters().Select(Argument).ToArray());
        using var server = new System.Net.HttpListener();
        server.Prefixes.Add(prefix);
        server.Start();
        using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { UseProxy = false });
        async Task<JsonElement> Request(string path, object? body = null, bool guest = false)
        {
            string url = prefix + "api/" + path;
            var task = body is null ? http.GetAsync(url) : http.PostAsync(url, new System.Net.Http.StringContent(JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json"));
            var ctx = await server.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(5));
            await editor.CheckRequest(ctx, guest);
            using var res = await task;
            var text = await res.Content.ReadAsStringAsync();
            Check(res.IsSuccessStatusCode, $"{path} HTTP {res.StatusCode}: {text}");
            return JsonSerializer.Deserialize<JsonElement>(text);
        }
        string key = mage.Key;
        string detail = "unique?key=" + Uri.EscapeDataString(key);
        const string apply = "loot/unique/apply-global";
        var stock = editor.FilterRows();
        async Task<string> Generate(bool guest, bool balance = true) =>
            (await Request("filter/generate", new { config = new { balance } }, guest)).GetProperty("text").GetString()!;

        async Task<string> Catalog(bool guest, string id, int expected, string? previous = null)
        {
            using var query = new HttpRequestMessage(HttpMethod.Get, prefix + "api/filter/catalog");
            query.Headers.Add("Accept-Encoding", "gzip");
            if (previous != null) query.Headers.Add("If-None-Match", previous);
            var pending = http.SendAsync(query);
            await editor.CheckRequest(await server.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(5)), guest);
            using var response = await pending;
            string tag = response.Headers.ETag!.ToString();
            Check(response.IsSuccessStatusCode && tag != previous && response.Content.Headers.ContentEncoding.Contains("gzip"),
                "Fresh compressed filter response and ETag");
            using var stream = new System.IO.Compression.GZipStream(await response.Content.ReadAsStreamAsync(), System.IO.Compression.CompressionMode.Decompress);
            using var doc = await JsonDocument.ParseAsync(stream);
            var data = doc.RootElement;
            var version = (await Request("filter/version", guest:guest)).GetProperty("version").GetString();
            Check(version == data.GetProperty("version").GetString() && tag.Contains(version!), "Filter version matches ETag");
            var item = data.GetProperty("rows").EnumerateArray().Single(x => x.GetProperty("id").GetString() == id);
            int baseline = item.GetProperty("baseTier").GetInt32();
            Check(item.GetProperty("effectiveTier").GetInt32() == expected && item.GetProperty("tierShifted").GetBoolean() == (expected != baseline)
                && (expected == baseline || data.GetProperty("shiftCount").GetInt32() > 0)
                && (id != key || baseline == LootCatalogBridge.TierIndex(mage.BaseWeight)), "Weight badge on both ports");
            return tag;
        }
        int originalTier = LootCatalogBridge.TierIndex(mage.BaseWeight)!.Value;
        var originalTag = await Catalog(false, key, originalTier);
        var stockText = await Generate(true);
        var stockBytes = WebEditorServer.FilterCatalogJson(stock);
        double weight = Game.Drops.UniqueWeight(mage.Name);
        var result = await Request(apply, new { key, tier = "T4" });
        var editedTag = await Catalog(true, key, 4, originalTag);
        Check(editedTag == await Catalog(false, key, 4) && !ReferenceEquals(stockBytes, WebEditorServer.FilterCatalogJson(editor.FilterRows())),
            "Card edit refreshes shared filter JSON");
        var changedText = await Generate(false);
        Check(changedText != stockText && changedText == await Generate(true) && await Generate(false, false) == stockText,
            "Immediate regeneration on both ports and stock opt-out");
        var row = (await Request("loot/catalog?cat=unique&q=Mageblood&onlyDroppable=0")).GetProperty("items")
            .EnumerateArray().Single(v => v.GetProperty("key").GetString() == key);
        Check(row.GetProperty("weights").GetProperty("globalFactor").GetDouble() == result.GetProperty("drop").GetProperty("globalFactor").GetDouble()
            && state.Current.Loot.ItemWeights.Count == 0 && !ReferenceEquals(stock, editor.FilterRows())
            && Math.Abs(Game.Drops.UniqueWeight(mage.Name) - .315) < 1e-8, "Tier updates loot, overlay and filter cache");
        await Request("loot/unique/save", new { key, weights = new { globalFactor = 2 } });
        var savedTag = await Catalog(false, key, LootCatalogBridge.TierIndex(mage.BaseWeight * 2)!.Value, editedTag);
        var drop = (await Request(detail)).GetProperty("drop");
        Check(drop.GetProperty("tiers").GetArrayLength() == 7 && drop.GetProperty("globalFactor").GetDouble() == 2,
            "Loot updates the unique detail");
        await Request(apply, new { key, tier = "off", syncCards = true });
        var offTag = await Catalog(true, key, 11, savedTag);
        await Catalog(false, loot.TargetCards(key).First().Id, 11);
        var copy = await Request("portal/patchnotes?lang=en&format=copy", guest: true);
        Check(copy.GetProperty("text").GetString()!.Contains("Off (→ rare)") && Game.Drops.UniqueWeight(mage.Name) == weight
            && loot.TargetCards(key).All(c => state.Current.Loot.ItemWeights[c.Id] == 0), "Portal and retained overlay mass");
        await Request(apply, new { key, tier = "orig", syncCards = true });
        Check(state.Current.Loot.IsEmpty, "HTTP reset of unique and cards");
        var resetTag = await Catalog(false, key, originalTier, offTag);
        var chaos = loot.Items.First(i => i.Name == "Chaos Orb" && i.BaseWeight > 0);
        await Request("loot/item/save", new { id = chaos.Id, factor = 0 });
        var chaosTag = await Catalog(true, chaos.Id, 11, resetTag);
        var revision = (await Request("revisions")).GetProperty("revisions")[0].GetProperty("id").GetString();
        var preview = (await Request("filter/evaluate", new { items = new[] {
            new FilterDrop(chaos.Name,"Stackable Currency","Normal",83,83,1,0,0,0,false,false,false,1,0) } }, true)).GetProperty("items")[0];
        Check(preview.GetProperty("baseTier").GetInt32() == 2 && preview.GetProperty("effectiveTier").GetInt32() == 11
            && preview.GetProperty("tierShifted").GetBoolean() && !preview.GetProperty("show").GetBoolean(), "Preview reflects disabled currency");
        await Request("loot/reset", new {});
        var cleanTag = await Catalog(false, chaos.Id, 2, chaosTag);
        Check(await Generate(true) == stockText, "Loot reset restores exact filter");
        await Request("revisions/restore", new { id = revision });
        var restoredTag = await Catalog(true, chaos.Id, 11, cleanTag);
        var presets = new PresetManager(state, overlays, null!, hooks, null!, null!, null!, null!, Console.WriteLine);
        await presets.ApplyPayloadAsync("loot", new() { Loot = new() });
        await Catalog(false, chaos.Id, 2, restoredTag);
        Check(await Generate(true) == stockText, "Preset refreshes filter after revision restore");
    }

    static void AffixTierWindowChecks(string repoRoot)
    {
        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var jsonOpts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // 1. Neutral start, zero edits, no-op, backward compatibility with old JSON configs.
        var defaultTw = new AffixTierWindowConfig();
        var defaultExc = new ExcitingBalanceConfig();
        Check(!defaultTw.Enabled && !defaultTw.IsActive && defaultTw.IsDefault
            && defaultTw.MinItemLevel == 80 && defaultTw.MinTier == 1 && defaultTw.MaxTier == 3
            && defaultTw.ApplyToDrops && defaultTw.ApplyToCrafting && defaultTw.ApplyToGamble,
            "AffixTierWindow neutral defaults");
        Check(!defaultExc.AnyActive && defaultExc.IsEmpty, "ExcitingBalanceConfig stays empty with default AffixTierWindow");

        var oldJson = BalanceStudioState.NormalizeExciting(
            JsonSerializer.Deserialize<ExcitingBalanceConfig>("""{"wellRolled":{"enabled":false}}""", jsonOpts));
        var emptyJson = BalanceStudioState.NormalizeExciting(
            JsonSerializer.Deserialize<ExcitingBalanceConfig>("{}", jsonOpts));
        var nullJson = BalanceStudioState.NormalizeExciting(
            JsonSerializer.Deserialize<ExcitingBalanceConfig>("""{"affixTierWindow":null}""", jsonOpts));
        Check(oldJson.AffixTierWindow.IsDefault && !oldJson.AnyActive
            && emptyJson.AffixTierWindow.IsDefault && !emptyJson.AnyActive
            && nullJson.AffixTierWindow.IsDefault && !nullJson.AnyActive,
            "AffixTierWindow legacy/empty/null JSON compatibility");

        var neutralSnap = new BalanceSnapshot(
            new Dictionary<string, GemOverride>(), new AwakenedDropConfig(),
            new Dictionary<string, UniqueOverride>(), new IdolBalanceConfig(),
            new LootBalanceConfig(), new ExcitingBalanceConfig(), new GambaBalanceConfig(),
            new CosmeticsPetsConfig(), new CraftingPoolsConfig(), new LeagueMechanicsConfig(),
            new DifficultyCampaignConfig(), new ChallengesConfig(), new LadderConfig(),
            new SkipCampaignConfig(), new FastCampaignConfig(), new AfflictionConfig());
        Check(RevisionHistoryService.CountActiveEdits(neutralSnap) == 0
            && !StudioSubsystemState.FromSnapshot(neutralSnap).AffixTierWindow,
            "Neutral AffixTierWindow reports 0 active edits and inactive subsystem state");

        // 2. Bounds normalization (MinItemLevel 1..100, MinTier 1..15, MaxTier clamped to [MinTier..15]).
        var lowClamp = AffixTierWindowConfig.Normalize(new() { Enabled = true, MinItemLevel = -5, MinTier = 0, MaxTier = -2 });
        Check(lowClamp.MinItemLevel == 1 && lowClamp.MinTier == 1 && lowClamp.MaxTier == 1,
            "AffixTierWindow clamps lower bounds to 1");
        var highClamp = AffixTierWindowConfig.Normalize(new() { Enabled = true, MinItemLevel = 999, MinTier = 40, MaxTier = 99 });
        Check(highClamp.MinItemLevel == 100 && highClamp.MinTier == 15 && highClamp.MaxTier == 15,
            "AffixTierWindow clamps upper bounds to 100/15");
        var invertedClamp = BalanceStudioState.NormalizeExciting(new()
        {
            AffixTierWindow = new() { Enabled = true, MinItemLevel = 82, MinTier = 6, MaxTier = 2 },
        }).AffixTierWindow;
        Check(invertedClamp.MinItemLevel == 82 && invertedClamp.MinTier == 6 && invertedClamp.MaxTier == 6,
            "AffixTierWindow enforces MinTier <= MaxTier");

        var allSourcesOff = new AffixTierWindowConfig { Enabled = true, ApplyToDrops = false, ApplyToCrafting = false, ApplyToGamble = false };
        Check(!allSourcesOff.IsActive, "AffixTierWindow with all sources disabled is inactive");

        // 3. Real tier windowing on real ItemCatalog / ItemRolls.
        var ring = Program.Items.All.First(b => b.Name == "Shadowed Ring" && ItemCrafter.Craftable(Program.Items, b));
        var probeIlvl84 = ItemCatalog.Create(ring) with { Rarity = ItemRarity.Rare, ItemLevel = 84 };
        var pool84 = Program.Rolls.Pool(ring, probeIlvl84);

        var lifeFamily = pool84.Select(p => p.Mod)
            .Where(m => m.GenerationType == ItemRolls.Prefix && m.Domain == ring.ModDomain && !m.EssenceOnly
                && m.Stats.Count == 1 && m.Stats[0].Name == "base_maximum_life")
            .OrderByDescending(m => m.Level)
            .ToList();
        var lifeTiers = lifeFamily.Select(m => m.Level).Distinct().OrderDescending().ToList();
        Check(lifeTiers.Count >= 5, $"Expected >=5 eligible life tiers at ilvl 84 (got {lifeTiers.Count})");
        var lifeT1 = lifeFamily.First(m => m.Level == lifeTiers[0]);
        var lifeLow = lifeFamily.First(m => m.Level == lifeTiers[4]);

        var resFamily = pool84.Select(p => p.Mod)
            .Where(m => m.GenerationType == ItemRolls.Suffix && m.Domain == ring.ModDomain && !m.EssenceOnly
                && m.Stats.Count == 1 && m.Stats[0].Name == "base_fire_damage_resistance_%")
            .OrderByDescending(m => m.Level)
            .ToList();
        var resTiers = resFamily.Select(m => m.Level).Distinct().OrderDescending().ToList();
        Check(resTiers.Count >= 5, $"Expected >=5 eligible fire res tiers at ilvl 84 (got {resTiers.Count})");
        var resLow = resFamily.First(m => m.Level == resTiers[4]);

        var rng = new Random(20261219);
        var lowRare = probeIlvl84 with
        {
            Identified = true,
            RequiredLevel = 20,
            Mods = [lifeLow.Roll(ModSection.Explicit, rng), resLow.Roll(ModSection.Explicit, rng)],
        };
        var t1t3 = new AffixTierWindowConfig { Enabled = true, MinItemLevel = 80, MinTier = 1, MaxTier = 3 };

        // Disabled -> exact same reference (zero-alloc no-op)
        Check(ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, lowRare, defaultTw, AffixTierSource.Drops, rng))
            && ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToCraftedItem(Program.Items, Program.Rolls, probeIlvl84, lowRare, defaultTw, rng))
            && ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, lowRare, defaultTw, AffixTierSource.Gamble, rng)),
            "Disabled AffixTierWindow is strictly a no-op across all sources");
        Check(ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, lowRare, allSourcesOff, AffixTierSource.Drops, rng)),
            "AffixTierWindow with all source toggles off is a no-op");

        // Upgrades ilvl >= MinItemLevel and preserves prefix/suffix sides & families
        var upgraded = AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, lowRare, t1t3, AffixTierSource.Drops, new Random(7));
        Check(!ReferenceEquals(upgraded, lowRare) && upgraded.RequiredLevel is null && upgraded.Mods.Count == 2,
            "AffixTierWindow upgrades ilvl 84 rare and clears RequiredLevel");
        var up0 = Program.Items.Mods.ByHash(upgraded.Mods[0].Hash)!;
        var up1 = Program.Items.Mods.ByHash(upgraded.Mods[1].Hash)!;
        Check(up0.GenerationType == ItemRolls.Prefix && up0.ModType == lifeLow.ModType && up0.Families.SequenceEqual(lifeLow.Families)
            && AffixTierWindowEngine.TierOfMod(pool84, up0) is >= 1 and <= 3,
            $"Prefix upgraded into T1-T3 preserving family (got T{AffixTierWindowEngine.TierOfMod(pool84, up0)})");
        Check(up1.GenerationType == ItemRolls.Suffix && up1.ModType == resLow.ModType && up1.Families.SequenceEqual(resLow.Families)
            && AffixTierWindowEngine.TierOfMod(pool84, up1) is >= 1 and <= 3,
            $"Suffix upgraded into T1-T3 preserving family (got T{AffixTierWindowEngine.TierOfMod(pool84, up1)})");

        // Already inside window -> untouched
        Check(ReferenceEquals(upgraded, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, upgraded, t1t3, AffixTierSource.Drops, new Random(9))),
            "AffixTierWindow leaves mods already inside [MinTier..MaxTier] untouched");

        // Below MinItemLevel -> untouched
        var lowIlvl = lowRare with { ItemLevel = 79 };
        Check(ReferenceEquals(lowIlvl, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, lowIlvl, t1t3, AffixTierSource.Drops, new Random(7))),
            "AffixTierWindow skips items below MinItemLevel");

        // Upper window clamp [2..3] shifts T1 into [2..3]
        var highItem = probeIlvl84 with { Mods = [lifeT1.Roll(ModSection.Explicit, rng)] };
        var t2t3 = t1t3 with { MinTier = 2, MaxTier = 3 };
        var shifted = AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, highItem, t2t3, AffixTierSource.Drops, new Random(11));
        int shiftedTier = AffixTierWindowEngine.TierOfMod(pool84, Program.Items.Mods.ByHash(shifted.Mods[0].Hash)!);
        Check(shiftedTier is >= 2 and <= 3, $"Window T2-T3 shifts T1 into T2-T3 (got T{shiftedTier})");

        // Safety exclusions: unique, corrupted, mirrored, fractured, bench-crafted (Domain 9), flask, quest item.
        var uniqueItem = lowRare with { Rarity = ItemRarity.Unique };
        var corruptedItem = lowRare with { Corrupted = true };
        var mirroredItem = lowRare with { Mirrored = true };
        Check(ReferenceEquals(uniqueItem, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, uniqueItem, t1t3, AffixTierSource.Drops, rng))
            && ReferenceEquals(corruptedItem, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, corruptedItem, t1t3, AffixTierSource.Drops, rng))
            && ReferenceEquals(mirroredItem, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, mirroredItem, t1t3, AffixTierSource.Drops, rng)),
            "AffixTierWindow skips unique, corrupted, and mirrored items");

        var fracturedItem = lowRare with { FracturedCount = 1 };
        var fracResult = AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, fracturedItem, t1t3, AffixTierSource.Drops, new Random(13));
        Check(fracResult.Mods[0].Hash == lowRare.Mods[0].Hash
            && AffixTierWindowEngine.TierOfMod(pool84, Program.Items.Mods.ByHash(fracResult.Mods[1].Hash)!) is >= 1 and <= 3,
            "AffixTierWindow preserves fractured explicit mod while upgrading unfractured mods");

        var craftedMod = Program.Items.Mods.All.FirstOrDefault(m => m.Domain == 9 && m.Families.Count > 0 && m.GenerationType is ItemRolls.Prefix or ItemRolls.Suffix);
        if (craftedMod is not null)
        {
            var withCrafted = lowRare with { Mods = [craftedMod.Roll(ModSection.Explicit, rng), lowRare.Mods[1]] };
            var craftedOut = AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, withCrafted, t1t3, AffixTierSource.Drops, new Random(15));
            Check(craftedOut.Mods[0].Hash == withCrafted.Mods[0].Hash
                && AffixTierWindowEngine.TierOfMod(pool84, Program.Items.Mods.ByHash(craftedOut.Mods[1].Hash)!) is >= 1 and <= 3,
                "AffixTierWindow leaves Domain 9 bench-crafted mods untouched");
        }

        var flaskBase = Program.Items.All.FirstOrDefault(b => b.Components.Contains("Flask") && b.Components.Contains("Mods"));
        if (flaskBase is not null)
        {
            var flaskPool = Program.Rolls.Pool(flaskBase, 84);
            var flaskItem = ItemCatalog.Create(flaskBase) with { Rarity = ItemRarity.Magic, ItemLevel = 84 };
            if (flaskPool.Count > 0) flaskItem = flaskItem with { Mods = [flaskPool[0].Mod.Roll(ModSection.Explicit, rng)] };
            Check(ReferenceEquals(flaskItem, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, flaskItem, t1t3, AffixTierSource.Drops, rng)),
                "AffixTierWindow skips flasks");
        }

        var questBase = new ItemCatalog.BaseType(1, "Metadata/Items/QuestItems/TestQuest", "Test Quest", 0x12345678, 1, 1, 0, ["Mods"], 0, Class: "QuestItem", MaxStack: 1)
        {
            Quest = new QuestItemFlags(null, null, null, null, null, null, null, null),
        };
        Check(!AffixTierWindowEngine.IsEligibleBase(questBase, ItemCatalog.Create(questBase)),
            "AffixTierWindow excludes quest items");

        // 4. Separate source toggles + crafting delta behavior.
        var dropsOnly = t1t3 with { ApplyToDrops = true, ApplyToCrafting = false, ApplyToGamble = false };
        var craftOnly = t1t3 with { ApplyToDrops = false, ApplyToCrafting = true, ApplyToGamble = false };
        var gambleOnly = t1t3 with { ApplyToDrops = false, ApplyToCrafting = false, ApplyToGamble = true };

        Check(!ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, lowRare, dropsOnly, AffixTierSource.Drops, new Random(3)))
            && ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToCraftedItem(Program.Items, Program.Rolls, probeIlvl84, lowRare, dropsOnly, new Random(3)))
            && ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, lowRare, dropsOnly, AffixTierSource.Gamble, new Random(3))),
            "ApplyToDrops toggle isolates drops");
        Check(ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, lowRare, craftOnly, AffixTierSource.Drops, new Random(3)))
            && !ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToCraftedItem(Program.Items, Program.Rolls, probeIlvl84, lowRare, craftOnly, new Random(3)))
            && ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, lowRare, craftOnly, AffixTierSource.Gamble, new Random(3))),
            "ApplyToCrafting toggle isolates crafting");
        Check(ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, lowRare, gambleOnly, AffixTierSource.Drops, new Random(3)))
            && ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToCraftedItem(Program.Items, Program.Rolls, probeIlvl84, lowRare, gambleOnly, new Random(3)))
            && !ReferenceEquals(lowRare, AffixTierWindowEngine.ApplyToItem(Program.Items, Program.Rolls, lowRare, gambleOnly, AffixTierSource.Gamble, new Random(3))),
            "ApplyToGamble toggle isolates gamble");

        // Divine/Wisdom (same hashes) & Annul (subset) skipped; Exalt only upgrades newly added mod; Chaos upgrades all.
        var divineResult = lowRare with { Identified = true, Mods = [lowRare.Mods[0] with { Values = [Math.Max(1, lowRare.Mods[0].Values[0] - 1)] }, lowRare.Mods[1]] };
        var annulResult = lowRare with { Mods = [lowRare.Mods[0]] };
        Check(ReferenceEquals(divineResult, AffixTierWindowEngine.ApplyToCraftedItem(Program.Items, Program.Rolls, lowRare, divineResult, craftOnly, new Random(5)))
            && ReferenceEquals(annulResult, AffixTierWindowEngine.ApplyToCraftedItem(Program.Items, Program.Rolls, lowRare, annulResult, craftOnly, new Random(5))),
            "Crafting skips Divine/Wisdom (same hashes) and Annul (subset removal)");

        var beforeExalt = probeIlvl84 with { Mods = [lifeLow.Roll(ModSection.Explicit, rng)] };
        var afterExalt = beforeExalt with { Mods = [beforeExalt.Mods[0], resLow.Roll(ModSection.Explicit, rng)] };
        var exaltedOut = AffixTierWindowEngine.ApplyToCraftedItem(Program.Items, Program.Rolls, beforeExalt, afterExalt, craftOnly, new Random(19));
        Check(exaltedOut.Mods[0].Hash == beforeExalt.Mods[0].Hash
            && AffixTierWindowEngine.TierOfMod(pool84, Program.Items.Mods.ByHash(exaltedOut.Mods[1].Hash)!) is >= 1 and <= 3,
            "Additive craft (Exalt/Regal/Aug) upgrades only newly added explicit mod");

        var otherBefore = probeIlvl84 with { Mods = [lifeT1.Roll(ModSection.Explicit, rng), resFamily.First(m => m.Level == resTiers[0]).Roll(ModSection.Explicit, rng)] };
        var chaosOut = AffixTierWindowEngine.ApplyToCraftedItem(Program.Items, Program.Rolls, otherBefore, lowRare, craftOnly, new Random(23));
        Check(AffixTierWindowEngine.TierOfMod(pool84, Program.Items.Mods.ByHash(chaosOut.Mods[0].Hash)!) is >= 1 and <= 3
            && AffixTierWindowEngine.TierOfMod(pool84, Program.Items.Mods.ByHash(chaosOut.Mods[1].Hash)!) is >= 1 and <= 3,
            "Full reroll craft (Chaos/Alchemy/Essence) upgrades all eligible explicit mods");

        // 5. CountActiveEdits, PatchNotes (RU/EN), ExcitingHooks summary/notes, and ModCompatibilityRegistry.
        var activeSnap = neutralSnap with { Exciting = new() { AffixTierWindow = t1t3 } };
        var stackedSnap = neutralSnap with
        {
            Exciting = new()
            {
                WellRolled = new() { Enabled = true, RerollCount = 3 },
                AffixTierWindow = t1t3,
            },
        };
        Check(RevisionHistoryService.CountActiveEdits(activeSnap) == 1
            && RevisionHistoryService.CountActiveEdits(stackedSnap) == 2,
            "CountActiveEdits counts AffixTierWindow independently and alongside WellRolled");

        var accessDefaults = new AccessConfig();
        var notesRu = new PatchNotes(true, "Test", 1, webRoot);
        notesRu.Build(activeSnap, accessDefaults);
        Check(notesRu.Text.Contains("Окно тиров аффиксов", StringComparison.Ordinal)
            && notesRu.Text.Contains("Вкл.", StringComparison.Ordinal),
            "RU PatchNotes include AffixTierWindow");
        var notesEn = new PatchNotes(false, "Test", 1, webRoot);
        notesEn.Build(activeSnap, accessDefaults);
        Check(notesEn.Text.Contains("Affix Tier Window", StringComparison.Ordinal)
            && notesEn.Text.Contains("On", StringComparison.Ordinal)
            && !notesEn.Text.Any(ch => ch is >= '\u0400' and <= '\u04FF'),
            "EN PatchNotes include AffixTierWindow without Cyrillic");

        var excLinesRu = new List<string>();
        var excLinesEn = new List<string>();
        ExcitingHooks.AppendPatchNotes(excLinesRu, activeSnap, ru: true);
        ExcitingHooks.AppendPatchNotes(excLinesEn, activeSnap, ru: false);
        Check(excLinesRu.Any(l => l.Contains("Окно тиров аффиксов", StringComparison.Ordinal) && l.Contains("T1–T3", StringComparison.Ordinal))
            && excLinesEn.Any(l => l.Contains("Affix Tier Window", StringComparison.Ordinal) && l.Contains("T1–T3", StringComparison.Ordinal)),
            "ExcitingHooks.AppendPatchNotes includes AffixTierWindow in RU and EN");

        var allOff = new StudioSubsystemState(false, false, false, false, false, false, false, false, false, false, false, false);
        var twSub = StudioSubsystemState.FromSnapshot(activeSnap);
        Check(twSub.AffixTierWindow && twSub.Exciting && twSub.IsActive("affixTierWindow") && !twSub.WellRolled,
            "StudioSubsystemState reflects active AffixTierWindow");
        var compatOff = ModCompatibilityRegistry.Evaluate(["hightieraffixes", "toptieronly"], allOff);
        Check(compatOff.PartialCount == 0 && compatOff.InfoCount == 2,
            "hightieraffixes/toptieronly stay info when WellRolled and AffixTierWindow are off");
        var compatOn = ModCompatibilityRegistry.Evaluate(["hightieraffixes", "toptieronly"], twSub);
        Check(compatOn.PartialCount == 2
            && compatOn.Detected.All(f => f.Severity == ModCompatibilityRegistry.Partial && f.SubsystemActive),
            "hightieraffixes/toptieronly escalate to partial when AffixTierWindow is active");

        // 6. Clean registration and idempotent disposal.
        var testState = new BalanceStudioState(_ => { });
        using (var engine = new AffixTierWindowEngine(testState, _ => { }))
        {
            engine.Register("bs-test-affix-tier-window");
            engine.Dispose();
            engine.Dispose();
        }
    }

    sealed class FakeStolenState
    {
        public double ShroudWalkerUntil;
        public double LastShroudWalkerAt;
        public double SoulEaterUntil;
        public double RecoveryUntil;
    }

    sealed class FakeSpecialsTable
    {
        readonly Dictionary<object, FakeStolenState> _map = new(ReferenceEqualityComparer.Instance);
        public void Set(object key, FakeStolenState state) => _map[key] = state;
        public bool TryGetValue(object key, out FakeStolenState? value) => _map.TryGetValue(key, out value);
    }

    static void SmartIdentifyChecks(string repoRoot)
    {
        // 1. Neutral start, legacy JSON backward compatibility, zero active edits.
        var emptySi = new SmartIdentifyConfig();
        var oldJsonLoot = BalanceStudioState.NormalizeLoot(
            JsonSerializer.Deserialize<LootBalanceConfig>("""{"global":{"quantity":1},"categories":{"currency":1}}""",
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }));
        var emptySiJson = BalanceStudioState.NormalizeLoot(
            JsonSerializer.Deserialize<LootBalanceConfig>("""{"smartIdentify":{}}""",
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }));
        var emptyWJson = BalanceStudioState.NormalizeLoot(
            JsonSerializer.Deserialize<LootBalanceConfig>("""{"smartIdentify":{"weights":{}}}""",
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }));

        Check(emptySi.IsEmpty && !emptySi.Enabled && emptySi.IdentifyRare && !emptySi.IdentifyMagic
            && emptySi.MinAreaLevel == 1 && emptySi.MinUpgradePct == 5
            && emptySi.IdentifyIfSlotEmpty && !emptySi.CompareUniqueEquipped
            && new LootBalanceConfig().IsEmpty
            && oldJsonLoot.IsEmpty && oldJsonLoot.SmartIdentify.IsEmpty
            && emptySiJson.IsEmpty && emptySiJson.SmartIdentify.IsEmpty
            && emptySiJson.SmartIdentify.Weights == SmartIdentifyWeights.PresetBalanced()
            && emptyWJson.IsEmpty && emptyWJson.SmartIdentify.Weights == SmartIdentifyWeights.PresetBalanced(),
            "SmartIdentify neutral start and legacy JSON backward compatibility");

        var neutralSnap = new BalanceSnapshot(
            new Dictionary<string, GemOverride>(), new AwakenedDropConfig(),
            new Dictionary<string, UniqueOverride>(), new IdolBalanceConfig(),
            new LootBalanceConfig(), new ExcitingBalanceConfig(), new GambaBalanceConfig(),
            new CosmeticsPetsConfig(), new CraftingPoolsConfig(), new LeagueMechanicsConfig(),
            new DifficultyCampaignConfig(), new ChallengesConfig(), new LadderConfig(),
            new SkipCampaignConfig(), new FastCampaignConfig(), new AfflictionConfig());
        Check(RevisionHistoryService.CountActiveEdits(neutralSnap) == 0
            && !StudioSubsystemState.FromSnapshot(neutralSnap).SmartIdentify,
            "Neutral snapshot reports 0 edits and inactive SmartIdentify subsystem");

        // 2. Boundary normalization.
        var low = SmartIdentifyConfig.Normalize(new SmartIdentifyConfig
        {
            Enabled = true,
            MinAreaLevel = -10,
            MinUpgradePct = -5,
            Weights = new SmartIdentifyWeights
            {
                Life = -1, EnergyShield = -50, Defences = -2, ElementalRes = -3, ChaosRes = -4,
                SpellSuppression = -5, Attributes = -6, MovementSpeed = -7, WeaponDps = -8,
                SpellDamage = -9, AttackCastSpeed = -10, Crit = -11, GemLevels = -12, Rarity = -13,
            },
        });
        var high = SmartIdentifyConfig.Normalize(new SmartIdentifyConfig
        {
            Enabled = true,
            MinAreaLevel = 999,
            MinUpgradePct = 250,
            Weights = new SmartIdentifyWeights
            {
                Life = 500, EnergyShield = 500, Defences = 500, ElementalRes = 500, ChaosRes = 500,
                SpellSuppression = 500, Attributes = 500, MovementSpeed = 500, WeaponDps = 500,
                SpellDamage = 500, AttackCastSpeed = 500, Crit = 500, GemLevels = 500, Rarity = 500,
            },
        });
        Check(low.MinAreaLevel == 0 && low.MinUpgradePct == 0
            && low.Weights.Life == 0 && low.Weights.EnergyShield == 0 && low.Weights.GemLevels == 0 && low.Weights.Rarity == 0
            && high.MinAreaLevel == 100 && high.MinUpgradePct == 100
            && high.Weights.Life == 100 && high.Weights.EnergyShield == 100 && high.Weights.GemLevels == 100 && high.Weights.Rarity == 100,
            "SmartIdentify clamps MinAreaLevel (0..100), MinUpgradePct (0..100), and all weights (0..100)");

        // 3. Real catalog items & modifiers.
        var ringType = Program.Items.All.First(b => b.Class == "Ring" && ItemCrafter.Craftable(Program.Items, b));
        var probeRing = ItemCatalog.Create(ringType) with { Rarity = ItemRarity.Rare, ItemLevel = 84, Identified = false };
        var ringPool = Program.Rolls.Pool(ringType, probeRing);
        var lifeMod = ringPool.Select(p => p.Mod)
            .Where(m => m.Stats.Count == 1 && m.Stats[0].Id == Stat.BaseMaximumLife && m.Stats[0].Max > 0)
            .OrderByDescending(m => m.Stats[0].Max).First();
        var fireResMod = ringPool.Select(p => p.Mod)
            .Where(m => m.Stats.Count == 1 && m.Stats[0].Id == Stat.BaseFireDamageResistancePct && m.Stats[0].Max > 0)
            .OrderByDescending(m => m.Stats[0].Max).First();
        var esFlatMod = ringPool.Select(p => p.Mod)
            .Where(m => m.Stats.Count == 1 && (m.Stats[0].Id == Stat.BaseMaximumEnergyShield || m.Stats[0].Id == Stat.LocalEnergyShield) && m.Stats[0].Max > 0)
            .OrderByDescending(m => m.Stats[0].Max).First();

        Item MakeRing(int life, int fireRes = 0, int es = 0, ItemRarity rarity = ItemRarity.Rare, bool identified = false, byte ilvl = 84)
        {
            var mods = new List<ItemMod>();
            if (life > 0) mods.Add(new ItemMod(ModSection.Explicit, lifeMod.Hash, [life]));
            if (fireRes > 0) mods.Add(new ItemMod(ModSection.Explicit, fireResMod.Hash, [fireRes]));
            if (es > 0) mods.Add(new ItemMod(ModSection.Explicit, esFlatMod.Hash, [es]));
            return ItemCatalog.Create(ringType) with { Rarity = rarity, ItemLevel = ilvl, Identified = identified, Mods = mods };
        }

        var siOn = new SmartIdentifyConfig { Enabled = true, MinUpgradePct = 5, MinAreaLevel = 1 };
        var weakRing = MakeRing(life: 40);
        var strongRing = MakeRing(life: 80, fireRes: 40);
        var borderlineRing = MakeRing(life: 41); // +2.5% over life=40, below MinUpgradePct=5
        var magicStrongRing = MakeRing(life: 90, fireRes: 45, rarity: ItemRarity.Magic);
        var uniqueRing = MakeRing(life: 100, fireRes: 45, rarity: ItemRarity.Unique);
        var normalRing = MakeRing(life: 100, rarity: ItemRarity.Normal);
        var alreadyIdRing = MakeRing(life: 100, fireRes: 45, identified: true);

        double weakScore = SmartIdentifyEvaluator.Evaluate(weakRing, ringType, Program.Items, Program.Skills, siOn.Weights);
        double strongScore = SmartIdentifyEvaluator.Evaluate(strongRing, ringType, Program.Items, Program.Skills, siOn.Weights);
        Check(strongScore > weakScore, $"Stronger real ring scores higher ({strongScore:0.##} > {weakScore:0.##})");

        var pairedStrong = new Dictionary<byte, EquippedSlotInfo>
        {
            [PlayerInventories.Ring1] = new("Ring", false, strongScore),
            [PlayerInventories.Ring2] = new("Ring", false, strongScore),
        };
        var pairedOneWeak = new Dictionary<byte, EquippedSlotInfo>
        {
            [PlayerInventories.Ring1] = new("Ring", false, strongScore * 2.0),
            [PlayerInventories.Ring2] = new("Ring", false, weakScore),
        };
        var pairedOneWeakOnly = new Dictionary<byte, EquippedSlotInfo>
        {
            [PlayerInventories.Ring1] = new("Ring", false, weakScore),
            [PlayerInventories.Ring2] = new("Ring", false, strongScore * 2.0),
        };

        var identifiedOut = SmartIdentifyEvaluator.TryIdentify(strongRing, ringType, 83, false, siOn, pairedOneWeak, Program.Items, Program.Skills);
        Check(identifiedOut.Identified
            && ReferenceEquals(identifiedOut.Mods, strongRing.Mods)
            && identifiedOut.ItemLevel == strongRing.ItemLevel
            && identifiedOut.Rarity == strongRing.Rarity
            && ReferenceEquals(identifiedOut.Sockets, strongRing.Sockets),
            "Stronger rare drop is identified without mutating mods, ilvl, rarity, or sockets");

        var idAgainstWeakR1 = SmartIdentifyEvaluator.TryIdentify(strongRing, ringType, 83, false, siOn, pairedOneWeakOnly, Program.Items, Program.Skills);
        Check(idAgainstWeakR1.Identified, "Paired ring slot compares against the weaker of Ring1 and Ring2");

        var weakerOut = SmartIdentifyEvaluator.TryIdentify(weakRing, ringType, 83, false, siOn, pairedStrong, Program.Items, Program.Skills);
        Check(!weakerOut.Identified && ReferenceEquals(weakerOut, weakRing),
            "Weaker rare drop stays unidentified");

        var borderlineEq = new Dictionary<byte, EquippedSlotInfo>
        {
            [PlayerInventories.Ring1] = new("Ring", false, weakScore),
            [PlayerInventories.Ring2] = new("Ring", false, weakScore),
        };
        Check(!SmartIdentifyEvaluator.ShouldIdentify(borderlineRing, ringType, 83, false, siOn, borderlineEq, Program.Items, Program.Skills)
            && SmartIdentifyEvaluator.ShouldIdentify(borderlineRing, ringType, 83, false, siOn with { MinUpgradePct = 1 }, borderlineEq, Program.Items, Program.Skills),
            "MinUpgradePct threshold suppresses marginal upgrades and allows when lowered");

        // Equipped unique gating.
        var bodyType = Program.Items.All.First(b => b.Class == "Body Armour" && ItemCrafter.Craftable(Program.Items, b));
        var bothUniqueRings = new Dictionary<byte, EquippedSlotInfo>
        {
            [PlayerInventories.Ring1] = new("Ring", true, weakScore),
            [PlayerInventories.Ring2] = new("Ring", true, weakScore),
        };
        var oneUniqueOneWeakRing = new Dictionary<byte, EquippedSlotInfo>
        {
            [PlayerInventories.Ring1] = new("Ring", true, 1.0),
            [PlayerInventories.Ring2] = new("Ring", false, weakScore),
        };
        Check(!SmartIdentifyEvaluator.ShouldIdentify(strongRing, ringType, 83, false, siOn with { CompareUniqueEquipped = false }, bothUniqueRings, Program.Items, Program.Skills)
            && SmartIdentifyEvaluator.ShouldIdentify(strongRing, ringType, 83, false, siOn with { CompareUniqueEquipped = true }, bothUniqueRings, Program.Items, Program.Skills)
            && SmartIdentifyEvaluator.ShouldIdentify(strongRing, ringType, 83, false, siOn with { CompareUniqueEquipped = false }, oneUniqueOneWeakRing, Program.Items, Program.Skills),
            "CompareUniqueEquipped skips unique-only slots when false, compares when true, and still compares non-unique sibling ring");

        // Empty slot behavior.
        var oneEmptyRing = new Dictionary<byte, EquippedSlotInfo>
        {
            [PlayerInventories.Ring1] = new("Ring", false, strongScore * 5),
        };
        Check(SmartIdentifyEvaluator.ShouldIdentify(weakRing, ringType, 83, false, siOn with { IdentifyIfSlotEmpty = true }, oneEmptyRing, Program.Items, Program.Skills)
            && !SmartIdentifyEvaluator.ShouldIdentify(weakRing, ringType, 83, false, siOn with { IdentifyIfSlotEmpty = false }, oneEmptyRing, Program.Items, Program.Skills),
            "IdentifyIfSlotEmpty controls whether empty target slots identify drops");

        // Filtering: disabled, magic, rare off, min area level, playerDropped, unique, normal, currency, already identified.
        var currencyType = Program.Items.All.First(b => b.Class == "StackableCurrency" && b.MaxStack > 1);
        var currencyItem = ItemCatalog.Create(currencyType) with { Rarity = ItemRarity.Rare, Identified = false };
        Check(!SmartIdentifyEvaluator.ShouldIdentify(strongRing, ringType, 83, false, siOn with { Enabled = false }, pairedOneWeak, Program.Items, Program.Skills)
            && !SmartIdentifyEvaluator.ShouldIdentify(magicStrongRing, ringType, 83, false, siOn with { IdentifyMagic = false }, pairedOneWeak, Program.Items, Program.Skills)
            && SmartIdentifyEvaluator.ShouldIdentify(magicStrongRing, ringType, 83, false, siOn with { IdentifyMagic = true }, pairedOneWeak, Program.Items, Program.Skills)
            && !SmartIdentifyEvaluator.ShouldIdentify(strongRing, ringType, 83, false, siOn with { IdentifyRare = false }, pairedOneWeak, Program.Items, Program.Skills)
            && !SmartIdentifyEvaluator.ShouldIdentify(strongRing, ringType, 50, false, siOn with { MinAreaLevel = 68 }, pairedOneWeak, Program.Items, Program.Skills)
            && !SmartIdentifyEvaluator.ShouldIdentify(strongRing, ringType, 83, playerDropped: true, siOn, pairedOneWeak, Program.Items, Program.Skills)
            && !SmartIdentifyEvaluator.ShouldIdentify(uniqueRing, ringType, 83, false, siOn, pairedOneWeak, Program.Items, Program.Skills)
            && !SmartIdentifyEvaluator.ShouldIdentify(normalRing, ringType, 83, false, siOn, pairedOneWeak, Program.Items, Program.Skills)
            && !SmartIdentifyEvaluator.ShouldIdentify(currencyItem, currencyType, 83, false, siOn, pairedOneWeak, Program.Items, Program.Skills)
            && !SmartIdentifyEvaluator.IsEligibleCandidate(alreadyIdRing, ringType, 83, false, siOn),
            "SmartIdentify enforces Enabled, IdentifyMagic/Rare, MinAreaLevel, PlayerDropped, rarity, currency, and already-identified filters");

        // Incompatible weapon/offhand combinations.
        var bowEquipped = new Dictionary<byte, EquippedSlotInfo>
        {
            [PlayerInventories.Weapon1] = new("Bow", false, 100),
            [PlayerInventories.Offhand1] = new("Quiver", false, 50),
        };
        var shieldEquipped = new Dictionary<byte, EquippedSlotInfo>
        {
            [PlayerInventories.Weapon1] = new("One Hand Sword", false, 100),
            [PlayerInventories.Offhand1] = new("Shield", false, 50),
        };
        var dualMelee = new Dictionary<byte, EquippedSlotInfo>
        {
            [PlayerInventories.Weapon1] = new("One Hand Sword", false, 120),
            [PlayerInventories.Offhand1] = new("One Hand Axe", false, 40),
        };
        var unarmed = new Dictionary<byte, EquippedSlotInfo>();
        Check(!SmartIdentifyEvaluator.TryResolveBaseline("Two Hand Sword", shieldEquipped, siOn, out _, out _)
            && !SmartIdentifyEvaluator.TryResolveBaseline("Quiver", unarmed, siOn, out _, out _)
            && !SmartIdentifyEvaluator.TryResolveBaseline("Quiver", shieldEquipped, siOn, out _, out _)
            && SmartIdentifyEvaluator.TryResolveBaseline("Quiver", bowEquipped, siOn, out bool qEmpty, out double qBase) && !qEmpty && Math.Abs(qBase - 50) < 1e-6
            && !SmartIdentifyEvaluator.TryResolveBaseline("Shield", bowEquipped, siOn, out _, out _)
            && !SmartIdentifyEvaluator.TryResolveBaseline("One Hand Sword", bowEquipped, siOn, out _, out _)
            && !SmartIdentifyEvaluator.TryResolveBaseline("Wand", dualMelee, siOn, out _, out _)
            && SmartIdentifyEvaluator.TryResolveBaseline("One Hand Mace", dualMelee, siOn, out bool dwEmpty, out double dwBase) && !dwEmpty && Math.Abs(dwBase - 40) < 1e-6,
            "Slot mapping handles incompatible classes cleanly and compares dual-wield against the weaker weapon");

        // Weight swap flips upgrade decision (Life vs EnergyShield).
        var lifeRing = MakeRing(life: 80, es: 5);
        var esRing = MakeRing(life: 5, es: 60);
        var lifeFocused = siOn with { Weights = new SmartIdentifyWeights { Life = 40, EnergyShield = 0, Defences = 0, ElementalRes = 0, ChaosRes = 0, SpellSuppression = 0, Attributes = 0, MovementSpeed = 0, WeaponDps = 0, SpellDamage = 0, AttackCastSpeed = 0, Crit = 0, GemLevels = 0, Rarity = 0 } };
        var esFocused = siOn with { Weights = SmartIdentifyWeights.PresetEnergyShield() with { Life = 0, EnergyShield = 40 } };
        double lifeRingAsLife = SmartIdentifyEvaluator.Evaluate(lifeRing, ringType, Program.Items, Program.Skills, lifeFocused.Weights);
        double esRingAsLife = SmartIdentifyEvaluator.Evaluate(esRing, ringType, Program.Items, Program.Skills, lifeFocused.Weights);
        double lifeRingAsEs = SmartIdentifyEvaluator.Evaluate(lifeRing, ringType, Program.Items, Program.Skills, esFocused.Weights);
        double esRingAsEs = SmartIdentifyEvaluator.Evaluate(esRing, ringType, Program.Items, Program.Skills, esFocused.Weights);
        var eqLifeRingAsLife = new Dictionary<byte, EquippedSlotInfo> { [PlayerInventories.Ring1] = new("Ring", false, lifeRingAsLife), [PlayerInventories.Ring2] = new("Ring", false, lifeRingAsLife) };
        var eqLifeRingAsEs = new Dictionary<byte, EquippedSlotInfo> { [PlayerInventories.Ring1] = new("Ring", false, lifeRingAsEs), [PlayerInventories.Ring2] = new("Ring", false, lifeRingAsEs) };
        Check(lifeRingAsLife > esRingAsLife && esRingAsEs > lifeRingAsEs
            && !SmartIdentifyEvaluator.ShouldIdentify(esRing, ringType, 83, false, lifeFocused, eqLifeRingAsLife, Program.Items, Program.Skills)
            && SmartIdentifyEvaluator.ShouldIdentify(esRing, ringType, 83, false, esFocused, eqLifeRingAsEs, Program.Items, Program.Skills),
            "Changing stat weights (Life vs EnergyShield) flips the upgrade decision");

        // Real weapon DPS evaluation sanity check.
        var swordBase = Program.Items.All.First(b => b.Class == "One Hand Sword" && Program.Skills.WeaponBase(b.Row) is { AttackMs: > 0 });
        var plainSword = ItemCatalog.Create(swordBase) with { Rarity = ItemRarity.Rare, ItemLevel = 84, Quality = 0, Identified = false };
        var qualSword = plainSword with { Quality = 20 };
        double plainDpsScore = SmartIdentifyEvaluator.Evaluate(plainSword, swordBase, Program.Items, Program.Skills, SmartIdentifyWeights.PresetLifeAttack());
        double qualDpsScore = SmartIdentifyEvaluator.Evaluate(qualSword, swordBase, Program.Items, Program.Skills, SmartIdentifyWeights.PresetLifeAttack());
        Check(qualDpsScore > plainDpsScore, $"Weapon quality raises DPS evaluation score ({qualDpsScore:0.##} > {plainDpsScore:0.##})");

        // 4. CountActiveEdits, PatchNotes (RU/EN), ModCompatibilityRegistry.
        var activeSi = new SmartIdentifyConfig
        {
            Enabled = true,
            IdentifyRare = true,
            IdentifyMagic = true,
            MinAreaLevel = 68,
            MinUpgradePct = 10,
            IdentifyIfSlotEmpty = false,
            CompareUniqueEquipped = true,
            Weights = SmartIdentifyWeights.PresetEnergyShield(),
        };
        var activeSnap = neutralSnap with { Loot = new LootBalanceConfig { SmartIdentify = activeSi } };
        Check(RevisionHistoryService.CountActiveEdits(activeSnap) == 1,
            $"CountActiveEdits counts active SmartIdentify (got {RevisionHistoryService.CountActiveEdits(activeSnap)})");

        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var neutralNotesRu = new PatchNotes(true, "Test", 1, webRoot);
        var neutralNotesEn = new PatchNotes(false, "Test", 1, webRoot);
        neutralNotesRu.Build(neutralSnap, new AccessConfig());
        neutralNotesEn.Build(neutralSnap, new AccessConfig());
        Check(neutralNotesRu.Sections.Count == 0 && neutralNotesEn.Sections.Count == 0,
            "PatchNotes remain empty when SmartIdentify is disabled");

        var activeNotesRu = new PatchNotes(true, "Test", 2, webRoot);
        var activeNotesEn = new PatchNotes(false, "Test", 2, webRoot);
        activeNotesRu.Build(activeSnap, new AccessConfig());
        activeNotesEn.Build(activeSnap, new AccessConfig());
        var ruLootSec = activeNotesRu.Sections.FirstOrDefault(s => s.Id == "loot");
        var enLootSec = activeNotesEn.Sections.FirstOrDefault(s => s.Id == "loot");
        Check(ruLootSec is not null && ruLootSec.Entries.Count == 1
            && enLootSec is not null && enLootSec.Entries.Count == 1
            && enLootSec.Entries.All(e => !(e.Label + e.Entity + e.After).Any(ch => ch is >= '\u0400' and <= '\u04FF'))
            && ruLootSec.Entries.Any(e => e.Entity.Contains("Умное опознавание", StringComparison.OrdinalIgnoreCase))
            && enLootSec.Entries.Any(e => e.Entity.Contains("Smart Drop Identification", StringComparison.OrdinalIgnoreCase)),
            "PatchNotes emit localized RU/EN SmartIdentify entries with zero Cyrillic in EN");

        var compatOff = ModCompatibilityRegistry.Evaluate(["autoidentify", "qol", "qolhub"], StudioSubsystemState.FromSnapshot(neutralSnap));
        var compatOn = ModCompatibilityRegistry.Evaluate(["autoidentify", "qol", "qolhub"], StudioSubsystemState.FromSnapshot(activeSnap));
        Check(compatOff.Detected.All(f => f.Severity == ModCompatibilityRegistry.Info)
            && compatOn.Detected.First(f => f.ModId == "autoidentify").Severity == ModCompatibilityRegistry.Conflict
            && compatOn.Detected.First(f => f.ModId == "qol").Severity == ModCompatibilityRegistry.Partial
            && compatOn.Detected.First(f => f.ModId == "qolhub").Severity == ModCompatibilityRegistry.Partial,
            "ModCompatibilityRegistry escalates autoidentify/qol/qolhub when SmartIdentify is enabled");

        // 5. Persistence round-trip + idempotent Dispose().
        var testState = new BalanceStudioState(_ => { });
        var savedLoot = testState.Current.Loot;
        try
        {
            testState.SetSmartIdentifyConfig(activeSi);
            var reloaded = new BalanceStudioState(_ => { });
            Check(reloaded.Current.Loot.SmartIdentify == activeSi,
                "SmartIdentify persists and reloads cleanly via balance-studio-loot.json");
            testState.ResetAllLoot();
            Check(testState.Current.Loot.SmartIdentify.IsEmpty, "ResetAllLoot restores neutral SmartIdentify");
        }
        finally
        {
            testState.SetLootConfig(savedLoot);
        }

        const string testOwner = "bs-test-smartid";
        int prepBefore = GameEvents.GroundItemPreparing.All.Count();
        var engine = new SmartIdentifyEngine(testState, null, null, _ => { });
        engine.Register(testOwner);
        Check(GameEvents.GroundItemPreparing.All.Count() == prepBefore + 1,
            "SmartIdentifyEngine registers GroundItemPreparing hook");
        engine.Dispose();
        engine.Dispose();
        Check(GameEvents.GroundItemPreparing.All.Count() == prepBefore,
            "SmartIdentifyEngine.Dispose cleanly and idempotently unsubscribes");
    }

    static void ClassicHarvestChecks(string repoRoot)
    {
        var logs = new List<string>();
        var defaultCfg = new ClassicHarvestConfig();
        Check(!defaultCfg.Enabled && defaultCfg.IsEmpty && defaultCfg.IsDefault && !defaultCfg.IsActive
            && defaultCfg.EnableAugment && defaultCfg.EnableRemove && defaultCfg.EnableRemoveAdd
            && defaultCfg.EnableKeepPrefixesSuffixes && !defaultCfg.AllowInfluencedItems
            && Math.Abs(defaultCfg.CostMultiplier - 1.0) < 1e-6 && defaultCfg.RespectMetamods,
            "ClassicHarvestConfig neutral defaults");

        var defaultCraft = new CraftingPoolsConfig();
        Check(!defaultCraft.AnyActive && defaultCraft.IsDefault,
            "CraftingPoolsConfig remains default with ClassicHarvest disabled");

        // Backward compatibility with legacy balance-studio-crafting.json (omitted or null classicHarvest).
        var oldJson = BalanceStudioState.NormalizeCrafting(
            JsonSerializer.Deserialize<CraftingPoolsConfig>("""{"vaal":{"enabled":false}}""", new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        var nullJson = BalanceStudioState.NormalizeCrafting(
            JsonSerializer.Deserialize<CraftingPoolsConfig>("""{"classicHarvest":null}""", new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Check(oldJson.ClassicHarvest.IsEmpty && nullJson.ClassicHarvest.IsEmpty && oldJson.IsDefault && nullJson.IsDefault,
            "ClassicHarvest legacy and null JSON backward compatibility");

        // CostMultiplier normalization (0.1..10.0, NaN -> 1.0).
        var lowMult = BalanceStudioState.NormalizeCrafting(new() { ClassicHarvest = new() { Enabled = true, CostMultiplier = 0.01 } }).ClassicHarvest;
        var highMult = BalanceStudioState.NormalizeCrafting(new() { ClassicHarvest = new() { Enabled = true, CostMultiplier = 99.0 } }).ClassicHarvest;
        var nanMult = BalanceStudioState.NormalizeCrafting(new() { ClassicHarvest = new() { Enabled = true, CostMultiplier = double.NaN } }).ClassicHarvest;
        var midMult = BalanceStudioState.NormalizeCrafting(new() { ClassicHarvest = new() { Enabled = true, CostMultiplier = 2.35 } }).ClassicHarvest;
        Check(Math.Abs(lowMult.CostMultiplier - 0.1) < 1e-6
            && Math.Abs(highMult.CostMultiplier - 10.0) < 1e-6
            && Math.Abs(nanMult.CostMultiplier - 1.0) < 1e-6
            && Math.Abs(midMult.CostMultiplier - 2.35) < 1e-6,
            "ClassicHarvest CostMultiplier clamps to [0.1..10.0] and rejects NaN");

        var state = new BalanceStudioState(logs.Add);
        var engine = new ClassicHarvestEngine(state, logs.Add);

        // Native HarvestCraftOptions discovery: all 11 Augment* rows must exist in client.db.
        var nativeAugs = engine.LoadNativeAugments();
        Check(nativeAugs.Count == 11
            && ClassicHarvestEngine.SupportedTags.All(t => nativeAugs.Any(r => r.Tag == t && r.LifeforceCost > 0 && r.SacredCost > 0)),
            $"Expected all 11 native Augment* recipes in HarvestCraftOptions (got {nativeAugs.Count})");

        var catalog = Program.Items;
        var rolls = Program.Rolls;

        // Cost scaling check across multipliers with minimum >= 1.
        foreach (double m in new[] { 0.1, 0.5, 1.0, 2.5, 10.0 })
        {
            var augCosts = engine.ComputeCosts(catalog, ClassicHarvestKind.Augment, "fire", m);
            var remCosts = engine.ComputeCosts(catalog, ClassicHarvestKind.Remove, "fire", m);
            var raCosts = engine.ComputeCosts(catalog, ClassicHarvestKind.RemoveAdd, "fire", m);
            var kpCosts = engine.ComputeCosts(catalog, ClassicHarvestKind.KeepPrefixes, null, m);
            var ksCosts = engine.ComputeCosts(catalog, ClassicHarvestKind.KeepSuffixes, null, m);
            Check(augCosts.Count == 2 && augCosts.All(c => c.Amount >= 1)
                && remCosts.Count == 1 && remCosts.All(c => c.Amount >= 1)
                && raCosts.Count == 2 && raCosts.All(c => c.Amount >= 1)
                && kpCosts.Count == 1 && kpCosts.All(c => c.Amount >= 1)
                && ksCosts.Count == 1 && ksCosts.All(c => c.Amount >= 1),
                $"ClassicHarvest costs must resolve real currencies and stay >= 1 at x{m}");
        }
        var fireBase = engine.ComputeCosts(catalog, ClassicHarvestKind.Augment, "fire", 1.0);
        var fireHalf = engine.ComputeCosts(catalog, ClassicHarvestKind.Augment, "fire", 0.5);
        var fireDouble = engine.ComputeCosts(catalog, ClassicHarvestKind.Augment, "fire", 2.0);
        Check(fireHalf[0].Amount == ClassicHarvestEngine.ScaleCost(fireBase[0].Amount, 0.5)
            && fireDouble[0].Amount == fireBase[0].Amount * 2
            && fireHalf[1].Amount >= 1,
            "ClassicHarvest CostMultiplier scales Lifeforce accurately with minimum 1 for Sacred");

        // Prepare real ring base and modifiers from ItemCatalog / ItemRolls.
        var ring = catalog.All.First(b => b.Name == "Shadowed Ring" && ItemCrafter.Craftable(catalog, b));
        var probe = ItemCatalog.Create(ring) with { Rarity = ItemRarity.Rare, ItemLevel = 84, Identified = true };
        var pool = rolls.Pool(ring, probe).Select(p => p.Mod).Where(m => m.Domain == ring.ModDomain && !m.EssenceOnly).ToList();

        ModCatalog.Mod PickPrefix(string statName, int tierFromTop = 0) =>
            pool.Where(m => m.GenerationType == ItemRolls.Prefix && m.Stats.Any(s => s.Name == statName))
                .OrderByDescending(m => m.Level)
                .ElementAt(tierFromTop);

        ModCatalog.Mod PickSuffix(string statName, int tierFromTop = 0) =>
            pool.Where(m => m.GenerationType == ItemRolls.Suffix && m.Stats.Any(s => s.Name == statName))
                .OrderByDescending(m => m.Level)
                .ElementAt(tierFromTop);

        var lifeT1 = PickPrefix("base_maximum_life", 0);
        var lifeLow = PickPrefix("base_maximum_life", 4);
        var manaT1 = PickPrefix("base_maximum_mana", 0);
        var fireResT1 = PickSuffix("base_fire_damage_resistance_%", 0);
        var coldResT1 = PickSuffix("base_cold_damage_resistance_%", 0);
        var lightResT1 = PickSuffix("base_lightning_damage_resistance_%", 0);

        var flatFirePrefix = pool.First(m => m.GenerationType == ItemRolls.Prefix && m.Tags.Contains("fire") && !m.Tags.Contains("life"));
        var flatColdPrefix = pool.First(m => m.GenerationType == ItemRolls.Prefix && m.Tags.Contains("cold") && !m.Tags.Contains("life") && !m.Families.Intersect(flatFirePrefix.Families).Any());
        var attackPrefix = pool.First(m => m.GenerationType == ItemRolls.Prefix && m.Tags.Contains("attack") && !m.Tags.Contains("fire") && !m.Tags.Contains("life") && !m.Families.Intersect(flatFirePrefix.Families).Any() && !m.Families.Intersect(flatColdPrefix.Families).Any());

        var metaNoPre = catalog.Mods.All.First(m => m.Stats.Any(s => s.Id == Stat.ItemGenerationCannotChangePrefixes));
        var metaNoSuf = catalog.Mods.All.First(m => m.Stats.Any(s => s.Id == Stat.ItemGenerationCannotChangeSuffixes));
        var metaNoAtk = catalog.Mods.All.First(m => m.Stats.Any(s => s.Id == Stat.ItemGenerationCannotRollAttackAffixes));
        var implicitMod = ItemCatalog.Create(ring).Mods.FirstOrDefault(m => m.Section == ModSection.Implicit)
            ?? fireResT1.Roll(ModSection.Implicit, new Random(1));
        var enchantMod = coldResT1.Roll(ModSection.Enchant, new Random(2));
        var scourgeMod = lightResT1.Roll(ModSection.Scourge, new Random(3));

        var onCfg = new ClassicHarvestConfig { Enabled = true };
        var rng = new Random(20261219);

        // Hard refusals: disabled, family disabled, corrupted, mirrored, unique, unidentified, normal.
        var simpleRare = probe with
        {
            Mods = [implicitMod, lifeT1.Roll(ModSection.Explicit, rng), fireResT1.Roll(ModSection.Explicit, rng)],
        };
        Check(engine.TryCraft(catalog, rolls, simpleRare, ClassicHarvestKind.Augment, "cold", new ClassicHarvestConfig { Enabled = false }, rng).Item is null,
            "Disabled ClassicHarvest refuses craft");
        Check(engine.TryCraft(catalog, rolls, simpleRare, ClassicHarvestKind.Augment, "cold", onCfg with { EnableAugment = false }, rng).Item is null
            && engine.TryCraft(catalog, rolls, simpleRare, ClassicHarvestKind.Remove, "life", onCfg with { EnableRemove = false }, rng).Item is null
            && engine.TryCraft(catalog, rolls, simpleRare, ClassicHarvestKind.RemoveAdd, "fire", onCfg with { EnableRemoveAdd = false }, rng).Item is null
            && engine.TryCraft(catalog, rolls, simpleRare, ClassicHarvestKind.KeepPrefixes, null, onCfg with { EnableKeepPrefixesSuffixes = false }, rng).Item is null
            && engine.TryCraft(catalog, rolls, simpleRare, ClassicHarvestKind.KeepSuffixes, null, onCfg with { EnableKeepPrefixesSuffixes = false }, rng).Item is null,
            "Each family toggle independently blocks its craft family");
        Check(engine.TryCraft(catalog, rolls, simpleRare with { Corrupted = true }, ClassicHarvestKind.Augment, "cold", onCfg, rng).Item is null
            && engine.TryCraft(catalog, rolls, simpleRare with { Mirrored = true }, ClassicHarvestKind.Augment, "cold", onCfg, rng).Item is null
            && engine.TryCraft(catalog, rolls, simpleRare with { Rarity = ItemRarity.Unique }, ClassicHarvestKind.Augment, "cold", onCfg, rng).Item is null
            && engine.TryCraft(catalog, rolls, simpleRare with { Identified = false }, ClassicHarvestKind.Augment, "cold", onCfg, rng).Item is null
            && engine.TryCraft(catalog, rolls, simpleRare with { Rarity = ItemRarity.Normal, Mods = [] }, ClassicHarvestKind.Augment, "cold", onCfg, rng).Item is null,
            "ClassicHarvest refuses corrupted, mirrored, unique, unidentified, and normal items");

        // Augment: adds a modifier with requested tag, preserves existing non-explicit mods, refuses full 6-mod rare.
        var augRes = engine.TryCraft(catalog, rolls, simpleRare, ClassicHarvestKind.Augment, "cold", onCfg, rng);
        Check(augRes.Item is not null && augRes.Costs.Count == 2
            && augRes.Item.Mods.Count == simpleRare.Mods.Count + 1
            && augRes.Item.Mods.Any(m => m.Section == ModSection.Explicit && catalog.Mods.ByHash(m.Hash)?.Tags.Contains("cold") == true),
            "Augment adds a modifier with the requested tag and charges real Lifeforce");

        var fullRare = probe with
        {
            Mods =
            [
                implicitMod,
                lifeT1.Roll(ModSection.Explicit, rng),
                manaT1.Roll(ModSection.Explicit, rng),
                flatFirePrefix.Roll(ModSection.Explicit, rng),
                fireResT1.Roll(ModSection.Explicit, rng),
                coldResT1.Roll(ModSection.Explicit, rng),
                lightResT1.Roll(ModSection.Explicit, rng),
            ],
        };
        var fullRefusal = engine.TryCraft(catalog, rolls, fullRare, ClassicHarvestKind.Augment, "chaos", onCfg, rng);
        Check(fullRefusal.Item is null && fullRefusal.Costs.Count == 0,
            "Augment refuses full 3P/3S rare item without charging Lifeforce");

        // Remove: removes ONLY a matching explicit tag, never Fractured / Implicit / Enchant / Scourge.
        var protectedItem = probe with
        {
            FracturedCount = 1,
            Mods =
            [
                implicitMod,
                enchantMod,
                scourgeMod,
                lifeT1.Roll(ModSection.Explicit, rng), // fractured (index 0 among explicits)
                fireResT1.Roll(ModSection.Explicit, rng),
            ],
        };
        var remFracRefusal = engine.TryCraft(catalog, rolls, protectedItem, ClassicHarvestKind.Remove, "life", onCfg with { RespectMetamods = false }, rng);
        Check(remFracRefusal.Item is null && remFracRefusal.Costs.Count == 0,
            "Remove never deletes Fractured mod even when RespectMetamods is false");

        var remFire = engine.TryCraft(catalog, rolls, protectedItem, ClassicHarvestKind.Remove, "fire", onCfg, rng);
        Check(remFire.Item is not null
            && remFire.Item.Mods.Any(m => m.Section == ModSection.Implicit)
            && remFire.Item.Mods.Any(m => m.Section == ModSection.Enchant)
            && remFire.Item.Mods.Any(m => m.Section == ModSection.Scourge)
            && remFire.Item.Mods.Any(m => m.Section == ModSection.Explicit && m.Hash == lifeT1.Hash)
            && remFire.Item.Mods.All(m => m.Section != ModSection.Explicit || m.Hash != fireResT1.Hash),
            "Remove deletes only matching explicit tag and preserves Implicit/Enchant/Scourge/Fractured");

        // RespectMetamods on Remove: Prefixes/Suffixes Cannot Be Changed & Cannot Roll Attack.
        var lockedPreItem = probe with
        {
            Mods =
            [
                lifeT1.Roll(ModSection.Explicit, rng),
                metaNoPre.Roll(ModSection.Explicit, rng),
            ],
        };
        Check(engine.TryCraft(catalog, rolls, lockedPreItem, ClassicHarvestKind.Remove, "life", onCfg with { RespectMetamods = true }, rng).Item is null
            && engine.TryCraft(catalog, rolls, lockedPreItem, ClassicHarvestKind.Remove, "life", onCfg with { RespectMetamods = false }, rng).Item is not null,
            "RespectMetamods protects Prefixes Cannot Be Changed on Remove");

        var lockedAtkItem = probe with
        {
            Mods =
            [
                attackPrefix.Roll(ModSection.Explicit, rng),
                metaNoAtk.Roll(ModSection.Explicit, rng),
            ],
        };
        Check(engine.TryCraft(catalog, rolls, lockedAtkItem, ClassicHarvestKind.Remove, "attack", onCfg with { RespectMetamods = true }, rng).Item is null
            && engine.TryCraft(catalog, rolls, lockedAtkItem, ClassicHarvestKind.Remove, "attack", onCfg with { RespectMetamods = false }, rng).Item is not null,
            "RespectMetamods protects Cannot Roll Attack Mods on Remove");

        // Remove-Add: replaces a mod of the requested tag with another mod of the same tag.
        var raItem = probe with
        {
            Mods =
            [
                implicitMod,
                lifeT1.Roll(ModSection.Explicit, rng),
                fireResT1.Roll(ModSection.Explicit, rng),
            ],
        };
        var raRes = engine.TryCraft(catalog, rolls, raItem, ClassicHarvestKind.RemoveAdd, "fire", onCfg, rng);
        Check(raRes.Item is not null && raRes.Costs.Count == 2
            && raRes.Item.Mods.Count(m => m.Section == ModSection.Explicit) == 2
            && raRes.Item.Mods.Any(m => m.Section == ModSection.Explicit && catalog.Mods.ByHash(m.Hash)?.Tags.Contains("fire") == true)
            && raRes.Item.Mods.Any(m => m.Section == ModSection.Explicit && m.Hash == lifeT1.Hash),
            "Remove-Add replaces a modifier of the requested tag while keeping unrelated mods");
        Check(engine.TryCraft(catalog, rolls, raItem, ClassicHarvestKind.RemoveAdd, "chaos", onCfg, rng).Item is null,
            "Remove-Add refuses when no removable mod matches the requested tag");

        // Keep Prefixes / Keep Suffixes.
        var kpRes = engine.TryCraft(catalog, rolls, fullRare, ClassicHarvestKind.KeepPrefixes, null, onCfg, rng);
        Check(kpRes.Item is not null && kpRes.Costs.Count == 1, "Keep Prefixes succeeds on rare item");
        var origPrefixes = fullRare.Mods.Where(m => m.Section == ModSection.Explicit && catalog.Mods.ByHash(m.Hash)?.GenerationType == ItemRolls.Prefix).Select(m => m.Hash).Order().ToList();
        var newPrefixes = kpRes.Item!.Mods.Where(m => m.Section == ModSection.Explicit && catalog.Mods.ByHash(m.Hash)?.GenerationType == ItemRolls.Prefix).Select(m => m.Hash).Order().ToList();
        var newSuffixCount = kpRes.Item.Mods.Count(m => m.Section == ModSection.Explicit && catalog.Mods.ByHash(m.Hash)?.GenerationType == ItemRolls.Suffix);
        Check(origPrefixes.SequenceEqual(newPrefixes) && newSuffixCount is >= 1 and <= 3 && kpRes.Item.Mods.Any(m => m.Section == ModSection.Implicit),
            "Keep Prefixes preserves all prefixes and implicit while rerolling suffixes within cap 1..3");

        var ksRes = engine.TryCraft(catalog, rolls, fullRare, ClassicHarvestKind.KeepSuffixes, null, onCfg, rng);
        Check(ksRes.Item is not null && ksRes.Costs.Count == 1, "Keep Suffixes succeeds on rare item");
        var origSuffixes = fullRare.Mods.Where(m => m.Section == ModSection.Explicit && catalog.Mods.ByHash(m.Hash)?.GenerationType == ItemRolls.Suffix).Select(m => m.Hash).Order().ToList();
        var newSuffixes = ksRes.Item!.Mods.Where(m => m.Section == ModSection.Explicit && catalog.Mods.ByHash(m.Hash)?.GenerationType == ItemRolls.Suffix).Select(m => m.Hash).Order().ToList();
        var newPrefixCount = ksRes.Item.Mods.Count(m => m.Section == ModSection.Explicit && catalog.Mods.ByHash(m.Hash)?.GenerationType == ItemRolls.Prefix);
        Check(origSuffixes.SequenceEqual(newSuffixes) && newPrefixCount is >= 1 and <= 3,
            "Keep Suffixes preserves all suffixes while rerolling prefixes within cap 1..3");

        // AllowInfluencedItems toggle for Influenced & Synthesised items.
        var influencedItem = simpleRare with { Influences = ItemInfluence.Shaper };
        var synthItem = simpleRare with { Synthesised = true };
        Check(engine.TryCraft(catalog, rolls, influencedItem, ClassicHarvestKind.Augment, "cold", onCfg with { AllowInfluencedItems = false }, rng).Item is null
            && engine.TryCraft(catalog, rolls, synthItem, ClassicHarvestKind.Augment, "cold", onCfg with { AllowInfluencedItems = false }, rng).Item is null
            && engine.TryCraft(catalog, rolls, influencedItem, ClassicHarvestKind.Augment, "cold", onCfg with { AllowInfluencedItems = true }, rng).Item is not null
            && engine.TryCraft(catalog, rolls, synthItem, ClassicHarvestKind.Augment, "cold", onCfg with { AllowInfluencedItems = true }, rng).Item is not null,
            "AllowInfluencedItems gates influenced and synthesised items cleanly");

        // Cooperation with AffixTierWindowEngine: Keep Prefixes preserves low-tier prefix untouched while newly rolled suffixes obey T1-T2.
        var tierWindow = new AffixTierWindowConfig { Enabled = true, MinItemLevel = 80, MinTier = 1, MaxTier = 2, ApplyToCrafting = true };
        var lowPreRare = probe with
        {
            Mods =
            [
                lifeLow.Roll(ModSection.Explicit, rng),
                fireResT1.Roll(ModSection.Explicit, rng),
            ],
        };
        var kpWindowed = engine.TryCraft(catalog, rolls, lowPreRare, ClassicHarvestKind.KeepPrefixes, null, onCfg, rng, tierWindow);
        Check(kpWindowed.Item is not null && kpWindowed.Item.Mods.Any(m => m.Hash == lifeLow.Hash),
            "Keep Prefixes with AffixTierWindow keeps existing low-tier prefix untouched");
        var pool84 = rolls.Pool(ring, lowPreRare);
        foreach (var sm in kpWindowed.Item!.Mods.Where(m => m.Section == ModSection.Explicit && catalog.Mods.ByHash(m.Hash)?.GenerationType == ItemRolls.Suffix))
        {
            var mod = catalog.Mods.ByHash(sm.Hash)!;
            int tier = AffixTierWindowEngine.TierOfMod(pool84, mod);
            Check(tier is 0 or >= 1 and <= 2, $"Newly rolled suffix {mod.Id} obeys AffixTierWindow T1-T2 (got T{tier})");
        }

        // Neutral edits, PatchNotes (RU/EN, no Cyrillic in EN), ModCompatibilityRegistry, persistence round-trip, and idempotent Dispose.
        var neutralSnap = new BalanceSnapshot(
            new Dictionary<string, GemOverride>(), new AwakenedDropConfig(),
            new Dictionary<string, UniqueOverride>(), new IdolBalanceConfig(),
            new LootBalanceConfig(), new ExcitingBalanceConfig(), new GambaBalanceConfig(),
            new CosmeticsPetsConfig(), new CraftingPoolsConfig(), new LeagueMechanicsConfig(),
            new DifficultyCampaignConfig(), new ChallengesConfig(), new LadderConfig(),
            new SkipCampaignConfig(), new FastCampaignConfig(), new AfflictionConfig());
        var disabledEditedSnap = neutralSnap with
        {
            Crafting = new CraftingPoolsConfig { ClassicHarvest = new ClassicHarvestConfig { Enabled = false, CostMultiplier = 2.5 } },
        };
        var activeSnap = neutralSnap with
        {
            Crafting = new CraftingPoolsConfig { ClassicHarvest = new ClassicHarvestConfig { Enabled = true, CostMultiplier = 1.5, AllowInfluencedItems = true } },
        };

        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var offNotes = new PatchNotes(false, "Test", 1, webRoot);
        offNotes.Build(disabledEditedSnap, new AccessConfig());
        var activeNotesRu = new PatchNotes(true, "Test", 1, webRoot);
        activeNotesRu.Build(activeSnap, new AccessConfig());
        var activeNotesEn = new PatchNotes(false, "Test", 1, webRoot);
        activeNotesEn.Build(activeSnap, new AccessConfig());

        Check(RevisionHistoryService.CountActiveEdits(neutralSnap) == 0
            && RevisionHistoryService.CountActiveEdits(disabledEditedSnap) == 0
            && RevisionHistoryService.CountActiveEdits(activeSnap) == 1,
            "CountActiveEdits ignores disabled ClassicHarvest and counts enabled ClassicHarvest");
        Check(offNotes.Sections.Count == 0
            && activeNotesRu.Text.Contains("Жатвы", StringComparison.Ordinal)
            && activeNotesEn.Text.Contains("Classic Harvest Crafting", StringComparison.Ordinal)
            && !activeNotesEn.Text.Any(ch => ch is >= '\u0400' and <= '\u04FF'),
            "ClassicHarvest PatchNotes emit RU/EN when enabled with zero Cyrillic in EN and stay empty when disabled");

        var compatOff = ModCompatibilityRegistry.Evaluate(["harvestcrafts"], StudioSubsystemState.FromSnapshot(neutralSnap));
        var compatOn = ModCompatibilityRegistry.Evaluate(["harvestcrafts"], StudioSubsystemState.FromSnapshot(activeSnap));
        Check(compatOff.Detected.Single().Severity == ModCompatibilityRegistry.Info
            && compatOn.Detected.Single().Severity == ModCompatibilityRegistry.Conflict,
            "ModCompatibilityRegistry escalates harvestcrafts from info to conflict when ClassicHarvest is enabled");

        var savedCrafting = state.Current.Crafting;
        try
        {
            state.SetCraftingConfig(activeSnap.Crafting);
            state.ReloadAllFromDisk();
            Check(state.Current.Crafting.ClassicHarvest.Enabled
                && Math.Abs(state.Current.Crafting.ClassicHarvest.CostMultiplier - 1.5) < 1e-6
                && state.Current.Crafting.ClassicHarvest.AllowInfluencedItems,
                "ClassicHarvest JSON round-trip via BalanceStudioState");
        }
        finally
        {
            state.SetCraftingConfig(savedCrafting);
        }

        engine.Dispose();
        engine.Dispose();
        Check(true, "ClassicHarvestEngine.Dispose is idempotent");
    }

    static void ConvenienceChecks(string repoRoot)
    {
        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var jsonOpts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // 1. Neutral start, legacy/empty/null JSON compat, CountActiveEdits, SubsystemState.
        var defaultCfg = new ConvenienceConfig();
        var oldJson = ConvenienceConfig.Normalize(JsonSerializer.Deserialize<ConvenienceConfig>("""{"legacyField":123}""", jsonOpts));
        var emptyJson = ConvenienceConfig.Normalize(JsonSerializer.Deserialize<ConvenienceConfig>("{}", jsonOpts));
        var nullJson = ConvenienceConfig.Normalize(null);
        Check(!defaultCfg.SuppressShroudWalker && !defaultCfg.AutoOpenCampaignDoors && !defaultCfg.AnyActive && defaultCfg.ActiveCount == 0 && defaultCfg.IsDefault
            && oldJson.IsDefault && emptyJson.IsDefault && nullJson.IsDefault,
            "ConvenienceConfig neutral start and legacy/empty/null JSON compatibility");

        var neutralOmitted = new BalanceSnapshot(
            new Dictionary<string, GemOverride>(), new AwakenedDropConfig(),
            new Dictionary<string, UniqueOverride>(), new IdolBalanceConfig(),
            new LootBalanceConfig(), new ExcitingBalanceConfig(), new GambaBalanceConfig(),
            new CosmeticsPetsConfig(), new CraftingPoolsConfig(), new LeagueMechanicsConfig(),
            new DifficultyCampaignConfig(), new ChallengesConfig(), new LadderConfig(),
            new SkipCampaignConfig(), new FastCampaignConfig(), new AfflictionConfig());
        var neutralExplicit = neutralOmitted with { Convenience = defaultCfg };
        Check(!neutralOmitted.EffectiveConvenience.AnyActive
            && !neutralExplicit.EffectiveConvenience.AnyActive
            && RevisionHistoryService.CountActiveEdits(neutralOmitted) == 0
            && RevisionHistoryService.CountActiveEdits(neutralExplicit) == 0,
            "Neutral snapshot with omitted or default Convenience reports 0 active edits");

        var oneOnSnap = neutralExplicit with { Convenience = new() { SuppressShroudWalker = true } };
        var bothOnSnap = neutralExplicit with { Convenience = new() { SuppressShroudWalker = true, AutoOpenCampaignDoors = true } };
        Check(RevisionHistoryService.CountActiveEdits(oneOnSnap) == 1
            && RevisionHistoryService.CountActiveEdits(bothOnSnap) == 2,
            "CountActiveEdits tracks Convenience toggles independently");

        var subOff = StudioSubsystemState.FromSnapshot(neutralExplicit);
        var subBoth = StudioSubsystemState.FromSnapshot(bothOnSnap);
        Check(!subOff.SuppressShroudWalker && !subOff.AutoOpenCampaignDoors
            && !subOff.IsActive("suppressShroudWalker") && !subOff.IsActive("autoOpenCampaignDoors")
            && subBoth.SuppressShroudWalker && subBoth.AutoOpenCampaignDoors
            && subBoth.IsActive("suppressShroudWalker") && subBoth.IsActive("autoOpenCampaignDoors"),
            "StudioSubsystemState tracks Convenience toggles");

        // 2. PatchNotes (RU/EN) strictly empty when default, populated without Cyrillic in EN when active.
        var accessDefaults = new AccessConfig();
        var defaultNotesRu = new PatchNotes(true, "Test", 1, webRoot);
        defaultNotesRu.Build(neutralExplicit, accessDefaults);
        var defaultNotesEn = new PatchNotes(false, "Test", 1, webRoot);
        defaultNotesEn.Build(neutralExplicit, accessDefaults);
        Check(!defaultNotesRu.Text.Contains("Shroud Walker", StringComparison.Ordinal)
            && !defaultNotesRu.Text.Contains("Автооткрытие", StringComparison.Ordinal)
            && !defaultNotesEn.Text.Contains("Shroud Walker", StringComparison.Ordinal)
            && !defaultNotesEn.Text.Contains("Auto-open", StringComparison.Ordinal),
            "Neutral PatchNotes omit Convenience entries");

        var activeNotesRu = new PatchNotes(true, "Test", 1, webRoot);
        activeNotesRu.Build(bothOnSnap, accessDefaults);
        var activeNotesEn = new PatchNotes(false, "Test", 1, webRoot);
        activeNotesEn.Build(bothOnSnap, accessDefaults);
        Check(activeNotesRu.Text.Contains("Shroud Walker", StringComparison.Ordinal)
            && activeNotesRu.Text.Contains("Автооткрытие", StringComparison.Ordinal)
            && activeNotesEn.Text.Contains("Shroud Walker", StringComparison.Ordinal)
            && activeNotesEn.Text.Contains("Auto-open", StringComparison.Ordinal)
            && !activeNotesEn.Text.Any(ch => ch is >= '\u0400' and <= '\u04FF'),
            "Active PatchNotes emit RU and EN Convenience entries (no Cyrillic in EN)");

        // 3. Bench recipe unlock filtering (synthetic + real BenchCrafting counts 44 campaign / 130 all).
        var synthIds = new[] { 0, -1, 10, 20, 30, 139, 148, 200, 20 };
        var synthSources = new (int, string?)[]
        {
            (10, "1_1_2"),
            (20, "2_10_1"),
            (148, "2_11_endgame_town"),
            (139, "1_Labyrinth_boss_3"),
            (30, "EndGame_Labyrinth_boss_3"),
            (200, "MapWorldsStrand"),
        };
        var synthCampaign = CraftingPoolsEngine.ResolveUnlockRecipeIds(synthIds, synthSources, includeAll: false);
        var synthAll = CraftingPoolsEngine.ResolveUnlockRecipeIds(synthIds, synthSources, includeAll: true);
        Check(synthCampaign.SequenceEqual([10, 20, 148])
            && synthAll.SequenceEqual([10, 20, 30, 139, 148, 200]),
            "ResolveUnlockRecipeIds separates campaign recipes from Labyrinth and maps");

        if (Program.Bench is null && Program.Items is not null && Program.Rolls is not null)
            Program.Bench = new BenchCrafting(Program.Items, Program.Rolls);
        if (Program.Bench is not null)
        {
            var realCampaign = CraftingPoolsEngine.ResolveUnlockRecipeIds(Program.Bench, includeAll: false);
            var realAll = CraftingPoolsEngine.ResolveUnlockRecipeIds(Program.Bench, includeAll: true);
            Check(realCampaign.Count == 44 && realAll.Count == 130,
                $"Real BenchCrafting recipe unlock counts expected 44/130, got {realCampaign.Count}/{realAll.Count}");
        }

        // 4. Shroud Walker clearing touches ONLY ShroudWalkerUntil and preserves sibling fields.
        var fakeTable = new FakeSpecialsTable();
        var fakePlayer = new object();
        var unknownPlayer = new object();
        var fakeState = new FakeStolenState
        {
            ShroudWalkerUntil = 999.0,
            LastShroudWalkerAt = 12.5,
            SoulEaterUntil = 888.0,
            RecoveryUntil = 777.0,
        };
        fakeTable.Set(fakePlayer, fakeState);
        var tryGet = typeof(FakeSpecialsTable).GetMethod(nameof(FakeSpecialsTable.TryGetValue))!;
        var shroudField = typeof(FakeStolenState).GetField(nameof(FakeStolenState.ShroudWalkerUntil))!;
        Check(ConvenienceService.TryClearShroudWalkerState(fakeTable, tryGet, shroudField, fakePlayer)
            && fakeState.ShroudWalkerUntil == 0.0
            && fakeState.LastShroudWalkerAt == 12.5
            && fakeState.SoulEaterUntil == 888.0
            && fakeState.RecoveryUntil == 777.0,
            "Shroud Walker suppression clears only ShroudWalkerUntil and leaves other stolen mods intact");
        Check(!ConvenienceService.TryClearShroudWalkerState(fakeTable, tryGet, shroudField, fakePlayer)
            && !ConvenienceService.TryClearShroudWalkerState(fakeTable, tryGet, shroudField, unknownPlayer),
            "Shroud Walker suppression is a no-op when already zero or player absent");

        // 5. Auto-open campaign door safety filters.
        Check(ConvenienceService.IsAutoDoorAreaAllowed("1_1_2", false, false, false, false, false, null)
            && ConvenienceService.IsAutoDoorAreaAllowed("1_3_3_1", false, false, false, false, false, null)
            && ConvenienceService.IsAutoDoorAreaAllowed("2_6_1", false, false, false, false, false, null)
            && ConvenienceService.IsAutoDoorAreaAllowed("2_10_2", false, false, false, false, false, null),
            "Auto-door area filter permits ordinary campaign combat areas");
        Check(!ConvenienceService.IsAutoDoorAreaAllowed("1_1_2", true, false, false, false, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("1_1_2", false, true, false, false, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("1_1_2", false, false, true, false, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("1_1_2", false, false, false, true, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("1_1_2", false, false, false, false, true, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("1_1_2", false, false, false, false, false, 1)
            && !ConvenienceService.IsAutoDoorAreaAllowed("1_Labyrinth_boss_3", false, false, false, false, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("EndGame_Labyrinth_boss_3", false, false, false, false, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("1_3_town", false, false, false, false, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("2_11_endgame_town", false, false, false, false, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("HeistHub", false, false, false, false, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("IncursionTemple", false, false, false, false, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("MapWorldsBeach", false, false, false, false, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("HideoutEmpty", false, false, false, false, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed("", false, false, false, false, false, null)
            && !ConvenienceService.IsAutoDoorAreaAllowed(null, false, false, false, false, false, null),
            "Auto-door area filter strictly rejects maps, towns, hubs, Lab, Trials, Heist, Incursion, and endgame");

        string[] allowedDoors =
        [
            "Metadata/MiscellaneousObjects/Door",
            "Metadata/MiscellaneousObjects/Door_grate_temp",
            "Metadata/MiscellaneousObjects/Lights/IncaDoorLight",
            "Metadata/MiscellaneousObjects/Lights/ScepterDoorLight",
            "Metadata/MiscellaneousObjects/Smashable",
            "Metadata/MiscellaneousObjects/SmashableNoHighlight",
        ];
        string[] deniedDoors =
        [
            "Metadata/Terrain/Act8/Area3/Objects/GoldenDoor",
            "Metadata/Terrain/Labyrinth/Objects/SilverDoor",
            "Metadata/Terrain/Labyrinth/Objects/Puzzle_Parts/Door_Closed",
            "Metadata/Terrain/Labyrinth/Objects/LabyrinthIntroDoor",
            "Metadata/Terrain/Labyrinth/Objects/HiddenDoor_Long",
            "Metadata/Terrain/Labyrinth/Objects/LabyrinthSmashableDoor",
            "Metadata/MiscellaneousObjects/HeistDoor",
            "Metadata/MiscellaneousObjects/IncursionDoor",
            "Metadata/MiscellaneousObjects/BossArenaDoor",
            "Metadata/MiscellaneousObjects/BanditDoor",
            "Metadata/QuestObjects/SomeQuestDoor",
            "Metadata/MiscellaneousObjects/Seal",
            "Metadata/MiscellaneousObjects/Blockage",
        ];
        Check(allowedDoors.All(ConvenienceService.IsAllowedCampaignDoorType)
            && deniedDoors.All(d => !ConvenienceService.IsAllowedCampaignDoorType(d)),
            "Auto-door type whitelist allows 6 ordinary doors and strictly blocks GoldenDoor/Lab/Trial/Heist/Incursion/Boss/Quest doors");

        var questTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Metadata/MiscellaneousObjects/Door_grate_temp" };
        Check(ConvenienceService.ShouldAutoOpenDoor("Metadata/MiscellaneousObjects/Door", 30, 0, 0, 0, 30, false, questTypes, false, false, false, false)
            && !ConvenienceService.ShouldAutoOpenDoor("Metadata/MiscellaneousObjects/Door", 31, 0, 0, 0, 30, false, questTypes, false, false, false, false)
            && !ConvenienceService.ShouldAutoOpenDoor("Metadata/MiscellaneousObjects/Door", 5, 0, 0, 0, 30, true, questTypes, false, false, false, false)
            && !ConvenienceService.ShouldAutoOpenDoor("Metadata/MiscellaneousObjects/Door_grate_temp", 5, 0, 0, 0, 30, false, questTypes, false, false, false, false)
            && !ConvenienceService.ShouldAutoOpenDoor("Metadata/MiscellaneousObjects/Door", 5, 0, 0, 0, 30, false, questTypes, true, false, false, false)
            && !ConvenienceService.ShouldAutoOpenDoor("Metadata/MiscellaneousObjects/Door", 5, 0, 0, 0, 30, false, questTypes, false, true, false, false)
            && !ConvenienceService.ShouldAutoOpenDoor("Metadata/MiscellaneousObjects/Door", 5, 0, 0, 0, 30, false, questTypes, false, true, true, true)
            && !ConvenienceService.ShouldAutoOpenDoor("Metadata/MiscellaneousObjects/Door", 5, 0, 0, 0, 30, false, questTypes, false, false, true, true)
            && ConvenienceService.ShouldAutoOpenDoor("Metadata/MiscellaneousObjects/Door", 5, 0, 0, 0, 30, false, questTypes, false, false, false, true)
            && ConvenienceService.IsNearAnyPoint(25, 0, [(0, 0)], 25)
            && !ConvenienceService.IsNearAnyPoint(26, 0, [(0, 0)], 25),
            "ShouldAutoOpenDoor enforces range, transitioned, quest, feature area, and trial BarDoor guards");

        // 6. Waypoints & Quests rollback partitioning and preserved flags.
        Check(ConvenienceService.TryGetCampaignAreaAct("1_1_1", out int a1) && a1 == 1
            && ConvenienceService.TryGetCampaignAreaAct("1_5_2", out int a5) && a5 == 5
            && ConvenienceService.TryGetCampaignAreaAct("2_6_town", out int a6) && a6 == 6
            && ConvenienceService.TryGetCampaignAreaAct("2_10_2", out int a10) && a10 == 10
            && ConvenienceService.TryGetCampaignAreaAct("2_11_endgame_town", out int a11) && a11 == 11
            && !ConvenienceService.TryGetCampaignAreaAct("Labyrinth_Airlock", out _)
            && !ConvenienceService.TryGetCampaignAreaAct("Delve_Hub", out _)
            && !ConvenienceService.TryGetCampaignAreaAct("HeistHub", out _)
            && !ConvenienceService.TryGetCampaignAreaAct("Menagerie_Hub", out _)
            && !ConvenienceService.TryGetCampaignAreaAct("MapWorldsBeach", out _)
            && !ConvenienceService.TryGetCampaignAreaAct("SanctumFoyer_Fellshrine", out _),
            "TryGetCampaignAreaAct parses acts 1-11 and ignores hubs/maps");

        var wpPlan = ConvenienceService.PartitionWaypointsReset(
            ["1_1_town", "1_5_town", "2_6_town", "2_10_town", "2_11_endgame_town", "Labyrinth_Airlock", "Delve_Hub", "HeistHub", "Menagerie_Hub"],
            ["1_1_1", "1_5_2", "2_6_1", "2_11_endgame_town", "MapWorldsStrand"],
            ["Visited-1_1_1", "Visited-5_2_1", "Visited-6_1_1", "Visited-11_endgame_town", "Visited-MapWorldsStrand", "Visited-MapTrial1", "Visited-DoryaniMachinarium", "a5q6-CompletedBoss", "a6q1-Started", "EndGameAvailable"],
            targetAct: 5);
        Check(wpPlan.KeptWaypoints.Contains("1_5_town")
            && wpPlan.KeptWaypoints.Contains("Labyrinth_Airlock")
            && wpPlan.KeptWaypoints.Contains("Delve_Hub")
            && wpPlan.RemovedWaypoints.SequenceEqual(["2_6_town", "2_10_town", "2_11_endgame_town"])
            && wpPlan.RemovedVisited.SequenceEqual(["2_6_1", "2_11_endgame_town"])
            && wpPlan.KeptVisited.Contains("MapWorldsStrand")
            && wpPlan.DerivedFlagsToClear.SequenceEqual(["Visited-6_1_1", "Visited-11_endgame_town"]),
            "PartitionWaypointsReset trims later acts and derived Visited flags while preserving story/maps/hubs");

        var wpPlan10 = ConvenienceService.PartitionWaypointsReset(["2_10_town", "2_11_endgame_town"], ["2_10_2", "2_11_endgame_town"], ["Visited-10_2", "Visited-11_endgame_town"], targetAct: 10);
        Check(wpPlan10.RemovedWaypoints.SequenceEqual(["2_11_endgame_town"])
            && wpPlan10.DerivedFlagsToClear.SequenceEqual(["Visited-11_endgame_town"]),
            "PartitionWaypointsReset at Act 10 removes Act 11 endgame town waypoint and visited flag");

        string[] allFlags =
        [
            "a1q1-KilledHillock", "a2b-HelpedAlira", "AfterBanditFight", "BanditAfterFightTalk", "BanditPostChat", "BanditVoteCalled",
            "a4q3q4-Test", "a4-BeastShake1", "a5q6-CompletedBoss", "SinOnKitavaDefeat", "a5ApproachLilly",
            "a6q1-Started", "a10q3-UsedRewardBook", "EndGameAvailable",
            "NormalLabyrinthCompletedPrison", "LabyrinthAccess", "SarnLabyrinthStatueOpened", "AtlasUnlocked",
            "EndGameEnabled", "ScionUnlocked", "CanSeeFaustusInHideout", "UberUberBossSingleEventCompleted",
            "CanChangePantheon", "QuestRefundsCredited", "skip-campaign:applied",
            "DelveTutorial", "HeistIntro", "IncursionTempleDone", "BetrayalBoard", "MavenKilled",
            "SirusCompleted", "EaterOfWorlds", "SearingExarch", "Voidstone1", "WildwoodEntered", "ArticleRead1",
        ];
        var q5 = ConvenienceService.PartitionQuestsReset(allFlags, targetAct: 5);
        Check(q5.FlagsToClear.SequenceEqual(["EndGameAvailable", "a10q3-UsedRewardBook", "a6q1-Started"])
            && q5.ClearsKitavaAct10Penalty && !q5.ClearsKitavaAct5Flags,
            "PartitionQuestsReset at Act 5 clears only Acts 6-10 and EndGameAvailable");

        var q4 = ConvenienceService.PartitionQuestsReset(allFlags, targetAct: 4);
        Check(q4.FlagsToClear.Contains("SinOnKitavaDefeat") && q4.FlagsToClear.Contains("a5ApproachLilly")
            && q4.FlagsToClear.Contains("a5q6-CompletedBoss") && q4.ClearsKitavaAct5Flags,
            "PartitionQuestsReset at Act 4 clears Act 5 Kitava and Lilly flags");

        var q1 = ConvenienceService.PartitionQuestsReset(allFlags, targetAct: 1);
        Check(q1.FlagsToClear.Contains("a2b-HelpedAlira") && q1.FlagsToClear.Contains("AfterBanditFight")
            && q1.FlagsToClear.Contains("BanditVoteCalled") && !q1.FlagsToClear.Contains("a1q1-KilledHillock"),
            "PartitionQuestsReset at Act 1 clears Act 2 bandit flags while preserving Act 1");

        var q0 = ConvenienceService.PartitionQuestsReset(allFlags, targetAct: 0);
        Check(q0.FlagsToClear.Count == 14
            && q0.FlagsToClear.Contains("a1q1-KilledHillock")
            && q0.FlagsToClear.Contains("a4q3q4-Test")
            && q0.FlagsToClear.Contains("a4-BeastShake1")
            && !q0.FlagsToClear.Contains("NormalLabyrinthCompletedPrison")
            && !q0.FlagsToClear.Contains("LabyrinthAccess")
            && !q0.FlagsToClear.Contains("SarnLabyrinthStatueOpened")
            && !q0.FlagsToClear.Contains("AtlasUnlocked")
            && !q0.FlagsToClear.Contains("EndGameEnabled")
            && !q0.FlagsToClear.Contains("ScionUnlocked")
            && !q0.FlagsToClear.Contains("QuestRefundsCredited")
            && !q0.FlagsToClear.Contains("skip-campaign:applied")
            && !q0.FlagsToClear.Contains("MavenKilled")
            && !q0.FlagsToClear.Contains("Voidstone1"),
            $"PartitionQuestsReset at Act 0 clears all 14 campaign flags and preserves Lab/Atlas/league/endgame (got {q0.FlagsToClear.Count})");

        // 7. CLI argument validation & admin-only command classification.
        Check(ConvenienceService.ParseRecipesUnlockArgs([], out bool rAll) && !rAll
            && ConvenienceService.ParseRecipesUnlockArgs(["ALL"], out rAll) && rAll
            && !ConvenienceService.ParseRecipesUnlockArgs(["foo"], out _)
            && !ConvenienceService.ParseRecipesUnlockArgs(["all", "extra"], out _),
            "ParseRecipesUnlockArgs validation");
        Check(ConvenienceService.ParseToggleArgs([], out bool? tog) && tog is null
            && ConvenienceService.ParseToggleArgs(["on"], out tog) && tog == true
            && ConvenienceService.ParseToggleArgs(["OFF"], out tog) && tog == false
            && ConvenienceService.ParseToggleArgs(["1"], out tog) && tog == true
            && ConvenienceService.ParseToggleArgs(["0"], out tog) && tog == false
            && !ConvenienceService.ParseToggleArgs(["toggle"], out _)
            && !ConvenienceService.ParseToggleArgs(["on", "off"], out _),
            "ParseToggleArgs validation");
        Check(ConvenienceService.TryParseActArgument(["1"], 1, 10, out int actOk) && actOk == 1
            && ConvenienceService.TryParseActArgument(["0"], 0, 10, out int actZero) && actZero == 0
            && !ConvenienceService.TryParseActArgument(["0"], 1, 10, out _)
            && !ConvenienceService.TryParseActArgument(["11"], 0, 10, out _)
            && !ConvenienceService.TryParseActArgument(["-1"], 0, 10, out _)
            && !ConvenienceService.TryParseActArgument(["abc"], 0, 10, out _)
            && !ConvenienceService.TryParseActArgument([], 0, 10, out _)
            && !ConvenienceService.TryParseActArgument(["5", "6"], 0, 10, out _),
            "TryParseActArgument validation");

        var openAccess = new AccessConfig { CommandFirewallEnabled = false };
        Check(!AccessControl.GuestCommandAllowed(openAccess, "recipes_unlock")
            && !AccessControl.GuestCommandAllowed(openAccess, "shroud_walker")
            && !AccessControl.GuestCommandAllowed(openAccess, "auto_doors")
            && !AccessControl.GuestCommandAllowed(openAccess, "waypoints_reset")
            && !AccessControl.GuestCommandAllowed(openAccess, "quests_reset"),
            "All 5 convenience commands are classified as studio admin commands");

        // 8. Dispose() cleanly unsubscribes all GameEvents & Command handles (zero leftover owners).
        const string owner = "__bs_qol_dispose_check__";
        int beforeOwnerCount = GameEventOwners.Count(owner);
        var disposeState = new BalanceStudioState(_ => { });
        var disposeAccess = new AccessControl(_ => { });
        var svc = new ConvenienceService(disposeState, _ => { });
        svc.Register(owner, disposeAccess);
        int activeOwnerCount = GameEventOwners.Count(owner);
        svc.Dispose();
        svc.Dispose(); // idempotent
        int afterOwnerCount = GameEventOwners.Count(owner);
        Check(beforeOwnerCount == 0 && activeOwnerCount >= 5 && afterOwnerCount == 0,
            $"ConvenienceService.Dispose releases all hooks ({beforeOwnerCount} -> {activeOwnerCount} -> {afterOwnerCount})");
    }

    static async Task ChatHubChecks(string repoRoot)
    {
        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var jsonOpts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // 1. Neutral start, old/empty/null/clamped JSON compat, Vanilla profile, CountActiveEdits, SubsystemState, PatchNotes.
        var defaultCfg = new ChatHubConfig();
        var emptyCfg = ChatHubConfig.Normalize(JsonSerializer.Deserialize<ChatHubConfig>("{}", jsonOpts));
        var oldCfg = ChatHubConfig.Normalize(JsonSerializer.Deserialize<ChatHubConfig>("""{"legacyField":123}""", jsonOpts));
        var nullCfg = ChatHubConfig.Normalize(null);
        var clampedCfg = ChatHubConfig.Normalize(new ChatHubConfig
        {
            Enabled = false,
            DefaultGlobalChannel = -5,
            DefaultTradeChannel = 50000,
        });
        Check(!defaultCfg.Enabled && defaultCfg.IsDefault && !defaultCfg.AnyActive
            && !emptyCfg.Enabled && emptyCfg.IsDefault
            && !oldCfg.Enabled && oldCfg.IsDefault
            && !nullCfg.Enabled && nullCfg.IsDefault
            && clampedCfg.DefaultGlobalChannel == 1 && clampedCfg.DefaultTradeChannel == 9999,
            "ChatHubConfig neutral defaults, legacy/empty/null JSON, and channel clamping");

        var vanillaSnap = BuiltInLeagueProfiles.Find("vanilla")!.Build();
        Check(!vanillaSnap.EffectiveChatHub.Enabled,
            "Vanilla built-in league profile resets ChatHub.Enabled to false");

        var neutralSnap = new BalanceSnapshot(
            new Dictionary<string, GemOverride>(), new AwakenedDropConfig(),
            new Dictionary<string, UniqueOverride>(), new IdolBalanceConfig(),
            new LootBalanceConfig(), new ExcitingBalanceConfig(), new GambaBalanceConfig(),
            new CosmeticsPetsConfig(), new CraftingPoolsConfig(), new LeagueMechanicsConfig(),
            new DifficultyCampaignConfig(), new ChallengesConfig(), new LadderConfig(),
            new SkipCampaignConfig(), new FastCampaignConfig(), new AfflictionConfig(),
            ChatHub: defaultCfg);
        var disabledEditedSnap = neutralSnap with { ChatHub = new ChatHubConfig { Enabled = false, DefaultGlobalChannel = 77 } };
        var activeSnap = neutralSnap with { ChatHub = new ChatHubConfig { Enabled = true, DefaultGlobalChannel = 5, DefaultTradeChannel = 2 } };
        Check(RevisionHistoryService.CountActiveEdits(neutralSnap) == 0
            && RevisionHistoryService.CountActiveEdits(disabledEditedSnap) == 0
            && RevisionHistoryService.CountActiveEdits(activeSnap) == 1,
            "CountActiveEdits counts ChatHub only when Enabled == true");

        var subOff = StudioSubsystemState.FromSnapshot(neutralSnap);
        var subOn = StudioSubsystemState.FromSnapshot(activeSnap);
        Check(!subOff.ChatHub && !subOff.IsActive("chatHub")
            && subOn.ChatHub && subOn.IsActive("chatHub"),
            "StudioSubsystemState tracks ChatHub activity");

        var accessDefaults = new AccessConfig();
        var offRu = new PatchNotes(true, "Test", 1, webRoot);
        offRu.Build(neutralSnap, accessDefaults);
        var offEn = new PatchNotes(false, "Test", 1, webRoot);
        offEn.Build(neutralSnap, accessDefaults);
        Check(!offRu.Text.Contains("Серверный чат-хаб", StringComparison.Ordinal)
            && !offEn.Text.Contains("Server chat hub", StringComparison.Ordinal),
            "Neutral PatchNotes omit ChatHub entry");

        var onRu = new PatchNotes(true, "Test", 1, webRoot);
        onRu.Build(activeSnap, accessDefaults);
        var onEn = new PatchNotes(false, "Test", 1, webRoot);
        onEn.Build(activeSnap, accessDefaults);
        Check(onRu.Text.Contains("Серверный чат-хаб", StringComparison.Ordinal)
            && onEn.Text.Contains("Server chat hub", StringComparison.Ordinal)
            && !onEn.Text.Any(ch => ch is >= '\u0400' and <= '\u04FF'),
            "Active PatchNotes emit RU and EN ChatHub entries (0 Cyrillic in EN)");

        // Backup & restore chat config file around isolated service tests.
        string chatPath = BalanceStudioState.ChatHubFilePath;
        bool hadChatFile = File.Exists(chatPath);
        string? prevChatContent = hadChatFile ? File.ReadAllText(chatPath) : null;
        try
        {
            if (File.Exists(chatPath)) File.Delete(chatPath);
            // Empty/whitespace file must load cleanly as neutral default.
            Directory.CreateDirectory(Path.GetDirectoryName(chatPath)!);
            File.WriteAllText(chatPath, "   ");
            var state = new BalanceStudioState(_ => { });
            Check(!state.Current.EffectiveChatHub.Enabled, "Whitespace chat JSON falls back to neutral default");

            // 2. RevisionHistoryService capture + restore round-trip.
            string histDir = Path.Combine(Path.GetTempPath(), "bs-chathub-hist-" + Guid.NewGuid().ToString("N"));
            try
            {
                var access = new AccessControl(_ => { });
                var rev = new RevisionHistoryService(state, access, _ => { }, histDir);
                state.SetChatHubConfig(new ChatHubConfig { Enabled = false });
                var rOff = rev.RecordSnapshot("chathub", "save", isSafety: false);
                state.SetChatHubConfig(new ChatHubConfig { Enabled = true, DefaultGlobalChannel = 9 });
                Check(state.Current.EffectiveChatHub.Enabled && state.Current.EffectiveChatHub.DefaultGlobalChannel == 9,
                    "ChatHub config saved and reloaded");
                Check(rev.TryLoadRevision(rOff.Id, out var loadedRev, out _), "Load ChatHub revision");
                rev.RestoreFilesToDisk(loadedRev!);
                Check(!state.Current.EffectiveChatHub.Enabled, "Revision restore rolls back ChatHub config");
            }
            finally
            {
                if (Directory.Exists(histDir)) Directory.Delete(histDir, recursive: true);
            }

            // 3. Zero-allocation fast path on ClientMessage when no moderation filters are active.
            const string owner = "__bs_chathub_check__";
            var svc = new ChatHubService(state, _ => { });
            try
            {
                svc.Register(owner);
                Check(!svc.IsRunning && ChatRoutes.Current is null, "Neutral ChatHub does not register ChatRoutes.Use");

                var dummyMsg = new ClientMessage(null!, "#hello world", []);
                for (int i = 0; i < 5; i++)
                    _ = svc.OnClientMessage(dummyMsg);
                long allocBefore = GC.GetAllocatedBytesForCurrentThread();
                bool taken = false;
                for (int i = 0; i < 200; i++)
                    taken |= svc.OnClientMessage(dummyMsg).Result;
                long allocAfter = GC.GetAllocatedBytesForCurrentThread();
                Check(!taken && allocAfter == allocBefore,
                    $"ClientMessage fast path must allocate 0 bytes (delta={allocAfter - allocBefore})");

                // 4. Real TCP ChatWire round-trip with EN (0) and RU (4) clients.
                svc.ApplyConfig(new ChatHubConfig
                {
                    Enabled = true,
                    MergeLanguages = true,
                    AutoJoinGlobal = true,
                    DefaultGlobalChannel = 1,
                    AutoJoinTrade = false,
                    DefaultTradeChannel = 7,
                    AutoJoinOnSay = true,
                    AllowWhisperAcrossLanguages = true,
                    BroadcastJoinNotice = true,
                });
                Check(svc.IsRunning && svc.BoundPort > 0 && ChatRoutes.Current == ("127.0.0.1", svc.BoundPort),
                    "Enabled ChatHub binds loopback TCP port and registers ChatRoutes.Use");

                static async Task<ChatFrame> WaitFrameAsync(System.Threading.Channels.ChannelReader<ChatFrame> reader, Func<ChatFrame, bool> match, string label)
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    while (true)
                    {
                        var frame = await reader.ReadAsync(cts.Token);
                        if (match(frame)) return frame;
                    }
                }

                var enRx = System.Threading.Channels.Channel.CreateUnbounded<ChatFrame>();
                var ruRx = System.Threading.Channels.Channel.CreateUnbounded<ChatFrame>();
                using var enLink = await ChatLink.ConnectAsync("127.0.0.1", svc.BoundPort, "EnHero", f => { enRx.Writer.TryWrite(f); return Task.CompletedTask; }, _ => { }, CancellationToken.None);
                using var ruLink = await ChatLink.ConnectAsync("127.0.0.1", svc.BoundPort, "RuHero", f => { ruRx.Writer.TryWrite(f); return Task.CompletedTask; }, _ => { }, CancellationToken.None);

                enLink.Send(new ChatFrame(ChatFrame.Join, Kind: ChatChannelKind.Global, Channel: 1, Language: 0));
                ruLink.Send(new ChatFrame(ChatFrame.Join, Kind: ChatChannelKind.Global, Channel: 1, Language: 4));
                await Task.Delay(80);

                // 4a. MergeLanguages = true preserves item links across EN (0) -> RU (4).
                var linkItems = new[] { new ChatFrameItem(5, "encoded-item-payload-1") };
                enLink.Send(new ChatFrame(ChatFrame.Say, Kind: ChatChannelKind.Global, Text: "WTS: _", Items: linkItems, Language: 0));
                var enEcho = await WaitFrameAsync(enRx.Reader, f => f.Type == ChatFrame.Line && f.Kind == ChatChannelKind.Global, "EN global echo");
                var ruGot = await WaitFrameAsync(ruRx.Reader, f => f.Type == ChatFrame.Line && f.Kind == ChatChannelKind.Global, "RU global receive");
                Check(enEcho.Name == "EnHero" && ruGot.Name == "EnHero"
                    && ruGot.Text == "WTS: _"
                    && ruGot.Items is { Count: 1 } && ruGot.Items[0].At == 5 && ruGot.Items[0].Item == "encoded-item-payload-1",
                    "MergeLanguages=true relays Global line with item link intact from EN to RU");

                var status = svc.GetStatus();
                Check(status.Running && status.ConnectedSessions == 2 && status.GlobalChannelUsers == 2 && status.MessagesRelayed >= 1,
                    "ChatHub live status counters reflect connected sessions and relayed messages");

                // 4b. AutoJoinOnSay: Trade without prior Join connects to default channel 7.
                ruLink.Send(new ChatFrame(ChatFrame.Join, Kind: ChatChannelKind.Trade, Channel: 7, Language: 4));
                await Task.Delay(60);
                enLink.Send(new ChatFrame(ChatFrame.Say, Kind: ChatChannelKind.Trade, Text: "trade-autojoin", Language: 0));
                var ruTrade = await WaitFrameAsync(ruRx.Reader, f => f.Type == ChatFrame.Line && f.Kind == ChatChannelKind.Trade && f.Text == "trade-autojoin", "RU trade auto-join");
                Check(ruTrade.Name == "EnHero", "AutoJoinOnSay delivers Trade message to default channel without prior Join");

                // 4c. Cross-language whisper preserves item link.
                enLink.Send(new ChatFrame(ChatFrame.Whisper, Name: "RuHero", Text: "pst: _", Items: linkItems));
                var ruWhisp = await WaitFrameAsync(ruRx.Reader, f => f.Type == ChatFrame.Whisper && f.Name == "EnHero", "RU whisper receive");
                var enWhisped = await WaitFrameAsync(enRx.Reader, f => f.Type == ChatFrame.Whispered && f.Name == "RuHero", "EN whispered echo");
                Check(ruWhisp.Items is { Count: 1 } && ruWhisp.Items[0].Item == "encoded-item-payload-1"
                    && enWhisped.Items is { Count: 1 } && enWhisped.Items[0].Item == "encoded-item-payload-1",
                    "Cross-language whisper relays item links to both target and sender");

                // 4d. MergeLanguages = false isolates EN (0) and RU (4) Global rooms.
                svc.ApplyConfig(state.Current.EffectiveChatHub with { MergeLanguages = false });
                await Task.Delay(40);
                enLink.Send(new ChatFrame(ChatFrame.Say, Kind: ChatChannelKind.Global, Text: "en-only-msg", Language: 0));
                await WaitFrameAsync(enRx.Reader, f => f.Type == ChatFrame.Line && f.Text == "en-only-msg", "EN isolated echo");
                using (var waitIso = new CancellationTokenSource(TimeSpan.FromMilliseconds(220)))
                {
                    bool leaked = false;
                    try
                    {
                        while (true)
                        {
                            var f = await ruRx.Reader.ReadAsync(waitIso.Token);
                            if (f.Type == ChatFrame.Line && f.Text == "en-only-msg") { leaked = true; break; }
                        }
                    }
                    catch (OperationCanceledException) { }
                    Check(!leaked, "MergeLanguages=false isolates EN and RU Global rooms");
                }

                // Restore MergeLanguages = true for moderation filter tests.
                svc.ApplyConfig(state.Current.EffectiveChatHub with { MergeLanguages = true });
                await Task.Delay(40);

                // 4e. ChatModerationFilter: HardMute blocks everyone; ShadowMute echoes WITH items strictly to sender.
                // Use a dedicated connection so the per-member rate-limit bucket starts full.
                var modRx = System.Threading.Channels.Channel.CreateUnbounded<ChatFrame>();
                using var modLink = await ChatLink.ConnectAsync("127.0.0.1", svc.BoundPort, "ModHero", f => { modRx.Writer.TryWrite(f); return Task.CompletedTask; }, _ => { }, CancellationToken.None);
                modLink.Send(new ChatFrame(ChatFrame.Join, Kind: ChatChannelKind.Global, Channel: 1, Language: 0));
                await Task.Delay(50);

                using (svc.AddModerationFilter(ctx => ctx.Text.Contains("hardblock", StringComparison.Ordinal)
                    ? ChatMessageVerdict.HardMute("muted")
                    : ctx.Text.Contains("shadowblock", StringComparison.Ordinal)
                        ? ChatMessageVerdict.ShadowMute()
                        : ChatMessageVerdict.AllowVerdict))
                {
                    modLink.Send(new ChatFrame(ChatFrame.Say, Kind: ChatChannelKind.Global, Text: "hardblock _", Items: new[] { new ChatFrameItem(10, "itm-h") }));
                    using (var waitHard = new CancellationTokenSource(TimeSpan.FromMilliseconds(220)))
                    {
                        bool anyReceived = false;
                        try
                        {
                            while (true)
                            {
                                var f = await ruRx.Reader.ReadAsync(waitHard.Token);
                                if (f.Text == "hardblock _") { anyReceived = true; break; }
                            }
                        }
                        catch (OperationCanceledException) { }
                        Check(!anyReceived, "HardMute blocks message delivery to peer");
                    }

                    modLink.Send(new ChatFrame(ChatFrame.Say, Kind: ChatChannelKind.Global, Text: "shadowblock _", Items: new[] { new ChatFrameItem(12, "itm-shadow") }));
                    var senderShadow = await WaitFrameAsync(modRx.Reader, f => f.Type == ChatFrame.Line && f.Text == "shadowblock _", "Sender shadow echo");
                    Check(senderShadow.Items is { Count: 1 } && senderShadow.Items[0].Item == "itm-shadow",
                        "ShadowMute echoes Line WITH item links to sender");
                    using (var waitShadow = new CancellationTokenSource(TimeSpan.FromMilliseconds(220)))
                    {
                        bool leakedToPeer = false;
                        try
                        {
                            while (true)
                            {
                                var f = await ruRx.Reader.ReadAsync(waitShadow.Token);
                                if (f.Text == "shadowblock _") { leakedToPeer = true; break; }
                            }
                        }
                        catch (OperationCanceledException) { }
                        Check(!leakedToPeer, "ShadowMute does NOT deliver message to other clients");
                    }
                }

                // 5. BroadcastSystemLineAsync Salsa20 safety: distinct byte[] per recipient + 0x0017 with item link.
                var sampleWire = new byte[] { 0x01, 0x02, 0x03, 0x04 };
                var capturedPackets = new List<byte[]>();
                int delivered = await ChatHubService.DeliverSystemLineAsync(
                    "[Feed]: Found _",
                    [new ChatLineItem(14, sampleWire)],
                    ["r1", "r2"],
                    (_, bytes, _) => { capturedPackets.Add(bytes); return Task.CompletedTask; });
                Check(delivered == 2 && capturedPackets.Count == 2
                    && !ReferenceEquals(capturedPackets[0], capturedPackets[1]),
                    "DeliverSystemLineAsync builds a fresh byte[] instance for each recipient");
                Check(capturedPackets[0][0] == 0x00 && capturedPackets[0][1] == InstanceChat.ChatLineId,
                    "Broadcast packet header is S->C 0x0017");
                byte origByte = capturedPackets[1][0];
                capturedPackets[0][0] ^= 0xFF;
                Check(capturedPackets[1][0] == origByte,
                    "Mutating recipient 0 buffer (Salsa20 in-place) does not affect recipient 1");

                // 6. Dynamic disable/re-enable and idempotent double Dispose().
                svc.ApplyConfig(new ChatHubConfig { Enabled = false });
                Check(!svc.IsRunning && svc.BoundPort == 0 && ChatRoutes.Current is null,
                    "Disabling ChatHub stops TCP listener and clears ChatRoutes.Use");
                svc.ApplyConfig(new ChatHubConfig { Enabled = true });
                int secondPort = svc.BoundPort;
                Check(svc.IsRunning && secondPort > 0 && ChatRoutes.Current == ("127.0.0.1", secondPort),
                    "Re-enabling ChatHub binds a new TCP port and registers ChatRoutes.Use");
            }
            finally
            {
                svc.Dispose();
                svc.Dispose();
            }
            Check(!svc.IsRunning && ChatRoutes.Current is null,
                "Idempotent double Dispose() cleanly stops ChatHub and removes ChatRoutes.Use");
        }
        finally
        {
            if (hadChatFile && prevChatContent is not null) File.WriteAllText(chatPath, prevChatContent);
            else if (File.Exists(chatPath)) File.Delete(chatPath);
        }
    }

    static async Task DropFeedChecks(string repoRoot)
    {
        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var jsonOpts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // 1. Neutral start, old/empty/null/clamped JSON compat, Vanilla profile, CountActiveEdits, SubsystemState, PatchNotes.
        var defaultCfg = new DropFeedConfig();
        var emptyCfg = DropFeedConfig.Normalize(JsonSerializer.Deserialize<DropFeedConfig>("{}", jsonOpts));
        var oldCfg = DropFeedConfig.Normalize(JsonSerializer.Deserialize<DropFeedConfig>("""{"legacyField":42,"includeCurrencyAllowlist":null,"includeCardAllowlist":null,"includeScarabAllowlist":null}""", jsonOpts));
        var nullCfg = DropFeedConfig.Normalize(null);
        var clampedCfg = DropFeedConfig.Normalize(new DropFeedConfig
        {
            Enabled = false,
            MaxHistoryEntries = 10,
            MaxUniqueTier = 99,
            IncludeCurrencyAllowlist = ["  Divine Orb  ", "divine orb", "", "   ", "Mirror of Kalandra"],
        });
        var clampedHigh = DropFeedConfig.Normalize(new DropFeedConfig { MaxHistoryEntries = 9999, MaxUniqueTier = -5 });
        Check(!defaultCfg.Enabled && defaultCfg.IsDefault && !defaultCfg.AnyActive
            && !emptyCfg.Enabled && emptyCfg.IsDefault
            && !oldCfg.Enabled && oldCfg.IsDefault && oldCfg.IncludeCurrencyAllowlist.Count > 0 && oldCfg.IncludeCardAllowlist.Count > 0
            && !nullCfg.Enabled && nullCfg.IsDefault
            && clampedCfg.MaxHistoryEntries == 50 && clampedCfg.MaxUniqueTier == 6
            && clampedCfg.IncludeCurrencyAllowlist.Count == 2
            && clampedHigh.MaxHistoryEntries == 500 && clampedHigh.MaxUniqueTier == 0,
            "DropFeedConfig neutral defaults, legacy/empty/null JSON, dedup, and range clamping");

        var vanillaSnap = BuiltInLeagueProfiles.Find("vanilla")!.Build();
        Check(!vanillaSnap.EffectiveDropFeed.Enabled,
            "Vanilla built-in league profile resets DropFeed.Enabled to false");

        var neutralSnap = new BalanceSnapshot(
            new Dictionary<string, GemOverride>(), new AwakenedDropConfig(),
            new Dictionary<string, UniqueOverride>(), new IdolBalanceConfig(),
            new LootBalanceConfig(), new ExcitingBalanceConfig(), new GambaBalanceConfig(),
            new CosmeticsPetsConfig(), new CraftingPoolsConfig(), new LeagueMechanicsConfig(),
            new DifficultyCampaignConfig(), new ChallengesConfig(), new LadderConfig(),
            new SkipCampaignConfig(), new FastCampaignConfig(), new AfflictionConfig(),
            DropFeed: defaultCfg);
        var disabledEditedSnap = neutralSnap with { DropFeed = new DropFeedConfig { Enabled = false, MaxUniqueTier = 4, MaxHistoryEntries = 120 } };
        var activeSnap = neutralSnap with { DropFeed = new DropFeedConfig { Enabled = true, MaxUniqueTier = 2 } };
        Check(RevisionHistoryService.CountActiveEdits(neutralSnap) == 0
            && RevisionHistoryService.CountActiveEdits(disabledEditedSnap) == 0
            && RevisionHistoryService.CountActiveEdits(activeSnap) == 1,
            "CountActiveEdits counts DropFeed only when Enabled == true");

        var subOff = StudioSubsystemState.FromSnapshot(neutralSnap);
        var subOn = StudioSubsystemState.FromSnapshot(activeSnap);
        Check(!subOff.DropFeed && !subOff.IsActive("dropFeed")
            && subOn.DropFeed && subOn.IsActive("dropFeed"),
            "StudioSubsystemState tracks DropFeed activity");

        var accessDefaults = new AccessConfig();
        var offRu = new PatchNotes(true, "Test", 1, webRoot);
        offRu.Build(neutralSnap, accessDefaults);
        var offEn = new PatchNotes(false, "Test", 1, webRoot);
        offEn.Build(neutralSnap, accessDefaults);
        Check(!offRu.Text.Contains("Объявления редкого дропа", StringComparison.Ordinal)
            && !offEn.Text.Contains("Rare drop announcements", StringComparison.Ordinal),
            "Neutral PatchNotes omit DropFeed entry");

        var onRu = new PatchNotes(true, "Test", 1, webRoot);
        onRu.Build(activeSnap, accessDefaults);
        var onEn = new PatchNotes(false, "Test", 1, webRoot);
        onEn.Build(activeSnap, accessDefaults);
        Check(onRu.Text.Contains("Объявления редкого дропа", StringComparison.Ordinal)
            && onEn.Text.Contains("Rare drop announcements", StringComparison.Ordinal)
            && !onEn.Text.Any(ch => ch is >= '\u0400' and <= '\u04FF'),
            "Active PatchNotes emit RU and EN DropFeed entries (0 Cyrillic in EN)");

        // 2. Isolated service tests: zero-alloc fast path, real Item classification, dedup, suppression, 0x0017 links, shadow-ban, persistence.
        string cfgPath = BalanceStudioState.DropFeedConfigFilePath;
        bool hadCfg = File.Exists(cfgPath);
        string? prevCfg = hadCfg ? File.ReadAllText(cfgPath) : null;
        string tempHistoryPath = Path.Combine(Path.GetTempPath(), $"bs-dropfeed-hist-{Guid.NewGuid():N}.json");
        try
        {
            if (File.Exists(cfgPath)) File.Delete(cfgPath);
            Directory.CreateDirectory(Path.GetDirectoryName(cfgPath)!);
            File.WriteAllText(cfgPath, "   ");
            var state = new BalanceStudioState(_ => { });
            Check(!state.Current.EffectiveDropFeed.Enabled, "Whitespace DropFeed config JSON falls back to neutral default");

            // Revision capture + restore round-trip (config only, never drop log).
            string histDir = Path.Combine(Path.GetTempPath(), "bs-dropfeed-rev-" + Guid.NewGuid().ToString("N"));
            try
            {
                var access = new AccessControl(_ => { });
                var rev = new RevisionHistoryService(state, access, _ => { }, histDir);
                state.SetDropFeedConfig(new DropFeedConfig { Enabled = false });
                var rOff = rev.RecordSnapshot("dropfeed", "save", isSafety: false);
                state.SetDropFeedConfig(new DropFeedConfig { Enabled = true, MaxUniqueTier = 3 });
                Check(state.Current.EffectiveDropFeed.Enabled && state.Current.EffectiveDropFeed.MaxUniqueTier == 3,
                    "DropFeedConfig saved and updated");
                Check(rev.TryLoadRevision(rOff.Id, out var loadedRev, out _), "Load DropFeed revision");
                rev.RestoreFilesToDisk(loadedRev!);
                Check(!state.Current.EffectiveDropFeed.Enabled, "Revision restore rolls back DropFeedConfig");
            }
            finally
            {
                if (Directory.Exists(histDir)) Directory.Delete(histDir, recursive: true);
            }

            GameServer.Modules.Game.GameModule.LoadData();
            var formatter = StatDescriptionFormatter.Load();
            var uniqueCatalog = new UniqueCatalogBridge(formatter);
            var lootCatalog = new LootCatalogBridge(uniqueCatalog);
            var gemCatalog = new GemCatalogBridge();

            var items = Program.Items;
            var layout = new AreaLayout(1, "MapWorldsStrand", 50, 50, 1, 1, (_, _) => true, []);
            var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
                new HashSet<string> { "__bs_dropfeed_check__" });
            var player = new Player(layout, 2, 2) { Instance = new(), LeagueModule = league };
            Program.DriveByServer(player, "dropfeed", new ServerDriven(EarnsProgress: true));
            player.Character.Account = "DropAcc";
            player.Character.Name = "Dark_Exile";
            player.Character.League = "Standard";

            var otherPlayer = new Player(layout, 4, 4) { Instance = player.Instance, LeagueModule = league };
            Program.DriveByServer(otherPlayer, "dropfeed_other", new ServerDriven(EarnsProgress: true));
            otherPlayer.Character.Account = "CleanAcc";
            otherPlayer.Character.Name = "OtherHero";
            otherPlayer.Character.League = "Standard";

            // Pick real items from live catalogs.
            var t0OrT1Desc = uniqueCatalog.All.First(u =>
            {
                double w = lootCatalog.StockUniqueWeight(u.Name);
                int? ti = LootCatalogBridge.TierIndex(w);
                return !u.StockDefinition.EncounterOnly && ti is >= 0 and <= 1;
            });
            var t5Desc = uniqueCatalog.All.First(u =>
            {
                double w = lootCatalog.StockUniqueWeight(u.Name);
                int? ti = LootCatalogBridge.TierIndex(w);
                return !u.StockDefinition.EncounterOnly && ti is >= 4;
            });
            var bossDesc = uniqueCatalog.All.First(u => u.StockDefinition.EncounterOnly);
            var rng = new Random(1337);
            var t0Item = uniqueCatalog.CreateUniqueItem(t0OrT1Desc, rng)! with { Identified = false };
            var t5Item = uniqueCatalog.CreateUniqueItem(t5Desc, rng)!;
            var bossItem = uniqueCatalog.CreateUniqueItem(bossDesc, rng)!;
            var foilItem = uniqueCatalog.CreateUniqueItem(t5Desc, rng)! with { RelicStyle = 1 };

            var divineBt = items.All.First(b => b.Supported && string.Equals(b.Name, "Divine Orb", StringComparison.OrdinalIgnoreCase));
            var wisdomBt = items.All.First(b => b.Supported && string.Equals(b.Name, "Scroll of Wisdom", StringComparison.OrdinalIgnoreCase));
            var cardBt = items.All.First(b => b.Supported && string.Equals(b.Name, "The Apothecary", StringComparison.OrdinalIgnoreCase));
            var bodyBt = items.All.First(b => b.Supported && b.Id.StartsWith("Metadata/Items/Armours/BodyArmours/", StringComparison.Ordinal));

            var divineItem = ItemCatalog.Create(divineBt) with { StackSize = 2 };
            var wisdomItem = ItemCatalog.Create(wisdomBt);
            var cardItem = ItemCatalog.Create(cardBt);
            var sixLinkItem = ItemCatalog.Create(bodyBt) with
            {
                Sockets =
                [
                    new ItemSocket(SocketColour.Red), new ItemSocket(SocketColour.Red), new ItemSocket(SocketColour.Green),
                    new ItemSocket(SocketColour.Green), new ItemSocket(SocketColour.Blue), new ItemSocket(SocketColour.Blue),
                ],
                Links = [6],
            };
            var awkGemDesc = gemCatalog.Awakened.First();
            var awkGemItem = gemCatalog.CreateGemItem(awkGemDesc, 1, 0);

            using var chatHub = new ChatHubService(state, _ => { });
            var svc = new DropFeedService(state, lootCatalog, uniqueCatalog, gemCatalog, chatHub, _ => { }, tempHistoryPath);
            var queuedChat = new List<(string Text, IReadOnlyList<ChatLineItem>? Items, Func<Player, bool>? Filter)>();
            svc.ChatDispatchHook = (text, links, filter) => queuedChat.Add((text, links, filter));
            try
            {
                svc.Register("__bs_dropfeed_check__");

                // 2a. Zero-allocation O(1) fast path when Enabled == false.
                var dummyGround = new WorldItemObject(1, 1, t0Item);
                for (int i = 0; i < 5; i++)
                    _ = svc.OnGroundItemClaiming(player, dummyGround);
                long allocBefore = GC.GetAllocatedBytesForCurrentThread();
                bool claimed = false;
                for (int i = 0; i < 200; i++)
                    claimed |= svc.OnGroundItemClaiming(player, dummyGround);
                long allocAfter = GC.GetAllocatedBytesForCurrentThread();
                Check(!claimed && allocAfter == allocBefore && svc.QueryAdmin().Entries.Count == 0,
                    $"Disabled DropFeed GroundItemClaiming must allocate 0 bytes and return false (delta={allocAfter - allocBefore})");

                // 2b. Enable DropFeed and verify classification, dedup, suppression, and PlayerDropped.
                svc.ApplyConfig(new DropFeedConfig
                {
                    Enabled = true,
                    AnnounceInChat = true,
                    ShowOnPortal = true,
                    MaxHistoryEntries = 50,
                    IncludeUniques = true,
                    MaxUniqueTier = 1,
                    IncludeBossUniques = true,
                    IncludeSixLinks = true,
                    IncludeAwakenedAndFoil = true,
                    RevealUnidentifiedUniqueName = true,
                });

                // PlayerDropped = true must be ignored.
                var playerDroppedGround = new WorldItemObject(1, 1, divineItem) { PlayerDropped = true };
                Check(!svc.OnGroundItemClaiming(player, playerDroppedGround) && svc.QueryAdmin().Entries.Count == 0,
                    "PlayerDropped ground item is ignored by DropFeed");

                var fatedCatalog = new CadiroFatedCatalogBridge(lootCatalog, items, new UniqueCatalog(items));
                using (var fated = new CadiroFatedEngine(state, fatedCatalog, Console.WriteLine))
                using (var observer = new PlayerTelemetryService(null!, Console.WriteLine))
                {
                    observer.Register("__bs_dropfeed_check__");
                    long beforeUnique = observer.GetSnapshot("DropAcc")?.UniqueDrops ?? 0;
                    bool sawSuppressed = false;
                    using var observe = GameEvents.GroundItemClaiming.Add("__bs_dropfeed_check__", (_, ground) =>
                    {
                        if (ground.Item.Rarity == ItemRarity.Unique) sawSuppressed = DropFeedService.IsSuppressed;
                        return false;
                    });
                    var delivery = fated.SpawnFatedUniqueAtPlayerAsync(player, fatedCatalog.FatedUniques[0].Name);
                    Check(!DropFeedService.IsSuppressed, "Fated release on original thread before asynchronous continuation");
                    await Task.Yield();
                    await delivery;
                    Check(sawSuppressed && !DropFeedService.IsSuppressed && svc.QueryAdmin().Entries.Count == 0
                        && (observer.GetSnapshot("DropAcc")?.UniqueDrops ?? 0) == beforeUnique,
                        "Fated drop excluded from feed and telemetry through real Ground.Add");
                }
                // Inside DropFeedSuppressionScope, spawns must be ignored.
                using (DropFeedService.Suppress())
                {
                    Check(DropFeedService.IsSuppressed, "DropFeedSuppressionScope sets IsSuppressed");
                    Check(!svc.OnGroundItemClaiming(player, new WorldItemObject(1, 1, divineItem)),
                        "Suppressed GroundItemClaiming returns false");
                }
                Check(!DropFeedService.IsSuppressed && svc.QueryAdmin().Entries.Count == 0,
                    "Admin spawn suppression prevents DropFeed recording");

                // T0/T1 unidentified unique passes and does NOT mutate item.Identified; dedups on second call.
                Check(!t0Item.Identified, "Test unique starts unidentified");
                var t0Ground = new WorldItemObject(1, 1, t0Item);
                Check(!svc.OnGroundItemClaiming(player, t0Ground), "GroundItemClaiming returns false (observe-only)");
                Check(!svc.OnGroundItemClaiming(player, t0Ground), "Duplicate GroundItemClaiming returns false");
                Check(!t0Item.Identified, "DropFeed never mutates item.Identified on ground unique");
                Check(svc.QueryAdmin().Entries.Count == 1 && svc.QueryAdmin().Entries[0].Category == "unique",
                    "Duplicate GroundItemClaiming on same Item records strictly 1 entry");

                // Verify native 0x0017 chat link format (character name contains '_' -> markAt must hit placeholder '_').
                Check(queuedChat.Count == 1, "Unidentified unique queued 1 chat announcement");
                var (chatText, chatItems, chatFilter) = queuedChat[0];
                Check(chatFilter is null
                    && chatItems is { Count: 1 }
                    && chatItems[0].Wire.Length > 2
                    && chatItems[0].At < (uint)chatText.Length
                    && chatText[(int)chatItems[0].At] == '_'
                    && chatItems[0].At > (uint)chatText.IndexOf("Dark_Exile", StringComparison.Ordinal) + 10
                    && chatText.Contains(t0OrT1Desc.Name, StringComparison.Ordinal),
                    "0x0017 chat announcement puts markAt strictly on item placeholder '_' and reveals name when enabled");
                byte[] wirePacket = InstanceChat.ChatLine(chatText, sender: "", flags: InstanceChat.SystemBypassFlag, items: chatItems);
                Check(wirePacket.Length > chatItems![0].Wire.Length && wirePacket[0] == 0x00 && wirePacket[1] == InstanceChat.ChatLineId,
                    "InstanceChat.ChatLine serializes valid S->C 0x0017 packet with native ChatLineItem");

                // RevealUnidentifiedUniqueName = false hides unique name in chat text while keeping valid link.
                var (noSpoilerText, noSpoilerAt, noSpoilerLink) = DropFeedService.BuildChatLine(
                    "Dark_Exile", "Strand", t0Item, t0OrT1Desc.Name, revealUnidentifiedUniqueName: false);
                Check(!noSpoilerText.Contains(t0OrT1Desc.Name, StringComparison.Ordinal)
                    && noSpoilerLink is not null && noSpoilerLink.Wire.Length > 2
                    && noSpoilerText[(int)noSpoilerAt] == '_',
                    "RevealUnidentifiedUniqueName=false hides unique name while preserving spoiler-free link");

                // T5 common unique is filtered out at MaxUniqueTier=1; Wisdom scroll is filtered out.
                svc.OnGroundItemClaiming(player, new WorldItemObject(1, 1, t5Item));
                svc.OnGroundItemClaiming(player, new WorldItemObject(1, 1, wisdomItem));
                Check(svc.QueryAdmin().Entries.Count == 1,
                    "T5 unique (above MaxUniqueTier=1) and non-allowlisted currency are filtered out");

                // Boss unique, 6-link, currency allowlist, card allowlist, Awakened gem, and Foil all pass.
                svc.OnGroundItemClaiming(player, new WorldItemObject(1, 1, bossItem));
                svc.OnGroundItemClaiming(player, new WorldItemObject(1, 1, sixLinkItem));
                svc.OnGroundItemClaiming(player, new WorldItemObject(1, 1, divineItem));
                svc.OnGroundItemClaiming(player, new WorldItemObject(1, 1, cardItem));
                svc.OnGroundItemClaiming(player, new WorldItemObject(1, 1, awkGemItem));
                svc.OnGroundItemClaiming(player, new WorldItemObject(1, 1, foilItem));
                var allAfter = svc.QueryAdmin().Entries;
                var cats = allAfter.Select(e => e.Category).ToHashSet(StringComparer.Ordinal);
                Check(allAfter.Count == 7
                    && cats.Contains("unique")
                    && cats.Contains("boss_unique")
                    && cats.Contains("six_link")
                    && cats.Contains("currency")
                    && cats.Contains("card")
                    && cats.Contains("awakened_foil"),
                    $"All expected categories matched (count={allAfter.Count}, cats={string.Join(",", cats)})");

                // 2c. Shadow-ban predicate: dynamically hides even historical entries on portal, keeps on admin, restricts chat to self.
                bool shadowActive = false;
                svc.IsAccountShadowBanned = acc => shadowActive && string.Equals(acc, "DropAcc", StringComparison.OrdinalIgnoreCase);
                Check(svc.QueryPortal().Entries.Count == 7, "Before shadow-ban, portal sees all 7 entries");
                shadowActive = true;
                var portalWhileBanned = svc.QueryPortal();
                var adminWhileBanned = svc.QueryAdmin();
                Check(portalWhileBanned.Entries.Count == 0
                    && adminWhileBanned.Entries.Count == 7
                    && adminWhileBanned.Entries.All(e => e.ShadowBanned),
                    "Dynamic shadow-ban hides historical drops on portal while keeping them tagged on admin");

                // New drop while shadow-banned routes chat strictly to the shadow-banned player.
                queuedChat.Clear();
                var freshDivine = ItemCatalog.Create(divineBt);
                svc.OnGroundItemClaiming(player, new WorldItemObject(1, 1, freshDivine));
                Check(queuedChat.Count == 1
                    && queuedChat[0].Filter is { } sbFilter
                    && sbFilter(player)
                    && !sbFilter(otherPlayer),
                    "Shadow-banned chat announcement delivers only to the shadow-banned player");

                // Clean player drop appears on portal even while DropAcc is shadow-banned.
                var cleanDivine = ItemCatalog.Create(divineBt);
                svc.OnGroundItemClaiming(otherPlayer, new WorldItemObject(1, 1, cleanDivine));
                Check(svc.QueryPortal().Entries.Count == 1
                    && svc.QueryPortal().Entries[0].Character == "OtherHero",
                    "Non-shadow-banned player drops remain visible on portal");

                // 2d. MaxHistoryEntries ring-buffer cap (50) + atomic save/reload + version increment + Clear.
                shadowActive = false;
                queuedChat.Clear();
                svc.IsChatRestricted = _ => true;
                svc.OnGroundItemClaiming(player, new WorldItemObject(1, 1, ItemCatalog.Create(divineBt)));
                Check(queuedChat.Single().Filter is { } own && own(player) && !own(otherPlayer)
                    && svc.QueryPortal().Entries.Any(x => x.Character == "Dark_Exile"),
                    "Private announcements do not require hiding portal entries");
                svc.IsChatRestricted = null;
                svc.IsAccountShadowBanned = _ => throw new IOException();
                Check(svc.QueryPortal().Entries.Count == 0 && svc.QueryAdmin().Entries.Count != 0, "Drop visibility fails closed");
                svc.IsAccountShadowBanned = null;
                long oldFeedVersion = svc.Version;
                svc.ApplyConfig(state.Current.EffectiveDropFeed with { RevealUnidentifiedUniqueName = !state.Current.EffectiveDropFeed.RevealUnidentifiedUniqueName });
                Check(svc.Version > oldFeedVersion && svc.QueryPortal(oldFeedVersion).Changed, "Reveal policy invalidates feed");
                long verBeforeBulk = svc.Version;
                for (int i = 0; i < 60; i++)
                    svc.OnGroundItemClaiming(otherPlayer, new WorldItemObject(1, 1, ItemCatalog.Create(divineBt)));
                Check(svc.QueryAdmin().Entries.Count == 50 && svc.Version >= verBeforeBulk + 60,
                    "Ring buffer enforces MaxHistoryEntries=50 and monotonically increments Version");

                svc.FlushIfDirty();
                Check(File.Exists(tempHistoryPath), "DropFeed history file persisted atomically to disk");
                long persistedVersion = svc.Version;
                using (var reloaded = new DropFeedService(state, lootCatalog, uniqueCatalog, gemCatalog, null, _ => { }, tempHistoryPath))
                {
                    Check(reloaded.QueryAdmin().Entries.Count == 50 && reloaded.Version == persistedVersion,
                        "Reloaded DropFeedService restores persisted entries and version");
                }

                long clearedVer = svc.Clear();
                Check(clearedVer > persistedVersion && svc.QueryAdmin().Entries.Count == 0,
                    "Clear() empties history and increments Version");
            }
            finally
            {
                svc.Dispose();
                svc.Dispose(); // Idempotent double Dispose
            }
        }
        finally
        {
            if (hadCfg && prevCfg is not null) File.WriteAllText(cfgPath, prevCfg);
            else if (File.Exists(cfgPath)) File.Delete(cfgPath);
            if (File.Exists(tempHistoryPath)) File.Delete(tempHistoryPath);
        }
        await Task.CompletedTask;
    }

    static async Task DeathRecapChecks(string repoRoot)
    {
        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var jsonOpts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // 1. Neutral start, legacy/empty/null/NaN/Infinity/clamped JSON compat, Vanilla profile, CountActiveEdits, SubsystemState, PatchNotes.
        var defaultCfg = new DeathRecapConfig();
        var emptyCfg = DeathRecapConfig.Normalize(JsonSerializer.Deserialize<DeathRecapConfig>("{}", jsonOpts));
        var oldCfg = DeathRecapConfig.Normalize(JsonSerializer.Deserialize<DeathRecapConfig>("""{"legacyField":99}""", jsonOpts));
        var nullCfg = DeathRecapConfig.Normalize(null);
        var lowClamp = DeathRecapConfig.Normalize(new DeathRecapConfig
        {
            Enabled = false,
            WindowSeconds = 0.5,
            MaxHistoryEntries = 10,
        });
        var highClamp = DeathRecapConfig.Normalize(new DeathRecapConfig
        {
            WindowSeconds = 120.0,
            MaxHistoryEntries = 9999,
        });
        var nonFinite = DeathRecapConfig.Normalize(new DeathRecapConfig
        {
            WindowSeconds = double.NaN,
        });
        var posInf = DeathRecapConfig.Normalize(new DeathRecapConfig
        {
            WindowSeconds = double.PositiveInfinity,
        });
        Check(!defaultCfg.Enabled && defaultCfg.IsDefault && !defaultCfg.AnyActive
            && defaultCfg.ShowOnPortal && defaultCfg.MaskAccountNames && !defaultCfg.MaskCharacterNames
            && !emptyCfg.Enabled && emptyCfg.IsDefault
            && !oldCfg.Enabled && oldCfg.IsDefault
            && !nullCfg.Enabled && nullCfg.IsDefault
            && Math.Abs(lowClamp.WindowSeconds - 3.0) < 1e-6 && lowClamp.MaxHistoryEntries == 50
            && Math.Abs(highClamp.WindowSeconds - 30.0) < 1e-6 && highClamp.MaxHistoryEntries == 500
            && Math.Abs(nonFinite.WindowSeconds - 8.0) < 1e-6
            && Math.Abs(posInf.WindowSeconds - 8.0) < 1e-6,
            "DeathRecapConfig neutral defaults, legacy/empty/null/non-finite JSON, and range clamping");

        var vanillaSnap = BuiltInLeagueProfiles.Find("vanilla")!.Build();
        Check(!vanillaSnap.EffectiveDeathRecap.Enabled,
            "Vanilla built-in league profile resets DeathRecap.Enabled to false");

        var neutralSnap = new BalanceSnapshot(
            new Dictionary<string, GemOverride>(), new AwakenedDropConfig(),
            new Dictionary<string, UniqueOverride>(), new IdolBalanceConfig(),
            new LootBalanceConfig(), new ExcitingBalanceConfig(), new GambaBalanceConfig(),
            new CosmeticsPetsConfig(), new CraftingPoolsConfig(), new LeagueMechanicsConfig(),
            new DifficultyCampaignConfig(), new ChallengesConfig(), new LadderConfig(),
            new SkipCampaignConfig(), new FastCampaignConfig(), new AfflictionConfig(),
            DeathRecap: defaultCfg);
        var disabledEditedSnap = neutralSnap with { DeathRecap = new DeathRecapConfig { Enabled = false, WindowSeconds = 15.0, MaxHistoryEntries = 100 } };
        var activeSnap = neutralSnap with { DeathRecap = new DeathRecapConfig { Enabled = true, WindowSeconds = 12.0, MaskCharacterNames = true } };
        Check(RevisionHistoryService.CountActiveEdits(neutralSnap) == 0
            && RevisionHistoryService.CountActiveEdits(disabledEditedSnap) == 0
            && RevisionHistoryService.CountActiveEdits(activeSnap) == 1,
            "CountActiveEdits counts DeathRecap only when Enabled == true");

        var subOff = StudioSubsystemState.FromSnapshot(neutralSnap);
        var subOn = StudioSubsystemState.FromSnapshot(activeSnap);
        Check(!subOff.DeathRecap && !subOff.IsActive("deathRecap")
            && subOn.DeathRecap && subOn.IsActive("deathRecap"),
            "StudioSubsystemState tracks DeathRecap activity");

        var accessDefaults = new AccessConfig();
        var offRu = new PatchNotes(true, "Test", 1, webRoot);
        offRu.Build(neutralSnap, accessDefaults);
        var offEn = new PatchNotes(false, "Test", 1, webRoot);
        offEn.Build(neutralSnap, accessDefaults);
        Check(!offRu.Text.Contains("Разбор смертей персонажей", StringComparison.Ordinal)
            && !offEn.Text.Contains("Character death recap", StringComparison.Ordinal),
            "Neutral PatchNotes omit DeathRecap entry");

        var onRu = new PatchNotes(true, "Test", 1, webRoot);
        onRu.Build(activeSnap, accessDefaults);
        var onEn = new PatchNotes(false, "Test", 1, webRoot);
        onEn.Build(activeSnap, accessDefaults);
        Check(onRu.Text.Contains("Разбор смертей персонажей", StringComparison.Ordinal)
            && onEn.Text.Contains("Character death recap", StringComparison.Ordinal)
            && !onEn.Text.Any(ch => ch is >= '\u0400' and <= '\u04FF'),
            "Active PatchNotes emit RU and EN DeathRecap entries (0 Cyrillic in EN)");

        // 2. Isolated service tests: zero-alloc disabled path, ring buffer + 250ms DoT coalescing,
        // HitReceived+MonsterHitTaken+LastCritTakenAt, pre-ClearDeathDebuffs buff snapshot, self-damage,
        // shadow-ban + masking, cap, persistence, Clear, and idempotent Dispose.
        string cfgPath = BalanceStudioState.DeathRecapConfigFilePath;
        bool hadCfg = File.Exists(cfgPath);
        string? prevCfg = hadCfg ? File.ReadAllText(cfgPath) : null;
        string tempHistoryPath = Path.Combine(Path.GetTempPath(), $"bs-deathrecap-hist-{Guid.NewGuid():N}.json");
        try
        {
            if (File.Exists(cfgPath)) File.Delete(cfgPath);
            Directory.CreateDirectory(Path.GetDirectoryName(cfgPath)!);
            File.WriteAllText(cfgPath, "   ");
            var state = new BalanceStudioState(_ => { });
            Check(!state.Current.EffectiveDeathRecap.Enabled, "Whitespace DeathRecap config JSON falls back to neutral default");

            // Revision capture + restore round-trip (config only, never death log).
            string histDir = Path.Combine(Path.GetTempPath(), "bs-deathrecap-rev-" + Guid.NewGuid().ToString("N"));
            try
            {
                var access = new AccessControl(_ => { });
                var rev = new RevisionHistoryService(state, access, _ => { }, histDir);
                state.SetDeathRecapConfig(new DeathRecapConfig { Enabled = false });
                var rOff = rev.RecordSnapshot("deathrecap", "save", isSafety: false);
                state.SetDeathRecapConfig(new DeathRecapConfig { Enabled = true, WindowSeconds = 14.0 });
                Check(state.Current.EffectiveDeathRecap.Enabled && Math.Abs(state.Current.EffectiveDeathRecap.WindowSeconds - 14.0) < 1e-6,
                    "DeathRecapConfig saved and updated");
                Check(rev.TryLoadRevision(rOff.Id, out var loadedRev, out _), "Load DeathRecap revision");
                rev.RestoreFilesToDisk(loadedRev!);
                Check(!state.Current.EffectiveDeathRecap.Enabled, "Revision restore rolls back DeathRecapConfig");
            }
            finally
            {
                if (Directory.Exists(histDir)) Directory.Delete(histDir, recursive: true);
            }

            var layout = new AreaLayout(1, "MapWorldsStrand", 50, 50, 1, 1, (_, _) => true, []);
            var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Hardcore", "Standard", true, false),
                new HashSet<string> { "__bs_deathrecap_check__" });
            var player = new Player(layout, 2, 2) { Instance = new(), LeagueModule = league };
            Program.DriveByServer(player, "deathrecap", new ServerDriven(EarnsProgress: true));
            player.Character.Account = "RecapAcc";
            player.Character.Name = "GlassCannon";
            player.Character.League = "Hardcore";
            player.Character.Hardcore = true;
            player.Pools = player.Pools with
            {
                Level = 92,
                Life = 4200,
                EnergyShield = 800,
                Armour = 15000,
                Evasion = 12000,
                FireResistance = 75,
                ColdResistance = 75,
                LightningResistance = 75,
                ChaosResistance = -30,
                SpellSuppressionChance = 100,
            };
            player.PlayerLife = 4200;

            var monster = new SpawnedMonster("Maven's Champion", new GameServer.Core.World.PlayerWalk(10, 10, 2), 10, 2, 50000)
            {
                ObjectId = 777,
                Level = 84,
                Rarity = MonsterRarity.Rare,
            };
            var slamAttack = new MonsterAttack(42, 1.5, 10, GameServer.Core.World.DamagePacket.Of(GameServer.Core.World.DamageType.Physical, 1000, 1000))
            {
                Spell = true,
            };

            var svc = new DeathRecapService(state, _ => { }, tempHistoryPath);
            using var testBuffOverlay = BuffRows.RegisterOverlay("__bs_deathrecap_check__",
                new BuffRows.Row(9901, "curse_vulnerability", false, false, [], 0, 1, false) { CancelOnDeath = true });
            try
            {
                svc.Register("__bs_deathrecap_check__");

                // 2a. Zero-allocation O(1) fast path across all 4 hooks when Enabled == false.
                var sampleHit = new MonsterHitTaken(
                    player, monster.ObjectId, monster,
                    GameServer.Core.World.DamagePacket.Of(GameServer.Core.World.DamageType.Physical, 500, 500),
                    GameServer.Core.World.DamagePacket.Of(GameServer.Core.World.DamageType.Physical, 250, 250),
                    250, false, 10.0);
                var deathCtx = new PlayerDiedContext(player, 0, 1, true, 0);

                for (int i = 0; i < 4; i++)
                {
                    svc.OnHitReceived(player, monster, slamAttack, false);
                    svc.OnMonsterHitTaken(sampleHit);
                    svc.OnPlayerDamageOverTime(player, GameServer.Core.World.DamageType.Fire, 50, 10.1);
                    _ = svc.OnPlayerDeath(deathCtx);
                }
                long allocBefore = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 200; i++)
                {
                    svc.OnHitReceived(player, monster, slamAttack, false);
                    svc.OnMonsterHitTaken(sampleHit);
                    svc.OnPlayerDamageOverTime(player, GameServer.Core.World.DamageType.Fire, 50, 10.1);
                    _ = svc.OnPlayerDeath(deathCtx);
                }
                long allocAfter = GC.GetAllocatedBytesForCurrentThread();
                Check(allocAfter == allocBefore && svc.QueryAdmin().Entries.Count == 0,
                    $"Disabled DeathRecap hooks must allocate 0 bytes and record nothing (delta={allocAfter - allocBefore})");

                // 2b. Enable DeathRecap: verify DoT 250ms coalescing (50 Fire ticks in 1s <= 5 buckets, does NOT evict prior big hit),
                // HitReceived + MonsterHitTaken + LastCritTakenAt, elemental breakdown, AND pre-ClearDeathDebuffs buff snapshot!
                svc.ApplyConfig(new DeathRecapConfig
                {
                    Enabled = true,
                    ShowOnPortal = true,
                    MaskAccountNames = true,
                    MaskCharacterNames = false,
                    WindowSeconds = 8.0,
                    MaxHistoryEntries = 50,
                });

                // Apply an active debuff row on player.Area.Buffs BEFORE lethal hit.
                bool buffSet = player.Area.Buffs.TrySet(player.Id, BuffRows.Spec(9901, monster.ObjectId, null, seconds: 10));
                Check(buffSet && player.Area.Buffs.HasRow(player.Id, 9901),
                    $"Test buff 9901 must be active on player.Area.Buffs (set={buffSet}, hasRow={player.Area.Buffs.HasRow(player.Id, 9901)}, of9901={BuffRows.Of(9901)?.Id})");

                // Big initial non-lethal hit at t=100.0s.
                player.PlayerLife = 2200;
                var bigHitPacket = GameServer.Core.World.DamagePacket.Of(GameServer.Core.World.DamageType.Physical, 1200, 1200)
                    .Add(GameServer.Core.World.DamagePacket.Of(GameServer.Core.World.DamageType.Cold, 800, 800));
                svc.OnHitReceived(player, monster, slamAttack, false);
                svc.OnMonsterHitTaken(new MonsterHitTaken(player, monster.ObjectId, monster, bigHitPacket, bigHitPacket, 2000, false, 100.0));

                // 50 rapid Fire DoT ticks across [100.05, 101.03] (1.0 second) -> must coalesce into <= 5 buckets!
                for (int i = 0; i < 50; i++)
                {
                    double t = 100.05 + i * 0.02;
                    svc.OnPlayerDamageOverTime(player, GameServer.Core.World.DamageType.Fire, 20, t);
                }

                var ring = svc.TryGetRing(player);
                Check(ring is not null && ring.Count <= 6 && ring.Count >= 5,
                    $"50 rapid DoT ticks within 1s must coalesce into <=5 buckets plus 1 big hit (ring.Count={ring?.Count})");

                // Lethal crit hit at t=101.5s drops PlayerLife to 0 -> triggers zero-alloc pre-ClearDeathDebuffs snapshot!
                player.PlayerLife = 0;
                player.LastCritTakenAt = 101.5;
                var lethalPacket = GameServer.Core.World.DamagePacket.Of(GameServer.Core.World.DamageType.Lightning, 1500, 1500)
                    .Add(GameServer.Core.World.DamagePacket.Of(GameServer.Core.World.DamageType.Chaos, 500, 500));
                svc.OnHitReceived(player, monster, slamAttack, false);
                svc.OnMonsterHitTaken(new MonsterHitTaken(player, monster.ObjectId, monster, lethalPacket, lethalPacket, 2000, false, 101.5));
                Check(ring is not null && ring.HasLethalSnapshot && ring.CapturedBuffCount > 0,
                    $"Lethal hit must preserve pre-death buff snapshot even after PlayerLife=0 retires combat (hasSnap={ring?.HasLethalSnapshot}, buffCount={ring?.CapturedBuffCount})");

                // Simulate ClearDeathDebuffs + InvalidateIncomingHits BEFORE GameEvents.PlayerDeath fires!
                player.Area.Buffs.ClearAll(player.Id);
                player.ElementalAilments.Clear();
                player.IncomingAilments.Clear();
                player.LastCritTakenAt = double.NegativeInfinity;

                await svc.OnPlayerDeath(new PlayerDiedContext(player, 0, 1, true, 0));

                var entries = svc.QueryAdmin().Entries;
                Check(entries.Count == 1, "Recorded 1 death entry");
                var death1 = entries[0];
                Check(death1.KillingBlow.SourceKind == "monster"
                    && death1.KillingBlow.Name == "Maven's Champion"
                    && death1.KillingBlow.Rarity == "Rare"
                    && death1.KillingBlow.Level == 84
                    && death1.KillingBlow.AttackStyle == "Spell"
                    && death1.KillingBlow.Crit
                    && death1.KillingBlow.Damage == 2000,
                    "Killing blow links HitReceived + MonsterHitTaken + LastCritTakenAt == now");

                Check(death1.Breakdown.Physical == 1200
                    && death1.Breakdown.Cold == 800
                    && death1.Breakdown.Fire == 1000
                    && death1.Breakdown.Lightning == 1500
                    && death1.Breakdown.Chaos == 500
                    && death1.Breakdown.Total == 5000
                    && Math.Abs(death1.Breakdown.LightningPct - 30.0) < 0.2,
                    "Damage breakdown sums Phys/Fire/Cold/Light/Chaos accurately across hits and coalesced DoT");

                Check(death1.Timeline.Count <= 7 && death1.Timeline[0].Kind == "hit" && death1.Timeline[0].Damage == 2000,
                    "Big hit at start of window survived 50 coalesced DoT ticks");

                Check(death1.ActiveDebuffs.Any(d => d.Contains("Vulnerability", StringComparison.OrdinalIgnoreCase)),
                    $"Pre-ClearDeathDebuffs snapshot preserved active player buff despite ClearAll before PlayerDeath (debuffs={string.Join(",", death1.ActiveDebuffs)})");

                Check(death1.Defences.MaxLife == 4200 && death1.Defences.Armour == 15000 && death1.Defences.ChaosRes == -30,
                    "Character defences snapshot captured accurately");

                // 2c. Self-damage scenario: PlayerDeath with no MonsterHitTaken / no DoT -> "Self-damage / Reflect / Mechanics".
                player.PlayerLife = 0;
                await svc.OnPlayerDeath(new PlayerDiedContext(player, 0, 2, true, 0));
                var selfDeath = svc.QueryAdmin().Entries[0];
                Check(selfDeath.KillingBlow.SourceKind == "self"
                    && selfDeath.KillingBlow.Name == DeathRecapService.SelfDamageSourceLabel,
                    "Death without MonsterHitTaken or DoT is labeled Self-damage / Reflect / Mechanics");

                // 2d. Shadow-ban & name masking on portal projection.
                bool shadowActive = false;
                svc.IsAccountShadowBanned = acc => shadowActive && string.Equals(acc, "RecapAcc", StringComparison.OrdinalIgnoreCase);

                // MaskAccountNames=true (default), MaskCharacterNames=false
                var pubDefault = svc.QueryPortal().Entries;
                Check(pubDefault.Count == 2 && pubDefault[0].Account is null && pubDefault[0].Character == "GlassCannon",
                    "Portal masks account names by default while preserving character name");

                // MaskCharacterNames=true masks character name and blocks unmasked search leak
                svc.ApplyConfig(new DeathRecapConfig { Enabled = true, ShowOnPortal = true, MaskAccountNames = true, MaskCharacterNames = true, MaxHistoryEntries = 50 });
                var pubMasked = svc.QueryPortal().Entries;
                var pubSearchReal = svc.QueryPortal(character: "GlassCannon").Entries;
                Check(pubMasked.Count == 2 && pubMasked[0].Character.StartsWith("Exile #", StringComparison.Ordinal)
                    && pubMasked[0].Character == pubMasked[1].Character
                    && pubSearchReal.Count == 0,
                    "MaskCharacterNames deterministically masks character name and prevents unmasked filter leak");

                // Dynamic shadow-ban hides historical deaths on portal while tagging shadowBanned=true on admin.
                shadowActive = true;
                svc.BumpVersion();
                var portalSb = svc.QueryPortal();
                var adminSb = svc.QueryAdmin();
                Check(portalSb.Entries.Count == 0 && adminSb.Entries.Count == 2 && adminSb.Entries.All(e => e.ShadowBanned),
                    "Dynamic shadow-ban hides historical deaths on portal while keeping them tagged on admin");

                // 2e. MaxHistoryEntries cap (50), atomic save/reload, Clear, idempotent double Dispose.
                shadowActive = false;
                svc.IsAccountShadowBanned = _ => throw new IOException();
                Check(svc.QueryPortal().Entries.Count == 0 && svc.QueryAdmin().Entries.Count > 0, "Death visibility fails closed");
                svc.IsAccountShadowBanned = null;
                long oldDeathVersion = svc.Version;
                svc.ApplyConfig(state.Current.EffectiveDeathRecap with { MaskAccountNames = !state.Current.EffectiveDeathRecap.MaskAccountNames });
                Check(svc.Version > oldDeathVersion && svc.QueryPortal(oldDeathVersion).Changed, "Mask policy invalidates recap");
                for (int i = 0; i < 55; i++)
                    await svc.OnPlayerDeath(new PlayerDiedContext(player, 0, i + 3, false, 0));
                Check(svc.QueryAdmin().Entries.Count == 50, "Ring log enforces MaxHistoryEntries=50");

                svc.FlushIfDirty();
                Check(File.Exists(tempHistoryPath), "DeathRecap history file persisted atomically to disk");
                long savedVer = svc.Version;
                using (var reloaded = new DeathRecapService(state, _ => { }, tempHistoryPath))
                {
                    Check(reloaded.QueryAdmin().Entries.Count == 50 && reloaded.Version == savedVer,
                        "Reloaded DeathRecapService restores persisted entries and version");
                }

                long clearedVer = svc.Clear();
                Check(clearedVer > savedVer && svc.QueryAdmin().Entries.Count == 0,
                    "Clear() empties death log and increments Version");
            }
            finally
            {
                svc.Dispose();
                svc.Dispose(); // Idempotent double Dispose
            }
        }
        finally
        {
            if (hadCfg && prevCfg is not null) File.WriteAllText(cfgPath, prevCfg);
            else if (File.Exists(cfgPath)) File.Delete(cfgPath);
            if (File.Exists(tempHistoryPath)) File.Delete(tempHistoryPath);
        }
    }

    static async Task ModerationChecks(string repoRoot)
    {
        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        string tempRoot = Path.Combine(Path.GetTempPath(), $"bs-moderation-check-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        string modFile = Path.Combine(tempRoot, "balance-studio-moderation.json");
        string backupsDir = Path.Combine(tempRoot, "deleted-characters");
        string legacySavesDir = Path.Combine(tempRoot, "legacy-saves");
        string histDir = Path.Combine(tempRoot, "history");
        string dropFeedPath = Path.Combine(tempRoot, "drop-feed.json");
        string deathRecapPath = Path.Combine(tempRoot, "death-recap.json");
        string chatPath = BalanceStudioState.ChatHubFilePath;
        bool hadChatFile = File.Exists(chatPath);
        string? prevChat = hadChatFile ? File.ReadAllText(chatPath) : null;

        try
        {
            // 1. Corrupt / whitespace / empty JSON tolerance + IPv4 normalization
            File.WriteAllText(modFile, "   ");
            var emptyStore = new ModerationStore(_ => { }, modFile);
            Check(!emptyStore.HasActiveBans && !emptyStore.HasActiveMutes && !emptyStore.HasActiveShadowBans
                && !emptyStore.HasAccountBuffs && !emptyStore.HasAnyDropOrXpRules,
                "Empty/whitespace moderation JSON starts neutral with zero active rules");

            File.WriteAllText(modFile, "{not-valid-json");
            var corruptStore = new ModerationStore(_ => { }, modFile);
            Check(!corruptStore.HasActiveBans && corruptStore.GetSnapshot().Bans.Count == 0,
                "Corrupt moderation JSON falls back cleanly to empty state");

            File.WriteAllText(modFile, """{"bans":null,"mutes":null,"shadowBans":null,"accountBuffs":null,"auditLog":null}""");
            var nullStore = new ModerationStore(_ => { }, modFile);
            Check(!nullStore.HasActiveBans && nullStore.GetSnapshot().AuditLog.Count == 0,
                "Null moderation collections normalize safely");

            Check(ModerationStore.NormalizeIp("::ffff:192.168.1.50") == "192.168.1.50"
                && ModerationStore.NormalizeIp("[::ffff:192.168.1.50]:54321") == "192.168.1.50"
                && ModerationStore.NormalizeIp("192.168.1.50:12345") == "192.168.1.50"
                && ModerationStore.NormalizeIp("::1") == "::1"
                && ModerationStore.NormalizeIp("not-an-ip") == "",
                "NormalizeIp maps dual-stack IPv6 ::ffff:x.x.x.x to IPv4 and rejects invalid strings");

            // 2. Active rules + 100% invisibility from CountActiveEdits, PatchNotes, RevisionHistoryService, Vanilla profile
            var state = new BalanceStudioState(_ => { });
            var access = new AccessControl(_ => { });
            Check(emptyStore.Damaged && corruptStore.Damaged && nullStore.Damaged, "Invalid moderation stores are protected");
            string damaged = File.ReadAllText(modFile);
            try { nullStore.UpsertMute("x", "hard", "test", null); throw new Exception("damaged write"); }
            catch (BalanceSaveException) { }
            Check(damaged == File.ReadAllText(modFile) && !nullStore.HasActiveMutes, "Preserve invalid moderation source");
            File.Delete(modFile);
            var store = new ModerationStore(_ => { }, modFile);
            store.UpsertBan("BadAcc", "::ffff:192.168.1.50", "RMT test", 60, "admin");
            int notices = 0;
            store.Changed += _ => notices++;
            using (File.Open(modFile, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                try { store.UpsertMute("Denied", "hard", "test", null); throw new Exception("write succeeded"); }
                catch (BalanceSaveException) { }
            }
            Check(notices == 0 && !store.HasActiveMutes && store.GetSnapshot().Mutes.Count == 0
                && new ModerationStore(Console.WriteLine, modFile).HasActiveBans, "Failed replace never publishes moderation");
            store.UpsertMute("MuteAcc", "hard", "spam", 60);
            store.UpsertShadowBan("ShadowAcc", 0.15, 0.15, 0.15, 0.25, true, true, "bot", null);
            store.UpsertAccountBuff("BuffAcc", [new(Stat.BaseMaximumLife, 500), new(Stat.BaseMovementVelocityPlusPct, 20)], 2.0, 1.5, 1.5, "event");

            var neutralSnap = BuiltInLeagueProfiles.Find("vanilla")!.Build();
            var english = new PatchNotes(false, "Standard", 1, webRoot);
            english.Build(neutralSnap with { Challenges = BalanceStudioState.NormalizeChallenges(new()
            {
                Enabled = true, Challenges = [new() { Id = "testabc", TitleRu = "Испытание", TitleEn = "", Status = "active" }]
            }) }, new());
            Check(english.Text.Contains("testabc") && !english.Text.Any(c => c is >= (char)0x400 and <= (char)0x52f),
                "English notes use ID for untranslated challenges");
            var smartOnly = StudioSubsystemState.FromSnapshot(neutralSnap with { Loot = new() { SmartIdentify = new() { Enabled = true } } });
            Check(smartOnly.SmartIdentify && !smartOnly.LootWeights, "Smart Identify has no weight conflict");
            Check(RevisionHistoryService.CountActiveEdits(neutralSnap) == 0,
                "Active moderation rules contribute 0 to CountActiveEdits");

            var pnRu = new PatchNotes(true, "Test", 1, webRoot);
            pnRu.Build(neutralSnap, new AccessConfig());
            var pnEn = new PatchNotes(false, "Test", 1, webRoot);
            pnEn.Build(neutralSnap, new AccessConfig());
            Check(!pnRu.Text.Contains("BadAcc", StringComparison.OrdinalIgnoreCase)
                && !pnRu.Text.Contains("ShadowAcc", StringComparison.OrdinalIgnoreCase)
                && !pnRu.Text.Contains("модерац", StringComparison.OrdinalIgnoreCase)
                && !pnEn.Text.Contains("BadAcc", StringComparison.OrdinalIgnoreCase)
                && !pnEn.Text.Contains("ShadowAcc", StringComparison.OrdinalIgnoreCase)
                && !pnEn.Text.Contains("moderation", StringComparison.OrdinalIgnoreCase),
                "PatchNotes RU/EN remain 100% blind to active moderation rules");

            var revSvc = new RevisionHistoryService(state, access, _ => { }, histDir);
            var captured = revSvc.CaptureFilesInMemory();
            Check(!captured.ContainsKey("moderation") && captured.Values.All(v => v is null || !v.Contains("BadAcc", StringComparison.Ordinal)),
                "RevisionHistoryService never captures balance-studio-moderation.json");

            // Vanilla profile apply must not touch moderation file
            Check(File.Exists(modFile), "Moderation file exists on disk");
            string modJsonBeforeVanilla = File.ReadAllText(modFile);
            var vanillaSnap = BuiltInLeagueProfiles.Find("vanilla")!.Build();
            state.ApplyProfile(vanillaSnap, revSvc);
            Check(File.ReadAllText(modFile) == modJsonBeforeVanilla,
                "Applying Vanilla balance profile leaves moderation file untouched");

            // 3. Zero-allocation hot paths when no moderation rules are active
            string emptyModFile = Path.Combine(tempRoot, "empty-mod.json");
            var zeroStore = new ModerationStore(_ => { }, emptyModFile);
            using var zeroSvc = new ModerationService(zeroStore, access, null, null, null, null, _ => { }, backupsDir, legacySavesDir);
            zeroSvc.Register("__bs_mod_zero__");

            var layout = new AreaLayout(1, "1_1_1", 50, 50, 1, 1, (_, _) => true, []);
            var zeroPlayer = new Player(layout, 2, 2);
            zeroPlayer.Character.Account = "CleanAcc";
            zeroPlayer.Character.Name = "CleanHero";
            var monInfo = new MonsterInfo("TestMob", "Test Mob", 10, MonsterRarity.Normal, 0, 0);
            var statDict = new Dictionary<uint, int> { [Stat.BaseMaximumLife] = 100 };
            var dropRoll = new DropRoll(zeroPlayer, monInfo);
            var xpGain = new ExperienceGain(zeroPlayer, monInfo, 1000);

            // Warmup JIT
            _ = zeroSvc.OnBeforeEnterMessages(zeroPlayer);
            _ = zeroSvc.OnPlayerStatSources(zeroPlayer, statDict);
            zeroSvc.OnDrops(dropRoll);
            zeroSvc.OnExperience(xpGain);

            long a0 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++)
            {
                _ = zeroSvc.OnBeforeEnterMessages(zeroPlayer);
                _ = zeroSvc.OnPlayerStatSources(zeroPlayer, statDict);
                zeroSvc.OnDrops(dropRoll);
                zeroSvc.OnExperience(xpGain);
            }
            long allocEmpty = GC.GetAllocatedBytesForCurrentThread() - a0;
            Check(allocEmpty == 0, $"Empty moderation hot paths must allocate 0 bytes (allocated {allocEmpty} B)");
            zeroSvc.Dispose();
            zeroSvc.Dispose(); // Idempotent double Dispose

            // 4. Full service tests: Ban + IPv4 normalization + expiry, ChatHub Hard/Shadow Mute + PlayerIgnored,
            //    ShadowBan Drops/XP + DropFeed/DeathRecap/Ladder hiding, AccountBuffs PlayerStatSources (0-alloc miss)
            var uniqueCatalog = new UniqueCatalogBridge(StatDescriptionFormatter.Load());
            var lootCatalog = new LootCatalogBridge(uniqueCatalog);
            var gemCatalog = new GemCatalogBridge();
            using var chatHub = new ChatHubService(state, _ => { });
            chatHub.Register("__bs_mod_chat__");
            state.SetChatHubConfig(new ChatHubConfig { Enabled = true, MergeLanguages = true });
            state.SetDropFeedConfig(new DropFeedConfig { Enabled = true, AnnounceInChat = false, MaxUniqueTier = 3, MaxHistoryEntries = 50 });
            state.SetDeathRecapConfig(new DeathRecapConfig { Enabled = true, ShowOnPortal = true, MaskAccountNames = false, MaxHistoryEntries = 50 });

            using var dropFeed = new DropFeedService(state, lootCatalog, uniqueCatalog, gemCatalog, chatHub, _ => { }, dropFeedPath);
            using var deathRecap = new DeathRecapService(state, _ => { }, deathRecapPath);

            var liveStore = new ModerationStore(_ => { }, Path.Combine(tempRoot, "live-mod.json"));
            using var modSvc = new ModerationService(liveStore, access, chatHub, dropFeed, deathRecap, null, _ => { }, backupsDir, legacySavesDir);
            modSvc.Register("__bs_mod_live__");

            // 4a. Ban + dual-stack IPv6 normalization + expired ban bypass
            await modSvc.BanAsync(null, "::ffff:192.168.1.50", "Dual-stack IP ban", 60, "admin");
            var ipBannedPlayer = new Player(layout, 2, 2);
            ipBannedPlayer.Character.Account = "OtherAcc";
            ipBannedPlayer.Character.Name = "OtherHero";
            var sessionProp = typeof(Connection).GetProperty("Session", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var sessionCtor = sessionProp.PropertyType.GetConstructors(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .First(c => c.GetParameters().Length >= 1 && c.GetParameters()[0].ParameterType == typeof(string));
            var ctorArgs = new object?[sessionCtor.GetParameters().Length];
            ctorArgs[0] = "192.168.1.50:49152";
            sessionProp.SetValue(ipBannedPlayer.Connection, sessionCtor.Invoke(ctorArgs));
            var enterMsgs = modSvc.OnBeforeEnterMessages(ipBannedPlayer).ToList();
            Check(enterMsgs.Count == 1
                && enterMsgs[0].Message.Length >= 4
                && enterMsgs[0].Message[0] == 0x00 && enterMsgs[0].Message[1] == InstanceProtocol.DisconnectId
                && enterMsgs[0].Message[2] == 0x00 && enterMsgs[0].Message[3] == InstanceProtocol.DisconnectErrorCode,
                "BeforeEnterMessages returns S->C 0x0026 Disconnect(0x0d, reason) for normalized IPv4 match");

            // Write an already-expired ban directly to file and reload to verify expiry bypass
            string expiredFile = Path.Combine(tempRoot, "expired-mod.json");
            File.WriteAllText(expiredFile, JsonSerializer.Serialize(new ModerationState
            {
                Bans = [new("exp1", "ExpiredAcc", "", "old ban", DateTime.UtcNow.AddHours(-2).ToString("O"), DateTime.UtcNow.AddMinutes(-5).ToString("O"), "admin")]
            }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            var expStore = new ModerationStore(_ => { }, expiredFile);
            using var expSvc = new ModerationService(expStore, access, null, null, null, null, _ => { });
            var expPlayer = new Player(layout, 2, 2);
            expPlayer.Character.Account = "ExpiredAcc";
            Check(!expSvc.OnBeforeEnterMessages(expPlayer).Any(),
                "Expired ban is skipped on BeforeEnterMessages");

            // 4b. ChatHub HardMute & ShadowMute (with item links preserved) + GameEvents.PlayerIgnored (account & char)
            var peerRx = System.Threading.Channels.Channel.CreateUnbounded<ChatFrame>();
            var senderRx = System.Threading.Channels.Channel.CreateUnbounded<ChatFrame>();
            using var peerLink = await ChatLink.ConnectAsync("127.0.0.1", chatHub.BoundPort, "PeerHero", f => { peerRx.Writer.TryWrite(f); return Task.CompletedTask; }, _ => { }, CancellationToken.None);
            using var mutedLink = await ChatLink.ConnectAsync("127.0.0.1", chatHub.BoundPort, "MutedHero", f => { senderRx.Writer.TryWrite(f); return Task.CompletedTask; }, _ => { }, CancellationToken.None);
            peerLink.Send(new ChatFrame(ChatFrame.Join, Kind: ChatChannelKind.Global, Channel: 1, Language: 0));
            mutedLink.Send(new ChatFrame(ChatFrame.Join, Kind: ChatChannelKind.Global, Channel: 1, Language: 0));
            await Task.Delay(60);

            // Seed character->account mapping via online/filter context
            modSvc.Mute("MutedAcc", "hard", "no spam", 60);
            _ = modSvc.OnChatModeration(new ChatMessageContext("MutedHero", "MutedAcc", TypedChannel.Global, 1, "seed", false, null));

            // PlayerIgnored matches BOTH account name and character name, and never self-ignores viewer
            Check(modSvc.OnChatModeration(new ChatMessageContext("MutedAcc", "CleanAcc", TypedChannel.Global, 1, "hello", false, null))
                == ChatMessageVerdict.AllowVerdict, "Known account wins over a matching muted account name");
            var viewerPlayer = new Player(layout, 2, 2);
            viewerPlayer.Character.Account = "ViewerAcc";
            var selfMutedPlayer = new Player(layout, 2, 2);
            selfMutedPlayer.Character.Account = "MutedAcc";
            Check(modSvc.OnPlayerIgnored(viewerPlayer, "MutedAcc")
                && modSvc.OnPlayerIgnored(viewerPlayer, "MutedHero")
                && !modSvc.OnPlayerIgnored(selfMutedPlayer, "MutedHero")
                && !modSvc.OnPlayerIgnored(viewerPlayer, "CleanHero"),
                "PlayerIgnored matches both muted account name and character name without self-ignoring");

            // HardMute over real ChatHub TCP link blocks delivery to peer
            var testItems = new[] { new ChatFrameItem(5, "encoded-link-mod") };
            mutedLink.Send(new ChatFrame(ChatFrame.Say, Kind: ChatChannelKind.Global, Text: "hard _", Items: testItems));
            using (var ctsHard = new CancellationTokenSource(TimeSpan.FromMilliseconds(220)))
            {
                bool peerSawHard = false;
                try
                {
                    while (true)
                    {
                        var f = await peerRx.Reader.ReadAsync(ctsHard.Token);
                        if (f.Text == "hard _") { peerSawHard = true; break; }
                    }
                }
                catch (OperationCanceledException) { }
                Check(!peerSawHard, "Moderation HardMute blocks Global chat delivery via ChatHubService");
            }

            // ShadowMute echoes Line WITH item links strictly to sender and hides from peer
            modSvc.Mute("MutedAcc", "shadow", "silent", 60);
            mutedLink.Send(new ChatFrame(ChatFrame.Say, Kind: ChatChannelKind.Global, Text: "shad _", Items: testItems));
            ChatFrame? shadowEcho = null;
            using (var ctsEcho = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
            {
                while (true)
                {
                    var f = await senderRx.Reader.ReadAsync(ctsEcho.Token);
                    if (f.Type == ChatFrame.Line && f.Text == "shad _") { shadowEcho = f; break; }
                }
            }
            Check(shadowEcho is not null && shadowEcho.Items is { Count: 1 } && shadowEcho.Items[0].Item == "encoded-link-mod",
                "Moderation ShadowMute echoes Line WITH item links to sender");
            using (var ctsPeer = new CancellationTokenSource(TimeSpan.FromMilliseconds(220)))
            {
                bool peerSawShadow = false;
                try
                {
                    while (true)
                    {
                        var f = await peerRx.Reader.ReadAsync(ctsPeer.Token);
                        if (f.Text == "shad _") { peerSawShadow = true; break; }
                    }
                }
                catch (OperationCanceledException) { }
                Check(!peerSawShadow, "Moderation ShadowMute hides Global message from peers");
            }
            modSvc.Unmute("MutedAcc");

            // 4c. ShadowBan: silent cut on Drops + Experience + dynamic portal hiding in DropFeed & DeathRecap
            var shadowPlayer = new Player(layout, 2, 2);
            shadowPlayer.Character.Account = "ShadowAcc";
            shadowPlayer.Character.Name = "ShadowHero";
            shadowPlayer.Character.League = "Standard";
            var normalPlayer = new Player(layout, 4, 4);
            normalPlayer.Character.Account = "NormalAcc";
            normalPlayer.Character.Name = "NormalHero";
            normalPlayer.Character.League = "Standard";

            // Record historical DropFeed + DeathRecap entries BEFORE shadow-banning so we verify dynamic hide + unhide
            var divineBt = Program.Items.All.First(b => b.Supported && string.Equals(b.Name, "Divine Orb", StringComparison.OrdinalIgnoreCase));
            dropFeed.OnGroundItemClaiming(shadowPlayer, new WorldItemObject(1, 1, ItemCatalog.Create(divineBt)));
            dropFeed.OnGroundItemClaiming(normalPlayer, new WorldItemObject(2, 2, ItemCatalog.Create(divineBt)));
            shadowPlayer.PlayerLife = 0;
            await deathRecap.OnPlayerDeath(new PlayerDiedContext(shadowPlayer, 0, 1, false, 0));
            Check(dropFeed.QueryPortal().Entries.Count == 2 && deathRecap.QueryPortal().Entries.Count == 1,
                "Before shadow-ban, historical DropFeed & DeathRecap entries are visible on portal");

            long dfVerBeforeBan = dropFeed.Version;
            long drVerBeforeBan = deathRecap.Version;
            modSvc.ShadowBan("ShadowAcc", 0.2, 0.25, 0.1, 0.3, true, true, "botter", null);
            Check(dropFeed.Version > dfVerBeforeBan && deathRecap.Version > drVerBeforeBan,
                "ShadowBan immediately bumps DropFeed and DeathRecap versions");

            var sbRoll = new DropRoll(shadowPlayer, monInfo);
            modSvc.OnDrops(sbRoll);
            Check(Math.Abs(sbRoll.Quantity - 0.2) < 1e-6
                && Math.Abs(sbRoll.Rarity - 0.25) < 1e-6
                && Math.Abs(sbRoll.Gold - 0.1) < 1e-6
                && sbRoll.HasTransforms,
                "ShadowBan silently scales DropRoll Quantity/Rarity/Gold and registers unique suppression transform");

            var sbXp = new ExperienceGain(shadowPlayer, monInfo, 1000);
            modSvc.OnExperience(sbXp);
            Check(sbXp.Experience == 300, $"ShadowBan scales Experience silently (expected 300, got {sbXp.Experience})");

            Check(dropFeed.QueryPortal().Entries.Count == 1 && dropFeed.QueryPortal().Entries[0].Character == "NormalHero"
                && dropFeed.QueryAdmin().Entries.Count == 2 && dropFeed.QueryAdmin().Entries.Any(e => e.Account == "ShadowAcc" && e.ShadowBanned),
                "ShadowBan dynamically hides historical account entries in DropFeedService.QueryPortal while keeping them tagged on admin");

            Check(deathRecap.QueryPortal().Entries.Count == 0
                && deathRecap.QueryAdmin().Entries.Count == 1 && deathRecap.QueryAdmin().Entries[0].ShadowBanned,
                "ShadowBan dynamically hides historical account entries in DeathRecapService.QueryPortal while keeping them tagged on admin");

            long dfVerBeforeUnban = dropFeed.Version;
            long drVerBeforeUnban = deathRecap.Version;
            modSvc.ShadowUnban("ShadowAcc");
            Check(dropFeed.Version > dfVerBeforeUnban && deathRecap.Version > drVerBeforeUnban
                && dropFeed.QueryPortal().Entries.Count == 2 && deathRecap.QueryPortal().Entries.Count == 1,
                "ShadowUnban bumps DropFeed/DeathRecap versions and restores portal visibility immediately");

            // 4d. Personal Account Buffs: PlayerStatSources modifies target + 0-alloc miss for others
            await modSvc.SaveAccountBuffsAsync("BuffAcc", [new(Stat.BaseMaximumLife, 1000), new(Stat.BaseMovementVelocityPlusPct, 20)], 1.5, 2.0, 2.0, "vip");
            var buffPlayer = new Player(layout, 2, 2);
            buffPlayer.Character.Account = "BuffAcc";
            var buffStats = new Dictionary<uint, int> { [Stat.BaseMaximumLife] = 500 };
            modSvc.OnPlayerStatSources(buffPlayer, buffStats);
            Check(buffStats[Stat.BaseMaximumLife] == 1500 && buffStats[Stat.BaseMovementVelocityPlusPct] == 20,
                "Personal account buffs add stats via PlayerStatSources");

            var buffXp = new ExperienceGain(buffPlayer, monInfo, 1000);
            modSvc.OnExperience(buffXp);
            var buffDrop = new DropRoll(buffPlayer, monInfo);
            modSvc.OnDrops(buffDrop);
            Check(buffXp.Experience == 1500 && Math.Abs(buffDrop.Quantity - 2.0) < 1e-6 && Math.Abs(buffDrop.Rarity - 2.0) < 1e-6,
                "Personal account buffs apply XP and Drop Quantity/Rarity multipliers");

            // Warmup & verify 0-byte allocation on PlayerStatSources for non-buffed player while buffs exist
            var otherStats = new Dictionary<uint, int> { [Stat.BaseMaximumLife] = 500 };
            _ = modSvc.OnPlayerStatSources(zeroPlayer, otherStats);
            long b0 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++)
                _ = modSvc.OnPlayerStatSources(zeroPlayer, otherStats);
            long allocNonBuffed = GC.GetAllocatedBytesForCurrentThread() - b0;
            Check(allocNonBuffed == 0 && otherStats[Stat.BaseMaximumLife] == 500,
                $"Non-buffed player incurs 0 B allocation on PlayerStatSources (got {allocNonBuffed} B)");

            // 4e. Safe Character Deletion on isolated SQLite DB + Ladder shadow-ban hiding
            string dbDir = Path.Combine(tempRoot, "db");
            Directory.CreateDirectory(dbDir);
            string sqlTmp = Path.Combine(tempRoot, "sql");
            void CopySqlDir(string src, string dst)
            {
                Directory.CreateDirectory(dst);
                foreach (string f in Directory.GetFiles(src)) File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), overwrite: true);
                foreach (string d in Directory.GetDirectories(src)) CopySqlDir(d, Path.Combine(dst, Path.GetFileName(d)));
            }
            CopySqlDir(Path.Combine(repoRoot, "sql"), sqlTmp);
            string? prevSqlEnv = Environment.GetEnvironmentVariable("Game_SQL_DIR");
            Environment.SetEnvironmentVariable("Game_SQL_DIR", sqlTmp);
            try
            {
                string isoDbPath = Path.Combine(dbDir, "mod-delete-check.db");
                var saveDbType = typeof(Saves).GetProperty("Db", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!.PropertyType;
                object isoDb = Activator.CreateInstance(saveDbType, [isoDbPath, null])!;
                try
                {
                    var cmdMethod = saveDbType.GetMethod("Command", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance,
                        [typeof(string), typeof((string, object)[])])!;
                    void ExecIso(string sql)
                    {
                        using var cmd = (System.Data.Common.DbCommand)cmdMethod.Invoke(isoDb, [sql, Array.Empty<(string, object)>()])!;
                        cmd.ExecuteNonQuery();
                    }
                    string delAccId = Guid.NewGuid().ToString();
                    string delCharId = Guid.NewGuid().ToString();
                    string nowIso = DateTime.UtcNow.ToString("O");
                    ExecIso($"INSERT INTO accounts (id, name, account) VALUES ('{delAccId}', 'DelAcc', '{{}}')");
                    ExecIso($"INSERT INTO account_characters (id, account_id, name, class, level, league, area_id, created_utc, last_played_utc) VALUES ('{delCharId}', '{delAccId}', 'DoomedExile', 1, 72, 'Standard', '1_1_1', '{nowIso}', '{nowIso}')");

                    Directory.CreateDirectory(legacySavesDir);
                    string legacyFile = Path.Combine(legacySavesDir, "DoomedExile.json");
                    File.WriteAllText(legacyFile, """{"experience":12345}""");

                    using var delSvc = new ModerationService(liveStore, access, null, null, null, null, _ => { }, backupsDir, legacySavesDir, () => isoDb);

                    // Reject mismatched confirmName
                    var badConfirm = await delSvc.DeleteCharacterAsync("DelAcc", "DoomedExile", "WrongName");
                    Check(!badConfirm.Ok && File.Exists(legacyFile),
                        "DeleteCharacterAsync refuses deletion when confirmName mismatches");

                    using (var timeoutSvc = new ModerationService(liveStore, access, null, null, null, null,
                        Console.WriteLine, backupsDir, legacySavesDir, () => isoDb) { EndWait = TimeSpan.FromMilliseconds(300) })
                    {
                        var leaving = new Player(layout, 0, 9919);
                        Program.DriveByServer(leaving, "del-session");
                        leaving.Character.Name = "DoomedExile";
                        leaving.Character.Account = "DelAcc";
                        Program.InGame[leaving] = 0;
                        try
                        {
                            var deleting = timeoutSvc.DeleteCharacterAsync("DelAcc", "DoomedExile", "DoomedExile");
                            var reentry = new Player(layout, 0, 9918);
                            reentry.Character.Name = "DoomedExile";
                            Check(timeoutSvc.OnBeforeEnterMessages(reentry).Any(), "Entry denied during character deletion");
                            Check(!(await deleting).Ok && File.Exists(legacyFile), "Timeout waiting for session save aborts deletion");
                        }
                        finally
                        {
                            leaving.Connection.Ended.TrySetResult();
                            Program.InGame.TryRemove(leaving, out _);
                        }
                    }
                    ExecIso("INSERT INTO character_saves (name, has_inventories, experience) VALUES ('DoomedExile',0,12345)");
                    ExecIso("ALTER TABLE character_saves RENAME TO unreadable_saves");
                    var blockedDel = await delSvc.DeleteCharacterAsync("DelAcc", "DoomedExile", "DoomedExile");
                    Check(!blockedDel.Ok && File.Exists(legacyFile), "Unreadable character save aborts deletion");
                    ExecIso("ALTER TABLE unreadable_saves RENAME TO character_saves");
                    ExecIso("CREATE TRIGGER deny_delete BEFORE DELETE ON account_characters BEGIN SELECT RAISE(ABORT,'denied'); END");
                    var failedDel = await delSvc.DeleteCharacterAsync("DelAcc", "DoomedExile", "DoomedExile");
                    Check(!failedDel.Ok && File.Exists(failedDel.BackupPath), "Database failure preserves backup");
                    ExecIso("DROP TRIGGER deny_delete");
                    var goodDel = await delSvc.DeleteCharacterAsync("DelAcc", "DoomedExile", "DoomedExile");
                    Check(goodDel.Ok && goodDel.LegacyMoved && !string.IsNullOrWhiteSpace(goodDel.BackupPath)
                        && File.Exists(goodDel.BackupPath) && !File.Exists(legacyFile),
                        $"DeleteCharacterAsync backs up JSON, moves legacy save, and deletes character (err={goodDel.Error})");

                    var copyText = File.ReadAllText(goodDel.BackupPath);
                    ModerationService.VerifyBackup(goodDel.BackupPath, Guid.Parse(delCharId), copyText);
                    Check(failedDel.BackupPath != goodDel.BackupPath && File.Exists(failedDel.BackupPath)
                        && copyText.Contains("12345"), "Distinct verified backups retain experience");
                    try { ModerationService.VerifyBackup(goodDel.BackupPath, Guid.Empty, copyText); throw new Exception("guid mismatch"); }
                    catch (InvalidDataException) { }
                    using var verifyCmd = (System.Data.Common.DbCommand)cmdMethod.Invoke(isoDb, ["SELECT count(*) FROM account_characters WHERE name = 'DoomedExile'", Array.Empty<(string, object)>()])!;
                    long remaining = Convert.ToInt64(verifyCmd.ExecuteScalar());
                    Check(remaining == 0, "Deleted character row removed atomically from account_characters");
                }
                finally
                {
                    if (isoDb is IDisposable disp) disp.Dispose();
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable("Game_SQL_DIR", prevSqlEnv);
            }
        }
        finally
        {
            if (hadChatFile && prevChat is not null) File.WriteAllText(chatPath, prevChat);
            else if (File.Exists(chatPath)) File.Delete(chatPath);
            try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true); } catch { }
        }
    }

    static async Task RewardReceiptChecks()
    {
        var ldState = new BalanceStudioState(Console.WriteLine);
        using var ldCos = new CosmeticsDropsEngine(ldState, "fixture/qol", Console.WriteLine);
        using var telSvc = new PlayerTelemetryService(null!, Console.WriteLine);
        var unique = new UniqueCatalogBridge(StatDescriptionFormatter.Load());
        object dbObj = typeof(Saves).GetProperty("Db")!.GetValue(null)!;
        var cmdMethod = dbObj.GetType().GetMethod("Command", [typeof(string), typeof((string, object)[])])!;
        void ExecSql(string sql)
        {
            using var cmd = (System.Data.Common.DbCommand)cmdMethod.Invoke(dbObj, [sql, Array.Empty<(string, object)>()])!;
            cmd.ExecuteNonQuery();
        }
        var originalChallenges = ldState.Current.Challenges;
        ldState.SetChallengesConfig(new()
        {
            Enabled = true, ActiveRotation = "test", AnnounceGlobally = false,
            Challenges = [new() { Id = "receipt", ConditionType = "manual", Status = "active",
                Rewards = [new() { Type = "gold", Amount = 17 }] }]
        });
        var claimant = new Player(new AreaLayout(1, "1_1_1", 50, 50, 1, 1, (_, _) => true, []), 2, 2)
        {
            Instance = new(), LeagueModule = new LeagueRuntime(
                new GameServer.Core.Accounts.League("Standard", "Standard", false, false), new HashSet<string>())
        };
        Program.DriveByServer(claimant, "rewards", new ServerDriven(EarnsProgress: true));
        claimant.Character.Account = "DualAcc";
        claimant.Character.Name = "PlayedHero";
        claimant.Character.League = "Standard";
        claimant.Connection.PlayerSent = true;
        uint Gold() => Game.PersonalStashOf(claimant).Gold;
        uint initialGold = Gold();
        using (var rewards = new ChallengesEngine(ldState, telSvc, ldCos, unique, Console.WriteLine))
        {
            Check(rewards.AdminSetChallengeState("DualAcc", "receipt", true), "Prepare gold claim");
            Check(rewards.ComputeCompletionPercentages(ldState.Current.Challenges, ["Visible"])["receipt"] == 0,
                "Hidden completion excluded from public percentages");
            ExecSql("CREATE TRIGGER deny_receipt BEFORE INSERT ON stash_module_data BEGIN SELECT RAISE(ABORT,'deny receipt'); END");
            bool rejected = false;
            try { await rewards.ClaimRewardsAsync(claimant); }
            catch (Exception ex) when (ex.ToString().Contains("deny receipt")) { rejected = true; }
            ExecSql("DROP TRIGGER deny_receipt");
            Check(rejected && Gold() == initialGold && !rewards.GetAccountSaveCopy("DualAcc").Challenges["receipt"].Claimed,
                "Database rollback reverses reward and receipt");
            using (File.Open(ChallengesEngine.ProgressFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var message = await rewards.ClaimRewardsAsync(claimant);
                Check(!message.Contains("Получено наград: 1") && Gold() == initialGold + 17,
                    "Committed grant with rejected JSON is not reported as fully saved");
                using var restart = new ChallengesEngine(ldState, telSvc, ldCos, unique, Console.WriteLine);
                await restart.ClaimRewardsAsync(claimant);
                Check(Gold() == initialGold + 17, "Restart with unwritable progress cannot duplicate gold");
            }
            using var recovered = new ChallengesEngine(ldState, telSvc, ldCos, unique, Console.WriteLine);
            await recovered.ClaimRewardsAsync(claimant);
            Check(Gold() == initialGold + 17 && recovered.GetAccountSaveCopy("DualAcc").Challenges["receipt"].Claimed,
                "After restart the receipt repairs progress without a second reward");
            await rewards.ClaimRewardsAsync(claimant);
        }
        ldState.SetChallengesConfig(originalChallenges);
    }

    static async Task AutoLevelGemsChecks(string repoRoot)
    {
        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var jsonOpts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // 1. Neutral start, legacy/empty/null JSON compat, Vanilla profile, CountActiveEdits, SubsystemState, PatchNotes.
        var defaultCfg = new ConvenienceConfig();
        var legacyJson = ConvenienceConfig.Normalize(JsonSerializer.Deserialize<ConvenienceConfig>(
            """{"suppressShroudWalker":false,"autoOpenCampaignDoors":false}""", jsonOpts));
        var emptyJson = ConvenienceConfig.Normalize(JsonSerializer.Deserialize<ConvenienceConfig>("{}", jsonOpts));
        var nullJson = ConvenienceConfig.Normalize(null);
        Check(!defaultCfg.AutoLevelGems && defaultCfg.IsDefault && defaultCfg.ActiveCount == 0
            && !legacyJson.AutoLevelGems && legacyJson.IsDefault
            && !emptyJson.AutoLevelGems && emptyJson.IsDefault
            && !nullJson.AutoLevelGems && nullJson.IsDefault,
            "AutoLevelGems defaults to false across default, legacy, empty, and null JSON");

        var vanillaSnap = BuiltInLeagueProfiles.Find("vanilla")!.Build();
        Check(!vanillaSnap.EffectiveConvenience.AutoLevelGems,
            "Vanilla built-in league profile resets AutoLevelGems to false");

        var neutralSnap = new BalanceSnapshot(
            new Dictionary<string, GemOverride>(), new AwakenedDropConfig(),
            new Dictionary<string, UniqueOverride>(), new IdolBalanceConfig(),
            new LootBalanceConfig(), new ExcitingBalanceConfig(), new GambaBalanceConfig(),
            new CosmeticsPetsConfig(), new CraftingPoolsConfig(), new LeagueMechanicsConfig(),
            new DifficultyCampaignConfig(), new ChallengesConfig(), new LadderConfig(),
            new SkipCampaignConfig(), new FastCampaignConfig(), new AfflictionConfig(),
            Convenience: defaultCfg);
        var autoGemsSnap = neutralSnap with { Convenience = new() { AutoLevelGems = true } };
        Check(RevisionHistoryService.CountActiveEdits(neutralSnap) == 0
            && RevisionHistoryService.CountActiveEdits(autoGemsSnap) == 1,
            "CountActiveEdits tracks AutoLevelGems toggle");

        var subOff = StudioSubsystemState.FromSnapshot(neutralSnap);
        var subOn = StudioSubsystemState.FromSnapshot(autoGemsSnap);
        Check(!subOff.AutoLevelGems && !subOff.IsActive("autoLevelGems")
            && subOn.AutoLevelGems && subOn.IsActive("autoLevelGems"),
            "StudioSubsystemState tracks AutoLevelGems toggle");

        var accessDefaults = new AccessConfig();
        var offNotesRu = new PatchNotes(true, "Test", 1, webRoot);
        offNotesRu.Build(neutralSnap, accessDefaults);
        var offNotesEn = new PatchNotes(false, "Test", 1, webRoot);
        offNotesEn.Build(neutralSnap, accessDefaults);
        Check(!offNotesRu.Text.Contains("Автоповышение готовых камней", StringComparison.Ordinal)
            && !offNotesEn.Text.Contains("Auto-level ready skill gems", StringComparison.Ordinal),
            "Neutral PatchNotes omit AutoLevelGems entry");

        var onNotesRu = new PatchNotes(true, "Test", 1, webRoot);
        onNotesRu.Build(autoGemsSnap, accessDefaults);
        var onNotesEn = new PatchNotes(false, "Test", 1, webRoot);
        onNotesEn.Build(autoGemsSnap, accessDefaults);
        Check(onNotesRu.Text.Contains("Автоповышение готовых камней", StringComparison.Ordinal)
            && onNotesEn.Text.Contains("Auto-level ready skill gems", StringComparison.Ordinal)
            && !onNotesEn.Text.Any(ch => ch is >= '\u0400' and <= '\u04FF'),
            "Active PatchNotes emit RU and EN AutoLevelGems entries (0 Cyrillic in EN)");

        // 2. Engine behavior with real Player, Item, Game.GemLevelUpReady, Game.NextGemLevel, and Game.LevelUpAllGems.
        const string owner = "__bs_autolevel_gems_check__";
        string charName = "AutoGemTest_" + Guid.NewGuid().ToString("N")[..8];
        var qolPath = BalanceStudioState.ConvenienceFilePath;
        bool hadQolFile = File.Exists(qolPath);
        string? prevQolJson = hadQolFile ? File.ReadAllText(qolPath) : null;
        var items = Program.Items;
        var bodyBase = items.All.First(b =>
            b.Supported
            && b.Id.StartsWith("Metadata/Items/Armours/BodyArmours/", StringComparison.Ordinal)
            && CurrencyEffects.SocketCapacity(ItemCatalog.Create(b), b) >= 3);

        var gemCandidates = items.All
            .Where(b => b.Supported && items.Gem(b) is { MaxLevel: >= 20, IsVaal: false, IsSupport: false, Thresholds.Count: >= 2 })
            .Select(b => (Base: b, Type: items.Gem(b)!))
            .Where(x =>
            {
                int effect = x.Type.Variant(0).Effect;
                int req2 = effect >= 0 ? Program.Skills.PlayerLevelReq(effect, 2) : 0;
                return req2 > 1 && req2 <= 20;
            })
            .ToList();
        var primary = gemCandidates.First(x => Program.Skills.PlayerLevelReq(x.Type.Variant(0).Effect, 2) >= 12
            && x.Type.StrengthPercent + x.Type.DexterityPercent + x.Type.IntelligencePercent >= 90);
        var highReq = gemCandidates
            .Where(x => !ReferenceEquals(x.Base, primary.Base) && x.Type.Thresholds.Count >= 10)
            .Select(x => (x.Base, x.Type, Req: Program.Skills.PlayerLevelReq(x.Type.Variant(0).Effect, 10)))
            .FirstOrDefault(x => x.Req > 40);

        GameServer.Modules.Game.GameModule.LoadData();

        var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
            new HashSet<string> { owner });
        var layout = new AreaLayout(1, "1_1_2", 50, 50, 1, 1, (_, _) => true, []);
        var player = new Player(layout, 2, 2) { Instance = new(), LeagueModule = league };
        Program.DriveByServer(player, "autogems", new ServerDriven(EarnsProgress: true));
        player.Character.Account = "AutoGemAcc";
        player.Character.Name = charName;
        player.Character.Id = Guid.NewGuid();
        player.Character.Experience = CharacterStats.ExperienceFor(1);
        player.Pools = player.Pools with { Level = 1, Strength = 14, Dexterity = 14, Intelligence = 14 };
        CharacterSaves.Write(charName, new CharacterSaves.Save([]));

        var engineLogs = new List<string>();
        var engineState = new BalanceStudioState(engineLogs.Add);
        engineState.SetConvenienceConfig(new ConvenienceConfig { AutoLevelGems = false });
        var engine = new AutoLevelGemsEngine(engineState, engineLogs.Add);
        try
        {
            var inv = Game.ItemsOf(player);
            var gemUnlocked = ItemCatalog.Create(primary.Base) with
            {
                GemVariant = 0,
                GemFlags = 0,
                GemExperience = primary.Type.ExperienceFor(2) - 1,
            };
            var gemLocked = ItemCatalog.Create(primary.Base) with
            {
                GemVariant = 0,
                GemFlags = 4, // native LockGem bit
                GemExperience = primary.Type.ExperienceFor(2) - 1,
            };
            var sockets = new List<ItemSocket>
            {
                new(SocketColour.Blue, gemUnlocked),
                new(SocketColour.Blue, gemLocked),
            };
            bool hasHighReqGem = highReq.Base is not null;
            if (hasHighReqGem)
            {
                var gemBlocked = ItemCatalog.Create(highReq.Base!) with
                {
                    GemVariant = 0,
                    GemFlags = 0,
                    GemExperience = highReq.Type!.ExperienceFor(10) - 1,
                };
                sockets.Add(new(SocketColour.Blue, gemBlocked));
            }
            var armour = ItemCatalog.Create(bodyBase) with
            {
                Sockets = sockets,
                Links = [(byte)sockets.Count],
            };
            inv.Add(PlayerInventories.BodyArmour, 0, 0, armour);

            int beforeOwnerCount = GameEventOwners.Count(owner);
            engine.Register(owner);
            int activeOwnerCount = GameEventOwners.Count(owner);
            Check(beforeOwnerCount == 0 && activeOwnerCount >= 9,
                $"AutoLevelGemsEngine registered expected hooks ({beforeOwnerCount} -> {activeOwnerCount})");

            // 2a. Disabled: 0 level-ups, 0 allocations on hot path.
            var dummyMonster = new SpawnedMonster("dummy", new GameServer.Core.World.PlayerWalk(10, 10, 2), 1, 1, 101) { Hostile = true };
            var dummyKill = new KillContext(player, dummyMonster, "dummy", (1, 1));
            await engine.TickAsync(player, 0.0);
            long allocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                await engine.TickAsync(player, 1.0 + i);
            }
            long allocDelta = GC.GetAllocatedBytesForCurrentThread() - allocBefore;
            Check(allocDelta == 0 && engine.ScanCount == 0 && engine.LevelUpAttempts == 0,
                $"Disabled AutoLevelGems tick allocates 0 bytes and skips scans (alloc={allocDelta}, scans={engine.ScanCount})");
            await GameEvents.RunKill(dummyKill);
            await engine.TickAsync(player, 10.0);
            Check(engine.ScanCount == 0 && engine.LevelUpAttempts == 0,
                "Disabled AutoLevelGems ignores Kill triggers");

            // 2b. Enabled at player level 1: gem is ready, requirements unmet -> 0 LevelUpAllGems calls, skip-cache blocks repeat scans.
            engineState.SetConvenienceConfig(new ConvenienceConfig { AutoLevelGems = true });
            Check(Game.GemLevelUpReady(player, gemUnlocked)
                && Game.NextGemLevel(player, gemUnlocked, out _) is null,
                "Ready gem is blocked by player level 1 requirement");

            await GameEvents.RunKill(dummyKill);
            await engine.TickAsync(player, 1.0);
            Check(engine.ScanCount == 1 && engine.LevelUpAttempts == 0,
                $"Unmet gem requirement scans once and skips LevelUpAllGems (scans={engine.ScanCount}, attempts={engine.LevelUpAttempts})");

            await GameEvents.RunKill(dummyKill);
            await engine.TickAsync(player, 2.0);
            await GameEvents.RunKill(dummyKill);
            await engine.TickAsync(player, 3.0);
            Check(engine.ScanCount == 1 && engine.LevelUpAttempts == 0,
                $"Skip-cache prevents repeated scans while requirements remain unmet (scans={engine.ScanCount})");

            // InventoryChanged invalidates the skip-cache so newly equipped attribute gear re-scans immediately on next throttled tick.
            await GameEvents.RunInventoryChanged(player, PlayerInventories.BodyArmour);
            await engine.TickAsync(player, 3.9);
            Check(engine.ScanCount == 2 && engine.LevelUpAttempts == 0,
                $"InventoryChanged invalidates skip-cache and triggers re-scan (scans={engine.ScanCount})");

            SourceRevisionClock.Bump();
            await GameEvents.RunKill(dummyKill);
            await engine.TickAsync(player, 4.8);
            Check(engine.ScanCount == 3 && engine.LevelUpAttempts == 0, "Stat source revision invalidates blocked gem cache");
            // 2c. Player level-up invalidates cache; throttle blocks +0.2s tick; +1.0s tick executes real Game.LevelUpAllGems.
            int meetLevel = hasHighReqGem ? Math.Max(20, highReq.Req - 5) : 25;
            player.Character.Experience = CharacterStats.ExperienceFor(meetLevel);
            player.Pools = player.Pools with { Level = meetLevel, Strength = 0, Dexterity = 0, Intelligence = 0 };
            await GameEvents.RunPlayerLevelUp(player, meetLevel);

            await engine.TickAsync(player, 5.0);
            Check(engine.LevelUpAttempts == 0,
                "0.75s throttle skips check at +0.2s after previous scan");

            await engine.TickAsync(player, 5.8);
            Check(engine.LevelUpAttempts == 0 && Game.NextGemLevel(player, gemUnlocked, out _) == null,
                "Level met but gem still blocked by attributes");
            using var bonus = GameEvents.RequirementAttribute.Add(owner, (subject, _, _) =>
                ReferenceEquals(subject, player) ? 200 : null);
            await GameEvents.RunKill(dummyKill);
            await engine.TickAsync(player, 6.8);
            Check(player.Pools.Level == meetLevel && engine.LevelUpAttempts == 1,
                "Stat bonus unlocks real gem without level, passive count or inventory change");
            Check(engineLogs.Count == 0,
                $"AutoLevelGemsEngine logged unexpected error(s): {string.Join(" | ", engineLogs)}");
            Check(engine.LevelUpAttempts == 1,
                $"Throttled check at +1.0s invokes real Game.LevelUpAllGems once (attempts={engine.LevelUpAttempts})");

            var updatedArmour = inv.Items(PlayerInventories.BodyArmour).Single().Item;
            int lvlUnlocked = items.GemLevel(updatedArmour.Sockets[0].Gem!);
            int lvlLocked = items.GemLevel(updatedArmour.Sockets[1].Gem!);
            Check(lvlUnlocked == 2,
                $"Unlocked ready gem leveled from 1 to 2 (got {lvlUnlocked})");
            Check(lvlLocked == 1 && (updatedArmour.Sockets[1].Gem!.GemFlags & 4) != 0,
                $"Locked gem (GemFlags |= 4) stayed at level 1 (got {lvlLocked})");
            if (hasHighReqGem)
            {
                int lvlBlocked = items.GemLevel(updatedArmour.Sockets[2].Gem!);
                Check(lvlBlocked == 9,
                    $"High-requirement gem stayed at level 9 when requirements unmet (got {lvlBlocked})");
            }

            // 2d. Subsequent ticks do not spam LevelUpAllGems again.
            await engine.TickAsync(player, 7.9);
            await GameEvents.RunKill(dummyKill);
            await engine.TickAsync(player, 8.9);
            Check(engine.LevelUpAttempts == 1,
                $"No repeat LevelUpAllGems calls after leveling completes (attempts={engine.LevelUpAttempts})");

            bonus.Dispose();
            // 2e. Idempotent Dispose cleans up all GameEvent owners.
            engine.Dispose();
            engine.Dispose();
            int afterOwnerCount = GameEventOwners.Count(owner);
            Check(afterOwnerCount == 0,
                $"AutoLevelGemsEngine.Dispose releases all hooks ({activeOwnerCount} -> {afterOwnerCount})");
        }
        finally
        {
            engine.Dispose();
            PlayerInventories.Forget(charName);
            if (hadQolFile && prevQolJson is not null) File.WriteAllText(qolPath, prevQolJson);
            else if (File.Exists(qolPath)) File.Delete(qolPath);
        }
    }

    static async Task CheckVaalGemCorruption()
    {
        var items = Program.Items;
        ItemCatalog.BaseType? FindVaalCapableGem()
        {
            var matches = items.All.Where(t =>
                t.Supported
                && items.Gem(t) is { MaxLevel: 20, IsVaal: false, IsSupport: false, IsExceptional: false, VaalBaseRow: int row } gem
                && items.Row(row) is { Supported: true } vt
                && items.Gem(vt) is { MaxLevel: > 0 } vg
                && vg.Variants.Any(v => v.Creatable && v.Effect2 == gem.Variant(0).Effect)).ToList();
            return matches.FirstOrDefault(t => string.Equals(t.Name, "Fireball", StringComparison.OrdinalIgnoreCase))
                ?? matches.FirstOrDefault();
        }
        var vaalCapable = FindVaalCapableGem()
            ?? throw new InvalidOperationException("No skill gem with a creatable Vaal variant found.");
        var baseGem = items.Gem(vaalCapable)!;
        var vaalType = items.Row(baseGem.VaalBaseRow!.Value)!;
        var vaalGem = items.Gem(vaalType)!;

        var exceptional = items.All.FirstOrDefault(t =>
            t.Supported && items.Gem(t) is { MaxLevel: 3, IsSupport: true, IsVaal: false, VaalBaseRow: null, Variants.Count: > 0 }
            && t.Name is "Empower Support" or "Enhance Support" or "Enlighten Support")
            ?? items.All.First(t => t.Supported && items.Gem(t) is { MaxLevel: 3, IsSupport: true, IsVaal: false, VaalBaseRow: null, Variants.Count: > 0 });
        var excGem = items.Gem(exceptional)!;

        var noVaal = items.All.First(t =>
            t.Supported && items.Gem(t) is { MaxLevel: 20, IsVaal: false, IsSupport: false, IsExceptional: false, VaalBaseRow: null, Variants.Count: > 0 });
        var noVaalGem = items.Gem(noVaal)!;

        Item MakeGem(ItemCatalog.BaseType t, ItemCatalog.GemType g, int level, byte quality) =>
            ItemCatalog.Create(t) with
            {
                GemVariant = 0,
                GemExperience = level > g.MaxLevel ? -1 : g.ExperienceFor(level),
                Quality = quality,
            };

        var rng = new Random(12345);
        // 1) Guarantee +1 level only (19->20, 20->21, 21->21; exceptional 3->4, 4->4).
        var gLvl = new VaalGemWeights { GuaranteeLevelPlusOne = true };
        var r19 = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 19, 10), gLvl, rng)!;
        Check(r19.Corrupted && r19.TypeHash == vaalCapable.Hash && baseGem.Level(r19.GemExperience) == 20 && r19.Quality == 10,
            "Guarantee +1 lifts level 19 gem to 20 without altering quality or base");
        var r20 = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 20, 15), gLvl, rng)!;
        Check(r20.Corrupted && r20.TypeHash == vaalCapable.Hash && r20.GemExperience == -1 && baseGem.Level(r20.GemExperience) == 21 && r20.Quality == 15,
            "Guarantee +1 lifts level 20 gem to 21 (exp -1)");
        var r21 = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 21, 20), gLvl, rng)!;
        Check(r21.Corrupted && r21.GemExperience == -1 && baseGem.Level(r21.GemExperience) == 21 && r21.Quality == 20,
            "Guarantee +1 clamps already max+1 gem at level 21");
        var e3 = VaalCorruptionEngine.CorruptGemCustom(items, exceptional, MakeGem(exceptional, excGem, 3, 20), gLvl, rng)!;
        Check(e3.Corrupted && e3.TypeHash == exceptional.Hash && e3.GemExperience == -1 && excGem.Level(e3.GemExperience) == 4 && e3.Quality == 20,
            "Guarantee +1 lifts exceptional gem from 3 to 4 (exp -1)");
        var e4 = VaalCorruptionEngine.CorruptGemCustom(items, exceptional, MakeGem(exceptional, excGem, 4, 20), gLvl, rng)!;
        Check(e4.Corrupted && e4.GemExperience == -1 && excGem.Level(e4.GemExperience) == 4,
            "Guarantee +1 clamps already max+1 exceptional gem at level 4");

        // 2) Guarantee 23% quality only (0->23, 23->23, 25->25 never lowered).
        var gQual = new VaalGemWeights { GuaranteeQuality23 = true };
        var q0 = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 20, 0), gQual, rng)!;
        Check(q0.Corrupted && q0.TypeHash == vaalCapable.Hash && baseGem.Level(q0.GemExperience) == 20 && q0.Quality == 23,
            "Guarantee 23% lifts 0% quality gem to 23%");
        var q23 = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 20, 23), gQual, rng)!;
        Check(q23.Corrupted && q23.Quality == 23,
            "Guarantee 23% preserves existing 23% quality");
        var q25 = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 20, 25), gQual, rng)!;
        Check(q25.Corrupted && q25.Quality == 25,
            "Guarantee 23% never lowers quality above 23%");

        // 3) Guarantee Vaal variant only.
        var gVaal = new VaalGemWeights { GuaranteeVaalGem = true };
        var v20 = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 20, 20), gVaal, rng)!;
        Check(v20.Corrupted && v20.TypeHash == vaalType.Hash && vaalGem.Level(v20.GemExperience) == 20 && v20.Quality == 20,
            "Guarantee Vaal converts gem to Vaal variant preserving 20/20");

        // 4) Combined 21/23 Vaal across multiple RNG seeds (deterministic).
        var gAll = new VaalGemWeights { GuaranteeLevelPlusOne = true, GuaranteeQuality23 = true, GuaranteeVaalGem = true };
        for (int seed = 0; seed < 10; seed++)
        {
            var rAll = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 20, 12), gAll, new Random(seed))!;
            Check(rAll.Corrupted && rAll.TypeHash == vaalType.Hash
                && rAll.GemExperience == -1 && vaalGem.Level(rAll.GemExperience) == 21 && rAll.Quality == 23,
                $"Combined guarantees produce 21/23 Vaal deterministically (seed {seed})");
        }
        var r18All = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 18, 5), gAll, rng)!;
        Check(r18All.Corrupted && r18All.TypeHash == vaalType.Hash
            && vaalGem.Level(r18All.GemExperience) == 19 && r18All.Quality == 23,
            "Combined guarantees lift 18/5 gem to 19/23 Vaal");

        // 5) Safe fallback on gem without Vaal variant (solo and combined).
        var nvSolo = VaalCorruptionEngine.CorruptGemCustom(items, noVaal, MakeGem(noVaal, noVaalGem, 20, 15), gVaal, rng)!;
        Check(nvSolo.Corrupted && nvSolo.TypeHash == noVaal.Hash && noVaalGem.Level(nvSolo.GemExperience) == 20 && nvSolo.Quality == 15,
            "Guarantee Vaal safely leaves gem without Vaal variant on its base");
        var nvAll = VaalCorruptionEngine.CorruptGemCustom(items, noVaal, MakeGem(noVaal, noVaalGem, 20, 10), gAll, rng)!;
        Check(nvAll.Corrupted && nvAll.TypeHash == noVaal.Hash && nvAll.GemExperience == -1 && noVaalGem.Level(nvAll.GemExperience) == 21 && nvAll.Quality == 23,
            "Combined guarantees safely apply 21/23 on gem without Vaal variant");

        // 6) Weighted mode compatibility when all guarantees are false.
        var wNo = new VaalGemWeights { NoChange = 100, LevelChange = 0, QualityChange = 0, VaalGem = 0 };
        var rNo = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 20, 10), wNo, rng)!;
        Check(rNo.Corrupted && rNo.TypeHash == vaalCapable.Hash && baseGem.Level(rNo.GemExperience) == 20 && rNo.Quality == 10,
            "Weighted NoChange leaves level, quality and base unchanged");
        var wUp = new VaalGemWeights { NoChange = 0, LevelChange = 100, QualityChange = 0, VaalGem = 0, LevelUpChancePct = 100 };
        var rUp = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 20, 10), wUp, rng)!;
        Check(rUp.Corrupted && baseGem.Level(rUp.GemExperience) == 21 && rUp.Quality == 10,
            "Weighted LevelChange +100% lifts 20 to 21");
        var wDown = wUp with { LevelUpChancePct = 0 };
        var rDown = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 20, 10), wDown, rng)!;
        Check(rDown.Corrupted && baseGem.Level(rDown.GemExperience) == 19 && rDown.Quality == 10,
            "Weighted LevelChange +0% drops 20 to 19");
        var wQual = new VaalGemWeights { NoChange = 0, LevelChange = 0, QualityChange = 100, VaalGem = 0, QualityUpChancePct = 100 };
        var rQual = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 20, 10), wQual, rng)!;
        Check(rQual.Corrupted && rQual.Quality is >= 11 and <= 20 && baseGem.Level(rQual.GemExperience) == 20,
            "Weighted QualityChange +100% raises quality by 1..10");
        var wVaal = new VaalGemWeights { NoChange = 0, LevelChange = 0, QualityChange = 0, VaalGem = 100 };
        var rVaal = VaalCorruptionEngine.CorruptGemCustom(items, vaalCapable, MakeGem(vaalCapable, baseGem, 20, 10), wVaal, rng)!;
        Check(rVaal.Corrupted && rVaal.TypeHash == vaalType.Hash && vaalGem.Level(rVaal.GemExperience) == 20 && rVaal.Quality == 10,
            "Weighted VaalGem converts gem to Vaal variant");

        // 7) Disabled custom Vaal leaves CurrencyUse untouched (vanilla path).
        var offState = new BalanceStudioState(_ => { });
        offState.ResetAllCrafting();
        using var offEngine = new VaalCorruptionEngine(offState, null!, _ => { });
        const string owner = "test:vaal-gems-off";
        var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
            new HashSet<string> { owner });
        var layout = new AreaLayout(1, "1_1_2", 50, 50, 1, 1, (_, _) => true, []);
        var player = new Player(layout, 2, 2) { Instance = new(), LeagueModule = league };
        try
        {
            offEngine.Register(owner);
            var sub = GameEvents.CurrencyUse.Subscribers(player).Single(x => x.Owner == owner).Run;
            var vaalOrb = items.Find(CurrencyEffects.VaalOrb)!;
            var ctx = new CurrencyUseContext(player, ItemCatalog.Create(vaalOrb), MakeGem(vaalCapable, baseGem, 20, 10), rng);
            await sub(ctx);
            Check(ctx.Result is null, "Disabled custom Vaal leaves gem corruption to vanilla core");
        }
        finally
        {
            GameEventOwners.Release(owner, GameEventOwners.ModuleRank);
        }
    }

    sealed record UniquePresetRow(string Key, int ModIndex, string ModId, int StatIndex, string StatId,
        int BaseMin, int BaseMax, int Min, int Max);

    static async Task CheckWeakUniquesPreset(string root, UniqueCatalogBridge unique)
    {
        string mod = Path.Combine(root, "Mods/Binaries/balance-studio");
        string catalogPath = Path.Combine(mod, "Data/weak-unique-buffs.json");
        var rows = JsonSerializer.Deserialize<UniquePresetRow[]>(File.ReadAllText(catalogPath),
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var groups = rows.GroupBy(r => r.Key, StringComparer.OrdinalIgnoreCase).ToArray();
        var badNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // T0 (17)
            "Bino's Kitchen Knife", "Bloodseeker", "Defiance of Destiny", "Divinarius", "Ephemeral Edge",
            "Essentia Sanguis", "Headhunter", "Jiquani's Potential", "Kalandra's Touch", "Lioneye's Glare",
            "Mageblood", "Marohi Erqi", "Rakiata's Dance", "Soul Taker", "The Squire", "Varunastra", "Voltaxic Rift",
            // T1 (25)
            "Abberath's Hooves", "Arakaali's Fang", "Cloak of Tawm'r Isley", "Dialla's Malefaction", "Eclipse Solaris",
            "Garukhan's Flight", "Gruthkul's Pelt", "Kitava's Feast", "Light of Lunaris", "Malachai's Mark",
            "Manastorm", "Martyr of Innocence", "Ralakesh's Impatience", "Ryslatha's Coil", "Shade of Solaris",
            "Sin's Rebirth", "Soul Ascension", "The Brine Crown", "The Dark Seer", "Tidebreaker",
            "Tukohama's Fortress", "Unholy Accomplice", "Wraithlord", "Yoke of Suffering", "Zerphi's Last Breath",
            // Meta / Boss-chase
            "Original Sin", "Nimis", "Ashes of the Stars", "Progenesis", "Aegis Aurora", "Rathpith Globe",
            "Doryani's Prototype", "Crystallised Omniscience", "Tabula Rasa", "Bramblejack", "Death Rush",
            "Asenath's Gentle Touch", "Pure Talent", "The Adorned", "Taste of Hate", "Oriath's End", "Olroth's Resolve"
        };

        var logs = new List<string>();
        var preset = UniqueBalancePresets.Load(mod, unique, logs.Add);
        Check(preset is { BuiltIn: true, Scope: "uniques", Data.Uniques: not null }
            && preset.Id == UniqueBalancePresets.BuiltinId && !string.IsNullOrWhiteSpace(preset.NameEn)
            && !string.IsNullOrWhiteSpace(preset.Name), "Weak uniques preset canonical metadata");
        var overrides = preset!.Data.Uniques!;
        Check(groups.Length >= 150 && groups.Length == overrides.Count,
            $"Weak uniques catalog size / all items validated ({groups.Length} source, {overrides.Count} loaded): {string.Join("; ", logs.Take(4))}");
        Check(rows.Select(r => (r.Key.ToUpperInvariant(), r.ModIndex, r.StatIndex)).Distinct().Count() == rows.Length,
            "Weak uniques catalog has no duplicate stat slots");
        Check(overrides.Values.Sum(x => x.ExplicitRanges.Count) == rows.Length,
            "100% of source ranges survive validation");

        var categories = new HashSet<string>();
        int flasks = 0, jewels = 0;
        var failures = new List<string>();
        foreach (var group in groups)
        {
            var desc = unique.ByKey(group.Key);
            if (desc is null || desc.Key != group.Key || badNames.Contains(desc.Name))
            {
                failures.Add($"Invalid or T0/T1/chase unique: {group.Key}");
                continue;
            }
            categories.Add(desc.Category);
            if (desc.Category == "flask") flasks++;
            if (desc.Category == "jewel") jewels++;
            var ov = overrides[group.Key];
            if (ov.RequiredLevel is not null || ov.ImplicitRanges.Count > 0 || ov.AddedImplicits.Count > 0
                || ov.AddedExplicits.Count > 0 || ov.DisabledImplicits.Count > 0 || ov.DisabledExplicits.Count > 0)
                failures.Add($"Non-explicit-range override in {group.Key}");

            foreach (var row in group.Where(r => r.StatId.Contains("_minimum_added_", StringComparison.Ordinal)))
            {
                string maxId = row.StatId.Replace("_minimum_added_", "_maximum_added_", StringComparison.Ordinal);
                var max = group.SingleOrDefault(r => r.ModId == row.ModId && r.StatId == maxId);
                if (max is null || row.Min > max.Min || row.Max > max.Max)
                    failures.Add($"Unordered added damage pair: {row.Key} {row.ModId}");
            }
            foreach (var row in group)
            {
                var line = desc.StockExplicits.SingleOrDefault(m => m.Index == row.ModIndex);
                var stat = line?.Stats.SingleOrDefault(s => s.StatIndex == row.StatIndex);
                var stockMod = Program.Items.Mods.ById(row.ModId);
                if (line?.ModId != row.ModId || stat is null || stat.StatId != row.StatId
                    || stat.DefaultMin != row.BaseMin || stat.DefaultMax != row.BaseMax
                    || stockMod is null || stockMod.RangeOverridden(row.StatIndex)
                    || !UniqueBalancePresets.TryDescribeStat(row.StatId, out var label))
                {
                    failures.Add($"DB/stat mismatch: {row.Key} {row.ModId}[{row.StatIndex}]");
                    continue;
                }
                bool okBuff = label.LowerIsBetter
                    ? (row.BaseMin > 0 && row.Min >= 0 && row.Min <= row.BaseMin && row.Max <= row.BaseMax && (row.Min < row.BaseMin || row.Max < row.BaseMax))
                    : (row.Min >= row.BaseMin && row.Max >= row.BaseMax && (row.Min > row.BaseMin || row.Max > row.BaseMax));
                if (!okBuff || row.Min > row.Max || !ov.ExplicitRanges.Contains(new(row.ModIndex, row.StatIndex, row.Min, row.Max)))
                    failures.Add($"Invalid buff range: {row.Key} {row.StatId} {row.BaseMin}..{row.BaseMax}->{row.Min}..{row.Max}");
            }
        }
        double avgMods = (double)rows.Select(r => (r.Key, r.ModIndex)).Distinct().Count() / groups.Length;
        Check(failures.Count == 0, $"All {groups.Length} weak uniques pass DB/T0-T1/buff validation (failures: {string.Join("; ", failures.Take(5))})");
        Check(categories.Count >= 5 && flasks >= 8 && jewels >= 10 && avgMods >= 2.0,
            $"Weak uniques breadth & multi-stat quality (cats={categories.Count}, flasks={flasks}, jewels={jewels}, avgMods={avgMods:0.00})");

        // Negative fixtures: stale statId, nerf/reversed range, and Foulborn mod collision.
        var valid = groups[1].ToArray();
        var stale = groups[0].Select((r, i) => i == 0 ? r with { StatId = "__invalid_studio_fixture_stat__" } : r).ToArray();
        var nerf = groups[2].Select((r, i) => i == 0 ? r with { Min = r.BaseMin - 1, Max = r.BaseMax - 1 } : r).ToArray();
        var foulbornItem = groups.FirstOrDefault(g =>
            GameDataCatalog.FoulbornMods.TryGetValue(UniqueCatalog.NameKey(unique.ByKey(g.Key)!.Name), out var fb)
            && g.Any(r => fb.Any(p => p.Original == r.ModId || p.Foulborn == r.ModId)))?.ToArray();
        string invalidMod = Path.GetFullPath("fixture/stale-weak-uniques");
        Directory.CreateDirectory(Path.Combine(invalidMod, "Data"));
        var badRows = valid.Concat(stale).Concat(nerf);
        if (foulbornItem is not null) badRows = badRows.Concat(foulbornItem);
        File.WriteAllText(Path.Combine(invalidMod, "Data/weak-unique-buffs.json"),
            JsonSerializer.Serialize(badRows, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        var validated = UniqueBalancePresets.Load(invalidMod, unique, _ => { });
        Check(validated?.Data.Uniques is { Count: 1 } safe && safe.ContainsKey(valid[0].Key)
            && !safe.ContainsKey(stale[0].Key) && !safe.ContainsKey(nerf[0].Key),
            "Stale, nerf, and Foulborn collisions reject only affected items");

        var vanillaUniquePreset = UniqueBalancePresets.BuildVanillaUniquePreset();
        Check(vanillaUniquePreset.BuiltIn && vanillaUniquePreset.Scope == "uniques"
            && vanillaUniquePreset.Id == UniqueBalancePresets.VanillaUniquesPresetId
            && vanillaUniquePreset.Data.Uniques is { Count: 0 }, "Vanilla uniques reset preset");

        // Legacy balance-studio-unique-preset.json handling: corrupt/inactive ignored, active migrated once.
        if (File.Exists(BalanceStudioState.LegacyUniquePresetFilePath))
            File.Delete(BalanceStudioState.LegacyUniquePresetFilePath);
        if (File.Exists(BalanceStudioState.UniquesFilePath))
            File.Delete(BalanceStudioState.UniquesFilePath);

        File.WriteAllText(BalanceStudioState.LegacyUniquePresetFilePath, "{bad json");
        var corruptLegacyState = new BalanceStudioState(Console.WriteLine, preset);
        Check(corruptLegacyState.Current.UniquesByKey.Count == 0, "Corrupt legacy unique-preset file ignored cleanly");

        File.WriteAllText(BalanceStudioState.LegacyUniquePresetFilePath, """{"schemaVersion":1,"id":null}""");
        var inactiveLegacyState = new BalanceStudioState(Console.WriteLine, preset);
        Check(inactiveLegacyState.Current.UniquesByKey.Count == 0, "Inactive legacy unique-preset file ignored cleanly");

        string legacyManualKey = groups[0].Key;
        var seedState = new BalanceStudioState(Console.WriteLine, preset);
        seedState.SetUniqueOverride(legacyManualKey, new() { RequiredLevel = 27 });
        File.WriteAllText(BalanceStudioState.LegacyUniquePresetFilePath,
            $$"""{"schemaVersion":1,"id":"{{UniqueBalancePresets.BuiltinId}}"}""");
        var migratedState = new BalanceStudioState(Console.WriteLine, preset);
        Check(!File.Exists(BalanceStudioState.LegacyUniquePresetFilePath)
            && migratedState.Current.UniquesByKey.Count == groups.Length
            && migratedState.Current.UniquesByKey[legacyManualKey] is { RequiredLevel: 27, ExplicitRanges.Count: 0 },
            "Active legacy unique-preset file migrates into balance-studio-uniques.json while preserving manual edits");

        var state = new BalanceStudioState(Console.WriteLine, preset);
        state.ResetAllUniques();
        string overlapping = groups[0].Key;
        string[] manualKeys = [overlapping, .. unique.All.Where(d => !overrides.ContainsKey(d.Key)).Take(9).Select(d => d.Key)];
        foreach (string key in manualKeys)
            state.SetUniqueOverride(key, new() { RequiredLevel = 33 });

        using (var hooks = new UniqueBalanceHooks(state, unique, new LootCatalogBridge(unique), Console.WriteLine))
        {
            var pm = new PresetManager(state, hooks, null!, null!, null!, null!, null!, null!, Console.WriteLine);
            var listedUniques = pm.List("uniques");
            Check(listedUniques.Any(p => p.Id == UniqueBalancePresets.BuiltinId)
                && listedUniques.Any(p => p.Id == UniqueBalancePresets.VanillaUniquesPresetId),
                "PresetManager.List('uniques') includes both built-in unique presets");

            var appliedPreset = await pm.ApplyAsync(UniqueBalancePresets.BuiltinId);
            Check(appliedPreset is not null && !File.Exists(BalanceStudioState.LegacyUniquePresetFilePath),
                "Applying weak uniques preset writes directly to balance-studio-uniques.json without legacy file");
            var applied = state.Current;
            Check(applied.UniquesByKey.Count == groups.Length + 9
                && applied.UniquesByKey[overlapping] is { RequiredLevel: 33, ExplicitRanges.Count: 0 },
                "Existing manual unique wins while preset items are merged into config");

            var bytesAfterFirst = File.ReadAllBytes(BalanceStudioState.UniquesFilePath);
            await pm.ApplyAsync(UniqueBalancePresets.BuiltinId);
            Check(File.ReadAllBytes(BalanceStudioState.UniquesFilePath).SequenceEqual(bytesAfterFirst),
                "Reapplying weak uniques preset is idempotent");

            var reloaded = new BalanceStudioState(Console.WriteLine, preset);
            Check(reloaded.Current.UniquesByKey.Count == applied.UniquesByKey.Count,
                "Applied unique preset entries survive reload");

            // Combined overlay: preset buff + custom Loot.UniqueWeights on the same unique.
            string lootPresetKey = groups.First(g => g.Key != overlapping).Key;
            state.SetLootConfig(new LootBalanceConfig
            {
                UniqueWeights = new Dictionary<string, UniqueSourceWeights>(StringComparer.OrdinalIgnoreCase)
                {
                    [lootPresetKey] = new UniqueSourceWeights { GlobalFactor = 2.5 }
                }
            });
            hooks.Register("studio-check-weak-uniques");

            var lootDesc = unique.ByKey(lootPresetKey)!;
            double? combinedWt = unique.Catalog.OverlayWeight(lootDesc.Name, hardMode: false);
            Check(combinedWt is > 0, "Preset-buffed unique with custom drop weight keeps OverlayWeight");

            int seeded = 0, rerolled = 0;
            var itemFailures = new List<string>();
            foreach (var group in groups.Skip(1))
            {
                var desc = unique.ByKey(group.Key)!;
                var definition = unique.Catalog.Find(desc.Name, desc.BaseTypeId);
                if (definition is null || !definition.Mods.SequenceEqual(desc.StockDefinition.Mods)
                    || (definition with { Ranges = desc.StockDefinition.Ranges }) != desc.StockDefinition)
                {
                    itemFailures.Add($"Metadata drift: {group.Key}");
                    continue;
                }
                var edited = group.Select(r => (r.ModId, r.StatIndex)).ToHashSet();
                if ((desc.StockDefinition.Ranges ?? []).Where(r => r.Implicit || !edited.Contains((r.Mod, r.Stat)))
                    .Any(r => definition.Ranges?.Contains(r) != true))
                    itemFailures.Add($"Lost unchanged stock range: {group.Key}");

                var item = unique.Catalog.Create(definition, new Random(++seeded));
                if (item is null) { itemFailures.Add($"Create null: {group.Key}"); continue; }
                var rolls = unique.Catalog.RollsOf(item);
                var reroll = !item.Corrupted && !item.Mirrored
                    ? Program.Rolls.Reforge(item, new Random(1000 + seeded), rolls) : null;
                if (reroll is not null)
                {
                    rerolled++;
                    if (!reroll.Mods.Select(m => (m.Section, m.Hash)).SequenceEqual(item.Mods.Select(m => (m.Section, m.Hash))))
                        itemFailures.Add($"Reforge changed mod identity: {group.Key}");
                }
                foreach (var row in group)
                {
                    var modRow = Program.Items.Mods.ById(row.ModId)!;
                    var roll = rolls?.Invoke(modRow, ModSection.Explicit, row.StatIndex);
                    var values = item.Mods.SingleOrDefault(m => m.Section == ModSection.Explicit && m.Hash == modRow.Hash)?.Values;
                    if (roll != (row.Min, row.Max) || values is null || row.StatIndex >= values.Count
                        || values[row.StatIndex] < row.Min || values[row.StatIndex] > row.Max)
                        itemFailures.Add($"Create range mismatch: {row.Key} {row.StatId}");
                    if (reroll is not null)
                    {
                        var next = reroll.Mods.Single(m => m.Section == ModSection.Explicit && m.Hash == modRow.Hash).Values[row.StatIndex];
                        if (next < row.Min || next > row.Max)
                            itemFailures.Add($"Reroll range mismatch: {row.Key} {row.StatId}");
                    }
                }
            }
            Check(itemFailures.Count == 0 && rerolled > 0,
                $"All {groups.Length - 1} preset uniques create & divine-reroll in exact ranges (rerolled={rerolled}, failures: {string.Join("; ", itemFailures.Take(5))})");

            // Editing 1 stat on a multi-stat buffed unique preserves all other preset buffs on that unique.
            var multiGroup = groups.Skip(1).First(g => g.Count() >= 2);
            var multiOv = state.Current.UniquesByKey[multiGroup.Key];
            var firstRange = multiOv.ExplicitRanges[0];
            var tweakedRanges = new List<UniqueModRangeOverride>(multiOv.ExplicitRanges)
            {
                [0] = firstRange with { Max = firstRange.Max + 1 }
            };
            state.SetUniqueOverride(multiGroup.Key, multiOv with { ExplicitRanges = tweakedRanges });
            hooks.SyncOne(multiGroup.Key);
            var tweakedOv = state.Current.UniquesByKey[multiGroup.Key];
            Check(tweakedOv.ExplicitRanges.Count == multiOv.ExplicitRanges.Count
                && tweakedOv.ExplicitRanges[0].Max == firstRange.Max + 1
                && tweakedOv.ExplicitRanges.Skip(1).SequenceEqual(multiOv.ExplicitRanges.Skip(1)),
                "Editing 1 stat on a preset-buffed unique preserves all other preset buffs");
            // Restore original preset range for the PatchNotes count check below.
            state.SetUniqueOverride(multiGroup.Key, multiOv);
            hooks.SyncOne(multiGroup.Key);

            // User preset SaveFromCurrent("uniques" / "all") captures all active UniquesByKey.
            var savedUserUniques = pm.SaveFromCurrent("uniques", "Capture Uniques");
            var savedUserAll = pm.SaveFromCurrent("all", "Capture All");
            Check(savedUserUniques.Data.Uniques is { Count: > 0 } && savedUserUniques.Data.Uniques.Count == state.Current.UniquesByKey.Count
                && savedUserAll.Data.Uniques is { Count: > 0 } && savedUserAll.Data.Uniques.Count == state.Current.UniquesByKey.Count,
                "User preset SaveFromCurrent captures active UniquesByKey");
            pm.Delete(savedUserUniques.Id);
            pm.Delete(savedUserAll.Id);

            string web = Path.Combine(mod, "Web");
            foreach (bool ru in new[] { true, false })
            {
                var notes = new PatchNotes(ru, "Test", state.Version, web);
                notes.Build(state.Current, new AccessConfig(), new GemCatalogBridge(), unique);
                var entries = notes.Sections.Single(s => s.Id == "uniques").Entries;
                Check(!entries.Any(e => e.Label is "Пресет активен" or "Active preset"),
                    $"Patchnotes omits overlay Active preset banner in {(ru ? "RU" : "EN")}");
                var presetNames = groups.Skip(1).Select(g => unique.ByKey(g.Key)!.Name).ToHashSet(StringComparer.Ordinal);
                Check(!entries.Any(e => presetNames.Contains(e.Entity) && e.Kind == "nerf"),
                    $"Patchnotes has 0 nerfs for weak uniques in {(ru ? "RU" : "EN")}");
                int missingPatch = groups.Skip(1).Count(g =>
                {
                    var desc = unique.ByKey(g.Key)!;
                    return !entries.Any(e => e.Entity == desc.Name && e.Kind == "buff");
                });
                Check(missingPatch == 0, $"Patchnotes renders buff entries for all {groups.Length - 1} active preset uniques ({(ru ? "RU" : "EN")})");

                var adminObj = JsonSerializer.SerializeToElement(
                    notes.BuildAdminChanges(state.Current, new AccessConfig(), new GemCatalogBridge(), unique),
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));
                var uGroup = adminObj.GetProperty("groups").EnumerateArray().Single(x => x.GetProperty("tab").GetString() == "uniques");
                Check(uGroup.GetProperty("count").GetInt32() == state.Current.UniquesByKey.Count
                    && !uGroup.GetProperty("items").EnumerateArray().Any(x => x.GetProperty("targetKey").GetString() == "__preset__"),
                    $"Admin change navigator reports all {state.Current.UniquesByKey.Count} uniques consistently with Gems in {(ru ? "RU" : "EN")}");
            }

            state.SetLootConfig(new LootBalanceConfig());
            string singleResetKey = groups[1].Key;
            state.SetUniqueOverride(singleResetKey, null);
            hooks.SyncOne(singleResetKey);
            var stock = unique.ByKey(singleResetKey)!;
            Check(unique.Catalog.Find(stock.Name, stock.BaseTypeId) == stock.StockDefinition,
                "Single-unique reset restores stock definition");

            var vanillaApplied = await pm.ApplyAsync(UniqueBalancePresets.VanillaUniquesPresetId);
            Check(vanillaApplied is not null && state.Current.UniquesByKey.Count == 0,
                "Applying vanilla uniques preset clears all unique overrides");
            var checkStockKey = groups[2].Key;
            var stock2 = unique.ByKey(checkStockKey)!;
            Check(unique.Catalog.Find(stock2.Name, stock2.BaseTypeId) == stock2.StockDefinition,
                "Vanilla uniques preset restores native stock definitions");
        }
        Check(new BalanceStudioState(Console.WriteLine, preset).Current.UniquesByKey.Count == 0,
            "Cleared unique overrides remain empty after reload");
    }

    static async Task CheckWeakGemsPreset(string root, UniqueCatalogBridge unique)
    {
        var gemPresets = GemBalancePresets.BuildBuiltInGemPresets();
        var weakPreset = gemPresets.Single(p => p.Id == GemBalancePresets.WeakGemsPresetId);
        var vanillaPreset = gemPresets.Single(p => p.Id == GemBalancePresets.VanillaGemsPresetId);
        Check(weakPreset.BuiltIn && weakPreset.Scope == "gems"
            && weakPreset.Name == "Ребаланс слабых гемов (только баффы)"
            && weakPreset.NameEn == "Weak Gems Rebalance (Buffs Only)"
            && weakPreset.Data.Awakened is null
            && weakPreset.Data.Gems is { Count: 177 }, "Weak gems preset metadata and 177-gem count");
        Check(vanillaPreset.BuiltIn && vanillaPreset.Scope == "gems"
            && vanillaPreset.Data.Gems is { Count: 0 }, "Vanilla gems reset preset");

        var gemCatalog = new GemCatalogBridge();
        var gems = weakPreset.Data.Gems!;
        Check(!gems.ContainsKey("Hexblast"), "Preset must not overwrite user Hexblast override");

        foreach (var (effectId, ov) in gems)
        {
            var desc = gemCatalog.ByEffectId(effectId);
            Check(desc is not null, $"Missing gem in GemCatalogBridge: {effectId}");
            Check(!desc!.IsAwakened && !desc.IsExceptional && !desc.IsVaal
                && !desc.EffectId.Contains("Royale", StringComparison.OrdinalIgnoreCase)
                && !desc.EffectId.Contains("PvP", StringComparison.OrdinalIgnoreCase)
                && !desc.EffectId.Contains("Monster", StringComparison.OrdinalIgnoreCase),
                $"Invalid non-player gem category in preset: {effectId}");
            Check(ov.DamagePct >= 0 && ov.DamagePerLevelPct >= 0 && ov.SpeedPct is >= 0 and <= 20
                && ov.FlatRadius >= 0 && ov.AoePct >= 0 && ov.EffectStrengthPct >= 0
                && ov.BonusLevel >= 0 && ov.BonusQuality >= 0
                && ov.DamagePct + 19 * ov.DamagePerLevelPct <= 70,
                $"Invalid or out-of-bounds buff values for {effectId}");

            foreach (var (statKey, statVal) in ov.StatOverrides)
            {
                uint? resolved = GemBalanceHooks.ResolveStatKey(statKey);
                Check(resolved is uint rk && rk > 0 && rk <= Program.Stats.Names.Count,
                    $"Unknown stat override key '{statKey}' on {effectId}");
            }

            foreach (int lvl in new[] { 1, 20 })
            {
                var before = gemCatalog.ReadBaseStats(desc.EffectRow, lvl);
                var after = gemCatalog.ReadModifiedStats(desc, lvl, ov);
                bool anyChanged = after.Any(kv => !before.TryGetValue(kv.Key, out int bv) || bv != kv.Value)
                    || before.Any(kv => !after.TryGetValue(kv.Key, out int av) || av != kv.Value);
                Check(anyChanged, $"Preset override produced no stat changes on {effectId} at level {lvl}");

                if (desc.IsSupport && ov.EffectStrengthPct > 0)
                {
                    foreach (var (k, bv) in before)
                    {
                        Check(after.TryGetValue(k, out int av) && av >= bv,
                            $"Support {effectId} stat '{k}' decreased from {bv} to {av} at level {lvl}");
                    }
                }
                foreach (var (sk, _) in ov.StatOverrides)
                {
                    if (before.TryGetValue(sk, out int bv))
                        Check(after.TryGetValue(sk, out int av) && av > bv,
                            $"StatOverride '{sk}' on {effectId} at level {lvl} must be strictly > base {bv} (got {av})");
                }
            }
        }

        string webRoot = Path.Combine(root, "Mods/Binaries/balance-studio/Web");
        var tempState = new BalanceStudioState(_ => { });
        tempState.ReplaceAllGems(gems);
        foreach (bool ru in new[] { true, false })
        {
            var notes = new PatchNotes(ru, "Test", 1, webRoot);
            notes.Build(tempState.Current, new AccessConfig(), gemCatalog, unique);
            var gemSec = notes.Sections.Single(s => s.Id == "gems");
            Check(gemSec.Entries.Count >= 177, $"PatchNotes ({(ru ? "RU" : "EN")}) gem entries >= 177");
            int nerfCount = notes.Sections.SelectMany(s => s.Entries).Count(e => e.Kind == "nerf");
            Check(nerfCount == 0, $"PatchNotes ({(ru ? "RU" : "EN")}) must have 0 nerfs, got {nerfCount}");

            var adminJson = JsonSerializer.SerializeToElement(notes.BuildAdminChanges(tempState.Current, new AccessConfig(), gemCatalog, unique));
            Check(adminJson.GetProperty("TabCounts").GetProperty("gems").GetInt32() == 177,
                $"AdminChanges ({(ru ? "RU" : "EN")}) gems count == 177");
        }

        tempState.ResetAllGems();
        tempState.SetAwakenedConfig(new AwakenedDropConfig { DropsEnabled = false });
        var pm = new PresetManager(tempState, null!, null!, null!, null!, null!, null!, null!, _ => { });
        var listed = pm.List("gems");
        Check(listed.Any(p => p.Id == GemBalancePresets.WeakGemsPresetId)
            && listed.Any(p => p.Id == GemBalancePresets.VanillaGemsPresetId),
            "PresetManager.List('gems') includes both built-in gem presets");
        var applied = await pm.ApplyAsync(GemBalancePresets.WeakGemsPresetId);
        Check(applied is not null && tempState.Current.GemsByEffectId.Count == 177 && !tempState.Current.AwakenedDropsEnabled,
            "Applying weak gems preset loads 177 gems and preserves Awakened config");
        var reset = await pm.ApplyAsync(GemBalancePresets.VanillaGemsPresetId);
        Check(reset is not null && tempState.Current.GemsByEffectId.Count == 0,
            "Applying vanilla gems preset clears gem overrides");
    }

    static async Task ToolHttp(string root, UniqueCatalogBridge unique, ItemBuilder builder)
    {
        string mod = Path.Combine(root,"Mods/Binaries/balance-studio");
        bool browser = Environment.GetEnvironmentVariable("BS_TOOLS_BROWSER") == "1";
        int port = Random.Shared.Next(32000,47000);
        var ctor = typeof(WebEditorServer).GetConstructors().Single();
        object? Argument(System.Reflection.ParameterInfo p) => p.Name switch
        {
            "port" => port, "modFolder" => mod, "uniqueCatalog" => unique,
            "access" => new AccessControl(Console.WriteLine), "log" => (Action<string>)Console.WriteLine,
            _ => null
        };
        using var editor = (WebEditorServer)ctor.Invoke(ctor.GetParameters().Select(Argument).ToArray());
        editor.Builder = builder;
        using var server = new System.Net.HttpListener();
        foreach (int p in new[]{port,port+1}) server.Prefixes.Add($"http://localhost:{p}/");
        server.Start();
        using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler {UseProxy=false});
        async Task<string> Request(bool guest, string path, int expected, bool post=false)
        {
            string url = $"http://localhost:{port+(guest?1:0)}/{path}";
            var request = post ? http.PostAsync(url,new System.Net.Http.StringContent("{}")) : http.GetAsync(url);
            var ctx = await server.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(5));
            await editor.CheckRequest(ctx,guest);
            using var res = await request;
            Check((int)res.StatusCode == expected, $"{path} expected {expected}, got {res.StatusCode}");
            return await res.Content.ReadAsStringAsync();
        }
        string[] Files() => Directory.EnumerateFiles(".", "*", SearchOption.AllDirectories)
            .Select(f => $"{f}:{File.GetLastWriteTimeUtc(f).Ticks}:{new FileInfo(f).Length}").Order().ToArray();
        var before = Files();
        foreach (string op in new[]{"catalog","options","preview","save","delete","give"})
            foreach (bool post in new[]{false,true}) await Request(true, "api/builder/"+op, 403, post);
        foreach (string file in new[]{"index.html","js/tab-builder.js","builder.css","js/tab-trees.js"}) await Request(true,file,403);
        await Request(true,"api/labyrinth",403,true);
        foreach (string tier in new[]{"normal","cruel","merciless","uber"})
        {
            var json = await Request(true,"api/labyrinth?difficulty="+tier+"&date=2026-12-14",200);
            using var doc = JsonDocument.Parse(json);
            Check(doc.RootElement.GetProperty("graph").GetProperty("shortest").GetArrayLength()>2,"GET route "+tier);
        }
        Check(before.SequenceEqual(Files()), "Guest requests do not change any fixture file");
        await Request(false,"api/labyrinth",403);
        await Request(false,"js/labyrinth.js",403);
        Check(!(await Request(false,"portal",200)).Contains("labyrinth.js"),"No labyrinth on admin portal");
        if (!browser) return;
        using var process=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("node"){
            ArgumentList={Path.Combine(mod,"Tools/verify-filter-browser.js"),port.ToString(),"tools"},UseShellExecute=false
        })!;
        var exit=process.WaitForExitAsync();
        while(!exit.IsCompleted)
        {
            var pending=server.GetContextAsync();
            if(await Task.WhenAny(pending,exit)==exit)break;
            var ctx=await pending;
            bool guest=ctx.Request.Url!.Port==port+1;
            string path=ctx.Request.Url.AbsolutePath;
            // Only unrelated landing-page services are replaced on the isolated host.
            if (path is "/api/portal/summary" or "/api/portal/patchnotes" or "/api/gems" or "/api/presets" or "/api/changes")
            {
                ctx.Response.ContentType="application/json";
                ctx.Response.Close(System.Text.Encoding.UTF8.GetBytes(path=="/api/portal/summary"?"{\"portal\":{}}":path=="/api/changes"?"{\"totalCount\":0,\"tabCounts\":{},\"groups\":[]}":"{}"),false);
            }
            else if (!guest && path=="/")
            {
                var html=File.ReadAllText(Path.Combine(mod,"Web/index.html")).Replace("initApp();</script>",
                    "loadGems=loadPresetsForScope=()=>{};initApp();</script>");
                ctx.Response.ContentType="text/html; charset=utf-8";
                ctx.Response.Close(System.Text.Encoding.UTF8.GetBytes(html),false);
            }
            else await editor.CheckRequest(ctx,guest);
        }
        Check(process.ExitCode==0,"Chrome tools checks");
    }

    static void Presets()
    {
        bool Valid(string scope, PresetPayload data) => WebEditorServer.CheckImport(scope, data) is not null;
        Check(Valid("affliction", new() { Affliction = new(true, TwwtDropChance: 0) })
            && Valid("all", new() { Idols = new(), Affliction = new() })
            && Valid("idols", new() { Idols = new() }), "Restored and legacy presets");
        Check(!Valid("affliction", new() { Affliction = new(TwwtMinAreaLevel: 101) })
            && !Valid("idols", new() { Affliction = new() }), "Reject invalid or mixed scopes");
        Check(Valid("gems", new() { Awakened = new() { DropsEnabled = false } }), "Awakened preset");
        Check(Valid("fastcampaign", new() { FastCampaign = new(true, 10, 0) }), "Fast preset import");
        Check(!Valid("fastcampaign", new() { FastCampaign = new(true, 101, 50) }), "Reject invalid XP");
        Check(Valid("skipcampaign", new() { SkipCampaign = new() }), "Skip preset import");
        Check(Valid("campaign", new() { Campaign = new(), Paragon = new() }), "Campaign preset import");
        Check(Valid("difficulty", new() { Monsters = new() }) && Valid("difficulty", new() { Difficulty = new() }), "New and legacy difficulty");
        Check(!Valid("difficulty", new() { Monsters = new(), Campaign = new() }), "Prevent cross-section overwrite");
        Check(Valid("all", new() { Difficulty = new(), FastCampaign = new(), SkipCampaign = new() }), "League profile import");
    }

    static async Task QolChecks(string root, UniqueCatalogBridge unique)
    {
        string mod = Path.Combine(root, "Mods/Binaries/balance-studio");

        // 0. Strict tab counts on admin (15) and guest (9)
        string indexHtml = File.ReadAllText(Path.Combine(mod, "Web/index.html"));
        string portalJs = File.ReadAllText(Path.Combine(mod, "Web/js/portal.js"));
        int adminTabs = indexHtml.Split("data-page=\"").Length - 1;
        Check(adminTabs == 15 && !indexHtml.Contains("tabBtnPatchnotes") && !indexHtml.Contains("panelPatchnotes"),
            $"Admin portal must keep exactly 15 tabs without Patchnotes (got {adminTabs})");
        string portalTabsFn = portalJs[portalJs.IndexOf("function portalTabs(", StringComparison.Ordinal)..portalJs.IndexOf("function renderTabs(", StringComparison.Ordinal)];
        int guestTabs = portalTabsFn.Split("['").Length - 1;
        Check(guestTabs == 9, $"Guest portal must keep exactly 9 tabs (got {guestTabs})");

        // Clean isolated config & history inside the temporary verify folder
        string modsDir = Path.Combine("data", "mods");
        if (Directory.Exists(modsDir))
        {
            foreach (string f in Directory.GetFiles(modsDir, "balance-studio*.json")) File.Delete(f);
            string histDir = Path.Combine(modsDir, "balance-studio-history");
            if (Directory.Exists(histDir)) Directory.Delete(histDir, recursive: true);
        }

        // Copy real Agents doc markdown files into temp Agents/ for real CoreStatusService compatibility checks
        if (Directory.Exists("Agents")) Directory.Delete("Agents", recursive: true);
        Directory.CreateDirectory("Agents/status");
        Directory.CreateDirectory("Agents/roadmap");
        Directory.CreateDirectory("Agents/docs/game");
        foreach (string f in Directory.GetFiles(Path.Combine(root, "Agents/status"), "*.md"))
            File.Copy(f, Path.Combine("Agents/status", Path.GetFileName(f)), overwrite: true);
        foreach (string f in Directory.GetFiles(Path.Combine(root, "Agents/roadmap"), "*.md"))
            File.Copy(f, Path.Combine("Agents/roadmap", Path.GetFileName(f)), overwrite: true);
        File.Copy(Path.Combine(root, "Agents/docs/game/loot-parity-checklist.md"), "Agents/docs/game/loot-parity-checklist.md", overwrite: true);

        // Prepare isolated cosmetics fixture
        Directory.CreateDirectory("fixture/qol/Data");
        File.Copy(Path.Combine(mod, "Data/cosmetics.json"), "fixture/qol/Data/cosmetics.json", overwrite: true);
        string cosSavesDir = Path.Combine("data", "mods", "balance-studio-cosmetics", "saves");
        Directory.CreateDirectory(cosSavesDir);
        File.WriteAllText(Path.Combine(cosSavesDir, "SmokeHero.json"), """{"cosmetics":[2800008412],"hideouts":[]}""");

        // 1. Unit tests for RevisionHistoryService (20 limit, path traversal, restore + password preservation)
        var unitState = new BalanceStudioState(Console.WriteLine);
        var unitAccess = new AccessControl(Console.WriteLine);
        unitAccess.SetPassword("Secret123!");
        string revUnitDir = Path.Combine("data", "mods", "rev-unit-test");
        var revUnit = new RevisionHistoryService(unitState, unitAccess, Console.WriteLine, revUnitDir);

        for (int i = 1; i <= 25; i++)
        {
            unitState.SetLootConfig(new LootBalanceConfig { Global = new() { Quantity = i } });
            revUnit.RecordSnapshot("loot", "save_" + i);
        }
        var unitList = revUnit.ListSummaries();
        Check(unitList.Count == 20, $"Revision limit must stay capped at 20 (got {unitList.Count})");
        Check(unitList[0].Reason == "save_25" && unitList[^1].Reason == "save_6", "Revisions ordered newest first and pruned oldest 5");

        foreach (string badId in new[] { "../secret", "..\\secret", "sub/rev", "sub\\rev", "rev.json", "", "   ", new string('a', 85) })
        {
            Check(!revUnit.TryLoadRevision(badId, out _, out bool invalid) && invalid, $"Path traversal / bad revision id rejected: {badId}");
        }
        Check(!revUnit.TryLoadRevision("rev_missing_0001", out _, out bool missingInvalid) && !missingInvalid, "Missing valid id distinguishes not-found");

        string targetId = unitList[^1].Id; // save_6 (Quantity = 6)
        Check(revUnit.TryLoadRevision(targetId, out var loadedRev, out _) && loadedRev is not null, "Load saved revision");
        revUnit.RestoreFilesToDisk(loadedRev!);
        Check(Math.Abs(unitState.Current.Loot.Global.Quantity - 6.0) < 1e-6, "Revision files restored into state");
        Check(unitAccess.Current.HasPassword && unitAccess.VerifyPassword("Secret123!"), "Revision restore never erases admin password hash");
        var accessPath = AccessControl.AccessFilePath;
        var session = unitAccess.CreateSession();
        using (File.Open(accessPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            try { unitAccess.SetPassword("failed"); throw new Exception("password replaced"); } catch (BalanceSaveException) { }
            try { unitAccess.ResetToDefaults(false); throw new Exception("reset succeeded"); } catch (BalanceSaveException) { }
        }
        Check(unitAccess.ValidateSession(session) && unitAccess.VerifyPassword("Secret123!")
            && new AccessControl(Console.WriteLine).VerifyPassword("Secret123!"), "Password and session survive denied replace");
        var accessRaw = File.ReadAllText(accessPath);
        File.WriteAllText(accessPath, """{"passwordHash":"secret-marker","passwordSalt":"salt-marker","portalPort":[]}""");
        try { revUnit.RecordSnapshot("access", "bad"); throw new Exception("invalid access accepted"); } catch (JsonException) { }
        File.WriteAllText(accessPath, accessRaw);
        Check(Directory.GetFiles(revUnitDir).All(f => !File.ReadAllText(f).Contains("passwordHash", StringComparison.OrdinalIgnoreCase)
            && !File.ReadAllText(f).Contains("passwordSalt", StringComparison.OrdinalIgnoreCase)), "History contains no access secrets");
        string cadiroPath = BalanceStudioState.CadiroFatedFilePath;
        File.WriteAllText(cadiroPath, "{}");
        var legacy = new ConfigRevisionRecord { Files = new() { ["loot"] = loadedRev!.Files["loot"] } };
        revUnit.RestoreWithSafety(legacy);
        Check(File.Exists(cadiroPath), "Legacy missing key leaves Cadiro intact");
        unitState.SetLootConfig(new() { Global = new() { Quantity = 3 } });
        legacy.Files["cadiro"] = null;
        using (File.Open(cadiroPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            try { revUnit.RestoreWithSafety(legacy); throw new Exception("partial restore"); } catch (BalanceSaveException) { }
        }
        Check(unitState.Current.Loot.Global.Quantity == 3 && new BalanceStudioState(Console.WriteLine).Current.Loot.Global.Quantity == 3,
            "Late restore failure rolls back disk and memory");
        revUnit.RestoreWithSafety(legacy);
        Check(!File.Exists(cadiroPath), "Explicit null removes only named section");
        var batches = new PresetManager(unitState, null!, null!, null!, null!, null!, null!, null!, Console.WriteLine);
        string craftPath = BalanceStudioState.CraftingFilePath;
        if (!File.Exists(craftPath)) File.WriteAllText(craftPath, "{}");
        var beforeBatch = unitState.Current;
        var beforeLoot = File.ReadAllText(BalanceStudioState.LootFilePath);
        using (File.Open(craftPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            try
            {
                await batches.ApplyPayloadAsync("all", new() { Loot = new() { Global = new() { Quantity = 7 } },
                    Crafting = new() { ClassicHarvest = new() { Enabled = true } } });
                throw new Exception("Batch unexpectedly succeeded");
            }
            catch (BalanceSaveException) { }
        }
        Check(ReferenceEquals(unitState.Current, beforeBatch) && File.ReadAllText(BalanceStudioState.LootFilePath) == beforeLoot,
            "Preset failure on later section rolls back disk without publishing a partial snapshot");
        int refreshCount = 0;
        unitState.ConvenienceChanged += () => refreshCount++;
        await batches.ApplyPayloadAsync("campaign", new() { Qol = new() { AutoLevelGems = true } });
        Check(refreshCount == 1 && unitState.Current.EffectiveConvenience.AutoLevelGems,
            "QoL preset sends one refresh");
        revUnit.RestoreWithSafety(loadedRev!);
        Check(refreshCount == 2, "Revision sends one QoL refresh");
        Directory.Delete(revUnitDir, recursive: true);

        // 2. AccessConfig & Permission checks for /bs_respec and /bs_respec_atlas + PatchNotes
        Check(AccessControl.NormalizeRespecCommandAccess("OFF") == "off"
            && AccessControl.NormalizeRespecCommandAccess("admins") == "admins"
            && AccessControl.NormalizeRespecCommandAccess("ALL") == "all"
            && AccessControl.NormalizeRespecCommandAccess("unexpected") == "off", "Normalize RespecCommandAccess");

        var cfgOff = new AccessConfig { RespecCommandAccess = "off", AdminAccounts = ["Boss"] };
        Check(!AccessControl.CanAccountRunRespecCommand(cfgOff, "Boss", out string rOff) && rOff == "respec_disabled", "Respec off denies even admin");

        var cfgAdmins = new AccessConfig { RespecCommandAccess = "admins", AdminAccounts = ["Boss"] };
        Check(AccessControl.CanAccountRunRespecCommand(cfgAdmins, "boss", out _)
            && !AccessControl.CanAccountRunRespecCommand(cfgAdmins, "GuestPlayer", out string rAdm) && rAdm == "respec_admin_required"
            && !AccessControl.CanAccountRunRespecCommand(cfgAdmins with { AdminAccounts = [] }, "Anyone", out _), "Respec admins mode");

        var cfgAll = new AccessConfig { RespecCommandAccess = "all", CommandFirewallEnabled = true, FirewallMode = "whitelist", WhitelistCommands = ["played"], AdminAccounts = ["Boss"] };
        Check(AccessControl.CanAccountRunRespecCommand(cfgAll, "GuestPlayer", out string rAll) && rAll == "respec_all", "Respec all bypasses firewall");

        var pnRuOn = new PatchNotes(true, "Standard", 1, Path.Combine(mod, "Web"));
        pnRuOn.Build(new BalanceStudioState(_ => { }).Current, cfgAll);
        Check(pnRuOn.Text.Contains("/bs_respec, /bs_respec_atlas") && pnRuOn.Text.Contains("Все игроки"), "PatchNotes shows enabled respec commands");

        var pnRuOff = new PatchNotes(true, "Standard", 1, Path.Combine(mod, "Web"));
        pnRuOff.Build(new BalanceStudioState(_ => { }).Current, cfgOff);
        Check(!pnRuOff.Text.Contains("/bs_respec"), "PatchNotes hides disabled respec commands");

        // 3. MTX Utility classification checks
        Check(CosmeticsDropsEngine.IsUtilityCatalogItem("Pet Upgrade Scroll", "Consumable")
            && CosmeticsDropsEngine.IsUtilityCatalogItem("Upgrade Scroll S15", "Consumable")
            && CosmeticsDropsEngine.IsUtilityCatalogItem("Pet Convert to Normal Scroll", "Pet")
            && !CosmeticsDropsEngine.IsUtilityCatalogItem("Extra Gore", "Weapon Added Effect")
            && !CosmeticsDropsEngine.IsUtilityCatalogItem("Demonic Fireworks Back Attachment", "Armour Attachment"),
            "MTX utility item classification");

        // 3b. Per-character Ladder isolation + /played (commands.played-seconds) parity test
        if (Directory.Exists("sql")) Directory.Delete("sql", recursive: true);
        void CopyDir(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (string f in Directory.GetFiles(src)) File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), overwrite: true);
            foreach (string d in Directory.GetDirectories(src)) CopyDir(d, Path.Combine(dst, Path.GetFileName(d)));
        }
        CopyDir(Path.Combine(root, "sql"), "sql");
        string ladderDbPath = Path.GetFullPath(Path.Combine("data", "qol-ladder-checks.db"));
        Directory.CreateDirectory("data");
        Saves.Open(ladderDbPath);
        try
        {
            object dbObj = typeof(Saves).GetProperty("Db")!.GetValue(null)!;
            var cmdMethod = dbObj.GetType().GetMethod("Command",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance,
                [typeof(string), typeof((string, object)[])])!;
            void ExecSql(string sql)
            {
                using var cmd = (System.Data.Common.DbCommand)cmdMethod.Invoke(dbObj, [sql, Array.Empty<(string, object)>()])!;
                cmd.ExecuteNonQuery();
            }
            string accId = Guid.NewGuid().ToString();
            string created = DateTimeOffset.UtcNow.AddHours(-5).ToString("O");
            string lastPlayed = DateTimeOffset.UtcNow.ToString("O");
            ExecSql($"INSERT INTO accounts (id, name, account) VALUES ('{accId}', 'DualAcc', '{{}}')");
            ExecSql($"INSERT INTO account_characters (id, account_id, name, class, level, league, area_id, created_utc, last_played_utc) VALUES ('{Guid.NewGuid()}', '{accId}', 'PlayedHero', 1, 88, 'Standard', '1_1_1', '{created}', '{lastPlayed}')");
            ExecSql($"INSERT INTO account_characters (id, account_id, name, class, level, league, area_id, created_utc, last_played_utc) VALUES ('{Guid.NewGuid()}', '{accId}', 'FreshAlt', 3, 1, 'Standard', '1_1_1', '{lastPlayed}', '{lastPlayed}')");

            CharacterSaves.Write("PlayedHero", new CharacterSaves.Save([]));
            CharacterSaves.ChangeModuleData("PlayedHero", "commands.played-seconds", _ => "1769");
            CharacterSaves.Write("FreshAlt", new CharacterSaves.Save([]));

            using var telSvc = new PlayerTelemetryService(null!, Console.WriteLine);
            telSvc.KillForCharacter("DualAcc", "PlayedHero", "normal");
            telSvc.KillForCharacter("DualAcc", "PlayedHero", "map_boss");
            telSvc.DieForCharacter("DualAcc", "PlayedHero", "0", "0");
            telSvc.DieForCharacter("DualAcc", "PlayedHero", "Summit", "1");
            telSvc.Pickup("DualAcc", "PlayedHero", "Mirror of Kalandra", 2);
            var playedSnapStats = telSvc.Snapshot("DualAcc", "PlayedHero")!;
            Check(playedSnapStats.DeathAreas.Count == 1 && playedSnapStats.DeathAreas["Summit"] == 1
                && !playedSnapStats.DeathAreas.ContainsKey("0")
                && playedSnapStats.DeathKinds["hit"] == 1 && playedSnapStats.DeathKinds["degen"] == 1
                && playedSnapStats.Currency["Mirror of Kalandra"] == 2,
                "Character stats sanitize '0' death area and normalize death kinds + Mirror pickup");

            var ldState = new BalanceStudioState(Console.WriteLine);
            using var ldCos = new CosmeticsDropsEngine(ldState, "fixture/qol", Console.WriteLine);
            using var ldChal = new ChallengesEngine(ldState, telSvc, ldCos, unique, Console.WriteLine);
            var ldSnaps = new BuildSnapshotService(unique.Formatter, Console.WriteLine);
            using var ldSvc = new LadderService(ldState, null!, telSvc, ldChal, ldSnaps, Console.WriteLine);
            Check(ldSvc.BuilderTargets().Where(t => t.Account == "DualAcc").Select(t => t.Name).Order()
                .SequenceEqual(["FreshAlt", "PlayedHero"]), "Builder targets include both characters");

            // Capture 1 snapshot ONLY for PlayedHero (FreshAlt stays 0)
            var preRows = ldSvc.BuildAllRows(includeHidden: false);
            var heroPre = preRows.Single(r => r.Name == "PlayedHero");
            ExecSql("UPDATE account_characters SET level = 89 WHERE name = 'PlayedHero'");
            preRows.Clear();
            var parallel = await Task.WhenAll(Enumerable.Range(0, 8).Select(i =>
                Task.Run(() => ldSvc.BuildAllRows(i % 2 == 0).Single(r => r.Name == "PlayedHero").Level)));
            Check(heroPre.Level == 88 && parallel.All(level => level == 88),
                "Wave 2 ladder shares one TTL snapshot across concurrent admin and public reads");
            var ladderCfg = ldState.Current.Ladder;
            ldState.SetLadderConfig(ladderCfg with { HideAccounts = ["DualAcc"] });
            Check(ldSvc.BuildAllRows().Count == 0 && ldSvc.BuildAllRows(true).Count == 2,
                "Wave 2 cached roster respects immediate visibility changes");
            ldState.SetLadderConfig(ladderCfg with { AutoSnapshotsEnabled = true, SnapshotMilestonesHours = [new() { Id = "batch", Hours = 1 }] });
            var resting = new Player(new AreaLayout(1, "1_1_1", 50, 50, 1, 1, (_, _) => true, []), 1, 1);
            resting.Character.Name = "PlayedHero";
            for (int i = 0; i < 8; i++) await ldSvc.OnCharacterAtRest(resting);
            Check(SpinWait.SpinUntil(() => ldSnaps.HasCharacterSnapshot("batch", "PlayedHero"), 5000)
                && ldSnaps.ListSnapshotsForCharacter("PlayedHero").Single().Level == 89
                && !ldSnaps.HasCharacterSnapshot("batch", "FreshAlt"),
                "Batched rest snapshots read fresh levels only for departing characters");
            ldSnaps.DeleteGroup("batch");
            var captures = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
                Task.Run(() => ldSvc.CaptureManualSnapshotNow("same label", null))));
            Check(captures[0].GroupId != captures[1].GroupId && captures.All(c => c.SavedCount > 0),
                "Parallel manual snapshots have distinct groups");
            foreach (var cap in captures) ldSnaps.DeleteGroup(cap.GroupId);
            ldState.SetLadderConfig(ladderCfg);
            ExecSql("UPDATE account_characters SET level = 88 WHERE name = 'PlayedHero'");
            ldSnaps.SaveGroupSnapshots("g_one", "HeroSnap", "HeroSnap", "manual", null, "", [LadderService.ToMetaInput(heroPre)], 10);

            var rows = ldSvc.BuildAllRows(includeHidden: false);
            var heroRow = rows.Single(r => r.Name == "PlayedHero");
            var altRow = rows.Single(r => r.Name == "FreshAlt");
            Check(heroRow.PlaytimeSeconds == 1769 && heroRow.TotalKills == 2 && heroRow.BossKills == 1 && heroRow.Deaths == 2 && heroRow.SnapshotCount == 1,
                $"PlayedHero matches /played=1769 and own telemetry (got {heroRow.PlaytimeSeconds}s, {heroRow.TotalKills}k, {heroRow.Deaths}d, {heroRow.SnapshotCount}snaps)");
            Check(altRow.PlaytimeSeconds == 0 && altRow.TotalKills == 0 && altRow.BossKills == 0 && altRow.Deaths == 0 && altRow.SnapshotCount == 0,
                $"FreshAlt on same account stays strictly 0 (got {altRow.PlaytimeSeconds}s, {altRow.TotalKills}k, {altRow.Deaths}d, {altRow.SnapshotCount}snaps)");

            var qRes = JsonSerializer.SerializeToElement(ldSvc.BuildLadderQueryResult(null, null, null, null, null));
            var sumEl = qRes.GetProperty("Summary");
            Check(sumEl.GetProperty("TotalKills").GetInt64() == 2
                && sumEl.GetProperty("TotalDeaths").GetInt64() == 2
                && sumEl.GetProperty("TotalSnapshotsCount").GetInt64() == 1,
                "Ladder summary KPIs sum per-character stats honestly without duplicating across alts");

            // Shadow-ban hides DualAcc from public ladder immediately (invalidating 45s cache) while keeping admin visibility
            string ldModFile = Path.Combine("data", "mods", "ladder-mod-check.json");
            var ldModStore = new ModerationStore(Console.WriteLine, ldModFile);
            using (var ldModSvc = new ModerationService(ldModStore, unitAccess, null, null, null, ldSvc, Console.WriteLine))
            {
                ldModSvc.Register("studio-check-ladder-shadow");
                ldModSvc.ShadowBan("DualAcc", 0.15, 0.15, 0.15, 0.25, true, true, "ladder hide", null);
                Check(ldSvc.BuildAllRows(includeHidden: false, includeShadowBanned: false).Count == 0
                    && ldSvc.BuildAllRows(includeHidden: false, includeShadowBanned: true).Count == 2,
                    "ShadowBan hides account from public LadderService while keeping admin visibility");
                ldModSvc.ShadowUnban("DualAcc");
                Check(ldSvc.BuildAllRows(includeHidden: false, includeShadowBanned: false).Count == 2,
                    "ShadowUnban restores public LadderService visibility immediately");
            }
            if (File.Exists(ldModFile)) File.Delete(ldModFile);
        }
        finally
        {
            if (Directory.Exists("sql")) Directory.Delete("sql", recursive: true);
        }

        // Reset clean state & access before live HTTP + Browser tests
        if (File.Exists(AccessControl.AccessFilePath)) File.Delete(AccessControl.AccessFilePath);
        foreach (string f in Directory.GetFiles(modsDir, "balance-studio*.json")) File.Delete(f);
        string liveHistDir = Path.Combine(modsDir, "balance-studio-history");
        if (Directory.Exists(liveHistDir)) Directory.Delete(liveHistDir, recursive: true);

        var qolUniquePreset = UniqueBalancePresets.Load(mod, unique, Console.WriteLine)
            ?? throw new InvalidOperationException("Weak uniques preset unavailable to QoL fixture");
        var qolState = new BalanceStudioState(Console.WriteLine, qolUniquePreset);
        using var qolUniqueHooks = new UniqueBalanceHooks(qolState, unique, new LootCatalogBridge(unique), Console.WriteLine);
        qolUniqueHooks.Register("studio-check-qol-weak-uniques");
        var qolPresets = new PresetManager(qolState, qolUniqueHooks, null!, null!, null!, null!, null!, null!, Console.WriteLine);
        var qolAccess = new AccessControl(Console.WriteLine);
        using var qolCosmetics = new CosmeticsDropsEngine(qolState, "fixture/qol", Console.WriteLine);
        using var qolPetAuto = new PetAutoLootEngine(qolState, qolCosmetics, null!, Console.WriteLine);

        using var settingsQ = new SystemSettingsCoordinator(Console.WriteLine);
        using var campaignQ = new CampaignProgressionEngine(qolState, settingsQ, Console.WriteLine);
        using var telemetryQ = new PlayerTelemetryService(campaignQ, Console.WriteLine);
        using var challengesQ = new ChallengesEngine(qolState, telemetryQ, qolCosmetics, unique, Console.WriteLine);
        using var ladderQ = new LadderService(qolState, campaignQ, telemetryQ,
            challengesQ,
            new BuildSnapshotService(unique.Formatter, Console.WriteLine), Console.WriteLine);
        using var qolConvenience = new ConvenienceService(qolState, Console.WriteLine);
        using var qolChatHub = new ChatHubService(qolState, Console.WriteLine);
        var qolGemCatalog = new GemCatalogBridge();
        var qolLootCatalog = new LootCatalogBridge(unique);
        using var qolLootHooks = new LootBalanceHooks(qolState, qolLootCatalog, unique, Console.WriteLine);
        string qolDropFeedHistPath = Path.Combine(modsDir, "balance-studio-drop-feed.json");
        using var qolDropFeed = new DropFeedService(qolState, qolLootCatalog, unique, qolGemCatalog, qolChatHub, Console.WriteLine, qolDropFeedHistPath);
        string qolDeathRecapHistPath = Path.Combine(modsDir, "balance-studio-death-recap.json");
        using var qolDeathRecap = new DeathRecapService(qolState, Console.WriteLine, qolDeathRecapHistPath);
        string qolModFile = Path.Combine(modsDir, "balance-studio-moderation.json");
        var qolModStore = new ModerationStore(Console.WriteLine, qolModFile);
        using var qolModeration = new ModerationService(qolModStore, qolAccess, qolChatHub, qolDropFeed, qolDeathRecap, ladderQ, Console.WriteLine);
        qolModeration.Register("studio-check-qol-moderation");
        const int qPort = 7075;
        var ctor = typeof(WebEditorServer).GetConstructors().Single();
        using var qolSettings = new SystemSettingsCoordinator(Console.WriteLine);
        using var monsterDiffQ = new MonsterDifficultyEngine(qolState, qolSettings, Console.WriteLine, (_, _, _) => { });
        object? QolArg(System.Reflection.ParameterInfo p) => p.Name switch
        {
            "port" => qPort,
            "modFolder" => mod,
            "state" => qolState,
            "convenience" => qolConvenience,
            "chatHub" => qolChatHub,
            "dropFeed" => qolDropFeed,
            "deathRecap" => qolDeathRecap,
            "moderation" => qolModeration,
            "monsterDifficultyEngine" => monsterDiffQ,
            "campaignEngine" => campaignQ,
            "telemetryService" => telemetryQ,
            "challengesEngine" => challengesQ,
            "ladderService" => ladderQ,
            "access" => qolAccess,
            "catalog" => qolGemCatalog,
            "uniqueHooks" => qolUniqueHooks,
            "idolCatalog" => new IdolCatalogBridge(unique.Formatter, unique),
            "lootCatalog" => qolLootCatalog,
            "lootHooks" => qolLootHooks,
            "presets" => qolPresets,
            "uniqueCatalog" => unique,
            "cosmeticsDrops" => qolCosmetics,
            "petAutoLoot" => qolPetAuto,
            "log" => (Action<string>)Console.WriteLine,
            _ => null
        };
        using var qolServer = (WebEditorServer)ctor.Invoke(ctor.GetParameters().Select(QolArg).ToArray());

        if (Environment.GetEnvironmentVariable("BS_CHECK_HTTP") == "1")
        {
            static int LoopbackPort()
            {
                using var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
                probe.Start();
                return ((System.Net.IPEndPoint)probe.LocalEndpoint).Port;
            }
            int adminPort = LoopbackPort(), guestPort = LoopbackPort();
            while (guestPort == adminPort) guestPort = LoopbackPort();
            using var listeners = (WebEditorServer)ctor.Invoke(ctor.GetParameters().Select(p =>
                p.Name == "port" ? adminPort : QolArg(p)).ToArray());
            listeners.ApplyListenerMode(false, true, guestPort);
            using var live = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(15) };
            string adminUrl = $"http://localhost:{adminPort}/api/";
            string guestUrl = $"http://localhost:{guestPort}/api/";
            using var adminGet = await live.GetAsync(adminUrl + "auth/status");
            Check(adminGet.IsSuccessStatusCode && JsonSerializer.Deserialize<JsonElement>(await adminGet.Content.ReadAsStringAsync())
                .GetProperty("ok").GetBoolean(), "Admin listener status contract");
            using var forbidden = await live.PostAsync(guestUrl + "loot/smartid/reset", new StringContent("{}"));
            Check((int)forbidden.StatusCode == 403, "Guest listener refuses writes");
            using var checkBuild = await live.PostAsync(guestUrl + "core-status/check-build", new StringContent("Spark"));
            Check((int)checkBuild.StatusCode == 200, "Public build calculation remains enabled");
            using var oversized = await live.PostAsync(adminUrl + "auth/login", new ByteArrayContent(new byte[8388609]));
            Check((int)oversized.StatusCode == 413, "Admin JSON byte ceiling");
            Console.WriteLine("[OK] Both production listeners, byte ceiling, public calculation and guest write rejection.");
        }

        // Build deterministic PoB export code & Ladder fixtures for Chrome checks
        var sampleBuild = new BuildSnapshot(
            Name: "SmokeExile",
            Account: "SmokeHero",
            League: "Standard",
            ClassName: "Marauder",
            ClassId: 1,
            AscendancyName: "Juggernaut",
            Level: 94,
            ParagonLevel: 0,
            Experience: 2_800_000_000UL,
            CapturedUtc: DateTime.UtcNow.ToString("O"),
            SnapshotId: "live",
            SnapshotLabel: "Live",
            IsOnline: true,
            Dead: false,
            Hardcore: false,
            AreaId: "1_1_1",
            LastPlayedUtc: DateTime.UtcNow.ToString("O"),
            LiveMaxLife: 5400,
            LiveMaxEnergyShield: 1200,
            LiveMaxMana: 650,
            MainSkill: "Vaal Cleave",
            Telemetry: new SnapshotTelemetry(1500, 12, 2, 0, 0, 45, 16, 120, 36000, 5, 12),
            Equipment: [
                new SnapshotItem("Weapon1", 1, 0, 0, "The Whispering Ice", "Vile Staff", "Staff", "Unique", 80, 20, false, false, 0, false, false, [], [], [], [], [], [], [], []),
                new SnapshotItem("Belt", 1, 0, 0, "Mageblood", "Heavy Belt", "Belt", "Unique", 85, 20, false, false, 0, false, false, [], [], [], [], [], [], [], []),
            ],
            SkillGroups: [
                new SnapshotSkillGroup("BodyArmour", 0, 6, "Vaal Cleave", [
                    new SnapshotGem("Vaal Cleave", 20, 20, false, false, 0, 0, "Red"),
                    new SnapshotGem("Multistrike Support", 20, 20, false, true, 0, 1, "Red"),
                ]),
            ],
            Passives: new SnapshotPassiveTree(
                AllocatedCount: 95,
                Passives: [1],
                ClusterPassives: [2],
                MasteryEffects: new Dictionary<ushort, ushort> { [100] = 200 },
                AscendancyName: "Juggernaut",
                AscendancyNodes: [],
                AscendancyNodeNames: [],
                Keystones: [new SnapshotPassiveNode(1, "Resolute Technique", true, false, false)],
                Notables: [],
                ClusterCount: 1,
                MasteryCount: 1,
                Tattoos: new Dictionary<ushort, string>(),
                PantheonMajor: "Brine King",
                PantheonMinor: "Shakari",
                AtlasPoints: 100,
                AtlasAllocatedCount: 60));
        var (pobCode, _) = PobExportService.GenerateCode(sampleBuild);

        using var listener = new System.Net.HttpListener();
        foreach (int p in new[] { qPort, qPort + 1 })
            listener.Prefixes.Add($"http://127.0.0.2:{p}/");
        listener.Start();

        var cts = new CancellationTokenSource();
        async Task HandleFixtureHttpAsync(System.Net.HttpListenerContext ctx)
        {
            bool guest = ctx.Request.Url!.Port == qPort + 1;
            string path = ctx.Request.Url.AbsolutePath;

            if (guest && !path.StartsWith("/api/core-status/", StringComparison.Ordinal) && !string.Equals(ctx.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                await qolServer.CheckRequest(ctx, guest: true);
                return;
            }

            if (path is "/api/portal/summary" && ctx.Request.QueryString["fixture"] != "actual")
            {
                string summaryJson = """
                {
                  "portal": { "title": "LocalExile QoL", "welcome": "" },
                  "counts": { "ladderEnabled": true, "gems": 1, "uniques": 1 },
                  "gems": [ { "name": "Vaal Cleave", "override": { "damagePct": 25, "speedPct": 10, "bonusLevel": 1 } } ],
                  "uniques": [ { "name": "The Whispering Ice", "requiredLevel": 28, "implicits": [], "explicits": [ { "kind": "modified", "before": "a", "after": "b" } ] } ],
                  "awakened": { "enabled": true, "sources": [], "gems": [] },
                  "idols": { "enabled": true, "dropRate": 1.0, "uniqueIdols": [] },
                  "loot": { "uniqueWeights": [] }
                }
                """;
                byte[] b = System.Text.Encoding.UTF8.GetBytes(summaryJson);
                ctx.Response.StatusCode = 200;
                ctx.Response.ContentType = "application/json; charset=utf-8";
                ctx.Response.Close(b, false);
                return;
            }
            if (path is "/api/portal/ladder" or "/api/ladder/state")
            {
                string json = path == "/api/portal/ladder"
                    ? """
                      {
                        "enabled": true,
                        "summary": { "totalCharacters": 1, "onlineCount": 1, "totalKills": 1500, "totalDeaths": 0, "snapshotGroupsCount": 0 },
                        "leagues": ["Standard"],
                        "classes": ["Marauder", "Juggernaut"],
                        "characters": [
                          { "rank": 1, "name": "SmokeExile", "account": "SmokeHero", "league": "Standard", "className": "Marauder", "ascendancyName": "Juggernaut", "level": 94, "paragonLevel": 0, "mainSkill": "Vaal Cleave", "totalKills": 1500, "deaths": 0, "playtimeSeconds": 36000, "challengesCompleted": 5, "challengesPoints": 12, "delveDepth": 120, "snapshotCount": 0, "isOnline": true, "dead": false }
                        ]
                      }
                      """
                    : """
                      {
                        "enabled": true,
                        "config": { "enabled": true, "autoSnapshotsEnabled": false, "leagueStartUtc": "", "maxManualSnapshots": 20, "snapshotMilestonesHours": [], "hideAccounts": [] },
                        "accounts": ["SmokeHero"],
                        "leagues": ["Standard"],
                        "snapshotGroups": [],
                        "totalCharacters": 1,
                        "onlineCount": 1,
                        "topPreview": [
                          { "rank": 1, "name": "SmokeExile", "account": "SmokeHero", "league": "Standard", "className": "Marauder", "ascendancyName": "Juggernaut", "level": 94, "paragonLevel": 0, "mainSkill": "Vaal Cleave", "totalKills": 1500, "deaths": 0, "snapshotCount": 0, "isOnline": true }
                        ]
                      }
                      """;
                byte[] b = System.Text.Encoding.UTF8.GetBytes(json);
                ctx.Response.StatusCode = 200;
                ctx.Response.ContentType = "application/json; charset=utf-8";
                ctx.Response.Close(b, false);
                return;
            }
            if (path is "/api/portal/ladder/character" or "/api/ladder/character")
            {
                string json = JsonSerializer.Serialize(new
                {
                    Enabled = true,
                    Found = true,
                    RequestedSnapshot = "live",
                    Stats = new
                    {
                        Record = new
                        {
                            Name = "SmokeExile",
                            Sessions = 2L,
                            Seconds = 1769L,
                            RecentSessions = new long[] { 1200, 569 },
                            Online = true,
                            Deaths = 1L,
                            Streak = 500L,
                            BestStreak = 1500L,
                            Kills = 1500L,
                            KillTypes = new Dictionary<string, long> { ["normal"] = 1200, ["magic"] = 250, ["rare"] = 45, ["map_boss"] = 5 },
                            DeathAreas = new Dictionary<string, long> { ["Summit"] = 1 },
                            DeathKinds = new Dictionary<string, long> { ["hit"] = 1 },
                            Maps = new Dictionary<string, long> { ["Summit"] = 2 },
                            Currency = new Dictionary<string, long> { ["Mirror of Kalandra"] = 2, ["Chromatic Orb"] = 4, ["Chaos Orb"] = 15 },
                            Crafts = new Dictionary<string, long> { ["Orb of Alchemy"] = 3 },
                            Uniques = new Dictionary<string, long> { ["T0"] = 1, ["T3+"] = 4 },
                            Rarest = "Mageblood",
                            RarestWeight = 0.00028,
                        },
                        CurrencyIcons = new Dictionary<string, string>(),
                        RarestIcon = "",
                        ChallengesEnabled = true,
                        Completed = Array.Empty<object>(),
                        MtxEnabled = false,
                        Owned = 0,
                        Total = 12,
                    },
                    Build = sampleBuild,
                    AvailableSnapshots = Array.Empty<object>(),
                }, new JsonSerializerOptions(JsonSerializerDefaults.Web));
                byte[] b = System.Text.Encoding.UTF8.GetBytes(json);
                ctx.Response.StatusCode = 200;
                ctx.Response.ContentType = "application/json; charset=utf-8";
                ctx.Response.Close(b, false);
                return;
            }
            if (path is "/api/portal/ladder/pob" or "/api/ladder/pob")
            {
                string json = JsonSerializer.Serialize(new { Ok = true, Code = pobCode }, new JsonSerializerOptions(JsonSerializerDefaults.Web));
                byte[] b = System.Text.Encoding.UTF8.GetBytes(json);
                ctx.Response.StatusCode = 200;
                ctx.Response.ContentType = "application/json; charset=utf-8";
                ctx.Response.Close(b, false);
                return;
            }
            if (path is "/api/challenges/state" or "/api/portal/challenges"
                && ctx.Request.QueryString["fixture"] != "actual")
            {
                string json = path == "/api/challenges/state"
                    ? """{"config":{"enabled":true,"challenges":[]},"accounts":["SmokeHero"],"milestones":[],"rotations":[]}"""
                    : """{"enabled":true,"accounts":["SmokeHero"],"selectedAccount":"SmokeHero","totalActive":0,"totalPoints":0,"challenges":[],"milestones":[],"rotations":["Постоянные"],"activeRotation":"Постоянные"}""";
                byte[] b = System.Text.Encoding.UTF8.GetBytes(json);
                ctx.Response.StatusCode = 200;
                ctx.Response.ContentType = "application/json; charset=utf-8";
                ctx.Response.Close(b, false);
                return;
            }
            if ((path == "/api/presets" && ctx.Request.QueryString["scope"] == "uniques")
                || (path == "/api/portal/patchnotes" && (!qolState.Current.EffectiveTrees.IsEmpty || qolState.Current.UniquesByKey.Count > 0 || qolState.Current.Loot.BossTables.Count > 0
                    || ctx.Request.QueryString["fixture"] == "actual")))
            {
                await qolServer.CheckRequest(ctx, guest);
                return;
            }
            if (path is "/api/gems" or "/api/presets" or "/api/portal/patchnotes")
            {
                string json = path == "/api/presets"
                    ? """{"presets":[]}"""
                    : path == "/api/gems"
                        ? """{"version":1,"modifiedCount":0,"uniqueModifiedCount":0,"gems":[]}"""
                        : """
                          {
                            "title": "LocalExile QoL · Патчноут v7",
                            "league": "LocalExile QoL",
                            "revision": 7,
                            "text": "SmokeExile",
                            "markdown": "# SmokeExile",
                            "sections": [
                              {
                                "id": "gems",
                                "title": "Skill Gem Changes",
                                "symbol": "◆",
                                "entries": [
                                  { "label": "Damage", "before": "0%", "after": "+25%", "kind": "buff", "art": null, "entity": "Vaal Cleave", "delta": "" }
                                ]
                              },
                              {
                                "id": "loot",
                                "title": "Drops and Loot Generator",
                                "symbol": "⚖",
                                "entries": [
                                  { "label": "Global · Quantity", "before": "×1", "after": "×1 000 000", "kind": "buff", "art": null, "entity": "Global", "delta": "+99 999 900%" }
                                ]
                              }
                            ],
                            "icons": {}
                          }
                          """;
                byte[] b = System.Text.Encoding.UTF8.GetBytes(json);
                ctx.Response.StatusCode = 200;
                ctx.Response.ContentType = "application/json; charset=utf-8";
                ctx.Response.Close(b, false);
                return;
            }

            await qolServer.CheckRequest(ctx, guest);
        }

        var serverTask = Task.Run(async () =>
        {
            while (!cts.IsCancellationRequested)
            {
                System.Net.HttpListenerContext ctx;
                try { ctx = await listener.GetContextAsync().WaitAsync(cts.Token); }
                catch (OperationCanceledException) { break; }
                catch { break; }
                _ = Task.Run(async () =>
                {
                    try { await HandleFixtureHttpAsync(ctx); }
                    catch { try { ctx.Response.Abort(); } catch { } }
                });
            }
        });

        try
        {
            using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(10) };

            string guestUrl = $"http://127.0.0.2:{qPort + 1}";
            using var css = await http.GetAsync(guestUrl + "/patchnotes.css");
            var tag = css.Headers.ETag;
            Check(css.IsSuccessStatusCode && tag != null, "Static ETag");
            Measure("CSS", await css.Content.ReadAsByteArrayAsync());
            using var conditional = new HttpRequestMessage(HttpMethod.Get, guestUrl + "/patchnotes.css");
            conditional.Headers.IfNoneMatch.Add(tag!);
            using var unchanged = await http.SendAsync(conditional);
            Check((int)unchanged.StatusCode == 304 && unchanged.Headers.ETag?.Tag == tag!.Tag
                && (await unchanged.Content.ReadAsByteArrayAsync()).Length == 0, "Static 304");
            var webJson = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            byte[] JsonBytes(object data) => JsonSerializer.SerializeToUtf8Bytes(data, webJson);
            var summary = JsonBytes(qolServer.BuildPortalSummary(null));
            var compact = JsonBytes(qolServer.BuildPortalSummary("compatibility"));
            Measure("summary", summary);
            Measure("compatibility", compact);
            using var compatDoc = JsonDocument.Parse(compact);
            Check(compact.Length * 2 < summary.Length && new[] { "gems", "awakened", "uniques", "idols", "loot", "affliction" }
                .All(k => compatDoc.RootElement.TryGetProperty(k, out _)), "Compact compatibility fields");
            var source = qolServer.FilterRows();
            Check(ReferenceEquals(source, qolServer.FilterRows()), "Filter catalog hit");
            var rows = LootFilterCatalog.Prepare(source, new());
            var stock = LootFilterCatalog.Prepare(source, new() { Balance = false });
            var refs = WebEditorServer.StockRefs(rows, stock);
            Check(refs.Select(x => x is int i ? rows[i] : (FilterRow)x).SequenceEqual(stock), "Stock reference roundtrip");
            var filterBytes = WebEditorServer.FilterCatalogJson(source);
            Check(ReferenceEquals(filterBytes, WebEditorServer.FilterCatalogJson(source)), "Filter JSON hit");
            var defaults = new LootFilterConfig();
            Measure("filter legacy", JsonBytes(new { Config = defaults, rows, stock, FilterStyle.Themes,
                FilterStyle.Colors, FilterStyle.Shapes, Palettes = Enumerable.Range(0, 6).Select(FilterStyle.Palette),
                Fields = LootFilterEngine.Fields.Split() }));
            Measure("filter catalog", filterBytes);
            // 4. Live HTTP tests: Guest 7076 strictly read-only + 403 on revisions & mutations
            Check((int)(await http.GetAsync($"http://127.0.0.2:{qPort + 1}/api/revisions")).StatusCode == 403, "Guest GET /api/revisions must return 403");
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/revisions/restore", new System.Net.Http.StringContent("{\"id\":\"x\"}"))).StatusCode == 403, "Guest POST /api/revisions/restore must return 403");
            foreach (string mutPath in new[] { "api/access/save", "api/cosmetics/save", "api/loot/save", "api/gem/save", "api/presets/import" })
            {
                Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/{mutPath}", new System.Net.Http.StringContent("{}"))).StatusCode == 403, $"Guest POST /{mutPath} must return 403");
            }
            Check((int)(await http.PutAsync($"http://127.0.0.2:{qPort + 1}/api/portal/summary", new System.Net.Http.StringContent("{}"))).StatusCode == 403, "Guest PUT must return 403");

            // 5. Live HTTP tests: Campaign QoL config returns ok:true, MTX sorting on 7075 and 7076
            using (var qolDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort}/api/qol/config")))
            {
                Check(qolDoc.RootElement.TryGetProperty("ok", out var okProp) && okProp.GetBoolean()
                    && !qolDoc.RootElement.GetProperty("config").GetProperty("autoLevelGems").GetBoolean(),
                    "GET /api/qol/config must return ok:true with autoLevelGems=false by default");
            }
            using (var admMtxDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort}/api/cosmetics/account?name=SmokeHero&limit=80")))
            {
                var items = admMtxDoc.RootElement.GetProperty("items").EnumerateArray().ToArray();
                Check(items.Length >= 50 && items.Take(50).All(x => !CosmeticsDropsEngine.IsUtilityCatalogItem(x.GetProperty("name").GetString(), x.GetProperty("kind").GetString())),
                    "Admin /api/cosmetics/account puts utility scrolls at the end");
            }
            using (var admCosmCfg = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort}/api/cosmetics/config")))
            {
                var catEl = admCosmCfg.RootElement.GetProperty("catalog");
                Check(catEl.GetProperty("petValues").GetArrayLength() >= 10
                    && catEl.GetProperty("petTierCounts").GetArrayLength() == 4,
                    "Admin /api/cosmetics/config exposes petValues and 4 petTierCounts");
            }
            using (var admPetsT4 = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort}/api/cosmetics/account?name=SmokeHero&filter=pets&petTier=4&limit=40")))
            {
                var items = admPetsT4.RootElement.GetProperty("items").EnumerateArray().ToArray();
                Check(items.Length >= 1 && items.All(x => x.GetProperty("isPet").GetBoolean() && x.GetProperty("petTier").GetInt32() == 4 && x.GetProperty("petTierName").GetString() == "Uber"),
                    "Admin /api/cosmetics/account petTier=4 filters strictly to Tier 4 pets");
            }
            using (var admMtxSearchDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort}/api/cosmetics/account?name=SmokeHero&limit=40&q=Upgrade+Scroll")))
            {
                Check(admMtxSearchDoc.RootElement.GetProperty("items").GetArrayLength() >= 1, "Admin MTX search still finds Upgrade Scroll");
            }
            using (var guestCollDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/cosmetics/tracker?view=collection&account=SmokeHero")))
            {
                var sourceConfig = qolState.Current.Cosmetics;
                var collection = guestCollDoc.RootElement;
                var version = collection.GetProperty("catalog").GetString();
                string progressUrl = guestUrl + "/api/portal/cosmetics/tracker?view=collection&catalog=" + version + "&account=";
                var progress = await http.GetByteArrayAsync(progressUrl + "SmokeHero");
                Measure("collection", JsonBytes(collection));
                Measure("progress", progress);
                File.WriteAllText(Path.Combine(cosSavesDir, "ZZSecond.json"), """{"cosmetics":[],"hideouts":[3]}""");
                using var other = JsonDocument.Parse(await http.GetByteArrayAsync(progressUrl + "ZZSecond"));
                using var owner = JsonDocument.Parse(progress);
                Check(owner.RootElement.GetProperty("items").ValueKind == JsonValueKind.Null &&
                    owner.RootElement.GetProperty("saved").EnumerateArray().Any(x => x.GetString() == "c2800008412")
                    && other.RootElement.GetProperty("account").GetString() == "ZZSecond"
                    && other.RootElement.GetProperty("saved").EnumerateArray().Select(x => x.GetString()).SequenceEqual(["h3"]),
                    "Private progress isolation");
                qolState.SetCosmeticsConfig(qolState.Current.Cosmetics with { Pets = qolState.Current.Cosmetics.Pets with { Enabled = false } });
                using var changed = JsonDocument.Parse(await http.GetByteArrayAsync(progressUrl + "SmokeHero"));
                Check(changed.RootElement.GetProperty("catalog").GetString() != version
                    && changed.RootElement.GetProperty("items").GetArrayLength() > 50, "Collection invalidation");
                qolState.SetCosmeticsConfig(sourceConfig);
                var items = guestCollDoc.RootElement.GetProperty("items").EnumerateArray().ToArray();
                var petTiers = guestCollDoc.RootElement.GetProperty("petTiers").EnumerateArray().ToArray();
                int firstUtilityIdx = Array.FindIndex(items, x => CosmeticsDropsEngine.IsUtilityCatalogItem(x.GetProperty("name").GetString(), x.GetProperty("kind").GetString()));
                int lastMainIdx = Array.FindLastIndex(items, x => !CosmeticsDropsEngine.IsUtilityCatalogItem(x.GetProperty("name").GetString(), x.GetProperty("kind").GetString()));
                Check(firstUtilityIdx > 50 && firstUtilityIdx > lastMainIdx, "Guest collection puts all utility items strictly after main cosmetics and hideouts");
                Check(petTiers.Length == 4 && items.Any(x => x.GetProperty("isPet").GetBoolean() && x.GetProperty("petTier").GetInt32() == 4 && x.GetProperty("value").GetInt32() >= 450),
                    "Guest collection exposes petTiers 1..4 and petTier on pet items");
            }
            using (var guestPage1Doc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/cosmetics/tracker?account=SmokeHero&page=1")))
            {
                var items = guestPage1Doc.RootElement.GetProperty("items").EnumerateArray().ToArray();
                Check(items.Length == 60 && items.All(x => !CosmeticsDropsEngine.IsUtilityCatalogItem(x.GetProperty("name").GetString(), x.GetProperty("kind").GetString())),
                    "Guest paged MTX tracker page 1 excludes utility scrolls");
            }

            // 6. Live HTTP tests: Revisions record, path traversal 400, missing 404, restore + safety snapshot
            using (var revInit = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort}/api/revisions")))
            {
                Check(revInit.RootElement.GetProperty("revisions").GetArrayLength() == 0, "Initially 0 revisions");
            }
            var saveAccRes = await http.PostAsync($"http://127.0.0.2:{qPort}/api/access/save",
                new System.Net.Http.StringContent("{\"respecCommandAccess\":\"all\"}", System.Text.Encoding.UTF8, "application/json"));
            Check((int)saveAccRes.StatusCode == 200 && qolAccess.Current.RespecCommandAccess == "all", "Save RespecCommandAccess = all via HTTP");

            using var revAfterSave = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort}/api/revisions"));
            var revArr = revAfterSave.RootElement.GetProperty("revisions").EnumerateArray().ToArray();
            Check(revArr.Length == 2 && revArr[0].GetProperty("section").GetString() == "access" && revArr[1].GetProperty("reason").GetString() == "initial",
                "Web save records baseline and new revision");

            var badTravRes = await http.PostAsync($"http://127.0.0.2:{qPort}/api/revisions/restore",
                new System.Net.Http.StringContent("{\"id\":\"../evil\"}", System.Text.Encoding.UTF8, "application/json"));
            Check((int)badTravRes.StatusCode == 400, "HTTP restore rejects path traversal with 400");

            var notFoundRes = await http.PostAsync($"http://127.0.0.2:{qPort}/api/revisions/restore",
                new System.Net.Http.StringContent("{\"id\":\"rev_not_here_123\"}", System.Text.Encoding.UTF8, "application/json"));
            Check((int)notFoundRes.StatusCode == 404, "HTTP restore rejects missing id with 404");

            string baselineId = revArr[1].GetProperty("id").GetString()!;
            var restoreRes = await http.PostAsync($"http://127.0.0.2:{qPort}/api/revisions/restore",
                new System.Net.Http.StringContent(JsonSerializer.Serialize(new { id = baselineId }), System.Text.Encoding.UTF8, "application/json"));
            Check((int)restoreRes.StatusCode == 200 && qolAccess.Current.RespecCommandAccess == "off", "HTTP restore reverts access config to baseline off");

            using var revAfterRestore = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort}/api/revisions"));
            var revRestArr = revAfterRestore.RootElement.GetProperty("revisions").EnumerateArray().ToArray();
            Check(revRestArr.Length == 3 && revRestArr[0].GetProperty("isSafety").GetBoolean() && revRestArr[0].GetProperty("reason").GetString() == "safety_before_restore",
                "HTTP restore creates safety revision at index 0");

            async Task<JsonElement> SendConfig(string route, string body, int expected = 200)
            {
                using var response = await http.PostAsync($"http://127.0.0.2:{qPort}/api/{route}",
                    new System.Net.Http.StringContent(body, System.Text.Encoding.UTF8, "application/json"));
                string text = await response.Content.ReadAsStringAsync();
                Check((int)response.StatusCode == expected, $"{route} returned {response.StatusCode}");
                var result = JsonSerializer.Deserialize<JsonElement>(text);
                Check(result.GetProperty("ok").GetBoolean() == (expected == 200), route + " ok flag");
                return result;
            }
            foreach (var scope in new[] { "gamba", "crafting", "campaign", "cadiro" })
            {
                var saved = await SendConfig("presets/save", JsonSerializer.Serialize(new { scope, name = scope }));
                string? id = saved.GetProperty("preset").GetProperty("id").GetString();
                string export = await http.GetStringAsync($"http://127.0.0.2:{qPort}/api/presets/export?id={id}");
                await SendConfig("presets/import", export);
                Check(qolServer.Revisions.ListSummaries().Count == 3, "Library import leaves history alone");
            }
            foreach (string section in new[] { "fullstack", "anticlutter", "smartid" })
                foreach (string action in new[] { "save", "reset" })
                {
                    await SendConfig($"loot/{section}/{action}", "{}");
                    Check(qolServer.Revisions.ListSummaries()[0].Reason == section + "_" + action, "Dedicated loot revision");
                }
            using (File.Open(AccessControl.AccessFilePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read))
                await SendConfig("access/password", """{"newPassword":"denied"}""", 500);
            qolModStore.RecordAudit("test", "fixture", "");
            using (File.Open(qolModFile, FileMode.Open, FileAccess.Read, FileShare.Read))
                await SendConfig("moderation/shadow-ban", """{"account":"Denied"}""", 500);
            Check(!qolModStore.HasActiveShadowBans && !qolAccess.Current.HasPassword, "HTTP replacement failures preserve effective rules");
            int cachedAccounts = qolCosmetics.CachedAccounts;
            foreach (var suffix in new[] { "", "&view=collection" })
                await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/cosmetics/tracker?account=NoSuchAccount{suffix}");
            Check(qolCosmetics.CachedAccounts == cachedAccounts, "Guest tracker cannot create cosmetic profiles");
            // 6b. Live HTTP tests: AutoLevelGems + Act4 softlock fixes round-trip on 7075, read-only reflection & 403 on 7076.
            using (var qolPostResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/qol/config",
                new System.Net.Http.StringContent("""{"autoLevelGems":true,"fixAct4GrandArena":true,"fixAct4AscentPortal":true}""", System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)qolPostResp.StatusCode == 200, "Admin POST /api/qol/config must return 200");
                using var qolPostDoc = JsonDocument.Parse(await qolPostResp.Content.ReadAsStringAsync());
                var qolCfg = qolPostDoc.RootElement.GetProperty("config");
                Check(qolPostDoc.RootElement.GetProperty("ok").GetBoolean()
                    && qolCfg.GetProperty("autoLevelGems").GetBoolean()
                    && qolCfg.GetProperty("fixAct4GrandArena").GetBoolean()
                    && qolCfg.GetProperty("fixAct4AscentPortal").GetBoolean(),
                    "Admin POST /api/qol/config must enable autoLevelGems & Act 4 softlock fixes and return ok:true");
            }
            using (var guestDiffDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/difficulty")))
            {
                var guestConv = guestDiffDoc.RootElement.GetProperty("convenience");
                Check(guestConv.GetProperty("autoLevelGems").GetBoolean()
                    && guestConv.GetProperty("fixAct4GrandArena").GetBoolean()
                    && guestConv.GetProperty("fixAct4AscentPortal").GetBoolean(),
                    "Guest /api/portal/difficulty reflects autoLevelGems & Act 4 softlock fixes read-only");
            }
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/qol/config",
                new System.Net.Http.StringContent("{\"autoLevelGems\":false,\"fixAct4GrandArena\":false,\"fixAct4AscentPortal\":false}", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                "Guest POST /api/qol/config must return 403");
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/qol/save",
                new System.Net.Http.StringContent("{\"autoLevelGems\":false,\"fixAct4GrandArena\":false,\"fixAct4AscentPortal\":false}", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                "Guest POST /api/qol/save must return 403");
            using (var qolResetResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/qol/reset",
                new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)qolResetResp.StatusCode == 200, "Admin POST /api/qol/reset must return 200");
                using var qolResetDoc = JsonDocument.Parse(await qolResetResp.Content.ReadAsStringAsync());
                var qolCfg = qolResetDoc.RootElement.GetProperty("config");
                Check(qolResetDoc.RootElement.GetProperty("ok").GetBoolean()
                    && !qolCfg.GetProperty("autoLevelGems").GetBoolean()
                    && !qolCfg.GetProperty("fixAct4GrandArena").GetBoolean()
                    && !qolCfg.GetProperty("fixAct4AscentPortal").GetBoolean(),
                    "Admin POST /api/qol/reset must restore autoLevelGems & Act 4 softlock fixes to false and return ok:true");
            }

            // 6b2. Live HTTP tests: Difficulty Overhaul endpoints on 7075 & read-only / 403 on 7076.
            using (var diffStateResp = await http.GetAsync($"http://127.0.0.2:{qPort}/api/difficulty/state"))
            {
                Check((int)diffStateResp.StatusCode == 200, "Admin GET /api/difficulty/state must return 200");
                using var diffDoc = JsonDocument.Parse(await diffStateResp.Content.ReadAsStringAsync());
                var r = diffDoc.RootElement;
                Check(r.GetProperty("ok").GetBoolean()
                    && r.GetProperty("areaLevelPresets").GetArrayLength() >= 6
                    && r.GetProperty("bossCategories").GetArrayLength() == 5
                    && r.GetProperty("bossCatalogTotal").GetInt32() >= 100
                    && r.GetProperty("leagueMechanicsMeta").GetArrayLength() == DifficultyLeagueDetector.Mechanics.Length,
                    "Admin GET /api/difficulty/state exposes unified presets, boss catalog, and 26 confirmed league mechanics");
            }
            using (var bossSearchResp = await http.GetAsync($"http://127.0.0.2:{qPort}/api/difficulty/bosses/search?q=sirus&category=pinnacle"))
            {
                Check((int)bossSearchResp.StatusCode == 200, "Admin GET /api/difficulty/bosses/search must return 200");
                using var bsDoc = JsonDocument.Parse(await bossSearchResp.Content.ReadAsStringAsync());
                var keys = bsDoc.RootElement.GetProperty("bosses").EnumerateArray().Select(e => e.GetProperty("key").GetString()).ToList();
                Check(bsDoc.RootElement.GetProperty("ok").GetBoolean() && keys.Contains("pinnacle:sirus") && keys.Contains("pinnacle:sirus_uber"),
                    "Boss search returns both Normal and Uber Sirus");
            }
            string diffSaveJson = """{"monsters":{"enabled":true,"globalHpMultiplier":1.5,"globalDamageMultiplier":1.2,"physAsExtraFirePct":25,"mapExtraProjectiles":1,"playerPenalties":{"allEleResPenaltyPct":15,"chaosResPenaltyPct":15,"damageTakenPlusPct":10,"recoveryRateMinusPct":20},"showInMapOverlay":true,"areaLevelRules":[{"id":"t17","label":"T17+","minLevel":84,"maxLevel":100,"hpPct":140,"damagePct":120,"speedPct":10}],"bossOverrides":{"pinnacle:maven":{"mode":"multiply","hpPct":175,"damagePct":125}},"leagueMechanics":{"breach":{"hpPct":135,"damagePct":115,"speedPct":10}}}}""";
            using (var diffSaveResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/difficulty/save?scope=difficulty",
                new System.Net.Http.StringContent(diffSaveJson, System.Text.Encoding.UTF8, "application/json")))
            {
                string diffSaveBody = await diffSaveResp.Content.ReadAsStringAsync();
                Check((int)diffSaveResp.StatusCode == 200, $"Admin POST /api/difficulty/save?scope=difficulty must return 200 (got {(int)diffSaveResp.StatusCode}: {diffSaveBody})");
                using var saveDoc = JsonDocument.Parse(diffSaveBody);
                var savedMonsters = saveDoc.RootElement.GetProperty("state").GetProperty("config").GetProperty("monsters");
                Check(saveDoc.RootElement.GetProperty("ok").GetBoolean()
                    && savedMonsters.GetProperty("enabled").GetBoolean()
                    && savedMonsters.GetProperty("areaLevelRules").GetArrayLength() == 1
                    && savedMonsters.GetProperty("bossOverrides").TryGetProperty("pinnacle:maven", out _)
                    && savedMonsters.GetProperty("leagueMechanics").TryGetProperty("breach", out _),
                    "Admin POST /api/difficulty/save persists unified rules");
            }
            using (var guestDiffOverhaul = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/difficulty")))
            {
                var gm = guestDiffOverhaul.RootElement.GetProperty("monsters");
                Check(gm.GetProperty("enabled").GetBoolean()
                    && gm.GetProperty("physAsExtraFirePct").GetInt32() == 25
                    && gm.GetProperty("areaLevelRules").GetArrayLength() == 1
                    && gm.GetProperty("bossOverrides").GetArrayLength() == 1
                    && gm.GetProperty("leagueMechanics").GetArrayLength() == 1,
                    "Guest /api/portal/difficulty exposes unified difficulty rules read-only");
            }
            Check((int)(await http.GetAsync($"http://127.0.0.2:{qPort + 1}/api/difficulty/bosses/search?q=sirus")).StatusCode == 403,
                "Guest GET /api/difficulty/bosses/search must return 403");
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/difficulty/save?scope=difficulty",
                new System.Net.Http.StringContent(diffSaveJson, System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                "Guest POST /api/difficulty/save must return 403");
            using (var diffResetResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/difficulty/reset?scope=difficulty",
                new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)diffResetResp.StatusCode == 200, "Admin POST /api/difficulty/reset?scope=difficulty must return 200");
                using var resetDoc = JsonDocument.Parse(await diffResetResp.Content.ReadAsStringAsync());
                Check(resetDoc.RootElement.GetProperty("ok").GetBoolean()
                    && !resetDoc.RootElement.GetProperty("state").GetProperty("config").GetProperty("monsters").GetProperty("enabled").GetBoolean(),
                    "Admin POST /api/difficulty/reset restores vanilla defaults");
            }

            // 6c. Live HTTP tests: ChatHub round-trip on 7075, read-only summary reflection & 403 on 7076.
            using (var chatGetResp = await http.GetAsync($"http://127.0.0.2:{qPort}/api/chat/config"))
            {
                Check((int)chatGetResp.StatusCode == 200, "Admin GET /api/chat/config must return 200");
                using var chatGetDoc = JsonDocument.Parse(await chatGetResp.Content.ReadAsStringAsync());
                Check(chatGetDoc.RootElement.GetProperty("ok").GetBoolean()
                    && !chatGetDoc.RootElement.GetProperty("config").GetProperty("enabled").GetBoolean()
                    && !chatGetDoc.RootElement.GetProperty("status").GetProperty("running").GetBoolean(),
                    "Admin GET /api/chat/config neutral state");
            }
            using (var chatPostResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/chat/config",
                new System.Net.Http.StringContent("""{"enabled":true,"mergeLanguages":true,"autoJoinGlobal":true,"defaultGlobalChannel":3,"autoJoinTrade":true,"defaultTradeChannel":2,"autoJoinOnSay":true,"allowWhisperAcrossLanguages":true,"broadcastJoinNotice":true}""",
                    System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)chatPostResp.StatusCode == 200, "Admin POST /api/chat/config must return 200");
                using var chatPostDoc = JsonDocument.Parse(await chatPostResp.Content.ReadAsStringAsync());
                Check(chatPostDoc.RootElement.GetProperty("ok").GetBoolean()
                    && chatPostDoc.RootElement.GetProperty("config").GetProperty("enabled").GetBoolean()
                    && chatPostDoc.RootElement.GetProperty("status").GetProperty("running").GetBoolean()
                    && chatPostDoc.RootElement.GetProperty("status").GetProperty("port").GetInt32() > 0,
                    "Admin POST /api/chat/config starts hub and returns ok:true");
            }
            using (var guestSumDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/summary?fixture=actual")))
            {
                var chEl = guestSumDoc.RootElement.GetProperty("chatHub");
                Check(chEl.ValueKind == JsonValueKind.Object
                    && chEl.GetProperty("enabled").GetBoolean()
                    && chEl.GetProperty("defaultGlobalChannel").GetInt32() == 3
                    && !chEl.TryGetProperty("port", out _),
                    "Guest /api/portal/summary reflects chatHub without exposing internal port");
            }
            using (var bcOkResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/chat/broadcast",
                new System.Net.Http.StringContent("""{"message":"Server check announcement"}""", System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)bcOkResp.StatusCode == 200, "Admin POST /api/chat/broadcast valid text must return 200");
                using var bcOkDoc = JsonDocument.Parse(await bcOkResp.Content.ReadAsStringAsync());
                Check(bcOkDoc.RootElement.GetProperty("ok").GetBoolean()
                    && bcOkDoc.RootElement.TryGetProperty("recipients", out _),
                    "Admin POST /api/chat/broadcast returns ok:true and recipients");
            }
            using (var bcBadResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/chat/broadcast",
                new System.Net.Http.StringContent("""{"message":"   "}""", System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)bcBadResp.StatusCode == 400, "Admin POST /api/chat/broadcast blank text must return 400");
            }
            Check((int)(await http.GetAsync($"http://127.0.0.2:{qPort + 1}/api/chat/config")).StatusCode == 403,
                "Guest GET /api/chat/config must return 403");
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/chat/config",
                new System.Net.Http.StringContent("""{"enabled":false}""", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                "Guest POST /api/chat/config must return 403");
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/chat/broadcast",
                new System.Net.Http.StringContent("""{"message":"hi"}""", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                "Guest POST /api/chat/broadcast must return 403");
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/chat/reset",
                new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                "Guest POST /api/chat/reset must return 403");
            using (var chatResetResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/chat/reset",
                new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)chatResetResp.StatusCode == 200, "Admin POST /api/chat/reset must return 200");
                using var chatResetDoc = JsonDocument.Parse(await chatResetResp.Content.ReadAsStringAsync());
                Check(chatResetDoc.RootElement.GetProperty("ok").GetBoolean()
                    && !chatResetDoc.RootElement.GetProperty("config").GetProperty("enabled").GetBoolean()
                    && !chatResetDoc.RootElement.GetProperty("status").GetProperty("running").GetBoolean(),
                    "Admin POST /api/chat/reset disables hub and returns ok:true");
            }
            using (var guestSumOffDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/summary?fixture=actual")))
            {
                Check(guestSumOffDoc.RootElement.GetProperty("chatHub").ValueKind == JsonValueKind.Null,
                    "Guest /api/portal/summary omits chatHub after reset");
            }

            // 6d. Live HTTP tests: DropFeed config/entries/clear/reset on 7075, 403 on 7076, portal polling & shadow-ban filter.
            using (var dfGetResp = await http.GetAsync($"http://127.0.0.2:{qPort}/api/drop-feed/config"))
            {
                Check((int)dfGetResp.StatusCode == 200, "Admin GET /api/drop-feed/config must return 200");
                using var dfGetDoc = JsonDocument.Parse(await dfGetResp.Content.ReadAsStringAsync());
                Check(dfGetDoc.RootElement.GetProperty("ok").GetBoolean()
                    && !dfGetDoc.RootElement.GetProperty("config").GetProperty("enabled").GetBoolean()
                    && dfGetDoc.RootElement.GetProperty("catalog").GetProperty("currencies").GetArrayLength() > 0,
                    "Admin GET /api/drop-feed/config returns ok:true, neutral disabled state, and catalog");
            }
            using (var dfPostResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/drop-feed/config",
                new System.Net.Http.StringContent("""{"enabled":true,"announceInChat":false,"showOnPortal":true,"maxHistoryEntries":120,"includeUniques":true,"maxUniqueTier":1,"includeBossUniques":true,"includeSixLinks":true,"includeAwakenedAndFoil":true,"includeCurrencyAllowlist":["Divine Orb"],"includeCardAllowlist":["The Apothecary"],"includeScarabAllowlist":[],"revealUnidentifiedUniqueName":true}""",
                    System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)dfPostResp.StatusCode == 200, "Admin POST /api/drop-feed/config must return 200");
                using var dfPostDoc = JsonDocument.Parse(await dfPostResp.Content.ReadAsStringAsync());
                Check(dfPostDoc.RootElement.GetProperty("ok").GetBoolean()
                    && dfPostDoc.RootElement.GetProperty("config").GetProperty("enabled").GetBoolean()
                    && dfPostDoc.RootElement.GetProperty("config").GetProperty("maxHistoryEntries").GetInt32() == 120,
                    "Admin POST /api/drop-feed/config enables DropFeed and returns ok:true");
            }
            using (var guestDfSumDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/summary?fixture=actual")))
            {
                var dfSum = guestDfSumDoc.RootElement.GetProperty("dropFeed");
                Check(dfSum.ValueKind == JsonValueKind.Object
                    && dfSum.GetProperty("enabled").GetBoolean()
                    && dfSum.GetProperty("showOnPortal").GetBoolean(),
                    "Guest /api/portal/summary includes dropFeed summary when enabled");
            }
            // Feed 1 visible drop + 1 shadow-banned drop and check admin vs portal projections & sinceVersion polling.
            {
                var dfLayout = new AreaLayout(1, "MapWorldsStrand", 50, 50, 1, 1, (_, _) => true, []);
                var dfVisPlayer = new Player(dfLayout, 1, 1) { Instance = new() };
                dfVisPlayer.Character.Account = "PublicAcc";
                dfVisPlayer.Character.Name = "PublicHero";
                dfVisPlayer.Character.League = "Standard";
                var dfSbPlayer = new Player(dfLayout, 2, 2) { Instance = dfVisPlayer.Instance };
                dfSbPlayer.Character.Account = "ShadowAcc";
                dfSbPlayer.Character.Name = "ShadowHero";
                dfSbPlayer.Character.League = "Standard";
                qolDropFeed.IsAccountShadowBanned = acc => string.Equals(acc, "ShadowAcc", StringComparison.OrdinalIgnoreCase);
                var divBase = Program.Items.All.First(b => b.Supported && string.Equals(b.Name, "Divine Orb", StringComparison.OrdinalIgnoreCase));
                qolDropFeed.OnGroundItemClaiming(dfVisPlayer, new WorldItemObject(1, 1, ItemCatalog.Create(divBase)));
                qolDropFeed.OnGroundItemClaiming(dfSbPlayer, new WorldItemObject(2, 2, ItemCatalog.Create(divBase)));
            }
            using (var admEntriesDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort}/api/drop-feed/entries")))
            {
                var arr = admEntriesDoc.RootElement.GetProperty("entries").EnumerateArray().ToArray();
                Check(admEntriesDoc.RootElement.GetProperty("ok").GetBoolean()
                    && admEntriesDoc.RootElement.GetProperty("changed").GetBoolean()
                    && arr.Length == 2
                    && arr.Count(e => e.GetProperty("shadowBanned").GetBoolean()) == 1,
                    "Admin GET /api/drop-feed/entries returns ok:true with both entries and shadowBanned flag");
            }
            long portalDfVersion;
            using (var guestDfDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/drop-feed")))
            {
                var rootEl = guestDfDoc.RootElement;
                portalDfVersion = rootEl.GetProperty("version").GetInt64();
                var arr = rootEl.GetProperty("entries").EnumerateArray().ToArray();
                Check(rootEl.GetProperty("ok").GetBoolean()
                    && rootEl.GetProperty("enabled").GetBoolean()
                    && rootEl.GetProperty("showOnPortal").GetBoolean()
                    && rootEl.GetProperty("changed").GetBoolean()
                    && arr.Length == 1
                    && arr[0].GetProperty("character").GetString() == "PublicHero"
                    && !arr[0].TryGetProperty("account", out _)
                    && !arr[0].TryGetProperty("shadowBanned", out _),
                    "Guest GET /api/portal/drop-feed excludes shadow-banned entries and omits private fields");
            }
            using (var guestDfUnchangedDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/drop-feed?sinceVersion={portalDfVersion}")))
            {
                var rootEl = guestDfUnchangedDoc.RootElement;
                Check(rootEl.GetProperty("ok").GetBoolean()
                    && !rootEl.GetProperty("changed").GetBoolean()
                    && rootEl.GetProperty("entries").GetArrayLength() == 0,
                    "Guest GET /api/portal/drop-feed?sinceVersion=current returns changed:false and empty entries");
            }
            Check((int)(await http.GetAsync($"http://127.0.0.2:{qPort + 1}/api/drop-feed/config")).StatusCode == 403,
                "Guest GET /api/drop-feed/config must return 403");
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/drop-feed/config",
                new System.Net.Http.StringContent("""{"enabled":false}""", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                "Guest POST /api/drop-feed/config must return 403");
            Check((int)(await http.GetAsync($"http://127.0.0.2:{qPort + 1}/api/drop-feed/entries")).StatusCode == 403,
                "Guest GET /api/drop-feed/entries must return 403");
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/drop-feed/clear",
                new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                "Guest POST /api/drop-feed/clear must return 403");
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/drop-feed/reset",
                new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                "Guest POST /api/drop-feed/reset must return 403");
            using (var dfClearResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/drop-feed/clear",
                new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)dfClearResp.StatusCode == 200, "Admin POST /api/drop-feed/clear must return 200");
                using var dfClearDoc = JsonDocument.Parse(await dfClearResp.Content.ReadAsStringAsync());
                Check(dfClearDoc.RootElement.GetProperty("ok").GetBoolean()
                    && dfClearDoc.RootElement.GetProperty("version").GetInt64() > portalDfVersion,
                    "Admin POST /api/drop-feed/clear clears history and increments version");
            }
            using (var dfResetResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/drop-feed/reset",
                new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)dfResetResp.StatusCode == 200, "Admin POST /api/drop-feed/reset must return 200");
                using var dfResetDoc = JsonDocument.Parse(await dfResetResp.Content.ReadAsStringAsync());
                Check(dfResetDoc.RootElement.GetProperty("ok").GetBoolean()
                    && !dfResetDoc.RootElement.GetProperty("config").GetProperty("enabled").GetBoolean(),
                    "Admin POST /api/drop-feed/reset restores neutral disabled state");
            }
            qolDropFeed.IsAccountShadowBanned = null;
            using (var guestDfSumOffDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/summary?fixture=actual")))
            {
                Check(guestDfSumOffDoc.RootElement.GetProperty("dropFeed").ValueKind == JsonValueKind.Null,
                    "Guest /api/portal/summary omits dropFeed after reset");
            }

            // 6e. Live HTTP tests: DeathRecap config/entries/clear/reset on 7075, 403 on 7076, portal polling, masking & shadow-ban.
            using (var drGetResp = await http.GetAsync($"http://127.0.0.2:{qPort}/api/death-recap/config"))
            {
                Check((int)drGetResp.StatusCode == 200, "Admin GET /api/death-recap/config must return 200");
                using var drGetDoc = JsonDocument.Parse(await drGetResp.Content.ReadAsStringAsync());
                Check(drGetDoc.RootElement.GetProperty("ok").GetBoolean()
                    && !drGetDoc.RootElement.GetProperty("config").GetProperty("enabled").GetBoolean(),
                    "Admin GET /api/death-recap/config returns ok:true and neutral disabled state");
            }
            using (var drPostResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/death-recap/config",
                new System.Net.Http.StringContent("""{"enabled":true,"showOnPortal":true,"maskAccountNames":true,"maskCharacterNames":true,"windowSeconds":10.0,"maxHistoryEntries":120}""",
                    System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)drPostResp.StatusCode == 200, "Admin POST /api/death-recap/config must return 200");
                using var drPostDoc = JsonDocument.Parse(await drPostResp.Content.ReadAsStringAsync());
                Check(drPostDoc.RootElement.GetProperty("ok").GetBoolean()
                    && drPostDoc.RootElement.GetProperty("config").GetProperty("enabled").GetBoolean()
                    && drPostDoc.RootElement.GetProperty("config").GetProperty("maxHistoryEntries").GetInt32() == 120,
                    "Admin POST /api/death-recap/config enables DeathRecap and returns ok:true");
            }
            using (var guestDrSumDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/summary?fixture=actual")))
            {
                var drSum = guestDrSumDoc.RootElement.GetProperty("deathRecap");
                Check(drSum.ValueKind == JsonValueKind.Object
                    && drSum.GetProperty("enabled").GetBoolean()
                    && drSum.GetProperty("showOnPortal").GetBoolean(),
                    "Guest /api/portal/summary includes deathRecap summary when enabled");
            }
            {
                var drLayout = new AreaLayout(1, "MapWorldsStrand", 50, 50, 1, 1, (_, _) => true, []);
                var drVisPlayer = new Player(drLayout, 1, 1) { Instance = new() };
                drVisPlayer.Character.Account = "PublicDrAcc";
                drVisPlayer.Character.Name = "PublicSlayer";
                drVisPlayer.Character.League = "Standard";
                var drSbPlayer = new Player(drLayout, 2, 2) { Instance = drVisPlayer.Instance };
                drSbPlayer.Character.Account = "ShadowDrAcc";
                drSbPlayer.Character.Name = "ShadowSlayer";
                drSbPlayer.Character.League = "Standard";
                qolDeathRecap.IsAccountShadowBanned = acc => string.Equals(acc, "ShadowDrAcc", StringComparison.OrdinalIgnoreCase);
                await qolDeathRecap.OnPlayerDeath(new PlayerDiedContext(drVisPlayer, 0, 1, false, 0));
                await qolDeathRecap.OnPlayerDeath(new PlayerDiedContext(drSbPlayer, 0, 1, false, 0));
            }
            using (var admDrEntriesDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort}/api/death-recap/entries")))
            {
                var arr = admDrEntriesDoc.RootElement.GetProperty("entries").EnumerateArray().ToArray();
                Check(admDrEntriesDoc.RootElement.GetProperty("ok").GetBoolean()
                    && admDrEntriesDoc.RootElement.GetProperty("changed").GetBoolean()
                    && arr.Length == 2
                    && arr.Count(e => e.GetProperty("shadowBanned").GetBoolean()) == 1,
                    "Admin GET /api/death-recap/entries returns ok:true with both entries and shadowBanned flag");
            }
            long portalDrVersion;
            using (var guestDrDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/deaths")))
            {
                var rootEl = guestDrDoc.RootElement;
                portalDrVersion = rootEl.GetProperty("version").GetInt64();
                var arr = rootEl.GetProperty("entries").EnumerateArray().ToArray();
                Check(rootEl.GetProperty("ok").GetBoolean()
                    && rootEl.GetProperty("enabled").GetBoolean()
                    && rootEl.GetProperty("showOnPortal").GetBoolean()
                    && rootEl.GetProperty("changed").GetBoolean()
                    && arr.Length == 1
                    && arr[0].GetProperty("character").GetString()!.StartsWith("Exile #", StringComparison.Ordinal)
                    && !arr[0].TryGetProperty("account", out _)
                    && !arr[0].TryGetProperty("shadowBanned", out _),
                    "Guest GET /api/portal/deaths hides shadow-banned entries, masks account/character, and omits private fields");
            }
            using (var guestDrUnchangedDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/deaths?sinceVersion={portalDrVersion}")))
            {
                var rootEl = guestDrUnchangedDoc.RootElement;
                Check(rootEl.GetProperty("ok").GetBoolean()
                    && !rootEl.GetProperty("changed").GetBoolean()
                    && rootEl.GetProperty("entries").GetArrayLength() == 0,
                    "Guest GET /api/portal/deaths?sinceVersion=current returns changed:false and empty entries");
            }
            Check((int)(await http.GetAsync($"http://127.0.0.2:{qPort + 1}/api/death-recap/config")).StatusCode == 403,
                "Guest GET /api/death-recap/config must return 403");
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/death-recap/config",
                new System.Net.Http.StringContent("""{"enabled":false}""", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                "Guest POST /api/death-recap/config must return 403");
            Check((int)(await http.GetAsync($"http://127.0.0.2:{qPort + 1}/api/death-recap/entries")).StatusCode == 403,
                "Guest GET /api/death-recap/entries must return 403");
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/death-recap/clear",
                new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                "Guest POST /api/death-recap/clear must return 403");
            Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/death-recap/reset",
                new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                "Guest POST /api/death-recap/reset must return 403");
            using (var drClearResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/death-recap/clear",
                new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)drClearResp.StatusCode == 200, "Admin POST /api/death-recap/clear must return 200");
                using var drClearDoc = JsonDocument.Parse(await drClearResp.Content.ReadAsStringAsync());
                Check(drClearDoc.RootElement.GetProperty("ok").GetBoolean()
                    && drClearDoc.RootElement.GetProperty("version").GetInt64() > portalDrVersion,
                    "Admin POST /api/death-recap/clear clears death log and increments version");
            }
            using (var drResetResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/death-recap/reset",
                new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json")))
            {
                Check((int)drResetResp.StatusCode == 200, "Admin POST /api/death-recap/reset must return 200");
                using var drResetDoc = JsonDocument.Parse(await drResetResp.Content.ReadAsStringAsync());
                Check(drResetDoc.RootElement.GetProperty("ok").GetBoolean()
                    && !drResetDoc.RootElement.GetProperty("config").GetProperty("enabled").GetBoolean(),
                    "Admin POST /api/death-recap/reset restores neutral disabled state");
            }
            qolDeathRecap.IsAccountShadowBanned = null;
            using (var guestDrSumOffDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/summary?fixture=actual")))
            {
                Check(guestDrSumOffDoc.RootElement.GetProperty("deathRecap").ValueKind == JsonValueKind.Null,
                    "Guest /api/portal/summary omits deathRecap after reset");
            }

            // Exercise the real unique preset routes and unified config persistence on the disposable listener.
            const string presetId = UniqueBalancePresets.BuiltinId;
            const string vanillaPresetId = UniqueBalancePresets.VanillaUniquesPresetId;
            string presetBody = JsonSerializer.Serialize(new { id = presetId });
            string vanillaBody = JsonSerializer.Serialize(new { id = vanillaPresetId });
            string expectedManualKey = qolUniquePreset.Data.Uniques!.Keys.First();
            var beforeStats = qolServer.FilterRows();
            qolState.SetUniqueOverride(expectedManualKey, new() { RequiredLevel = 38 });
            Check(ReferenceEquals(beforeStats, qolServer.FilterRows()), "Unique stats are independent of filter weights");
            var cachedNotes = qolServer.OnlineNotes(false);
            Check(ReferenceEquals(cachedNotes, qolServer.OnlineNotes(false)) && !ReferenceEquals(cachedNotes, qolServer.OnlineNotes(true)), "Localized notes hit");
            async Task<JsonElement> ReadPresetJson(HttpResponseMessage response)
            {
                using (response)
                {
                    Check(response.IsSuccessStatusCode, $"Unique preset HTTP {response.RequestMessage?.RequestUri}: {response.StatusCode}");
                    using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                    return doc.RootElement.Clone();
                }
            }
            Task<HttpResponseMessage> PostPreset(string action, int port, string? body = null) => http.PostAsync(
                $"http://127.0.0.2:{port}/api/presets/{action}", new System.Net.Http.StringContent(
                    body ?? presetBody, System.Text.Encoding.UTF8, "application/json"));
            var listed = await ReadPresetJson(await http.GetAsync($"http://127.0.0.2:{qPort}/api/presets?scope=uniques"));
            var listedArr = listed.GetProperty("presets").EnumerateArray().ToArray();
            var weakMeta = listedArr.Single(p => p.GetProperty("id").GetString() == presetId);
            var vanillaMeta = listedArr.Single(p => p.GetProperty("id").GetString() == vanillaPresetId);
            Check(weakMeta.GetProperty("builtIn").GetBoolean() && vanillaMeta.GetProperty("builtIn").GetBoolean()
                && !weakMeta.TryGetProperty("overlay", out _) && !weakMeta.TryGetProperty("active", out _),
                "Unique preset admin list exposes both built-in presets without overlay fields");
            using (var denied = await PostPreset("apply", qPort + 1))
                Check((int)denied.StatusCode == 403, "Guest unique preset apply is forbidden");
            var exported = await ReadPresetJson(await http.GetAsync($"http://127.0.0.2:{qPort}/api/presets/export?id={presetId}"));
            Check(exported.GetProperty("id").GetString() == presetId, "Built-in weak uniques preset exports cleanly (200)");
            using (var badApply = await http.PostAsync($"http://127.0.0.2:{qPort}/api/presets/apply",
                new System.Net.Http.StringContent("{bad", System.Text.Encoding.UTF8, "application/json")))
                Check((int)badApply.StatusCode == 400, "Malformed JSON on /api/presets/apply returns 400");

            var apply = await ReadPresetJson(await PostPreset("apply", qPort));
            int totalBuffed = qolUniquePreset.Data.Uniques!.Count;
            Check(apply.GetProperty("ok").GetBoolean() && !apply.TryGetProperty("overlayActive", out _)
                && qolState.Current.UniquesByKey.Count == totalBuffed
                && qolState.Current.UniquesByKey[expectedManualKey].RequiredLevel == 38,
                "Unique preset HTTP apply writes directly to config and preserves existing manual edit");

            // Check /api/unique detail payload exposes real buffed values directly + editing 1 stat preserves other buffs.
            string presetItemKey = qolUniquePreset.Data.Uniques!.Keys.Skip(1).First(k => qolUniquePreset.Data.Uniques[k].ExplicitRanges.Count >= 2);
            var detailActive = await ReadPresetJson(await http.GetAsync($"http://127.0.0.2:{qPort}/api/unique?key={Uri.EscapeDataString(presetItemKey)}"));
            var detailMeta = detailActive.GetProperty("unique");
            Check(detailMeta.GetProperty("modified").GetBoolean()
                && !detailMeta.TryGetProperty("manualModified", out _)
                && !detailMeta.TryGetProperty("presetApplied", out _)
                && !detailActive.GetProperty("explicits").EnumerateArray().Any(l => l.TryGetProperty("presetDescription", out _)),
                "Active preset unique detail exposes real values without overlay fields");

            int stockReqLvl = detailMeta.GetProperty("defaultRequiredLevel").GetInt32();
            Check(detailActive.GetProperty("origRequiredLevel").GetInt32() == stockReqLvl
                && detailMeta.GetProperty("origRequiredLevel").GetInt32() == stockReqLvl,
                "GET /api/unique exposes origRequiredLevel matching stock catalog");

            var activeStats = detailActive.GetProperty("explicits").EnumerateArray()
                .SelectMany(l => l.GetProperty("stats").EnumerateArray()).ToArray();
            var changedStat = activeStats.First(s => s.GetProperty("min").GetInt32() != s.GetProperty("origMin").GetInt32()
                || s.GetProperty("max").GetInt32() != s.GetProperty("origMax").GetInt32());
            var untouchedStat = activeStats.FirstOrDefault(s => s.GetProperty("min").GetInt32() == s.GetProperty("origMin").GetInt32()
                && s.GetProperty("max").GetInt32() == s.GetProperty("origMax").GetInt32());
            Check(changedStat.GetProperty("direction").GetString() == "buff"
                && detailActive.GetProperty("explicits").EnumerateArray().All(l => !string.IsNullOrEmpty(l.GetProperty("origDescription").GetString()))
                && (untouchedStat.ValueKind == JsonValueKind.Undefined || untouchedStat.GetProperty("direction").GetString() == "unchanged"),
                "GET /api/unique exposes origMin/origMax, origDescription, and accurate stat direction");

            string? drawbackKey = qolUniquePreset.Data.Uniques!.Keys.FirstOrDefault(k =>
            {
                var d = unique.ByKey(k);
                return d is not null && qolUniquePreset.Data.Uniques[k].ExplicitRanges.Any(r =>
                    d.StockExplicits.FirstOrDefault(l => l.Index == r.ModIndex)?.Stats
                        .FirstOrDefault(s => s.StatIndex == r.Stat) is { } st
                    && UniqueBalancePresets.IsLowerIsBetter(st.StatId));
            });
            Check(drawbackKey is not null, "Weak unique preset includes at least one LowerIsBetter drawback stat");
            if (drawbackKey is not null)
            {
                var drawbackDetail = await ReadPresetJson(await http.GetAsync($"http://127.0.0.2:{qPort}/api/unique?key={Uri.EscapeDataString(drawbackKey)}"));
                var drawbackStat = drawbackDetail.GetProperty("explicits").EnumerateArray()
                    .SelectMany(l => l.GetProperty("stats").EnumerateArray())
                    .First(s => s.GetProperty("lowerIsBetter").GetBoolean()
                        && (s.GetProperty("min").GetInt32() != s.GetProperty("origMin").GetInt32()
                            || s.GetProperty("max").GetInt32() != s.GetProperty("origMax").GetInt32()));
                Check(drawbackStat.GetProperty("direction").GetString() == "buff",
                    "Reduced LowerIsBetter drawback stat reports direction=buff in /api/unique");
            }

            // Composite override: lowered req level, softened/edited stat, disabled mod, added explicit & implicit.
            var compositeDesc = unique.ByKey(presetItemKey)!;
            var firstModLine = compositeDesc.StockExplicits[0];
            var firstModStat = firstModLine.Stats[0];
            int secondExpIdx = compositeDesc.StockExplicits[1].Index;
            string sampleAddModId = unique.SearchMods("maximum life", "normal", 1).First().ModId;
            var compositeOv = new
            {
                requiredLevel = Math.Max(1, compositeDesc.DefaultRequiredLevel - 5),
                disabledExplicits = new[] { secondExpIdx },
                explicitRanges = new[] { new { modIndex = firstModLine.Index, stat = firstModStat.StatIndex, min = firstModStat.DefaultMin + 5, max = firstModStat.DefaultMax + 10 } },
                addedImplicits = new[] { new { modId = sampleAddModId, ranges = Array.Empty<object>() } },
                addedExplicits = new[] { new { modId = sampleAddModId, ranges = Array.Empty<object>() } }
            };
            var compositeSaved = await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/unique/save",
                new System.Net.Http.StringContent(JsonSerializer.Serialize(new { key = presetItemKey, @override = compositeOv }),
                    System.Text.Encoding.UTF8, "application/json")));
            var compDetail = compositeSaved.GetProperty("detail");
            var compExp0 = compDetail.GetProperty("explicits").EnumerateArray().First(l => l.GetProperty("index").GetInt32() == firstModLine.Index);
            var compExp1 = compDetail.GetProperty("explicits").EnumerateArray().First(l => l.GetProperty("index").GetInt32() == secondExpIdx);
            Check(compDetail.GetProperty("origRequiredLevel").GetInt32() == compositeDesc.DefaultRequiredLevel
                && compDetail.GetProperty("requiredLevel").GetInt32() == Math.Max(1, compositeDesc.DefaultRequiredLevel - 5)
                && compExp0.GetProperty("origDescription").GetString() == firstModLine.Description
                && compExp0.GetProperty("stats")[0].GetProperty("origMin").GetInt32() == firstModStat.DefaultMin
                && compExp0.GetProperty("stats")[0].GetProperty("min").GetInt32() == firstModStat.DefaultMin + 5
                && compExp1.GetProperty("disabled").GetBoolean()
                && compDetail.GetProperty("addedImplicits").GetArrayLength() == 1
                && compDetail.GetProperty("addedExplicits").GetArrayLength() == 1,
                "Composite /api/unique/save preserves stock orig* fields while reporting disabled and added mods");

            // Restore presetItemKey to its preset state before continuing preset tests
            var restorePresetOv = qolUniquePreset.Data.Uniques![presetItemKey];
            await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/unique/save",
                new System.Net.Http.StringContent(JsonSerializer.Serialize(new { key = presetItemKey, @override = restorePresetOv }),
                    System.Text.Encoding.UTF8, "application/json")));

            var targetOv = qolState.Current.UniquesByKey[presetItemKey];
            var firstStat = targetOv.ExplicitRanges[0];
            var editedRanges = targetOv.ExplicitRanges.Select((r, idx) => idx == 0 ? new { modIndex = r.ModIndex, stat = r.Stat, min = r.Min, max = r.Max + 1 } : new { modIndex = r.ModIndex, stat = r.Stat, min = r.Min, max = r.Max }).ToArray();
            var saveSingleStat = await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/unique/save",
                new System.Net.Http.StringContent(JsonSerializer.Serialize(new { key = presetItemKey, @override = new { explicitRanges = editedRanges } }),
                    System.Text.Encoding.UTF8, "application/json")));
            Check(saveSingleStat.GetProperty("modified").GetBoolean()
                && qolState.Current.UniquesByKey[presetItemKey].ExplicitRanges.Count == targetOv.ExplicitRanges.Count
                && qolState.Current.UniquesByKey[presetItemKey].ExplicitRanges[0].Max == firstStat.Max + 1
                && qolState.Current.UniquesByKey[presetItemKey].ExplicitRanges.Skip(1).SequenceEqual(targetOv.ExplicitRanges.Skip(1)),
                "HTTP /api/unique/save editing 1 stat preserves all other preset buffs on that item");

            var resetSingle = await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/unique/reset",
                new System.Net.Http.StringContent(JsonSerializer.Serialize(new { key = presetItemKey }),
                    System.Text.Encoding.UTF8, "application/json")));
            Check(!resetSingle.GetProperty("modified").GetBoolean()
                && qolState.Current.UniquesByKey.Count == totalBuffed - 1,
                "HTTP /api/unique/reset restores that single item to vanilla");

            foreach (string lang in new[] { "ru", "en" })
            {
                var actualNotes = await ReadPresetJson(await http.GetAsync($"http://127.0.0.2:{qPort + 1}/api/portal/patchnotes?lang={lang}"));
                var currentNotes = qolServer.OnlineNotes(lang == "ru");
                Check(!ReferenceEquals(cachedNotes, currentNotes) && ReferenceEquals(currentNotes, qolServer.OnlineNotes(lang == "ru")), "Patch cache invalidation and reuse");
                Measure("patch legacy " + lang, JsonBytes(currentNotes.ExportCopy()));
                Measure("patch online " + lang, JsonBytes(actualNotes));
                var uniqueSection = actualNotes.GetProperty("sections").EnumerateArray().Single(s => s.GetProperty("id").GetString() == "uniques");
                Check(!uniqueSection.GetProperty("entries").EnumerateArray().Any(e => e.GetProperty("label").GetString() is "Пресет активен" or "Active preset")
                    && uniqueSection.GetProperty("entries").GetArrayLength() >= totalBuffed - 1,
                    $"Guest actual API shows localized unique buffs without Active preset banner ({lang})");
            }

            // Revision restore rolls back applied preset and restores pre-preset manual state.
            var revBeforeRestore = await ReadPresetJson(await http.GetAsync($"http://127.0.0.2:{qPort}/api/revisions"));
            string prePresetRevId = revBeforeRestore.GetProperty("revisions").EnumerateArray()
                .First(r => r.GetProperty("reason").GetString() is not ("preset_apply" or "save" or "reset")).GetProperty("id").GetString()!;
            await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/revisions/restore",
                new System.Net.Http.StringContent(JsonSerializer.Serialize(new { id = prePresetRevId }), System.Text.Encoding.UTF8, "application/json")));
            Check(qolState.Current.UniquesByKey.Count <= 1, "HTTP revision restore rolls back applied unique preset");

            // Re-establish manual edit + apply, then test vanilla reset preset.
            qolState.SetUniqueOverride(expectedManualKey, new() { RequiredLevel = 38 });
            await ReadPresetJson(await PostPreset("apply", qPort));
            await ReadPresetJson(await PostPreset("apply", qPort, vanillaBody));
            Check(qolState.Current.UniquesByKey.Count == 0,
                "Vanilla unique preset HTTP apply clears all unique overrides");
            var notesAfterClear = await ReadPresetJson(await http.GetAsync($"http://127.0.0.2:{qPort + 1}/api/portal/patchnotes?lang=en&fixture=actual"));
            Check(!notesAfterClear.GetRawText().Contains("Active preset"), "Guest actual API has no unique preset after vanilla reset");

            async Task<JsonElement> ProfilePost(string path, string id) =>
                await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/{path}",
                    new System.Net.Http.StringContent(JsonSerializer.Serialize(new { id }), System.Text.Encoding.UTF8, "application/json")));
            async Task<string?> FilterVersion() => (await ReadPresetJson(await http.GetAsync(
                $"http://127.0.0.2:{qPort}/api/filter/version"))).GetProperty("version").GetString();
            using (var denied = await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/profiles/apply",
                new System.Net.Http.StringContent("""{"id":"turbo"}""")))
                Check((int)denied.StatusCode == 403, "Guest cannot apply league profile");
            using (var denied = await PostPreset("save", qPort, """{"scope":"all","name":"x","overwriteId":"TURBO"}"""))
                Check((int)denied.StatusCode == 400, "Cannot overwrite league profile");
            using (var denied = await PostPreset("delete", qPort, """{"id":"turbo"}"""))
                Check((int)denied.StatusCode == 400, "Cannot delete league profile");

            qolState.SetUniqueOverride(expectedManualKey, new() { RequiredLevel = 38 });
            var original = JsonSerializer.SerializeToElement(qolState.Current);
            var oldVersion = await FilterVersion();
            var oldNotes = qolServer.OnlineNotes(false);
            var appliedProfile = await ProfilePost("profiles/apply", "turbo");
            var safety = appliedProfile.GetProperty("safetyRevision");
            var turboVersion = await FilterVersion();
            Check(safety.GetProperty("isSafety").GetBoolean() && oldVersion != turboVersion
                && !ReferenceEquals(oldNotes, qolServer.OnlineNotes(false)), "Profile safety and cache refresh");
            qolState.ReloadAllFromDisk();
            var catalog = (await ReadPresetJson(await http.GetAsync($"http://127.0.0.2:{qPort}/api/profiles")))
                .GetProperty("profiles").EnumerateArray().ToArray();
            Check(catalog.Length == 5 && catalog.All(p => p.GetProperty("builtIn").GetBoolean())
                && catalog.Single(p => p.GetProperty("matches").GetBoolean()).GetProperty("id").GetString() == "turbo",
                "Persisted league profile matches");
            foreach (string id in new[] { "ssf-plus", "endgame-challenge", "sandbox", "vanilla" })
            {
                await ProfilePost("profiles/apply", id);
                qolState.ReloadAllFromDisk();
                Check(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(BuiltInLeagueProfiles.Find(id)!.Build()),
                    JsonSerializer.SerializeToElement(qolState.Current)), id + " round trip");
            }
            Check(RevisionHistoryService.CountActiveEdits(qolState.Current) == 0 && await FilterVersion() != turboVersion,
                "HTTP vanilla clears balance and invalidates filter");
            await ProfilePost("revisions/restore", safety.GetProperty("id").GetString()!);
            Check(JsonElement.DeepEquals(original, JsonSerializer.SerializeToElement(qolState.Current)), "Exact profile rollback");
            Console.WriteLine("[OK] League profiles on 7075/7076, safety, cache refresh and rollback.");

            if (Environment.GetEnvironmentVariable("BS_CHECK_HTTP") == "1" || Environment.GetEnvironmentVariable("BS_TOOLS_BROWSER") == "1")
            {
                await BossLootHttp(http, qolServer, qolState);
                await PassiveTreesHttp(http, qolServer, qolState);

                // Moderation HTTP isolation (7075 ok:true vs 7076 strict 403 + portal shadow-ban filtering + invisible summary)
                using var modGetAdmin = await http.GetAsync($"http://127.0.0.2:{qPort}/api/moderation/overview");
                var modGetJson = await ReadPresetJson(modGetAdmin);
                Check(modGetAdmin.IsSuccessStatusCode && modGetJson.GetProperty("ok").GetBoolean(),
                    "Admin GET /api/moderation/overview returns 200 with ok:true");

                foreach (string mPath in new[] { "/api/moderation/overview", "/api/moderation/ban", "/api/moderation/kick", "/api/moderation/mute", "/api/moderation/shadow-ban", "/api/moderation/buffs/save", "/api/moderation/character/delete" })
                {
                    using var guestGet = await http.GetAsync($"http://127.0.0.2:{qPort + 1}{mPath}");
                    Check((int)guestGet.StatusCode == 403, $"Guest 7076 GET {mPath} strictly returns 403 (got {(int)guestGet.StatusCode})");
                    using var guestPost = await http.PostAsync($"http://127.0.0.2:{qPort + 1}{mPath}",
                        new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
                    Check((int)guestPost.StatusCode == 403, $"Guest 7076 POST {mPath} strictly returns 403 (got {(int)guestPost.StatusCode})");
                }

                // Apply ban, mute, shadow-ban on SmokeHero and personal buffs via 7075 HTTP
                var banRes = await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/moderation/ban",
                    new System.Net.Http.StringContent("""{"account":"HttpBanAcc","ip":"::ffff:10.0.0.7","reason":"http test","durationMinutes":30}""", System.Text.Encoding.UTF8, "application/json")));
                Check(banRes.GetProperty("ok").GetBoolean() && banRes.GetProperty("ban").GetProperty("ip").GetString() == "10.0.0.7",
                    "Admin POST /api/moderation/ban normalizes IPv4 and returns ok:true");

                var muteRes = await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/moderation/mute",
                    new System.Net.Http.StringContent("""{"account":"HttpMuteAcc","mode":"shadow","reason":"quiet","durationMinutes":30}""", System.Text.Encoding.UTF8, "application/json")));
                Check(muteRes.GetProperty("ok").GetBoolean(), "Admin POST /api/moderation/mute returns ok:true");

                var buffRes = await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/moderation/buffs/save",
                    new System.Net.Http.StringContent("""{"account":"HttpBuffAcc","statMods":[{"statId":180,"value":20}],"xpMult":1.5,"dropQuantityMult":1.2,"dropRarityMult":1.2,"note":"http"}""", System.Text.Encoding.UTF8, "application/json")));
                Check(buffRes.GetProperty("ok").GetBoolean(), "Admin POST /api/moderation/buffs/save returns ok:true");

                var sbRes = await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/moderation/shadow-ban",
                    new System.Net.Http.StringContent("""{"account":"SmokeHero","dropQuantityMult":0.15,"dropRarityMult":0.15,"goldMult":0.15,"xpMult":0.25,"suppressUniqueDrops":true,"hideFromPublicPortal":true,"reason":"http sb"}""", System.Text.Encoding.UTF8, "application/json")));
                Check(sbRes.GetProperty("ok").GetBoolean(), "Admin POST /api/moderation/shadow-ban returns ok:true");

                // Portal summary must not mention moderation at all
                string portalSummaryRaw = await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/summary");
                Check(!portalSummaryRaw.Contains("moderation", StringComparison.OrdinalIgnoreCase)
                    && !portalSummaryRaw.Contains("shadowBan", StringComparison.OrdinalIgnoreCase)
                    && !portalSummaryRaw.Contains("HttpBanAcc", StringComparison.OrdinalIgnoreCase),
                    "Guest /api/portal/summary contains zero moderation mentions");

                // Shadow-banned SmokeHero is hidden on 7076 cosmetics accounts & tracker, but visible on 7075 admin
                var portalCosmAccs = await ReadPresetJson(await http.GetAsync($"http://127.0.0.2:{qPort + 1}/api/portal/cosmetics/accounts"));
                bool smokeInPortalCosm = portalCosmAccs.GetProperty("accounts").EnumerateArray().Any(e => string.Equals(e.GetString(), "SmokeHero", StringComparison.OrdinalIgnoreCase));
                var adminCosmAccs = await ReadPresetJson(await http.GetAsync($"http://127.0.0.2:{qPort}/api/cosmetics/accounts"));
                bool smokeInAdminCosm = adminCosmAccs.GetProperty("accounts").EnumerateArray().Any(e => string.Equals(e.GetString(), "SmokeHero", StringComparison.OrdinalIgnoreCase));
                var portalCosmTracker = await ReadPresetJson(await http.GetAsync($"http://127.0.0.2:{qPort + 1}/api/portal/cosmetics/tracker?view=collection&account=SmokeHero"));
                Check(!smokeInPortalCosm && smokeInAdminCosm && string.IsNullOrEmpty(portalCosmTracker.GetProperty("account").GetString()),
                    "Shadow-banned account hidden in 7076 cosmetics/accounts & tracker while visible on 7075");

                // Shadow-banned SmokeHero is hidden on 7076 challenges when enabled (real WebEditorServer endpoint)
                var prevChalCfg = qolState.Current.Challenges;
                qolState.SetChallengesConfig(prevChalCfg with { Enabled = true });
                var portalChal = await ReadPresetJson(await http.GetAsync($"http://127.0.0.2:{qPort + 1}/api/portal/challenges?fixture=actual&account=SmokeHero"));
                bool smokeInPortalChal = portalChal.GetProperty("accounts").EnumerateArray().Any(e => string.Equals(e.GetString(), "SmokeHero", StringComparison.OrdinalIgnoreCase))
                    || string.Equals(portalChal.GetProperty("selectedAccount").GetString(), "SmokeHero", StringComparison.OrdinalIgnoreCase);
                qolState.SetChallengesConfig(prevChalCfg);
                Check(!smokeInPortalChal, "Shadow-banned account hidden in 7076 /api/portal/challenges");

                // Clean up HTTP moderation test mutations before browser checks
                await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/moderation/unban",
                    new System.Net.Http.StringContent("""{"account":"HttpBanAcc"}""", System.Text.Encoding.UTF8, "application/json")));
                await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/moderation/unmute",
                    new System.Net.Http.StringContent("""{"account":"HttpMuteAcc"}""", System.Text.Encoding.UTF8, "application/json")));
                await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/moderation/buffs/clear",
                    new System.Net.Http.StringContent("""{"account":"HttpBuffAcc"}""", System.Text.Encoding.UTF8, "application/json")));
                await ReadPresetJson(await http.PostAsync($"http://127.0.0.2:{qPort}/api/moderation/shadow-unban",
                    new System.Net.Http.StringContent("""{"account":"SmokeHero"}""", System.Text.Encoding.UTF8, "application/json")));
                if (File.Exists(qolModFile)) File.Delete(qolModFile);
                Console.WriteLine("[OK] Moderation HTTP 7075/7076 isolation and portal shadow-ban hiding verified.");
            }

            // Faustus Currency Exchange HTTP checks (7075 admin + 7076 read-only guest portal)
            {
                string fxPath = BalanceStudioState.CurrencyExchangeFilePath;
                bool hadFxFile = File.Exists(fxPath);
                string? prevFxContent = hadFxFile ? File.ReadAllText(fxPath) : null;
                try
                {
                    using (var admCatDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort}/api/faustus/catalog")))
                    {
                        var r = admCatDoc.RootElement;
                        Check(r.GetProperty("ok").GetBoolean()
                            && r.GetProperty("totalItems").GetInt32() > 500
                            && r.GetProperty("categories").GetArrayLength() >= 10
                            && r.GetProperty("presets").GetArrayLength() >= 3
                            && !r.GetProperty("config").GetProperty("enabled").GetBoolean(),
                            "Admin GET /api/faustus/catalog returns ok:true with real CurrencyExchange.dat catalog");
                    }
                    using (var guestCatDoc = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/faustus/catalog")))
                    {
                        var r = guestCatDoc.RootElement;
                        Check(r.GetProperty("ok").GetBoolean()
                            && r.GetProperty("totalItems").GetInt32() > 500,
                            "Guest GET /api/faustus/catalog returns ok:true on 7076");
                    }
                    using (var badResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/faustus/save",
                        new System.Net.Http.StringContent("{bad", System.Text.Encoding.UTF8, "application/json")))
                    {
                        Check((int)badResp.StatusCode == 400, "Admin POST /api/faustus/save rejects malformed JSON with 400");
                    }
                    using (var saveResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/faustus/save",
                        new System.Net.Http.StringContent(
                            """{"enabled":true,"strictAllowlist":true,"allowedItemIds":["Metadata/Items/Currency/CurrencyRerollRare","Metadata/Items/Currency/CurrencyModValues"],"allowedPayItemIds":["Metadata/Items/Currency/CurrencyRerollRare"],"goldFeeMultiplier":2.5,"orderSlots":14,"spreadScale":0.8,"volumeShare":1.5,"maxOrdersPerDayPerAccount":25,"maxQuantityPerOrder":500,"notifyReasonInChat":true}""",
                            System.Text.Encoding.UTF8, "application/json")))
                    {
                        Check((int)saveResp.StatusCode == 200, "Admin POST /api/faustus/save returns 200");
                        using var saveDoc = JsonDocument.Parse(await saveResp.Content.ReadAsStringAsync());
                        var cfgEl = saveDoc.RootElement.GetProperty("config");
                        Check(saveDoc.RootElement.GetProperty("ok").GetBoolean()
                            && cfgEl.GetProperty("enabled").GetBoolean()
                            && cfgEl.GetProperty("allowedItemIds").GetArrayLength() == 2
                            && cfgEl.GetProperty("orderSlots").GetInt32() == 14
                            && Math.Abs(cfgEl.GetProperty("goldFeeMultiplier").GetDouble() - 2.5) < 1e-6,
                            "Admin POST /api/faustus/save persists normalized SSF Faustus config");
                    }
                    using (var guestSumOn = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/summary?fixture=actual")))
                    {
                        var fxEl = guestSumOn.RootElement.GetProperty("currencyExchange");
                        Check(fxEl.ValueKind == JsonValueKind.Object
                            && fxEl.GetProperty("enabled").GetBoolean()
                            && fxEl.GetProperty("strictAllowlist").GetBoolean()
                            && fxEl.GetProperty("allowedCount").GetInt32() == 2
                            && fxEl.GetProperty("allowedPayCount").GetInt32() == 1,
                            "Guest /api/portal/summary includes read-only currencyExchange summary when enabled");
                    }
                    Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/faustus/save",
                        new System.Net.Http.StringContent("""{"enabled":false}""", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                        "Guest POST /api/faustus/save must return 403");
                    Check((int)(await http.PostAsync($"http://127.0.0.2:{qPort + 1}/api/faustus/reset",
                        new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode == 403,
                        "Guest POST /api/faustus/reset must return 403");
                    using (var resetResp = await http.PostAsync($"http://127.0.0.2:{qPort}/api/faustus/reset",
                        new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json")))
                    {
                        Check((int)resetResp.StatusCode == 200, "Admin POST /api/faustus/reset returns 200");
                        using var resetDoc = JsonDocument.Parse(await resetResp.Content.ReadAsStringAsync());
                        Check(resetDoc.RootElement.GetProperty("ok").GetBoolean()
                            && !resetDoc.RootElement.GetProperty("config").GetProperty("enabled").GetBoolean(),
                            "Admin POST /api/faustus/reset restores neutral disabled state");
                    }
                    using (var guestSumOff = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.2:{qPort + 1}/api/portal/summary?fixture=actual")))
                    {
                        Check(guestSumOff.RootElement.GetProperty("currencyExchange").ValueKind == JsonValueKind.Null,
                            "Guest /api/portal/summary omits currencyExchange after reset");
                    }
                    Console.WriteLine("[OK] Faustus Currency Exchange HTTP 7075/7076 checks verified.");
                }
                finally
                {
                    if (hadFxFile && prevFxContent is not null) File.WriteAllText(fxPath, prevFxContent);
                    else if (File.Exists(fxPath)) File.Delete(fxPath);
                    qolState.ReloadAllFromDisk();
                }
            }

            // The general change-navigator scenario below expects its own clean, access-only baseline.
            qolState.SetUniqueOverride(expectedManualKey, null);
            qolUniqueHooks.SyncOne(expectedManualKey);

            // 7. Chrome headless CDP verification when BS_TOOLS_BROWSER=1
            if (Environment.GetEnvironmentVariable("BS_TOOLS_BROWSER") == "1")
            {
                // Wipe revisions so browser sees clean starting state and drives full workflow cleanly
                foreach (string f in Directory.GetFiles(liveHistDir, "*.json")) File.Delete(f);
                qolAccess.ResetToDefaults(keepPassword: false);

                using var proc = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("node")
                {
                    ArgumentList = { Path.Combine(mod, "Tools/verify-qol-browser.js"), qPort.ToString() },
                    UseShellExecute = false
                })!;
                await proc.WaitForExitAsync();
                Check(proc.ExitCode == 0, "Chrome QoL checks (1366x768 & 1920x1080, RU & EN)");
            }
        }
        finally
        {
            cts.Cancel();
            try { listener.Stop(); } catch { }
            try { await serverTask; } catch { }
        }
    }

    static async Task CurrencyExchangeChecks(string repoRoot)
    {
        var jsonOpts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");

        // 1. Neutral start, legacy/empty/null JSON, NaN/Infinity & clamping, deduplication.
        var defaultCfg = new CurrencyExchangeConfig();
        var emptyCfg = CurrencyExchangeConfig.Normalize(JsonSerializer.Deserialize<CurrencyExchangeConfig>("{}", jsonOpts));
        var legacyCfg = CurrencyExchangeConfig.Normalize(JsonSerializer.Deserialize<CurrencyExchangeConfig>("""{"legacyKey":123}""", jsonOpts));
        var nullCfg = CurrencyExchangeConfig.Normalize(null);
        var clampedCfg = CurrencyExchangeConfig.Normalize(new CurrencyExchangeConfig
        {
            Enabled = true,
            StrictAllowlist = true,
            AllowedItemIds = ["  Metadata/Items/Currency/CurrencyRerollRare  ", "", "metadata/items/currency/currencyrerollrare", "Metadata/Items/Currency/CurrencyModValues"],
            AllowedPayItemIds = ["Metadata/Items/Currency/CurrencyRerollRare", "   "],
            GoldFeeMultiplier = double.NaN,
            OrderSlots = 999,
            SpreadScale = double.PositiveInfinity,
            VolumeShare = 0.001,
            MaxOrdersPerDayPerAccount = 9999,
            MaxQuantityPerOrder = 999_999,
            NotifyReasonInChat = false,
        });
        var lowClampedCfg = CurrencyExchangeConfig.Normalize(new CurrencyExchangeConfig
        {
            GoldFeeMultiplier = -5.0,
            OrderSlots = -3,
            SpreadScale = -1.0,
            VolumeShare = 99.0,
            MaxOrdersPerDayPerAccount = -10,
            MaxQuantityPerOrder = -50,
        });

        Check(!defaultCfg.Enabled && defaultCfg.StrictAllowlist && defaultCfg.IsDefault && !defaultCfg.AnyActive
            && !emptyCfg.Enabled && emptyCfg.IsDefault
            && !legacyCfg.Enabled && legacyCfg.IsDefault
            && !nullCfg.Enabled && nullCfg.IsDefault
            && clampedCfg.AllowedItemIds.Count == 2 && clampedCfg.AllowedPayItemIds.Count == 1
            && Math.Abs(clampedCfg.GoldFeeMultiplier - 1.0) < 1e-6
            && clampedCfg.OrderSlots == CurrencyExchangeConfig.MaxOrderSlots
            && Math.Abs(clampedCfg.SpreadScale - 1.0) < 1e-6
            && Math.Abs(clampedCfg.VolumeShare - CurrencyExchangeConfig.MinVolumeShare) < 1e-6
            && clampedCfg.MaxOrdersPerDayPerAccount == CurrencyExchangeConfig.MaxOrdersPerDay
            && clampedCfg.MaxQuantityPerOrder == CurrencyExchangeConfig.MaxQuantityPerOrderLimit
            && Math.Abs(lowClampedCfg.GoldFeeMultiplier - 0.0) < 1e-6
            && lowClampedCfg.OrderSlots == 0
            && Math.Abs(lowClampedCfg.SpreadScale - 0.0) < 1e-6
            && Math.Abs(lowClampedCfg.VolumeShare - CurrencyExchangeConfig.MaxVolumeShare) < 1e-6
            && lowClampedCfg.MaxOrdersPerDayPerAccount == 0
            && lowClampedCfg.MaxQuantityPerOrder == 0,
            "CurrencyExchangeConfig neutral defaults, legacy/empty/null JSON, NaN/Inf filtering, deduplication, and clamping");

        // 2. Vanilla league profile resets Enabled = false, CountActiveEdits, ModCompatibilityRegistry, PatchNotes RU/EN.
        var vanillaSnap = BuiltInLeagueProfiles.Find("vanilla")!.Build();
        Check(!vanillaSnap.EffectiveCurrencyExchange.Enabled,
            "Vanilla built-in league profile resets CurrencyExchange.Enabled to false");

        var disabledFilledSnap = vanillaSnap with
        {
            CurrencyExchange = new CurrencyExchangeConfig
            {
                Enabled = false,
                AllowedItemIds = ["Metadata/Items/Currency/CurrencyRerollRare"],
                GoldFeeMultiplier = 3.0,
                OrderSlots = 15,
            },
        };
        var activeSnap = vanillaSnap with
        {
            CurrencyExchange = new CurrencyExchangeConfig
            {
                Enabled = true,
                StrictAllowlist = true,
                AllowedItemIds = ["Metadata/Items/Currency/CurrencyRerollRare", "Metadata/Items/Currency/CurrencyModValues"],
                AllowedPayItemIds = ["Metadata/Items/Currency/CurrencyRerollRare"],
                GoldFeeMultiplier = 2.0,
                OrderSlots = 12,
                SpreadScale = 1.5,
                VolumeShare = 2.0,
                MaxQuantityPerOrder = 1000,
                MaxOrdersPerDayPerAccount = 20,
            },
        };
        int baseEdits = RevisionHistoryService.CountActiveEdits(vanillaSnap);
        Check(RevisionHistoryService.CountActiveEdits(disabledFilledSnap) == baseEdits
            && RevisionHistoryService.CountActiveEdits(activeSnap) == baseEdits + 1,
            "CountActiveEdits counts CurrencyExchange only when Enabled == true");

        var subOff = StudioSubsystemState.FromSnapshot(disabledFilledSnap);
        var subOn = StudioSubsystemState.FromSnapshot(activeSnap);
        Check(!subOff.CurrencyExchange && !subOff.IsActive("currencyExchange")
            && subOn.CurrencyExchange && subOn.IsActive("currencyExchange"),
            "StudioSubsystemState tracks CurrencyExchange activity");

        var compatOff = ModCompatibilityRegistry.Evaluate(["liveeconomy"], subOff);
        var compatOn = ModCompatibilityRegistry.Evaluate(["liveeconomy"], subOn);
        Check(compatOff.Detected.Length == 1 && compatOff.Detected[0].Severity == ModCompatibilityRegistry.Info
            && compatOn.Detected.Length == 1 && compatOn.Detected[0].Severity == ModCompatibilityRegistry.Partial
            && compatOn.Detected[0].SubsystemActive,
            "ModCompatibilityRegistry evaluates liveeconomy against CurrencyExchange subsystem");

        var accessDefaults = new AccessConfig();
        var offRu = new PatchNotes(true, "Test", 1, webRoot);
        offRu.Build(disabledFilledSnap, accessDefaults);
        var offEn = new PatchNotes(false, "Test", 1, webRoot);
        offEn.Build(disabledFilledSnap, accessDefaults);
        Check(!offRu.Text.Contains("Биржа Фаустуса", StringComparison.Ordinal)
            && !offEn.Text.Contains("Faustus Currency Exchange", StringComparison.Ordinal),
            "Neutral/disabled PatchNotes omit Faustus Currency Exchange");

        var onRu = new PatchNotes(true, "Test", 1, webRoot);
        onRu.Build(activeSnap, accessDefaults);
        var onEn = new PatchNotes(false, "Test", 1, webRoot);
        onEn.Build(activeSnap, accessDefaults);
        Check(onRu.Text.Contains("Биржа Фаустуса", StringComparison.Ordinal)
            && onEn.Text.Contains("Faustus Currency Exchange", StringComparison.Ordinal)
            && !onEn.Text.Any(ch => ch is >= '\u0400' and <= '\u04FF'),
            "Active PatchNotes emit RU and EN Faustus entries (0 Cyrillic in EN)");

        // 3. Load real CurrencyExchange.dat catalog from client.db.
        var catalog = new CurrencyExchangeCatalogBridge();
        Check(catalog.Items.Count > 500 && catalog.Categories.Count >= 10 && catalog.Presets.Count >= 3,
            $"CurrencyExchangeCatalogBridge loaded {catalog.Items.Count} items across {catalog.Categories.Count} categories");
        bool hasChaos = catalog.ById.TryGetValue("Metadata/Items/Currency/CurrencyRerollRare", out var chaos);
        bool hasDivine = catalog.ById.TryGetValue("Metadata/Items/Currency/CurrencyModValues", out var divine);
        bool hasExalted = catalog.ById.TryGetValue("Metadata/Items/Currency/CurrencyAddModToRare", out var exalted);
        bool hasVaal = catalog.ById.TryGetValue("Metadata/Items/Currency/CurrencyCorrupt", out var vaal);
        Check(hasChaos && hasDivine && hasExalted && hasVaal
            && chaos!.Hash != 0 && divine!.Hash != 0 && exalted!.Hash != 0 && vaal!.Hash != 0
            && catalog.ByHash[chaos.Hash].Id == chaos.Id
            && catalog.HashById[divine.Id] == divine.Hash,
            "CurrencyExchangeCatalogBridge resolves Chaos, Divine, Exalted, and Vaal with O(1) hash/id parity");

        // 4. Isolated config file, revision restore, zero-alloc fast path, packet interception, promotion & hot-reload, ExchangeRateStore & Quantities.
        string fxPath = BalanceStudioState.CurrencyExchangeFilePath;
        bool hadFxFile = File.Exists(fxPath);
        string? prevFxContent = hadFxFile ? File.ReadAllText(fxPath) : null;
        try
        {
            if (File.Exists(fxPath)) File.Delete(fxPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fxPath)!);
            File.WriteAllText(fxPath, "   ");
            var state = new BalanceStudioState(_ => { });
            Check(!state.Current.EffectiveCurrencyExchange.Enabled, "Whitespace faustus JSON falls back to neutral default");

            // Revision capture + restore round-trip.
            string histDir = Path.Combine(Path.GetTempPath(), "bs-faustus-hist-" + Guid.NewGuid().ToString("N"));
            try
            {
                var access = new AccessControl(_ => { });
                var rev = new RevisionHistoryService(state, access, _ => { }, histDir);
                state.SetCurrencyExchangeConfig(new CurrencyExchangeConfig { Enabled = false });
                var rOff = rev.RecordSnapshot("gamba", "faustus_save", isSafety: false);
                state.SetCurrencyExchangeConfig(new CurrencyExchangeConfig
                {
                    Enabled = true,
                    AllowedItemIds = [chaos!.Id, divine!.Id],
                    GoldFeeMultiplier = 2.5,
                    OrderSlots = 14,
                });
                Check(state.Current.EffectiveCurrencyExchange.Enabled && state.Current.EffectiveCurrencyExchange.OrderSlots == 14,
                    "CurrencyExchange config saved and updated in state");
                Check(rev.TryLoadRevision(rOff.Id, out var loadedRev, out _), "Load CurrencyExchange revision");
                rev.RestoreFilesToDisk(loadedRev!);
                Check(!state.Current.EffectiveCurrencyExchange.Enabled, "Revision restore rolls back CurrencyExchange config");
            }
            finally
            {
                if (Directory.Exists(histDir)) Directory.Delete(histDir, recursive: true);
            }

            // Build wire packet helpers matching InstanceCurrencyExchange format.
            static byte[] MakeU32Packet(ushort opcode, uint val) =>
                new GameServer.Core.Protocol.Login.LoginWriter().U16(opcode).U32(val).ToArray();
            static byte[] MakeMarketPacket(uint a, uint b) =>
                new GameServer.Core.Protocol.Login.LoginWriter().U16(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.RequestMarketId).U32(Math.Min(a, b)).U32(Math.Max(a, b)).ToArray();
            static byte[] MakePlacePacket(uint want, uint have, uint wantCount, uint haveCount) =>
                new GameServer.Core.Protocol.Login.LoginWriter().U16(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.PlaceOrderId).U32(want).U32(have).U32(wantCount).U32(haveCount).ToArray();

            static uint[] ReadPartnersResponse(byte[] pkt)
            {
                ushort op = System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(pkt.AsSpan(0, 2));
                Check(op == GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.PartnersId, $"Expected 0x2f2, got 0x{op:x4}");
                int pos = 6;
                uint count = ReadCompactUInt(pkt, ref pos);
                var list = new uint[count];
                for (int i = 0; i < count; i++)
                {
                    list[i] = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(pkt.AsSpan(pos, 4));
                    pos += 4;
                }
                return list;
            }
            static uint ReadCompactUInt(byte[] pkt, ref int pos)
            {
                byte b = pkt[pos++];
                if ((b & 0x80) == 0) return b;
                if ((b & 0x40) == 0) return (uint)(((b & 0x3F) << 8) | pkt[pos++]);
                if ((b & 0x20) == 0) return (uint)(((b & 0x1F) << 16) | (pkt[pos++] << 8) | pkt[pos++]);
                return (uint)(((b & 0x0F) << 24) | (pkt[pos++] << 16) | (pkt[pos++] << 8) | pkt[pos++]);
            }
            static ushort ReadErrorResponse(byte[] pkt)
            {
                ushort op = System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(pkt.AsSpan(0, 2));
                Check(op == GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.ErrorId, $"Expected 0x2f9, got 0x{op:x4}");
                return System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(pkt.AsSpan(2, 2));
            }
            static (int LowLevels, int HighLevels) ReadMarketResponse(byte[] pkt)
            {
                ushort op = System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(pkt.AsSpan(0, 2));
                Check(op == GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.MarketId, $"Expected 0x2f4, got 0x{op:x4}");
                int pos = 10;
                uint lowN = ReadCompactUInt(pkt, ref pos);
                pos += (int)lowN * 12;
                uint highN = ReadCompactUInt(pkt, ref pos);
                return ((int)lowN, (int)highN);
            }

            var sentPackets = new List<byte[]>();
            var sentTells = new List<string>();
            DateTime fakeNow = new(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);
            string currentAccount = "SsfTesterA";

            const string modOwner = "__bs_faustus_check__";
            const string simModuleOwner = "__sim_currency_module__";

            // Simulate CurrencyExchangeModule already registered before our engine.
            using var simPartners = GameEvents.Packet(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.RequestPartnersId)
                .Add(simModuleOwner, (_, _) => Task.FromResult(true));
            using var simMarket = GameEvents.Packet(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.RequestMarketId)
                .Add(simModuleOwner, (_, _) => Task.FromResult(true));
            using var simPlace = GameEvents.Packet(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.PlaceOrderId)
                .Add(simModuleOwner, (_, _) => Task.FromResult(true));

            static string? FirstSubscriberOwner(ushort opcode)
            {
                var ev = GameEvents.Packet(opcode);
                var field = typeof(GameEvent<Func<Player, byte[], Task<bool>>>).GetField("_subscribers",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var val = field?.GetValue(ev);
                if (val is null) return null;
                var len = (int)val.GetType().GetProperty("Length")!.GetValue(val)!;
                if (len == 0) return null;
                var elem = val.GetType().GetProperty("Item")!.GetValue(val, [0]);
                return elem?.GetType().GetProperty("Owner")?.GetValue(elem) as string;
            }
            static bool HasSubscriberOwner(ushort opcode, string owner)
            {
                var ev = GameEvents.Packet(opcode);
                var field = typeof(GameEvent<Func<Player, byte[], Task<bool>>>).GetField("_subscribers",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var val = field?.GetValue(ev);
                if (val is null) return false;
                var len = (int)val.GetType().GetProperty("Length")!.GetValue(val)!;
                var idx = val.GetType().GetProperty("Item")!;
                for (int i = 0; i < len; i++)
                {
                    var elem = idx.GetValue(val, [i]);
                    if (string.Equals(elem?.GetType().GetProperty("Owner")?.GetValue(elem) as string, owner, StringComparison.Ordinal))
                        return true;
                }
                return false;
            }

            var engine = new CurrencyExchangeEngine(
                state,
                catalog,
                _ => { },
                sendPacket: (_, data, _) => { sentPackets.Add(data); return Task.CompletedTask; },
                tellPlayer: (_, text) => { sentTells.Add(text); return Task.CompletedTask; },
                utcNow: () => fakeNow,
                accountKeyResolver: _ => currentAccount);

            try
            {
                engine.Register(modOwner);

                // Verify 0x2e8 is NEVER subscribed or blocked, while 0x2f1/0x2f0/0x2ea are promoted to index 0.
                Check(!HasSubscriberOwner(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.RequestOrdersId, modOwner),
                    "C->S 0x2e8 (RequestOrdersId) is NEVER intercepted or blocked");
                Check(FirstSubscriberOwner(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.RequestPartnersId) == modOwner
                    && FirstSubscriberOwner(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.RequestMarketId) == modOwner
                    && FirstSubscriberOwner(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.PlaceOrderId) == modOwner,
                    "PromoteOwnSubscriberToFront places Balance Studio at index 0 for 0x2f1, 0x2f0, and 0x2ea");

                // Simulate hot-reload: a new subscriber inserted ahead/alongside bumps Revision.
                using (var reloadedSub = GameEvents.Packet(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.PlaceOrderId)
                    .Add("core_reloaded_module", (_, _) => Task.FromResult(true)))
                {
                    // Force it ahead of modOwner via reflection or verify EnsurePromotedIfNeeded restores index 0.
                    var evPlace = GameEvents.Packet(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.PlaceOrderId);
                    var subField = typeof(GameEvent<Func<Player, byte[], Task<bool>>>).GetField("_subscribers",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                    var arr = subField.GetValue(evPlace)!;
                    int arrLen = (int)arr.GetType().GetProperty("Length")!.GetValue(arr)!;
                    var lastElem = arr.GetType().GetProperty("Item")!.GetValue(arr, [arrLen - 1])!;
                    var moved = arr.GetType().GetMethod("RemoveAt", [typeof(int)])!.Invoke(arr, [arrLen - 1]);
                    moved = moved!.GetType().GetMethod("Insert", [typeof(int), lastElem.GetType()])!.Invoke(moved, [0, lastElem]);
                    subField.SetValue(evPlace, moved);
                    Check(FirstSubscriberOwner(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.PlaceOrderId) == "core_reloaded_module",
                        "Simulated hot-reload displaced Balance Studio from index 0");

                    var extra = new IDisposable[32];
                    Parallel.For(0, extra.Length, i =>
                    {
                        extra[i] = evPlace.Add("parallel-" + i, (_, _) => Task.FromResult(false));
                        engine.EnsurePromotedIfNeeded();
                    });
                    for (int i = 0; i < extra.Length; i++)
                    {
                        Check(HasSubscriberOwner(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.PlaceOrderId,
                            "parallel-" + i), "Concurrent subscriber remains registered");
                        extra[i].Dispose();
                    }
                    Check(FirstSubscriberOwner(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.PlaceOrderId) == modOwner,
                        "Hot-reload revision guard re-promotes Balance Studio back to index 0");
                }

                // Zero-alloc check when disabled (Enabled == false).
                byte[] pktPartnersChaos = MakeU32Packet(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.RequestPartnersId, chaos!.Hash);
                byte[] pktMarketCD = MakeMarketPacket(chaos.Hash, divine!.Hash);
                byte[] pktPlaceCD = MakePlacePacket(chaos.Hash, divine.Hash, 10, 1);

                for (int i = 0; i < 5; i++)
                {
                    _ = engine.OnRequestPartnersPacket(null!, pktPartnersChaos).Result;
                    _ = engine.OnRequestMarketPacket(null!, pktMarketCD).Result;
                    _ = engine.OnPlaceOrderPacket(null!, pktPlaceCD).Result;
                }
                long allocBefore = GC.GetAllocatedBytesForCurrentThread();
                bool anyTaken = false;
                for (int i = 0; i < 200; i++)
                {
                    anyTaken |= engine.OnRequestPartnersPacket(null!, pktPartnersChaos).Result;
                    anyTaken |= engine.OnRequestMarketPacket(null!, pktMarketCD).Result;
                    anyTaken |= engine.OnPlaceOrderPacket(null!, pktPlaceCD).Result;
                }
                long allocAfter = GC.GetAllocatedBytesForCurrentThread();
                Check(!anyTaken && allocAfter == allocBefore && sentPackets.Count == 0
                    && !engine.HasActiveExchangeOptions && !engine.HasActiveGoldFeeOverride
                    && !Quantities.Active("currency_exchange_gold_fee")
                    && ExchangeRateStore.Options.OrderSlots == 10 && Math.Abs(ExchangeRateStore.Options.GoldFee - 1.0) < 1e-6,
                    $"Disabled CurrencyExchangeEngine allocates 0 bytes (delta={allocAfter - allocBefore}) and registers no ExchangeRateStore/Quantities");

                // Empty allowlist with StrictAllowlist == true: trading closed cleanly with 0 crashes/hangs.
                engine.ApplyConfig(new CurrencyExchangeConfig { Enabled = true, StrictAllowlist = true, AllowedItemIds = [] });
                sentPackets.Clear(); sentTells.Clear();
                Check(await engine.OnRequestPartnersPacket(null!, pktPartnersChaos) && sentPackets.Count == 1
                    && ReadPartnersResponse(sentPackets[0]).Length == 0,
                    "Empty strict allowlist returns 0x2f2 with empty partner array");
                sentPackets.Clear();
                Check(await engine.OnRequestMarketPacket(null!, pktMarketCD) && sentPackets.Count == 1
                    && ReadMarketResponse(sentPackets[0]) == (0, 0),
                    "Empty strict allowlist returns 0x2f4 with empty market book");
                sentPackets.Clear(); sentTells.Clear();
                Check(await engine.OnPlaceOrderPacket(null!, pktPlaceCD) && sentPackets.Count == 1
                    && ReadErrorResponse(sentPackets[0]) == GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.ErrorMarketDisabled
                    && sentTells.Count == 1,
                    "Empty strict allowlist rejects 0x2ea with 0x2f9 ErrorMarketDisabled (608) and chat notice");

                // Allowlist [Chaos, Divine, Exalted]: test 0x2f1, 0x2f0, 0x2ea.
                engine.ApplyConfig(new CurrencyExchangeConfig
                {
                    Enabled = true,
                    StrictAllowlist = true,
                    AllowedItemIds = [chaos.Id, divine.Id, exalted!.Id],
                    MaxQuantityPerOrder = 100,
                    MaxOrdersPerDayPerAccount = 2,
                    NotifyReasonInChat = true,
                });

                sentPackets.Clear();
                byte[] pktPartnersVaal = MakeU32Packet(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.RequestPartnersId, vaal!.Hash);
                Check(await engine.OnRequestPartnersPacket(null!, pktPartnersVaal) && sentPackets.Count == 1
                    && ReadPartnersResponse(sentPackets[0]).Length == 0,
                    "0x2f1 for disallowed item (Vaal) returns empty 0x2f2 and consumes packet");

                sentPackets.Clear();
                Check(await engine.OnRequestPartnersPacket(null!, pktPartnersChaos) && sentPackets.Count == 1,
                    "0x2f1 for allowed item (Chaos) returns filtered 0x2f2");
                var chaosPartners = ReadPartnersResponse(sentPackets[0]);
                Check(chaosPartners.Length == 2 && chaosPartners.Contains(divine.Hash) && chaosPartners.Contains(exalted.Hash) && !chaosPartners.Contains(chaos.Hash),
                    "0x2f2 partners for Chaos is strictly subset of AllowedItemIds excluding self");

                sentPackets.Clear();
                Check(await engine.OnRequestMarketPacket(null!, MakeMarketPacket(chaos.Hash, vaal.Hash))
                    && sentPackets.Count == 1 && ReadMarketResponse(sentPackets[0]) == (0, 0),
                    "0x2f0 for disallowed pair returns empty 0x2f4");
                sentPackets.Clear();
                Check(!await engine.OnRequestMarketPacket(null!, pktMarketCD) && sentPackets.Count == 0,
                    "0x2f0 for allowed pair returns false (passes to CurrencyExchangeModule)");

                // 0x2ea disallowed pair -> 608
                sentPackets.Clear(); sentTells.Clear();
                Check(await engine.OnPlaceOrderPacket(null!, MakePlacePacket(vaal.Hash, chaos.Hash, 10, 5))
                    && ReadErrorResponse(sentPackets[0]) == GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.ErrorMarketDisabled,
                    "0x2ea disallowed pair returns 0x2f9 Error(608)");

                // 0x2ea exceeds MaxQuantityPerOrder (100) -> 604
                sentPackets.Clear(); sentTells.Clear();
                Check(await engine.OnPlaceOrderPacket(null!, MakePlacePacket(chaos.Hash, divine.Hash, 101, 1))
                    && ReadErrorResponse(sentPackets[0]) == GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.ErrorInvalidRequest
                    && sentTells.Count == 1,
                    "0x2ea exceeding MaxQuantityPerOrder returns 0x2f9 Error(604)");

                // 0x2ea daily order limit (2/day per account UTC) -> 1st & 2nd pass (false), 3rd returns 612, another account passes, next UTC day passes.
                sentPackets.Clear(); sentTells.Clear();
                Check(!await engine.OnPlaceOrderPacket(null!, MakePlacePacket(chaos.Hash, divine.Hash, 50, 1))
                    && !await engine.OnPlaceOrderPacket(null!, MakePlacePacket(chaos.Hash, divine.Hash, 40, 1))
                    && sentPackets.Count == 0,
                    "Invalid session cannot consume order quota");
                Check(engine.GetDailyOrderCount(currentAccount) == 0, "No accepted orders on invalid session");
                var orderPlayer = new Player(new AreaLayout(1, "1_1_1", 50, 50, 1, 1, (_, _) => true, []), 0, 2)
                {
                    Instance = new(),
                    LeagueModule = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
                        new HashSet<string> { modOwner })
                };
                Program.DriveByServer(orderPlayer, "order-check");
                orderPlayer.Character.Name = "OrderCheck";
                orderPlayer.Character.Account = currentAccount;
                orderPlayer.Character.League = "Standard";
                Check(await engine.OnPlaceOrderPacket(orderPlayer, MakePlacePacket(chaos.Hash, divine.Hash, 30, 1))
                    && engine.GetDailyOrderCount(currentAccount) == 0, "Unchanged order book releases reserved quota");
                var day = DateOnly.FromDateTime(fakeNow);
                Check(engine.TryReserve(currentAccount, day, 2, out _) && engine.TryReserve(currentAccount, day, 2, out _),
                    "Reserve two slots for competing orders");
                Check(await engine.OnPlaceOrderPacket(null!, MakePlacePacket(chaos.Hash, divine.Hash, 10, 1))
                    && sentPackets.Count == 1
                    && ReadErrorResponse(sentPackets[0]) == GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.ErrorTooManyOrders
                    && sentTells.Count == 1,
                    "0x2ea exceeding MaxOrdersPerDayPerAccount returns 0x2f9 Error(612)");

                currentAccount = "SsfTesterB";
                sentPackets.Clear();
                Check(!await engine.OnPlaceOrderPacket(null!, MakePlacePacket(chaos.Hash, divine.Hash, 10, 1)) && sentPackets.Count == 0,
                    "Daily order quota is isolated per account");

                currentAccount = "SsfTesterA";
                fakeNow = fakeNow.AddDays(1);
                sentPackets.Clear();
                Check(!await engine.OnPlaceOrderPacket(null!, MakePlacePacket(chaos.Hash, divine.Hash, 10, 1)) && sentPackets.Count == 0,
                    "Daily order quota resets on next UTC day");

                // AllowedPayItemIds (directional: buy Exalted/Vaal using only Chaos/Divine).
                engine.ClearDailyQuotas();
                engine.ApplyConfig(new CurrencyExchangeConfig
                {
                    Enabled = true,
                    StrictAllowlist = true,
                    AllowedItemIds = [exalted.Id, vaal.Id],
                    AllowedPayItemIds = [chaos.Id, divine.Id],
                });
                sentPackets.Clear();
                Check(!await engine.OnPlaceOrderPacket(null!, MakePlacePacket(exalted.Hash, chaos.Hash, 2, 30)) && sentPackets.Count == 0,
                    "Directional AllowedPayItemIds allows buying Exalted with Chaos");
                Check(await engine.OnPlaceOrderPacket(null!, MakePlacePacket(chaos.Hash, exalted.Hash, 30, 2))
                    && sentPackets.Count == 1
                    && ReadErrorResponse(sentPackets[0]) == GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.ErrorMarketDisabled,
                    "Directional AllowedPayItemIds blocks buying Chaos with Exalted");
                sentPackets.Clear();
                Check(await engine.OnRequestPartnersPacket(null!, MakeU32Packet(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.RequestPartnersId, exalted.Hash))
                    && ReadPartnersResponse(sentPackets[0]).OrderBy(x => x).SequenceEqual(new[] { chaos.Hash, divine.Hash }.OrderBy(x => x)),
                    "0x2f1 for Want-only item returns only AllowedPayItemIds");

                // ExchangeRateStore.Use and Quantities.SetScoped("currency_exchange_gold_fee").
                engine.ApplyConfig(new CurrencyExchangeConfig
                {
                    Enabled = true,
                    StrictAllowlist = false,
                    GoldFeeMultiplier = 2.5,
                    OrderSlots = 15,
                    SpreadScale = 0.5,
                    VolumeShare = 2.0,
                });
                var opt = ExchangeRateStore.Options;
                string[] feeInputs = ["base_fee", "gold_fee", "items_per_gold"];
                double feeNormal = Quantities.OfDouble("currency_exchange_gold_fee", 15, feeInputs, [15, 2.5, 0]);
                double feeIpg = Quantities.OfDouble("currency_exchange_gold_fee", 1000, feeInputs, [1000, 2.5, 1]);
                Check(engine.HasActiveExchangeOptions && engine.HasActiveGoldFeeOverride
                    && opt.OrderSlots == 15
                    && Math.Abs(opt.GoldFee - 2.5) < 1e-6
                    && Math.Abs(opt.SpreadScale - 0.5) < 1e-6
                    && Math.Abs(opt.VolumeShare - 0.2) < 1e-6
                    && Quantities.Active("currency_exchange_gold_fee")
                    && Math.Abs(feeNormal - 38.0) < 1e-6
                    && Math.Abs(feeIpg - 400.0) < 1e-6,
                    $"ExchangeRateStore.Use and Quantities currency_exchange_gold_fee apply cleanly (normal={feeNormal}, ipg={feeIpg})");
            }
            finally
            {
                engine.Dispose();
                engine.Dispose(); // Idempotent Dispose check
            }

            // Verify complete cleanup after Dispose().
            Check(!engine.HasActiveExchangeOptions && !engine.HasActiveGoldFeeOverride
                && !Quantities.Active("currency_exchange_gold_fee")
                && ExchangeRateStore.Options.OrderSlots == 10
                && Math.Abs(ExchangeRateStore.Options.GoldFee - 1.0) < 1e-6
                && !HasSubscriberOwner(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.RequestPartnersId, modOwner)
                && !HasSubscriberOwner(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.RequestMarketId, modOwner)
                && !HasSubscriberOwner(GameServer.Core.Protocol.Instance.InstanceCurrencyExchange.PlaceOrderId, modOwner),
                "Idempotent Dispose removes all packet hooks, ExchangeRateStore.Use, and Quantities overrides");
        }
        finally
        {
            if (hadFxFile && prevFxContent is not null) File.WriteAllText(fxPath, prevFxContent);
            else if (File.Exists(fxPath)) File.Delete(fxPath);
        }
    }

    static async Task WildwoodAllClassesChecks(string repoRoot)
    {
        var webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var jsonOpt = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        // 1. Neutral start, legacy JSON backward compatibility, Vanilla profile, and range guards.
        var stock = new AfflictionConfig();
        Check(!stock.Enabled && !stock.EnableWarden && !stock.EnableWarlock && stock.EnablePrimalist
            && stock.AllowFreeClassSwitch && stock.FixOathOfTheMajiBootsSpeed
            && stock.RoomWeightPrimalist == 100 && stock.RoomWeightWarden == 100 && stock.RoomWeightWarlock == 100
            && !stock.EffectiveOathBootsFix && !stock.EffectiveFreeClassSwitch && stock.EnabledClassCount == 0,
            "Wildwood stock defaults keep all branches inactive until Enabled");

        var legacyJson = JsonSerializer.Deserialize<AfflictionConfig>("""{"enabled":true,"huntress":true}""", jsonOpt)!;
        Check(legacyJson.Enabled && legacyJson.EnablePrimalist && !legacyJson.EnableWarden && !legacyJson.EnableWarlock
            && legacyJson.EnabledClassCount == 1 && !legacyJson.EffectiveFreeClassSwitch && !legacyJson.EffectiveOathBootsFix,
            "Legacy Primalist-only JSON preserves exact single-branch behavior");

        var vanillaSnap = BuiltInLeagueProfiles.Find("vanilla")!.Build();
        Check(!vanillaSnap.Affliction.Enabled && !vanillaSnap.Affliction.EnableWarden && !vanillaSnap.Affliction.EnableWarlock
            && RevisionHistoryService.CountActiveEdits(vanillaSnap, new AccessConfig()) == 0,
            "Vanilla profile resets Wildwood to stock with 0 active edits");

        var dormantAll = vanillaSnap with
        {
            Affliction = new AfflictionConfig(Enabled: false, EnablePrimalist: true, EnableWarden: true, EnableWarlock: true),
        };
        Check(RevisionHistoryService.CountActiveEdits(dormantAll, new AccessConfig()) == 0,
            "Disabled Affliction with Warden/Warlock flags still reports 0 active edits");
        var dormantNotes = new PatchNotes(true, "Neutral", 1, webRoot);
        dormantNotes.Build(dormantAll, new AccessConfig());
        Check(dormantNotes.Sections.Count == 0, "Disabled Affliction produces empty PatchNotes");

        Check(!(stock with { RoomWeightPrimalist = -1 }).InRange
            && !(stock with { RoomWeightWarden = 1001 }).InRange
            && !(stock with { RoomWeightWarlock = -5 }).InRange,
            "Wildwood clearing room weights reject out-of-range values");

        // 2. Verify exact QuestFlags (3021..3023, 3008..3019), AzmeriFeatureRooms (0/1/2), NPCs (621..623), and 6 granted skills in client.db.
        var qfRows = new Dictionary<string, int>(StringComparer.Ordinal);
        int qfIdx = 0;
        foreach (var r in GameServer.Core.ClientTables.Table("QuestFlags"))
        {
            if (r.Text("Id") is { Length: > 0 } qid) qfRows[qid] = qfIdx;
            qfIdx++;
        }
        Check(qfRows["AzmeriAreWarden"] == 3021 && qfRows["AzmeriAreVoodooShaman"] == 3022 && qfRows["AzmeriArePrimalist"] == 3023
            && qfRows["WardenPassivePoints1"] == 3008 && qfRows["WardenPassivePoints4"] == 3011
            && qfRows["ShamanPassivePoints1"] == 3012 && qfRows["ShamanPassivePoints4"] == 3015
            && qfRows["PrimalistPassivePoints1"] == 3016 && qfRows["PrimalistPassivePoints4"] == 3019,
            "All 15 Azmeri QuestFlags match client.db row indices");

        Check(AfflictionEngine.WildwoodClassFlags[1].SequenceEqual(AfflictionEngine.WardenFlags)
            && AfflictionEngine.WildwoodClassFlags[2].SequenceEqual(AfflictionEngine.WarlockFlags)
            && AfflictionEngine.WildwoodClassFlags[3].SequenceEqual(AfflictionEngine.PrimalistFlags)
            && DescendancyCatalog.UnlockFlag(1) == "AzmeriAreWarden"
            && DescendancyCatalog.UnlockFlag(2) == "AzmeriAreVoodooShaman"
            && DescendancyCatalog.UnlockFlag(3) == "AzmeriArePrimalist",
            "WildwoodClassFlags map matches DescendancyCatalog rows 1..3");

        var roomsTable = GameServer.Core.ClientTables.Table("AzmeriFeatureRooms");
        Check(roomsTable[0].Int("__col0") == 3 && (roomsTable[0].TextOrNull("__col2") ?? "").Contains("clearing_npc_primalist_01.arm", StringComparison.OrdinalIgnoreCase)
            && roomsTable[1].Int("__col0") == 1 && (roomsTable[1].TextOrNull("__col2") ?? "").Contains("clearing_npc_shaman_01.arm", StringComparison.OrdinalIgnoreCase)
            && roomsTable[2].Int("__col0") == 2 && (roomsTable[2].TextOrNull("__col2") ?? "").Contains("clearing_npc_warden_01.arm", StringComparison.OrdinalIgnoreCase),
            "AzmeriFeatureRooms rows 0/1/2 match Primal/Wild/Vivid mentor clearings");

        Check(Game.Npcs.Find(AfflictionEngine.WardenNpcId) is { Row: 621, Supported: true }
            && Game.Npcs.Find(AfflictionEngine.HuntressId) is { Row: 622, Supported: true }
            && Game.Npcs.Find(AfflictionEngine.WarlockNpcId) is { Row: 623, Supported: true },
            "All 3 Wildwood mentor NPCs (621/622/623) are supported in NpcCatalog");

        var skillsTable = GameServer.Core.ClientTables.Table("PassiveSkills");
        var grantedNodeIds = new HashSet<int>();
        foreach (var r in skillsTable)
        {
            if (r.IntOrNull("DescendancyKey") is 1 or 2 && r.IntOrNull("GrantedEffectsPerLevel") is int)
                grantedNodeIds.Add(r.Int("PassiveSkillGraphId"));
        }
        Check(new[] { 8243, 28601, 10538, 52417, 58281, 45727 }.All(grantedNodeIds.Contains),
            "All 6 Wildwood granted skill passive nodes exist in PassiveSkills");

        // 3. RoomSelection tests: single-branch isolation, 3-branch distribution, and unfinished journal priority.
        var onlyWarden = new AfflictionConfig(Enabled: true, EnablePrimalist: false, EnableWarden: true, EnableWarlock: false);
        var onlyWarlock = new AfflictionConfig(Enabled: true, EnablePrimalist: false, EnableWarden: false, EnableWarlock: true);
        var onlyPrimalist = new AfflictionConfig(Enabled: true, EnablePrimalist: true, EnableWarden: false, EnableWarlock: false);
        var allThree = new AfflictionConfig(Enabled: true, EnablePrimalist: true, EnableWarden: true, EnableWarlock: true);

        byte[] rWarden = [4, 6, 9, 10];
        AfflictionEngine.SelectMentorRoom(rWarden, new Random(1), onlyWarden);
        Check(rWarden.Count(r => r == 2) == 1 && !rWarden.Contains((byte)0) && !rWarden.Contains((byte)1),
            "Only Warden enabled always injects room 2");

        byte[] rWarlock = [4, 6, 9, 10];
        AfflictionEngine.SelectMentorRoom(rWarlock, new Random(1), onlyWarlock);
        Check(rWarlock.Count(r => r == 1) == 1 && !rWarlock.Contains((byte)0) && !rWarlock.Contains((byte)2),
            "Only Warlock enabled always injects room 1");

        byte[] rPrimal = [4, 6, 9, 10];
        AfflictionEngine.SelectMentorRoom(rPrimal, new Random(1), onlyPrimalist);
        Check(rPrimal.Count(r => r == 0) == 1 && !rPrimal.Contains((byte)1) && !rPrimal.Contains((byte)2),
            "Only Primalist enabled always injects room 0");

        var seenRooms = new HashSet<byte>();
        for (int seed = 1; seed <= 60; seed++)
        {
            byte[] arr = [4, 6, 9, 10];
            var picked = AfflictionEngine.SelectMentorRoom(arr, new Random(seed), allThree);
            if (picked is byte b) seenRooms.Add(b);
        }
        Check(seenRooms.SetEquals([0, 1, 2]), "All 3 enabled classes distribute across rooms 0, 1, and 2");

        var priorityPicked = new HashSet<byte>();
        for (int seed = 1; seed <= 30; seed++)
        {
            byte[] arr = [4, 6, 9, 10];
            var picked = AfflictionEngine.SelectMentorRoom(arr, new Random(seed), allThree, [AfflictionEngine.WardenRowId]);
            if (picked is byte b) priorityPicked.Add(b);
        }
        Check(priorityPicked.SetEquals([2]), "RoomSelection prioritizes unfinished Wildwood journal tracks");

        // 4. Clean class switch Primalist -> Warden -> Warlock -> Primalist + strict single AzmeriAre* flag + 0x003a rows 1/2/3 + mentor Populate/Talk.
        var state = new BalanceStudioState(Console.WriteLine);
        var prevAff = state.Current.Affliction;
        const string owner = "studio-checks.wildwood-all";
        var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
            new HashSet<string> { owner });
        var api = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(AfflictionEngine.ForestEvents)).First(t => t != null)!;
        dynamic Ctx(string name, params object?[] args) => Activator.CreateInstance(api.GetNestedType(name)!, args)!;
        Delegate Sub(string name)
        {
            dynamic hook = api.GetField(name)!.GetValue(null)!;
            return ((IEnumerable<Delegate>)hook.For(league)).Single();
        }

        state.UpdateAffliction(allThree with { EnableTWWT = false, ExcludeInertModifiers = false, ForestCharmChancePct = 0, WildwoodCommand = true });
        using var engine = new AfflictionEngine(state, owner);
        try
        {
            engine.Apply(false);

            const string beach = "MapWorldsBeach";
            byte[] testRooms = [0, 1, 2, 4];
            uint seed = ServerLevels.PlayableSeed(beach, 4747, 68, null, 0, [(17645, [.. testRooms, 0])]);
            var level = ServerLevels.For(beach, seed, 68)!;
            var records = (IEnumerable<dynamic>)((dynamic)level).Records;
            var woods = records.Single(r => r.FeatureRow == "AzmeriWoods");
            (int X, int Y) RoomCenter(string suffix)
            {
                var room = ((IEnumerable<dynamic>)woods.Rooms).First(r =>
                    ((string?)r.Room.Path)?.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) == true);
                return (room.X * 23 + room.Width * 23 / 2, room.Y * 23 + room.Height * 23 / 2);
            }
            bool Walkable(int x, int y) => x >= 0 && y >= 0 && x < level.Width && y < level.Height && level.Walk[y * level.Width + x] > 0;
            var primCenter = RoomCenter("clearing_npc_primalist_01.arm");
            var wardenCenter = RoomCenter("clearing_npc_warden_01.arm");
            var warlockCenter = RoomCenter("clearing_npc_shaman_01.arm");

            var layout = new AreaLayout(AreaTransitionCatalog.HashOf(beach)!.Value, beach, level.Width, level.Height, primCenter.X, primCenter.Y, Walkable, []) { Level = level };
            const string charName = "WildwoodSwitchHero";
            CharacterSaves.Write(charName, new CharacterSaves.Save([]));
            var player = new Player(layout, 1, seed) { Instance = new(), PlayerLife = 100, LeagueModule = league };
            Program.DriveByServer(player, "wildwood-all-switch");
            player.Character.Name = charName;
            player.Character.Id = Guid.NewGuid();
            player.Walk.Teleport(primCenter.X, primCenter.Y, Game.AreaTime(player));
            Check(AfflictionEngine.IsInWildwoodForest(player), "Switch test player positioned inside AzmeriWoods");

            // Populate all 3 mentor clearings and verify all 3 NPCs spawn.
            var clearPrim = Ctx("ClearingContext", player, (byte)0, "clearing_npc_primalist_01.arm", 3, primCenter, 68, new Random(1));
            var clearWarden = Ctx("ClearingContext", player, (byte)2, "clearing_npc_warden_01.arm", 2, wardenCenter, 68, new Random(2));
            var clearWarlock = Ctx("ClearingContext", player, (byte)1, "clearing_npc_shaman_01.arm", 1, warlockCenter, 68, new Random(3));
            await (Task)Sub("ClearingPopulated").DynamicInvoke((object)clearPrim)!;
            await (Task)Sub("ClearingPopulated").DynamicInvoke((object)clearWarden)!;
            await (Task)Sub("ClearingPopulated").DynamicInvoke((object)clearWarlock)!;
            Check(clearPrim.Handled && clearWarden.Handled && clearWarlock.Handled && player.Npcs.Count == 3,
                "All 3 mentor clearings populate Huntress, Warden, and VoodooShaman");

            byte[] Packet3A(byte row) => [0x00, 0x3a, row];
            var npcPrim = player.Npcs.Single(kv => kv.Value.Npc.Id == AfflictionEngine.HuntressId);
            var npcWarden = player.Npcs.Single(kv => kv.Value.Npc.Id == AfflictionEngine.WardenNpcId);
            var npcWarlock = player.Npcs.Single(kv => kv.Value.Npc.Id == AfflictionEngine.WarlockNpcId);

            // Step A: Select Primalist via Huntress Talk + 0x003a row 3.
            Check(await GameEvents.AnyNpcTalk(player, npcPrim.Key, npcPrim.Value)
                && player.Character.OfferedDescendancyRow == 3
                && AfflictionEngine.HasOnlyWildwoodClassFlag(player, 3)
                && AfflictionEngine.PrimalistFlags.All(player.Character.HasQuestFlag),
                "Huntress opens Primalist offer with strictly 1 AzmeriAre* flag");
            Check(await engine.HandleDescendancyChosen(player, Packet3A(3))
                && player.Character.DescendancyRow == 3
                && AfflictionEngine.ActiveWildwoodClassFlagCount(player) == 1,
                "0x003a row 3 activates Primalist");

            // Refusal 1: Non-empty DescendancyNodes blocks switching to Warden.
            player.Character.DescendancyNodes.Add(5024);
            Check(!await engine.OfferWildwood(player, 1)
                && player.Character.DescendancyRow == 3
                && AfflictionEngine.HasOnlyWildwoodClassFlag(player, 3),
                "Non-empty DescendancyNodes refuses switch without mutating flags");
            player.Character.DescendancyNodes.Clear();

            // Refusal 2: Equipped charm in PassiveJewels blocks switching out of Primalist.
            var charmBase = Program.Items.Find(AfflictionEngine.CharmBases[0])!;
            var equippedCharm = Game.ItemsOf(player).Add(PlayerInventories.PassiveJewels, 57, 0, ItemCatalog.Create(charmBase));
            Check(AfflictionEngine.HasEquippedCharms(player)
                && !await engine.OfferWildwood(player, 1)
                && player.Character.DescendancyRow == 3
                && AfflictionEngine.HasOnlyWildwoodClassFlag(player, 3),
                "Equipped Primalist charm refuses switch without mutating flags");
            Game.ItemsOf(player).Remove(PlayerInventories.PassiveJewels, equippedCharm.Id);
            Check(!AfflictionEngine.HasEquippedCharms(player), "Removing charm clears guard");

            // Step B: Switch Primalist -> Warden via Warden NPC Talk + 0x003a row 1.
            Check(await GameEvents.AnyNpcTalk(player, npcWarden.Key, npcWarden.Value)
                && player.Character.OfferedDescendancyRow == 1
                && AfflictionEngine.ActiveWildwoodClassFlagCount(player) == 1
                && AfflictionEngine.HasOnlyWildwoodClassFlag(player, 1)
                && AfflictionEngine.WardenFlags.All(player.Character.HasQuestFlag)
                && AfflictionEngine.PrimalistFlags.All(f => !player.Character.HasQuestFlag(f))
                && AfflictionEngine.WarlockFlags.All(f => !player.Character.HasQuestFlag(f)),
                "Switch Primalist -> Warden clears old 5 flags and sets strictly 1 AzmeriAreWarden + 4 points flags");
            Check(await engine.HandleDescendancyChosen(player, Packet3A(1))
                && player.Character.DescendancyRow == 1
                && AfflictionEngine.ActiveWildwoodClassFlagCount(player) == 1,
                "0x003a row 1 activates Warden of the Maji");

            // Step C: Switch Warden -> Warlock via VoodooShaman NPC Talk + 0x003a row 2.
            Check(await GameEvents.AnyNpcTalk(player, npcWarlock.Key, npcWarlock.Value)
                && player.Character.OfferedDescendancyRow == 2
                && AfflictionEngine.ActiveWildwoodClassFlagCount(player) == 1
                && AfflictionEngine.HasOnlyWildwoodClassFlag(player, 2)
                && AfflictionEngine.WarlockFlags.All(player.Character.HasQuestFlag)
                && AfflictionEngine.WardenFlags.All(f => !player.Character.HasQuestFlag(f))
                && AfflictionEngine.PrimalistFlags.All(f => !player.Character.HasQuestFlag(f)),
                "Switch Warden -> Warlock clears Warden 5 flags and sets strictly 1 AzmeriAreVoodooShaman + 4 points flags");
            Check(await engine.HandleDescendancyChosen(player, Packet3A(2))
                && player.Character.DescendancyRow == 2
                && AfflictionEngine.ActiveWildwoodClassFlagCount(player) == 1,
                "0x003a row 2 activates Warlock of the Mists");

            // Step D: Switch Warlock -> Primalist via Huntress NPC Talk + 0x003a row 3.
            Check(await GameEvents.AnyNpcTalk(player, npcPrim.Key, npcPrim.Value)
                && player.Character.OfferedDescendancyRow == 3
                && AfflictionEngine.ActiveWildwoodClassFlagCount(player) == 1
                && AfflictionEngine.HasOnlyWildwoodClassFlag(player, 3)
                && AfflictionEngine.PrimalistFlags.All(player.Character.HasQuestFlag)
                && AfflictionEngine.WarlockFlags.All(f => !player.Character.HasQuestFlag(f)),
                "Switch Warlock -> Primalist clears Warlock 5 flags and sets strictly 1 AzmeriArePrimalist + 4 points flags");
            Check(await engine.HandleDescendancyChosen(player, Packet3A(3))
                && player.Character.DescendancyRow == 3
                && AfflictionEngine.ActiveWildwoodClassFlagCount(player) == 1,
                "0x003a row 3 completes full Primalist -> Warden -> Warlock -> Primalist cycle");

            // ForestJournal tracks all 3 branches independently while keeping legacy Primalist storage.
            var jId = Guid.NewGuid();
            var j = new ForestJournal();
            Check(j.Update(jId, 1, true, true).Progress.Stage == 1
                && j.Update(jId, 2, true, true).Progress.Stage == 1
                && j.Update(jId, 3, true, true).Progress.Stage == 1
                && j.Update(jId, 1, true, true, 68, 100).Reward
                && j.Read(jId, 1).Stage == 2 && j.Read(jId, 2).Stage == 1 && j.Read(jId, 3).Stage == 1
                && j.Read(jId).Stage == 1,
                "ForestJournal tracks Warden, Warlock, and Primalist progress independently");

            // 5. Oath of the Maji boots movement speed fix (+30% MS when wearing active boots with 0 gems; 0-alloc when off).
            var (oathNodeId, oathBonus) = AfflictionEngine.GetOathOfTheMajiInfo();
            Check(oathNodeId == 5220 && oathBonus == 30,
                $"Oath of the Maji loaded dynamically from client.db (node={oathNodeId}, bonus={oathBonus})");

            var bootsBase = Program.Items.All.First(t => t.Supported && t.Class == "Boots");
            var gemBase = Program.Items.All.First(t => t.Supported && t.Class == "Active Skill Gem");
            var emptyBoots = ItemCatalog.Create(bootsBase) with { Sockets = [new ItemSocket(SocketColour.Green), new ItemSocket(SocketColour.Red)] };
            var gemmedBoots = ItemCatalog.Create(bootsBase) with { Sockets = [new ItemSocket(SocketColour.Green, ItemCatalog.Create(gemBase))] };

            player.Character.DescendancyRow = 1;
            player.Character.DescendancyNodes.Add(oathNodeId);
            var statSources = new Dictionary<uint, int>
            {
                [Stat.MovementVelocityPlusPct] = 10,
                [Stat.MovementVelocityPlusPctWhileNoGemsInBoots] = oathBonus,
            };

            // No boots worn -> no bonus (matches core EquipmentSlotHasNoGems).
            engine.ApplyOathOfTheMajiBootsSpeed(player, statSources);
            Check(statSources[Stat.MovementVelocityPlusPct] == 10,
                "Oath of the Maji does not grant speed when boots slot is empty (core parity)");

            // Active boots with 0 socketed gems -> adds +30% MovementVelocityPlusPct.
            var wornEmpty = Game.ItemsOf(player).Add(PlayerInventories.Boots, 0, 0, emptyBoots);
            _ = Game.ItemsOf(player).EquipmentSnapshot(); // warm snapshot cache
            engine.ApplyOathOfTheMajiBootsSpeed(player, statSources);
            Check(statSources[Stat.MovementVelocityPlusPct] == 40,
                "Oath of the Maji grants +30% movement speed with 0 gems in worn boots");

            // Active boots with a socketed gem -> bonus NOT added.
            Game.ItemsOf(player).Remove(PlayerInventories.Boots, wornEmpty.Id);
            var wornGemmed = Game.ItemsOf(player).Add(PlayerInventories.Boots, 0, 0, gemmedBoots);
            statSources[Stat.MovementVelocityPlusPct] = 10;
            engine.ApplyOathOfTheMajiBootsSpeed(player, statSources);
            Check(statSources[Stat.MovementVelocityPlusPct] == 10,
                "Oath of the Maji does not grant speed when boots have a socketed gem");
            Game.ItemsOf(player).Remove(PlayerInventories.Boots, wornGemmed.Id);

            // Re-equip empty boots and verify FixOathOfTheMajiBootsSpeed == false suppresses bonus.
            var wornEmpty2 = Game.ItemsOf(player).Add(PlayerInventories.Boots, 0, 0, emptyBoots);
            state.UpdateAffliction(allThree with { FixOathOfTheMajiBootsSpeed = false });
            engine.Apply(false);
            statSources[Stat.MovementVelocityPlusPct] = 10;
            engine.ApplyOathOfTheMajiBootsSpeed(player, statSources);
            Check(statSources[Stat.MovementVelocityPlusPct] == 10,
                "FixOathOfTheMajiBootsSpeed=false disables boots movement speed fix");

            // EnableWarden == false -> 0 bytes allocated on PlayerStatSources handler.
            state.UpdateAffliction(allThree with { EnableWarden = false });
            engine.Apply(false);
            // Warm up call once before measuring exact allocations.
            engine.ApplyOathOfTheMajiBootsSpeed(player, statSources);
            long allocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++)
                engine.ApplyOathOfTheMajiBootsSpeed(player, statSources);
            long allocAfter = GC.GetAllocatedBytesForCurrentThread();
            Check(allocAfter - allocBefore == 0 && statSources[Stat.MovementVelocityPlusPct] == 10,
                $"EnableWarden=false executes O(1) early exit with 0 bytes allocated (allocated={allocAfter - allocBefore})");
            Game.ItemsOf(player).Remove(PlayerInventories.Boots, wornEmpty2.Id);
            player.Character.DescendancyNodes.Clear();

            // 6. PatchNotes RU/EN (0 Cyrillic in EN), CountActiveEdits, RevisionHistoryService rollback, and 7075/7076 HTTP.
            var activeAllSnap = vanillaSnap with { Affliction = allThree };
            Check(RevisionHistoryService.CountActiveEdits(activeAllSnap, new AccessConfig()) == 3,
                "CountActiveEdits reflects all 3 enabled Wildwood classes");
            var pnRu = new PatchNotes(true, "Standard", 2, webRoot);
            pnRu.Build(activeAllSnap, new AccessConfig());
            var pnEn = new PatchNotes(false, "Standard", 2, webRoot);
            pnEn.Build(activeAllSnap, new AccessConfig());
            Check(pnRu.Text.Contains("Warden of the Maji", StringComparison.Ordinal)
                && pnRu.Text.Contains("Warlock of the Mists", StringComparison.Ordinal)
                && pnRu.Text.Contains("Barkskin3", StringComparison.Ordinal)
                && pnRu.Text.Contains("BloodSpells1", StringComparison.Ordinal)
                && pnEn.Text.Contains("Warden of the Maji", StringComparison.Ordinal)
                && pnEn.Text.Contains("Warlock of the Mists", StringComparison.Ordinal)
                && pnEn.Text.Contains("Barkskin3", StringComparison.Ordinal)
                && pnEn.Text.Contains("BloodSpells1", StringComparison.Ordinal)
                && !System.Text.RegularExpressions.Regex.IsMatch(pnEn.Text, @"[А-Яа-яЁё]"),
                "PatchNotes RU/EN render all 3 Wildwood classes and honest DNT note with 0 Cyrillic in EN");

            // Revision rollback check.
            var revDir = Path.Combine(Path.GetTempPath(), "bs-wildwood-rev-" + Guid.NewGuid().ToString("N"));
            try
            {
                var accessCtrl = new AccessControl(Console.WriteLine);
                var revSvc = new RevisionHistoryService(state, accessCtrl, Console.WriteLine, revDir);
                state.UpdateAffliction(stock);
                var baseRev = revSvc.RecordSnapshot("affliction", "before-all-classes");
                state.UpdateAffliction(allThree);
                Check(state.Current.Affliction.EnableWarden && state.Current.Affliction.EnableWarlock,
                    "All 3 classes saved before rollback");
                Check(revSvc.TryLoadRevision(baseRev.Id, out var loadedRev, out bool invalidRevId)
                    && !invalidRevId && loadedRev is not null,
                    "Revision snapshot loads cleanly for rollback");
                revSvc.RestoreFilesToDisk(loadedRev!, balanceOnly: true);
                Check(!state.Current.Affliction.Enabled && !state.Current.Affliction.EnableWarden && !state.Current.Affliction.EnableWarlock,
                    "Revision rollback restores stock Affliction config");
            }
            finally
            {
                if (Directory.Exists(revDir)) Directory.Delete(revDir, recursive: true);
            }

            // Portal 7076 read-only guard: POST /api/affliction/save returns 403 on portal listener, GET /api/portal/summary returns ok:true.
            if (Environment.GetEnvironmentVariable("BS_CHECK_HTTP") == "1")
            {
                state.UpdateAffliction(allThree);
                var acc = new AccessControl(Console.WriteLine);
                var statFmt = StatDescriptionFormatter.Load();
                var uBridge = new UniqueCatalogBridge(statFmt);
                var lBridge = new LootCatalogBridge(uBridge);
                var iBridge = new IdolCatalogBridge(statFmt, uBridge);
                var gBridge = new GemCatalogBridge();
                var ctor = typeof(WebEditorServer).GetConstructors().Single();
                object? Arg(System.Reflection.ParameterInfo p) => p.Name switch
                {
                    "port" => 0,
                    "modFolder" => Path.Combine(repoRoot, "Mods/Binaries/balance-studio"),
                    "state" => state,
                    "access" => acc,
                    "catalog" => gBridge,
                    "uniqueCatalog" => uBridge,
                    "idolCatalog" => iBridge,
                    "lootCatalog" => lBridge,
                    "log" => (Action<string>)Console.WriteLine,
                    _ => null,
                };
                using var webSrv = (WebEditorServer)ctor.Invoke(ctor.GetParameters().Select(Arg).ToArray());
                using var listener = new System.Net.HttpListener();
                string baseUrl = $"http://localhost:{Random.Shared.Next(30000, 48000)}/";
                listener.Prefixes.Add(baseUrl);
                listener.Start();
                using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { UseProxy = false })
                    { Timeout = TimeSpan.FromSeconds(5) };

                // Portal GET /api/portal/summary?view=compatibility returns 200 with ok:true and all 3 Wildwood class flags.
                var getTask = http.GetAsync(baseUrl + "api/portal/summary?view=compatibility");
                var getCtx = await listener.GetContextAsync().WaitAsync(http.Timeout);
                await webSrv.CheckRequest(getCtx, guest: true);
                using var getRes = await getTask;
                var getJson = JsonSerializer.Deserialize<JsonElement>(await getRes.Content.ReadAsStringAsync());
                Check((int)getRes.StatusCode == 200
                    && getJson.GetProperty("ok").GetBoolean()
                    && getJson.GetProperty("affliction").GetProperty("config").GetProperty("enableWarden").GetBoolean()
                    && getJson.GetProperty("affliction").GetProperty("config").GetProperty("enableWarlock").GetBoolean(),
                    "Portal GET /api/portal/summary exposes Wildwood classes with ok:true");

                // Portal POST /api/affliction/save returns 403.
                var postTask = http.PostAsync(baseUrl + "api/affliction/save",
                    new System.Net.Http.StringContent("""{"enabled":false}""", System.Text.Encoding.UTF8, "application/json"));
                var postCtx = await listener.GetContextAsync().WaitAsync(http.Timeout);
                await webSrv.CheckRequest(postCtx, guest: true);
                using var postRes = await postTask;
                Check((int)postRes.StatusCode == 403, "Portal 7076 rejects POST /api/affliction/save with 403");
            }
        }
        finally
        {
            engine.Dispose();
            engine.Dispose(); // idempotent Dispose
            Check(GameEventOwners.Count(owner) == 0, "WildwoodAllClasses idempotent Dispose cleans up all hooks");
            state.UpdateAffliction(prevAff);
            GameEventOwners.Release(owner, GameEventOwners.ModRank);
        }
    }

    static async Task LabEnchantOrbChecks(string repoRoot)
    {
        var state = new BalanceStudioState(Console.WriteLine);
        var prevCfg = state.Current.EffectiveLabEnchantOrb;
        const string owner = "__bs_lab_orb_check__";
        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var formatter = StatDescriptionFormatter.Load();
        var catalog = new LabEnchantCatalogBridge(formatter, Program.Items);
        var engine = new LabEnchantOrbEngine(state, catalog, Console.WriteLine);

        try
        {
            // 1. Neutral start, Vanilla reset, JSON normalization (legacy/empty/null/NaN/Inf/bounds).
            var stock = new LabEnchantOrbConfig();
            Check(!stock.Enabled && stock.IsDefault && !stock.AnyActive
                && stock.AllowHelmet && stock.AllowGloves && stock.AllowBoots && stock.AllowBelt
                && !stock.AllowCorrupted && stock.TierMode == "eternal" && stock.PreventRepeatCurrentEnchant
                && Math.Abs(stock.EquippedSkillBiasMultiplier - 1.0) < 1e-6
                && stock.DropFromLabBosses && Math.Abs(stock.LabBossDropChancePct - 100.0) < 1e-6
                && stock.DropFromLabChests && Math.Abs(stock.LabChestDropChancePct - 20.0) < 1e-6
                && Math.Abs(stock.GlobalDropChancePct) < 1e-6 && stock.AnnounceRollInChat,
                "LabEnchantOrb default config is neutral and matches spec defaults");

            var fromEmpty = LabEnchantOrbConfig.Normalize(JsonSerializer.Deserialize<LabEnchantOrbConfig>("{}"));
            var fromNull = LabEnchantOrbConfig.Normalize(null);
            Check(!fromEmpty.Enabled && fromEmpty.IsDefault && !fromNull.Enabled && fromNull.IsDefault,
                "Empty and null LabEnchantOrb JSON normalize safely to neutral defaults");

            var clamped = LabEnchantOrbConfig.Normalize(new LabEnchantOrbConfig
            {
                Enabled = true,
                TierMode = "INVALID_TIER",
                EquippedSkillBiasMultiplier = double.NaN,
                LabBossDropChancePct = 999.0,
                LabChestDropChancePct = -50.0,
                GlobalDropChancePct = double.PositiveInfinity,
            });
            Check(clamped.TierMode == "eternal"
                && Math.Abs(clamped.EquippedSkillBiasMultiplier - 1.0) < 1e-6
                && Math.Abs(clamped.LabBossDropChancePct - 100.0) < 1e-6
                && Math.Abs(clamped.LabChestDropChancePct) < 1e-6
                && Math.Abs(clamped.GlobalDropChancePct) < 1e-6,
                "LabEnchantOrb normalization filters NaN/Inf, clamps bounds, and defaults invalid TierMode");

            var clampedBiasHigh = LabEnchantOrbConfig.Normalize(new LabEnchantOrbConfig { EquippedSkillBiasMultiplier = 500.0 });
            var clampedBiasLow = LabEnchantOrbConfig.Normalize(new LabEnchantOrbConfig { EquippedSkillBiasMultiplier = 0.2 });
            Check(Math.Abs(clampedBiasHigh.EquippedSkillBiasMultiplier - 100.0) < 1e-6
                && Math.Abs(clampedBiasLow.EquippedSkillBiasMultiplier - 1.0) < 1e-6,
                "EquippedSkillBiasMultiplier clamps cleanly to [1.0, 100.0]");

            var vanillaSnap = BuiltInLeagueProfiles.Find("vanilla")!.Build();
            Check(!vanillaSnap.EffectiveLabEnchantOrb.Enabled
                && RevisionHistoryService.CountActiveEdits(vanillaSnap, new AccessConfig()) == 0
                && !StudioSubsystemState.FromSnapshot(vanillaSnap).LabEnchantOrb,
                "Vanilla profile keeps LabEnchantOrb disabled with 0 active edits");

            var pnEmptyRu = new PatchNotes(true, "Standard", 2, webRoot);
            pnEmptyRu.Build(vanillaSnap, new AccessConfig());
            Check(pnEmptyRu.Sections.Count == 0, "Neutral start produces empty PatchNotes");

            // 2. Real client.db catalog loading (4 slots x tiers + CurrencyLabyrinthEnchant base).
            Check(catalog.OrbExists && catalog.OrbBaseType is { Supported: true } && catalog.OrbTypeHash != 0
                && catalog.OrbBaseType.Id == LabEnchantCatalogBridge.OrbBaseTypeId,
                "CurrencyLabyrinthEnchant base type exists in ItemCatalog");

            var helmetAll = catalog.GetPool(LabEnchantSlot.Helmet, "all");
            var glovesAll = catalog.GetPool(LabEnchantSlot.Gloves, "all");
            var bootsAll = catalog.GetPool(LabEnchantSlot.Boots, "all");
            var beltAll = catalog.GetPool(LabEnchantSlot.Belt, "all");
            Check(helmetAll.Count >= 1200 && catalog.GetPool(LabEnchantSlot.Helmet, "merciless").Count > 500
                && catalog.GetPool(LabEnchantSlot.Helmet, "eternal").Count > 600,
                $"Helmet Lab enchant pool loaded ({helmetAll.Count})");
            Check(glovesAll.Count == 60
                && catalog.GetPool(LabEnchantSlot.Gloves, "normal").Count == 15
                && catalog.GetPool(LabEnchantSlot.Gloves, "cruel").Count == 15
                && catalog.GetPool(LabEnchantSlot.Gloves, "merciless").Count == 15
                && catalog.GetPool(LabEnchantSlot.Gloves, "eternal").Count == 15,
                $"Gloves Lab enchant pool loaded across all 4 tiers ({glovesAll.Count})");
            Check(bootsAll.Count == 48
                && catalog.GetPool(LabEnchantSlot.Boots, "cruel").Count == 16
                && catalog.GetPool(LabEnchantSlot.Boots, "merciless").Count == 16
                && catalog.GetPool(LabEnchantSlot.Boots, "eternal").Count == 16,
                $"Boots Lab enchant pool loaded across Cruel/Merciless/Eternal ({bootsAll.Count})");
            Check(beltAll.Count == 15 && catalog.GetPool(LabEnchantSlot.Belt, "eternal").Count == 15,
                $"Belt Lab enchant pool loaded at Eternal L83 ({beltAll.Count})");
            Check(catalog.SkillMatchedHelmetCount >= 900
                && catalog.All.All(e => !string.IsNullOrWhiteSpace(e.Description)),
                $"Helmet skill links ({catalog.SkillMatchedHelmetCount}) and formatted descriptions present");

            // 3. Register engine and verify 0-byte allocation hot paths when disabled and on non-target currency.
            state.SetLabEnchantOrbConfig(stock);
            engine.Register(owner);

            string chamberArea = catalog.ChamberAreaIds.FirstOrDefault() ?? "EndGame_Labyrinth_boss_1_end";
            var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
                new HashSet<string> { owner });
            var layout = new AreaLayout(1, chamberArea, 50, 50, 10, 10, (_, _) => true, []);
            var player = new Player(layout, 10, 12345) { Instance = new(), PlayerLife = 100, LeagueModule = league };
            player.Character.Account = "LabTestAcc";
            player.Character.Name = "LabTestHero";

            var orbItem = ItemCatalog.Create(catalog.OrbBaseType!) with { StackSize = 5 };
            var chaosType = Program.Items.Find("Metadata/Items/Currency/CurrencyRerollRare")!;
            var chaosItem = ItemCatalog.Create(chaosType);
            var helmetType = Program.Items.All.First(t => t.Supported && !t.Unmodifiable && t.Class == "Helmet");
            var glovesType = Program.Items.All.First(t => t.Supported && !t.Unmodifiable && t.Class == "Gloves");
            var bootsType = Program.Items.All.First(t => t.Supported && !t.Unmodifiable && t.Class == "Boots");
            var beltType = Program.Items.All.First(t => t.Supported && !t.Unmodifiable && t.Class == "Belt");
            var ringType = Program.Items.All.First(t => t.Supported && !t.Unmodifiable && t.Class == "Ring");
            var weaponType = Program.Items.All.First(t => t.Supported && !t.Unmodifiable && t.Class == "One Hand Sword");

            var helmetItem = ItemCatalog.Create(helmetType);
            var useCtxOff = new CurrencyUseContext(player, orbItem, helmetItem, new Random(1), preview: true);
            var mirrorCtxOff = new CurrencyUseContext(player, orbItem, helmetItem with { Mirrored = true }, new Random(1), preview: true);
            var izaroInfo = new MonsterInfo(IzaroFights.Varieties[0], "Izaro", 83, MonsterRarity.Unique, 10, 10) { ObjectId = 7001 };
            var dropRollOff = new DropRoll(player, izaroInfo);
            var chestDropsList = new List<ItemDrops.Drop>();

            // Warmup JIT
            _ = engine.OnCurrencyUse(useCtxOff);
            _ = engine.OnMirroredCurrencyUse(mirrorCtxOff);
            engine.OnDrops(dropRollOff);
            engine.OnChestDrops(player, "chest", "Metadata/Chests/Labyrinth/LabyrinthCurrency1", chestDropsList);

            long allocBeforeOff = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++)
            {
                _ = engine.OnCurrencyUse(useCtxOff);
                _ = engine.OnMirroredCurrencyUse(mirrorCtxOff);
                engine.OnDrops(dropRollOff);
                engine.OnChestDrops(player, "chest", "Metadata/Chests/Labyrinth/LabyrinthCurrency1", chestDropsList);
            }
            long allocAfterOff = GC.GetAllocatedBytesForCurrentThread();
            Check(allocAfterOff - allocBeforeOff == 0 && useCtxOff.Result is null && chestDropsList.Count == 0,
                $"Disabled LabEnchantOrb hooks allocate 0 bytes (allocated={allocAfterOff - allocBeforeOff})");

            // Enabled, non-target currency (Chaos Orb) -> 0 bytes allocated on CurrencyUse and MirroredCurrencyUse.
            var enabledCfg = new LabEnchantOrbConfig
            {
                Enabled = true,
                AllowHelmet = true,
                AllowGloves = true,
                AllowBoots = true,
                AllowBelt = true,
                AllowCorrupted = false,
                TierMode = "eternal",
                PreventRepeatCurrentEnchant = true,
                EquippedSkillBiasMultiplier = 1.0,
                DropFromLabBosses = true,
                LabBossDropChancePct = 100.0,
                DropFromLabChests = true,
                LabChestDropChancePct = 100.0,
                GlobalDropChancePct = 0.0,
                AnnounceRollInChat = false,
            };
            state.SetLabEnchantOrbConfig(enabledCfg);
            var nonTargetCtx = new CurrencyUseContext(player, chaosItem, helmetItem, new Random(2), preview: true);
            var nonTargetMirrorCtx = new CurrencyUseContext(player, chaosItem, helmetItem with { Mirrored = true }, new Random(2), preview: true);
            _ = engine.OnCurrencyUse(nonTargetCtx);
            _ = engine.OnMirroredCurrencyUse(nonTargetMirrorCtx);
            long allocBeforeOther = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++)
            {
                _ = engine.OnCurrencyUse(nonTargetCtx);
                _ = engine.OnMirroredCurrencyUse(nonTargetMirrorCtx);
            }
            long allocAfterOther = GC.GetAllocatedBytesForCurrentThread();
            Check(allocAfterOther - allocBeforeOther == 0 && nonTargetCtx.Result is null && nonTargetMirrorCtx.Refusal is null,
                $"Non-target currency on CurrencyUse allocates 0 bytes (allocated={allocAfterOther - allocBeforeOther})");

            // 4. Applying orb on real items across all 4 slots + stack consumption + RefusedOnWorn + preservation + PreventRepeat.
            Check(Game.RefusedOnWorn(player, orbItem, new ItemMoves.Spot(null, PlayerInventories.Helmet, 1))
                && !Game.RefusedOnWorn(player, orbItem, new ItemMoves.Spot(null, PlayerInventories.MainInventory, 1)),
                "RefusedOnWorn blocks CurrencyLabyrinthEnchant on worn gear and allows inventory/stash");

            var inv = Game.ItemsOf(player);
            var orbStack = inv.Add(PlayerInventories.MainInventory, 0, 0, orbItem);
            Check(orbStack.Item.StackSize == 5, "Initial orb stack has 5 orbs");

            var sampleImplicitMod = Program.Items.Mods.All.First(m => m.GenerationType == 3 && m.Stats.Count > 0).Roll(ModSection.Implicit, new Random(10));
            var sampleExplicitMod = Program.Items.Mods.All.First(m => m.GenerationType == 1 && m.Stats.Count > 0).Roll(ModSection.Explicit, new Random(11));
            var sampleNonLabEnchant = Program.Items.Mods.All.First(m => m.GenerationType == 19 && m.Stats.Count > 0).Roll(ModSection.Enchant, new Random(12));

            foreach (var (slotBase, expectedSlot) in new[]
            {
                (helmetType, LabEnchantSlot.Helmet),
                (glovesType, LabEnchantSlot.Gloves),
                (bootsType, LabEnchantSlot.Boots),
                (beltType, LabEnchantSlot.Belt),
            })
            {
                var target = ItemCatalog.Create(slotBase) with
                {
                    Quality = 17,
                    Sockets = [new ItemSocket(SocketColour.Red), new ItemSocket(SocketColour.Green)],
                    Mods = [sampleNonLabEnchant, sampleImplicitMod, sampleExplicitMod],
                };
                var ctx = new CurrencyUseContext(player, orbStack.Item, target, new Random(100 + (int)expectedSlot), preview: true);
                bool claimed = await GameEvents.RunCurrencyUse(ctx);
                Check(claimed && ctx.Result is not null && ctx.Refusal is null,
                    $"CurrencyUse applies Lab enchant to {expectedSlot}");

                var result1 = ctx.Result!;
                var labEnchants1 = result1.Mods.Where(m => m.Section == ModSection.Enchant && catalog.IsLabyrinthEnchantHash(m.Hash)).ToList();
                Check(labEnchants1.Count == 1
                    && catalog.ByHash(labEnchants1[0].Hash)?.Slot == expectedSlot
                    && result1.Mods.Any(m => m.Section == ModSection.Implicit && m.Hash == sampleImplicitMod.Hash)
                    && result1.Mods.Any(m => m.Section == ModSection.Explicit && m.Hash == sampleExplicitMod.Hash)
                    && result1.Mods.Any(m => m.Section == ModSection.Enchant && m.Hash == sampleNonLabEnchant.Hash)
                    && result1.Quality == 17 && result1.Sockets.Count == 2,
                    $"{expectedSlot} receives 1 valid Lab enchant while preserving implicit, explicit, non-Lab enchant, sockets, and quality");

                // Re-apply orb on already enchanted item -> replaces old Lab enchant (still strictly 1) and does not repeat.
                var ctx2 = new CurrencyUseContext(player, orbStack.Item, result1, new Random(200 + (int)expectedSlot), preview: true);
                bool claimed2 = await GameEvents.RunCurrencyUse(ctx2);
                Check(claimed2 && ctx2.Result is not null, $"Re-applying orb on {expectedSlot} succeeds");
                var labEnchants2 = ctx2.Result!.Mods.Where(m => m.Section == ModSection.Enchant && catalog.IsLabyrinthEnchantHash(m.Hash)).ToList();
                Check(labEnchants2.Count == 1 && labEnchants2[0].Hash != labEnchants1[0].Hash,
                    $"{expectedSlot} re-enchant replaces old Lab enchant without duplicating or repeating");
            }

            // Stack consumption of 1 orb from inventory stack.
            var consumed = inv.ConsumeOne(PlayerInventories.MainInventory, orbStack.Id);
            Check(consumed is { Left.Item.StackSize: 4 }, "Consuming 1 orb decrements stack from 5 to 4");
            inv.Remove(PlayerInventories.MainInventory, orbStack.Id);

            // 5. Refusals: wrong slots (Ring, Sword), disabled slot, Mirrored, Corrupted off/on.
            var ringCtx = new CurrencyUseContext(player, orbItem, ItemCatalog.Create(ringType), new Random(301), preview: true);
            Check(await GameEvents.RunCurrencyUse(ringCtx) && ringCtx.Result is null && ringCtx.Refusal == "wrong_slot",
                "Ring is refused without applying enchant");

            var swordCtx = new CurrencyUseContext(player, orbItem, ItemCatalog.Create(weaponType), new Random(302), preview: true);
            Check(await GameEvents.RunCurrencyUse(swordCtx) && swordCtx.Result is null && swordCtx.Refusal == "wrong_slot",
                "Weapon is refused without applying enchant");

            state.SetLabEnchantOrbConfig(enabledCfg with { AllowBelt = false });
            var beltDisCtx = new CurrencyUseContext(player, orbItem, ItemCatalog.Create(beltType), new Random(303), preview: true);
            Check(await GameEvents.RunCurrencyUse(beltDisCtx) && beltDisCtx.Result is null && beltDisCtx.Refusal == "slot_disabled",
                "Disabled slot (AllowBelt=false) refuses Belt");

            var mirroredCtx = new CurrencyUseContext(player, orbItem, ItemCatalog.Create(helmetType) with { Mirrored = true }, new Random(304), preview: true);
            Check(await GameEvents.RunMirroredCurrencyUse(mirroredCtx) && mirroredCtx.Result is null
                && mirroredCtx.Refusal == "mirrored" && mirroredCtx.ErrorCode == InstanceItems.ItemErrorItemMirrored,
                "Mirrored item is always refused via MirroredCurrencyUse");

            state.SetLabEnchantOrbConfig(enabledCfg with { AllowCorrupted = false });
            var corruptOffCtx = new CurrencyUseContext(player, orbItem, ItemCatalog.Create(helmetType) with { Corrupted = true }, new Random(305), preview: true);
            Check(await GameEvents.RunCurrencyUse(corruptOffCtx) && corruptOffCtx.Result is null
                && corruptOffCtx.Refusal == "corrupted" && corruptOffCtx.ErrorCode == InstanceItems.ItemErrorTargetCorrupted,
                "Corrupted item refused when AllowCorrupted == false");

            state.SetLabEnchantOrbConfig(enabledCfg with { AllowCorrupted = true });
            var corruptOnCtx = new CurrencyUseContext(player, orbItem, ItemCatalog.Create(helmetType) with { Corrupted = true }, new Random(306), preview: true);
            Check(await GameEvents.RunCurrencyUse(corruptOnCtx) && corruptOnCtx.Result is { Corrupted: true },
                "Corrupted item allowed when AllowCorrupted == true and remains Corrupted");
            Check(!engine.TryApplyEnchant(Program.Items, ItemCatalog.Create(helmetType) with { Mirrored = true },
                enabledCfg with { AllowCorrupted = true }, new Random(307)).Ok,
                "Mirrored item stays refused even when AllowCorrupted == true");

            // 6. Statistical check of EquippedSkillBiasMultiplier (1x vs 50x with socketed Arc gem).
            var arcGem = Program.Items.FindGem("Arc") ?? Program.Items.FindGem("Ball Lightning") ?? Program.Items.FindGem("Fireball");
            Check(arcGem is not null, "Found real active skill gem for EquippedSkillBiasMultiplier test");
            var bodyType = Program.Items.All.First(t => t.Supported && t.Class == "Body Armour");
            var wornBody = inv.Add(PlayerInventories.BodyArmour, 0, 0, ItemCatalog.Create(bodyType) with
            {
                Sockets = [new ItemSocket(SocketColour.Blue, ItemCatalog.Create(arcGem!.Value.Type))],
            });
            var equippedKeys = engine.CollectEquippedSkillKeys(player, Program.Items);
            Check(equippedKeys.Count > 0, "CollectEquippedSkillKeys extracts keys from socketed active gem");

            var baseHelmet = ItemCatalog.Create(helmetType);
            int hitsBase = 0, hitsBiased = 0;
            const int trials = 800;
            var rngBase = new Random(4201);
            var rngBias = new Random(4201);
            var cfgBase = enabledCfg with { EquippedSkillBiasMultiplier = 1.0 };
            var cfgBias = enabledCfg with { EquippedSkillBiasMultiplier = 50.0 };
            for (int i = 0; i < trials; i++)
            {
                var r1 = engine.TryApplyEnchant(Program.Items, baseHelmet, cfgBase, rngBase, equippedKeys);
                if (r1.Chosen is not null && r1.Chosen.SkillKeys.Any(equippedKeys.Contains)) hitsBase++;
                var r2 = engine.TryApplyEnchant(Program.Items, baseHelmet, cfgBias, rngBias, equippedKeys);
                if (r2.Chosen is not null && r2.Chosen.SkillKeys.Any(equippedKeys.Contains)) hitsBiased++;
            }
            Check(hitsBiased > hitsBase * 5 && hitsBiased >= 40,
                $"EquippedSkillBiasMultiplier=50x significantly increases matching helmet enchants (base={hitsBase}/{trials}, biased={hitsBiased}/{trials})");
            inv.Remove(PlayerInventories.BodyArmour, wornBody.Id);

            // 7. Boss / Chest drops + award:false preview guard + Warcry corpse-loot dedup.
            state.SetLabEnchantOrbConfig(enabledCfg with { DropFromLabBosses = true, LabBossDropChancePct = 100.0, DropFromLabChests = true, LabChestDropChancePct = 100.0 });
            var izaroFinalRoll = GameEvents.RunDrops(player, izaroInfo);
            Check(izaroFinalRoll is not null, "GameEvents.RunDrops returns DropRoll for final Izaro");
            var previewDrops = new List<ItemDrops.Drop>();
            izaroFinalRoll!.ApplyTransforms(previewDrops);
            Check(previewDrops.Count == 0, "Izaro orb drop does NOT trigger on award:false preview (AddTransform only)");

            var placedDrops1 = new List<ItemDrops.Drop>();
            izaroFinalRoll!.ApplyPlacing(placedDrops1);
            Check(placedDrops1.Count == 1 && placedDrops1[0].Item.TypeHash == catalog.OrbTypeHash,
                "Final Izaro drops CurrencyLabyrinthEnchant in AddPlacing");

            // Warcry corpse-loot replay with same ObjectId on same Instance -> dedup blocks second orb!
            var izaroReplayRoll = GameEvents.RunDrops(player, izaroInfo);
            var placedDrops2 = new List<ItemDrops.Drop>();
            izaroReplayRoll!.ApplyPlacing(placedDrops2);
            Check(placedDrops2.Count == 0, "Warcry corpse-loot replay with same ObjectId is deduplicated");

            // Non-chamber area Izaro -> does not drop.
            var midLabLayout = new AreaLayout(2, "EndGame_Labyrinth_boss_1", 50, 50, 10, 10, (_, _) => true, []);
            var midPlayer = new Player(midLabLayout, 11, 12346) { Instance = new(), PlayerLife = 100, LeagueModule = league };
            var midRoll = GameEvents.RunDrops(midPlayer, izaroInfo with { ObjectId = 7002 });
            var midDrops = new List<ItemDrops.Drop>();
            midRoll?.ApplyPlacing(midDrops);
            Check(midDrops.Count == 0, "Non-final Izaro phase does not drop Lab Enchant Orb");

            // Labyrinth chest drop + no double drop if already present.
            var labChestDrops = new List<ItemDrops.Drop>();
            GameEvents.RunChestDrops(player, "chest", "Metadata/Chests/Labyrinth/LabyrinthCurrency1", labChestDrops);
            Check(labChestDrops.Count == 1 && labChestDrops[0].Item.TypeHash == catalog.OrbTypeHash,
                "Lab chest drops CurrencyLabyrinthEnchant at 100%");
            GameEvents.RunChestDrops(player, "chest", "Metadata/Chests/Labyrinth/LabyrinthCurrency1", labChestDrops);
            Check(labChestDrops.Count == 1, "Lab chest hook does not duplicate orb already present in drops");

            Check(!DropPoolOverlays.Default.Snapshot.Any(e => e.Owner == owner && e.Entry.ItemId == LabEnchantCatalogBridge.OrbBaseTypeId),
                "ChestDrops owns the only orb roll including chamber chests");

            // 8. PatchNotes RU/EN (0 Cyrillic in EN), CountActiveEdits, StudioSubsystemState, Revision rollback.
            var labRules = new ModerationStore(Console.WriteLine, "data/mods/lab-check.json");
            engine.Moderation = labRules;
            labRules.UpsertShadowBan(player.Character.Account!, 0, 1, 1, 1, false, false, "test", null);
            labChestDrops.Clear();
            GameEvents.RunChestDrops(player, "chest", "Metadata/Chests/Labyrinth/LabyrinthCurrency1", labChestDrops);
            Check(labChestDrops.Count == 0, "Zero quantity excludes guaranteed Lab Orb");
            engine.Moderation = null;
            var activeSnap = vanillaSnap with { LabEnchantOrb = enabledCfg with { AllowCorrupted = true, EquippedSkillBiasMultiplier = 10.0, GlobalDropChancePct = 2.5 } };
            Check(RevisionHistoryService.CountActiveEdits(activeSnap, new AccessConfig()) == 1
                && StudioSubsystemState.FromSnapshot(activeSnap).LabEnchantOrb
                && StudioSubsystemState.FromSnapshot(activeSnap).IsActive("labEnchantOrb"),
                "CountActiveEdits and StudioSubsystemState reflect active LabEnchantOrb");

            var pnRu = new PatchNotes(true, "Standard", 2, webRoot);
            pnRu.Build(activeSnap, new AccessConfig());
            var pnEn = new PatchNotes(false, "Standard", 2, webRoot);
            pnEn.Build(activeSnap, new AccessConfig());
            Check(pnRu.Text.Contains("Сфера энчанта Лабиринта", StringComparison.Ordinal)
                && pnEn.Text.Contains("Labyrinth Enchant Orb", StringComparison.Ordinal)
                && !System.Text.RegularExpressions.Regex.IsMatch(pnEn.Text, @"[А-Яа-яЁё]"),
                "PatchNotes RU/EN describe LabEnchantOrb with 0 Cyrillic in EN");

            var revDir = Path.Combine(Path.GetTempPath(), "bs-laborb-rev-" + Guid.NewGuid().ToString("N"));
            try
            {
                var accessCtrl = new AccessControl(Console.WriteLine);
                var revSvc = new RevisionHistoryService(state, accessCtrl, Console.WriteLine, revDir);
                state.SetLabEnchantOrbConfig(stock);
                var baseRev = revSvc.RecordSnapshot("laborb", "before-enable");
                state.SetLabEnchantOrbConfig(enabledCfg);
                Check(state.Current.EffectiveLabEnchantOrb.Enabled, "LabEnchantOrb enabled before revision rollback");
                Check(revSvc.TryLoadRevision(baseRev.Id, out var loadedRev, out bool invalidId) && !invalidId && loadedRev is not null,
                    "LabEnchantOrb revision loads cleanly");
                revSvc.RestoreFilesToDisk(loadedRev!, balanceOnly: true);
                Check(!state.Current.EffectiveLabEnchantOrb.Enabled, "Revision rollback restores disabled LabEnchantOrb");
            }
            finally
            {
                if (Directory.Exists(revDir)) Directory.Delete(revDir, recursive: true);
            }

            // 9. HTTP API checks (7075 + 7076).
            if (Environment.GetEnvironmentVariable("BS_CHECK_HTTP") == "1")
            {
                var acc = new AccessControl(Console.WriteLine);
                var uBridge = new UniqueCatalogBridge(formatter);
                var lBridge = new LootCatalogBridge(uBridge);
                var iBridge = new IdolCatalogBridge(formatter, uBridge);
                var gBridge = new GemCatalogBridge();
                var gambaBridge = new GambaCatalogBridge(lBridge);
                var modBridge = new ModCatalogBridge(formatter, Console.WriteLine);
                var ctor = typeof(WebEditorServer).GetConstructors().Single();
                object? Arg(System.Reflection.ParameterInfo p) => p.Name switch
                {
                    "port" => 0,
                    "modFolder" => Path.Combine(repoRoot, "Mods/Binaries/balance-studio"),
                    "state" => state,
                    "access" => acc,
                    "catalog" => gBridge,
                    "uniqueCatalog" => uBridge,
                    "idolCatalog" => iBridge,
                    "lootCatalog" => lBridge,
                    "gambaCatalog" => gambaBridge,
                    "modBridge" => modBridge,
                    "labEnchantCatalog" => catalog,
                    "labEnchantOrb" => engine,
                    "log" => (Action<string>)Console.WriteLine,
                    _ => null,
                };
                using var webSrv = (WebEditorServer)ctor.Invoke(ctor.GetParameters().Select(Arg).ToArray());
                using var listener = new System.Net.HttpListener();
                string baseUrl = $"http://localhost:{Random.Shared.Next(30000, 48000)}/";
                listener.Prefixes.Add(baseUrl);
                listener.Start();
                using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { UseProxy = false })
                    { Timeout = TimeSpan.FromSeconds(5) };

                async Task<(int Status, JsonElement Json)> SendAsync(HttpMethod method, string rel, bool guest, string? body = null)
                {
                    using var req = new HttpRequestMessage(method, baseUrl + rel.TrimStart('/'));
                    if (body is not null)
                        req.Content = new System.Net.Http.StringContent(body, System.Text.Encoding.UTF8, "application/json");
                    var respTask = http.SendAsync(req);
                    var ctx = await listener.GetContextAsync().WaitAsync(http.Timeout);
                    await webSrv.CheckRequest(ctx, guest);
                    using var resp = await respTask;
                    string text = await resp.Content.ReadAsStringAsync();
                    return ((int)resp.StatusCode, JsonSerializer.Deserialize<JsonElement>(text));
                }

                var (st1, j1) = await SendAsync(HttpMethod.Get, "/api/crafting/lab-orb/config", guest: false);
                Check(st1 == 200 && j1.GetProperty("ok").GetBoolean()
                    && j1.GetProperty("catalog").GetProperty("baseTypeExists").GetBoolean()
                    && j1.GetProperty("catalog").GetProperty("totalEnchants").GetInt32() >= 1400,
                    "Admin GET /api/crafting/lab-orb/config returns 200 ok:true with real catalog stats");

                var (st1g, j1g) = await SendAsync(HttpMethod.Get, "/api/crafting/lab-orb/config", guest: true);
                Check(st1g == 200 && j1g.GetProperty("ok").GetBoolean(),
                    "Portal 7076 GET /api/crafting/lab-orb/config returns 200 ok:true");

                var (stPool, jPool) = await SendAsync(HttpMethod.Get, "/api/crafting/lab-orb/pool?slot=helmet&tier=eternal&q=Ball", guest: false);
                Check(stPool == 200 && jPool.GetProperty("ok").GetBoolean() && jPool.GetProperty("total").GetInt32() > 0,
                    "Admin GET /api/crafting/lab-orb/pool returns filtered helmet enchants");

                var (stPoolG, jPoolG) = await SendAsync(HttpMethod.Get, "/api/crafting/lab-orb/pool?slot=belt&tier=eternal", guest: true);
                Check(stPoolG == 200 && jPoolG.GetProperty("ok").GetBoolean() && jPoolG.GetProperty("total").GetInt32() == 15,
                    "Portal 7076 GET /api/crafting/lab-orb/pool returns 15 belt enchants");

                var (stPost, jPost) = await SendAsync(HttpMethod.Post, "/api/crafting/lab-orb/config", guest: false,
                    """{"enabled":true,"allowHelmet":true,"allowGloves":true,"allowBoots":true,"allowBelt":true,"allowCorrupted":true,"tierMode":"eternal","equippedSkillBiasMultiplier":12.5,"dropFromLabBosses":true,"labBossDropChancePct":80,"dropFromLabChests":true,"labChestDropChancePct":25,"globalDropChancePct":1.5,"announceRollInChat":true}""");
                Check(stPost == 200 && jPost.GetProperty("ok").GetBoolean()
                    && jPost.GetProperty("config").GetProperty("enabled").GetBoolean()
                    && jPost.GetProperty("config").GetProperty("allowCorrupted").GetBoolean()
                    && Math.Abs(jPost.GetProperty("config").GetProperty("equippedSkillBiasMultiplier").GetDouble() - 12.5) < 1e-6,
                    "Admin POST /api/crafting/lab-orb/config saves and returns normalized config");

                var (stPostG, _) = await SendAsync(HttpMethod.Post, "/api/crafting/lab-orb/config", guest: true, """{"enabled":false}""");
                Check(stPostG == 403, "Portal 7076 rejects POST /api/crafting/lab-orb/config with 403");

                var (stResetG, _) = await SendAsync(HttpMethod.Post, "/api/crafting/lab-orb/reset", guest: true);
                Check(stResetG == 403, "Portal 7076 rejects POST /api/crafting/lab-orb/reset with 403");

                var (stReset, jReset) = await SendAsync(HttpMethod.Post, "/api/crafting/lab-orb/reset", guest: false);
                Check(stReset == 200 && jReset.GetProperty("ok").GetBoolean()
                    && !jReset.GetProperty("config").GetProperty("enabled").GetBoolean(),
                    "Admin POST /api/crafting/lab-orb/reset resets LabEnchantOrb to neutral off");
            }
        }
        finally
        {
            engine.Dispose();
            engine.Dispose(); // idempotent Dispose
            Check(GameEventOwners.Count(owner) == 0
                && !DropPoolOverlays.Default.Snapshot.Any(e => e.Owner == owner),
                "LabEnchantOrb idempotent Dispose cleans up all event subscriptions and drop overlays");
            state.SetLabEnchantOrbConfig(prevCfg);
            GameEventOwners.Release(owner, GameEventOwners.ModRank);
        }
    }

    static async Task CadiroFatedChecks(string repoRoot)
    {
        var state = new BalanceStudioState(Console.WriteLine);
        var prevCfg = state.Current.EffectiveCadiroFated;
        var formatter = StatDescriptionFormatter.Load();
        var uBridge = new UniqueCatalogBridge(formatter);
        var lBridge = new LootCatalogBridge(uBridge);
        var uniqueCatalog = new UniqueCatalog(Program.Items);
        var catalog = new CadiroFatedCatalogBridge(lBridge, Program.Items, uniqueCatalog);
        var engine = new CadiroFatedEngine(state, catalog, Console.WriteLine);
        const string owner = "studio-check-cadiro-fated";

        try
        {
            // 1. Neutral defaults, null/empty JSON, NaN/Inf clamping, Vanilla profile reset.
            var stock = new CadiroFatedConfig();
            Check(!stock.CadiroEnabled && !stock.FatedUniquesEnabled && stock.IsDefault && !stock.HasGameplayEffect
                && Math.Abs(stock.MapSpawnChancePct - 25.0) < 1e-6 && stock.OffersPerSpawn == 1
                && stock.SpawnGuards && !stock.PerandusGoldChestsEnabled && stock.GoldChestsMin == 1 && stock.GoldChestsMax == 3
                && Math.Abs(stock.GoldChestDropMultiplier - 1.0) < 1e-6 && Math.Abs(stock.PriceMultiplier - 1.0) < 1e-6,
                "CadiroFatedConfig neutral defaults match specification");

            var fromEmpty = CadiroFatedConfig.Normalize(JsonSerializer.Deserialize<CadiroFatedConfig>("{}"));
            var fromNull = CadiroFatedConfig.Normalize(null);
            Check(!fromEmpty.CadiroEnabled && !fromEmpty.FatedUniquesEnabled && fromEmpty.IsDefault
                && !fromNull.CadiroEnabled && !fromNull.FatedUniquesEnabled && fromNull.IsDefault,
                "Empty and null CadiroFated JSON normalize cleanly to neutral defaults");

            var clamped = CadiroFatedConfig.Normalize(new CadiroFatedConfig
            {
                CadiroEnabled = true,
                FatedUniquesEnabled = true,
                MapSpawnChancePct = double.NaN,
                OffersPerSpawn = 99,
                GoldChestsMin = 4,
                GoldChestsMax = 1,
                GoldChestDropMultiplier = double.PositiveInfinity,
                PriceMultiplier = -5.0,
                CategoryWeightFated = double.NegativeInfinity,
                CategoryWeightRegularUnique = 99_999.0,
                CategoryWeightCurrency = -10.0,
                TierWeights = new Dictionary<string, double> { ["t0"] = double.NaN, ["T1"] = 50_000.0, ["bad"] = 10.0 },
                TierGoldPrices = new Dictionary<string, int> { ["T0"] = 999_999_999, ["T5"] = -100 },
                FatedItemOverrides = new Dictionary<string, FatedItemRule>
                {
                    ["asenaths-chant"] = new FatedItemRule { Weight = double.NaN, GoldPrice = -50 },
                    ["kaoms-way"] = new FatedItemRule { Weight = 50_000, GoldPrice = 999_999_999 },
                },
            });
            Check(Math.Abs(clamped.MapSpawnChancePct - 25.0) < 1e-6
                && clamped.OffersPerSpawn == 3
                && clamped.GoldChestsMin == 1 && clamped.GoldChestsMax == 4
                && Math.Abs(clamped.GoldChestDropMultiplier - 1.0) < 1e-6
                && Math.Abs(clamped.PriceMultiplier - CadiroFatedConfig.MinPriceMultiplier) < 1e-6
                && Math.Abs(clamped.CategoryWeightFated - 35.0) < 1e-6
                && Math.Abs(clamped.CategoryWeightRegularUnique - CadiroFatedConfig.MaxWeight) < 1e-6
                && Math.Abs(clamped.CategoryWeightCurrency) < 1e-6
                && Math.Abs(clamped.GetTierWeight("T0") - CadiroFatedConfig.DefaultTierWeights["T0"]) < 1e-6
                && Math.Abs(clamped.GetTierWeight("T1") - CadiroFatedConfig.MaxWeight) < 1e-6
                && clamped.GetTierGoldPrice("T0") == CadiroFatedConfig.MaxGoldPrice
                && clamped.GetTierGoldPrice("T5") == 0
                && Math.Abs(clamped.FatedItemOverrides["asenaths-chant"].Weight - 100.0) < 1e-6
                && clamped.FatedItemOverrides["asenaths-chant"].GoldPrice == 0
                && Math.Abs(clamped.FatedItemOverrides["kaoms-way"].Weight - CadiroFatedConfig.MaxWeight) < 1e-6
                && clamped.FatedItemOverrides["kaoms-way"].GoldPrice == CadiroFatedConfig.MaxGoldPrice,
                "CadiroFatedConfig normalization filters NaN/Inf, orders bounds, and clamps all fields");

            var vanillaSnap = BuiltInLeagueProfiles.Find("vanilla")!.Build();
            Check(!vanillaSnap.EffectiveCadiroFated.CadiroEnabled && !vanillaSnap.EffectiveCadiroFated.FatedUniquesEnabled,
                "Vanilla profile resets both CadiroEnabled and FatedUniquesEnabled to false");

            // 2. Real catalog validation against live client.db & world.db.
            Check(catalog.CadiroNpcAvailable, "Cadiro Perandus NPC exists in client.db");
            Check(catalog.GoldCurrencyAvailable && catalog.GoldTypeHash != 0, "Regular 3.29 Gold currency exists in ItemCatalog");
            Check(catalog.FatedUniques.Count >= 47, $"Catalog loaded {catalog.FatedUniques.Count} valid retired Fated Uniques (>= 47)");
            Check(catalog.GuardMonsterIds.Count > 0, $"Catalog loaded {catalog.GuardMonsterIds.Count} real Perandus guard monster varieties");
            Check(catalog.GoldChestIds.Count > 0, $"Catalog loaded {catalog.GoldChestIds.Count} real serializable proxy chest types");
            Check(catalog.CurrencyOffers.Count >= 10, $"Catalog loaded {catalog.CurrencyOffers.Count} real currency offer entries");
            var tierCounts = catalog.RegularTierCounts();
            Check(tierCounts.Values.Sum() >= 100, $"Catalog loaded {tierCounts.Values.Sum()} regular world-drop uniques across T0-T5");

            // Verify every Fated Unique actually materializes with non-empty modifiers.
            var matRng = new Random(7711);
            int brokenFated = 0;
            foreach (var entry in catalog.FatedUniques)
            {
                var item = uniqueCatalog.Create(entry.Definition, matRng);
                if (item is null || item.Rarity != ItemRarity.Unique || item.Mods.Count == 0)
                    brokenFated++;
            }
            Check(brokenFated == 0, "100% of catalog Fated Uniques materialize into valid Items with non-empty mods");

            // 3. Map eligibility filtering.
            Check(CadiroFatedEngine.IsEligibleMapAreaId("MapWorldsStrand", true), "Standard Atlas map is eligible for Cadiro");
            Check(!CadiroFatedEngine.IsEligibleMapAreaId("1_1_town", false), "Town area is excluded");
            Check(!CadiroFatedEngine.IsEligibleMapAreaId("HideoutCoastal", true), "Hideout is excluded");
            Check(!CadiroFatedEngine.IsEligibleMapAreaId("MapWorldsShapersRealm", true), "Shaper arena is excluded");
            Check(!CadiroFatedEngine.IsEligibleMapAreaId("MapWorldsElderArena", true), "Elder arena is excluded");
            Check(!CadiroFatedEngine.IsEligibleMapAreaId("MapWorldsMavenArena", true), "Maven arena is excluded");
            Check(!CadiroFatedEngine.IsEligibleMapAreaId("MapAtlasEncounter_Perandus", true), "Atlas Perandus anomaly is excluded");
            Check(!CadiroFatedEngine.IsEligibleMapAreaId("EndGame_Labyrinth_boss_3", true), "Labyrinth is excluded");

            // 4. Independent toggles + zero-alloc early exit when CadiroEnabled == false (even if FatedUniquesEnabled == true).
            engine.Register(owner);
            state.SetCadiroFatedConfig(new CadiroFatedConfig { CadiroEnabled = false, FatedUniquesEnabled = true });
            var mapLayout = new AreaLayout(1, "MapWorldsStrand", 80, 80, 10, 10, (_, _) => true, []);
            var dummyPlayer = new Player(mapLayout, 10, 99100) { Instance = new(), PlayerLife = 100 };
            var dummyArea = new AreaPopulated(dummyPlayer, 80, 555123, []);
            var dummyNpc = new SpawnedNpc(Game.Npcs.Find(CadiroFatedCatalogBridge.CadiroNpcId)!, 12, 12);
            var dummyUse = new InstanceTransfer.UseSkillOnObject(1234, 0x0266, 1, 0x0408);

            // Warm up once, then assert 0-byte allocation on disabled hot paths.
            byte[] dummyBuyBytes = [0x00, 0x88];
            _ = engine.OnAreaPopulated(dummyArea);
            _ = engine.OnNpcTalk(dummyPlayer, 1, dummyNpc);
            _ = engine.OnBuyPacket(dummyPlayer, dummyBuyBytes);
            _ = engine.OnObjectUse(dummyPlayer, dummyUse, 0.0);

            long allocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++)
            {
                Check(engine.OnAreaPopulated(dummyArea).IsCompletedSuccessfully, "Disabled OnAreaPopulated returns completed task");
                Check(!engine.OnNpcTalk(dummyPlayer, 1, dummyNpc).Result, "Disabled OnNpcTalk returns false");
                Check(!engine.OnBuyPacket(dummyPlayer, dummyBuyBytes).Result, "Disabled OnBuyPacket returns false");
                Check(!engine.OnObjectUse(dummyPlayer, dummyUse, 0.0).Result, "Disabled OnObjectUse returns false");
            }
            long allocAfter = GC.GetAllocatedBytesForCurrentThread();
            Check(allocAfter == allocBefore, $"Zero-alloc disabled hot paths when CadiroEnabled=false even with FatedUniquesEnabled=true (alloc={allocAfter - allocBefore})");

            // 5. Offer generation, category weight redistribution, Fated weight=0 exclusion, PriceMultiplier, and no duplicates.
            var cadiroOnlyCfg = new CadiroFatedConfig
            {
                CadiroEnabled = true,
                FatedUniquesEnabled = false,
                OffersPerSpawn = 3,
                CategoryWeightFated = 90.0,
                CategoryWeightRegularUnique = 50.0,
                CategoryWeightCurrency = 50.0,
            };
            var (fPctOff, rPctOff, cPctOff) = CadiroFatedConfig.ComputeCategoryChances(cadiroOnlyCfg, true, true, true);
            Check(fPctOff == 0.0 && Math.Abs(rPctOff - 50.0) < 0.01 && Math.Abs(cPctOff - 50.0) < 0.01,
                "When FatedUniquesEnabled=false, Fated chance is 0% and weights redistribute cleanly");

            var rollRng = new Random(8801);
            for (int i = 0; i < 30; i++)
            {
                var offers = engine.GenerateOffers(cadiroOnlyCfg, 83, Program.Items, uniqueCatalog, rollRng);
                Check(offers.Count == 3 && offers.All(o => o.Category != CadiroOfferCategory.FatedUnique)
                    && offers.Select(o => o.UniqueKey).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 3,
                    "Cadiro without Fated generates 3 distinct non-Fated offers");
            }

            // Force 100% Fated with only 1 enabled Fated unique and custom Gold price + 2x multiplier.
            var soleFated = catalog.FatedUniques[0];
            var fatedOverrides = new Dictionary<string, FatedItemRule>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in catalog.FatedUniques)
                fatedOverrides[f.Id] = f.Id == soleFated.Id
                    ? new FatedItemRule { Weight = 500.0, GoldPrice = 7_500 }
                    : new FatedItemRule { Weight = 0.0 };
            var fatedForcedCfg = new CadiroFatedConfig
            {
                CadiroEnabled = true,
                FatedUniquesEnabled = true,
                OffersPerSpawn = 1,
                PriceMultiplier = 2.0,
                CategoryWeightFated = 100.0,
                CategoryWeightRegularUnique = 0.0,
                CategoryWeightCurrency = 0.0,
                FatedItemOverrides = fatedOverrides,
            };
            var forcedOffers = engine.GenerateOffers(fatedForcedCfg, 83, Program.Items, uniqueCatalog, new Random(8802));
            Check(forcedOffers.Count == 1
                && forcedOffers[0].Category == CadiroOfferCategory.FatedUnique
                && forcedOffers[0].DisplayName == soleFated.Name
                && forcedOffers[0].GoldPrice == 15_000
                && forcedOffers[0].Item.Identified
                && forcedOffers[0].Item.ItemLevel == 83,
                "Fated override weight=0 excludes others and custom GoldPrice * PriceMultiplier is applied accurately");

            // Private chat item link check (S->C 0x0017 wire payload).
            var (chatText, chatLink) = CadiroFatedEngine.BuildOfferChatLine(forcedOffers[0]);
            Check(chatLink is not null && chatLink.Wire.Length > 0
                && chatText[(int)chatLink.At] == GameServer.Core.Chat.ChatWire.ItemMark,
                "BuildOfferChatLine creates valid S->C 0x0017 clickable item link at exact offset");

            // 6. Atomic Gold purchase checks: insufficient gold, full inventory, success, double-buy race.
            var purchaseState = new CadiroFatedEngine.CadiroInstanceState
            {
                Spawned = true,
                AreaLevel = 83,
                Offers = forcedOffers,
            };
            var testInv = new PlayerInventories();
            var testStash = AccountStash.For("cadiro-test-acc-" + Guid.NewGuid().ToString("N") + "|Standard", Program.Items);
            if (testStash.Gold > 0) testStash.TrySpendGold(testStash.Gold);
            testStash.AddGold(10_000); // Need 15,000 -> missing 5,000

            var poorRes = CadiroFatedEngine.TryPurchaseOffer(purchaseState, 0, testInv, testStash, Game.ShapeOf);
            Check(poorRes.Status == CadiroPurchaseStatus.InsufficientGold && poorRes.MissingGold == 5_000
                && testStash.Gold == 10_000 && !forcedOffers[0].Purchased,
                "Insufficient Gold refuses purchase with exact missing amount and 0 Gold spent");

            // Fill main inventory completely with 1x1 items to test InventoryFull refusal.
            testStash.AddGold(20_000); // Now 30,000 Gold (enough!)
            var fillerType = Program.Items.ById("Metadata/Items/Rings/Ring1")!;
            var fillerIds = new List<uint>();
            for (byte x = 0; x < 12; x++)
                for (byte y = 0; y < 5; y++)
                    fillerIds.Add(testInv.Add(PlayerInventories.MainInventory, x, y, ItemCatalog.Create(fillerType)).Id);
            var fullRes = CadiroFatedEngine.TryPurchaseOffer(purchaseState, 0, testInv, testStash, Game.ShapeOf);
            Check(fullRes.Status == CadiroPurchaseStatus.InventoryFull && testStash.Gold == 30_000 && !forcedOffers[0].Purchased,
                "Full inventory refuses purchase with 0 Gold spent and offer still available");

            // Clear inventory and buy successfully.
            foreach (uint fid in fillerIds) testInv.Remove(PlayerInventories.MainInventory, fid);
            var okRes = CadiroFatedEngine.TryPurchaseOffer(purchaseState, 0, testInv, testStash, Game.ShapeOf);
            Check(okRes.Status == CadiroPurchaseStatus.Success && okRes.GoldSpent == 15_000
                && okRes.RemainingGold == 15_000 && testStash.Gold == 15_000
                && forcedOffers[0].Purchased && testInv.Items(PlayerInventories.MainInventory).Count == 1,
                "Successful Cadiro purchase atomically deducts exact Gold and places item in main inventory");

            // Double-click / co-op race -> must be refused without spending more Gold.
            var dupRes = CadiroFatedEngine.TryPurchaseOffer(purchaseState, 0, testInv, testStash, Game.ShapeOf);
            Check(dupRes.Status == CadiroPurchaseStatus.AlreadyPurchased && testStash.Gold == 15_000,
                "Second purchase attempt on same offer is rejected with 0 extra Gold spent");

            // 7. PatchNotes RU/EN, CountActiveEdits, ModCompatibilityRegistry, Revision rollback.
            string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
            var neutralSnap = vanillaSnap with { CadiroFated = new CadiroFatedConfig() };
            var fatedOnlySnap = vanillaSnap with { CadiroFated = new CadiroFatedConfig { CadiroEnabled = false, FatedUniquesEnabled = true } };
            var activeSnap = vanillaSnap with
            {
                CadiroFated = new CadiroFatedConfig
                {
                    CadiroEnabled = true,
                    FatedUniquesEnabled = true,
                    PerandusGoldChestsEnabled = true,
                    MapSpawnChancePct = 40.0,
                    OffersPerSpawn = 2,
                    PriceMultiplier = 1.25,
                },
            };

            Check(RevisionHistoryService.CountActiveEdits(neutralSnap, new AccessConfig()) == 0,
                "CountActiveEdits is 0 when CadiroEnabled=false and FatedUniquesEnabled=false");
            Check(RevisionHistoryService.CountActiveEdits(fatedOnlySnap, new AccessConfig()) == 0,
                "CountActiveEdits is 0 when CadiroEnabled=false even if FatedUniquesEnabled=true");
            Check(RevisionHistoryService.CountActiveEdits(activeSnap, new AccessConfig()) >= 3,
                "CountActiveEdits counts active Cadiro + Fated + Gold Chests edits");

            var subNeutral = StudioSubsystemState.FromSnapshot(neutralSnap);
            var subActive = StudioSubsystemState.FromSnapshot(activeSnap);
            Check(!subNeutral.CadiroFated && !subNeutral.IsActive("cadiroFated")
                && subActive.CadiroFated && subActive.IsActive("cadiroFated"),
                "StudioSubsystemState tracks CadiroFated accurately");

            var pnNeutral = new PatchNotes(true, "Standard", 2, webRoot);
            pnNeutral.Build(neutralSnap, new AccessConfig());
            Check(pnNeutral.Sections.Count == 0, "Neutral CadiroFated emits 0 PatchNotes sections");

            var pnFatedOnly = new PatchNotes(true, "Standard", 2, webRoot);
            pnFatedOnly.Build(fatedOnlySnap, new AccessConfig());
            Check(pnFatedOnly.Sections.Count == 0, "FatedUniquesEnabled=true with CadiroEnabled=false emits 0 PatchNotes sections");

            var pnRu = new PatchNotes(true, "Standard", 2, webRoot);
            pnRu.Build(activeSnap, new AccessConfig());
            var pnEn = new PatchNotes(false, "Standard", 2, webRoot);
            pnEn.Build(activeSnap, new AccessConfig());
            Check(pnRu.Text.Contains("Кадиро Перандус", StringComparison.Ordinal)
                && pnEn.Text.Contains("Cadiro Perandus", StringComparison.Ordinal)
                && !System.Text.RegularExpressions.Regex.IsMatch(pnEn.Text, @"[А-Яа-яЁё]"),
                "PatchNotes RU/EN describe Cadiro & Fated with 0 Cyrillic in EN");

            var revDir = Path.Combine(Path.GetTempPath(), "bs-cadiro-rev-" + Guid.NewGuid().ToString("N"));
            try
            {
                var accessCtrl = new AccessControl(Console.WriteLine);
                var revSvc = new RevisionHistoryService(state, accessCtrl, Console.WriteLine, revDir);
                state.SetCadiroFatedConfig(stock);
                var baseRev = revSvc.RecordSnapshot("cadiro", "before-enable");
                state.SetCadiroFatedConfig(activeSnap.EffectiveCadiroFated);
                Check(state.Current.EffectiveCadiroFated.CadiroEnabled && state.Current.EffectiveCadiroFated.FatedUniquesEnabled,
                    "CadiroFated enabled before revision rollback");
                Check(revSvc.TryLoadRevision(baseRev.Id, out var loadedRev, out bool invalidId) && !invalidId && loadedRev is not null,
                    "CadiroFated revision loads cleanly");
                revSvc.RestoreFilesToDisk(loadedRev!, balanceOnly: true);
                Check(!state.Current.EffectiveCadiroFated.CadiroEnabled && !state.Current.EffectiveCadiroFated.FatedUniquesEnabled,
                    "Revision rollback restores neutral off CadiroFated state");
            }
            finally
            {
                if (Directory.Exists(revDir)) Directory.Delete(revDir, recursive: true);
            }

            // 8. HTTP API checks (7075 admin + 7076 read-only portal).
            if (Environment.GetEnvironmentVariable("BS_CHECK_HTTP") == "1")
            {
                var acc = new AccessControl(Console.WriteLine);
                var iBridge = new IdolCatalogBridge(formatter, uBridge);
                var gBridge = new GemCatalogBridge();
                var gambaBridge = new GambaCatalogBridge(lBridge);
                var modBridge = new ModCatalogBridge(formatter, Console.WriteLine);
                var ctor = typeof(WebEditorServer).GetConstructors().Single();
                object? Arg(System.Reflection.ParameterInfo p) => p.Name switch
                {
                    "port" => 0,
                    "modFolder" => Path.Combine(repoRoot, "Mods/Binaries/balance-studio"),
                    "state" => state,
                    "access" => acc,
                    "catalog" => gBridge,
                    "uniqueCatalog" => uBridge,
                    "idolCatalog" => iBridge,
                    "lootCatalog" => lBridge,
                    "gambaCatalog" => gambaBridge,
                    "modBridge" => modBridge,
                    "cadiroFatedCatalog" => catalog,
                    "cadiroFated" => engine,
                    "log" => (Action<string>)Console.WriteLine,
                    _ => null,
                };
                using var webSrv = (WebEditorServer)ctor.Invoke(ctor.GetParameters().Select(Arg).ToArray());
                using var listener = new System.Net.HttpListener();
                string baseUrl = $"http://localhost:{Random.Shared.Next(30000, 48000)}/";
                listener.Prefixes.Add(baseUrl);
                listener.Start();
                using var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { UseProxy = false })
                    { Timeout = TimeSpan.FromSeconds(5) };

                async Task<(int Status, JsonElement Json)> SendAsync(HttpMethod method, string rel, bool guest, string? body = null)
                {
                    using var req = new HttpRequestMessage(method, baseUrl + rel.TrimStart('/'));
                    if (body is not null)
                        req.Content = new System.Net.Http.StringContent(body, System.Text.Encoding.UTF8, "application/json");
                    var respTask = http.SendAsync(req);
                    var ctx = await listener.GetContextAsync().WaitAsync(http.Timeout);
                    await webSrv.CheckRequest(ctx, guest);
                    using var resp = await respTask;
                    string text = await resp.Content.ReadAsStringAsync();
                    return ((int)resp.StatusCode, JsonSerializer.Deserialize<JsonElement>(text));
                }

                var (st1, j1) = await SendAsync(HttpMethod.Get, "/api/restored/cadiro-fated/config", guest: false);
                Check(st1 == 200 && j1.GetProperty("ok").GetBoolean()
                    && j1.GetProperty("fatedItems").GetArrayLength() >= 47
                    && j1.GetProperty("tiers").GetArrayLength() == 6,
                    "Admin GET /api/restored/cadiro-fated/config returns 200 ok:true with Fated catalog and T0-T5 tiers");

                var (st1g, j1g) = await SendAsync(HttpMethod.Get, "/api/restored/cadiro-fated/config", guest: true);
                Check(st1g == 200 && j1g.GetProperty("ok").GetBoolean(),
                    "Portal 7076 GET /api/restored/cadiro-fated/config returns 200 ok:true");

                var (stPost, jPost) = await SendAsync(HttpMethod.Post, "/api/restored/cadiro-fated/config", guest: false,
                    """{"cadiroEnabled":true,"fatedUniquesEnabled":true,"mapSpawnChancePct":35,"offersPerSpawn":2,"spawnGuards":true,"perandusGoldChestsEnabled":true,"goldChestsMin":1,"goldChestsMax":3,"goldChestDropMultiplier":1.5,"priceMultiplier":1.2,"categoryWeightFated":40,"categoryWeightRegularUnique":40,"categoryWeightCurrency":20}""");
                Check(stPost == 200 && jPost.GetProperty("ok").GetBoolean()
                    && jPost.GetProperty("config").GetProperty("cadiroEnabled").GetBoolean()
                    && jPost.GetProperty("config").GetProperty("fatedUniquesEnabled").GetBoolean()
                    && Math.Abs(jPost.GetProperty("categoryChances").GetProperty("fatedPct").GetDouble() - 40.0) < 0.01,
                    "Admin POST /api/restored/cadiro-fated/config saves and returns computed percentages");

                var (stSum, jSum) = await SendAsync(HttpMethod.Get, "/api/portal/summary", guest: true);
                Check(stSum == 200 && jSum.TryGetProperty("cadiroFated", out var cfSumEl)
                    && cfSumEl.ValueKind == JsonValueKind.Object
                    && cfSumEl.GetProperty("cadiroEnabled").GetBoolean(),
                    $"Portal /api/portal/summary includes compact cadiroFated summary when enabled (status={stSum}, body={jSum.GetRawText()[..Math.Min(220, jSum.GetRawText().Length)]})");

                var (stPostG, _) = await SendAsync(HttpMethod.Post, "/api/restored/cadiro-fated/config", guest: true, """{"cadiroEnabled":false}""");
                Check(stPostG == 403, "Portal 7076 rejects POST /api/restored/cadiro-fated/config with 403");

                var (stResetG, _) = await SendAsync(HttpMethod.Post, "/api/restored/cadiro-fated/reset", guest: true);
                Check(stResetG == 403, "Portal 7076 rejects POST /api/restored/cadiro-fated/reset with 403");

                var (stReset, jReset) = await SendAsync(HttpMethod.Post, "/api/restored/cadiro-fated/reset", guest: false);
                Check(stReset == 200 && jReset.GetProperty("ok").GetBoolean()
                    && !jReset.GetProperty("config").GetProperty("cadiroEnabled").GetBoolean()
                    && !jReset.GetProperty("config").GetProperty("fatedUniquesEnabled").GetBoolean(),
                    "Admin POST /api/restored/cadiro-fated/reset resets both toggles to neutral off");
            }
        }
        finally
        {
            engine.Dispose();
            engine.Dispose();
            Check(GameEventOwners.Count(owner) == 0,
                "CadiroFated idempotent Dispose removes all GameEvents subscriptions");
            state.SetCadiroFatedConfig(prevCfg);
            GameEventOwners.Release(owner, GameEventOwners.ModRank);
        }
    }

    static void Act4SoftlockFixesChecks(string repoRoot)
    {
        string webRoot = Path.Combine(repoRoot, "Mods/Binaries/balance-studio/Web");
        var jsonOpts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // 1. Neutral defaults, legacy/empty/null JSON compatibility, CountActiveEdits, SubsystemState.
        var def = new ConvenienceConfig();
        var legacy = ConvenienceConfig.Normalize(JsonSerializer.Deserialize<ConvenienceConfig>(
            """{"suppressShroudWalker":false,"autoOpenCampaignDoors":false,"autoLevelGems":false}""", jsonOpts));
        var empty = ConvenienceConfig.Normalize(JsonSerializer.Deserialize<ConvenienceConfig>("{}", jsonOpts));
        var nullNorm = ConvenienceConfig.Normalize(null);
        Check(!def.FixAct4GrandArena && !def.FixAct4AscentPortal && def.IsDefault
            && !legacy.FixAct4GrandArena && !legacy.FixAct4AscentPortal && legacy.IsDefault
            && !empty.FixAct4GrandArena && !empty.FixAct4AscentPortal && empty.IsDefault
            && !nullNorm.FixAct4GrandArena && !nullNorm.FixAct4AscentPortal && nullNorm.IsDefault,
            "Act 4 softlock fixes default to false across default/legacy/empty/null JSON");

        var neutralSnap = new BalanceSnapshot(
            new Dictionary<string, GemOverride>(), new AwakenedDropConfig(),
            new Dictionary<string, UniqueOverride>(), new IdolBalanceConfig(),
            new LootBalanceConfig(), new ExcitingBalanceConfig(), new GambaBalanceConfig(),
            new CosmeticsPetsConfig(), new CraftingPoolsConfig(), new LeagueMechanicsConfig(),
            new DifficultyCampaignConfig(), new ChallengesConfig(), new LadderConfig(),
            new SkipCampaignConfig(), new FastCampaignConfig(), new AfflictionConfig(),
            Convenience: def);
        var grandOnlySnap = neutralSnap with { Convenience = new() { FixAct4GrandArena = true } };
        var bothSnap = neutralSnap with { Convenience = new() { FixAct4GrandArena = true, FixAct4AscentPortal = true } };
        Check(RevisionHistoryService.CountActiveEdits(neutralSnap) == 0
            && RevisionHistoryService.CountActiveEdits(grandOnlySnap) == 1
            && RevisionHistoryService.CountActiveEdits(bothSnap) == 2,
            "CountActiveEdits counts Act 4 softlock fixes accurately");

        var subOff = StudioSubsystemState.FromSnapshot(neutralSnap);
        var subOne = StudioSubsystemState.FromSnapshot(grandOnlySnap);
        var subBoth = StudioSubsystemState.FromSnapshot(bothSnap);
        Check(!subOff.Act4SoftlockFixes && !subOff.IsActive("act4SoftlockFixes")
            && subOne.Act4SoftlockFixes && subOne.IsActive("act4SoftlockFixes")
            && subBoth.Act4SoftlockFixes && subBoth.IsActive("act4SoftlockFixes"),
            "StudioSubsystemState tracks Act4SoftlockFixes cleanly");

        // 2. PatchNotes RU/EN empty when off, populated without Cyrillic in EN when on.
        var access = new AccessConfig();
        var pnOffRu = new PatchNotes(true, "Test", 1, webRoot); pnOffRu.Build(neutralSnap, access);
        var pnOffEn = new PatchNotes(false, "Test", 1, webRoot); pnOffEn.Build(neutralSnap, access);
        Check(!pnOffRu.Text.Contains("Grand Arena", StringComparison.Ordinal)
            && !pnOffRu.Text.Contains("Oriath Portal", StringComparison.Ordinal)
            && !pnOffEn.Text.Contains("Grand Arena", StringComparison.Ordinal)
            && !pnOffEn.Text.Contains("Oriath Portal", StringComparison.Ordinal),
            "PatchNotes omit Act 4 softlock fixes when disabled");

        var pnOnRu = new PatchNotes(true, "Test", 2, webRoot); pnOnRu.Build(bothSnap, access);
        var pnOnEn = new PatchNotes(false, "Test", 2, webRoot); pnOnEn.Build(bothSnap, access);
        Check(pnOnRu.Text.Contains("Grand Arena", StringComparison.Ordinal)
            && pnOnRu.Text.Contains("Oriath Portal", StringComparison.Ordinal)
            && pnOnEn.Text.Contains("Grand Arena", StringComparison.Ordinal)
            && pnOnEn.Text.Contains("Oriath Portal", StringComparison.Ordinal)
            && !pnOnEn.Text.Any(ch => ch is >= '\u0400' and <= '\u04FF'),
            "PatchNotes emit RU/EN Act 4 softlock entries with 0 Cyrillic in EN");

        // 3. The Grand Arena (1_4_5_2): neutral at false, rewrites AreaTransitionToggleableReverse at true, leaves other types/areas untouched.
        var arenaDoor = new GameServer.Core.Protocol.Instance.AreaTransitionObject(
            120, 240, 0x1234, "Metadata/Terrain/Mountain/Arena/Colosseum/Objects/ColosseumDoor.ao",
            Type: Act4SoftlockFixEngine.GrandArenaDoorType)
        {
            SourceType = Act4SoftlockFixEngine.GrandArenaDoorType,
            TeleportTo = (200, 300),
            Kind = 1,
            TransitionState = 1,
            InteractionState = 0,
            Wake = false,
        };
        Check(!Act4SoftlockFixEngine.TryRewriteGrandArenaTransition(Act4SoftlockFixEngine.GrandArenaAreaId, arenaDoor, enabled: false, out _),
            "Grand Arena fix is strictly a no-op when disabled");
        Check(Act4SoftlockFixEngine.TryRewriteGrandArenaTransition(Act4SoftlockFixEngine.GrandArenaAreaId, arenaDoor, enabled: true, out var rewrittenDoor)
            && rewrittenDoor.Type == GameServer.Core.Protocol.Instance.AreaTransitionObject.MetadataPath
            && rewrittenDoor.SourceType == GameServer.Core.Protocol.Instance.AreaTransitionObject.MetadataPath
            && rewrittenDoor.Wake && rewrittenDoor.InteractionState == 1 && rewrittenDoor.TransitionState is null
            && rewrittenDoor.TeleportTo == (200, 300),
            "Grand Arena fix rewrites 1_4_5_2 AreaTransitionToggleableReverse into awake clickable AreaTransition preserving TeleportTo");

        var markerExit = arenaDoor with
        {
            Type = "Metadata/MiscellaneousObjects/AreaTransitionMapMarkerTR",
            SourceType = "Metadata/MiscellaneousObjects/AreaTransitionMapMarkerTR",
        };
        Check(!Act4SoftlockFixEngine.TryRewriteGrandArenaTransition(Act4SoftlockFixEngine.GrandArenaAreaId, markerExit, enabled: true, out _),
            "Grand Arena fix does not touch non-target transitions in 1_4_5_2");
        Check(!Act4SoftlockFixEngine.TryRewriteGrandArenaTransition("1_4_4_3", arenaDoor, enabled: true, out _)
            && !Act4SoftlockFixEngine.TryRewriteGrandArenaTransition("1_4_7", arenaDoor, enabled: true, out _)
            && !Act4SoftlockFixEngine.TryRewriteGrandArenaTransition("1_1_1", arenaDoor, enabled: true, out _),
            "Grand Arena fix has zero effect on any other area");

        // 4. The Ascent (1_4_7): neutral at false, live respawn only when a5q1-UsedResonator becomes true in 1_4_7, no-op elsewhere.
        Check(!Act4SoftlockFixEngine.ShouldRecreateAscentPortal(Act4SoftlockFixEngine.AscentAreaId, enabled: false, hasUsedResonatorFlag: true, hadFlagOnEntry: false, alreadyRecreated: false),
            "Ascent portal fix is strictly a no-op when disabled");
        Check(!Act4SoftlockFixEngine.ShouldRecreateAscentPortal(Act4SoftlockFixEngine.AscentAreaId, enabled: true, hasUsedResonatorFlag: false, hadFlagOnEntry: false, alreadyRecreated: false),
            "Ascent portal fix waits until a5q1-UsedResonator is set");
        Check(Act4SoftlockFixEngine.ShouldRecreateAscentPortal(Act4SoftlockFixEngine.AscentAreaId, enabled: true, hasUsedResonatorFlag: true, hadFlagOnEntry: false, alreadyRecreated: false),
            "Ascent portal fix triggers in 1_4_7 once a5q1-UsedResonator becomes true");
        Check(!Act4SoftlockFixEngine.ShouldRecreateAscentPortal(Act4SoftlockFixEngine.AscentAreaId, enabled: true, hasUsedResonatorFlag: true, hadFlagOnEntry: true, alreadyRecreated: false)
            && !Act4SoftlockFixEngine.ShouldRecreateAscentPortal(Act4SoftlockFixEngine.AscentAreaId, enabled: true, hasUsedResonatorFlag: true, hadFlagOnEntry: false, alreadyRecreated: true),
            "Ascent portal fix is idempotent and skips re-entries that already had the flag");
        Check(!Act4SoftlockFixEngine.ShouldRecreateAscentPortal("1_4_5_2", enabled: true, hasUsedResonatorFlag: true, hadFlagOnEntry: false, alreadyRecreated: false)
            && !Act4SoftlockFixEngine.ShouldRecreateAscentPortal("1_5_1", enabled: true, hasUsedResonatorFlag: true, hadFlagOnEntry: false, alreadyRecreated: false)
            && !Act4SoftlockFixEngine.ShouldRecreateAscentPortal("1_1_1", enabled: true, hasUsedResonatorFlag: true, hadFlagOnEntry: false, alreadyRecreated: false),
            "Ascent portal fix has zero effect on any other area");

        var closedPortal = new GameServer.Core.Protocol.Instance.AreaTransitionObject(
            410, 520, 0x5678, null, Type: Act4SoftlockFixEngine.AscentPortalType)
        {
            SourceType = Act4SoftlockFixEngine.AscentPortalType,
            TransitionState = 1,
            InteractionState = 0,
            Wake = false,
        };
        Check(!Act4SoftlockFixEngine.TryBuildOpenAscentPortal(Act4SoftlockFixEngine.AscentAreaId, closedPortal, enabled: false, out _),
            "Ascent portal builder is a no-op when disabled");
        Check(Act4SoftlockFixEngine.TryBuildOpenAscentPortal(Act4SoftlockFixEngine.AscentAreaId, closedPortal, enabled: true, out var openPortal)
            && openPortal.TransitionState == 2 && openPortal.InteractionState == 1 && openPortal.Wake,
            "Ascent portal builder upgrades 1_4_7 PortalDeviceTransition to TransitionState=2, InteractionState=1, Wake=true");
        Check(!Act4SoftlockFixEngine.TryBuildOpenAscentPortal("1_5_1", closedPortal, enabled: true, out _)
            && !Act4SoftlockFixEngine.TryBuildOpenAscentPortal(Act4SoftlockFixEngine.AscentAreaId, arenaDoor, enabled: true, out _),
            "Ascent portal builder ignores non-Ascent areas and non-portal transitions");

        // 5. Idempotent Register + double Dispose cleanup.
        const string owner = "studio-checks.act4softlocks";
        var state = new BalanceStudioState(_ => { });
        var engine = new Act4SoftlockFixEngine(state, _ => { });
        try
        {
            engine.Register(owner);
            Check(GameEventOwners.Count(owner) >= 2, "Act4SoftlockFixEngine registers GameEvents hooks");
        }
        finally
        {
            engine.Dispose();
            engine.Dispose();
            Check(GameEventOwners.Count(owner) == 0, "Act4SoftlockFixEngine idempotent Dispose removes all GameEvents subscriptions");
            GameEventOwners.Release(owner, GameEventOwners.ModRank);
        }

        // 6. Task 2 C# verification: notable (#58921), small node (#3319), and ascendancy notable (#8419) formatting & normalization.
        var treeCat = PassiveTreesCatalogBridge.Shared;
        bool has58921 = treeCat.Character.ById.TryGetValue(58921, out var notable58921);
        bool has3319 = treeCat.Character.ById.TryGetValue(3319, out var small3319);
        bool has8419 = treeCat.Character.ById.TryGetValue(8419, out var asc8419);
        Check(has58921 && notable58921!.Kind == "notable"
            && has3319 && small3319!.Kind == "normal"
            && has8419 && asc8419!.Kind == "notable" && asc8419.AscendancyKey.HasValue,
            "Character tree catalog exposes #58921 notable, #3319 small node, and #8419 ascendancy notable");
        var notablePlus4th = notable58921!.VanillaStats
            .Select(s => new PassiveStatEntry(s.StatId, s.Value))
            .Append(new PassiveStatEntry("base_maximum_life", 42))
            .ToList();
        var normTrees = PassiveTreesConfig.Normalize(new PassiveTreesConfig
        {
            CharacterNodes = new()
            {
                [58921] = new() { Stats = notablePlus4th },
                [3319] = new() { Stats = [new("base_maximum_life", 42)] },
                [8419] = new() { Stats = [.. asc8419!.VanillaStats.Select(s => new PassiveStatEntry(s.StatId, s.Value)), new("base_maximum_life", 40)] },
            }
        }, strict: true);
        var fmt58921 = treeCat.FormatStats(normTrees.CharacterNodes[58921].Stats);
        Check(fmt58921.Length == notable58921.VanillaStats.Length + 1 && fmt58921[^1].Text.Contains("42", StringComparison.Ordinal),
            "Notable #58921 preserves and formats 4th added stat cleanly");
    }

    static async Task Wave2GemsAndPatchNotesChecks(string repo)
    {
        string webRoot = Path.Combine(repo, "Mods", "Binaries", "balance-studio", "Web");
        var catalog = new GemCatalogBridge();

        // 1. GemOverride normalization, neutral IsEmpty, finite clamping & legacy JSON compatibility
        var legacyGem = JsonSerializer.Deserialize<GemOverride>("""{"damagePct":15,"bonusQuality":10}""",
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        Check(legacyGem.DamagePct == 15 && legacyGem.BonusQuality == 10 && legacyGem.CostMultiplierPct is null
            && legacyGem.CooldownMs is null && legacyGem.CastTimeMs is null && legacyGem.QualityEffectPct == 0,
            "Legacy GemOverride JSON deserializes cleanly with null/zero new fields");
        var badGem = BalanceStudioState.Normalize(new GemOverride
        {
            DamagePct = double.NaN,
            ManaCostPct = double.PositiveInfinity,
            CooldownSpeedPct = double.NegativeInfinity,
            QualityEffectPct = 9999,
            CostMultiplierPct = -50,
            CooldownMs = 0,
            CastTimeMs = 10,
            BaseCritBonusPct = 500,
        });
        Check(badGem.DamagePct == 0 && badGem.ManaCostPct == 0 && badGem.CooldownSpeedPct == 0
            && badGem.QualityEffectPct == 500 && badGem.CostMultiplierPct == 0
            && badGem.CooldownMs == 1 && badGem.CastTimeMs == 50 && badGem.BaseCritBonusPct == 100,
            "GemOverride Normalize filters NaN/Infinity and clamps all new bounds");
        Check(new GemOverride().IsEmpty, "Default GemOverride is empty");

        // 2. Gem stat autocomplete (Numb, RU, EN, empty starters, 0 Cyrillic in EN labels)
        var numbHits = StatTextCatalog.SearchGemStats("Numb", ru: true, 25);
        Check(numbHits.Count >= 3 && numbHits.Any(h => h.Key == "number_of_additional_projectiles")
            && numbHits.All(h => !h.LabelEn.Any(c => c is >= '\u0400' and <= '\u04FF')),
            "Autocomplete for 'Numb' finds number_of_additional_projectiles with 0 Cyrillic in EN");
        var ruCdHits = StatTextCatalog.SearchGemStats("перезарядк", ru: true, 20);
        var enCdHits = StatTextCatalog.SearchGemStats("cooldown", ru: false, 20);
        Check(ruCdHits.Any(h => h.Key == "base_cooldown_speed_+%")
            && enCdHits.Any(h => h.Key == "base_cooldown_speed_+%"),
            "Autocomplete finds base_cooldown_speed_+% in both RU and EN");
        var starterHits = StatTextCatalog.SearchGemStats("", ru: true, 15);
        Check(starterHits.Count >= 10 && starterHits.All(h => !h.Key.StartsWith("dummy_", StringComparison.Ordinal)),
            "Empty autocomplete query returns clean curated starter gem stats");

        // 3. Real CWDT & CoC metadata and core pipeline hooks (GemLevelStats, SkillCatalog.CooldownHook, GameHooks.Supports, ManaRecoveryRules)
        var cwdt = catalog.ByEffectId("SupportCastWhenDamageTaken");
        var coc = catalog.ByEffectId("SupportCastOnCriticalStrike");
        var fireball = catalog.ByEffectId("Fireball");
        Check(cwdt is { IsSupport: true } && coc is { IsSupport: true } && fireball is { IsSupport: false },
            "Catalog resolves SupportCastWhenDamageTaken, SupportCastOnCriticalStrike, and Fireball");

        var cwdtParams = catalog.ReadParameters(cwdt!, 20);
        var cocParams = catalog.ReadParameters(coc!, 20);
        var fbParams = catalog.ReadParameters(fireball!, 20);
        Check(cwdtParams.CostMultiplier is >= 200 && cwdtParams.CooldownMs == 250
            && cocParams.CostMultiplier is >= 110 && cocParams.CooldownMs == 150
            && fbParams.ManaFlat > 0 && fbParams.CastTimeMs > 0 && fbParams.SpellCritPct is > 0
            && GemBalanceHooks.IsCooldownHookAvailable,
            "GemParameters expose real CostMultiplier, CooldownMs, ManaCost, CastTime, SpellCrit, and CooldownHook");

        var state = new BalanceStudioState(_ => { });
        string owner = GameArea.Current?.League?.Modules.FirstOrDefault() ?? "studio-checks.wave2-gems";
        using var hooks = new GemBalanceHooks(state, catalog);
        try
        {
            hooks.Register(owner);

            state.SetGemOverride(cwdt!.EffectId, new GemOverride
            {
                CostMultiplierPct = 100,
                ManaCostPct = -40,
                CooldownMs = 120,
                CooldownSpeedPct = 35,
                QualityEffectPct = 100,
                StatOverrides = new()
                {
                    ["cast_on_damage_taken_damage_+%_final"] = 20,
                    ["cast_on_damage_taken_threshold"] = 400,
                },
            });
            state.SetGemOverride(coc!.EffectId, new GemOverride
            {
                CostMultiplierPct = 100,
                ManaCostPct = -50,
                CooldownMs = 100,
                CooldownSpeedPct = 50,
                QualityEffectPct = 100,
                StatOverrides = new()
                {
                    ["support_cast_on_crit_spell_damage_+%_final"] = 60,
                },
            });
            state.SetGemOverride(fireball!.EffectId, new GemOverride
            {
                ManaCostPct = -50,
                CastTimeMs = 450,
                BaseCritBonusPct = 2.5,
            });

            // Verify SkillCatalog.CooldownHook directly on CWDT and CoC's triggered secondary effect (SupportCastOnCritTriggered)
            int? cocSecRow = catalog.SecondaryEffectRow(coc.EffectRow);
            Check(cocSecRow.HasValue
                && Program.Skills.CooldownMs(cwdt.EffectRow, 20) == 120
                && Program.Skills.CooldownMs(cocSecRow.Value, 20) == 100,
                "SkillCatalog.CooldownHook applies custom base cooldown ms to CWDT (120ms) and CoC triggered effect (100ms)");

            // Verify EffectStats for CWDT, CoC (both primary and SupportCastOnCritTriggered), and Fireball
            var prevActing = Program.ActingPlayer.Value;
            var prevView = Program.ViewOf.Value;
            Program.ActingPlayer.Value = null;
            Program.ViewOf.Value = null;
            Dictionary<uint, int> cwdtStats, cocStats, fbStats;
            try
            {
                cwdtStats = Program.Skills.EffectStats(cwdt.EffectRow, 20, 0).ToDictionary(kv => kv.Item1, kv => kv.Item2);
                cocStats = Program.Skills.EffectStats(cocSecRow!.Value, 20, 0).ToDictionary(kv => kv.Item1, kv => kv.Item2);
                fbStats = Program.Skills.EffectStats(fireball.EffectRow, 20, 0).ToDictionary(kv => kv.Item1, kv => kv.Item2);
            }
            finally
            {
                Program.ActingPlayer.Value = prevActing;
                Program.ViewOf.Value = prevView;
            }
            Check(cwdtStats.GetValueOrDefault(Stat.BaseCooldownSpeedPlusPct) == 35
                && cwdtStats.GetValueOrDefault(Stat.BaseManaCostMinusPct) == 40
                && cwdtStats.GetValueOrDefault(Stat.CastOnDamageTakenDamagePlusPctFinal) == 20
                && cwdtStats.GetValueOrDefault(Stat.CastOnDamageTakenThreshold) == 400,
                $"CWDT EffectStats applies cooldown speed, reduced mana cost, more damage, and threshold (got cd={cwdtStats.GetValueOrDefault(Stat.BaseCooldownSpeedPlusPct)}, mana={cwdtStats.GetValueOrDefault(Stat.BaseManaCostMinusPct)}, dmg={cwdtStats.GetValueOrDefault(Stat.CastOnDamageTakenDamagePlusPctFinal)}, thr={cwdtStats.GetValueOrDefault(Stat.CastOnDamageTakenThreshold)}, area={GameArea.Current?.League?.Id ?? "null"})");
            Check(cocStats.GetValueOrDefault(Stat.BaseCooldownSpeedPlusPct) == 50
                && cocStats.GetValueOrDefault(Stat.BaseManaCostMinusPct) == 50
                && cocStats.GetValueOrDefault(Stat.SupportCastOnCritSpellDamagePlusPctFinal) == 60,
                "CoC EffectStats applies cooldown speed, reduced mana cost, and triggered spell damage");
            Check(fbStats.GetValueOrDefault(Stat.BaseSpellCastTimeMsOverride) == 450
                && fbStats.GetValueOrDefault(Stat.AdditionalBaseCriticalStrikeChance) == 250
                && fbStats.GetValueOrDefault(Stat.ManaCost) == (int)Math.Floor(fbParams.ManaFlat * 0.5),
                "Fireball EffectStats applies cast time override, added base crit permyriad, and scaled mana cost");

            // Verify ManaRecoveryRules.Cost actually honors base_mana_cost_-% propagated from CoC/CWDT
            int vanillaCost = ManaRecoveryRules.Cost(40, _ => 0);
            int reducedCost = ManaRecoveryRules.Cost(40, k => cocStats.GetValueOrDefault(k));
            Check(vanillaCost == 40 && reducedCost == 20,
                "ManaRecoveryRules.Cost applies base_mana_cost_-% (50% -> 40 to 20 mana)");

            // Verify GameHooks.Supports overrides CostMultiplier and scales support quality at Q=20
            var cwdtApplied = new GemSupports.Applied(
                new GemSupports.Candidate(cwdt.EffectRow, 20, 20, 1),
                Game.Supports.Of(cwdt.EffectRow)!,
                0,
                cwdtParams.CostMultiplier!.Value,
                Program.Skills.EffectStats(cwdt.EffectRow, 20, 20));
            IReadOnlyList<GemSupports.Applied> resolved = [cwdtApplied];
            foreach (var sub in GameHooks.Supports.All)
                resolved = sub(null!, new Item(1, [], 0), resolved);
            Check(resolved.Count == 1 && resolved[0].CostMultiplier == 100,
                "GameHooks.Supports overrides CWDT CostMultiplier from 250% to 100%");
            var qStats = catalog.QualityStatsFor(cwdt.EffectRow);
            if (qStats.Count > 0)
            {
                uint qKey = qStats[0].StatKey;
                int beforeQ = cwdtApplied.Stats.Where(x => x.Key == qKey).Sum(x => x.Value);
                int afterQ = resolved[0].Stats.Where(x => x.Key == qKey).Sum(x => x.Value);
                int expectedDelta = (qStats[0].Permille * 20 * 2 / 1000) - (qStats[0].Permille * 20 / 1000);
                Check(afterQ == beforeQ + expectedDelta,
                    "GameHooks.Supports applies QualityEffectPct (+100%) to support gem's own quality stat");
            }

            // 4. PatchNotes Wave 2 verification: structured line-by-line diff, no duplicate unchanged stats,
            //    Ascendancy class grouping, accurate Buff/Nerf classification, 0 snake_case, 0 Cyrillic in EN
            var treeCat = PassiveTreesCatalogBridge.Shared;
            var ascNode = treeCat.Character.ById.Values
                .First(n => !string.IsNullOrWhiteSpace(n.AscendancyName) && n.VanillaStats.Length >= 2);
            var charNotable = treeCat.Character.ById[58921];
            var atlasNode = treeCat.Atlas.ById.Values.First(n => n.VanillaStats.Length >= 1);

            var editedAscStats = ascNode.VanillaStats.Select(s => new PassiveStatEntry(s.StatId, s.Value)).ToList();
            // Keep first stat UNCHANGED, buff second stat (+15), and add a new positive stat (+12 crit multi)
            editedAscStats[1] = editedAscStats[1] with { Value = editedAscStats[1].Value + 15 };
            editedAscStats.Add(new PassiveStatEntry("base_critical_strike_multiplier_+", 12));

            var editedNotableStats = charNotable.VanillaStats.Select(s => new PassiveStatEntry(s.StatId, s.Value)).ToList();
            editedNotableStats.Add(new PassiveStatEntry("maximum_energy_shield_+%", 15));

            var editedAtlasStats = atlasNode.VanillaStats.Select(s => new PassiveStatEntry(s.StatId, s.Value)).ToList();
            editedAtlasStats[0] = editedAtlasStats[0] with { Value = editedAtlasStats[0].Value + 10 };

            var snap = state.Current with
            {
                Trees = new PassiveTreesConfig
                {
                    CharacterNodes = new()
                    {
                        [ascNode.GraphId] = new() { Stats = editedAscStats },
                        [charNotable.GraphId] = new() { Stats = editedNotableStats },
                    },
                    AtlasNodes = new()
                    {
                        [atlasNode.GraphId] = new() { Stats = editedAtlasStats },
                    },
                },
            };

            var pnRu = new PatchNotes(true, "Wave2Test", 10, webRoot);
            pnRu.Build(snap, new AccessConfig(), catalog);
            var pnEn = new PatchNotes(false, "Wave2Test", 10, webRoot);
            pnEn.Build(snap, new AccessConfig(), catalog);

            var treesSecRu = pnRu.Sections.FirstOrDefault(sec => sec.Id == "trees");
            var gemsSecRu = pnRu.Sections.FirstOrDefault(sec => sec.Id == "gems");
            Check(treesSecRu is not null && gemsSecRu is not null, "PatchNotes contain both gems and trees sections");

            // Ascendancy node must have ONLY the 2 changed/added rows (first unchanged stat must NOT appear!)
            var ascEntriesRu = treesSecRu!.Entries.Where(e => e.Entity == ascNode.Name).ToList();
            Check(ascEntriesRu.Count == 2
                && ascEntriesRu.All(e => e.SubgroupId == $"asc:{ascNode.AscendancyName}"
                    && e.NodeKind == "ascendancy"
                    && e.Badge.Contains(ascNode.AscendancyName!, StringComparison.Ordinal)),
                "Ascendancy node emits only changed/added stats (0 duplicate unchanged stats) with Ascendancy subgroup & badge");

            var critEntryRu = ascEntriesRu.FirstOrDefault(e => e.ChangeType == "added");
            Check(critEntryRu is not null && critEntryRu.Kind == "buff"
                && !critEntryRu.Label.Contains("base_critical_strike_multiplier", StringComparison.Ordinal),
                "Added +12% crit multi is classified as buff with human-readable label (no raw snake_case)");

            var esEntryRu = treesSecRu.Entries.FirstOrDefault(e => e.Entity == charNotable.Name);
            Check(esEntryRu is not null && esEntryRu.ChangeType == "added" && esEntryRu.Kind == "buff"
                && esEntryRu.NodeKind == "notable" && esEntryRu.SubgroupId == "tree:character",
                "Added +15% ES on notable is classified as buff under Passive Skill Tree subgroup");

            // Gems section: no raw snake_case, buffs properly classified
            var cwdtEntriesRu = gemsSecRu!.Entries.Where(e => e.Entity == cwdt.Name).ToList();
            Check(cwdtEntriesRu.Any(e => e.Kind == "buff" && e.After == "100%")
                && cwdtEntriesRu.Any(e => e.Kind == "buff" && e.After.Contains("120"))
                && cwdtEntriesRu.All(e => !e.Label.Contains("cast_on_damage_taken_", StringComparison.Ordinal)
                    && !e.Label.Contains("base_cooldown_speed", StringComparison.Ordinal)
                    && !e.Label.Contains("base_mana_cost", StringComparison.Ordinal)),
                "CWDT PatchNotes classify cost/cooldown improvements as buff with zero raw snake_case");

            // EN PatchNotes must have ZERO Cyrillic characters anywhere
            Check(!pnEn.Text.Any(c => c is >= '\u0400' and <= '\u04FF')
                && !pnEn.Markdown.Any(c => c is >= '\u0400' and <= '\u04FF')
                && pnEn.Sections.SelectMany(sec => sec.Entries).All(e =>
                    !(e.Label + e.Before + e.After + e.Entity + e.Badge + e.SubgroupTitle + e.Delta)
                        .Any(c => c is >= '\u0400' and <= '\u04FF')),
                "Wave 2 EN PatchNotes contain 0 Cyrillic characters across text, markdown, and structured entries");
            Check(pnRu.Markdown.Contains($"### Восхождение · {ascNode.AscendancyName}", StringComparison.Ordinal)
                && pnEn.Markdown.Contains($"### Ascendancy · {ascNode.AscendancyName}", StringComparison.Ordinal),
                "Markdown export includes clean Ascendancy subgroup headings in RU and EN");

            // 5. Real Chrome headless browser checks for Wave 2 (Gem Editor CWDT + Numb autocomplete & Portal 7076 Patch Notes)
            if (Environment.GetEnvironmentVariable("BS_TOOLS_BROWSER") == "1"
                || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BS_WAVE2_SHOTS_DIR")))
            {
                // Add a second ascendancy + a keystone for rich visual & subgroup coverage
                var secondAsc = treeCat.Character.ById.Values
                    .FirstOrDefault(n => !string.IsNullOrWhiteSpace(n.AscendancyName)
                        && !string.Equals(n.AscendancyName, ascNode.AscendancyName, StringComparison.OrdinalIgnoreCase)
                        && n.VanillaStats.Length >= 1);
                var keystone = treeCat.Character.ById.Values
                    .FirstOrDefault(n => n.Kind == "keystone" && n.VanillaStats.Length >= 1);

                var treesForBrowser = new PassiveTreesConfig
                {
                    CharacterNodes = new()
                    {
                        [ascNode.GraphId] = new() { Stats = editedAscStats },
                        [charNotable.GraphId] = new() { Stats = editedNotableStats },
                    },
                    AtlasNodes = new()
                    {
                        [atlasNode.GraphId] = new() { Stats = editedAtlasStats },
                    },
                };
                if (secondAsc is not null)
                {
                    var s2 = secondAsc.VanillaStats.Select(s => new PassiveStatEntry(s.StatId, s.Value)).ToList();
                    s2.Add(new PassiveStatEntry("maximum_life_+%", 12));
                    treesForBrowser.CharacterNodes[secondAsc.GraphId] = new() { Stats = s2 };
                }
                if (keystone is not null)
                {
                    var ks = keystone.VanillaStats.Select(s => new PassiveStatEntry(s.StatId, s.Value)).ToList();
                    ks.Add(new PassiveStatEntry("base_spell_suppression_chance_%", 10));
                    treesForBrowser.CharacterNodes[keystone.GraphId] = new() { Stats = ks };
                }
                state.SetPassiveTreesConfig(treesForBrowser);

                int adminPort = Random.Shared.Next(36000, 44000);
                int portalPort = adminPort + 1;
                string modDir = Path.Combine(repo, "Mods", "Binaries", "balance-studio");
                var access = new AccessControl(_ => { });
                var uniqueCat = new UniqueCatalogBridge(StatDescriptionFormatter.Load());
                var lootCat = new LootCatalogBridge(uniqueCat);
                using var uniqueHooks = new UniqueBalanceHooks(state, uniqueCat, lootCat, _ => { });
                using var lootHooks = new LootBalanceHooks(state, lootCat, uniqueCat, _ => { });
                using var cosmetics = new CosmeticsDropsEngine(state, modDir, _ => { });
                using var petAuto = new PetAutoLootEngine(state, cosmetics, null!, _ => { });
                using var settingsW = new SystemSettingsCoordinator(_ => { });
                using var campaignW = new CampaignProgressionEngine(state, settingsW, _ => { });
                using var telemetryW = new PlayerTelemetryService(campaignW, _ => { });
                using var challengesW = new ChallengesEngine(state, telemetryW, cosmetics, uniqueCat, _ => { });
                using var ladderW = new LadderService(state, campaignW, telemetryW, challengesW,
                    new BuildSnapshotService(uniqueCat.Formatter, _ => { }), _ => { });
                using var convenienceW = new ConvenienceService(state, _ => { });
                using var chatHubW = new ChatHubService(state, _ => { });
                var presetsW = new PresetManager(state, uniqueHooks, null!, null!, null!, null!, null!, null!, _ => { });
                var ctor = typeof(WebEditorServer).GetConstructors().Single();
                object? Arg(System.Reflection.ParameterInfo p) => p.Name switch
                {
                    "port" => adminPort, "modFolder" => modDir, "state" => state, "catalog" => catalog,
                    "access" => access, "log" => (Action<string>)(_ => { }),
                    "uniqueCatalog" => uniqueCat, "uniqueHooks" => uniqueHooks,
                    "lootCatalog" => lootCat, "lootHooks" => lootHooks,
                    "cosmeticsDrops" => cosmetics, "petAutoLoot" => petAuto,
                    "campaignEngine" => campaignW, "telemetryService" => telemetryW,
                    "challengesEngine" => challengesW, "ladderService" => ladderW,
                    "convenience" => convenienceW, "chatHub" => chatHubW,
                    "presets" => presetsW,
                    _ => null
                };
                using var editor = (WebEditorServer)ctor.Invoke(ctor.GetParameters().Select(Arg).ToArray());
                using var adminHttp = new System.Net.HttpListener();
                using var portalHttp = new System.Net.HttpListener();
                adminHttp.Prefixes.Add($"http://127.0.0.1:{adminPort}/");
                portalHttp.Prefixes.Add($"http://127.0.0.1:{portalPort}/");
                adminHttp.Start();
                portalHttp.Start();
                using var cts = new System.Threading.CancellationTokenSource();
                async Task Pump(System.Net.HttpListener listener, bool guest)
                {
                    while (!cts.IsCancellationRequested)
                    {
                        try
                        {
                            var ctx = await listener.GetContextAsync().WaitAsync(cts.Token);
                            _ = Task.Run(async () =>
                            {
                                try { await editor.CheckRequest(ctx, guest); }
                                catch { try { ctx.Response.Close(); } catch { } }
                            });
                        }
                        catch { break; }
                    }
                }
                var tAdmin = Pump(adminHttp, false);
                var tPortal = Pump(portalHttp, true);
                try
                {
                    using var proc = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("node")
                    {
                        ArgumentList = { Path.Combine(modDir, "Tools", "verify-wave2-browser.js"), adminPort.ToString(), portalPort.ToString() },
                        UseShellExecute = false,
                    })!;
                    await proc.WaitForExitAsync();
                    Check(proc.ExitCode == 0, "Chrome Wave 2 checks (Gem Editor CWDT + Numb autocomplete & Portal 7076 Patch Notes, 1366/1920, RU/EN)");
                }
                finally
                {
                    cts.Cancel();
                    try { adminHttp.Stop(); } catch { }
                    try { portalHttp.Stop(); } catch { }
                    try { await Task.WhenAll(tAdmin, tPortal); } catch { }
                }
            }
        }
        finally
        {
            hooks.Dispose();
            hooks.Dispose();
            state.ResetAllGems();
            state.SetPassiveTreesConfig(new PassiveTreesConfig());
        }

        // Verify vanilla cooldowns are cleanly restored after Dispose
        int cocSecAfter = catalog.SecondaryEffectRow(coc!.EffectRow)!.Value;
        Check(Program.Skills.CooldownMs(cwdt!.EffectRow, 20) == 250
            && Program.Skills.CooldownMs(cocSecAfter, 20) == 150,
            "Disposing GemBalanceHooks cleanly restores vanilla CWDT (250ms) and CoC triggered effect (150ms) cooldowns");
    }

    static async Task Wave3LootAndAutoLevelChecks(string repo)
    {
        string webRoot = Path.Combine(repo, "Mods", "Binaries", "balance-studio", "Web");
        var jsonOpts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // ---- PART 1: LOOT PIPELINE AUDIT FIXES & #2549 HOOKS ----
        var state = new BalanceStudioState(_ => { });
        var gemCat = new GemCatalogBridge();
        var fmt = StatDescriptionFormatter.Load();
        var uniqueCat = new UniqueCatalogBridge(fmt);
        var lootCat = new LootCatalogBridge(uniqueCat);
        using var settingsCoord = new SystemSettingsCoordinator(_ => { });
        string lootOwner = "studio-checks.wave3-loot";
        using var lootHooks = new LootBalanceHooks(state, lootCat, uniqueCat, _ => { }, settingsCoord);
        using var cosmo = new CosmeticsDropsEngine(state, Path.Combine(repo, "Mods", "Binaries", "balance-studio"), _ => { });
        using var antiClutter = new LootAntiClutterEngine(state, lootHooks, lootCat, gemCat, cosmo, _ => { });

        try
        {
            lootHooks.Register(lootOwner);
            antiClutter.Register(lootOwner);

            var drops = Game.Drops;
            (int Total, int Flasks, int Recovery, int Utility, int Tinctures, int Currency) RunBatch(
                LootBalanceConfig cfg, int rolls = 2000, bool container = false, MonsterRarity rarity = MonsterRarity.Rare)
            {
                state.SetLootConfig(cfg);
                var rng = new Random(20261223);
                int total = 0, flasks = 0, rec = 0, util = 0, tinc = 0, cur = 0;
                var source = new LootBalanceHooks.Source(rarity);
                for (int i = 0; i < rolls; i++)
                {
                    List<ItemDrops.Drop> list;
                    if (container)
                    {
                        list = [.. drops.Container(68, 4, 0, rng)];
                    }
                    else
                    {
                        var w = new DropWeights();
                        var rates = lootHooks.Apply(cfg, source, w);
                        list = [.. drops.Roll(68, rarity, rng, 0, rates.Quantity, rates.Rarity, 0, null, null, 1, null, 68, w)];
                    }
                    if (cfg.Categories.Flasks <= 0 || cfg.Categories.HasFlaskSubFilter)
                        LootBalanceHooks.FilterFlaskSubPools(list, cfg.Categories, rng);
                    for (int k = 0; k < list.Count; k++)
                    {
                        total++;
                        string cls = list[k].Type.Class;
                        if (LootBalanceHooks.IsRecoveryFlaskClass(cls)) { flasks++; rec++; }
                        else if (LootBalanceHooks.IsUtilityFlaskClass(cls)) { flasks++; util++; }
                        else if (LootBalanceHooks.IsTinctureClass(cls)) { flasks++; tinc++; }
                        else if (cls == "StackableCurrency") cur++;
                    }
                }
                return (total, flasks, rec, util, tinc, cur);
            }

            // 1a. Deterministic ItemDrops runs on Rare monsters & Containers for Flasks = 1.0, 0.3 (with Equip=0.5), 0.0
            var mobVanilla = RunBatch(new LootBalanceConfig(), 2000, container: false, rarity: MonsterRarity.Rare);
            var mobUser = RunBatch(new LootBalanceConfig
            {
                Global = new() { Quantity = 1.5, Rarity = 1.5 },
                Categories = new() { Flasks = 0.3, Equipment = 0.5 },
            }, 2000, container: false, rarity: MonsterRarity.Rare);
            var mob03 = RunBatch(new LootBalanceConfig
            {
                Categories = new() { Flasks = 0.3, Equipment = 0.5 },
            }, 2000, container: false, rarity: MonsterRarity.Rare);
            var mobZero = RunBatch(new LootBalanceConfig
            {
                Categories = new() { Flasks = 0.0, Equipment = 0.5 },
            }, 2000, container: false, rarity: MonsterRarity.Rare);

            var boxVanilla = RunBatch(new LootBalanceConfig(), 1000, container: true);
            var box03 = RunBatch(new LootBalanceConfig
            {
                Categories = new() { Flasks = 0.3, Equipment = 0.5 },
            }, 1000, container: true);
            var boxZero = RunBatch(new LootBalanceConfig
            {
                Categories = new() { Flasks = 0.0, Equipment = 0.5 },
            }, 1000, container: true);

            Console.WriteLine($"[WAVE3-LOOT] Rare(2000) Vanilla: flasks={mobVanilla.Flasks}/{mobVanilla.Total} ({100.0 * mobVanilla.Flasks / Math.Max(1, mobVanilla.Total):F2}%) | Flk=0.3,Eq=0.5: flasks={mob03.Flasks}/{mob03.Total} ({100.0 * mob03.Flasks / Math.Max(1, mob03.Total):F2}%) | Flk=0.3,Eq=0.5,IIQ=1.5: flasks={mobUser.Flasks}/{mobUser.Total} ({100.0 * mobUser.Flasks / Math.Max(1, mobUser.Total):F2}%) | Flk=0.0: flasks={mobZero.Flasks}/{mobZero.Total}");
            Console.WriteLine($"[WAVE3-LOOT] Container(1000x4) Vanilla: flasks={boxVanilla.Flasks}/{boxVanilla.Total} ({100.0 * boxVanilla.Flasks / Math.Max(1, boxVanilla.Total):F2}%) | Flk=0.3,Eq=0.5: flasks={box03.Flasks}/{box03.Total} ({100.0 * box03.Flasks / Math.Max(1, box03.Total):F2}%) | Flk=0.0: flasks={boxZero.Flasks}/{boxZero.Total}");

            Check(mobVanilla.Flasks > 100 && mob03.Flasks < mobVanilla.Flasks * 0.65 && mobZero.Flasks == 0,
                $"Rare monster flasks scale cleanly (1.0={mobVanilla.Flasks}, 0.3={mob03.Flasks}, 0.0={mobZero.Flasks})");
            Check(boxVanilla.Flasks > 100 && box03.Flasks < boxVanilla.Flasks * 0.65 && boxZero.Flasks == 0,
                $"Container/chest flasks honor SystemSettings drop_multiplier_flasks (1.0={boxVanilla.Flasks}, 0.3={box03.Flasks}, 0.0={boxZero.Flasks})");

            // 1b. Flask sub-pools: suppress Recovery flasks while keeping Utility flasks
            var subNoRec = RunBatch(new LootBalanceConfig
            {
                Categories = new() { Flasks = 1.0, RecoveryFlasks = 0.0, UtilityFlasks = 1.0, Tinctures = 1.0 },
            }, 1500, container: false, rarity: MonsterRarity.Rare);
            Check(subNoRec.Recovery == 0 && subNoRec.Utility > 20,
                $"Flask sub-pool suppresses Recovery flasks while keeping Utility flasks (rec={subNoRec.Recovery}, util={subNoRec.Utility})");

            // 1c. #2549 CurrencyMore backwards compatibility + IndependentMultipliers (monsters & containers)
            var curMoreRun = RunBatch(new LootBalanceConfig
            {
                Global = new() { CurrencyMore = 3.0 },
            }, 1500, container: false, rarity: MonsterRarity.Normal);
            var curBaseRun = RunBatch(new LootBalanceConfig(), 1500, container: false, rarity: MonsterRarity.Normal);
            Check(curMoreRun.Currency > curBaseRun.Currency * 2.0,
                $"Legacy Global.CurrencyMore=3.0 scales currency output ({curBaseRun.Currency} -> {curMoreRun.Currency})");

            // 1c-2. Independent category multipliers: strict independence across all 7 categories (monsters + containers)
            (int Currency, int Uniques, int Gems, int Flasks, int Equipment) RunIndep(
                LootBalanceConfig cfg, int rolls, bool container, MonsterRarity rarity = MonsterRarity.Rare, int increasedRarity = 250)
            {
                state.SetLootConfig(cfg);
                var ind = LootBalanceHooks.EffectiveIndependent(cfg);
                int cur = 0, uniq = 0, gems = 0, flk = 0, eq = 0;
                var source = new LootBalanceHooks.Source(rarity);
                var ctx = container ? DropContext.Container() : DropContext.MonsterKill(rarity, false);
                var baseChances = ItemDrops.RarityChances(container ? MonsterRarity.Rare : rarity);
                int ilvl = container ? 83 : Math.Clamp(83 + ItemDrops.ItemLevelBonus(rarity), 1, 100);
                for (int i = 0; i < rolls; i++)
                {
                    var rollRng = new Random(unchecked(20261223 + i * 7919));
                    var postRng = new Random(unchecked(98765431 + i * 6271));
                    List<ItemDrops.Drop> list;
                    DropWeights? weights = null;
                    if (container)
                    {
                        list = [.. drops.Container(83, 6, increasedRarity, rollRng)];
                    }
                    else
                    {
                        weights = new DropWeights();
                        var rates = lootHooks.Apply(cfg, source, weights);
                        list = [.. drops.Roll(83, rarity, rollRng, increasedRarity, rates.Quantity, rates.Rarity, 0, null, null, 1, null, 83, weights, ctx)];
                    }
                    if (!ind.IsDefault)
                    {
                        LootBalanceHooks.ApplyIndependentMultipliers(list, ind, drops, uniqueCat.Catalog,
                            83, ilvl, inMap: true, increasedRarity: increasedRarity, rarityMultiplier: 1.0,
                            baseChances: baseChances, ctx: ctx, weights: weights, rng: postRng,
                            applyCurrency: container, applyCardsAndScarabs: container);
                    }
                    for (int k = 0; k < list.Count; k++)
                    {
                        var d = list[k];
                        string cls = d.Type.Class;
                        if (d.Item.Rarity == ItemRarity.Unique && cls is not ("Map" or "MapKey")) uniq++;
                        else if (cls == "StackableCurrency") cur++;
                        else if (LootBalanceHooks.IsGemClass(cls)) gems++;
                        else if (LootBalanceHooks.IsAnyFlaskOrTinctureClass(cls)) flk++;
                        else if (LootBalanceHooks.IsEquipmentClass(cls)) eq++;
                    }
                }
                return (cur, uniq, gems, flk, eq);
            }

            var indBase = RunIndep(new LootBalanceConfig(), 3000, container: false, rarity: MonsterRarity.Rare, increasedRarity: 250);
            var indFlk03 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Flasks = 0.3 } }, 3000, container: false, rarity: MonsterRarity.Rare, increasedRarity: 250);
            var indEq02 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Equipment = 0.2 } }, 3000, container: false, rarity: MonsterRarity.Rare, increasedRarity: 250);
            var indUniq3 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Uniques = 3.0 } }, 3000, container: false, rarity: MonsterRarity.Rare, increasedRarity: 250);
            var indUniq0 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Uniques = 0.0 } }, 3000, container: false, rarity: MonsterRarity.Rare, increasedRarity: 250);
            var indCur25 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Currency = 2.5 } }, 3000, container: false, rarity: MonsterRarity.Rare, increasedRarity: 250);
            var indCur03 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Currency = 0.3 } }, 3000, container: false, rarity: MonsterRarity.Rare, increasedRarity: 250);
            var indGem3 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Gems = 3.0 } }, 3000, container: false, rarity: MonsterRarity.Rare, increasedRarity: 250);

            var boxIndBase = RunIndep(new LootBalanceConfig(), 1000, container: true, increasedRarity: 250);
            var boxIndFlk03 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Flasks = 0.3 } }, 1000, container: true, increasedRarity: 250);
            var boxIndEq02 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Equipment = 0.2 } }, 1000, container: true, increasedRarity: 250);
            var boxIndUniq3 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Uniques = 3.0 } }, 1000, container: true, increasedRarity: 250);
            var boxIndUniq0 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Uniques = 0.0 } }, 1000, container: true, increasedRarity: 250);
            var boxIndCur25 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Currency = 2.5 } }, 1000, container: true, increasedRarity: 250);
            var boxIndCur03 = RunIndep(new LootBalanceConfig { IndependentMultipliers = new() { Currency = 0.3 } }, 1000, container: true, increasedRarity: 250);

            Console.WriteLine($"[INDEP-LOOT] Mob(3000 Rare) Vanilla: Cur={indBase.Currency}, Uniq={indBase.Uniques}, Gem={indBase.Gems}, Flk={indBase.Flasks}, Eq={indBase.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Mob Flasks×0.3:         Cur={indFlk03.Currency}, Uniq={indFlk03.Uniques}, Gem={indFlk03.Gems}, Flk={indFlk03.Flasks}, Eq={indFlk03.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Mob Equip×0.2:          Cur={indEq02.Currency}, Uniq={indEq02.Uniques}, Gem={indEq02.Gems}, Flk={indEq02.Flasks}, Eq={indEq02.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Mob Uniques×3.0:        Cur={indUniq3.Currency}, Uniq={indUniq3.Uniques}, Gem={indUniq3.Gems}, Flk={indUniq3.Flasks}, Eq={indUniq3.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Mob Uniques×0.0:        Cur={indUniq0.Currency}, Uniq={indUniq0.Uniques}, Gem={indUniq0.Gems}, Flk={indUniq0.Flasks}, Eq={indUniq0.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Mob Currency×2.5:       Cur={indCur25.Currency}, Uniq={indCur25.Uniques}, Gem={indCur25.Gems}, Flk={indCur25.Flasks}, Eq={indCur25.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Mob Currency×0.3:       Cur={indCur03.Currency}, Uniq={indCur03.Uniques}, Gem={indCur03.Gems}, Flk={indCur03.Flasks}, Eq={indCur03.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Mob Gems×3.0:           Cur={indGem3.Currency}, Uniq={indGem3.Uniques}, Gem={indGem3.Gems}, Flk={indGem3.Flasks}, Eq={indGem3.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Box(1000×6) Vanilla:    Cur={boxIndBase.Currency}, Uniq={boxIndBase.Uniques}, Gem={boxIndBase.Gems}, Flk={boxIndBase.Flasks}, Eq={boxIndBase.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Box Flasks×0.3:         Cur={boxIndFlk03.Currency}, Uniq={boxIndFlk03.Uniques}, Gem={boxIndFlk03.Gems}, Flk={boxIndFlk03.Flasks}, Eq={boxIndFlk03.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Box Equip×0.2:          Cur={boxIndEq02.Currency}, Uniq={boxIndEq02.Uniques}, Gem={boxIndEq02.Gems}, Flk={boxIndEq02.Flasks}, Eq={boxIndEq02.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Box Uniques×3.0:        Cur={boxIndUniq3.Currency}, Uniq={boxIndUniq3.Uniques}, Gem={boxIndUniq3.Gems}, Flk={boxIndUniq3.Flasks}, Eq={boxIndUniq3.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Box Uniques×0.0:        Cur={boxIndUniq0.Currency}, Uniq={boxIndUniq0.Uniques}, Gem={boxIndUniq0.Gems}, Flk={boxIndUniq0.Flasks}, Eq={boxIndUniq0.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Box Currency×2.5:       Cur={boxIndCur25.Currency}, Uniq={boxIndCur25.Uniques}, Gem={boxIndCur25.Gems}, Flk={boxIndCur25.Flasks}, Eq={boxIndCur25.Equipment}");
            Console.WriteLine($"[INDEP-LOOT] Box Currency×0.3:       Cur={boxIndCur03.Currency}, Uniq={boxIndCur03.Uniques}, Gem={boxIndCur03.Gems}, Flk={boxIndCur03.Flasks}, Eq={boxIndCur03.Equipment}");

            // Flasks x0.3: flasks drop ~3x less, zero change to currency/uniques/gems/equipment
            Check(indFlk03.Flasks > 0 && indFlk03.Flasks < indBase.Flasks * 0.40 && indFlk03.Flasks > indBase.Flasks * 0.20
                && indFlk03.Currency == indBase.Currency && indFlk03.Uniques == indBase.Uniques
                && indFlk03.Gems == indBase.Gems && indFlk03.Equipment == indBase.Equipment,
                $"Mob Independent Flasks×0.3 trims only flasks without affecting other categories");
            Check(boxIndFlk03.Flasks > 0 && boxIndFlk03.Flasks < boxIndBase.Flasks * 0.40
                && boxIndFlk03.Currency == boxIndBase.Currency && boxIndFlk03.Uniques == boxIndBase.Uniques
                && boxIndFlk03.Gems == boxIndBase.Gems && boxIndFlk03.Equipment == boxIndBase.Equipment,
                $"Container Independent Flasks×0.3 trims only flasks without affecting other categories");

            // Equipment x0.2: non-unique equipment drops ~5x less, uniques & currency untouched
            Check(indEq02.Equipment > 0 && indEq02.Equipment < indBase.Equipment * 0.28 && indEq02.Equipment > indBase.Equipment * 0.14
                && indEq02.Uniques == indBase.Uniques && indEq02.Currency == indBase.Currency
                && indEq02.Flasks == indBase.Flasks && indEq02.Gems == indBase.Gems,
                $"Mob Independent Equipment×0.2 trims only non-unique equipment without hurting uniques/currency");
            Check(boxIndEq02.Equipment > 0 && boxIndEq02.Equipment < boxIndBase.Equipment * 0.28
                && boxIndEq02.Uniques == boxIndBase.Uniques && boxIndEq02.Currency == boxIndBase.Currency
                && boxIndEq02.Flasks == boxIndBase.Flasks && boxIndEq02.Gems == boxIndBase.Gems,
                $"Container Independent Equipment×0.2 trims only non-unique equipment without hurting uniques/currency");

            // Uniques x3.0 & x0.0: scales uniques ~3x / disables random uniques without altering non-unique equipment
            Check(indBase.Uniques > 20 && indUniq3.Uniques == indBase.Uniques * 3
                && indUniq3.Equipment == indBase.Equipment && indUniq3.Currency == indBase.Currency
                && indUniq3.Flasks == indBase.Flasks && indUniq3.Gems == indBase.Gems,
                $"Mob Independent Uniques×3.0 triples uniques without inflating non-unique gear");
            Check(indUniq0.Uniques == 0
                && indUniq0.Equipment == indBase.Equipment && indUniq0.Currency == indBase.Currency
                && indUniq0.Flasks == indBase.Flasks && indUniq0.Gems == indBase.Gems,
                $"Mob Independent Uniques×0.0 disables random uniques without changing other drops");
            Check(boxIndBase.Uniques > 20 && boxIndUniq3.Uniques == boxIndBase.Uniques * 3
                && boxIndUniq3.Equipment == boxIndBase.Equipment && boxIndUniq3.Currency == boxIndBase.Currency
                && boxIndUniq0.Uniques == 0 && boxIndUniq0.Equipment == boxIndBase.Equipment,
                $"Container Independent Uniques×3.0/×0.0 scale uniques cleanly without changing other drops");

            // Boss-exclusive (EncounterOnly) unique is preserved even when Uniques=0.0
            var dyingSun = uniqueCat.Catalog.Create("Dying Sun", new Random(7));
            if (dyingSun is not null && Program.Items!.ByHash(dyingSun.TypeHash) is { } dyingSunType)
            {
                var bossList = new List<ItemDrops.Drop> { new(dyingSun, dyingSunType) };
                LootBalanceHooks.ApplyIndependentMultipliers(bossList, new IndependentLootMultipliers { Uniques = 0.0 },
                    drops, uniqueCat.Catalog, 83, 85, true, 0, 1.0, ItemDrops.RarityChances(MonsterRarity.Unique),
                    DropContext.MonsterKill(MonsterRarity.Unique, true), null, new Random(1), false, false);
                Check(bossList.Count == 1, "Encounter-only boss unique (Dying Sun) is preserved when IndependentMultipliers.Uniques=0.0");
            }

            // Currency x2.5 & x0.3 (monsters via CurrencyMore, containers via ApplyIndependentMultipliers)
            Check(indCur25.Currency > indBase.Currency * 2.1 && indCur25.Currency < indBase.Currency * 2.9
                && Math.Abs(indCur25.Flasks - indBase.Flasks) <= Math.Max(30, indBase.Flasks * 0.12)
                && Math.Abs(indCur25.Equipment - indBase.Equipment) <= Math.Max(80, indBase.Equipment * 0.08),
                $"Mob Independent Currency×2.5 scales currency up without skewing flasks/equipment");
            Check(indCur03.Currency > 0 && indCur03.Currency < indBase.Currency * 0.42
                && Math.Abs(indCur03.Flasks - indBase.Flasks) <= Math.Max(30, indBase.Flasks * 0.12)
                && Math.Abs(indCur03.Equipment - indBase.Equipment) <= Math.Max(80, indBase.Equipment * 0.08),
                $"Mob Independent Currency×0.3 scales currency down without skewing flasks/equipment");
            Check(boxIndCur25.Currency > boxIndBase.Currency * 2.2 && boxIndCur25.Currency < boxIndBase.Currency * 2.8
                && boxIndCur25.Flasks == boxIndBase.Flasks && boxIndCur25.Equipment == boxIndBase.Equipment && boxIndCur25.Uniques == boxIndBase.Uniques
                && boxIndCur03.Currency > 0 && boxIndCur03.Currency < boxIndBase.Currency * 0.40
                && boxIndCur03.Flasks == boxIndBase.Flasks && boxIndCur03.Equipment == boxIndBase.Equipment && boxIndCur03.Uniques == boxIndBase.Uniques,
                $"Container Independent Currency×2.5/×0.3 scale only currency with zero skew to other categories");
            Check(indGem3.Gems == indBase.Gems * 3
                && indGem3.Currency == indBase.Currency && indGem3.Uniques == indBase.Uniques
                && indGem3.Flasks == indBase.Flasks && indGem3.Equipment == indBase.Equipment,
                $"Mob Independent Gems×3.0 triples gems with zero skew to other categories");

            // Legacy JSON migration (CurrencyMore / Categories.Cards / Categories.Scarabs -> IndependentMultipliers) & neutrality
            var migratedLoot = BalanceStudioState.ParseLootJson(
                """{"global":{"currencyMore":2.5},"categories":{"cards":1.8,"scarabs":2.2}}""");
            Check(Math.Abs(migratedLoot.IndependentMultipliers.Currency - 2.5) < 1e-6
                && Math.Abs(migratedLoot.IndependentMultipliers.DivinationCards - 1.8) < 1e-6
                && Math.Abs(migratedLoot.IndependentMultipliers.Scarabs - 2.2) < 1e-6
                && Math.Abs(migratedLoot.Global.CurrencyMore - 1.0) < 1e-6
                && Math.Abs(migratedLoot.Categories.Cards - 1.0) < 1e-6
                && Math.Abs(migratedLoot.Categories.Scarabs - 1.0) < 1e-6,
                "Legacy JSON migrates CurrencyMore/Categories.Cards/Scarabs cleanly into IndependentMultipliers");
            var neutralLoot = BalanceStudioState.ParseLootJson("{}");
            Check(neutralLoot.IsEmpty && neutralLoot.IndependentMultipliers.IsDefault,
                "Neutral loot JSON keeps IndependentMultipliers at 1.0 and IsEmpty=true");
            var clampedLoot = BalanceStudioState.NormalizeLoot(new LootBalanceConfig
            {
                IndependentMultipliers = new() { Uniques = 99, Flasks = -5, Gems = double.NaN },
            });
            Check(Math.Abs(clampedLoot.IndependentMultipliers.Uniques - 10.0) < 1e-6
                && Math.Abs(clampedLoot.IndependentMultipliers.Flasks - 0.0) < 1e-6
                && Math.Abs(clampedLoot.IndependentMultipliers.Gems - 1.0) < 1e-6,
                "IndependentMultipliers clamps out-of-range and NaN values safely");

            // /bs_loot_info chat summary + PatchNotes RU/EN for IndependentMultipliers
            state.SetLootConfig(new LootBalanceConfig
            {
                IndependentMultipliers = new() { Uniques = 3.0, Flasks = 0.3, Currency = 2.5, Equipment = 0.2 },
            });
            string lootInfoSummary = lootHooks.BuildChatSummary();
            Check(lootInfoSummary.Contains("Indep(") && lootInfoSummary.Contains("Uniq×3") && lootInfoSummary.Contains("Flk×0.3"),
                $"/bs_loot_info reports active IndependentMultipliers: {lootInfoSummary}");
            var pnIndEn = new PatchNotes(false, "IndepEn", 1, webRoot);
            pnIndEn.Build(state.Current, new AccessConfig(), gemCat);
            var pnIndRu = new PatchNotes(true, "IndepRu", 1, webRoot);
            pnIndRu.Build(state.Current, new AccessConfig(), gemCat);
            bool indEnCyr = pnIndEn.Sections.SelectMany(s => s.Entries)
                .Any(e => e.Label.Any(c => c is >= '\u0400' and <= '\u04FF')
                    || (e.After?.Any(c => c is >= '\u0400' and <= '\u04FF') ?? false));
            Check(!indEnCyr && pnIndEn.Text.Contains("Unique Items") && pnIndRu.Text.Contains("Уникальные предметы"),
                "IndependentMultipliers PatchNotes localize cleanly in RU & EN with 0 Cyrillic in EN");

            // 1d. #2549 TierPicksHook + Game.GroundItemViewCellsHook + AreaQuantityRarity + clean restore
            state.SetLootConfig(new LootBalanceConfig
            {
                Global = new() { AreaIiqBonusPct = 40, AreaIirBonusPct = 100 },
                TierPicks = new() { CurrencyStrength = 2.0, CardStrength = 1.0, UniqueStrength = 0.5 },
            });
            Check(ItemDrops.TierPicksHook is not null
                && Math.Abs(ItemDrops.TierPicksHook!(ItemDrops.TieredPick.Currency, 2.5) - 4.0) < 1e-6
                && Math.Abs(ItemDrops.TierPicksHook!(ItemDrops.TieredPick.Card, 2.0) - 2.0) < 1e-6
                && Math.Abs(ItemDrops.TierPicksHook!(ItemDrops.TieredPick.Unique, 1.0) - 1.0) < 1e-6,
                "ItemDrops.TierPicksHook active with expected IIR scaling");

            state.SetLootAntiClutterConfig(new LootAntiClutterConfig { GroundItemViewCells = 95 });
            Check(Game.GroundItemViewCellsHook is not null && Game.GroundItemViewCellsHook!(null!, 126) == 95,
                "Game.GroundItemViewCellsHook applies configured radius");

            // PatchNotes RU & EN (0 Cyrillic in EN)
            var pnEn = new PatchNotes(false, "Wave3Test", 1, webRoot);
            pnEn.Build(state.Current, new AccessConfig(), gemCat);
            var pnRu = new PatchNotes(true, "Wave3Test", 1, webRoot);
            pnRu.Build(state.Current, new AccessConfig(), gemCat);
            bool hasCyrillicEn = pnEn.Sections.SelectMany(s => s.Entries)
                .Any(e => e.Label.Any(c => c is >= '\u0400' and <= '\u04FF')
                    || (e.After?.Any(c => c is >= '\u0400' and <= '\u04FF') ?? false));
            Check(!hasCyrillicEn && pnRu.Sections.Any(s => s.Id == "loot"),
                "Wave 3 Loot PatchNotes build cleanly in RU and EN with 0 Cyrillic in EN");

            state.ResetAllLoot();
            Check(ItemDrops.TierPicksHook is null && Game.GroundItemViewCellsHook is null
                && Math.Abs(SystemSettings.Default.DropMultiplier("flasks") - 1.0) < 1e-6,
                "ResetAllLoot cleanly clears TierPicksHook, GroundItemViewCellsHook, and SystemSettings drop_multiplier_flasks");
        }
        finally
        {
            antiClutter.Dispose();
            lootHooks.Dispose();
            state.ResetAllLoot();
        }

        // ---- PART 2: AUTO-LEVEL GEMS CAPS, CWDT GUARD, DELAY & CHAT COMMANDS ----
        var items = Program.Items!;
        var skills = Program.Skills!;
        var bodyBase = items.All.First(t => t.Class == "Body Armour" && t.Supported && t.DropLevel <= 5);
        var helmBase = items.All.First(t => t.Class == "Helmet" && t.Supported && t.DropLevel <= 5);
        var cwdtBase = items.All.First(t => t.Supported && t.Name.Equals("Cast when Damage Taken Support", StringComparison.OrdinalIgnoreCase));
        var cwdtType = items.Gem(cwdtBase)!;
        var precBase = items.All.First(t => t.Supported && t.Name.Equals("Precision", StringComparison.OrdinalIgnoreCase));
        var precType = items.Gem(precBase)!;
        var moltenBase = items.All.First(t => t.Supported && t.Name.Equals("Molten Shell", StringComparison.OrdinalIgnoreCase));
        var moltenType = items.Gem(moltenBase)!;

        // Pick Molten Shell level whose next level exceeds CWDT Lv.5's max req level (46)
        int cwdtEffRow = cwdtType.Variant(0).Effect;
        var cwdtLv1Gem = ItemCatalog.Create(cwdtBase) with { GemExperience = 0 };
        var cwdtLv5Gem = ItemCatalog.Create(cwdtBase) with { GemExperience = cwdtType.ExperienceFor(5) };
        int cwdtLv1RealReq = skills.PlayerLevelReq(cwdtEffRow, 1);
        int cwdtLv5RealReq = skills.PlayerLevelReq(cwdtEffRow, 5);
        int cwdtLv5Cap = AutoLevelGemsEngine.GetCwdtMaxSupportedReqLevel(items, skills, cwdtLv5Gem, cwdtEffRow);
        Check(cwdtLv5Cap == cwdtLv5RealReq,
            $"GetCwdtMaxSupportedReqLevel matches vanilla PlayerLevelReq for CWDT Lv.5 (got {cwdtLv5Cap}, req {cwdtLv5RealReq})");

        // Regression guard: GemSupports.cs enforces PlayerLevelReq and ignores the informational stat
        // local_support_gem_max_skill_level_requirement_to_support. Raising it (e.g. 38 -> 74) must NOT
        // let linked gems over-level and break the CWDT link; lowering it below PlayerLevelReq uses the tighter cap.
        {
            var cwdtGuardState = new BalanceStudioState(_ => { });
            string cwdtHookOwner = GameArea.Current?.League?.Modules.FirstOrDefault() ?? "studio-checks.cwdt-stat-cap";
            using var cwdtHooks = new GemBalanceHooks(cwdtGuardState, gemCat);
            var prevActing = Program.ActingPlayer.Value;
            var prevView = Program.ViewOf.Value;
            try
            {
                cwdtHooks.Register(cwdtHookOwner);
                Program.ActingPlayer.Value = null;
                Program.ViewOf.Value = null;

                cwdtGuardState.SetGemOverride("SupportCastWhenDamageTaken", new GemOverride
                {
                    StatOverrides = new() { ["local_support_gem_max_skill_level_requirement_to_support"] = 74 },
                });
                int raisedCap = AutoLevelGemsEngine.GetCwdtMaxSupportedReqLevel(items, skills, cwdtLv1Gem, cwdtEffRow);
                Check(raisedCap == cwdtLv1RealReq,
                    $"CWDT guard stays clamped to real PlayerLevelReq ({cwdtLv1RealReq}) when informational stat is raised to 74 (got {raisedCap})");

                cwdtGuardState.SetGemOverride("SupportCastWhenDamageTaken", new GemOverride
                {
                    StatOverrides = new() { ["local_support_gem_max_skill_level_requirement_to_support"] = 30 },
                });
                int loweredCap = AutoLevelGemsEngine.GetCwdtMaxSupportedReqLevel(items, skills, cwdtLv1Gem, cwdtEffRow);
                Check(loweredCap == Math.Min(cwdtLv1RealReq, 30),
                    $"CWDT guard uses Math.Min(PlayerLevelReq, statCap) when informational stat is lowered to 30 (got {loweredCap})");
            }
            finally
            {
                Program.ActingPlayer.Value = prevActing;
                Program.ViewOf.Value = prevView;
            }
        }
        int moltenEffRow = moltenType.Variant(0).Effect;
        int moltenMaxOkLevel = 1;
        for (int lv = 1; lv < moltenType.MaxLevel; lv++)
        {
            if (skills.PlayerLevelReq(moltenEffRow, lv) <= cwdtLv5Cap) moltenMaxOkLevel = lv;
            else break;
        }
        Check(moltenMaxOkLevel >= 2 && moltenMaxOkLevel < moltenType.MaxLevel
            && skills.PlayerLevelReq(moltenEffRow, moltenMaxOkLevel + 1) > cwdtLv5Cap,
            $"Found Molten Shell boundary for CWDT Lv.5 cap={cwdtLv5Cap}: maxOk={moltenMaxOkLevel}");

        // Neutrality check when AutoLevelGems == false
        var neutralConv = ConvenienceConfig.Normalize(JsonSerializer.Deserialize<ConvenienceConfig>(
            """{"autoLevelGems":false,"autoLevelProtectCwdtLinks":true,"autoLevelDelaySeconds":10,"autoLevelDefaultCaps":{"Precision":1}}""", jsonOpts));
        Check(!neutralConv.AnyActive && neutralConv.IsDefault && neutralConv.ActiveCount == 0,
            "ConvenienceConfig stays strictly neutral when AutoLevelGems is false even if sub-options are populated");

        string capsPath = Path.Combine(Path.GetTempPath(), $"bs-wave3-gemcaps-{Guid.NewGuid():N}.json");
        string charA = $"Wave3GemA_{Guid.NewGuid():N}"[..18];
        string charB = $"Wave3GemB_{Guid.NewGuid():N}"[..18];
        string gemOwner = "studio-checks.wave3-autolevel";
        var convState = new BalanceStudioState(_ => { });
        var gemEngine = new AutoLevelGemsEngine(convState, _ => { }, capsPath, gemCat);

        var wave3League = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
            new HashSet<string> { gemOwner });
        Player MakeTestPlayer(string name)
        {
            var layout = new AreaLayout(1, "1_1_2", 50, 50, 1, 1, (_, _) => true, []);
            var p = new Player(layout, 2, 2) { Instance = new(), LeagueModule = wave3League };
            Program.DriveByServer(p, "wave3", new ServerDriven(EarnsProgress: true));
            p.Character.Account = "wave3_acc";
            p.Character.Name = name;
            p.Character.Id = Guid.NewGuid();
            p.Character.Experience = CharacterStats.ExperienceFor(80);
            p.Pools = p.Pools with { Level = 80, Strength = 300, Dexterity = 300, Intelligence = 300 };
            CharacterSaves.Write(name, new CharacterSaves.Save([]));
            return p;
        }

        var playerA = MakeTestPlayer(charA);
        var playerB = MakeTestPlayer(charB);

        try
        {
            using var attrBonus = GameEvents.RequirementAttribute.Add(gemOwner, (subject, _, _) =>
                ReferenceEquals(subject, playerA) || ReferenceEquals(subject, playerB) ? 300 : null);
            gemEngine.Register(gemOwner);
            convState.SetConvenienceConfig(new ConvenienceConfig
            {
                AutoLevelGems = true,
                AutoLevelProtectCwdtLinks = true,
                AutoLevelDelaySeconds = 0,
            });

            var invA = Game.ItemsOf(playerA);
            var cwdtGem = ItemCatalog.Create(cwdtBase) with { GemExperience = cwdtType.ExperienceFor(2) - 1 };
            var precGem = ItemCatalog.Create(precBase) with { GemExperience = precType.ExperienceFor(2) - 1 };
            var moltenLinked = ItemCatalog.Create(moltenBase) with { GemExperience = moltenType.ExperienceFor(moltenMaxOkLevel + 1) - 1 };
            var moltenUnlinked = ItemCatalog.Create(moltenBase) with { GemExperience = moltenType.ExperienceFor(moltenMaxOkLevel + 1) - 1 };

            // Body armour: sockets 0 & 1 linked ([2, 1]) -> CWDT + Molten Shell linked, socket 2 -> Precision unlinked
            var body = ItemCatalog.Create(bodyBase) with
            {
                Sockets = [new(SocketColour.Red, cwdtGem), new(SocketColour.Red, moltenLinked), new(SocketColour.Green, precGem)],
                Links = [2, 1],
            };
            invA.Add(PlayerInventories.BodyArmour, 0, 0, body);
            // Helmet: unlinked Molten Shell in separate item
            var helm = ItemCatalog.Create(helmBase) with
            {
                Sockets = [new(SocketColour.Red, moltenUnlinked)],
                Links = [1],
            };
            invA.Add(PlayerInventories.Helmet, 0, 0, helm);

            // 2a. /bs_gemcap cwdt 5 -> CWDT levels from 1 to 5 and stops permanently at 5
            string setReply = gemEngine.ExecuteGemCapCommand(playerA, ["cwdt", "5"]);
            Check(setReply.Contains("5") && setReply.Contains("Cast when Damage Taken"),
                $"/bs_gemcap cwdt 5 accepted: {setReply}");
            // Lock Precision at current level 1 via stop
            string stopReply = gemEngine.ExecuteGemCapCommand(playerA, ["precision", "stop"]);
            Check(stopReply.Contains("Precision") && stopReply.Contains("1"),
                $"/bs_gemcap precision stop accepted: {stopReply}");
            // Disambiguation on ambiguous substring "s" (matches Cast when Damage Taken Support, Molten Shell, Precision)
            string ambigReply = gemEngine.ExecuteGemCapCommand(playerA, ["s", "5"]);
            Check(ambigReply.Contains("#1") && ambigReply.Contains("#2"),
                $"/bs_gemcap ambiguous query lists indices without modifying: {ambigReply}");

            double clock = 1.0;
            for (int step = 0; step < 8; step++)
            {
                // Keep CWDT ready for next level up to Lv.7
                var curBody = invA.Items(PlayerInventories.BodyArmour).Single();
                int curCwdtLv = items.GemLevel(curBody.Item.Sockets[0].Gem!);
                if (curCwdtLv < 7)
                {
                    invA.Change(PlayerInventories.BodyArmour, curBody.Id, it =>
                    {
                        var sk = it.Sockets.ToArray();
                        sk[0] = sk[0] with { Gem = sk[0].Gem! with { GemExperience = cwdtType.ExperienceFor(curCwdtLv + 1) - 1 } };
                        return it with { Sockets = sk };
                    });
                }
                gemEngine.MarkDirty(playerA, invalidateCache: true);
                await gemEngine.TickAsync(playerA, clock);
                clock += 1.5;
            }

            var finalBody = invA.Items(PlayerInventories.BodyArmour).Single().Item;
            var finalHelm = invA.Items(PlayerInventories.Helmet).Single().Item;
            int cwdtLv = items.GemLevel(finalBody.Sockets[0].Gem!);
            int moltenLinkedLv = items.GemLevel(finalBody.Sockets[1].Gem!);
            int precLv = items.GemLevel(finalBody.Sockets[2].Gem!);
            int moltenUnlinkedLv = items.GemLevel(finalHelm.Sockets[0].Gem!);

            Check(cwdtLv == 5, $"CWDT capped at 5 via /bs_gemcap cwdt 5 (got Lv.{cwdtLv})");
            Check(precLv == 1, $"Precision stopped at Lv.1 via /bs_gemcap precision stop (got Lv.{precLv})");
            Check(moltenLinkedLv == moltenMaxOkLevel,
                $"Molten Shell linked with CWDT Lv.5 stopped at Lv.{moltenMaxOkLevel} (got Lv.{moltenLinkedLv})");
            Check(moltenUnlinkedLv == moltenMaxOkLevel + 1,
                $"Unlinked Molten Shell in helmet continued leveling to Lv.{moltenMaxOkLevel + 1} (got Lv.{moltenUnlinkedLv})");

            // 2b. /bs_gemcap precision off resumes leveling Precision
            string offReply = gemEngine.ExecuteGemCapCommand(playerA, ["precision", "off"]);
            Check(offReply.Contains("Precision"), $"/bs_gemcap precision off accepted: {offReply}");
            await gemEngine.TickAsync(playerA, clock);
            clock += 1.5;
            int precAfterOff = items.GemLevel(invA.Items(PlayerInventories.BodyArmour).Single().Item.Sockets[2].Gem!);
            Check(precAfterOff == 2, $"Precision resumed leveling to Lv.2 after /bs_gemcap precision off (got Lv.{precAfterOff})");

            // 2c. Personal pause affects only playerA, NOT playerB
            var invB = Game.ItemsOf(playerB);
            var helmB = ItemCatalog.Create(helmBase) with
            {
                Sockets = [new(SocketColour.Green, ItemCatalog.Create(precBase) with { GemExperience = precType.ExperienceFor(2) - 1 })],
                Links = [1],
            };
            invB.Add(PlayerInventories.Helmet, 0, 0, helmB);

            gemEngine.ExecuteGemCapCommand(playerA, ["pause"]);
            // Make Precision ready for Lv.3 on playerA
            var bodyForPause = invA.Items(PlayerInventories.BodyArmour).Single();
            invA.Change(PlayerInventories.BodyArmour, bodyForPause.Id, it =>
            {
                var sk = it.Sockets.ToArray();
                sk[2] = sk[2] with { Gem = sk[2].Gem! with { GemExperience = precType.ExperienceFor(3) - 1 } };
                return it with { Sockets = sk };
            });
            gemEngine.MarkDirty(playerA, invalidateCache: true);
            gemEngine.MarkDirty(playerB, invalidateCache: true);
            await gemEngine.TickAsync(playerA, clock);
            await gemEngine.TickAsync(playerB, clock);
            clock += 1.5;

            int precAPaused = items.GemLevel(invA.Items(PlayerInventories.BodyArmour).Single().Item.Sockets[2].Gem!);
            int precBActive = items.GemLevel(invB.Items(PlayerInventories.Helmet).Single().Item.Sockets[0].Gem!);
            Check(precAPaused == 2 && precBActive == 2,
                $"Personal pause stops only playerA (A={precAPaused}, B={precBActive})");

            // 2d. Persistence across engine reload + personal cap priority over server default cap
            using (var reloadedEngine = new AutoLevelGemsEngine(convState, _ => { }, capsPath, gemCat))
            {
                Check(reloadedEngine.IsCharacterPaused(playerA) && !reloadedEngine.IsCharacterPaused(playerB),
                    "Personal pause persisted across AutoLevelGemsEngine reload");
                var listA = reloadedEngine.ListSocketedGems(playerA);
                var cwdtInfo = listA.First(g => g.Name.Equals("Cast when Damage Taken Support", StringComparison.OrdinalIgnoreCase));
                Check(cwdtInfo.EffectiveCap == 5 && cwdtInfo.CapFromPersonal,
                    "Personal CWDT cap=5 persisted across AutoLevelGemsEngine reload");
            }

            // Resume playerA, set server cap Precision=2 and personal cap Precision=4 -> personal wins -> Precision levels to 3
            gemEngine.ExecuteGemCapCommand(playerA, ["resume"]);
            convState.SetConvenienceConfig(new ConvenienceConfig
            {
                AutoLevelGems = true,
                AutoLevelProtectCwdtLinks = true,
                AutoLevelDelaySeconds = 0,
                AutoLevelDefaultCaps = new(StringComparer.OrdinalIgnoreCase) { ["Precision"] = 2 },
            });
            gemEngine.ExecuteGemCapCommand(playerA, ["precision", "4"]);
            await gemEngine.TickAsync(playerA, clock);
            clock += 1.5;
            int precPriority = items.GemLevel(invA.Items(PlayerInventories.BodyArmour).Single().Item.Sockets[2].Gem!);
            Check(precPriority == 3, $"Personal cap (4) overrides server default cap (2) (got Lv.{precPriority})");

            // 2e. Delay timer (5s) holds gem until timer expires and respects manual PKM lock during delay window
            convState.SetConvenienceConfig(new ConvenienceConfig
            {
                AutoLevelGems = true,
                AutoLevelProtectCwdtLinks = true,
                AutoLevelDelaySeconds = 5,
            });
            var bodyForDelay = invA.Items(PlayerInventories.BodyArmour).Single();
            invA.Change(PlayerInventories.BodyArmour, bodyForDelay.Id, it =>
            {
                var sk = it.Sockets.ToArray();
                sk[2] = sk[2] with { Gem = sk[2].Gem! with { GemExperience = precType.ExperienceFor(4) - 1 } };
                return it with { Sockets = sk };
            });
            gemEngine.MarkDirty(playerA, invalidateCache: true);
            await gemEngine.TickAsync(playerA, 100.0); // starts 5s timer
            await gemEngine.TickAsync(playerA, 102.0); // only 2s elapsed
            await gemEngine.TickAsync(playerA, 104.5); // only 4.5s elapsed
            int precMidDelay = items.GemLevel(invA.Items(PlayerInventories.BodyArmour).Single().Item.Sockets[2].Gem!);
            Check(precMidDelay == 3, $"Delay 5s prevents auto-level before timer expires (got Lv.{precMidDelay})");

            // Manual right-click lock during delay window blocks leveling even after 5s elapses
            invA.Change(PlayerInventories.BodyArmour, bodyForDelay.Id, it =>
            {
                var sk = it.Sockets.ToArray();
                sk[2] = sk[2] with { Gem = sk[2].Gem! with { GemFlags = 4 } };
                return it with { Sockets = sk };
            });
            await gemEngine.TickAsync(playerA, 106.0);
            int precLockedDuringDelay = items.GemLevel(invA.Items(PlayerInventories.BodyArmour).Single().Item.Sockets[2].Gem!);
            Check(precLockedDuringDelay == 3, $"Manual PKM lock during delay prevents auto-level (got Lv.{precLockedDuringDelay})");

            // Unlock and wait full delay -> levels to 4
            invA.Change(PlayerInventories.BodyArmour, bodyForDelay.Id, it =>
            {
                var sk = it.Sockets.ToArray();
                sk[2] = sk[2] with { Gem = sk[2].Gem! with { GemFlags = 0 } };
                return it with { Sockets = sk };
            });
            gemEngine.MarkDirty(playerA, invalidateCache: true);
            await gemEngine.TickAsync(playerA, 200.0); // restarts timer
            await gemEngine.TickAsync(playerA, 205.5); // >5s elapsed -> levels!
            int precAfterDelay = items.GemLevel(invA.Items(PlayerInventories.BodyArmour).Single().Item.Sockets[2].Gem!);
            Check(precAfterDelay == 4, $"Unlocked gem levels to Lv.4 after 5s delay expires (got Lv.{precAfterDelay})");

            // PatchNotes RU & EN for AutoLevelGems sub-settings (0 Cyrillic in EN)
            var pnConvEn = new PatchNotes(false, "Wave3Conv", 1, webRoot);
            pnConvEn.Build(convState.Current, new AccessConfig(), gemCat);
            bool convEnCyr = pnConvEn.Sections.SelectMany(s => s.Entries)
                .Any(e => e.Label.Any(c => c is >= '\u0400' and <= '\u04FF')
                    || (e.After?.Any(c => c is >= '\u0400' and <= '\u04FF') ?? false));
            Check(!convEnCyr, "Wave 3 Convenience PatchNotes have 0 Cyrillic in EN");
        }
        finally
        {
            gemEngine.Dispose();
            gemEngine.Dispose();
            Check(GameEventOwners.Count(gemOwner) == 0, "AutoLevelGemsEngine Wave 3 Dispose released all hooks");
            PlayerInventories.Forget(charA);
            PlayerInventories.Forget(charB);
            try { if (File.Exists(capsPath)) File.Delete(capsPath); } catch { }
        }
    }

    static void DifficultyOverhaulChecks(string repo)
    {
        string webRoot = Path.Combine(repo, "Mods", "Binaries", "balance-studio", "Web");
        var logs = new List<string>();
        var state = new BalanceStudioState(logs.Add);
        using var settings = new SystemSettingsCoordinator(logs.Add);
        using var engine = new MonsterDifficultyEngine(state, settings, logs.Add, (_, _, _) => { });

        static SpawnedMonster MkMob(uint id, string varietyId, byte level, byte rarity = 0, uint hp = 1000) =>
            new(varietyId, new GameServer.Core.World.PlayerWalk(50, 50, 2), 1, 1, hp)
            {
                ObjectId = id,
                Variety = new MonsterCatalog.Variety(0, varietyId, varietyId, "", null, null),
                Level = level,
                Rarity = (MonsterRarity)rarity,
                Hostile = true,
                Life = hp,
            };

        // 1. Lossless legacy PrivateLeague migration & zero double-counting
        const string legacyJson = """
        {
          "monsters": {
            "enabled": true,
            "globalHpMultiplier": 1.5,
            "globalDamageMultiplier": 1.2,
            "globalSpeedPct": 10,
            "privateLeague": {
              "enabled": true,
              "monsterHpPlusPct": 40,
              "monsterDamagePlusPct": 30,
              "monsterSpeedPlusPct": 15,
              "monsterCritChancePct": 50,
              "monsterCritMultiPct": 25,
              "physAsExtraFirePct": 30,
              "physAsExtraColdPct": 20,
              "mapExtraProjectiles": 2,
              "playerAllEleResPenaltyPct": 20,
              "playerChaosResPenaltyPct": 20,
              "playerDamageTakenPlusPct": 15,
              "playerRecoveryRateMinusPct": 25,
              "showInMapOverlay": true
            }
          }
        }
        """;
        var legacyParsed = JsonSerializer.Deserialize<DifficultyCampaignConfig>(legacyJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        var migrated = BalanceStudioState.NormalizeDifficulty(legacyParsed);
        var mm = migrated.Monsters;
        Check(mm.Enabled
            && Math.Abs(mm.GlobalHpMultiplier - 2.1) < 1e-6
            && Math.Abs(mm.GlobalDamageMultiplier - 1.56) < 1e-6
            && mm.GlobalSpeedPct == 25
            && mm.GlobalCritChancePct == 50
            && mm.GlobalCritMultiPct == 25
            && mm.PhysAsExtraFirePct == 30
            && mm.PhysAsExtraColdPct == 20
            && mm.MapExtraProjectiles == 2
            && mm.PlayerPenalties.AllEleResPenaltyPct == 20
            && mm.PlayerPenalties.ChaosResPenaltyPct == 20
            && mm.PlayerPenalties.DamageTakenPlusPct == 15
            && mm.PlayerPenalties.RecoveryRateMinusPct == 25
            && mm.ShowInMapOverlay
            && mm.PrivateLeague is null,
            $"Legacy PrivateLeague must fold losslessly into unified fields (got hp={mm.GlobalHpMultiplier}, dmg={mm.GlobalDamageMultiplier}, spd={mm.GlobalSpeedPct})");

        // Re-normalizing / JSON round-trip must produce identical values (0 double-counting)
        string reSerialized = JsonSerializer.Serialize(migrated);
        var roundTripped = BalanceStudioState.NormalizeDifficulty(JsonSerializer.Deserialize<DifficultyCampaignConfig>(reSerialized)!);
        Check(Math.Abs(roundTripped.Monsters.GlobalHpMultiplier - 2.1) < 1e-6
            && Math.Abs(roundTripped.Monsters.GlobalDamageMultiplier - 1.56) < 1e-6
            && roundTripped.Monsters.GlobalSpeedPct == 25
            && roundTripped.Monsters.PrivateLeague is null,
            "Migrated difficulty config must not double-count on reload");

        // Disabled legacy PrivateLeague draft must drop silently without activating difficulty
        const string disabledLegacyJson = """{"monsters":{"enabled":false,"globalHpMultiplier":1.0,"privateLeague":{"enabled":false,"monsterHpPlusPct":50,"playerAllEleResPenaltyPct":20}}}""";
        var dropped = BalanceStudioState.NormalizeDifficulty(JsonSerializer.Deserialize<DifficultyCampaignConfig>(disabledLegacyJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!);
        Check(!dropped.Monsters.Enabled && Math.Abs(dropped.Monsters.GlobalHpMultiplier - 1.0) < 1e-6
            && dropped.Monsters.PlayerPenalties.IsDefault && dropped.Monsters.PrivateLeague is null,
            "Disabled legacy PrivateLeague must not activate or mutate unified difficulty");

        // Player penalties hook + Tab map overlay hook + Map-only AreaStats (no HP/dmg/speed duplication)
        state.SetDifficultyConfig(migrated, "difficulty");
        var playerStats = engine.OnPlayerStatSources(null!, new Dictionary<uint, int>());
        Check(playerStats[Stat.BaseResistAllElementsPct] == -20
            && playerStats[Stat.BaseChaosDamageResistancePct] == -20
            && playerStats[Stat.BaseDamageTakenPlusPct] == 15
            && playerStats[Stat.LifeRecoveryRatePlusPct] == -25,
            "Unified player penalties apply all 4 stats");

        var nonMapReq = new AreaStatsRequest("Hero", "Standard", 1, null);
        Check(engine.OnAreaStats(nonMapReq) is null, "OnAreaStats is null outside maps");
        var displayNonMap = engine.OnAreaDisplayStats(nonMapReq);
        Check(displayNonMap is not null
            && displayNonMap[Stat.MapMonstersLifePlusPct] == 110
            && displayNonMap[Stat.MapMonstersDamagePlusPct] == 56
            && displayNonMap[Stat.MapMonsterAttackCastAndMovementSpeedPlusPct] == 25
            && displayNonMap[Stat.MapMonstersPctPhysicalDamageToAddAsFire] == 30
            && displayNonMap[Stat.MapPlayerLifeAndEsRecoverySpeedPlusPctFinal] == -25
            && displayNonMap[Stat.MapPlayersResistAllPct] == -20
            && !displayNonMap.ContainsKey(Stat.MapMonstersAdditionalNumberOfProjecitles),
            "Tab map overlay exposes active unified difficulty & player penalties without map-only projectiles outside maps");

        // Turning off ShowInMapOverlay hides Tab overlay while keeping combat penalties active
        state.SetDifficultyConfig(new() { Monsters = mm with { ShowInMapOverlay = false } }, "difficulty");
        Check(engine.OnAreaDisplayStats(nonMapReq) is null, "ShowInMapOverlay=false suppresses Tab overlay");
        state.SetDifficultyConfig(new(), "difficulty");
        Check(engine.OnPlayerStatSources(null!, new Dictionary<uint, int>()).Count == 0
            && engine.OnAreaDisplayStats(nonMapReq) is null,
            "Master toggle OFF disables player penalties and Tab overlay");

        // 2. (3.1) Area Level Rules: Lv 20 vs Lv 75 vs Lv 83 + overlap priority
        var areaLvl = new GameArea(9101);
        var mLv20 = MkMob(101, "Metadata/Monsters/Skeletons/SkeletonMelee", level: 20, rarity: 0, hp: 1000);
        var mLv75 = MkMob(102, "Metadata/Monsters/Skeletons/SkeletonMelee", level: 75, rarity: 0, hp: 1000);
        var mLv83 = MkMob(103, "Metadata/Monsters/Skeletons/SkeletonMelee", level: 83, rarity: 0, hp: 1000);
        areaLvl.Monsters.Add(mLv20.ObjectId, mLv20);
        areaLvl.Monsters.Add(mLv75.ObjectId, mLv75);
        areaLvl.Monsters.Add(mLv83.ObjectId, mLv83);
        engine.Attach(areaLvl, null, null, false, "MapWorldsStrand");

        var rNeutralTop = new AreaLevelDifficultyRule { Id = "neutral", Label = "Neutral", MinLevel = 1, MaxLevel = 100, HpPct = 100, DamagePct = 100 };
        var rActs = new AreaLevelDifficultyRule { Id = "acts", Label = "Acts", MinLevel = 1, MaxLevel = 45, HpPct = 80, DamagePct = 75, SpeedPct = -10 };
        var rHigh = new AreaLevelDifficultyRule { Id = "high", Label = "High", MinLevel = 80, MaxLevel = 100, HpPct = 200, DamagePct = 150, SpeedPct = 20 };
        var rMaps = new AreaLevelDifficultyRule { Id = "maps", Label = "Maps", MinLevel = 68, MaxLevel = 100, HpPct = 150, DamagePct = 120, SpeedPct = 10 };

        state.SetDifficultyConfig(new()
        {
            Monsters = new MonsterDifficultyConfig
            {
                Enabled = true,
                AreaLevelRules = [rNeutralTop, rActs, rHigh, rMaps],
            }
        }, "difficulty");
        areaLvl.Systems.Run(areaLvl);
        Check(mLv20.MaxLife == 800 && mLv20.Effects[Stat.DamagePlusPct] == -25 && mLv20.Effects.MovementPct == -10,
            $"AreaLevel 20 rule must apply 80% HP / -25% dmg / -10% spd (got hp={mLv20.MaxLife}, dmg={mLv20.Effects[Stat.DamagePlusPct]}, ms={mLv20.Effects.MovementPct})");
        Check(mLv75.MaxLife == 1500 && mLv75.Effects[Stat.DamagePlusPct] == 20 && mLv75.Effects.MovementPct == 10,
            $"AreaLevel 75 rule must apply Maps 68-100 (got hp={mLv75.MaxLife})");
        Check(mLv83.MaxLife == 2000 && mLv83.Effects[Stat.DamagePlusPct] == 50 && mLv83.Effects.MovementPct == 20,
            $"AreaLevel 83 overlap must pick first active rule High 80-100 (got hp={mLv83.MaxLife})");

        // Reordering Maps above High swaps overlap winner for Lv 83
        state.SetDifficultyConfig(new()
        {
            Monsters = new MonsterDifficultyConfig
            {
                Enabled = true,
                AreaLevelRules = [rActs, rMaps, rHigh],
            }
        }, "difficulty");
        areaLvl.Systems.Run(areaLvl);
        Check(mLv83.MaxLife == 1500 && mLv83.Effects[Stat.DamagePlusPct] == 20,
            $"Reordering AreaLevelRules swaps Lv 83 overlap winner to Maps (got hp={mLv83.MaxLife})");

        // 3. (3.2) Specific Boss Overrides: catalog, multi-phase Pinnacle, Normal vs Uber, Act boss, multiply vs replace_category
        var catalog = DifficultyBossCatalog.Shared;
        Check(catalog.All.Count >= 100, $"Boss catalog harvested from e7fd7541c must have >=100 bosses (got {catalog.All.Count})");
        foreach (string cat in new[] { "pinnacle", "guardian", "league", "act", "map" })
            Check(catalog.Search("", cat, 10).Count > 0, $"Boss catalog must contain category {cat}");
        Check(catalog.Search("сирус", "all", 10).Any(b => b.Key == "pinnacle:sirus")
            && catalog.Search("maven", "pinnacle", 10).Any(b => b.Key == "pinnacle:maven")
            && catalog.Search("daresso", "act", 10).Any(b => b.Key == "act:daresso")
            && catalog.Search("китава", "act", 10).Any(b => b.Key == "act:kitava_a5"),
            "Boss catalog RU/EN search finds Sirus, Maven, Daresso, and Kitava");

        var areaBosses = new GameArea(9102);
        var mavenP1 = MkMob(201, "Metadata/Monsters/MavenBoss/MavenBrainBoss", 84, rarity: 3, hp: 1000);
        var mavenP2 = MkMob(202, "Metadata/Monsters/MavenBoss/TheMaven", 84, rarity: 3, hp: 1000);
        var sirusP1 = MkMob(203, "Metadata/Monsters/AtlasExiles/AtlasExile5", 84, rarity: 3, hp: 1000);
        var sirusApp = MkMob(204, "Metadata/Monsters/AtlasExiles/AtlasExile5Apparition", 84, rarity: 3, hp: 1000);
        var eaterOther = MkMob(205, "Metadata/Monsters/AtlasInvaders/ConsumeMonsters/ConsumeBoss", 84, rarity: 3, hp: 1000);
        var normalMob = MkMob(206, "Metadata/Monsters/Skeletons/SkeletonMelee", 84, rarity: 0, hp: 1000);
        var kitavaP1 = MkMob(207, "Metadata/Monsters/KitavaBoss/Kitava1", 45, rarity: 3, hp: 1000);
        var kitavaHeart = MkMob(208, "Metadata/Monsters/KitavaBoss/KitavaHeart", 45, rarity: 3, hp: 1000);
        var daresso = MkMob(209, "Metadata/Monsters/Daresso/DaressoBoss", 38, rarity: 3, hp: 1000);
        var brutusOther = MkMob(210, "Metadata/Monsters/Brute/Brute", 10, rarity: 3, hp: 1000);
        foreach (var mob in new[] { mavenP1, mavenP2, sirusP1, sirusApp, eaterOther, normalMob, kitavaP1, kitavaHeart, daresso, brutusOther })
            areaBosses.Monsters.Add(mob.ObjectId, mob);
        engine.Attach(areaBosses, null, null, uber: false, "MavenBoss");

        state.SetDifficultyConfig(new()
        {
            Monsters = new MonsterDifficultyConfig
            {
                Enabled = true,
                GlobalHpMultiplier = 2.0,
                Profiles = new(StringComparer.OrdinalIgnoreCase)
                {
                    ["pinnacle_boss"] = new MonsterCategoryProfile { HpPct = 150, DamagePct = 100 },
                    ["map_boss"] = new MonsterCategoryProfile { HpPct = 120, DamagePct = 100 },
                },
                BossOverrides = new(StringComparer.OrdinalIgnoreCase)
                {
                    ["pinnacle:maven"] = new BossDifficultyOverride { Mode = "multiply", HpPct = 200, DamagePct = 150, PhysAsExtraFirePct = 40 },
                    ["pinnacle:sirus"] = new BossDifficultyOverride { Mode = "replace_category", HpPct = 300, DamagePct = 120 },
                    ["act:kitava_a5"] = new BossDifficultyOverride { Mode = "multiply", HpPct = 150 },
                    ["act:daresso"] = new BossDifficultyOverride { Mode = "replace_category", HpPct = 250 },
                }
            }
        }, "difficulty");
        areaBosses.Systems.Run(areaBosses);
        // Maven (multiply): 2.0 * 1.5 (pinnacle_boss) * 2.0 = 6.0x HP on BOTH phases + extra fire 40%
        Check(mavenP1.MaxLife == 6000 && mavenP2.MaxLife == 6000
            && mavenP1.Effects[Stat.PhysicalDamagePctToAddAsFire] == 40
            && mavenP2.Effects[Stat.PhysicalDamagePctToAddAsFire] == 40,
            $"Multi-phase Maven override applies to both MavenBrainBoss & TheMaven (p1={mavenP1.MaxLife}, p2={mavenP2.MaxLife})");
        // Sirus (replace_category): 2.0 * 3.0 = 6.0x (NOT 2.0 * 1.5 * 3.0 = 9.0x) on BOTH phases
        Check(sirusP1.MaxLife == 6000 && sirusApp.MaxLife == 6000,
            $"Multi-phase Sirus replace_category applies 6.0x to both body & apparition (p1={sirusP1.MaxLife}, app={sirusApp.MaxLife})");
        // Other Pinnacle (Eater): unaffected by Maven/Sirus -> 2.0 * 1.5 = 3.0x; Normal mob -> 2.0x
        Check(eaterOther.MaxLife == 3000 && eaterOther.Effects[Stat.PhysicalDamagePctToAddAsFire] == 0 && normalMob.MaxLife == 2000,
            $"Other Pinnacle & normal monster stay unaffected by targeted boss overrides (eater={eaterOther.MaxLife}, norm={normalMob.MaxLife})");
        // Act bosses: Kitava A5 (multiply: 2.0 * 1.2 * 1.5 = 3.6x on both phases), Daresso (replace_category: 2.0 * 2.5 = 5.0x), Brutus untouched (2.0 * 1.2 = 2.4x)
        Check(kitavaP1.MaxLife == 3600 && kitavaHeart.MaxLife == 3600 && daresso.MaxLife == 5000 && brutusOther.MaxLife == 2400,
            $"Act boss overrides work across multi-phase Kitava & Daresso without touching Brutus (k1={kitavaP1.MaxLife}, kh={kitavaHeart.MaxLife}, dar={daresso.MaxLife}, bru={brutusOther.MaxLife})");

        // Normal Shaper (Lv 84) vs Uber Shaper (Lv 85) on shared variety
        var areaShaperNorm = new GameArea(9103);
        var shaperNorm = MkMob(221, "Metadata/Monsters/AtlasBosses/TheShaperBoss", 84, rarity: 3, hp: 1000);
        areaShaperNorm.Monsters.Add(shaperNorm.ObjectId, shaperNorm);
        engine.Attach(areaShaperNorm, null, null, uber: false, "MapWorldsShapersRealm");

        var areaShaperUber = new GameArea(9104);
        var shaperUber = MkMob(222, "Metadata/Monsters/AtlasBosses/TheShaperBoss", 85, rarity: 3, hp: 1000);
        areaShaperUber.Monsters.Add(shaperUber.ObjectId, shaperUber);
        engine.Attach(areaShaperUber, null, null, uber: true, "MapWorldsShapersRealm");

        state.SetDifficultyConfig(new()
        {
            Monsters = new MonsterDifficultyConfig
            {
                Enabled = true,
                BossOverrides = new(StringComparer.OrdinalIgnoreCase)
                {
                    ["pinnacle:shaper"] = new BossDifficultyOverride { HpPct = 140 },
                    ["pinnacle:shaper_uber"] = new BossDifficultyOverride { HpPct = 250 },
                }
            }
        }, "difficulty");
        areaShaperNorm.Systems.Run(areaShaperNorm);
        areaShaperUber.Systems.Run(areaShaperUber);
        Check(shaperNorm.MaxLife == 1400 && shaperUber.MaxLife == 2500,
            $"Normal vs Uber Shaper separated cleanly (norm={shaperNorm.MaxLife}, uber={shaperUber.MaxLife})");

        // 4. (3.3) Confirmed League Mechanics detection + exclusions + zero bleed onto regular monsters
        Check(DifficultyLeagueDetector.Mechanics.Length == 26
            && !DifficultyLeagueDetector.ValidKeys.Contains("ritual")
            && !DifficultyLeagueDetector.ValidKeys.Contains("shrine"),
            "Exactly 26 confirmed league mechanics; Ritual & Shrine honestly excluded");

        var lgInstance = new InstanceState();
        lgInstance.ContentState["Essence/monoliths"] = """[{"Monster":5001,"Minis":[{"Monster":5002}]}]""";
        lgInstance.ContentState["Ambush/boxes"] = """[{"Guards":[5003]}]""";
        var areaLg = new GameArea(9105);
        var lgBreach = MkMob(5010, "Metadata/Monsters/Breach/WildBreachBoss", 83, rarity: 3, hp: 1000);
        var lgLegion = MkMob(5011, "Metadata/Monsters/LegionLeague/LegionKaruiFootman", 83, rarity: 0, hp: 1000);
        var lgEssenceMini = MkMob(5002, "Metadata/Monsters/Skeletons/SkeletonMelee", 83, rarity: 0, hp: 1000);
        var lgHarvest = MkMob(5012, "Metadata/Monsters/LeagueHarvest/Blue/HarvestMonsterBlue", 83, rarity: 0, hp: 1000);
        var lgHarvestMapBossExcl = MkMob(5013, "Metadata/Monsters/LeagueHarvest/Green/HarvestBossMapBoss", 83, rarity: 3, hp: 1000);
        var lgDelirium = MkMob(5014, "Metadata/Monsters/LeagueAffliction/AfflictionMonster1", 83, rarity: 0, hp: 1000);
        var lgDeliriumFog = MkMob(5015, "Metadata/Monsters/Skeletons/SkeletonMelee", 83, rarity: 0, hp: 1000);
        lgDeliriumFog.SetTemporaryStats("delirium-mirror-fog-1", new Dictionary<uint, int> { [Stat.DamagePlusPct] = 10 });
        var lgStrongbox = MkMob(5003, "Metadata/Monsters/Skeletons/SkeletonMelee", 83, rarity: 0, hp: 1000);
        var lgExile = MkMob(5016, "Metadata/Monsters/Exiles/ExileRanger1", 83, rarity: 3, hp: 1000);
        var lgExileMapBossExcl = MkMob(5017, "Metadata/Monsters/Exiles/ExileRanger1MapBoss", 83, rarity: 3, hp: 1000);
        var lgBeyond = MkMob(5018, "Metadata/Monsters/LeagueHellscape/HellscapeDemon1", 83, rarity: 0, hp: 1000);
        var lgSettlersCrimson = MkMob(5019, "Metadata/Monsters/LeagueHellscape/HellscapeDemonCrimsonIron", 83, rarity: 0, hp: 1000);
        var lgSettlersBismuth = MkMob(5020, "Metadata/Monsters/Skeletons/SkeletonMelee", 83, rarity: 0, hp: 1000);
        areaLg.Buffs.Set(lgSettlersBismuth.ObjectId, new Buff(2528));
        var lgControlNormal = MkMob(5099, "Metadata/Monsters/Skeletons/SkeletonMelee", 83, rarity: 0, hp: 1000);

        foreach (var mob in new[] { lgBreach, lgLegion, lgEssenceMini, lgHarvest, lgHarvestMapBossExcl, lgDelirium, lgDeliriumFog, lgStrongbox, lgExile, lgExileMapBossExcl, lgBeyond, lgSettlersCrimson, lgSettlersBismuth, lgControlNormal })
            areaLg.Monsters.Add(mob.ObjectId, mob);
        engine.Attach(areaLg, lgInstance, null, uber: false, "MapWorldsStrand");

        state.SetDifficultyConfig(new()
        {
            Monsters = new MonsterDifficultyConfig
            {
                Enabled = true,
                LeagueMechanics = new(StringComparer.OrdinalIgnoreCase)
                {
                    ["breach"] = new LeagueMechanicDifficultyProfile { HpPct = 130, DamagePct = 110 },
                    ["legion"] = new LeagueMechanicDifficultyProfile { HpPct = 140 },
                    ["essence"] = new LeagueMechanicDifficultyProfile { HpPct = 150 },
                    ["harvest"] = new LeagueMechanicDifficultyProfile { HpPct = 160 },
                    ["delirium"] = new LeagueMechanicDifficultyProfile { HpPct = 170 },
                    ["strongbox"] = new LeagueMechanicDifficultyProfile { HpPct = 180 },
                    ["rogue_exile"] = new LeagueMechanicDifficultyProfile { HpPct = 190 },
                    ["beyond"] = new LeagueMechanicDifficultyProfile { HpPct = 210 },
                    ["settlers"] = new LeagueMechanicDifficultyProfile { HpPct = 220 },
                }
            }
        }, "difficulty");
        areaLg.Systems.Run(areaLg);

        Check(lgBreach.MaxLife == 1300 && lgBreach.Effects[Stat.DamagePlusPct] == 10, $"Breach override (got {lgBreach.MaxLife})");
        Check(lgLegion.MaxLife == 1400, $"Legion override (got {lgLegion.MaxLife})");
        Check(lgEssenceMini.MaxLife == 1500, $"Essence ContentState mini override (got {lgEssenceMini.MaxLife})");
        Check(lgHarvest.MaxLife == 1600 && lgHarvestMapBossExcl.MaxLife == 1000,
            $"Harvest override applies to Harvest mob ({lgHarvest.MaxLife}) and excludes T17 *MapBoss ({lgHarvestMapBossExcl.MaxLife})");
        Check(lgDelirium.MaxLife == 1700 && lgDeliriumFog.MaxLife == 1700,
            $"Delirium applies to Affliction variety ({lgDelirium.MaxLife}) and Mirror-fogged mob ({lgDeliriumFog.MaxLife})");
        Check(lgStrongbox.MaxLife == 1800, $"Strongbox ContentState guard override (got {lgStrongbox.MaxLife})");
        Check(lgExile.MaxLife == 1900 && lgExileMapBossExcl.MaxLife == 1000,
            $"Rogue Exile override applies ({lgExile.MaxLife}) and excludes *MapBoss ({lgExileMapBossExcl.MaxLife})");
        Check(lgBeyond.MaxLife == 2100 && lgSettlersCrimson.MaxLife == 2200 && lgSettlersBismuth.MaxLife == 2200,
            $"Beyond ({lgBeyond.MaxLife}) vs Settlers CrimsonIron ({lgSettlersCrimson.MaxLife}) & Bismuth buff ({lgSettlersBismuth.MaxLife}) stay cleanly separated");
        Check(lgControlNormal.MaxLife == 1000 && !lgControlNormal.TemporaryStats.ContainsKey(MonsterDifficultyEngine.TempStatsKey),
            $"Regular map monster untouched by all 9 active league overrides (got {lgControlNormal.MaxLife})");

        // Turning off difficulty reverts every monster back to exact 1000 HP
        state.SetDifficultyConfig(new(), "difficulty");
        areaLg.Systems.Run(areaLg);
        Check(lgBreach.MaxLife == 1000 && lgStrongbox.MaxLife == 1000 && lgSettlersBismuth.MaxLife == 1000
            && !lgBreach.TemporaryStats.ContainsKey(MonsterDifficultyEngine.TempStatsKey),
            "Turning master toggle off reverts all league-scaled monsters back to vanilla");

        // 5. PatchNotes (RU & EN): human-readable names, zero snake_case, zero Cyrillic in EN, correct polarity
        var pnDiff = new DifficultyCampaignConfig
        {
            Monsters = new MonsterDifficultyConfig
            {
                Enabled = true,
                GlobalHpMultiplier = 1.5,
                PhysAsExtraFirePct = 25,
                MapExtraProjectiles = 1,
                PlayerPenalties = new PlayerPenaltyConfig { AllEleResPenaltyPct = 15, RecoveryRateMinusPct = 20 },
                AreaLevelRules = [new AreaLevelDifficultyRule { Id = "t17", Label = "T17+ Endgame", MinLevel = 84, MaxLevel = 100, HpPct = 160, DamagePct = 130 }],
                BossOverrides = new(StringComparer.OrdinalIgnoreCase)
                {
                    ["pinnacle:sirus"] = new BossDifficultyOverride { Mode = "replace_category", HpPct = 200, PhysAsExtraChaosPct = 20 },
                },
                LeagueMechanics = new(StringComparer.OrdinalIgnoreCase)
                {
                    ["breach"] = new LeagueMechanicDifficultyProfile { HpPct = 150, SpeedPct = 15 },
                },
            }
        };
        state.SetDifficultyConfig(pnDiff, "difficulty");
        var pnRu = new PatchNotes(true, "DiffOverhaul", 1, webRoot);
        pnRu.Build(state.Current, new AccessConfig(), null);
        var pnEn = new PatchNotes(false, "DiffOverhaul", 1, webRoot);
        pnEn.Build(state.Current, new AccessConfig(), null);

        var diffSecRu = pnRu.Sections.Single(s => s.Id == "difficulty");
        var diffSecEn = pnEn.Sections.Single(s => s.Id == "difficulty");
        Check(diffSecRu.Entries.Any(e => (e.Entity ?? "").Contains("Сирус"))
            && diffSecRu.Entries.Any(e => (e.Entity ?? "").Contains("Разлом"))
            && diffSecRu.Entries.Any(e => (e.Entity ?? "").Contains("84–100")),
            "RU PatchNotes renders localized Sirus, Breach, and Area Level 84-100 cards");
        Check(diffSecEn.Entries.Any(e => (e.Entity ?? "").Contains("Sirus"))
            && diffSecEn.Entries.Any(e => (e.Entity ?? "").Contains("Breach"))
            && diffSecEn.Entries.Any(e => (e.Entity ?? "").Contains("84–100")),
            "EN PatchNotes renders localized Sirus, Breach, and Area Level 84-100 cards");
        bool enHasCyr = diffSecEn.Entries.Any(e =>
            (e.Entity?.Any(c => c is >= '\u0400' and <= '\u04FF') ?? false)
            || e.Label.Any(c => c is >= '\u0400' and <= '\u04FF')
            || (e.Before?.Any(c => c is >= '\u0400' and <= '\u04FF') ?? false)
            || (e.After?.Any(c => c is >= '\u0400' and <= '\u04FF') ?? false));
        bool anySnake = diffSecEn.Entries.Concat(diffSecRu.Entries).Any(e =>
            e.Label.Contains("area_level") || e.Label.Contains("boss_override") || e.Label.Contains("phys_as_extra") || e.Label.Contains("pinnacle:"));
        Check(!enHasCyr && !anySnake, "Difficulty PatchNotes has 0 Cyrillic in EN and 0 raw snake_case/key leaks");
        Check(diffSecEn.Entries.Any(e => e.Kind == "nerf" && (e.Entity ?? "").Contains("Sirus")),
            "Increasing boss HP/extra damage is classified as 'nerf' (harder for players)");

        // Neutral config with disabled toggle & filled fields reports 0 active difficulty rules
        Check(WebEditorServer.CountActiveDifficultyRules(new DifficultyCampaignConfig { Monsters = new MonsterDifficultyConfig { Enabled = false, GlobalHpMultiplier = 2.5, PhysAsExtraFirePct = 50 } }) == 0,
            "Disabled difficulty reports 0 active rules");
        Check(WebEditorServer.CountActiveDifficultyRules(pnDiff) >= 7,
            "Enabled difficulty counts all active global, penalty, level-rule, boss, and league rules");
    }

    static void AtlasTreePipelineChecks(string repo)
    {
        var oldAtlasNodes = Game.AtlasPassiveNodes;
        var oldAtlasHook = AtlasPassives.StatsHook;
        var oldCharHook = PassiveTree.StatsHook;
        var oldMasteryHook = PassiveTree.MasteryStatsHook;
        const string hero = "AtlasPipelineHero";
        try
        {
            var tree = new AtlasPassives();
            Game.AtlasPassiveNodes = tree;
            var devices = Game.MapDevices = MapDevice.Load("data", row => Program.Items.Row(row)?.Hash, Program.Items);
            var atlas = devices.Atlas!;

            // Pick real nodes from the active Atlas graph: a small Quantity node, Notable Twice Tempted (60117), and Keystone Unwavering Vision.
            var atlasGraph = PassiveTreesCatalogBridge.Shared.Atlas.ById;
            var smallQtyNode = tree.Nodes.First(n =>
                atlasGraph.ContainsKey(n.GraphId)
                && AtlasStats.IsSmall(n)
                && n.BaseStats.Any(s => s.Key == Stat.MapItemDropQuantityPlusPct && s.Value > 0));
            int origSmallQty = smallQtyNode.BaseStats.Where(s => s.Key == Stat.MapItemDropQuantityPlusPct).Sum(s => s.Value);
            var twiceTempted = (tree.Find(60117) is { } tt && atlasGraph.ContainsKey(tt.GraphId))
                ? tt
                : tree.Nodes.First(n => atlasGraph.ContainsKey(n.GraphId) && n.IsNotable && n.BaseStats.Any(s => s.Key == Stat.MapNumExtraStrongboxes && s.Value > 0));
            int origBoxes = twiceTempted.BaseStats.Where(s => s.Key == Stat.MapNumExtraStrongboxes).Sum(s => s.Value);
            var unwavering = tree.Nodes.First(n =>
                atlasGraph.ContainsKey(n.GraphId)
                && n.IsKeystone
                && n.BaseStats.Any(s => s.Key == Stat.MapDeviceCannotAugmentMapsWithFragments && s.Value > 0));

            List<ushort> allocated = [smallQtyNode.GraphId, twiceTempted.GraphId, unwavering.GraphId];
            CharacterSaves.Write(hero, new CharacterSaves.Save([], AtlasPassivePresets: [allocated]));
            atlas.Select(hero, atlas.Find("MapWorldsCrystalOre")!);
            var mapKey = Program.Items.All.First(b => b.Hash == atlas.KeyOfTier(16));
            var fragItem = Program.Items.All.First(b => b.Class == "MapFragment" && !PantheonCatalog.IsDivineVessel(b.Id));

            var opening = devices.Check([new MapDevice.Slot(mapKey.Hash, MapDevice.MapKeyClass, mapKey.Name, mapKey.Row, [], 0)],
                hero, Program.Items.Mods, out string why) ?? throw new InvalidOperationException(why);
            var run = new MapDevice.Run(hero, opening.Area, opening.Mods) { Atlas = true };
            var req = new AreaStatsRequest(hero, "Standard", opening.Area.Hash16, run) { Seed = 1337u };

            var player = new Player(new AreaLayout(opening.Area.Hash16, opening.Area.Id, 400, 400, 1, 1, (_, _) => true, []), 1, 1);
            player.Character.Name = hero;
            player.Character.Account = "AtlasPipelineAcc";
            player.Character.AtlasPassives = [[.. allocated]];

            var state = new BalanceStudioState(_ => { });
            using var engine = new PassiveTreesEngine(state, _ => { });

            // 1. Baseline through real Game.MapAreaStats / Game.MapAreaDisplayStats / AtlasKeystoneMechanics.OnMapOpening
            var baseArea = Game.MapAreaStats(req) ?? throw new InvalidOperationException("MapAreaStats returned null");
            var baseDisp = Game.MapAreaDisplayStats(req) ?? throw new InvalidOperationException("MapAreaDisplayStats returned null");
            int baseQty = baseArea.GetValueOrDefault(Stat.MapItemDropQuantityPlusPct);
            int baseDispQty = baseDisp.GetValueOrDefault(Stat.MapItemDropQuantityPlusPct);
            int baseBoxes = baseArea.GetValueOrDefault(Stat.MapNumExtraStrongboxes);
            int baseBreach = baseArea.GetValueOrDefault(Stat.MapChanceForAreaPctToContainBreach);
            Check(baseQty >= origSmallQty && baseBoxes == origBoxes && origBoxes > 0,
                $"Vanilla Atlas pipeline baseline active (qty={baseQty}, boxes={baseBoxes})");

            MapOpening MakeFragOpening() => new(
                player,
                [
                    new MapDevice.Slot(mapKey.Hash, MapDevice.MapKeyClass, mapKey.Name, mapKey.Row, [], 0),
                    new MapDevice.Slot(fragItem.Hash, fragItem.Class, fragItem.Name, fragItem.Row, [], 1) { BaseId = fragItem.Id },
                ],
                campaign: false,
                opening: opening,
                reason: "");

            var baseOpen = MakeFragOpening();
            AtlasKeystoneMechanics.OnMapOpening(baseOpen);
            Check(baseOpen.Opening is null && baseOpen.Reason.Contains("Unwavering Vision"),
                "Vanilla Unwavering Vision blocks fragments in AtlasKeystoneMechanics.OnMapOpening");

            // 2. Edit existing stats on small node (+37% Quantity) & notable (Twice Tempted = 9 extra strongboxes)
            state.SetPassiveTreesConfig(new PassiveTreesConfig
            {
                AtlasNodes = new()
                {
                    [smallQtyNode.GraphId] = new PassiveNodeOverride { Stats = [new("map_item_drop_quantity_+%", 37)] },
                    [twiceTempted.GraphId] = new PassiveNodeOverride { Stats = [new("map_num_extra_strongboxes", 9)] },
                }
            });
            var editedArea = Game.MapAreaStats(req)!;
            var editedDisp = Game.MapAreaDisplayStats(req)!;
            Check(editedArea.GetValueOrDefault(Stat.MapItemDropQuantityPlusPct) == baseQty - origSmallQty + 37
                && editedDisp.GetValueOrDefault(Stat.MapItemDropQuantityPlusPct) == baseDispQty - origSmallQty + 37
                && editedArea.GetValueOrDefault(Stat.MapNumExtraStrongboxes) == 9,
                $"Edited Atlas small node & notable apply to real MapAreaStats & MapAreaDisplayStats (qty={editedArea.GetValueOrDefault(Stat.MapItemDropQuantityPlusPct)}, boxes={editedArea.GetValueOrDefault(Stat.MapNumExtraStrongboxes)})");

            // 3. Add a brand-new stat (Breach chance +65%) onto the small Atlas node
            state.SetPassiveTreesConfig(new PassiveTreesConfig
            {
                AtlasNodes = new()
                {
                    [smallQtyNode.GraphId] = new PassiveNodeOverride
                    {
                        Stats = [new("map_item_drop_quantity_+%", 37), new("map_chance_for_area_%_to_contain_breach", 65)]
                    },
                    [twiceTempted.GraphId] = new PassiveNodeOverride { Stats = [new("map_num_extra_strongboxes", 9)] },
                }
            });
            var addedArea = Game.MapAreaStats(req)!;
            Check(addedArea.GetValueOrDefault(Stat.MapChanceForAreaPctToContainBreach) == baseBreach + 65
                && addedArea.GetValueOrDefault(Stat.MapItemDropQuantityPlusPct) == baseQty - origSmallQty + 37,
                $"Added stat on Atlas node applies to real MapAreaStats (breach={addedArea.GetValueOrDefault(Stat.MapChanceForAreaPctToContainBreach)})");

            // 4. Zero out small node, notable, and Unwavering Vision keystone -> removes stats & stops blocking fragments
            state.SetPassiveTreesConfig(new PassiveTreesConfig
            {
                AtlasNodes = new()
                {
                    [smallQtyNode.GraphId] = new PassiveNodeOverride { Zeroed = true },
                    [twiceTempted.GraphId] = new PassiveNodeOverride { Zeroed = true },
                    [unwavering.GraphId] = new PassiveNodeOverride { Zeroed = true },
                }
            });
            var zeroedArea = Game.MapAreaStats(req)!;
            Check(zeroedArea.GetValueOrDefault(Stat.MapItemDropQuantityPlusPct) == baseQty - origSmallQty
                && zeroedArea.GetValueOrDefault(Stat.MapNumExtraStrongboxes) == 0
                && zeroedArea.GetValueOrDefault(Stat.MapChanceForAreaPctToContainBreach) == baseBreach,
                $"Zeroed Atlas nodes remove stats from real MapAreaStats (qty={zeroedArea.GetValueOrDefault(Stat.MapItemDropQuantityPlusPct)}, boxes={zeroedArea.GetValueOrDefault(Stat.MapNumExtraStrongboxes)})");
            var zeroedOpen = MakeFragOpening();
            AtlasKeystoneMechanics.OnMapOpening(zeroedOpen);
            Check(zeroedOpen.Opening is not null,
                "Zeroed Unwavering Vision keystone no longer blocks fragments in AtlasKeystoneMechanics.OnMapOpening");

            // 5. External hook wrapper + live edit still invalidates and applies without server restart
            var inner = AtlasPassives.StatsHook!;
            AtlasPassives.StatsHook = (n, s) => inner(n, s);
            state.SetPassiveTreesConfig(new PassiveTreesConfig
            {
                AtlasNodes = new()
                {
                    [twiceTempted.GraphId] = new PassiveNodeOverride { Stats = [new("map_num_extra_strongboxes", 4)] },
                }
            });
            // Force cache refresh on the external wrapper path by checking live updated value
            var wrappedArea = Game.MapAreaStats(req)!;
            Check(wrappedArea.GetValueOrDefault(Stat.MapNumExtraStrongboxes) == 4,
                $"Live Atlas edit updates MapAreaStats even with another mod wrapping StatsHook (boxes={wrappedArea.GetValueOrDefault(Stat.MapNumExtraStrongboxes)})");
        }
        finally
        {
            AtlasPassives.StatsHook = oldAtlasHook;
            PassiveTree.StatsHook = oldCharHook;
            PassiveTree.MasteryStatsHook = oldMasteryHook;
            Game.AtlasPassiveNodes = oldAtlasNodes;
        }
    }

    static async Task HideoutsSyncChecks(string repo)
    {
        const string owner = "studio-checks.hideouts-sync";
        const string account = "HideoutSyncAcc";
        const string hero = "HideoutSyncHero";
        string modDir = Path.Combine(repo, "Mods", "Binaries", "balance-studio");

        HideoutCatalog.LoadGameData();
        Game.Mtx = new MtxCatalog();
        Check(HideoutCatalog.Hideouts.Count > 20 && Game.Mtx.Owned.Count > 100,
            $"HideoutCatalog ({HideoutCatalog.Hideouts.Count}) and MtxCatalog ({Game.Mtx.Owned.Count}) loaded");

        var league = new LeagueRuntime(new GameServer.Core.Accounts.League("Standard", "Standard", false, false),
            new HashSet<string> { owner });
        var layout = new AreaLayout(1, "1_1_town", 50, 50, 1, 1, (_, _) => true, []);
        var player = new Player(layout, 2, 2) { Instance = new(), LeagueModule = league };
        player.Character.Account = account;
        player.Character.Name = hero;
        player.Character.Id = Guid.NewGuid();
        player.Character.LeagueQuestFlags.Add(Quests.League.UnlockedHideouts);
        player.Character.LeagueQuestFlags.Add(Quests.League.HaveHideout);
        CharacterSaves.Write(hero, new CharacterSaves.Save([], SelectedHideout: HideoutCatalog.DefaultArea));
        Game.UnlockAccountHideout(player, HideoutCatalog.DefaultArea);

        var state = new BalanceStudioState(_ => { });
        state.SetCosmeticsConfig(new CosmeticsPetsConfig
        {
            Drops = new CosmeticDropsConfig
            {
                Enabled = true,
                LockBoughtHideouts = true,
                LockFoundHideouts = true,
                BoxIncludeHideouts = true,
                NoticeChat = false,
                NoticeInGame = false,
            }
        });

        var engine = new CosmeticsDropsEngine(state, modDir, _ => { });
        try
        {
            engine.Register(owner);

            var battleScarred = engine.Hideouts.Single(h => h.Name.Equals("Battle-scarred Hideout", StringComparison.OrdinalIgnoreCase));
            var wildfire = engine.Hideouts.Single(h => h.Name.Equals("Wildfire Clearing Hideout", StringComparison.OrdinalIgnoreCase));
            var otherMtx = engine.Hideouts.First(h =>
                engine.IsMtxHideoutRow(h.Row) && h.Row != wildfire.Row
                && engine.HideoutMtxHashByRow.TryGetValue(h.Row, out uint hHash) && Game.Mtx.ByHash(hHash) is not null);
            var otherFound = engine.Hideouts.First(h => !engine.IsMtxHideoutRow(h.Row) && h.Row != battleScarred.Row && engine.AreaIdOfHideoutRow(h.Row) is not null);
            var excavated = HideoutCatalog.Hideouts.First(h => h.AreaId.Equals("HideoutMine", StringComparison.OrdinalIgnoreCase));
            uint wildfireHash = engine.HideoutMtxHashByRow[wildfire.Row];
            uint otherMtxHash = engine.HideoutMtxHashByRow[otherMtx.Row];

            // 1. Zero duplicate hideouts in cosmetics list and ZERO phantom locked hideouts in M -> ACCOUNT
            Check(engine.Cosmetics.All(c => !engine.HideoutRowByMtxHash.ContainsKey(c.Hash)),
                "MTX hideouts are excluded from duplicate cosmetics list so they cannot leak as free Account items");
            var initialMtx = engine.OwnedCosmetics(player, Game.Mtx.Owned);
            Check(initialMtx.All(r => !engine.HideoutRowByMtxHash.ContainsKey(r.MtxTypeHash)),
                "Locked MTX hideouts (including Wildfire Clearing Hideout) do NOT appear as phantoms in M -> ACCOUNT");
            byte[] initialHelena = GameEvents.HideoutsOwnedBy(player, Game.AccountSelectableHideoutRows(player));
            Check(initialHelena.Contains((byte)HideoutCatalog.Default!.Row)
                && !initialHelena.Contains((byte)battleScarred.Row)
                && !initialHelena.Contains((byte)wildfire.Row),
                $"Initially Helena shows only starter Lush Hideout (got {string.Join(",", initialHelena)})");

            // 2. Admin grant of Battle-scarred (non-MTX) & Wildfire Clearing (MTX) syncs Website = Helena = M -> ACCOUNT
            Check(engine.AdminGrantHideout(account, battleScarred.Row), "AdminGrantHideout succeeds for Battle-scarred Hideout");
            var bsCat = HideoutCatalog.Hideouts.Single(h => h.Row == battleScarred.Row);
            byte[] afterBsHelena = GameEvents.HideoutsOwnedBy(player, Game.AccountSelectableHideoutRows(player));
            Check(Game.AccountUnlockedHideouts(player).Contains(bsCat.AreaId)
                && Game.AccountCanSelectHideout(player, bsCat)
                && afterBsHelena.Contains((byte)battleScarred.Row)
                && engine.GetAccountStats(account).OwnedHideouts == 1,
                "Admin-granted Battle-scarred Hideout is unlocked in Core, selectable at Helena, and counted on website");

            Check(engine.AdminGrantHideout(account, wildfire.Row), "AdminGrantHideout succeeds for Wildfire Clearing Hideout");
            var wfCat = HideoutCatalog.Hideouts.Single(h => h.Row == wildfire.Row);
            byte[] afterWfHelena = GameEvents.HideoutsOwnedBy(player, Game.AccountSelectableHideoutRows(player));
            var afterWfMtx = engine.OwnedCosmetics(player, Game.Mtx.Owned);
            Check(Game.AccountCanSelectHideout(player, wfCat)
                && afterWfHelena.Contains((byte)wildfire.Row)
                && !afterWfHelena.Contains((byte)otherMtx.Row)
                && afterWfMtx.Any(r => r.MtxTypeHash == wildfireHash)
                && afterWfMtx.All(r => r.MtxTypeHash != otherMtxHash),
                "Admin-granted Wildfire Clearing Hideout appears at Helena AND in M -> ACCOUNT, while locked MTX hideouts remain hidden in both");

            // 3. Vanilla in-game clearing of Excavated Hideout (Act 4) & a map-found hideout with LockFoundHideouts=true
            Game.UnlockAccountHideout(player, excavated.AreaId);
            byte[] afterAct4Helena = GameEvents.HideoutsOwnedBy(player, Game.AccountSelectableHideoutRows(player));
            Check(afterAct4Helena.Contains((byte)excavated.Row) && Game.AccountCanSelectHideout(player, excavated),
                "Act 4 Excavated Hideout cleared in-game is immediately selectable at Helena and not eaten by mod");

            string foundAreaId = engine.AreaIdOfHideoutRow(otherFound.Row)!;
            Game.UnlockAccountHideout(player, foundAreaId);
            byte[] afterMapFoundHelena = GameEvents.HideoutsOwnedBy(player, Game.AccountSelectableHideoutRows(player));
            Check(afterMapFoundHelena.Contains((byte)otherFound.Row)
                && engine.SaveOfAccount(account).Hideouts.Contains(otherFound.Row)
                && engine.ReadPortalCollection(account).Hideouts.Contains(otherFound.Row),
                "Map-found hideout cleared in-game is NOT stripped even when LockFoundHideouts=true, and syncs to website & portal");

            // 4. Live drop via UnlockHideoutAsync unlocks at Helena + M -> ACCOUNT and survives reload/relog
            await engine.UnlockHideoutAsync(player, otherMtx, "test drop");
            byte[] afterDropHelena = GameEvents.HideoutsOwnedBy(player, Game.AccountSelectableHideoutRows(player));
            var afterDropMtx = engine.OwnedCosmetics(player, Game.Mtx.Owned);
            Check(afterDropHelena.Contains((byte)otherMtx.Row) && afterDropMtx.Any(r => r.MtxTypeHash == otherMtxHash),
                "Dropped MTX hideout unlocks immediately at Helena and in M -> ACCOUNT");

            // Simulate server restart / relog with a fresh engine instance reading from disk + SQLite
            engine.Dispose();
            engine.Dispose();
            Check(GameEventOwners.Count(owner) == 0, "CosmeticsDropsEngine Dispose releases all GameEvents hooks cleanly");

            using var reloaded = new CosmeticsDropsEngine(state, modDir, _ => { });
            reloaded.Register(owner);
            byte[] reloadedHelena = GameEvents.HideoutsOwnedBy(player, Game.AccountSelectableHideoutRows(player));
            var reloadedMtx = reloaded.OwnedCosmetics(player, Game.Mtx.Owned);
            Check(reloadedHelena.Contains((byte)battleScarred.Row)
                && reloadedHelena.Contains((byte)wildfire.Row)
                && reloadedHelena.Contains((byte)excavated.Row)
                && reloadedHelena.Contains((byte)otherFound.Row)
                && reloadedHelena.Contains((byte)otherMtx.Row)
                && reloadedMtx.Any(r => r.MtxTypeHash == wildfireHash)
                && reloadedMtx.Any(r => r.MtxTypeHash == otherMtxHash),
                "All granted, cleared, and dropped hideouts persist across engine reload / relog");

            // 5. Admin revoke removes hideout cleanly from Helena, Core UnlockedAreas, M -> ACCOUNT, and website
            Check(reloaded.AdminRevokeHideout(account, battleScarred.Row) && reloaded.AdminRevokeHideout(account, wildfire.Row),
                "AdminRevokeHideout removes both non-MTX and MTX hideouts");
            byte[] revokedHelena = GameEvents.HideoutsOwnedBy(player, Game.AccountSelectableHideoutRows(player));
            var revokedMtx = reloaded.OwnedCosmetics(player, Game.Mtx.Owned);
            Check(!Game.AccountUnlockedHideouts(player).Contains(bsCat.AreaId)
                && !revokedHelena.Contains((byte)battleScarred.Row)
                && !revokedHelena.Contains((byte)wildfire.Row)
                && revokedMtx.All(r => r.MtxTypeHash != wildfireHash),
                "Revoked hideouts are removed from Core, Helena, and M -> ACCOUNT cleanly");
        }
        finally
        {
            engine.Dispose();
            GameEventOwners.Release(owner, GameEventOwners.ModuleRank);
        }
    }
}

public sealed partial class WebEditorServer
{
    internal Task CheckRequest(System.Net.HttpListenerContext ctx, bool guest) =>
        guest ? HandlePortalOnlyRequestAsync(ctx) : HandleRequestAsync(ctx);

    internal static PresetPayload? CheckImport(string scope, PresetPayload data) =>
        ParsePresetData(scope, JsonSerializer.SerializeToElement(data, JsonOptions));
}
