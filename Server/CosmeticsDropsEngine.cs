using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record CosmeticSource(string Id, string Label, string Kind, string[] Match, string? Fallback);

public sealed class CosmeticEntry
{
    public int Index { get; init; }
    public uint Hash { get; init; }
    public string Name { get; init; } = "";
    public string Kind { get; init; } = "";
    public string Set { get; init; } = "";
    public string? Source { get; init; }
    public int Weight { get; init; } = 8;
    public int Copies { get; init; } = 1;
    public bool Always { get; init; }
    public int Value { get; init; }
}

public sealed record HideoutEntry(int Row, string Name, string Kind, string Source, int Weight, int Value);

/// <summary>
/// Module A: Cosmetic Drops Engine — standalone, autonomous replacement for cosmeticdrops.
/// Reads Data/cosmetics.json from balance-studio, supports live toggle (no-op when disabled),
/// auto-migrates legacy cosmeticdrops saves, and adds First-Pet Boost for auto-loot synergy.
/// </summary>
public sealed class CosmeticsDropsEngine : IDisposable
{
    public const int HideoutCode = 1_000_000;
    const uint LocalShopIds = 0x100000;
    const string CoreAccountHideoutKey = "game.account-hideout.v1";

    sealed class HideoutWatchState
    {
        public double NextCheckAt;
        public int LastUnlockedCount = -1;
    }

    static readonly string[] PinnacleBossMarkers =
    [
        "MavenBrainBoss", "MavenBoss", "AtlasBosses/TheShaper", "AtlasBosses/TheElder",
        "AtlasExiles/Orion", "AtlasExiles/AtlasExile5", "AtlasBosses/CleansingBoss", "AtlasBosses/TangleBoss",
        "ConsumeBoss", "CleansingFireBoss", "Atziri/Atziri", "LeagueSynthesis/SynthesisBoss",
        "LeagueHarvest/HarvestBoss", "Azmeri/KingInTheMists", "AtlasBosses/Incarnation",
        "LeagueDelve/DelveBoss", "LeagueUltimatum/UltimatumBoss", "LeagueSanctum/Lycia",
        "LeagueBetrayal/Catarina", "LeagueExpedition/ExpeditionBoss", "LeagueBreach/BreachBoss",
    ];

    static readonly JsonSerializerOptions SaveJsonOptions = new()
    {
        WriteIndented = false,
        PropertyNameCaseInsensitive = true,
    };

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly string _savesFolder;
    readonly string _legacySavesFolder;
    readonly List<CosmeticSource> _sources = [];
    readonly List<CosmeticEntry> _cosmetics = [];
    readonly HashSet<uint> _petHashes;
    readonly object _poolGate = new();
    volatile DropIndex _index;
    readonly Dictionary<uint, CosmeticEntry> _byHash = [];
    readonly HashSet<uint> _freeUncatalogued = [];
    readonly HashSet<uint> _nonStackable = [];
    readonly List<HideoutEntry> _hideouts = [];
    readonly Dictionary<int, HideoutEntry> _hideoutByRow = [];
    readonly Dictionary<uint, int> _hideoutRowByMtxHash = [];
    readonly Dictionary<int, uint> _hideoutMtxHashByRow = [];
    readonly Dictionary<int, string> _hideoutAreaByRow = [];
    readonly Dictionary<string, int> _hideoutRowByArea = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<int> _mtxHideoutRows = [];
    readonly Dictionary<string, string> _areaNames = new(StringComparer.Ordinal);
    readonly ConcurrentDictionary<string, AccountCosmeticSave> _saves = new(StringComparer.OrdinalIgnoreCase);
    readonly ConditionalWeakTable<Player, HideoutWatchState> _hideoutWatch = new();
    readonly List<IDisposable> _handles = [];
    int _disposed;

    public event Action<string>? AccountCollectionChanged;

    /// <summary>
    /// Optional observer notified on fresh live cosmetic or hideout unlocks (player, name, kind, source, detail).
    /// Used by DropFeedService (and ready for future P3.1 Mystery Box / tier integration).
    /// </summary>
    public Action<Player, string, string, string, string>? CosmeticDropped { get; set; }

    public CosmeticsDropsEngine(BalanceStudioState state, string modFolder, Action<string> log)
    {
        _state = state;
        _log = log;
        _savesFolder = Path.GetFullPath(Path.Combine("data", "mods", "balance-studio-cosmetics", "saves"));
        _legacySavesFolder = Path.GetFullPath(Path.Combine("data", "mods", "cosmeticdrops", "saves"));
        Directory.CreateDirectory(_savesFolder);

        LoadHideoutMetadata();
        LoadCatalog(Path.Combine(modFolder, "Data", "cosmetics.json"));
        LoadFreeUncatalogued();
        LoadOtherMods(modFolder);
        Pets = _cosmetics.Where(IsPet).ToArray();
        _petHashes = Pets.Where(c => !IsExpiredPet(c)).Select(c => c.Hash).ToHashSet();
        _index = BuildIndex(Cfg);
        if (ClientTables.TableOrNull("WorldAreas") is { } areas)
            foreach (var a in areas)
                if (a.TextOrNull("Id") is { } aid && a.TextOrNull("Name") is { } aname)
                    _areaNames.TryAdd(aid, aname);
    }

    public CosmeticDropsConfig Cfg => _state.Current.Cosmetics.Drops;
    public IReadOnlyList<CosmeticSource> Sources => _sources;
    public IReadOnlyList<CosmeticEntry> Cosmetics => _cosmetics;
    internal IReadOnlyList<CosmeticEntry> Pets { get; }
    public IReadOnlyList<HideoutEntry> Hideouts => _hideouts;
    public IReadOnlyDictionary<uint, CosmeticEntry> ByHash => _byHash;
    public IReadOnlyDictionary<int, HideoutEntry> HideoutByRow => _hideoutByRow;
    public IReadOnlyDictionary<uint, int> HideoutRowByMtxHash => _hideoutRowByMtxHash;
    public IReadOnlyDictionary<int, uint> HideoutMtxHashByRow => _hideoutMtxHashByRow;

    public bool IsMtxHideoutRow(int row) => _mtxHideoutRows.Contains(row) || HideoutCatalog.IsMtx(row);

    public string? AreaIdOfHideoutRow(int row) =>
        _hideoutAreaByRow.TryGetValue(row, out var area)
            ? area
            : HideoutCatalog.Hideouts?.FirstOrDefault(h => h.Row == row)?.AreaId;

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        _handles.Add(GameEvents.OwnedCosmetics.Add(ownerId, OwnedCosmetics));
        _handles.Add(GameEvents.OwnedHideouts.Add(ownerId, OwnedHideouts));
        _handles.Add(GameEvents.Drops.Add(ownerId, OnDrops));
        _handles.Add(GameEvents.ChestDrops.Add(ownerId, OnChestDrops));
        _handles.Add(GameEvents.PlayerEntered.Add(ownerId, OnPlayerEnteredAsync));
        _handles.Add(GameEvents.AreaTick.Add(ownerId, BindHideoutWatch));
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        foreach (var h in _handles) h.Dispose();
        _handles.Clear();
    }

    // ---- Catalog Loading ----------------------------------------------------------------------

    void LoadHideoutMetadata()
    {
        _hideoutRowByMtxHash.Clear();
        _hideoutMtxHashByRow.Clear();
        _hideoutAreaByRow.Clear();
        _hideoutRowByArea.Clear();
        _mtxHideoutRows.Clear();

        var areas = ClientTables.TableOrNull("WorldAreas");
        var mtxTypes = ClientTables.TableOrNull("MtxTypes");
        if (ClientTables.TableOrNull("Hideouts") is { } hideouts)
        {
            foreach (var row in hideouts)
            {
                if (row.IntOrNull("HideoutArea") is int ha && areas is not null && ha >= 0 && ha < areas.Count
                    && areas[ha].TextOrNull("Id") is { Length: > 0 } areaId)
                {
                    _hideoutAreaByRow[row.Index] = areaId;
                    _hideoutRowByArea.TryAdd(areaId, row.Index);
                }
                if (row.IntOrNull("UnlockMtx") is int mtxIdx)
                {
                    _mtxHideoutRows.Add(row.Index);
                    if (mtxTypes is not null && mtxIdx >= 0 && mtxIdx < mtxTypes.Count)
                    {
                        uint hash = mtxTypes[mtxIdx].UInt("HASH32");
                        if (hash != 0)
                        {
                            _hideoutRowByMtxHash.TryAdd(hash, row.Index);
                            _hideoutMtxHashByRow.TryAdd(row.Index, hash);
                        }
                    }
                }
            }
        }
        if (HideoutCatalog.Hideouts is { Count: > 0 } catalogHideouts)
        {
            foreach (var h in catalogHideouts)
            {
                if (!string.IsNullOrWhiteSpace(h.AreaId))
                {
                    _hideoutAreaByRow.TryAdd(h.Row, h.AreaId);
                    _hideoutRowByArea.TryAdd(h.AreaId, h.Row);
                }
                if (HideoutCatalog.IsMtx(h.Row)) _mtxHideoutRows.Add(h.Row);
            }
        }
    }

    void LoadCatalog(string file)
    {
        if (!File.Exists(file))
        {
            _log($"cosmetics catalog not found at {file}; cosmetic drops will be inactive");
            return;
        }
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            var root = doc.RootElement;
            foreach (var s in root.GetProperty("sources").EnumerateArray())
            {
                _sources.Add(new CosmeticSource(
                    s.GetProperty("id").GetString()!,
                    s.GetProperty("label").GetString()!,
                    s.GetProperty("kind").GetString()!,
                    [.. s.GetProperty("match").EnumerateArray().Select(m => m.GetString()!)],
                    s.TryGetProperty("fallback", out var f) && f.ValueKind == JsonValueKind.String ? f.GetString() : null));
            }
            foreach (var e in root.GetProperty("cosmetics").EnumerateArray())
            {
                uint hash = e.GetProperty("hash").GetUInt32();
                // Hideout unlock MTX records (e.g. Wildfire Clearing Hideout) are governed exclusively by
                // the unified hideouts catalog so they never leak as free "Account" cosmetics in M -> ACCOUNT.
                if (_hideoutRowByMtxHash.ContainsKey(hash)) continue;
                var c = new CosmeticEntry
                {
                    Index = _cosmetics.Count,
                    Hash = hash,
                    Name = e.GetProperty("name").GetString() ?? "",
                    Kind = e.GetProperty("kind").GetString() ?? "",
                    Set = e.TryGetProperty("set", out var st) ? st.GetString() ?? "" : "",
                    Source = e.TryGetProperty("source", out var src) && src.ValueKind == JsonValueKind.String ? src.GetString() : null,
                    Weight = e.TryGetProperty("weight", out var w) ? w.GetInt32() : 8,
                    Copies = e.TryGetProperty("copies", out var cp) ? cp.GetInt32() : 1,
                    Always = e.TryGetProperty("always", out var al) && al.GetBoolean(),
                    Value = e.TryGetProperty("value", out var v) ? v.GetInt32() : 0,
                };
                _cosmetics.Add(c);
                _byHash.TryAdd(c.Hash, c);
            }
            foreach (var h in root.GetProperty("hideouts").EnumerateArray())
            {
                var hideout = new HideoutEntry(
                    h.GetProperty("row").GetInt32(),
                    h.GetProperty("name").GetString() ?? "",
                    h.GetProperty("kind").GetString() ?? "",
                    h.GetProperty("source").GetString() ?? "",
                    h.GetProperty("weight").GetInt32(),
                    h.TryGetProperty("value", out var hv) ? hv.GetInt32() : 0);
                _hideouts.Add(hideout);
                _hideoutByRow[hideout.Row] = hideout;
            }
        }
        catch (Exception ex)
        {
            _log($"failed to parse {file}: {ex.Message}");
        }
    }

    void LoadOtherMods(string ownFolder)
    {
        string? parent = Path.GetDirectoryName(Path.GetFullPath(ownFolder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (parent is null || !Directory.Exists(parent)) return;
        var known = new HashSet<uint>();
        try { foreach (var r in Game.Mtx.Owned) known.Add(r.MtxTypeHash); } catch { }
        foreach (string dir in Directory.GetDirectories(parent).Order(StringComparer.OrdinalIgnoreCase))
        {
            string file = Path.Combine(dir, "cosmeticdrops.json");
            if (Path.GetFullPath(dir).Equals(Path.GetFullPath(ownFolder).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase) || !File.Exists(file))
                continue;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(file));
                foreach (var e in doc.RootElement.GetProperty("cosmetics").EnumerateArray())
                {
                    uint hash = e.GetProperty("hash").GetUInt32();
                    if (_byHash.ContainsKey(hash) || _hideoutRowByMtxHash.ContainsKey(hash)) continue;
                    if (known.Count > 0 && !known.Contains(hash)) continue;
                    var c = new CosmeticEntry
                    {
                        Index = _cosmetics.Count,
                        Hash = hash,
                        Name = e.GetProperty("name").GetString() ?? "",
                        Kind = e.TryGetProperty("kind", out var k) ? k.GetString() ?? "" : "",
                        Set = e.TryGetProperty("set", out var st) ? st.GetString() ?? "" : "",
                        Source = e.TryGetProperty("source", out var src) && src.ValueKind == JsonValueKind.String ? src.GetString() : null,
                        Weight = e.TryGetProperty("weight", out var w) ? w.GetInt32() : 8,
                        Copies = e.TryGetProperty("copies", out var cp) ? cp.GetInt32() : 1,
                        Always = e.TryGetProperty("always", out var al) && al.GetBoolean(),
                        Value = e.TryGetProperty("value", out var v) ? v.GetInt32() : 0,
                    };
                    _cosmetics.Add(c);
                    _byHash.TryAdd(c.Hash, c);
                }
            }
            catch (Exception ex) { _log($"{file}: not read: {ex.Message}"); }
        }
    }

    void LoadFreeUncatalogued()
    {
        _freeUncatalogued.Clear();
        _nonStackable.Clear();
        if (ClientTables.TableOrNull("MtxTypes") is { } table)
        {
            bool hasPerInstance = table.HasColumn("__col17");
            foreach (var row in table)
            {
                uint hash = row.UInt("HASH32");
                if (hash == 0) continue;
                if (hasPerInstance && row.BoolOrNull("__col17") == true)
                    _nonStackable.Add(hash);
                if (_byHash.ContainsKey(hash) || _hideoutRowByMtxHash.ContainsKey(hash)) continue;
                string name = row.TextOrNull("Name") ?? "";
                if (name.StartsWith("[DNT", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("[UNUSED", StringComparison.OrdinalIgnoreCase)) continue;
                string mid = row.TextOrNull("Id") ?? "";
                if (mid.StartsWith("Metadata/Items/Hideout/", StringComparison.OrdinalIgnoreCase)
                    || mid.StartsWith("Metadata/Items/HideoutNPCs/", StringComparison.OrdinalIgnoreCase)
                    || mid.StartsWith("Metadata/Items/HideoutInteractables/", StringComparison.OrdinalIgnoreCase)
                    || mid.StartsWith("Metadata/Items/MicrotransactionCurrency/", StringComparison.OrdinalIgnoreCase)
                    || mid.Equals("Metadata/Items/Account/HideoutMusicPlayer", StringComparison.OrdinalIgnoreCase))
                    _freeUncatalogued.Add(hash);
            }
        }
        if (ClientTables.TableOrNull("StatisticTrackingMicrotransactions") is { } trackers
            && ClientTables.TableOrNull("MtxTypeGameSpecific") is { } specific
            && trackers.HasColumn("MtxTypeGameSpecific"))
        {
            foreach (var row in trackers)
                if (row.IntOrNull("MtxTypeGameSpecific") is { } idx && specific.Row(idx) is { } gs)
                {
                    uint hash = gs.UInt("HASH32");
                    if (hash != 0) _nonStackable.Add(hash);
                }
        }
    }

    // ---- Catalog Helpers ----------------------------------------------------------------------

    public CosmeticSource? SourceById(string? id) =>
        string.IsNullOrWhiteSpace(id) ? null : _sources.FirstOrDefault(s => s.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public string? ResolveSource(string? source, CosmeticDropsConfig? cfg = null)
    {
        var c = cfg ?? Cfg;
        return source is not null && c.FallbackUnbuilt && SourceById(source) is { Fallback: { } fb } ? fb : source;
    }

    public string? SourceOf(CosmeticEntry c, CosmeticDropsConfig? cfg = null) => ResolveSource(c.Source, cfg);

    public static bool IsPet(CosmeticEntry c) => c.Kind.Equals("Pet", StringComparison.OrdinalIgnoreCase);

    public static bool IsUtilityCatalogItem(string? name, string? kind)
    {
        if (string.Equals(kind, "Consumable", StringComparison.OrdinalIgnoreCase))
            return true;
        if (!string.IsNullOrEmpty(name) &&
            (name.Contains("Upgrade Scroll", StringComparison.OrdinalIgnoreCase)
             || name.Contains("Convert Scroll", StringComparison.OrdinalIgnoreCase)
             || (name.Contains("Convert", StringComparison.OrdinalIgnoreCase) && name.Contains("Scroll", StringComparison.OrdinalIgnoreCase))))
            return true;
        return false;
    }

    public static bool IsUtilityCatalogEntry(CosmeticEntry c) => IsUtilityCatalogItem(c.Name, c.Kind);

    public bool Free(CosmeticEntry c, CosmeticDropsConfig? cfg = null)
    {
        var d = cfg ?? Cfg;
        return c.Always
            || (d.AlwaysOwned?.Contains(c.Name, StringComparer.OrdinalIgnoreCase) == true)
            || (d.AlwaysOwnedKinds?.Contains(c.Kind, StringComparer.OrdinalIgnoreCase) == true)
            || (!d.LockDecorations && c.Kind == "Hideout Item");
    }

    public bool Droppable(CosmeticEntry c, CosmeticDropsConfig? cfg = null)
    {
        var d = cfg ?? Cfg;
        return !Free(c, d)
            && (d.AllowMysteryBoxes || !c.Name.Contains("Mystery Box", StringComparison.OrdinalIgnoreCase))
            && (d.AllowUpgradeScrolls || !IsUpgradeScroll(c))
            && (d.AllowShopConsumables || !IsShopConsumable(c))
            && (d.AllowFireworks || !IsFirework(c))
            && (c.Kind != "Consumable" || d.ConsumableWeight > 0)
            && (c.Kind is not ("Social Frame" or "Portrait") || d.PortraitWeight > 0)
            && (d.AllowExpiredPets || !IsExpiredPet(c));
    }

    public bool Locked(HideoutEntry h, CosmeticDropsConfig? cfg = null)
    {
        var d = cfg ?? Cfg;
        return h.Kind == "bought" ? d.LockBoughtHideouts : d.LockFoundHideouts;
    }

    int CopiesOf(CosmeticEntry c, CosmeticDropsConfig d, AccountCosmeticSave? save = null) => c.Kind == "Account" ? 1
        : _nonStackable.Contains(c.Hash) ? Math.Clamp(d.CopiesNonStackable, 1, 127)
        : c.Kind == "Hideout Item"
            ? (save is not null && save.Cosmetics.Contains(c.Hash)
                ? Math.Clamp(Math.Max(save.Counts.GetValueOrDefault(c.Hash), d.DecorationsMin), 1, 127)
                : 1)
        : c.Always ? Math.Clamp(d.CopiesInvisible, 1, 127)
        : c.Kind == "Pet" ? Math.Clamp(d.CopiesPet, 1, 127)
        : c.Kind is "Weapon Effect" or "Weapon Added Effect" ? Math.Clamp(d.CopiesWeaponEffect, 1, 127)
        : Math.Clamp(Math.Max(d.CopiesDefault, c.Copies), 1, 127);

    static bool IsUpgradeScroll(CosmeticEntry c) => c.Kind == "Consumable" && c.Name.Contains("Scroll", StringComparison.OrdinalIgnoreCase);

    static bool IsShopConsumable(CosmeticEntry c)
    {
        if (c.Kind != "Consumable") return false;
        string n = c.Name;
        return n.Contains("Tencent", StringComparison.OrdinalIgnoreCase)
            || n.EndsWith(" Tab", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Tab Temporary", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Salvage", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Revive Coin", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Premium Message", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Passive Skill Refund", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Gift Wrapping", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Grandmaster Export", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Recover Cosmetic", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Bowl Box", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Soul Box", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsFirework(CosmeticEntry c) => c.Kind == "Consumable" && c.Name.Contains("Fireworks", StringComparison.OrdinalIgnoreCase);
    static bool IsExpiredPet(CosmeticEntry c) => c.Kind == "Pet" && c.Name.Contains("Expired", StringComparison.OrdinalIgnoreCase);

    // ---- Account Saves & Auto-Migration -------------------------------------------------------

    public static string SanitizeAccount(string account)
    {
        if (string.IsNullOrWhiteSpace(account)) return "_unknown";
        return string.Concat(account.Trim().Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '_'));
    }

    public static string AccountOf(Player player) =>
        !string.IsNullOrWhiteSpace(player.Character?.Account)
            ? player.Character!.Account!
            : Program.PlayerOf(player).Character;

    string SaveFile(string account) => Path.Combine(_savesFolder, SanitizeAccount(account) + ".json");
    string LegacySaveFile(string account) => Path.Combine(_legacySavesFolder, SanitizeAccount(account) + ".json");

    public AccountCosmeticSave SaveOf(Player player) => SaveOfAccount(AccountOf(player));

    // A guest lookup must neither register an account nor migrate a legacy file.
    internal AccountCosmeticSave ReadPortalCollection(string account)
    {
        if (account.Length == 0) return new();
        AccountCosmeticSave copy;
        if (_saves.TryGetValue(account, out var live))
        {
            lock (live)
                copy = new() { Cosmetics = [.. live.Cosmetics], Hideouts = [.. live.Hideouts] };
        }
        else
        {
            string file = SaveFile(account);
            if (!File.Exists(file)) file = LegacySaveFile(account);
            if (!File.Exists(file)) copy = new();
            else
            {
                var saved = JsonSerializer.Deserialize<AccountCosmeticSave>(File.ReadAllText(file), SaveJsonOptions)
                    ?? throw new InvalidDataException("Invalid collection");
                saved.Cosmetics ??= [];
                saved.Hideouts ??= [];
                copy = saved;
            }
        }
        foreach (int row in ReadCoreUnlockedHideoutRows(account))
            if (_hideoutByRow.ContainsKey(row))
                copy.Hideouts.Add(row);
        return copy;
    }

    public AccountCosmeticSave SaveOfAccount(string account)
    {
        string key = string.IsNullOrWhiteSpace(account) ? "_unknown" : account.Trim();
        if (_saves.TryGetValue(key, out var cached)) return cached;
        return _saves.GetOrAdd(key, acc =>
        {
            string file = SaveFile(acc);
            // Auto-migrate from legacy cosmeticdrops saves once if new save doesn't exist yet
            if (!File.Exists(file))
            {
                string legacy = LegacySaveFile(acc);
                if (File.Exists(legacy))
                {
                    try
                    {
                        Directory.CreateDirectory(_savesFolder);
                        File.Copy(legacy, file, overwrite: false);
                        _log($"[cosmetics] auto-migrated legacy save for account '{acc}' from cosmeticdrops");
                    }
                    catch (Exception ex)
                    {
                        _log($"[cosmetics] failed to migrate legacy save for '{acc}': {ex.Message}");
                    }
                }
            }

            try
            {
                if (File.Exists(file) && JsonSerializer.Deserialize<AccountCosmeticSave>(File.ReadAllText(file), SaveJsonOptions) is { } loaded)
                {
                    loaded.Cosmetics ??= [];
                    loaded.Hideouts ??= [];
                    loaded.Counts ??= [];
                    return loaded;
                }
            }
            catch (Exception ex)
            {
                _log($"[cosmetics] save for '{acc}' unreadable ({ex.Message}); starting empty");
            }
            return new AccountCosmeticSave();
        });
    }

    public void WriteAccount(string account, AccountCosmeticSave save)
    {
        lock (save) BalanceJsonFile.Write(SaveFile(account), save, SaveJsonOptions, _log);
    }

    internal int CachedAccounts => _saves.Count;

    public IReadOnlyList<string> ListSavedAccounts()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string dir in new[] { _savesFolder, _legacySavesFolder })
        {
            if (!Directory.Exists(dir)) continue;
            try
            {
                foreach (string file in Directory.GetFiles(dir, "*.json"))
                {
                    string name = Path.GetFileNameWithoutExtension(file);
                    if (!string.IsNullOrWhiteSpace(name)) set.Add(name);
                }
            }
            catch { }
        }
        foreach (string key in _saves.Keys)
            if (!string.IsNullOrWhiteSpace(key)) set.Add(key);
        return [.. set.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)];
    }

    public int CountOwnedPets(string account, AccountCosmeticSave? snapshot = null)
    {
        var save = snapshot ?? SaveOfAccount(account);
        lock (save)
        {
            if (save.OwnedPetCount is int cached) return cached;
            int count = 0;
            foreach (var hash in _petHashes)
                if (save.Cosmetics.Contains(hash)) count++;
            save.OwnedPetCount = count;
            return count;
        }
    }

    public int CountOwnedPets(Player player) => CountOwnedPets(AccountOf(player));

    public bool IsHideoutFree(HideoutEntry h, CosmeticDropsConfig? cfg = null)
    {
        var d = cfg ?? Cfg;
        // Only shop/MTX hideouts become free when LockBoughtHideouts is OFF.
        // Discoverable (non-MTX) hideouts always require in-game discovery or admin grant in core.
        return IsMtxHideoutRow(h.Row) && !d.LockBoughtHideouts;
    }

    public HashSet<int> ReadCoreUnlockedHideoutRows(string account)
    {
        var rows = new HashSet<int>();
        if (string.IsNullOrWhiteSpace(account)) return rows;
        try
        {
            foreach (var p in Program.InGame.Keys)
            {
                if (p.Closed || !string.Equals(p.Character?.Account, account, StringComparison.OrdinalIgnoreCase)) continue;
                foreach (string areaId in Game.AccountUnlockedHideouts(p))
                    if (_hideoutRowByArea.TryGetValue(areaId, out int row))
                        rows.Add(row);
                return rows;
            }
            if (!Saves.IsOpen) return rows;
            string? text = Saves.LoadStash(account)?.ModuleData?.GetValueOrDefault(CoreAccountHideoutKey);
            if (string.IsNullOrWhiteSpace(text)) return rows;
            var profile = JsonSerializer.Deserialize<Game.AccountHideoutProfile>(text);
            if (profile is null) return rows;
            if (profile.UnlockedAreas is not null)
            {
                foreach (string areaId in profile.UnlockedAreas)
                    if (!string.IsNullOrWhiteSpace(areaId) && _hideoutRowByArea.TryGetValue(areaId, out int row))
                        rows.Add(row);
            }
            else if (!string.IsNullOrWhiteSpace(profile.Area))
            {
                string fallback = HideoutCatalog.ByAreaId(profile.Area) is { } h && !HideoutCatalog.IsMtx(h.Row)
                    ? profile.Area
                    : HideoutCatalog.DefaultArea;
                if (_hideoutRowByArea.TryGetValue(fallback, out int row))
                    rows.Add(row);
            }
        }
        catch { }
        return rows;
    }

    public bool IsHideoutOwnedLocked(string account, HideoutEntry h, AccountCosmeticSave save, CosmeticDropsConfig? cfg = null, HashSet<int>? coreRows = null)
    {
        var d = cfg ?? Cfg;
        if (IsMtxHideoutRow(h.Row))
            return !d.LockBoughtHideouts || save.Hideouts.Contains(h.Row);
        return save.Hideouts.Contains(h.Row) || (coreRows ?? ReadCoreUnlockedHideoutRows(account)).Contains(h.Row);
    }

    bool IsMtxHideoutOwnedLocked(int row, AccountCosmeticSave save, CosmeticDropsConfig d) =>
        !d.Enabled || !d.LockBoughtHideouts || save.Hideouts.Contains(row);

    void SetCoreAccountHideoutUnlocked(string account, string areaId, bool unlocked)
    {
        if (string.IsNullOrWhiteSpace(account) || string.IsNullOrWhiteSpace(areaId)) return;
        try
        {
            if (unlocked)
            {
                foreach (var p in Program.InGame.Keys)
                {
                    if (!p.Closed && string.Equals(p.Character?.Account, account, StringComparison.OrdinalIgnoreCase))
                    {
                        Game.UnlockAccountHideout(p, areaId);
                        return;
                    }
                }
            }
            if (!Saves.IsOpen) return;
            Saves.Atomically(() =>
            {
                var stash = AccountStash.For(account, Program.Items);
                stash.ChangeModuleData(CoreAccountHideoutKey, text =>
                {
                    if (text is null)
                    {
                        if (!unlocked) return null;
                        var initial = new List<string>();
                        if (!string.Equals(areaId, HideoutCatalog.DefaultArea, StringComparison.OrdinalIgnoreCase))
                            initial.Add(HideoutCatalog.DefaultArea);
                        initial.Add(areaId);
                        return JsonSerializer.Serialize(new Game.AccountHideoutProfile(
                            HideoutCatalog.DefaultArea, account, [], [], UnlockedAreas: initial));
                    }
                    var profile = JsonSerializer.Deserialize<Game.AccountHideoutProfile>(text)
                        ?? new Game.AccountHideoutProfile(HideoutCatalog.DefaultArea, account, [], [], UnlockedAreas: []);
                    var list = profile.UnlockedAreas is null ? [] : new List<string>(profile.UnlockedAreas);
                    if (profile.UnlockedAreas is null && !string.IsNullOrWhiteSpace(profile.Area))
                    {
                        if (HideoutCatalog.ByAreaId(profile.Area) is { } cur && !HideoutCatalog.IsMtx(cur.Row))
                            list.Add(profile.Area);
                        else
                            list.Add(HideoutCatalog.DefaultArea);
                    }
                    if (unlocked)
                    {
                        if (list.Any(a => string.Equals(a, areaId, StringComparison.OrdinalIgnoreCase))) return text;
                        list.Add(areaId);
                    }
                    else
                    {
                        if (list.RemoveAll(a => string.Equals(a, areaId, StringComparison.OrdinalIgnoreCase)) == 0)
                            return text;
                    }
                    return JsonSerializer.Serialize(profile with { UnlockedAreas = list });
                });
            });
        }
        catch (Exception ex)
        {
            _log($"[cosmetics] core hideout sync failed for '{account}' ({areaId}): {ex.Message}");
        }
    }

    internal bool ReconcilePlayerHideouts(Player player, AccountCosmeticSave save)
    {
        string account = AccountOf(player);
        HashSet<string> coreAreas;
        try { coreAreas = Game.AccountUnlockedHideouts(player); }
        catch { return false; }

        bool saveChanged = false;
        List<string>? missingInCore = null;
        lock (save)
        {
            // Forward sync: non-MTX hideouts granted/dropped in Balance Studio must also be unlocked in Core so Helena lists & accepts them.
            foreach (int row in save.Hideouts)
            {
                if (IsMtxHideoutRow(row)) continue;
                if (AreaIdOfHideoutRow(row) is { Length: > 0 } areaId && !coreAreas.Contains(areaId))
                    (missingInCore ??= []).Add(areaId);
            }
            // Reverse sync: discoverable hideouts legitimately cleared in-game are always honored and reflected in Balance Studio.
            foreach (string areaId in coreAreas)
            {
                if (_hideoutRowByArea.TryGetValue(areaId, out int row) && _hideoutByRow.ContainsKey(row))
                {
                    if (save.Hideouts.Add(row))
                        saveChanged = true;
                }
            }
        }
        if (missingInCore is not null)
        {
            foreach (string areaId in missingInCore)
            {
                try { Game.UnlockAccountHideout(player, areaId); }
                catch { }
            }
        }
        if (saveChanged)
        {
            WriteAccount(account, save);
            AccountCollectionChanged?.Invoke(account);
        }
        return saveChanged || missingInCore is not null;
    }

    static bool IsDiscoverableHideoutArea(string? areaId) =>
        !string.IsNullOrWhiteSpace(areaId)
        && (HideoutCatalog.ClaimForSpawnArea(areaId) is not null
            || HideoutCatalog.ClaimForClaimArea(areaId) is not null
            || string.Equals(areaId, "2_11_lab", StringComparison.OrdinalIgnoreCase)
            || string.Equals(areaId, "MapWorldsShapersRealm", StringComparison.OrdinalIgnoreCase));

    async Task OnPlayerEnteredAsync(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        try
        {
            var save = SaveOf(player);
            bool changed = ReconcilePlayerHideouts(player, save);
            var watch = _hideoutWatch.GetOrCreateValue(player);
            watch.LastUnlockedCount = Game.AccountUnlockedHideouts(player).Count;
            watch.NextCheckAt = 0;
            if (changed)
                await SendPlayerHideoutListsAsync(player, "balance-studio: reconciled hideouts").ConfigureAwait(false);
        }
        catch { }
    }

    Func<Player, double, Task>? BindHideoutWatch(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0 || !IsDiscoverableHideoutArea(player.Layout?.Id))
            return null;
        var watch = _hideoutWatch.GetOrCreateValue(player);
        try { watch.LastUnlockedCount = Game.AccountUnlockedHideouts(player).Count; }
        catch { watch.LastUnlockedCount = -1; }
        watch.NextCheckAt = 0;
        return async (p, now) =>
        {
            if (Volatile.Read(ref _disposed) != 0 || p.Closed || p.LeavingArea || !p.Connection.PlayerSent) return;
            if (now < watch.NextCheckAt) return;
            watch.NextCheckAt = now + 1.0;
            int currentCount;
            try { currentCount = Game.AccountUnlockedHideouts(p).Count; }
            catch { return; }
            if (watch.LastUnlockedCount >= 0 && currentCount <= watch.LastUnlockedCount) return;
            watch.LastUnlockedCount = currentCount;
            var save = SaveOf(p);
            ReconcilePlayerHideouts(p, save);
            // Core's UnlockHideoutForPlayer sends 0x01f6 only; push 0x01f5 so Helena immediately displays the newly unlocked hideout.
            await SendPlayerHideoutListsAsync(p, "balance-studio: hideout discovered").ConfigureAwait(false);
        };
    }

    async Task SendPlayerHideoutListsAsync(Player player, string reason, uint? upsertMtxHash = null, bool noticeInGame = false)
    {
        if (player.Closed || player.LeavingArea || !player.Connection.PlayerSent) return;
        byte[] selectable = GameEvents.HideoutsOwnedBy(player, Game.AccountSelectableHideoutRows(player));
        await Program.Send(player, InstanceMicrotransactions.Hideouts(selectable), reason).ConfigureAwait(false);
        int[] campaign = Game.AccountCampaignHideoutRows(player);
        await Program.Send(player, InstanceMicrotransactions.HideoutUnlocks(campaign), reason).ConfigureAwait(false);
        if (upsertMtxHash is uint hash && hash != 0 && Game.Mtx.ByHash(hash) is { } rec)
            await Program.Send(player, InstanceMicrotransactions.RecordUpsert(rec, false, false, noticeInGame), reason).ConfigureAwait(false);
    }

    internal void PushHideoutsToOnlineAccount(string account, uint? upsertMtxHash = null, bool noticeInGame = false)
    {
        if (string.IsNullOrWhiteSpace(account)) return;
        foreach (var player in Program.InGame.Keys)
        {
            if (player.Closed || player.LeavingArea || !player.Connection.PlayerSent) continue;
            if (!string.Equals(AccountOf(player), account, StringComparison.OrdinalIgnoreCase)) continue;
            var frames = player.Frames;
            if (frames is null || !frames.Running) continue;
            var target = player;
            _ = frames.Run(async () =>
            {
                if (Volatile.Read(ref _disposed) != 0 || target.Closed || target.LeavingArea || !target.Connection.PlayerSent
                    || !ReferenceEquals(frames, target.Frames) || frames.Area is not { Owned: true }) return;
                await SendPlayerHideoutListsAsync(target, "balance-studio: hideouts updated", upsertMtxHash, noticeInGame).ConfigureAwait(false);
            });
        }
    }

    public (int OwnedCosmetics, int TotalCosmetics, int OwnedHideouts, int TotalHideouts, int OwnedPets, int TotalPets) GetAccountStats(string account, AccountCosmeticSave? snapshot = null)
    {
        var d = Cfg;
        var save = snapshot ?? SaveOfAccount(account);
        var coreRows = ReadCoreUnlockedHideoutRows(account);
        lock (save)
        {
            int totalC = 0, ownedC = 0, totalP = 0, ownedP = 0;
            foreach (var c in _cosmetics)
            {
                if (IsPet(c) && !IsExpiredPet(c))
                {
                    totalP++;
                    if (save.Cosmetics.Contains(c.Hash) || Free(c, d)) ownedP++;
                }
                if (!Free(c, d))
                {
                    totalC++;
                    if (save.Cosmetics.Contains(c.Hash)) ownedC++;
                }
            }
            int totalH = _hideouts.Count(h => !IsHideoutFree(h, d));
            int ownedH = _hideouts.Count(h => !IsHideoutFree(h, d) && IsHideoutOwnedLocked(account, h, save, d, coreRows));
            return (ownedC, totalC, ownedH, totalH, ownedP, totalP);
        }
    }

    // ---- Ownership Hooks ----------------------------------------------------------------------

    internal IReadOnlyList<InstanceMicrotransactions.Record> OwnedCosmetics(Player player, IReadOnlyList<InstanceMicrotransactions.Record> all)
    {
        var d = Cfg;
        if (!d.Enabled || _cosmetics.Count == 0 || !player.HasClient) return all;

        var save = SaveOf(player);
        var owned = new List<InstanceMicrotransactions.Record>(all.Count);
        lock (save)
        {
            foreach (var r in all)
            {
                if (r.Id >= LocalShopIds && r.Id < GameEvents.ModCosmeticIds)
                {
                    if (d.KeepShopGrants) owned.Add(r);
                    continue;
                }
                // All shop/MTX hideouts (including the 11 Account-category ones like Wildfire Clearing Hideout)
                // follow the exact same ownership rule as Helena so M -> ACCOUNT never shows phantom locked hideouts.
                if (_hideoutRowByMtxHash.TryGetValue(r.MtxTypeHash, out int hideoutRow))
                {
                    if (IsMtxHideoutOwnedLocked(hideoutRow, save, d))
                        owned.Add(r);
                    continue;
                }
                if (!_byHash.TryGetValue(r.MtxTypeHash, out var c))
                {
                    if (_freeUncatalogued.Contains(r.MtxTypeHash)) owned.Add(r);
                    continue;
                }
                if (!Free(c, d) && !save.Cosmetics.Contains(c.Hash)) continue;
                owned.Add(r);
                int copies = CopiesOf(c, d, save);
                for (int k = 1; k < copies; k++)
                    owned.Add(r with { Id = CopyId(c, k) });
            }
        }
        return owned;
    }

    static uint CopyId(CosmeticEntry c, int k) => GameEvents.ModCosmeticIds + (uint)c.Index * 128 + (uint)k;

    internal IReadOnlyList<byte> OwnedHideouts(Player player, IReadOnlyList<byte> rows)
    {
        var d = Cfg;
        if (!d.Enabled) return rows;
        var save = SaveOf(player);
        ReconcilePlayerHideouts(player, save);

        var result = new List<byte>(rows.Count + 4);
        var seen = new HashSet<byte>();
        lock (save)
        {
            foreach (byte r in rows)
            {
                if (IsMtxHideoutRow(r))
                {
                    if (!IsMtxHideoutOwnedLocked(r, save, d)) continue;
                }
                // Non-MTX rows in `rows` were already unlocked in Core (acts/maps/admin grant) — never eat them.
                if (seen.Add(r)) result.Add(r);
            }
            // If a non-MTX hideout in save.Hideouts was just reconciled into Core on this first call,
            // include it immediately so Helena displays it without waiting for a second request.
            if (Game.HasUnlockedAnyHideout(player))
            {
                foreach (int r in save.Hideouts)
                {
                    if (r is < 0 or > byte.MaxValue || IsMtxHideoutRow(r)) continue;
                    byte b = (byte)r;
                    if (seen.Add(b)) result.Add(b);
                }
            }
        }
        result.Sort();
        return result;
    }

    // ---- Live Unlocking -----------------------------------------------------------------------

    public async Task UnlockCosmeticAsync(Player player, CosmeticEntry c, string how)
    {
        var d = Cfg;
        string account = AccountOf(player);
        var save = SaveOfAccount(account);
        bool fresh, decoration = c.Kind == "Hideout Item", stackableDecoration = decoration && !_nonStackable.Contains(c.Hash);
        int had, now, gained = 0;
        lock (save)
        {
            fresh = save.Cosmetics.Add(c.Hash);
            if (fresh && _petHashes.Contains(c.Hash)) save.OwnedPetCount++;
            had = fresh ? 0 : CopiesOf(c, d, save);
            if (stackableDecoration)
            {
                int lo = Math.Clamp(d.DecorationsMin, 1, 127), hi = Math.Clamp(Math.Max(d.DecorationsMax, d.DecorationsMin), 1, 127);
                gained = Random.Shared.Next(lo, hi + 1);
                save.Counts[c.Hash] = Math.Min(127, save.Counts.GetValueOrDefault(c.Hash) + gained);
            }
            now = CopiesOf(c, d, save);
        }
        if (fresh || stackableDecoration)
        {
            WriteAccount(account, save);
            AccountCollectionChanged?.Invoke(account);
        }
        if (Game.Mtx.ByHash(c.Hash) is { } record)
        {
            if (fresh)
                await Program.Send(player, InstanceMicrotransactions.RecordUpsert(record, false, false, d.NoticeInGame), $"balance-studio: unlocked {c.Name}");
            for (int k = Math.Max(1, had); k < now; k++)
                await Program.Send(player, InstanceMicrotransactions.RecordUpsert(record with { Id = CopyId(c, k) }, false, false, false), $"balance-studio: copy {k} of {c.Name}");
        }
        string title = stackableDecoration
            ? $"Decoration{(gained == 1 ? "" : "s")}: {c.Name} x{gained}{(now > gained ? $" ({now} total)" : "")}"
            : fresh
                ? $"Cosmetic unlocked: {c.Name}{(now > 1 ? $" (x{now})" : "")}"
                : $"Already owned: {c.Name}";
        if (fresh)
        {
            try
            {
                string src = how.Contains("strongbox", StringComparison.OrdinalIgnoreCase) ? "strongbox" : "monster";
                CosmeticDropped?.Invoke(player, c.Name, c.Kind, src, how);
            }
            catch { }
        }
        if (d.NoticeChat)
        {
            string extra = "";
            if (IsPet(c))
            {
                int ownedPets = CountOwnedPets(account);
                string? srcLabel = SourceById(SourceOf(c, d))?.Label;
                extra = " " + PetAutoLootEngine.BuildPetUnlockChatSuffix(c, _state.Current.Cosmetics.Pets, ownedPets, srcLabel);
            }
            await Program.PlayerOf(player).Tell($"* {title} ({c.Kind} - {how}){extra}");
        }
    }

    public async Task UnlockHideoutAsync(Player player, HideoutEntry h, string how)
    {
        var d = Cfg;
        string account = AccountOf(player);
        var save = SaveOfAccount(account);
        bool fresh;
        lock (save) fresh = save.Hideouts.Add(h.Row);
        if (fresh)
        {
            WriteAccount(account, save);
            AccountCollectionChanged?.Invoke(account);
        }
        if (!IsMtxHideoutRow(h.Row) && AreaIdOfHideoutRow(h.Row) is { Length: > 0 } areaId)
        {
            if (player.Connection.PlayerSent && !player.Closed && !player.LeavingArea)
                await Game.UnlockHideoutForPlayer(player, areaId, $"balance-studio: {how}").ConfigureAwait(false);
            else
                Game.UnlockAccountHideout(player, areaId);
        }
        uint? mtxHash = _hideoutMtxHashByRow.TryGetValue(h.Row, out uint mh) ? mh : null;
        await SendPlayerHideoutListsAsync(player, $"balance-studio: unlocked {h.Name}", mtxHash, d.NoticeInGame).ConfigureAwait(false);
        if (fresh)
        {
            try
            {
                string src = how.Contains("strongbox", StringComparison.OrdinalIgnoreCase) ? "strongbox" : "monster";
                CosmeticDropped?.Invoke(player, h.Name, "Hideout", src, how);
            }
            catch { }
        }
        if (d.NoticeChat)
            await Program.PlayerOf(player).Tell($"* {(fresh ? $"Hideout unlocked: {h.Name}" : $"Already owned: {h.Name}")} (Hideout - {how})");
    }

    public async Task UnlockCodeAsync(Player player, int code, string how)
    {
        try
        {
            if (code >= HideoutCode && _hideoutByRow.TryGetValue(code - HideoutCode, out var h))
                await UnlockHideoutAsync(player, h, how);
            else if (code > 0 && code <= _cosmetics.Count)
                await UnlockCosmeticAsync(player, _cosmetics[code - 1], how);
        }
        catch (Exception ex)
        {
            _log($"[cosmetics] unlock failed: {ex.Message}");
        }
    }

    // ---- Admin Account Mutations (Web UI + Chat) ----------------------------------------------

    public bool AdminGrantCosmetic(string account, uint hash) =>
        _byHash.TryGetValue(hash, out var entry) && GrantCollection(account, [entry]);

    // A challenge can contain several cosmetics. Retrying it must not multiply decorations.
    internal bool GrantCollection(string account, IReadOnlyList<CosmeticEntry> entries)
    {
        var save = SaveOfAccount(account);
        lock (save)
        {
            var next = new AccountCosmeticSave
            {
                Cosmetics = [.. save.Cosmetics],
                Counts = new(save.Counts),
                Hideouts = save.Hideouts,
            };
            foreach (var c in entries)
            {
                next.Cosmetics.Add(c.Hash);
                if (c.Kind == "Hideout Item" && !_nonStackable.Contains(c.Hash))
                    next.Counts[c.Hash] = Math.Max(next.Counts.GetValueOrDefault(c.Hash), Math.Clamp(Cfg.DecorationsMin, 1, 127));
            }
            try { BalanceJsonFile.Write(SaveFile(account), next, SaveJsonOptions, _log); }
            catch (BalanceSaveException) { return false; }
            save.Cosmetics = next.Cosmetics;
            save.OwnedPetCount = null;
            save.Counts = next.Counts;
        }
        AccountCollectionChanged?.Invoke(account);
        return true;
    }

    internal async Task NotifyCollectionAsync(Player? player, IReadOnlyList<CosmeticEntry> entries)
    {
        var cfg = Cfg;
        if (entries.Count == 0 || !cfg.Enabled || player is null || player.Closed || !player.Connection.PlayerSent) return;
        try
        {
            var save = SaveOf(player);
            foreach (var c in entries)
            {
                if (Game.Mtx.ByHash(c.Hash) is not { } record) continue;
                int count;
                lock (save) count = CopiesOf(c, cfg, save);
                await Program.Send(player, InstanceMicrotransactions.RecordUpsert(record, false, false, cfg.NoticeInGame), $"balance-studio: {c.Name}");
                for (int k = 1; k < count; k++)
                    await Program.Send(player, InstanceMicrotransactions.RecordUpsert(record with { Id = CopyId(c, k) }, false, false, false), $"balance-studio: {c.Name} copy {k}");
            }
        }
        catch (Exception ex) { _log($"[cosmetics] notification failed: {ex.Message}"); }
    }

    public bool AdminRevokeCosmetic(string account, uint hash)
    {
        var save = SaveOfAccount(account);
        bool removed;
        lock (save)
        {
            removed = save.Cosmetics.Remove(hash);
            if (removed && _petHashes.Contains(hash)) save.OwnedPetCount--;
            save.Counts.Remove(hash);
        }
        if (removed)
        {
            WriteAccount(account, save);
            AccountCollectionChanged?.Invoke(account);
        }
        return removed;
    }

    public bool AdminGrantHideout(string account, int row)
    {
        if (!_hideoutByRow.ContainsKey(row)) return false;
        var save = SaveOfAccount(account);
        lock (save) save.Hideouts.Add(row);
        WriteAccount(account, save);
        if (!IsMtxHideoutRow(row) && AreaIdOfHideoutRow(row) is { Length: > 0 } areaId)
            SetCoreAccountHideoutUnlocked(account, areaId, unlocked: true);
        uint? mtxHash = _hideoutMtxHashByRow.TryGetValue(row, out uint mh) ? mh : null;
        PushHideoutsToOnlineAccount(account, mtxHash, noticeInGame: Cfg.NoticeInGame);
        AccountCollectionChanged?.Invoke(account);
        return true;
    }

    public bool AdminRevokeHideout(string account, int row)
    {
        var save = SaveOfAccount(account);
        bool removed;
        lock (save) removed = save.Hideouts.Remove(row);
        bool coreRevoked = false;
        if (!IsMtxHideoutRow(row) && AreaIdOfHideoutRow(row) is { Length: > 0 } areaId
            && !string.Equals(areaId, HideoutCatalog.DefaultArea, StringComparison.OrdinalIgnoreCase))
        {
            coreRevoked = ReadCoreUnlockedHideoutRows(account).Contains(row);
            if (coreRevoked)
                SetCoreAccountHideoutUnlocked(account, areaId, unlocked: false);
        }
        if (removed || coreRevoked)
        {
            if (removed) WriteAccount(account, save);
            PushHideoutsToOnlineAccount(account);
            AccountCollectionChanged?.Invoke(account);
        }
        return removed || coreRevoked;
    }

    public void AdminGrantAll(string account)
    {
        var save = SaveOfAccount(account);
        lock (save)
        {
            foreach (var c in _cosmetics) save.Cosmetics.Add(c.Hash);
            save.OwnedPetCount = _petHashes.Count;
            foreach (var h in _hideouts) save.Hideouts.Add(h.Row);
        }
        WriteAccount(account, save);
        foreach (var h in _hideouts)
            if (!IsMtxHideoutRow(h.Row) && AreaIdOfHideoutRow(h.Row) is { Length: > 0 } areaId)
                SetCoreAccountHideoutUnlocked(account, areaId, unlocked: true);
        PushHideoutsToOnlineAccount(account);
        AccountCollectionChanged?.Invoke(account);
    }

    public void AdminResetAccount(string account)
    {
        var save = SaveOfAccount(account);
        lock (save)
        {
            save.Cosmetics.Clear();
            save.OwnedPetCount = 0;
            save.Hideouts.Clear();
            save.Counts.Clear();
        }
        WriteAccount(account, save);
        foreach (var h in _hideouts)
            if (!IsMtxHideoutRow(h.Row) && AreaIdOfHideoutRow(h.Row) is { Length: > 0 } areaId
                && !string.Equals(areaId, HideoutCatalog.DefaultArea, StringComparison.OrdinalIgnoreCase))
                SetCoreAccountHideoutUnlocked(account, areaId, unlocked: false);
        PushHideoutsToOnlineAccount(account);
        AccountCollectionChanged?.Invoke(account);
    }

    // ---- Drop Hooks ---------------------------------------------------------------------------

    string AreaId(Player player) => Game.MapRunOf(player)?.Area.Id ?? player.Layout.Id;
    string AreaName(Player player) => Game.MapRunOf(player)?.Area.Name ?? _areaNames.GetValueOrDefault(player.Layout.Id, player.Layout.Id);

    static bool IsPinnacleVariety(string variety)
    {
        for (int i = 0; i < PinnacleBossMarkers.Length; i++)
            if (variety.Contains(PinnacleBossMarkers[i], StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    bool IsUberEncounter(Player player, MonsterInfo monster)
    {
        if (monster.Rarity != MonsterRarity.Unique) return false;
        string areaId = AreaId(player);
        return IsPinnacleVariety(monster.VarietyId)
            && (monster.Level >= 85 || string.Equals(areaId, "MapAtziri2", StringComparison.Ordinal));
    }

    List<(CosmeticSource Source, double OneIn)> SourcesFor(Player player, MonsterInfo monster, CosmeticDropsConfig d, bool mapBoss)
    {
        var found = new List<(CosmeticSource, double)>();
        string variety = monster.VarietyId, areaId = AreaId(player), areaName = AreaName(player);
        bool inMap = Game.MapRunOf(player) is { Atlas: true };
        bool unique = monster.Rarity == MonsterRarity.Unique;
        bool uber = IsUberEncounter(player, monster);
        bool pinnacle = unique && IsPinnacleVariety(variety);

        double ByRarity() => monster.Rarity switch
        {
            MonsterRarity.Unique => uber ? d.TargetUberBoss : pinnacle ? d.TargetPinnacle : mapBoss ? d.TargetMapBoss : d.TargetUnique,
            MonsterRarity.Rare => d.TargetRare,
            MonsterRarity.Magic => d.TargetMagic,
            _ => d.TargetNormal,
        };

        bool tileset = false;
        foreach (var s in _sources)
        {
            double oneIn = s.Kind switch
            {
                "boss" when unique && s.Match.Any(m => variety.Contains(m, StringComparison.OrdinalIgnoreCase)) => uber ? d.TargetUberBoss : d.TargetPinnacle,
                "monster" when s.Match.Any(m => variety.Contains(m, StringComparison.OrdinalIgnoreCase)) => ByRarity() / Math.Max(0.05, d.LeagueMonsterMultiplier),
                "area" when s.Match.Any(m => areaId.Contains(m, StringComparison.OrdinalIgnoreCase) || areaName.Contains(m, StringComparison.OrdinalIgnoreCase)) => ByRarity(),
                "mapboss" when mapBoss => d.TargetMapBoss,
                _ => 0,
            };
            if (oneIn <= 0) continue;
            if (s.Kind == "area" && s.Id != "delve") tileset = true;
            found.Add((s, oneIn));
        }

        if (!tileset && inMap && d.TilesetForOtherMaps)
        {
            var tilesets = _sources.Where(s => s.Kind == "area" && s.Id != "delve").ToList();
            if (tilesets.Count > 0)
            {
                var s = tilesets[(int)(StableHash(areaId) % (uint)tilesets.Count)];
                double r = ByRarity();
                if (r > 0) found.Add((s, r));
            }
        }
        return [.. found.Where(f => !double.IsInfinity(f.Item2) && f.Item2 > 0)];
    }

    static uint StableHash(string s)
    {
        uint h = 2166136261;
        foreach (char ch in s) h = (h ^ ch) * 16777619;
        return h;
    }

    readonly record struct Choice(int Code, int Weight, int Priced, uint Hash, bool Decoration);
    sealed class DropPool
    {
        public readonly List<Choice> All = [], Pets = [];
        public void Add(Choice entry, bool pet)
        {
            All.Add(entry);
            if (pet) Pets.Add(entry);
        }
    }

    sealed class DropIndex(CosmeticDropsConfig config)
    {
        public readonly CosmeticDropsConfig Config = config;
        public readonly DropPool Global = new();
        public readonly Dictionary<string, DropPool> Sources = new(StringComparer.Ordinal);

        public void Add(string? source, Choice entry, bool pet)
        {
            Global.Add(entry, pet);
            if (source is null) return;
            if (!Sources.TryGetValue(source, out var pool)) Sources[source] = pool = new();
            pool.Add(entry, pet);
        }
    }

    DropIndex BuildIndex(CosmeticDropsConfig d)
    {
        var index = new DropIndex(d);
        foreach (var c in _cosmetics)
            if (Droppable(c, d))
                index.Add(SourceOf(c, d), new(c.Index + 1, Weigh(c.Weight, c.Value, false, c.Kind, d),
                    Weigh(c.Weight, c.Value, true, c.Kind, d), c.Hash, c.Kind == "Hideout Item"), IsPet(c));
        foreach (var h in _hideouts)
            if (Locked(h, d))
                index.Add(ResolveSource(h.Source, d), new(HideoutCode + h.Row, Weigh(h.Weight, h.Value, false, null, d),
                    Weigh(h.Weight, h.Value, true, null, d), 0, false), false);
        return index;
    }

    public int PickFrom(Player player, string? source, bool onlyNew, Random rng, bool hideouts = true, bool priced = false, bool petsOnly = false)
    {
        var d = Cfg;
        var index = _index;
        if (!ReferenceEquals(index.Config, d))
        {
            lock (_poolGate)
            {
                d = Cfg;
                if (!ReferenceEquals(_index.Config, d)) _index = BuildIndex(d);
                index = _index;
            }
        }
        var pool = source is null ? index.Global : index.Sources.GetValueOrDefault(source);
        if (pool is null) return 0;
        var entries = petsOnly ? pool.Pets : pool.All;
        var save = SaveOf(player);
        var coreRows = ReadCoreUnlockedHideoutRows(AccountOf(player));
        int cap = d.DecorationsMin >= 100 ? Math.Min(127, d.DecorationsMin) : 127;
        int Weight(Choice c)
        {
            if (c.Code >= HideoutCode)
            {
                int row = c.Code - HideoutCode;
                if (!hideouts || (onlyNew && (save.Hideouts.Contains(row) || (!IsMtxHideoutRow(row) && coreRows.Contains(row))))) return 0;
            }
            else if (onlyNew && save.Cosmetics.Contains(c.Hash)
                && (!c.Decoration || Math.Max(save.Counts.GetValueOrDefault(c.Hash), d.DecorationsMin) >= cap))
                return 0;
            return priced ? c.Priced : c.Weight;
        }

        // Preserve catalog order and one RNG draw, without materializing an account-specific pool.
        lock (save)
        {
            long total = 0;
            foreach (var entry in entries) total += Weight(entry);
            if (total == 0) return 0;
            long at = rng.NextInt64(total);
            foreach (var entry in entries)
                if ((at -= Weight(entry)) < 0) return entry.Code;
        }
        return 0;
    }

    static int Weigh(int weight, int value, bool priced, string? kind, CosmeticDropsConfig d)
    {
        double kindMult = kind switch
        {
            "Consumable" => Math.Max(0, d.ConsumableWeight),
            "Social Frame" or "Portrait" => Math.Max(0, d.PortraitWeight),
            _ => 1.0,
        };
        if (kindMult <= 0) return 0;
        double w = Math.Max(1, weight) * 100.0 * kindMult;
        if (priced && d.PriceWeights)
        {
            int effectiveValue = value > 0 ? value : 150;
            w *= Math.Pow(100.0 / (100.0 + effectiveValue), Math.Max(0, d.PriceStrength));
        }
        return Math.Max(1, (int)Math.Round(w));
    }

    internal static void OnConfirmedDrop(DropRoll roll, Action<DropRoll> award)
    {
        if (roll.Cancel) return;
        // Other subscribers can still cancel the roll after our Drops handler returns.
        roll.OnAward(() => { if (!roll.Cancel) award(roll); });
    }

    internal static bool IsMapBoss(DropRoll roll) =>
        roll.Monster.Rarity == MonsterRarity.Unique && AtlasKeystoneMechanics.IsMapBoss(roll.Player, roll.Monster);

    void OnDrops(DropRoll roll)
    {
        if (Cfg.Enabled && _cosmetics.Count != 0) OnConfirmedDrop(roll, AwardCosmetics);
    }

    void AwardCosmetics(DropRoll roll)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        bool mapBoss = IsMapBoss(roll);
        var d = Cfg;
        if (!d.Enabled || _cosmetics.Count == 0) return;

        var player = roll.Player;
        var rng = Random.Shared;
        double quantity = d.ScaleWithIiq ? Math.Max(0, roll.Quantity) : 1.0;
        bool targeting = d.Mode is "hybrid" or "target";
        bool boxes = d.Mode is "hybrid" or "box";

        if (targeting)
        {
            foreach (var (source, oneIn) in SourcesFor(player, roll.Monster, d, mapBoss))
            {
                if (oneIn <= 0 || rng.NextDouble() * oneIn >= quantity) continue;
                int code = PickFrom(player, source.Id, d.TargetOnlyNew, rng);
                if (code != 0)
                    _ = Task.Run(() => UnlockCodeAsync(player, code, $"from {source.Label}"));
            }
        }

        if (boxes)
        {
            bool uber = IsUberEncounter(player, roll.Monster);
            bool pinnacle = roll.Monster.Rarity == MonsterRarity.Unique && IsPinnacleVariety(roll.Monster.VarietyId);
            int oneIn = roll.Monster.Rarity switch
            {
                MonsterRarity.Unique => uber ? d.BoxUberBoss : pinnacle ? d.BoxPinnacle : mapBoss ? d.BoxMapBoss : d.BoxUnique,
                MonsterRarity.Rare => d.BoxRare,
                MonsterRarity.Magic => d.BoxMagic,
                _ => d.BoxNormal,
            };
            if (oneIn > 0 && rng.NextDouble() * oneIn < quantity)
            {
                int code = PickFrom(player, null, d.BoxOnlyNew, rng, hideouts: d.BoxIncludeHideouts, priced: true);
                if (code != 0)
                    _ = Task.Run(() => UnlockCodeAsync(player, code, $"from {roll.Monster.Name}"));
            }
        }

        // First-Pet Boost: help new accounts get their first pet(s) quickly for auto-loot synergy
        var fpb = d.FirstPetBoost;
        if (fpb is { Enabled: true, TargetPetCount: > 0 } && quantity > 0)
        {
            int petOneIn = roll.Monster.Rarity switch
            {
                MonsterRarity.Unique => fpb.BossChanceOneIn,
                MonsterRarity.Rare => fpb.RareChanceOneIn,
                _ => 0,
            };
            if (petOneIn > 0 && CountOwnedPets(player) < fpb.TargetPetCount && rng.NextDouble() * petOneIn < quantity)
            {
                int code = PickFrom(player, null, onlyNew: true, rng, hideouts: false, priced: true, petsOnly: true);
                if (code != 0)
                    _ = Task.Run(() => UnlockCodeAsync(player, code, $"First-Pet Boost from {roll.Monster.Name}"));
            }
        }
    }

    void OnChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        var d = Cfg;
        if (!d.Enabled || !kind.EndsWith("strongbox", StringComparison.OrdinalIgnoreCase)) return;
        var rng = Random.Shared;
        bool targeting = d.Mode is "hybrid" or "target";
        bool boxes = d.Mode is "hybrid" or "box";

        if (targeting && d.TargetStrongbox > 0 && rng.Next(d.TargetStrongbox) == 0)
        {
            int code = PickFrom(player, "strongboxes", d.TargetOnlyNew, rng);
            if (code == 0) code = PickFrom(player, TilesetHere(player), d.TargetOnlyNew, rng);
            if (code != 0) _ = Task.Run(() => UnlockCodeAsync(player, code, "from a strongbox"));
        }

        if (boxes && d.BoxStrongbox > 0 && rng.Next(d.BoxStrongbox) == 0)
        {
            int code = PickFrom(player, null, d.BoxOnlyNew, rng, hideouts: d.BoxIncludeHideouts, priced: true);
            if (code != 0) _ = Task.Run(() => UnlockCodeAsync(player, code, "from a strongbox"));
        }

        var fpb = d.FirstPetBoost;
        if (fpb is { Enabled: true, StrongboxChanceOneIn: > 0 } && CountOwnedPets(player) < fpb.TargetPetCount)
        {
            if (rng.Next(fpb.StrongboxChanceOneIn) == 0)
            {
                int code = PickFrom(player, null, onlyNew: true, rng, hideouts: false, priced: true, petsOnly: true);
                if (code != 0) _ = Task.Run(() => UnlockCodeAsync(player, code, "First-Pet Boost from a strongbox"));
            }
        }
    }

    public string? TilesetHere(Player player)
    {
        string areaId = AreaId(player), areaName = AreaName(player);
        return _sources.FirstOrDefault(s => s.Kind == "area" && s.Id != "delve"
            && s.Match.Any(m => areaId.Contains(m, StringComparison.OrdinalIgnoreCase) || areaName.Contains(m, StringComparison.OrdinalIgnoreCase)))?.Id;
    }

    public int FindByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return 0;
        var c = _cosmetics.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?? _cosmetics.FirstOrDefault(x => x.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
        if (c is not null) return c.Index + 1;
        var h = _hideouts.FirstOrDefault(x => x.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
        return h is null ? 0 : HideoutCode + h.Row;
    }

    public string NameOfCode(int code) => code >= HideoutCode
        ? _hideoutByRow.TryGetValue(code - HideoutCode, out var h) ? h.Name + " (hideout)" : "hideout"
        : code > 0 && code <= _cosmetics.Count ? _cosmetics[code - 1].Name : "cosmetic";

    // ---- Patch Notes --------------------------------------------------------------------------

    public static void AppendPatchNotes(List<string> lines, BalanceSnapshot snap, bool ru)
    {
        var cfg = snap.Cosmetics;
        if (!cfg.AnyActive) return;

        lines.Add("");
        lines.Add(ru ? "=== Косметика и питомцы ===" : "=== Cosmetics & Pets ===");
        var d = cfg.Drops;
        if (d.Enabled)
        {
            lines.Add(ru
                ? $"• Прогрессия косметики: ВКЛ (режим: {d.Mode}, Убер 1/{d.TargetUberBoss}, Пиннакл 1/{d.TargetPinnacle}, Босс карты 1/{d.TargetMapBoss}, Редкий 1/{d.TargetRare}, Ларец 1/{d.TargetStrongbox})"
                : $"• Cosmetic Drops: ON (mode: {d.Mode}, Uber 1/{d.TargetUberBoss}, Pinnacle 1/{d.TargetPinnacle}, Map Boss 1/{d.TargetMapBoss}, Rare 1/{d.TargetRare}, Strongbox 1/{d.TargetStrongbox})");
            if (d.FirstPetBoost.Enabled)
            {
                lines.Add(ru
                    ? $"  – Буст первого питомца: до {d.FirstPetBoost.TargetPetCount} пет(ов) (Боссы 1/{d.FirstPetBoost.BossChanceOneIn}, Редкие 1/{d.FirstPetBoost.RareChanceOneIn}, Ларцы 1/{d.FirstPetBoost.StrongboxChanceOneIn})"
                    : $"  – First-Pet Boost: up to {d.FirstPetBoost.TargetPetCount} pet(s) (Bosses 1/{d.FirstPetBoost.BossChanceOneIn}, Rares 1/{d.FirstPetBoost.RareChanceOneIn}, Strongboxes 1/{d.FirstPetBoost.StrongboxChanceOneIn})");
            }
        }
        var p = cfg.Pets;
        if (p.Enabled)
        {
            string progLabel = p.ProgressionMode == "free"
                ? (ru ? "Свободный режим" : "Free mode")
                : (ru ? "Прогрессия по тирам 0..4" : "Tiered progression 0..4");
            string modeLabel = p.PickupMode == "instant"
                ? (ru ? "Мгновенный подбор" : "Instant pickup")
                : (ru ? "Питомец подбегает" : "Pet walks to item");
            lines.Add(ru
                ? $"• Автосбор питомцем: ВКЛ ({progLabel}, {modeLabel}, 2 слота: {(p.ParallelDualPets ? "параллельно" : "1 пет")}, игнор свитков: {(p.IgnoreScrollsByDefault ? "да" : "нет")})"
                : $"• Pet Auto-Loot: ON ({progLabel}, {modeLabel}, 2 slots: {(p.ParallelDualPets ? "parallel" : "single")}, ignore scrolls: {(p.IgnoreScrollsByDefault ? "yes" : "no")})");
            if (p.ThematicBonusEnabled)
            {
                lines.Add(ru
                    ? $"  – Тематический бонус лиги: +{p.ThematicRangeBonusPct}% радиус, +{p.ThematicSpeedBonusPct}% скорость"
                    : $"  – Thematic league bonus: +{p.ThematicRangeBonusPct}% range, +{p.ThematicSpeedBonusPct}% speed");
            }
        }
    }
}
