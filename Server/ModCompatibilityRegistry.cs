namespace BalanceStudio;

public sealed record StudioSubsystemState(
    bool LootWeights,
    bool Exciting,
    bool WellRolled,
    bool Cosmetics,
    bool Pets,
    bool Idols,
    bool Affliction,
    bool FastCampaign,
    bool VaalGems,
    bool CraftingBenchUnlock,
    bool FullStackDrops = false,
    bool AffixTierWindow = false,
    bool SuppressShroudWalker = false,
    bool AutoOpenCampaignDoors = false,
    bool AntiClutterMerge = false,
    bool SmartIdentify = false,
    bool ClassicHarvest = false,
    bool PassiveTrees = false,
    bool AutoLevelGems = false,
    bool ChatHub = false,
    bool DropFeed = false,
    bool DeathRecap = false,
    bool BossLootTables = false,
    bool BreachTree = false,
    bool CurrencyExchange = false,
    bool LabEnchantOrb = false,
    bool CadiroFated = false,
    bool MirageRestored = false,
    bool Act4SoftlockFixes = false,
    bool AtlasTree = false,
    bool NaturalMapTierDrops = false,
    bool V14Rules = false,
    string[]? ActiveV14Subsystems = null,
    bool SkipCampaign = false,
    bool Difficulty = false,
    bool Ladder = false,
    bool GemBalance = false,
    bool Backpack = false,
    bool Ring3 = false,
    bool QuestGems = false,
    bool KillCounter = false,
    bool CharacterModel = false,
    bool NobleBlood = false,
    bool PerfectRolls = false,
    bool DropSockets = false,
    AutomationConfig? Automation = null,
    ItemRulesConfig? ItemRules = null,
    bool SkillCoinReroll = false,
    bool ExcitingExtras = false,
    bool LegacyRewards = false,
    [property: System.Text.Json.Serialization.JsonIgnore] bool MercenaryExile = false,
    [property: System.Text.Json.Serialization.JsonIgnore] bool Sentinel = false,
    [property: System.Text.Json.Serialization.JsonIgnore] bool Outfits = false,
    [property: System.Text.Json.Serialization.JsonIgnore] bool TreeMultipliers = false,
    [property: System.Text.Json.Serialization.JsonIgnore] bool Spectres = false,
    [property: System.Text.Json.Serialization.JsonIgnore] bool Namesmith = false,
    [property: System.Text.Json.Serialization.JsonIgnore] bool StashAffinities = false,
    [property: System.Text.Json.Serialization.JsonIgnore] bool SaveStates = false,
    [property: System.Text.Json.Serialization.JsonIgnore] bool SandboxWithdraw = false,
    [property: System.Text.Json.Serialization.JsonIgnore] bool SandboxTools = false)
{
    [System.Text.Json.Serialization.JsonIgnore] internal StashAction Commands { get; init; }
    internal bool Reveal { get; init; }
    internal bool ZenConvenience { get; init; }
    internal bool PyroConvenience { get; init; }
    internal bool PyroLoot { get; init; }
    internal bool PyroCombat { get; init; }
    public static StudioSubsystemState FromSnapshot(BalanceSnapshot snap)
    {
        var qol = snap.EffectiveConvenience;
        var mercenary = MercenaryConfig.ReadFromV14(snap.EffectiveV14);
        var activeV14Subs = V14Registry.Shared.GetActiveCompatibilitySubsystems(snap.EffectiveV14);
        return new(
        Backpack: LimitsConfig.ReadFromV14(snap.EffectiveV14) is { Enabled: true, Backpack: true },
        Ring3: snap.EffectiveConvenience.UnlockThirdRingSlot,
        QuestGems: snap.Difficulty.Campaign is { Enabled: true, QuestGemsAllClasses: true },
        KillCounter: snap.EffectiveConvenience.UniversalMapKillCounter,
        CharacterModel: snap.Cosmetics.CharacterModel.Enabled,
        MercenaryExile: mercenary is { Enabled: true, ExileDuel: true },
        Sentinel: snap.EffectiveSentinel.Enabled,
        Outfits: snap.EffectiveOutfits.Enabled,
        TreeMultipliers: snap.EffectiveTreeMultipliers.Active,
        Spectres: snap.EffectiveSpectres.Enabled,
        SaveStates: snap.EffectiveSaveStates.Enabled,
        SandboxWithdraw: snap.EffectiveSandbox.Enabled,
        SandboxTools: snap.EffectiveSandbox.ToolsEnabled,
        Namesmith: snap.EffectiveNamesmith.Enabled,
        StashAffinities: snap.StashAffinitiesActive,
        NobleBlood: mercenary is { Enabled: true, RemoveNobleBloodPenalty: true },
        SkipCampaign: snap.SkipCampaign.Enabled,
        Difficulty: snap.Difficulty.AnyActive,
        Ladder: snap.Ladder.Enabled,
        GemBalance: snap.HasAnyGemOverrides,
        BossLootTables: snap.Loot.BossTables.Count > 0,
        LootWeights: !(snap.Loot with { BossTables = new(), FullStackDrops = new(), AntiClutter = new(), SmartIdentify = new() }).IsEmpty,
        Exciting: snap.Exciting.AnyActive,
        ExcitingExtras: snap.Exciting.ExtraEdits > 0,
        LegacyRewards: snap.EffectiveTargeted.RottingActive || snap.EffectiveTargeted.BossesActive || snap.EffectiveTargeted.ShippingActive,
        WellRolled: snap.Exciting.WellRolled.IsActive,
        Cosmetics: snap.Cosmetics.Drops?.Enabled ?? false,
        Pets: snap.Cosmetics.Pets?.Enabled ?? false,
        Idols: snap.Idols?.Enabled ?? false,
        Affliction: snap.Affliction?.Enabled ?? false,
        FastCampaign: snap.FastCampaign?.Enabled ?? false,
        VaalGems: (snap.Crafting.Vaal?.Enabled ?? false) && !(snap.Crafting.Vaal?.Gems?.IsDefault ?? true),
        CraftingBenchUnlock: (snap.Crafting.Bench?.Enabled ?? false) && (snap.Crafting.Bench?.UnlockAllRecipes ?? false),
        FullStackDrops: !(snap.Loot.FullStackDrops?.IsEmpty ?? true),
        PerfectRolls: snap.Exciting.PerfectRolls.IsActive,
        DropSockets: SocketsConfig.ReadFromV14(snap.EffectiveV14).HasActiveDrops,
        AffixTierWindow: snap.Exciting.AffixTierWindow.IsActive,
        SuppressShroudWalker: snap.EffectiveConvenience.SuppressShroudWalker,
        AutoOpenCampaignDoors: snap.EffectiveConvenience.AutoOpenCampaignDoors,
        AntiClutterMerge: snap.Loot.AntiClutter?.MergeSmallCurrency ?? false,
        SmartIdentify: snap.Loot.SmartIdentify?.Enabled ?? false,
        ClassicHarvest: snap.Crafting.ClassicHarvest?.Enabled ?? false,
        BreachTree: snap.Trees?.Breach is { IsEmpty: false },
        PassiveTrees: snap.Trees is { IsEmpty: false },
        AutoLevelGems: snap.EffectiveConvenience.AutoLevelGems,
        ChatHub: snap.EffectiveChatHub.Enabled,
        DropFeed: snap.EffectiveDropFeed.Enabled,
        DeathRecap: snap.EffectiveDeathRecap.Enabled,
        Automation: snap.EffectiveAutomation,
        ItemRules: snap.EffectiveItemRules,
        SkillCoinReroll: CurrencyConfig.SkillCoinsEnabled(snap),
        CurrencyExchange: snap.EffectiveCurrencyExchange.Enabled,
        LabEnchantOrb: snap.EffectiveLabEnchantOrb.Enabled,
        CadiroFated: snap.EffectiveCadiroFated.CadiroEnabled,
        MirageRestored: snap.EffectiveMirageRestored.Enabled,
        Act4SoftlockFixes: snap.EffectiveConvenience.FixAct4GrandArena || snap.EffectiveConvenience.FixAct4AscentPortal,
        AtlasTree: snap.Trees?.AtlasNodes is { Count: > 0 },
        NaturalMapTierDrops: snap.EffectiveConvenience.FixNaturalMapTierDrops,
        V14Rules: V14Registry.Shared.CountActiveSections(snap.EffectiveV14) > 0,
        ActiveV14Subsystems: activeV14Subs.Length > 0 ? activeV14Subs : null)
        {
            Commands = snap.EffectiveStashCommands.Requested,
            Reveal = qol.FullMapReveal,
            ZenConvenience = qol.AnyHhFilter || qol.CharacterSizeEnabled || qol.AnyAutoOpen
                || snap.Cosmetics.Pets?.Enabled == true,
            PyroConvenience = qol.GoldPickupMultiplier > 1 || snap.Gamba.PriceByCharacterLevel
                || mercenary is { Enabled: true, CampaignLevelGate: not (null or MercenaryConfig.VanillaLevelGate) },
            PyroLoot = snap.EffectivePolish.LootActive,
            PyroCombat = snap.EffectivePolish.CombatActive,
        };
    }

    public bool IsActive(string key) => key switch
    {
        "fullMapReveal" => Reveal,
        "zenConvenience" => ZenConvenience,
        "pyroConvenience" => PyroConvenience,
        "pyroLoot" => PyroLoot,
        "pyroCombat" => PyroCombat,
        "backpack" => Backpack,
        "ring3" => Ring3,
        "questGems" => QuestGems,
        "killCounter" => KillCounter,
        "characterModel" => CharacterModel,
        "nobleBlood" => NobleBlood,
        "mercenaryExile" => MercenaryExile,
        "sentinel" => Sentinel,
        "outfits" => Outfits,
        "namesmith" => Namesmith,
        "saveStates" => SaveStates,
        "stashAffinities" => StashAffinities,
        "stashDeposit" => Commands.HasFlag(StashAction.Deposit),
        "stashSort" => Commands.HasFlag(StashAction.Sort),
        "stashMaps" => Commands.HasFlag(StashAction.Maps),
        "skipCampaign" => SkipCampaign,
        "difficulty" => Difficulty,
        "ladder" => Ladder,
        "gemBalance" => GemBalance,
        "lootWeights" => LootWeights,
        "bossLootTables" => BossLootTables,
        "exciting" => Exciting,
        "legacyRewards" => LegacyRewards,
        "wellRolled" => WellRolled,
        "cosmetics" => Cosmetics,
        "pets" => Pets,
        "idols" => Idols,
        "affliction" => Affliction,
        "fastCampaign" => FastCampaign,
        "vaalGems" => VaalGems,
        "craftingBenchUnlock" => CraftingBenchUnlock,
        "fullStackDrops" => FullStackDrops,
        "perfectRolls" => PerfectRolls,
        "dropSockets" => DropSockets,
        "affixTierWindow" => AffixTierWindow,
        "suppressShroudWalker" => SuppressShroudWalker,
        "autoOpenCampaignDoors" => AutoOpenCampaignDoors,
        "antiClutterMerge" => AntiClutterMerge,
        "smartIdentify" => SmartIdentify,
        "classicHarvest" => ClassicHarvest,
        "skillCoinReroll" => SkillCoinReroll,
        "passiveTrees" => PassiveTrees,
        "breachTree" => BreachTree,
        "autoLevelGems" => AutoLevelGems,
        "chatHub" => ChatHub,
        "dropFeed" => DropFeed,
        "deathRecap" => DeathRecap,
        "classAffixes" => ItemRules?.Affixes == true,
        "jewelLimits" => ItemRules?.Caps == true,
        "attributeRates" => ItemRules?.Attributes == true,
        "baseStats" => ItemRules?.Standing == true,
        "anywhere" => ItemRules?.Anywhere == true,
        "foulborn" => ItemRules?.Foulborn == true,
        "autoFlask" => Automation?.AutoFlask == true,
        "equipmentLevel" => Automation?.NoLevelReq == true,
        "uniqueTracker" => Automation?.UniqueTracker == true,
        "pickupValue" => Automation?.PickupValue == true,
        "bonusCurrency" => Automation is { CurrencyBonus: true, CurrencyRate: > 0 },
        "campaignMaps" => Automation is { CampaignMaps: true, MapChance: > 0 },
        "groundTools" => Automation is { Magnet: true } or { Merge: true },
        "currencyExchange" => CurrencyExchange,
        "labEnchantOrb" => LabEnchantOrb,
        "cadiroFated" => CadiroFated,
        "mirageRestored" => MirageRestored,
        "act4SoftlockFixes" => Act4SoftlockFixes,
        "atlasTree" => AtlasTree,
        "naturalMapTierDrops" => NaturalMapTierDrops,
        "v14Rules" => V14Rules,
        _ => ActiveV14Subsystems is { Length: > 0 } subs && subs.Contains(key, StringComparer.OrdinalIgnoreCase),
    };
}

public sealed record ModCompatibilityEntry(
    string ModId,
    string Category,
    string ActiveSeverity,
    string InactiveSeverity,
    string ActiveRu,
    string ActiveEn,
    string InactiveRu,
    string InactiveEn,
    string[] Subsystems,
    string[] PeerMods);

public sealed record ModCompatibilityFinding(
    string ModId,
    string Category,
    string Severity,
    bool Loaded,
    bool SubsystemActive,
    bool PeerConflict,
    string MessageRu,
    string MessageEn,
    string[] Subsystems,
    string[] PeerMods);

public sealed record ModCompatibilityReport(
    DateTime EvaluatedUtc,
    StudioSubsystemState Subsystems,
    string[] LoadedMods,
    ModCompatibilityFinding[] Detected,
    ModCompatibilityFinding[] Registry,
    int ConflictCount,
    int PartialCount,
    int InfoCount)
{
    public string[] UnknownModIds { get; init; } = [];
    public DateTime? LastSuccessUtc { get; init; }
    public bool ReadFailed { get; init; }
}

internal static class ModCompatibilityRegistry
{
    public const string Conflict = "conflict";
    public const string Partial = "partial";
    public const string Info = "info";
    const string SelfModId = "balance-studio";

    public static readonly IReadOnlyList<ModCompatibilityEntry> Entries =
    [
        new("zenexile", "qol", Conflict, Info,
            "Оставьте фильтр украденных свойств, размер персонажа, автосбор и открытие объектов в одном моде.",
            "Use one mod for stolen modifiers, character size, automatic pickup and opening objects.",
            "ZenExile также управляет размером персонажа, подбором и открытием объектов.",
            "ZenExile also controls character size, pickup and opening objects.",
            ["zenConvenience"], []),
        new("zenmap", "qol", Partial, Info,
            "Оба мода раскрывают мини-карту при создании области. Достаточно одного обработчика.",
            "Both mods reveal the minimap on area creation. One handler is enough.",
            "ZenMap раскрывает мини-карту. Раскрытие в Balance Studio выключено.",
            "ZenMap reveals the minimap. Reveal is off in Balance Studio.",
            ["fullMapReveal"], []),
        new("pyrostweaks", "qol", Conflict, Info,
            "Проверьте дублирование правил карты, подбора, цен, встреч, бросков, доставки, боя и косметики.",
            "Check for overlapping map, pickup, pricing, encounter, item roll, shipping, combat and cosmetic rules.",
            "У Pyro's Tweaks есть аналогичные настройки. Включайте каждое правило только в одном моде.",
            "Pyro's Tweaks has overlapping settings. Enable each rule in one mod only.",
            ["fullMapReveal", "pyroConvenience", "pyroLoot", "pyroCombat"], []),
        new("pyrostweaks-core-patch", "other", Conflict, Info,
            "Изменённое ядро может иначе обрабатывать правила Pyro's Tweaks. Поддерживается штатное ядро.",
            "A patched core may apply Pyro's Tweaks rules differently. Only the stock core is supported.",
            "Для Balance Studio патч ядра не требуется. Совместимость изменённого ядра не проверена.",
            "Balance Studio requires no core patch. Patched core compatibility is unverified.",
            ["fullMapReveal", "pyroConvenience", "pyroLoot", "pyroCombat"], []),
        new(
            ModId: "vaalforged-drop",
            Category: "loot",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Обе системы изменяют веса дропа валюты, скарабеев, гадальных карт и уников. Оставьте активным только один регулятор дропа.",
            ActiveEn: "Both modify drop weights for currency, scarabs, divination cards, and uniques. Keep only one drop balancer active.",
            InactiveRu: "Мод управляет весами дропа. Сейчас веса лута в Balance Studio не изменены, но при их включении возникнет конфликт.",
            InactiveEn: "This mod adjusts drop weights. Balance Studio loot weights are currently stock; enabling them will cause a conflict.",
            Subsystems: ["lootWeights"],
            PeerMods: []),
        new(
            ModId: "itemforge",
            Category: "items",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Глобальные лимиты, атрибуты или пары Foulborn требуют одного владельца. Запись заблокирована.",
            ActiveEn: "Global limits, attributes or Foulborn pairs need a single owner. Changes are blocked.",
            InactiveRu: "При загруженном ItemForge правила предметов недоступны.",
            InactiveEn: "Item rules are unavailable while ItemForge is loaded.",
            Subsystems: ["classAffixes", "jewelLimits", "attributeRates", "baseStats", "foulborn"],
            PeerMods: []),
        new(
            ModId: "excitingitems",
            Category: "items",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Пересекается с подсистемой Exciting / Smart Loot (Well-Rolled и особые свойства). Не отключайте мод, если на персонаже уже есть его предметы.",
            ActiveEn: "Overlaps with Exciting / Smart Loot (Well-Rolled and special modifiers). Do not disable this mod while characters hold its items.",
            InactiveRu: "Подсистема Exciting сейчас выключена. Не отключайте мод, если на персонаже уже есть его предметы.",
            InactiveEn: "Exciting is currently off. Do not disable this mod while characters hold its items.",
            Subsystems: ["exciting", "anywhere"],
            PeerMods: []),
        new(
            ModId: "cosmeticdrops",
            Category: "cosmetics",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Обе системы управляют выдачей и блокировкой MTX и убежищ. Отключите встроенную подсистему Cosmetics в Balance Studio или сам мод.",
            ActiveEn: "Both control cosmetic and hideout drops and locks. Disable the built-in Cosmetics subsystem in Balance Studio or the mod.",
            InactiveRu: "Встроенная подсистема Cosmetics сейчас выключена. При её включении возникнет конфликт за выдачу MTX.",
            InactiveEn: "Built-in Cosmetics drops are currently off. Enabling them will conflict over MTX grants.",
            Subsystems: ["cosmetics"],
            PeerMods: []),
        new(
            ModId: "le-trade-bridge",
            Category: "economy",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Пока мод загружен, он управляет общим файлом курсов и ручная публикация недоступна. Комиссия Фаустуса настраивается отдельно.",
            ActiveEn: "While loaded, this provider manages currency-exchange-rates.json and blocks manual publishing. Faustus gold fees are configured separately.",
            InactiveRu: "Пока мод загружен, он управляет общим файлом курсов и ручная публикация недоступна. Комиссия Фаустуса настраивается отдельно.",
            InactiveEn: "While loaded, this provider manages currency-exchange-rates.json and blocks manual publishing. Faustus gold fees are configured separately.",
            Subsystems: ["lootWeights", "currencyExchange"],
            PeerMods: ["liveeconomy", "le-trade-plus"]),
        new(
            ModId: "liveeconomy",
            Category: "economy",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Пока мод загружен, он управляет общим файлом курсов и ручная публикация недоступна. Комиссия Фаустуса настраивается отдельно.",
            ActiveEn: "While loaded, this provider manages currency-exchange-rates.json and blocks manual publishing. Faustus gold fees are configured separately.",
            InactiveRu: "Пока мод загружен, он управляет общим файлом курсов и ручная публикация недоступна. Комиссия Фаустуса настраивается отдельно.",
            InactiveEn: "While loaded, this provider manages currency-exchange-rates.json and blocks manual publishing. Faustus gold fees are configured separately.",
            Subsystems: ["lootWeights", "currencyExchange"],
            PeerMods: ["le-trade-bridge", "le-trade-plus"]),
        new(
            ModId: "hightieraffixes",
            Category: "items",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Пересекается с активной подсистемой Well-Rolled (Smart Loot) или «Окном тиров аффиксов», также меняющими тиры аффиксов.",
            ActiveEn: "Overlaps with active Well-Rolled (Smart Loot) or Affix Tier Window, which also modify affix tiers.",
            InactiveRu: "Подсистемы Well-Rolled и «Окно тиров аффиксов» сейчас выключены. При их включении тиры аффиксов будут обрабатываться двумя системами.",
            InactiveEn: "Well-Rolled and Affix Tier Window are currently off. Enabling either will have two systems modifying affix tiers.",
            Subsystems: ["wellRolled", "affixTierWindow"],
            PeerMods: []),
        new(
            ModId: "toptieronly",
            Category: "items",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Две системы могут менять тиры, значения свойств и базовую защиту. Оставьте по одному обработчику на источник.",
            ActiveEn: "Both systems can change tiers, numeric rolls and base defence. Use a single handler per source.",
            InactiveRu: "Внешний мод меняет тиры, значения свойств и базовую защиту.",
            InactiveEn: "The mod changes tiers, numeric rolls and base defence.",
            Subsystems: ["wellRolled", "affixTierWindow", "perfectRolls"],
            PeerMods: []),
        new(
            ModId: "qol",
            Category: "qol",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Взаимодействует с автоподбором питомцем, рецептами верстака, лут-фильтром и опознаванием. Не совмещайте с stashqol, deposit, loottools, currencyaura и petloot.",
            ActiveEn: "Interacts with pet auto-loot, bench recipe unlocks, loot filters, and identification. Avoid pairing with stashqol, deposit, loottools, currencyaura, or petloot.",
            InactiveRu: "Учитывайте взаимодействие с экспортируемым лут-фильтром и опознаванием предметов. Не совмещайте с stashqol, deposit, loottools, currencyaura и petloot.",
            InactiveEn: "Account for interactions with exported loot filters and item identification. Avoid pairing with stashqol, deposit, loottools, currencyaura, or petloot.",
            Subsystems: ["pets", "craftingBenchUnlock", "smartIdentify", "equipmentLevel", "pickupValue", "groundTools"],
            PeerMods: []),
        new(
            ModId: "qolhub",
            Category: "qol",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Оставьте один обработчик опознания, дополнительных слотов и дверей для каждой включённой функции.",
            ActiveEn: "Use one handler per enabled feature for identification, extra slots and doors.",
            InactiveRu: "Перед включением удобств проверьте настройки опознания и дополнительных слотов.",
            InactiveEn: "Check identification and extra slot settings before enabling these features.",
            Subsystems: ["smartIdentify", "backpack", "ring3", "autoOpenCampaignDoors", "autoFlask"],
            PeerMods: []),
        new(
            ModId: "autoidentify",
            Category: "qol",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Обе системы опознают предметы на земле: внешний мод будет массово опознавать и слабые вещи в обход весов «Умного опознавания дропа». Оставьте активным только один механизм опознавания.",
            ActiveEn: "Both identify ground drops: the external mod will blindly identify weaker items, bypassing Smart Drop Identification weights. Keep only one identification mechanism active.",
            InactiveRu: "Опознаёт предметы отдельно от Balance Studio; встроенное «Умное опознавание дропа» сейчас выключено. Проверьте правила лут-фильтра для опознанных предметов.",
            InactiveEn: "Identifies items independently of Balance Studio; built-in Smart Drop Identification is currently off. Verify your loot filter rules for identified items.",
            Subsystems: ["smartIdentify"],
            PeerMods: []),
        new(
            ModId: "fullstackdrops",
            Category: "loot",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Обе системы управляют размерами стаков при выпадении предметов (Full Stack Drops / слияние мелкой валюты). Оставьте активным только встроенный модуль в Balance Studio или этот мод.",
            ActiveEn: "Both modify drop stack sizes (Full Stack Drops / small currency merging). Keep only Balance Studio's built-in subsystem or this mod active.",
            InactiveRu: "Встроенные модули Full Stack Drops и слияния мелкой валюты сейчас выключены; мод работает без конфликта за размеры стаков.",
            InactiveEn: "Balance Studio's built-in Full Stack Drops and small currency merging are currently off; this mod runs without stack-size conflicts.",
            Subsystems: ["fullStackDrops", "antiClutterMerge"],
            PeerMods: []),
        new(
            ModId: "idols",
            Category: "items",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Обе системы управляют идолами Атласа. Оставьте активным только один модуль идолов.",
            ActiveEn: "Both manage Atlas Idols. Keep only one idols module active.",
            InactiveRu: "Встроенная система идолов в Balance Studio сейчас выключена. При её включении возникнет конфликт.",
            InactiveEn: "Built-in Idols are currently off in Balance Studio. Enabling them will cause a conflict.",
            Subsystems: ["idols"],
            PeerMods: []),
        new(
            ModId: "afflictionrelics",
            Category: "items",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Balance Studio автоматически приостанавливает встроенную подсистему Affliction, пока загружен этот мод.",
            ActiveEn: "Balance Studio automatically pauses its built-in Affliction subsystem while this mod is loaded.",
            InactiveRu: "Встроенная подсистема Affliction выключена; мод работает без пересечений.",
            InactiveEn: "Built-in Affliction is off; this mod runs without overlap.",
            Subsystems: ["affliction"],
            PeerMods: []),
        new(
            ModId: "fastcampaign",
            Category: "campaign",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Balance Studio автоматически приостанавливает встроенное ускорение кампании, пока загружен этот мод.",
            ActiveEn: "Balance Studio automatically pauses its built-in Fast Campaign bonuses while this mod is loaded.",
            InactiveRu: "Встроенное ускорение кампании выключено; мод работает без пересечений.",
            InactiveEn: "Built-in Fast Campaign is off; this mod runs without overlap.",
            Subsystems: ["fastCampaign"],
            PeerMods: []),
        new(
            ModId: "vaalgemmax",
            Category: "crafting",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Пересекается с активными настройками Vaal-коррапта камней в разделе «Крафт и пулы».",
            ActiveEn: "Overlaps with active Vaal gem corruption settings in Crafting & Pools.",
            InactiveRu: "Vaal-коррапт камней в Balance Studio сейчас выключен или на базовых значениях.",
            InactiveEn: "Balance Studio Vaal gem corruption is currently off or at stock defaults.",
            Subsystems: ["vaalGems"],
            PeerMods: []),
        new(
            ModId: "lootweights",
            Category: "loot",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Обе системы переопределяют веса дропа. Оставьте включённым только один источник весов.",
            ActiveEn: "Both override drop weights. Keep only one drop-weight source enabled.",
            InactiveRu: "Веса лута в Balance Studio не изменены; при их изменении возникнет конфликт.",
            InactiveEn: "Balance Studio loot weights are currently stock; modifying them will cause a conflict.",
            Subsystems: ["lootWeights"],
            PeerMods: []),
        new(
            ModId: "itemquantity",
            Category: "loot",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Множители количества предметов будут перемножаться с активными правилами дропа Balance Studio.",
            ActiveEn: "Item quantity multipliers stack with active Balance Studio loot rules.",
            InactiveRu: "Правила дропа Balance Studio не изменены; при включении множители количества будут перемножаться.",
            InactiveEn: "Balance Studio loot rules are stock; enabling them will stack quantity multipliers.",
            Subsystems: ["lootWeights"],
            PeerMods: []),
        new(
            ModId: "itemrarity",
            Category: "loot",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Множители редкости предметов будут перемножаться с активными правилами дропа Balance Studio.",
            ActiveEn: "Item rarity multipliers stack with active Balance Studio loot rules.",
            InactiveRu: "Правила дропа Balance Studio не изменены; при включении множители редкости будут перемножаться.",
            InactiveEn: "Balance Studio loot rules are stock; enabling them will stack rarity multipliers.",
            Subsystems: ["lootWeights"],
            PeerMods: []),
        new(
            ModId: "minionsrebuffed",
            Category: "other",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Изменения уровней камней и лимитов призыва складываются с усилением приспешников. Проверьте итоговые значения.",
            ActiveEn: "Gem level and summon limit edits combine with minion scaling. Check the effective values.",
            InactiveRu: "Внешний мод меняет приспешников, спектров и зачёт убийств.",
            InactiveEn: "The mod changes minion scaling, spectres and kill credit.",
            Subsystems: ["gemBalance", "v14Skills"],
            PeerMods: ["spectremanager"]),
        new(
            ModId: "harvestcrafts",
            Category: "crafting",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "При загруженном harvestcrafts встроенные рецепты Жатвы 3.11 и замена Augment приостановлены. Выберите один мод.",
            ActiveEn: "While harvestcrafts is loaded, Balance Studio suspends Classic Harvest 3.11 and its Augment override. Choose one mod.",
            InactiveRu: "Встроенный «Классический крафт Жатвы» в Balance Studio сейчас выключен; мод работает без конфликта.",
            InactiveEn: "Balance Studio's built-in Classic Harvest Crafting is currently off; this mod runs without conflict.",
            Subsystems: ["classicHarvest"],
            PeerMods: []),
        new(
            ModId: "transmog-outfits",
            Category: "cosmetics",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Проверьте внешний вид сохранённых комплектов после смены модели героя и настроек косметики.",
            ActiveEn: "Check saved outfits after changing a character model or cosmetic settings.",
            InactiveRu: "Комплекты внешнего вида управляются отдельным модом.",
            InactiveEn: "Outfits are managed by a separate mod.",
            Subsystems: ["cosmetics", "characterModel"],
            PeerMods: []),
        new("dropfilter", "loot", Info, Info,
            "Предпросмотр .filter в Balance Studio объясняет правила без изменения дропа.",
            "The Balance Studio .filter preview explains rules without changing drops.",
            "Проверка .filter не меняет фильтр и не влияет на выпадение предметов.",
            "The .filter check leaves the filter and item drops unchanged.",
            [], []),
        new(
            ModId: "smartatlas",
            Category: "other",
            ActiveSeverity: Info,
            InactiveSeverity: Info,
            ActiveRu: "Не пересекается с текущими подсистемами Balance Studio.",
            ActiveEn: "No overlap with current Balance Studio subsystems.",
            InactiveRu: "Не пересекается с текущими подсистемами Balance Studio.",
            InactiveEn: "No overlap with current Balance Studio subsystems.",
            Subsystems: [],
            PeerMods: []),
        new(
            ModId: "uniquetracker",
            Category: "other",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Личные уведомления Balance Studio приостановлены, пока загружен uniquetracker.",
            ActiveEn: "Private notifications are paused while uniquetracker is loaded.",
            InactiveRu: "Проверяет коллекцию уникальных предметов.",
            InactiveEn: "Tracks the unique item collection.",
            Subsystems: ["uniqueTracker"],
            PeerMods: []),
        new("legacydrops", "loot", Conflict, Info,
            "При загруженном legacydrops дополнительные награды боссов, Скверны и морских поставок приостановлены. Множители сундуков продолжают действовать.",
            "With legacydrops loaded, bonus boss, Blight and shipping rewards are paused. Chest multipliers remain active.",
            "Дополнительные адресные награды выключены.", "Additional targeted rewards are off.", ["legacyRewards"], []),
        new("loottools", "qol", Conflict, Info,
            "Команды перемещения Balance Studio приостановлены.", "Balance Studio ground commands are paused.",
            "Перемещает предметы на земле.", "Moves ground items.", ["groundTools"], []),
        new("currencyloot", "loot", Conflict, Info,
            "Дополнительная валюта Balance Studio приостановлена.", "Balance Studio bonus currency is paused.",
            "Добавляет валюту при убийствах.", "Adds currency on kills.", ["bonusCurrency"], []),
        new("mapdrop", "loot", Conflict, Info,
            "Дополнительные карты Balance Studio приостановлены.", "Balance Studio bonus maps are paused.",
            "Добавляет карты в кампании.", "Drops extra campaign maps.", ["campaignMaps"], []),
        new(
            ModId: "startkit-module",
            Category: "other",
            ActiveSeverity: Info,
            InactiveSeverity: Info,
            ActiveRu: "Не пересекается с текущими подсистемами Balance Studio.",
            ActiveEn: "No overlap with current Balance Studio subsystems.",
            InactiveRu: "Не пересекается с текущими подсистемами Balance Studio.",
            InactiveEn: "No overlap with current Balance Studio subsystems.",
            Subsystems: [],
            PeerMods: []),
        new(
            ModId: "pyrolyzed",
            Category: "other",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Атласные твики Pyrolyzed перетирают AtlasPassives.StatsHook поверх Balance Studio, из-за чего правки Дерева Атласа в Balance Studio не применяются. Оставьте правки Дерева Атласа включёнными только в одном моде.",
            ActiveEn: "Pyrolyzed Atlas tweaks overwrite AtlasPassives.StatsHook on top of Balance Studio, overriding Balance Studio Atlas Passive Tree edits. Keep Atlas Passive Tree tweaks enabled in only one mod.",
            InactiveRu: "Атласные твики Pyrolyzed перетирают AtlasPassives.StatsHook поверх Balance Studio. Сейчас Дерево Атласа в Balance Studio не изменено, но при его редактировании возникнет конфликт — оставляйте правки Атласа только в одном моде.",
            InactiveEn: "Pyrolyzed Atlas tweaks overwrite AtlasPassives.StatsHook on top of Balance Studio. Balance Studio Atlas Passive Tree is currently stock, but editing it will conflict — keep Atlas Passive Tree tweaks in only one mod.",
            Subsystems: ["atlasTree"],
            PeerMods: []),
        new(
            ModId: "globalchat",
            Category: "other",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Оба мода задают маршрут чата. Последний перехватывает сообщения. Отключите globalchat или ChatHub.",
            ActiveEn: "Both set the chat route. The last registration takes over. Disable globalchat or ChatHub.",
            InactiveRu: "При загрузке мод задаёт маршрут чата.",
            InactiveEn: "This mod sets the chat route when loaded.",
            Subsystems: ["chatHub"],
            PeerMods: []),
        new(
            ModId: "le-trade-plus",
            Category: "economy",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Общая таблица курсов и параметры рынка могут конфликтовать. Пока мод загружен, ручная публикация недоступна.",
            ActiveEn: "Shared rates and market settings may conflict. Manual publishing is blocked while this mod is loaded.",
            InactiveRu: "Мод может публиковать курсы. Пока он загружен, ручная публикация недоступна.",
            InactiveEn: "This mod can publish rates. Manual publishing is blocked while it is loaded.",
            Subsystems: ["currencyExchange", "lootWeights"],
            PeerMods: ["liveeconomy", "le-trade-bridge"]),
        new(
            ModId: "skip-campaign",
            Category: "campaign",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Одинаковые /skipcampaign и ключ skip-campaign:applied. Оставьте один способ пропуска.",
            ActiveEn: "Both use /skipcampaign and skip-campaign:applied. Keep one skip provider.",
            InactiveRu: "Проверьте владельца /skipcampaign перед включением пропуска.",
            InactiveEn: "Check which mod owns /skipcampaign before enabling campaign skip.",
            Subsystems: ["skipCampaign"],
            PeerMods: []),
        new(
            ModId: "difficultymodes",
            Category: "campaign",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Множители сложности и наград могут перемножаться, включая HandOverMore.",
            ActiveEn: "Difficulty and reward multipliers can stack, including HandOverMore.",
            InactiveRu: "Внешние правила сложности применяются к лиге.",
            InactiveEn: "The league uses external difficulty rules.",
            Subsystems: ["difficulty", "fastCampaign", "v14Progression"],
            PeerMods: []),
        new(
            ModId: "playerbots",
            Category: "other",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Боты создают записи в базе. Они исключены из рейтинга и списка учётных записей.",
            ActiveEn: "Bots create persistent accounts. They are excluded from the ladder and account selector.",
            InactiveRu: "При резервном копировании учитывайте записи ботов.",
            InactiveEn: "Backups may contain bot accounts.",
            Subsystems: ["ladder"],
            PeerMods: []),
        new(
            ModId: SaveStatesConfig.Donor,
            Category: "other",
            ActiveSeverity: Conflict,
            InactiveSeverity: Partial,
            ActiveRu: "Пока загружен statecontrol, операции со снимками персонажей и тайников в BS заблокированы. Проверьте доступ к /scon.",
            ActiveEn: "BS character and stash save states are blocked while statecontrol is loaded. Review access to /scon.",
            InactiveRu: "Проверьте доступ к /scon и размер резервных копий.",
            InactiveEn: "Review /scon access and backup size.",
            Subsystems: ["saveStates"],
            PeerMods: []),
        new(
            ModId: "overlay",
            Category: "other",
            ActiveSeverity: Info,
            InactiveSeverity: Info,
            ActiveRu: "Проверяйте права на /overlay и нагрузку мониторинга пакетов.",
            ActiveEn: "Review /overlay access and packet monitoring overhead.",
            InactiveRu: "Мод добавляет /overlay. Включение профилировщика в диагностике сервера добавит второй наблюдатель пакетов.",
            InactiveEn: "The mod adds /overlay. Enabling the Live Ops profiler adds a second packet observer.",
            Subsystems: [],
            PeerMods: []),
        new(
            ModId: "nessadevelopmenttabs",
            Category: "other",
            ActiveSeverity: Info,
            InactiveSeverity: Info,
            ActiveRu: "При нескольких поставщиках правил лиги срабатывает первый.",
            ActiveEn: "The first matching league rules provider takes precedence.",
            InactiveRu: "Проверяйте порядок правил лиги и доступность торговки в Ruthless.",
            InactiveEn: "Check league rule ordering and vendor availability in Ruthless.",
            Subsystems: [],
            PeerMods: []),
        new(
            ModId: "backpack",
            Category: "qol",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Рюкзак даёт 20 ячеек независимо от числа источников. Доступ сохраняется, пока активен любой источник.",
            ActiveEn: "The backpack grants 20 slots regardless of the number of sources. Access remains while any source is active.",
            InactiveRu: "Мод открывает дополнительный рюкзак.",
            InactiveEn: "This mod unlocks the extra backpack.",
            Subsystems: ["backpack"],
            PeerMods: []),
        new(
            ModId: "mercenaries326",
            Category: "leagues", ActiveSeverity: Conflict, InactiveSeverity: Info,
            ActiveRu: "Дуэли и отсчёт изгнаний BS приостановлены, пока загружен mercenaries326.",
            ActiveEn: "BS exile duels and countdowns are paused while mercenaries326 is loaded.",
            InactiveRu: "Мод управляет изгнаниями наёмников.", InactiveEn: "This mod manages mercenary exiles.",
            Subsystems: ["mercenaryExile"], PeerMods: []),
        new(
            ModId: "sentinel",
            Category: "leagues", ActiveSeverity: Conflict, InactiveSeverity: Info,
            ActiveRu: "Усиление BS приостановлено, пока загружен sentinel.",
            ActiveEn: "BS empowerment is paused while sentinel is loaded.",
            InactiveRu: "Мод усиливает монстров.", InactiveEn: "This mod empowers monsters.",
            Subsystems: ["sentinel"], PeerMods: []),
        new(
            ModId: "stashaffinities",
            Category: "qol", ActiveSeverity: Conflict, InactiveSeverity: Info,
            ActiveRu: "Правила и приоритеты BS приостановлены, пока загружен stashaffinities.",
            ActiveEn: "BS rules and tab priorities are paused while stashaffinities is loaded.",
            InactiveRu: "Оставьте один обработчик распределения предметов по вкладкам.",
            InactiveEn: "Use one handler for stash tab routing.",
            Subsystems: ["stashAffinities", "stashDeposit"], PeerMods: []),
        new(
            ModId: "stashqol",
            Category: "qol", ActiveSeverity: Conflict, InactiveSeverity: Info,
            ActiveRu: "stashqol приостанавливает перенос, сортировку и обмен карт в BS.",
            ActiveEn: "stashqol pauses BS deposits, sorting and map upgrades.",
            InactiveRu: "Добавляет команды тайника, сортировки и обмена карт.",
            InactiveEn: "Adds stash, sorting and map upgrade commands.",
            Subsystems: ["stashDeposit", "stashSort", "stashMaps"], PeerMods: []),
        new(
            ModId: "deposit",
            Category: "qol", ActiveSeverity: Conflict, InactiveSeverity: Info,
            ActiveRu: "Пока загружен deposit, команда /bs_deposit приостановлена.",
            ActiveEn: "The deposit mod pauses /bs_deposit.",
            InactiveRu: "Добавляет перенос предметов в тайник.",
            InactiveEn: "Adds inventory deposits to the stash.",
            Subsystems: ["stashDeposit"], PeerMods: []),
        new(
            ModId: "namesmith",
            Category: "qol", ActiveSeverity: Conflict, InactiveSeverity: Info,
            ActiveRu: "Переименование и генераторы BS приостановлены, пока загружен namesmith.",
            ActiveEn: "BS renaming and name generation are paused while namesmith is loaded.",
            InactiveRu: "Мод задаёт имена предметам и монстрам.", InactiveEn: "This mod names items and monsters.",
            Subsystems: ["namesmith"], PeerMods: []),
        new(
            ModId: "merc-no-penalty",
            Category: "leagues",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Оба обработчика корректируют Noble Blood. Оставьте один источник коррекции.",
            ActiveEn: "Both handlers adjust Noble Blood. Keep a single adjustment enabled.",
            InactiveRu: "Мод может менять штраф урона наёмника.",
            InactiveEn: "The mod can change the mercenary damage penalty.",
            Subsystems: ["nobleBlood"],
            PeerMods: []),
        new(
            ModId: "thirdringslot",
            Category: "items",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Оба включают третий слот кольца. Снимите кольцо перед отключением внешнего мода.",
            ActiveEn: "Both enable the third ring slot. Unequip the ring before disabling the external mod.",
            InactiveRu: "Занятый третий слот может стать скрытым при отключении мода.",
            InactiveEn: "An occupied third slot can become hidden when the mod is disabled.",
            Subsystems: ["ring3"],
            PeerMods: []),
        new(
            ModId: "passivemultiplier",
            Category: "campaign",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Проверьте лимиты и выдачу очков. Уменьшение доступных очков может заблокировать вход персонажа.",
            ActiveEn: "Review point limits and grants. Reducing available points may prevent character login.",
            InactiveRu: "Мод изменяет начисление очков пассивных умений и восхождения.",
            InactiveEn: "The mod changes passive and Ascendancy point grants.",
            Subsystems: ["difficulty", "passiveTrees", "breachTree", "v14Progression"],
            PeerMods: []),
        new(
            ModId: "spectremanager",
            Category: "other",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Проверьте лимиты призыва, уровни камней и доступность трупов спектров.",
            ActiveEn: "Check summon caps, gem levels and spectre corpse availability.",
            InactiveRu: "Мод управляет спектрами и их трупами.",
            InactiveEn: "The mod manages spectres and their corpses.",
            Subsystems: ["gemBalance", "v14Skills"],
            PeerMods: ["minionsrebuffed"]),
        new(
            ModId: "passiveloadouts",
            Category: "campaign",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Сверьте экипировку и лимиты очков перед сменой набора пассивных умений.",
            ActiveEn: "Check equipment and point limits before swapping passive loadouts.",
            InactiveRu: "Внешний мод хранит наборы пассивных умений персонажа.",
            InactiveEn: "An external mod stores passive loadouts.",
            Subsystems: ["passiveTrees", "ring3", "v14Progression"],
            PeerMods: []),
        new(
            ModId: "sockets",
            Category: "crafting",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Два обработчика меняют гнёзда и связи. Выберите один источник правил для дропа.",
            ActiveEn: "Two handlers modify sockets and links. Choose one source of drop rules.",
            InactiveRu: "Внешний мод меняет гнёзда выпадающих предметов.",
            InactiveEn: "An external mod changes sockets on drops.",
            Subsystems: ["v14Sockets", "dropSockets"],
            PeerMods: []),
        new(
            ModId: "qolcheats",
            Category: "qol",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Проверьте дубли автоматизации, разблокировку рецептов и права команд.",
            ActiveEn: "Check duplicate automation, recipe unlocks and command permissions.",
            InactiveRu: "Проверьте доступ к командам стороннего мода удобств.",
            InactiveEn: "Review access to third-party convenience commands.",
            Subsystems: ["smartIdentify", "craftingBenchUnlock", "autoLevelGems", "autoOpenCampaignDoors", "backpack", "skillCoinReroll"],
            PeerMods: []),
        new(
            ModId: "deathrecap",
            Category: "other",
            ActiveSeverity: Partial,
            InactiveSeverity: Info,
            ActiveRu: "Death Recap Pro использует /recap. Выберите один мод для отчётов о смерти и этой команды.",
            ActiveEn: "Death Recap Pro uses /recap. Choose one mod to handle death reports and this command.",
            InactiveRu: "Отчёты о смерти ведёт внешний мод.",
            InactiveEn: "Death reports are handled by an external mod.",
            Subsystems: ["deathRecap"],
            PeerMods: []),
        new(
            ModId: "charactermodelswitcher",
            Category: "cosmetics",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Два обработчика меняют визуальный класс. Оставьте один обработчик /model.",
            ActiveEn: "Both change the visual class. Keep one /model handler.",
            InactiveRu: "Внешний мод меняет модель персонажа.",
            InactiveEn: "An external mod changes the character model.",
            Subsystems: ["characterModel"],
            PeerMods: []),
        new(
            ModId: "killcounter",
            Category: "qol",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Два мода задают MapDeviceType и команду /killcounter. Оставьте один счётчик.",
            ActiveEn: "Both set MapDeviceType and register /killcounter. Use one counter.",
            InactiveRu: "Мод добавляет счётчик убийств на картах.",
            InactiveEn: "This mod adds a kill counter to maps.",
            Subsystems: ["killCounter"],
            PeerMods: []),
        new(
            ModId: "quest-gems-all-classes",
            Category: "campaign",
            ActiveSeverity: Conflict,
            InactiveSeverity: Info,
            ActiveRu: "Оба мода заменяют QuestRewards. Выключите один перед сменой наград.",
            ActiveEn: "Both replace QuestRewards. Disable one before changing rewards.",
            InactiveRu: "Внешний мод снимает классовые ограничения наград.",
            InactiveEn: "An external mod removes class restrictions from quest rewards.",
            Subsystems: ["questGems"],
            PeerMods: []),
    ];

    static readonly object LoadedModsGate = new();
    internal sealed record LoadedRead(string[] Ids, DateTime? SuccessUtc, bool Failed);
    static LoadedRead _cached = new([], null, false);
    static long _readAtMs;
    const long LoadedModsCacheTtlMs = 3_000;

    internal static void InvalidateLoadedModsCache() => Volatile.Write(ref _readAtMs, 0);

    public static string[] GetLoadedModIds(Func<bool>? isStopping = null) => ReadLoaded(isStopping).Ids;

    internal static LoadedRead ReadLoaded(Func<bool>? isStopping = null)
    {
        bool Fresh()
        {
            long at = Volatile.Read(ref _readAtMs);
            return at > 0 && Environment.TickCount64 - at < LoadedModsCacheTtlMs;
        }

        if (isStopping?.Invoke() == true) return Volatile.Read(ref _cached) with { Failed = true };
        if (Fresh()) return Volatile.Read(ref _cached);
        lock (LoadedModsGate)
        {
            if (isStopping?.Invoke() == true) return _cached with { Failed = true };
            if (Fresh()) return _cached;
            var read = Capture(_cached, static () => Program.ServerMods.Mods()
                .Where(m => m.Error is null).Select(m => m.Id));
            Volatile.Write(ref _cached, read);
            Volatile.Write(ref _readAtMs, Math.Max(1L, Environment.TickCount64));
            return read;
        }
    }

    internal static LoadedRead Capture(LoadedRead previous, Func<IEnumerable<string>> provider)
    {
        try
        {
            var ids = provider().Where(id => !string.IsNullOrWhiteSpace(id) &&
                !string.Equals(id, SelfModId, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray();
            return new(ids, DateTime.UtcNow, false);
        }
        catch
        {
            return previous with { Failed = true };
        }
    }

    static int SeverityRank(string severity) => severity switch
    {
        Conflict => 0,
        Partial => 1,
        _ => 2,
    };

    internal static bool AdminOnly(string id) => id.ToLowerInvariant() is "mercenaries326" or "sentinel" or "namesmith" or "dropfilter"
        or "stashaffinities" or "stashqol" or "deposit" or SaveStatesConfig.Donor
        or "zenexile" or "zenmap" or "pyrostweaks" or "pyrostweaks-core-patch";

    public static ModCompatibilityReport Evaluate(IEnumerable<string> loadedModIds, StudioSubsystemState subsystems, bool publicOnly = false)
    {
        if (publicOnly) subsystems = subsystems with { SaveStates = false, SandboxWithdraw = false, SandboxTools = false };
        var loadedArray = loadedModIds
            .Where(id => !string.IsNullOrWhiteSpace(id) && !string.Equals(id.Trim(), SelfModId, StringComparison.OrdinalIgnoreCase))
            .Select(id => id.Trim())
            .Where(id => !publicOnly || !AdminOnly(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var loadedSet = loadedArray.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var all = new List<ModCompatibilityFinding>(Entries.Count);
        foreach (var entry in Entries)
        {
            if (publicOnly && AdminOnly(entry.ModId)) continue;
            bool loaded = loadedSet.Contains(entry.ModId);
            bool wardrobe = !publicOnly && entry.ModId == "transmog-outfits" && subsystems.Outfits;
            bool stash = !publicOnly && entry.ModId == "qol" && subsystems.Commands != StashAction.None;
            bool spectres = !publicOnly && entry.ModId == "spectremanager" && subsystems.Spectres;
            bool treePoints = !publicOnly && entry.ModId == "passivemultiplier" && subsystems.TreeMultipliers;
            bool withdraw = !publicOnly && entry.ModId == "qolcheats" && subsystems.SandboxWithdraw;
            bool tools = !publicOnly && entry.ModId is "statecontrol" or "overlay" && subsystems.SandboxTools;
            bool subsystemActive = tools || withdraw || treePoints || spectres || stash || wardrobe || entry.Subsystems.Any(subsystems.IsActive);
            bool peerConflict = loaded && entry.PeerMods.Any(loadedSet.Contains);
            bool active = subsystemActive || peerConflict;
            bool coins = entry.ModId == "qolcheats" && subsystems.SkillCoinReroll;
            bool extras = entry.ModId == "excitingitems" && subsystems.ExcitingExtras;
            string severity = tools || withdraw || coins || extras || wardrobe || stash || spectres ? Conflict : active ? entry.ActiveSeverity : entry.InactiveSeverity;
            string[] activeSubs = entry.Subsystems.Where(subsystems.IsActive).ToArray();
            if (tools) activeSubs = [.. activeSubs, "sandboxTools"];
            if (withdraw) activeSubs = [.. activeSubs, "sandboxWithdraw"];
            if (wardrobe) activeSubs = [.. activeSubs, "outfits"];
            if (treePoints) activeSubs = [.. activeSubs, "treeMultipliers"];
            if (spectres) activeSubs = [.. activeSubs, "spectres"];
            if (stash) activeSubs = [.. activeSubs, "stashCommands"];
            string[] activePeers = loaded ? entry.PeerMods.Where(loadedSet.Contains).ToArray() : [];

            all.Add(new ModCompatibilityFinding(
                ModId: entry.ModId,
                Category: entry.Category,
                Severity: severity,
                Loaded: loaded,
                SubsystemActive: subsystemActive,
                PeerConflict: peerConflict,
                MessageRu: tools ? $"Пока загружен {entry.ModId}, тестовый ростер и инструменты персонажа BS заблокированы."
                    : withdraw ? "Пока загружен qolcheats, копирование из тайника BS приостановлено."
                    : treePoints ? "Пока загружен passivemultiplier, множители очков BS приостановлены."
                    : spectres ? "Пока загружен spectremanager, библиотека спектров BS приостановлена."
                    : stash ? "qol приостанавливает команды инвентаря и Shift в BS. " + entry.ActiveRu
                    : wardrobe ? "Образы BS приостановлены, пока загружен transmog-outfits."
                    : extras ? "Пока загружен excitingitems, Balance Studio приостанавливает самоцветы Восхождения, усиленные камни, джекпот и парные предметы."
                    : coins ? "При загруженном qolcheats встроенный повторный ролл Skill Coins приостановлен. Выберите один обработчик монет." : active ? entry.ActiveRu : entry.InactiveRu,
                MessageEn: tools ? $"The BS test roster and character tools are blocked while {entry.ModId} is loaded."
                    : withdraw ? "BS suspends stash copying while qolcheats is loaded."
                    : treePoints ? "BS point multipliers are paused while passivemultiplier is loaded."
                    : spectres ? "BS spectre management is paused while spectremanager is loaded."
                    : stash ? "qol pauses BS inventory commands and the Shift shortcut. " + entry.ActiveEn
                    : wardrobe ? "BS outfits are paused while transmog-outfits is loaded."
                    : extras ? "While excitingitems is loaded, Balance Studio suspends Ascendant Jewels, Empowered Gems, Jackpot and Symbiotic Pairs."
                    : coins ? "While qolcheats is loaded, Balance Studio suspends Skill Coin rerolls. Choose one coin handler." : active ? entry.ActiveEn : entry.InactiveEn,
                Subsystems: activeSubs.Length > 0 ? activeSubs : entry.Subsystems,
                PeerMods: activePeers.Length > 0 ? activePeers : entry.PeerMods));
        }

        var detected = all
            .Where(f => f.Loaded)
            .OrderBy(f => SeverityRank(f.Severity))
            .ThenBy(f => f.ModId, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var registry = all
            .OrderBy(f => SeverityRank(f.Severity))
            .ThenByDescending(f => f.Loaded)
            .ThenBy(f => f.ModId, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new ModCompatibilityReport(
            EvaluatedUtc: DateTime.UtcNow,
            Subsystems: subsystems,
            LoadedMods: loadedArray,
            Detected: detected,
            Registry: registry,
            ConflictCount: detected.Count(f => f.Severity == Conflict),
            PartialCount: detected.Count(f => f.Severity == Partial),
            InfoCount: detected.Count(f => f.Severity == Info))
        {
            UnknownModIds = loadedArray.Except(detected.Select(f => f.ModId), StringComparer.OrdinalIgnoreCase).ToArray(),
        };
    }
}
