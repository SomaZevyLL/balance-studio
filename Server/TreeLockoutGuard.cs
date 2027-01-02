using System.Text.Json;
using GameServer.Core.Accounts;
using GameServer.Core.World;
using RosterCharacter = GameServer.Core.Accounts.Character;

namespace BalanceStudio;

internal sealed record TreeIssue(string Character, string League, string Code, int? Spent = null, int? Available = null);
internal sealed record TreePreflight(TreeIssue[] Issues)
{
    public bool Allowed => Issues.Length == 0;
}

// Books are the original values of distinct earned flags. Extra includes ordinary points granted by nodes.
internal sealed record TreeBudget(string Character, string League, int Level = 1, int PassiveSpent = 0, int Extra = 0,
    int[]? Books = null, string[]? Awards = null, int AscendancySpent = 0, byte Row = 0, int DescendancySpent = 0,
    int AtlasSpent = 0, int AtlasPoints = 0, bool Complete = true);

internal static class TreeLockoutGuard
{
    static TreeMultipliersConfig Effective(TreeMultipliersConfig config) =>
        config.Enabled ? TreeMultipliersConfig.Normalize(config) : TreeMultipliersConfig.Default;

    internal static TreePreflight Check(TreeMultipliersConfig current, TreeMultipliersConfig next,
        SystemSettingsCoordinator coordinator, DifficultyCampaignConfig difficulty)
    {
        var target = Effective(next);
        var issues = new List<TreeIssue>();
        try
        {
            if (target.Level != 1 && coordinator.TreeLevelConflict) issues.Add(new("", "", "level_conflict"));
            var roster = ReadRoster(Effective(current), target, difficulty);
            Validate(roster, target, coordinator.PreviewPassivePoints(target.Level), issues);
        }
        catch (Exception) { issues.Add(new("", "", "incomplete")); }
        return Finish(target, issues);
    }

    // Synthetic budgets use an explicit unscaled coordinator value, without installing temporary hooks.
    internal static TreePreflight Evaluate(TreeMultipliersConfig current, TreeMultipliersConfig next,
        IEnumerable<TreeBudget>? roster, int basePerLevel = 1)
    {
        var target = Effective(next);
        var issues = new List<TreeIssue>();
        try
        {
            if (basePerLevel is < 1 or > 100) throw new InvalidDataException();
            Validate(roster, target, Math.Min(100, basePerLevel * target.Level), issues);
        }
        catch (Exception) { issues.Add(new("", "", "incomplete")); }
        return Finish(target, issues);
    }

    static TreePreflight Finish(TreeMultipliersConfig target, List<TreeIssue> issues)
    {
        // ValidateSavedProgress calls both validators at login. No mod callback can repair admission after unload.
        // Even an empty roster cannot prove that newly granted excess points will remain unspent.
        if (target.Ascendancy > 1) issues.Add(new("", "", "unsafeAscendancy"));
        if (target.Wildwood > 1) issues.Add(new("", "", "unsafeWildwood"));
        return new(issues.Distinct().ToArray());
    }

    static void Validate(IEnumerable<TreeBudget>? roster, TreeMultipliersConfig target, int perLevel, List<TreeIssue> issues)
    {
        if (roster is null) throw new InvalidDataException();
        foreach (var b in roster)
        {
            if (b is null) { issues.Add(new("", "", "incomplete")); continue; }
            void Require(string code, int spent, int available)
            {
                if (spent > available) issues.Add(new(b.Character, b.League, code, spent, available));
            }
            try
            {
                var awards = b.Awards ?? [];
                if (!b.Complete || string.IsNullOrWhiteSpace(b.Character) || string.IsNullOrWhiteSpace(b.League)
                    || b.Level < 1 || b.Extra < 0 || b.PassiveSpent < 0 || b.AscendancySpent < 0 || b.DescendancySpent < 0
                    || b.AtlasSpent < 0 || b.AtlasPoints < 0 || b.Row == 0 && b.DescendancySpent != 0
                    || awards.Any(a => !AscendancyRules.AwardKeys.Contains(a)) || awards.Distinct().Count() != awards.Length
                    || b.Books?.Any(v => v < 0) == true)
                    throw new InvalidDataException();

                int books = (b.Books ?? []).Sum(points => TreeMultipliersEngine.PreviewBook(points, target.Books));
                int level = Progression.PassivePoints(b.Level, perLevel);
                Require("passives", b.PassiveSpent, checked(level + b.Extra + books));
                int earned = awards.Sum(a => TreeMultipliersEngine.PreviewAward(a, 2, target.Ascendancy));
                // Main and Bloodline use the same pool. A choice option costs zero in both catalogues.
                int shared = checked(b.AscendancySpent + (DescendancyCatalog.IsBloodline(b.Row) ? b.DescendancySpent : 0));
                Require("ascendancy", shared, Math.Min(earned, 2 * awards.Length));
                if (DescendancyCatalog.IsWildwood(b.Row))
                {
                    int vanilla = DescendancyCatalog.WildwoodPoints;
                    int own = TreeMultipliersEngine.PreviewWildwood(b.Row, vanilla, target.Wildwood);
                    Require("wildwood", b.DescendancySpent, Math.Min(own, vanilla));
                }
                Require("atlas", b.AtlasSpent, b.AtlasPoints);
            }
            catch (Exception) { issues.Add(new(b.Character, b.League, "incomplete")); }
        }
    }

    static HashSet<Player> Online()
    {
        var players = Program.InGame.Keys.ToHashSet();
        foreach (var instance in Program.Instances.Snapshot())
            players.UnionWith(instance.Presence.InGamePlayers());
        // A server-driven actor with neither an account character nor persistent progress has no save to reconcile.
        players.RemoveWhere(p => !p.HasClient && !p.EarnsProgress && p.Character.Id == null);
        return players;
    }

    static (int Revision, int Level, int Extra, int Atlas, int Spent, int Descendancy) Stamp(Player p) =>
        (p.PassiveRevision, p.Pools.Level, p.Character.ExtraPassivePoints, p.Character.AtlasPassivePoints,
            p.Character.AtlasPassives.Max(preset => preset.Count), p.Character.DescendancyNodes.Count);

    // Enumerate the authoritative account store, not ladder rows (hidden users and other leagues matter).
    // The script host does not expose GameServer.Storage as a compile-time reference.
    static IEnumerable<TreeBudget> ReadRoster(TreeMultipliersConfig before, TreeMultipliersConfig after,
        DifficultyCampaignConfig difficulty)
    {
        if (!Saves.IsOpen) throw new InvalidDataException();
        var db = typeof(Saves).GetProperty("Db")!.GetValue(null)!;
        var type = db.GetType().Assembly.GetType("GameServer.Storage.SqliteAccountStore", true)!;
        var store = (IAccountStore)Activator.CreateInstance(type, [db])!;
        var online = Online();
        var stamps = online.ToDictionary(p => p, Stamp);
        // The server builds its Ruthless catalog lazily on first entry. An offline check can precede that.
        var hardMode = new Lazy<PassiveTree>(() => Game.HardModePassives ?? new PassiveTree("data", hardMode: true));
        var visited = new HashSet<Guid>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var account in store.Accounts())
        {
            foreach (var row in store.CharactersOf(account.Id))
            {
                TreeBudget budget;
                try
                {
                    if (row.AccountId != account.Id || row.Id == Guid.Empty || !visited.Add(row.Id) || !names.Add(row.Name)
                        || string.IsNullOrWhiteSpace(account.Name) || string.IsNullOrWhiteSpace(row.Name)
                        || string.IsNullOrWhiteSpace(row.League) || !Enum.IsDefined(row.Class)) throw new InvalidDataException();
                    var live = online.SingleOrDefault(p => p.Character.Id == row.Id
                        || string.Equals(p.Character.Name, row.Name, StringComparison.OrdinalIgnoreCase));
                    if (live != null && (live.Closed || live.LeavingArea || live.Character.Id != row.Id
                        || live.Character.Name != row.Name || live.Character.League != row.League
                        || !Matches(live.Character.Account, account))) throw new InvalidDataException();
                    var save = CharacterSaves.Load(row.Name) ?? throw new InvalidDataException();
                    var stash = Saves.LoadStash(AccountStash.Key(live?.Character.Account ?? account.Name, row.League));
                    var league = LeagueCatalog.Startup.Find(row.League) ?? throw new InvalidDataException();
                    var tree = league.DataSet == "HardMode" ? hardMode.Value : Program.Passives;
                    budget = Read(row, live, save, stash, tree, difficulty, before, after);
                }
                catch (Exception) { budget = new(row.Name, row.League, Complete: false); }
                yield return budget;
            }
        }
        foreach (var p in online)
            if (p.Character.Id is not Guid id || !visited.Contains(id) || p.Closed || p.LeavingArea || Stamp(p) != stamps[p])
                yield return new(p.Character.Name ?? "", p.Character.League ?? "", Complete: false);
        if (!online.SetEquals(Online())) throw new InvalidDataException();
    }

    static bool Matches(string? owner, Account account) =>
        string.Equals(owner, account.Name, StringComparison.OrdinalIgnoreCase)
        || Guid.TryParse(owner, out Guid id) && id == account.Id;

    static TreeBudget Read(RosterCharacter row, Player? live, CharacterSaves.Save save, AccountStash.Save? stash,
        PassiveTree tree, DifficultyCampaignConfig difficulty, TreeMultipliersConfig before, TreeMultipliersConfig after)
    {
        var character = live?.Character;
        int level = live?.Pools.Level ?? row.Level;
        var nodes = character?.Passives.ToArray() ?? save.Passives?.ToArray() ?? [];
        var clusters = character?.ClusterPassives.ToArray() ?? save.ClusterPassives?.ToArray() ?? [];
        if (nodes.Distinct().Count() != nodes.Length || clusters.Distinct().Count() != clusters.Length
            || nodes.Any(n => tree.Find(n) is not { IsAscendancy: false })) throw new InvalidDataException();
        var flags = character?.QuestFlagsSnapshot() ?? (save.QuestFlags ?? []).ToHashSet(StringComparer.Ordinal);
        if (flags.Any(string.IsNullOrWhiteSpace) || QuestStaticRewards.Default == null) throw new InvalidDataException();
        var rewards = QuestStaticRewards.Default.Rewards.Where(r => r.PassivePoints > 0 && flags.Contains(r.Flag)).ToArray();
        int earned = rewards.Count(r => character?.HasUnearnedQuestFlag(r.Flag) != true);
        int extra = character?.ExtraPassivePoints ?? save.ExtraPassivePoints ?? 0;
        extra = CampaignExtra(extra, earned, save.ModuleData, difficulty);

        var main = character?.MainAscendancy ?? save.MainAscendancy ?? new();
        // Count before calling Validate: an already overspent vanilla save needs a specific character-level
        // diagnostic, not a generic unreadable-save error. Validate every potentially admissible allocation.
        var def = main.Selection == null ? null : Game.Ascendancies.Find(main.Selection) ?? throw new InvalidDataException();
        int ascSpent = main.Allocated.Sum(n => def!.Nodes[n].PointCost);
        if (ascSpent <= 2 * main.EarnedAwards.Count) Game.AscendancyRules.Validate((byte)row.Class, main);
        extra = checked(extra + tree.PointsGranted(nodes) + main.Allocated.Sum(n => def!.Nodes[n].PointsGranted));
        byte layer = character?.DescendancyRow ?? save.Descendancy ?? 0;
        var desc = character?.DescendancyNodes.ToArray() ?? save.DescendancyNodes?.ToArray() ?? [];
        int descSpent = 0;
        if (layer != 0)
        {
            var definition = Game.Descendancies.Tree(layer) ?? throw new InvalidDataException();
            descSpent = desc.Sum(n => definition.Nodes[n].PointCost);
            int vanilla = DescendancyCatalog.IsWildwood(layer) ? DescendancyCatalog.WildwoodPoints : 0;
            int available = 2 * main.EarnedAwards.Count;
            if ((vanilla == 0 || descSpent <= vanilla) && ascSpent + descSpent <= available + vanilla)
                Game.Descendancies.Validate(layer, desc, ascSpent, available, vanilla);
        }
        else if (desc.Length != 0) throw new InvalidDataException();

        var (atlasSpent, points) = Atlas(live, save, stash, difficulty.Campaign, before.Atlas, after.Atlas);
        return new(row.Name, row.League, level, nodes.Length + clusters.Length, extra,
            rewards.Select(r => r.PassivePoints).ToArray(), main.EarnedAwards.ToArray(), ascSpent, layer, descSpent,
            atlasSpent, points);
    }

    static int Stored(Dictionary<string, string>? data, string key, string field)
    {
        if (data == null || !data.TryGetValue(key, out string? json)) return 0;
        using var document = JsonDocument.Parse(json);
        int value = document.RootElement.GetProperty(field).GetInt32();
        return value < 0 ? throw new InvalidDataException() : value;
    }

    // A newly promised grant is not spendable until it is actually saved. Never count the same campaign grant twice.
    static int CampaignExtra(int extra, int quests, Dictionary<string, string>? data, DifficultyCampaignConfig difficulty)
    {
        int previous = Stored(data, "bs.passives.bonus.v1", "GrantedTotal");
        if (previous > extra) throw new InvalidDataException();
        var c = difficulty.Campaign;
        var pg = difficulty.Paragon;
        int desired = c.Enabled ? checked(c.FlatBonusPassives + quests * c.BonusPassivesPerQuest) : 0;
        if (pg.AnyActive && pg.PassivePointsPerLevel > 0)
        {
            int rank = Stored(data, "bs.paragon.v1", "Level");
            desired = checked(desired + Math.Min(rank, Math.Max(0, pg.MaxLevel - 100)) * pg.PassivePointsPerLevel);
        }
        return extra - Math.Max(0, previous - desired);
    }

    sealed class ReadOnlyData(Dictionary<string, string>? data) : ISavedData
    {
        public string? Get(string key) => data?.GetValueOrDefault(key);
        public bool Change(string key, Func<string?, string?> change) => throw new InvalidOperationException();
    }

    static (int Spent, int Available) Atlas(Player? live, CharacterSaves.Save save, AccountStash.Save? stash,
        CampaignProgressionConfig campaign, int before, int after)
    {
        var data = stash?.ModuleData;
        Game.SavedAccountAtlasPassives? stored = null;
        if (data != null && data.TryGetValue(Game.AtlasPassivesKey, out string? json))
        {
            using var document = JsonDocument.Parse(json);
            _ = document.RootElement.GetProperty("Points").GetUInt16();
            stored = JsonSerializer.Deserialize<Game.SavedAccountAtlasPassives>(json);
            if (stored?.Presets == null) throw new InvalidDataException();
        }
        int points = stored?.Points ?? save.AtlasPassivePoints ?? 0;
        int spent = (stored?.Presets ?? save.AtlasPassivePresets ?? []).Select(p => p.Count).DefaultIfEmpty().Max();
        if (live != null)
        {
            spent = Math.Max(spent, live.Character.AtlasPassives.Max(p => p.Count));
            points = stored == null ? live.Character.AtlasPassivePoints : Math.Min(points, live.Character.AtlasPassivePoints);
        }
        int previousBonus = Stored(data, "bs.atlas.bonus.v1", "GrantedBonus");
        if (previousBonus > points) throw new InvalidDataException();
        int desired = campaign.Enabled ? campaign.FlatBonusAtlasPoints : 0;
        if (before != after || (previousBonus > 0 && campaign.Enabled && campaign.AtlasObjectiveBonusPct > 0))
        {
            // On this core ExpectedAtlasPassivePoints reads only map keys and league flags. Project both from a
            // detached read-only snapshot, including offline players, without touching shared hooks or sync methods.
            var probe = new Player(new AreaLayout(0, "", 1, 1, 0, 0, null, []), 0, 0);
            probe.Character.AddLeagueQuestFlags(stash?.LeagueQuestFlags ?? []);
            var snapshot = new ReadOnlyData(data);
            int Expected(int rate) => TreeMultipliersEngine.ExpectedAtlas(probe, snapshot, rate) ?? throw new InvalidDataException();
            if (before != after)
            {
                int previous = Expected(before), proposed = Expected(after);
                points = Math.Max(0, points - Math.Max(0, previous - proposed));
            }
            if (campaign.Enabled && campaign.AtlasObjectiveBonusPct > 0)
                desired = CampaignProgressionEngine.AtlasBonus(Expected(1), desired, campaign.AtlasObjectiveBonusPct);
        }
        return (spent, Math.Max(0, points - Math.Max(0, previousBonus - desired)));
    }
}
