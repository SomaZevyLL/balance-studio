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
    bool GlobalCharms = true, int ForestCharmChancePct = 25, bool ForestCampaign = false)
{
    [JsonIgnore]
    public bool InRange => TwwtDropWeight is >= 0.0001 and <= 1000 && TwwtMinAreaLevel is >= 0 and <= 100
        && TwwtDropChance is >= 0 and <= 1 && CharmDropRate is >= 0 and <= 1 && CharmMinAreaLevel is >= 0 and <= 100
        && ForestMinLevel is >= 1 and <= 100 && ForestChancePct is >= 0 and <= 100
        && ForestCharmChancePct is >= 0 and <= 100;

    public bool Active(bool external) => Enabled && !external;
    internal bool Filter => Enabled && ExcludeInertModifiers && (EnableCharms || EnableTWWT);
}

internal sealed partial class AfflictionEngine(BalanceStudioState state, string owner, UniqueBalanceHooks? uniqueHooks = null) : IDisposable
{
    readonly List<IDisposable> handles = [];
    bool disposed;
    AfflictionConfig? installed;
    internal WildwoodEntranceFix? EntranceFix { get; private set; }
    internal static bool External => Program.ServerMods.IsLoaded("afflictionrelics");
    internal static object Status(AfflictionConfig config, bool external) => new { Ok = true, Config = config, OriginalActive = external };
    internal static UniqueCatalog.Definition? Stock => GameDataCatalog.Uniques.FirstOrDefault(d => d.Name == TwwtName && d.BaseTypeId == TwwtBase);
    internal static IReadOnlyList<ModCatalog.Mod> OriginalMods { get; private set; } = [];

    IDisposable? reportCommand;

    public void Register()
    {
        reportCommand = GameEvents.Command(owner, "bs_affliction", "/bs_affliction", Report);
        state.AfflictionChanged += Sync;
        Program.ServerMods.Changed += Changed;
        Program.ServerModules.Reloaded += ModulesReloaded;
        Sync();
    }

    void Changed(string _) => Sync();

    Task Report(Player player, string[] args)
    {
        var c = state.Current.Affliction;
        bool external = External;
        string text = external ? "Загружен afflictionrelics, встроенная логика приостановлена / External afflictionrelics loaded, Studio paused"
            : !c.Enabled ? "Выкл. / Off"
            : $"TWWT · Босс карты / Map boss {(c.EnableTWWT ? c.TwwtDropChance : 0):P2}, Чарм · Редкий / Charm · Rare {(c.EnableCharms && c.GlobalCharms ? c.CharmDropRate : 0):P3}";
        if (c.Active(external)) text += "\n" + TrialStatus(player, c);
        return player.Commands!.Reply("Affliction · " + text);
    }

    internal async Task Wildwood(Player player, string[] args)
    {
        if (!Ready(player)) return;
        if (!state.Current.Affliction.Active(External) || !state.Current.Affliction.WildwoodCommand) await Report(player, args);
        else if (args.Length == 0) await OfferWildwood(player, fromCommand: true);
        else if (args.Length == 1 && args[0].Equals("remove", StringComparison.OrdinalIgnoreCase)) await LeaveWildwood(player, fromCommand: true);
        else await Notify(player, "/wildwood [remove]", fromCommand: true);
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
            var c = state.Current.Affliction;
            if (disposed) return;
            if (external) { Clear(); return; }
            if (installed == c) return;
            Clear(keepJewel: true);
            try
            {
                if (c.Enabled)
                {
                    handles.Add(GameEvents.Command(owner, "afflictionrelics", "/afflictionrelics", Report));
                    if (c.WildwoodCommand)
                        handles.Add(GameEvents.Command(owner, "wildwood", "/wildwood [remove]", Wildwood));
                    BindForest(c);
                    EntranceFix = new WildwoodEntranceFix(owner);
                    handles.Add(EntranceFix);
                    EntranceFix.Register();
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
                uniqueHooks?.SetAffliction(c.Enabled && c.EnableTWWT ? c : null);
                installed = c;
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

    public static readonly string[] PrimalistFlags =
        ["AzmeriArePrimalist", "PrimalistPassivePoints1", "PrimalistPassivePoints2", "PrimalistPassivePoints3", "PrimalistPassivePoints4"];

    static readonly string[] OtherWildwoodClassFlags = ["AzmeriAreWarden", "AzmeriAreVoodooShaman"];

    static byte PrimalistRow() =>
        Game.Descendancies.Rows.FirstOrDefault(r => DescendancyCatalog.UnlockFlag(r.Index) == PrimalistFlags[0])?.Index
        ?? throw new InvalidOperationException("the Descendancy data has no Wildwood Primalist row");

    internal static bool ConflictingOffer(byte row, byte current, byte pending, bool otherFlag) =>
        otherFlag || (current != row && DescendancyCatalog.IsWildwood(current)) || (pending != 0 && pending != row);

    static bool ConflictingOffer(Player player, byte row) =>
        ConflictingOffer(row, player.Character.DescendancyRow,
            player.Character.OfferedDescendancyArea == player.Layout.Hash ? player.Character.OfferedDescendancyRow : (byte)0,
            OtherWildwoodClassFlags.Any(player.Character.HasQuestFlag));

    static Task Notify(Player player, string text, bool fromCommand) =>
        fromCommand && player.Commands is { } cmd ? cmd.Reply(text) : Tell(player, text);

    async Task OfferWildwood(Player player, bool fromCommand = false)
    {
        byte row = PrimalistRow();
        if (player.Character.DescendancyRow == row)
        {
            await Notify(player, "Вы уже выбрали Primalist. / You are already a Wildwood Primalist.", fromCommand);
            return;
        }
        if (player.Character.DescendancyNodes.Count > 0)
        {
            string current = Game.Descendancies.Rows.FirstOrDefault(r => r.Index == player.Character.DescendancyRow)?.Name ?? "another class";
            await Notify(player, $"Сначала верните пассивные очки. / Your second ascendancy layer is {current} with allocated passives: refund them first, " +
                "then speak to the Huntress again.", fromCommand);
            return;
        }
        if (ConflictingOffer(player, row))
        {
            await Notify(player, "Уже выбран другой класс леса или открыто другое предложение восхождения. / Another Wildwood class or ascendancy offer is active.", fromCommand);
            return;
        }
        byte previous = player.Character.DescendancyRow;
        await Game.SetQuestFlags(player, PrimalistFlags);
        if (!Ready(player) || !state.Current.Affliction.Active(External) || player.Character.DescendancyRow != previous
            || player.Character.DescendancyNodes.Count != 0 || ConflictingOffer(player, row)
            || !PrimalistFlags.All(player.Character.HasQuestFlag)) return;
        await Game.OpenDescendancySelector(player, row);
    }

    async Task LeaveWildwood(Player player, bool fromCommand = false)
    {
        byte row = PrimalistRow();
        if (player.Character.DescendancyRow != row)
        {
            if (!PrimalistFlags.All(player.Character.HasQuestFlag))
            {
                await Notify(player, "Класс не выбран. / You are not a Wildwood Primalist.", fromCommand);
                return;
            }
            if (player.Character.OfferedDescendancyRow == row)
            {
                player.Character.OfferedDescendancyRow = 0;
                player.Character.OfferedDescendancyArea = 0;
            }
            await Game.SetQuestFlags(player, PrimalistFlags, on: false);
            await Notify(player, "Доступ отменён, текущий класс сохранён. / Removed the Wildwood Primalist unlock. Your current class is unchanged.", fromCommand);
            return;
        }
        if (player.Character.DescendancyNodes.Count != 0)
        {
            await Notify(player, "Снимите чармы и верните очки Primalist. / Unequip charms and refund Primalist passives first.", fromCommand);
            return;
        }
        byte beforeRow = player.Character.DescendancyRow;
        try { Game.SelectDescendancyForDevelopment(player, 0); }
        catch (PassiveProgressConflictException)
        {
            await Notify(player, "Дерево изменилось, переподключитесь. / Your passive tree changed in another connection. Reconnect before trying again.", fromCommand);
            return;
        }
        await Game.SetQuestFlags(player, PrimalistFlags, on: false);
        bool deferInForest = !fromCommand || IsInWildwoodForest(player);
        if (deferInForest)
        {
            MarkDeferredTreeReload(player, beforeRow, "balance-studio: Wildwood Primalist left");
            await Notify(player, "Класс Wildwood Primalist снят! Продолжайте исследование леса — дерево пассивок обновится автоматически после выхода из леса. / Left Wildwood Primalist! Keep exploring the forest — your passive tree will refresh automatically after exiting the forest.", fromCommand);
            return;
        }
        await Notify(player, "Класс снят, область перезагружается. / You left the Wildwood Primalist. Reloading the area.", fromCommand);
        await Game.ChangeArea(player, Game.AscendancyReload(player), "balance-studio: Wildwood Primalist left");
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
        "attack_chance_to_maim_on_hit_%_vs_blinded_enemies",
        "banner_skills_reserve_no_mana",
        "berserker_warcry_grant_X_rage_per_5_power_while_less_than_25_rage",
        "critical_strike_multiplier_+_vs_burning_enemies",
        "guardian_with_5_nearby_allies_you_and_allies_have_onslaught",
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
    internal static async Task<bool> TryHandleAfflictionApiAsync(HttpListenerContext ctx, string method, string path,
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
