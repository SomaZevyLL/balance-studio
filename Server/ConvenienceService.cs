using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class ConvenienceService : IDisposable
{
    public const int AutoDoorRadius = 30;
    public const double AutoDoorTickIntervalSeconds = 0.25;
    public const int LabyrinthBarDoorGuardRadius = 25;

    static readonly HashSet<string> AllowedCampaignDoorTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Metadata/MiscellaneousObjects/Door",
        "Metadata/MiscellaneousObjects/Door_grate_temp",
        "Metadata/MiscellaneousObjects/Lights/IncaDoorLight",
        "Metadata/MiscellaneousObjects/Lights/ScepterDoorLight",
        "Metadata/MiscellaneousObjects/Smashable",
        "Metadata/MiscellaneousObjects/SmashableNoHighlight",
    };

    static readonly string[] DeniedDoorPathTokens =
    [
        "goldendoor",
        "labyrinth",
        "trial",
        "puzzle_parts",
        "silverdoor",
        "hiddendoor",
        "introdoor",
        "heist",
        "incursion",
        "temple",
        "boss",
        "arena",
        "banditdoor",
        "izaro",
        "quest",
        "seal",
        "blockage",
    ];

    static readonly string[] DeniedAreaTokens =
    [
        "labyrinth",
        "trial",
        "heist",
        "incursion",
        "temple",
        "delve",
        "sanctum",
        "arena",
        "boss",
        "town",
        "hideout",
        "endgame",
    ];

    static readonly HashSet<string> PreservedExactQuestFlags = new(StringComparer.OrdinalIgnoreCase)
    {
        "EndGameEnabled",
        "ScionUnlocked",
        "CanSeeFaustusInHideout",
        "UberUberBossSingleEventCompleted",
        "CanChangePantheon",
        "QuestRefundsCredited",
        "skip-campaign:applied",
        "LabyrinthAccess",
        "SarnLabyrinthStatueOpened",
    };

    static readonly string[] PreservedQuestFlagTokens =
    [
        "labyrinth",
        "atlas",
        "tutorial",
        "articleread",
        "trial",
        "league",
        "delve",
        "heist",
        "incursion",
        "betrayal",
        "bestiary",
        "blight",
        "breach",
        "delirium",
        "expedition",
        "harvest",
        "legion",
        "metamorph",
        "ritual",
        "sanctum",
        "settlers",
        "ultimatum",
        "wildwood",
        "affliction",
        "kingsmarch",
        "mercenary",
        "brequel",
        "deepwater",
        "maven",
        "sirus",
        "elder",
        "shaper",
        "eater",
        "exarch",
        "cleansingfire",
        "tangle",
        "voidstone",
        "endless",
        "descent",
    ];

    static readonly string[] Act2PostBanditFlags =
    [
        "AfterBanditFight",
        "BanditAfterFightTalk",
        "BanditPostChat",
        "BanditVoteCalled",
    ];

    static readonly string[] Act5StoryFlags =
    [
        "SinOnKitavaDefeat",
        "a5ApproachLilly",
    ];

    static readonly Regex CampaignAreaActRegex = new(
        @"^(?:1_([1-5])|2_([6-9]|10|11))_",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    static readonly Regex VisitedCampaignFlagRegex = new(
        @"^Visited-(1[01]|[1-9])_[A-Za-z0-9_]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    static readonly Regex CampaignQuestFlagRegex = new(
        @"^a(10|[1-9])(?:q[0-9]+[a-z0-9]*|b|-)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    sealed class DoorTickState
    {
        public double LastScanTime = double.NegativeInfinity;
        public InstanceState? Instance;
    }

    sealed class ShroudAdapterState
    {
        public object? SpecialsTable;
        public MethodInfo? TryGetValueMethod;
        public FieldInfo? ShroudWalkerUntilField;
        public FieldInfo? TemporalUntil, ManaSiphonUntil, MagmaBarrierUntil;
        public bool Available => SpecialsTable is not null && TryGetValueMethod is not null && ShroudWalkerUntilField is not null;
    }

    sealed class DoorsAdapterState
    {
        public object? AreasTable;
        public MethodInfo? AreasTryGetValue;
        public FieldInfo? SupportedField;
        public MethodInfo? OpenDoorLocked;
        public FieldInfo? GateField;
        public FieldInfo? DoorsField;
        public PropertyInfo? DoorTypeProp;
        public PropertyInfo? DoorXProp;
        public PropertyInfo? DoorYProp;
        public bool FullAvailable =>
            AreasTable is not null
            && AreasTryGetValue is not null
            && SupportedField is not null
            && OpenDoorLocked is not null
            && GateField is not null
            && DoorsField is not null
            && DoorTypeProp is not null
            && DoorXProp is not null
            && DoorYProp is not null;
    }

    public readonly record struct WaypointsResetResult(
        List<string> KeptWaypoints,
        List<string> RemovedWaypoints,
        List<string> KeptVisited,
        List<string> RemovedVisited,
        List<string> DerivedFlagsToClear);

    public readonly record struct QuestsResetResult(
        List<string> FlagsToClear,
        bool ClearsKitavaAct10Penalty,
        bool ClearsKitavaAct5Flags);

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly AutoLevelGemsEngine? _autoLevelGems;
    readonly List<IDisposable> _subs = [];
    readonly object _adapterLock = new();
    ConditionalWeakTable<Player, DoorTickState> _doorTicks = new();
    ShroudAdapterState? _shroudAdapter;
    long _shroudAdapterRev = -1;
    bool _shroudWarned;
    DoorsAdapterState? _doorsAdapter;
    long _doorsAdapterRev = -1;
    bool _doorsWarned;
    int _disposed;

    public ConvenienceService(BalanceStudioState state, Action<string> log, AutoLevelGemsEngine? autoLevelGems = null)
    {
        _state = state;
        _log = log;
        _autoLevelGems = autoLevelGems;
        _state.ConvenienceChanged += RefreshConvenience;
    }

    public bool ShroudWalkerAdapterAvailable => GetShroudAdapter().Available;

    public string AutoDoorsMode
    {
        get
        {
            var adapter = GetDoorsAdapter();
            if (adapter.FullAvailable) return "full";
            return "smashables_only";
        }
    }

    public void Register(string ownerId, AccessControl access)
    {
        ConvenienceConfig saved;
        lock (_hookLock)
        {
            if (_disposed != 0 || _owner is not null) return;
            _owner = ownerId;
            RegisterCommands(ownerId, access);
            saved = _state.Current.EffectiveConvenience;
            BindHooks(ownerId, saved);
        }
        if (saved.AnyHhFilter || saved.CharacterSizeEnabled) RefreshOnline(saved.CharacterSizeEnabled);
    }

    void RegisterCommands(string ownerId, AccessControl access)
    {
        _subs.Add(GameEvents.Command(ownerId, "recipes_unlock",
            "/recipes_unlock [all] — unlock crafting bench recipes (campaign or all)",
            async (player, args) =>
            {
                if (!await RequireAccessAsync(access, player, "recipes_unlock")) return;
                bool ru = InGameText.IsRu;
                if (!ParseRecipesUnlockArgs(args, out bool includeAll))
                {
                    await TellAsync(player, InGameText.L(ru,
                        "[balance-studio] Использование: /recipes_unlock [all] — без аргументов открывает рецепты кампании (44), с all — также Лабиринт и карты (130).",
                        "[balance-studio] Usage: /recipes_unlock [all] — campaign recipes (44), or all including Labyrinth and maps (130)."));
                    return;
                }

                var res = await CraftingPoolsEngine.UnlockBenchRecipesAsync(player, includeAll);
                string scopeRu = includeAll ? "все (кампания + Лабиринт + карты)" : "кампании";
                string scopeEn = includeAll ? "all (campaign + Labyrinth + maps)" : "campaign";
                switch (res.Status)
                {
                    case "ok":
                        await TellAsync(player, InGameText.L(ru,
                            $"[balance-studio] Рецепты {scopeRu}: +{res.Added} новых (всего {res.TotalTarget}, уже было {res.AlreadyOwned}). Сохранено на аккаунт + лигу.",
                            $"[balance-studio] Unlocked {scopeEn} recipes: +{res.Added} new (total {res.TotalTarget}, already owned {res.AlreadyOwned}). Saved per account + league."));
                        break;
                    case "already_unlocked":
                        await TellAsync(player, InGameText.L(ru,
                            $"[balance-studio] Все рецепты {scopeRu} уже открыты ({res.TotalTarget}/{res.TotalTarget}).",
                            $"[balance-studio] All {scopeEn} recipes are already unlocked ({res.TotalTarget}/{res.TotalTarget})."));
                        break;
                    case "hardcore_blocked":
                        await TellAsync(player, InGameText.L(ru,
                            "[balance-studio] Прогресс лиги заблокирован для погибшего HC-персонажа.",
                            "[balance-studio] League progress is blocked for a fallen HC character."));
                        break;
                    case "bench_unavailable":
                        await TellAsync(player, InGameText.L(ru,
                            "[balance-studio] Таблица рецептов верстака недоступна.",
                            "[balance-studio] Crafting bench catalog is unavailable."));
                        break;
                    case "error":
                        _log($"[qol] recipes_unlock failed: {res.Error}");
                        await TellAsync(player, InGameText.L(ru,
                            $"[balance-studio] Ошибка разблокировки рецептов: {res.Error}",
                            $"[balance-studio] Failed to unlock recipes: {res.Error}"));
                        break;
                    default:
                        await TellAsync(player, InGameText.L(ru,
                            "[balance-studio] Персонаж недоступен.",
                            "[balance-studio] Character is unavailable."));
                        break;
                }
            }));

        _subs.Add(GameEvents.Command(ownerId, "shroud_walker",
            "/shroud_walker [on|off] — suppress stolen Shroud Walker blink and smoke",
            async (player, args) =>
            {
                if (!await RequireAccessAsync(access, player, "shroud_walker")) return;
                bool ru = InGameText.IsRu;
                if (!ParseToggleArgs(args, out bool? next))
                {
                    await TellAsync(player, InGameText.L(ru,
                        "[balance-studio] Использование: /shroud_walker [on|off] — on включает подавление телепорта и дыма украденного Shroud Walker (Headhunter), off отключает.",
                        "[balance-studio] Usage: /shroud_walker [on|off] — on suppresses stolen Shroud Walker blink/smoke, off restores vanilla."));
                    return;
                }

                if (next is null)
                {
                    bool cur = _state.Current.EffectiveConvenience.SuppressShroudWalker;
                    string availRu = ShroudWalkerAdapterAvailable ? "адаптер активен" : "адаптер недоступен";
                    string availEn = ShroudWalkerAdapterAvailable ? "adapter active" : "adapter unavailable";
                    await TellAsync(player, InGameText.L(ru,
                        $"[balance-studio] Подавление украденного Shroud Walker: {(cur ? "ВКЛ" : "ВЫКЛ")} ({availRu}). Команда: /shroud_walker on|off",
                        $"[balance-studio] Stolen Shroud Walker suppression: {(cur ? "ON" : "OFF")} ({availEn}). Use: /shroud_walker on|off"));
                    return;
                }

                ApplyConfig(_state.Current.EffectiveConvenience with { SuppressShroudWalker = next.Value });
                string availNoteRu = next.Value && !ShroudWalkerAdapterAvailable
                    ? " (внимание: внутренний адаптер UniqueBeltsFeature недоступен)"
                    : "";
                string availNoteEn = next.Value && !ShroudWalkerAdapterAvailable
                    ? " (warning: UniqueBeltsFeature adapter unavailable)"
                    : "";
                await TellAsync(player, InGameText.L(ru,
                    $"[balance-studio] Подавление украденного Shroud Walker: {(next.Value ? "ВКЛ" : "ВЫКЛ")}{availNoteRu}. Мод карты и остальные украденные свойства не затронуты.",
                    $"[balance-studio] Stolen Shroud Walker suppression: {(next.Value ? "ON" : "OFF")}{availNoteEn}. Map mod and other stolen mods are unaffected."));
            }));

        _subs.Add(GameEvents.Command(ownerId, "bs_hhfilter",
            "/bs_hhfilter [mod|all on|off] — manage stolen rare modifiers",
            async (player, args) =>
            {
                if (!await RequireAccessAsync(access, player, "bs_hhfilter")) return;
                var cfg = _state.Current.EffectiveConvenience;
                if (args.Length > 0)
                {
                    var next = EditFilter(cfg, args);
                    if (next is null)
                    {
                        await TellAsync(player, InGameText.L(InGameText.IsRu,
                            "[balance-studio] Использование /bs_hhfilter <мод|all> <on|off>",
                            "[balance-studio] Usage /bs_hhfilter <mod|all> <on|off>"));
                        return;
                    }
                    ApplyConfig(next);
                    cfg = next;
                }
                var list = string.Join(", ", HhMods.Select(m => m.Name + (m.Enabled(cfg) ? " +" : " -")));
                await TellAsync(player, InGameText.L(InGameText.IsRu,
                    $"[balance-studio] Фильтр HH (+ заблокировано) {list}",
                    $"[balance-studio] HH filter (+ blocked) {list}"));
            }));

        _subs.Add(GameEvents.Command(ownerId, "auto_doors",
            "/auto_doors [on|off] — auto-open ordinary campaign doors",
            async (player, args) =>
            {
                if (!await RequireAccessAsync(access, player, "auto_doors")) return;
                bool ru = InGameText.IsRu;
                int radius = _state.Current.EffectiveConvenience.AutoOpenRadius;
                if (!ParseToggleArgs(args, out bool? next))
                {
                    await TellAsync(player, InGameText.L(ru,
                        $"[balance-studio] Использование /auto_doors [on|off] — обычные двери, решётки и ломаемые барьеры кампании в радиусе {radius} клеток.",
                        $"[balance-studio] Usage /auto_doors [on|off] — opens ordinary campaign doors/grates/smashables within {radius} cells."));
                    return;
                }

                if (next is null)
                {
                    bool cur = _state.Current.EffectiveConvenience.AutoOpenCampaignDoors;
                    string modeRu = AutoDoorsMode == "full" ? "полный" : "только ломаемые барьеры";
                    string modeEn = AutoDoorsMode == "full" ? "full" : "smashables only";
                    await TellAsync(player, InGameText.L(ru,
                        $"[balance-studio] Автооткрытие дверей кампании: {(cur ? "ВКЛ" : "ВЫКЛ")} (режим: {modeRu}, радиус {radius}).",
                        $"[balance-studio] Auto-open campaign doors: {(cur ? "ON" : "OFF")} (mode: {modeEn}, radius {radius})."));
                    return;
                }

                ApplyConfig(_state.Current.EffectiveConvenience with { AutoOpenCampaignDoors = next.Value });
                await TellAsync(player, InGameText.L(ru,
                    $"[balance-studio] Автооткрытие дверей кампании: {(next.Value ? "ВКЛ" : "ВЫКЛ")} (радиус {radius}).",
                    $"[balance-studio] Auto-open campaign doors: {(next.Value ? "ON" : "OFF")} (radius {radius})."));
            }));

        _subs.Add(GameEvents.Command(ownerId, "waypoints_reset",
            "/waypoints_reset <1-10> — rollback campaign waypoints & visited areas to act",
            async (player, args) =>
            {
                if (!await RequireAccessAsync(access, player, "waypoints_reset")) return;
                if (!TryParseActArgument(args, 1, 10, out int targetAct))
                {
                    await TellAsync(player, InGameText.L(
                        "[balance-studio] Использование: /waypoints_reset <1-10> — оставляет вейпоинты и посещённые локации кампании только до указанного акта включительно (сюжетные флаги и эндгейм сохраняются). Ничего не изменено.",
                        "[balance-studio] Usage: /waypoints_reset <1-10> — keeps campaign waypoints and visited areas through the specified act inclusive (story flags and endgame preserved). Nothing changed."));
                    return;
                }

                await ExecuteWaypointsResetAsync(player, targetAct);
            }));

        _subs.Add(GameEvents.Command(ownerId, "quests_reset",
            "/quests_reset <0-10> — rollback campaign quest flags after act (0 = all)",
            async (player, args) =>
            {
                if (!await RequireAccessAsync(access, player, "quests_reset")) return;
                if (!TryParseActArgument(args, 0, 10, out int targetAct))
                {
                    await TellAsync(player, InGameText.L(
                        "[balance-studio] Использование: /quests_reset <0-10> — очищает квестовые флаги кампании (включая награды и штрафы Kitava) для актов после указанного (0 = все акты кампании). Флаги Лабиринта, Атласа, лиг и эндгейма сохраняются. Ничего не изменено.",
                        "[balance-studio] Usage: /quests_reset <0-10> — clears campaign quest flags (with rewards & Kitava penalties) after the specified act (0 = all campaign acts). Labyrinth, Atlas, league, and endgame flags are preserved. Nothing changed."));
                    return;
                }

                await ExecuteQuestsResetAsync(player, targetAct);
            }));
    }

    public void ApplyConfig(ConvenienceConfig config) => _state.SetConvenienceConfig(config);

    void RefreshConvenience()
    {
        ConvenienceConfig saved;
        bool refreshScale;
        lock (_hookLock)
        {
            if (_disposed != 0) return;
            saved = _state.Current.EffectiveConvenience;
            refreshScale = _scale is not null || saved.CharacterSizeEnabled;
            if (_owner is not null) BindHooks(_owner, saved);
        }
        if (saved.AnyHhFilter || refreshScale) RefreshOnline(refreshScale);
        if (saved.AutoLevelGems) _autoLevelGems?.MarkAllOnlineDirty();
    }

    public void ResetConfig() => _state.ResetConvenienceConfig();

    void RefreshOnline(bool refreshScale)
    {
        PlayerRuleRefresh.Online(player =>
        {
            if (Volatile.Read(ref _disposed) != 0) return Task.CompletedTask;
            FilterStolen(player, _state.Current.EffectiveConvenience);
            return refreshScale ? Game.SendCharacterStats(player, PlayerStatChange.Build) : Task.CompletedTask;
        }, _log);
    }

    void OnKill(KillContext kill)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        if (kill.Monster.Rarity == MonsterRarity.Rare)
            FilterStolen(kill.Player, _state.Current.EffectiveConvenience);
    }

    async Task OnAreaTickAsync(Player player, double dt)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.EffectiveConvenience;
        if (!cfg.AnyAutoOpen) return;
        if (player.Closed || player.LeavingArea || player.Character is null) return;
        await TryAutoOpenNearbyDoorsAsync(player, cfg);
    }

    ShroudAdapterState GetShroudAdapter()
    {
        long rev = GameEvents.Kill.Revision;
        var cached = Volatile.Read(ref _shroudAdapter);
        if (cached is not null && Volatile.Read(ref _shroudAdapterRev) == rev)
            return cached;

        lock (_adapterLock)
        {
            if (_shroudAdapter is not null && _shroudAdapterRev == rev)
                return _shroudAdapter;

            // Only the live UniqueBelts module owns its registered kill callback. An unloading
            // copy of the same assembly can still be present in the AppDomain after reload.
            var next = ResolveShroudAdapter(GameEvents.Kill.All.Select(h => h.Method.Module.Assembly).Distinct().ToArray());
            if (!next.Available && !_shroudWarned)
            {
                _shroudWarned = true;
                _log("[qol] UniqueBeltsFeature.Specials unavailable. Stolen stacks can still be removed, special timers cannot.");
            }
            else if (next.Available)
            {
                _shroudWarned = false;
            }
            _shroudAdapter = next;
            _shroudAdapterRev = rev;
            return next;
        }
    }

    static ShroudAdapterState ResolveShroudAdapter(Assembly[] assemblies)
    {
        const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        for (int i = assemblies.Length - 1; i >= 0; i--)
        {
            var asm = assemblies[i];
            if (asm.IsDynamic) continue;
            Type? type;
            try { type = asm.GetType("UniqueBeltsFeature", throwOnError: false); }
            catch { continue; }
            if (type is null) continue;

            var specialsField = type.GetField("Specials", Flags);
            var table = specialsField?.GetValue(null);
            if (table is null) continue;

            var tryGet = table.GetType().GetMethod("TryGetValue", BindingFlags.Instance | BindingFlags.Public);
            var stateType = type.GetNestedType("StolenSpecialState", BindingFlags.NonPublic | BindingFlags.Public);
            var shroudField = stateType?.GetField("ShroudWalkerUntil", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (tryGet is not null && shroudField is not null && shroudField.FieldType == typeof(double))
            {
                return new ShroudAdapterState
                {
                    SpecialsTable = table,
                    TryGetValueMethod = tryGet,
                    ShroudWalkerUntilField = shroudField,
                    TemporalUntil = stateType?.GetField("TemporalUntil"),
                    ManaSiphonUntil = stateType?.GetField("ManaSiphonUntil"),
                    MagmaBarrierUntil = stateType?.GetField("MagmaBarrierUntil"),
                };
            }
        }
        return new ShroudAdapterState();
    }

    public static bool TryClearShroudWalkerState(
        object specialsTable,
        MethodInfo tryGetValueMethod,
        FieldInfo shroudWalkerUntilField,
        object playerKey)
    {
        try
        {
            var args = new object?[] { playerKey, null };
            bool found = tryGetValueMethod.Invoke(specialsTable, args) is true;
            if (!found || args[1] is not { } state) return false;

            if (shroudWalkerUntilField.GetValue(state) is double until && until != 0.0)
            {
                shroudWalkerUntilField.SetValue(state, 0.0);
                return true;
            }
            return false;
        }
        catch
        {
            return false;
        }
    }

    DoorsAdapterState GetDoorsAdapter()
    {
        long rev = GameEvents.AreaTick.Revision + GameEvents.AreaGenerated.Revision;
        var cached = Volatile.Read(ref _doorsAdapter);
        if (cached is not null && Volatile.Read(ref _doorsAdapterRev) == rev)
            return cached;

        lock (_adapterLock)
        {
            if (_doorsAdapter is not null && _doorsAdapterRev == rev)
                return _doorsAdapter;

            var next = ResolveDoorsAdapter();
            if (!next.FullAvailable && !_doorsWarned)
            {
                _doorsWarned = true;
                _log("[qol] CampaignDoors full adapter unavailable; falling back to public BreakSmashablesNear.");
            }
            else if (next.FullAvailable)
            {
                _doorsWarned = false;
            }
            _doorsAdapter = next;
            _doorsAdapterRev = rev;
            return next;
        }
    }

    static DoorsAdapterState ResolveDoorsAdapter()
    {
        const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        const BindingFlags InstFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var type = typeof(CampaignDoors);
        var areasTable = type.GetField("Areas", StaticFlags)?.GetValue(null);
        var areasTryGet = areasTable?.GetType().GetMethod("TryGetValue", BindingFlags.Instance | BindingFlags.Public);
        var supportedField = type.GetField("Supported", StaticFlags);
        var openDoorLocked = type.GetMethod("OpenDoorLocked", StaticFlags);
        var areaType = type.GetNestedType("Area", BindingFlags.NonPublic | BindingFlags.Public);
        var doorType = type.GetNestedType("Door", BindingFlags.NonPublic | BindingFlags.Public);
        return new DoorsAdapterState
        {
            AreasTable = areasTable,
            AreasTryGetValue = areasTryGet,
            SupportedField = supportedField,
            OpenDoorLocked = openDoorLocked,
            GateField = areaType?.GetField("Gate", InstFlags),
            DoorsField = areaType?.GetField("Doors", InstFlags),
            DoorTypeProp = doorType?.GetProperty("Type", InstFlags),
            DoorXProp = doorType?.GetProperty("X", InstFlags),
            DoorYProp = doorType?.GetProperty("Y", InstFlags),
        };
    }

    // CampaignDoors.AllowsArea publishes ordinary map doors only in the two Dungeon layouts.
    internal static bool IsOrdinaryMap(string areaId, bool isMap) =>
        isMap && areaId is "MapWorldsDungeon" or "MapAtlasDungeon";

    async Task TryAutoOpenNearbyDoorsAsync(Player player, ConvenienceConfig cfg)
    {
        if (player.Instance is not { } instance || player.PlayerLife == 0 || player.Layout is not { } layout) return;
        double now = Game.AreaTime(player);
        var tickState = _doorTicks.GetOrCreateValue(player);
        if (ReferenceEquals(tickState.Instance, instance) && now >= tickState.LastScanTime
            && now - tickState.LastScanTime < AutoDoorTickIntervalSeconds) return;
        tickState.Instance = instance;
        tickState.LastScanTime = now;
        string areaId = layout.Id ?? "";
        var areaInfo = Game.RuleAreaInfo(player);
        bool isMapRun = Game.MapRunOf(player) is not null;
        bool isMapArea = areaInfo.IsMap || ServerLevels.IsMapArea(areaId);
        bool isTown = areaInfo.IsTown || WaypointCatalog.Areas.IsTown(layout.Hash);
        bool isHub = Game.IsNonCombatHub(player);
        bool inLab = LabyrinthTrials.InLabyrinth(areaId);
        int? labDiff = LabyrinthDay.DifficultyOf(areaId);
        if (isTown || isHub || areaInfo.IsHideout || inLab || labDiff is not null) return;
        bool map = IsOrdinaryMap(areaId, isMapRun || isMapArea);
        if (!map && (areaInfo.IsLeagueArea || !IsAutoDoorAreaAllowed(areaId, isMapRun, isMapArea, isTown, isHub, inLab, labDiff)))
            return;

        var pos = player.Walk.Position(now);
        if (layout.InFeatureArea(pos.X, pos.Y)) return;
        if (!map && (cfg.AutoOpenChests || cfg.AutoOpenBreakables))
            await OpenOrdinaryContainers(player, instance, cfg, pos);
        if (!(map ? cfg.AutoOpenMapDoors : cfg.AutoOpenCampaignDoors)
            || !StillHere(player, instance, cfg)) return;
        var adapter = GetDoorsAdapter();
        if (!adapter.FullAvailable)
        {
            if (!map && LabyrinthTrials.For(areaId) is null)
                await CampaignDoors.BreakSmashablesNear(player, pos, cfg.AutoOpenRadius);
            return;
        }

        object? areaObj;
        try
        {
            var args = new object?[] { instance, null };
            if (adapter.AreasTryGetValue!.Invoke(adapter.AreasTable, args) is not true || args[1] is null)
                return;
            areaObj = args[1];
        }
        catch
        {
            return;
        }

        if (adapter.GateField!.GetValue(areaObj) is not SemaphoreSlim gate)
            return;
        if (!await gate.WaitAsync(0))
            return;

        try
        {
            if (!StillHere(player, instance, cfg)) return;

            if (adapter.DoorsField!.GetValue(areaObj) is not IList doors || doors.Count == 0)
                return;
            if (adapter.SupportedField!.GetValue(null) is not IDictionary supported || supported.Count == 0)
                return;

            var quests = Game.QuestsOf(player);
            HashSet<string>? questTypes = BuildQuestControlledTypes(quests, areaId);
            bool hasTrial = LabyrinthTrials.For(areaId) is not null;
            List<(int X, int Y)>? labObjectPoints = hasTrial ? CollectLabyrinthObjectPoints(layout.Level) : null;

            List<(object Door, object Def)>? toOpen = null;
            foreach (var doorObj in doors)
            {
                if (doorObj is null) continue;
                string? type = adapter.DoorTypeProp!.GetValue(doorObj) as string;
                if (string.IsNullOrEmpty(type)) continue;
                int x = Convert.ToInt32(adapter.DoorXProp!.GetValue(doorObj), CultureInfo.InvariantCulture);
                int y = Convert.ToInt32(adapter.DoorYProp!.GetValue(doorObj), CultureInfo.InvariantCulture);

                if (!supported.Contains(type)) continue;
                object? defObj = supported[type];
                if (defObj is null) continue;

                bool alreadyTransitioned = instance.Transitioned(type, x, y);
                bool inFeatureArea = layout.InFeatureArea(x, y);
                bool nearLabObj = hasTrial && labObjectPoints is { Count: > 0 } && IsNearAnyPoint(x, y, labObjectPoints, LabyrinthBarDoorGuardRadius);
                bool isQuestWall = quests.RoomObjectRemovedBy(areaId, type) is not null;
                bool isBarDoorInTrial = hasTrial && type.Equals(LabyrinthTrials.BarDoor, StringComparison.OrdinalIgnoreCase);

                if (!ShouldAutoOpenDoor(
                        type, x, y, pos.X, pos.Y, cfg.AutoOpenRadius,
                        alreadyTransitioned, questTypes, isQuestWall,
                        inFeatureArea, nearLabObj, isBarDoorInTrial))
                    continue;

                (toOpen ??= []).Add((doorObj, defObj));
            }

            if (toOpen is null) return;
            foreach (var (doorObj, defObj) in toOpen)
            {
                if (!StillHere(player, instance, cfg)) break;
                if (adapter.OpenDoorLocked!.Invoke(null, [player, areaObj, doorObj, defObj]) is Task task)
                    await task;
            }
        }
        catch (Exception ex)
        {
            _log($"[qol] auto_doors tick error in {areaId}: {ex.Message}");
        }
        finally
        {
            gate.Release();
        }
    }

    static HashSet<string>? BuildQuestControlledTypes(Quests.RuleSet quests, string areaId)
    {
        HashSet<string>? set = null;
        foreach (var d in quests.Doors(areaId))
            if (!string.IsNullOrWhiteSpace(d.Type)) (set ??= new(StringComparer.OrdinalIgnoreCase)).Add(d.Type);
        foreach (var o in quests.Objects(areaId))
            if (!string.IsNullOrWhiteSpace(o.ObjectType)) (set ??= new(StringComparer.OrdinalIgnoreCase)).Add(o.ObjectType);
        foreach (var b in quests.Blockers(areaId))
            if (!string.IsNullOrWhiteSpace(b.ObjectType)) (set ??= new(StringComparer.OrdinalIgnoreCase)).Add(b.ObjectType);
        return set;
    }

    static readonly PropertyInfo? LevelTileLabProps = typeof(ServerLevels.Level).GetProperty("TileLabyrinthObjects");
    static readonly PropertyInfo? LevelRoomObjsProps = typeof(ServerLevels.Level).GetProperty("RoomObjects");

    static List<(int X, int Y)> CollectLabyrinthObjectPoints(ServerLevels.Level? level)
    {
        var points = new List<(int X, int Y)>();
        if (level is null) return points;
        AppendPlacedObjectPoints(points, LevelTileLabProps?.GetValue(level) as IEnumerable, requireLabToken: false);
        AppendPlacedObjectPoints(points, LevelRoomObjsProps?.GetValue(level) as IEnumerable, requireLabToken: true);
        return points;
    }

    static void AppendPlacedObjectPoints(List<(int X, int Y)> dest, IEnumerable? items, bool requireLabToken)
    {
        if (items is null) return;
        PropertyInfo? typeProp = null;
        PropertyInfo? xProp = null;
        PropertyInfo? yProp = null;
        Type? lastType = null;
        foreach (var item in items)
        {
            if (item is null) continue;
            var t = item.GetType();
            if (t != lastType)
            {
                lastType = t;
                typeProp = t.GetProperty("Type");
                xProp = t.GetProperty("X");
                yProp = t.GetProperty("Y");
            }
            if (xProp is null || yProp is null) continue;
            if (requireLabToken)
            {
                string? objType = typeProp?.GetValue(item) as string;
                if (objType is null || !objType.Contains("Labyrinth", StringComparison.OrdinalIgnoreCase))
                    continue;
            }
            int x = Convert.ToInt32(xProp.GetValue(item), CultureInfo.InvariantCulture);
            int y = Convert.ToInt32(yProp.GetValue(item), CultureInfo.InvariantCulture);
            dest.Add((x, y));
        }
    }

    public static bool IsNearAnyPoint(int x, int y, IReadOnlyList<(int X, int Y)> points, int radius)
    {
        long maxDistSq = (long)radius * radius;
        for (int i = 0; i < points.Count; i++)
        {
            long dx = x - points[i].X;
            long dy = y - points[i].Y;
            if (dx * dx + dy * dy <= maxDistSq) return true;
        }
        return false;
    }

    public static bool IsAutoDoorAreaAllowed(
        string? areaId,
        bool isMapRun,
        bool isMapArea,
        bool isTown,
        bool isNonCombatHub,
        bool inLabyrinth,
        int? labyrinthDifficulty)
    {
        if (isMapRun || isMapArea || isTown || isNonCombatHub || inLabyrinth || labyrinthDifficulty is not null)
            return false;
        if (string.IsNullOrWhiteSpace(areaId)) return false;
        if (!CampaignProgressionEngine.IsActAreaId(areaId)) return false;
        foreach (var token in DeniedAreaTokens)
        {
            if (areaId.Contains(token, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
    }

    public static bool IsAllowedCampaignDoorType(string? doorType)
    {
        if (string.IsNullOrWhiteSpace(doorType)) return false;
        foreach (var denied in DeniedDoorPathTokens)
        {
            if (doorType.Contains(denied, StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return AllowedCampaignDoorTypes.Contains(doorType);
    }

    public static bool ShouldAutoOpenDoor(
        string? doorType,
        int doorX,
        int doorY,
        int playerX,
        int playerY,
        int radius,
        bool alreadyTransitioned,
        IReadOnlySet<string>? questControlledTypes,
        bool isQuestWall,
        bool inFeatureArea,
        bool nearLabyrinthObject,
        bool isBarDoorInTrialArea)
    {
        if (alreadyTransitioned || inFeatureArea || isQuestWall) return false;
        if (nearLabyrinthObject) return false;
        if (!IsAllowedCampaignDoorType(doorType)) return false;
        if (questControlledTypes is not null && questControlledTypes.Contains(doorType!)) return false;
        long dx = doorX - playerX;
        long dy = doorY - playerY;
        long r = Math.Max(0, radius);
        return dx * dx + dy * dy <= r * r;
    }

    public static bool ParseRecipesUnlockArgs(string[] args, out bool includeAll)
    {
        includeAll = false;
        if (args.Length == 0) return true;
        if (args.Length == 1 && string.Equals(args[0], "all", StringComparison.OrdinalIgnoreCase))
        {
            includeAll = true;
            return true;
        }
        return false;
    }

    public static bool ParseToggleArgs(string[] args, out bool? next)
    {
        next = null;
        if (args.Length == 0) return true;
        if (args.Length != 1) return false;
        switch (args[0].Trim().ToLowerInvariant())
        {
            case "on" or "1" or "true" or "yes":
                next = true;
                return true;
            case "off" or "0" or "false" or "no":
                next = false;
                return true;
            default:
                return false;
        }
    }

    public static bool TryParseActArgument(string[] args, int minAct, int maxAct, out int act)
    {
        act = -1;
        if (args.Length != 1) return false;
        if (!int.TryParse(args[0].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int parsed))
            return false;
        if (parsed < minAct || parsed > maxAct) return false;
        act = parsed;
        return true;
    }

    public static bool TryGetCampaignAreaAct(string? areaId, out int act)
    {
        act = 0;
        if (string.IsNullOrWhiteSpace(areaId)) return false;
        var m = CampaignAreaActRegex.Match(areaId);
        if (!m.Success) return false;
        string digits = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out act);
    }

    public static bool IsPreservedEndgameOrLeagueFlag(string? flag)
    {
        if (string.IsNullOrWhiteSpace(flag)) return true;
        if (PreservedExactQuestFlags.Contains(flag)) return true;
        foreach (var token in PreservedQuestFlagTokens)
        {
            if (flag.Contains(token, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static WaypointsResetResult PartitionWaypointsReset(
        IEnumerable<string> waypoints,
        IEnumerable<string> visited,
        IEnumerable<string> questFlags,
        int targetAct)
    {
        var keptWp = new List<string>();
        var removedWp = new List<string>();
        foreach (var id in waypoints)
        {
            if (TryGetCampaignAreaAct(id, out int act) && act > targetAct) removedWp.Add(id);
            else keptWp.Add(id);
        }

        var keptVisited = new List<string>();
        var removedVisited = new List<string>();
        foreach (var id in visited)
        {
            if (TryGetCampaignAreaAct(id, out int act) && act > targetAct) removedVisited.Add(id);
            else keptVisited.Add(id);
        }

        var derivedToClear = new List<string>();
        foreach (var flag in questFlags)
        {
            if (string.IsNullOrWhiteSpace(flag) || IsPreservedEndgameOrLeagueFlag(flag)) continue;
            var m = VisitedCampaignFlagRegex.Match(flag);
            if (!m.Success) continue;
            if (int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int act) && act > targetAct)
                derivedToClear.Add(flag);
        }

        return new WaypointsResetResult(keptWp, removedWp, keptVisited, removedVisited, derivedToClear);
    }

    public static bool ShouldClearCampaignQuestFlag(string? flag, int targetAct)
    {
        if (string.IsNullOrWhiteSpace(flag)) return false;
        if (IsPreservedEndgameOrLeagueFlag(flag)) return false;

        if (targetAct < 2 && Act2PostBanditFlags.Contains(flag, StringComparer.OrdinalIgnoreCase))
            return true;
        if (targetAct < 5 && Act5StoryFlags.Contains(flag, StringComparer.OrdinalIgnoreCase))
            return true;
        if (targetAct < 10 && string.Equals(flag, "EndGameAvailable", StringComparison.OrdinalIgnoreCase))
            return true;

        var m = CampaignQuestFlagRegex.Match(flag);
        if (!m.Success) return false;
        return int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int act) && act > targetAct;
    }

    public static QuestsResetResult PartitionQuestsReset(IEnumerable<string> questFlags, int targetAct)
    {
        var toClear = new List<string>();
        bool clearsAct10 = false;
        bool clearsAct5 = false;
        foreach (var flag in questFlags)
        {
            if (!ShouldClearCampaignQuestFlag(flag, targetAct)) continue;
            toClear.Add(flag);
            if (string.Equals(flag, "EndGameAvailable", StringComparison.OrdinalIgnoreCase))
                clearsAct10 = true;
            if (string.Equals(flag, "SinOnKitavaDefeat", StringComparison.OrdinalIgnoreCase)
                || string.Equals(flag, "a5q6-CompletedBoss", StringComparison.OrdinalIgnoreCase))
                clearsAct5 = true;
        }
        toClear.Sort(StringComparer.Ordinal);
        return new QuestsResetResult(toClear, clearsAct10, clearsAct5);
    }

    async Task ExecuteWaypointsResetAsync(Player player, int targetAct)
    {
        bool ru = InGameText.IsRu;
        if (player.Closed || player.Character is not { } ch || string.IsNullOrWhiteSpace(ch.Name))
        {
            await TellAsync(player, InGameText.L(ru,
                "[balance-studio] Персонаж недоступен.",
                "[balance-studio] Character is unavailable."));
            return;
        }

        List<string> wpSnapshot;
        lock (ch.Waypoints) wpSnapshot = [.. ch.Waypoints];
        List<string> visitedSnapshot;
        lock (ch.Visited) visitedSnapshot = [.. ch.Visited];
        var flagSnapshot = ch.QuestFlagsSnapshot();

        var plan = PartitionWaypointsReset(wpSnapshot, visitedSnapshot, flagSnapshot, targetAct);

        lock (ch.Waypoints)
        {
            ch.Waypoints.Clear();
            ch.Waypoints.UnionWith(plan.KeptWaypoints);
        }
        lock (ch.Visited)
        {
            ch.Visited.Clear();
            ch.Visited.UnionWith(plan.KeptVisited);
        }

        CharacterSaves.SetWaypoints(ch.Name, plan.KeptWaypoints);
        CharacterSaves.SetVisited(ch.Name, plan.KeptVisited);

        if (plan.DerivedFlagsToClear.Count > 0)
            await Game.SetQuestFlags(player, plan.DerivedFlagsToClear, on: false);

        await Game.SendWaypointList(player, "waypoints_reset");

        await TellAsync(player, InGameText.L(ru,
            $"[balance-studio] Вейпоинты откачены до акта {targetAct} включительно: удалено {plan.RemovedWaypoints.Count} вейпоинт(ов), {plan.RemovedVisited.Count} посещённых локаций, {plan.DerivedFlagsToClear.Count} Visited-флаг(ов). Сюжетные и эндгейм-флаги сохранены.",
            $"[balance-studio] Waypoints reset through Act {targetAct}: removed {plan.RemovedWaypoints.Count} waypoint(s), {plan.RemovedVisited.Count} visited area(s), {plan.DerivedFlagsToClear.Count} derived Visited flag(s). Story and endgame flags preserved."));
    }

    async Task ExecuteQuestsResetAsync(Player player, int targetAct)
    {
        bool ru = InGameText.IsRu;
        if (player.Closed || player.Character is not { } ch)
        {
            await TellAsync(player, InGameText.L(ru,
                "[balance-studio] Персонаж недоступен.",
                "[balance-studio] Character is unavailable."));
            return;
        }

        var flagSnapshot = ch.QuestFlagsSnapshot();
        var plan = PartitionQuestsReset(flagSnapshot, targetAct);
        if (plan.FlagsToClear.Count == 0)
        {
            await TellAsync(player, InGameText.L(ru,
                $"[balance-studio] Квестовых флагов кампании после акта {targetAct} не найдено. Смените зону при необходимости.",
                $"[balance-studio] No campaign quest flags found after Act {targetAct}. Change zone if needed."));
            return;
        }

        await Game.SetQuestFlags(player, plan.FlagsToClear, on: false);

        string kitavaNoteRu = plan.ClearsKitavaAct10Penalty
            ? " Сброшен флаг EndGameAvailable (штраф Китавы акта 10: -30% к сопротивлениям)."
            : "";
        string kitavaNoteEn = plan.ClearsKitavaAct10Penalty
            ? " Cleared EndGameAvailable (Act 10 Kitava -30% resistance penalty)."
            : "";
        string scopeRu = targetAct == 0 ? "всех актов кампании" : $"актов после {targetAct}";
        string scopeEn = targetAct == 0 ? "all campaign acts" : $"acts after {targetAct}";

        await TellAsync(player, InGameText.L(ru,
            $"[balance-studio] Сброшено квестовых флагов ({scopeRu}): {plan.FlagsToClear.Count}.{kitavaNoteRu} Лабиринт, Атлас, лиги и эндгейм сохранены. Смените зону для обновления объектов и NPC.",
            $"[balance-studio] Cleared {plan.FlagsToClear.Count} quest flag(s) ({scopeEn}).{kitavaNoteEn} Labyrinth, Atlas, league, and endgame flags preserved. Change zone to refresh world objects and NPCs."));
    }

    async Task<bool> RequireAccessAsync(AccessControl access, Player player, string cmdName)
    {
        if (access.CanRunBalanceStudioCommand(player, cmdName))
            return true;
        await TellAsync(player, InGameText.L(
            $"[balance-studio] Команда /{cmdName} доступна только администраторам.",
            $"[balance-studio] Command /{cmdName} is restricted to server admins."));
        return false;
    }

    static Task TellAsync(Player player, string message) => Program.PlayerOf(player).Tell(message);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _state.ConvenienceChanged -= RefreshConvenience;
        bool restoreScale;
        lock (_hookLock)
        {
            restoreScale = _scale is not null;
            if (_owner is not null) BindHooks(_owner, new());
            foreach (var sub in _subs)
            {
                try { sub.Dispose(); } catch { }
            }
            _subs.Clear();
            _owner = null;
        }
        if (restoreScale)
            PlayerRuleRefresh.Online(static p => Game.SendCharacterStats(p, PlayerStatChange.Build), _log);
    }
}
