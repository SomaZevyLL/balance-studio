using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GameServer.Core;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record SnapshotModLine(string Text, bool Crafted = false, bool Fractured = false);

public sealed record SnapshotGem(
    string Name,
    int Level,
    int Quality,
    bool Corrupted,
    bool IsSupport,
    int LinkGroup,
    int SocketIndex,
    string Colour,
    string IconArt = "");

public sealed record SnapshotItem(
    string SlotKey,
    byte InventoryRow,
    int X,
    int Y,
    string Name,
    string BaseName,
    string ItemClass,
    string Rarity,
    int ItemLevel,
    int Quality,
    bool Corrupted,
    bool Synthesised,
    int FracturedCount,
    bool Mirrored,
    bool Split,
    List<string> Influences,
    List<string> Enchants,
    List<string> Implicits,
    List<string> Scourge,
    List<SnapshotModLine> Explicits,
    List<string> Sockets,
    List<int> Links,
    List<SnapshotGem> Gems,
    string IconArt = "");

public sealed record SnapshotSkillGroup(
    string SlotKey,
    int LinkGroup,
    int LinkCount,
    string MainGem,
    List<SnapshotGem> Gems);

public sealed record SnapshotPassiveNode(ushort GraphId, string Name, bool IsKeystone, bool IsNotable, bool IsAscendancy);

public sealed record SnapshotPassiveTree(
    int AllocatedCount,
    List<ushort> Passives,
    List<ushort> ClusterPassives,
    Dictionary<ushort, ushort> MasteryEffects,
    string AscendancyName,
    List<ushort> AscendancyNodes,
    List<string> AscendancyNodeNames,
    List<SnapshotPassiveNode> Keystones,
    List<SnapshotPassiveNode> Notables,
    int ClusterCount,
    int MasteryCount,
    Dictionary<ushort, string> Tattoos,
    string PantheonMajor,
    string PantheonMinor,
    int AtlasPoints,
    int AtlasAllocatedCount);

public sealed record SnapshotTelemetry(
    long TotalKills,
    long BossKills,
    long PinnacleKills,
    long UberKills,
    long Deaths,
    long MapsCompleted,
    int MaxMapTier,
    int DelveDepth,
    long PlaytimeSeconds,
    int ChallengesCompleted,
    int ChallengesPoints);

public sealed record BuildSnapshot(
    string Name,
    string Account,
    string League,
    string ClassName,
    int ClassId,
    string AscendancyName,
    int Level,
    int ParagonLevel,
    ulong Experience,
    string CapturedUtc,
    string SnapshotId,
    string SnapshotLabel,
    bool IsOnline,
    bool Dead,
    bool Hardcore,
    string AreaId,
    string LastPlayedUtc,
    uint? LiveMaxLife,
    uint? LiveMaxEnergyShield,
    uint? LiveMaxMana,
    string MainSkill,
    SnapshotTelemetry Telemetry,
    List<SnapshotItem> Equipment,
    List<SnapshotSkillGroup> SkillGroups,
    SnapshotPassiveTree Passives,
    string? Bandit = null);

public sealed record SnapshotCharRef(
    string FileName,
    string League,
    string ClassName,
    string AscendancyName,
    int Level,
    int ParagonLevel,
    string MainSkill,
    string CapturedUtc);

public sealed class SnapshotGroupMeta
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string LabelEn { get; set; } = "";
    /// <summary>"auto" | "manual"</summary>
    public string Kind { get; set; } = "manual";
    public int? MilestoneHours { get; set; }
    public string CapturedUtc { get; set; } = "";
    public string LeagueFilter { get; set; } = "";
    public Dictionary<string, SnapshotCharRef> Characters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class SnapshotIndex
{
    public List<SnapshotGroupMeta> Groups { get; set; } = [];
}

public sealed record CharacterSnapshotChoice(
    string Id,
    string Label,
    string LabelEn,
    string Kind,
    string CapturedUtc,
    int Level,
    int ParagonLevel);

public sealed record CharacterMetaInput(
    string Name,
    string Account,
    string League,
    CharacterClass Class,
    string AscendancyName,
    int Level,
    int ParagonLevel,
    ulong Experience,
    bool IsOnline,
    bool Dead,
    bool Hardcore,
    string AreaId,
    string LastPlayedUtc,
    uint? LiveMaxLife,
    uint? LiveMaxEnergyShield,
    uint? LiveMaxMana,
    SnapshotTelemetry Telemetry);

/// <summary>
/// Captures, caches, and persists character build snapshots (equipment, gems, jewels, passives, Atlas)
/// for both online and offline characters using CharacterSaves.Load lazily.
/// </summary>
public sealed class BuildSnapshotService
{
    public static readonly string SnapshotsDir = Path.Combine("data", "mods", "balance-studio-snapshots");
    public static readonly string IndexFilePath = Path.Combine(SnapshotsDir, "index.json");

    static readonly TimeSpan LiveCacheTtl = TimeSpan.FromSeconds(15);

    static readonly (byte Row, string SlotKey)[] EquipmentSlots =
    [
        (PlayerInventories.Weapon1, "Weapon1"),
        (PlayerInventories.Offhand1, "Offhand1"),
        (PlayerInventories.Weapon2, "Weapon2"),
        (PlayerInventories.Offhand2, "Offhand2"),
        (PlayerInventories.Helmet, "Helmet"),
        (PlayerInventories.BodyArmour, "BodyArmour"),
        (PlayerInventories.Amulet, "Amulet"),
        (PlayerInventories.Ring1, "Ring1"),
        (PlayerInventories.Ring2, "Ring2"),
        (PlayerInventories.Ring3, "Ring3"),
        (PlayerInventories.Gloves, "Gloves"),
        (PlayerInventories.Boots, "Boots"),
        (PlayerInventories.Belt, "Belt"),
        (PlayerInventories.Flask, "Flask"),
        (PlayerInventories.PassiveJewels, "PassiveJewel"),
    ];

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    static readonly JsonSerializerOptions IndexJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    readonly StatDescriptionFormatter _formatter;
    readonly Action<string> _log;
    readonly string _snapshotsDir;
    readonly string _indexFilePath;
    readonly object _indexLock = new();
    readonly object _wordsLock = new();
    readonly ConcurrentDictionary<string, (DateTimeOffset CapturedAt, BuildSnapshot Build)> _liveCache = new(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<string, (DateTimeOffset CapturedAt, (string Account, string Skill) Value)> _mainSkillCache = new(StringComparer.OrdinalIgnoreCase);

    Dictionary<uint, string>? _wordsByHash;
    SnapshotIndex _index = new();
    bool _indexDamaged;

    public BuildSnapshotService(StatDescriptionFormatter formatter, Action<string> log, string? snapshotsDir = null)
    {
        _formatter = formatter;
        _log = log;
        _snapshotsDir = string.IsNullOrWhiteSpace(snapshotsDir) ? SnapshotsDir : snapshotsDir;
        _indexFilePath = Path.Combine(_snapshotsDir, "index.json");
        LoadIndex();
    }

    public bool IsIndexDamaged => Volatile.Read(ref _indexDamaged);

    public static string? NormalizeBandit(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return raw.Trim().ToLowerInvariant() switch
        {
            "none" => "None",
            "alira" => "Alira",
            "oak" => "Oak",
            "kraityn" => "Kraityn",
            _ => null,
        };
    }

    /// <summary>
    /// Resolves the character's Act 2 Deal with the Bandits choice strictly from saved reward flags:
    /// <c>a2q1-QuestRewardTaken</c> -&gt; Kraityn, <c>a2q2-QuestRewardTaken</c> -&gt; Alira,
    /// <c>a2q3-QuestRewardTaken</c> -&gt; Oak, <c>a2q7-QuestRewardTaken</c> -&gt; None (Kill All / Eramir).
    /// Returns <c>null</c> when zero or more than one reward flag is present (missing or conflicting).
    /// </summary>
    public static string? ResolveBanditFromQuestFlags(IEnumerable<string>? questFlags)
    {
        if (questFlags is null) return null;
        bool kraityn = false;
        bool alira = false;
        bool oak = false;
        bool eramir = false;

        foreach (string? flag in questFlags)
        {
            if (string.IsNullOrEmpty(flag)) continue;
            switch (flag)
            {
                case "a2q1-QuestRewardTaken": kraityn = true; break;
                case "a2q2-QuestRewardTaken": alira = true; break;
                case "a2q3-QuestRewardTaken": oak = true; break;
                case "a2q7-QuestRewardTaken": eramir = true; break;
            }
        }

        int count = (kraityn ? 1 : 0) + (alira ? 1 : 0) + (oak ? 1 : 0) + (eramir ? 1 : 0);
        if (count != 1) return null;
        if (kraityn) return "Kraityn";
        if (alira) return "Alira";
        if (oak) return "Oak";
        return "None";
    }

    const int CacheLimit = 512;
    long _nextSweep;
    static readonly TimeSpan SkillTtl = TimeSpan.FromMinutes(10);

    void TrimCaches()
    {
        long now = Environment.TickCount64;
        long due = Volatile.Read(ref _nextSweep);
        if (now < due && _liveCache.Count < CacheLimit && _mainSkillCache.Count < CacheLimit) return;
        if (Interlocked.CompareExchange(ref _nextSweep, now + 15000, due) != due) return;
        Trim(_liveCache, LiveCacheTtl);
        Trim(_mainSkillCache, SkillTtl);

        static void Trim<T>(ConcurrentDictionary<string, (DateTimeOffset CapturedAt, T Value)> cache, TimeSpan ttl)
        {
            var cutoff = DateTimeOffset.UtcNow - ttl;
            int excess = cache.Count - CacheLimit + 1;
            foreach (var row in cache.OrderBy(x => x.Value.CapturedAt))
            {
                if (excess <= 0 && row.Value.CapturedAt > cutoff) break;
                if (cache.TryRemove(row)) excess--;
            }
        }
    }

    internal void Forget(string name)
    {
        _liveCache.TryRemove(name, out _);
        _mainSkillCache.TryRemove(name, out _);
    }

    public string? TryGetCachedMainSkill(string charName, string account)
    {
        if (_mainSkillCache.TryGetValue(charName, out var row)
            && row.Value.Account.Equals(account, StringComparison.OrdinalIgnoreCase)
            && DateTimeOffset.UtcNow - row.CapturedAt < SkillTtl)
            return row.Value.Skill;

        // Fall back to the latest snapshot index entry (already in memory, zero disk I/O)
        // so Ladder rows show MainSkill immediately without requiring a manual Build Modal open.
        string? fromSnap = null;
        string bestUtc = "";
        lock (_indexLock)
        {
            for (int i = 0; i < _index.Groups.Count; i++)
            {
                var g = _index.Groups[i];
                if (!g.Characters.TryGetValue(charName, out var cr) || string.IsNullOrWhiteSpace(cr.MainSkill))
                    continue;
                if (string.CompareOrdinal(cr.CapturedUtc, bestUtc) >= 0)
                {
                    bestUtc = cr.CapturedUtc;
                    fromSnap = cr.MainSkill;
                }
            }
        }
        if (!string.IsNullOrWhiteSpace(fromSnap))
            _mainSkillCache[charName] = (DateTimeOffset.UtcNow, (account, fromSnap));
        return fromSnap;
    }

    public BuildSnapshot? GetLiveBuildCached(CharacterMetaInput meta, bool forceRefresh = false)
    {
        TrimCaches();
        if (!forceRefresh
            && _liveCache.TryGetValue(meta.Name, out var cached)
            && meta.Account.Equals(cached.Build.Account, StringComparison.OrdinalIgnoreCase)
            && DateTimeOffset.UtcNow - cached.CapturedAt < LiveCacheTtl)
        {
            return cached.Build;
        }

        var built = CaptureBuild(meta, "live", "Текущий (Live)");
        if (built is not null)
        {
            _liveCache[meta.Name] = (DateTimeOffset.UtcNow, built);
        }
        return built;
    }

    public BuildSnapshot? CaptureBuild(CharacterMetaInput meta, string snapshotId, string snapshotLabel)
    {
        if (!Saves.IsOpen || Program.Items is null) return null;

        CharacterSaves.Save? save;
        try
        {
            save = CharacterSaves.Load(meta.Name);
        }
        catch (Exception ex)
        {
            _log($"[ladder] CharacterSaves.Load failed for '{meta.Name}': {ex.Message}");
            return null;
        }

        if (save is null) return null;

        var catalog = Program.Items;
        var equipment = new List<SnapshotItem>();
        var skillGroups = new List<SnapshotSkillGroup>();

        if (save.Inventories is not null)
        {
            foreach (var (row, slotKey) in EquipmentSlots)
            {
                if (!save.Inventories.TryGetValue(row, out var placements) || placements is null || placements.Count == 0)
                    continue;

                var ordered = placements.OrderBy(p => p.X).ThenBy(p => p.Y).ToList();
                foreach (var pl in ordered)
                {
                    var snapItem = ConvertItem(pl, row, slotKey, catalog);
                    if (snapItem is null) continue;
                    equipment.Add(snapItem);

                    if (snapItem.Gems.Count > 0 && row != PlayerInventories.Flask && row != PlayerInventories.PassiveJewels)
                    {
                        var byGroup = snapItem.Gems
                            .GroupBy(g => g.LinkGroup)
                            .OrderBy(g => g.Key);
                        foreach (var grp in byGroup)
                        {
                            var gemsList = grp.OrderBy(g => g.SocketIndex).ToList();
                            string mainGem = gemsList.FirstOrDefault(g => !g.IsSupport)?.Name
                                ?? gemsList.FirstOrDefault()?.Name
                                ?? "";
                            int linkCount = grp.Key >= 0 && grp.Key < snapItem.Links.Count
                                ? snapItem.Links[grp.Key]
                                : gemsList.Count;
                            skillGroups.Add(new SnapshotSkillGroup(
                                slotKey,
                                grp.Key,
                                linkCount,
                                mainGem,
                                gemsList));
                        }
                    }
                }
            }
        }

        string mainSkill = DetectMainSkill(skillGroups);
        TrimCaches();
        if (!string.IsNullOrEmpty(mainSkill))
            _mainSkillCache[meta.Name] = (DateTimeOffset.UtcNow, (meta.Account, mainSkill));
        else _mainSkillCache.TryRemove(meta.Name, out _);

        var passives = ExtractPassives(save, meta.AscendancyName);

        int paragon = Math.Max(0, meta.ParagonLevel);
        string? bandit = ResolveBanditFromQuestFlags(save.QuestFlags);

        return new BuildSnapshot(
            Name: meta.Name,
            Account: meta.Account,
            League: meta.League,
            ClassName: meta.Class.ToString(),
            ClassId: (int)meta.Class,
            AscendancyName: !string.IsNullOrEmpty(passives.AscendancyName) ? passives.AscendancyName : meta.AscendancyName,
            Level: meta.Level,
            ParagonLevel: paragon,
            Experience: meta.Experience,
            CapturedUtc: DateTimeOffset.UtcNow.ToString("O"),
            SnapshotId: snapshotId,
            SnapshotLabel: snapshotLabel,
            IsOnline: meta.IsOnline,
            Dead: meta.Dead,
            Hardcore: meta.Hardcore,
            AreaId: meta.AreaId,
            LastPlayedUtc: meta.LastPlayedUtc,
            LiveMaxLife: meta.LiveMaxLife,
            LiveMaxEnergyShield: meta.LiveMaxEnergyShield,
            LiveMaxMana: meta.LiveMaxMana,
            MainSkill: mainSkill,
            Telemetry: meta.Telemetry,
            Equipment: equipment,
            SkillGroups: skillGroups,
            Passives: passives,
            Bandit: bandit);
    }

    SnapshotItem? ConvertItem(CharacterSaves.SavedPlacement pl, byte row, string slotKey, ItemCatalog catalog)
    {
        var saved = pl.Item;
        if (saved is null) return null;

        Item? liveItem = null;
        try { liveItem = CharacterSaves.FromSaved(saved, catalog); }
        catch { }

        var baseType = catalog.ByHash(saved.Type);
        string baseName = baseType?.Name ?? $"Unknown (0x{saved.Type:x8})";
        string itemClass = baseType?.Class ?? "";
        string itemName = ResolveItemName(saved, baseName);
        string rarity = saved.Rarity.ToString();

        var influences = new List<string>();
        if (saved.Influences != ItemInfluence.None)
        {
            if (saved.Influences.HasFlag(ItemInfluence.Shaper)) influences.Add("Shaper");
            if (saved.Influences.HasFlag(ItemInfluence.Elder)) influences.Add("Elder");
            if (saved.Influences.HasFlag(ItemInfluence.Crusader)) influences.Add("Crusader");
            if (saved.Influences.HasFlag(ItemInfluence.Redeemer)) influences.Add("Redeemer");
            if (saved.Influences.HasFlag(ItemInfluence.Hunter)) influences.Add("Hunter");
            if (saved.Influences.HasFlag(ItemInfluence.Warlord)) influences.Add("Warlord");
        }

        var enchants = new List<string>();
        var implicits = new List<string>();
        var scourge = new List<string>();
        var explicits = new List<SnapshotModLine>();

        var modsCatalog = catalog.Mods;
        int explicitIdx = 0;
        if (saved.Mods is { Count: > 0 })
        {
            foreach (var sm in saved.Mods)
            {
                if (sm.Section == ModSection.Hidden) continue;

                var modDef = ResolveMod(sm.Id, modsCatalog);
                var lines = FormatSavedModLines(sm, modDef);
                if (lines.Count == 0) continue;

                switch (sm.Section)
                {
                    case ModSection.Enchant:
                        enchants.AddRange(lines);
                        break;
                    case ModSection.Implicit:
                        implicits.AddRange(lines);
                        break;
                    case ModSection.Scourge:
                        scourge.AddRange(lines);
                        break;
                    case ModSection.Explicit:
                    {
                        bool crafted = modDef?.Domain == 9;
                        bool fractured = explicitIdx < saved.Fractured;
                        explicitIdx++;
                        foreach (string line in lines)
                            explicits.Add(new SnapshotModLine(line, crafted, fractured));
                        break;
                    }
                }
            }
        }

        var sockets = new List<string>();
        var links = new List<int>();
        var gems = new List<SnapshotGem>();

        if (saved.Sockets is { Count: > 0 })
        {
            foreach (var sock in saved.Sockets)
            {
                sockets.Add(sock.Colour switch
                {
                    SocketColour.Red => "R",
                    SocketColour.Green => "G",
                    SocketColour.Blue => "B",
                    SocketColour.White => "W",
                    SocketColour.Abyss => "A",
                    SocketColour.Delve => "D",
                    _ => "W",
                });
            }

            if (saved.Links is { Count: > 0 })
            {
                foreach (byte l in saved.Links)
                    if (l > 0) links.Add(l);
            }
            if (links.Count == 0 && sockets.Count > 0)
            {
                for (int i = 0; i < sockets.Count; i++) links.Add(1);
            }

            // Map socket index -> link group index
            var socketToGroup = new int[sockets.Count];
            int cursor = 0;
            for (int g = 0; g < links.Count && cursor < sockets.Count; g++)
            {
                int sz = Math.Max(1, links[g]);
                for (int k = 0; k < sz && cursor < sockets.Count; k++)
                    socketToGroup[cursor++] = g;
            }

            for (int i = 0; i < saved.Sockets.Count; i++)
            {
                var sockGem = saved.Sockets[i].Gem;
                if (sockGem is null) continue;

                Item? gemItem = liveItem is not null && i < liveItem.Sockets.Count ? liveItem.Sockets[i].Gem : null;
                if (gemItem is null)
                {
                    try { gemItem = CharacterSaves.FromSaved(sockGem, catalog); }
                    catch { }
                }

                var gemBase = catalog.ByHash(sockGem.Type);
                var gemType = gemBase is not null ? catalog.Gem(gemBase) : null;
                string gemName = gemItem is not null
                    ? catalog.GemName(gemItem)
                    : (gemBase?.Name ?? $"Gem 0x{sockGem.Type:x8}");
                int gemLevel = gemItem is not null
                    ? catalog.GemLevel(gemItem)
                    : (gemType?.Level(sockGem.GemExperience) ?? 1);
                bool isSupport = gemType?.IsSupport ?? gemName.Contains("Support", StringComparison.OrdinalIgnoreCase);

                gems.Add(new SnapshotGem(
                    Name: gemName,
                    Level: gemLevel,
                    Quality: sockGem.Quality,
                    Corrupted: sockGem.Corrupted,
                    IsSupport: isSupport,
                    LinkGroup: socketToGroup[i],
                    SocketIndex: i,
                    Colour: sockets[i],
                    IconArt: IconCatalog.ByHash(gemBase?.VisualIdentity ?? 0) is { Length: > 0 } gArt ? gArt : IconCatalog.ForGem(gemName, gemBase?.Id)));
            }
        }

        return new SnapshotItem(
            SlotKey: slotKey,
            InventoryRow: row,
            X: pl.X,
            Y: pl.Y,
            Name: itemName,
            BaseName: baseName,
            ItemClass: itemClass,
            Rarity: rarity,
            ItemLevel: saved.ItemLevel,
            Quality: saved.Quality,
            Corrupted: saved.Corrupted,
            Synthesised: saved.Synthesised,
            FracturedCount: saved.Fractured,
            Mirrored: saved.Mirrored,
            Split: saved.Split,
            Influences: influences,
            Enchants: enchants,
            Implicits: implicits,
            Scourge: scourge,
            Explicits: explicits,
            Sockets: sockets,
            Links: links,
            Gems: gems,
            IconArt: ResolveItemIcon(saved, liveItem, baseType, itemName, rarity));
    }

    static string ResolveItemIcon(CharacterSaves.SavedItem saved, Item? liveItem, ItemCatalog.BaseType? baseType, string itemName, string rarity)
    {
        string art = "";
        if (string.Equals(rarity, "Unique", StringComparison.OrdinalIgnoreCase))
            art = IconCatalog.ForUnique(itemName, baseType?.Id, baseType?.Name);
        if (art.Length == 0 && liveItem is not null)
            art = IconCatalog.ByHash(liveItem.VisualIdentity);
        if (art.Length == 0 && baseType is not null)
            art = IconCatalog.ByHash(baseType.VisualIdentity);
        return art;
    }

    static ModCatalog.Mod? ResolveMod(string modId, ModCatalog mods)
    {
        if (string.IsNullOrWhiteSpace(modId)) return null;
        if (modId.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            && ushort.TryParse(modId.AsSpan(2), System.Globalization.NumberStyles.HexNumber, null, out ushort h))
            return mods.ByHash(h);
        return mods.ById(modId);
    }

    List<string> FormatSavedModLines(CharacterSaves.SavedMod sm, ModCatalog.Mod? modDef)
    {
        if (modDef is null)
            return [sm.Id];

        List<(int Min, int Max)>? customRanges = null;
        if (sm.Values is { Count: > 0 })
        {
            customRanges = new List<(int, int)>(sm.Values.Count);
            foreach (int v in sm.Values)
                customRanges.Add((v, v));
        }

        string formatted = _formatter.FormatMod(modDef, customRanges);
        if (string.IsNullOrWhiteSpace(formatted))
            return [];

        return formatted
            .Split(" | ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => s.Length > 0)
            .ToList();
    }

    string ResolveItemName(CharacterSaves.SavedItem saved, string baseName)
    {
        bool rare = saved.Rarity == ItemRarity.Rare;
        if ((!rare || saved.Identified) && StudioPlainName.Display(saved.CustomName, rare) is { } custom)
            return custom;

        if (saved.Name is { Count: > 0 })
        {
            var words = EnsureWordsLookup();
            var parts = new List<string>(saved.Name.Count);
            foreach (uint hash in saved.Name)
            {
                if (words.TryGetValue(hash, out var text) && !string.IsNullOrWhiteSpace(text))
                    parts.Add(text);
            }
            if (parts.Count > 0)
                return string.Join(" ", parts);
        }

        return baseName;
    }

    internal static SnapshotItem SafeItemName(SnapshotItem item) =>
        string.Equals(item.Rarity, "Rare", StringComparison.OrdinalIgnoreCase)
            && item.Name != item.BaseName && !StudioPlainName.Valid(item.Name)
            ? item with { Name = item.BaseName } : item;

    Dictionary<uint, string> EnsureWordsLookup()
    {
        if (_wordsByHash is { } cached) return cached;
        lock (_wordsLock)
        {
            if (_wordsByHash is not null) return _wordsByHash;
            var map = new Dictionary<uint, string>();
            try
            {
                if (ClientTables.Has("Words"))
                {
                    foreach (var row in ClientTables.Table("Words"))
                    {
                        uint hash = row.UInt("HASH32");
                        string text = row.TextOrNull("Text") ?? "";
                        if (hash != 0 && text.Length > 0)
                            map.TryAdd(hash, text);
                    }
                }
            }
            catch (Exception ex)
            {
                _log($"[ladder] Words table lookup failed: {ex.Message}");
            }
            _wordsByHash = map;
            return map;
        }
    }

    static string DetectMainSkill(List<SnapshotSkillGroup> groups)
    {
        string bestSkill = "";
        int bestScore = -1;

        foreach (var grp in groups)
        {
            int supportCount = grp.Gems.Count(g => g.IsSupport);
            int slotPriority = grp.SlotKey switch
            {
                "BodyArmour" => 3,
                "Weapon1" => 2,
                "Weapon2" => 1,
                _ => 0,
            };

            foreach (var gem in grp.Gems)
            {
                if (gem.IsSupport) continue;
                int score = supportCount * 100 + slotPriority * 10 + gem.Level;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestSkill = gem.Name;
                }
            }
        }

        return bestSkill;
    }

    static SnapshotPassiveTree ExtractPassives(CharacterSaves.Save save, string fallbackAscendancy)
    {
        var passives = save.Passives is { Count: > 0 } ? new List<ushort>(save.Passives) : [];
        var clusters = save.ClusterPassives is { Count: > 0 } ? new List<ushort>(save.ClusterPassives) : [];
        var masteries = save.MasteryEffects is { Count: > 0 }
            ? new Dictionary<ushort, ushort>(save.MasteryEffects)
            : [];
        var ascNodes = save.MainAscendancy?.Allocated is { Count: > 0 }
            ? new List<ushort>(save.MainAscendancy.Allocated)
            : [];
        var tattoos = save.Tattoos is { Count: > 0 }
            ? new Dictionary<ushort, string>(save.Tattoos)
            : [];

        string ascName = save.MainAscendancy?.Selection?.Id ?? fallbackAscendancy ?? "";
        var keystones = new List<SnapshotPassiveNode>();
        var notables = new List<SnapshotPassiveNode>();
        var ascNodeNames = new List<string>();

        var tree = Program.Passives;
        if (tree is not null && tree.Loaded)
        {
            var seenKs = new HashSet<ushort>();
            var seenNot = new HashSet<ushort>();

            foreach (ushort gid in passives)
            {
                var node = tree.Find(gid);
                if (node is null) continue;
                if (node.IsKeystone && seenKs.Add(gid))
                    keystones.Add(new SnapshotPassiveNode(gid, node.Name, true, false, node.IsAscendancy));
                else if (node.IsNotable && !node.IsAscendancy && seenNot.Add(gid))
                    notables.Add(new SnapshotPassiveNode(gid, node.Name, false, true, false));
            }

            foreach (ushort gid in ascNodes)
            {
                var node = tree.Find(gid);
                if (node is not null && !string.IsNullOrWhiteSpace(node.Name))
                    ascNodeNames.Add(node.Name);
            }
        }

        int atlasAllocated = 0;
        if (save.AtlasPassivePresets is { Count: > 0 })
        {
            foreach (var preset in save.AtlasPassivePresets)
                if (preset is not null && preset.Count > atlasAllocated)
                    atlasAllocated = preset.Count;
        }

        return new SnapshotPassiveTree(
            AllocatedCount: passives.Count + clusters.Count + ascNodes.Count,
            Passives: passives,
            ClusterPassives: clusters,
            MasteryEffects: masteries,
            AscendancyName: ascName,
            AscendancyNodes: ascNodes,
            AscendancyNodeNames: ascNodeNames,
            Keystones: keystones.OrderBy(k => k.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            Notables: notables.OrderBy(n => n.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            ClusterCount: clusters.Count,
            MasteryCount: masteries.Count,
            Tattoos: tattoos,
            PantheonMajor: save.PantheonMajor ?? "",
            PantheonMinor: save.PantheonMinor ?? "",
            AtlasPoints: save.AtlasPassivePoints ?? 0,
            AtlasAllocatedCount: atlasAllocated);
    }

    public static int ParseParagonLevel(string? rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson)) return 0;
        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.TryGetProperty("Level", out var el) && el.TryGetInt32(out int lvl))
                return Math.Max(0, lvl);
            if (doc.RootElement.TryGetProperty("level", out var el2) && el2.TryGetInt32(out int lvl2))
                return Math.Max(0, lvl2);
        }
        catch { }
        return 0;
    }

    // ---- Snapshot Persistence & Time Machine Storage ------------------------------------------

    public IReadOnlyList<object> GetGroupsSummary()
    {
        lock (_indexLock)
        {
            var list = new List<object>(_index.Groups.Count);
            foreach (var g in _index.Groups.OrderByDescending(x => x.CapturedUtc, StringComparer.Ordinal))
            {
                long bytes = ComputeGroupDiskBytes(g.Id);
                list.Add(new
                {
                    g.Id,
                    g.Label,
                    g.LabelEn,
                    g.Kind,
                    g.MilestoneHours,
                    g.CapturedUtc,
                    g.LeagueFilter,
                    CharacterCount = g.Characters.Count,
                    SizeBytes = bytes,
                });
            }
            return list;
        }
    }

    public int TotalSnapshotGroupsCount
    {
        get
        {
            lock (_indexLock) return _index.Groups.Count;
        }
    }

    public List<CharacterSnapshotChoice> ListSnapshotsForCharacter(string charName)
    {
        var result = new List<CharacterSnapshotChoice>();
        lock (_indexLock)
        {
            foreach (var g in _index.Groups)
            {
                if (!g.Characters.TryGetValue(charName, out var cref)) continue;
                result.Add(new CharacterSnapshotChoice(
                    g.Id,
                    g.Label,
                    string.IsNullOrEmpty(g.LabelEn) ? g.Label : g.LabelEn,
                    g.Kind,
                    cref.CapturedUtc,
                    cref.Level,
                    cref.ParagonLevel));
            }
        }
        result.Sort((a, b) => string.CompareOrdinal(a.CapturedUtc, b.CapturedUtc));
        return result;
    }

    public bool HasCharacterSnapshot(string groupId, string charName)
    {
        if (string.IsNullOrWhiteSpace(groupId) || string.IsNullOrWhiteSpace(charName)) return false;
        string trimmed = groupId.Trim();
        string safeId = SanitizeSegment(trimmed);
        lock (_indexLock)
        {
            var g = _index.Groups.FirstOrDefault(x =>
                x.Id.Equals(safeId, StringComparison.OrdinalIgnoreCase)
                || x.Id.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
            return g is not null && g.Characters.ContainsKey(charName);
        }
    }

    public BuildSnapshot? LoadCharacterSnapshot(string charName, string snapshotId)
    {
        if (string.IsNullOrWhiteSpace(charName) || string.IsNullOrWhiteSpace(snapshotId)) return null;
        string trimmed = snapshotId.Trim();
        string safeId = SanitizeSegment(trimmed);
        string? fileName = null;
        string? resolvedGroupId = null;
        lock (_indexLock)
        {
            var g = _index.Groups.FirstOrDefault(x =>
                x.Id.Equals(safeId, StringComparison.OrdinalIgnoreCase)
                || x.Id.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
            if (g is not null && g.Characters.TryGetValue(charName, out var cref))
            {
                resolvedGroupId = g.Id;
                fileName = cref.FileName;
            }
        }
        if (resolvedGroupId is null || string.IsNullOrEmpty(fileName)) return null;

        string fullPath = Path.Combine(_snapshotsDir, SanitizeSegment(resolvedGroupId), fileName);
        if (!File.Exists(fullPath)) return null;
        try
        {
            var build = JsonSerializer.Deserialize<BuildSnapshot>(File.ReadAllText(fullPath), JsonOptions);
            return build == null ? null : build with { Equipment = build.Equipment.Select(SafeItemName).ToList() };
        }
        catch (Exception ex)
        {
            _log($"[ladder] failed to read snapshot {fullPath}: {ex.Message}");
            return null;
        }
    }

    public (string GroupId, int SavedCount) SaveGroupSnapshots(
        string groupId,
        string labelRu,
        string labelEn,
        string kind,
        int? milestoneHours,
        string leagueFilter,
        IEnumerable<CharacterMetaInput> characters,
        int maxManualSnapshots)
    {
        lock (_indexLock)
        {
            if (_indexDamaged)
                throw new InvalidOperationException($"Snapshot index {_indexFilePath} is corrupted; refusing to overwrite history.");
        }

        string safeGroupId = SanitizeSegment(groupId);
        string groupDir = Path.Combine(_snapshotsDir, safeGroupId);
        Directory.CreateDirectory(groupDir);

        int savedCount = 0;
        var capturedRefs = new List<(string CharName, SnapshotCharRef Ref)>();

        foreach (var meta in characters)
        {
            if (!string.IsNullOrWhiteSpace(leagueFilter)
                && !meta.League.Equals(leagueFilter, StringComparison.OrdinalIgnoreCase))
                continue;

            var build = CaptureBuild(meta, safeGroupId, labelRu);
            if (build is null) continue;

            string fileName = SanitizeCharFileName(meta.Name) + ".json";
            string filePath = Path.Combine(groupDir, fileName);
            WriteAtomic(filePath, JsonSerializer.Serialize(build, JsonOptions));

            capturedRefs.Add((meta.Name, new SnapshotCharRef(
                FileName: fileName,
                League: build.League,
                ClassName: build.ClassName,
                AscendancyName: build.AscendancyName,
                Level: build.Level,
                ParagonLevel: build.ParagonLevel,
                MainSkill: build.MainSkill,
                CapturedUtc: build.CapturedUtc)));
            savedCount++;
        }

        if (savedCount == 0)
            return (safeGroupId, 0);

        List<SnapshotGroupMeta>? prunedGroups = null;
        lock (_indexLock)
        {
            if (_indexDamaged)
                throw new InvalidOperationException($"Snapshot index {_indexFilePath} is corrupted; refusing to overwrite history.");

            // Snapshot in-memory index before mutation so any index write failure rolls back cleanly without deleting old files.
            var prevGroups = new List<SnapshotGroupMeta>(_index.Groups);
            var existingGroup = _index.Groups.FirstOrDefault(g => g.Id.Equals(safeGroupId, StringComparison.OrdinalIgnoreCase));
            var prevChars = existingGroup is not null
                ? new Dictionary<string, SnapshotCharRef>(existingGroup.Characters, StringComparer.OrdinalIgnoreCase)
                : null;

            var group = existingGroup;
            if (group is null)
            {
                group = new SnapshotGroupMeta
                {
                    Id = safeGroupId,
                    Label = labelRu,
                    LabelEn = string.IsNullOrWhiteSpace(labelEn) ? labelRu : labelEn,
                    Kind = kind,
                    MilestoneHours = milestoneHours,
                    CapturedUtc = DateTimeOffset.UtcNow.ToString("O"),
                    LeagueFilter = leagueFilter ?? "",
                    Characters = new Dictionary<string, SnapshotCharRef>(StringComparer.OrdinalIgnoreCase),
                };
                _index.Groups.Add(group);
            }

            foreach (var (charName, cref) in capturedRefs)
                group.Characters[charName] = cref;

            // Enforce MaxManualSnapshots cap (compute pruned list first, delete dirs ONLY after index commits).
            if (kind == "manual" && maxManualSnapshots > 0)
            {
                var manuals = _index.Groups
                    .Where(g => g.Kind == "manual")
                    .OrderBy(g => g.CapturedUtc, StringComparer.Ordinal)
                    .ToList();
                while (manuals.Count > maxManualSnapshots)
                {
                    var oldest = manuals[0];
                    manuals.RemoveAt(0);
                    _index.Groups.Remove(oldest);
                    (prunedGroups ??= []).Add(oldest);
                }
            }

            try
            {
                SaveIndexLocked();
            }
            catch
            {
                _index.Groups = prevGroups;
                if (existingGroup is not null && prevChars is not null)
                    existingGroup.Characters = prevChars;
                throw;
            }
        }

        if (prunedGroups is not null)
        {
            foreach (var oldest in prunedGroups)
                TryDeleteGroupDir(oldest.Id);
        }

        return (safeGroupId, savedCount);
    }

    public bool DeleteGroup(string groupId)
    {
        if (string.IsNullOrWhiteSpace(groupId)) return false;
        string trimmed = groupId.Trim();
        string safeId = SanitizeSegment(trimmed);
        List<SnapshotGroupMeta> removed;
        lock (_indexLock)
        {
            if (_indexDamaged) return false;
            var prevGroups = new List<SnapshotGroupMeta>(_index.Groups);
            removed = _index.Groups
                .Where(g => g.Id.Equals(trimmed, StringComparison.OrdinalIgnoreCase)
                    || g.Id.Equals(safeId, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (removed.Count == 0) return false;
            foreach (var g in removed) _index.Groups.Remove(g);
            try
            {
                SaveIndexLocked();
            }
            catch (Exception ex)
            {
                _index.Groups = prevGroups;
                _log($"[ladder] failed to commit index while deleting snapshot group '{trimmed}': {ex.Message}");
                return false;
            }
        }
        foreach (var g in removed)
            TryDeleteGroupDir(g.Id);
        return true;
    }

    void TryDeleteGroupDir(string groupId)
    {
        try
        {
            string dir = Path.Combine(_snapshotsDir, SanitizeSegment(groupId));
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
        catch { }
    }

    long ComputeGroupDiskBytes(string groupId)
    {
        try
        {
            string dir = Path.Combine(_snapshotsDir, SanitizeSegment(groupId));
            if (!Directory.Exists(dir)) return 0;
            long total = 0;
            foreach (string file in Directory.EnumerateFiles(dir, "*.json"))
                total += new FileInfo(file).Length;
            return total;
        }
        catch { return 0; }
    }

    void LoadIndex()
    {
        if (!File.Exists(_indexFilePath)) return;
        try
        {
            string raw = File.ReadAllText(_indexFilePath);
            if (string.IsNullOrWhiteSpace(raw))
                throw new JsonException("Snapshot index file is empty.");
            var loaded = JsonSerializer.Deserialize<SnapshotIndex>(raw, IndexJsonOptions);
            if (loaded?.Groups is null)
                throw new JsonException("Snapshot index JSON missing groups array.");
            foreach (var g in loaded.Groups)
                g.Characters = new Dictionary<string, SnapshotCharRef>(g.Characters ?? [], StringComparer.OrdinalIgnoreCase);
            _index = loaded;
            Volatile.Write(ref _indexDamaged, false);
        }
        catch (Exception ex)
        {
            Volatile.Write(ref _indexDamaged, true);
            _index = new();
            _log($"[ladder] ERROR: failed to load snapshot index {_indexFilePath} ({ex.Message}); protecting existing snapshot history from overwrite.");
        }
    }

    void SaveIndexLocked()
    {
        Directory.CreateDirectory(_snapshotsDir);
        WriteAtomic(_indexFilePath, JsonSerializer.Serialize(_index, IndexJsonOptions));
    }

    static void WriteAtomic(string path, string content)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        string tmp = path + ".tmp." + Guid.NewGuid().ToString("N");
        try
        {
            using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(content);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(flushToDisk: true);
            }
            File.Move(tmp, path, overwrite: true);
        }
        finally
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
        }
    }

    public static string SanitizeSegment(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "snap";
        string trimmed = raw.Trim();
        var sb = new StringBuilder(trimmed.Length);
        bool lossy = false;
        foreach (char c in trimmed)
        {
            if (char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
            {
                sb.Append(char.ToLowerInvariant(c));
            }
            else if (c is ' ' or '.' or '/')
            {
                sb.Append('_');
                lossy = true;
            }
            else
            {
                lossy = true;
            }
        }
        string clean = sb.ToString().Trim('_');
        bool emptyAscii = clean.Length == 0;
        if (emptyAscii) clean = "snap";

        if (lossy || emptyAscii || clean.Length > 48)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(trimmed.ToLowerInvariant()));
            string suffix = Convert.ToHexString(hash.AsSpan(0, 4)).ToLowerInvariant();
            string prefix = clean.Length > 39 ? clean[..39].TrimEnd('_') : clean;
            if (prefix.Length == 0) prefix = "snap";
            return $"{prefix}_{suffix}";
        }

        return clean;
    }

    static string SanitizeCharFileName(string charName)
    {
        string basePart = SanitizeSegment(charName);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(charName.ToLowerInvariant()));
        string suffix = Convert.ToHexString(hash.AsSpan(0, 4)).ToLowerInvariant();
        return $"{basePart}_{suffix}";
    }
}
