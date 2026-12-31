using System.Globalization;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>
/// Full server-side Legacy of Phrecia Idol system hosted inside Balance Studio.
/// Stores Idols natively in the Atlas left side panel (row 62 / MapDeviceStorage1, 4x5 = 20 cells, Kind 0x0f),
/// requiring zero LECE or client-side mods.
/// </summary>
public sealed class IdolSystemService : IDisposable
{
    public const byte IdolRow = 62;           // MapDeviceStorage1 (4x5 Atlas side panel)
    public const byte LegacyLeceRow = 89;     // MapRelics1 (old LECE 32-cell board, for /idols rescue only)
    public const byte IdolInventoryKind = 0x0f;

    internal const string ModEffectNonUniqueKey = "bs.idol.mod_effect.non_unique";
    internal const string ModEffectPerModKey = "bs.idol.mod_effect.per_mod";
    internal const string ModEffectPer5QualityKey = "bs.idol.mod_effect.per_5q";

    internal static bool IsEarlyAtlasModEffectStat(uint statId) => statId is
        Stat.MapModEffectPlusPctForNonUniqueMaps
        or Stat.MapModEffectPlusPctPerMod
        or Stat.MapModEffectPlusPctPer5PctQuality;

    const string AtlasRelicClass = "AtlasRelic";
    const string FaustusNpcId = "Metadata/NPC/League/Kalguur/VillageFaustus";

    sealed record IdolBaseSpec(string BaseId, string GambleId, string Tag, int BaseMinAreaLevel, int DropWeight, double DefaultGoldMult);

    // Legacy of Phrecia base area-level thresholds (matching client.db BaseItemTypes.DropLevel):
    // Minor (1x1), Noble (2x1), Kamasan (1x2) -> 68+; Burial (3x1), Totemic (1x3) -> 75+; Conqueror (2x2) -> 81+.
    static readonly IdolBaseSpec[] BaseSpecs =
    [
        new("Metadata/Items/Relics/AtlasRelic1x1", "Metadata/Items/Relics/AtlasRelic1x1Gamble", "atlas_relic_small", 68, 40, 1.2),
        new("Metadata/Items/Relics/AtlasRelic1x2", "Metadata/Items/Relics/AtlasRelic1x2Gamble", "atlas_relic_medium", 68, 15, 1.6),
        new("Metadata/Items/Relics/AtlasRelic2x1", "Metadata/Items/Relics/AtlasRelic2x1Gamble", "atlas_relic_medium", 68, 15, 1.6),
        new("Metadata/Items/Relics/AtlasRelic1x3", "Metadata/Items/Relics/AtlasRelic1x3Gamble", "atlas_relic_large", 75, 10, 2.0),
        new("Metadata/Items/Relics/AtlasRelic3x1", "Metadata/Items/Relics/AtlasRelic3x1Gamble", "atlas_relic_large", 75, 10, 2.0),
        new("Metadata/Items/Relics/AtlasRelic2x2", "Metadata/Items/Relics/AtlasRelic2x2Gamble", "atlas_relic_very_large", 81, 10, 2.5),
    ];

    internal static int EffectiveBaseMinAreaLevel(int baseMinAreaLevel, IdolBalanceConfig cfg)
    {
        int minLevel = Math.Clamp(cfg.MinDropAreaLevel, 1, 100);
        if (minLevel < 68)
            return Math.Max(1, baseMinAreaLevel + (minLevel - 68));
        return Math.Max(minLevel, baseMinAreaLevel);
    }

    /// <summary>
    /// Rolls explicit modifiers strictly by Legacy of Phrecia / Jewel affix rules (dependent on rarity, never base size):
    /// - Magic: 1-2 explicit mods (max 1 prefix + 1 suffix).
    /// - Rare: 3-4 explicit mods (65% 3 / 35% 4, strictly max 2 prefixes + 2 suffixes).
    /// </summary>
    internal static Item RollIdolAffixes(Item raw, ItemRarity rarity, Random rng)
    {
        (int Count, int MaxEach) shape = rarity == ItemRarity.Rare
            ? (rng.Next(20) < 13 ? 3 : 4, 2)
            : (rng.Next(1, 3), 1);
        return Program.Rolls.Roll(raw, rarity, rng, shape: shape);
    }

    readonly BalanceStudioState _state;
    readonly IdolCatalogBridge _idolCatalog;
    readonly UniqueCatalogBridge _uniqueCatalog;
    readonly IdolBalanceHooks _idolHooks;
    readonly Action<string> _log;

    readonly Dictionary<uint, (string Name, int Limit)> _uniqueLimitsByHash = [];
    readonly Dictionary<uint, HashSet<string>> _statToAtlasFamilies = [];
    readonly Dictionary<string, double> _tagGoldMultipliers = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> _nightmareAreaIds = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<ushort> _nightmareAreaHashes = [];

    int _disposed;

    public IdolSystemService(
        BalanceStudioState state,
        IdolCatalogBridge idolCatalog,
        UniqueCatalogBridge uniqueCatalog,
        IdolBalanceHooks idolHooks,
        Action<string> log)
    {
        _state = state;
        _idolCatalog = idolCatalog;
        _uniqueCatalog = uniqueCatalog;
        _idolHooks = idolHooks;
        _log = log;

        LoadUniqueLimits();
        LoadAtlasFamilyStats();
        LoadGoldMultipliers();
        LoadNightmareMapAreas();
    }

    public IReadOnlySet<string> NightmareAreaIds => _nightmareAreaIds;
    public IReadOnlySet<ushort> NightmareAreaHashes => _nightmareAreaHashes;

    readonly List<IDisposable> _subs = [];

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        _subs.Add(GameEvents.InventorySlot.Add(ownerId, OnInventorySlot));
        _subs.Add(GameEvents.InventoryRefusal.Add(ownerId, OnInventoryRefusal));
        _subs.Add(GameEvents.InventoryPlacementRefusal.Add(ownerId, OnInventoryPlacementRefusal));
        _subs.Add(GameEvents.MapOpening.Add(ownerId, OnMapOpening));
        _subs.Add(GameHooks.MapAtlas.Add(ownerId, OnMapAtlas));
        _subs.Add(GameEvents.Drops.Add(ownerId, OnDrops));
        _subs.Add(GameEvents.Gambles.Add(ownerId, OnGambles));
        _subs.Add(GameEvents.BeyondMergeRadiusFinal.Add(ownerId, OnBeyondMergeRadiusFinal));
        _subs.Add(GameEvents.AdditionalRogueExiles.Add(ownerId, OnAdditionalRogueExiles));
        _subs.Add(InstanceEvents.AreaStats.Add(ownerId, OnAreaStats));
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        foreach (var sub in _subs) { try { sub.Dispose(); } catch { } }
        _subs.Clear();
    }

    // ---- Lookup table loaders ----

    void LoadUniqueLimits()
    {
        try
        {
            if (!ClientTables.Has("UniqueMapRelicLimits") || !ClientTables.Has("Words")) return;
            var limits = ClientTables.Table("UniqueMapRelicLimits");
            var words = ClientTables.Table("Words");
            foreach (var row in limits)
            {
                if (row.IntOrNull("Idol") is not int wordRow) continue;
                if (words.Row(wordRow) is not { } w || w.UIntOrNull("HASH32") is not uint hash32) continue;
                string name = w.TextOrNull("Text") ?? $"UniqueIdol#{wordRow}";
                int limit = row.IntOrNull("Limit") ?? 1;
                _uniqueLimitsByHash[hash32] = (name, Math.Max(1, limit));
            }
        }
        catch (Exception ex)
        {
            _log($"IdolSystemService: failed to load UniqueMapRelicLimits: {ex.Message}");
        }
    }

    // Diagnostic only. Do not suppress native map families or change the idol's effective stats.
    internal static ReadOnlySpan<uint> FragmentOverlapIds => [10261, 10503, 10555, 13520, 13874, 13888, 13920, 15726, 19935];

    internal object[] FragmentDiagnostics()
    {
        var result = new List<object>(FragmentOverlapIds.Length);
        foreach (uint id in FragmentOverlapIds)
        {
            var families = _statToAtlasFamilies.TryGetValue(id, out var set) ? set.Order(StringComparer.Ordinal).ToArray() : [];
            result.Add(new { Id = id, Name = Program.Stats?.Name(id) ?? "", Families = families, Source = "MapFragmentMods" });
        }
        return result.ToArray();
    }

    void LoadAtlasFamilyStats()
    {
        try
        {
            var blockFamilies = new HashSet<string>(Game.MapLeagueBlockFamilies, StringComparer.Ordinal);
            if (blockFamilies.Count == 0) return;

            void IndexTree(AtlasPassives? tree)
            {
                if (tree is null || !tree.Loaded) return;
                foreach (var node in tree.Nodes)
                {
                    string family = AtlasStats.Family(node);
                    if (string.IsNullOrEmpty(family) || !blockFamilies.Contains(family)) continue;
                    foreach (var st in node.Stats)
                    {
                        if (!_statToAtlasFamilies.TryGetValue(st.Key, out var set))
                        {
                            set = new HashSet<string>(StringComparer.Ordinal);
                            _statToAtlasFamilies[st.Key] = set;
                        }
                        set.Add(family);
                    }
                }
            }

            IndexTree(Game.AtlasPassiveNodes);
            IndexTree(Game.HardModeAtlasPassives);
        }
        catch (Exception ex)
        {
            _log($"IdolSystemService: failed to index Atlas family stats: {ex.Message}");
        }
    }

    void LoadGoldMultipliers()
    {
        foreach (var spec in BaseSpecs)
            _tagGoldMultipliers[spec.Tag] = spec.DefaultGoldMult;

        try
        {
            if (!ClientTables.Has("GoldPriceMultiFromTag") || !ClientTables.Has("Tags")) return;
            var tags = ClientTables.Table("Tags");
            foreach (var row in ClientTables.Table("GoldPriceMultiFromTag"))
            {
                if (row.IntOrNull("Tag") is not int tagRow) continue;
                string? tagId = tags.Row(tagRow)?.TextOrNull("Id");
                if (string.IsNullOrEmpty(tagId) || !_tagGoldMultipliers.ContainsKey(tagId)) continue;
                if (row.RealOrNull("Multiplier") is double mult && mult > 0)
                    _tagGoldMultipliers[tagId] = mult;
            }
        }
        catch
        {
            // Keep default multipliers on schema mismatch.
        }
    }

    /// <summary>
    /// Loads Tier 17 Nightmare Map WorldAreas directly from client.db's AtlasNode table using
    /// the exact rule from LocalExile's AtlasProgress (<c>__col36 &amp;&amp; !__col29</c>, fallback
    /// <c>IsNormalMap &amp;&amp; RequiresSpecificItem &amp;&amp; maxAreaLevel &gt;= 84</c>).
    /// In 3.29.3c this resolves to: Sanctuary, Citadel, Fortress, Abomination, Ziggurat.
    /// </summary>
    void LoadNightmareMapAreas()
    {
        try
        {
            if (!ClientTables.Has("AtlasNode") || !ClientTables.Has("WorldAreas")) return;
            var atlasNodes = ClientTables.Table("AtlasNode");
            var worldAreas = ClientTables.Table("WorldAreas");

            void AddAreaRow(int areaRow)
            {
                if (areaRow < 0 || areaRow >= worldAreas.Count) return;
                var wa = worldAreas[areaRow];
                if (wa.TextOrNull("Id") is { Length: > 0 } id)
                    _nightmareAreaIds.Add(id);
                if (wa.IntOrNull("HASH16") is int h && h > 0 && h <= ushort.MaxValue)
                    _nightmareAreaHashes.Add((ushort)h);
            }

            foreach (var row in atlasNodes)
            {
                int? a1 = row.IntOrNull("Area1");
                int? a2 = row.IntOrNull("Area2");
                int maxLevel = 0;
                if (a1 is int r1 && r1 >= 0 && r1 < worldAreas.Count)
                    maxLevel = Math.Max(maxLevel, worldAreas[r1].IntOrNull("AreaLevel") ?? 0);
                if (a2 is int r2 && r2 >= 0 && r2 < worldAreas.Count)
                    maxLevel = Math.Max(maxLevel, worldAreas[r2].IntOrNull("AreaLevel") ?? 0);

                bool isNormal = row.BoolOrNull("IsNormalMap") == true;
                bool requiresSpecific = row.BoolOrNull("RequiresSpecificItem") == true;
                bool isNormalBonus = row.BoolOrNull("__col29") ?? (isNormal && !requiresSpecific);
                bool isNightmare = row.BoolOrNull("__col36") is bool col36
                    ? col36 && !isNormalBonus
                    : isNormal && requiresSpecific && maxLevel >= 84;

                if (!isNightmare) continue;
                if (a1 is int validA1) AddAreaRow(validA1);
                if (a2 is int validA2) AddAreaRow(validA2);
            }
        }
        catch (Exception ex)
        {
            _log($"IdolSystemService: failed to load Nightmare map areas: {ex.Message}");
        }
    }

    internal bool IsNightmareArea(MapDevice.MapArea? area) =>
        area is not null
        && ((!string.IsNullOrEmpty(area.Id) && _nightmareAreaIds.Contains(area.Id))
            || (area.Hash16 != 0 && _nightmareAreaHashes.Contains(area.Hash16)));

    internal bool IsNightmareRun(MapDevice.Run? run) =>
        run is { Atlas: true } && IsNightmareArea(run.Area);

    internal bool CanDropInContext(IdolBalanceConfig cfg, MapDevice.Run? run, int areaLevel)
    {
        if (!cfg.Enabled || cfg.DropRate <= 0) return false;
        int minLevel = Math.Clamp(cfg.MinDropAreaLevel, 1, 100);
        if (areaLevel < minLevel) return false;

        if (cfg.DropOnlyInNightmareMaps)
            return IsNightmareRun(run);

        if (minLevel >= 68)
            return run is { Atlas: true };

        // Below 68, allow Idol drops in any qualifying zone (campaign acts, side areas, and maps).
        return true;
    }

    static int EffectiveAreaLevel(MapDevice.Run? run, Player player, int monsterLevel)
    {
        if (run is { Area.Level: > 0 }) return run.Area.Level;
        int areaLvl = ServerLevels.AreaLevel(player.Layout.Id);
        return areaLvl > 0 ? areaLvl : monsterLevel;
    }

    // ---- Row 62 native 4x5 storage hooks ----

    static bool IsAtlasRelic(Item item)
    {
        var bt = Program.Items.ByHash(item.TypeHash);
        return bt is not null && string.Equals(bt.Class, AtlasRelicClass, StringComparison.OrdinalIgnoreCase);
    }

    InstanceInventories.Slot? OnInventorySlot(Player player, InstanceInventories.Slot slot)
    {
        if (!_state.Current.Idols.Enabled) return null;
        return slot.Row == IdolRow ? slot with { Kind = IdolInventoryKind } : null;
    }

    string? OnInventoryRefusal(Player player, byte row, Item item)
    {
        if (!_state.Current.Idols.Enabled || row != IdolRow) return null;
        return IsAtlasRelic(item) ? null : "only Idols go in the Idol inventory";
    }

    string? OnInventoryPlacementRefusal(InventoryPlacement placement)
    {
        if (!_state.Current.Idols.Enabled || placement.Row != IdolRow) return null;
        if (!IsAtlasRelic(placement.Item))
            return "only Idols go in the Idol inventory";

        if (CheckUniqueLimit(placement.Player, placement.Item, placement.Replaced?.Id) is { } limitReason)
            return limitReason;

        return null;
    }

    string? CheckUniqueLimit(Player player, Item incoming, uint? ignoredItemId)
    {
        if (incoming.Rarity != ItemRarity.Unique || incoming.NameWords.Count == 0) return null;
        uint nameHash = incoming.NameWords[0];
        if (!_uniqueLimitsByHash.TryGetValue(nameHash, out var lim) || lim.Limit <= 0) return null;

        int existing = 0;
        foreach (var entry in Game.ItemsOf(player).Items(IdolRow))
        {
            if (ignoredItemId is uint ign && entry.Id == ign) continue;
            if (entry.Item.Rarity == ItemRarity.Unique
                && entry.Item.NameWords.Count > 0
                && entry.Item.NameWords[0] == nameHash)
            {
                existing++;
            }
        }

        return existing >= lim.Limit ? $"this unique Idol is limited to {lim.Limit}" : null;
    }

    // ---- Map Opening: apply identified Idols from row 62 ----

    void OnMapOpening(MapOpening request)
    {
        var cfg = _state.Current.Idols;
        if (!cfg.Enabled) return;
        if (request.Campaign || request.Opening is not { Area.UsesAtlas: true } opening) return;

        var (idolCount, idolStats, families) = CollectRow62IdolStats(request.Player, cfg);
        if (idolCount == 0 || (idolStats.Count == 0 && families.Count == 0)) return;

        request.Opening = ApplyIdolStatsToOpening(opening, idolStats, families);
    }

    /// <summary>
    /// Routes regular Idol stats into <see cref="MapMods.Fragments"/> while routing the three
    /// <c>MapModEffect</c> stat families (<c>MapRelicMapNonUniqueModEffect1</c>,
    /// <c>MapRelicMapModEffectPerMapMod1</c>, <c>MapRelicMapModEffectPerFiveQuality1</c>)
    /// exclusively through <see cref="MapDevice.Opening.ContentData"/> into early
    /// <see cref="GameHooks.MapAtlas"/> composition — preventing double-counting with Fragments.
    /// </summary>
    internal static MapDevice.Opening ApplyIdolStatsToOpening(
        MapDevice.Opening opening,
        IReadOnlyDictionary<uint, int> idolStats,
        IReadOnlySet<string> families)
    {
        var nextMods = opening.Mods;
        int earlyNonUnique = 0;
        int earlyPerMod = 0;
        int earlyPer5Quality = 0;

        if (idolStats.Count > 0)
        {
            var merged = new Dictionary<uint, int>(idolStats.Count);
            foreach (var (statId, delta) in idolStats)
            {
                if (delta == 0) continue;
                if (statId == Stat.MapModEffectPlusPctForNonUniqueMaps)
                {
                    earlyNonUnique = (int)Math.Clamp((long)earlyNonUnique + delta, int.MinValue, int.MaxValue);
                    continue;
                }
                if (statId == Stat.MapModEffectPlusPctPerMod)
                {
                    earlyPerMod = (int)Math.Clamp((long)earlyPerMod + delta, int.MinValue, int.MaxValue);
                    continue;
                }
                if (statId == Stat.MapModEffectPlusPctPer5PctQuality)
                {
                    earlyPer5Quality = (int)Math.Clamp((long)earlyPer5Quality + delta, int.MinValue, int.MaxValue);
                    continue;
                }

                int cur = nextMods.Fragments.GetValueOrDefault(statId);
                merged[statId] = (int)Math.Clamp((long)cur + delta, int.MinValue, int.MaxValue);
            }
            if (merged.Count > 0)
                nextMods = nextMods.WithFragmentStats(merged);
        }

        if (families.Count > 0)
            nextMods = WithAtlasFamilies(nextMods, families);

        var nextContentData = opening.ContentData;
        if (earlyNonUnique != 0 || earlyPerMod != 0 || earlyPer5Quality != 0)
        {
            var data = nextContentData is { Count: > 0 }
                ? new Dictionary<string, string>(nextContentData, StringComparer.Ordinal)
                : new Dictionary<string, string>(StringComparer.Ordinal);
            AddContentInt(data, ModEffectNonUniqueKey, earlyNonUnique);
            AddContentInt(data, ModEffectPerModKey, earlyPerMod);
            AddContentInt(data, ModEffectPer5QualityKey, earlyPer5Quality);
            nextContentData = data;
        }

        return opening with { Mods = nextMods, ContentData = nextContentData };
    }

    static void AddContentInt(Dictionary<string, string> data, string key, int delta)
    {
        if (delta == 0) return;
        int existing = data.TryGetValue(key, out var raw)
            && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
            ? parsed
            : 0;
        int total = (int)Math.Clamp((long)existing + delta, int.MinValue, int.MaxValue);
        if (total != 0)
            data[key] = total.ToString(CultureInfo.InvariantCulture);
        else
            data.Remove(key);
    }

    void OnMapAtlas(string? league, MapDevice.Run map, IReadOnlyList<AtlasPassives.Node> nodes, Dictionary<uint, int> atlas)
    {
        if (_disposed != 0 || !_state.Current.Idols.Enabled) return;
        ApplyEarlyModEffectToAtlas(map, atlas);
    }

    /// <summary>
    /// Injects Idol <c>MapModEffect</c> bonuses into the early Atlas stat dictionary before
    /// <see cref="AtlasStats.ModEffect"/> scales explicit map modifiers (for both live area stats and display stats).
    /// </summary>
    internal static void ApplyEarlyModEffectToAtlas(MapDevice.Run map, Dictionary<uint, int> atlas)
    {
        var data = map.ContentData;
        if (data is null || data.Count == 0) return;

        static int ReadInt(IReadOnlyDictionary<string, string> src, string key) =>
            src.TryGetValue(key, out var raw)
            && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val)
                ? val : 0;

        static void AddClamped(Dictionary<uint, int> target, uint statId, long delta)
        {
            if (delta == 0) return;
            target[statId] = (int)Math.Clamp((long)target.GetValueOrDefault(statId) + delta, int.MinValue, int.MaxValue);
        }

        int nonUnique = ReadInt(data, ModEffectNonUniqueKey);
        int perMod = ReadInt(data, ModEffectPerModKey);
        int per5Quality = ReadInt(data, ModEffectPer5QualityKey);

        AddClamped(atlas, Stat.MapModEffectPlusPctForNonUniqueMaps, nonUnique);
        AddClamped(atlas, Stat.MapModEffectPlusPctPerMod, perMod);

        if (per5Quality != 0)
        {
            bool isUniqueMap = map.Mods.MapRarity == ItemRarity.Unique || map.Area.IsUniqueMapArea;
            if (!isUniqueMap)
            {
                int steps = Math.Max(0, (int)map.Mods.Quality) / 5;
                if (steps > 0)
                    AddClamped(atlas, Stat.MapModEffectPlusPctForNonUniqueMaps, (long)per5Quality * steps);
            }
        }
    }

    internal (int IdolCount, Dictionary<uint, int> Stats, HashSet<string> Families) CollectRow62IdolStats(Player player, IdolBalanceConfig cfg)
    {
        var stats = new Dictionary<uint, int>();
        var families = new HashSet<string>(StringComparer.Ordinal);
        int idolCount = 0;

        foreach (var slot in Game.ItemsOf(player).Items(IdolRow))
        {
            var item = slot.Item;
            if (!item.Identified || !IsAtlasRelic(item)) continue;

            bool isUnique = item.Rarity == ItemRarity.Unique;
            if (isUnique && !cfg.EnableUniqueIdols) continue;
            idolCount++;

            foreach (var itemMod in item.Mods)
            {
                if (!isUnique && itemMod.Section == ModSection.Explicit)
                {
                    var catEntry = _idolCatalog.ByHash(itemMod.Hash);
                    if (catEntry is not null && cfg.ModsById.TryGetValue(catEntry.ModId, out var ov) && ov.Disabled)
                        continue;
                }

                var modDef = Program.Items.Mods.ByHash(itemMod.Hash);
                if (modDef is null) continue;

                int n = Math.Min(modDef.Stats.Count, itemMod.Values.Count);
                for (int i = 0; i < n; i++)
                {
                    int val = itemMod.Values[i];
                    if (val == 0) continue;
                    uint statId = modDef.Stats[i].Id;
                    stats[statId] = checked(stats.GetValueOrDefault(statId) + val);

                    if (_statToAtlasFamilies.TryGetValue(statId, out var fams))
                        foreach (string f in fams) families.Add(f);
                }
            }
        }

        return (idolCount, stats, families);
    }

    static MapMods WithAtlasFamilies(MapMods mods, IReadOnlySet<string> addedFamilies)
    {
        if (addedFamilies.Count == 0) return mods;
        var merged = mods.AtlasFamilies.Count == 0
            ? addedFamilies.ToHashSet(StringComparer.Ordinal)
            : mods.AtlasFamilies.Union(addedFamilies, StringComparer.Ordinal).ToHashSet(StringComparer.Ordinal);

        return new MapMods(mods.Stats, mods.Quality)
        {
            ExplicitMods = mods.ExplicitMods,
            ExplicitModKinds = mods.ExplicitModKinds,
            Implicit = mods.Implicit,
            Fragments = mods.Fragments,
            FragmentCount = mods.FragmentCount,
            ScarabCount = mods.ScarabCount,
            ScarabKinds = mods.ScarabKinds,
            MapRarity = mods.MapRarity,
            Corrupted = mods.Corrupted,
            AtlasFamilies = merged,
            ContentFlags = mods.ContentFlags,
        };
    }

    // ---- Drops in maps ----

    void OnDrops(DropRoll roll)
    {
        var cfg = _state.Current.Idols;
        if (!cfg.Enabled || cfg.DropRate <= 0) return;

        var run = Game.MapRunOf(roll.Player);
        int areaLevel = EffectiveAreaLevel(run, roll.Player, roll.Monster.Level);
        if (!CanDropInContext(cfg, run, areaLevel)) return;

        var rng = Game.AreaRng(roll.Player);
        int drops = RollCount(cfg, roll.Monster.Rarity, roll.Quantity, rng);
        int ilvl = DropLevel(roll.Monster.Level, roll.Monster.Rarity);
        for (int i = 0; i < drops; i++)
            if (RollDroppedIdol(ilvl, roll.Rarity, cfg, rng, areaLevel) is { } idol)
                roll.Made.Add(idol);
    }

    internal static int DropLevel(int level, MonsterRarity rarity) =>
        Math.Clamp(level + (rarity switch
        {
            MonsterRarity.Unique or MonsterRarity.Rare => 2,
            MonsterRarity.Magic => 1,
            _ => 0,
        }), 1, 100);

    internal static double ExpectedCount(IdolBalanceConfig cfg, MonsterRarity rarity, double quantity)
    {
        if (!cfg.Enabled || cfg.DropRate <= 0 || quantity <= 0) return 0;
        double weight = rarity switch
        {
            MonsterRarity.Unique => 1,
            MonsterRarity.Rare => 0.125,
            MonsterRarity.Magic => 0.005,
            _ => 0,
        };
        return Math.Min(5, weight * cfg.DropRate);
    }

    internal static int RollCount(IdolBalanceConfig cfg, MonsterRarity rarity, double quantity, Random rng)
    {
        double expected = ExpectedCount(cfg, rarity, quantity);
        int whole = (int)expected;
        return whole + (expected > whole && rng.NextDouble() < expected - whole ? 1 : 0);
    }

    internal Item? RollDroppedIdol(int itemLevel, double rarityMult, IdolBalanceConfig cfg, Random rng)
        => RollDroppedIdol(itemLevel, rarityMult, cfg, rng, areaLevel: itemLevel);

    internal Item? RollDroppedIdol(int itemLevel, double rarityMult, IdolBalanceConfig cfg, Random rng, int areaLevel)
    {
        int effectiveIlvl = Math.Clamp(Math.Max(68, itemLevel), 68, 100);

        if (cfg.EnableUniqueIdols
            && cfg.UniqueDropChance > 0
            && _idolCatalog.UniqueIdols.Count > 0
            && rng.NextDouble() < cfg.UniqueDropChance)
        {
            var picked = _idolCatalog.UniqueIdols[rng.Next(_idolCatalog.UniqueIdols.Count)];
            var uniqueItem = _uniqueCatalog.CreateUniqueItem(picked, rng);
            if (uniqueItem is not null)
                return uniqueItem with { ItemLevel = (byte)effectiveIlvl, Identified = false };
        }

        var spec = PickRandomBase(areaLevel, cfg, rng);
        if (spec is null) return null;
        var bt = Program.Items.ById(spec.BaseId);
        if (bt is null) return null;

        double rareChance = Math.Clamp(0.35 * Math.Max(0.5, rarityMult), 0.10, 0.85);
        var rarity = rng.NextDouble() < rareChance ? ItemRarity.Rare : ItemRarity.Magic;

        var raw = ItemCatalog.Create(bt, random: rng) with
        {
            ItemLevel = (byte)effectiveIlvl,
            Rarity = rarity,
            Identified = false,
        };
        var rolled = RollIdolAffixes(raw, rarity, rng) with { Identified = false };
        return _idolHooks.FilterDisabledMods(rolled, rng, cfg);
    }

    static IdolBaseSpec? PickRandomBase(int areaLevel, IdolBalanceConfig cfg, Random rng)
    {
        int totalWeight = 0;
        for (int i = 0; i < BaseSpecs.Length; i++)
        {
            if (areaLevel >= EffectiveBaseMinAreaLevel(BaseSpecs[i].BaseMinAreaLevel, cfg))
                totalWeight += BaseSpecs[i].DropWeight;
        }
        if (totalWeight <= 0) return null;

        int r = rng.Next(totalWeight);
        int acc = 0;
        for (int i = 0; i < BaseSpecs.Length; i++)
        {
            var spec = BaseSpecs[i];
            if (areaLevel < EffectiveBaseMinAreaLevel(spec.BaseMinAreaLevel, cfg)) continue;
            acc += spec.DropWeight;
            if (r < acc) return spec;
        }
        return null;
    }

    // ---- Faustus Black Market gamble tab ----

    void OnGambles(GambleWindow window)
    {
        var cfg = _state.Current.Idols;
        if (!cfg.Enabled || !cfg.FaustusGambleEnabled) return;
        if (!string.Equals(window.Npc, FaustusNpcId, StringComparison.OrdinalIgnoreCase)) return;

        int priceLevel = Math.Clamp(window.PriceLevel, 4, 83);
        double baseGold = 42.97 * Math.Pow(1.047, priceLevel) * 1.5;

        foreach (var spec in BaseSpecs)
        {
            var shown = Program.Items.ById(spec.GambleId);
            var target = Program.Items.ById(spec.BaseId);
            if (shown is null || target is null) continue;

            double mult = _tagGoldMultipliers.GetValueOrDefault(spec.Tag, spec.DefaultGoldMult);
            uint gold = (uint)Math.Max(100, Math.Truncate(baseGold * mult));
            int charLevel = window.CharacterLevel;

            window.Offers.Add(new GambleOffer(
                shown,
                gold,
                rng => RollGambledIdol(target, charLevel, rng),
                Tab: "Idols"));
        }
    }

    internal Item? RollGambledIdol(ItemCatalog.BaseType target, int characterLevel, Random rng)
        => RollGambledIdol(target, characterLevel, rng, _state.Current.Idols);

    internal Item? RollGambledIdol(ItemCatalog.BaseType target, int characterLevel, Random rng, IdolBalanceConfig cfg)
    {
        int ilvl = Math.Clamp(Math.Max(68, characterLevel), 68, 84);

        // Unique Idols are all Minor Idol (1x1) bases
        if (cfg.EnableUniqueIdols
            && string.Equals(target.Id, "Metadata/Items/Relics/AtlasRelic1x1", StringComparison.OrdinalIgnoreCase)
            && cfg.UniqueDropChance > 0
            && _idolCatalog.UniqueIdols.Count > 0
            && rng.NextDouble() < cfg.UniqueDropChance)
        {
            var picked = _idolCatalog.UniqueIdols[rng.Next(_idolCatalog.UniqueIdols.Count)];
            var uniqueItem = _uniqueCatalog.CreateUniqueItem(picked, rng);
            if (uniqueItem is not null)
                return uniqueItem with { ItemLevel = (byte)ilvl, Identified = true };
        }

        var rarity = rng.NextDouble() < 0.70 ? ItemRarity.Rare : ItemRarity.Magic;
        var raw = ItemCatalog.Create(target, random: rng) with
        {
            ItemLevel = (byte)ilvl,
            Rarity = rarity,
            Identified = true,
        };
        var rolled = RollIdolAffixes(raw, rarity, rng) with { Identified = true };
        return _idolHooks.FilterDisabledMods(rolled, rng, cfg);
    }

    // ---- Special Idol map stats ----

    int OnBeyondMergeRadiusFinal(Player player, Func<uint, int> areaStat)
    {
        if (!_state.Current.Idols.Enabled) return 0;
        return areaStat(Stat.MapBeyondPortalSearchRadiusPlusPctFinal);
    }

    int OnAdditionalRogueExiles(Player player, Func<uint, int> areaStat, Random rng)
    {
        if (!_state.Current.Idols.Enabled) return 0;
        int pct = areaStat(Stat.MapSpawn20AdditionalExilesChancePct);
        if (pct <= 0) return 0;
        int triggers = pct / 100 + (rng.Next(100) < (pct % 100) ? 1 : 0);
        return triggers * 20;
    }

    IReadOnlyDictionary<uint, int>? OnAreaStats(AreaStatsRequest request)
    {
        var cfg = _state.Current.Idols;
        if (!cfg.Enabled || cfg.EnableAtlasTree) return null;
        return new Dictionary<uint, int> { [Stat.LeagueEnableAtlasRelics] = 1 };
    }

    // ---- Chat commands: /idols and /idols rescue ----

    public async Task HandleCommandAsync(Player player, string[] args)
    {
        string sub = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "status";
        if (sub == "rescue")
        {
            await RescueLegacyRow89Async(player);
            return;
        }

        await SendStatusAsync(player);
    }

    async Task SendStatusAsync(Player player)
    {
        var who = Program.PlayerOf(player);
        var cfg = _state.Current.Idols;
        var inv = Game.ItemsOf(player);

        var row62Items = inv.Items(IdolRow);
        int totalIdols = 0;
        int identifiedIdols = 0;
        int occupiedCells = 0;
        foreach (var entry in row62Items)
        {
            if (!IsAtlasRelic(entry.Item)) continue;
            totalIdols++;
            if (entry.Item.Identified) identifiedIdols++;
            var (w, h) = IdolCatalogBridge.DimensionsOf(entry.Item);
            occupiedCells += w * h;
        }

        var (_, stats, families) = CollectRow62IdolStats(player, cfg);
        int legacyCount = inv.Items(LegacyLeceRow).Count;

        string stateStr = cfg.Enabled ? "ON" : "OFF";
        string atlasStr = cfg.EnableAtlasTree ? "Atlas tree kept beside Idols" : "Atlas tree replaced by Idols";
        string uniqueOdds = !cfg.EnableUniqueIdols
            ? "OFF"
            : cfg.UniqueDropChance > 0 ? $"1/{Math.Max(1, (int)Math.Round(1.0 / cfg.UniqueDropChance))}" : "0%";
        string dropGate = cfg.DropOnlyInNightmareMaps
            ? $" | Drop gate: Nightmare maps only, lvl {cfg.MinDropAreaLevel}+"
            : $" | Min area lvl: {cfg.MinDropAreaLevel}+";
        await who.Tell(
            $"[Idols] System: {stateStr} ({atlasStr}) | Drop rate: x{cfg.DropRate:0.##} (unique {uniqueOdds}){dropGate} | Faustus: {(cfg.FaustusGambleEnabled ? "ON" : "OFF")}\n"
            + $"[Idols] Atlas 4x5 panel (row 62): {totalIdols} Idol(s) ({occupiedCells}/20 cells), {identifiedIdols} identified, {stats.Count} active map stat(s)"
            + (families.Count > 0 ? $", families: {string.Join(", ", families.Order())}" : ""));

        if (stats.Count > 0)
        {
            var top = stats
                .OrderByDescending(kv => Math.Abs(kv.Value))
                .Take(12)
                .Select(kv => $"{Program.Stats.Name(kv.Key)}={kv.Value:+#;-#;0}");
            string more = stats.Count > 12 ? $" (+{stats.Count - 12} more)" : "";
            await who.Tell($"[Idols] Active stats: {string.Join(", ", top)}{more}");
        }
        else if (totalIdols > 0 && identifiedIdols == 0)
        {
            await who.Tell("[Idols] Identify your placed Idols so their modifiers apply to maps.");
        }
        else
        {
            await who.Tell("[Idols] Tip: open the Atlas (G) and place Idols in the left 4x5 side panel.");
        }

        if (legacyCount > 0)
        {
            await who.Tell($"[Idols] Notice: {legacyCount} item(s) still remain in legacy row 89. Run /idols rescue to move them safely into row 62 / your inventory.");
        }
    }

    internal (byte Row, InventoryItem Added)? RescueOne(Player player, PlayerInventories inv, InventoryItem expected)
        => Saves.Atomically<(byte, InventoryItem)?>(() =>
        {
            var source = inv.Items(LegacyLeceRow).FirstOrDefault(i => i.Id == expected.Id);
            if (source is null || source != expected || inv.IsOffered(source.Id)
                || Game.ShapeOf(source.Item) is not { } shape) return null;

            byte row = IdolRow;
            var cell = IsAtlasRelic(source.Item) && CheckUniqueLimit(player, source.Item, null) is null
                ? inv.FreeCell(row, shape.Width, shape.Height, Game.ShapeOf) : null;
            if (cell is null)
            {
                row = PlayerInventories.MainInventory;
                cell = inv.FreeCell(row, shape.Width, shape.Height, Game.ShapeOf);
            }
            if (cell is not { } target || inv.Remove(LegacyLeceRow, source.Id) is not { } removed) return null;
            if (removed != source) throw new InvalidOperationException("Legacy item changed during rescue.");
            return (row, inv.Add(row, target.X, target.Y, removed.Item));
        });

    async Task RescueLegacyRow89Async(Player player)
    {
        var who = Program.PlayerOf(player);
        var inv = Game.ItemsOf(player);
        var legacyItems = inv.Items(LegacyLeceRow);

        if (legacyItems.Count == 0)
        {
            await who.Tell("[Idols] No items found in legacy row 89 to rescue.");
            return;
        }

        var removedFrom89 = new List<uint>();
        var addedTo62 = new List<InventoryItem>();
        var addedToMain = new List<InventoryItem>();
        int remaining = 0;

        foreach (var entry in legacyItems)
        {
            if (RescueOne(player, inv, entry) is not { } moved)
            {
                remaining++;
                continue;
            }
            removedFrom89.Add(entry.Id);
            if (moved.Row == IdolRow) addedTo62.Add(moved.Added);
            else addedToMain.Add(moved.Added);
        }

        if (removedFrom89.Count > 0)
        {
            await Program.Send(
                player,
                InstanceItems.InventoryChange(PlayerInventories.InventoryId(LegacyLeceRow), inv.NextRevision(LegacyLeceRow), removedFrom89, []),
                $"0x00bf idols rescue: removed {removedFrom89.Count} item(s) from row 89");
            await NotifyInventoryChangedAsync(player, LegacyLeceRow);
        }

        if (addedTo62.Count > 0)
        {
            await Program.Send(
                player,
                InstanceItems.InventoryChange(PlayerInventories.InventoryId(IdolRow), inv.NextRevision(IdolRow), [], addedTo62),
                $"0x00bf idols rescue: added {addedTo62.Count} idol(s) to row 62");
            await NotifyInventoryChangedAsync(player, IdolRow);
        }

        if (addedToMain.Count > 0)
        {
            await Program.Send(
                player,
                InstanceItems.InventoryChange(PlayerInventories.InventoryId(PlayerInventories.MainInventory), inv.NextRevision(PlayerInventories.MainInventory), [], addedToMain),
                $"0x00bf idols rescue: added {addedToMain.Count} item(s) to main inventory");
            await NotifyInventoryChangedAsync(player, PlayerInventories.MainInventory);
        }

        if (remaining > 0)
        {
            await who.Tell($"[Idols] Rescued {addedTo62.Count} to Atlas 4x5 panel (row 62) and {addedToMain.Count} to inventory; {remaining} item(s) remained in legacy row 89 (make space and run /idols rescue again).");
        }
        else
        {
            await who.Tell($"[Idols] Rescue complete: moved {addedTo62.Count} to Atlas 4x5 panel (row 62) and {addedToMain.Count} to main inventory. Legacy row 89 is now empty.");
        }
    }

    async Task NotifyInventoryChangedAsync(Player player, byte row)
    {
        foreach (var (owner, run) in GameEvents.InventoryChanged.Subscribers(player))
        {
            try { await run(player, row); }
            catch (Exception ex) { _log($"IdolSystemService InventoryChanged ({owner}) failed: {ex.Message}"); }
        }
    }
}
