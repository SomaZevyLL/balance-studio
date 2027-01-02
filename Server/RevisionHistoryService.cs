using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record RevisionSummary(
    string Id,
    string CreatedUtc,
    string Section,
    string Reason,
    int ActiveEditsCount,
    bool IsSafety);

public sealed record ConfigRevisionRecord
{
    public int SchemaVersion { get; init; }
    public string Id { get; init; } = "";
    public string CreatedUtc { get; init; } = "";
    public long Sequence { get; init; }
    public string Section { get; init; } = "system";
    public string Reason { get; init; } = "save";
    public int ActiveEditsCount { get; init; }
    public bool IsSafety { get; init; }
    public Dictionary<string, string?> Files { get; init; } = new(StringComparer.Ordinal);
}

/// <summary>
/// Manages rolling JSON configuration revision snapshots in data/mods/balance-studio-history/.
/// Strictly stores only balance-studio*.json configuration files (never saves, telemetry, or passwords).
/// </summary>
public sealed class RevisionHistoryService
{
    internal const int CurrentSchema = 11;
    public const int MaxRevisions = 20;
    public static readonly string DefaultHistoryDir = Path.Combine("data", "mods", "balance-studio-history");

    static readonly (string Key, string FilePath)[] ManagedFiles =
    [
        ("gems", BalanceStudioState.GemsFilePath),
        ("awakened", BalanceStudioState.AwakenedFilePath),
        ("uniques", BalanceStudioState.UniquesFilePath),
        ("idols", BalanceStudioState.IdolsFilePath),
        ("loot", BalanceStudioState.LootFilePath),
        ("exciting", BalanceStudioState.ExcitingFilePath),
        ("gamba", BalanceStudioState.GambaFilePath),
        ("cosmetics", BalanceStudioState.CosmeticsFilePath),
        ("crafting", BalanceStudioState.CraftingFilePath),
        ("leagues", BalanceStudioState.LeaguesFilePath),
        ("difficulty", BalanceStudioState.DifficultyFilePath),
        ("challenges", BalanceStudioState.ChallengesFilePath),
        ("ladder", BalanceStudioState.LadderFilePath),
        ("affliction", BalanceStudioState.AfflictionFilePath),
        ("fastcampaign", BalanceStudioState.FastCampaignFilePath),
        ("skipcampaign", BalanceStudioState.SkipCampaignFilePath),
        ("qol", BalanceStudioState.ConvenienceFilePath),
        ("trees", BalanceStudioState.TreesFilePath),
        ("chathub", BalanceStudioState.ChatHubFilePath),
        ("dropfeed", BalanceStudioState.DropFeedConfigFilePath),
        ("deathrecap", BalanceStudioState.DeathRecapConfigFilePath),
        ("automation", BalanceStudioState.AutomationFilePath),
        ("itemRules", BalanceStudioState.ItemRulesFilePath),
        ("sentinel", BalanceStudioState.SentinelFilePath),
        ("outfits", BalanceStudioState.OutfitsFilePath),
        ("treeMultipliers", BalanceStudioState.TreeMultipliersFilePath),
        ("saveStates", BalanceStudioState.SaveStatesFilePath),
        ("sandbox", BalanceStudioState.SandboxFilePath),
        ("polish", BalanceStudioState.PolishFilePath),
        ("spectres", BalanceStudioState.SpectresFilePath),
        ("namesmith", BalanceStudioState.NamesmithFilePath),
        ("stashCommands", BalanceStudioState.StashCommandsFilePath),
        ("targetedDrops", BalanceStudioState.TargetedFilePath),
        ("faustus", BalanceStudioState.CurrencyExchangeFilePath),
        ("laborb", BalanceStudioState.LabEnchantOrbFilePath),
        ("cadiro", BalanceStudioState.CadiroFatedFilePath),
        ("mirage", BalanceStudioState.MirageRestoredFilePath),
        ("v14", BalanceStudioState.V14FilePath),
        ("access", AccessControl.AccessFilePath),
    ];

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    readonly BalanceStudioState _state;
    readonly AccessControl _access;
    readonly Action<string> _log;
    readonly string _historyDir;
    readonly object _gate = new();
    long _sequence;

    public RevisionHistoryService(BalanceStudioState state, AccessControl access, Action<string> log, string? historyDir = null)
    {
        _state = state;
        _access = access;
        _log = log;
        _historyDir = string.IsNullOrWhiteSpace(historyDir) ? DefaultHistoryDir : historyDir;
    }

    public string HistoryDirectory => _historyDir;

    public bool IsEmpty
    {
        get
        {
            lock (_gate)
            {
                return ListRecordsLocked().Count == 0;
            }
        }
    }

    public static bool IsValidRevisionId(string? id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > 80)
            return false;
        foreach (char ch in id)
        {
            if (!(char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_'))
                return false;
        }
        return true;
    }

    string? ResolveRevisionPath(string? id)
    {
        if (!IsValidRevisionId(id))
            return null;
        string baseDir = Path.GetFullPath(_historyDir);
        string baseWithSep = baseDir.EndsWith(Path.DirectorySeparatorChar)
            ? baseDir
            : baseDir + Path.DirectorySeparatorChar;
        string candidate = Path.GetFullPath(Path.Combine(baseDir, id + ".json"));
        if (!candidate.StartsWith(baseWithSep, StringComparison.OrdinalIgnoreCase))
            return null;
        return candidate;
    }

    public Dictionary<string, string?> CaptureFilesInMemory(bool strict = false)
    {
        lock (_state.SaveLock)
        lock (_access.SaveLock)
        {
            var files = new Dictionary<string, string?>(ManagedFiles.Length, StringComparer.Ordinal);
            foreach (var (key, path) in ManagedFiles)
            {
                string? raw = ReadOptional(path);
                files[key] = key == "access" && raw != null ? StripAccessSecrets(raw) : raw;
            }
            return files;
        }
    }

    static string? ReadOptional(string path)
    {
        try { return File.ReadAllText(path, new UTF8Encoding(false, true)); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    static string StripAccessSecrets(string raw)
    {
        var cfg = JsonSerializer.Deserialize<AccessConfig>(raw, JsonOptions) ?? throw new JsonException();
        return JsonSerializer.Serialize(new
        {
            cfg.CommandFirewallEnabled, cfg.AllowLockoutWithEmptyAdmins, cfg.FirewallMode,
            cfg.AdminAccounts, cfg.WhitelistCommands, cfg.BlacklistCommands,
            cfg.BypassPasswordOnLocalhost, cfg.ListenExternal, cfg.PortalPortEnabled, cfg.PortalPort,
            cfg.PortalTitle, cfg.PortalWelcome, cfg.PublicHostHint, cfg.BugCommandAccess, cfg.RespecCommandAccess, cfg.InGameLanguage,
        }, JsonOptions);
    }

    public int CaptureCurrentActiveEditsCount() =>
        CountActiveEdits(_state.Current, _access.Current);

    public static int CountActiveEdits(BalanceSnapshot snap, AccessConfig? access = null)
    {
        int total = 0;
        total += snap.Trees?.Count ?? 0;
        total += snap.GemsByEffectId.Count;
        if (snap.AwakenedDropsEnabled) total++;
        total += snap.UniquesByKey.Count;

        if (snap.Idols.Enabled)
            total += snap.Idols.ModsById.Count > 0 ? snap.Idols.ModsById.Count : 1;

        if (!snap.Loot.IsEmpty)
        {
            int lootItems = snap.Loot.ItemWeights.Count + snap.Loot.UniqueWeights.Count;
            int fullStackEdits = snap.Loot.FullStackDrops?.ActiveRuleCount ?? 0;
            int antiClutterEdits = snap.Loot.AntiClutter?.ActiveCount ?? 0;
            // Smart ID counts the base policy and the unique / cursor options only while enabled.
            int smartIdEdits = snap.Loot.SmartIdentify?.ActiveCount ?? 0;
            var global = snap.Loot.Global;
            int limitEdits = (global.GoldUsesGlobalQuantity ? 1 : 0)
                + (global.MaxGoldPerKill != GlobalLootMultipliers.DefaultGoldBudget ? 1 : 0)
                + (global.MaxRandomDropsPerKill != GlobalLootMultipliers.DefaultRandomBudget ? 1 : 0);
            int lootSpecific = limitEdits + snap.Loot.BossTables.Count + lootItems + fullStackEdits + antiClutterEdits + smartIdEdits;
            total += lootSpecific > 0 ? lootSpecific : 1;
        }

        if (snap.HasAnyExcitingOverrides)
        {
            int excEdits = (snap.Exciting.WellRolled.IsActive ? 1 : 0)
                + (snap.Exciting.AffixTierWindow.IsActive ? 1 : 0)
                + (snap.Exciting.PerfectRolls.IsActive ? 1 : 0)
                + (snap.Exciting.SpecialMods.Fractured.Enabled ? 1 : 0)
                + (snap.Exciting.SpecialMods.Alva.Enabled ? 1 : 0)
                + (snap.Exciting.SpecialMods.Veiled.Enabled ? 1 : 0)
                + (snap.Exciting.SpecialMods.Delve.Enabled ? 1 : 0)
                + (snap.Exciting.Implicits.Enabled ? 1 : 0)
                + (snap.Exciting.Empowered.Enabled ? 1 : 0)
                + (snap.Exciting.ExtraFractured.Enabled ? 1 : 0)
                + snap.Exciting.ExtraEdits;
            total += excEdits > 0 ? excEdits : 1;
        }

        if (snap.HasAnyGambaOverrides)
        {
            int gambaItems = snap.Gamba.Chance.UniqueWeights.Count
                + snap.Gamba.Ancient.UniqueWeights.Count
                + snap.Gamba.Voidborn.UniqueWeights.Count
                + snap.Gamba.StackedDeck.CardWeights.Count
                + (snap.Gamba.Valdo.IsActive
                    ? snap.Gamba.Valdo.RewardWeights.Count + snap.Gamba.Valdo.MapModWeights.Count
                        + (snap.Gamba.Valdo.HasMapSettingOverrides || snap.Gamba.Valdo.UseLootWeights || snap.Gamba.Valdo.RareRewards.IsActive ? 1 : 0)
                    : 0);
            int gambaExtra = snap.Gamba.PriceByCharacterLevel ? 1 : 0;
            total += gambaItems > 0 ? gambaItems + gambaExtra : 1;
        }

        if (snap.Cosmetics.Drops.Enabled || snap.Cosmetics.Pets.Enabled) total++;
        if (snap.Cosmetics.CharacterModel.Enabled) total++;
        if (snap.Cosmetics.Pets is { Enabled: true } pets)
        {
            if (pets.PickupDelaySeconds > 0) total++;
            if (pets.NoPetAura == true) total++;
            total += pets.ItemRules.Count;
            if (pets.MapFilter.Enabled) total++;
            // Count customized active profiles once each, even if several pickup rules changed.
            if (pets.NoPet != PetAutoLootConfig.DefaultNoPet()) total++;
            if (pets.ProgressionMode == "free")
            {
                if (pets.FreeMode != PetAutoLootConfig.DefaultFreeMode()) total++;
            }
            else
            {
                var defaults = PetAutoLootConfig.DefaultProfiles();
                for (int i = 0; i < Math.Min(pets.Profiles.Count, defaults.Count); ++i)
                    if (pets.Profiles[i] != defaults[i]) total++;
            }
        }
        if (snap.HasAnyCraftingOverrides)
        {
            int craftEdits = (snap.Crafting.Vaal.Enabled ? 1 : 0)
                + (snap.Crafting.Synthesis.Enabled ? 1 : 0)
                + (snap.Crafting.Pools.Enabled ? 1 : 0)
                + (snap.Crafting.Bench.Enabled ? 1 : 0)
                + (snap.Crafting.ClassicHarvest.Enabled ? 1 : 0)
                + (snap.Crafting.ClassicHarvest is { Enabled: true } harvest ? harvest.ExtraFamilyCount : 0);
            total += craftEdits > 0 ? craftEdits : 1;
        }
        if (snap.HasAnyLeaguesOverrides)
        {
            int leagueItems = snap.Leagues.Values.Count
                + snap.Leagues.CustomMapStats.Count
                + (snap.Leagues.Wombgifts?.ActiveChangeCount ?? 0);
            total += leagueItems > 0 ? leagueItems : 1;
        }
        if (snap.HasAnyDifficultyOverrides)
        {
            var campaign = snap.Difficulty.Campaign;
            if (snap.Difficulty.Monsters is { Enabled: true } monsters)
            {
                if (monsters.LimitHp) total++;
                if (monsters.MaxDpsMultiplier > 0) total++;
            }
            if (campaign.Enabled && campaign.QuestGemsAllClasses) total++;
            if (snap.Difficulty.Monsters.AnyActive || snap.Difficulty.Paragon.AnyActive
                || (campaign with { QuestGemsAllClasses = false }).AnyActive) total++;
        }
        if (snap.HasAnyChallengesOverrides) total++;
        if (snap.HasAnyLadderOverrides) total++;
        if (snap.HasAnySkipCampaignOverrides) total++;
        if (snap.FastCampaign.Enabled) total++;
        total += snap.EffectiveConvenience.ActiveCount;
        if (snap.Affliction.Enabled) total += Math.Max(1, snap.Affliction.EnabledClassCount);
        if (snap.EffectiveChatHub.Enabled) total++;
        if (snap.EffectiveDropFeed.Enabled) total++;
        // Pro details and /recap share the recorder switch. Simulations, trade reads
        // and the transient opcode observer never modify a saved revision.
        if (snap.EffectiveDeathRecap.Enabled) total++;
        total += snap.EffectiveAutomation.ActiveCount;
        total += snap.EffectiveItemRules.ActiveCount;
        total += snap.EffectiveTargeted.ActiveCount;
        if (snap.EffectiveSentinel.Enabled) total++;
        if (snap.EffectiveOutfits.Enabled) total++;
        if (snap.EffectiveTreeMultipliers.Active) total++;
        if (snap.EffectiveSaveStates.Enabled) total++;
        if (snap.EffectiveSandbox.Enabled) total++;
        if (snap.EffectiveSandbox.ToolsEnabled) total++;
        total += snap.EffectivePolish.ActiveCount;
        if (snap.EffectiveSpectres.Enabled) total++;
        if (snap.EffectiveNamesmith.Enabled) total++;
        if (snap.EffectiveStashCommands.Requested != StashAction.None) total++;
        // Count the feature, never snapshot account/league books into global revisions.
        if (snap.StashAffinitiesActive) total++;
        // Mercenary exile belongs to the existing v14 section, counted once by CountActiveSections.
        if (snap.EffectiveCurrencyExchange.Enabled) total++;
        if (snap.EffectiveLabEnchantOrb.Enabled) total++;
        if (snap.EffectiveCadiroFated.CadiroEnabled)
        {
            total++;
            if (snap.EffectiveCadiroFated.FatedUniquesEnabled) total++;
            if (snap.EffectiveCadiroFated.PerandusGoldChestsEnabled) total++;
            if (snap.EffectiveCadiroFated.AllowSecondCadiroInMirage) total++;
        }
        if (snap.EffectiveMirageRestored.Enabled)
        {
            var mr = snap.EffectiveMirageRestored;
            total++;
            if (mr.GuaranteeOnMaps) total++;
            if (mr.EnableWishCoins) total++;
            if (mr.ZarokhAnomaliesCount != MirageRestoredConfig.DefaultZarokhAnomaliesCount) total++;
            if (Math.Abs(mr.ZarokhCacheChancePct - MirageRestoredConfig.DefaultZarokhCacheChancePct) > 1e-6) total++;
            if (Math.Abs(mr.AfarudUniqueDropMultiplier - MirageRestoredConfig.DefaultAfarudUniqueDropMultiplier) > 1e-6) total++;
            if (mr.EnableExtendedWishes != MirageRestoredConfig.DefaultEnableExtendedWishes) total++;
            if (Math.Abs(mr.SigilWeightBonusPct - MirageRestoredConfig.DefaultSigilWeightBonusPct) > 1e-6) total++;
            if (mr.EnableSpecialEncounters != MirageRestoredConfig.DefaultEnableSpecialEncounters) total++;
            if (mr.AllowEncounterOnlyJewels) total++;
            if (Math.Abs(mr.RidanBossChancePct - MirageRestoredConfig.DefaultRidanBossChancePct) > 1e-6) total++;
        }

        total += V14Registry.Shared.CountActiveSections(snap.EffectiveV14);

        if (access is not null)
        {
            if (access.CommandFirewallEnabled
                || AccessControl.NormalizeBugCommandAccess(access.BugCommandAccess) != "firewall"
                || AccessControl.NormalizeRespecCommandAccess(access.RespecCommandAccess) != "off"
                || InGameText.Normalize(access.InGameLanguage) != InGameText.DefaultLanguage
                || access.AdminAccounts.Count > 0)
                total++;
        }

        return total;
    }

    public RevisionSummary RecordBaselineIfEmpty(Dictionary<string, string?> baselineFiles, int activeEditsBefore)
    {
        lock (_gate)
        {
            var existing = ListRecordsLocked();
            if (existing.Count > 0)
                return ToSummary(existing[0]);
            return WriteRecordLocked(baselineFiles, "system", "initial", activeEditsBefore, isSafety: false);
        }
    }

    public RevisionSummary RecordSnapshot(string section, string reason, bool isSafety = false)
    {
        lock (_state.SaveLock)
        lock (_access.SaveLock)
        lock (_gate)
        {
            var files = CaptureFilesInMemory();
            int edits = CountActiveEdits(_state.Current, _access.Current);
            return WriteRecordLocked(files, section, reason, edits, isSafety);
        }
    }

    RevisionSummary WriteRecordLocked(Dictionary<string, string?> files, string section, string reason, int activeEditsCount, bool isSafety)
    {
        Directory.CreateDirectory(_historyDir);
        var now = DateTimeOffset.UtcNow;
        long seq = ++_sequence;
        string rand = Convert.ToHexString(RandomNumberGenerator.GetBytes(2)).ToLowerInvariant();
        string safeReason = SanitizeToken(reason, "save");
        string safeSection = SanitizeToken(section, "system");
        string id = $"rev_{now:yyyyMMddTHHmmssfff}Z_{seq:D6}_{safeReason}_{rand}";
        if (id.Length > 76)
            id = id[..76];

        files = new(files, StringComparer.Ordinal);
        if (files.GetValueOrDefault("access") is string access) files["access"] = StripAccessSecrets(access);
        var rec = new ConfigRevisionRecord
        {
            SchemaVersion = CurrentSchema,
            Id = id,
            CreatedUtc = now.ToString("O"),
            Sequence = seq,
            Section = safeSection,
            Reason = safeReason,
            ActiveEditsCount = activeEditsCount,
            IsSafety = isSafety,
            Files = files,
        };

        string path = ResolveRevisionPath(id)
            ?? throw new InvalidOperationException($"Generated invalid revision id '{id}'.");
        BalanceJsonFile.Write(path, rec, JsonOptions, _log);
        PruneExcessLocked();
        return ToSummary(rec);
    }

    static string SanitizeToken(string? input, string fallback)
    {
        if (string.IsNullOrWhiteSpace(input)) return fallback;
        var sb = new StringBuilder(input.Length);
        foreach (char ch in input.Trim())
        {
            if (char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_')
                sb.Append(char.ToLowerInvariant(ch));
        }
        return sb.Length > 0 ? sb.ToString() : fallback;
    }

    public IReadOnlyList<RevisionSummary> ListSummaries()
    {
        lock (_gate)
        {
            return ListRecordsLocked().Select(ToSummary).ToList();
        }
    }

    public bool TryLoadRevision(string? id, out ConfigRevisionRecord? record, out bool invalidId)
    {
        record = null;
        invalidId = false;
        string? path = ResolveRevisionPath(id);
        if (path is null)
        {
            invalidId = true;
            return false;
        }

        lock (_gate)
        {
            if (!File.Exists(path))
                return false;
            try
            {
                record = JsonSerializer.Deserialize<ConfigRevisionRecord>(File.ReadAllText(path, Encoding.UTF8), JsonOptions);
                return record is not null;
            }
            catch (Exception ex)
            {
                _log($"[revisions] failed to read revision '{id}': {ex.Message}");
                return false;
            }
        }
    }

    internal bool ChangesTreeMultipliers(ConfigRevisionRecord target) =>
        target.Files.TryGetValue("treeMultipliers", out var raw) && ReadTreeMultipliers(raw) != _state.Current.EffectiveTreeMultipliers;

    internal bool ChangesSandbox(ConfigRevisionRecord target) =>
        target.Files.TryGetValue("sandbox", out var raw) && !ReadSandbox(raw).Matches(_state.Current.EffectiveSandbox);

    static SandboxConfig ReadSandbox(string? raw) => SandboxConfig.Normalize(
        string.IsNullOrWhiteSpace(raw) ? null : JsonSerializer.Deserialize<SandboxConfig>(raw, JsonOptions));

    internal bool ChangesSaveStates(ConfigRevisionRecord target) =>
        target.Files.TryGetValue("saveStates", out var raw) && ReadSaveStates(raw) != _state.Current.EffectiveSaveStates;

    static SaveStatesConfig ReadSaveStates(string? value) => SaveStatesConfig.Normalize(
        string.IsNullOrWhiteSpace(value) ? null : JsonSerializer.Deserialize<SaveStatesConfig>(value, JsonOptions));

    static TreeMultipliersConfig ReadTreeMultipliers(string? value) => TreeMultipliersConfig.Normalize(
        value == null ? null : JsonSerializer.Deserialize<TreeMultipliersConfig>(value, JsonOptions));

    void ValidateTreeBudget(ConfigRevisionRecord record)
    {
        var current = _state.Current;
        var next = record.Files.TryGetValue("treeMultipliers", out var raw)
            ? ReadTreeMultipliers(raw) : current.EffectiveTreeMultipliers;
        var difficulty = record.Files.TryGetValue("difficulty", out var json)
            ? BalanceStudioState.NormalizeDifficulty(json == null ? null :
                JsonSerializer.Deserialize<DifficultyCampaignConfig>(json, JsonOptions)) : current.Difficulty;
        _state.RequireTreeBudget(next, difficulty);
    }

    internal bool ChangesSpectres(ConfigRevisionRecord target) =>
        target.Files.TryGetValue("spectres", out var raw) && SpectreLibraryConfig.Normalize(
            raw == null ? null : JsonSerializer.Deserialize<SpectreLibraryConfig>(raw, JsonOptions)) != _state.Current.EffectiveSpectres;

    internal bool ChangesStashCommands(ConfigRevisionRecord target)
    {
        if (!target.Files.TryGetValue("stashCommands", out string? raw)) return false;
        var commands = raw == null ? null : JsonSerializer.Deserialize<StashCommandsConfig>(raw, JsonOptions);
        return (commands ?? StashCommandsConfig.Default) != _state.Current.EffectiveStashCommands;
    }

    public RevisionSummary RestoreWithSafety(ConfigRevisionRecord target)
    {
        RevisionSummary safety;
        bool shouldNotify = false;
        try
        {
            lock (_state.SaveLock)
            lock (_access.SaveLock)
            lock (_gate)
            {
                Validate(target);
                ValidateTreeBudget(target);
                safety = RecordSnapshot("system", "safety_before_restore", isSafety: true);
                shouldNotify = true;
                RestoreFilesToDiskLocked(target, balanceOnly: false);
            }
        }
        finally
        {
            if (shouldNotify)
                _state.NotifyAllChanged();
        }
        return safety;
    }

    static void Validate(ConfigRevisionRecord record)
    {
        if (record.SchemaVersion is < 0 or > CurrentSchema || record.Files is not { Count: > 0 }
            || !ManagedFiles.Any(f => record.Files.ContainsKey(f.Key))
            || (record.SchemaVersion >= 2 && ManagedFiles.Any(f =>
                (f.Key != "automation" || record.SchemaVersion >= 3) && (f.Key != "itemRules" || record.SchemaVersion >= 4)
                && (f.Key != "targetedDrops" || record.SchemaVersion >= 5)
                && (f.Key != "polish" || record.SchemaVersion >= 11)
                && (f.Key != "sandbox" || record.SchemaVersion >= 10)
                && (f.Key != "saveStates" || record.SchemaVersion >= 9)
                && (f.Key != "treeMultipliers" || record.SchemaVersion >= 8)
                && (f.Key != "spectres" || record.SchemaVersion >= 7)
                && (f.Key != "stashCommands" || record.SchemaVersion >= 6)
                && !record.Files.ContainsKey(f.Key))))
            throw new InvalidDataException("Invalid or incomplete revision.");
    }

    public void RestoreFilesToDisk(ConfigRevisionRecord record, bool balanceOnly = false)
    {
        bool shouldNotify = false;
        try
        {
            lock (_state.SaveLock)
            lock (_access.SaveLock)
            lock (_gate)
            {
                Validate(record);
                ValidateTreeBudget(record);
                shouldNotify = true;
                RestoreFilesToDiskLocked(record, balanceOnly);
            }
        }
        finally
        {
            if (shouldNotify)
                _state.NotifyAllChanged();
        }
    }

    void RestoreFilesToDiskLocked(ConfigRevisionRecord record, bool balanceOnly)
    {
        var changes = new Dictionary<string, string?>();
        foreach (var (key, path) in ManagedFiles)
        {
            // Schema 0 predates some sections. Only an explicit null requests removal.
            if (!record.Files.TryGetValue(key, out var value) || (balanceOnly && key == "access")) continue;
            // Revisions only manage the switch. Save documents never enter configuration history.
            if (key == "sandbox" && value != null)
                value = JsonSerializer.Serialize(ReadSandbox(value), JsonOptions);
            if (key == "saveStates" && value != null)
                value = JsonSerializer.Serialize(ReadSaveStates(value), JsonOptions);
            if (value != null)
            {
                if (key == "access") value = StripAccessSecrets(value);
                else
                {
                    using var doc = JsonDocument.Parse(value, new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                    if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException();
                    if (key == "polish")
                        value = JsonSerializer.Serialize(PolishConfig.Normalize(
                            JsonSerializer.Deserialize<PolishConfig>(value, JsonOptions)), JsonOptions);
                    if (key == "treeMultipliers")
                        value = JsonSerializer.Serialize(ReadTreeMultipliers(value), JsonOptions);
                    if (key == "spectres")
                        value = JsonSerializer.Serialize(SpectreLibraryConfig.Normalize(
                            JsonSerializer.Deserialize<SpectreLibraryConfig>(value, JsonOptions)), JsonOptions);
                    if (key == "automation")
                        value = JsonSerializer.Serialize(AutomationConfig.Normalize(
                            JsonSerializer.Deserialize<AutomationConfig>(value, JsonOptions)), JsonOptions);
                    if (key == "cosmetics")
                    {
                        var parsed = JsonSerializer.Deserialize<CosmeticsPetsConfig>(value, JsonOptions);
                        value = JsonSerializer.Serialize(BalanceStudioState.NormalizeCosmetics(parsed), JsonOptions);
                    }
                }
            }
            changes[path] = value;
        }
        void Commit()
        {
            bool complete = false;
            try
            {
                CommitFiles(changes, _log, _access);
                complete = changes.ContainsKey(BalanceStudioState.TreeMultipliersFilePath)
                    && changes.ContainsKey(BalanceStudioState.DifficultyFilePath);
            }
            finally { _state.ReloadAllFromDiskLocked(validatedTrees: complete); }
        }
        if (changes.TryGetValue(BalanceStudioState.OutfitsFilePath, out var outfits) && outfits != null)
            changes[BalanceStudioState.OutfitsFilePath] = JsonSerializer.Serialize(
                CosmeticOutfitsConfig.Normalize(JsonSerializer.Deserialize<CosmeticOutfitsConfig>(outfits, JsonOptions)), JsonOptions);
        if (changes.TryGetValue(BalanceStudioState.NamesmithFilePath, out var namesmith) && namesmith != null)
            changes[BalanceStudioState.NamesmithFilePath] = JsonSerializer.Serialize(
                NamesmithConfig.Normalize(JsonSerializer.Deserialize<NamesmithConfig>(namesmith, JsonOptions)), JsonOptions);
        if (changes.TryGetValue(BalanceStudioState.StashCommandsFilePath, out var commands) && commands != null)
            changes[BalanceStudioState.StashCommandsFilePath] = JsonSerializer.Serialize(
                JsonSerializer.Deserialize<StashCommandsConfig>(commands, JsonOptions) ?? StashCommandsConfig.Default, JsonOptions);
        if (changes.TryGetValue(BalanceStudioState.SentinelFilePath, out var sentinel) && sentinel != null)
            changes[BalanceStudioState.SentinelFilePath] = JsonSerializer.Serialize(
                SentinelConfig.Normalize(JsonSerializer.Deserialize<SentinelConfig>(sentinel, JsonOptions)), JsonOptions);
        if (changes.TryGetValue(BalanceStudioState.TargetedFilePath, out var drops) && drops != null)
            changes[BalanceStudioState.TargetedFilePath] = JsonSerializer.Serialize(
                TargetedDropsConfig.Normalize(JsonSerializer.Deserialize<TargetedDropsConfig>(drops, JsonOptions)), JsonOptions);
        if (changes.TryGetValue(BalanceStudioState.ItemRulesFilePath, out var rules))
        {
            var next = ItemRulesConfig.Normalize(rules == null ? null : JsonSerializer.Deserialize<ItemRulesConfig>(rules, JsonOptions));
            if (rules != null) changes[BalanceStudioState.ItemRulesFilePath] = JsonSerializer.Serialize(next, JsonOptions);
            _state.WithItemRules(next, Commit);
        }
        else Commit();
    }

    static readonly string Journal = Path.Combine("data", "mods", "balance-studio.pending");
    static readonly object DiskGate = new();

    internal static void Recover(Action<string> log)
    {
        lock (DiskGate)
        {
            if (ReadOptional(Journal) is not string pending) return;
            var original = JsonSerializer.Deserialize<Dictionary<string, string?>>(pending, JsonOptions)
                ?? throw new InvalidDataException("Invalid pending configuration.");
            Rollback(original, log, null);
            File.Delete(Journal);
        }
    }

    static void Rollback(Dictionary<string, string?> original, Action<string> log, AccessControl? access)
    {
        var errors = new List<Exception>();
        foreach (var (key, path) in ManagedFiles)
        {
            if (!original.TryGetValue(key, out var value)) continue;
            try
            {
                var current = ReadOptional(path);
                if (key == "access" && current != null) current = StripAccessSecrets(current);
                if (current == value) continue;
                if (key == "access") (access ?? new AccessControl(log)).RestoreNonSecretFromJson(value);
                else if (value == null) File.Delete(path);
                else
                {
                    string tmp = Stage(path, value);
                    try { File.Move(tmp, path, true); }
                    finally { File.Delete(tmp); }
                }
            }
            catch (Exception ex) { errors.Add(ex); }
        }
        if (errors.Count != 0) throw new AggregateException(errors);
    }

    static string Stage(string path, string value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string tmp = $"{path}.tmp.{Guid.NewGuid():N}";
        try
        {
            using var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.Write(Encoding.UTF8.GetBytes(value));
            stream.Flush(true);
            return tmp;
        }
        catch { File.Delete(tmp); throw; }
    }

    internal static void CommitFiles(Dictionary<string, string?> changes, Action<string> log, AccessControl? access = null)
    {
        lock (DiskGate)
        {
            var original = new Dictionary<string, string?>();
            var staged = new Dictionary<string, string?>();
            bool armed = false;
            try
            {
                if (ReadOptional(Journal) != null) throw new IOException("Pending configuration recovery required.");
                foreach (var (key, path) in ManagedFiles)
                {
                    if (!changes.TryGetValue(path, out var value)) continue;
                    var old = ReadOptional(path);
                    if (key == "access" && old != null) old = StripAccessSecrets(old);
                    if (old == value) continue;
                    original[key] = old;
                    if (key != "access") staged[path] = value == null ? null : Stage(path, value);
                }
                if (original.Count == 0) return;
                BalanceJsonFile.Write(Journal, original, JsonOptions, log);
                armed = true;
                foreach (var (path, tmp) in staged)
                {
                    if (tmp == null) File.Delete(path);
                    else File.Move(tmp, path, true);
                }
                if (original.ContainsKey("access")) access!.RestoreNonSecretFromJson(changes[AccessControl.AccessFilePath]);
                File.Delete(Journal);
            }
            catch (Exception ex)
            {
                if (armed)
                {
                    Rollback(original, log, access);
                    File.Delete(Journal);
                }
                throw new BalanceSaveException(ex);
            }
            finally
            {
                foreach (var tmp in staged.Values)
                    if (tmp != null) try { File.Delete(tmp); } catch (IOException) { log("Could not remove staged configuration."); }
            }
        }
    }

    List<ConfigRevisionRecord> ListRecordsLocked()
    {
        if (!Directory.Exists(_historyDir))
            return [];

        var list = new List<(ConfigRevisionRecord Record, DateTimeOffset ParsedUtc)>();
        foreach (string file in Directory.EnumerateFiles(_historyDir, "*.json", SearchOption.TopDirectoryOnly))
        {
            string stem = Path.GetFileNameWithoutExtension(file);
            if (!IsValidRevisionId(stem))
                continue;
            try
            {
                var rec = JsonSerializer.Deserialize<ConfigRevisionRecord>(File.ReadAllText(file, Encoding.UTF8), JsonOptions);
                if (rec is null || !IsValidRevisionId(rec.Id))
                    continue;
                DateTimeOffset.TryParse(rec.CreatedUtc, out var parsedUtc);
                list.Add((rec, parsedUtc));
            }
            catch
            {
                // Ignore corrupt revision files without blocking history listing
            }
        }

        return list
            .OrderByDescending(x => x.ParsedUtc)
            .ThenByDescending(x => x.Record.Sequence)
            .ThenByDescending(x => x.Record.Id, StringComparer.Ordinal)
            .Select(x => x.Record)
            .ToList();
    }

    void PruneExcessLocked()
    {
        var ordered = ListRecordsLocked();
        if (ordered.Count <= MaxRevisions)
            return;

        for (int i = MaxRevisions; i < ordered.Count; i++)
        {
            string? path = ResolveRevisionPath(ordered[i].Id);
            if (path is null) continue;
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex)
            {
                _log($"[revisions] failed to prune {path}: {ex.Message}");
            }
        }
    }

    static RevisionSummary ToSummary(ConfigRevisionRecord r) =>
        new(r.Id, r.CreatedUtc, r.Section, r.Reason, r.ActiveEditsCount, r.IsSafety);
}
