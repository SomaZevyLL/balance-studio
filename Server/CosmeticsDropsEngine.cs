using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record CosmeticSource(string Id, string Label, string Kind, string[] Match, string? Fallback);

public sealed record ShopTagInfo(string Id, string Name, string Group, int TotalCount, int PricelessCount);

public sealed record MysteryBoxEntry(uint Hash, string Name, string BoxId, string BundleId, int CatalogIndex);

public readonly record struct ResolvedCosmeticTier(
    int? Tier,
    bool Excluded,
    string Origin,
    string OriginDetail,
    bool IsUncertain,
    bool SameBaseHint)
{
    public string TierLabel => Tier is int t ? CosmeticTierUtil.Label(t) : CosmeticTierUtil.ExcludeValue;
}

public sealed record CosmeticDropFeedEvent(
    Player Player,
    string Name,
    string Kind,
    string? Tier,
    string Source,
    string Detail,
    bool IsMysteryBox,
    IReadOnlyList<string>? ExtraTags = null);

public sealed record MysteryBoxOpenResult(
    bool Handled,
    bool Opened,
    string? Error,
    string? BoxName,
    string? RewardName,
    string? RewardKind,
    int? RewardTier,
    int RewardCode,
    int RemainingBoxes);

public sealed record CatalogTierSummary(
    int TotalCatalog,
    int TotalCosmetics,
    int TotalHideouts,
    int TotalPets,
    int TotalMysteryBoxes,
    int TotalPriceless,
    int[] AllTierCounts,
    int ExcludedCount,
    int[] DroppableTierCounts,
    int[] PetTierCounts,
    int[] HideoutTierCounts,
    int[] BoxTierCounts,
    double[] TierDropChancesPct,
    Dictionary<string, int> PricelessGroupCounts,
    int BoughtUniformHideoutCount);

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
    public string ShopTagId { get; init; } = "";
    public string ShopTagName { get; init; } = "";
    public string ShopTagGroup { get; init; } = "unknown";
    public string MtxItemId { get; init; } = "";
    public bool IsMysteryBox { get; init; }
    public bool IsFakeMysteryBox { get; init; }
}

public sealed record HideoutEntry(int Row, string Name, string Kind, string Source, int Weight, int Value);

/// <summary>
/// Module A: Cosmetic Drops Engine — standalone, autonomous replacement for cosmeticdrops.
/// Supports unified T0..T6 rarity tiers across all cosmetics/hideouts/pets/mystery boxes,
/// read-only client.db ShopTag classification for priceless items, manual overrides,
/// two-stage tiered rolling + legacy mode, and atomic Mystery Box opening via GameEvents.OpenMysteryBox.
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

    static readonly HashSet<string> PrestigeSupporterShopTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "ReleaseSupporterPacksTheme",
        "PoE2EarlyAccessTheme",
        "PoE2FullRelease",
        "ForsakenMastersTheme",
        "AwakeningTheme",
        "AscendancyTheme",
        "AtlasTheme",
        "FallofOriathTheme",
        "AtlasWarTheme",
        "OriginatorsTheme",
        "AwakenersTheme",
    };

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
    readonly HashSet<uint> _mysteryBoxHashes = [];
    readonly List<MysteryBoxEntry> _mysteryBoxes = [];
    readonly Dictionary<uint, MysteryBoxEntry> _mysteryBoxByHash = [];
    readonly Dictionary<uint, (string TagId, string TagName, string MtxId)> _mtxMetaByHash = [];
    readonly List<ShopTagInfo> _shopTags = [];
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
    /// Optional observer notified on fresh live cosmetic/hideout unlocks, Mystery Box drops, and Mystery Box opens.
    /// Used by DropFeedService.
    /// </summary>
    public Action<CosmeticDropFeedEvent>? CosmeticDropped { get; set; }

    public CosmeticsDropsEngine(BalanceStudioState state, string modFolder, Action<string> log)
    {
        _state = state;
        _log = log;
        _savesFolder = Path.GetFullPath(Path.Combine("data", "mods", "balance-studio-cosmetics", "saves"));
        _legacySavesFolder = Path.GetFullPath(Path.Combine("data", "mods", "cosmeticdrops", "saves"));
        Directory.CreateDirectory(_savesFolder);

        LoadHideoutMetadata();
        LoadClientDbMetadata();
        LoadCatalog(Path.Combine(modFolder, "Data", "cosmetics.json"));
        LoadFreeUncatalogued();
        LoadOtherMods(modFolder);
        BuildShopTagCatalog();
        Pets = _cosmetics.Where(IsPet).ToArray();
        _petHashes = Pets.Where(c => !IsExpiredPet(c)).Select(c => c.Hash).ToHashSet();
        _index = BuildIndex(Cfg, PetsCfg);
        if (ClientTables.TableOrNull("WorldAreas") is { } areas)
            foreach (var a in areas)
                if (a.TextOrNull("Id") is { } aid && a.TextOrNull("Name") is { } aname)
                    _areaNames.TryAdd(aid, aname);
    }

    public CosmeticDropsConfig Cfg => _state.Current.Cosmetics.Drops;
    public PetAutoLootConfig PetsCfg => _state.Current.Cosmetics.Pets;
    public IReadOnlyList<CosmeticSource> Sources => _sources;
    public IReadOnlyList<CosmeticEntry> Cosmetics => _cosmetics;
    internal IReadOnlyList<CosmeticEntry> Pets { get; }
    public IReadOnlyList<HideoutEntry> Hideouts => _hideouts;
    public IReadOnlyList<MysteryBoxEntry> MysteryBoxes => _mysteryBoxes;
    public IReadOnlyList<ShopTagInfo> ShopTags => _shopTags;
    public IReadOnlyDictionary<uint, CosmeticEntry> ByHash => _byHash;
    public IReadOnlyDictionary<int, HideoutEntry> HideoutByRow => _hideoutByRow;
    public IReadOnlyDictionary<uint, int> HideoutRowByMtxHash => _hideoutRowByMtxHash;
    public IReadOnlyDictionary<int, uint> HideoutMtxHashByRow => _hideoutMtxHashByRow;

    public bool IsMysteryBox(CosmeticEntry c) => c.IsMysteryBox || _mysteryBoxHashes.Contains(c.Hash);
    public bool IsMysteryBoxHash(uint hash) => _mysteryBoxHashes.Contains(hash);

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
        _handles.Add(GameEvents.OpenMysteryBox.Add(ownerId, OnOpenMysteryBoxAsync));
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

    // ---- Catalog & Client.db Read-Only Metadata Loading ---------------------------------------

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

    void LoadClientDbMetadata()
    {
        _mtxMetaByHash.Clear();
        _mysteryBoxHashes.Clear();
        _mysteryBoxes.Clear();
        _mysteryBoxByHash.Clear();

        var shopTagsByRow = new Dictionary<int, (string Id, string Name)>();
        if (ClientTables.TableOrNull("ShopTag") is { } stTable)
        {
            foreach (var row in stTable)
            {
                string id = (row.TextOrNull("Id") ?? "").Trim();
                string name = (row.TextOrNull("Name") ?? "").Trim();
                if (id.Length > 0 || name.Length > 0)
                    shopTagsByRow[row.Index] = (id, name.Length > 0 ? name : id);
            }
        }

        var mtxTypes = ClientTables.TableOrNull("MtxTypes");
        if (mtxTypes is null) return;

        var hashByMtxRow = new uint[mtxTypes.Count];
        var nameByMtxRow = new string[mtxTypes.Count];
        for (int i = 0; i < mtxTypes.Count; i++)
        {
            var row = mtxTypes[i];
            uint hash = row.UInt("HASH32");
            if (hash == 0) continue;
            hashByMtxRow[i] = hash;
            nameByMtxRow[i] = row.TextOrNull("Name") ?? "";
            string mtxId = row.TextOrNull("Id") ?? "";
            string tagId = "";
            string tagName = "";
            if (row.IntOrNull("ShopTag") is int stIdx && shopTagsByRow.TryGetValue(stIdx, out var st))
            {
                tagId = st.Id;
                tagName = st.Name;
            }
            _mtxMetaByHash.TryAdd(hash, (tagId, tagName, mtxId));
        }

        if (ClientTables.TableOrNull("MysteryBoxes") is { } mbTable)
        {
            foreach (var row in mbTable)
            {
                if (row.LongOrNull("MtxTypesKey") is not long key || key < 0 || key >= hashByMtxRow.Length) continue;
                uint hash = hashByMtxRow[(int)key];
                if (hash == 0 || !_mysteryBoxHashes.Add(hash)) continue;
                string boxName = nameByMtxRow[(int)key];
                string boxId = row.TextOrNull("BoxId") ?? "";
                string bundleId = row.TextOrNull("BundleId") ?? "";
                _mysteryBoxByHash[hash] = new MysteryBoxEntry(hash, boxName, boxId, bundleId, -1);
            }
        }
    }

    public static string ClassifyShopTagGroup(string? shopTagId, string? mtxItemId, bool isMysteryBox)
    {
        if (isMysteryBox) return "mystery_box";
        string tag = (shopTagId ?? "").Trim();
        string mid = (mtxItemId ?? "").Trim();

        if (tag.Equals("RaceRewards", StringComparison.OrdinalIgnoreCase)
            || mid.Contains("/RaceRewards/", StringComparison.OrdinalIgnoreCase))
            return "race";

        if (tag.Equals("ChallengeRewardsTheme", StringComparison.OrdinalIgnoreCase)
            || tag.Equals("ChallengeRewards", StringComparison.OrdinalIgnoreCase))
            return "challenge";

        if (tag.Equals("KiracsVaultTheme", StringComparison.OrdinalIgnoreCase))
            return "kirac_vault";

        if (tag.StartsWith("Core20", StringComparison.OrdinalIgnoreCase))
            return "core_supporter";

        if (PrestigeSupporterShopTags.Contains(tag)
            || tag.Contains("Supporter", StringComparison.OrdinalIgnoreCase))
            return "supporter_prestige";

        if (tag.Equals("MiscellaneousTheme", StringComparison.OrdinalIgnoreCase)
            || tag.Equals("EffectsTheme", StringComparison.OrdinalIgnoreCase))
            return "promo_misc";

        if (tag.Equals("ConsumableTheme", StringComparison.OrdinalIgnoreCase)
            || tag.Equals("Consumable", StringComparison.OrdinalIgnoreCase))
            return "consumable";

        if (tag.Length > 0)
            return "seasonal_event";

        return "unknown";
    }

    CosmeticEntry CreateEntry(int index, uint hash, string name, string kind, string set, string? source, int weight, int copies, bool always, int value)
    {
        bool isBox = _mysteryBoxHashes.Contains(hash);
        bool isFakeBox = !isBox && name.Contains("Mystery Box", StringComparison.OrdinalIgnoreCase);
        string tagId = "", tagName = "", mtxId = "";
        if (_mtxMetaByHash.TryGetValue(hash, out var meta))
        {
            tagId = meta.TagId;
            tagName = meta.TagName;
            mtxId = meta.MtxId;
        }
        string group = ClassifyShopTagGroup(tagId, mtxId, isBox);
        var entry = new CosmeticEntry
        {
            Index = index,
            Hash = hash,
            Name = name,
            Kind = kind,
            Set = set,
            Source = source,
            Weight = weight,
            Copies = copies,
            Always = always,
            Value = value,
            ShopTagId = tagId,
            ShopTagName = tagName,
            ShopTagGroup = group,
            MtxItemId = mtxId,
            IsMysteryBox = isBox,
            IsFakeMysteryBox = isFakeBox,
        };
        if (isBox && _mysteryBoxByHash.TryGetValue(hash, out var mb))
        {
            var bound = mb with
            {
                Name = name.Length > 0 ? name : mb.Name,
                CatalogIndex = index,
            };
            _mysteryBoxByHash[hash] = bound;
            _mysteryBoxes.Add(bound);
        }
        return entry;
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
                var c = CreateEntry(
                    _cosmetics.Count,
                    hash,
                    e.GetProperty("name").GetString() ?? "",
                    e.GetProperty("kind").GetString() ?? "",
                    e.TryGetProperty("set", out var st) ? st.GetString() ?? "" : "",
                    e.TryGetProperty("source", out var src) && src.ValueKind == JsonValueKind.String ? src.GetString() : null,
                    e.TryGetProperty("weight", out var w) ? w.GetInt32() : 8,
                    e.TryGetProperty("copies", out var cp) ? cp.GetInt32() : 1,
                    e.TryGetProperty("always", out var al) && al.GetBoolean(),
                    e.TryGetProperty("value", out var v) ? v.GetInt32() : 0);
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
                    var c = CreateEntry(
                        _cosmetics.Count,
                        hash,
                        e.GetProperty("name").GetString() ?? "",
                        e.TryGetProperty("kind", out var k) ? k.GetString() ?? "" : "",
                        e.TryGetProperty("set", out var st) ? st.GetString() ?? "" : "",
                        e.TryGetProperty("source", out var src) && src.ValueKind == JsonValueKind.String ? src.GetString() : null,
                        e.TryGetProperty("weight", out var w) ? w.GetInt32() : 8,
                        e.TryGetProperty("copies", out var cp) ? cp.GetInt32() : 1,
                        e.TryGetProperty("always", out var al) && al.GetBoolean(),
                        e.TryGetProperty("value", out var v) ? v.GetInt32() : 0);
                    _cosmetics.Add(c);
                    _byHash.TryAdd(c.Hash, c);
                }
            }
            catch (Exception ex) { _log($"{file}: not read: {ex.Message}"); }
        }
    }

    void BuildShopTagCatalog()
    {
        _shopTags.Clear();
        var map = new Dictionary<string, (string Name, string Group, int Total, int Priceless)>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in _cosmetics)
        {
            if (string.IsNullOrWhiteSpace(c.ShopTagId)) continue;
            if (!map.TryGetValue(c.ShopTagId, out var acc))
                acc = (c.ShopTagName.Length > 0 ? c.ShopTagName : c.ShopTagId, c.ShopTagGroup, 0, 0);
            acc.Total++;
            if (c.Value <= 0) acc.Priceless++;
            map[c.ShopTagId] = acc;
        }
        foreach (var (id, info) in map.OrderByDescending(kv => kv.Value.Priceless).ThenByDescending(kv => kv.Value.Total).ThenBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase))
            _shopTags.Add(new ShopTagInfo(id, info.Name, info.Group, info.Total, info.Priceless));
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

    // ---- Unified Tier Resolution (T0..T6) -----------------------------------------------------

    static int ResolvePriceTier(int value, CosmeticTierSystemConfig ts)
    {
        var tiers = ts.Tiers is { Count: CosmeticTierUtil.TierCount } ? ts.Tiers : CosmeticTierSystemConfig.DefaultTiers();
        for (int i = 0; i < CosmeticTierUtil.TierCount; i++)
        {
            if (value >= tiers[i].MinValue)
                return i;
        }
        return CosmeticTierUtil.MaxTier;
    }

    /// <summary>
    /// Independent T0..T6 price resolution for pets using PetAutoLootConfig.Profiles[i].MinPrice.
    /// Completely decoupled from general CosmeticTierSystemConfig.Tiers thresholds.
    /// </summary>
    public static int ResolvePetPriceTier(int value, PetAutoLootConfig? petsCfg = null)
    {
        var profiles = petsCfg?.Profiles;
        for (int i = 0; i < CosmeticTierUtil.TierCount; i++)
        {
            int minPrice = profiles is { Count: CosmeticTierUtil.TierCount } && profiles[i].MinPrice >= 0
                ? profiles[i].MinPrice
                : PetAutoLootConfig.DefaultPetMinPrices[i];
            if (value >= minPrice)
                return i;
        }
        return CosmeticTierUtil.MaxTier;
    }

    static bool TryResolveOverride(string? raw, string origin, string detail, out ResolvedCosmeticTier resolved)
    {
        resolved = default;
        if (!CosmeticTierUtil.TryParseOverrideValue(raw, out string norm)) return false;
        if (norm == CosmeticTierUtil.ExcludeValue)
        {
            resolved = new ResolvedCosmeticTier(null, true, origin, detail, false, false);
            return true;
        }
        if (CosmeticTierUtil.TryParseTier(norm, out int tier))
        {
            resolved = new ResolvedCosmeticTier(tier, false, origin, detail, false, false);
            return true;
        }
        return false;
    }

    public ResolvedCosmeticTier ResolveCosmeticTier(CosmeticEntry c, CosmeticDropsConfig? cfg = null, PetAutoLootConfig? petsCfg = null)
    {
        var d = cfg ?? Cfg;
        var p = petsCfg ?? PetsCfg;
        var ts = d.TierSystem ?? new CosmeticTierSystemConfig();

        // 1. Manual item override (highest priority — applies to pets and cosmetics alike)
        string itemKey = "c" + c.Hash;
        if (ts.ItemOverrides is not null && ts.ItemOverrides.TryGetValue(itemKey, out var itemOv)
            && TryResolveOverride(itemOv, "manual_item", "manual", out var ovItem))
            return ovItem;

        // 2. Manual kind/category override
        if (!string.IsNullOrEmpty(c.Kind) && ts.KindOverrides is not null
            && ts.KindOverrides.TryGetValue(c.Kind, out var kindOv)
            && TryResolveOverride(kindOv, "manual_kind", c.Kind, out var ovKind))
            return ovKind;

        // 3. Manual exact ShopTag override
        if (!string.IsNullOrEmpty(c.ShopTagId) && ts.ShopTagOverrides is not null
            && ts.ShopTagOverrides.TryGetValue(c.ShopTagId, out var stOv)
            && TryResolveOverride(stOv, "manual_shoptag", c.ShopTagId, out var ovTag))
            return ovTag;

        // 4. Real Mystery Box (governed by MysteryBoxConfig.DefaultBoxTier unless manually overridden above)
        if (IsMysteryBox(c))
            return new ResolvedCosmeticTier(
                Math.Clamp(d.MysteryBoxes?.DefaultBoxTier ?? 2, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier),
                false,
                "box_default",
                "MysteryBoxes",
                false,
                false);

        // 5. Service / Expired exclusions
        if (IsServiceExcluded(c, d, out string svcDetail))
            return new ResolvedCosmeticTier(null, true, "excluded", svcDetail, false, false);

        // 6. Confirmed ShopTag / source rule for priceless (value == 0) items
        if (c.Value <= 0)
        {
            string group = string.IsNullOrEmpty(c.ShopTagGroup) ? "unknown" : c.ShopTagGroup;
            var groupMap = ts.PricelessTagTiers ?? CosmeticTierSystemConfig.DefaultPricelessTagTiers();
            if (!group.Equals("unknown", StringComparison.OrdinalIgnoreCase))
            {
                string detail = c.ShopTagId.Length > 0 ? c.ShopTagId : group;
                if (groupMap.TryGetValue(group, out var grpVal)
                    && TryResolveOverride(grpVal, "shoptag", detail, out var fromGroup))
                    return fromGroup;
            }

            // 8. Fallback for unknown priceless (value == 0 without ShopTag)
            if (groupMap.TryGetValue("unknown", out var unkVal)
                && string.Equals(unkVal, CosmeticTierUtil.ExcludeValue, StringComparison.OrdinalIgnoreCase))
                return new ResolvedCosmeticTier(null, true, "excluded", "unknown", true, false);

            int fbTier = CosmeticTierUtil.TryParseTier(groupMap.GetValueOrDefault("unknown"), out int parsedUnk)
                ? parsedUnk
                : Math.Clamp(ts.PricelessFallbackTier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier);
            return new ResolvedCosmeticTier(fbTier, false, "fallback", "unknown", true, false);
        }

        // 7. Price thresholds (value > 0): pets use independent pet price thresholds, other cosmetics use general thresholds
        if (IsPet(c))
        {
            int petTier = ResolvePetPriceTier(c.Value, p);
            return new ResolvedCosmeticTier(petTier, false, "price", $"pet_price:{c.Value}", false, false);
        }

        int priceTier = ResolvePriceTier(c.Value, ts);
        return new ResolvedCosmeticTier(priceTier, false, "price", $"price:{c.Value}", false, false);
    }

    public ResolvedCosmeticTier ResolveHideoutTier(HideoutEntry h, CosmeticDropsConfig? cfg = null)
    {
        var d = cfg ?? Cfg;
        var ts = d.TierSystem ?? new CosmeticTierSystemConfig();

        // 1. Manual hideout item override ("h<row>")
        string key = "h" + h.Row;
        if (ts.ItemOverrides is not null && ts.ItemOverrides.TryGetValue(key, out var itemOv)
            && TryResolveOverride(itemOv, "manual_item", "manual", out var ovItem))
            return ovItem;

        // 2. Manual kind override ("Hideout")
        if (ts.KindOverrides is not null && ts.KindOverrides.TryGetValue("Hideout", out var kindOv)
            && TryResolveOverride(kindOv, "manual_kind", "Hideout", out var ovKind))
            return ovKind;

        // 3. Price thresholds (all 75 bought hideouts share uniform 600 base value -> SameBaseHint = true)
        if (h.Value > 0)
        {
            int priceTier = ResolvePriceTier(h.Value, ts);
            bool uniformBought = string.Equals(h.Kind, "bought", StringComparison.OrdinalIgnoreCase) && h.Value == 600;
            return new ResolvedCosmeticTier(priceTier, false, "price", $"price:{h.Value}", false, uniformBought);
        }

        int fbTier = Math.Clamp(ts.PricelessFallbackTier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier);
        return new ResolvedCosmeticTier(fbTier, false, "fallback", "unknown", true, false);
    }

    public int ResolvePriceTierValue(int value, CosmeticDropsConfig? cfg = null) =>
        ResolvePriceTier(value, (cfg ?? Cfg).TierSystem ?? new CosmeticTierSystemConfig());

    public CatalogTierSummary ComputeCatalogTierSummary(CosmeticDropsConfig? cfg = null, PetAutoLootConfig? petsCfg = null)
    {
        var d = cfg ?? Cfg;
        var p = petsCfg ?? PetsCfg;
        var ts = d.TierSystem ?? new CosmeticTierSystemConfig();
        var allCounts = new int[CosmeticTierUtil.TierCount];
        var dropCounts = new int[CosmeticTierUtil.TierCount];
        var petCounts = new int[CosmeticTierUtil.TierCount];
        var hoCounts = new int[CosmeticTierUtil.TierCount];
        var boxCounts = new int[CosmeticTierUtil.TierCount];
        var groupCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (string g in CosmeticTierUtil.PricelessGroupKeys) groupCounts[g] = 0;

        int excluded = 0, totalPriceless = 0, totalPets = 0, uniformHo = 0;

        foreach (var c in _cosmetics)
        {
            bool isBox = IsMysteryBox(c);
            if (!isBox && c.Value <= 0)
            {
                totalPriceless++;
                string grp = string.IsNullOrEmpty(c.ShopTagGroup) ? "unknown" : c.ShopTagGroup;
                if (groupCounts.ContainsKey(grp)) groupCounts[grp]++;
            }

            var res = ResolveCosmeticTier(c, d, p);
            if (isBox)
            {
                if (res.Excluded) excluded++;
                else if (res.Tier is int bt)
                {
                    boxCounts[bt]++;
                    allCounts[bt]++;
                }
                continue;
            }

            if (res.Excluded || res.Tier is not int t)
            {
                excluded++;
                continue;
            }

            allCounts[t]++;
            if (Droppable(c, d, p)) dropCounts[t]++;
            if (IsPet(c) && !IsExpiredPet(c))
            {
                totalPets++;
                petCounts[t]++;
            }
        }

        foreach (var h in _hideouts)
        {
            var res = ResolveHideoutTier(h, d);
            if (res.SameBaseHint) uniformHo++;
            if (res.Excluded || res.Tier is not int t)
            {
                excluded++;
                continue;
            }
            allCounts[t]++;
            hoCounts[t]++;
            if (Locked(h, d)) dropCounts[t]++;
        }

        var pcts = ComputeTierDropChancesPct(dropCounts, d, p);
        return new CatalogTierSummary(
            TotalCatalog: _cosmetics.Count + _hideouts.Count,
            TotalCosmetics: _cosmetics.Count,
            TotalHideouts: _hideouts.Count,
            TotalPets: totalPets,
            TotalMysteryBoxes: _mysteryBoxes.Count,
            TotalPriceless: totalPriceless,
            AllTierCounts: allCounts,
            ExcludedCount: excluded,
            DroppableTierCounts: dropCounts,
            PetTierCounts: petCounts,
            HideoutTierCounts: hoCounts,
            BoxTierCounts: boxCounts,
            TierDropChancesPct: pcts,
            PricelessGroupCounts: groupCounts,
            BoughtUniformHideoutCount: uniformHo);
    }

    public double[] ComputeTierDropChancesPct(int[] droppableTierCounts, CosmeticDropsConfig? cfg = null, PetAutoLootConfig? petsCfg = null)
    {
        var d = cfg ?? Cfg;
        var p = petsCfg ?? PetsCfg;
        var ts = d.TierSystem ?? new CosmeticTierSystemConfig();
        var pcts = new double[CosmeticTierUtil.TierCount];
        if (string.Equals(ts.RollMode, "tiered", StringComparison.OrdinalIgnoreCase))
        {
            var rules = ts.Tiers is { Count: CosmeticTierUtil.TierCount } ? ts.Tiers : CosmeticTierSystemConfig.DefaultTiers();
            double sum = 0;
            for (int i = 0; i < CosmeticTierUtil.TierCount; i++)
                if (droppableTierCounts[i] > 0 && rules[i].Weight > 0) sum += rules[i].Weight;
            if (sum > 0)
            {
                for (int i = 0; i < CosmeticTierUtil.TierCount; i++)
                    if (droppableTierCounts[i] > 0 && rules[i].Weight > 0)
                        pcts[i] = Math.Round(rules[i].Weight * 100.0 / sum, 2);
            }
        }
        else
        {
            var legacySums = new double[CosmeticTierUtil.TierCount];
            double total = 0;
            foreach (var c in _cosmetics)
            {
                if (!Droppable(c, d, p)) continue;
                var res = ResolveCosmeticTier(c, d, p);
                if (res.Excluded || res.Tier is not int t) continue;
                double w = Weigh(c.Weight, c.Value, true, c.Kind, d);
                legacySums[t] += w;
                total += w;
            }
            foreach (var h in _hideouts)
            {
                if (!Locked(h, d)) continue;
                var res = ResolveHideoutTier(h, d);
                if (res.Excluded || res.Tier is not int t) continue;
                double w = Weigh(h.Weight, h.Value, true, null, d);
                legacySums[t] += w;
                total += w;
            }
            if (total > 0)
            {
                for (int i = 0; i < CosmeticTierUtil.TierCount; i++)
                    pcts[i] = Math.Round(legacySums[i] * 100.0 / total, 2);
            }
        }
        return pcts;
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

    public static bool IsUtilityCatalogEntry(CosmeticEntry c) => !c.IsMysteryBox && IsUtilityCatalogItem(c.Name, c.Kind);

    public bool Free(CosmeticEntry c, CosmeticDropsConfig? cfg = null)
    {
        var d = cfg ?? Cfg;
        if (IsMysteryBox(c)) return false;
        return c.Always
            || (d.AlwaysOwned?.Contains(c.Name, StringComparer.OrdinalIgnoreCase) == true)
            || (d.AlwaysOwnedKinds?.Contains(c.Kind, StringComparer.OrdinalIgnoreCase) == true)
            || (!d.LockDecorations && c.Kind == "Hideout Item");
    }

    public bool Droppable(CosmeticEntry c, CosmeticDropsConfig? cfg = null, PetAutoLootConfig? petsCfg = null)
    {
        var d = cfg ?? Cfg;
        var p = petsCfg ?? PetsCfg;
        if (IsMysteryBox(c) || c.IsFakeMysteryBox) return false;
        if (Free(c, d)) return false;
        if (ResolveCosmeticTier(c, d, p).Excluded) return false;
        return (d.AllowUpgradeScrolls || !IsUpgradeScroll(c))
            && (d.AllowShopConsumables || !IsShopConsumable(c))
            && (d.AllowFireworks || !IsFirework(c))
            && (c.Kind != "Consumable" || d.ConsumableWeight > 0)
            && (c.Kind is not ("Social Frame" or "Portrait") || d.PortraitWeight > 0)
            && (d.AllowExpiredPets || !IsExpiredPet(c));
    }

    public bool Locked(HideoutEntry h, CosmeticDropsConfig? cfg = null)
    {
        var d = cfg ?? Cfg;
        if (ResolveHideoutTier(h, d).Excluded) return false;
        return h.Kind == "bought" ? d.LockBoughtHideouts : d.LockFoundHideouts;
    }

    int CopiesOf(CosmeticEntry c, CosmeticDropsConfig d, AccountCosmeticSave? save = null)
    {
        if (IsMysteryBox(c))
            return save is not null && save.Cosmetics.Contains(c.Hash)
                ? Math.Clamp(save.Counts.GetValueOrDefault(c.Hash, 1), 0, 127)
                : 0;
        return c.Kind == "Account" ? 1
            : _nonStackable.Contains(c.Hash) ? Math.Clamp(d.CopiesNonStackable, 1, 127)
            : c.Kind == "Hideout Item"
                ? (save is not null && save.Cosmetics.Contains(c.Hash)
                    ? Math.Clamp(Math.Max(save.Counts.GetValueOrDefault(c.Hash), d.DecorationsMin), 1, 127)
                    : 1)
            : c.Always ? Math.Clamp(d.CopiesInvisible, 1, 127)
            : c.Kind == "Pet" ? Math.Clamp(d.CopiesPet, 1, 127)
            : c.Kind is "Weapon Effect" or "Weapon Added Effect" ? Math.Clamp(d.CopiesWeaponEffect, 1, 127)
            : Math.Clamp(Math.Max(d.CopiesDefault, c.Copies), 1, 127);
    }

    static bool IsUpgradeScroll(CosmeticEntry c) => c.Kind == "Consumable" && c.Name.Contains("Scroll", StringComparison.OrdinalIgnoreCase);

    internal static bool IsShopConsumable(CosmeticEntry c)
    {
        if (c.Kind != "Consumable" || c.IsMysteryBox) return false;
        string n = c.Name;
        return n.Contains("Tencent", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Bowl Box", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Soul Box", StringComparison.OrdinalIgnoreCase)
            || n.EndsWith(" Tab", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Tab Temporary", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Salvage", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Revive Coin", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Premium Message", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Passive Skill Refund", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Gift Wrapping", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Grandmaster Export", StringComparison.OrdinalIgnoreCase)
            || n.Contains("Recover Cosmetic", StringComparison.OrdinalIgnoreCase);
    }

    internal bool IsServiceExcluded(CosmeticEntry c, CosmeticDropsConfig d, out string detail)
    {
        if (c.IsFakeMysteryBox) { detail = "service_fake_box"; return true; }
        if (IsExpiredPet(c) && !d.AllowExpiredPets) { detail = "expired"; return true; }
        if (IsUpgradeScroll(c) && !d.AllowUpgradeScrolls) { detail = "service_scroll"; return true; }
        if (IsShopConsumable(c) && !d.AllowShopConsumables) { detail = "service_consumable"; return true; }
        if (IsFirework(c) && !d.AllowFireworks) { detail = "firework"; return true; }
        detail = "";
        return false;
    }

    static bool IsFirework(CosmeticEntry c) => c.Kind == "Consumable" && c.Name.Contains("Fireworks", StringComparison.OrdinalIgnoreCase);
    internal static bool IsExpiredPet(CosmeticEntry c) => c.Kind == "Pet" && c.Name.Contains("Expired", StringComparison.OrdinalIgnoreCase);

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
                copy = new()
                {
                    Cosmetics = [.. live.Cosmetics],
                    Hideouts = [.. live.Hideouts],
                    Counts = new(live.Counts),
                };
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
                saved.Counts ??= [];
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

    public int CountOwnedBoxes(string account, AccountCosmeticSave? snapshot = null)
    {
        var save = snapshot ?? SaveOfAccount(account);
        lock (save)
        {
            int total = 0;
            foreach (uint hash in _mysteryBoxHashes)
                if (save.Cosmetics.Contains(hash))
                    total += Math.Max(1, save.Counts.GetValueOrDefault(hash, 1));
            return total;
        }
    }

    public bool IsHideoutFree(HideoutEntry h, CosmeticDropsConfig? cfg = null)
    {
        var d = cfg ?? Cfg;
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
            foreach (int row in save.Hideouts)
            {
                if (IsMtxHideoutRow(row)) continue;
                if (AreaIdOfHideoutRow(row) is { Length: > 0 } areaId && !coreAreas.Contains(areaId))
                    (missingInCore ??= []).Add(areaId);
            }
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
                await SendPlayerHideoutListsAsync(player, "balance-studio: reconciled hideouts");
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
            await SendPlayerHideoutListsAsync(p, "balance-studio: hideout discovered");
        };
    }

    async Task SendPlayerHideoutListsAsync(Player player, string reason, uint? upsertMtxHash = null, bool noticeInGame = false)
    {
        if (player.Closed || player.LeavingArea || !player.Connection.PlayerSent) return;
        byte[] selectable = GameEvents.HideoutsOwnedBy(player, Game.AccountSelectableHideoutRows(player));
        await Program.Send(player, InstanceMicrotransactions.Hideouts(selectable), reason);
        int[] campaign = Game.AccountCampaignHideoutRows(player);
        await Program.Send(player, InstanceMicrotransactions.HideoutUnlocks(campaign), reason);
        if (upsertMtxHash is uint hash && hash != 0 && Game.Mtx.ByHash(hash) is { } rec)
            await Program.Send(player, InstanceMicrotransactions.RecordUpsert(rec, false, false, noticeInGame), reason);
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
                await SendPlayerHideoutListsAsync(target, "balance-studio: hideouts updated", upsertMtxHash, noticeInGame);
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
                if (IsMysteryBox(c) || c.IsFakeMysteryBox) continue;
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
            // Fresh authoritative client sync resets per-session consumed box record tracking.
            save.ConsumedBoxRecordIds?.Clear();
            foreach (var r in all)
            {
                if (r.Id >= LocalShopIds && r.Id < GameEvents.ModCosmeticIds)
                {
                    if (d.KeepShopGrants) owned.Add(r);
                    continue;
                }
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
                if (IsMysteryBox(c))
                {
                    int boxCopies = CopiesOf(c, d, save);
                    if (boxCopies <= 0) continue;
                    owned.Add(r);
                    for (int k = 1; k < boxCopies; k++)
                        owned.Add(r with { Id = CopyId(c, k) });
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

    internal static uint CopyId(CosmeticEntry c, int k) => GameEvents.ModCosmeticIds + (uint)c.Index * 128 + (uint)k;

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
                if (seen.Add(r)) result.Add(r);
            }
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

    // ---- Atomic Mystery Box Open Handler (GameEvents.OpenMysteryBox) --------------------------

    CosmeticEntry? ResolveMysteryBoxByRecordId(uint recordId)
    {
        if (recordId >= GameEvents.ModCosmeticIds)
        {
            ulong offset = recordId - GameEvents.ModCosmeticIds;
            int idx = (int)(offset / 128);
            if (idx >= 0 && idx < _cosmetics.Count && IsMysteryBox(_cosmetics[idx]))
                return _cosmetics[idx];
            return null;
        }
        if (recordId >= LocalShopIds)
            return null; // Core LocalShopFeature offline shop grant — leave to LocalShopFeature
        try
        {
            if (Game.Mtx.Find(recordId) is { } rec && _byHash.TryGetValue(rec.MtxTypeHash, out var entry) && IsMysteryBox(entry))
                return entry;
        }
        catch { }
        return null;
    }

    async Task<bool> OnOpenMysteryBoxAsync(Player player, uint recordId)
    {
        if (Volatile.Read(ref _disposed) != 0) return false;
        var res = await TryOpenMysteryBoxAsync(player, recordId);
        return res.Handled;
    }

    internal async Task<MysteryBoxOpenResult> TryOpenMysteryBoxAsync(
        Player player,
        uint recordId,
        Random? rng = null,
        Func<Player, byte[], string, Task>? sendPacket = null,
        CosmeticEntry? boxOverride = null)
    {
        var d = Cfg;
        var box = boxOverride ?? ResolveMysteryBoxByRecordId(recordId);
        if (box is null || !IsMysteryBox(box))
            return new(false, false, null, null, null, null, null, 0, 0);

        string account = AccountOf(player);
        var save = SaveOfAccount(account);
        bool accountOwnsBox;
        lock (save) accountOwnsBox = save.Cosmetics.Contains(box.Hash);

        // If drops are disabled and the account doesn't own a Balance Studio tracked box, let Core handle it.
        if (!d.Enabled && !accountOwnsBox)
            return new(false, false, null, null, null, null, null, 0, 0);

        var mb = d.MysteryBoxes ?? new MysteryBoxConfig();
        Func<Player, byte[], string, Task> send = sendPacket ?? ((p, pkt, reason) => Program.Send(p, pkt, reason));
        var rollRng = rng ?? Random.Shared;

        int rewardCode;
        CosmeticEntry? rewardCosmetic = null;
        HideoutEntry? rewardHideout = null;
        int? rewardTier = null;
        bool freshCosmetic = false;
        int hadCopies = 0, nowCopies = 0, remaining = 0;
        string? rejectError = null;

        lock (save)
        {
            if (save.ConsumedBoxRecordIds?.Contains(recordId) == true)
            {
                rejectError = InGameText.L("Эта коробка уже открыта.", "That mystery box has already been opened.");
            }
            else if (!save.Cosmetics.Contains(box.Hash))
            {
                rejectError = InGameText.L("Коробка больше недоступна.", "That mystery box is no longer available.");
            }
            else
            {
                int haveCount = save.Counts.GetValueOrDefault(box.Hash, 1);
                if (haveCount <= 0)
                {
                    rejectError = InGameText.L("Коробка больше недоступна.", "That mystery box is no longer available.");
                }
                else
                {
                    double[]? boxWeights = mb.UseCustomTierWeights ? mb.RewardTierWeights : null;
                    rewardCode = PickFromLocked(
                        account,
                        save,
                        source: null,
                        onlyNew: mb.PreventDuplicates,
                        rng: rollRng,
                        hideouts: mb.AllowHideouts,
                        priced: true,
                        petsOnly: false,
                        allowPets: mb.AllowPets,
                        minTier: mb.RewardMinTier,
                        maxTier: mb.RewardMaxTier,
                        customTierWeights: boxWeights,
                        forceTiered: true);

                    if (rewardCode == 0)
                    {
                        rejectError = InGameText.L(
                            "В пуле этой коробки не осталось новых наград — коробка сохранена.",
                            "No eligible rewards left in the mystery box pool — your box was kept.");
                    }
                    else
                    {
                        var next = new AccountCosmeticSave
                        {
                            Cosmetics = [.. save.Cosmetics],
                            Hideouts = [.. save.Hideouts],
                            Counts = new(save.Counts),
                        };

                        remaining = haveCount - 1;
                        if (remaining <= 0)
                        {
                            next.Cosmetics.Remove(box.Hash);
                            next.Counts.Remove(box.Hash);
                        }
                        else
                        {
                            next.Counts[box.Hash] = remaining;
                        }

                        if (rewardCode >= HideoutCode && _hideoutByRow.TryGetValue(rewardCode - HideoutCode, out var h))
                        {
                            rewardHideout = h;
                            rewardTier = ResolveHideoutTier(h, d).Tier;
                            next.Hideouts.Add(h.Row);
                        }
                        else if (rewardCode > 0 && rewardCode <= _cosmetics.Count)
                        {
                            rewardCosmetic = _cosmetics[rewardCode - 1];
                            rewardTier = ResolveCosmeticTier(rewardCosmetic, d).Tier;
                            freshCosmetic = next.Cosmetics.Add(rewardCosmetic.Hash);
                            hadCopies = freshCosmetic ? 0 : CopiesOf(rewardCosmetic, d, save);
                            bool stackableDeco = rewardCosmetic.Kind == "Hideout Item" && !_nonStackable.Contains(rewardCosmetic.Hash);
                            if (stackableDeco)
                            {
                                int lo = Math.Clamp(d.DecorationsMin, 1, 127), hi = Math.Clamp(Math.Max(d.DecorationsMax, d.DecorationsMin), 1, 127);
                                int gained = rollRng.Next(lo, hi + 1);
                                next.Counts[rewardCosmetic.Hash] = Math.Min(127, next.Counts.GetValueOrDefault(rewardCosmetic.Hash) + gained);
                            }
                            nowCopies = CopiesOf(rewardCosmetic, d, next);
                        }
                        else
                        {
                            rejectError = InGameText.L("Не удалось выдать награду из коробки.", "Unable to resolve mystery box reward.");
                        }

                        if (rejectError is null)
                        {
                            // Atomic write BEFORE mutating live save or sending RecordRemove/RecordUpsert.
                            try
                            {
                                BalanceJsonFile.Write(SaveFile(account), next, SaveJsonOptions, _log);
                            }
                            catch (BalanceSaveException ex)
                            {
                                _log($"[cosmetics] atomic mystery box save failed for '{account}': {ex.Message}");
                                return new(true, false, "Failed to save mystery box opening.", box.Name, null, null, null, 0, haveCount);
                            }

                            save.Cosmetics = next.Cosmetics;
                            save.Hideouts = next.Hideouts;
                            save.Counts = next.Counts;
                            save.OwnedPetCount = null;
                            (save.ConsumedBoxRecordIds ??= []).Add(recordId);
                        }
                    }
                }
            }
        }

        if (rejectError is not null)
        {
            if (player.HasClient && !player.Closed && !player.LeavingArea)
            {
                try
                {
                    await send(player, InstanceShop.EncodeJsonErrorMessage(rejectError), $"balance-studio: mystery box open refused ({recordId})");
                }
                catch { }
            }
            return new(true, false, rejectError, box.Name, null, null, null, 0, remaining);
        }

        AccountCollectionChanged?.Invoke(account);

        string rewardName = rewardHideout?.Name ?? rewardCosmetic?.Name ?? "Cosmetic";
        string rewardKind = rewardHideout is not null ? "Hideout" : (rewardCosmetic?.Kind ?? "Cosmetic");
        int finalCode = rewardHideout is not null ? HideoutCode + rewardHideout.Row : (rewardCosmetic is not null ? rewardCosmetic.Index + 1 : 0);

        // Send RecordRemove + RecordUpsert strictly AFTER atomic save succeeded.
        if (sendPacket is not null || (player.HasClient && !player.Closed && !player.LeavingArea))
        {
            try
            {
                await send(player, InstanceMicrotransactions.RecordRemove(recordId), $"balance-studio: consumed mystery box {box.Name} ({recordId})");

                if (rewardHideout is not null)
                {
                    if (player.HasClient && !IsMtxHideoutRow(rewardHideout.Row) && AreaIdOfHideoutRow(rewardHideout.Row) is { Length: > 0 } areaId)
                    {
                        if (player.Connection.PlayerSent)
                            await Game.UnlockHideoutForPlayer(player, areaId, $"balance-studio: opened {box.Name}");
                        else
                            Game.UnlockAccountHideout(player, areaId);
                    }
                    uint? mtxHash = _hideoutMtxHashByRow.TryGetValue(rewardHideout.Row, out uint mh) ? mh : null;
                    if (sendPacket is not null && mtxHash is uint mh2 && Game.Mtx.ByHash(mh2) is { } hRec)
                        await send(player, InstanceMicrotransactions.RecordUpsert(hRec, false, false, true), $"balance-studio: box reward {rewardHideout.Name}");
                    else
                        await SendPlayerHideoutListsAsync(player, $"balance-studio: box reward {rewardHideout.Name}", mtxHash, noticeInGame: true);
                }
                else if (rewardCosmetic is not null && Game.Mtx.ByHash(rewardCosmetic.Hash) is { } rec)
                {
                    await send(player, InstanceMicrotransactions.RecordUpsert(rec, false, false, true), $"balance-studio: box reward {rewardCosmetic.Name}");
                    for (int k = Math.Max(1, hadCopies); k < nowCopies; k++)
                        await send(player, InstanceMicrotransactions.RecordUpsert(rec with { Id = CopyId(rewardCosmetic, k) }, false, false, false), $"balance-studio: box reward copy {k} of {rewardCosmetic.Name}");
                }
            }
            catch (Exception ex)
            {
                _log($"[cosmetics] mystery box packet notification failed for '{account}': {ex.Message}");
            }
        }

        try
        {
            string? tierStr = rewardTier is int rt ? CosmeticTierUtil.Label(rt) : null;
            CosmeticDropped?.Invoke(new CosmeticDropFeedEvent(
                player,
                rewardName,
                rewardKind,
                tierStr,
                "box",
                $"from {box.Name}",
                IsMysteryBox: false,
                ExtraTags: ["box_open", "mystery_box"]));
        }
        catch { }

        if (d.NoticeChat && player.HasClient && !player.Closed)
        {
            try
            {
                string tierTag = rewardTier is int rt ? $" [{CosmeticTierUtil.Label(rt)}]" : "";
                string remNote = remaining > 0 ? $" ({remaining} left)" : "";
                await Program.PlayerOf(player).Tell($"* Mystery Box opened ({box.Name}{remNote}): {rewardName}{tierTag} ({rewardKind})");
            }
            catch { }
        }

        return new(true, true, null, box.Name, rewardName, rewardKind, rewardTier, finalCode, remaining);
    }

    // ---- Live Unlocking -----------------------------------------------------------------------

    public async Task UnlockMysteryBoxAsync(Player player, CosmeticEntry box, string how)
    {
        var d = Cfg;
        string account = AccountOf(player);
        var save = SaveOfAccount(account);
        int prevCount, nextCount;
        uint? upsertId = null;

        lock (save)
        {
            prevCount = save.Cosmetics.Contains(box.Hash) ? Math.Max(1, save.Counts.GetValueOrDefault(box.Hash, 1)) : 0;
            nextCount = Math.Min(127, prevCount + 1);
            var next = new AccountCosmeticSave
            {
                Cosmetics = [.. save.Cosmetics],
                Hideouts = [.. save.Hideouts],
                Counts = new(save.Counts),
            };
            next.Cosmetics.Add(box.Hash);
            next.Counts[box.Hash] = nextCount;

            try { BalanceJsonFile.Write(SaveFile(account), next, SaveJsonOptions, _log); }
            catch (BalanceSaveException ex)
            {
                _log($"[cosmetics] failed to persist mystery box drop for '{account}': {ex.Message}");
                return;
            }

            save.Cosmetics = next.Cosmetics;
            save.Counts = next.Counts;
            if (prevCount == 0)
            {
                if (Game.Mtx.ByHash(box.Hash) is { } baseRec)
                {
                    upsertId = baseRec.Id;
                    save.ConsumedBoxRecordIds?.Remove(baseRec.Id);
                }
            }
            else
            {
                uint copyId = CopyId(box, nextCount - 1);
                upsertId = copyId;
                save.ConsumedBoxRecordIds?.Remove(copyId);
            }
        }

        AccountCollectionChanged?.Invoke(account);

        if (player.HasClient && !player.Closed && !player.LeavingArea && Game.Mtx.ByHash(box.Hash) is { } record)
        {
            var toSend = upsertId is uint uid && uid != record.Id ? record with { Id = uid } : record;
            await Program.Send(player, InstanceMicrotransactions.RecordUpsert(toSend, false, false, d.NoticeInGame), $"balance-studio: mystery box {box.Name}");
        }

        var resolved = ResolveCosmeticTier(box, d);
        try
        {
            string src = how.Contains("strongbox", StringComparison.OrdinalIgnoreCase) ? "strongbox" : "monster";
            CosmeticDropped?.Invoke(new CosmeticDropFeedEvent(
                player,
                box.Name,
                "Mystery Box",
                resolved.Tier is int bt ? CosmeticTierUtil.Label(bt) : null,
                src,
                how,
                IsMysteryBox: true,
                ExtraTags: ["box_drop"]));
        }
        catch { }

        if (d.NoticeChat)
        {
            string tierTag = resolved.Tier is int bt ? $" [{CosmeticTierUtil.Label(bt)}]" : "";
            string countNote = nextCount > 1 ? $" (x{nextCount})" : "";
            await Program.PlayerOf(player).Tell($"* Mystery Box dropped: {box.Name}{tierTag}{countNote} ({how})");
        }
    }

    public async Task UnlockCosmeticAsync(Player player, CosmeticEntry c, string how)
    {
        if (IsMysteryBox(c))
        {
            await UnlockMysteryBoxAsync(player, c, how);
            return;
        }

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
        var resolved = ResolveCosmeticTier(c, d);
        string tierTag = resolved.Tier is int rt ? $" [{CosmeticTierUtil.Label(rt)}]" : "";
        string title = stackableDecoration
            ? $"Decoration{(gained == 1 ? "" : "s")}: {c.Name} x{gained}{(now > gained ? $" ({now} total)" : "")}"
            : fresh
                ? $"Cosmetic unlocked: {c.Name}{tierTag}{(now > 1 ? $" (x{now})" : "")}"
                : $"Already owned: {c.Name}";
        if (fresh)
        {
            try
            {
                string src = how.Contains("strongbox", StringComparison.OrdinalIgnoreCase) ? "strongbox" : "monster";
                CosmeticDropped?.Invoke(new CosmeticDropFeedEvent(
                    player,
                    c.Name,
                    c.Kind,
                    resolved.Tier is int t ? CosmeticTierUtil.Label(t) : null,
                    src,
                    how,
                    IsMysteryBox: false));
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
                int petTier = resolved.Tier ?? CosmeticTierUtil.MaxTier;
                extra = " " + PetAutoLootEngine.BuildPetUnlockChatSuffix(c, petTier, _state.Current.Cosmetics.Pets, ownedPets, srcLabel);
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
                await Game.UnlockHideoutForPlayer(player, areaId, $"balance-studio: {how}");
            else
                Game.UnlockAccountHideout(player, areaId);
        }
        uint? mtxHash = _hideoutMtxHashByRow.TryGetValue(h.Row, out uint mh) ? mh : null;
        await SendPlayerHideoutListsAsync(player, $"balance-studio: unlocked {h.Name}", mtxHash, d.NoticeInGame);
        var resolved = ResolveHideoutTier(h, d);
        if (fresh)
        {
            try
            {
                string src = how.Contains("strongbox", StringComparison.OrdinalIgnoreCase) ? "strongbox" : "monster";
                CosmeticDropped?.Invoke(new CosmeticDropFeedEvent(
                    player,
                    h.Name,
                    "Hideout",
                    resolved.Tier is int t ? CosmeticTierUtil.Label(t) : null,
                    src,
                    how,
                    IsMysteryBox: false));
            }
            catch { }
        }
        if (d.NoticeChat)
        {
            string tierTag = resolved.Tier is int rt ? $" [{CosmeticTierUtil.Label(rt)}]" : "";
            await Program.PlayerOf(player).Tell($"* {(fresh ? $"Hideout unlocked: {h.Name}{tierTag}" : $"Already owned: {h.Name}")} (Hideout - {how})");
        }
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
                bool isBox = IsMysteryBox(c);
                next.Cosmetics.Add(c.Hash);
                if (isBox)
                {
                    int prev = save.Cosmetics.Contains(c.Hash) ? Math.Max(1, next.Counts.GetValueOrDefault(c.Hash, 1)) : 0;
                    next.Counts[c.Hash] = Math.Min(127, prev + 1);
                }
                else if (c.Kind == "Hideout Item" && !_nonStackable.Contains(c.Hash))
                {
                    next.Counts[c.Hash] = Math.Max(next.Counts.GetValueOrDefault(c.Hash), Math.Clamp(Cfg.DecorationsMin, 1, 127));
                }
            }
            try { BalanceJsonFile.Write(SaveFile(account), next, SaveJsonOptions, _log); }
            catch (BalanceSaveException) { return false; }
            save.Cosmetics = next.Cosmetics;
            save.OwnedPetCount = null;
            save.Counts = next.Counts;
            save.ConsumedBoxRecordIds?.Clear();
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
                if (count <= 0) continue;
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
            foreach (var c in _cosmetics)
            {
                if (IsMysteryBox(c) || c.IsFakeMysteryBox) continue;
                save.Cosmetics.Add(c.Hash);
            }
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
            save.ConsumedBoxRecordIds?.Clear();
        }
        WriteAccount(account, save);
        foreach (var h in _hideouts)
            if (!IsMtxHideoutRow(h.Row) && AreaIdOfHideoutRow(h.Row) is { Length: > 0 } areaId
                && !string.Equals(areaId, HideoutCatalog.DefaultArea, StringComparison.OrdinalIgnoreCase))
                SetCoreAccountHideoutUnlocked(account, areaId, unlocked: false);
        PushHideoutsToOnlineAccount(account);
        AccountCollectionChanged?.Invoke(account);
    }

    // ---- Drop Hooks & Two-Stage Tiered Pool ---------------------------------------------------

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

    readonly record struct Choice(int Code, int Tier, int Weight, int Priced, int IntraTierWeight, uint Hash, bool Decoration, bool IsPet);

    sealed class DropPool
    {
        public readonly List<Choice> All = [], Pets = [];
        public readonly List<Choice>[] AllByTier = CreateBuckets();
        public readonly List<Choice>[] PetsByTier = CreateBuckets();

        static List<Choice>[] CreateBuckets()
        {
            var arr = new List<Choice>[CosmeticTierUtil.TierCount];
            for (int i = 0; i < arr.Length; i++) arr[i] = [];
            return arr;
        }

        public void Add(Choice entry)
        {
            int t = Math.Clamp(entry.Tier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier);
            All.Add(entry);
            AllByTier[t].Add(entry);
            if (entry.IsPet)
            {
                Pets.Add(entry);
                PetsByTier[t].Add(entry);
            }
        }
    }

    sealed class DropIndex(CosmeticDropsConfig config, PetAutoLootConfig petsConfig)
    {
        public readonly CosmeticDropsConfig Config = config;
        public readonly PetAutoLootConfig PetsConfig = petsConfig;
        public readonly DropPool Global = new();
        public readonly Dictionary<string, DropPool> Sources = new(StringComparer.Ordinal);
        public readonly List<Choice>[] MysteryBoxesByTier = CreateBoxBuckets();

        static List<Choice>[] CreateBoxBuckets()
        {
            var arr = new List<Choice>[CosmeticTierUtil.TierCount];
            for (int i = 0; i < arr.Length; i++) arr[i] = [];
            return arr;
        }

        public void Add(string? source, Choice entry)
        {
            Global.Add(entry);
            if (source is null) return;
            if (!Sources.TryGetValue(source, out var pool)) Sources[source] = pool = new();
            pool.Add(entry);
        }

        public void AddMysteryBox(Choice entry)
        {
            int t = Math.Clamp(entry.Tier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier);
            MysteryBoxesByTier[t].Add(entry);
        }
    }

    DropIndex EnsureIndex(out CosmeticDropsConfig d)
    {
        d = Cfg;
        var p = PetsCfg;
        var index = _index;
        if (!ReferenceEquals(index.Config, d) || !ReferenceEquals(index.PetsConfig, p))
        {
            lock (_poolGate)
            {
                d = Cfg;
                p = PetsCfg;
                if (!ReferenceEquals(_index.Config, d) || !ReferenceEquals(_index.PetsConfig, p))
                    _index = BuildIndex(d, p);
                index = _index;
            }
        }
        return index;
    }

    DropIndex BuildIndex(CosmeticDropsConfig d, PetAutoLootConfig p)
    {
        var index = new DropIndex(d, p);
        var ts = d.TierSystem ?? new CosmeticTierSystemConfig();
        foreach (var c in _cosmetics)
        {
            if (IsMysteryBox(c))
            {
                var boxRes = ResolveCosmeticTier(c, d, p);
                if (!boxRes.Excluded && boxRes.Tier is int bt)
                    index.AddMysteryBox(new(c.Index + 1, bt, Math.Max(1, c.Weight) * 100, Math.Max(1, c.Weight) * 100, Math.Max(1, c.Weight) * 100, c.Hash, false, false));
                continue;
            }
            if (!Droppable(c, d, p)) continue;
            var res = ResolveCosmeticTier(c, d, p);
            if (res.Excluded || res.Tier is not int tier) continue;
            int baseW = Weigh(c.Weight, c.Value, false, c.Kind, d);
            int legacyPricedW = Weigh(c.Weight, c.Value, true, c.Kind, d);
            int intraW = WeighIntraTier(c.Weight, c.Value, c.Kind, d, ts);
            index.Add(SourceOf(c, d), new(c.Index + 1, tier, baseW, legacyPricedW, intraW, c.Hash, c.Kind == "Hideout Item", IsPet(c)));
        }
        foreach (var h in _hideouts)
        {
            if (!Locked(h, d)) continue;
            var res = ResolveHideoutTier(h, d);
            if (res.Excluded || res.Tier is not int tier) continue;
            int baseW = Weigh(h.Weight, h.Value, false, null, d);
            int legacyPricedW = Weigh(h.Weight, h.Value, true, null, d);
            int intraW = WeighIntraTier(h.Weight, h.Value, null, d, ts);
            index.Add(ResolveSource(h.Source, d), new(HideoutCode + h.Row, tier, baseW, legacyPricedW, intraW, 0, false, false));
        }
        return index;
    }

    public int PickFrom(
        Player player,
        string? source,
        bool onlyNew,
        Random rng,
        bool hideouts = true,
        bool priced = false,
        bool petsOnly = false,
        int? minTier = null,
        int? maxTier = null,
        double[]? customTierWeights = null)
    {
        string account = AccountOf(player);
        var save = SaveOfAccount(account);
        lock (save)
        {
            return PickFromLocked(account, save, source, onlyNew, rng, hideouts, priced, petsOnly, allowPets: true, minTier, maxTier, customTierWeights, forceTiered: false);
        }
    }

    internal int PickFromAccount(
        string account,
        string? source,
        bool onlyNew,
        Random rng,
        bool hideouts = true,
        bool priced = false,
        bool petsOnly = false,
        bool allowPets = true,
        int? minTier = null,
        int? maxTier = null,
        double[]? customTierWeights = null,
        bool forceTiered = false)
    {
        var save = SaveOfAccount(account);
        lock (save)
        {
            return PickFromLocked(account, save, source, onlyNew, rng, hideouts, priced, petsOnly, allowPets, minTier, maxTier, customTierWeights, forceTiered);
        }
    }

    int PickFromLocked(
        string account,
        AccountCosmeticSave save,
        string? source,
        bool onlyNew,
        Random rng,
        bool hideouts,
        bool priced,
        bool petsOnly,
        bool allowPets,
        int? minTier,
        int? maxTier,
        double[]? customTierWeights,
        bool forceTiered)
    {
        var index = EnsureIndex(out var d);
        var pool = source is null ? index.Global : index.Sources.GetValueOrDefault(source);
        if (pool is null) return 0;

        var ts = d.TierSystem ?? new CosmeticTierSystemConfig();
        var coreRows = hideouts ? ReadCoreUnlockedHideoutRows(account) : null;
        int cap = d.DecorationsMin >= 100 ? Math.Min(127, d.DecorationsMin) : 127;
        int loTier = Math.Clamp(minTier ?? CosmeticTierUtil.MinTier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier);
        int hiTier = Math.Clamp(maxTier ?? CosmeticTierUtil.MaxTier, loTier, CosmeticTierUtil.MaxTier);

        bool IsEligible(Choice c)
        {
            if (c.Tier < loTier || c.Tier > hiTier) return false;
            if (!allowPets && c.IsPet) return false;
            if (c.Code >= HideoutCode)
            {
                int row = c.Code - HideoutCode;
                if (!hideouts || (onlyNew && (save.Hideouts.Contains(row) || (!IsMtxHideoutRow(row) && coreRows!.Contains(row))))) return false;
            }
            else if (onlyNew && save.Cosmetics.Contains(c.Hash)
                && (!c.Decoration || Math.Max(save.Counts.GetValueOrDefault(c.Hash), d.DecorationsMin) >= cap))
                return false;
            return true;
        }

        bool useTiered = forceTiered || customTierWeights is not null
            || string.Equals(ts.RollMode, "tiered", StringComparison.OrdinalIgnoreCase);

        if (useTiered)
        {
            var buckets = petsOnly ? pool.PetsByTier : pool.AllByTier;
            var tierRules = ts.Tiers is { Count: CosmeticTierUtil.TierCount } ? ts.Tiers : CosmeticTierSystemConfig.DefaultTiers();

            Span<long> bucketTotals = stackalloc long[CosmeticTierUtil.TierCount];
            Span<double> tierWeights = stackalloc double[CosmeticTierUtil.TierCount];
            double totalTierWeight = 0;

            for (int t = loTier; t <= hiTier; t++)
            {
                double tw = customTierWeights is not null && t < customTierWeights.Length
                    ? customTierWeights[t]
                    : tierRules[t].Weight;
                if (!double.IsFinite(tw) || tw <= 0) continue;

                long bSum = 0;
                var list = buckets[t];
                for (int i = 0; i < list.Count; i++)
                {
                    var entry = list[i];
                    if (IsEligible(entry)) bSum += entry.IntraTierWeight;
                }
                if (bSum <= 0) continue;

                bucketTotals[t] = bSum;
                tierWeights[t] = tw;
                totalTierWeight += tw;
            }

            if (totalTierWeight <= 0) return 0;

            // Stage 1: Pick non-empty tier proportionally to configured tier weights.
            double r = rng.NextDouble() * totalTierWeight;
            int chosenTier = -1;
            for (int t = loTier; t <= hiTier; t++)
            {
                if (bucketTotals[t] <= 0) continue;
                chosenTier = t;
                r -= tierWeights[t];
                if (r < 0) break;
            }
            if (chosenTier < 0) return 0;

            // Stage 2: Pick item inside chosen tier proportionally to item weight.
            long at = rng.NextInt64(bucketTotals[chosenTier]);
            var chosenList = buckets[chosenTier];
            for (int i = 0; i < chosenList.Count; i++)
            {
                var entry = chosenList[i];
                if (!IsEligible(entry)) continue;
                if ((at -= entry.IntraTierWeight) < 0) return entry.Code;
            }
            return 0;
        }
        else
        {
            var entries = petsOnly ? pool.Pets : pool.All;
            long total = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (IsEligible(entry)) total += priced ? entry.Priced : entry.Weight;
            }
            if (total == 0) return 0;
            long at = rng.NextInt64(total);
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (!IsEligible(entry)) continue;
                if ((at -= (priced ? entry.Priced : entry.Weight)) < 0) return entry.Code;
            }
            return 0;
        }
    }

    public CosmeticEntry? PickMysteryBox(Random rng)
    {
        var index = EnsureIndex(out var d);
        var ts = d.TierSystem ?? new CosmeticTierSystemConfig();
        var tierRules = ts.Tiers is { Count: CosmeticTierUtil.TierCount } ? ts.Tiers : CosmeticTierSystemConfig.DefaultTiers();

        Span<long> bucketTotals = stackalloc long[CosmeticTierUtil.TierCount];
        Span<double> tierWeights = stackalloc double[CosmeticTierUtil.TierCount];
        double totalTierWeight = 0;

        for (int t = 0; t < CosmeticTierUtil.TierCount; t++)
        {
            var list = index.MysteryBoxesByTier[t];
            if (list.Count == 0) continue;
            double tw = tierRules[t].Weight;
            if (!double.IsFinite(tw) || tw <= 0) tw = 1.0;
            long bSum = 0;
            for (int i = 0; i < list.Count; i++) bSum += list[i].Weight;
            if (bSum <= 0) continue;
            bucketTotals[t] = bSum;
            tierWeights[t] = tw;
            totalTierWeight += tw;
        }
        if (totalTierWeight <= 0) return null;

        double r = rng.NextDouble() * totalTierWeight;
        int chosenTier = -1;
        for (int t = 0; t < CosmeticTierUtil.TierCount; t++)
        {
            if (bucketTotals[t] <= 0) continue;
            chosenTier = t;
            r -= tierWeights[t];
            if (r < 0) break;
        }
        if (chosenTier < 0) return null;

        long at = rng.NextInt64(bucketTotals[chosenTier]);
        var chosenList = index.MysteryBoxesByTier[chosenTier];
        for (int i = 0; i < chosenList.Count; i++)
        {
            if ((at -= chosenList[i].Weight) < 0)
            {
                int idx = chosenList[i].Code - 1;
                return idx >= 0 && idx < _cosmetics.Count ? _cosmetics[idx] : null;
            }
        }
        return null;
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

    static int WeighIntraTier(int weight, int value, string? kind, CosmeticDropsConfig d, CosmeticTierSystemConfig ts)
    {
        double kindMult = kind switch
        {
            "Consumable" => Math.Max(0, d.ConsumableWeight),
            "Social Frame" or "Portrait" => Math.Max(0, d.PortraitWeight),
            _ => 1.0,
        };
        if (kindMult <= 0) return 0;
        double w = Math.Max(1, weight) * 100.0 * kindMult;
        if (ts.IntraTierPriceWeights && ts.IntraTierPriceStrength > 0 && value > 0)
            w *= Math.Pow(100.0 / (100.0 + value), Math.Max(0, ts.IntraTierPriceStrength));
        return Math.Max(1, (int)Math.Round(w));
    }

    internal static void OnConfirmedDrop(DropRoll roll, Action<DropRoll> award)
    {
        if (roll.Cancel) return;
        roll.OnAward(() => { if (!roll.Cancel) award(roll); });
    }

    internal static bool IsMapBoss(DropRoll roll) =>
        roll.Monster.Rarity == MonsterRarity.Unique && AtlasKeystoneMechanics.IsMapBoss(roll.Player, roll.Monster);

    void OnDrops(DropRoll roll)
    {
        if (Cfg.Enabled && _cosmetics.Count != 0) OnConfirmedDrop(roll, AwardCosmetics);
    }

    internal const int DrawNone = -1, DrawBox = -2, DrawMystery = -3;

    // One uniform variate. The best source sets P(success), overlaps affect only the
    // conditional distribution. An exhausted pool does not grant a second attempt.
    internal static int MainDraw(List<(CosmeticSource Source, double OneIn)>? sources,
        double box, double mystery, double quantity, double sample)
    {
        static double Weight(double oneIn) => oneIn > 0 && double.IsFinite(oneIn) ? 1 / oneIn : 0;
        double b = Weight(box), m = Weight(mystery);
        double total = b + m, best = Math.Max(b, m);
        if (sources != null)
            foreach (var entry in sources)
            {
                double w = Weight(entry.OneIn);
                total += w;
                best = Math.Max(best, w);
            }
        double chance = Math.Min(1, best * quantity);
        if (!(sample >= 0 && sample < chance) || !double.IsFinite(total)) return DrawNone;
        double ticket = sample / chance * total;
        if (sources != null)
            for (int i = 0; i < sources.Count; i++)
                if ((ticket -= Weight(sources[i].OneIn)) < 0) return i;
        return b > 0 && (ticket < b || m == 0) ? DrawBox : m > 0 ? DrawMystery : DrawNone;
    }
    void AwardCosmetics(DropRoll roll)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var d = Cfg;
        if (!d.Enabled || _cosmetics.Count == 0) return;
        bool mapBoss = IsMapBoss(roll);
        var player = roll.Player;
        var rng = Random.Shared;
        double quantity = d.ScaleWithIiq ? Math.Max(0, roll.Quantity) : 1.0;
        bool targeting = d.Mode is "hybrid" or "target";
        bool boxes = d.Mode is "hybrid" or "box";
        bool uber = IsUberEncounter(player, roll.Monster);
        bool pinnacle = roll.Monster.Rarity == MonsterRarity.Unique && IsPinnacleVariety(roll.Monster.VarietyId);

        var targets = targeting ? SourcesFor(player, roll.Monster, d, mapBoss) : null;
        int box = !boxes ? 0 : roll.Monster.Rarity switch
        {
            MonsterRarity.Unique => uber ? d.BoxUberBoss : pinnacle ? d.BoxPinnacle : mapBoss ? d.BoxMapBoss : d.BoxUnique,
            MonsterRarity.Rare => d.BoxRare,
            MonsterRarity.Magic => d.BoxMagic,
            _ => d.BoxNormal,
        };
        var mb = d.MysteryBoxes;
        int mystery = !d.AllowMysteryBoxes || _mysteryBoxes.Count == 0 || mb is null ? 0 : roll.Monster.Rarity switch
        {
            MonsterRarity.Unique => uber ? mb.UberBoss : pinnacle ? mb.Pinnacle : mapBoss ? mb.MapBoss : mb.Unique,
            MonsterRarity.Rare => mb.Rare,
            MonsterRarity.Magic => mb.Magic,
            _ => mb.Normal,
        };
        int draw = MainDraw(targets, box, mystery, quantity, rng.NextDouble());
        if (draw >= 0)
        {
            var source = targets![draw].Source;
            int code = PickFrom(player, source.Id, d.TargetOnlyNew, rng);
            if (code != 0) _ = Task.Run(() => UnlockCodeAsync(player, code, $"from {source.Label}"));
        }
        else if (draw == DrawBox)
        {
            int code = PickFrom(player, null, d.BoxOnlyNew, rng, hideouts: d.BoxIncludeHideouts, priced: true);
            if (code != 0) _ = Task.Run(() => UnlockCodeAsync(player, code, $"from {roll.Monster.Name}"));
        }
        else if (draw == DrawMystery && PickMysteryBox(rng) is { } droppedBox)
            _ = Task.Run(() => UnlockMysteryBoxAsync(player, droppedBox, $"from {roll.Monster.Name}"));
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

        if (d.AllowMysteryBoxes && _mysteryBoxes.Count > 0 && (d.MysteryBoxes?.Strongbox ?? 0) > 0
            && rng.Next(d.MysteryBoxes!.Strongbox) == 0)
        {
            if (PickMysteryBox(rng) is { } droppedBox)
                _ = Task.Run(() => UnlockMysteryBoxAsync(player, droppedBox, "from a strongbox"));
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
            string rollLbl = string.Equals(d.TierSystem?.RollMode, "legacy", StringComparison.OrdinalIgnoreCase)
                ? (ru ? "наследие по цене" : "legacy price")
                : (ru ? "по тирам T0–T6" : "tiered T0–T6");
            lines.Add(ru
                ? $"• Прогрессия косметики: ВКЛ (режим: {d.Mode}, выборка: {rollLbl}, Убер 1/{d.TargetUberBoss}, Пиннакл 1/{d.TargetPinnacle}, Босс карты 1/{d.TargetMapBoss}, Редкий 1/{d.TargetRare}, Ларец 1/{d.TargetStrongbox})"
                : $"• Cosmetic Drops: ON (mode: {d.Mode}, roll: {rollLbl}, Uber 1/{d.TargetUberBoss}, Pinnacle 1/{d.TargetPinnacle}, Map Boss 1/{d.TargetMapBoss}, Rare 1/{d.TargetRare}, Strongbox 1/{d.TargetStrongbox})");
            if (d.AllowMysteryBoxes)
            {
                var mb = d.MysteryBoxes ?? new MysteryBoxConfig();
                lines.Add(ru
                    ? $"  – Коробки (Mystery Boxes): ВКЛ (награды {CosmeticTierUtil.Label(mb.RewardMinTier)}–{CosmeticTierUtil.Label(mb.RewardMaxTier)}, Убер 1/{mb.UberBoss}, Босс карты 1/{mb.MapBoss}, Редкий 1/{mb.Rare}, Ларец 1/{mb.Strongbox})"
                    : $"  – Mystery Boxes: ON (rewards {CosmeticTierUtil.Label(mb.RewardMinTier)}–{CosmeticTierUtil.Label(mb.RewardMaxTier)}, Uber 1/{mb.UberBoss}, Map Boss 1/{mb.MapBoss}, Rare 1/{mb.Rare}, Strongbox 1/{mb.Strongbox})");
            }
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
                : (ru ? "Прогрессия по тирам T0–T6" : "Tiered progression T0–T6");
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
