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
        ("faustus", BalanceStudioState.CurrencyExchangeFilePath),
        ("laborb", BalanceStudioState.LabEnchantOrbFilePath),
        ("cadiro", BalanceStudioState.CadiroFatedFilePath),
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
        var files = new Dictionary<string, string?>(ManagedFiles.Length, StringComparer.Ordinal);
        foreach (var (key, relPath) in ManagedFiles)
        {
            try
            {
                if (!File.Exists(relPath))
                {
                    files[key] = null;
                    continue;
                }
                string raw = File.ReadAllText(relPath, Encoding.UTF8);
                if (key == "access")
                    raw = StripAccessSecrets(raw);
                files[key] = raw;
            }
            catch (Exception ex)
            {
                if (strict) throw;
                _log($"[revisions] failed to read {relPath}: {ex.Message}");
                files[key] = null;
            }
        }
        return files;
    }

    static string StripAccessSecrets(string raw)
    {
        try
        {
            var cfg = JsonSerializer.Deserialize<AccessConfig>(raw, JsonOptions);
            if (cfg is null) return raw;
            var clean = cfg with
            {
                PasswordHash = "",
                PasswordSalt = "",
                PasswordIterations = 100_000,
            };
            return JsonSerializer.Serialize(clean, JsonOptions);
        }
        catch
        {
            return raw;
        }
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
            int smartIdEdits = snap.Loot.SmartIdentify?.ActiveCount ?? 0;
            int lootSpecific = snap.Loot.BossTables.Count + lootItems + fullStackEdits + antiClutterEdits + smartIdEdits;
            total += lootSpecific > 0 ? lootSpecific : 1;
        }

        if (snap.HasAnyExcitingOverrides)
        {
            int excEdits = (snap.Exciting.WellRolled.IsActive ? 1 : 0)
                + (snap.Exciting.AffixTierWindow.IsActive ? 1 : 0)
                + (snap.Exciting.SpecialMods.Fractured.Enabled ? 1 : 0)
                + (snap.Exciting.SpecialMods.Alva.Enabled ? 1 : 0)
                + (snap.Exciting.SpecialMods.Veiled.Enabled ? 1 : 0)
                + (snap.Exciting.SpecialMods.Delve.Enabled ? 1 : 0)
                + (snap.Exciting.Implicits.Enabled ? 1 : 0)
                + (snap.Exciting.Empowered.Enabled ? 1 : 0)
                + (snap.Exciting.ExtraFractured.Enabled ? 1 : 0);
            total += excEdits > 0 ? excEdits : 1;
        }

        if (snap.HasAnyGambaOverrides)
        {
            int gambaItems = snap.Gamba.Chance.UniqueWeights.Count
                + snap.Gamba.Ancient.UniqueWeights.Count
                + snap.Gamba.Voidborn.UniqueWeights.Count
                + snap.Gamba.StackedDeck.CardWeights.Count;
            int gambaExtra = snap.Gamba.PriceByCharacterLevel ? 1 : 0;
            total += gambaItems > 0 ? gambaItems + gambaExtra : 1;
        }

        if (snap.HasAnyCosmeticsOverrides) total++;
        if (snap.HasAnyCraftingOverrides)
        {
            int craftEdits = (snap.Crafting.Vaal.Enabled ? 1 : 0)
                + (snap.Crafting.Synthesis.Enabled ? 1 : 0)
                + (snap.Crafting.Pools.Enabled ? 1 : 0)
                + (snap.Crafting.Bench.Enabled ? 1 : 0)
                + (snap.Crafting.ClassicHarvest.Enabled ? 1 : 0);
            total += craftEdits > 0 ? craftEdits : 1;
        }
        if (snap.HasAnyLeaguesOverrides)
        {
            int leagueItems = snap.Leagues.Values.Count + snap.Leagues.CustomMapStats.Count;
            total += leagueItems > 0 ? leagueItems : 1;
        }
        if (snap.HasAnyDifficultyOverrides) total++;
        if (snap.HasAnyChallengesOverrides) total++;
        if (snap.HasAnyLadderOverrides) total++;
        if (snap.HasAnySkipCampaignOverrides) total++;
        if (snap.FastCampaign.Enabled) total++;
        total += snap.EffectiveConvenience.ActiveCount;
        if (snap.Affliction.Enabled) total += Math.Max(1, snap.Affliction.EnabledClassCount);
        if (snap.EffectiveChatHub.Enabled) total++;
        if (snap.EffectiveDropFeed.Enabled) total++;
        if (snap.EffectiveDeathRecap.Enabled) total++;
        if (snap.EffectiveCurrencyExchange.Enabled) total++;
        if (snap.EffectiveLabEnchantOrb.Enabled) total++;
        if (snap.EffectiveCadiroFated.CadiroEnabled)
        {
            total++;
            if (snap.EffectiveCadiroFated.FatedUniquesEnabled) total++;
            if (snap.EffectiveCadiroFated.PerandusGoldChestsEnabled) total++;
        }

        if (access is not null)
        {
            if (access.CommandFirewallEnabled
                || AccessControl.NormalizeRespecCommandAccess(access.RespecCommandAccess) != "off"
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
        var files = CaptureFilesInMemory(strict: isSafety);
        int edits = CountActiveEdits(_state.Current, _access.Current);
        lock (_gate)
        {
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

        var rec = new ConfigRevisionRecord
        {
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
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(rec, JsonOptions), Encoding.UTF8);
        File.Move(tmp, path, overwrite: true);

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

    public void RestoreFilesToDisk(ConfigRevisionRecord record, bool balanceOnly = false)
    {
        lock (_state.SaveLock)
        lock (_gate)
        {
            foreach (var (key, relPath) in ManagedFiles)
            {
                bool hasValue = record.Files.TryGetValue(key, out string? content);
                if (key == "access")
                {
                    if (!balanceOnly) _access.RestoreNonSecretFromJson(hasValue ? content : null);
                    continue;
                }

                try
                {
                    if (!hasValue || content is null)
                    {
                        if (File.Exists(relPath))
                            File.Delete(relPath);
                    }
                    else
                    {
                        string? dir = Path.GetDirectoryName(relPath);
                        if (!string.IsNullOrEmpty(dir))
                            Directory.CreateDirectory(dir);
                        string tmp = $"{relPath}.{Guid.NewGuid():N}.tmp";
                        File.WriteAllText(tmp, content, Encoding.UTF8);
                        File.Move(tmp, relPath, overwrite: true);
                    }
                }
                catch (Exception ex)
                {
                    _log($"[revisions] failed to restore {relPath}: {ex.Message}");
                    throw;
                }
            }

            _state.ReloadAllFromDisk();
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
