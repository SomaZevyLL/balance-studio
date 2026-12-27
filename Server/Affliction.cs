using GameServer.Core;
using System.Net;
using System.Text.Json.Serialization;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record AfflictionConfig(bool Enabled = false, bool EnableTWWT = true,
    double TwwtDropWeight = 0.0605, int TwwtMinAreaLevel = 80, double TwwtDropChance = 0.02,
    bool EnableCharms = true, double CharmDropRate = 0.001, int CharmMinAreaLevel = 68,
    bool CharmTwoModifiers = true, bool ExcludeInertModifiers = true,
    bool Huntress = true, bool WildwoodCommand = false, bool ForestTrials = true,
    bool ForestOverride = true, int ForestMinLevel = 68, int ForestChancePct = 25,
    bool GlobalCharms = true, int ForestCharmChancePct = 25, bool ForestCampaign = false,
    bool EnablePrimalist = true, bool EnableWarden = false, bool EnableWarlock = false,
    bool AllowFreeClassSwitch = true, bool FixOathOfTheMajiBootsSpeed = true,
    int RoomWeightPrimalist = 100, int RoomWeightWarden = 100, int RoomWeightWarlock = 100)
{
    [JsonIgnore]
    public bool InRange => TwwtDropWeight is >= 0.0001 and <= 1000 && TwwtMinAreaLevel is >= 0 and <= 100
        && TwwtDropChance is >= 0 and <= 1 && CharmDropRate is >= 0 and <= 1 && CharmMinAreaLevel is >= 0 and <= 100
        && ForestMinLevel is >= 1 and <= 100 && ForestChancePct is >= 0 and <= 100
        && ForestCharmChancePct is >= 0 and <= 100
        && RoomWeightPrimalist is >= 0 and <= 1000
        && RoomWeightWarden is >= 0 and <= 1000
        && RoomWeightWarlock is >= 0 and <= 1000;

    public bool Active(bool external) => Enabled && !external;
    internal bool Filter => Enabled && ExcludeInertModifiers && (EnableCharms || EnableTWWT);

    public bool IsClassEnabled(byte row) => Enabled && row switch
    {
        AfflictionEngine.WardenRowId => EnableWarden,
        AfflictionEngine.WarlockRowId => EnableWarlock,
        AfflictionEngine.PrimalistRowId => EnablePrimalist,
        _ => false,
    };

    [JsonIgnore]
    public int EnabledClassCount => !Enabled ? 0
        : (EnablePrimalist ? 1 : 0) + (EnableWarden ? 1 : 0) + (EnableWarlock ? 1 : 0);

    [JsonIgnore]
    public bool EffectiveFreeClassSwitch => AllowFreeClassSwitch && EnabledClassCount >= 2;

    [JsonIgnore]
    public bool EffectiveOathBootsFix => Enabled && EnableWarden && FixOathOfTheMajiBootsSpeed;

    public int RoomWeight(byte featureRoomRow) => featureRoomRow switch
    {
        0 => RoomWeightPrimalist,
        1 => RoomWeightWarlock,
        2 => RoomWeightWarden,
        _ => 0,
    };
}

internal sealed record WildwoodClassInfo(
    byte Row,
    string Key,
    string NameRu,
    string NameEn,
    byte FeatureRoomRow,
    int DustColor,
    string NpcId,
    string MentorNameRu,
    string MentorNameEn,
    string[] Flags,
    string[] GrantedSkills);

internal sealed partial class AfflictionEngine(BalanceStudioState state, string owner, UniqueBalanceHooks? uniqueHooks = null) : IDisposable
{
    readonly List<IDisposable> handles = [];
    bool disposed;
    AfflictionConfig? installed;
    bool installedEntranceFix;
    internal WildwoodEntranceFix? EntranceFix { get; private set; }
    internal static bool External => Program.ServerMods.IsLoaded("afflictionrelics");

    internal static readonly object[] WildwoodClassesMeta =
    [
        new
        {
            Row = PrimalistRowId, Key = "primalist", NameRu = "Первобытник Дикого леса", NameEn = "Wildwood Primalist",
            FeatureRoomRow = (byte)0, DustColor = 3, NpcId = HuntressId,
            MentorRu = "Первобытная Охотница", MentorEn = "The Primal Huntress",
            GrantedSkills = Array.Empty<string>(),
        },
        new
        {
            Row = WardenRowId, Key = "warden", NameRu = "Хранитель Маджи", NameEn = "Warden of the Maji",
            FeatureRoomRow = (byte)2, DustColor = 2, NpcId = WardenNpcId,
            MentorRu = "Хранитель Своей Чащи", MentorEn = "The Warden of Eaves",
            GrantedSkills = new[] { "Barkskin" },
        },
        new
        {
            Row = WarlockRowId, Key = "warlock", NameRu = "Чернокнижник Туманов", NameEn = "Warlock of the Mists",
            FeatureRoomRow = (byte)1, DustColor = 1, NpcId = WarlockNpcId,
            MentorRu = "Нарушитель Клятв", MentorEn = "The Breaker of Oaths",
            GrantedSkills = new[] { "Pacify", "PenanceMark", "Affliction", "Ravenous", "SummonDarkEffigy" },
        },
    ];

    internal static readonly object[] WildwoodGrantedSkillsMeta =
    [
        new { Id = "Barkskin", ClassKey = "warden", NodeId = (ushort)8243, NodeName = "Wildwood Blessing" },
        new { Id = "Pacify", ClassKey = "warlock", NodeId = (ushort)28601, NodeName = "Creeping Lobotomy" },
        new { Id = "PenanceMark", ClassKey = "warlock", NodeId = (ushort)10538, NodeName = "Choir of the Damned" },
        new { Id = "Affliction", ClassKey = "warlock", NodeId = (ushort)52417, NodeName = "Black Mass" },
        new { Id = "Ravenous", ClassKey = "warlock", NodeId = (ushort)58281, NodeName = "Blood Hunt" },
        new { Id = "SummonDarkEffigy", ClassKey = "warlock", NodeId = (ushort)45727, NodeName = "Soul Splitting" },
    ];

    internal static readonly object[] WildwoodUnusedNodesMeta =
    [
        new { Id = "AlternateAscendancyWardenBarkskin3", Name = "[DNT - UNUSED] Barkskin3", GraphId = (ushort)62286, ClassKey = "warden" },
        new { Id = "AlternateAscendancyVoodooShamanBloodSpells1", Name = "[DNT - UNUSED] BloodSpells1", GraphId = (ushort)41200, ClassKey = "warlock" },
    ];

    internal static object Status(AfflictionConfig config, bool external) => new
    {
        Ok = true,
        Config = config,
        OriginalActive = external,
        Classes = WildwoodClassesMeta,
        GrantedSkills = WildwoodGrantedSkillsMeta,
        UnusedNodes = WildwoodUnusedNodesMeta,
    };
    internal static UniqueCatalog.Definition? Stock => GameDataCatalog.Uniques.FirstOrDefault(d => d.Name == TwwtName && d.BaseTypeId == TwwtBase);
    internal static IReadOnlyList<ModCatalog.Mod> OriginalMods { get; private set; } = [];

    IDisposable? reportCommand;

    public void Register()
    {
        reportCommand = GameEvents.Command(owner, "bs_affliction", "/bs_affliction", Report);
        state.AfflictionChanged += Sync;
        state.LeaguesChanged += Sync;
        Program.ServerMods.Changed += Changed;
        Program.ServerModules.Reloaded += ModulesReloaded;
        Sync();
    }

    void Changed(string _) => Sync();

    Task Report(Player player, string[] args)
    {
        bool ru = InGameText.IsRu;
        var c = state.Current.Affliction;
        bool external = External;
        string text = external
            ? InGameText.L(ru, "Загружен afflictionrelics, встроенная логика приостановлена", "External afflictionrelics loaded, Studio paused")
            : !c.Enabled ? InGameText.L(ru, "Выкл.", "Off")
            : InGameText.L(ru,
                $"TWWT · Босс карты {(c.EnableTWWT ? c.TwwtDropChance : 0):P2}, Чарм · Редкий {(c.EnableCharms && c.GlobalCharms ? c.CharmDropRate : 0):P3}",
                $"TWWT · Map boss {(c.EnableTWWT ? c.TwwtDropChance : 0):P2}, Charm · Rare {(c.EnableCharms && c.GlobalCharms ? c.CharmDropRate : 0):P3}");
        if (c.Active(external)) text += "\n" + TrialStatus(player, c);
        return player.Commands!.Reply("Affliction · " + text);
    }

    internal async Task Wildwood(Player player, string[] args)
    {
        if (!Ready(player)) return;
        var c = state.Current.Affliction;
        if (!c.Active(External) || !c.WildwoodCommand)
        {
            await Report(player, args);
            return;
        }
        if (args.Length == 0)
        {
            if (TrySoleEnabledClassRow(c, out byte soleRow))
                await OfferWildwood(player, soleRow, fromCommand: true);
            else if (c.EnabledClassCount == 0)
                await Notify(player, InGameText.L("Ни одна ветка Wildwood не включена.", "No Wildwood class is enabled."), fromCommand: true);
            else
                await Notify(player, FormatWildwoodCommandUsage(c), fromCommand: true);
            return;
        }
        if (args.Length == 1 && args[0].Equals("remove", StringComparison.OrdinalIgnoreCase))
        {
            await LeaveWildwood(player, expectedRow: null, fromCommand: true);
            return;
        }
        if (args.Length == 1 && TryParseWildwoodClassArg(args[0], out byte parsedRow))
        {
            await OfferWildwood(player, parsedRow, fromCommand: true);
            return;
        }
        await Notify(player, FormatWildwoodCommandUsage(c), fromCommand: true);
    }

    static bool TrySoleEnabledClassRow(AfflictionConfig c, out byte row)
    {
        row = 0;
        if (!c.Enabled || c.EnabledClassCount != 1) return false;
        row = c.EnablePrimalist ? PrimalistRowId : c.EnableWarden ? WardenRowId : WarlockRowId;
        return true;
    }

    static bool TryParseWildwoodClassArg(string arg, out byte row)
    {
        switch (arg.Trim().ToLowerInvariant())
        {
            case "warden":
            case "maji":
            case "1":
                row = WardenRowId;
                return true;
            case "warlock":
            case "shaman":
            case "mists":
            case "2":
                row = WarlockRowId;
                return true;
            case "primalist":
            case "huntress":
            case "3":
                row = PrimalistRowId;
                return true;
            default:
                row = 0;
                return false;
        }
    }

    static string FormatWildwoodCommandUsage(AfflictionConfig c)
    {
        var opts = new List<string>(4);
        if (c.EnablePrimalist) opts.Add("primalist");
        if (c.EnableWarden) opts.Add("warden");
        if (c.EnableWarlock) opts.Add("warlock");
        opts.Add("remove");
        return "/wildwood [" + string.Join("|", opts) + "]";
    }

    void Sync()
    {
        // IsLoaded takes the host lock. Never acquire it while holding the registration lock.
        bool external;
        do
        {
            external = External;
            Apply(external);
        } while (external != External);
    }

    internal void Apply(bool external)
    {
        lock (handles)
        {
            var snap = state.Current;
            var c = snap.Affliction;
            bool wantEntranceFix = WildwoodEntranceFix.IsNeeded(snap);
            if (disposed) return;
            if (external) { Clear(); return; }
            if (installed == c && installedEntranceFix == wantEntranceFix) return;
            Clear(keepJewel: true);
            try
            {
                if (c.Enabled)
                {
                    handles.Add(GameEvents.Command(owner, "afflictionrelics", "/afflictionrelics", Report));
                    if (c.WildwoodCommand)
                        handles.Add(GameEvents.Command(owner, "wildwood", FormatWildwoodCommandUsage(c), Wildwood));
                    BindForest(c);
                    if (c.EffectiveOathBootsFix)
                        handles.Add(GameEvents.PlayerStatSources.Add(owner, ApplyOathOfTheMajiBootsSpeed));
                    if (c.Filter)
                    {
                        OriginalMods = InertCharmMods(Program.Items.Mods);
                        foreach (var mod in OriginalMods) handles.Add(ModCatalog.RegisterOverlay(owner, Retired(mod)));
                    }
                    if (c.EnableTWWT || (c.EnableCharms && c.GlobalCharms))
                        handles.Add(GameEvents.Drops.Add(owner, roll =>
                        {
                            var rarity = roll.Monster.Rarity;
                            if (roll.Quantity <= 0 || rarity is not (MonsterRarity.Rare or MonsterRarity.Unique)) return;
                            bool unique = rarity == MonsterRarity.Unique;
                            bool king = unique && (roll.Context?.MonsterVarietyId ?? roll.Monster.VarietyId) == KingInMists.Boss3;
                            bool boss = unique && !king && AtlasKeystoneMechanics.IsMapBoss(roll.Player, roll.Monster);
                            int level = AreaLevel(roll.Player);
                            var (charm, jewel) = Chances(c, rarity, boss, level);
                            var rng = Random.Shared;
                            if (charm > 0 && rng.NextDouble() < charm &&
                                RollCharm(Game.ItemsFor(roll.Player), Game.RollsFor(roll.Player), level, c, rng) is { } rolled)
                                roll.Made.Add(rolled);
                            if (jewel > 0 && rng.NextDouble() < jewel &&
                                RollJewel(Game.UniquesFor(roll.Player), level, rng) is { } item)
                                roll.Made.Add(item);
                            if (!king || !c.EnableTWWT) return;
                            roll.AddTransform(list => KeepKingReward(list, Game.UniquesFor(roll.Player).NameOf));
                        }));
                }
                if (wantEntranceFix)
                {
                    EntranceFix = new WildwoodEntranceFix(owner);
                    handles.Add(EntranceFix);
                    EntranceFix.Register();
                }
                uniqueHooks?.SetAffliction(c.Enabled && c.EnableTWWT ? c : null);
                installed = c;
                installedEntranceFix = wantEntranceFix;
            }
            catch { Clear(); throw; }
        }
    }

    internal static (double Charm, double Jewel) Chances(AfflictionConfig c, MonsterRarity rarity, bool mapBoss, int level)
    {
        if (!c.Enabled) return default;
        bool boss = mapBoss && rarity == MonsterRarity.Unique;
        double charm = c.EnableCharms && c.GlobalCharms && level >= Math.Max(1, c.CharmMinAreaLevel)
            ? Math.Min(1, c.CharmDropRate * (boss ? 10 : rarity == MonsterRarity.Rare ? 1 : 0)) : 0;
        double jewel = boss && c.EnableTWWT && level >= Math.Max(TwwtGameDataFloor, c.TwwtMinAreaLevel)
            ? c.TwwtDropChance : 0;
        return (charm, jewel);
    }

    void Clear(bool keepJewel = false)
    {
        installed = null;
        installedEntranceFix = false;
        EntranceFix = null;
        for (int i = handles.Count - 1; i >= 0; i--) handles[i].Dispose();
        handles.Clear();
        if (!keepJewel) uniqueHooks?.SetAffliction(null);
    }

    public void Dispose()
    {
        reportCommand?.Dispose();
        Program.ServerMods.Changed -= Changed;
        Program.ServerModules.Reloaded -= ModulesReloaded;
        state.AfflictionChanged -= Sync;
        state.LeaguesChanged -= Sync;
        lock (handles) { disposed = true; Clear(); }
    }

    // KillRewards adds the King's Light of Meaning + TWWT pair before ordinary rolls.
    // Preserve the original jewel, even when the general pool also rolled one.
    internal static void KeepKingReward(List<ItemDrops.Drop> drops, Func<Item, string?> nameOf)
    {
        if (drops.Count < 3 || nameOf(drops[0].Item) != "The Light of Meaning"
            || nameOf(drops[1].Item) != TwwtName) return;
        for (int i = drops.Count - 1; i >= 2; i--)
            if (drops[i].Item.Rarity == ItemRarity.Unique && nameOf(drops[i].Item) == TwwtName)
                drops.RemoveAt(i);
    }

    // Adapted from afflictionrelics 1.0.4 (Gerden), checked against 1.0.6.
    public const string TwwtName = "That Which Was Taken";
    public const string TwwtBase = "Metadata/Items/Jewels/JewelStr";
    const byte TwwtItemLevel = 83;

    public const string CharmClass = "AnimalCharm";
    public static readonly string[] CharmBases =
    [
        "Metadata/Items/AnimalCharms/StrAnimalCharm", // Ursine Charm
        "Metadata/Items/AnimalCharms/DexAnimalCharm", // Lupine Charm
        "Metadata/Items/AnimalCharms/IntAnimalCharm", // Corvine Charm
    ];

    public const byte WardenRowId = 1;
    public const byte WarlockRowId = 2;
    public const byte PrimalistRowId = 3;

    public const string WardenNpcId = "Metadata/NPC/League/Azmeri/Warden";
    public const string WarlockNpcId = "Metadata/NPC/League/Azmeri/VoodooShaman";
    public const string OathOfTheMajiPassiveId = "AlternateAscendancyWardenPrimitivism1";

    public static readonly string[] WardenFlags =
        ["AzmeriAreWarden", "WardenPassivePoints1", "WardenPassivePoints2", "WardenPassivePoints3", "WardenPassivePoints4"];

    public static readonly string[] WarlockFlags =
        ["AzmeriAreVoodooShaman", "ShamanPassivePoints1", "ShamanPassivePoints2", "ShamanPassivePoints3", "ShamanPassivePoints4"];

    public static readonly string[] PrimalistFlags =
        ["AzmeriArePrimalist", "PrimalistPassivePoints1", "PrimalistPassivePoints2", "PrimalistPassivePoints3", "PrimalistPassivePoints4"];

    public static readonly IReadOnlyDictionary<byte, string[]> WildwoodClassFlags = new Dictionary<byte, string[]>
    {
        [WardenRowId] = WardenFlags,
        [WarlockRowId] = WarlockFlags,
        [PrimalistRowId] = PrimalistFlags,
    };

    public static readonly string[] AllWildwoodClassFlagNames =
        ["AzmeriAreWarden", "AzmeriAreVoodooShaman", "AzmeriArePrimalist"];

    public static readonly string[] AllWildwoodFlags = [.. WardenFlags, .. WarlockFlags, .. PrimalistFlags];

    static readonly string[] OtherFlagsForWarden = [.. WarlockFlags, .. PrimalistFlags];
    static readonly string[] OtherFlagsForWarlock = [.. WardenFlags, .. PrimalistFlags];
    static readonly string[] OtherFlagsForPrimalist = [.. WardenFlags, .. WarlockFlags];

    static readonly string[] OtherClassFlagsForWarden = ["AzmeriAreVoodooShaman", "AzmeriArePrimalist"];
    static readonly string[] OtherClassFlagsForWarlock = ["AzmeriAreWarden", "AzmeriArePrimalist"];
    static readonly string[] OtherClassFlagsForPrimalist = ["AzmeriAreWarden", "AzmeriAreVoodooShaman"];

    internal static readonly WildwoodClassInfo[] WildwoodClasses =
    [
        new(WardenRowId, "warden", "Хранитель Маджи", "Warden of the Maji", 2, 2, WardenNpcId,
            "Хранитель Своей Чащи", "The Warden of Eaves", WardenFlags, ["Barkskin"]),
        new(WarlockRowId, "warlock", "Чернокнижник Туманов", "Warlock of the Mists", 1, 1, WarlockNpcId,
            "Нарушитель Клятв", "The Breaker of Oaths", WarlockFlags,
            ["Pacify", "PenanceMark", "Affliction", "Ravenous", "SummonDarkEffigy"]),
        new(PrimalistRowId, "primalist", "Первобытник Дикого леса", "Wildwood Primalist", 0, 3, HuntressId,
            "Первобытная Охотница", "The Primal Huntress", PrimalistFlags, []),
    ];

    internal static WildwoodClassInfo? ClassInfo(byte row) => row switch
    {
        WardenRowId => WildwoodClasses[0],
        WarlockRowId => WildwoodClasses[1],
        PrimalistRowId => WildwoodClasses[2],
        _ => null,
    };

    internal static WildwoodClassInfo? ClassInfoByRoom(byte featureRoomRow, int dustColor) => (featureRoomRow, dustColor) switch
    {
        (0, 3) => WildwoodClasses[2],
        (1, 1) => WildwoodClasses[1],
        (2, 2) => WildwoodClasses[0],
        _ => null,
    };

    internal static WildwoodClassInfo? ClassInfoByNpc(string npcId)
    {
        for (int i = 0; i < WildwoodClasses.Length; i++)
            if (string.Equals(WildwoodClasses[i].NpcId, npcId, StringComparison.Ordinal))
                return WildwoodClasses[i];
        return null;
    }

    internal static string[] OtherWildwoodFlags(byte row) => row switch
    {
        WardenRowId => OtherFlagsForWarden,
        WarlockRowId => OtherFlagsForWarlock,
        PrimalistRowId => OtherFlagsForPrimalist,
        _ => AllWildwoodFlags,
    };

    static string[] OtherWildwoodClassFlagNames(byte row) => row switch
    {
        WardenRowId => OtherClassFlagsForWarden,
        WarlockRowId => OtherClassFlagsForWarlock,
        PrimalistRowId => OtherClassFlagsForPrimalist,
        _ => AllWildwoodClassFlagNames,
    };

    internal static int ActiveWildwoodClassFlagCount(Player player)
    {
        int count = 0;
        for (int i = 0; i < AllWildwoodClassFlagNames.Length; i++)
            if (player.Character.HasQuestFlag(AllWildwoodClassFlagNames[i]))
                count++;
        return count;
    }

    internal static bool HasOnlyWildwoodClassFlag(Player player, byte row) =>
        WildwoodClassFlags.TryGetValue(row, out var flags)
        && ActiveWildwoodClassFlagCount(player) == 1
        && player.Character.HasQuestFlag(flags[0]);

    static byte ResolveWildwoodRow(byte expectedRow)
    {
        if (!WildwoodClassFlags.TryGetValue(expectedRow, out var flags))
            throw new ArgumentOutOfRangeException(nameof(expectedRow), $"Not a Wildwood row: {expectedRow}");
        return Game.Descendancies.Rows.FirstOrDefault(r => DescendancyCatalog.UnlockFlag(r.Index) == flags[0])?.Index
            ?? throw new InvalidOperationException($"The Descendancy data has no Wildwood row for {flags[0]}");
    }

    internal static bool ConflictingOffer(byte row, byte current, byte pending, bool otherFlag) =>
        ConflictingOffer(row, current, pending, otherFlag, allowFreeSwitch: false);

    internal static bool ConflictingOffer(byte row, byte current, byte pending, bool otherFlag, bool allowFreeSwitch) =>
        (pending != 0 && pending != row)
        || (!allowFreeSwitch && (otherFlag || (current != row && DescendancyCatalog.IsWildwood(current))));

    static bool ConflictingOffer(Player player, byte row, bool allowFreeSwitch) =>
        ConflictingOffer(row, player.Character.DescendancyRow,
            player.Character.OfferedDescendancyArea == player.Layout.Hash ? player.Character.OfferedDescendancyRow : (byte)0,
            OtherWildwoodClassFlagNames(row).Any(player.Character.HasQuestFlag),
            allowFreeSwitch);

    internal static bool HasEquippedCharms(Player player)
    {
        var jewels = Game.ItemsOf(player).Items(PlayerInventories.PassiveJewels);
        if (jewels.Count == 0) return false;
        var catalog = Game.ItemsFor(player);
        for (int i = 0; i < jewels.Count; i++)
        {
            var item = jewels[i].Item;
            if (Program.Items is not null && Game.IsCharm(item)) return true;
            if (catalog is not null && catalog.ByHash(item.TypeHash) is { Class: CharmClass }) return true;
        }
        return false;
    }

    static int _oathInfoLoaded;
    static ushort _oathNodeId;
    static int _oathBootsSpeedPct;

    internal static (ushort NodeId, int BootsSpeedPct) GetOathOfTheMajiInfo()
    {
        if (Volatile.Read(ref _oathInfoLoaded) != 0)
            return (_oathNodeId, _oathBootsSpeedPct);
        if (!ClientTables.Has("PassiveSkills"))
            return (0, 0);
        ushort nodeId = 0;
        int speedPct = 0;
        foreach (var r in ClientTables.Table("PassiveSkills"))
        {
            if (!string.Equals(r.Text("Id"), OathOfTheMajiPassiveId, StringComparison.Ordinal))
                continue;
            int gid = r.Int("PassiveSkillGraphId");
            if (gid is > 0 and <= ushort.MaxValue)
                nodeId = (ushort)gid;
            var keys = r.Ints("Stats");
            for (int i = 0; i < keys.Length && i < 5; i++)
            {
                if ((uint)keys[i] + 1 == Stat.MovementVelocityPlusPctWhileNoGemsInBoots)
                {
                    speedPct = r.Int($"Stat{i + 1}Value");
                    break;
                }
            }
            break;
        }
        _oathNodeId = nodeId;
        _oathBootsSpeedPct = speedPct;
        Volatile.Write(ref _oathInfoLoaded, 1);
        return (nodeId, speedPct);
    }

    internal static bool HasWornBootsWithoutGems(Player player)
    {
        var equip = Game.ItemsOf(player).EquipmentSnapshot();
        for (int i = 0; i < equip.Count; i++)
        {
            var (row, invItem) = equip[i];
            if (row != PlayerInventories.Boots) continue;
            if (Game.IsInactive(player, invItem.Id)) return false;
            var sockets = invItem.Item.Sockets;
            for (int s = 0; s < sockets.Count; s++)
                if (sockets[s].Gem is not null) return false;
            return true;
        }
        return false;
    }

    internal Dictionary<uint, int> ApplyOathOfTheMajiBootsSpeed(Player player, Dictionary<uint, int> sources)
    {
        var c = state.Current.Affliction;
        if (!c.Enabled || !c.EnableWarden || !c.FixOathOfTheMajiBootsSpeed) return sources;
        int bonus;
        if (!sources.TryGetValue(Stat.MovementVelocityPlusPctWhileNoGemsInBoots, out bonus) || bonus == 0)
        {
            var (nodeId, defaultBonus) = GetOathOfTheMajiInfo();
            if (nodeId == 0 || defaultBonus == 0 || !player.Character.DescendancyNodes.Contains(nodeId))
                return sources;
            bonus = defaultBonus;
        }
        if (!HasWornBootsWithoutGems(player)) return sources;
        sources.TryGetValue(Stat.MovementVelocityPlusPct, out int currentMs);
        sources[Stat.MovementVelocityPlusPct] = ActorScale.Saturate((long)currentMs + bonus);
        return sources;
    }

    static Task Notify(Player player, string text, bool fromCommand) =>
        fromCommand && player.Commands is { } cmd ? cmd.Reply(text) : Tell(player, text);

    internal async Task<bool> OfferWildwood(Player player, byte targetRow = PrimalistRowId, bool fromCommand = false)
    {
        bool ru = InGameText.IsRu;
        var c = state.Current.Affliction;
        if (!c.Active(External) || !c.IsClassEnabled(targetRow) || ClassInfo(targetRow) is not { } info)
        {
            await Notify(player, InGameText.L(ru,
                "Эта ветка Wildwood отключена в настройках.",
                "This Wildwood class is disabled in settings."), fromCommand);
            return false;
        }
        byte row = ResolveWildwoodRow(targetRow);
        if (player.Character.DescendancyRow == row)
        {
            await Notify(player, InGameText.L(ru,
                $"Вы уже выбрали {info.NameRu}.",
                $"You are already a {info.NameEn}."), fromCommand);
            return false;
        }
        if (player.Character.DescendancyNodes.Count > 0)
        {
            string current = Game.Descendancies.Rows.FirstOrDefault(r => r.Index == player.Character.DescendancyRow)?.Name ?? "another class";
            await Notify(player, InGameText.L(ru,
                $"Сначала верните вложенные пассивные очки ({current}).",
                $"Your second ascendancy layer is {current} with allocated passives: refund them first, then speak to the mentor again."), fromCommand);
            return false;
        }
        if (player.Character.DescendancyRow == PrimalistRowId && HasEquippedCharms(player))
        {
            await Notify(player, InGameText.L(ru,
                "Сначала снимите надетые чармы из гнёзд Primalist.",
                "Unequip all socketed Primalist charms first."), fromCommand);
            return false;
        }
        bool allowFreeSwitch = c.EffectiveFreeClassSwitch;
        if (ConflictingOffer(player, row, allowFreeSwitch))
        {
            await Notify(player, InGameText.L(ru,
                "Уже выбран другой класс леса или открыто другое предложение восхождения.",
                "Another Wildwood class or ascendancy offer is active."), fromCommand);
            return false;
        }
        byte previous = player.Character.DescendancyRow;
        await Game.SetQuestFlags(player, OtherWildwoodFlags(row), on: false);
        await Game.SetQuestFlags(player, info.Flags, on: true);
        if (!Ready(player) || !state.Current.Affliction.Active(External) || !state.Current.Affliction.IsClassEnabled(row)
            || player.Character.DescendancyRow != previous || player.Character.DescendancyNodes.Count != 0
            || (previous == PrimalistRowId && HasEquippedCharms(player))
            || !HasOnlyWildwoodClassFlag(player, row)
            || !info.Flags.All(player.Character.HasQuestFlag))
            return false;
        await Game.OpenDescendancySelector(player, row);
        return true;
    }

    internal async Task<bool> LeaveWildwood(Player player, byte? expectedRow = null, bool fromCommand = false)
    {
        bool ru = InGameText.IsRu;
        byte currentRow = player.Character.DescendancyRow;
        byte targetRow = expectedRow ?? (DescendancyCatalog.IsWildwood(currentRow) ? currentRow : PrimalistRowId);
        var info = ClassInfo(targetRow);
        if (currentRow != targetRow || !DescendancyCatalog.IsWildwood(currentRow))
        {
            bool hasAnyFlag = expectedRow is { } er && WildwoodClassFlags.TryGetValue(er, out var erFlags)
                ? erFlags.Any(player.Character.HasQuestFlag)
                : AllWildwoodFlags.Any(player.Character.HasQuestFlag);
            if (!hasAnyFlag)
            {
                string labelRu = info?.NameRu ?? "Wildwood";
                string labelEn = info?.NameEn ?? "a Wildwood class";
                await Notify(player, InGameText.L(ru,
                    $"Класс {labelRu} не выбран.",
                    $"You are not a {labelEn}."), fromCommand);
                return false;
            }
            if (DescendancyCatalog.IsWildwood(player.Character.OfferedDescendancyRow)
                && (expectedRow is null || player.Character.OfferedDescendancyRow == expectedRow))
            {
                player.Character.OfferedDescendancyRow = 0;
                player.Character.OfferedDescendancyArea = 0;
            }
            var toClear = expectedRow is { } specific && WildwoodClassFlags.TryGetValue(specific, out var specificFlags)
                ? specificFlags : AllWildwoodFlags;
            await Game.SetQuestFlags(player, toClear, on: false);
            await Notify(player, InGameText.L(ru,
                "Доступ к восхождению леса отменён, текущий класс сохранён.",
                "Removed the Wildwood unlock. Your current class is unchanged."), fromCommand);
            return true;
        }
        if (player.Character.DescendancyNodes.Count != 0)
        {
            string msg = currentRow == PrimalistRowId
                ? InGameText.L(ru,
                    "Снимите чармы и верните очки Primalist.",
                    "Unequip charms and refund Primalist passives first.")
                : InGameText.L(ru,
                    $"Сначала верните вложенные очки {info?.NameRu ?? "Wildwood"}.",
                    $"Refund allocated {info?.NameEn ?? "Wildwood"} passives first.");
            await Notify(player, msg, fromCommand);
            return false;
        }
        if (currentRow == PrimalistRowId && HasEquippedCharms(player))
        {
            await Notify(player, InGameText.L(ru,
                "Сначала снимите надетые чармы из гнёзд Primalist.",
                "Unequip all socketed Primalist charms first."), fromCommand);
            return false;
        }
        byte beforeRow = player.Character.DescendancyRow;
        try { Game.SelectDescendancyForDevelopment(player, 0); }
        catch (PassiveProgressConflictException)
        {
            await Notify(player, InGameText.L(ru,
                "Дерево изменилось, переподключитесь.",
                "Your passive tree changed in another connection. Reconnect before trying again."), fromCommand);
            return false;
        }
        await Game.SetQuestFlags(player, AllWildwoodFlags, on: false);
        string leftRu = info?.NameRu ?? "Wildwood";
        string leftEn = info?.NameEn ?? "Wildwood";
        bool deferInForest = !fromCommand || IsInWildwoodForest(player);
        if (deferInForest)
        {
            MarkDeferredTreeReload(player, beforeRow, $"balance-studio: {leftEn} left");
            await Notify(player, InGameText.L(ru,
                $"Класс {leftRu} снят! Продолжайте исследование леса — дерево пассивок обновится автоматически после выхода из леса.",
                $"Left {leftEn}! Keep exploring the forest — your passive tree will refresh automatically after exiting the forest."), fromCommand);
            return true;
        }
        await Notify(player, InGameText.L(ru,
            $"Класс {leftRu} снят, область перезагружается.",
            $"You left {leftEn}. Reloading the area."), fromCommand);
        await Game.ChangeArea(player, Game.AscendancyReload(player), $"balance-studio: {leftEn} left");
        return true;
    }

    public static UniqueCatalog.Definition Twwt(UniqueCatalog.Definition? stock, AfflictionConfig choices) =>
        (stock ?? new UniqueCatalog.Definition(TwwtName, TwwtBase, [], ItemLevel: TwwtItemLevel)) with
        {
            EncounterOnly = true,
            JewelLimit = 1,
            MinDropLevel = Math.Max(TwwtGameDataFloor, Math.Max(choices.TwwtMinAreaLevel, stock?.MinDropLevel ?? 0)),
        };

    public const int CharmDomain = 35;

    public const int RetiredDomain = -CharmDomain;

    public static readonly HashSet<string> InertStats = new(StringComparer.Ordinal)
    {
        // Still unhandled in LocalExile core (AnimalCharmOverwhelmIfBlockedinPast20Seconds).
        "hits_ignore_enemy_monster_physical_damage_reduction_if_blocked_in_past_20_seconds",
    };

    public static List<ModCatalog.Mod> InertCharmMods(ModCatalog mods) =>
        [.. mods.All.Where(m => m.Domain == CharmDomain && m.Stats.Any(s => InertStats.Contains(s.Name)))];

    public static ModCatalog.Mod Retired(ModCatalog.Mod mod) => mod with { Domain = RetiredDomain, SpawnWeights = [] };

    const int TwwtGameDataFloor = 20;

    internal static Item? RollCharm(ItemCatalog items, ItemRolls rolls, int level, AfflictionConfig c, Random rng)
    {
        if (items.Find(CharmBases[rng.Next(CharmBases.Length)]) is not { Supported: true, Class: CharmClass } type) return null;
        var item = ItemCatalog.Create(type) with { ItemLevel = (byte)Math.Clamp(level, 1, 100) };
        return MagicCharm(item, rolls, rng, c.CharmTwoModifiers);
    }

    internal static Item? RollJewel(UniqueCatalog catalog, int level, Random rng)
    {
        var def = catalog.All.FirstOrDefault(d => d.Name == TwwtName && d.BaseTypeId == TwwtBase);
        return def != null && level >= (def.MinDropLevel ?? 0) ? catalog.Create(def, rng) : null;
    }

    public static void MakeCharmsMagic(List<ItemDrops.Drop> drops, ItemRolls rolls, Random rng, bool twoModifiers = true)
    {
        for (int i = 0; i < drops.Count; i++)
        {
            var d = drops[i];
            if (d.Type.Class != CharmClass || d.Item.Rarity != ItemRarity.Normal || d.Item.Mirrored
                || d.Item.Corrupted || d.Item.Vestigial || d.Item.Mods.Any(m => m.Section == ModSection.Explicit)) continue;
            drops[i] = d with { Item = MagicCharm(d.Item, rolls, rng, twoModifiers) };
        }
    }

    public static Item MagicCharm(Item charm, ItemRolls rolls, Random rng, bool twoModifiers = true) =>
        (twoModifiers ? rolls.Roll(charm, ItemRarity.Magic, rng, (rng.Next(1, 3), 1)) : rolls.Roll(charm, ItemRarity.Magic, rng))
            with { Identified = false };
}

public sealed partial class WebEditorServer
{
    internal static async Task<bool> TryHandleAfflictionApiAsync(StudioHttpContext ctx, string method, string path,
        BalanceStudioState state, bool external)
    {
        if (method == "POST" && path == "/api/affliction/save")
        {
            AfflictionConfig? req;
            try { req = await ReadJsonAsync<AfflictionConfig>(ctx).ConfigureAwait(false); }
            catch (System.Text.Json.JsonException) { req = null; }
            if (req is null || !req.InRange)
            {
                await WriteJsonAsync(ctx, 400, new { Code = "affliction_range", Error = "Invalid Affliction settings." });
                return true;
            }
            state.UpdateAffliction(req);
        }
        else if (method == "POST" && path == "/api/affliction/reset") state.UpdateAffliction(new());
        else if (method != "GET" || path != "/api/affliction/config") return false;

        await WriteJsonAsync(ctx, 200, AfflictionEngine.Status(state.Current.Affliction, external)).ConfigureAwait(false);
        return true;
    }
}
