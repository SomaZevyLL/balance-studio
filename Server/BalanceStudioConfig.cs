using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record ModChoices(bool WebEditorEnabled, int Port);

public sealed record GemOverride
{
    public double DamagePct { get; init; }
    public double DamagePerLevelPct { get; init; }
    public double SpeedPct { get; init; }
    public int FlatRadius { get; init; }
    public double AoePct { get; init; }
    public double EffectStrengthPct { get; init; }
    public int BonusLevel { get; init; }
    public int BonusQuality { get; init; }
    public double QualityEffectPct { get; init; }
    public int? CostMultiplierPct { get; init; }
    public double ManaCostPct { get; init; }
    public int? CooldownMs { get; init; }
    public double CooldownSpeedPct { get; init; }
    public int? CastTimeMs { get; init; }
    public double BaseCritBonusPct { get; init; }
    public Dictionary<string, int> StatOverrides { get; init; } = new(StringComparer.Ordinal);
    public List<string> RemovedStats { get; init; } = [];
    public Dictionary<string, int> QualityOverrides { get; init; } = new(StringComparer.Ordinal);
    public List<string> RemovedQualityStats { get; init; } = [];

    [JsonIgnore]
    public bool IsEmpty =>
        Math.Abs(DamagePct) < 1e-6
        && Math.Abs(DamagePerLevelPct) < 1e-6
        && Math.Abs(SpeedPct) < 1e-6
        && FlatRadius == 0
        && Math.Abs(AoePct) < 1e-6
        && Math.Abs(EffectStrengthPct) < 1e-6
        && BonusLevel == 0
        && BonusQuality == 0
        && Math.Abs(QualityEffectPct) < 1e-6
        && CostMultiplierPct is null
        && Math.Abs(ManaCostPct) < 1e-6
        && CooldownMs is null
        && Math.Abs(CooldownSpeedPct) < 1e-6
        && CastTimeMs is null
        && Math.Abs(BaseCritBonusPct) < 1e-6
        && (StatOverrides is null || StatOverrides.Count == 0)
        && (RemovedStats is null || RemovedStats.Count == 0)
        && (QualityOverrides is null || QualityOverrides.Count == 0)
        && (RemovedQualityStats is null || RemovedQualityStats.Count == 0);
}

public sealed record AwakenedGemEntry(bool Enabled = true, double Weight = 1.0);

public sealed record AwakenedDropConfig
{
    public bool DropsEnabled { get; init; } = false;
    public double Atlas10BossChancePct { get; init; } = 12.0;
    public double EndgameInvitationChancePct { get; init; } = 25.0;
    public double NormalMavenChancePct { get; init; } = 50.0;
    public double UberMavenChancePct { get; init; } = 75.0;
    public double ExceptionalUberMavenChancePct { get; init; } = 8.0;
    public bool ExceptionalAllowNormalMaven { get; init; } = false;
    public double ExceptionalNormalMavenChancePct { get; init; } = 2.0;
    public bool RegularAtlasBossesEnabled { get; init; } = false;
    public double RegularAtlasBossChancePct { get; init; } = 1.5;
    public Dictionary<string, AwakenedGemEntry> Gems { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public AwakenedGemEntry ForGem(string name) =>
        Gems.TryGetValue(name, out var e) ? e : new AwakenedGemEntry(true, 1.0);
}

public sealed record UniqueStatRange(int Stat, int Min, int Max);

public sealed record UniqueModRangeOverride(int ModIndex, int Stat, int Min, int Max);

public sealed record UniqueAddedMod(string ModId, List<UniqueStatRange> Ranges);

public sealed record UniqueOverride
{
    public int? RequiredLevel { get; init; }
    public List<int> DisabledImplicits { get; init; } = [];
    public List<int> DisabledExplicits { get; init; } = [];
    public List<UniqueModRangeOverride> ImplicitRanges { get; init; } = [];
    public List<UniqueModRangeOverride> ExplicitRanges { get; init; } = [];
    public List<UniqueAddedMod> AddedImplicits { get; init; } = [];
    public List<UniqueAddedMod> AddedExplicits { get; init; } = [];

    [JsonIgnore]
    public bool IsEmpty =>
        RequiredLevel is null
        && (DisabledImplicits is null || DisabledImplicits.Count == 0)
        && (DisabledExplicits is null || DisabledExplicits.Count == 0)
        && (ImplicitRanges is null || ImplicitRanges.Count == 0)
        && (ExplicitRanges is null || ExplicitRanges.Count == 0)
        && (AddedImplicits is null || AddedImplicits.Count == 0)
        && (AddedExplicits is null || AddedExplicits.Count == 0);
}

public sealed record IdolMapScalingConfig
{
    public bool Enabled { get; init; } = false;
    public string Mode { get; init; } = "mods"; // "mods" | "size" | "cells" | "count"
    public double FreeThreshold { get; init; } = 0.0;
    public double Exponent { get; init; } = 0.7;

    // Entry-ticket base penalty (applied once effectiveUnits > 0)
    public double BaseLifePct { get; init; } = 0.0;
    public double BaseDamagePct { get; init; } = 0.0;
    public double BaseSpeedPct { get; init; } = 0.0;
    public double BaseExtraValue { get; init; } = 0.0;

    // Per-unit penalty * Pow(effectiveUnits, Exponent)
    public double PerUnitLifePct { get; init; } = 0.0;
    public double PerUnitDamagePct { get; init; } = 0.0;
    public double PerUnitSpeedPct { get; init; } = 0.0;
    public double PerUnitExtraValue { get; init; } = 0.0;

    // Optional extra stat: "none" | "phys_dr" | "ele_res" | "crit" | "life_as_es"
    public string ExtraStat { get; init; } = "none";

    // Mode weights
    public double UniqueModWeight { get; init; } = 4.0;
    public double Weight1x1 { get; init; } = 1.0;
    public double Weight2Cell { get; init; } = 1.6;
    public double Weight3Cell { get; init; } = 2.1;
    public double Weight2x2 { get; init; } = 2.5;
    public double UniqueSizeBonus { get; init; } = 1.5;

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && string.Equals(Mode, "mods", StringComparison.OrdinalIgnoreCase)
        && Math.Abs(FreeThreshold) < 1e-6
        && Math.Abs(Exponent - 0.7) < 1e-6
        && Math.Abs(BaseLifePct) < 1e-6
        && Math.Abs(BaseDamagePct) < 1e-6
        && Math.Abs(BaseSpeedPct) < 1e-6
        && Math.Abs(BaseExtraValue) < 1e-6
        && Math.Abs(PerUnitLifePct) < 1e-6
        && Math.Abs(PerUnitDamagePct) < 1e-6
        && Math.Abs(PerUnitSpeedPct) < 1e-6
        && Math.Abs(PerUnitExtraValue) < 1e-6
        && string.Equals(ExtraStat, "none", StringComparison.OrdinalIgnoreCase)
        && Math.Abs(UniqueModWeight - 4.0) < 1e-6
        && Math.Abs(Weight1x1 - 1.0) < 1e-6
        && Math.Abs(Weight2Cell - 1.6) < 1e-6
        && Math.Abs(Weight3Cell - 2.1) < 1e-6
        && Math.Abs(Weight2x2 - 2.5) < 1e-6
        && Math.Abs(UniqueSizeBonus - 1.5) < 1e-6;
}

public sealed record IdolModOverride
{
    public bool Disabled { get; init; }
    public List<UniqueStatRange> Ranges { get; init; } = [];

    [JsonIgnore]
    public bool IsEmpty => !Disabled && (Ranges is null || Ranges.Count == 0);
}

public sealed record IdolBalanceConfig
{
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool Enabled { get; init; } = false;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool EnableAtlasTree { get; init; } = true;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double DropRate { get; init; } = 0.2;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double UniqueDropChance { get; init; } = 0.005;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool FaustusGambleEnabled { get; init; } = true;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int MinDropAreaLevel { get; init; } = 68;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool DropOnlyInNightmareMaps { get; init; } = false;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool EnableUniqueIdols { get; init; } = true;

    public double GlobalRollScalePct { get; init; } = 100.0;
    public IdolMapScalingConfig MapScaling { get; init; } = new();
    public Dictionary<string, IdolModOverride> ModsById { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonIgnore]
    public bool IsEmpty =>
        !Enabled
        && EnableAtlasTree
        && Math.Abs(DropRate - 0.2) < 1e-6
        && Math.Abs(UniqueDropChance - 0.005) < 1e-6
        && FaustusGambleEnabled
        && MinDropAreaLevel == 68
        && !DropOnlyInNightmareMaps
        && EnableUniqueIdols
        && Math.Abs(GlobalRollScalePct - 100.0) < 1e-6
        && (MapScaling is null || MapScaling.IsDefault)
        && (ModsById is null || ModsById.Count == 0);
}

public sealed record BalanceSnapshot(
    IReadOnlyDictionary<string, GemOverride> GemsByEffectId,
    AwakenedDropConfig Awakened,
    IReadOnlyDictionary<string, UniqueOverride> UniquesByKey,
    IdolBalanceConfig Idols,
    LootBalanceConfig Loot,
    ExcitingBalanceConfig Exciting,
    GambaBalanceConfig Gamba,
    CosmeticsPetsConfig Cosmetics,
    CraftingPoolsConfig Crafting,
    LeagueMechanicsConfig Leagues,
    DifficultyCampaignConfig Difficulty,
    ChallengesConfig Challenges,
    LadderConfig Ladder,
    SkipCampaignConfig SkipCampaign,
    FastCampaignConfig FastCampaign, AfflictionConfig Affliction,
    ConvenienceConfig? Convenience = null,
    PassiveTreesConfig? Trees = null,
    ChatHubConfig? ChatHub = null,
    DropFeedConfig? DropFeed = null,
    DeathRecapConfig? DeathRecap = null,
    CurrencyExchangeConfig? CurrencyExchange = null,
    LabEnchantOrbConfig? LabEnchantOrb = null,
    CadiroFatedConfig? CadiroFated = null,
    V14Config? V14 = null,
    MirageRestoredConfig? MirageRestored = null,
    [property: JsonIgnore] AutomationConfig? Automation = null,
    [property: JsonIgnore] ItemRulesConfig? ItemRules = null,
    [property: JsonIgnore] TargetedDropsConfig? Targeted = null,
    [property: JsonIgnore] SentinelConfig? Sentinel = null,
    [property: JsonIgnore] CosmeticOutfitsConfig? Outfits = null,
    [property: JsonIgnore] NamesmithConfig? Namesmith = null,
    [property: JsonIgnore] StashCommandsConfig? StashCommands = null,
    [property: JsonIgnore] SpectreLibraryConfig? Spectres = null,
    [property: JsonIgnore] TreeMultipliersConfig? TreeMultipliers = null,
    [property: JsonIgnore] SaveStatesConfig? SaveStates = null,
    [property: JsonIgnore] SandboxConfig? Sandbox = null,
    [property: JsonIgnore] PolishConfig? Polish = null)
{
    [JsonIgnore] internal bool StashAffinitiesActive { get; init; }
    [JsonIgnore] internal long StashCommandsVersion { get; init; } = 1;
    [JsonIgnore] public SentinelConfig EffectiveSentinel => Sentinel ?? SentinelConfig.Default;
    [JsonIgnore] public CosmeticOutfitsConfig EffectiveOutfits => Outfits ?? CosmeticOutfitsConfig.Default;
    [JsonIgnore] public TreeMultipliersConfig EffectiveTreeMultipliers => TreeMultipliers ?? TreeMultipliersConfig.Default;
    [JsonIgnore] public SandboxConfig EffectiveSandbox => Sandbox ?? SandboxConfig.Default;
    [JsonIgnore] public PolishConfig EffectivePolish => Polish ?? PolishConfig.Default;
    [JsonIgnore] public SaveStatesConfig EffectiveSaveStates => SaveStates ?? SaveStatesConfig.Default;
    [JsonIgnore] public SpectreLibraryConfig EffectiveSpectres => Spectres ?? SpectreLibraryConfig.Default;
    [JsonIgnore] public StashCommandsConfig EffectiveStashCommands => StashCommands ?? StashCommandsConfig.Default;
    [JsonIgnore] public NamesmithConfig EffectiveNamesmith => Namesmith ?? NamesmithConfig.Default;
    [JsonIgnore] public TargetedDropsConfig EffectiveTargeted => Targeted ?? TargetedDropsConfig.Default;
    [JsonIgnore] public ItemRulesConfig EffectiveItemRules => ItemRules ?? ItemRulesConfig.Default;
    [JsonIgnore] public AutomationConfig EffectiveAutomation => Automation ?? AutomationConfig.Default;
    [JsonIgnore] public BreachTreeConfig EffectiveBreachTree => Trees?.Breach ?? new();
    [JsonIgnore] public PassiveTreesConfig EffectiveTrees => Trees ?? new();
    public ConvenienceConfig EffectiveConvenience => Convenience ?? new ConvenienceConfig();
    [JsonIgnore] public ChatHubConfig EffectiveChatHub => ChatHub ?? new ChatHubConfig();
    [JsonIgnore] public DropFeedConfig EffectiveDropFeed => DropFeed ?? new DropFeedConfig();
    [JsonIgnore] public DeathRecapConfig EffectiveDeathRecap => DeathRecap ?? new DeathRecapConfig();
    [JsonIgnore] public CurrencyExchangeConfig EffectiveCurrencyExchange => CurrencyExchange ?? new CurrencyExchangeConfig();
    [JsonIgnore] public LabEnchantOrbConfig EffectiveLabEnchantOrb => LabEnchantOrb ?? new LabEnchantOrbConfig();
    [JsonIgnore] public CadiroFatedConfig EffectiveCadiroFated => CadiroFated ?? CadiroFatedConfig.Default;
    [JsonIgnore] public MirageRestoredConfig EffectiveMirageRestored => MirageRestored ?? MirageRestoredConfig.Default;
    [JsonIgnore] public V14Config EffectiveV14 => V14 ?? V14Config.Empty;
    public bool AwakenedDropsEnabled => Awakened.DropsEnabled;
    public bool HasAnyGemOverrides => GemsByEffectId.Count > 0;
    public bool HasAnyUniqueOverrides => UniquesByKey.Count > 0;
    public bool HasAnyIdolOverrides => !Idols.IsEmpty;
    public bool HasAnyLootOverrides => !Loot.IsEmpty;
    public bool HasAnyExcitingOverrides => Exciting.AnyActive;
    public bool HasAnyGambaOverrides => Gamba.AnyActive;
    public bool HasAnyCosmeticsOverrides => Cosmetics.AnyActive;
    public bool HasAnyCraftingOverrides => Crafting.AnyActive;
    public bool HasAnyLeaguesOverrides => Leagues.AnyActive;
    public bool HasAnyDifficultyOverrides => Difficulty.AnyActive;
    public bool HasAnyChallengesOverrides => Challenges.AnyActive;
    public bool HasAnyLadderOverrides => !Ladder.IsDefault;
    public bool HasAnySkipCampaignOverrides => !SkipCampaign.IsDefault;
    public bool HasAnyConvenienceOverrides => EffectiveConvenience.AnyActive;
    public bool HasAnyChatHubOverrides => EffectiveChatHub.AnyActive;
    public bool HasAnyDropFeedOverrides => EffectiveDropFeed.AnyActive;
    public bool HasAnyDeathRecapOverrides => EffectiveDeathRecap.AnyActive;
    public bool HasAnyCurrencyExchangeOverrides => EffectiveCurrencyExchange.AnyActive;
    public bool HasAnyLabEnchantOrbOverrides => EffectiveLabEnchantOrb.AnyActive;
    public bool HasAnyCadiroFatedOverrides => EffectiveCadiroFated.HasGameplayEffect;
    public bool HasAnyMirageRestoredOverrides => EffectiveMirageRestored.HasGameplayEffect;
    public bool HasAnyV14Overrides => V14Registry.Shared.CountActiveSections(EffectiveV14) > 0;
}

public sealed partial class BalanceStudioState
{
    internal readonly record struct DryRunRow(DateTime Utc, string Base, int Level, int Strictness,
        bool Weights, string Action, string Rule, string Reason);
    readonly Queue<DryRunRow> _dryRun = new();
    internal void RecordFilter(DryRunRow row)
    {
        lock (_dryRun)
        {
            if (_dryRun.Count >= 64) _dryRun.Dequeue();
            _dryRun.Enqueue(row);
        }
    }

    internal DryRunRow[] FilterJournal()
    {
        lock (_dryRun) return _dryRun.ToArray();
    }

    internal ItemDropPipeline DropPipeline { get; } = new();

    public static readonly string GemsFilePath = Path.Combine("data", "mods", "balance-studio-gems.json");
    public static readonly string AwakenedFilePath = Path.Combine("data", "mods", "balance-studio-awakened.json");
    public static readonly string UniquesFilePath = Path.Combine("data", "mods", "balance-studio-uniques.json");
    public static readonly string LegacyUniquePresetFilePath = Path.Combine("data", "mods", "balance-studio-unique-preset.json");
    public static readonly string IdolsFilePath = Path.Combine("data", "mods", "balance-studio-idols.json");
    public static readonly string LootFilePath = Path.Combine("data", "mods", "balance-studio-loot.json");
    public static readonly string ExcitingFilePath = Path.Combine("data", "mods", "balance-studio-exciting.json");
    public static readonly string GambaFilePath = Path.Combine("data", "mods", "balance-studio-gamba.json");
    public static readonly string CosmeticsFilePath = Path.Combine("data", "mods", "balance-studio-cosmetics.json");
    public static readonly string CraftingFilePath = Path.Combine("data", "mods", "balance-studio-crafting.json");
    public static readonly string LeaguesFilePath = Path.Combine("data", "mods", "balance-studio-leagues.json");
    public static readonly string DifficultyFilePath = Path.Combine("data", "mods", "balance-studio-difficulty.json");
    public static readonly string ChallengesFilePath = Path.Combine("data", "mods", "balance-studio-challenges.json");
    public static readonly string LadderFilePath = Path.Combine("data", "mods", "balance-studio-ladder.json");
    public static readonly string AfflictionFilePath = Path.Combine("data", "mods", "balance-studio-affliction.json");
    public static readonly string FastCampaignFilePath = Path.Combine("data", "mods", "balance-studio-fastcampaign.json");
    public static readonly string SkipCampaignFilePath = Path.Combine("data", "mods", "balance-studio-skipcampaign.json");
    public static readonly string TreesFilePath = Path.Combine("data", "mods", "balance-studio-trees.json");
    public static readonly string ConvenienceFilePath = Path.Combine("data", "mods", "balance-studio-qol.json");
    public static readonly string ChatHubFilePath = Path.Combine("data", "mods", "balance-studio-chat.json");
    public static readonly string DropFeedConfigFilePath = Path.Combine("data", "mods", "balance-studio-drop-feed-config.json");
    public static readonly string DeathRecapConfigFilePath = Path.Combine("data", "mods", "balance-studio-death-recap-config.json");
    public static readonly string CurrencyExchangeFilePath = Path.Combine("data", "mods", "balance-studio-faustus.json");
    public static readonly string LabEnchantOrbFilePath = Path.Combine("data", "mods", "balance-studio-lab-enchant-orb.json");
    public static readonly string CadiroFatedFilePath = Path.Combine("data", "mods", "balance-studio-cadiro-fated.json");
    public static readonly string MirageRestoredFilePath = Path.Combine("data", "mods", "balance-studio-mirage.json");
    public static readonly string V14FilePath = Path.Combine("data", "mods", "balance-studio-v14.json");

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        // Explicit false and zero must survive a reload even when a record initializer is true or non-zero.
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    readonly object _saveLock = new();
    readonly Action<string> _log;
    BalanceSnapshot _snapshot;
    long _version = 1;

    public StoredPreset? WeakUniquesPreset { get; }

    public BalanceStudioState(Action<string> log, StoredPreset? uniquePreset = null)
    {
        _log = log;
        RevisionHistoryService.Recover(log);
        WeakUniquesPreset = uniquePreset?.Data.Uniques is { Count: > 0 } ? uniquePreset : null;
        var gems = LoadGems();
        var awakened = LoadAwakened();
        var uniques = LoadUniques();
        MigrateLegacyUniquePreset(uniques);
        var idols = LoadIdols();
        var loot = LoadLoot();
        var exciting = LoadExciting();
        var gamba = LoadGamba();
        var cosmetics = LoadCosmetics();
        var crafting = LoadCrafting();
        var leagues = LoadLeagues();
        var difficulty = LoadDifficulty();
        var challenges = LoadChallenges();
        var ladder = LoadLadder();
        var skipCampaign = LoadSkipCampaign();
        _snapshot = new BalanceSnapshot(gems, awakened, uniques, idols, loot, exciting, gamba, cosmetics, crafting, leagues, difficulty, challenges, ladder, skipCampaign, LoadFastCampaign(), LoadAffliction(), LoadConvenience(), LoadTrees(), LoadChatHub(), LoadDropFeed(), LoadDeathRecap(), LoadCurrencyExchange(), LoadLabEnchantOrb(), LoadCadiroFated(), SnapshotV14(LoadV14()), LoadMirageRestored(), LoadAutomation(), LoadItemRules(), LoadTargeted(), LoadSentinel(), LoadOutfits(), LoadNamesmith(), LoadStashCommands(), LoadSpectres(), LoadTreeMultipliers(), LoadSaveStates(), LoadSandbox(), LoadPolish());
    }

    public BalanceSnapshot Current => Volatile.Read(ref _snapshot);
    public long Version => Volatile.Read(ref _version);

    internal (BalanceSnapshot Snapshot, long Version) ReadVersioned()
    {
        lock (_saveLock) return (_snapshot, _version);
    }

    internal event Action? GemsChanged;
    internal event Action? TreesChanged;
    internal event Action? ChatHubChanged;
    internal event Action? DropFeedChanged;
    internal event Action? DeathRecapChanged;
    internal event Action? CurrencyExchangeChanged;
    internal event Action? ConvenienceChanged;
    internal event Action? ExcitingChanged;
    internal event Action? CosmeticsChanged;
    internal event Action? LootChanged;
    internal event Action? GambaChanged;
    internal event Action? LeaguesChanged;
    internal event Action? UniquesChanged;
    internal event Action? IdolsChanged;
    internal event Action? CraftingChanged;
    internal event Action? DifficultyChanged;
    internal event Action? FastCampaignChanged;
    internal event Action? LadderChanged;
    internal event Action? V14Changed;

    public static PassiveTreesConfig NormalizeTrees(PassiveTreesConfig? config) =>
        PassiveTreesConfig.Normalize(config, strict: false);

    PassiveTreesConfig LoadTrees()
    {
        if (!File.Exists(TreesFilePath)) return new();
        try
        {
            string json = File.ReadAllText(TreesFilePath);
            return string.IsNullOrWhiteSpace(json) ? new() : NormalizeTrees(JsonSerializer.Deserialize<PassiveTreesConfig>(json, JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"Не удалось загрузить деревья / Failed to load passive trees ({ex.GetType().Name})");
            return new();
        }
    }

    public void SetPassiveTreesConfig(PassiveTreesConfig? config) => UpdateTrees(_ => config);

    internal void UpdateTrees(Func<PassiveTreesConfig, PassiveTreesConfig?> update)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = PassiveTreesConfig.Normalize(update(prev.EffectiveTrees), strict: true);
            SaveJson(TreesFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Trees = cleaned });
            Interlocked.Increment(ref _version);
        }
        TreesChanged?.Invoke();
    }

    public void SetGemOverride(string effectId, GemOverride? entry)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var next = new Dictionary<string, GemOverride>(prev.GemsByEffectId, StringComparer.OrdinalIgnoreCase);
            if (entry is null || entry.IsEmpty)
                next.Remove(effectId);
            else
                next[effectId] = Normalize(entry);

            SaveJson(GemsFilePath, next);
            Volatile.Write(ref _snapshot, prev with { GemsByEffectId = next });
            Interlocked.Increment(ref _version);
            GemsChanged?.Invoke();
        }
    }

    public void ResetAllGems()
    {
        lock (_saveLock)
        {
            var prev = Current;
            var empty = new Dictionary<string, GemOverride>(StringComparer.OrdinalIgnoreCase);
            SaveJson(GemsFilePath, empty);
            Volatile.Write(ref _snapshot, prev with { GemsByEffectId = empty });
            Interlocked.Increment(ref _version);
            GemsChanged?.Invoke();
        }
    }

    public void ReplaceAllGems(IReadOnlyDictionary<string, GemOverride>? gems)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var next = new Dictionary<string, GemOverride>(StringComparer.OrdinalIgnoreCase);
            if (gems is not null)
            {
                foreach (var (k, v) in gems)
                {
                    if (string.IsNullOrWhiteSpace(k) || v is null) continue;
                    var norm = Normalize(v);
                    if (!norm.IsEmpty) next[k.Trim()] = norm;
                }
            }
            SaveJson(GemsFilePath, next);
            Volatile.Write(ref _snapshot, prev with { GemsByEffectId = next });
            Interlocked.Increment(ref _version);
            GemsChanged?.Invoke();
        }
    }

    public void SetUniqueOverride(string key, UniqueOverride? entry, IEnumerable<string>? legacyAliasKeysToRemove = null)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var next = new Dictionary<string, UniqueOverride>(prev.UniquesByKey, StringComparer.OrdinalIgnoreCase);
            if (legacyAliasKeysToRemove is not null)
            {
                foreach (string alias in legacyAliasKeysToRemove)
                    if (!string.Equals(alias, key, StringComparison.OrdinalIgnoreCase))
                        next.Remove(alias);
            }
            var normalized = entry is null ? null : NormalizeUnique(entry);
            if (normalized is null || normalized.IsEmpty)
                next.Remove(key);
            else
                next[key] = normalized;
            SaveJson(UniquesFilePath, next);
            Volatile.Write(ref _snapshot, prev with { UniquesByKey = next });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) UniquesChanged?.Invoke();
    }

    public void ResetAllUniques()
    {
        lock (_saveLock)
        {
            var prev = Current;
            var empty = new Dictionary<string, UniqueOverride>(StringComparer.OrdinalIgnoreCase);
            SaveJson(UniquesFilePath, empty);
            Volatile.Write(ref _snapshot, prev with { UniquesByKey = empty });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) UniquesChanged?.Invoke();
    }

    public void ReplaceAllUniques(IReadOnlyDictionary<string, UniqueOverride>? uniques)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var next = new Dictionary<string, UniqueOverride>(StringComparer.OrdinalIgnoreCase);
            if (uniques is not null)
            {
                foreach (var (k, v) in uniques)
                {
                    if (string.IsNullOrWhiteSpace(k) || v is null) continue;
                    var norm = NormalizeUnique(v);
                    if (!norm.IsEmpty) next[k.Trim()] = norm;
                }
            }
            SaveJson(UniquesFilePath, next);
            Volatile.Write(ref _snapshot, prev with { UniquesByKey = next });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) UniquesChanged?.Invoke();
    }

    public void MergeUniquesPreservingExisting(IReadOnlyDictionary<string, UniqueOverride>? uniques)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var next = new Dictionary<string, UniqueOverride>(prev.UniquesByKey, StringComparer.OrdinalIgnoreCase);
            if (uniques is not null)
            {
                foreach (var (k, v) in uniques)
                {
                    if (string.IsNullOrWhiteSpace(k) || v is null) continue;
                    string trimmed = k.Trim();
                    if (next.ContainsKey(trimmed)) continue;
                    var norm = NormalizeUnique(v);
                    if (!norm.IsEmpty) next[trimmed] = norm;
                }
            }
            SaveJson(UniquesFilePath, next);
            Volatile.Write(ref _snapshot, prev with { UniquesByKey = next });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) UniquesChanged?.Invoke();
    }

    sealed record LegacyUniquePresetActivation(int SchemaVersion, string? Id);

    void MigrateLegacyUniquePreset(Dictionary<string, UniqueOverride> uniques)
    {
        if (!File.Exists(LegacyUniquePresetFilePath)) return;
        LegacyUniquePresetActivation? settings;
        try
        {
            settings = JsonSerializer.Deserialize<LegacyUniquePresetActivation>(File.ReadAllText(LegacyUniquePresetFilePath), JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"ignoring legacy {LegacyUniquePresetFilePath}: {ex.Message}");
            return;
        }

        if (settings is { SchemaVersion: 1 }
            && WeakUniquesPreset is { Data.Uniques: { Count: > 0 } presetItems }
            && string.Equals(settings.Id, WeakUniquesPreset.Id, StringComparison.Ordinal))
        {
            int migrated = 0;
            foreach (var (k, v) in presetItems)
            {
                if (string.IsNullOrWhiteSpace(k) || v is null) continue;
                string trimmed = k.Trim();
                if (uniques.ContainsKey(trimmed)) continue;
                var norm = NormalizeUnique(v);
                if (!norm.IsEmpty)
                {
                    uniques[trimmed] = norm;
                    migrated++;
                }
            }
            SaveJson(UniquesFilePath, uniques);
            try
            {
                File.Delete(LegacyUniquePresetFilePath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _log($"failed to remove migrated {LegacyUniquePresetFilePath}: {ex.Message}");
            }
            _log($"migrated {migrated} legacy unique preset entries into {UniquesFilePath}");
        }
    }

    internal static AwakenedDropConfig NormalizeAwakened(AwakenedDropConfig config)
    {
        var compactGems = new Dictionary<string, AwakenedGemEntry>(StringComparer.OrdinalIgnoreCase);
        if (config.Gems is not null)
        {
            foreach (var (name, val) in config.Gems)
            {
                if (string.IsNullOrWhiteSpace(name) || val is null) continue;
                double w = Math.Clamp(double.IsFinite(val.Weight) ? val.Weight : 1.0, 0.0, 100.0);
                if (!val.Enabled || Math.Abs(w - 1.0) > 1e-6)
                    compactGems[name] = new AwakenedGemEntry(val.Enabled, Math.Round(w, 3));
            }
        }

        return new AwakenedDropConfig
        {
            DropsEnabled = config.DropsEnabled,
            Atlas10BossChancePct = ClampPct(config.Atlas10BossChancePct),
            EndgameInvitationChancePct = ClampPct(config.EndgameInvitationChancePct),
            NormalMavenChancePct = ClampPct(config.NormalMavenChancePct),
            UberMavenChancePct = ClampPct(config.UberMavenChancePct),
            ExceptionalUberMavenChancePct = ClampPct(config.ExceptionalUberMavenChancePct),
            ExceptionalAllowNormalMaven = config.ExceptionalAllowNormalMaven,
            ExceptionalNormalMavenChancePct = ClampPct(config.ExceptionalNormalMavenChancePct),
            RegularAtlasBossesEnabled = config.RegularAtlasBossesEnabled,
            RegularAtlasBossChancePct = ClampPct(config.RegularAtlasBossChancePct),
            Gems = compactGems,
        };
    }

    public AwakenedDropConfig SetAwakenedConfig(AwakenedDropConfig config)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeAwakened(config);
            SaveJson(AwakenedFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Awakened = cleaned });
            Interlocked.Increment(ref _version);
            return cleaned;
        }
    }

    public void SetIdolConfig(IdolBalanceConfig config, bool keepMods = false)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeIdols(keepMods ? config with { ModsById = prev.Idols.ModsById } : config);
            SaveJson(IdolsFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Idols = cleaned });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) IdolsChanged?.Invoke();
    }

    public void SetIdolModOverride(string modId, IdolModOverride? entry)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cur = prev.Idols;
            var nextMods = new Dictionary<string, IdolModOverride>(cur.ModsById, StringComparer.OrdinalIgnoreCase);
            var norm = entry is null ? null : NormalizeIdolMod(entry);
            if (norm is null || norm.IsEmpty)
                nextMods.Remove(modId);
            else
                nextMods[modId] = norm;

            var cleaned = NormalizeIdols(cur with { ModsById = nextMods });
            SaveJson(IdolsFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Idols = cleaned });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) IdolsChanged?.Invoke();
    }

    public void ResetAllIdols()
    {
        lock (_saveLock)
        {
            var prev = Current;
            var fresh = new IdolBalanceConfig();
            SaveJson(IdolsFilePath, fresh);
            Volatile.Write(ref _snapshot, prev with { Idols = fresh });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) IdolsChanged?.Invoke();
    }

    public void SetLootConfig(LootBalanceConfig config, bool keepIndividualWeights = false)
    {
        lock (_saveLock)
        {
            var prev = Current;
            // A row may have been saved while the settings form was in transit.
            if (keepIndividualWeights)
                config = config with { ItemWeights = prev.Loot.ItemWeights, UniqueWeights = prev.Loot.UniqueWeights, BossTables = prev.Loot.BossTables };
            var cleaned = NormalizeLoot(config);
            SaveJson(LootFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Loot = cleaned });
            Interlocked.Increment(ref _version);
        }
        LootChanged?.Invoke();
    }

    public void SetLootItemWeight(string itemId, double? factor)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cur = prev.Loot;
            var nextItems = new Dictionary<string, double>(cur.ItemWeights, StringComparer.Ordinal);
            if (factor is null || !double.IsFinite(factor.Value) || Math.Abs(factor.Value - 1.0) < 1e-6)
                nextItems.Remove(itemId);
            else
                nextItems[itemId] = LootFactor(factor.Value);

            var cleaned = NormalizeLoot(cur with { ItemWeights = nextItems });
            SaveJson(LootFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Loot = cleaned });
            Interlocked.Increment(ref _version);
        }
        LootChanged?.Invoke();
    }

    public void SetLootUniqueWeight(string key, UniqueSourceWeights? entry, IReadOnlyList<LootItemEntry>? cards = null)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cur = prev.Loot;
            var nextUniques = new Dictionary<string, UniqueSourceWeights>(cur.UniqueWeights, StringComparer.OrdinalIgnoreCase);
            var norm = entry is null ? null : NormalizeUniqueSource(entry);
            if (norm is null || norm.IsEmpty)
                nextUniques.Remove(key);
            else
                nextUniques[key] = norm;

            // A tier and its optional card weights are one revision and one file write.
            if (cards is { Count: > 0 })
            {
                var items = new Dictionary<string, double>(cur.ItemWeights, StringComparer.Ordinal);
                foreach (var card in cards)
                    if (norm?.GlobalFactor is double factor) items[card.Id] = factor;
                    else items.Remove(card.Id);
                cur = cur with { ItemWeights = items };
            }
            var cleaned = NormalizeLoot(cur with { UniqueWeights = nextUniques });
            SaveJson(LootFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Loot = cleaned });
            Interlocked.Increment(ref _version);
        }
        LootChanged?.Invoke();
    }

    public void SetFullStackDropsConfig(FullStackDropsConfig config)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeLoot(prev.Loot with { FullStackDrops = FullStackDropsConfig.Normalize(config) });
            SaveJson(LootFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Loot = cleaned });
            Interlocked.Increment(ref _version);
        }
        LootChanged?.Invoke();
    }

    public void SetLootAntiClutterConfig(LootAntiClutterConfig config)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeLoot(prev.Loot with { AntiClutter = LootAntiClutterConfig.Normalize(config) });
            SaveJson(LootFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Loot = cleaned });
            Interlocked.Increment(ref _version);
        }
        LootChanged?.Invoke();
    }

    public void SetSmartIdentifyConfig(SmartIdentifyConfig config)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeLoot(prev.Loot with { SmartIdentify = SmartIdentifyConfig.Normalize(config) });
            SaveJson(LootFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Loot = cleaned });
            Interlocked.Increment(ref _version);
        }
        LootChanged?.Invoke();
    }

    internal void SetBossTable(string? key, BossTableRule? rule)
    {
        lock (_saveLock)
        {
            var loot = Current.Loot;
            var tables = new Dictionary<string, BossTableRule>(loot.BossTables);
            if (key == null) tables.Clear();
            else if (rule == null) tables.Remove(key);
            else tables[key] = rule;
            SetLootConfig(loot with { BossTables = tables });
        }
    }

    public void ResetAllLoot()
    {
        lock (_saveLock)
        {
            var prev = Current;
            var fresh = new LootBalanceConfig();
            SaveJson(LootFilePath, fresh);
            Volatile.Write(ref _snapshot, prev with { Loot = fresh });
            Interlocked.Increment(ref _version);
        }
        LootChanged?.Invoke();
    }

    static double? ClampOptMult(double? v, double min, double max, int decimals = 4)
    {
        if (v is null || !double.IsFinite(v.Value)) return null;
        double c = Math.Round(Math.Clamp(v.Value, min, max), decimals);
        return Math.Abs(c - 1.0) < 1e-6 ? null : c;
    }

    internal static double LootFactor(double value) =>
        value <= 0 ? 0 : Math.Round(Math.Clamp(value, 1e-9, 1_000_000.0), 9);

    static UniqueSourceWeights NormalizeUniqueSource(UniqueSourceWeights u)
    {
        string rarity = (u.MonsterRarity ?? "any").Trim().ToLowerInvariant() switch
        {
            "rare_up" or "unique_boss" or "boss" => u.MonsterRarity!.Trim().ToLowerInvariant(),
            _ => "any",
        };
        return new UniqueSourceWeights
        {
            GlobalFactor = u.GlobalFactor is double g && double.IsFinite(g) && Math.Abs(g - 1) >= 1e-6 ? LootFactor(g) : null,
            MonsterKillFactor = ClampOptMult(u.MonsterKillFactor, 0.0, 1_000_000.0),
            MonsterRarity = rarity,
            StrongboxFactor = ClampOptMult(u.StrongboxFactor, 0.0, 1_000_000.0),
            ContainerFactor = ClampOptMult(u.ContainerFactor, 0.0, 1_000_000.0),
        };
    }

    internal static LootBalanceConfig NormalizeLoot(LootBalanceConfig? cfg)
    {
        cfg ??= new LootBalanceConfig();
        static double ClampIndMult(double v, double max = 10.0) =>
            Math.Round(Math.Clamp(double.IsFinite(v) ? v : 1.0, 0.0, max), 3);

        var g = cfg.Global ?? new GlobalLootMultipliers();
        var c = cfg.Categories ?? new CategoryLootWeights();
        var rawInd = cfg.IndependentMultipliers ?? new IndependentLootMultipliers();

        // Backwards compatibility: migrate legacy Global.CurrencyMore, Categories.Cards and Categories.Scarabs
        // into IndependentMultipliers when the new block keeps default 1.0.
        double rawCur = Math.Abs(rawInd.Currency - 1.0) > 1e-6
            ? rawInd.Currency
            : (double.IsFinite(g.CurrencyMore) && Math.Abs(g.CurrencyMore - 1.0) > 1e-6 ? g.CurrencyMore : 1.0);
        double rawCards = Math.Abs(rawInd.DivinationCards - 1.0) > 1e-6
            ? rawInd.DivinationCards
            : (double.IsFinite(c.Cards) && Math.Abs(c.Cards - 1.0) > 1e-6 ? c.Cards : 1.0);
        double rawScarabs = Math.Abs(rawInd.Scarabs - 1.0) > 1e-6
            ? rawInd.Scarabs
            : (double.IsFinite(c.Scarabs) && Math.Abs(c.Scarabs - 1.0) > 1e-6 ? c.Scarabs : 1.0);

        var cleanInd = new IndependentLootMultipliers
        {
            Currency = ClampIndMult(rawCur, 10.0),
            Uniques = ClampIndMult(rawInd.Uniques, 10.0),
            Gems = ClampIndMult(rawInd.Gems, 10.0),
            Flasks = ClampIndMult(rawInd.Flasks, 10.0),
            Equipment = ClampIndMult(rawInd.Equipment, 10.0),
            DivinationCards = ClampIndMult(rawCards, 10.0),
            Scarabs = ClampIndMult(rawScarabs, 10.0),
        };

        var cleanGlobal = new GlobalLootMultipliers
        {
            Quantity = ClampNum(g.Quantity, 0, GlobalLootMultipliers.MaxFactor, 3),
            GoldUsesGlobalQuantity = g.GoldUsesGlobalQuantity,
            MaxRandomDropsPerKill = Math.Clamp(g.MaxRandomDropsPerKill, GlobalLootMultipliers.MinRandomBudget, GlobalLootMultipliers.MaxRandomBudget),
            MaxGoldPerKill = Math.Clamp(g.MaxGoldPerKill, 0, GlobalLootMultipliers.MaxGoldBudget),
            Rarity = ClampNum(g.Rarity, 0, GlobalLootMultipliers.MaxFactor, 3),
            Gold = ClampNum(g.Gold, 0, GlobalLootMultipliers.MaxFactor, 3),
            Maps = ClampNum(g.Maps, 0, GlobalLootMultipliers.MaxFactor, 3),
            CurrencyMore = 1.0,
            AreaIiqBonusPct = Math.Clamp(g.AreaIiqBonusPct, -90, 500),
            AreaIirBonusPct = Math.Clamp(g.AreaIirBonusPct, -90, 1000),
        };

        var cleanCats = new CategoryLootWeights
        {
            Currency = ClampNum(c.Currency, 0, 100, 3),
            Gems = ClampNum(c.Gems, 0, 100, 3),
            Flasks = ClampNum(c.Flasks, 0, 100, 3),
            Equipment = ClampNum(c.Equipment, 0, 100, 3),
            Cards = 1.0,
            Scarabs = 1.0,
            RecoveryFlasks = ClampNum(c.RecoveryFlasks, 0, 1, 3),
            UtilityFlasks = ClampNum(c.UtilityFlasks, 0, 1, 3),
            Tinctures = ClampNum(c.Tinctures, 0, 1, 3),
        };

        var cleanProfiles = new Dictionary<string, MonsterLootProfile>(StringComparer.OrdinalIgnoreCase);
        if (cfg.MonsterProfiles is not null)
        {
            foreach (var (k, v) in cfg.MonsterProfiles)
            {
                if (string.IsNullOrWhiteSpace(k) || v is null) continue;
                var np = new MonsterLootProfile
                {
                    Quantity = ClampNum(v.Quantity, 0, 1000, 3),
                    Rarity = ClampNum(v.Rarity, 0, 1000, 3),
                    Gold = ClampNum(v.Gold, 0, 1000, 3),
                    Maps = ClampNum(v.Maps, 0, 1000, 3),
                    Cards = ClampNum(v.Cards, 0, 1000, 3),
                    Scarabs = ClampNum(v.Scarabs, 0, 1000, 3),
                };
                if (!np.IsDefault) cleanProfiles[k.Trim().ToLowerInvariant()] = np;
            }
        }

        var aff = cfg.RareAffixScaling ?? new RareAffixScalingConfig();
        var cleanDanger = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        if (aff.DangerousMods is not null)
        {
            foreach (var (k, v) in aff.DangerousMods)
            {
                if (string.IsNullOrWhiteSpace(k) || !double.IsFinite(v)) continue;
                double m = ClampNum(v, 0.05, 100, 3);
                if (Math.Abs(m - 1.0) > 1e-6) cleanDanger[k.Trim()] = m;
            }
        }
        var cleanAffix = new RareAffixScalingConfig
        {
            Enabled = aff.Enabled,
            MinAffixes = Math.Clamp(aff.MinAffixes, 0, 10),
            IiqPerAffix = ClampNum(aff.IiqPerAffix, 0, 20, 3),
            IirPerAffix = ClampNum(aff.IirPerAffix, 0, 20, 3),
            GoldPerAffix = ClampNum(aff.GoldPerAffix, 0, 20, 3),
            CardsPerAffix = ClampNum(aff.CardsPerAffix, 0, 20, 3),
            ScarabsPerAffix = ClampNum(aff.ScarabsPerAffix, 0, 20, 3),
            DangerousMods = cleanDanger,
        };

        var ch = cfg.Chests ?? new ChestLootConfig();
        static double ClampChestMult(double v) =>
            Math.Round(Math.Clamp(double.IsFinite(v) ? v : 1.0, 0.0, 20.0), 3);
        var cleanChests = new ChestLootConfig
        {
            ChestMultiplier = ClampChestMult(ch.ChestMultiplier),
            StrongboxMultiplier = ClampChestMult(ch.StrongboxMultiplier),
            VaalVesselMultiplier = ClampChestMult(ch.VaalVesselMultiplier),
            SmugglersCacheMultiplier = ClampChestMult(ch.SmugglersCacheMultiplier),
            HeistChestMultiplier = ClampChestMult(ch.HeistChestMultiplier),
            LeagueChestMultiplier = ClampChestMult(ch.LeagueChestMultiplier),
        };

        var tb = cfg.TierBoosts ?? new TierBoostConfig();
        static TierBoostRule CleanRule(TierBoostRule? r, double defThresh, double maxThresh)
        {
            r ??= new TierBoostRule(defThresh, 1.0);
            return new TierBoostRule(
                ClampNum(r.MaxBaseWeight, 0, maxThresh, 9),
                ClampNum(r.Multiplier, 0, 10000, 3));
        }
        var cleanTiers = new TierBoostConfig
        {
            RareCurrency = CleanRule(tb.RareCurrency, 5.0, 2000),
            RareCards = CleanRule(tb.RareCards, 100.0, 100000),
            RareScarabs = CleanRule(tb.RareScarabs, 100.0, 100000),
            RareUniques = CleanRule(tb.RareUniques, 0.02, 1.0),
        };

        var tp = cfg.TierPicks ?? new IirTierPicksConfig();
        var cleanTierPicks = new IirTierPicksConfig
        {
            CurrencyStrength = ClampNum(tp.CurrencyStrength, 0, 5, 3),
            CardStrength = ClampNum(tp.CardStrength, 0, 5, 3),
            UniqueStrength = ClampNum(tp.UniqueStrength, 0, 5, 3),
        };

        var cleanItems = new Dictionary<string, double>(StringComparer.Ordinal);
        if (cfg.ItemWeights is not null)
        {
            foreach (var (k, v) in cfg.ItemWeights)
            {
                if (string.IsNullOrWhiteSpace(k) || !double.IsFinite(v)) continue;
                double f = LootFactor(v);
                if (Math.Abs(f - 1.0) > 1e-6) cleanItems[k.Trim()] = f;
            }
        }

        var cleanUniques = new Dictionary<string, UniqueSourceWeights>(StringComparer.OrdinalIgnoreCase);
        if (cfg.UniqueWeights is not null)
        {
            foreach (var (k, v) in cfg.UniqueWeights)
            {
                if (string.IsNullOrWhiteSpace(k) || v is null) continue;
                var nu = NormalizeUniqueSource(v);
                if (!nu.IsEmpty) cleanUniques[k.Trim()] = nu;
            }
        }

        return new LootBalanceConfig
        {
            Global = cleanGlobal,
            Categories = cleanCats,
            IndependentMultipliers = cleanInd,
            MonsterProfiles = cleanProfiles,
            RareAffixScaling = cleanAffix,
            Chests = cleanChests,
            TierBoosts = cleanTiers,
            TierPicks = cleanTierPicks,
            ItemWeights = cleanItems,
            UniqueWeights = cleanUniques,
            BossTables = BossTableRule.Normalize(cfg.BossTables),
            FullStackDrops = FullStackDropsConfig.Normalize(cfg.FullStackDrops),
            AntiClutter = LootAntiClutterConfig.Normalize(cfg.AntiClutter),
            SmartIdentify = SmartIdentifyConfig.Normalize(cfg.SmartIdentify),
        };
    }

    internal static LootBalanceConfig ParseLootJson(string json)
    {
        var loaded = JsonSerializer.Deserialize<LootBalanceConfig>(json, JsonOptions);
        var normalized = NormalizeLoot(loaded);
        if (normalized.FullStackDrops is { Enabled: false, HasAnyActiveRules: true })
        {
            bool hasExplicitEnabled = false;
            using (var doc = JsonDocument.Parse(json))
            {
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        if (!prop.Name.Equals("fullStackDrops", StringComparison.OrdinalIgnoreCase)
                            || prop.Value.ValueKind != JsonValueKind.Object)
                            continue;
                        foreach (var fsProp in prop.Value.EnumerateObject())
                        {
                            if (fsProp.Name.Equals("enabled", StringComparison.OrdinalIgnoreCase))
                            {
                                hasExplicitEnabled = true;
                                break;
                            }
                        }
                        break;
                    }
                }
            }
            if (!hasExplicitEnabled)
                normalized = normalized with { FullStackDrops = normalized.FullStackDrops with { Enabled = true } };
        }
        return normalized;
    }

    LootBalanceConfig LoadLoot()
    {
        if (!File.Exists(LootFilePath)) return new LootBalanceConfig();
        try
        {
            return ParseLootJson(File.ReadAllText(LootFilePath));
        }
        catch (Exception ex)
        {
            _log($"failed to load {LootFilePath}: {ex.Message}");
            return new LootBalanceConfig();
        }
    }

    public void SetExcitingConfig(ExcitingBalanceConfig config)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeExciting(config);
            SaveJson(ExcitingFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Exciting = cleaned });
            Interlocked.Increment(ref _version);
        }
        ExcitingChanged?.Invoke();
    }

    public void ResetAllExciting()
    {
        lock (_saveLock)
        {
            var prev = Current;
            var fresh = new ExcitingBalanceConfig();
            SaveJson(ExcitingFilePath, fresh);
            Volatile.Write(ref _snapshot, prev with { Exciting = fresh });
            Interlocked.Increment(ref _version);
        }
        ExcitingChanged?.Invoke();
    }

    internal static ExcitingBalanceConfig NormalizeExciting(ExcitingBalanceConfig? cfg)
    {
        cfg ??= new ExcitingBalanceConfig();
        var wr = cfg.WellRolled ?? new WellRolledConfig();
        var cleanWr = new WellRolledConfig
        {
            Enabled = wr.Enabled,
            MinItemLevel = Math.Clamp(wr.MinItemLevel, 1, 100),
            ApplyEquipment = wr.ApplyEquipment,
            ApplyJewels = wr.ApplyJewels,
            ApplyFlasks = wr.ApplyFlasks,
            ApplyMagic = wr.ApplyMagic,
            ApplyRare = wr.ApplyRare,
            RerollCount = Math.Clamp(wr.RerollCount, 1, 10),
            CutBottomTiersPct = Math.Clamp(wr.CutBottomTiersPct, 0, 85),
        };

        static SpecialModRule CleanSpec(SpecialModRule? r, int defChance, int defIlvl, bool allowCount2)
        {
            r ??= new SpecialModRule { ChanceOneIn = defChance, MinItemLevel = defIlvl };
            return new SpecialModRule
            {
                Enabled = r.Enabled,
                ChanceOneIn = Math.Clamp(r.ChanceOneIn, 1, 1_000_000),
                MinItemLevel = Math.Clamp(r.MinItemLevel, 1, 100),
                AllowMagic = r.AllowMagic,
                AllowRare = r.AllowRare,
                Count = allowCount2 ? Math.Clamp(r.Count, 1, 2) : 1,
            };
        }

        var sm = cfg.SpecialMods ?? new SpecialModsConfig();
        var cleanSm = new SpecialModsConfig
        {
            Fractured = CleanSpec(sm.Fractured, 50, 60, allowCount2: true),
            Alva = CleanSpec(sm.Alva, 120, 68, allowCount2: false),
            Veiled = CleanSpec(sm.Veiled, 100, 68, allowCount2: false),
            Delve = CleanSpec(sm.Delve, 120, 68, allowCount2: false),
        };

        var imp = cfg.Implicits ?? new UniqueImplicitsConfig();
        string mode = (imp.Mode ?? "thematic").Trim().ToLowerInvariant() switch
        {
            "wild" or "sanity" or "thematic" => imp.Mode!.Trim().ToLowerInvariant(),
            _ => "thematic",
        };
        var cleanBlacklist = (imp.Blacklist ?? [.. UniqueImplicitsConfig.DefaultBlacklist])
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var cleanImp = new UniqueImplicitsConfig
        {
            Enabled = imp.Enabled,
            ChanceOne = Math.Clamp(imp.ChanceOne, 1, 10_000_000),
            ChanceTwo = Math.Clamp(imp.ChanceTwo, 1, 10_000_000),
            ChanceThree = Math.Clamp(imp.ChanceThree, 1, 10_000_000),
            Mode = mode,
            RarityWeights = imp.RarityWeights,
            AllowMagic = imp.AllowMagic,
            AllowRare = imp.AllowRare,
            AllowUnique = imp.AllowUnique,
            Blacklist = cleanBlacklist,
        };

        var emp = cfg.Empowered ?? new EmpoweredModConfig();
        int minPct = Math.Clamp(emp.MinPct, 1, 500);
        int maxPct = Math.Clamp(emp.MaxPct, minPct, 500);
        var cleanEmp = new EmpoweredModConfig
        {
            Enabled = emp.Enabled,
            ChanceOneIn = Math.Clamp(emp.ChanceOneIn, 1, 10_000_000),
            MinPct = minPct,
            MaxPct = maxPct,
            AllowMagic = emp.AllowMagic,
            AllowRare = emp.AllowRare,
            AllowUnique = emp.AllowUnique,
        };

        var ext = cfg.ExtraFractured ?? new ExtraFracturedExperimentalConfig();
        var cleanExt = new ExtraFracturedExperimentalConfig
        {
            Enabled = ext.Enabled,
            ChanceOneIn = Math.Clamp(ext.ChanceOneIn, 1, 10_000_000),
            AllowMagic = ext.AllowMagic,
            AllowRare = ext.AllowRare,
            AllowUnique = ext.AllowUnique,
            InfluencedMods = ext.InfluencedMods,
        };

        var pres = cfg.Presentation ?? new ExcitingPresentationConfig();
        var cleanPres = new ExcitingPresentationConfig
        {
            MarkSynthesised = pres.MarkSynthesised,
            AnnounceChat = pres.AnnounceChat,
        };

        var sc = cfg.Scaling ?? new ExcitingScalingConfig();
        var cleanMon = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        if (sc.MonsterMultipliers is not null)
        {
            foreach (var (k, v) in sc.MonsterMultipliers)
            {
                if (string.IsNullOrWhiteSpace(k) || !double.IsFinite(v)) continue;
                double m = ClampNum(v, 0, 100, 3);
                if (Math.Abs(m - 1.0) > 1e-6) cleanMon[k.Trim().ToLowerInvariant()] = m;
            }
        }
        var cleanSc = new ExcitingScalingConfig
        {
            MonsterMultipliers = cleanMon,
            RareAffixBonusPct = ClampNum(sc.RareAffixBonusPct, 0, 500, 2),
            ChestMultiplier = ClampNum(sc.ChestMultiplier, 0, 100, 3),
            StrongboxMultiplier = ClampNum(sc.StrongboxMultiplier, 0, 100, 3),
            LeagueDropMultiplier = ClampNum(sc.LeagueDropMultiplier, 0, 100, 3),
            ScaleWellRolledWithDifficulty = sc.ScaleWellRolledWithDifficulty,
        };

        static double Pct(double n) => double.IsFinite(n) ? Math.Clamp(n, 0, 100) : 0;
        var jewels = cfg.AscendantJewels ?? new();
        var gems = cfg.EmpoweredGems ?? new();
        var jackpot = cfg.Jackpot ?? new();
        return new ExcitingBalanceConfig
        {
            AscendantJewels = jewels with
            {
                ChancePct = Pct(jewels.ChancePct), MaxNodes = Math.Clamp(jewels.MaxNodes, 1, 3)
            },
            EmpoweredGems = gems with
            {
                ChancePct = Pct(gems.ChancePct), MaxOverLevel = Math.Clamp(gems.MaxOverLevel, 0, 1),
                MaxQuality = Math.Clamp(gems.MaxQuality, 20, 30)
            },
            Jackpot = jackpot with
            {
                FourPct = Pct(jackpot.FourPct), ThreePct = Pct(jackpot.ThreePct), TwoPct = Pct(jackpot.TwoPct)
            },
            Symbiotic = SymbioticConfig.Normalize(cfg.Symbiotic),
            WellRolled = cleanWr,
            AffixTierWindow = AffixTierWindowConfig.Normalize(cfg.AffixTierWindow),
            PerfectRolls = PerfectRollsConfig.Normalize(cfg.PerfectRolls),
            SpecialMods = cleanSm,
            Implicits = cleanImp,
            Empowered = cleanEmp,
            ExtraFractured = cleanExt,
            Presentation = cleanPres,
            Scaling = cleanSc,
        };
    }

    ExcitingBalanceConfig LoadExciting()
    {
        if (!File.Exists(ExcitingFilePath)) return new ExcitingBalanceConfig();
        try
        {
            var loaded = JsonSerializer.Deserialize<ExcitingBalanceConfig>(File.ReadAllText(ExcitingFilePath), JsonOptions);
            return NormalizeExciting(loaded);
        }
        catch (Exception ex)
        {
            _log($"failed to load {ExcitingFilePath}: {ex.Message}");
            return new ExcitingBalanceConfig();
        }
    }

    public void SetGambaConfig(GambaBalanceConfig config) => UpdateGamba(_ => config);

    internal void UpdateGamba(Func<GambaBalanceConfig, GambaBalanceConfig> update)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeGamba(update(prev.Gamba));
            SaveJson(GambaFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Gamba = cleaned });
            Interlocked.Increment(ref _version);
        }
        GambaChanged?.Invoke();
    }

    public void SetGambaItemWeight(string sub, string key, double? factor)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cur = prev.Gamba;
            string cleanKey = key.Trim();
            double? cleanVal = (factor is null || !double.IsFinite(factor.Value) || Math.Abs(factor.Value - 1.0) < 1e-6)
                ? null
                : Math.Round(Math.Clamp(factor.Value, 0.0, 1_000_000.0), 4);

            GambaBalanceConfig updated = sub.ToLowerInvariant() switch
            {
                "chance" => cur with
                {
                    Chance = cur.Chance with
                    {
                        UniqueWeights = UpdateWeightMap(cur.Chance.UniqueWeights, UniqueCatalog.NameKey(cleanKey), cleanVal, StringComparer.OrdinalIgnoreCase),
                    },
                },
                "ancient" => cur with
                {
                    Ancient = cur.Ancient with
                    {
                        UniqueWeights = UpdateWeightMap(cur.Ancient.UniqueWeights, UniqueCatalog.NameKey(cleanKey), cleanVal, StringComparer.OrdinalIgnoreCase),
                    },
                },
                "voidborn" => cur with
                {
                    Voidborn = cur.Voidborn with
                    {
                        UniqueWeights = UpdateWeightMap(cur.Voidborn.UniqueWeights, cleanKey, cleanVal, StringComparer.OrdinalIgnoreCase),
                    },
                },
                "stacked" => cur with
                {
                    StackedDeck = cur.StackedDeck with
                    {
                        CardWeights = UpdateWeightMap(cur.StackedDeck.CardWeights, cleanKey, cleanVal, StringComparer.Ordinal),
                    },
                },
                "valdo" => cur with
                {
                    Valdo = cur.Valdo with
                    {
                        RewardWeights = UpdateWeightMap(cur.Valdo.RewardWeights, cleanKey, cleanVal, StringComparer.OrdinalIgnoreCase),
                    },
                },
                "valdo_mod" => cur with
                {
                    Valdo = cur.Valdo with
                    {
                        MapModWeights = UpdateWeightMap(cur.Valdo.MapModWeights, cleanKey, cleanVal, StringComparer.Ordinal),
                    },
                },
                _ => cur,
            };

            var cleaned = NormalizeGamba(updated);
            SaveJson(GambaFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Gamba = cleaned });
            Interlocked.Increment(ref _version);
        }
        GambaChanged?.Invoke();
    }

    public void ResetAllGamba()
    {
        lock (_saveLock)
        {
            var prev = Current;
            var fresh = new GambaBalanceConfig();
            SaveJson(GambaFilePath, fresh);
            Volatile.Write(ref _snapshot, prev with { Gamba = fresh });
            Interlocked.Increment(ref _version);
        }
        GambaChanged?.Invoke();
    }

    static Dictionary<string, double> UpdateWeightMap(Dictionary<string, double>? source, string key, double? val, StringComparer cmp)
    {
        var next = new Dictionary<string, double>(source ?? [], cmp);
        if (val is null) next.Remove(key);
        else next[key] = val.Value;
        return next;
    }

    public static GambaBalanceConfig NormalizeGamba(GambaBalanceConfig? cfg)
    {
        cfg ??= new GambaBalanceConfig();

        static TierBoostRule CleanRule(TierBoostRule? r, double defThresh, double maxThresh)
        {
            r ??= new TierBoostRule(defThresh, 1.0);
            return new TierBoostRule(
                ClampNum(r.MaxBaseWeight, 0, maxThresh, 9),
                ClampNum(r.Multiplier, 0, 10000, 3));
        }

        static Dictionary<string, double> CleanMap(Dictionary<string, double>? src, StringComparer cmp, bool nameKey)
        {
            var res = new Dictionary<string, double>(cmp);
            if (src is null) return res;
            foreach (var (k, v) in src)
            {
                if (string.IsNullOrWhiteSpace(k) || !double.IsFinite(v)) continue;
                double f = Math.Round(Math.Clamp(v, 0.0, 1_000_000.0), 4);
                if (Math.Abs(f - 1.0) > 1e-6)
                    res[nameKey ? UniqueCatalog.NameKey(k.Trim()) : k.Trim()] = f;
            }
            return res;
        }

        var ch = cfg.Chance ?? new ChanceGambaConfig();
        var cleanChance = new ChanceGambaConfig
        {
            BaseUniqueChancePct = ClampNum(ch.BaseUniqueChancePct, 0, 100, 3),
            UseLootWeights = ch.UseLootWeights,
            RareUniques = CleanRule(ch.RareUniques, 0.02, 1.0),
            UniqueWeights = CleanMap(ch.UniqueWeights, StringComparer.OrdinalIgnoreCase, nameKey: true),
        };

        var anc = cfg.Ancient ?? new AncientGambaConfig();
        var cleanAncient = new AncientGambaConfig
        {
            UseLootWeights = anc.UseLootWeights,
            RareUniques = CleanRule(anc.RareUniques, 0.02, 1.0),
            UniqueWeights = CleanMap(anc.UniqueWeights, StringComparer.OrdinalIgnoreCase, nameKey: true),
        };

        var vb = cfg.Voidborn ?? new VoidbornGambaConfig();
        var cleanVoidborn = new VoidbornGambaConfig
        {
            Enabled = vb.Enabled,
            RareUniques = CleanRule(vb.RareUniques, 0.05, 100.0),
            UniqueWeights = CleanMap(vb.UniqueWeights, StringComparer.OrdinalIgnoreCase, nameKey: false),
        };

        var sd = cfg.StackedDeck ?? new StackedDeckGambaConfig();
        var cleanStacked = new StackedDeckGambaConfig
        {
            Enabled = sd.Enabled,
            UseLootWeights = sd.UseLootWeights,
            RareCards = CleanRule(sd.RareCards, 100.0, 100000.0),
            CardWeights = CleanMap(sd.CardWeights, StringComparer.Ordinal, nameKey: false),
        };

        var vd = cfg.Valdo ?? new ValdoGambaConfig();
        int minMods = Math.Clamp(vd.MapModsMin, 1, 12);
        int maxMods = Math.Clamp(vd.MapModsMax, minMods, 12);
        double voidPct = double.IsFinite(vd.VoidMapChancePct)
            ? Math.Round(Math.Clamp(vd.VoidMapChancePct, 0.0, 100.0), 2)
            : ValdoGambaConfig.DefaultVoidMapChancePct;
        int foilOv = vd.FoilOverride is >= 7 and <= 12 ? vd.FoilOverride : 0;
        var cleanValdo = new ValdoGambaConfig
        {
            Enabled = vd.Enabled,
            UseLootWeights = vd.UseLootWeights,
            MapModsMin = minMods,
            MapModsMax = maxMods,
            VoidMapChancePct = voidPct,
            FoilOverride = foilOv,
            RareRewards = CleanRule(vd.RareRewards, ValdoGambaConfig.DefaultRareThreshold, 100.0),
            RewardWeights = CleanMap(vd.RewardWeights, StringComparer.OrdinalIgnoreCase, nameKey: false),
            MapModWeights = CleanMap(vd.MapModWeights, StringComparer.Ordinal, nameKey: false),
        };

        return new GambaBalanceConfig
        {
            PriceByCharacterLevel = cfg.PriceByCharacterLevel,
            Chance = cleanChance,
            Ancient = cleanAncient,
            Voidborn = cleanVoidborn,
            StackedDeck = cleanStacked,
            Valdo = cleanValdo,
        };
    }

    GambaBalanceConfig LoadGamba()
    {
        if (!File.Exists(GambaFilePath)) return new GambaBalanceConfig();
        try
        {
            var loaded = JsonSerializer.Deserialize<GambaBalanceConfig>(File.ReadAllText(GambaFilePath), JsonOptions);
            return NormalizeGamba(loaded);
        }
        catch (Exception ex)
        {
            _log($"failed to load {GambaFilePath}: {ex.Message}");
            return new GambaBalanceConfig();
        }
    }

    public void SetCosmeticsConfig(CosmeticsPetsConfig config)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeCosmetics(config);
            SaveJson(CosmeticsFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Cosmetics = cleaned });
            Interlocked.Increment(ref _version);
        }
        CosmeticsChanged?.Invoke();
    }

    public void ResetAllCosmetics()
    {
        lock (_saveLock)
        {
            var prev = Current;
            var fresh = new CosmeticsPetsConfig();
            SaveJson(CosmeticsFilePath, fresh);
            Volatile.Write(ref _snapshot, prev with { Cosmetics = fresh });
            Interlocked.Increment(ref _version);
        }
        CosmeticsChanged?.Invoke();
    }

    public static CosmeticsPetsConfig NormalizeCosmetics(CosmeticsPetsConfig? cfg)
    {
        cfg ??= new CosmeticsPetsConfig();
        bool isLegacy = cfg.SchemaVersion < CosmeticsPetsConfig.CurrentSchemaVersion;

        static double CleanFinite(double v, double fallback, double min, double max, int decimals = 2) =>
            Math.Round(Math.Clamp(double.IsFinite(v) ? v : fallback, min, max), decimals);

        static List<string> CleanStrings(IEnumerable<string>? src) =>
            (src ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        static Dictionary<string, string> CleanOverrideMap(Dictionary<string, string>? src)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (src is null) return result;
            foreach (var (rawKey, rawVal) in src)
            {
                if (string.IsNullOrWhiteSpace(rawKey)) continue;
                if (CosmeticTierUtil.TryParseOverrideValue(rawVal, out string norm))
                    result[rawKey.Trim()] = norm;
            }
            return result;
        }

        var d = cfg.Drops ?? new CosmeticDropsConfig();
        string dropMode = (d.Mode ?? "hybrid").Trim().ToLowerInvariant() switch
        {
            "target" or "box" or "hybrid" => d.Mode!.Trim().ToLowerInvariant(),
            _ => "hybrid",
        };
        var fpb = d.FirstPetBoost ?? new FirstPetBoostConfig();
        int decMin = Math.Clamp(d.DecorationsMin, 1, 127);
        int decMax = Math.Clamp(Math.Max(d.DecorationsMax, decMin), 1, 127);

        // Tier system normalization (T0..T6)
        var rawTs = d.TierSystem ?? new CosmeticTierSystemConfig();
        string rollMode = isLegacy
            ? "legacy"
            : string.Equals(rawTs.RollMode, "legacy", StringComparison.OrdinalIgnoreCase) ? "legacy" : "tiered";

        var defTierRules = CosmeticTierSystemConfig.DefaultTiers();
        var rawRules = rawTs.Tiers ?? [];
        var cleanTierRules = new List<CosmeticTierRule>(CosmeticTierUtil.TierCount);
        for (int i = 0; i < CosmeticTierUtil.TierCount; i++)
        {
            var srcRule = rawRules.FirstOrDefault(r => r is not null && r.Tier == i)
                ?? (i < rawRules.Count ? rawRules[i] : null)
                ?? defTierRules[i];
            int minVal = Math.Clamp(srcRule.MinValue, i == CosmeticTierUtil.MaxTier ? 1 : 0, 100_000);
            double weight = CleanFinite(srcRule.Weight, defTierRules[i].Weight, 0.0, 1_000_000.0, 2);
            cleanTierRules.Add(new CosmeticTierRule { Tier = i, MinValue = minVal, Weight = weight });
        }
        // Enforce monotonic non-increasing price thresholds from T0 (highest) down to T6 (lowest)
        for (int i = 1; i < cleanTierRules.Count; i++)
        {
            if (cleanTierRules[i].MinValue > cleanTierRules[i - 1].MinValue)
                cleanTierRules[i] = cleanTierRules[i] with { MinValue = cleanTierRules[i - 1].MinValue };
        }

        int fallbackTier = Math.Clamp(rawTs.PricelessFallbackTier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier);
        var defPriceless = CosmeticTierSystemConfig.DefaultPricelessTagTiers();
        var cleanPriceless = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        bool unknownExplicit = false;
        foreach (string gk in CosmeticTierUtil.PricelessGroupKeys)
        {
            string? rawVal = rawTs.PricelessTagTiers is not null && rawTs.PricelessTagTiers.TryGetValue(gk, out var v) ? v : null;
            if (CosmeticTierUtil.TryParseOverrideValue(rawVal, out string norm))
            {
                cleanPriceless[gk] = norm;
                if (gk == "unknown" && !string.Equals(norm, defPriceless["unknown"], StringComparison.OrdinalIgnoreCase))
                    unknownExplicit = true;
            }
            else
            {
                cleanPriceless[gk] = defPriceless[gk];
            }
        }
        if (unknownExplicit)
        {
            if (CosmeticTierUtil.TryParseTier(cleanPriceless["unknown"], out int unkTier))
                fallbackTier = unkTier;
        }
        else if (fallbackTier != 4)
        {
            cleanPriceless["unknown"] = CosmeticTierUtil.Label(fallbackTier);
        }

        var cleanTierSystem = new CosmeticTierSystemConfig
        {
            RollMode = rollMode,
            IntraTierPriceWeights = rawTs.IntraTierPriceWeights,
            IntraTierPriceStrength = CleanFinite(rawTs.IntraTierPriceStrength, 0.25, 0.0, 3.0, 2),
            Tiers = cleanTierRules,
            PricelessFallbackTier = fallbackTier,
            PricelessTagTiers = cleanPriceless,
            ShopTagOverrides = CleanOverrideMap(rawTs.ShopTagOverrides),
            KindOverrides = CleanOverrideMap(rawTs.KindOverrides),
            ItemOverrides = CleanOverrideMap(rawTs.ItemOverrides),
        };

        // Mystery Boxes config normalization
        var rawMb = d.MysteryBoxes ?? new MysteryBoxConfig();
        int mbMinTier = Math.Clamp(rawMb.RewardMinTier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier);
        int mbMaxTier = Math.Clamp(Math.Max(rawMb.RewardMaxTier, mbMinTier), mbMinTier, CosmeticTierUtil.MaxTier);
        var defMbWeights = MysteryBoxConfig.DefaultRewardTierWeights();
        var cleanMbWeights = new double[CosmeticTierUtil.TierCount];
        for (int i = 0; i < CosmeticTierUtil.TierCount; i++)
        {
            double w = rawMb.RewardTierWeights is not null && i < rawMb.RewardTierWeights.Length
                ? rawMb.RewardTierWeights[i]
                : defMbWeights[i];
            cleanMbWeights[i] = CleanFinite(w, defMbWeights[i], 0.0, 1_000_000.0, 2);
        }
        var cleanMb = new MysteryBoxConfig
        {
            DefaultBoxTier = Math.Clamp(rawMb.DefaultBoxTier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier),
            UberBoss = Math.Clamp(rawMb.UberBoss, 0, 1_000_000),
            Pinnacle = Math.Clamp(rawMb.Pinnacle, 0, 1_000_000),
            MapBoss = Math.Clamp(rawMb.MapBoss, 0, 1_000_000),
            Unique = Math.Clamp(rawMb.Unique, 0, 1_000_000),
            Rare = Math.Clamp(rawMb.Rare, 0, 1_000_000),
            Magic = Math.Clamp(rawMb.Magic, 0, 1_000_000),
            Normal = Math.Clamp(rawMb.Normal, 0, 1_000_000),
            Strongbox = Math.Clamp(rawMb.Strongbox, 0, 1_000_000),
            RewardMinTier = mbMinTier,
            RewardMaxTier = mbMaxTier,
            UseCustomTierWeights = rawMb.UseCustomTierWeights,
            RewardTierWeights = cleanMbWeights,
            PreventDuplicates = rawMb.PreventDuplicates,
            AllowPets = rawMb.AllowPets,
            AllowHideouts = rawMb.AllowHideouts,
        };

        var cleanDrops = new CosmeticDropsConfig
        {
            Enabled = d.Enabled,
            Mode = dropMode,
            ScaleWithIiq = d.ScaleWithIiq,
            TierSystem = cleanTierSystem,
            MysteryBoxes = cleanMb,
            TargetUberBoss = Math.Clamp(d.TargetUberBoss, 0, 1_000_000),
            TargetPinnacle = Math.Clamp(d.TargetPinnacle, 0, 1_000_000),
            TargetMapBoss = Math.Clamp(d.TargetMapBoss, 0, 1_000_000),
            TargetUnique = Math.Clamp(d.TargetUnique, 0, 1_000_000),
            TargetRare = Math.Clamp(d.TargetRare, 0, 1_000_000),
            TargetMagic = Math.Clamp(d.TargetMagic, 0, 1_000_000),
            TargetNormal = Math.Clamp(d.TargetNormal, 0, 1_000_000),
            TargetStrongbox = Math.Clamp(d.TargetStrongbox, 0, 1_000_000),
            LeagueMonsterMultiplier = CleanFinite(d.LeagueMonsterMultiplier, 3.0, 0.05, 50.0, 2),
            TargetOnlyNew = d.TargetOnlyNew,
            FallbackUnbuilt = d.FallbackUnbuilt,
            TilesetForOtherMaps = d.TilesetForOtherMaps,
            BoxUberBoss = Math.Clamp(d.BoxUberBoss, 0, 1_000_000),
            BoxPinnacle = Math.Clamp(d.BoxPinnacle, 0, 1_000_000),
            BoxMapBoss = Math.Clamp(d.BoxMapBoss, 0, 1_000_000),
            BoxUnique = Math.Clamp(d.BoxUnique, 0, 1_000_000),
            BoxRare = Math.Clamp(d.BoxRare, 0, 1_000_000),
            BoxMagic = Math.Clamp(d.BoxMagic, 0, 1_000_000),
            BoxNormal = Math.Clamp(d.BoxNormal, 0, 1_000_000),
            BoxStrongbox = Math.Clamp(d.BoxStrongbox, 0, 1_000_000),
            BoxOnlyNew = d.BoxOnlyNew,
            BoxIncludeHideouts = d.BoxIncludeHideouts,
            PriceWeights = d.PriceWeights,
            PriceStrength = CleanFinite(d.PriceStrength, 1.0, 0.0, 5.0, 2),
            FirstPetBoost = new FirstPetBoostConfig
            {
                Enabled = fpb.Enabled,
                TargetPetCount = Math.Clamp(fpb.TargetPetCount, 1, 20),
                BossChanceOneIn = Math.Clamp(fpb.BossChanceOneIn, 0, 100_000),
                RareChanceOneIn = Math.Clamp(fpb.RareChanceOneIn, 0, 100_000),
                StrongboxChanceOneIn = Math.Clamp(fpb.StrongboxChanceOneIn, 0, 100_000),
            },
            LockBoughtHideouts = d.LockBoughtHideouts,
            LockFoundHideouts = d.LockFoundHideouts,
            LockDecorations = d.LockDecorations,
            // Never auto-enable Mystery Boxes during legacy v1 -> v2 migration.
            AllowMysteryBoxes = isLegacy ? false : d.AllowMysteryBoxes,
            AllowUpgradeScrolls = d.AllowUpgradeScrolls,
            AllowShopConsumables = d.AllowShopConsumables,
            AllowFireworks = d.AllowFireworks,
            AllowExpiredPets = d.AllowExpiredPets,
            KeepShopGrants = d.KeepShopGrants,
            ConsumableWeight = CleanFinite(d.ConsumableWeight, 0.10, 0.0, 5.0, 2),
            PortraitWeight = CleanFinite(d.PortraitWeight, 0.15, 0.0, 5.0, 2),
            CopiesDefault = Math.Clamp(d.CopiesDefault, 1, 127),
            CopiesPet = Math.Clamp(d.CopiesPet, 1, 127),
            CopiesWeaponEffect = Math.Clamp(d.CopiesWeaponEffect, 1, 127),
            CopiesInvisible = Math.Clamp(d.CopiesInvisible, 1, 127),
            CopiesNonStackable = Math.Clamp(d.CopiesNonStackable, 1, 127),
            DecorationsMin = decMin,
            DecorationsMax = decMax,
            AlwaysOwned = CleanStrings(d.AlwaysOwned),
            AlwaysOwnedKinds = d.AlwaysOwnedKinds is null ? ["Account"] : CleanStrings(d.AlwaysOwnedKinds),
            NoticeChat = d.NoticeChat,
            NoticeInGame = d.NoticeInGame,
        };

        // Pets normalization & safe v1 (T0..T4) -> v2 (NoPet + T0..T6) migration
        var p = cfg.Pets ?? new PetAutoLootConfig();
        string progMode = string.Equals(p.ProgressionMode, "free", StringComparison.OrdinalIgnoreCase) ? "free" : "tiered";
        string pickupMode = string.Equals(p.PickupMode, "instant", StringComparison.OrdinalIgnoreCase) ? "instant" : "walk";
        string adFallback = string.Equals(p.AutoDepositFallback, "ground", StringComparison.OrdinalIgnoreCase) ? "ground" : "inventory";

        static PetAutoDepositProfile CleanAutoDeposit(PetAutoDepositProfile? src, int? tier, bool forceDisabled)
        {
            if (forceDisabled) return PetAutoDepositProfile.Disabled();
            if (src is null) return PetAutoDepositProfile.DefaultForTier(tier);
            return new PetAutoDepositProfile
            {
                Enabled = src.Enabled,
                Currency = src.Currency,
                Essences = src.Essences,
                DivinationCards = src.DivinationCards,
                Scarabs = src.Scarabs,
                Fragments = src.Fragments,
                Maps = src.Maps,
                Uniques = src.Uniques,
                Rares = src.Rares,
            };
        }

        static PetLootProfile CleanProfile(PetLootProfile? src, int? tier, PetLootProfile fallback, bool isNoPet = false)
        {
            src ??= fallback;
            int minPrice = tier is int t
                ? Math.Clamp(
                    src.MinPrice >= 0 ? src.MinPrice : PetAutoLootConfig.DefaultPetMinPrices[Math.Clamp(t, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier)],
                    t == CosmeticTierUtil.MaxTier ? 1 : 0,
                    100_000)
                : 0;
            return new PetLootProfile
            {
                Tier = tier,
                MinPrice = minPrice,
                Range = Math.Clamp(src.Range, 5, 120),
                SpeedMultiplier = CleanFinite(src.SpeedMultiplier, fallback.SpeedMultiplier, 0.25, 10.0, 2),
                AllowInstant = src.AllowInstant,
                Gold = src.Gold,
                BasicCurrency = src.BasicCurrency,
                Splinters = src.Splinters,
                Essences = src.Essences,
                DivinationCards = src.DivinationCards,
                Scarabs = src.Scarabs,
                Fragments = src.Fragments,
                SpecialCurrency = src.SpecialCurrency,
                Maps = src.Maps,
                Uniques = src.Uniques,
                RareJewels = src.RareJewels,
                AutoDeposit = CleanAutoDeposit(src.AutoDeposit, tier, forceDisabled: isNoPet),
            };
        }

        static PetLootProfile FromLegacy(PetTierConfig src, int? tier) => new()
        {
            Tier = tier,
            MinPrice = tier is int t ? PetAutoLootConfig.DefaultPetMinPrices[Math.Clamp(t, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier)] : 0,
            Range = Math.Clamp(src.Range, 5, 120),
            SpeedMultiplier = CleanFinite(src.SpeedMultiplier, 1.5, 0.25, 10.0, 2),
            AllowInstant = src.AllowInstant,
            Gold = src.Gold,
            BasicCurrency = src.BasicCurrency,
            Splinters = src.Splinters,
            Essences = src.Essences,
            DivinationCards = src.DivinationCards,
            Scarabs = src.Scarabs,
            Fragments = src.Fragments,
            SpecialCurrency = src.SpecialCurrency,
            Maps = src.Maps,
            Uniques = src.Uniques,
            RareJewels = src.RareJewels,
            AutoDeposit = tier.HasValue ? PetAutoDepositProfile.DefaultForTier(tier) : PetAutoDepositProfile.Disabled(),
        };

        static PetLootProfile InterpolateBetween(int tier, PetLootProfile higher, PetLootProfile lower, bool carryMidCaps) => new()
        {
            Tier = tier,
            MinPrice = PetAutoLootConfig.DefaultPetMinPrices[Math.Clamp(tier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier)],
            Range = Math.Clamp((higher.Range + lower.Range) / 2, 5, 120),
            SpeedMultiplier = Math.Round(Math.Clamp((higher.SpeedMultiplier + lower.SpeedMultiplier) / 2.0, 0.25, 10.0), 2),
            AllowInstant = lower.AllowInstant && higher.AllowInstant,
            Gold = lower.Gold || higher.Gold,
            BasicCurrency = lower.BasicCurrency || higher.BasicCurrency,
            Splinters = lower.Splinters || (carryMidCaps && tier == 5 && higher.Splinters),
            Essences = lower.Essences || (carryMidCaps && tier == 5 && higher.Essences),
            DivinationCards = lower.DivinationCards,
            Scarabs = lower.Scarabs || (carryMidCaps && tier == 3 && higher.Scarabs),
            Fragments = lower.Fragments || (carryMidCaps && tier == 3 && higher.Fragments),
            SpecialCurrency = lower.SpecialCurrency,
            Maps = lower.Maps,
            Uniques = lower.Uniques,
            RareJewels = lower.RareJewels,
            AutoDeposit = PetAutoDepositProfile.DefaultForTier(tier),
        };

        var defNoPet = PetAutoLootConfig.DefaultNoPet();
        var defFree = PetAutoLootConfig.DefaultFreeMode();
        var defProfiles = PetAutoLootConfig.DefaultProfiles();

        PetLootProfile cleanNoPet;
        List<PetLootProfile> cleanProfiles;

        if (isLegacy && p.Tiers is { Count: > 0 } legacyTiers)
        {
            var legDefs = PetAutoLootConfig.LegacyDefaultTiers();
            PetTierConfig PickLegacy(int oldIdx) =>
                legacyTiers.FirstOrDefault(x => x is not null && x.Tier == oldIdx)
                ?? (oldIdx < legacyTiers.Count && legacyTiers[oldIdx] is not null ? legacyTiers[oldIdx] : legDefs[oldIdx]);

            var old0 = PickLegacy(0); // old T0 (no pet) -> NoPet
            var old1 = PickLegacy(1); // old T1 (common) -> T6
            var old2 = PickLegacy(2); // old T2 (medium) -> T4
            var old3 = PickLegacy(3); // old T3 (rare)   -> T2
            var old4 = PickLegacy(4); // old T4 (uber)   -> T0

            cleanNoPet = CleanProfile(FromLegacy(old0, null), null, defNoPet, isNoPet: true);
            var t6 = CleanProfile(FromLegacy(old1, 6), 6, defProfiles[6]);
            var t4 = CleanProfile(FromLegacy(old2, 4), 4, defProfiles[4]);
            var t2 = CleanProfile(FromLegacy(old3, 2), 2, defProfiles[2]);
            var t0 = CleanProfile(FromLegacy(old4, 0), 0, defProfiles[0]);
            var t5 = CleanProfile(InterpolateBetween(5, t4, t6, carryMidCaps: true), 5, defProfiles[5]);
            var t3 = CleanProfile(InterpolateBetween(3, t2, t4, carryMidCaps: true), 3, defProfiles[3]);
            var t1 = CleanProfile(InterpolateBetween(1, t0, t2, carryMidCaps: false), 1, defProfiles[1]);
            cleanProfiles = [t0, t1, t2, t3, t4, t5, t6];
        }
        else
        {
            cleanNoPet = CleanProfile(p.NoPet, null, defNoPet, isNoPet: true);
            var rawProfiles = p.Profiles ?? [];
            cleanProfiles = new List<PetLootProfile>(CosmeticTierUtil.TierCount);
            for (int i = 0; i < CosmeticTierUtil.TierCount; i++)
            {
                var found = rawProfiles.FirstOrDefault(x => x is not null && x.Tier == i)
                    ?? (i < rawProfiles.Count ? rawProfiles[i] : null);
                cleanProfiles.Add(CleanProfile(found, i, defProfiles[i]));
            }
        }

        // Enforce monotonic non-increasing independent pet price thresholds from T0 (highest) down to T6 (lowest, >= 1)
        for (int i = 1; i < cleanProfiles.Count; i++)
        {
            if (cleanProfiles[i].MinPrice > cleanProfiles[i - 1].MinPrice)
                cleanProfiles[i] = cleanProfiles[i] with { MinPrice = cleanProfiles[i - 1].MinPrice };
        }
        if (cleanProfiles[CosmeticTierUtil.MaxTier].MinPrice < 1)
        {
            cleanProfiles[CosmeticTierUtil.MaxTier] = cleanProfiles[CosmeticTierUtil.MaxTier] with { MinPrice = 1 };
            for (int i = CosmeticTierUtil.MaxTier - 1; i >= 0; i--)
                if (cleanProfiles[i].MinPrice < cleanProfiles[i + 1].MinPrice)
                    cleanProfiles[i] = cleanProfiles[i] with { MinPrice = cleanProfiles[i + 1].MinPrice };
        }

        var cleanFree = CleanProfile(p.FreeMode, null, defFree, isNoPet: false);

        bool aura = p.NoPetAura ?? (cleanNoPet.AnyCategoryEnabled && (cleanNoPet.AllowInstant || pickupMode == "instant"));
        cleanNoPet = cleanNoPet with { AllowInstant = aura, BasicCurrency = cleanNoPet.BasicCurrency
            || p.NoPetAura == true && !cleanNoPet.AnyCategoryEnabled };

        var cleanPets = new PetAutoLootConfig
        {
            Enabled = p.Enabled,
            ProgressionMode = progMode,
            PickupMode = pickupMode,
            AllowPlayerInstantToggle = p.AllowPlayerInstantToggle,
            ParallelDualPets = p.ParallelDualPets,
            IgnoreScrollsByDefault = p.IgnoreScrollsByDefault,
            PickupDelaySeconds = CleanFinite(p.PickupDelaySeconds, 0, 0, 10, 2),
            ItemRules = PetAutoLootConfig.NormalizeRules(p.ItemRules),
            MapFilter = PetMapFilterConfig.Normalize(p.MapFilter),
            NoPetAura = aura,
            // Never auto-enable Auto-Deposit during legacy v1 -> v2 migration.
            AutoDepositEnabled = isLegacy ? false : p.AutoDepositEnabled,
            AutoDepositAllowInSsf = isLegacy ? false : p.AutoDepositAllowInSsf,
            AutoDepositRequirePlayerOptIn = isLegacy ? true : p.AutoDepositRequirePlayerOptIn,
            AutoDepositFallback = isLegacy ? "inventory" : adFallback,
            AutoDepositNormalTabFallback = isLegacy ? true : p.AutoDepositNormalTabFallback,
            ThematicBonusEnabled = p.ThematicBonusEnabled,
            ThematicRangeBonusPct = CleanFinite(p.ThematicRangeBonusPct, 25.0, 0, 200, 1),
            ThematicSpeedBonusPct = CleanFinite(p.ThematicSpeedBonusPct, 35.0, 0, 300, 1),
            NoPet = cleanNoPet,
            FreeMode = cleanFree,
            Profiles = cleanProfiles,
            Tiers = null,
        };

        return new CosmeticsPetsConfig
        {
            SchemaVersion = CosmeticsPetsConfig.CurrentSchemaVersion,
            Drops = cleanDrops,
            Pets = cleanPets,
            CharacterModel = CharacterModelConfig.Normalize(cfg.CharacterModel),
        };
    }

    CosmeticsPetsConfig LoadCosmetics()
    {
        if (!File.Exists(CosmeticsFilePath)) return new CosmeticsPetsConfig();
        try
        {
            var loaded = JsonSerializer.Deserialize<CosmeticsPetsConfig>(File.ReadAllText(CosmeticsFilePath), JsonOptions);
            return NormalizeCosmetics(loaded);
        }
        catch (Exception ex)
        {
            _log($"failed to load {CosmeticsFilePath}: {ex.Message}");
            return new CosmeticsPetsConfig();
        }
    }

    public void SetCraftingConfig(CraftingPoolsConfig config)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeCrafting(config);
            SaveJson(CraftingFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Crafting = cleaned });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) CraftingChanged?.Invoke();
    }

    public void ResetAllCrafting()
    {
        lock (_saveLock)
        {
            var prev = Current;
            var fresh = new CraftingPoolsConfig();
            SaveJson(CraftingFilePath, fresh);
            Volatile.Write(ref _snapshot, prev with { Crafting = fresh });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) CraftingChanged?.Invoke();
    }

    static List<UniqueStatRange> CleanStatRanges(List<UniqueStatRange>? list)
    {
        if (list is null || list.Count == 0) return [];
        return list
            .Where(r => r.Stat >= 0)
            .GroupBy(r => r.Stat)
            .Select(g => g.Last())
            .Select(r => new UniqueStatRange(r.Stat, Math.Min(r.Min, r.Max), Math.Max(r.Min, r.Max)))
            .OrderBy(r => r.Stat)
            .ToList();
    }

    static List<PoolModOverride> CleanPoolOverrides(List<PoolModOverride>? list)
    {
        var result = new List<PoolModOverride>();
        if (list is null) return result;
        var seen = new Dictionary<string, PoolModOverride>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in list)
        {
            if (item is null || string.IsNullOrWhiteSpace(item.ModId)) continue;
            int? w = item.Weight is int rawW ? Math.Clamp(rawW, 0, 1_000_000) : null;
            var ranges = CleanStatRanges(item.Ranges);
            var clean = new PoolModOverride { ModId = item.ModId.Trim(), Weight = w, Ranges = ranges };
            if (!clean.IsEmpty)
                seen[clean.ModId] = clean;
        }
        result.AddRange(seen.Values);
        return result;
    }

    static List<InjectedModRule> CleanInjectedMods(List<InjectedModRule>? list)
    {
        var result = new List<InjectedModRule>();
        if (list is null) return result;
        foreach (var r in list)
        {
            if (r is null || string.IsNullOrWhiteSpace(r.ModId)) continue;
            var cats = (r.TargetCategories ?? [])
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim().ToLowerInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (cats.Count == 0) cats.Add("jewel");
            result.Add(new InjectedModRule
            {
                ModId = r.ModId.Trim(),
                TargetCategories = cats,
                Weight = Math.Clamp(r.Weight, 0, 1_000_000),
                MinItemLevel = Math.Clamp(r.MinItemLevel, 1, 100),
                Ranges = CleanStatRanges(r.Ranges),
                Enabled = r.Enabled,
            });
        }
        return result;
    }

    internal static CraftingPoolsConfig NormalizeCrafting(CraftingPoolsConfig? cfg)
    {
        cfg ??= new CraftingPoolsConfig();
        var v = cfg.Vaal ?? new VaalCorruptionConfig();
        var eq = v.Equipment ?? new VaalEquipmentWeights();
        var jw = v.Jewels ?? new VaalJewelWeights();
        var gm = v.Gems ?? new VaalGemWeights();
        var dc = v.DoubleCorrupt ?? new DoubleCorruptWeights();

        var cleanVaal = new VaalCorruptionConfig
        {
            Enabled = v.Enabled,
            ApplyToCorruptedDrops = v.ApplyToCorruptedDrops,
            Equipment = new VaalEquipmentWeights
            {
                NoChange = ClampNum(eq.NoChange, 0, 10000, 2),
                WhiteSockets = ClampNum(eq.WhiteSockets, 0, 10000, 2),
                Implicit = ClampNum(eq.Implicit, 0, 10000, 2),
                BrickRare = ClampNum(eq.BrickRare, 0, 10000, 2),
            },
            Jewels = new VaalJewelWeights
            {
                NoChange = ClampNum(jw.NoChange, 0, 10000, 2),
                Implicit = ClampNum(jw.Implicit, 0, 10000, 2),
                BrickRare = ClampNum(jw.BrickRare, 0, 10000, 2),
                VaalUnique = ClampNum(jw.VaalUnique, 0, 10000, 2),
            },
            Gems = new VaalGemWeights
            {
                NoChange = ClampNum(gm.NoChange, 0, 10000, 2),
                LevelChange = ClampNum(gm.LevelChange, 0, 10000, 2),
                QualityChange = ClampNum(gm.QualityChange, 0, 10000, 2),
                VaalGem = ClampNum(gm.VaalGem, 0, 10000, 2),
                LevelUpChancePct = ClampPct(gm.LevelUpChancePct),
                QualityUpChancePct = ClampPct(gm.QualityUpChancePct),
                GuaranteeLevelPlusOne = gm.GuaranteeLevelPlusOne,
                GuaranteeQuality23 = gm.GuaranteeQuality23,
                GuaranteeVaalGem = gm.GuaranteeVaalGem,
            },
            DoubleCorrupt = new DoubleCorruptWeights
            {
                TwoImplicits = ClampNum(dc.TwoImplicits, 0, 10000, 2),
                AllWhiteSockets = ClampNum(dc.AllWhiteSockets, 0, 10000, 2),
                InfluencedRare = ClampNum(dc.InfluencedRare, 0, 10000, 2),
                Destroy = ClampNum(dc.Destroy, 0, 10000, 2),
            },
            PoolOverrides = CleanPoolOverrides(v.PoolOverrides),
            InjectedMods = CleanInjectedMods(v.InjectedMods),
        };

        var s = cfg.Synthesis ?? new SynthesisConfig();
        var src = s.Sources ?? new SynthesisSourceChances();
        string rerollCur = string.IsNullOrWhiteSpace(s.RerollCurrencyId)
            ? "Metadata/Items/Currency/CurrencyRerollRare"
            : s.RerollCurrencyId.Trim();

        var cleanSynth = new SynthesisConfig
        {
            Enabled = s.Enabled,
            MinAreaLevel = Math.Clamp(s.MinAreaLevel, 1, 100),
            Sources = new SynthesisSourceChances
            {
                NormalMobPct = ClampNum(src.NormalMobPct, 0, 100, 3),
                MagicMobPct = ClampNum(src.MagicMobPct, 0, 100, 3),
                RareMobPct = ClampNum(src.RareMobPct, 0, 100, 3),
                UniqueMobPct = ClampNum(src.UniqueMobPct, 0, 100, 3),
                MapBossPct = ClampNum(src.MapBossPct, 0, 100, 3),
                SynthesisBossPct = ClampNum(src.SynthesisBossPct, 0, 100, 3),
                ChestPct = ClampNum(src.ChestPct, 0, 100, 3),
                StrongboxPct = ClampNum(src.StrongboxPct, 0, 100, 3),
            },
            AllowOnUniques = s.AllowOnUniques,
            UniqueChancePct = ClampNum(s.UniqueChancePct, 0, 100, 3),
            Weight1Implicit = ClampNum(s.Weight1Implicit, 0, 10000, 2),
            Weight2Implicits = ClampNum(s.Weight2Implicits, 0, 10000, 2),
            Weight3Implicits = ClampNum(s.Weight3Implicits, 0, 10000, 2),
            KeepRegularAffixes = s.KeepRegularAffixes,
            AllowSynthRerollCommand = s.AllowSynthRerollCommand,
            RerollCurrencyId = rerollCur,
            RerollCurrencyCost = Math.Clamp(s.RerollCurrencyCost, 1, 1000),
            PoolOverrides = CleanPoolOverrides(s.PoolOverrides),
            InjectedMods = CleanInjectedMods(s.InjectedMods),
        };

        var p = cfg.Pools ?? new CraftPoolsConfig();
        var cleanPoolRules = new List<CraftPoolRule>();
        if (p.Rules is not null)
        {
            var seenRules = new Dictionary<string, CraftPoolRule>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in p.Rules)
            {
                if (r is null || string.IsNullOrWhiteSpace(r.ModId)) continue;
                var extraTags = (r.ExtraTagWeights ?? [])
                    .Where(tw => tw is not null && !string.IsNullOrWhiteSpace(tw.Tag))
                    .GroupBy(tw => tw.Tag.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.Last())
                    .Select(tw => new CraftTagWeight(tw.Tag.Trim().ToLowerInvariant(), Math.Clamp(tw.Weight, 0, 1_000_000)))
                    .ToList();
                var cleanRule = new CraftPoolRule
                {
                    ModId = r.ModId.Trim(),
                    RemoveFromPool = r.RemoveFromPool,
                    WeightMultiplier = ClampNum(r.WeightMultiplier, 0.0, 100.0, 3),
                    ExtraTagWeights = extraTags,
                    LevelOverride = r.LevelOverride is int lo ? Math.Clamp(lo, 1, 100) : null,
                    DomainOverride = r.DomainOverride is int dom ? Math.Clamp(dom, 0, 64) : null,
                    Ranges = CleanStatRanges(r.Ranges),
                };
                if (!cleanRule.IsEmpty)
                    seenRules[cleanRule.ModId] = cleanRule;
            }
            cleanPoolRules.AddRange(seenRules.Values);
        }
        var cleanPools = new CraftPoolsConfig
        {
            Enabled = p.Enabled,
            InfluenceWeightMultiplier = ClampNum(p.InfluenceWeightMultiplier, 0.0, 100.0, 3),
            DelveWeightMultiplier = ClampNum(p.DelveWeightMultiplier, 0.0, 100.0, 3),
            HighTierWeightMultiplier = ClampNum(p.HighTierWeightMultiplier, 0.0, 100.0, 3),
            HighTierMinLevel = Math.Clamp(p.HighTierMinLevel, 1, 100),
            Rules = cleanPoolRules,
        };

        var b = cfg.Bench ?? new BenchConfig();
        var cleanBench = new BenchConfig
        {
            Enabled = b.Enabled,
            UnlockAllRecipes = b.UnlockAllRecipes,
            RollMultiplier = ClampNum(b.RollMultiplier, 0.1, 10.0, 3),
            ModOverrides = CleanPoolOverrides(b.ModOverrides),
        };

        var ch = cfg.ClassicHarvest ?? new ClassicHarvestConfig();
        double chMult = double.IsFinite(ch.CostMultiplier)
            ? Math.Round(Math.Clamp(ch.CostMultiplier, 0.1, 10.0), 2)
            : 1.0;
        var cleanHarvest = ch with
        {
            CostMultiplier = chMult,
            Prices = ClassicHarvestPrices.Normalize(ch.Prices),
        };

        return new CraftingPoolsConfig
        {
            Vaal = cleanVaal,
            Synthesis = cleanSynth,
            Pools = cleanPools,
            Bench = cleanBench,
            ClassicHarvest = cleanHarvest,
        };
    }

    CraftingPoolsConfig LoadCrafting()
    {
        if (!File.Exists(CraftingFilePath)) return new CraftingPoolsConfig();
        try
        {
            var loaded = JsonSerializer.Deserialize<CraftingPoolsConfig>(File.ReadAllText(CraftingFilePath), JsonOptions);
            return NormalizeCrafting(loaded);
        }
        catch (Exception ex)
        {
            _log($"failed to load {CraftingFilePath}: {ex.Message}");
            return new CraftingPoolsConfig();
        }
    }

    static double ClampNum(double v, double min, double max, int decimals = 2) =>
        Math.Round(Math.Clamp(double.IsFinite(v) ? v : min, min, max), decimals);

    static IdolModOverride NormalizeIdolMod(IdolModOverride m)
    {
        var ranges = (m.Ranges ?? [])
            .Where(r => r.Stat >= 0)
            .GroupBy(r => r.Stat)
            .Select(g => g.Last())
            .Select(r => new UniqueStatRange(r.Stat, Math.Min(r.Min, r.Max), Math.Max(r.Min, r.Max)))
            .OrderBy(r => r.Stat)
            .ToList();
        return new IdolModOverride { Disabled = m.Disabled, Ranges = ranges };
    }

    internal static IdolBalanceConfig NormalizeIdols(IdolBalanceConfig? cfg)
    {
        cfg ??= new IdolBalanceConfig();
        var ms = cfg.MapScaling ?? new IdolMapScalingConfig();
        string mode = (ms.Mode ?? "mods").Trim().ToLowerInvariant() switch
        {
            "mods" or "size" or "cells" or "count" => ms.Mode!.Trim().ToLowerInvariant(),
            _ => "mods",
        };
        string extraStat = (ms.ExtraStat ?? "none").Trim().ToLowerInvariant() switch
        {
            "none" or "phys_dr" or "ele_res" or "crit" or "life_as_es" => ms.ExtraStat!.Trim().ToLowerInvariant(),
            _ => "none",
        };

        var cleanMap = new IdolMapScalingConfig
        {
            Enabled = ms.Enabled,
            Mode = mode,
            FreeThreshold = ClampNum(ms.FreeThreshold, 0, 200),
            Exponent = ClampNum(ms.Exponent, 0.25, 2.5, 2),
            BaseLifePct = ClampNum(ms.BaseLifePct, 0, 2000),
            BaseDamagePct = ClampNum(ms.BaseDamagePct, 0, 1000),
            BaseSpeedPct = ClampNum(ms.BaseSpeedPct, 0, 500),
            BaseExtraValue = ClampNum(ms.BaseExtraValue, 0, 500),
            PerUnitLifePct = ClampNum(ms.PerUnitLifePct, 0, 500),
            PerUnitDamagePct = ClampNum(ms.PerUnitDamagePct, 0, 200),
            PerUnitSpeedPct = ClampNum(ms.PerUnitSpeedPct, 0, 100),
            PerUnitExtraValue = ClampNum(ms.PerUnitExtraValue, 0, 100),
            ExtraStat = extraStat,
            UniqueModWeight = ClampNum(ms.UniqueModWeight, 0, 20),
            Weight1x1 = ClampNum(ms.Weight1x1, 0, 20),
            Weight2Cell = ClampNum(ms.Weight2Cell, 0, 20),
            Weight3Cell = ClampNum(ms.Weight3Cell, 0, 20),
            Weight2x2 = ClampNum(ms.Weight2x2, 0, 20),
            UniqueSizeBonus = ClampNum(ms.UniqueSizeBonus, 0, 20),
        };

        var cleanMods = new Dictionary<string, IdolModOverride>(StringComparer.OrdinalIgnoreCase);
        if (cfg.ModsById is not null)
        {
            foreach (var (k, v) in cfg.ModsById)
            {
                if (string.IsNullOrWhiteSpace(k) || v is null) continue;
                var nm = NormalizeIdolMod(v);
                if (!nm.IsEmpty) cleanMods[k.Trim()] = nm;
            }
        }

        return new IdolBalanceConfig
        {
            Enabled = cfg.Enabled,
            EnableAtlasTree = cfg.EnableAtlasTree,
            DropRate = ClampNum(cfg.DropRate, 0.0, 100.0, 3),
            UniqueDropChance = ClampNum(cfg.UniqueDropChance, 0.0, 1.0, 4),
            FaustusGambleEnabled = cfg.FaustusGambleEnabled,
            MinDropAreaLevel = Math.Clamp(cfg.MinDropAreaLevel, 1, 100),
            DropOnlyInNightmareMaps = cfg.DropOnlyInNightmareMaps,
            EnableUniqueIdols = cfg.EnableUniqueIdols,
            GlobalRollScalePct = ClampNum(cfg.GlobalRollScalePct, 1, 500, 1),
            MapScaling = cleanMap,
            ModsById = cleanMods,
        };
    }

    IdolBalanceConfig LoadIdols()
    {
        if (!File.Exists(IdolsFilePath)) return new IdolBalanceConfig();
        try
        {
            var loaded = JsonSerializer.Deserialize<IdolBalanceConfig>(File.ReadAllText(IdolsFilePath), JsonOptions);
            return NormalizeIdols(loaded);
        }
        catch (Exception ex)
        {
            _log($"failed to load {IdolsFilePath}: {ex.Message}");
            return new IdolBalanceConfig();
        }
    }

    static double ClampPct(double v) => Math.Round(Math.Clamp(double.IsFinite(v) ? v : 0.0, 0.0, 100.0), 2);

    internal static GemOverride Normalize(GemOverride e)
    {
        static double Finite(double v, double lo, double hi) =>
            double.IsFinite(v) ? Math.Clamp(v, lo, hi) : 0.0;

        var stats = new Dictionary<string, int>(StringComparer.Ordinal);
        if (e.StatOverrides is not null)
            foreach (var (k, v) in e.StatOverrides)
                if (!string.IsNullOrWhiteSpace(k))
                    stats[k.Trim()] = v;

        var removedStats = new List<string>();
        if (e.RemovedStats is { Count: > 0 })
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string raw in e.RemovedStats)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string key = raw.Trim();
                if (stats.ContainsKey(key)) continue;
                if (seen.Add(key)) removedStats.Add(key);
            }
            removedStats.Sort(StringComparer.Ordinal);
        }

        var qualityOverrides = new Dictionary<string, int>(StringComparer.Ordinal);
        if (e.QualityOverrides is not null)
            foreach (var (k, v) in e.QualityOverrides)
                if (!string.IsNullOrWhiteSpace(k))
                    qualityOverrides[k.Trim()] = Math.Clamp(v, -1_000_000, 1_000_000);

        var removedQuality = new List<string>();
        if (e.RemovedQualityStats is { Count: > 0 })
        {
            var seenQ = new HashSet<string>(StringComparer.Ordinal);
            foreach (string raw in e.RemovedQualityStats)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string key = raw.Trim();
                if (qualityOverrides.ContainsKey(key)) continue;
                if (seenQ.Add(key)) removedQuality.Add(key);
            }
            removedQuality.Sort(StringComparer.Ordinal);
        }

        return new GemOverride
        {
            DamagePct = Finite(e.DamagePct, -95, 1000),
            DamagePerLevelPct = Finite(e.DamagePerLevelPct, -50, 100),
            SpeedPct = Finite(e.SpeedPct, -90, 500),
            FlatRadius = Math.Clamp(e.FlatRadius, -50, 200),
            AoePct = Finite(e.AoePct, -90, 1000),
            EffectStrengthPct = Finite(e.EffectStrengthPct, -90, 500),
            BonusLevel = Math.Clamp(e.BonusLevel, -10, 20),
            BonusQuality = Math.Clamp(e.BonusQuality, -100, 200),
            QualityEffectPct = Finite(e.QualityEffectPct, -100, 500),
            CostMultiplierPct = e.CostMultiplierPct is int cm ? Math.Clamp(cm, 0, 500) : null,
            ManaCostPct = Finite(e.ManaCostPct, -100, 500),
            CooldownMs = e.CooldownMs is int cd ? Math.Clamp(cd, 1, 60_000) : null,
            CooldownSpeedPct = Finite(e.CooldownSpeedPct, -90, 1000),
            CastTimeMs = e.CastTimeMs is int ct ? Math.Clamp(ct, 50, 10_000) : null,
            BaseCritBonusPct = Finite(e.BaseCritBonusPct, -20, 100),
            StatOverrides = stats,
            RemovedStats = removedStats,
            QualityOverrides = qualityOverrides,
            RemovedQualityStats = removedQuality,
        };
    }

    static UniqueOverride NormalizeUnique(UniqueOverride u)
    {
        int? reqLvl = u.RequiredLevel is int lvl ? Math.Clamp(lvl, 1, 100) : null;
        var disImp = (u.DisabledImplicits ?? []).Where(i => i >= 0).Distinct().OrderBy(i => i).ToList();
        var disExp = (u.DisabledExplicits ?? []).Where(i => i >= 0).Distinct().OrderBy(i => i).ToList();
        var impRanges = (u.ImplicitRanges ?? [])
            .Where(r => r.ModIndex >= 0 && r.Stat >= 0)
            .GroupBy(r => (r.ModIndex, r.Stat))
            .Select(g => g.Last())
            .Select(r => new UniqueModRangeOverride(r.ModIndex, r.Stat, Math.Min(r.Min, r.Max), Math.Max(r.Min, r.Max)))
            .OrderBy(r => r.ModIndex).ThenBy(r => r.Stat)
            .ToList();
        var expRanges = (u.ExplicitRanges ?? [])
            .Where(r => r.ModIndex >= 0 && r.Stat >= 0)
            .GroupBy(r => (r.ModIndex, r.Stat))
            .Select(g => g.Last())
            .Select(r => new UniqueModRangeOverride(r.ModIndex, r.Stat, Math.Min(r.Min, r.Max), Math.Max(r.Min, r.Max)))
            .OrderBy(r => r.ModIndex).ThenBy(r => r.Stat)
            .ToList();

        static List<UniqueAddedMod> CleanAdded(List<UniqueAddedMod>? list)
        {
            var res = new List<UniqueAddedMod>();
            if (list is null) return res;
            foreach (var m in list)
            {
                if (string.IsNullOrWhiteSpace(m.ModId)) continue;
                var ranges = (m.Ranges ?? [])
                    .Where(r => r.Stat >= 0)
                    .GroupBy(r => r.Stat)
                    .Select(g => g.Last())
                    .Select(r => new UniqueStatRange(r.Stat, Math.Min(r.Min, r.Max), Math.Max(r.Min, r.Max)))
                    .OrderBy(r => r.Stat)
                    .ToList();
                res.Add(new UniqueAddedMod(m.ModId.Trim(), ranges));
            }
            return res;
        }

        return new UniqueOverride
        {
            RequiredLevel = reqLvl,
            DisabledImplicits = disImp,
            DisabledExplicits = disExp,
            ImplicitRanges = impRanges,
            ExplicitRanges = expRanges,
            AddedImplicits = CleanAdded(u.AddedImplicits),
            AddedExplicits = CleanAdded(u.AddedExplicits),
        };
    }

    Dictionary<string, UniqueOverride> LoadUniques()
    {
        var result = new Dictionary<string, UniqueOverride>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(UniquesFilePath)) return result;
        try
        {
            var loaded = JsonSerializer.Deserialize<Dictionary<string, UniqueOverride>>(File.ReadAllText(UniquesFilePath), JsonOptions);
            if (loaded is not null)
                foreach (var (k, v) in loaded)
                    if (!string.IsNullOrWhiteSpace(k) && v is not null)
                    {
                        var norm = NormalizeUnique(v);
                        if (!norm.IsEmpty) result[k] = norm;
                    }
        }
        catch (Exception ex)
        {
            _log($"failed to load {UniquesFilePath}: {ex.Message}");
        }
        return result;
    }

    Dictionary<string, GemOverride> LoadGems()
    {
        var result = new Dictionary<string, GemOverride>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(GemsFilePath)) return result;
        try
        {
            var loaded = JsonSerializer.Deserialize<Dictionary<string, GemOverride>>(File.ReadAllText(GemsFilePath), JsonOptions);
            if (loaded is not null)
                foreach (var (k, v) in loaded)
                    if (!string.IsNullOrWhiteSpace(k) && v is not null && !v.IsEmpty)
                        result[k] = Normalize(v);
        }
        catch (Exception ex)
        {
            _log($"failed to load {GemsFilePath}: {ex.Message}");
        }
        return result;
    }

    AwakenedDropConfig LoadAwakened()
    {
        var config = new AwakenedDropConfig();
        if (File.Exists(AwakenedFilePath))
        {
            try
            {
                var json = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(AwakenedFilePath), JsonOptions);
                config = NormalizeAwakened(json.Deserialize<AwakenedDropConfig>(JsonOptions) ?? new());
                if (json.ValueKind == JsonValueKind.Object &&
                    json.EnumerateObject().Any(p => p.Name.Equals("dropsEnabled", StringComparison.OrdinalIgnoreCase)))
                    return config;
            }
            catch (Exception ex)
            {
                _log($"failed to load {AwakenedFilePath}: {ex.Message}");
            }
        }

        // Respect an explicit legacy choice until the editor saves its own switch.
        var legacy = Path.Combine("data", "mods", "balance-studio.json");
        if (!File.Exists(legacy)) return config;
        try
        {
            var json = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(legacy), JsonOptions);
            if (json.ValueKind == JsonValueKind.Object)
                foreach (var p in json.EnumerateObject())
                    if (p.Name.Equals("awakenedDropsEnabled", StringComparison.OrdinalIgnoreCase)
                        && p.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                        return config with { DropsEnabled = p.Value.GetBoolean() };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"failed to read legacy Awakened setting: {ex.Message}");
        }
        return config;
    }

    public void SetLeaguesConfig(LeagueMechanicsConfig config)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeLeagues(config);
            SaveJson(LeaguesFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Leagues = cleaned });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) LeaguesChanged?.Invoke();
    }

    public void ResetAllLeagues()
    {
        lock (_saveLock)
        {
            var prev = Current;
            var fresh = new LeagueMechanicsConfig();
            SaveJson(LeaguesFilePath, fresh);
            Volatile.Write(ref _snapshot, prev with { Leagues = fresh });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) LeaguesChanged?.Invoke();
    }

    internal static LeagueMechanicsConfig NormalizeLeagues(LeagueMechanicsConfig? cfg)
    {
        cfg ??= new LeagueMechanicsConfig();
        var cleanVals = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        double legacyRitualPlayer = 0;
        if (cfg.Values is not null)
        {
            foreach (var (k, raw) in cfg.Values)
            {
                if (string.IsNullOrWhiteSpace(k) || !double.IsFinite(raw)) continue;
                string key = k.Trim();
                // Migrate removed ritual_tribute_player into unified ritual_tribute_map.
                if (key.Equals("ritual_tribute_player", StringComparison.OrdinalIgnoreCase))
                {
                    if (raw > 0) legacyRitualPlayer += raw;
                    continue;
                }
                // Removed dead keys (dw_resource, dw_lanterns) are safely skipped by ByKey lookup.
                if (!LeagueStatCatalog.ByKey.TryGetValue(key, out var desc)) continue;
                double val = desc.ControlType == "toggle"
                    ? (raw >= 0.5 ? 1.0 : 0.0)
                    : Math.Round(Math.Clamp(raw, desc.Min, desc.Max), 3);
                if (!LeagueStatCatalog.IsDefault(desc, val))
                    cleanVals[desc.Key] = val;
            }
        }

        if (legacyRitualPlayer > 0 && LeagueStatCatalog.ByKey.TryGetValue("ritual_tribute_map", out var ritualDesc))
        {
            double merged = Math.Round(Math.Clamp(
                cleanVals.GetValueOrDefault("ritual_tribute_map") + legacyRitualPlayer,
                ritualDesc.Min, ritualDesc.Max), 3);
            if (!LeagueStatCatalog.IsDefault(ritualDesc, merged))
                cleanVals["ritual_tribute_map"] = merged;
        }

        // Keep delve_reward_min_items <= delve_reward_max_items when both are set (> 0).
        if (cleanVals.TryGetValue("sys_delve_min_items", out double dMin) && dMin > 0
            && cleanVals.TryGetValue("sys_delve_max_items", out double dMax) && dMax > 0
            && dMin > dMax)
        {
            cleanVals["sys_delve_max_items"] = dMin;
        }

        // Enforce min <= max across all 4 Deepwater min/max pairs (comparing against effective defaults).
        foreach (var (minKey, maxKey) in LeagueStatCatalog.DeepwaterMinMaxPairs)
        {
            if (!LeagueStatCatalog.ByKey.TryGetValue(minKey, out var minDesc)
                || !LeagueStatCatalog.ByKey.TryGetValue(maxKey, out var maxDesc))
                continue;
            double effMin = cleanVals.TryGetValue(minKey, out double vMin) ? vMin : minDesc.DefaultValue;
            double effMax = cleanVals.TryGetValue(maxKey, out double vMax) ? vMax : maxDesc.DefaultValue;
            if (effMin > effMax)
            {
                double fixedMax = Math.Round(Math.Clamp(effMin, maxDesc.Min, maxDesc.Max), 3);
                if (LeagueStatCatalog.IsDefault(maxDesc, fixedMax))
                    cleanVals.Remove(maxKey);
                else
                    cleanVals[maxKey] = fixedMax;
            }
        }

        // Guard weighted Deepwater pools against all-zero total sums (which would break core weighted picks).
        static void GuardPositiveWeightSum(Dictionary<string, double> vals, string[] keys)
        {
            double sum = 0;
            bool anyOverridden = false;
            foreach (string key in keys)
            {
                if (!LeagueStatCatalog.ByKey.TryGetValue(key, out var d)) continue;
                if (vals.TryGetValue(key, out double v))
                {
                    anyOverridden = true;
                    sum += Math.Max(0, v);
                }
                else
                {
                    sum += Math.Max(0, d.DefaultValue);
                }
            }
            if (anyOverridden && sum <= 0)
            {
                foreach (string key in keys)
                    vals.Remove(key);
            }
        }

        GuardPositiveWeightSum(cleanVals, LeagueStatCatalog.DeepwaterSulphurShareKeys);
        GuardPositiveWeightSum(cleanVals, LeagueStatCatalog.DeepwaterBottleWeightKeys);

        var cleanCustom = new List<CustomMapStatEntry>();
        var seenStatIds = new HashSet<uint>();
        if (cfg.CustomMapStats is not null)
        {
            foreach (var item in cfg.CustomMapStats)
            {
                if (item is null || item.Value == 0) continue;
                uint statId = item.StatId;
                string statKey = (item.StatKey ?? "").Trim();
                if (statId == 0 && statKey.Length > 0 && Program.Stats.Key(statKey) is uint resolved)
                    statId = resolved;
                if (statId == 0 || !StatCatalog.IsClientId(statId)) continue;
                if (statKey.Length == 0)
                    statKey = Program.Stats.Name(statId);
                if (!seenStatIds.Add(statId)) continue;
                int clampedVal = Math.Clamp(item.Value, -100_000, 100_000);
                cleanCustom.Add(new CustomMapStatEntry
                {
                    StatId = statId,
                    StatKey = statKey,
                    Value = clampedVal,
                    Comment = (item.Comment ?? "").Trim(),
                });
            }
        }

        return new LeagueMechanicsConfig
        {
            Enabled = cfg.Enabled,
            ApplyToNonAtlasMaps = cfg.ApplyToNonAtlasMaps,
            Values = cleanVals,
            CustomMapStats = cleanCustom,
            Wombgifts = WombgiftDropConfig.Normalize(cfg.Wombgifts),
        };
    }

    LeagueMechanicsConfig LoadLeagues()
    {
        if (!File.Exists(LeaguesFilePath)) return new LeagueMechanicsConfig();
        try
        {
            var loaded = JsonSerializer.Deserialize<LeagueMechanicsConfig>(File.ReadAllText(LeaguesFilePath), JsonOptions);
            return NormalizeLeagues(loaded);
        }
        catch (Exception ex)
        {
            _log($"failed to load {LeaguesFilePath}: {ex.Message}");
            return new LeagueMechanicsConfig();
        }
    }

    // Both editors share the legacy file. Merge inside the save lock, never against a stale browser snapshot.
    public void SetDifficultyConfig(DifficultyCampaignConfig cfg, string scope = "all")
    {
        lock (_saveLock)
        {
            var prev = Current;
            var next = scope switch
            {
                "difficulty" => prev.Difficulty with { Monsters = cfg.Monsters },
                "campaign" => prev.Difficulty with { Campaign = cfg.Campaign, Paragon = cfg.Paragon },
                "all" => cfg,
                _ => throw new ArgumentException("Unknown difficulty section.", nameof(scope)),
            };
            var cleaned = NormalizeDifficulty(next);
            if (_pending == null && scope != "difficulty") RequireTreeBudget(prev.EffectiveTreeMultipliers, cleaned);
            SaveJson(DifficultyFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Difficulty = cleaned });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) DifficultyChanged?.Invoke();
    }

    internal event Action? AfflictionChanged;
    public void UpdateAffliction(AfflictionConfig cleaned)
    {
        lock (_saveLock)
        {
            var prev = Current;
            if (!cleaned.InRange) throw new ArgumentOutOfRangeException(nameof(cleaned));
            SaveJson(AfflictionFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Affliction = cleaned });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) AfflictionChanged?.Invoke();
    }

    AfflictionConfig LoadAffliction()
    {
        if (!File.Exists(AfflictionFilePath)) return new();
        try
        {
            return JsonSerializer.Deserialize<AfflictionConfig>(File.ReadAllText(AfflictionFilePath), JsonOptions) is { InRange: true } cfg ? cfg : new();
        }
        catch (Exception ex)
        {
            _log($"failed to load {AfflictionFilePath}: {ex.Message}");
            return new();
        }
    }

    public void UpdateFastCampaign(Func<FastCampaignConfig, FastCampaignConfig> update)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = update(prev.FastCampaign).Normalized();
            SaveJson(FastCampaignFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { FastCampaign = cleaned });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) FastCampaignChanged?.Invoke();
    }

    FastCampaignConfig LoadFastCampaign()
    {
        if (!File.Exists(FastCampaignFilePath)) return new();
        try
        {
            return JsonSerializer.Deserialize<FastCampaignConfig>(File.ReadAllText(FastCampaignFilePath), JsonOptions)?.Normalized() ?? new();
        }
        catch (Exception ex)
        {
            _log($"failed to load {FastCampaignFilePath}: {ex.Message}");
            return new();
        }
    }

    internal static DifficultyCampaignConfig NormalizeDifficulty(DifficultyCampaignConfig? cfg)
    {
        if (cfg is null) return new DifficultyCampaignConfig();

        var mIn = cfg.Monsters ?? new MonsterDifficultyConfig();
        var cleanProfiles = new Dictionary<string, MonsterCategoryProfile>(StringComparer.OrdinalIgnoreCase);
        foreach (var catKey in MonsterDifficultyConfig.CategoryKeys)
        {
            var p = mIn.Profiles is not null && mIn.Profiles.TryGetValue(catKey, out var found) && found is not null
                ? found
                : new MonsterCategoryProfile();
            var normP = new MonsterCategoryProfile
            {
                HpPct = Math.Round(Math.Clamp(double.IsFinite(p.HpPct) ? p.HpPct : 100.0, 10.0, 2000.0), 1),
                DamagePct = Math.Round(Math.Clamp(double.IsFinite(p.DamagePct) ? p.DamagePct : 100.0, 10.0, 1000.0), 1),
                AttackCastSpeedPct = Math.Clamp(p.AttackCastSpeedPct, -60, 150),
                MoveSpeedPct = Math.Clamp(p.MoveSpeedPct, -60, 150),
                AllEleResPct = Math.Clamp(p.AllEleResPct, -100, 75),
                ChaosResPct = Math.Clamp(p.ChaosResPct, -100, 75),
                CritChancePct = Math.Clamp(p.CritChancePct, 0, 500),
                CritMultiPct = Math.Clamp(p.CritMultiPct, 0, 300),
            };
            if (!normP.IsDefault)
                cleanProfiles[catKey] = normP;
        }

        var dIn = mIn.Density ?? new MonsterDensityConfig();
        static double? ClampOptPct(double? v, double min = 0.0, double max = 100.0) =>
            v is double d && double.IsFinite(d) ? Math.Round(Math.Clamp(d, min, max), 2) : null;

        var cleanDensity = new MonsterDensityConfig
        {
            MapMagicExtraMods = Math.Clamp(dIn.MapMagicExtraMods, 0, 3),
            MapRareExtraMods = Math.Clamp(dIn.MapRareExtraMods, 0, 4),
            MapPackSizePlusPct = Math.Clamp(dIn.MapPackSizePlusPct, -50, 200),
            MapExtraNormalPacks = Math.Clamp(dIn.MapExtraNormalPacks, 0, 30),
            MapExtraMagicPacks = Math.Clamp(dIn.MapExtraMagicPacks, 0, 30),
            MapExtraRarePacks = Math.Clamp(dIn.MapExtraRarePacks, 0, 30),
            PackDensityMultiplier = Math.Round(Math.Clamp(double.IsFinite(dIn.PackDensityMultiplier) ? dIn.PackDensityMultiplier : 1.0, 0.2, 5.0), 2),
            PackSizeMultiplier = Math.Round(Math.Clamp(double.IsFinite(dIn.PackSizeMultiplier) ? dIn.PackSizeMultiplier : 1.0, 0.2, 5.0), 2),
            CampaignMagicPackChancePct = ClampOptPct(dIn.CampaignMagicPackChancePct),
            CampaignRarePackChancePct = ClampOptPct(dIn.CampaignRarePackChancePct),
            MapMagicPackChancePct = ClampOptPct(dIn.MapMagicPackChancePct),
            MapRarePackChancePct = ClampOptPct(dIn.MapRarePackChancePct),
        };

        var plIn = mIn.PrivateLeague;
        bool migrateLegacyPl = plIn is { Enabled: true } && plIn.HasAnyEffect;

        double rawGlobalHp = double.IsFinite(mIn.GlobalHpMultiplier) ? mIn.GlobalHpMultiplier : 1.0;
        double rawGlobalDmg = double.IsFinite(mIn.GlobalDamageMultiplier) ? mIn.GlobalDamageMultiplier : 1.0;
        int rawGlobalSpeed = mIn.GlobalSpeedPct;
        int rawGlobalCritC = mIn.GlobalCritChancePct;
        int rawGlobalCritM = mIn.GlobalCritMultiPct;
        int rawExtraFire = mIn.PhysAsExtraFirePct;
        int rawExtraCold = mIn.PhysAsExtraColdPct;
        int rawExtraLight = mIn.PhysAsExtraLightningPct;
        int rawExtraChaos = mIn.PhysAsExtraChaosPct;
        int rawMapProj = mIn.MapExtraProjectiles;
        bool showOverlay = mIn.ShowInMapOverlay;
        var ppIn = mIn.PlayerPenalties ?? new PlayerPenaltyConfig();
        int rawElePen = ppIn.AllEleResPenaltyPct;
        int rawChaosPen = ppIn.ChaosResPenaltyPct;
        int rawDmgTaken = ppIn.DamageTakenPlusPct;
        int rawRecMinus = ppIn.RecoveryRateMinusPct;

        // One-time lossless migration from legacy PrivateLeague block (without double-counting).
        if (migrateLegacyPl && plIn is not null)
        {
            if (plIn.MonsterHpPlusPct > 0)
                rawGlobalHp *= 1.0 + Math.Clamp(plIn.MonsterHpPlusPct, 0, 300) / 100.0;
            if (plIn.MonsterDamagePlusPct > 0)
                rawGlobalDmg *= 1.0 + Math.Clamp(plIn.MonsterDamagePlusPct, 0, 200) / 100.0;
            rawGlobalSpeed += Math.Clamp(plIn.MonsterSpeedPlusPct, 0, 100);
            rawGlobalCritC += Math.Clamp(plIn.MonsterCritChancePct, 0, 400);
            rawGlobalCritM += Math.Clamp(plIn.MonsterCritMultiPct, 0, 150);
            if (rawExtraFire == 0) rawExtraFire = plIn.PhysAsExtraFirePct;
            if (rawExtraCold == 0) rawExtraCold = plIn.PhysAsExtraColdPct;
            if (rawExtraLight == 0) rawExtraLight = plIn.PhysAsExtraLightningPct;
            if (rawExtraChaos == 0) rawExtraChaos = plIn.PhysAsExtraChaosPct;
            if (rawMapProj == 0) rawMapProj = plIn.MapExtraProjectiles;
            if (rawElePen == 0) rawElePen = plIn.PlayerAllEleResPenaltyPct;
            if (rawChaosPen == 0) rawChaosPen = plIn.PlayerChaosResPenaltyPct;
            if (rawDmgTaken == 0) rawDmgTaken = plIn.PlayerDamageTakenPlusPct;
            if (rawRecMinus == 0) rawRecMinus = plIn.PlayerRecoveryRateMinusPct;
            if (!plIn.ShowInMapOverlay) showOverlay = false;
        }

        var cleanPenalties = new PlayerPenaltyConfig
        {
            AllEleResPenaltyPct = Math.Clamp(rawElePen, 0, 60),
            ChaosResPenaltyPct = Math.Clamp(rawChaosPen, 0, 60),
            DamageTakenPlusPct = Math.Clamp(rawDmgTaken, 0, 100),
            RecoveryRateMinusPct = Math.Clamp(rawRecMinus, 0, 80),
        };

        var cleanAreaRules = new List<AreaLevelDifficultyRule>();
        var seenRuleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (mIn.AreaLevelRules is { Count: > 0 })
        {
            int idx = 1;
            foreach (var r in mIn.AreaLevelRules)
            {
                if (r is null) continue;
                int minL = Math.Clamp(r.MinLevel, 1, 100);
                int maxL = Math.Clamp(r.MaxLevel, 1, 100);
                if (minL > maxL) (minL, maxL) = (maxL, minL);
                string rid = (r.Id ?? "").Trim();
                if (rid.Length == 0) rid = $"lvl_{minL}_{maxL}_{idx}";
                while (!seenRuleIds.Add(rid)) rid = $"lvl_{minL}_{maxL}_{++idx}";
                idx++;
                string label = (r.Label ?? "").Trim();
                if (label.Length > 80) label = label[..80];

                cleanAreaRules.Add(new AreaLevelDifficultyRule
                {
                    Id = rid,
                    Label = label,
                    MinLevel = minL,
                    MaxLevel = maxL,
                    HpPct = Math.Round(Math.Clamp(double.IsFinite(r.HpPct) ? r.HpPct : 100.0, 10.0, 2000.0), 1),
                    DamagePct = Math.Round(Math.Clamp(double.IsFinite(r.DamagePct) ? r.DamagePct : 100.0, 10.0, 1000.0), 1),
                    SpeedPct = Math.Clamp(r.SpeedPct, -60, 150),
                    AllEleResPct = Math.Clamp(r.AllEleResPct, -100, 75),
                    ChaosResPct = Math.Clamp(r.ChaosResPct, -100, 75),
                    CritChancePct = Math.Clamp(r.CritChancePct, 0, 500),
                    CritMultiPct = Math.Clamp(r.CritMultiPct, 0, 300),
                });
                if (cleanAreaRules.Count >= 32) break;
            }
        }

        var cleanBosses = new Dictionary<string, BossDifficultyOverride>(StringComparer.OrdinalIgnoreCase);
        if (mIn.BossOverrides is { Count: > 0 })
        {
            foreach (var (rawKey, b) in mIn.BossOverrides)
            {
                if (string.IsNullOrWhiteSpace(rawKey) || b is null) continue;
                string key = rawKey.Trim();
                if (key.Length > 200) continue;
                string mode = string.Equals(b.Mode, BossDifficultyOverride.ModeReplaceCategory, StringComparison.OrdinalIgnoreCase)
                    ? BossDifficultyOverride.ModeReplaceCategory
                    : BossDifficultyOverride.ModeMultiply;
                var normB = new BossDifficultyOverride
                {
                    Mode = mode,
                    HpPct = Math.Round(Math.Clamp(double.IsFinite(b.HpPct) ? b.HpPct : 100.0, 10.0, 2000.0), 1),
                    DamagePct = Math.Round(Math.Clamp(double.IsFinite(b.DamagePct) ? b.DamagePct : 100.0, 10.0, 1000.0), 1),
                    AttackCastSpeedPct = Math.Clamp(b.AttackCastSpeedPct, -60, 150),
                    MoveSpeedPct = Math.Clamp(b.MoveSpeedPct, -60, 150),
                    AllEleResPct = Math.Clamp(b.AllEleResPct, -100, 75),
                    ChaosResPct = Math.Clamp(b.ChaosResPct, -100, 75),
                    CritChancePct = Math.Clamp(b.CritChancePct, 0, 500),
                    CritMultiPct = Math.Clamp(b.CritMultiPct, 0, 300),
                    PhysAsExtraFirePct = Math.Clamp(b.PhysAsExtraFirePct, 0, 150),
                    PhysAsExtraColdPct = Math.Clamp(b.PhysAsExtraColdPct, 0, 150),
                    PhysAsExtraLightningPct = Math.Clamp(b.PhysAsExtraLightningPct, 0, 150),
                    PhysAsExtraChaosPct = Math.Clamp(b.PhysAsExtraChaosPct, 0, 100),
                };
                if (!normB.IsDefault)
                    cleanBosses[key] = normB;
                if (cleanBosses.Count >= 200) break;
            }
        }

        var cleanLeagues = new Dictionary<string, LeagueMechanicDifficultyProfile>(StringComparer.OrdinalIgnoreCase);
        if (mIn.LeagueMechanics is { Count: > 0 })
        {
            foreach (var (rawKey, lp) in mIn.LeagueMechanics)
            {
                if (string.IsNullOrWhiteSpace(rawKey) || lp is null) continue;
                string key = rawKey.Trim().ToLowerInvariant();
                if (!DifficultyLeagueDetector.ValidKeys.Contains(key)) continue;
                var normL = new LeagueMechanicDifficultyProfile
                {
                    HpPct = Math.Round(Math.Clamp(double.IsFinite(lp.HpPct) ? lp.HpPct : 100.0, 10.0, 2000.0), 1),
                    DamagePct = Math.Round(Math.Clamp(double.IsFinite(lp.DamagePct) ? lp.DamagePct : 100.0, 10.0, 1000.0), 1),
                    SpeedPct = Math.Clamp(lp.SpeedPct, -60, 150),
                    AllEleResPct = Math.Clamp(lp.AllEleResPct, -100, 75),
                    ChaosResPct = Math.Clamp(lp.ChaosResPct, -100, 75),
                    CritChancePct = Math.Clamp(lp.CritChancePct, 0, 500),
                    CritMultiPct = Math.Clamp(lp.CritMultiPct, 0, 300),
                };
                if (!normL.IsDefault)
                    cleanLeagues[key] = normL;
            }
        }

        // Migrate the old built-in red band (also saved with a UI suffix).
        // Preserve explicitly configured higher bands and custom ranges.
        for (int i = 0; i < cleanAreaRules.Count; ++i)
        {
            var band = cleanAreaRules[i];
            if (band.MinLevel != 78 || band.MaxLevel != 83 ||
                !(band.Id.Equals("red_maps", StringComparison.OrdinalIgnoreCase)
                || band.Id.StartsWith("red_maps_", StringComparison.OrdinalIgnoreCase))) continue;
            int end = cleanAreaRules.Where(x => x.MinLevel >= 84).Select(x => x.MinLevel - 1).DefaultIfEmpty(100).Min();
            if (end > 83) cleanAreaRules[i] = band with
            {
                MaxLevel = end,
                Label = band.Label.Replace("T11–T16", end == 100 ? "T11+" : $"L78–{end}"),
            };
        }

        var cleanMonsters = new MonsterDifficultyConfig
        {
            Enabled = mIn.Enabled,
            LimitHp = mIn.LimitHp,
            MaxMonsterHp = Math.Clamp(mIn.MaxMonsterHp, 1, int.MaxValue),
            MaxDpsMultiplier = double.IsFinite(mIn.MaxDpsMultiplier) && mIn.MaxDpsMultiplier > 0
                ? Math.Round(Math.Clamp(mIn.MaxDpsMultiplier, 1, 100), 2) : 0,
            GlobalHpMultiplier = Math.Round(Math.Clamp(rawGlobalHp, 0.2, 20.0), 2),
            GlobalDamageMultiplier = Math.Round(Math.Clamp(rawGlobalDmg, 0.2, 10.0), 2),
            GlobalSpeedPct = Math.Clamp(rawGlobalSpeed, -50, 100),
            GlobalCritChancePct = Math.Clamp(rawGlobalCritC, 0, 500),
            GlobalCritMultiPct = Math.Clamp(rawGlobalCritM, 0, 300),
            PhysAsExtraFirePct = Math.Clamp(rawExtraFire, 0, 150),
            PhysAsExtraColdPct = Math.Clamp(rawExtraCold, 0, 150),
            PhysAsExtraLightningPct = Math.Clamp(rawExtraLight, 0, 150),
            PhysAsExtraChaosPct = Math.Clamp(rawExtraChaos, 0, 100),
            MapExtraProjectiles = Math.Clamp(rawMapProj, 0, 4),
            PlayerPenalties = cleanPenalties,
            ShowInMapOverlay = showOverlay,
            Profiles = cleanProfiles,
            Density = cleanDensity,
            AreaLevelRules = cleanAreaRules,
            BossOverrides = cleanBosses,
            LeagueMechanics = cleanLeagues,
            PrivateLeague = null,
        };

        var cIn = cfg.Campaign ?? new CampaignProgressionConfig();
        string kitavaMode = (cIn.KitavaPenaltyMode ?? "vanilla").Trim().ToLowerInvariant();
        if (kitavaMode is not ("vanilla" or "half" or "none" or "custom"))
            kitavaMode = "vanilla";

        var cleanCampaign = new CampaignProgressionConfig
        {
            Enabled = cIn.Enabled,
            ActsXpMultiplier = Math.Round(Math.Clamp(double.IsFinite(cIn.ActsXpMultiplier) ? cIn.ActsXpMultiplier : 1.0, 0.1, 20.0), 2),
            ActsLootQuantityMultiplier = Math.Round(Math.Clamp(double.IsFinite(cIn.ActsLootQuantityMultiplier) ? cIn.ActsLootQuantityMultiplier : 1.0, 0.1, 10.0), 2),
            ActsLootRarityMultiplier = Math.Round(Math.Clamp(double.IsFinite(cIn.ActsLootRarityMultiplier) ? cIn.ActsLootRarityMultiplier : 1.0, 0.1, 10.0), 2),
            KitavaPenaltyMode = kitavaMode,
            KitavaCustomCompensationPct = Math.Clamp(cIn.KitavaCustomCompensationPct, 0, 60),
            DeathPenaltyActsPct = ClampOptPct(cIn.DeathPenaltyActsPct, 0.0, 20.0),
            DeathPenaltyMapsPct = ClampOptPct(cIn.DeathPenaltyMapsPct, 0.0, 20.0),
            CampaignChestDensityMultiplier = Math.Round(Math.Clamp(double.IsFinite(cIn.CampaignChestDensityMultiplier) ? cIn.CampaignChestDensityMultiplier : 1.0, 0.2, 10.0), 2),
            DisableCampaignDoors = cIn.DisableCampaignDoors,
            DisableDropLevelPenalty = cIn.DisableDropLevelPenalty,
            CampaignCardChancePct = ClampOptPct(cIn.CampaignCardChancePct, 0.0, 100.0),
            CampaignMapDropMultiplier = Math.Round(Math.Clamp(double.IsFinite(cIn.CampaignMapDropMultiplier) ? cIn.CampaignMapDropMultiplier : 1.0, 0.1, 20.0), 2),
            AutoUnlockCampaignWaypoints = cIn.AutoUnlockCampaignWaypoints,
            QuestGemsAllClasses = cIn.QuestGemsAllClasses,
            NewCharacterStartingLevel = Math.Clamp(cIn.NewCharacterStartingLevel, 1, 100),
            NewCharacterBonusRefundPoints = Math.Clamp(cIn.NewCharacterBonusRefundPoints, 0, 200),
            BonusPassivesPerQuest = Math.Clamp(cIn.BonusPassivesPerQuest, 0, 3),
            FlatBonusPassives = Math.Clamp(cIn.FlatBonusPassives, 0, 30),
            FlatBonusRefundPoints = Math.Clamp(cIn.FlatBonusRefundPoints, 0, 200),
            FlatBonusAtlasPoints = Math.Clamp(cIn.FlatBonusAtlasPoints, 0, 40),
            AtlasObjectiveBonusPct = Math.Clamp(cIn.AtlasObjectiveBonusPct, 0, 100),
        };

        var pIn = cfg.Paragon ?? new ParagonConfig();
        var cleanParagon = new ParagonConfig
        {
            Enabled = pIn.Enabled,
            MaxLevel = Math.Clamp(pIn.MaxLevel, 100, 120),
            BaseXpFor101 = Math.Clamp(pIn.BaseXpFor101, 1_000_000, 2_000_000_000),
            XpGrowthFactor = Math.Round(Math.Clamp(double.IsFinite(pIn.XpGrowthFactor) ? pIn.XpGrowthFactor : 1.25, 1.0, 3.0), 3),
            PassivePointsPerLevel = Math.Clamp(pIn.PassivePointsPerLevel, 0, 5),
            FlatLifePerLevel = Math.Clamp(pIn.FlatLifePerLevel, 0, 100),
            AllAttributesPerLevel = Math.Clamp(pIn.AllAttributesPerLevel, 0, 20),
            IiqPctPerLevel = Math.Clamp(pIn.IiqPctPerLevel, 0, 10),
            AnnounceLevelUp = pIn.AnnounceLevelUp,
        };

        return new DifficultyCampaignConfig
        {
            Monsters = cleanMonsters,
            Campaign = cleanCampaign,
            Paragon = cleanParagon,
        };
    }

    DifficultyCampaignConfig LoadDifficulty()
    {
        if (!File.Exists(DifficultyFilePath)) return new DifficultyCampaignConfig();
        try
        {
            var loaded = JsonSerializer.Deserialize<DifficultyCampaignConfig>(File.ReadAllText(DifficultyFilePath), JsonOptions);
            return NormalizeDifficulty(loaded);
        }
        catch (Exception ex)
        {
            _log($"failed to load {DifficultyFilePath}: {ex.Message}");
            return new DifficultyCampaignConfig();
        }
    }

    public void SetChallengesConfig(ChallengesConfig cfg)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeChallenges(cfg);
            SaveJson(ChallengesFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Challenges = cleaned });
            Interlocked.Increment(ref _version);
        }
    }

    public void ResetAllChallenges()
    {
        lock (_saveLock)
        {
            var prev = Current;
            var fresh = new ChallengesConfig();
            SaveJson(ChallengesFilePath, fresh);
            Volatile.Write(ref _snapshot, prev with { Challenges = fresh });
            Interlocked.Increment(ref _version);
        }
    }

    public static ChallengesConfig NormalizeChallenges(ChallengesConfig? cfg)
    {
        if (cfg is null) return new ChallengesConfig();

        static List<ChallengeReward> NormalizeRewards(List<ChallengeReward>? list)
        {
            var outList = new List<ChallengeReward>();
            if (list is null) return outList;
            foreach (var r in list)
            {
                if (r is null) continue;
                string type = (r.Type ?? "currency").Trim().ToLowerInvariant();
                if (!ChallengesConfig.ValidRewardTypes.Contains(type)) continue;
                string target = (r.Target ?? "").Trim();
                string label = (r.Label ?? "").Trim();
                if (type != "gold" && target.Length == 0 && label.Length == 0) continue;
                if (type == "gold" && label.Length == 0) label = "Gold";
                if (label.Length == 0) label = target;
                int amount = type switch
                {
                    "mtx" => 1,
                    "gold" => Math.Clamp(r.Amount, 1, 100_000_000),
                    "unique" => Math.Clamp(r.Amount, 1, 20),
                    _ => Math.Clamp(r.Amount, 1, 10_000),
                };
                outList.Add(new ChallengeReward
                {
                    Type = type,
                    Target = target,
                    Label = label,
                    Amount = amount,
                });
            }
            return outList;
        }

        var cleanChallenges = new List<ChallengeDef>();
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (cfg.Challenges is not null)
        {
            int autoIdx = 1;
            foreach (var c in cfg.Challenges)
            {
                if (c is null) continue;
                string cid = (c.Id ?? "").Trim();
                if (cid.Length == 0) cid = $"ch_{autoIdx}";
                while (!seenIds.Add(cid)) cid = $"{cid}_{autoIdx++}";
                autoIdx++;

                string diff = (c.Difficulty ?? "easy").Trim().ToLowerInvariant();
                if (!ChallengesConfig.ValidDifficulties.Contains(diff)) diff = "easy";

                string status = (c.Status ?? "active").Trim().ToLowerInvariant();
                if (!ChallengesConfig.ValidStatuses.Contains(status)) status = "active";

                string cond = (c.ConditionType ?? "reach_level").Trim().ToLowerInvariant();
                if (!ChallengesConfig.ValidConditionTypes.Contains(cond)) cond = "manual";

                int pts = c.Points > 0 ? Math.Clamp(c.Points, 1, 100) : ChallengesConfig.DefaultPointsForDifficulty(diff);
                long targetVal = Math.Clamp(c.TargetValue, 1, 1_000_000_000);
                if (cond == "reach_level") targetVal = Math.Clamp(targetVal, 1, 100);
                else if (cond == "reach_paragon") targetVal = Math.Clamp(targetVal, 101, 120);
                else if (cond is "quest_flag" or "manual") targetVal = 1;

                string titleRu = (c.TitleRu ?? "").Trim();
                string titleEn = (c.TitleEn ?? "").Trim();
                if (titleRu.Length == 0 && titleEn.Length == 0) titleRu = titleEn = cid;
                else if (titleRu.Length == 0) titleRu = titleEn;
                else if (titleEn.Length == 0) titleEn = cid;

                cleanChallenges.Add(new ChallengeDef
                {
                    Id = cid,
                    TitleRu = titleRu,
                    TitleEn = titleEn,
                    DescriptionRu = (c.DescriptionRu ?? "").Trim(),
                    DescriptionEn = (c.DescriptionEn ?? "").Trim(),
                    Difficulty = diff,
                    Points = pts,
                    Rotation = string.IsNullOrWhiteSpace(c.Rotation) ? "Постоянные" : c.Rotation.Trim(),
                    Status = status,
                    SortOrder = c.SortOrder,
                    ConditionType = cond,
                    TargetValue = targetVal,
                    OptionalFilter = (c.OptionalFilter ?? "").Trim(),
                    Rewards = NormalizeRewards(c.Rewards),
                });
            }
        }

        var cleanMilestones = new List<ChallengeMilestoneDef>();
        var seenMsIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (cfg.Milestones is not null)
        {
            int msIdx = 1;
            foreach (var m in cfg.Milestones)
            {
                if (m is null) continue;
                string mid = (m.Id ?? "").Trim();
                if (mid.Length == 0) mid = $"ms_{msIdx}";
                while (!seenMsIds.Add(mid)) mid = $"{mid}_{msIdx++}";
                msIdx++;

                string metric = string.Equals(m.Metric, "points", StringComparison.OrdinalIgnoreCase) ? "points" : "completed";
                string tRu = (m.TitleRu ?? "").Trim();
                string tEn = (m.TitleEn ?? "").Trim();
                if (tRu.Length == 0 && tEn.Length == 0) tRu = tEn = mid;
                else if (tRu.Length == 0) tRu = tEn;
                else if (tEn.Length == 0) tEn = mid;

                cleanMilestones.Add(new ChallengeMilestoneDef
                {
                    Id = mid,
                    TitleRu = tRu,
                    TitleEn = tEn,
                    Metric = metric,
                    Threshold = Math.Clamp(m.Threshold, 1, 10_000),
                    Rewards = NormalizeRewards(m.Rewards),
                });
            }
        }

        return new ChallengesConfig
        {
            Enabled = cfg.Enabled,
            AnnounceGlobally = cfg.AnnounceGlobally,
            AutoGrantMtxOnComplete = cfg.AutoGrantMtxOnComplete,
            ActiveRotation = (cfg.ActiveRotation ?? "").Trim(),
            Challenges = cleanChallenges,
            Milestones = cleanMilestones,
        };
    }

    ChallengesConfig LoadChallenges()
    {
        if (!File.Exists(ChallengesFilePath)) return new ChallengesConfig();
        try
        {
            var loaded = JsonSerializer.Deserialize<ChallengesConfig>(File.ReadAllText(ChallengesFilePath), JsonOptions);
            return NormalizeChallenges(loaded);
        }
        catch (Exception ex)
        {
            _log($"failed to load {ChallengesFilePath}: {ex.Message}");
            return new ChallengesConfig();
        }
    }

    public void SetLadderConfig(LadderConfig config)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeLadder(config);
            SaveJson(LadderFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { Ladder = cleaned });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) LadderChanged?.Invoke();
    }

    public void ResetAllLadder()
    {
        lock (_saveLock)
        {
            var prev = Current;
            var fresh = new LadderConfig();
            SaveJson(LadderFilePath, fresh);
            Volatile.Write(ref _snapshot, prev with { Ladder = fresh });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) LadderChanged?.Invoke();
    }

    internal static LadderConfig NormalizeLadder(LadderConfig? cfg)
    {
        cfg ??= new LadderConfig();

        string leagueStart = "";
        if (!string.IsNullOrWhiteSpace(cfg.LeagueStartUtc)
            && DateTimeOffset.TryParse(cfg.LeagueStartUtc.Trim(), out var parsedStart))
        {
            leagueStart = parsedStart.ToUniversalTime().ToString("O");
        }

        var milestones = new List<SnapshotMilestoneDef>();
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenHours = new HashSet<int>();
        var rawMilestones = cfg.SnapshotMilestonesHours ?? LadderConfig.DefaultMilestones();

        foreach (var m in rawMilestones)
        {
            if (m is null) continue;
            int hours = Math.Clamp(m.Hours, 1, 24 * 365);
            if (!seenHours.Add(hours)) continue;

            string id = (m.Id ?? "").Trim();
            if (id.Length == 0)
            {
                id = hours % 168 == 0 ? $"week_{hours / 168}"
                    : hours % 24 == 0 ? $"day_{hours / 24}"
                    : $"h_{hours}";
            }
            string baseId = id;
            int suffix = 2;
            while (!seenIds.Add(id)) id = $"{baseId}_{suffix++}";

            string labelRu = (m.LabelRu ?? "").Trim();
            string labelEn = (m.LabelEn ?? "").Trim();
            if (labelRu.Length == 0 && labelEn.Length == 0)
            {
                if (hours % 168 == 0) { labelRu = $"Неделя {hours / 168}"; labelEn = $"Week {hours / 168}"; }
                else if (hours % 24 == 0) { labelRu = $"День {hours / 24}"; labelEn = $"Day {hours / 24}"; }
                else { labelRu = $"{hours} ч"; labelEn = $"{hours}h"; }
            }
            else if (labelRu.Length == 0) labelRu = labelEn;
            else if (labelEn.Length == 0) labelEn = labelRu;

            milestones.Add(new SnapshotMilestoneDef
            {
                Id = id,
                Hours = hours,
                LabelRu = labelRu,
                LabelEn = labelEn,
            });
        }

        milestones.Sort((a, b) => a.Hours.CompareTo(b.Hours));

        var hideAccounts = (cfg.HideAccounts ?? [])
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Select(a => a.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(a => a, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new LadderConfig
        {
            Enabled = cfg.Enabled,
            LeagueStartUtc = leagueStart,
            AutoSnapshotsEnabled = cfg.AutoSnapshotsEnabled,
            SnapshotMilestonesHours = milestones,
            HideAccounts = hideAccounts,
            MaxManualSnapshots = Math.Clamp(cfg.MaxManualSnapshots <= 0 ? 20 : cfg.MaxManualSnapshots, 1, 200),
        };
    }

    LadderConfig LoadLadder()
    {
        if (!File.Exists(LadderFilePath)) return new LadderConfig();
        try
        {
            var loaded = JsonSerializer.Deserialize<LadderConfig>(File.ReadAllText(LadderFilePath), JsonOptions);
            return NormalizeLadder(loaded);
        }
        catch (Exception ex)
        {
            _log($"failed to load {LadderFilePath}: {ex.Message}");
            return new LadderConfig();
        }
    }

    public void SetSkipCampaignConfig(SkipCampaignConfig config)
    {
        lock (_saveLock)
        {
            var prev = Current;
            var cleaned = NormalizeSkipCampaign(config);
            SaveJson(SkipCampaignFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { SkipCampaign = cleaned });
            Interlocked.Increment(ref _version);
        }
    }

    public void ResetSkipCampaign()
    {
        lock (_saveLock)
        {
            var prev = Current;
            var fresh = new SkipCampaignConfig();
            SaveJson(SkipCampaignFilePath, fresh);
            Volatile.Write(ref _snapshot, prev with { SkipCampaign = fresh });
            Interlocked.Increment(ref _version);
        }
    }

    public static SkipCampaignConfig NormalizeSkipCampaign(SkipCampaignConfig? cfg)
    {
        cfg ??= new SkipCampaignConfig();

        var rewards = new List<SkipCampaignRewardEntry>();
        if (cfg.ExtraRewards is { Count: > 0 })
        {
            foreach (var r in cfg.ExtraRewards)
            {
                if (r is null || string.IsNullOrWhiteSpace(r.Target)) continue;
                string target = r.Target.Trim();
                if (target.Length > 200) target = target[..200];
                string kind = SkipCampaignConfig.NormalizeRewardKind(r.Kind);
                int amount = Math.Clamp(r.Amount <= 0 ? 1 : r.Amount, 1, 100_000);
                rewards.Add(new SkipCampaignRewardEntry
                {
                    Target = target,
                    Amount = amount,
                    Kind = kind,
                });
                if (rewards.Count >= 100) break;
            }
        }

        return new SkipCampaignConfig
        {
            Enabled = cfg.Enabled,
            RequireLeagueCompletion = cfg.RequireLeagueCompletion,
            CompletionMinLevel = Math.Clamp(cfg.CompletionMinLevel, 1, 100),
            TargetLevel = Math.Clamp(cfg.TargetLevel, 1, 100),
            PerCharacterRewards = cfg.PerCharacterRewards,
            StartingGold = Math.Clamp(cfg.StartingGold, 0, 2_000_000_000L),
            RefundPoints = (ushort)Math.Clamp((int)cfg.RefundPoints, 0, 500),
            AscendancyPoints = SkipCampaignConfig.NormalizeAscendancyPoints(cfg.AscendancyPoints),
            DefaultBandit = SkipCampaignConfig.NormalizeBandit(cfg.DefaultBandit),
            ExtraRewards = rewards,
        };
    }

    SkipCampaignConfig LoadSkipCampaign()
    {
        if (!File.Exists(SkipCampaignFilePath)) return new SkipCampaignConfig();
        try
        {
            var loaded = JsonSerializer.Deserialize<SkipCampaignConfig>(File.ReadAllText(SkipCampaignFilePath), JsonOptions);
            return NormalizeSkipCampaign(loaded);
        }
        catch (Exception ex)
        {
            _log($"failed to load {SkipCampaignFilePath}: {ex.Message}");
            return new SkipCampaignConfig();
        }
    }

    public ConvenienceConfig SetConvenienceConfig(ConvenienceConfig? config)
    {
        var cleaned = ConvenienceConfig.Normalize(config);
        lock (_saveLock)
        {
            SaveJson(ConvenienceFilePath, cleaned);
            Volatile.Write(ref _snapshot, Current with { Convenience = cleaned });
            Interlocked.Increment(ref _version);
        }
        ConvenienceChanged?.Invoke();
        return cleaned;
    }

    public void ResetConvenienceConfig() => SetConvenienceConfig(new ConvenienceConfig());

    public static ConvenienceConfig NormalizeConvenience(ConvenienceConfig? cfg) => ConvenienceConfig.Normalize(cfg);

    ConvenienceConfig LoadConvenience()
    {
        if (!File.Exists(ConvenienceFilePath)) return new ConvenienceConfig();
        try
        {
            var loaded = JsonSerializer.Deserialize<ConvenienceConfig>(File.ReadAllText(ConvenienceFilePath), JsonOptions);
            return NormalizeConvenience(loaded);
        }
        catch (Exception ex)
        {
            _log($"failed to load {ConvenienceFilePath}: {ex.Message}");
            return new ConvenienceConfig();
        }
    }

    public ChatHubConfig SetChatHubConfig(ChatHubConfig? config)
    {
        ChatHubConfig cleaned;
        lock (_saveLock)
        {
            var prev = Current;
            cleaned = ChatHubConfig.Normalize(config);
            SaveJson(ChatHubFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { ChatHub = cleaned });
            Interlocked.Increment(ref _version);
        }
        ChatHubChanged?.Invoke();
        return cleaned;
    }

    public void ResetChatHubConfig() => SetChatHubConfig(new ChatHubConfig());

    public static ChatHubConfig NormalizeChatHub(ChatHubConfig? cfg) => ChatHubConfig.Normalize(cfg);

    ChatHubConfig LoadChatHub()
    {
        if (!File.Exists(ChatHubFilePath)) return new ChatHubConfig();
        try
        {
            string json = File.ReadAllText(ChatHubFilePath);
            if (string.IsNullOrWhiteSpace(json)) return new ChatHubConfig();
            var loaded = JsonSerializer.Deserialize<ChatHubConfig>(json, JsonOptions);
            return NormalizeChatHub(loaded);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"failed to load {ChatHubFilePath}: {ex.Message}");
            return new ChatHubConfig();
        }
    }

    public DropFeedConfig SetDropFeedConfig(DropFeedConfig? config)
    {
        DropFeedConfig cleaned;
        lock (_saveLock)
        {
            var prev = Current;
            cleaned = DropFeedConfig.Normalize(config);
            SaveJson(DropFeedConfigFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { DropFeed = cleaned });
            Interlocked.Increment(ref _version);
        }
        DropFeedChanged?.Invoke();
        return cleaned;
    }

    public void ResetDropFeedConfig() => SetDropFeedConfig(new DropFeedConfig());

    public static DropFeedConfig NormalizeDropFeed(DropFeedConfig? cfg) => DropFeedConfig.Normalize(cfg);

    DropFeedConfig LoadDropFeed()
    {
        if (!File.Exists(DropFeedConfigFilePath)) return new DropFeedConfig();
        try
        {
            string json = File.ReadAllText(DropFeedConfigFilePath);
            if (string.IsNullOrWhiteSpace(json)) return new DropFeedConfig();
            var loaded = JsonSerializer.Deserialize<DropFeedConfig>(json, JsonOptions);
            return NormalizeDropFeed(loaded);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"failed to load {DropFeedConfigFilePath}: {ex.Message}");
            return new DropFeedConfig();
        }
    }

    public DeathRecapConfig SetDeathRecapConfig(DeathRecapConfig? config)
    {
        DeathRecapConfig cleaned;
        lock (_saveLock)
        {
            var prev = Current;
            cleaned = DeathRecapConfig.Normalize(config);
            SaveJson(DeathRecapConfigFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { DeathRecap = cleaned });
            Interlocked.Increment(ref _version);
        }
        DeathRecapChanged?.Invoke();
        return cleaned;
    }

    public void ResetDeathRecapConfig() => SetDeathRecapConfig(new DeathRecapConfig());

    public static DeathRecapConfig NormalizeDeathRecap(DeathRecapConfig? cfg) => DeathRecapConfig.Normalize(cfg);

    DeathRecapConfig LoadDeathRecap()
    {
        if (!File.Exists(DeathRecapConfigFilePath)) return new DeathRecapConfig();
        try
        {
            string json = File.ReadAllText(DeathRecapConfigFilePath);
            if (string.IsNullOrWhiteSpace(json)) return new DeathRecapConfig();
            var loaded = JsonSerializer.Deserialize<DeathRecapConfig>(json, JsonOptions);
            return NormalizeDeathRecap(loaded);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"failed to load {DeathRecapConfigFilePath}: {ex.Message}");
            return new DeathRecapConfig();
        }
    }

    public CurrencyExchangeConfig SetCurrencyExchangeConfig(CurrencyExchangeConfig? config)
    {
        CurrencyExchangeConfig cleaned;
        lock (_saveLock)
        {
            var prev = Current;
            cleaned = CurrencyExchangeConfig.Normalize(config);
            SaveJson(CurrencyExchangeFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { CurrencyExchange = cleaned });
            Interlocked.Increment(ref _version);
        }
        CurrencyExchangeChanged?.Invoke();
        return cleaned;
    }

    public void ResetCurrencyExchangeConfig() => SetCurrencyExchangeConfig(new CurrencyExchangeConfig());

    public static CurrencyExchangeConfig NormalizeCurrencyExchange(CurrencyExchangeConfig? cfg) =>
        CurrencyExchangeConfig.Normalize(cfg);

    CurrencyExchangeConfig LoadCurrencyExchange()
    {
        if (!File.Exists(CurrencyExchangeFilePath)) return new CurrencyExchangeConfig();
        try
        {
            string json = File.ReadAllText(CurrencyExchangeFilePath);
            if (string.IsNullOrWhiteSpace(json)) return new CurrencyExchangeConfig();
            var loaded = JsonSerializer.Deserialize<CurrencyExchangeConfig>(json, JsonOptions);
            return NormalizeCurrencyExchange(loaded);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"failed to load {CurrencyExchangeFilePath}: {ex.Message}");
            return new CurrencyExchangeConfig();
        }
    }

    public LabEnchantOrbConfig SetLabEnchantOrbConfig(LabEnchantOrbConfig? config)
    {
        LabEnchantOrbConfig cleaned;
        lock (_saveLock)
        {
            var prev = Current;
            cleaned = LabEnchantOrbConfig.Normalize(config);
            SaveJson(LabEnchantOrbFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { LabEnchantOrb = cleaned });
            Interlocked.Increment(ref _version);
        }
        return cleaned;
    }

    public void ResetLabEnchantOrbConfig() => SetLabEnchantOrbConfig(new LabEnchantOrbConfig());

    public static LabEnchantOrbConfig NormalizeLabEnchantOrb(LabEnchantOrbConfig? cfg) =>
        LabEnchantOrbConfig.Normalize(cfg);

    LabEnchantOrbConfig LoadLabEnchantOrb()
    {
        if (!File.Exists(LabEnchantOrbFilePath)) return new LabEnchantOrbConfig();
        try
        {
            string json = File.ReadAllText(LabEnchantOrbFilePath);
            if (string.IsNullOrWhiteSpace(json)) return new LabEnchantOrbConfig();
            var loaded = JsonSerializer.Deserialize<LabEnchantOrbConfig>(json, JsonOptions);
            return NormalizeLabEnchantOrb(loaded);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"failed to load {LabEnchantOrbFilePath}: {ex.Message}");
            return new LabEnchantOrbConfig();
        }
    }

    public CadiroFatedConfig SetCadiroFatedConfig(CadiroFatedConfig? config)
    {
        CadiroFatedConfig cleaned;
        lock (_saveLock)
        {
            var prev = Current;
            cleaned = CadiroFatedConfig.Normalize(config);
            SaveJson(CadiroFatedFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { CadiroFated = cleaned });
            Interlocked.Increment(ref _version);
        }
        return cleaned;
    }

    public void ResetCadiroFatedConfig() => SetCadiroFatedConfig(new CadiroFatedConfig());

    public static CadiroFatedConfig NormalizeCadiroFated(CadiroFatedConfig? cfg) =>
        CadiroFatedConfig.Normalize(cfg);

    CadiroFatedConfig LoadCadiroFated()
    {
        if (!File.Exists(CadiroFatedFilePath)) return new CadiroFatedConfig();
        try
        {
            string json = File.ReadAllText(CadiroFatedFilePath);
            if (string.IsNullOrWhiteSpace(json)) return new CadiroFatedConfig();
            var loaded = JsonSerializer.Deserialize<CadiroFatedConfig>(json, JsonOptions);
            return NormalizeCadiroFated(loaded);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"failed to load {CadiroFatedFilePath}: {ex.Message}");
            return new CadiroFatedConfig();
        }
    }

    public MirageRestoredConfig SetMirageRestoredConfig(MirageRestoredConfig? config)
    {
        MirageRestoredConfig cleaned;
        lock (_saveLock)
        {
            var prev = Current;
            cleaned = MirageRestoredConfig.Normalize(config);
            SaveJson(MirageRestoredFilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { MirageRestored = cleaned });
            Interlocked.Increment(ref _version);
        }
        return cleaned;
    }

    public void ResetMirageRestoredConfig() => SetMirageRestoredConfig(new MirageRestoredConfig());

    public static MirageRestoredConfig NormalizeMirageRestored(MirageRestoredConfig? cfg) =>
        MirageRestoredConfig.Normalize(cfg);

    MirageRestoredConfig LoadMirageRestored()
    {
        if (!File.Exists(MirageRestoredFilePath)) return new MirageRestoredConfig();
        try
        {
            string json = File.ReadAllText(MirageRestoredFilePath);
            if (string.IsNullOrWhiteSpace(json)) return new MirageRestoredConfig();
            var loaded = JsonSerializer.Deserialize<MirageRestoredConfig>(json, JsonOptions);
            return NormalizeMirageRestored(loaded);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"failed to load {MirageRestoredFilePath}: {ex.Message}");
            return new MirageRestoredConfig();
        }
    }

    static V14Config? SnapshotV14(V14Config? config) =>
        config is null || config.IsEmpty ? null : config;

    public V14Config SetV14Config(V14Config? config)
    {
        V14Config cleaned;
        lock (_saveLock)
        {
            var prev = Current;
            cleaned = V14Config.Normalize(config, V14Registry.Shared, strict: false);
            SaveJson(V14FilePath, cleaned);
            Volatile.Write(ref _snapshot, prev with { V14 = SnapshotV14(cleaned) });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) V14Changed?.Invoke();
        return cleaned;
    }

    public V14Config MergeV14Sections(IReadOnlyDictionary<string, JsonElement> sectionsToMerge)
    {
        V14Config merged;
        lock (_saveLock)
        {
            var prev = Current;
            merged = prev.EffectiveV14.MergeSections(sectionsToMerge, V14Registry.Shared);
            SaveJson(V14FilePath, merged);
            Volatile.Write(ref _snapshot, prev with { V14 = SnapshotV14(merged) });
            Interlocked.Increment(ref _version);
        }
        if (_pending is null) V14Changed?.Invoke();
        return merged;
    }

    internal bool TryCommitV14Section(
        string slug,
        JsonElement? normalizedConfigOrNull,
        long? expectedVersion,
        out bool prevFileExisted,
        out BalanceSnapshot prevSnapshot,
        out long prevVersion,
        out V14Config nextV14,
        out long newVersion)
    {
        lock (_saveLock)
        {
            prevSnapshot = Current;
            prevVersion = Volatile.Read(ref _version);
            prevFileExisted = File.Exists(V14FilePath);
            if (expectedVersion is long exp && prevVersion != exp)
            {
                nextV14 = prevSnapshot.EffectiveV14;
                newVersion = prevVersion;
                return false;
            }

            nextV14 = prevSnapshot.EffectiveV14.WithSection(slug, normalizedConfigOrNull);
            SaveJson(V14FilePath, nextV14);
            Volatile.Write(ref _snapshot, prevSnapshot with { V14 = SnapshotV14(nextV14) });
            newVersion = Interlocked.Increment(ref _version);
            return true;
        }
    }

    internal void RollbackV14(BalanceSnapshot prevSnapshot, long prevVersion, bool prevFileExisted)
    {
        lock (_saveLock)
        {
            var prevV14 = prevSnapshot.EffectiveV14;
            if (!prevFileExisted && prevV14.IsEmpty)
            {
                if (File.Exists(V14FilePath))
                    File.Delete(V14FilePath);
            }
            else
            {
                SaveJson(V14FilePath, prevV14);
            }
            Volatile.Write(ref _snapshot, prevSnapshot);
            Volatile.Write(ref _version, prevVersion);
        }
    }

    internal void NotifyV14Changed() => V14Changed?.Invoke();

    V14Config LoadV14()
    {
        if (!File.Exists(V14FilePath)) return V14Config.Empty;
        try
        {
            string json = File.ReadAllText(V14FilePath);
            return V14Config.ParseFromDisk(json, V14Registry.Shared, _log);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _log($"failed to load {V14FilePath}: {ex.Message}");
            return V14Config.Empty;
        }
    }

    internal object SaveLock => _saveLock;

    internal RevisionSummary ApplyProfile(BalanceSnapshot next, RevisionHistoryService history)
    {
        RevisionSummary safety;
        lock (_saveLock)
        {
            var targetV14 = next.V14 is null
                ? V14Registry.Shared.RetainPrivateSections(Current.EffectiveV14)
                : V14Config.Normalize(next.V14, V14Registry.Shared, strict: false);
            next = next with { Trees = PassiveTreesConfig.Normalize(next.Trees, strict: true), V14 = SnapshotV14(targetV14),
                ItemRules = ItemRulesConfig.Normalize(next.ItemRules), Targeted = TargetedDropsConfig.Normalize(next.Targeted),
                Sentinel = SentinelConfig.Normalize(next.Sentinel), Outfits = CosmeticOutfitsConfig.Normalize(next.Outfits),
                Namesmith = NamesmithConfig.Normalize(next.Namesmith),
                TreeMultipliers = next.TreeMultipliers ?? Current.TreeMultipliers,
                SaveStates = Current.SaveStates,
                Sandbox = Current.Sandbox,
                Polish = Current.Polish,
                Spectres = Current.Spectres, StashCommands = Current.StashCommands, StashCommandsVersion = Current.StashCommandsVersion };
            RequireTreeBudget(next.EffectiveTreeMultipliers, next.Difficulty);
            safety = history.RecordSnapshot("presets", "before_profile", isSafety: true);
            var files = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                [GemsFilePath] = JsonSerializer.Serialize(next.GemsByEffectId, JsonOptions),
                [AwakenedFilePath] = JsonSerializer.Serialize(next.Awakened, JsonOptions),
                [UniquesFilePath] = JsonSerializer.Serialize(next.UniquesByKey, JsonOptions),
                [IdolsFilePath] = JsonSerializer.Serialize(next.Idols, JsonOptions),
                [LootFilePath] = JsonSerializer.Serialize(next.Loot, JsonOptions),
                [ExcitingFilePath] = JsonSerializer.Serialize(next.Exciting, JsonOptions),
                [GambaFilePath] = JsonSerializer.Serialize(next.Gamba, JsonOptions),
                [CosmeticsFilePath] = JsonSerializer.Serialize(next.Cosmetics, JsonOptions),
                [CraftingFilePath] = JsonSerializer.Serialize(next.Crafting, JsonOptions),
                [LeaguesFilePath] = JsonSerializer.Serialize(next.Leagues, JsonOptions),
                [DifficultyFilePath] = JsonSerializer.Serialize(next.Difficulty, JsonOptions),
                [ChallengesFilePath] = JsonSerializer.Serialize(next.Challenges, JsonOptions),
                [LadderFilePath] = JsonSerializer.Serialize(next.Ladder, JsonOptions),
                [SkipCampaignFilePath] = JsonSerializer.Serialize(next.SkipCampaign, JsonOptions),
                [FastCampaignFilePath] = JsonSerializer.Serialize(next.FastCampaign, JsonOptions),
                [AfflictionFilePath] = JsonSerializer.Serialize(next.Affliction, JsonOptions),
                [ConvenienceFilePath] = JsonSerializer.Serialize(next.EffectiveConvenience, JsonOptions),
                [TreesFilePath] = JsonSerializer.Serialize(next.EffectiveTrees, JsonOptions),
                [ChatHubFilePath] = JsonSerializer.Serialize(next.EffectiveChatHub, JsonOptions),
                [DropFeedConfigFilePath] = JsonSerializer.Serialize(next.EffectiveDropFeed, JsonOptions),
                [DeathRecapConfigFilePath] = JsonSerializer.Serialize(next.EffectiveDeathRecap, JsonOptions),
                [AutomationFilePath] = JsonSerializer.Serialize(next.EffectiveAutomation, JsonOptions),
                [ItemRulesFilePath] = JsonSerializer.Serialize(next.EffectiveItemRules, JsonOptions),
                [SentinelFilePath] = JsonSerializer.Serialize(next.EffectiveSentinel, JsonOptions),
                [OutfitsFilePath] = JsonSerializer.Serialize(next.EffectiveOutfits, JsonOptions),
                [NamesmithFilePath] = JsonSerializer.Serialize(next.EffectiveNamesmith, JsonOptions),
                [TargetedFilePath] = JsonSerializer.Serialize(next.EffectiveTargeted, JsonOptions),
                [CurrencyExchangeFilePath] = JsonSerializer.Serialize(next.EffectiveCurrencyExchange, JsonOptions),
                [LabEnchantOrbFilePath] = JsonSerializer.Serialize(next.EffectiveLabEnchantOrb, JsonOptions),
                [CadiroFatedFilePath] = JsonSerializer.Serialize(next.EffectiveCadiroFated, JsonOptions),
                [MirageRestoredFilePath] = JsonSerializer.Serialize(next.EffectiveMirageRestored, JsonOptions),
                [V14FilePath] = V14Config.Serialize(next.EffectiveV14),
            };
            if (next.EffectiveTreeMultipliers != Current.EffectiveTreeMultipliers)
                files[TreeMultipliersFilePath] = JsonSerializer.Serialize(next.EffectiveTreeMultipliers, JsonOptions);
            WithItemRules(next.EffectiveItemRules, () => RevisionHistoryService.CommitFiles(files, _log));
            Volatile.Write(ref _snapshot, next with { StashAffinitiesActive = _snapshot.StashAffinitiesActive });
            Interlocked.Increment(ref _version);
        }
        NotifyChanged(null);
        return safety;
    }

    public void ReloadAllFromDisk()
    {
        lock (_saveLock)
        {
            ReloadAllFromDiskLocked();
        }
        NotifyChanged(null);
    }

    internal void ReloadAllFromDiskLocked(bool validatedTrees = false)
    {
        var next = new BalanceSnapshot(
            LoadGems(),
            LoadAwakened(),
            LoadUniques(),
            LoadIdols(),
            LoadLoot(),
            LoadExciting(),
            LoadGamba(),
            LoadCosmetics(),
            LoadCrafting(),
            LoadLeagues(),
            LoadDifficulty(),
            LoadChallenges(),
            LoadLadder(),
            LoadSkipCampaign(),
            LoadFastCampaign(),
            LoadAffliction(),
            LoadConvenience(), LoadTrees(), LoadChatHub(), LoadDropFeed(), LoadDeathRecap(), LoadCurrencyExchange(), LoadLabEnchantOrb(), LoadCadiroFated(), SnapshotV14(LoadV14()), LoadMirageRestored(), LoadAutomation(), LoadItemRules(), LoadTargeted(), LoadSentinel(), LoadOutfits(), LoadNamesmith(), LoadStashCommands(), LoadSpectres(), LoadTreeMultipliers(), LoadSaveStates(), LoadSandbox(), LoadPolish());
        if (!validatedTrees) RequireTreeBudget(next.EffectiveTreeMultipliers, next.Difficulty);
        Volatile.Write(ref _snapshot, next with { StashAffinitiesActive = _snapshot.StashAffinitiesActive,
            StashCommandsVersion = checked(_snapshot.StashCommandsVersion + 1) });
        Interlocked.Increment(ref _version);
    }

    internal void NotifyAllChanged() => NotifyChanged(null);

    readonly Dictionary<string, string?>? _pending;

    BalanceStudioState(BalanceSnapshot initial, Action<string> log)
    {
        _snapshot = initial;
        _log = log;
        _pending = new();
    }

    internal void ApplyBatch(Action<BalanceStudioState> configure)
    {
        Dictionary<string, string?> files;
        lock (_saveLock)
        {
            var candidate = new BalanceStudioState(Current, _log);
            configure(candidate);
            files = candidate._pending!;
            if (files.Count == 0) return;
            RequireTreeBudget(candidate.Current.EffectiveTreeMultipliers, candidate.Current.Difficulty);
            if (files.ContainsKey(ItemRulesFilePath))
                WithItemRules(candidate.Current.EffectiveItemRules, () => RevisionHistoryService.CommitFiles(files, _log));
            else RevisionHistoryService.CommitFiles(files, _log);
            Volatile.Write(ref _snapshot, candidate.Current);
            Interlocked.Increment(ref _version);
        }
        NotifyChanged(files);
    }

    void NotifyChanged(IReadOnlyDictionary<string, string?>? changedFiles)
    {
        bool all = changedFiles is null;
        bool Has(string path) => all || changedFiles!.ContainsKey(path);

        if (Has(ConvenienceFilePath)) ConvenienceChanged?.Invoke();
        if (Has(ExcitingFilePath)) ExcitingChanged?.Invoke();
        if (Has(CosmeticsFilePath)) CosmeticsChanged?.Invoke();
        if (Has(LootFilePath)) LootChanged?.Invoke();
        if (Has(UniquesFilePath)) UniquesChanged?.Invoke();
        if (Has(IdolsFilePath)) IdolsChanged?.Invoke();
        if (Has(CraftingFilePath)) CraftingChanged?.Invoke();
        if (Has(GambaFilePath)) GambaChanged?.Invoke();
        if (Has(TreesFilePath)) TreesChanged?.Invoke();
        if (Has(GemsFilePath)) GemsChanged?.Invoke();
        if (Has(SentinelFilePath)) SentinelChanged?.Invoke();
        if (Has(OutfitsFilePath)) OutfitsChanged?.Invoke();
        if (Has(NamesmithFilePath)) NamesmithChanged?.Invoke();
        if (Has(TreeMultipliersFilePath)) TreeMultipliersChanged?.Invoke();
        if (Has(SpectresFilePath)) SpectresChanged?.Invoke();
        if (Has(SaveStatesFilePath)) SaveStatesChanged?.Invoke();
        if (Has(PolishFilePath)) PolishChanged?.Invoke();
        if (Has(StashCommandsFilePath)) StashCommandsChanged?.Invoke();
        if (Has(LeaguesFilePath)) LeaguesChanged?.Invoke();
        if (Has(DifficultyFilePath)) DifficultyChanged?.Invoke();
        if (Has(FastCampaignFilePath)) FastCampaignChanged?.Invoke();
        if (Has(AfflictionFilePath)) AfflictionChanged?.Invoke();
        if (Has(ChatHubFilePath)) ChatHubChanged?.Invoke();
        if (Has(DropFeedConfigFilePath)) DropFeedChanged?.Invoke();
        if (Has(DeathRecapConfigFilePath)) DeathRecapChanged?.Invoke();
        if (Has(AutomationFilePath)) AutomationChanged?.Invoke();
        if (Has(CurrencyExchangeFilePath)) CurrencyExchangeChanged?.Invoke();
        if (Has(LadderFilePath)) LadderChanged?.Invoke();
        if (Has(V14FilePath)) V14Changed?.Invoke();
    }

    void SaveJson<T>(string path, T value)
    {
        if (_pending != null) _pending[path] = JsonSerializer.Serialize(value, JsonOptions);
        else BalanceJsonFile.Write(path, value, JsonOptions, _log);
    }
}

internal sealed class BalanceSaveException(Exception inner)
    : IOException("Could not save Balance Studio settings to disk.", inner);

internal static class BalanceJsonFile
{
    public static void Write<T>(string path, T value, JsonSerializerOptions options, Action<string> log)
    {
        string tmp = $"{path}.tmp.{Guid.NewGuid():N}";
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, value, options);
                stream.Flush(flushToDisk: true);
            }
            File.Move(tmp, path, overwrite: true);
        }
        catch (Exception ex)
        {
            log($"failed to save {path}: {ex.Message}");
            try { File.Delete(tmp); }
            catch (Exception cleanup) { log($"failed to remove {tmp}: {cleanup.Message}"); }
            throw new BalanceSaveException(ex);
        }
    }
}
