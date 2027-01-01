using GameServer.Core.Protocol.Instance;
using ClientTables = GameServer.Core.ClientTables;

namespace BalanceStudio;

internal sealed record LegacyBossRule(string Key, string VarietyId, string Unique, string BaseTypeId, string Area,
    string Status, double ReferencePct)
{
    public bool Supported => Status == "ok";
}

internal static class LegacyBossDrops
{
    // References are percentages for the editor. Only positive chances explicitly saved by the operator are rolled.
    static LegacyBossRule[] Build()
    {
        var monsters = new MonsterCatalog();
        var uniques = new UniqueCatalog(Program.Items, implicitRolls: Program.Rolls);
        var areas = ClientTables.Table("WorldAreas")
            .SelectMany(area => area.Ints("Bosses_MonsterVarietiesKeys").Select(id => (id, area: area.Text("Id")!)))
            .ToLookup(entry => entry.id, entry => entry.area);
        var rules = new List<LegacyBossRule>(53);
        var probe = new Random(6628);

        void Add(string path, double reference, params string[] rewards)
        {
            string id = "Metadata/Monsters/" + path;
            string shortId = id[(id.LastIndexOf('/') + 1)..];
            var variety = monsters.Find(id);
            var locations = variety == null ? [] : areas[variety.Row].ToArray();
            // Scripted encounters can use a different area from the static WorldAreas association.
            string area = shortId switch
            {
                "Atziri2" => locations.Contains("MapAtziri2") ? "MapAtziri2" : "",
                "FaridunWildBoss" => "Mirage / Atlas",
                "ProtoVaalCityBoss" or "AbyssLichBoss3" or "VaalCityBoss" => string.Join(", ", locations.Append("Delve_Main")),
                "TrialMasterBoss" => string.Join(", ", locations.Append("UltimatumArenaEndgame")),
                _ when shortId.StartsWith("LabyrinthBoss", StringComparison.Ordinal) =>
                    string.Join(", ", locations.Where(x => x.Contains("_boss_3", StringComparison.Ordinal))),
                _ => string.Join(", ", locations)
            };
            foreach (string name in rewards)
            {
                string key = shortId + "/" + new string(name.Where(char.IsAsciiLetterOrDigit).ToArray());
                string canonical = UniqueCatalog.NameKey(name);
                var def = uniques.Find(canonical);
                bool available = variety is { Supported: true } && variety.Id == id && def != null
                    && UniqueCatalog.NameKey(def.Name) == canonical
                    && Program.Items.ById(def.BaseTypeId) is { Supported: true } type && !ItemDrops.IsRetired(type.Id)
                    && uniques.Create(def, probe) is { Rarity: ItemRarity.Unique } made && made.TypeHash == type.Hash;
                // The first Catarina form is spawned with NoRewards. Standalone Trialmaster has no
                // confirmed arena on this build. Neither may fall back to a similarly named encounter.
                string status = !available || shortId == "BetrayalCatarina1" ? "unavailable"
                    : area.Length == 0 || shortId == "TrialMasterBossStandalone" ? "context"
                    : BossLootCatalogBridge.Current.Sources(canonical)?.Any(s => s.BossKey == id) == true ? "native" : "ok";
                rules.Add(new(key, id, name, def?.BaseTypeId ?? "", area, status, reference));
            }
        }

        Add("Atziri/Atziri2", 2, "Atziri's Mirror");
        Add("LeagueDelve/ProtoVaalCityBoss", .0605, "Primordial Might", "Primordial Harmony", "Primordial Eminence");
        Add("FaridunLeague/FaridunWildBoss/FaridunWildBoss", .0605, "Fleshrender", "Skysunder");
        const string saresh = "FaridunLeague/FaridunSareshBoss/Saresh_";
        Add(saresh, .42, "Solerai's Radiance");
        Add(saresh, .315, "Khatal's Weeping", "Khatal's Geyser", "The Bane of Hope", "The Flame of Hope",
            "The Desecrated Chalice", "The Sacred Chalice");
        Add("LeagueIncursion/VaalSaucerBoss", .42, "Ancient Waystones");
        Add("LeagueUltimatum/TrialMaster/TrialMasterBoss", .42, "Blood Sacrifice");
        Add("LeagueUltimatum/TrialMaster/TrialMasterBossStandalone", .42, "Blood Sacrifice");
        Add("LeagueDelve/VaalCityBoss", .42, "Brittle Barrier");
        Add("AtlasInvaders/CleansingMonsters/CleansingBoss", .42, "Combustibles");
        Add("Malachai/MalachaiMapBossSimplified", .42, "Corrupted Energy");
        Add("Necromancer/NecromancerBossFetidPool", .42, "From Dust");
        foreach (string weapon in new[] { "DualWield", "Maul", "OneHandAndShield" })
            Add("Labyrinth/LabyrinthBoss" + weapon, .42, "Hair Trigger", "Unstable Payload", "Spine of the First Claimant");
        Add("ReligiousTemplar/AbyssLichBoss3", .42, "Hungry Abyss");
        Add("Brute/BossBrute", .42, "Martial Artistry");
        Add("Maligaro/Maligaro2", .42, "Mutated Growth");
        Add("Atziri/Atziri", .42, "Sacrificial Harvest", "Vaal Sentencing");
        Add("Atziri/Atziri2", .42, "Sacrificial Harvest", "Vaal Sentencing");
        Add("Voll/VollBoss", .42, "Spirited Response");
        Add("AtlasInvaders/DoomMonsters/DoomBoss_", .42, "Weight of Sin");
        Add("GuardianOfLunaris/GuardianOfLunaris", .315, "Endless Misery");
        foreach (string suffix in new[] { "", "2", "3" })
            Add("TemplarSlaveDriver/TemplarSlaveDriverBossMap" + suffix, .0605, "Bisco's Collar");
        Add("Axis/AxisGeneral", .42, "Broadstroke");
        Add("Wb/WbFireLeader2", .42, "El'Abin's Visage");
        Add("LeagueKalguur/BanditArcher/BanditArcherBoss", .42, "The Ascetic");
        Add("MossMonster/MapMossMonsterBossOldFields", .42, "The Geomantic Gyre");
        Add("Garukhan/Garukhan", .42, "The Peregrine");
        Add("Vilenta/VilentaMap_", .42, "The Redblade");
        Add("Cannibal/CannibalFemaleBossWitch", .42, "Hotfooted");
        Add("GuardianOfSolaris/GuardianOfSolaris", .0605, "Bloodboil");
        Add("BlacksmithGolem/BlacksmithGolem", .0109, "Iron Heart");
        Add("LeagueBetrayal/BetrayalCatarina1", .42, "Worldcarver");
        Add("LeagueBetrayal/BetrayalCatarina2", .42, "Worldcarver");
        return rules.ToArray();
    }

    internal static readonly LegacyBossRule[] Rows = Build();
    static readonly HashSet<string> Keys = Rows.Where(r => r.Supported).Select(r => r.Key).ToHashSet(StringComparer.Ordinal);
    static readonly Dictionary<string, (LegacyBossRule[] Rows, string[] Areas)> Index = Rows.Where(r => r.Supported)
        .GroupBy(r => r.VarietyId).ToDictionary(g => g.Key,
            g => (g.ToArray(), g.First().Area.Split(", ")), StringComparer.Ordinal);

    internal static bool Allowed(string key) => Keys.Contains(key);

    internal static LegacyBossRule[]? Match(DropRoll roll)
    {
        if (roll.Cancel || roll.Monster.Level <= 0 || roll.Monster.VarietyId is not { Length: > 0 } id
            || !Index.TryGetValue(id, out var entry)) return null;
        string area = roll.Player.Layout.Id;
        if (string.IsNullOrEmpty(area) || Game.MapRunOf(roll.Player) is { } run && run.Area.Id != area) return null;
        if (id == MirageRestoredEngine.WildBossId)
            return ServerLevels.IsMapArea(area) || MirageRestoredEngine.IsRecreatedMirageStats(roll.Player.Instance?.KeptAreaStats)
                || Game.MapModsOf(roll.Player)?.Get(Stat.MapIsDjinnRecreatedArea) > 0 ? entry.Rows : null;
        return entry.Areas.Contains(area, StringComparer.Ordinal) ? entry.Rows : null;
    }
}
