using System.Collections.Concurrent;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>
/// Pure server-side campaign skip service integrated with Balance Studio Web UI.
/// - Prevents passive over-points on poe.ninja / BuildImport characters by trimming ExtraPassivePoints to the legal cap.
/// - Grants Acts 1-10 story, Kitava, passive/refund book, side quest, gem vendor (Nessa/Yeena/Clarissa/Siosa/Petarus&Vanja/Lilly Roth),
///   Bandit choice (default Eramir / Kill All +1 passive), Labyrinth trial, and zone AccessFlags.
/// - Unlocks all 90 campaign waypoints + all campaign World Map side-area pins (Visited).
/// - Opens the Ascendancy Class Selector UI for EVERY player (including co-op friends joining an existing town instance)
///   via GameEvents.ClientReady, skipping the popup cleanly if the character already has an Ascendancy.
/// - Grants configurable gold, refund points, ascendancy points, and extra currency/unique rewards (inventory -> stash overflow).
/// </summary>
public sealed class SkipCampaignService : IDisposable
{
    public const string FinalizedCharacterDataKey = "skip-campaign:applied";
    public const string ProgressCharacterDataKey = "skip-campaign:progress";
    internal const string PendingTravelKey = "skip-campaign:pending-travel";
    public const string DefaultStartingAreaId = "2_11_endgame_town";
    public const int DefaultStartingLevel = 68;
    public const ushort DefaultRefundPoints = 20;
    public const long StartingGold = 1_000_000;

    internal sealed record SkipCampaignProgress(
        bool FlagsDone = false,
        bool PassivesTrimmed = false,
        bool AscendancyDone = false,
        bool GoldGranted = false,
        List<SkipCampaignRewardEntry>? PendingRewards = null);

    static readonly string[] BanditRewardFlags =
    [
        "a2q7-QuestRewardTaken",
        "a2q1-QuestRewardTaken",
        "a2q2-QuestRewardTaken",
        "a2q3-QuestRewardTaken",
    ];

    static readonly string[] AllBanditChoiceFlags =
    [
        "a2q7-QuestRewardTaken",
        "a2q1-QuestRewardTaken",
        "a2q2-QuestRewardTaken",
        "a2q3-QuestRewardTaken",
        "a2b-KilledDexBandit",
        "a2b-KilledIntBandit",
        "a2b-KilledStrBandit",
        "a2b-DexAlly",
        "a2b-IntAlly",
        "a2b-StrAlly",
        "a2q7-EramirCombined",
    ];

    static readonly TimeSpan PendingAscendancyUiTtl = TimeSpan.FromMinutes(2);

    static readonly string[] KitavaAndStoryQuestFlags =
    [
        "a5q6-CompletedBoss",
        "SinOnKitavaDefeat",
        "EndGameAvailable",
        "CanChangePantheon",
        "a6q4-Congratulated",
        "a6q3-KilledBoss",
        "a7q4-KilledBoss",
        "TutorialPanelHideArticlePopups",
        "a6q1-KilledBoss",
        "a6q6-KilledBoss",
        "a6q7-KilledBoss",
        "a7q1-KilledBoss",
        "a7q9-KilledBoss",
        "a8q4-KilledBoss",
        "a8q23-KilledBosses",
        "a9q2-KilledBoss",
        "a9q5-KilledBoss",
        "CompletedAllTutorials",
        "LabyrinthAccess",
        "ScionUnlocked",
    ];

    // All Acts 1-10 Book of Skill quest flags (22 books = +23 passive points; a10q3 gives +2).
    static readonly string[] CampaignPassiveBookQuestFlags =
    [
        "a1q6-UsedRewardBook",
        "a1q7-UsedRewardBook",
        "a1q9-UsedRewardBook",
        "a2q5-UsedRewardBook",
        "a3q9-UsedRewardBook",
        "a3q11-UsedRewardBook",
        "a4q6-UsedRewardBook",
        "a5q3-UsedRewardBook",
        "a5q7-UsedRewardBook",
        "a6q3-UsedRewardBook",
        "a6q6-UsedRewardBook",
        "a6q7-UsedRewardBook",
        "a7q1-UsedRewardBook",
        "a7q6-UsedRewardBook",
        "a7q9-UsedRewardBook",
        "a8q4-UsedRewardBook",
        "a8q6-UsedRewardBook",
        "a8q7-UsedRewardBook",
        "a9q2-UsedRewardBook",
        "a9q5-UsedRewardBook",
        "a10q6-UsedRewardBook",
        "a10q3-UsedRewardBook",
    ];

    // All Acts 1-10 Book of Regrets side quests (Fetid Pool, Fallen from Grace, Fastis Fortuna, No Love for Old Ghosts).
    static readonly string[] CampaignRefundBookQuestFlags =
    [
        "a1q8-UsedRewardBook",
        "a6q4-UsedRewardBook",
        "a9q4-UsedRewardBook",
        "a10q4-UsedRewardBook",
    ];

    // Gem vendor unlocks (Siosa "A Fixture of Fate", Lilly Roth "Fallen from Grace") + all Acts 1-10 QuestRewardOffers
    // taken flags so Nessa, Yeena, Clarissa, Siosa, Petarus & Vanja, and Lilly Roth sell their full gem stock immediately.
    static readonly string[] GemVendorAndSideQuestFlags =
    [
        // Siosa (Act 3 Library - A Fixture of Fate) & Lilly Roth (Act 6/10/Epilogue - Fallen from Grace)
        GemVendorStock.SiosaUnlock,
        "a3q12-QuestReceived",
        GemVendorStock.LillyUnlock,
        "a6q4-AreaCleared",

        // Act 1 (Nessa gem tiers & side quests)
        "a1q1-QuestRewardTaken",
        "a1q5-QuestRewardTaken",
        "a1q5-QuestReward2Taken",
        "a1q4-QuestRewardTaken",
        "a1q4-QuestReward2Taken",
        "a1q2-QuestRewardTaken",
        "a1q2-NessaRewardTaken",
        "a1q3-QuestRewardTaken",

        // Act 2 (Yeena gem tiers)
        "a2q6-QuestRewardTaken",
        "a2q10-QuestRewardTaken",
        "a2q4-QuestRewardTaken",

        // Act 3 (Clarissa + Siosa gem tiers)
        "a3q1-QuestRewardTaken",
        "a3q4-QuestRewardTaken",
        "a3q8-QuestRewardTaken",
        "a3q12-QuestRewardTaken",
        "a3q13-QuestRewardTaken",

        // Act 4 (Petarus and Vanja gem tiers)
        "a4q3q4-QuestRewardTaken",
        "a4q2-QuestRewardTaken",

        // Act 5-10 side quests
        "a5q1-QuestRewardTaken",
        "a5q2-QuestRewardTaken",
        "a5q4-QuestRewardTaken",
        "a5q5-QuestRewardTaken",
        "a6q2-QuestRewardTaken",
        "a6q5-QuestRewardTaken",
        "a7q2-QuestRewardTaken",
        "a7q5-QuestRewardTaken",
        "a7q8-QuestRewardTaken",
        "a8q1-QuestRewardTaken",
        "a8q5-QuestRewardTaken",
        "a9q3-QuestRewardTaken",
        "a10q1-QuestRewardTaken",
        "a10q2-QuestRewardTaken",
        "a10q5-QuestRewardTaken",
    ];

    static readonly string[] LabyrinthTrialQuestFlags =
    [
        "NormalLabyrinthCompletedPrison",
        "NormalLabyrinthCompletedSins",
        "NormalLabyrinthCompletedCrypt",
        "NormalLabyrinthCompletedCrematorium",
        "NormalLabyrinthCompletedHedgeMaze",
        "NormalLabyrinthCompletedCatacombs",
        "CruelLabyrinthCompletedPrison",
        "CruelLabyrinthCompletedSins",
        "CruelLabyrinthCompletedCrypt",
        "MercilessLabyrinthCompletedBathHouse",
        "MercilessLabyrinthCompletedTunnel",
        "MercilessLabyrinthCompletedOssuary",
    ];

    // League quest flags for Lilly Hideout gem shop + Endgame Atlas / Map Device / Kirac.
    internal static readonly int[] EndgameLeagueQuestFlags =
    [
        Quests.League.LillyHideoutUnlocked,
        Quests.League.AtlasUnlocked,
        Quests.League.UsedMapDevice,
        Quests.League.UnlockedMapDevice,
        Quests.League.KiracUnlocked,
        263, 264, 265, 266, 267, 268, 269, 270, 271, 272, 273, 274, // Labyrinth trials, shared by league
    ];

    // Fallback list used only if WaypointCatalog.Areas.Entries is unavailable.
    static readonly string[] FallbackTownWaypoints =
    [
        "1_1_town",
        "1_2_town",
        "1_3_town",
        "1_4_town",
        "1_5_town",
        "2_6_town",
        "2_7_town",
        "2_8_town",
        "2_9_town",
        "2_10_town",
        "2_11_endgame_town",
        "Labyrinth_Airlock",
    ];

    // Display Russian names + accepted EN/RU aliases keyed by Ascendancy.dat Id (stable across patches).
    static readonly Dictionary<string, (string RuName, string[] Aliases)> AscendancyAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        // Marauder
        ["Juggernaut"] = ("Покоритель", ["juggernaut", "jugg", "покоритель", "джаггернаут", "джаггер", "джага"]),
        ["Berserker"] = ("Берсерк", ["berserker", "zerker", "берсерк", "берсеркер"]),
        ["Chieftain"] = ("Вождь", ["chieftain", "chief", "вождь", "чифтен"]),
        // Ranger (table Id is "Raider", display Name is "Warden")
        ["Raider"] = ("Хранительница", ["warden", "raider", "хранительница", "хранитель", "страж", "налетчик", "налётчик", "варден", "рейдер"]),
        ["Deadeye"] = ("Снайпер", ["deadeye", "снайпер", "дедай"]),
        ["Pathfinder"] = ("Следопыт", ["pathfinder", "pf", "следопыт", "пасфайндер"]),
        // Witch
        ["Occultist"] = ("Оккультист", ["occultist", "occu", "оккультист", "оккультистка"]),
        ["Elementalist"] = ("Маг стихий", ["elementalist", "ele", "маг стихий", "элементалист", "элементалистка"]),
        ["Necromancer"] = ("Некромант", ["necromancer", "necro", "некромант", "некромантка", "некр"]),
        // Duelist
        ["Slayer"] = ("Рубака", ["slayer", "рубака", "слеер", "слэер"]),
        ["Gladiator"] = ("Гладиатор", ["gladiator", "glad", "гладиатор"]),
        ["Champion"] = ("Чемпион", ["champion", "champ", "чемпион"]),
        // Templar
        ["Inquisitor"] = ("Инквизитор", ["inquisitor", "inq", "инквизитор"]),
        ["Hierophant"] = ("Иерофант", ["hierophant", "hiero", "иерофант"]),
        ["Guardian"] = ("Защитник", ["guardian", "защитник", "гвардиан", "страж"]),
        // Shadow
        ["Assassin"] = ("Убийца", ["assassin", "убийца", "ассасин", "асасин"]),
        ["Trickster"] = ("Плут", ["trickster", "плут", "трикстер"]),
        ["Saboteur"] = ("Диверсант", ["saboteur", "sabo", "диверсант", "саботер", "саботёр"]),
        // Scion
        ["Ascendant"] = ("Вознёсшаяся", ["ascendant", "вознесшаяся", "вознёсшаяся", "восходящая", "асцендант"]),
        ["Reliquarian"] = ("Реликварий", ["reliquarian", "реликварий", "хранительница реликвий"]),
        ["Luminary"] = ("Светоч", ["luminary", "светоч", "люминарий"]),
    };

    readonly BalanceStudioState _state;
    readonly UniqueCatalogBridge _uniqueCatalog;
    readonly CampaignProgressionEngine _progression;
    readonly ConcurrentDictionary<string, byte> _finalizedKeys = new(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<Guid, DateTimeOffset> _pendingAscendancyUi = new();
    sealed record OpenSelector(Guid CharacterId, DateTimeOffset Expires);
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<Player, OpenSelector> _selectors = new();
    IDisposable? _restSub;
    readonly Action<string> _log;

    IDisposable? _clientReadySub;
    IDisposable? _ascendancyPacketSub;

    public SkipCampaignService(BalanceStudioState state, UniqueCatalogBridge uniqueCatalog, CampaignProgressionEngine progression, Action<string> log)
    {
        _state = state;
        _uniqueCatalog = uniqueCatalog;
        _progression = progression;
        _log = log;
    }

    public void Register(string ownerId)
    {
        // Use ClientReady (fires for EVERY player joining an area, including co-op friends joining an existing town),
        // NOT AreaGenerated (which fires only once when the first player creates the instance).
        _clientReadySub = GameEvents.ClientReady.Add(ownerId, OnClientReadyAsync);
        _restSub = GameEvents.CharacterAtRest.Add(ownerId, player =>
        {
            _selectors.Remove(player);
            return Task.CompletedTask;
        });
        _ascendancyPacketSub = GameEvents.Packet(InstanceWaypoints.AscendancyChosenId).Add(ownerId, OnAscendancyChosenPacketAsync);
    }

    public void Dispose()
    {
        _clientReadySub?.Dispose();
        _clientReadySub = null;
        _ascendancyPacketSub?.Dispose();
        _ascendancyPacketSub = null;
        _restSub?.Dispose();
        _restSub = null;
        _finalizedKeys.Clear();
        _selectors.Clear();
        _pendingAscendancyUi.Clear();
    }

    /// <summary>
    /// Builds the full deduplicated list of campaign quest flags including Acts 1-10 story, passive/refund books,
    /// gem vendor & side quest unlocks, Labyrinth trials, and every campaign WorldAreas AccessFlag.
    /// </summary>
    public static IReadOnlyList<string> ResolveBaseCampaignQuestFlags()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var list = new List<string>(128);

        void AddRange(IEnumerable<string> source)
        {
            foreach (string raw in source)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string flag = raw.Trim();
                if (seen.Add(flag))
                    list.Add(flag);
            }
        }

        AddRange(KitavaAndStoryQuestFlags);
        AddRange(CampaignPassiveBookQuestFlags);
        AddRange(CampaignRefundBookQuestFlags);
        AddRange(GemVendorAndSideQuestFlags);
        AddRange(LabyrinthTrialQuestFlags);

        // Also include every WorldAreas AccessFlag (EndQuestFlags) for Acts 1-10 + Karui Shores + Aspirants' Plaza
        // so all boss gates, doors, and side-location area access checks pass cleanly.
        if (ClientTables.Has("QuestFlags"))
        {
            var flagTable = ClientTables.Table("QuestFlags");
            foreach (var e in WaypointCatalog.Areas.Entries)
            {
                if (!IsCampaignAreaId(e.Id) || e.AccessFlags is null) continue;
                foreach (int row in e.AccessFlags)
                {
                    if (row < 0 || row >= flagTable.Count) continue;
                    string? name = flagTable[row].Text("Id");
                    if (!string.IsNullOrWhiteSpace(name) && !string.Equals(name, "NEVER_SET", StringComparison.Ordinal) && seen.Add(name))
                        list.Add(name);
                }
            }
        }

        // WorldAreas access flags must never bypass the configured Labyrinth tier.
        foreach (var completion in LabyrinthCompletions(8)) list.Remove(completion);
        return list;
    }

    static bool IsCampaignAreaId(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        return id.StartsWith("1_", StringComparison.Ordinal)
            || id.StartsWith("2_", StringComparison.Ordinal)
            || string.Equals(id, WaypointCatalog.LabyrinthPlaza, StringComparison.Ordinal);
    }

    /// <summary>
    /// Returns the exact quest flags for the Act 2 "Deal with the Bandits" choice.
    /// </summary>
    public static string[] ResolveBanditQuestFlags(string banditChoice) => SkipCampaignConfig.NormalizeBandit(banditChoice) switch
    {
        "eramir" => ["a2q7-QuestRewardTaken", "a2b-KilledDexBandit", "a2b-KilledIntBandit", "a2b-KilledStrBandit", "a2b-Congratulated", "a2q7-EramirCombined"],
        "kraityn" => ["a2q1-QuestRewardTaken", "a2b-DexAlly", "a2b-KilledIntBandit", "a2b-KilledStrBandit", "a2b-Congratulated"],
        "alira" => ["a2q2-QuestRewardTaken", "a2b-IntAlly", "a2b-KilledDexBandit", "a2b-KilledStrBandit", "a2b-Congratulated"],
        "oak" => ["a2q3-QuestRewardTaken", "a2b-StrAlly", "a2b-KilledDexBandit", "a2b-KilledIntBandit", "a2b-Congratulated"],
        _ => [],
    };

    public static string FormatBanditLabel(string banditChoice) => FormatBanditLabel(banditChoice, InGameText.IsRu);

    public static string FormatBanditLabel(string banditChoice, bool ru) => SkipCampaignConfig.NormalizeBandit(banditChoice) switch
    {
        "eramir" => ru ? "Убить всех (Эрамир, +1 очко пассивок)" : "Kill All (Eramir, +1 passive skill point)",
        "alira" => ru ? "Помочь Алире (+15% ко всем стихийным резистам)" : "Help Alira (+15% to all Elemental Resistances)",
        "kraityn" => ru ? "Помочь Крайтину (+8% скорости передвижения)" : "Help Kraityn (+8% increased Movement Speed)",
        "oak" => ru ? "Помочь Дубу (+40 к здоровью)" : "Help Oak (+40 to maximum Life)",
        _ => ru ? "Оставить открытым" : "Leave open",
    };

    internal static string[] LabyrinthCompletions(int points) => points switch
    {
        >= 8 => ["LabyrinthKilledIzaro", "LabyrinthComplete1", "LabyrinthComplete2", "LabyrinthComplete3", "LabyrinthCompleteMaps"],
        >= 6 => ["LabyrinthKilledIzaro", "LabyrinthComplete1", "LabyrinthComplete2", "LabyrinthComplete3"],
        >= 4 => ["LabyrinthKilledIzaro", "LabyrinthComplete1", "LabyrinthComplete2"],
        >= 2 => ["LabyrinthKilledIzaro", "LabyrinthComplete1"],
        _ => [],
    };

    public static string[] ResolveAscendancyAwardKeys(int points) => SkipCampaignConfig.NormalizeAscendancyPoints(points) switch
    {
        0 => [],
        2 => ["normal"],
        4 => ["normal", "cruel"],
        6 => ["normal", "cruel", "merciless"],
        _ => ["normal", "cruel", "merciless", "eternal"],
    };

    /// <summary>
    /// Collects all Acts 1-10 campaign waypoints (towns + combat zones), Karui Shores (2_11_endgame_town),
    /// and Aspirants' Plaza (Labyrinth_Airlock) from WaypointCatalog (90 waypoints total in 3.29.3c/d).
    /// </summary>
    public static IReadOnlyList<string> ResolveAllCampaignWaypoints()
    {
        var entries = WaypointCatalog.Areas.Entries;
        if (entries.Count == 0)
            return FallbackTownWaypoints;

        var list = new List<string>(entries.Count);
        foreach (var e in entries)
        {
            if (IsCampaignAreaId(e.Id))
                list.Add(e.Id);
        }
        return list.Count > 0 ? list : FallbackTownWaypoints;
    }

    /// <summary>
    /// Collects all campaign World Map pinned areas (including non-waypoint side locations) so every side pin
    /// and World Map connection line across Acts 1-10 is revealed.
    /// </summary>
    public static IReadOnlyList<string> ResolveAllCampaignPinnedAreas()
    {
        var list = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in WaypointCatalog.Visits.PinnedAreas)
        {
            if (IsCampaignAreaId(id) && seen.Add(id))
                list.Add(id);
        }
        foreach (string id in ResolveAllCampaignWaypoints())
        {
            if (seen.Add(id))
                list.Add(id);
        }
        return list;
    }

    static bool IsPersistedFinalized(IPlayerWorld world)
        => string.Equals(world.CharacterData.Get(FinalizedCharacterDataKey), "1", StringComparison.Ordinal);

    internal static bool HasAllCoreStoryFlags(IPlayerWorld world)
    {
        if (!world.HasQuestFlag("EndGameAvailable", earnedOnly: true))
            return false;
        if (!world.HasQuestFlag("a5q6-CompletedBoss", earnedOnly: true))
            return false;
        foreach (string flag in CampaignPassiveBookQuestFlags)
        {
            if (!world.HasQuestFlag(flag, earnedOnly: true))
                return false;
        }
        return true;
    }

    static string BuildFinalizationKey(Player player)
    {
        var id = player.Character?.Id ?? Guid.Empty;
        if (id != Guid.Empty)
            return id.ToString("N");
        return (player.Character?.Name ?? Program.CharacterName(player)).Trim();
    }

    static byte BaseClassOf(Player player)
        => (byte)Program.Skills.ClassFor(player.Character.ClassRow).IntegerId;

    static List<AscendancyCatalog.Definition> NormalChoicesFor(Player player)
    {
        byte baseClass = BaseClassOf(player);
        return Game.Ascendancies.Choices(baseClass)
            .Where(d => d.Identity.Family == AscendancyFamily.Normal)
            .OrderBy(d => d.ClassNo)
            .ToList();
    }

    static string FormatAscendancyLabel(AscendancyCatalog.Definition def, bool ru)
    {
        if (ru && AscendancyAliases.TryGetValue(def.Identity.Id, out var info) && !string.IsNullOrWhiteSpace(info.RuName))
            return $"{def.Name} ({info.RuName})";
        return def.Name;
    }

    static string FormatAscendancySelection(AscendancyIdentity selection, bool ru)
    {
        var def = Game.Ascendancies.Definitions.FirstOrDefault(d => AscendancyCatalog.SameChoice(d.Identity, selection));
        return def is not null ? FormatAscendancyLabel(def, ru) : selection.Id;
    }

    static string FormatChoicesList(IReadOnlyList<AscendancyCatalog.Definition> choices, bool ru)
        => string.Join(", ", choices.Select(c => FormatAscendancyLabel(c, ru)));

    static string NormalizeToken(string text)
        => string.Join(' ', text.Trim().ToLowerInvariant().Replace('ё', 'е').Split(' ', StringSplitOptions.RemoveEmptyEntries));

    static bool MatchesDefinition(AscendancyCatalog.Definition def, string normalizedQuery, out bool isExact)
    {
        if (NormalizeToken(def.Name) == normalizedQuery || NormalizeToken(def.Identity.Id) == normalizedQuery)
        {
            isExact = true;
            return true;
        }

        if (AscendancyAliases.TryGetValue(def.Identity.Id, out var info))
        {
            foreach (string alias in info.Aliases)
            {
                if (NormalizeToken(alias) == normalizedQuery)
                {
                    isExact = true;
                    return true;
                }
            }
            if (normalizedQuery.Length >= 3)
            {
                foreach (string alias in info.Aliases)
                {
                    if (NormalizeToken(alias).StartsWith(normalizedQuery, StringComparison.Ordinal))
                    {
                        isExact = false;
                        return true;
                    }
                }
            }
        }

        if (normalizedQuery.Length >= 3
            && (NormalizeToken(def.Name).StartsWith(normalizedQuery, StringComparison.Ordinal)
                || NormalizeToken(def.Identity.Id).StartsWith(normalizedQuery, StringComparison.Ordinal)))
        {
            isExact = false;
            return true;
        }

        isExact = false;
        return false;
    }

    async Task OnClientReadyAsync(Player player)
    {
        if (!_state.Current.SkipCampaign.Enabled || !CanApply(player)) return;
        if (player.Layout.Id == DefaultStartingAreaId)
            ConfirmArrival(Program.WorldOf(player));
        if (player.Character.Id is not Guid id || !_pendingAscendancyUi.TryGetValue(id, out var expires)) return;
        var queued = new KeyValuePair<Guid, DateTimeOffset>(id, expires);
        if (!_state.Current.SkipCampaign.Enabled || DateTimeOffset.UtcNow >= expires || player.Closed || player.LeavingArea)
        {
            _pendingAscendancyUi.TryRemove(queued);
            return;
        }

        var who = Program.PlayerOf(player);
        bool ru = InGameText.IsRu;
        if (player.Character.MainAscendancy.Selection is { } existing)
        {
            _pendingAscendancyUi.TryRemove(queued);
            await who.Tell(InGameText.L(ru,
                $"[Skip Campaign] Класс Восхождения уже выбран ({FormatAscendancySelection(existing, true)}), окно выбора пропущено.",
                $"[Skip Campaign] Ascendancy class is already chosen ({FormatAscendancySelection(existing, false)}); skipping selector."));
            return;
        }

        // Small delay so co-op / joining clients finish local area UI initialization before opening 0x007b.
        await Task.Delay(350);
        if (player.Closed || player.LeavingArea || player.Character.MainAscendancy.Selection is not null)
            return;

        var choices = NormalChoicesFor(player);
        if (choices.Count > 0)
        {
            await who.Tell(InGameText.L(ru,
                $"[Skip Campaign] Доступные Восхождения для вашего класса: {FormatChoicesList(choices, true)}. Введите /skipcampaign ascend <Класс>, чтобы выбрать восхождение сразу (или выберите в открывшемся окне).",
                $"[Skip Campaign] Available Ascendancies for your class: {FormatChoicesList(choices, false)}. Type /skipcampaign ascend <Class> to choose immediately (or pick in the popup window)."));
        }

        if (_pendingAscendancyUi.TryRemove(queued) && choices.Count > 0)
            await OpenSelectorAsync(player, id, expires);
    }

    internal bool ArmSelector(Player player, Guid id, DateTimeOffset expires)
    {
        if (id == Guid.Empty || player.Character.Id != id || expires <= DateTimeOffset.UtcNow
            || player.Closed || player.LeavingArea || player.Character.MainAscendancy.Selection is not null
            || !_state.Current.SkipCampaign.Enabled) return false;
        _selectors.AddOrUpdate(player, new(id, expires));
        return true;
    }

    async Task OpenSelectorAsync(Player player, Guid id, DateTimeOffset expires)
    {
        if (!ArmSelector(player, id, expires)) return;
        try
        {
            await Program.PlayerOf(player).Send(InstanceWaypoints.OpenUi(InstanceWaypoints.AscendancySelectUi),
                "0x007b open ascendancy class selector (skip-campaign)");
        }
        catch
        {
            _selectors.Remove(player);
            throw;
        }
    }

    // Only the actual popup in this area authorizes a single reply. Invalid choices cancel it.
    internal AscendancyCatalog.Definition? TakeSelection(Player player, byte[] bytes)
    {
        if (!_selectors.Remove(player, out var pending)
            || pending.CharacterId != player.Character.Id || DateTimeOffset.UtcNow >= pending.Expires
            || !_state.Current.SkipCampaign.Enabled || player.Closed || player.LeavingArea
            || player.Character.MainAscendancy.Selection is not null || LabyrinthDay.IsChamber(player.Layout.Id)
            || bytes.Length != InstanceWaypoints.AscendancyChosenLength) return null;

        byte row = bytes[2];
        byte baseClass = BaseClassOf(player);
        return Game.Ascendancies.Choices(baseClass)
            .FirstOrDefault(d => d.Identity.Family == AscendancyFamily.Normal && d.TableRow == row);
    }

    async Task<bool> OnAscendancyChosenPacketAsync(Player player, byte[] bytes)
    {
        if (!_state.Current.SkipCampaign.Enabled || !CanApply(player)) return false;
        if (TakeSelection(player, bytes) is not { } chosen) return false;
        await ApplyAscendancySelectionAsync(player, chosen, "ui");
        return true;
    }

    async Task ApplyAscendancySelectionAsync(Player player, AscendancyCatalog.Definition chosen, string source)
    {
        var who = Program.PlayerOf(player);
        var world = Program.WorldOf(player);
        bool ru = InGameText.IsRu;

        if (player.Character.MainAscendancy.Selection is { } current && AscendancyCatalog.SameChoice(current, chosen.Identity))
        {
            await who.Tell(InGameText.L(ru,
                $"[Skip Campaign] Восхождение {FormatAscendancyLabel(chosen, true)} уже выбрано у этого персонажа.",
                $"[Skip Campaign] Ascendancy {FormatAscendancyLabel(chosen, false)} is already selected on this character."));
            return;
        }

        try
        {
            Game.SelectMainAscendancy(player, chosen);
        }
        catch (Exception ex) when (ex is AscendancyRuleException or PassiveProgressConflictException)
        {
            await who.Tell(InGameText.L(ru,
                $"[Skip Campaign] Не удалось выбрать {FormatAscendancyLabel(chosen, true)}: {ex.Message}",
                $"[Skip Campaign] Failed to select {FormatAscendancyLabel(chosen, false)}: {ex.Message}"));
            return;
        }

        string charName = player.Character?.Name ?? Program.CharacterName(player);
        _log($"[skip-campaign] Ascendancy selected ({source}) for '{charName}': {chosen.Name} (row {chosen.TableRow}).");

        await who.Tell(InGameText.L(ru,
            $"[Skip Campaign] Выбрано Восхождение: {FormatAscendancyLabel(chosen, true)}! Обновляем дерево пассивок и характеристики...",
            $"[Skip Campaign] Selected Ascendancy: {FormatAscendancyLabel(chosen, false)}! Reloading passive tree and stats..."));

        // Reload the current area at the player's exact position so the client receives the updated class byte,
        // passive skill tree (0x0033), and rebuilt character stats.
        await world.TravelToAsync(Game.AscendancyReload(player), $"skip-campaign ascend {chosen.Name}");
    }

    async Task HandleAscendSubcommandAsync(Player player, string[] args)
    {
        var who = Program.PlayerOf(player);
        bool ru = InGameText.IsRu;
        var choices = NormalChoicesFor(player);
        if (choices.Count == 0)
        {
            await who.Tell(InGameText.L(ru,
                "[Skip Campaign] Не удалось загрузить список Восхождений для вашего класса.",
                "[Skip Campaign] Could not load Ascendancy choices for your class."));
            return;
        }

        string rawQuery = string.Join(' ', args.Skip(1)).Trim();
        if (rawQuery.Length == 0)
        {
            if (player.Character.MainAscendancy.Selection is { } already)
            {
                await who.Tell(InGameText.L(ru,
                    $"[Skip Campaign] У этого персонажа уже выбрано Восхождение: {FormatAscendancySelection(already, true)}.",
                    $"[Skip Campaign] This character already has an Ascendancy selected: {FormatAscendancySelection(already, false)}."));
                return;
            }
            await who.Tell(InGameText.L(ru,
                $"[Skip Campaign] Доступные Восхождения для вашего класса: {FormatChoicesList(choices, true)}.\nВведите /skipcampaign ascend <Класс>, чтобы выбрать восхождение сразу.",
                $"[Skip Campaign] Available Ascendancies for your class: {FormatChoicesList(choices, false)}.\nType /skipcampaign ascend <Class> to select it immediately."));
            if (_selectors.TryGetValue(player, out var open) && open.CharacterId == player.Character.Id
                && open.Expires > DateTimeOffset.UtcNow)
            {
                await who.Send(InstanceWaypoints.OpenUi(InstanceWaypoints.AscendancySelectUi), "0x007b open ascendancy class selector (/skipcampaign ascend)");
            }
            return;
        }

        string normalized = NormalizeToken(rawQuery);
        AscendancyCatalog.Definition? exactMatch = null;
        var prefixMatches = new List<AscendancyCatalog.Definition>();
        foreach (var def in choices)
        {
            if (MatchesDefinition(def, normalized, out bool isExact))
            {
                if (isExact)
                {
                    exactMatch = def;
                    break;
                }
                prefixMatches.Add(def);
            }
        }

        AscendancyCatalog.Definition? chosen = exactMatch ?? (prefixMatches.Count == 1 ? prefixMatches[0] : null);
        if (chosen is null)
        {
            // Check if the player typed a valid Ascendancy belonging to a different base class.
            var otherClass = Game.Ascendancies.Definitions
                .Where(d => d.Identity.Family == AscendancyFamily.Normal && d.BaseClass != BaseClassOf(player))
                .FirstOrDefault(d => MatchesDefinition(d, normalized, out _));

            if (otherClass is not null)
            {
                await who.Tell(InGameText.L(ru,
                    $"[Skip Campaign] Восхождение {FormatAscendancyLabel(otherClass, true)} не подходит вашему базовому классу. Доступные для вас: {FormatChoicesList(choices, true)}.",
                    $"[Skip Campaign] Ascendancy {FormatAscendancyLabel(otherClass, false)} does not belong to your base class. Available: {FormatChoicesList(choices, false)}."));
                return;
            }

            if (prefixMatches.Count > 1)
            {
                await who.Tell(InGameText.L(ru,
                    $"[Skip Campaign] Найдено несколько вариантов для \"{rawQuery}\": {FormatChoicesList(prefixMatches, true)}. Уточните название.",
                    $"[Skip Campaign] Multiple Ascendancies match \"{rawQuery}\": {FormatChoicesList(prefixMatches, false)}. Please be more specific."));
                return;
            }

            await who.Tell(InGameText.L(ru,
                $"[Skip Campaign] Неизвестное Восхождение \"{rawQuery}\". Доступные для вашего класса: {FormatChoicesList(choices, true)}.",
                $"[Skip Campaign] Unknown Ascendancy \"{rawQuery}\". Available for your class: {FormatChoicesList(choices, false)}."));
            return;
        }

        _selectors.Remove(player);
        if (player.Character.Id is Guid id) _pendingAscendancyUi.TryRemove(id, out _);
        await ApplyAscendancySelectionAsync(player, chosen, "chat");
    }

    /// <summary>
    /// Searches base items (currency, scrolls, gear) and uniques for the Web UI reward builder autocomplete.
    /// </summary>
    public List<object> SearchRewardCandidates(string query, int limit = 25, bool ru = false)
    {
        string q = (query ?? "").Trim();
        var results = new List<object>();
        if (q.Length == 0) return results;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. Exact & prefix/substring currency and stackable items from ItemCatalog
        if (Program.Items is not null)
        {
            var baseMatches = Program.Items.All
                .Where(b => b.Supported && !string.IsNullOrWhiteSpace(b.Name)
                    && (b.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || b.Id.Contains(q, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(b => b.Name.Equals(q, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(b => b.Name.StartsWith(q, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(b => b.MaxStack > 1)
                .ThenBy(b => b.Name.Length)
                .Take(limit);

            foreach (var bt in baseMatches)
            {
                string kind = bt.MaxStack > 1 ? "currency" : "item";
                if (!seen.Add($"{kind}:{bt.Id}")) continue;
                results.Add(new
                {
                    Target = bt.Name,
                    Id = bt.Id,
                    Kind = kind,
                    MaxStack = bt.MaxStack,
                    Label = bt.Name,
                    Sub = bt.MaxStack > 1
                        ? (ru ? $"Валюта / стак до {bt.MaxStack}" : $"Currency / stack up to {bt.MaxStack}")
                        : bt.Class,
                });
                if (results.Count >= limit) break;
            }
        }

        // 2. Uniques from UniqueCatalogBridge
        if (results.Count < limit)
        {
            var (exact, matches) = _uniqueCatalog.SearchUniques(q);
            var uniqueList = exact is not null
                ? new[] { exact }.Concat(matches.Where(m => !ReferenceEquals(m, exact)))
                : matches;

            foreach (var u in uniqueList)
            {
                if (!seen.Add($"unique:{u.Key}")) continue;
                results.Add(new
                {
                    Target = u.Name,
                    Id = u.Key,
                    Kind = "unique",
                    MaxStack = 1,
                    Label = u.Name,
                    Sub = ru ? $"Уник ({u.BaseName})" : $"Unique ({u.BaseName})",
                });
                if (results.Count >= limit) break;
            }
        }

        return results;
    }

    static ItemCatalog.BaseType? ResolveBaseType(string target)
    {
        if (string.IsNullOrWhiteSpace(target) || Program.Items is null) return null;
        string q = target.Trim();
        return Program.Items.ById(q)
            ?? Program.Items.Find(q)
            ?? Program.Items.All.FirstOrDefault(b => b.Supported && b.Name.Equals(q, StringComparison.OrdinalIgnoreCase));
    }

    UniqueDescriptor? ResolveUnique(string target)
    {
        if (string.IsNullOrWhiteSpace(target)) return null;
        string q = target.Trim();
        if (_uniqueCatalog.ByKey(q) is { } byKey) return byKey;
        var (exact, matches) = _uniqueCatalog.SearchUniques(q);
        return exact ?? matches.FirstOrDefault(m => m.Name.Equals(q, StringComparison.OrdinalIgnoreCase)) ?? matches.FirstOrDefault();
    }

    async Task<(int GrantedInv, int GrantedStash, int Overflow, List<string> Summary, List<SkipCampaignRewardEntry> RemainingPending)> GrantExtraRewardsAsync(
        Player player, IReadOnlyList<SkipCampaignRewardEntry> rewards, Action<List<SkipCampaignRewardEntry>> commit)
    {
        var summary = new List<string>();
        var remainingPending = new List<SkipCampaignRewardEntry>();
        if (rewards.Count == 0 || Program.Items is null)
        {
            if (Program.Items is null) remainingPending.AddRange(rewards);
            Saves.Atomically(() => commit(remainingPending));
            return (0, 0, 0, summary, remainingPending);
        }

        string charName = player.Character?.Name ?? Program.CharacterName(player);
        var inv = PlayerInventories.For(charName, Program.Items);
        var stash = Game.PersonalStashOf(player);
        var rng = Game.AreaRng(player);

        var itemsToGrant = new List<(Item Item, string Label, string Kind, string Target)>();
        foreach (var entry in rewards)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.Target)) continue;
            string target = entry.Target.Trim();
            string kind = SkipCampaignConfig.NormalizeRewardKind(entry.Kind);
            int amount = Math.Clamp(entry.Amount <= 0 ? 1 : entry.Amount, 1, 100_000);

            ItemCatalog.BaseType? bt = null;
            UniqueDescriptor? uniq = null;

            if (kind == "unique")
            {
                uniq = ResolveUnique(target);
            }
            else if (kind is "currency" or "item")
            {
                bt = ResolveBaseType(target);
            }
            else
            {
                // Auto mode: prefer exact base type (currency/scrolls/items), then unique, then fuzzy base type
                bt = ResolveBaseType(target);
                if (bt is null)
                    uniq = ResolveUnique(target);
            }

            if (uniq is not null)
            {
                int count = Math.Clamp(amount, 1, 20);
                for (int i = 0; i < count; i++)
                {
                    var uItem = _uniqueCatalog.CreateUniqueItem(uniq, rng);
                    if (uItem is not null)
                        itemsToGrant.Add((uItem, uniq.Name, "unique", target));
                }
            }
            else if (bt is not null && bt.Supported)
            {
                int maxStack = Math.Max(1, (int)bt.MaxStack);
                if (maxStack > 1)
                {
                    int remaining = amount;
                    while (remaining > 0)
                    {
                        ushort chunk = (ushort)Math.Min(remaining, ushort.MaxValue);
                        var stackItem = ItemCatalog.Create(bt, random: rng) with { StackSize = chunk };
                        itemsToGrant.Add((stackItem, $"{chunk}× {bt.Name}", kind, target));
                        remaining -= chunk;
                    }
                }
                else
                {
                    int count = Math.Clamp(amount, 1, 20);
                    for (int i = 0; i < count; i++)
                        itemsToGrant.Add((ItemCatalog.Create(bt, random: rng), bt.Name, kind, target));
                }
            }
            else
            {
                _log($"[skip-campaign] Could not resolve extra reward '{target}' (kind={kind}).");
            }
        }

        int grantedInv = 0;
        int grantedStash = 0;
        int overflow = 0;
        var invChanges = new List<PlayerInventories.Stacking>();

        // Persist placements, remaining rewards, gold and the travel marker as one unit. Send only after commit.
        Saves.Atomically(() =>
        {
            foreach (var (item, label, kind, target) in itemsToGrant)
            {
                int left = item.StackSize;

                // 1. Try Main Inventory first
                var invRes = inv.AddStacked(PlayerInventories.MainInventory, item, Game.ShapeOf);
                if (invRes.Any)
                {
                    invChanges.Add(invRes);
                    int placed = left - invRes.Left;
                    if (placed > 0) grantedInv++;
                    left = invRes.Left;
                }

                // 2. Overflow into Personal Stash tabs (Currency tab, Normal/Premium/Quad tabs, etc.)
                if (left > 0 && stash.Count > 0)
                {
                    bool anyStash = false;
                    for (int tab = 0; tab < stash.Count && left > 0; tab++)
                    {
                        var stashChunk = item with { StackSize = (ushort)Math.Min(left, ushort.MaxValue) };
                        var stRes = stash.AddStacked(tab, stashChunk, Game.ShapeOf, out _);
                        if (stRes is not null && stRes.Any)
                        {
                            anyStash = true;
                            left = stRes.Left;
                        }
                    }
                    if (anyStash) grantedStash++;
                }

                if (left > 0)
                {
                    overflow++;
                    remainingPending.Add(new SkipCampaignRewardEntry { Kind = kind, Target = target, Amount = left });
                }
                else
                {
                    summary.Add(label);
                }
            }

            commit(remainingPending);
        });

        if (invChanges.Count > 0 && !player.Closed)
        {
            try
            {
                foreach (var change in invChanges)
                {
                    await Program.Send(player,
                        InstanceItems.InventoryChange(
                            PlayerInventories.InventoryId(PlayerInventories.MainInventory),
                            inv.NextRevision(PlayerInventories.MainInventory),
                            change.RemovedIds,
                            change.AddedItems),
                        "0x00bf skip-campaign extra reward");
                }
                await GameEvents.RunInventoryChanged(player, PlayerInventories.MainInventory);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
        }

        return (grantedInv, grantedStash, overflow, summary, remainingPending);
    }

    internal static bool HasBanditReward(Player player) =>
        BanditRewardFlags.Any(player.Character.HasQuestFlag);

    internal static bool HasBuildImportBackup(Guid? characterId)
    {
        if (characterId is not Guid id || id == Guid.Empty || !Saves.IsOpen) return false;
        try
        {
            bool found = false;
            StashAdminService.QuerySavesDb("SELECT 1 FROM meta WHERE key LIKE $prefix LIMIT 1",
                [("$prefix", $"character-build-backup/{id:N}/%")], _ => found = true);
            return found;
        }
        catch
        {
            return false;
        }
    }

    static SkipCampaignProgress? LoadProgress(IPlayerWorld world)
    {
        string? raw = world.CharacterData.Get(ProgressCharacterDataKey);
        if (raw is null) return new SkipCampaignProgress();
        try
        {
            var progress = JsonSerializer.Deserialize<SkipCampaignProgress>(raw);
            if (progress?.PendingRewards?.Any(x => x is null || x.Amount <= 0 || string.IsNullOrWhiteSpace(x.Target)) == true) return null;
            return progress;
        }
        catch (JsonException) { return null; }
    }

    static void SaveProgress(IPlayerWorld world, SkipCampaignProgress progress)
    {
        string json = JsonSerializer.Serialize(progress);
        world.CharacterData.Change(ProgressCharacterDataKey, _ => json);
    }

    static void ClearProgress(IPlayerWorld world) =>
        world.CharacterData.Remove(ProgressCharacterDataKey);

    internal static ushort RetainExtraPoints(
        ushort current,
        int minimum,
        int newQuestPoints,
        int studioBonus,
        int importedCompensation)
    {
        // Only trim known imported build quest-compensation points; never subtract legitimate third-party
        // ExtraPassivePoints (Skill Books, GM grants, other mods) or studioBonus / allocated tree minimum.
        int safeStudio = Math.Max(0, studioBonus);
        int nonStudio = Math.Max(0, current - safeStudio);
        int trimmable = Math.Clamp(importedCompensation, 0, nonStudio);
        int thirdParty = nonStudio - trimmable;
        int trim = Math.Min(trimmable, Math.Max(0, newQuestPoints));
        int preserved = safeStudio + thirdParty + (trimmable - trim);
        int floor = Math.Max(minimum, safeStudio + thirdParty);
        return (ushort)Math.Min(current, Math.Max(floor, preserved));
    }

    internal static ushort RetainExtraPoints(ushort current, int minimum, int newQuestPoints, int studioBonus) =>
        RetainExtraPoints(current, minimum, newQuestPoints, studioBonus, importedCompensation: Math.Max(0, current - Math.Max(0, studioBonus)));

    internal string FormatStatusText(SkipCampaignConfig cfg, bool applied, IReadOnlyList<AscendancyCatalog.Definition> choices, bool ru)
    {
        int wpCount = ResolveAllCampaignWaypoints().Count;
        int flagCount = ResolveBaseCampaignQuestFlags().Count + LabyrinthCompletions(cfg.AscendancyPoints).Length + ResolveBanditQuestFlags(cfg.DefaultBandit).Length;
        if (ru)
        {
            return $"[Skip Campaign] Команда: {(cfg.Enabled ? "ВКЛ" : "ВЫКЛ")}. Статус персонажа: {(applied ? "уже применён" : "не применён")}. "
                + $"Настройки: ур. {cfg.TargetLevel}, {flagCount} квестовых флагов (вкл. вендоров камней Сиосу и Лилли Рот), бандиты: {FormatBanditLabel(cfg.DefaultBandit, true)}, "
                + $"все {wpCount} вейпоинтов, {cfg.RefundPoints} очков сброса, {cfg.AscendancyPoints} очков Восхождения, {cfg.StartingGold:N0} золота"
                + (cfg.ExtraRewards.Count > 0 ? $", доп. наград: {cfg.ExtraRewards.Count}" : "") + ". "
                + $"Выбор Восхождения: /skipcampaign ascend <Класс> ({FormatChoicesList(choices, true)}).";
        }
        return $"[Skip Campaign] Command: {(cfg.Enabled ? "ON" : "OFF")}. Character status: {(applied ? "already applied" : "not applied")}. "
            + $"Settings: lvl {cfg.TargetLevel}, {flagCount} quest flags (incl. gem vendors Siosa & Lilly Roth), bandits: {FormatBanditLabel(cfg.DefaultBandit, false)}, "
            + $"all {wpCount} waypoints, {cfg.RefundPoints} refund pts, {cfg.AscendancyPoints} Ascendancy pts, {cfg.StartingGold:N0} gold"
            + (cfg.ExtraRewards.Count > 0 ? $", extra rewards: {cfg.ExtraRewards.Count}" : "") + ". "
            + $"Ascendancy: /skipcampaign ascend <Class> ({FormatChoicesList(choices, false)}).";
    }

    internal static string FormatDisabledText(bool ru) => InGameText.L(ru,
        "[Skip Campaign] Команда /skipcampaign отключена в настройках Balance Studio.",
        "[Skip Campaign] Command /skipcampaign is disabled in Balance Studio settings.");

    internal static string FormatUsageText(bool ru) => InGameText.L(ru,
        "[Skip Campaign] Использование: /skipcampaign | /skipcampaign apply | /skipcampaign ascend <Класс> | /skipcampaign status",
        "[Skip Campaign] Usage: /skipcampaign | /skipcampaign apply | /skipcampaign ascend <Class> | /skipcampaign status");

    internal static bool CanApply(Player player) =>
        Saves.IsOpen && !player.Closed && !Game.HardcoreProgressBlocked(player) && player.PlayerLife != 0
        && !player.LeavingArea && player.PendingTransfer is null;

    internal static bool Qualifies(CharacterSaves.LeagueCharacterInfo c, int minimum) =>
        !c.HardcoreDead && !c.PermanentlyDead && (c.Level >= minimum || c.AreaId == DefaultStartingAreaId
            || c.LastTown == DefaultStartingAreaId || c.AreaId?.StartsWith("MapWorlds", StringComparison.Ordinal) == true);

    internal static void ConfirmArrival(IPlayerWorld world)
    {
        if (world.CharacterData.Get(PendingTravelKey) == DefaultStartingAreaId)
            world.CharacterData.Remove(PendingTravelKey);
    }

    static async Task<bool> TravelAsync(Player player, IPlayerWorld world, PendingTransfer transfer, bool ru)
    {
        if (player.Layout.Id == DefaultStartingAreaId)
        {
            ConfirmArrival(world);
            return true;
        }
        // ChangeArea can return before Auth answers. Only ClientReady in Karui Shores clears the durable marker.
        if (CanApply(player))
            await Game.ChangeArea(player, transfer, "skip-campaign");
        if (ReferenceEquals(player.PendingTransfer, transfer) || player.LeavingArea) return true;
        if (!player.Closed)
            await Program.PlayerOf(player).Tell(InGameText.L(ru,
                "[Skip Campaign] Переход не выполнен. Повторите /skipcampaign для перехода без повторной выдачи наград.",
                "[Skip Campaign] Travel failed. Retry /skipcampaign to travel without receiving rewards twice."));
        return false;
    }

    // Called inside the same Saves.Atomically scope that places items in inventory and stash.
    internal (uint Total, long Granted) CommitRewardState(Player player, IPlayerWorld world, string finalizeKey,
        SkipCampaignConfig cfg, SkipCampaignProgress progress, List<SkipCampaignRewardEntry> remaining)
    {
        if (!CanApply(player)) throw new InvalidOperationException("Skip Campaign interrupted before commit.");
        // AccountStash.Persist and CharacterSaves register their own cache rollback actions.
        // GameServer.Storage isn't a mod script reference. Use its public rollback API through the existing bridge.
        var db = StashAdminService.StashSource ?? throw new InvalidOperationException("Save database unavailable.");
        var rollback = db.GetType().GetMethod("OnRollback", [typeof(Action)])
            ?? throw new MissingMethodException("SaveDatabase.OnRollback");
        rollback.Invoke(db, [(Action)(() => _finalizedKeys.TryRemove(finalizeKey, out _))]);
        uint totalGold = world.Gold;
        long goldGrantedThisRun = 0;
        if (!progress.GoldGranted && cfg.StartingGold > 0)
        {
            var stash = Game.PersonalStashOf(player);
            uint before = stash.Gold;
            totalGold = stash.AddGold(cfg.StartingGold);
            goldGrantedThisRun = (long)totalGold - before;
        }
        if (remaining.Count == 0)
        {
            world.CharacterData.Change(FinalizedCharacterDataKey, _ => "1");
            world.CharacterData.Change(PendingTravelKey, _ => DefaultStartingAreaId);
            ClearProgress(world);
        }
        else
            SaveProgress(world, progress with { GoldGranted = true, PendingRewards = remaining });
        return (totalGold, goldGrantedThisRun);
    }

    public async Task HandleCommandAsync(Player player, string[] args)
    {
        if (player.Closed) return;
        var who = Program.PlayerOf(player);
        var world = Program.WorldOf(player);
        var cfg = _state.Current.SkipCampaign;
        bool ru = InGameText.IsRu;
        string sub = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "";

        if (sub is "status" or "help")
        {
            bool applied = Saves.IsOpen && IsPersistedFinalized(world);
            var choices = NormalChoicesFor(player);
            await who.Tell(FormatStatusText(cfg, applied, choices, ru));
            return;
        }

        if (!cfg.Enabled)
        {
            await who.Tell(FormatDisabledText(ru));
            return;
        }

        if (!CanApply(player) && !((sub is "ascend" or "asc" or "восхождение") && args.Length == 2 && args[1].Equals("cancel", StringComparison.OrdinalIgnoreCase)))
        {
            await who.Tell(InGameText.L(ru,
                "[Skip Campaign] Нужен живой персонаж вне перехода между зонами и доступное хранилище.",
                "[Skip Campaign] Requires a living character, no area transfer and an available save database."));
            return;
        }

        if (sub is "ascend" or "asc" or "восхождение")
        {
            if (args.Length == 2 && args[1].Equals("cancel", StringComparison.OrdinalIgnoreCase))
            {
                _selectors.Remove(player);
                if (player.Character.Id is Guid id) _pendingAscendancyUi.TryRemove(id, out _);
                await who.Tell(InGameText.L(ru,
                    "[Skip Campaign] Выбор отменён.",
                    "[Skip Campaign] Selection cancelled."));
                return;
            }
            if (!IsPersistedFinalized(world) && LoadProgress(world)?.AscendancyDone != true)
            {
                await who.Tell(InGameText.L(ru,
                    "[Skip Campaign] Выбор доступен после пропуска кампании.",
                    "[Skip Campaign] Ascendancy selection requires Skip Campaign."));
                return;
            }
            await HandleAscendSubcommandAsync(player, args);
            return;
        }

        if (sub.Length > 0 && sub != "apply")
        {
            await who.Tell(FormatUsageText(ru));
            return;
        }

        bool finalized = IsPersistedFinalized(world);
        var progress = finalized ? new SkipCampaignProgress() : LoadProgress(world);
        if (progress is null)
        {
            // Starting over with unreadable reward state could grant the same gold or items twice.
            await who.Tell(InGameText.L(ru,
                "[Skip Campaign] Не удалось прочитать сохранённый прогресс. Обратитесь к администратору.",
                "[Skip Campaign] Saved progress could not be read. Contact the administrator."));
            return;
        }
        bool pendingTravel = world.CharacterData.Get(PendingTravelKey) == DefaultStartingAreaId;
        if (!finalized && cfg.RequireLeagueCompletion && world.CharacterData.Get(ProgressCharacterDataKey) is null
            && !world.GetLeagueCharacters(includeDead: false).Any(c => Qualifies(c, cfg.CompletionMinLevel)))
        {
            await who.Tell(InGameText.L(ru,
                $"[Skip Campaign] В этой лиге нужен живой герой уровня {cfg.CompletionMinLevel} или выше либо герой, достигший Karui Shores или карт.",
                $"[Skip Campaign] This league requires a living hero at level {cfg.CompletionMinLevel} or higher, in Karui Shores or on maps."));
            return;
        }

        string finalizeKey = BuildFinalizationKey(player);
        Guid characterId = player.Character.Id ?? Guid.Empty;
        if (finalized && !pendingTravel)
        {
            var choices = NormalChoicesFor(player);
            string ascHint = player.Character.MainAscendancy.Selection is null && choices.Count > 0
                ? InGameText.L(ru,
                    $" Восхождение ещё не выбрано: {FormatChoicesList(choices, true)}. Введите /skipcampaign ascend <Класс>, чтобы выбрать восхождение сразу.",
                    $" Ascendancy not chosen yet: {FormatChoicesList(choices, false)}. Type /skipcampaign ascend <Class> to choose immediately.")
                : "";
            await who.Tell(InGameText.L(ru,
                $"[Skip Campaign] Пропуск кампании уже был применён к этому персонажу (повторное начисление золота и наград заблокировано).{ascHint}",
                $"[Skip Campaign] Skip Campaign has already been applied to this character (duplicate gold and rewards blocked).{ascHint}"));
            return;
        }

        if (AreaTransitionCatalog.HashOf(DefaultStartingAreaId) is not { } hash)
        {
            await who.Tell(InGameText.L(ru, "[Skip Campaign] Зона Karui Shores недоступна.", "[Skip Campaign] Karui Shores is unavailable."));
            return;
        }
        var transfer = new PendingTransfer(hash, 0, false, AtSpawn: true);
        if (player.Layout.Id != DefaultStartingAreaId)
            foreach (var check in GameEvents.TravelRefusal.For(player))
                if (check(player, transfer) is not null)
                {
                    await who.Tell(InGameText.L(ru, "[Skip Campaign] Переход сейчас запрещён.", "[Skip Campaign] Travel is currently blocked."));
                    return;
                }

        if (!_finalizedKeys.TryAdd(finalizeKey, 1))
        {
            await who.Tell(InGameText.L(ru,
                "[Skip Campaign] Пропуск кампании уже применяется или был применён к этому персонажу.",
                "[Skip Campaign] Skip Campaign is already being applied or has been applied to this character."));
            return;
        }

        try
        {
            if (finalized)
            {
                await TravelAsync(player, world, transfer, ru);
                return;
            }
            string charName = player.Character.Name ?? Program.CharacterName(player);
            ushort refundsBefore = world.RefundPoints;
            int targetLevel = Math.Clamp(cfg.TargetLevel, 1, 100);
            if (player.Pools.Level < targetLevel)
                await world.SetLevelAsync(targetLevel, "skip-campaign");

            int finalLevel = Math.Max(player.Pools.Level, targetLevel);

            // Build complete quest flag list: story + Kitava + 22 passive books + 4 refund books + gem vendors + side quests + trials + area AccessFlags.
            var flagsToGrant = new List<string>(ResolveBaseCampaignQuestFlags());
            flagsToGrant.AddRange(LabyrinthCompletions(cfg.AscendancyPoints));

            // Deal with the Bandits (Act 2): check actual bandit REWARD flags (not merely BanditChoices.HasCompleted,
            // which is also true for intermediate a2b-DeliveredAmulets state without any chosen reward).
            bool banditAlreadyDone = HasBanditReward(player);
            string[] banditFlags = !banditAlreadyDone ? ResolveBanditQuestFlags(cfg.DefaultBandit) : [];
            if (banditFlags.Length > 0)
            {
                // If the character delivered amulets or killed some lords without claiming a reward yet, clear conflicting bandit flags first.
                var banditSet = new HashSet<string>(banditFlags, StringComparer.Ordinal);
                string[] conflictingBandit = AllBanditChoiceFlags
                    .Where(f => !banditSet.Contains(f) && player.Character.HasQuestFlag(f))
                    .ToArray();
                if (conflictingBandit.Length > 0)
                    await world.SetQuestFlagsAsync(conflictingBandit, on: false);
                flagsToGrant.AddRange(banditFlags);
            }

            int newFlagsCount = 0;
            foreach (string flag in flagsToGrant)
            {
                if (!world.HasQuestFlag(flag, earnedOnly: true))
                    newFlagsCount++;
            }

            int questsBefore = QuestStaticRewards.Default.PassivePoints(player.Character.QuestFlagsSnapshot());
            await world.SetQuestFlagsAsync(flagsToGrant, on: true);
            await world.SetLeagueQuestFlagsAsync(EndgameLeagueQuestFlags, on: true);
            if (!progress.FlagsDone)
            {
                progress = progress with { FlagsDone = true };
                SaveProgress(world, progress);
            }

            // --- Over-points Protection (poe.ninja / BuildImport Fix) ---
            // Only trim imported build quest-compensation points; legitimate third-party ExtraPassivePoints
            // (Books of Skill, GM grants, other mods) are never subtracted.
            await _progression.SyncCharacterPassivePointsAsync(player);
            int levelPoints = GameServer.Core.World.Progression.PassivePoints(finalLevel);
            int questPoints = QuestStaticRewards.Default.PassivePoints(player.Character.QuestFlagsSnapshot());
            int nodeBonus = Game.PassivesFor(player).PointsGranted(player.Character.Passives)
                + Game.AscendancyOrdinaryPoints(player);
            int allocatedPassives = player.Character.Passives.Count + player.Character.ClusterPassives.Count;
            int legalPool = levelPoints + questPoints + nodeBonus;
            ushort extraBefore = player.Character.ExtraPassivePoints;
            ushort targetExtra = extraBefore;
            int trimmedExtraPoints = 0;

            if (!progress.PassivesTrimmed)
            {
                int studioBonus = CampaignProgressionEngine.GrantedPassiveBonus(world.CharacterData);
                bool isImportedBuild = world.CharacterData.Get("Game.ImportedPassiveExtra") is not null
                    || world.CharacterData.Get("pob.source") is not null
                    || HasBuildImportBackup(player.Character.Id);
                int importedCompensation = isImportedBuild
                    ? Math.Min(Math.Max(0, extraBefore - Math.Max(0, studioBonus)), 24)
                    : 0;
                targetExtra = RetainExtraPoints(extraBefore, allocatedPassives - legalPool,
                    questPoints - questsBefore, studioBonus, importedCompensation);
                trimmedExtraPoints = extraBefore - targetExtra;

                if (targetExtra != extraBefore)
                {
                    CharacterSaves.SetExtraPassivePoints(charName, targetExtra);
                    player.Character.ExtraPassivePoints = targetExtra;
                    await Game.SendPassives(player);
                }
                progress = progress with { PassivesTrimmed = true };
                SaveProgress(world, progress);
            }

            int totalPassivesAfter = levelPoints + questPoints + targetExtra + nodeBonus;
            int unallocatedAfter = Math.Max(0, totalPassivesAfter - allocatedPassives);

            // --- All Campaign Waypoints + All Side-Area Map Pins ---
            var allWaypoints = ResolveAllCampaignWaypoints();
            int waypointsGranted = await world.GrantWaypointsAsync(allWaypoints, "skip-campaign");

            var allPinned = ResolveAllCampaignPinnedAreas();
            var newlyVisited = new List<string>();
            lock (player.Character.Waypoints)
            {
                foreach (string areaId in allPinned)
                {
                    if (player.Character.Visited.Add(areaId))
                        newlyVisited.Add(areaId);
                }
            }
            if (newlyVisited.Count > 0)
            {
                CharacterSaves.AddVisited(charName, newlyVisited);
                await Game.SendPlayerQuestFlags(player, "0x02bc skip-campaign side area pins");
            }

            // --- Refund Points (respect admin config, never subtract player's existing refunds) ---
            ushort targetRefunds = Math.Max(world.RefundPoints, Math.Max(refundsBefore, cfg.RefundPoints));
            ushort refundPoints = targetRefunds != world.RefundPoints
                ? await world.SetRefundPointsAsync(targetRefunds)
                : world.RefundPoints;

            // --- Ascendancy Points ---
            var ascAwardKeys = ResolveAscendancyAwardKeys(cfg.AscendancyPoints);
            int ascendancyPoints = ascAwardKeys.Length > 0
                ? await world.AwardAscendancyAsync(ascAwardKeys)
                : 0;
            if (!progress.AscendancyDone)
            {
                progress = progress with { AscendancyDone = true };
                SaveProgress(world, progress);
            }

            if (!CanApply(player)) return;
            uint totalGold = world.Gold;
            long goldGrantedThisRun = 0;
            var (grantedInv, grantedStash, overflowCount, rewardSummary, remainingPending) =
                await GrantExtraRewardsAsync(player, progress.PendingRewards ?? cfg.ExtraRewards, remaining =>
                {
                    (totalGold, goldGrantedThisRun) = CommitRewardState(player, world, finalizeKey, cfg, progress, remaining);
                });
            if (goldGrantedThisRun > 0 && !player.Closed && player.Connection.PlayerSent)
                await Program.Send(player, InstanceEntities.Gold(totalGold), "0x02aa skip-campaign gold");

            string banditLog = banditAlreadyDone
                ? "bandits: preserved"
                : $"bandits: {FormatBanditLabel(cfg.DefaultBandit, false)}";
            string banditNote = banditAlreadyDone
                ? InGameText.L(ru, "бандиты: сохранены", "bandits: preserved")
                : InGameText.L(ru, $"бандиты: {FormatBanditLabel(cfg.DefaultBandit, true)}", $"bandits: {FormatBanditLabel(cfg.DefaultBandit, false)}");
            string trimNote = trimmedExtraPoints > 0
                ? InGameText.L(ru,
                    $" (скорректировано -{trimmedExtraPoints} дубл. очков пассивок после импорта; всего {totalPassivesAfter}, свободно {unallocatedAfter})",
                    $" (trimmed -{trimmedExtraPoints} duplicate imported passive pts; total {totalPassivesAfter}, unallocated {unallocatedAfter})")
                : InGameText.L(ru,
                    $" (очков пассивок: {totalPassivesAfter}, свободно {unallocatedAfter})",
                    $" (passive pts: {totalPassivesAfter}, unallocated {unallocatedAfter})");

            string rewardsNote = "";
            if (rewardSummary.Count > 0)
            {
                string where = grantedStash > 0
                    ? InGameText.L(ru, "инвентарь/стеш", "inventory/stash")
                    : InGameText.L(ru, "инвентарь", "inventory");
                rewardsNote = InGameText.L(ru,
                    $" Доп. награды ({where}): {string.Join(", ", rewardSummary)}.",
                    $" Extra rewards ({where}): {string.Join(", ", rewardSummary)}.");
            }
            if (overflowCount > 0)
            {
                rewardsNote += InGameText.L(ru,
                    $" Внимание: {overflowCount} предм. не поместились в инвентарь и стеш — сохранены в очереди; освободите место и введите /skipcampaign снова.",
                    $" Warning: {overflowCount} item(s) could not fit in inventory or stash — saved as pending; free up space and run /skipcampaign again.");
            }

            _log($"[skip-campaign] Applied for '{charName}': Lv.{finalLevel}, {flagsToGrant.Count} flags ({newFlagsCount} new), {banditLog}, {waypointsGranted}/{allWaypoints.Count} waypoints (+{newlyVisited.Count} pins), passives={totalPassivesAfter} (trimmedExtra={trimmedExtraPoints}), {refundPoints} refund pts, {ascendancyPoints} ascendancy pts, +{goldGrantedThisRun:N0} gold (total {totalGold:N0}), extraRewards={rewardSummary.Count} (inv={grantedInv}, stash={grantedStash}, overflow={overflowCount}).");

            var existingAsc = player.Character.MainAscendancy.Selection;
            var choices = NormalChoicesFor(player);
            string ascText = existingAsc is not null
                ? InGameText.L(ru,
                    $" Восхождение уже выбрано: {FormatAscendancySelection(existingAsc, true)}.",
                    $" Ascendancy already chosen: {FormatAscendancySelection(existingAsc, false)}.")
                : choices.Count > 0
                    ? InGameText.L(ru,
                        $" Доступные Восхождения: {FormatChoicesList(choices, true)}. Введите /skipcampaign ascend <Класс>, чтобы выбрать восхождение сразу.",
                        $" Available Ascendancies: {FormatChoicesList(choices, false)}. Type /skipcampaign ascend <Class> to choose immediately.")
                    : "";

            string travelNote = remainingPending.Count > 0 ? "" : InGameText.L(ru,
                " Телепортация в Karui Shores...", " Traveling to Karui Shores...");
            await who.Tell(InGameText.L(ru,
                $"[Skip Campaign] Кампания пропущена! Уровень: {finalLevel}{trimNote}, квесты и вендоры камней (Сиоса/Лилли Рот): {flagsToGrant.Count} флагов, {banditNote}, вейпоинты: +{waypointsGranted} (всего {allWaypoints.Count}), очки сброса: {refundPoints}, очки Восхождения: {ascendancyPoints}, золото: +{goldGrantedThisRun:N0} (всего {totalGold:N0}).{rewardsNote}{travelNote}{ascText}",
                $"[Skip Campaign] Campaign skipped! Level: {finalLevel}{trimNote}, quests & gem vendors (Siosa/Lilly Roth): {flagsToGrant.Count} flags, {banditNote}, waypoints: +{waypointsGranted} (total {allWaypoints.Count}), refund pts: {refundPoints}, Ascendancy pts: {ascendancyPoints}, gold: +{goldGrantedThisRun:N0} (total {totalGold:N0}).{rewardsNote}{travelNote}{ascText}"));

            if (remainingPending.Count > 0) return;
            if (existingAsc is null && choices.Count > 0 && characterId != Guid.Empty)
            {
                var now = DateTimeOffset.UtcNow;
                foreach (var entry in _pendingAscendancyUi)
                    if (entry.Value <= now) _pendingAscendancyUi.TryRemove(entry);
                _pendingAscendancyUi[characterId] = now + PendingAscendancyUiTtl;
            }

            if ((!await TravelAsync(player, world, transfer, ru) || player.Layout.Id == DefaultStartingAreaId)
                && _pendingAscendancyUi.TryRemove(characterId, out var expires) && CanApply(player))
                await OpenSelectorAsync(player, characterId, expires);
        }
        catch (Exception ex)
        {
            _pendingAscendancyUi.TryRemove(characterId, out _);
            _selectors.Remove(player);
            _log($"[skip-campaign] Failed for '{Program.CharacterName(player)}': {ex.Message}");
            throw;
        }
        finally
        {
            _finalizedKeys.TryRemove(finalizeKey, out _);
        }
    }
}
